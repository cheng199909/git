using System;
using System.Globalization;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================
    /* 单传感器上位机温补：一阶/二阶/比例；T0 由开机或零点快照，不写探头。 */

    public sealed class t_CorrOpt
    {
        /* En: 是否启用显示修正；Mode: 0一阶 1二阶 2比例；Src: 0开机 1零点 2手动 */
        public bool En;
        public int Mode;
        public int Src;
        public double RefT = 25.0;
        public double K1 = -0.3;
        public double K2;
        public double[] K1s = new double[] { -0.3, -0.3, 0.0 };
        public double[] K2s = new double[] { 0.0, 0.0, 0.0 };
        public bool Caught;
        public bool DirtyUi;
        public bool NeedRebuild;
        /* 时间滞后：先对温度做 (τz s+1)/(τp s+1)，再套 k1/k2。τz>τp 超前。 */
        public bool LlEn;
        public double LlTauZ = 5.0;
        public double LlTauP = 2.0;
    }

    /* 温度补偿参数快照，供历史回退。 */
    public sealed class t_CorrSnap
    {
        public string At = "";
        public string Why = "";
        public bool En;
        public int Mode;
        public int Src;
        public double RefT = 25.0;
        public double K1 = -0.3;
        public double K2;
        public double[] K1s;
        public double[] K2s;
        public bool LlEn;
        public double LlTauZ = 5.0;
        public double LlTauP = 2.0;

        public string Line()
        {
            string m;
            m = (Mode == TempCorr.ModeQuad) ? "二阶" : ((Mode == TempCorr.ModeRat) ? "比例" : "一阶");
            return At + "  " + Why + "  " + m
                + "  T0=" + RefT.ToString("F2", CultureInfo.InvariantCulture)
                + "  k1=" + K1.ToString("G4", CultureInfo.InvariantCulture)
                + (LlEn
                    ? ("  τ" + LlTauZ.ToString("0.#", CultureInfo.InvariantCulture)
                        + "/" + LlTauP.ToString("0.#", CultureInfo.InvariantCulture))
                    : "  τ关");
        }
    }

    public sealed class t_FitAns
    {
        public int Ok;
        public double K1;
        public double K2;
        public double K3;
        public double Y0;
        public double Rmse;
        public double Span;
        public int N;
        public string Msg = "";
    }

    public sealed class t_RelPack
    {
        public double[] Dt = new double[0];
        public double[] Dc = new double[0];
        public double[] Dk = new double[0];
        public double[] Mx = new double[0];
        public double[] My = new double[0];
        public int N;
        public int Mn;
        public double T0;
        public double C0;
        public double Slope;
        public string Msg = "";
    }

    // ==================== 区域：温补计算 ====================
    public static class TempCorr
    {
        #region 常量

        public const int ModeLin = 0;
        public const int ModeQuad = 1;
        public const int ModeRat = 2;
        public const int SrcBoot = 0;
        public const int SrcZero = 1;
        public const int SrcHand = 2;
        private const double DenEps = 1.0e-4;
        private const double FitEps = 1.0e-12;

        #endregion

        #region 对外 Apply / Fit / SrcName

        public static double Apply(int mode, double c, double t, double t0, double k1, double k2)
        {
            double d;
            double den;
            double r;
            d = t - t0;
            r = c;
            switch (mode)
            {
                case ModeLin:
                    r = c + (k1 * d);
                    break;
                case ModeQuad:
                    r = c + (k1 * d) + (k2 * d * d);
                    break;
                default:
                    den = 1.0 + (k1 * d) + (k2 * d * d);
                    r = (Math.Abs(den) < DenEps) ? c : (c / den);
                    break;
            }
            return r;
        }

        /* 一阶/二阶：Ŷ=Y0−k1ΔT−k2ΔT²，Y*=Y−(Ŷ−Y0)。比例(方案B)：Ŷ=Y0·g(T)，Y*=Y/g(T)，g=1+k1ΔT+k2ΔT²。 */
        public static void AmpEval(int mode, double amp, double t, double t0,
            double y0, double k1, double k2, out double hat, out double star)
        {
            int rat;
            double k2u;
            double d;
            double g;
            int has;
            rat = (mode == ModeRat) ? 1 : 0;
            k2u = ((mode == ModeQuad) || (rat == 1)) ? k2 : 0.0;
            d = t - t0;
            has = ((Math.Abs(y0) > 1.0e-6) || (Math.Abs(k1) > 1.0e-18) || (Math.Abs(k2u) > 1.0e-18)) ? 1 : 0;
            hat = double.NaN;
            star = amp;
            switch (rat)
            {
                case 1:
                    g = 1.0 + (k1 * d) + (k2u * d * d);
                    star = (Math.Abs(g) < DenEps) ? amp : (amp / g);
                    switch (has)
                    {
                        case 1:
                            hat = y0 * g;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    star = Apply((mode == ModeQuad) ? ModeQuad : ModeLin, amp, t, t0, k1, k2u);
                    switch (has)
                    {
                        case 1:
                            hat = y0 - (k1 * d) - (k2u * d * d);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        /* 一阶/二阶：Ŷ = Y0 + a1ΔT + a2ΔT²，a1=−k1。比例：Y = Y25×(1+mΔT+nΔT²)。 */
        public static string AmpEq(string lhs, int mode, double t0, double y0, double k1, double k2)
        {
            double a1;
            double a2;
            string d;
            string s;
            d = "(T−" + t0.ToString("F2", CultureInfo.InvariantCulture) + ")";
            switch (mode == ModeRat ? 1 : 0)
            {
                case 1:
                    s = (lhs ?? "Y") + " = " + y0.ToString("F1", CultureInfo.InvariantCulture)
                        + "×(1" + AmpTerm(k1, d) + AmpTerm(k2, d + "²") + ")";
                    break;
                default:
                    a1 = -k1;
                    a2 = (mode == ModeQuad) ? -k2 : 0.0;
                    s = (lhs ?? "Y") + " = " + y0.ToString("F1", CultureInfo.InvariantCulture);
                    s += AmpTerm(a1, d);
                    switch (mode == ModeQuad ? 1 : 0)
                    {
                        case 1:
                            s += AmpTerm(a2, d + "²");
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return s;
        }

        private static string AmpTerm(double v, string x)
        {
            string r;
            r = "";
            switch (Math.Abs(v) < 1.0e-12 ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    r = (v >= 0.0) ? " + " : " − ";
                    r += Math.Abs(v).ToString("G5", CultureInfo.InvariantCulture) + "·" + x;
                    break;
            }
            return r;
        }

        public static string SrcName(int src)
        {
            string s;
            s = "手动";
            switch (src)
            {
                case SrcBoot:
                    s = "开机首次";
                    break;
                case SrcZero:
                    s = "零点校准";
                    break;
                default:
                    break;
            }
            return s;
        }

        public static t_FitAns Fit(int mode, double t0, double[] c, double[] t, int n)
        {
            t_FitAns a;
            a = NewAns(n);
            RunFit(PreChk(mode, t, n, a), mode, t0, c, t, n, a);
            return a;
        }

        /* PTC：R = R25*(1+α·ΔT+β·ΔT²)，ΔT=T-25。K1=R25，K2=α，K3=β。 */
        public static t_FitAns FitRt(double[] r, double[] t, int n)
        {
            return FitRt(r, t, null, n);
        }

        /* w 为各点权重（如温段停留拍数）；null 则等权。 */
        public static t_FitAns FitRt(double[] r, double[] t, double[] w, int n)
        {
            t_FitAns a;
            int m;
            int i;
            double xm;
            double x;
            double u;
            double u2;
            double wi;
            double sw;
            double s00;
            double s10;
            double s20;
            double s30;
            double s40;
            double y0;
            double y1;
            double y2;
            double[] g;
            double[] s;
            double a0;
            double a1;
            double a2;
            double aa;
            double bb;
            double cc;
            double se;
            double d;
            double pred;
            short bhi;
            ushort blo;
            a = NewAns(n);
            m = ClampN(r, t, n);
            a.N = m;
            a.Span = SpanOf(t, m);
            switch ((m < 4) ? 0 : ((a.Span <= 1.0) ? 1 : 2))
            {
                case 0:
                    a.Msg = "PTC 二阶需至少 4 点 (现有 " + m.ToString(CultureInfo.InvariantCulture) + ")";
                    return a;
                case 1:
                    a.Msg = "温度跨度不足 (" + a.Span.ToString("F2", CultureInfo.InvariantCulture) + "℃，需大于 1℃)";
                    return a;
                default:
                    break;
            }
            sw = 0;
            xm = 0;
            for (i = 0; i < m; i++)
            {
                wi = FitW(w, i);
                sw += wi;
                xm += wi * (t[i] - ModbusRegisterMap.PtcT0);
            }
            switch (sw < 1.0e-18 ? 1 : 0)
            {
                case 1:
                    a.Msg = "PTC 拟合权重无效";
                    return a;
                default:
                    break;
            }
            xm /= sw;
            s00 = 0;
            s10 = 0;
            s20 = 0;
            s30 = 0;
            s40 = 0;
            y0 = 0;
            y1 = 0;
            y2 = 0;
            for (i = 0; i < m; i++)
            {
                wi = FitW(w, i);
                u = (t[i] - ModbusRegisterMap.PtcT0) - xm;
                u2 = u * u;
                s00 += wi;
                s10 += wi * u;
                s20 += wi * u2;
                s30 += wi * u2 * u;
                s40 += wi * u2 * u2;
                y0 += wi * r[i];
                y1 += wi * r[i] * u;
                y2 += wi * r[i] * u2;
            }
            g = new double[3];
            s = new double[8];
            s[0] = s00;
            s[1] = s10;
            s[2] = s20;
            s[3] = s30;
            s[4] = s40;
            s[5] = y0;
            s[6] = y1;
            s[7] = y2;
            switch (SolveQuad(s, g))
            {
                case 0:
                    a.Msg = "PTC 拟合奇异（温度或电阻变化不够）";
                    return a;
                default:
                    break;
            }
            a0 = g[0];
            a1 = g[1];
            a2 = g[2];
            aa = a0 - (a1 * xm) + (a2 * xm * xm);
            bb = a1 - (2.0 * a2 * xm);
            cc = a2;
            switch (Math.Abs(aa) < 1.0 ? 1 : 0)
            {
                case 1:
                    a.Msg = "R25 过小，无法算 α/β";
                    return a;
                default:
                    break;
            }
            se = 0;
            for (i = 0; i < m; i++)
            {
                wi = FitW(w, i);
                x = t[i] - ModbusRegisterMap.PtcT0;
                pred = aa + (bb * x) + (cc * x * x);
                d = r[i] - pred;
                se += wi * d * d;
            }
            a.Ok = 1;
            a.K1 = aa;
            a.K2 = bb / aa;
            a.K3 = cc / aa;
            a.Rmse = Math.Sqrt(se / sw);
            PtcPackBeta(a.K3, out bhi, out blo);
            a.Msg = "R=" + aa.ToString("F1", CultureInfo.InvariantCulture)
                + "·(1+αΔT+βΔT²)  R25=" + aa.ToString("F1", CultureInfo.InvariantCulture)
                + "  α=" + a.K2.ToString("G5", CultureInfo.InvariantCulture)
                + "  β=" + a.K3.ToString("G5", CultureInfo.InvariantCulture)
                + "  寄存 α=" + PtcPackAlpha(a.K2).ToString(CultureInfo.InvariantCulture)
                + " β32=" + PtcJoinI32(bhi, blo).ToString(CultureInfo.InvariantCulture)
                + " (" + PtcFmtHex32(PtcJoinI32(bhi, blo)) + ")"
                + " β高=" + PtcFmtHex16(bhi)
                + " β低=" + PtcFmtHex16(blo)
                + "  RMSE=" + a.Rmse.ToString("F1", CultureInfo.InvariantCulture)
                + "  n=" + m.ToString(CultureInfo.InvariantCulture);
            return a;
        }

        private static double FitW(double[] w, int i)
        {
            double v;
            v = 1.0;
            switch ((w != null) && (i >= 0) && (i < w.Length) ? 1 : 0)
            {
                case 1:
                    v = w[i];
                    v = (v < 1.0e-12) ? 1.0e-12 : v;
                    break;
                default:
                    break;
            }
            return v;
        }

        public static double PtcR(double r25, double alpha, double beta, double t)
        {
            double d;
            d = t - ModbusRegisterMap.PtcT0;
            return r25 * (1.0 + (alpha * d) + (beta * d * d));
        }

        /* 由 PTC 电阻反算温度。β 很小时退回一阶；两根都有效时取靠近 25℃ 的那根。 */
        public static double PtcT(double r, double r25, double alpha, double beta)
        {
            double y;
            double disc;
            double d0;
            double d1;
            double t0;
            double t1;
            double t;
            t = double.NaN;
            switch ((r25 > 1.0) && (r > 1.0) ? 1 : 0)
            {
                case 0:
                    return t;
                default:
                    break;
            }
            y = (r / r25) - 1.0;
            switch (Math.Abs(beta) < 1.0e-12 ? 1 : 0)
            {
                case 1:
                    switch (Math.Abs(alpha) < 1.0e-12 ? 1 : 0)
                    {
                        case 1:
                            return t;
                        default:
                            t = ModbusRegisterMap.PtcT0 + (y / alpha);
                            return t;
                    }
                default:
                    break;
            }
            /* R = R25*(1+α·ΔT+β·ΔT²) → β·ΔT²+α·ΔT−y=0，判别式 α²+4βy。 */
            disc = (alpha * alpha) + (4.0 * beta * y);
            switch (disc < 0.0 ? 1 : 0)
            {
                case 1:
                    return t;
                default:
                    break;
            }
            disc = Math.Sqrt(disc);
            d0 = (-alpha + disc) / (2.0 * beta);
            d1 = (-alpha - disc) / (2.0 * beta);
            t0 = ModbusRegisterMap.PtcT0 + d0;
            t1 = ModbusRegisterMap.PtcT0 + d1;
            switch ((t0 >= -20.0) && (t0 <= 80.0) && ((t1 < -20.0) || (t1 > 80.0)
                || (Math.Abs(t0 - ModbusRegisterMap.PtcT0) <= Math.Abs(t1 - ModbusRegisterMap.PtcT0))) ? 1 : 0)
            {
                case 1:
                    t = t0;
                    break;
                default:
                    switch ((t1 >= -20.0) && (t1 <= 80.0) ? 1 : 0)
                    {
                        case 1:
                            t = t1;
                            break;
                        default:
                            t = t0;
                            break;
                    }
                    break;
            }
            return t;
        }

        public static int PtcPackAlpha(double alpha)
        {
            long v;
            v = (long)Math.Round(alpha * ModbusRegisterMap.PtcAlphaScale);
            v = (v > 32767) ? 32767 : v;
            v = (v < -32768) ? -32768 : v;
            return (int)v;
        }

        public static void PtcPackBeta(double beta, out short hi, out ushort lo)
        {
            long v;
            int n;
            v = (long)Math.Round(beta * ModbusRegisterMap.PtcBetaScale);
            v = (v > int.MaxValue) ? int.MaxValue : v;
            v = (v < int.MinValue) ? int.MinValue : v;
            n = (int)v;
            PtcSplitI32(n, out hi, out lo);
        }

        /* 十进制有符号 32 位 β → 00E2 高 16 位 + 00E3 低 16 位 */
        public static void PtcSplitI32(int n, out short hi, out ushort lo)
        {
            hi = (short)(n >> 16);
            lo = (ushort)(n & 0xFFFF);
        }

        public static int PtcJoinI32(int hi, int lo)
        {
            uint u;
            u = ((uint)(hi & 0xFFFF) << 16) | (uint)(lo & 0xFFFF);
            return (int)u;
        }

        /* IEEE754 float32 拆成高 16 位 + 低 16 位，对应探头 0090 起的系数寄存器。 */
        public static void F32Split(float v, out ushort hi, out ushort lo)
        {
            uint u;
            byte[] b;
            b = BitConverter.GetBytes(v);
            u = BitConverter.ToUInt32(b, 0);
            hi = (ushort)(u >> 16);
            lo = (ushort)(u & 0xFFFFu);
        }

        public static float F32Join(int hi, int lo)
        {
            uint u;
            byte[] b;
            u = ((uint)(hi & 0xFFFF) << 16) | (uint)(lo & 0xFFFF);
            b = BitConverter.GetBytes(u);
            return BitConverter.ToSingle(b, 0);
        }

        public static string F32Fmt(float v)
        {
            return v.ToString("G9", CultureInfo.InvariantCulture);
        }

        public static string PtcFmtHex16(int w)
        {
            return ((ushort)(w & 0xFFFF)).ToString("X4", CultureInfo.InvariantCulture);
        }

        public static string PtcFmtHex32(int n)
        {
            return ((uint)n).ToString("X8", CultureInfo.InvariantCulture);
        }

        /* 00E2/00E3 十六进制字（8871、0x8871）→ 0..65535。无 A-F 时也按十六进制，避免 8871 被当成十进制写成 22A7。1=成功 */
        public static int PtcParseHex16(string s, out int n)
        {
            string t;
            uint u;
            int ok;
            n = 0;
            t = (s ?? "").Trim();
            switch (string.IsNullOrEmpty(t) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            switch (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            {
                case 1:
                    t = t.Substring(2);
                    break;
                default:
                    break;
            }
            ok = uint.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u) ? 1 : 0;
            n = (ok == 1) ? (int)(u & 0xFFFF) : 0;
            return ok;
        }

        /* 十进制 -123457 或十六进制 FFFE1DBF → 有符号 32 位。1=成功 0=失败 */
        public static int PtcParseI32(string s, out int n)
        {
            string t;
            uint u;
            int ok;
            n = 0;
            t = (s ?? "").Trim();
            switch (string.IsNullOrEmpty(t) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            switch (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            {
                case 1:
                    t = t.Substring(2);
                    ok = uint.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u) ? 1 : 0;
                    n = (ok == 1) ? (int)u : 0;
                    return ok;
                default:
                    break;
            }
            switch (HasHexLetter(t))
            {
                case 1:
                    ok = uint.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u) ? 1 : 0;
                    n = (ok == 1) ? (int)u : 0;
                    return ok;
                default:
                    ok = int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? 1 : 0;
                    ok = (ok == 1) ? 1 : (int.TryParse(t, out n) ? 1 : 0);
                    return ok;
            }
        }

        private static int HasHexLetter(string t)
        {
            int i;
            int r;
            char c;
            r = 0;
            for (i = 0; i < t.Length; i++)
            {
                c = t[i];
                r = (((c >= 'A') && (c <= 'F')) || ((c >= 'a') && (c <= 'f'))) ? 1 : r;
            }
            return r;
        }

        /* 探头 00E4–00EF：AMP×1e5、A×1e9、B×1e10，拆成有符号 32 位高低 16。 */
        public static int OptPack(double v, double scale)
        {
            long n;
            n = (long)Math.Round(v * scale);
            n = (n > int.MaxValue) ? int.MaxValue : n;
            n = (n < int.MinValue) ? int.MinValue : n;
            return (int)n;
        }

        public static double OptUnpack(int n, double scale)
        {
            return n / scale;
        }

        /* 1=按物理量×scale 打包；也可直接填有符号 32 位整数。 */
        public static int OptParse(string s, double scale, out int n)
        {
            double v;
            int ok;
            n = 0;
            switch (string.IsNullOrWhiteSpace(s) || (s.Trim() == "失败") ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            ok = double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? 1 : 0;
            ok = (ok == 1) ? 1 : (double.TryParse(s.Trim(), out v) ? 1 : 0);
            switch (ok)
            {
                case 1:
                    n = OptPack(v, scale);
                    return 1;
                default:
                    return PtcParseI32(s, out n);
            }
        }

        public static string OptFmt(int n, double scale)
        {
            return OptUnpack(n, scale).ToString("G9", CultureInfo.InvariantCulture);
        }

        public static t_RelPack RelPack(int kind, double t0, int mode, double k1, double k2,
            double[] c, double[] t, double[] corr, int n)
        {
            t_RelPack p;
            int m;
            p = new t_RelPack();
            p.T0 = t0;
            m = ClampN(c, t, n);
            switch (m < 2 ? 1 : 0)
            {
                case 1:
                    p.Msg = "点数不足，请先监控采集一段数据";
                    break;
                default:
                    FillPts(p, kind, t0, c, t, corr, m);
                    p.Slope = FitSlope(p.Dt, p.Dc, p.N);
                    FillModel(p, mode, k1, k2);
                    p.Msg = RelMsg(kind, p);
                    break;
            }
            return p;
        }

        #endregion

        #region 内部：拟合调度

        private static t_FitAns NewAns(int n)
        {
            t_FitAns a;
            a = new t_FitAns();
            a.Ok = 0;
            a.N = n;
            a.Msg = "点数不足";
            return a;
        }

        private static int PreChk(int mode, double[] t, int n, t_FitAns a)
        {
            int needN;
            double needS;
            int ok;
            needN = (mode == ModeLin) ? 3 : 4;
            needS = 1.0;
            a.N = n;
            a.Span = SpanOf(t, n);
            ok = 1;
            switch ((n < needN) ? 0 : ((a.Span <= needS) ? 1 : 2))
            {
                case 0:
                    a.Msg = "点数不足 (" + n.ToString() + "/" + needN.ToString() + ")";
                    ok = 0;
                    break;
                case 1:
                    a.Msg = "温度跨度不足 (" + a.Span.ToString("F2") + "℃，需大于 "
                        + needS.ToString("F0") + "℃)";
                    ok = 0;
                    break;
                default:
                    a.Msg = "";
                    break;
            }
            return ok;
        }

        private static void RunFit(int pass, int mode, double t0, double[] c, double[] t, int n, t_FitAns a)
        {
            switch (pass)
            {
                case 0:
                    break;
                default:
                    RunMode(mode, t0, c, t, n, a);
                    break;
            }
        }

        private static void RunMode(int mode, double t0, double[] c, double[] t, int n, t_FitAns a)
        {
            switch (mode)
            {
                case ModeLin:
                    FitLin(t0, c, t, n, a);
                    break;
                case ModeQuad:
                    FitQuad(t0, c, t, n, a);
                    break;
                default:
                    FitRat(t0, c, t, n, a);
                    break;
            }
        }

        #endregion

        #region 内部：一阶 / 二阶 / 比例

        /* 在平均温度处回归，再换算到 T0，避免 T0 不在数据中间时病态。 */
        private static void FitLin(double t0, double[] c, double[] t, int n, t_FitAns a)
        {
            double tm;
            double[] b;
            double a0;
            double a1;
            tm = MeanOf(t, n);
            b = new double[3];
            switch (SolveLin(Acc(tm, c, t, n), b) ? 1 : 0)
            {
                case 0:
                    a.Msg = "一阶拟合奇异";
                    break;
                default:
                    ShiftToT0(b, tm, t0, out a0, out a1);
                    a.Y0 = a0;
                    a.K1 = -a1;
                    a.K2 = 0.0;
                    a.Rmse = RmseLin(t0, c, t, n, a0, a1);
                    a.Ok = 1;
                    a.Msg = PackMsg("一阶", a);
                    break;
            }
        }

        private static void FitQuad(double t0, double[] c, double[] t, int n, t_FitAns a)
        {
            double tm;
            double[] b;
            double a0;
            double a1;
            double a2;
            tm = MeanOf(t, n);
            b = new double[3];
            switch (SolveQuad(Acc(tm, c, t, n), b))
            {
                case 0:
                    FitLin(t0, c, t, n, a);
                    switch (a.Ok)
                    {
                        case 1:
                            a.Msg = a.Msg + "（二阶退化为一阶）";
                            break;
                        default:
                            a.Msg = "二阶拟合奇异";
                            break;
                    }
                    break;
                default:
                    ShiftToT0(b, tm, t0, out a0, out a1);
                    a2 = b[2];
                    a.Y0 = a0;
                    a.K1 = -a1;
                    a.K2 = -a2;
                    a.Rmse = RmseQuad(t0, c, t, n, a0, a1, a2);
                    a.Ok = 1;
                    a.Msg = PackMsg("二阶", a);
                    break;
            }
        }

        /* C ≈ a0*(1+k1*ΔT+k2*ΔT^2)，k=a/a0；a0 必须是换算到 T0 后的截距。 */
        private static void FitRat(double t0, double[] c, double[] t, int n, t_FitAns a)
        {
            double tm;
            double[] b;
            double a0;
            double a1;
            double a2;
            double meanC;
            int ok;
            tm = MeanOf(t, n);
            meanC = MeanOf(c, n);
            b = new double[3];
            ok = SolveQuad(Acc(tm, c, t, n), b);
            switch ((ok == 0) || (Math.Abs(meanC) < 1.0) ? 0 : 1)
            {
                case 0:
                    a.Msg = (Math.Abs(meanC) < 1.0)
                        ? "比例拟合需要浓度明显不为 0（宜用一阶/二阶）"
                        : "比例拟合奇异";
                    break;
                default:
                    ShiftToT0(b, tm, t0, out a0, out a1);
                    a2 = b[2];
                    switch (Math.Abs(a0) < Math.Max(0.5, 0.02 * Math.Abs(meanC)) ? 1 : 0)
                    {
                        case 1:
                            a.Msg = "比例拟合失败（换算到 T0 后基准过小）";
                            break;
                        default:
                            a.Y0 = a0;
                            a.K1 = a1 / a0;
                            a.K2 = a2 / a0;
                            a.Rmse = RmseRat(t0, c, t, n, a.K1, a.K2, a0);
                            a.Ok = 1;
                            a.Msg = PackMsg("比例", a);
                            break;
                    }
                    break;
            }
        }

        #endregion

        #region 内部：中心化换算 / 求解

        /* u=T-Tm → ΔT=T-T0 时，u=ΔT+(T0-Tm)。一阶 a1=b1；二阶 a1=b1+2*b2*d。 */
        private static void ShiftToT0(double[] b, double tm, double t0, out double a0, out double a1)
        {
            double d;
            d = t0 - tm;
            a0 = b[0] + (b[1] * d) + (b[2] * d * d);
            a1 = b[1] + (2.0 * b[2] * d);
        }

        private static bool SolveLin(double[] s, double[] b)
        {
            double den;
            int ok;
            den = (s[0] * s[2]) - (s[1] * s[1]);
            ok = (Math.Abs(den) < (FitEps * (1.0 + Math.Abs(s[0] * s[2])))) ? 0 : 1;
            switch (ok)
            {
                case 0:
                    b[0] = 0.0;
                    b[1] = 0.0;
                    b[2] = 0.0;
                    break;
                default:
                    b[1] = ((s[0] * s[6]) - (s[1] * s[5])) / den;
                    b[0] = (s[5] - (b[1] * s[1])) / s[0];
                    b[2] = 0.0;
                    break;
            }
            return ok != 0;
        }

        /* 法方程 3×3，列主元消去。 */
        private static int SolveQuad(double[] s, double[] b)
        {
            double[,] m;
            int ok;
            m = new double[3, 4];
            m[0, 0] = s[0];
            m[0, 1] = s[1];
            m[0, 2] = s[2];
            m[0, 3] = s[5];
            m[1, 0] = s[1];
            m[1, 1] = s[2];
            m[1, 2] = s[3];
            m[1, 3] = s[6];
            m[2, 0] = s[2];
            m[2, 1] = s[3];
            m[2, 2] = s[4];
            m[2, 3] = s[7];
            ok = Gauss3(m, b);
            return ok;
        }

        private static int Gauss3(double[,] m, double[] x)
        {
            int ok;
            ok = DoCol(m, 0);
            ok = (ok == 0) ? 0 : DoCol(m, 1);
            ok = (ok == 0) ? 0 : DoCol(m, 2);
            switch (ok)
            {
                case 1:
                    Back(m, x);
                    break;
                default:
                    x[0] = 0.0;
                    x[1] = 0.0;
                    x[2] = 0.0;
                    break;
            }
            return ok;
        }

        private static int DoCol(double[,] m, int col)
        {
            int ok;
            ok = Pivot(m, col);
            switch (ok)
            {
                case 1:
                    Elim(m, col);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static int Pivot(double[,] m, int col)
        {
            int r;
            int p;
            int ok;
            double max;
            double t;
            p = col;
            max = Math.Abs(m[col, col]);
            for (r = col + 1; r < 3; r++)
            {
                t = Math.Abs(m[r, col]);
                p = (t > max) ? r : p;
                max = (t > max) ? t : max;
            }
            ok = (max < FitEps) ? 0 : 1;
            switch ((ok == 1) && (p != col) ? 1 : 0)
            {
                case 1:
                    SwapRow(m, col, p);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static void Elim(double[,] m, int col)
        {
            int r;
            int j;
            double f;
            for (r = col + 1; r < 3; r++)
            {
                f = m[r, col] / m[col, col];
                for (j = col; j < 4; j++)
                {
                    m[r, j] -= f * m[col, j];
                }
            }
        }

        private static void Back(double[,] m, double[] x)
        {
            x[2] = m[2, 3] / m[2, 2];
            x[1] = (m[1, 3] - (m[1, 2] * x[2])) / m[1, 1];
            x[0] = (m[0, 3] - (m[0, 1] * x[1]) - (m[0, 2] * x[2])) / m[0, 0];
        }

        private static void SwapRow(double[,] m, int i, int j)
        {
            int k;
            double t;
            for (k = 0; k < 4; k++)
            {
                t = m[i, k];
                m[i, k] = m[j, k];
                m[j, k] = t;
            }
        }

        #endregion

        #region 内部：统计

        /* s0=n s1=sx s2=sx2 s3=sx3 s4=sx4 s5=sy s6=sxy s7=sx2y，x=T-tc */
        private static double[] Acc(double tc, double[] c, double[] t, int n)
        {
            double[] s;
            int i;
            double x;
            double x2;
            s = new double[8];
            s[0] = n;
            for (i = 0; i < n; i++)
            {
                x = t[i] - tc;
                x2 = x * x;
                s[1] += x;
                s[2] += x2;
                s[3] += x2 * x;
                s[4] += x2 * x2;
                s[5] += c[i];
                s[6] += x * c[i];
                s[7] += x2 * c[i];
            }
            return s;
        }

        private static double MeanOf(double[] v, int n)
        {
            int i;
            double s;
            s = 0.0;
            for (i = 0; i < n; i++)
            {
                s += v[i];
            }
            return (n > 0) ? (s / n) : 0.0;
        }

        private static double SpanOf(double[] t, int n)
        {
            int i;
            double mn;
            double mx;
            double r;
            r = 0.0;
            switch ((t == null) || (n < 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    mn = t[0];
                    mx = t[0];
                    for (i = 1; i < n; i++)
                    {
                        mn = (t[i] < mn) ? t[i] : mn;
                        mx = (t[i] > mx) ? t[i] : mx;
                    }
                    r = mx - mn;
                    break;
            }
            return r;
        }

        private static double RmseLin(double t0, double[] c, double[] t, int n, double a0, double a1)
        {
            int i;
            double e;
            double s;
            s = 0.0;
            for (i = 0; i < n; i++)
            {
                e = c[i] - (a0 + (a1 * (t[i] - t0)));
                s += e * e;
            }
            return Math.Sqrt(s / n);
        }

        private static double RmseQuad(double t0, double[] c, double[] t, int n,
            double a0, double a1, double a2)
        {
            int i;
            double d;
            double e;
            double s;
            s = 0.0;
            for (i = 0; i < n; i++)
            {
                d = t[i] - t0;
                e = c[i] - (a0 + (a1 * d) + (a2 * d * d));
                s += e * e;
            }
            return Math.Sqrt(s / n);
        }

        private static double RmseRat(double t0, double[] c, double[] t, int n,
            double k1, double k2, double a0)
        {
            int i;
            double e;
            double s;
            s = 0.0;
            for (i = 0; i < n; i++)
            {
                e = Apply(ModeRat, c[i], t[i], t0, k1, k2) - a0;
                s += e * e;
            }
            return Math.Sqrt(s / n);
        }

        private static string PackMsg(string name, t_FitAns a)
        {
            return name + " k1=" + a.K1.ToString("G4") + " k2=" + a.K2.ToString("G4")
                + " RMSE=" + a.Rmse.ToString("F3") + " 跨度=" + a.Span.ToString("F2") + "℃ n=" + a.N.ToString();
        }

        #endregion

        #region 内部：温差关系

        private static int ClampN(double[] c, double[] t, int n)
        {
            int m;
            m = n;
            m = ((c == null) || (t == null)) ? 0 : m;
            m = (m < 0) ? 0 : m;
            m = ((c != null) && (m > c.Length)) ? c.Length : m;
            m = ((t != null) && (m > t.Length)) ? t.Length : m;
            return m;
        }

        private static void FillPts(t_RelPack p, int kind, double t0,
            double[] c, double[] t, double[] corr, int m)
        {
            int has;
            has = ((corr != null) && (corr.Length >= m)) ? 1 : 0;
            switch (kind == 2 ? 1 : 0)
            {
                case 1:
                    FillAdj(p, c, t, corr, m, has);
                    break;
                default:
                    FillBase(p, kind, t0, c, t, corr, m, has);
                    break;
            }
        }

        private static void FillAdj(t_RelPack p, double[] c, double[] t, double[] corr, int m, int has)
        {
            int i;
            int n;
            n = m - 1;
            p.N = n;
            p.C0 = c[0];
            p.Dt = new double[n];
            p.Dc = new double[n];
            p.Dk = new double[n];
            for (i = 1; i < m; i++)
            {
                p.Dt[i - 1] = t[i] - t[i - 1];
                p.Dc[i - 1] = c[i] - c[i - 1];
                p.Dk[i - 1] = (has == 1) ? (corr[i] - corr[i - 1]) : double.NaN;
            }
        }

        private static void FillBase(t_RelPack p, int kind, double t0,
            double[] c, double[] t, double[] corr, int m, int has)
        {
            int i;
            double c0;
            c0 = (kind == 1) ? MeanOf(c, m) : c[0];
            p.N = m;
            p.C0 = c0;
            p.Dt = new double[m];
            p.Dc = new double[m];
            p.Dk = new double[m];
            for (i = 0; i < m; i++)
            {
                p.Dt[i] = t[i] - t0;
                p.Dc[i] = c[i] - c0;
                p.Dk[i] = (has == 1) ? (corr[i] - c0) : double.NaN;
            }
        }

        private static double FitSlope(double[] x, double[] y, int n)
        {
            int i;
            int k;
            double sx;
            double sy;
            double sxx;
            double sxy;
            double den;
            double sl;
            k = 0;
            sx = 0.0;
            sy = 0.0;
            sxx = 0.0;
            sxy = 0.0;
            sl = 0.0;
            for (i = 0; i < n; i++)
            {
                switch (double.IsNaN(x[i]) || double.IsNaN(y[i]) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        k++;
                        sx += x[i];
                        sy += y[i];
                        sxx += x[i] * x[i];
                        sxy += x[i] * y[i];
                        break;
                }
            }
            den = (k * sxx) - (sx * sx);
            switch ((k >= 2) && (Math.Abs(den) > FitEps) ? 1 : 0)
            {
                case 1:
                    sl = ((k * sxy) - (sx * sy)) / den;
                    break;
                default:
                    break;
            }
            return sl;
        }

        private static void FillModel(t_RelPack p, int mode, double k1, double k2)
        {
            int i;
            int k;
            double lo;
            double hi;
            double step;
            double x;
            k = 64;
            lo = MinOf(p.Dt, p.N);
            hi = MaxOf(p.Dt, p.N);
            switch ((hi - lo) < 1.0e-12 ? 1 : 0)
            {
                case 1:
                    p.Mn = 0;
                    break;
                default:
                    p.Mn = k;
                    p.Mx = new double[k];
                    p.My = new double[k];
                    step = (hi - lo) / (k - 1);
                    for (i = 0; i < k; i++)
                    {
                        x = lo + (i * step);
                        p.Mx[i] = x;
                        p.My[i] = ModelDc(mode, k1, k2, x, p.C0);
                    }
                    break;
            }
        }

        private static double ModelDc(int mode, double k1, double k2, double d, double c0)
        {
            double y;
            y = 0.0;
            switch (mode)
            {
                case ModeLin:
                    y = -k1 * d;
                    break;
                case ModeQuad:
                    y = (-k1 * d) - (k2 * d * d);
                    break;
                default:
                    y = c0 * ((k1 * d) + (k2 * d * d));
                    break;
            }
            return y;
        }

        private static double MinOf(double[] xs, int n)
        {
            int i;
            double v;
            v = 0.0;
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    v = xs[0];
                    for (i = 1; i < n; i++)
                    {
                        v = (xs[i] < v) ? xs[i] : v;
                    }
                    break;
                default:
                    break;
            }
            return v;
        }

        private static double MaxOf(double[] xs, int n)
        {
            int i;
            double v;
            v = 0.0;
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    v = xs[0];
                    for (i = 1; i < n; i++)
                    {
                        v = (xs[i] > v) ? xs[i] : v;
                    }
                    break;
                default:
                    break;
            }
            return v;
        }

        private static string RelMsg(int kind, t_RelPack p)
        {
            string s;
            s = "n=" + p.N.ToString() + "  斜率 ΔC/ΔT=" + p.Slope.ToString("F4") + " ppm/℃";
            switch (kind == 2 ? 1 : 0)
            {
                case 1:
                    s = "相邻采样差  " + s;
                    break;
                default:
                    s = "T0=" + p.T0.ToString("F2") + "℃  C0=" + p.C0.ToString("F2")
                        + " ppm  " + s;
                    break;
            }
            return s;
        }

        #endregion
    }
}
