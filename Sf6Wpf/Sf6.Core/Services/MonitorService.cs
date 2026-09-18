using System;
using System.Threading;
using System.Threading.Tasks;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：单机监控服务 ====================
    /* 后台循环读浓度/温度；断线走 LinkWatch 重连，采样写入环形缓冲。 */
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
        private readonly Func<bool> _enStd;
        private readonly Func<double, double, double> _tempCorrect;
        private readonly Func<bool> _tryReconnect;
        private readonly Func<double?> _readTec;
        private Action<double, double> _onSample;
        private CancellationTokenSource _cts;
        private Task _task;
        private DateTime NextFlag = DateTime.MinValue;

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
            Func<bool> enStd,
            Func<double, double, double> tempCorrect,
            Action<double, double> onSample = null,
            Func<bool> tryReconnect = null,
            Func<double?> readTec = null)
        {
            _state = state;
            _getProtocol = getProtocol;
            _filter = filter;
            _log = log;
            _enMed = enMed;
            _enKal = enKal;
            _enMk = enMk;
            _enStd = enStd;
            _tempCorrect = tempCorrect;
            _onSample = onSample;
            _tryReconnect = tryReconnect;
            _readTec = readTec;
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
            short cr;
            short tr;
            short ax;
            short ay;
            double ck;
            double tk;
            try
            {
                cr = proto.ReadRawAt(ModbusRegisterMap.ConcAddr);
                tr = proto.ReadRawAt(ModbusRegisterMap.TempAddr);
                ck = (proto.ConcK > 0) ? proto.ConcK : ModbusRegisterMap.ConcUnit;
                tk = (proto.TempK > 0) ? proto.TempK : ModbusRegisterMap.TempUnit;
                PushSample(cr * ck, tr * tk, cr, tr, TryReadPtc(proto), TryReadTec(),
                    TryReadAmp(proto, out ax, out ay), ax, ay, TryReadR69(proto));
                PullFlag(proto);
                ReadCustomChannels(proto);
                result = true;
            }
            catch (Exception ex)
            {
                _log.LogThrottled("mon_ex", $"监控读取失败: {ex.Message}");
            }
            return result;
        }

        /* 00D0 失败不打断浓度/温度采样，返回 NaN 表示本拍未读到。 */
        private short? TryReadPtc(ModbusASCIIProtocol proto)
        {
            short? v;
            v = null;
            try
            {
                v = proto.ReadRawAt(ModbusRegisterMap.PtcAddr);
            }
            catch (Exception ex)
            {
                _log.LogThrottled("ptc", "读 PTC 00D0 失败: " + ex.Message);
            }
            return v;
        }

        private double? TryReadTec()
        {
            double? v;
            v = null;
            switch (_readTec != null ? 1 : 0)
            {
                case 1:
                    try
                    {
                        v = _readTec();
                    }
                    catch (Exception ex)
                    {
                        _log.LogThrottled("tec", "读 TEC 温度失败: " + ex.Message);
                    }
                    break;
                default:
                    break;
            }
            return v;
        }

        /* 0067/0068 失败不打断浓度采样。X=测量 PA1，Y=参考 PA0。 */
        private bool TryReadAmp(ModbusASCIIProtocol proto, out short x, out short y)
        {
            bool ok;
            ok = false;
            x = 0;
            y = 0;
            try
            {
                y = proto.ReadRawAt(ModbusRegisterMap.RefAmpAddr);
                x = proto.ReadRawAt(ModbusRegisterMap.ActAmpAddr);
                ok = true;
            }
            catch (Exception ex)
            {
                _log.LogThrottled("amp", "读 0067/0068 失败: " + ex.Message);
            }
            return ok;
        }

        /* 0069 失败不打断采样；无此寄存器时走上位机 X̂/Ŷ。 */
        private short? TryReadR69(ModbusASCIIProtocol proto)
        {
            short? v;
            v = null;
            try
            {
                v = proto.ReadRawAt(ModbusRegisterMap.RzeroLiveAddr);
            }
            catch (Exception ex)
            {
                _log.LogThrottled("r69", "读 0069 失败: " + ex.Message);
            }
            return v;
        }

        public static double R69ScaleOf(double scale)
        {
            return (scale > 1.0e-12) ? scale : 1.0;
        }

        public static double R69Of(short raw, double scale)
        {
            return raw / R69ScaleOf(scale);
        }

        public static double GuessR69Scale(short raw, double ratio)
        {
            double[] cand;
            double best;
            double err;
            double e;
            double s;
            int i;
            best = 1.0;
            err = 1.0e99;
            cand = new double[] { 1.0, 10.0, 100.0, 1000.0, 10000.0, 32768.0 };
            switch (((Math.Abs(raw) < 1) || double.IsNaN(ratio) || (ratio <= 1.0e-12)) ? 1 : 0)
            {
                case 1:
                    return 1.0;
                default:
                    for (i = 0; i < cand.Length; i++)
                    {
                        s = cand[i];
                        e = Math.Abs((raw / s) - ratio);
                        switch ((e < err) ? 1 : 0)
                        {
                            case 1:
                                err = e;
                                best = s;
                                break;
                            default:
                                break;
                        }
                    }
                    return best;
            }
        }

        public static double HostRHat(double xHat, double yHat)
        {
            double r;
            r = double.NaN;
            switch ((double.IsNaN(xHat) || double.IsNaN(yHat) || (Math.Abs(yHat) < 1.0e-12)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    r = xHat / yHat;
                    break;
            }
            return r;
        }

        public static double LiveRHat(t_MonitorBuf mon, double xHat, double yHat)
        {
            double r;
            r = double.NaN;
            switch ((mon != null) && mon.FaUseR69 && (mon.PendingR69 > 1.0e-12) ? 1 : 0)
            {
                case 1:
                    r = mon.PendingR69;
                    break;
                default:
                    r = HostRHat(xHat, yHat);
                    break;
            }
            return r;
        }

        public static double LiveRHatAt(t_MonitorBuf mon, double r69, double xHat, double yHat)
        {
            double r;
            r = double.NaN;
            switch ((mon != null) && mon.FaUseR69 && (r69 > 1.0e-12) ? 1 : 0)
            {
                case 1:
                    r = r69;
                    break;
                default:
                    r = HostRHat(xHat, yHat);
                    break;
            }
            return r;
        }

        public static double LiveRZero(t_MonitorBuf mon, double rHat)
        {
            double k;
            double z;
            k = 1.0;
            z = 0.0;
            switch (mon == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    k = (mon.FaK > 1.0e-12) ? mon.FaK : 1.0;
                    z = mon.FaRZero;
                    break;
            }
            switch (rHat > 1.0e-12 ? 1 : 0)
            {
                case 1:
                    return k * rHat;
                default:
                    return z;
            }
        }

        public static int GrabFaK(t_MonitorBuf mon, double ratio, out double k, out string src)
        {
            double hat;
            int ok;
            k = 1.0;
            src = "冻结 R";
            ok = 0;
            hat = (mon != null) ? LiveRHat(mon, mon.PendingPa1Hat, mon.PendingPa0Hat) : double.NaN;
            switch ((mon != null) && (ratio > 1.0e-12) && (hat > 1.0e-12) ? 1 : 0)
            {
                case 1:
                    k = ratio / hat;
                    src = (mon.FaUseR69 && (mon.PendingR69 > 1.0e-12)) ? "0069" : "X̂/Ŷ";
                    mon.PendingRHat = hat;
                    mon.PendingRZeroLive = LiveRZero(mon, hat);
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        public static void FaEval(short x, short y, double rZero, double gain,
            out double ratio, out double fa, out double c)
        {
            ratio = double.NaN;
            fa = double.NaN;
            c = double.NaN;
            switch (y == 0 ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ratio = (double)x / (double)y;
                    switch (rZero > 1.0e-12 ? 1 : 0)
                    {
                        case 1:
                            fa = 1.0 - (ratio / rZero);
                            switch (gain > 0.0 ? 1 : 0)
                            {
                                case 1:
                                    c = gain * fa;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        public static void FaEvalD(double x, double y, double rZero, double gain,
            out double ratio, out double fa, out double c)
        {
            ratio = double.NaN;
            fa = double.NaN;
            c = double.NaN;
            switch ((double.IsNaN(x) || double.IsNaN(y) || (Math.Abs(y) < 1.0e-12)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ratio = x / y;
                    switch (rZero > 1.0e-12 ? 1 : 0)
                    {
                        case 1:
                            fa = 1.0 - (ratio / rZero);
                            switch (gain > 0.0 ? 1 : 0)
                            {
                                case 1:
                                    c = gain * fa;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        public static void ChEval(t_MonitorBuf mon, double t,
            out double yHat, out double yStar, out double xHat, out double xStar,
            out double ratio, out double fa, out double c)
        {
            yHat = double.NaN;
            yStar = double.NaN;
            xHat = double.NaN;
            xStar = double.NaN;
            ratio = double.NaN;
            fa = double.NaN;
            c = double.NaN;
            switch ((mon == null) || double.IsNaN(mon.PendingPa0) || double.IsNaN(mon.PendingPa1) ? 1 : 0)
            {
                case 1:
                    switch (mon == null ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            mon.PendingRHat = LiveRHat(mon, double.NaN, double.NaN);
                            mon.PendingRZeroLive = LiveRZero(mon, mon.PendingRHat);
                            break;
                    }
                    break;
                default:
                    TempCorr.AmpEval(mon.ChMode, mon.PendingPa0, t, mon.ChT0,
                        mon.Pa0Y0, mon.Pa0K1, mon.Pa0K2, out yHat, out yStar);
                    TempCorr.AmpEval(mon.ChMode, mon.PendingPa1, t, mon.ChT0,
                        mon.Pa1X0, mon.Pa1K1, mon.Pa1K2, out xHat, out xStar);
                    mon.PendingRHat = LiveRHat(mon, xHat, yHat);
                    mon.PendingRZeroLive = LiveRZero(mon, mon.PendingRHat);
                    FaEvalD(mon.PendingPa1, mon.PendingPa0, mon.PendingRZeroLive, mon.FaGain,
                        out ratio, out fa, out c);
                    break;
            }
        }

        private void PullFlag(ModbusASCIIProtocol proto)
        {
            DateTime now;
            now = DateTime.Now;
            switch (now >= NextFlag ? 1 : 0)
            {
                case 1:
                    try
                    {
                        _state.Probe.Flag = (ushort)proto.ReadRawAt(ModbusRegisterMap.FlagAddr);
                        _state.Probe.FiltMode = ProbeReg.Pr_FiltMode(proto.ReadRawAt(ModbusRegisterMap.ConcFiltAddr));
                        _state.Probe.Text = ProbeReg.Pr_Flag(_state.Probe.Flag);
                        _state.Probe.At = now;
                    }
                    catch (Exception ex)
                    {
                        _log.LogThrottled("flag", "读FLAGS失败: " + ex.Message);
                    }
                    NextFlag = now.AddMilliseconds(ModbusRegisterMap.FlagMs);
                    break;
                default:
                    break;
            }
        }

        private void PushSample(double concentration, double temperature, short concRaw, short tempRaw,
            short? ptcRaw, double? tecTemp, bool ampOk, short ampX, short ampY, short? r69Raw)
        {
            DateTime now;
            double ratio;
            double fa;
            double fac;
            lock (_state.DataLock)
            {
                t_MonitorBuf mon = _state.Monitor;
                now = DateTime.Now;
                mon.TimeStamps.Add(now);
                mon.Concentration.Add(concentration);
                mon.Temperature.Add(temperature);
                mon.CorrectedConc.Add(_tempCorrect(concentration, temperature));
                mon.ConcRaw.Add(concRaw);
                mon.TempRaw.Add(tempRaw);
                mon.LastTemperature = temperature;
                mon.PendingConc = concentration;
                mon.PendingTemp = temperature;
                mon.PendingConcRaw = concRaw;
                mon.PendingTempRaw = tempRaw;
                switch (r69Raw.HasValue ? 1 : 0)
                {
                    case 1:
                        mon.PendingR69 = R69Of(r69Raw.Value, mon.FaR69Scale);
                        break;
                    default:
                        mon.PendingR69 = double.NaN;
                        break;
                }
                switch (ampOk ? 1 : 0)
                {
                    case 1:
                        mon.PendingPa0 = ampY;
                        mon.PendingPa1 = ampX;
                        break;
                    default:
                        mon.PendingPa0 = double.NaN;
                        mon.PendingPa1 = double.NaN;
                        break;
                }
                PushCh(mon, temperature);
                ratio = mon.PendingRatio;
                fa = mon.PendingFa;
                fac = mon.PendingFaC;
                mon.Pa0.Add(mon.PendingPa0);
                mon.Pa1.Add(mon.PendingPa1);
                mon.Ratio.Add(ratio);
                mon.Fa.Add(fa);
                mon.FaC.Add(fac);
                mon.R69.Add(mon.PendingR69);
                mon.RHat.Add(mon.PendingRHat);
                mon.RZeroLive.Add(mon.PendingRZeroLive);
                switch (ptcRaw.HasValue ? 1 : 0)
                {
                    case 1:
                        mon.PendingPtcRaw = ptcRaw.Value;
                        mon.HasPendingPtc = true;
                        break;
                    default:
                        break;
                }
                switch ((tecTemp.HasValue && !double.IsNaN(tecTemp.Value)) ? 1 : 0)
                {
                    case 1:
                        mon.PendingTecTemp = tecTemp.Value;
                        mon.HasPendingTec = true;
                        break;
                    default:
                        break;
                }
                switch ((ptcRaw.HasValue && tecTemp.HasValue && !double.IsNaN(tecTemp.Value)) ? 1 : 0)
                {
                    case 1:
                        mon.PtcRaw.Add((ushort)ptcRaw.Value);
                        mon.TecTemp.Add(tecTemp.Value);
                        break;
                    default:
                        break;
                }
                mon.HasPendingSample = true;
                _filter.Flt_Process(concentration, _enMed(), _enKal(), _enMk(),
                    (_enStd != null) && _enStd(), now);
            }
            switch (_onSample != null ? 1 : 0)
            {
                case 1:
                    try
                    {
                        _onSample(concentration, temperature);
                    }
                    catch
                    {
                    }
                    break;
                default:
                    break;
            }
        }

        private static void PushCh(t_MonitorBuf mon, double t)
        {
            double yHat;
            double yStar;
            double xHat;
            double xStar;
            double ratio;
            double fa;
            double c;
            ChEval(mon, t, out yHat, out yStar, out xHat, out xStar, out ratio, out fa, out c);
            mon.PendingPa0Hat = yHat;
            mon.PendingPa1Hat = xHat;
            mon.PendingPa0Star = yStar;
            mon.PendingPa1Star = xStar;
            mon.PendingRatio = ratio;
            mon.PendingFa = fa;
            mon.PendingFaC = c;
            mon.PendingFaStar = fa;
            mon.PendingCStar = c;
            FaEvalD(xStar, yStar, 1.0, 0, out ratio, out fa, out c);
            mon.PendingRatioStar = ratio;
            mon.Pa0Hat.Add(yHat);
            mon.Pa1Hat.Add(xHat);
            mon.Pa0Star.Add(yStar);
            mon.Pa1Star.Add(xStar);
            mon.RatioStar.Add(mon.PendingRatioStar);
            mon.FaStar.Add(mon.PendingFaStar);
            mon.CStar.Add(mon.PendingCStar);
        }

        private void ReadCustomChannels(ModbusASCIIProtocol proto)
        {
            CustomRegChannel[] channels = _state.CustomChannels;
            if (channels == null)
            {
                return;
            }
            int i;
            int skip;
            for (i = 0; i < channels.Length; i++)
            {
                CustomRegChannel ch = channels[i];
                skip = ((ch == null) || !ch.IsEnabled || !ch.HasCachedAddr || !ch.ShowCurve) ? 1 : 0;
                switch (skip)
                {
                    case 1:
                        break;
                    default:
                        PullCustom(proto, ch, i);
                        break;
                }
            }
        }

        private void PullCustom(ModbusASCIIProtocol proto, CustomRegChannel ch, int i)
        {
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
                }
            }
            catch (Exception ex)
            {
                _log.LogThrottled($"ch_{i}", $"读取自定义寄存器{i + 1}失败: {ex.Message}");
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
