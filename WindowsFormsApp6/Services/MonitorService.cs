using System;
using System.Threading;
using System.Threading.Tasks;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：单机监控服务 ====================
    public sealed class MonitorService
    {
        #region 字段

        private readonly t_AppState _state;
        private readonly Func<ModbusASCIIProtocol> _getProtocol;
        private readonly FilterPipeline _filter;
        private readonly RateLimitedLog _log;
        private readonly Func<bool> _enMed;
        private readonly Func<bool> _enKal;
        private readonly Func<bool> _enMk;
        private readonly Func<double, double, double> _tempCorrect;
        private readonly Func<bool> _tryReconnect;
        private Action<double, double> _onSample;
        private CancellationTokenSource _cts;
        private Task _task;

        #endregion

        #region 构造

        public MonitorService(
            t_AppState state,
            Func<ModbusASCIIProtocol> getProtocol,
            FilterPipeline filter,
            RateLimitedLog log,
            Func<bool> enMed,
            Func<bool> enKal,
            Func<bool> enMk,
            Func<double, double, double> tempCorrect,
            Action<double, double> onSample = null,
            Func<bool> tryReconnect = null)
        {
            _state = state;
            _getProtocol = getProtocol;
            _filter = filter;
            _log = log;
            _enMed = enMed;
            _enKal = enKal;
            _enMk = enMk;
            _tempCorrect = tempCorrect;
            _onSample = onSample;
            _tryReconnect = tryReconnect;
        }

        #endregion

        #region 对外方法 Mon_

        public bool Mon_IsRunning
        {
            get { return _state.Run.IsMonitoring; }
        }

        public void Mon_Start(int intervalMs)
        {
            ModbusASCIIProtocol proto = _getProtocol();
            if ((proto == null) || !proto.IsConnected)
            {
                return;
            }
            if (_state.Run.IsMonitoring)
            {
                return;
            }
            _state.Run.IntervalMs = intervalMs;
            _state.Run.ErrorCount = 0;
            _state.Run.IsMonitoring = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _task = Task.Run(() => Loop(token), token);
            _log.Log("开始自动监控浓度和温度");
        }

        public void Mon_Stop()
        {
            _state.Run.IsMonitoring = false;
            if (_cts != null)
            {
                try
                {
                    _cts.Cancel();
                }
                catch
                {
                }
            }
            if (_task != null)
            {
                try
                {
                    _task.Wait(2000);
                }
                catch
                {
                }
            }
            _cts?.Dispose();
            _cts = null;
            _task = null;
            _log.Log("停止自动监控");
        }

        #endregion

        #region 内部方法

        private bool TryBringLinkBack()
        {
            bool back = false;
            if (_tryReconnect != null)
            {
                try
                {
                    back = _tryReconnect();
                }
                catch (Exception ex)
                {
                    _log.LogThrottled("mon_re", "重连异常: " + ex.Message);
                }
            }
            return back;
        }

        private void Loop(CancellationToken token)
        {
            while (_state.Run.IsMonitoring && !token.IsCancellationRequested)
            {
                ModbusASCIIProtocol proto = _getProtocol();
                if ((proto == null) || !proto.IsConnected)
                {
                    bool back = TryBringLinkBack();
                    if (!back)
                    {
                        SleepCancel(t_LinkWatch.RetryMs, token);
                    }
                    continue;
                }

                DateTime start = DateTime.Now;
                bool ok = ReadOnce(proto);
                if (!ok)
                {
                    _state.Run.ErrorCount++;
                    _log.LogThrottled("mon_err",
                        $"监控读取失败 ({_state.Run.ErrorCount}/{t_MonitorFlags.MaxErrorCount})");
                    switch (proto.IsConnected ? 1 : 0)
                    {
                        case 0:
                            TryBringLinkBack();
                            break;
                        default:
                            break;
                    }
                    SleepCancel(500, token);
                    continue;
                }

                _state.Run.ErrorCount = 0;
                int elapsed = (int)(DateTime.Now - start).TotalMilliseconds;
                int wait = Math.Max(0, _state.Run.IntervalMs - elapsed);
                SleepCancel(wait, token);
            }
        }

        private bool ReadOnce(ModbusASCIIProtocol proto)
        {
            bool result = false;
            try
            {
                double concentration = proto.ReadConcentration();
                double temperature = proto.ReadTemperature();
                PushSample(concentration, temperature);
                ReadCustomChannels(proto);
                result = true;
            }
            catch (Exception ex)
            {
                _log.LogThrottled("mon_ex", $"监控读取失败: {ex.Message}");
            }
            return result;
        }

        private void PushSample(double concentration, double temperature)
        {
            lock (_state.DataLock)
            {
                t_MonitorBuf mon = _state.Monitor;
                DateTime now = DateTime.Now;
                double corrected = _tempCorrect(concentration, temperature);

                mon.TimeStamps.Add(now);
                mon.Concentration.Add(concentration);
                mon.Temperature.Add(temperature);
                mon.CorrectedConc.Add(corrected);
                mon.LastTemperature = temperature;
                mon.PendingConc = concentration;
                mon.PendingTemp = temperature;
                mon.HasPendingSample = true;

                if (mon.ChartSyncedCount > 0 && mon.TimeStamps.Count == mon.MaxPoints)
                {
                    if (mon.ChartSyncedCount >= mon.MaxPoints)
                    {
                        mon.ChartSyncedCount = mon.MaxPoints - 1;
                    }
                }

                if (_onSample == null)
                {
                    _filter.Flt_Process(concentration, _enMed(), _enKal(), _enMk());
                }
            }
            _onSample?.Invoke(concentration, temperature);
        }

        private void ReadCustomChannels(ModbusASCIIProtocol proto)
        {
            CustomRegChannel[] channels = _state.CustomChannels;
            if (channels == null)
            {
                return;
            }
            int i;
            for (i = 0; i < channels.Length; i++)
            {
                CustomRegChannel ch = channels[i];
                if ((ch == null) || !ch.IsEnabled || !ch.HasCachedAddr)
                {
                    continue;
                }
                try
                {
                    int raw = proto.ReadHoldingRegister(ch.CachedAddr);
                    double display = raw * ModbusRegisterMap.CustomRegScale;
                    DateTime now = DateTime.Now;
                    lock (ch)
                    {
                        ch.Data.Add(display);
                        ch.TimeStamps.Add(now);
                        ch.LatestValue = display;
                        while (ch.Data.Count > _state.Monitor.MaxPoints)
                        {
                            ch.Data.RemoveAt(0);
                            ch.TimeStamps.RemoveAt(0);
                            if (ch.ChartPointCount > 0)
                            {
                                ch.ChartPointCount--;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _log.LogThrottled($"ch_{i}", $"读取自定义寄存器{i + 1}失败: {ex.Message}");
                }
            }
        }

        private static void SleepCancel(int ms, CancellationToken token)
        {
            int left = ms;
            while ((left > 0) && !token.IsCancellationRequested)
            {
                int slice = Math.Min(50, left);
                Thread.Sleep(slice);
                left -= slice;
            }
        }

        #endregion
    }
}
