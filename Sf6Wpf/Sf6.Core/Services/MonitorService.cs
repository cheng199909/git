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
                    TryReadAmp(proto, out ax, out ay), ax, ay);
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

        public const int FaModeFit = 0;
        public const int FaModePhys = 1;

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
            double u;
            double z;
            int phys;
            r = double.NaN;
            switch ((mon == null) || double.IsNaN(faP) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    phys = (mon.FaCmode == FaModePhys) ? 1 : 0;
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
                    break;
            }
            return r;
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
            g = FaGainOf(mon);
            switch ((mon == null) || double.IsNaN(fa) || (g <= 1.0e-12) ? 1 : 0)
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
                            switch (mon.FaDOn ? 1 : 0)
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
            return c;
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
