using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    public sealed class t_FaFitAns
    {
        public int Ok;
        public int Rank;
        public double A;
        public double B;
        public double C;
        public double Rmse;
        public int N;
        public string Msg = "";
    }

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
        private DateTime NextSlow = DateTime.MinValue;
        private short? LastPtc;
        private short? LastSeg;
        private short? LastFa0;
        private short? LastFa;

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
            _state.RegMiss.Clear();
            _state.Run.IsMonitoring = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _task = Task.Run(() => Loop(token), token);
            _log.Log("开始自动监控浓度和温度");
        }

        /* 整包读取前暂停监控，保留缺测记录。返回 1 表示原先在监控。 */
        public int Mon_Hold()
        {
            int was;
            was = _state.Run.IsMonitoring ? 1 : 0;
            switch (was)
            {
                case 1:
                    Mon_Stop();
                    break;
                default:
                    break;
            }
            return was;
        }

        public void Mon_Resume(int intervalMs)
        {
            ModbusASCIIProtocol proto = _getProtocol();
            switch ((proto == null) || !proto.IsConnected || _state.Run.IsMonitoring ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            _state.Run.IntervalMs = intervalMs;
            _state.Run.ErrorCount = 0;
            _state.Run.IsMonitoring = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _task = Task.Run(() => Loop(token), token);
            _log.Log("恢复自动监控浓度和温度");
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
                switch (DateTime.Now >= NextSlow ? 1 : 0)
                {
                    case 1:
                        LastPtc = TryReadPtc(proto);
                        LastSeg = TryReadSegSide(proto);
                        TryReadFwFa(proto, out LastFa0, out LastFa);
                        NextSlow = DateTime.Now.AddMilliseconds(ModbusRegisterMap.SlowMs);
                        break;
                    default:
                        break;
                }
                PushSample(cr * ck, tr * tk, cr, tr, LastPtc, TryReadTec(),
                    TryReadAmp(proto, out ax, out ay), ax, ay);
                NoteSegSide(LastSeg);
                NoteFwFa(LastFa0, LastFa);
                PushNoiseHist();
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

        /* 可选寄存器只试一帧。连续 3 次无响应后标为无，本连接不再读。浓度和温度不走这里。 */
        private short? OptRead(ModbusASCIIProtocol proto, ushort addr)
        {
            short raw;
            int n;
            switch (_state.RegMiss.Dead(addr))
            {
                case 1:
                    return null;
                default:
                    break;
            }
            switch (proto.TryReadOnce(addr, out raw))
            {
                case 1:
                    _state.RegMiss.Ok(addr);
                    return raw;
                default:
                    n = _state.RegMiss.Fail(addr);
                    switch (n >= t_RegMiss.StopAfter ? 1 : 0)
                    {
                        case 1:
                            _log.Log("寄存器 0x" + addr.ToString("X4")
                                + " 连续超时 " + n.ToString(CultureInfo.InvariantCulture)
                                + " 次，标为无，停止读取");
                            break;
                        default:
                            switch (n > 0 ? 1 : 0)
                            {
                                case 1:
                                    _log.Log("寄存器 0x" + addr.ToString("X4")
                                        + " 无响应 " + n.ToString(CultureInfo.InvariantCulture)
                                        + "/" + t_RegMiss.StopAfter.ToString(CultureInfo.InvariantCulture));
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    return null;
            }
        }

        /* 00D0 失败不打断浓度/温度采样，返回 null 表示本拍未读到。 */
        private short? TryReadPtc(ModbusASCIIProtocol proto)
        {
            return OptRead(proto, ModbusRegisterMap.PtcAddr);
        }

        private short? TryReadSegSide(ModbusASCIIProtocol proto)
        {
            return OptRead(proto, ModbusRegisterMap.SegSideAddr);
        }

        private void TryReadFwFa(ModbusASCIIProtocol proto, out short? fa0, out short? fa)
        {
            fa0 = OptRead(proto, ModbusRegisterMap.FwFa0Addr);
            fa = OptRead(proto, ModbusRegisterMap.FwFaAddr);
        }

        private void NoteFwFa(short? fa0, short? fa)
        {
            lock (_state.DataLock)
            {
                _state.Monitor.PendingFwFa0 = fa0.HasValue
                    ? (fa0.Value / ModbusRegisterMap.FwFaScale) : double.NaN;
                _state.Monitor.PendingFwFa = fa.HasValue
                    ? (fa.Value / ModbusRegisterMap.FwFaScale) : double.NaN;
            }
        }

        private void NoteSegSide(short? side)
        {
            lock (_state.DataLock)
            {
                switch (side.HasValue ? 1 : 0)
                {
                    case 1:
                        _state.Monitor.PendingSegSide = side.Value;
                        break;
                    default:
                        _state.Monitor.PendingSegSide = -1;
                        break;
                }
            }
        }

        /* 固件 FA、段位在本拍采样之后才读到，补进与时间戳对齐的历史，供噪声下拉框使用。 */
        private void PushNoiseHist()
        {
            t_MonitorBuf mon;
            lock (_state.DataLock)
            {
                mon = _state.Monitor;
                PadNoiseHist(mon);
                switch ((mon == null) || (mon.TimeStamps == null) || (mon.FwFa == null) ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        break;
                }
                switch (mon.FwFa.Count < mon.TimeStamps.Count ? 1 : 0)
                {
                    case 1:
                        mon.FwFa.Add(mon.PendingFwFa);
                        mon.FwFa0.Add(mon.PendingFwFa0);
                        mon.SegSide.Add((mon.PendingSegSide < 0) ? double.NaN : mon.PendingSegSide);
                        break;
                    default:
                        break;
                }
            }
        }

        private static void PadNoiseHist(t_MonitorBuf mon)
        {
            switch ((mon == null) || (mon.TimeStamps == null) || (mon.FwFa == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            while (mon.FwFa.Count < (mon.TimeStamps.Count - 1))
            {
                mon.FwFa.Add(double.NaN);
                mon.FwFa0.Add(double.NaN);
                mon.SegSide.Add(double.NaN);
            }
        }

        private static void PadTec(t_MonitorBuf mon)
        {
            switch ((mon == null) || (mon.TimeStamps == null) || (mon.TecTemp == null) || (mon.PtcRaw == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            while (mon.PtcRaw.Count < mon.TecTemp.Count)
            {
                mon.PtcRaw.Add(double.NaN);
            }
            while (mon.TecTemp.Count < mon.PtcRaw.Count)
            {
                mon.TecTemp.Add(double.NaN);
            }
            while (mon.TecTemp.Count < (mon.TimeStamps.Count - 1))
            {
                mon.TecTemp.Add(double.NaN);
                mon.PtcRaw.Add(double.NaN);
            }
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

        /* 0067/0068 失败不打断浓度采样。两边都读到才参加 FA。X=测量 PA1，Y=参考 PA0。 */
        private bool TryReadAmp(ModbusASCIIProtocol proto, out short x, out short y)
        {
            short? xs;
            short? ys;
            int ok;
            x = 0;
            y = 0;
            ys = OptRead(proto, ModbusRegisterMap.RefAmpAddr);
            xs = OptRead(proto, ModbusRegisterMap.ActAmpAddr);
            ok = (ys.HasValue && xs.HasValue) ? 1 : 0;
            switch (ok)
            {
                case 1:
                    y = ys.Value;
                    x = xs.Value;
                    break;
                default:
                    break;
            }
            return ok != 0;
        }

        public const int FaModeFit = 0;
        public const int FaModePhys = 1;
        public const int FaModeSplit = 2;
        public const int SplitAuto = -1;
        public const int SplitOff = 0;
        public const int SplitLow = 1;
        public const int SplitHigh = 2;
        public const int SplitBoth = 3;

        /* 模型吃 FA。C′ 拟合或物理。密度在浓度之后：C=C′×(1+αΔT)×(尺子/10000)。ΔT=T−T0，T0 与通道归一温度一致。 */
        public static double FaT0(t_MonitorBuf mon)
        {
            double t0;
            t0 = ModbusRegisterMap.PtcT0;
            switch ((mon != null) && (mon.ChT0 > 1.0) ? 1 : 0)
            {
                case 1:
                    t0 = mon.ChT0;
                    break;
                default:
                    break;
            }
            return t0;
        }

        public static double FaDens(t_MonitorBuf mon, double t)
        {
            double d;
            double a;
            double r;
            r = double.NaN;
            switch (mon == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    d = double.IsNaN(t) ? 0.0 : (t - FaT0(mon));
                    /* 浓度温漂已把 FA 解回 T0 的 FA0，等温线在 T0。再乘 (1+αΔT) 会把温度斜率加回去。 */
                    switch (mon.FaQuadOn ? 1 : 0)
                    {
                        case 1:
                            return 1.0;
                        default:
                            break;
                    }
                    a = (mon.FaCmode == FaModePhys) ? mon.FaAlphaPhys : mon.FaAlphaFit;
                    r = 1.0 + (a * d);
                    switch (r < 1.0e-6 ? 1 : 0)
                    {
                        case 1:
                            r = double.NaN;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return r;
        }

        public static double FaPrime(t_MonitorBuf mon, double fa, double t)
        {
            double r;
            double den;
            r = double.NaN;
            switch ((mon == null) || double.IsNaN(fa) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    den = FaDens(mon, t);
                    switch (double.IsNaN(den) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            r = fa * den;
                            break;
                    }
                    break;
            }
            return r;
        }

        public static double FaCprime(t_MonitorBuf mon, double faP)
        {
            double r;
            int phys;
            r = double.NaN;
            switch ((mon == null) || double.IsNaN(faP) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((mon.ProbeModel == 2) || (mon.ProbeModel == 3) ? 1 : 0)
                    {
                        case 1:
                            r = SegRegPrime(mon, faP, mon.LastTemperature);
                            break;
                        default:
                            switch (mon.FaCmode == FaModeSplit ? 1 : 0)
                            {
                                case 1:
                                    r = SplitPrime(mon, faP);
                                    break;
                                default:
                                    phys = (mon.FaCmode == FaModePhys) ? 1 : 0;
                                    r = PrimeOne(mon, faP, phys);
                                    break;
                            }
                            break;
                    }
                    break;
            }
            return r;
        }

        private static double PrimeOne(t_MonitorBuf mon, double faP, int phys)
        {
            double r;
            double u;
            double z;
            r = double.NaN;
            switch (phys)
            {
                case 1:
                    switch (((mon.FaPhysSpan <= 1.0e-12) || (mon.FaPhysB <= 1.0e-18)
                        || (Math.Abs(mon.FaPhysC) < 1.0e-12)) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            u = faP / mon.FaPhysSpan;
                            switch (u >= 0.999999 ? 1 : 0)
                            {
                                case 1:
                                    break;
                                default:
                                    z = Math.Log(1.0 - u) / (-mon.FaPhysB);
                                    switch (Math.Abs(z) < 1.0e-18 ? 1 : 0)
                                    {
                                        case 1:
                                            r = 0.0;
                                            break;
                                        default:
                                            r = Math.Pow(Math.Abs(z), 1.0 / mon.FaPhysC);
                                            r = (z < 0.0) ? -r : r;
                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
                default:
                    switch (((Math.Abs(mon.FaFitA) < 1.0e-18)
                        && (Math.Abs(mon.FaFitB) < 1.0e-18)
                        && (Math.Abs(mon.FaK0) < 1.0e-12)) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            r = ((((mon.FaFitA * faP) + mon.FaFitB) * faP) + mon.FaK0) * faP;
                            break;
                    }
                    break;
            }
            return r;
        }

        public const double InvLoSpan = 0.428676;
        public const double InvLoB = 0.00510573;
        public const double InvLoC = 1.03239;
        public const double InvHiSpan = 0.594914;
        public const double InvHiB = 0.00707348;
        public const double InvHiC = 0.864587;
        public const double InvSplitPpm = 100.0;

        /* 双函数：先算 0～临界点，结果小于分界用低端，否则用 0～满量程指数。输入是 FA0。 */
        public static double InvSegConc(t_MonitorBuf mon, double fa, out int high)
        {
            double low;
            double ppm;
            double spanH;
            double bH;
            double cH;
            double edge;
            high = 0;
            switch (double.IsNaN(fa) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            spanH = InvHiSpan;
            bH = InvHiB;
            cH = InvHiC;
            edge = InvSplitPpm;
            switch (mon == null ? 1 : 0)
            {
                case 0:
                    spanH = ((mon.SplitHiSpan > 0.05) && (mon.SplitHiSpan < 2.0)) ? mon.SplitHiSpan : spanH;
                    bH = ((mon.SplitHiB > 1.0e-4) && (mon.SplitHiB < 1.0)) ? mon.SplitHiB : bH;
                    cH = ((mon.SplitHiC > 0.2) && (mon.SplitHiC < 3.0)) ? mon.SplitHiC : cH;
                    edge = (mon.SplitGas > 1.0) ? mon.SplitGas : edge;
                    break;
                default:
                    break;
            }
            low = SplitLoPrime(mon, fa);
            switch ((!double.IsNaN(low) && (low < edge)) ? 1 : 0)
            {
                case 1:
                    switch ((mon != null) && mon.FaDOn ? 1 : 0)
                    {
                        case 1:
                            low = low + mon.FaD;
                            break;
                        default:
                            break;
                    }
                    return low;
                default:
                    high = 1;
                    ppm = InvPrime(fa, spanH, bH, cH);
                    return ppm;
            }
        }

        /* 低端函数：0～临界点。SplitLoKind=0 三次项，否则指数。 */
        public static double SplitLoPrime(t_MonitorBuf mon, double fa)
        {
            double spanL;
            double bL;
            double cL;
            double a;
            double b;
            double c;
            spanL = InvLoSpan;
            bL = InvLoB;
            cL = InvLoC;
            a = 0.0;
            b = 0.0;
            c = 0.0;
            switch (mon == null ? 1 : 0)
            {
                case 0:
                    spanL = ((mon.SplitLoA > 0.05) && (mon.SplitLoA < 2.0)) ? mon.SplitLoA : spanL;
                    bL = ((mon.SplitLoB > 1.0e-4) && (mon.SplitLoB < 1.0)) ? mon.SplitLoB : bL;
                    cL = ((mon.SplitLoC > 0.2) && (mon.SplitLoC < 3.0)) ? mon.SplitLoC : cL;
                    a = mon.SplitLoPolyA;
                    b = mon.SplitLoPolyB;
                    c = mon.SplitLoPolyC;
                    break;
                default:
                    break;
            }
            switch ((mon != null) && (mon.SplitLoKind == 0) ? 1 : 0)
            {
                case 1:
                    return PolyPrime(fa, a, b, c);
                default:
                    return InvPrime(fa, spanL, bL, cL);
            }
        }

        /* 归一后的 FA 才解 FA0，再按当前浓度模型算 C。三次项走多项式，双函数才走 InvSegConc。 */
        public static void NormToConc(t_MonitorBuf mon, double faNorm, double t, out double fa0, out double c, out int high)
        {
            fa0 = faNorm;
            c = double.NaN;
            high = 0;
            switch ((mon != null) && mon.FaQuadOn ? 1 : 0)
            {
                case 1:
                    fa0 = FaQuadSolve(faNorm, t, mon.FaQuadT0, mon.FaQuadA0, mon.FaQuadA1, mon.FaQuadA2, mon.FaQuadBt0, mon.FaQuadBt1);
                    break;
                default:
                    break;
            }
            switch (mon == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    c = FaConc(mon, fa0, t);
                    switch (((mon.FaCmode == FaModeSplit) || (mon.ProbeModel == 2) || (mon.ProbeModel == 3)) ? 1 : 0)
                    {
                        case 1:
                            InvSegConc(mon, fa0, out high);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        public static double InvPrime(double fa, double span, double bPhys, double cPhys)
        {
            double r;
            double u;
            double z;
            r = double.NaN;
            switch (((span <= 1.0e-12) || (bPhys <= 1.0e-18) || (Math.Abs(cPhys) < 1.0e-12)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    u = fa / span;
                    switch ((u <= 0.0) || (u >= 0.999999) ? 1 : 0)
                    {
                        case 1:
                            r = (u <= 0.0) ? 0.0 : double.NaN;
                            break;
                        default:
                            z = Math.Log(1.0 - u) / (-bPhys);
                            switch (Math.Abs(z) < 1.0e-18 ? 1 : 0)
                            {
                                case 1:
                                    r = 0.0;
                                    break;
                                default:
                                    r = Math.Pow(Math.Abs(z), 1.0 / cPhys);
                                    r = (z < 0.0) ? -r : r;
                                    break;
                            }
                            break;
                    }
                    break;
            }
            return r;
        }

        public static double PolyPrime(double fa, double a, double b, double c)
        {
            double u;
            u = fa;
            return ((((a * u) + b) * u) + c) * u;
        }

        static double SplitPrime(t_MonitorBuf mon, double faP)
        {
            int high;
            return InvSegConc(mon, faP, out high);
        }

        public static int SplitRoleOf(t_FaFitPt pt, double splitGas)
        {
            int role;
            role = pt.Role;
            switch (role >= 0 ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (Math.Abs(pt.Gas - splitGas) < 0.5 ? 1 : 0)
                    {
                        case 1:
                            role = SplitBoth;
                            break;
                        default:
                            role = (pt.Gas < splitGas) ? SplitLow : SplitHigh;
                            break;
                    }
                    break;
            }
            return role;
        }

        public static double FaGainOf(t_MonitorBuf mon)
        {
            double r;
            r = 0.0;
            switch (mon == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    r = (mon.FaCmode == FaModePhys) ? mon.FaGainPhys : mon.FaGainFit;
                    break;
            }
            return r;
        }

        public static double FaConc(t_MonitorBuf mon, double fa, double t)
        {
            double c;
            double cp;
            double g;
            double den;
            c = double.NaN;
            switch ((mon != null) && mon.FaExpOn && !mon.FaQuadOn ? 1 : 0)
            {
                case 1:
                    return FaExpConc(mon, fa, t);
                default:
                    break;
            }
            switch ((mon == null) || double.IsNaN(fa) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((mon.ProbeModel == 2) || (mon.ProbeModel == 3) ? 1 : 0)
                    {
                        case 1:
                            c = SegRegConc(mon, fa, t);
                            break;
                        default:
                            g = FaGainOf(mon);
                            switch (g <= 1.0e-12 ? 1 : 0)
                            {
                                case 1:
                                    break;
                                default:
                                    cp = FaCprime(mon, fa);
                                    den = FaDens(mon, t);
                                    switch ((double.IsNaN(cp) || double.IsNaN(den)) ? 1 : 0)
                                    {
                                        case 1:
                                            break;
                                        default:
                                            c = cp * den * (g / ModbusRegisterMap.FaSpanScale);
                                            switch ((mon.FaDOn && ((mon.FaCmode != FaModeSplit) || (fa < mon.SplitFa))) ? 1 : 0)
                                            {
                                                case 1:
                                                    c = c + mon.FaD;
                                                    break;
                                                default:
                                                    break;
                                            }
                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
            }
            return c;
        }

        /* α 为 0 时用理想气体 1/(T0+273.15)，此时 1+αΔT 等于开尔文比 T/T0。 */
        public static double FaExpAlphaOf(double t0, double alpha)
        {
            switch (t0 < 1.0 ? 1 : 0)
            {
                case 1:
                    t0 = 24.1;
                    break;
                default:
                    break;
            }
            switch (Math.Abs(alpha) < 1.0e-12 ? 1 : 0)
            {
                case 1:
                    return 1.0 / (t0 + 273.15);
                default:
                    return alpha;
            }
        }

        /* 反解 FA0：α2·ΔT·FA0² + (1+α1·ΔT+β1·ΔT²)·FA0 + (α0·ΔT+β0·ΔT²−FA) = 0。α2·ΔT 很小时退化为一次式。 */
        public static double FaQuadSolve(double fa, double t, double t0, double a0, double a1, double a2, double b0, double b1)
        {
            double dt;
            double a;
            double bb;
            double cc;
            double den;
            double disc;
            double s;
            double r1;
            double r2;
            switch ((double.IsNaN(fa) || double.IsNaN(t) || double.IsNaN(a0) || double.IsNaN(a1) || double.IsNaN(a2) || double.IsNaN(b0) || double.IsNaN(b1)) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            switch (t0 < 1.0 ? 1 : 0)
            {
                case 1:
                    t0 = 25.0;
                    break;
                default:
                    break;
            }
            dt = t - t0;
            switch (Math.Abs(dt) < 1.0e-6 ? 1 : 0)
            {
                case 1:
                    return fa;
                default:
                    break;
            }
            den = 1.0 + (a1 * dt) + (b1 * dt * dt);
            a = a2 * dt;
            bb = den;
            cc = (a0 * dt) + (b0 * dt * dt) - fa;
            switch (Math.Abs(a) < 1.0e-8 ? 1 : 0)
            {
                case 1:
                    switch (Math.Abs(den) < 1.0e-9 ? 1 : 0)
                    {
                        case 1:
                            return double.NaN;
                        default:
                            return (fa - (a0 * dt) - (b0 * dt * dt)) / den;
                    }
                default:
                    break;
            }
            disc = (bb * bb) - (4.0 * a * cc);
            switch (disc < 0.0 ? 1 : 0)
            {
                case 1:
                    switch (Math.Abs(den) < 1.0e-9 ? 1 : 0)
                    {
                        case 1:
                            return double.NaN;
                        default:
                            return (fa - (a0 * dt) - (b0 * dt * dt)) / den;
                    }
                default:
                    break;
            }
            s = Math.Sqrt(disc);
            r1 = (-bb + s) / (2.0 * a);
            r2 = (-bb - s) / (2.0 * a);
            return PickFa0(r1, r2, fa);
        }

        static double PickFa0(double r1, double r2, double fa)
        {
            int ok1;
            int ok2;
            ok1 = ((r1 > -0.05) && (r1 < 1.2)) ? 1 : 0;
            ok2 = ((r2 > -0.05) && (r2 < 1.2)) ? 1 : 0;
            switch ((ok1 != 0) && (ok2 != 0) ? 1 : 0)
            {
                case 1:
                    return (Math.Abs(r1 - fa) <= Math.Abs(r2 - fa)) ? r1 : r2;
                default:
                    break;
            }
            switch (ok1)
            {
                case 1:
                    return r1;
                default:
                    break;
            }
            switch (ok2)
            {
                case 1:
                    return r2;
                default:
                    break;
            }
            switch (double.IsNaN(r1) ? 1 : 0)
            {
                case 1:
                    return r2;
                default:
                    break;
            }
            switch (double.IsNaN(r2) ? 1 : 0)
            {
                case 1:
                    return r1;
                default:
                    return (Math.Abs(r1 - fa) <= Math.Abs(r2 - fa)) ? r1 : r2;
            }
        }

        /* 温漂试验：z=b+K·FA0，解出 FA′=(FA−bΔT)/(1+KΔT)。b 为零气斜率。 */
        public static double FaDriftPrime(double fa, double t, double t0, double k, double b)
        {
            double dt;
            double den;
            switch ((double.IsNaN(fa) || double.IsNaN(t) || double.IsNaN(k) || double.IsNaN(b)) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            switch (t0 < 1.0 ? 1 : 0)
            {
                case 1:
                    t0 = 28.0;
                    break;
                default:
                    break;
            }
            dt = t - t0;
            den = 1.0 + (k * dt);
            switch (Math.Abs(den) < 1.0e-9 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    return (fa - (b * dt)) / den;
            }
        }

        /* 新校正：FA′=FA−zΔT，C=C′(FA′)×(1+αΔT)×(满度/10000)+d。旧温补不走这里。 */
        static double FaExpConc(t_MonitorBuf mon, double fa, double t)
        {
            double t0;
            double fa2;
            double cp;
            double span;
            double alpha;
            double c;
            int low;
            t0 = mon.FaExpT0;
            switch (t0 < 1.0 ? 1 : 0)
            {
                case 1:
                    t0 = 24.1;
                    break;
                default:
                    break;
            }
            switch (double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    t = t0;
                    break;
                default:
                    break;
            }
            fa2 = fa - (mon.FaExpZ * (t - t0));
            cp = FaExpPrime(mon, fa2);
            span = mon.FaExpSpan;
            switch (span < 1.0 ? 1 : 0)
            {
                case 1:
                    span = ModbusRegisterMap.FaSpanScale;
                    break;
                default:
                    break;
            }
            alpha = FaExpAlphaOf(t0, mon.FaExpAlpha);
            switch (double.IsNaN(cp) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            c = cp * (1.0 + (alpha * (t - t0))) * (span / ModbusRegisterMap.FaSpanScale);
            low = FaExpLow(mon, fa2) ? 1 : 0;
            switch ((low != 0) && mon.FaDOn ? 1 : 0)
            {
                case 1:
                    c = c + mon.FaD;
                    break;
                default:
                    break;
            }
            return c;
        }

        static bool FaExpLow(t_MonitorBuf mon, double fa)
        {
            double edge;
            int seg;
            edge = mon.SplitFa;
            seg = 0;
            switch ((mon.ProbeModel >= 2) || (mon.FaCmode == FaModeSplit) ? 1 : 0)
            {
                case 1:
                    seg = 1;
                    break;
                default:
                    break;
            }
            switch (seg)
            {
                case 1:
                    switch (edge < 1.0e-6 ? 1 : 0)
                    {
                        case 1:
                            edge = 0.202228;
                            break;
                        default:
                            break;
                    }
                    return fa < edge;
                default:
                    return true;
            }
        }

        static double FaExpPrime(t_MonitorBuf mon, double fa)
        {
            int phys;
            switch (FaExpLow(mon, fa) ? 1 : 0)
            {
                case 1:
                    switch (mon.ProbeModel >= 2 ? 1 : 0)
                    {
                        case 1:
                            return SegLowPrime(mon, fa);
                        default:
                            switch (mon.FaCmode == FaModeSplit ? 1 : 0)
                            {
                                case 1:
                                    return SplitPrime(mon, fa);
                                default:
                                    break;
                            }
                            break;
                    }
                    break;
                default:
                    switch (mon.ProbeModel >= 2 ? 1 : 0)
                    {
                        case 1:
                            return SegHighPrime(mon, fa);
                        default:
                            return InvPrime(fa, mon.SplitHiSpan, mon.SplitHiB, mon.SplitHiC);
                    }
            }
            phys = (mon.FaCmode == FaModePhys) ? 1 : 0;
            return PrimeOne(mon, fa, phys);
        }

        static double SegLowPrime(t_MonitorBuf mon, double fa)
        {
            switch (mon.ProbeModel >= 2 ? 1 : 0)
            {
                case 1:
                    return InvPrime(fa, InvLoSpan, InvLoB, InvLoC);
                default:
                    return InvPrime(fa, mon.RegInvSpanLo, mon.RegInvBLo, mon.RegInvCLo);
            }
        }

        static double SegHighPrime(t_MonitorBuf mon, double fa)
        {
            switch (mon.ProbeModel >= 2 ? 1 : 0)
            {
                case 1:
                    return InvPrime(fa, InvHiSpan, InvHiB, InvHiC);
                default:
                    return InvPrime(fa, mon.RegInvSpanHi, mon.RegInvBHi, mon.RegInvCHi);
            }
        }

        public static double SegSideCore(t_MonitorBuf mon, double fa, double t, int high)
        {
            double den;
            double g;
            double p;
            switch (mon == null ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            den = FaDens(mon, t);
            switch (double.IsNaN(den) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            switch (high)
            {
                case 1:
                    g = (mon.RegGainHi > 1.0e-12) ? mon.RegGainHi : ModbusRegisterMap.FaSpanScale;
                    p = SegHighPrime(mon, fa);
                    break;
                default:
                    g = (mon.RegGainLo > 1.0e-12) ? mon.RegGainLo : ModbusRegisterMap.FaSpanScale;
                    p = SegLowPrime(mon, fa);
                    break;
            }
            switch (double.IsNaN(p) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    return p * den * (g / ModbusRegisterMap.FaSpanScale);
            }
        }

        static double SegRegConc(t_MonitorBuf mon, double fa, double t)
        {
            double den;
            double glo;
            double ghi;
            double low;
            double high;
            double ppm;
            double th;
            int side;
            den = FaDens(mon, t);
            glo = (mon.RegGainLo > 1.0e-12) ? mon.RegGainLo : ModbusRegisterMap.FaSpanScale;
            ghi = (mon.RegGainHi > 1.0e-12) ? mon.RegGainHi : ModbusRegisterMap.FaSpanScale;
            th = (mon.ProbeModel >= 2) ? InvSplitPpm : ((mon.RegSegPpm > 0.0) ? mon.RegSegPpm : 100.0);
            switch ((mon.ProbeModel >= 2) ? 1 : 0)
            {
                case 1:
                    return InvSegConc(mon, fa, out side);
                default:
                    break;
            }
            switch (double.IsNaN(den) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            low = SegLowPrime(mon, fa);
            ppm = double.IsNaN(low) ? double.NaN : (low * den * (glo / ModbusRegisterMap.FaSpanScale));
            switch ((!double.IsNaN(ppm) && (ppm < th)) ? 1 : 0)
            {
                case 1:
                    switch (mon.FaDOn ? 1 : 0)
                    {
                        case 1:
                            ppm = ppm + mon.FaD;
                            break;
                        default:
                            break;
                    }
                    return ppm;
                default:
                    high = SegHighPrime(mon, fa);
                    switch (double.IsNaN(high) ? 1 : 0)
                    {
                        case 1:
                            return double.NaN;
                        default:
                            return (high * den * (ghi / ModbusRegisterMap.FaSpanScale)) + mon.RegHiZero;
                    }
            }
        }

        static double SegRegPrime(t_MonitorBuf mon, double fa, double t)
        {
            double den;
            double glo;
            double low;
            double ppm;
            double th;
            den = FaDens(mon, t);
            glo = (mon.RegGainLo > 1.0e-12) ? mon.RegGainLo : ModbusRegisterMap.FaSpanScale;
            th = (mon.ProbeModel >= 2) ? InvSplitPpm : ((mon.RegSegPpm > 0.0) ? mon.RegSegPpm : 100.0);
            low = SegLowPrime(mon, fa);
            ppm = (double.IsNaN(low) || double.IsNaN(den))
                ? double.NaN
                : (low * den * (glo / ModbusRegisterMap.FaSpanScale));
            switch ((!double.IsNaN(ppm) && (ppm < th)) ? 1 : 0)
            {
                case 1:
                    return low;
                default:
                    return SegHighPrime(mon, fa);
            }
        }

        /* 低段：rank=1/2/3 对应 c·x、b·x²+c·x、a·x³+b·x²+c·x。x 已减去 FA0。 */
        /* 零气 FA = b + z·T。z 为每摄氏度的 FA。点数不足或温度挤在一起时返回 0。 */
        public static int FitExpZ(double[] temp, double[] fa, int n, out double z, out double rmse, out string msg)
        {
            double sumT;
            double sumF;
            double sumTT;
            double sumTF;
            double b;
            double den;
            double tMin;
            double tMax;
            double e;
            int i;
            int m;
            z = 0.0;
            rmse = double.NaN;
            msg = "";
            sumT = 0.0;
            sumF = 0.0;
            sumTT = 0.0;
            sumTF = 0.0;
            tMin = 0.0;
            tMax = 0.0;
            m = 0;
            switch (((temp == null) || (fa == null) || (n < 2)) ? 1 : 0)
            {
                case 1:
                    msg = "零气至少两个温度";
                    return 0;
                default:
                    break;
            }
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(temp[i]) || double.IsNaN(fa[i])) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        switch (m)
                        {
                            case 0:
                                tMin = temp[i];
                                tMax = temp[i];
                                break;
                            default:
                                tMin = (temp[i] < tMin) ? temp[i] : tMin;
                                tMax = (temp[i] > tMax) ? temp[i] : tMax;
                                break;
                        }
                        sumT += temp[i];
                        sumF += fa[i];
                        sumTT += temp[i] * temp[i];
                        sumTF += temp[i] * fa[i];
                        m += 1;
                        break;
                }
            }
            switch (m < 2 ? 1 : 0)
            {
                case 1:
                    msg = "零气至少两个温度";
                    return 0;
                default:
                    break;
            }
            switch ((tMax - tMin) < 1.0 ? 1 : 0)
            {
                case 1:
                    msg = "零气温度只差 "
                        + (tMax - tMin).ToString("F2", CultureInfo.InvariantCulture)
                        + "℃，至少要拉开 1℃";
                    return 0;
                default:
                    break;
            }
            den = (m * sumTT) - (sumT * sumT);
            switch (Math.Abs(den) < 1.0e-9 ? 1 : 0)
            {
                case 1:
                    msg = "零气温度没有拉开";
                    return 0;
                default:
                    break;
            }
            z = ((m * sumTF) - (sumT * sumF)) / den;
            b = (sumF - (z * sumT)) / m;
            e = 0.0;
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(temp[i]) || double.IsNaN(fa[i])) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        e += (fa[i] - (b + (z * temp[i]))) * (fa[i] - (b + (z * temp[i])));
                        break;
                }
            }
            rmse = Math.Sqrt(e / m);
            msg = "z=" + z.ToString("G6", CultureInfo.InvariantCulture)
                + " /℃  点=" + m.ToString(CultureInfo.InvariantCulture)
                + "  " + tMin.ToString("F1", CultureInfo.InvariantCulture)
                + "~" + tMax.ToString("F1", CultureInfo.InvariantCulture) + "℃"
                + "  FA残差=" + rmse.ToString("G4", CultureInfo.InvariantCulture);
            switch (m < 3 ? 1 : 0)
            {
                case 1:
                    msg += "。两点定斜率，还看不出 z 是否恒定";
                    break;
                default:
                    break;
            }
            return 1;
        }

        /* 按 FA 排序，去掉两端约 20%，平均中间 60%～80%。温度用同一批下标。 */
        public static int TrimPair(double[] fa, double[] temp, int n,
            out double faMean, out double tMean, out int kept)
        {
            int[] ord;
            int i;
            int j;
            int tmp;
            int drop;
            int lo;
            int hi;
            double sf;
            double st;
            faMean = double.NaN;
            tMean = double.NaN;
            kept = 0;
            switch (((fa == null) || (temp == null) || (n < 5)) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            ord = new int[n];
            for (i = 0; i < n; i++)
            {
                ord[i] = i;
            }
            for (i = 0; i < n; i++)
            {
                for (j = i + 1; j < n; j++)
                {
                    switch (fa[ord[j]] < fa[ord[i]] ? 1 : 0)
                    {
                        case 1:
                            tmp = ord[i];
                            ord[i] = ord[j];
                            ord[j] = tmp;
                            break;
                        default:
                            break;
                    }
                }
            }
            drop = (int)Math.Round(n * 0.2);
            switch (drop < 1 ? 1 : 0)
            {
                case 1:
                    drop = 1;
                    break;
                default:
                    break;
            }
            while ((drop > 0) && ((n - (2 * drop)) < (int)Math.Ceiling(n * 0.6)))
            {
                drop -= 1;
            }
            while (((n - (2 * drop)) > (int)Math.Floor(n * 0.8)) && ((drop + 1) < (n / 2)))
            {
                drop += 1;
            }
            lo = drop;
            hi = n - drop;
            kept = hi - lo;
            switch (kept < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            sf = 0.0;
            st = 0.0;
            for (i = lo; i < hi; i++)
            {
                sf += fa[ord[i]];
                st += temp[ord[i]];
            }
            faMean = sf / kept;
            tMean = st / kept;
            return 1;
        }

        /* 已知 z。y = 标气 / (C′(FA′)×满度/10000) = 1+αΔT。100～400 ppm 权重大。 */
        public static int FitExpAlpha(t_MonitorBuf mon, double[] gas, double[] temp, double[] fa, int n,
            out double alpha, out string msg)
        {
            double t0;
            double z;
            double span;
            double dt;
            double fa2;
            double cp;
            double numer;
            double y;
            double w;
            double sw;
            double swd;
            double swy;
            double rel;
            double gMin;
            double gMax;
            double tMin;
            double tMax;
            double midSpan;
            int used;
            int i;
            int m;
            int k;
            int groups;
            int low;
            alpha = 0.0;
            msg = "";
            used = 0;
            sw = 0.0;
            swd = 0.0;
            swy = 0.0;
            tMin = 0.0;
            tMax = 0.0;
            midSpan = 0.0;
            switch ((mon == null) || (gas == null) || (temp == null) || (fa == null) || (n < 2) ? 1 : 0)
            {
                case 1:
                    msg = "浓度档至少两个温度";
                    return 0;
                default:
                    break;
            }
            t0 = mon.FaExpT0;
            switch (t0 < 1.0 ? 1 : 0)
            {
                case 1:
                    t0 = 24.1;
                    break;
                default:
                    break;
            }
            z = mon.FaExpZ;
            span = mon.FaExpSpan;
            switch (span < 1.0 ? 1 : 0)
            {
                case 1:
                    span = ModbusRegisterMap.FaSpanScale;
                    break;
                default:
                    break;
            }
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(gas[i]) || double.IsNaN(temp[i]) || double.IsNaN(fa[i]) || (gas[i] <= 0.05)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        dt = temp[i] - t0;
                        fa2 = fa[i] - (z * dt);
                        cp = FaExpPrime(mon, fa2);
                        numer = gas[i];
                        low = (FaExpLow(mon, fa2) && mon.FaDOn) ? 1 : 0;
                        switch (low)
                        {
                            case 1:
                                numer = gas[i] - mon.FaD;
                                break;
                            default:
                                break;
                        }
                        switch ((double.IsNaN(cp) || (Math.Abs(cp) < 1.0e-6) || (numer <= 0.0)) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                y = numer / (cp * (span / ModbusRegisterMap.FaSpanScale));
                                w = ((gas[i] >= 100.0) && (gas[i] <= 400.0)) ? 1.0 : 0.15;
                                switch (used)
                                {
                                    case 0:
                                        tMin = temp[i];
                                        tMax = temp[i];
                                        break;
                                    default:
                                        tMin = (temp[i] < tMin) ? temp[i] : tMin;
                                        tMax = (temp[i] > tMax) ? temp[i] : tMax;
                                        break;
                                }
                                sw += w;
                                swd += w * dt * dt;
                                swy += w * (y - 1.0) * dt;
                                used += 1;
                                break;
                        }
                        break;
                }
            }
            switch ((used < 2) || ((tMax - tMin) < 1.0) || (swd < 1.0e-6) ? 1 : 0)
            {
                case 1:
                    msg = "浓度档至少两个温度，温差要大于 1℃";
                    return 0;
                default:
                    break;
            }
            alpha = swy / swd;
            gMin = 0.0;
            gMax = 0.0;
            groups = 0;
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(gas[i]) || (gas[i] <= 0.05)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        k = 1;
                        for (m = 0; m < i; m++)
                        {
                            switch ((!double.IsNaN(gas[m]) && (Math.Abs(gas[m] - gas[i]) < 0.5)) ? 1 : 0)
                            {
                                case 1:
                                    k = 0;
                                    break;
                                default:
                                    break;
                            }
                        }
                        switch (k)
                        {
                            case 0:
                                break;
                            default:
                                rel = GroupRel(mon, gas, temp, fa, n, gas[i], t0, z, span, alpha);
                                switch (double.IsNaN(rel) ? 1 : 0)
                                {
                                    case 1:
                                        break;
                                    default:
                                        switch (groups)
                                        {
                                            case 0:
                                                gMin = rel;
                                                gMax = rel;
                                                break;
                                            default:
                                                gMin = (rel < gMin) ? rel : gMin;
                                                gMax = (rel > gMax) ? rel : gMax;
                                                break;
                                        }
                                        groups += 1;
                                        break;
                                }
                                break;
                        }
                        break;
                }
            }
            midSpan = 0.0;
            for (i = 0; i < n; i++)
            {
                switch (((gas[i] >= 100.0) && (gas[i] <= 400.0)) ? 1 : 0)
                {
                    case 1:
                        midSpan = (Math.Abs(temp[i] - t0) > midSpan) ? Math.Abs(temp[i] - t0) : midSpan;
                        break;
                    default:
                        break;
                }
            }
            msg = "α=" + alpha.ToString("G6", CultureInfo.InvariantCulture)
                + " /℃  点=" + used.ToString(CultureInfo.InvariantCulture)
                + "  " + tMin.ToString("F1", CultureInfo.InvariantCulture)
                + "~" + tMax.ToString("F1", CultureInfo.InvariantCulture) + "℃";
            switch (midSpan < 0.5 ? 1 : 0)
            {
                case 1:
                    msg += "。100～400 ppm 温差不足，本次含核对档";
                    break;
                default:
                    break;
            }
            switch ((groups >= 2) && ((gMax - gMin) > 0.03) ? 1 : 0)
            {
                case 1:
                    msg += "。各组相对偏差差 "
                        + ((gMax - gMin) * 100.0).ToString("F1", CultureInfo.InvariantCulture)
                        + "%，曲线形状可能随温度变了，需要在另一个温度重拟合 C′";
                    break;
                default:
                    break;
            }
            return 1;
        }

        static double GroupRel(t_MonitorBuf mon, double[] gas, double[] temp, double[] fa, int n,
            double g0, double t0, double z, double span, double alpha)
        {
            double sum;
            double dt;
            double fa2;
            double cp;
            double pred;
            double numer;
            int i;
            int c;
            int low;
            sum = 0.0;
            c = 0;
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(gas[i]) || (Math.Abs(gas[i] - g0) >= 0.5) || (gas[i] <= 0.05)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        dt = temp[i] - t0;
                        fa2 = fa[i] - (z * dt);
                        cp = FaExpPrime(mon, fa2);
                        numer = gas[i];
                        low = (FaExpLow(mon, fa2) && mon.FaDOn) ? 1 : 0;
                        switch (low)
                        {
                            case 1:
                                numer = gas[i] - mon.FaD;
                                break;
                            default:
                                break;
                        }
                        switch ((double.IsNaN(cp) || (Math.Abs(cp) < 1.0e-6) || (gas[i] <= 0.0)) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                pred = cp * (1.0 + (alpha * dt)) * (span / ModbusRegisterMap.FaSpanScale);
                                switch (low)
                                {
                                    case 1:
                                        pred += mon.FaD;
                                        break;
                                    default:
                                        break;
                                }
                                sum += (pred - gas[i]) / gas[i];
                                c += 1;
                                break;
                        }
                        break;
                }
            }
            switch (c < 1 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    return sum / c;
            }
        }

        public static t_FaFitAns FitSplitPoly(double[] x, double[] y, double[] w, int n, int rank)
        {
            t_FaFitAns ans;
            double[,] ata;
            double[] atb;
            double[] coef;
            double[] col;
            double ww;
            double pwr;
            double pred;
            double se;
            int i;
            int j;
            int k;
            int m;
            ans = new t_FaFitAns();
            rank = (rank < 1) ? 1 : rank;
            rank = (rank > 3) ? 3 : rank;
            m = 0;
            switch (((x == null) || (y == null) || (n < 1)) ? 1 : 0)
            {
                case 1:
                    ans.Msg = "低段没有采点";
                    return ans;
                default:
                    break;
            }
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(x[i]) || double.IsNaN(y[i]) || (Math.Abs(x[i]) < 1.0e-9)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        m += 1;
                        break;
                }
            }
            ans.N = m;
            switch (m < rank ? 1 : 0)
            {
                case 1:
                    ans.Msg = "低段要 " + rank.ToString(CultureInfo.InvariantCulture) + " 档才能用这个阶数";
                    return ans;
                default:
                    break;
            }
            ata = new double[rank, rank];
            atb = new double[rank];
            col = new double[rank];
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(x[i]) || double.IsNaN(y[i]) || (Math.Abs(x[i]) < 1.0e-9)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        ww = ((w == null) || (i >= w.Length) || (w[i] <= 0.0)) ? 1.0 : w[i];
                        pwr = x[i];
                        for (k = 0; k < rank; k++)
                        {
                            col[k] = pwr;
                            pwr *= x[i];
                        }
                        for (j = 0; j < rank; j++)
                        {
                            atb[j] += ww * col[j] * y[i];
                            for (k = 0; k < rank; k++)
                            {
                                ata[j, k] += ww * col[j] * col[k];
                            }
                        }
                        break;
                }
            }
            coef = new double[rank];
            switch (SolveN(ata, atb, coef, rank))
            {
                case 0:
                    ans.Msg = "低段方程无解";
                    return ans;
                default:
                    break;
            }
            ans.C = coef[0];
            ans.B = (rank > 1) ? coef[1] : 0.0;
            ans.A = (rank > 2) ? coef[2] : 0.0;
            ans.Rank = rank;
            se = 0.0;
            m = 0;
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(x[i]) || double.IsNaN(y[i]) || (Math.Abs(x[i]) < 1.0e-9)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        pred = PolyPrime(x[i], ans.A, ans.B, ans.C);
                        se += (y[i] - pred) * (y[i] - pred);
                        m += 1;
                        break;
                }
            }
            ans.Ok = 1;
            ans.Rmse = (m > 0) ? Math.Sqrt(se / m) : 0.0;
            ans.Msg = "低段 " + rank.ToString(CultureInfo.InvariantCulture)
                + " 次  n=" + m.ToString(CultureInfo.InvariantCulture)
                + " RMSE " + ans.Rmse.ToString("F3", CultureInfo.InvariantCulture);
            return ans;
        }

        /* 高段反演。spanFree=0 时 span 锁定。结果 A=物理b，B=物理c，C=SPAN。 */
        public static t_FaFitAns FitSplitInv(double[] fa, double[] y, double[] w, int n, double span, int spanFree)
        {
            return FitSplitInv(fa, y, w, n, span, spanFree, 0.2);
        }

        /* 高段反演。spanFree=0 时 span 锁定。spanPad 是自由 Span 相对最大 FA 的上限余量。结果 A=物理b，B=物理c，C=SPAN。 */
        public static t_FaFitAns FitSplitInv(double[] fa, double[] y, double[] w, int n, double span, int spanFree,
            double spanPad)
        {
            t_FaFitAns ans;
            double maxFa;
            double s0;
            double s1;
            double s;
            double p;
            double k;
            double step;
            double bestRm;
            double bestK;
            double bestP;
            double bestS;
            double rm;
            int i;
            ans = new t_FaFitAns();
            maxFa = 0.0;
            spanPad = (spanPad < 0.2) ? 0.2 : spanPad;
            switch (((fa == null) || (y == null) || (n < 2)) ? 1 : 0)
            {
                case 1:
                    ans.Msg = "高段至少两档";
                    return ans;
                default:
                    break;
            }
            for (i = 0; i < n; i++)
            {
                switch ((!double.IsNaN(fa[i]) && (fa[i] > maxFa)) ? 1 : 0)
                {
                    case 1:
                        maxFa = fa[i];
                        break;
                    default:
                        break;
                }
            }
            switch (spanFree)
            {
                case 1:
                    s0 = maxFa * 1.02;
                    s1 = maxFa + spanPad;
                    step = 0.002;
                    break;
                default:
                    switch (span <= maxFa + 1.0e-6 ? 1 : 0)
                    {
                        case 1:
                            ans.Msg = "SPAN 须高于高段最大 FA "
                                + maxFa.ToString("G5", CultureInfo.InvariantCulture);
                            return ans;
                        default:
                            break;
                    }
                    s0 = span;
                    s1 = span;
                    step = 1.0;
                    break;
            }
            bestRm = 1.0e99;
            bestK = 0.0;
            bestP = 1.0;
            bestS = span;
            s = s0;
            while (s <= s1 + 1.0e-9)
            {
                p = 0.5;
                while (p <= 3.0001)
                {
                    rm = InvRmse(fa, y, w, n, s, p, out k);
                    switch ((rm < bestRm) ? 1 : 0)
                    {
                        case 1:
                            bestRm = rm;
                            bestK = k;
                            bestP = p;
                            bestS = s;
                            break;
                        default:
                            break;
                    }
                    p += 0.02;
                }
                s += step;
            }
            switch ((bestK <= 1.0e-12) || (bestRm > 1.0e90) ? 1 : 0)
            {
                case 1:
                    ans.Msg = "高段反演无解";
                    return ans;
                default:
                    break;
            }
            switch (((bestP <= 0.51) || (bestP >= 2.99)
                || ((spanFree != 0) && (bestS <= (s0 + 0.001)))) ? 1 : 0)
            {
                case 1:
                    ans.Ok = 0;
                    ans.Msg = "拟合停在搜索边上，没有填入。c 顶在 2 或 0.333，或 Span 贴着本段最大 FA。请改分界或补中间档后再拟合。";
                    return ans;
                default:
                    break;
            }
            ans.Ok = 1;
            ans.A = Math.Pow(bestK, -1.0 / bestP);
            ans.B = 1.0 / bestP;
            ans.C = bestS;
            ans.Rmse = bestRm;
            ans.N = n;
            ans.Msg = "高段反演 n=" + n.ToString(CultureInfo.InvariantCulture)
                + " RMSE " + bestRm.ToString("F3", CultureInfo.InvariantCulture)
                + " SPAN " + bestS.ToString("G5", CultureInfo.InvariantCulture);
            switch (((spanFree != 0) && (bestS >= (s1 - 0.003))) ? 1 : 0)
            {
                case 1:
                    ans.Msg = ans.Msg + " Span 已到最大 FA+"
                        + spanPad.ToString("G4", CultureInfo.InvariantCulture) + "。";
                    break;
                default:
                    break;
            }
            return ans;
        }

        static double InvRmse(double[] fa, double[] y, double[] w, int n, double span, double pwr, out double k)
        {
            double sxx;
            double sxy;
            double x;
            double z;
            double pred;
            double se;
            double ww;
            int i;
            int m;
            sxx = 0.0;
            sxy = 0.0;
            k = 0.0;
            m = 0;
            for (i = 0; i < n; i++)
            {
                z = 1.0 - (fa[i] / span);
                switch (z <= 1.0e-9 ? 1 : 0)
                {
                    case 1:
                        k = 0.0;
                        return 1.0e99;
                    default:
                        x = Math.Pow(-Math.Log(z), pwr);
                        ww = ((w == null) || (w[i] <= 0.0)) ? 1.0 : w[i];
                        sxx += ww * x * x;
                        sxy += ww * x * y[i];
                        m += 1;
                        break;
                }
            }
            switch (sxx < 1.0e-18 ? 1 : 0)
            {
                case 1:
                    return 1.0e99;
                default:
                    k = sxy / sxx;
                    break;
            }
            se = 0.0;
            for (i = 0; i < n; i++)
            {
                z = 1.0 - (fa[i] / span);
                x = Math.Pow(-Math.Log(z), pwr);
                pred = k * x;
                se += (y[i] - pred) * (y[i] - pred);
            }
            return (m > 0) ? Math.Sqrt(se / m) : 1.0e99;
        }

        static int SolveN(double[,] a, double[] b, double[] x, int n)
        {
            double[,] m;
            int c;
            int r;
            int p;
            int k;
            double max;
            double t;
            double f;
            double div;
            m = new double[n, n + 1];
            for (r = 0; r < n; r++)
            {
                for (c = 0; c < n; c++)
                {
                    m[r, c] = a[r, c];
                }
                m[r, n] = b[r];
            }
            for (c = 0; c < n; c++)
            {
                p = c;
                max = Math.Abs(m[c, c]);
                for (r = c + 1; r < n; r++)
                {
                    t = Math.Abs(m[r, c]);
                    switch (t > max ? 1 : 0)
                    {
                        case 1:
                            max = t;
                            p = r;
                            break;
                        default:
                            break;
                    }
                }
                switch (max < 1.0e-18 ? 1 : 0)
                {
                    case 1:
                        return 0;
                    default:
                        break;
                }
                for (k = c; k <= n; k++)
                {
                    t = m[c, k];
                    m[c, k] = m[p, k];
                    m[p, k] = t;
                }
                div = m[c, c];
                for (k = c; k <= n; k++)
                {
                    m[c, k] /= div;
                }
                for (r = 0; r < n; r++)
                {
                    switch (r == c ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            f = m[r, c];
                            for (k = c; k <= n; k++)
                            {
                                m[r, k] -= f * m[c, k];
                            }
                            break;
                    }
                }
            }
            for (r = 0; r < n; r++)
            {
                x[r] = m[r, n];
            }
            return 1;
        }

        /* C′=a FA³+b FA²+c FA，过原点。1 点定 c，2 点定 b/c，≥3 点定 a/b/c。y 为去掉密度后的浓度。 */
        public static t_FaFitAns FitFaPoly(double[] x, double[] y, int n)
        {
            t_FaFitAns a;
            double[] xx;
            double[] yy;
            double s2;
            double s3;
            double s4;
            double s5;
            double s6;
            double sy1;
            double sy2;
            double sy3;
            double den;
            double se;
            double pred;
            double u;
            double[] g;
            double[,] m;
            int i;
            int mN;
            int ok;
            a = new t_FaFitAns();
            mN = 0;
            switch (((x == null) || (y == null) || (n <= 0)) ? 1 : 0)
            {
                case 1:
                    a.Msg = "没有采点";
                    return a;
                default:
                    break;
            }
            n = (n > x.Length) ? x.Length : n;
            n = (n > y.Length) ? y.Length : n;
            xx = new double[n];
            yy = new double[n];
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(x[i]) || double.IsNaN(y[i]) || (Math.Abs(x[i]) < 1.0e-9)
                    || (y[i] <= 0.0)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        xx[mN] = x[i];
                        yy[mN] = y[i];
                        mN += 1;
                        break;
                }
            }
            a.N = mN;
            switch (mN < 1 ? 1 : 0)
            {
                case 1:
                    a.Msg = "至少通一档非零标气并采点";
                    return a;
                default:
                    break;
            }
            s2 = 0.0;
            s3 = 0.0;
            s4 = 0.0;
            s5 = 0.0;
            s6 = 0.0;
            sy1 = 0.0;
            sy2 = 0.0;
            sy3 = 0.0;
            for (i = 0; i < mN; i++)
            {
                u = xx[i];
                s2 += u * u;
                s3 += u * u * u;
                s4 += u * u * u * u;
                s5 += u * u * u * u * u;
                s6 += u * u * u * u * u * u;
                sy1 += u * yy[i];
                sy2 += u * u * yy[i];
                sy3 += u * u * u * yy[i];
            }
            g = new double[3];
            ok = 0;
            switch (mN >= 3 ? 1 : 0)
            {
                case 1:
                    m = new double[3, 4];
                    m[0, 0] = s6;
                    m[0, 1] = s5;
                    m[0, 2] = s4;
                    m[0, 3] = sy3;
                    m[1, 0] = s5;
                    m[1, 1] = s4;
                    m[1, 2] = s3;
                    m[1, 3] = sy2;
                    m[2, 0] = s4;
                    m[2, 1] = s3;
                    m[2, 2] = s2;
                    m[2, 3] = sy1;
                    ok = Gauss3(m, g);
                    switch (ok)
                    {
                        case 1:
                            a.Rank = 3;
                            a.A = g[0];
                            a.B = g[1];
                            a.C = g[2];
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch ((ok == 0) && (mN >= 2) ? 1 : 0)
            {
                case 1:
                    den = (s4 * s2) - (s3 * s3);
                    switch (Math.Abs(den) < 1.0e-30 ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            ok = 1;
                            a.Rank = 2;
                            a.A = 0.0;
                            a.B = ((sy2 * s2) - (sy1 * s3)) / den;
                            a.C = ((s4 * sy1) - (s3 * sy2)) / den;
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (ok)
            {
                case 1:
                    break;
                default:
                    ok = 1;
                    a.Rank = 1;
                    a.A = 0.0;
                    a.B = 0.0;
                    a.C = sy1 / s2;
                    break;
            }
            se = 0.0;
            for (i = 0; i < mN; i++)
            {
                u = xx[i];
                pred = ((((a.A * u) + a.B) * u) + a.C) * u;
                se += (yy[i] - pred) * (yy[i] - pred);
            }
            a.Ok = 1;
            a.Rmse = Math.Sqrt(se / mN);
            a.Msg = ((a.Rank == 3) ? "三次" : ((a.Rank == 2) ? "二次" : "一次"))
                + " n=" + mN.ToString(CultureInfo.InvariantCulture)
                + " RMSE " + a.Rmse.ToString("F3", CultureInfo.InvariantCulture) + " ppm";
            return a;
        }

        private static int Gauss3(double[,] m, double[] x)
        {
            int c;
            int r;
            int p;
            int k;
            int ok;
            double max;
            double t;
            double f;
            ok = 1;
            for (c = 0; c < 3; c++)
            {
                switch (ok)
                {
                    case 0:
                        break;
                    default:
                        p = c;
                        max = Math.Abs(m[c, c]);
                        for (r = c + 1; r < 3; r++)
                        {
                            t = Math.Abs(m[r, c]);
                            switch (t > max ? 1 : 0)
                            {
                                case 1:
                                    max = t;
                                    p = r;
                                    break;
                                default:
                                    break;
                            }
                        }
                        switch (max < 1.0e-18 ? 1 : 0)
                        {
                            case 1:
                                ok = 0;
                                break;
                            default:
                                switch (p != c ? 1 : 0)
                                {
                                    case 1:
                                        for (k = c; k < 4; k++)
                                        {
                                            t = m[c, k];
                                            m[c, k] = m[p, k];
                                            m[p, k] = t;
                                        }
                                        break;
                                    default:
                                        break;
                                }
                                for (r = c + 1; r < 3; r++)
                                {
                                    f = m[r, c] / m[c, c];
                                    for (k = c; k < 4; k++)
                                    {
                                        m[r, k] -= f * m[c, k];
                                    }
                                }
                                break;
                        }
                        break;
                }
            }
            switch (ok)
            {
                case 1:
                    switch (((Math.Abs(m[0, 0]) < 1.0e-18) || (Math.Abs(m[1, 1]) < 1.0e-18)
                        || (Math.Abs(m[2, 2]) < 1.0e-18)) ? 1 : 0)
                    {
                        case 1:
                            ok = 0;
                            x[0] = 0.0;
                            x[1] = 0.0;
                            x[2] = 0.0;
                            break;
                        default:
                            x[2] = m[2, 3] / m[2, 2];
                            x[1] = (m[1, 3] - (m[1, 2] * x[2])) / m[1, 1];
                            x[0] = (m[0, 3] - (m[0, 2] * x[2]) - (m[0, 1] * x[1])) / m[0, 0];
                            break;
                    }
                    break;
                default:
                    x[0] = 0.0;
                    x[1] = 0.0;
                    x[2] = 0.0;
                    break;
            }
            return ok;
        }

        public static void FaEval(short x, short y, double rZero, t_MonitorBuf mon, double t,
            out double ratio, out double fa, out double c)
        {
            FaEvalD((double)x, (double)y, rZero, mon, t, out ratio, out fa, out c);
        }

        public static void FaEvalD(double x, double y, double rZero, t_MonitorBuf mon, double t,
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
                            c = FaConc(mon, fa, t);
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
            int side;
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
                    break;
                default:
                    TempCorr.AmpEval(mon.ChMode, mon.PendingPa0, t, mon.ChT0,
                        mon.Pa0Y0, mon.Pa0K1, mon.Pa0K2, out yHat, out yStar);
                    TempCorr.AmpEval(mon.ChMode, mon.PendingPa1, t, mon.ChT0,
                        mon.Pa1X0, mon.Pa1K1, mon.Pa1K2, out xHat, out xStar);
                    FaEvalD(xStar, yStar, mon.FaRZero, mon, t, out ratio, out fa, out c);
                    NormToConc(mon, fa, t, out mon.PendingFa0, out c, out side);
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
                    short? flag;
                    short? filt;
                    flag = OptRead(proto, ModbusRegisterMap.FlagAddr);
                    filt = OptRead(proto, ModbusRegisterMap.ConcFiltAddr);
                    switch (flag.HasValue ? 1 : 0)
                    {
                        case 1:
                            _state.Probe.Flag = (ushort)flag.Value;
                            _state.Probe.Text = ProbeReg.Pr_Flag(_state.Probe.Flag);
                            _state.Probe.At = now;
                            break;
                        default:
                            break;
                    }
                    switch (filt.HasValue ? 1 : 0)
                    {
                        case 1:
                            _state.Probe.FiltMode = ProbeReg.Pr_FiltMode(filt.Value);
                            break;
                        default:
                            break;
                    }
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

        /* 无线标定帧写入监控缓存。浓度已是探头输出，不再做上位机温补滤波。 */
        public static void ApplyCalSample(t_AppState state, double concentration, double temperature,
            short concRaw, short tempRaw, short? ptcRaw, double? tecTemp, bool ampOk, short ampX, short ampY)
        {
            DateTime now;
            double ratio;
            double fa;
            double fac;
            t_MonitorBuf mon;
            if (state == null)
            {
                return;
            }
            lock (state.DataLock)
            {
                mon = state.Monitor;
                now = DateTime.Now;
                mon.TimeStamps.Add(now);
                mon.Concentration.Add(concentration);
                mon.Temperature.Add(temperature);
                mon.CorrectedConc.Add(concentration);
                mon.ConcRaw.Add(concRaw);
                mon.TempRaw.Add(tempRaw);
                mon.LastTemperature = temperature;
                mon.PendingConc = concentration;
                mon.PendingTemp = temperature;
                mon.PendingConcRaw = concRaw;
                mon.PendingTempRaw = tempRaw;
                switch (ampOk ? 1 : 0)
                {
                    case 1:
                        FaEval(ampX, ampY, mon.FaRZero, mon, temperature, out ratio, out fa, out fac);
                        mon.PendingPa0 = ampY;
                        mon.PendingPa1 = ampX;
                        break;
                    default:
                        ratio = double.NaN;
                        fa = double.NaN;
                        fac = double.NaN;
                        mon.PendingPa0 = double.NaN;
                        mon.PendingPa1 = double.NaN;
                        break;
                }
                mon.Pa0.Add(mon.PendingPa0);
                mon.Pa1.Add(mon.PendingPa1);
                mon.Ratio.Add(ratio);
                mon.Fa.Add(fa);
                mon.FaC.Add(fac);
                mon.PendingRatio = ratio;
                mon.PendingFa = fa;
                mon.PendingFaC = fac;
                PushCh(mon, temperature);
                switch (ptcRaw.HasValue ? 1 : 0)
                {
                    case 1:
                        mon.PendingPtcRaw = ptcRaw.Value;
                        mon.HasPendingPtc = true;
                        break;
                    default:
                        mon.HasPendingPtc = false;
                        break;
                }
                PadTec(mon);
                switch ((tecTemp.HasValue && !double.IsNaN(tecTemp.Value)) ? 1 : 0)
                {
                    case 1:
                        mon.PendingTecTemp = tecTemp.Value;
                        mon.HasPendingTec = true;
                        mon.TecTemp.Add(tecTemp.Value);
                        break;
                    default:
                        mon.PendingTecTemp = double.NaN;
                        mon.HasPendingTec = false;
                        mon.TecTemp.Add(double.NaN);
                        break;
                }
                switch (ptcRaw.HasValue ? 1 : 0)
                {
                    case 1:
                        mon.PtcRaw.Add((ushort)ptcRaw.Value);
                        break;
                    default:
                        mon.PtcRaw.Add(double.NaN);
                        break;
                }
                PadNoiseHist(mon);
                mon.HasPendingSample = true;
            }
        }

        private void PushSample(double concentration, double temperature, short concRaw, short tempRaw,
            short? ptcRaw, double? tecTemp, bool ampOk, short ampX, short ampY)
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
                switch (ampOk ? 1 : 0)
                {
                    case 1:
                        FaEval(ampX, ampY, mon.FaRZero, mon, temperature, out ratio, out fa, out fac);
                        mon.PendingPa0 = ampY;
                        mon.PendingPa1 = ampX;
                        break;
                    default:
                        ratio = double.NaN;
                        fa = double.NaN;
                        fac = double.NaN;
                        mon.PendingPa0 = double.NaN;
                        mon.PendingPa1 = double.NaN;
                        break;
                }
                mon.Pa0.Add(mon.PendingPa0);
                mon.Pa1.Add(mon.PendingPa1);
                mon.Ratio.Add(ratio);
                mon.Fa.Add(fa);
                mon.FaC.Add(fac);
                mon.PendingRatio = ratio;
                mon.PendingFa = fa;
                mon.PendingFaC = fac;
                PushCh(mon, temperature);
                switch (ptcRaw.HasValue ? 1 : 0)
                {
                    case 1:
                        mon.PendingPtcRaw = ptcRaw.Value;
                        mon.HasPendingPtc = true;
                        break;
                    default:
                        break;
                }
                PadTec(mon);
                switch ((tecTemp.HasValue && !double.IsNaN(tecTemp.Value)) ? 1 : 0)
                {
                    case 1:
                        mon.PendingTecTemp = tecTemp.Value;
                        mon.HasPendingTec = true;
                        mon.TecTemp.Add(tecTemp.Value);
                        break;
                    default:
                        mon.PendingTecTemp = double.NaN;
                        mon.HasPendingTec = false;
                        mon.TecTemp.Add(double.NaN);
                        break;
                }
                switch (ptcRaw.HasValue ? 1 : 0)
                {
                    case 1:
                        mon.PtcRaw.Add((ushort)ptcRaw.Value);
                        break;
                    default:
                        mon.PtcRaw.Add(double.NaN);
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
            mon.PendingRatioStar = ratio;
            mon.PendingFaStar = fa;
            mon.PendingCStar = c;
            mon.Pa0Hat.Add(yHat);
            mon.Pa1Hat.Add(xHat);
            mon.Pa0Star.Add(yStar);
            mon.Pa1Star.Add(xStar);
            mon.RatioStar.Add(ratio);
            mon.FaStar.Add(fa);
            mon.CStar.Add(c);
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
                        PullCustom(proto, ch);
                        break;
                }
            }
        }

        private void PullCustom(ModbusASCIIProtocol proto, CustomRegChannel ch)
        {
            short? raw;
            double display;
            DateTime now;
            raw = OptRead(proto, ch.CachedAddr);
            switch (raw.HasValue ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    display = raw.Value * ModbusRegisterMap.CustomRegScale;
                    now = DateTime.Now;
                    lock (ch)
                    {
                        ch.Data.Add(display);
                        ch.TimeStamps.Add(now);
                        ch.LatestValue = display;
                    }
                    break;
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
