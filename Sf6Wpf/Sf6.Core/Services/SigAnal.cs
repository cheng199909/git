using System;
using System.Globalization;
using System.Text;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================
    /* 单机浓度时间序列：采样质量、高低分离、汉宁窗 FFT、频带能量、自相关。 */

    public sealed class t_SigIn
    {
        public double[] Y = new double[0];
        public DateTime[] T = new DateTime[0];
        public int N;
        public int Win = 256;
        public double NomHz;
        public string Note = "";
    }

    public sealed class t_SigPack
    {
        public int Ok;
        public int N;
        public int Used;
        public double Fs;
        public double DtMs;
        public double JitMs;
        public double Nyq;
        public double P2p;
        public double Rms;
        public double Std;
        public double Kurt;
        public int Jump;
        public double LowPct;
        public double MidPct;
        public double HiPct;
        public double AcPeak;
        public double AcLagS;
        public double Mean;
        public int Want = 256;
        public int Have;
        public string Note = "";
        public string Msg = "";
        public DateTime[] Ts = new DateTime[0];
        public double[] Y = new double[0];
        public double[] Low = new double[0];
        public double[] Hi = new double[0];
        public double[] Hz = new double[0];
        public double[] Amp = new double[0];
        public int Fn;
    }

    public sealed class t_SigTxt
    {
        public string Acq = "";
        public string Band = "";
        public string Judge = "";
    }

    // ==================== 区域：信号分析 ====================
    public static class SigAnal
    {
        #region 常量

        private const int MinN = 16;
        private const int MaxWin = 512;
        public const double LoHz = 0.05;
        public const double MidHz = 0.30;

        #endregion

        #region 对外 Sig_

        public static t_SigPack Sig_Pack(t_SigIn x)
        {
            t_SigPack p;
            t_SigIn d;
            int win;
            p = new t_SigPack();
            d = (x != null) ? x : new t_SigIn();
            p.Want = ((d.Win == 512) || (d.Win == 256)) ? d.Win : 256;
            p.Note = d.Note ?? "";
            FillSamp(d, p);
            p.Have = p.N;
            win = PickWin(p.N, d.Win);
            p.Used = win;
            switch (win < MinN ? 1 : 0)
            {
                case 1:
                    p.Msg = "点数不足，请先监控采集（至少 " + MinN + " 点）";
                    break;
                default:
                    CutTail(d, p, win);
                    FillTime(p);
                    FillSplit(p);
                    FillFft(p);
                    FillAc(p);
                    p.Ok = 1;
                    p.Msg = MakeMsg(p);
                    break;
            }
            return p;
        }

        public static string Sig_Line(t_SigPack p)
        {
            t_SigPack x;
            string s;
            x = (p != null) ? p : new t_SigPack();
            switch (x.Ok)
            {
                case 1:
                    s = "信号 已采" + x.Have + "/" + x.Want
                        + " 窗=" + x.Used
                        + " fs=" + F(x.Fs) + "Hz"
                        + " 直流=" + F(x.Mean)
                        + " 交流RMS=" + F(x.Rms)
                        + " 峰峰=" + F(x.P2p)
                        + " 频带不含直流 低%=" + F(x.LowPct)
                        + " 中%=" + F(x.MidPct)
                        + " 高%=" + F(x.HiPct)
                        + " 跳变=" + x.Jump
                        + " " + x.Msg;
                    break;
                default:
                    s = "信号分析：" + (string.IsNullOrEmpty(x.Msg) ? "无有效点" : x.Msg);
                    break;
            }
            return s;
        }

        public static t_SigTxt Sig_Text(t_SigPack p)
        {
            t_SigPack x;
            t_SigTxt t;
            int lack;
            x = (p != null) ? p : new t_SigPack();
            t = new t_SigTxt();
            lack = x.Want - x.Have;
            lack = (lack < 0) ? 0 : lack;
            switch (x.Ok)
            {
                case 1:
                    t.Acq = "采集 " + x.Have + "/" + x.Want + " 点，窗 " + x.Used
                        + "，fs=" + F(x.Fs) + " Hz（最快约 " + F(x.Nyq) + " Hz）。直流 "
                        + F(x.Mean) + " ppm，交流 RMS " + F(x.Rms)
                        + "，峰峰 " + F(x.P2p) + "，跳变 " + x.Jump + "。"
                        + ((lack > 0) ? (" 距满窗还差 " + lack + " 点。") : "");
                    t.Band = "交流能量（不含直流）：低频 " + F(x.LowPct)
                        + "%（>" + F(1.0 / LoHz) + " 秒）  中频 " + F(x.MidPct)
                        + "%  高频 " + F(x.HiPct) + "%。";
                    t.Judge = x.Msg
                        + (string.IsNullOrEmpty(x.Note) ? "" : (" " + x.Note));
                    break;
                default:
                    t.Acq = "采集 " + x.Have + "/" + x.Want + " 点。"
                        + ((lack > 0) ? ("还差 " + lack + " 点再分析。") : "");
                    t.Band = "交流能量：点数不足，频谱未算。";
                    t.Judge = string.IsNullOrEmpty(x.Msg) ? "请先开监控。" : x.Msg;
                    break;
            }
            return t;
        }

        #endregion

        #region 采样与窗

        private static void FillSamp(t_SigIn d, t_SigPack p)
        {
            int n;
            int i;
            int used;
            double[] y;
            DateTime[] t;
            double dt;
            double sum;
            double var;
            double mean;
            double v;

            n = (d.N > 0) ? d.N : 0;
            n = (d.Y != null) && (d.Y.Length < n) ? d.Y.Length : n;
            n = (d.T != null) && (d.T.Length < n) ? d.T.Length : n;
            y = new double[n];
            t = new DateTime[n];
            used = 0;
            for (i = 0; i < n; i++)
            {
                switch (Good(d.Y[i]) ? 1 : 0)
                {
                    case 1:
                        y[used] = d.Y[i];
                        t[used] = d.T[i];
                        used++;
                        break;
                    default:
                        break;
                }
            }
            p.N = used;
            d.Y = y;
            d.T = t;
            d.N = used;
            sum = 0;
            var = 0;
            switch (used >= 2 ? 1 : 0)
            {
                case 1:
                    for (i = 1; i < used; i++)
                    {
                        dt = (t[i] - t[i - 1]).TotalMilliseconds;
                        dt = (dt < 1) ? 1 : dt;
                        sum += dt;
                    }
                    mean = sum / (used - 1);
                    for (i = 1; i < used; i++)
                    {
                        dt = (t[i] - t[i - 1]).TotalMilliseconds;
                        dt = (dt < 1) ? 1 : dt;
                        v = dt - mean;
                        var += v * v;
                    }
                    p.DtMs = mean;
                    p.JitMs = Math.Sqrt(var / (used - 1));
                    p.Fs = (mean > 1) ? (1000.0 / mean) : d.NomHz;
                    break;
                default:
                    p.Fs = (d.NomHz > 0.01) ? d.NomHz : 2.0;
                    p.DtMs = (p.Fs > 0.01) ? (1000.0 / p.Fs) : 500;
                    break;
            }
            switch ((p.Fs < 0.05) && (d.NomHz > 0.01) ? 1 : 0)
            {
                case 1:
                    p.Fs = d.NomHz;
                    p.DtMs = 1000.0 / p.Fs;
                    break;
                default:
                    break;
            }
            p.Nyq = 0.5 * p.Fs;
        }

        private static int PickWin(int n, int want)
        {
            int w;
            int cap;
            cap = ((want == 512) || (want == 256)) ? want : 256;
            cap = (cap > MaxWin) ? MaxWin : cap;
            w = 16;
            switch (n < MinN ? 1 : 0)
            {
                case 1:
                    w = 0;
                    break;
                default:
                    while (((w << 1) <= n) && ((w << 1) <= cap))
                    {
                        w = w << 1;
                    }
                    break;
            }
            return w;
        }

        private static void CutTail(t_SigIn d, t_SigPack p, int win)
        {
            int i;
            int start;
            start = d.N - win;
            p.Ts = new DateTime[win];
            p.Y = new double[win];
            for (i = 0; i < win; i++)
            {
                p.Ts[i] = d.T[start + i];
                p.Y[i] = d.Y[start + i];
            }
        }

        #endregion

        #region 时域 / 高低分离

        private static void FillTime(t_SigPack p)
        {
            int i;
            int n;
            double min;
            double max;
            double sum;
            double mean;
            double v;
            double m4;
            double prev;
            double md;
            int k;

            n = p.Used;
            min = p.Y[0];
            max = p.Y[0];
            sum = 0;
            for (i = 0; i < n; i++)
            {
                v = p.Y[i];
                min = (v < min) ? v : min;
                max = (v > max) ? v : max;
                sum += v;
            }
            p.P2p = max - min;
            mean = sum / n;
            p.Mean = mean;
            sum = 0;
            m4 = 0;
            for (i = 0; i < n; i++)
            {
                v = p.Y[i] - mean;
                sum += v * v;
                m4 += v * v * v * v;
            }
            p.Std = Math.Sqrt(sum / n);
            p.Rms = p.Std;
            p.Kurt = (p.Std > 1.0e-9) ? ((m4 / n) / (p.Std * p.Std * p.Std * p.Std) - 3.0) : 0;
            prev = p.Y[0];
            md = 0;
            k = 0;
            for (i = 1; i < n; i++)
            {
                md += Math.Abs(p.Y[i] - p.Y[i - 1]);
                k++;
            }
            md = (k > 0) ? (md / k) : 0;
            p.Jump = 0;
            for (i = 1; i < n; i++)
            {
                switch (Math.Abs(p.Y[i] - prev) > Math.Max(0.20, 2.5 * md) ? 1 : 0)
                {
                    case 1:
                        p.Jump++;
                        break;
                    default:
                        break;
                }
                prev = p.Y[i];
            }
        }

        private static void FillSplit(t_SigPack p)
        {
            int i;
            int n;
            int w;
            int j;
            int a;
            int b;
            double s;
            n = p.Used;
            w = (int)Math.Round(p.Fs / LoHz);
            w = (w < 3) ? 3 : w;
            w = (w > (n / 4)) ? Math.Max(3, n / 4) : w;
            p.Low = new double[n];
            p.Hi = new double[n];
            for (i = 0; i < n; i++)
            {
                a = i - (w / 2);
                a = (a < 0) ? 0 : a;
                b = a + w;
                b = (b > n) ? n : b;
                a = b - w;
                a = (a < 0) ? 0 : a;
                s = 0;
                for (j = a; j < b; j++)
                {
                    s += p.Y[j];
                }
                p.Low[i] = s / (b - a);
                p.Hi[i] = p.Y[i] - p.Low[i];
            }
        }

        #endregion

        #region FFT / 频带 / 自相关

        private static void FillFft(t_SigPack p)
        {
            int n;
            int i;
            int fn;
            double[] re;
            double[] im;
            double[] w;
            double sw;
            double mag;
            n = p.Used;
            re = new double[n];
            im = new double[n];
            w = new double[n];
            sw = 0;
            for (i = 0; i < n; i++)
            {
                w[i] = 0.5 * (1.0 - Math.Cos((2.0 * Math.PI * i) / Math.Max(1, n - 1)));
                sw += w[i];
                re[i] = (p.Y[i] - p.Mean) * w[i];
                im[i] = 0;
            }
            sw = (sw < 1.0e-9) ? n : sw;
            Fft2(re, im, n);
            fn = (n / 2) + 1;
            p.Fn = fn;
            p.Hz = new double[fn];
            p.Amp = new double[fn];
            for (i = 0; i < fn; i++)
            {
                mag = Math.Sqrt((re[i] * re[i]) + (im[i] * im[i]));
                p.Hz[i] = i * p.Fs / n;
                p.Amp[i] = (i == 0) ? (mag / sw) : ((2.0 * mag) / sw);
            }
            FillBand(p);
        }

        private static void FillBand(t_SigPack p)
        {
            int i;
            double eLo;
            double eMid;
            double eHi;
            double tot;
            double f;
            double midTop;
            eLo = 0;
            eMid = 0;
            eHi = 0;
            midTop = (MidHz < p.Nyq) ? MidHz : p.Nyq;
            for (i = 1; i < p.Fn; i++)
            {
                f = p.Hz[i];
                switch ((f <= LoHz) || (LoHz >= p.Nyq) ? 1 : 0)
                {
                    case 1:
                        eLo += p.Amp[i] * p.Amp[i];
                        break;
                    default:
                        switch (f <= midTop ? 1 : 0)
                        {
                            case 1:
                                eMid += p.Amp[i] * p.Amp[i];
                                break;
                            default:
                                eHi += p.Amp[i] * p.Amp[i];
                                break;
                        }
                        break;
                }
            }
            tot = eLo + eMid + eHi;
            tot = (tot < 1.0e-18) ? 1.0 : tot;
            p.LowPct = 100.0 * eLo / tot;
            p.MidPct = 100.0 * eMid / tot;
            p.HiPct = 100.0 * eHi / tot;
        }

        private static void FillAc(t_SigPack p)
        {
            int n;
            int lag;
            int i;
            int m;
            double s0;
            double s;
            double v;
            double best;
            int bestL;
            n = p.Used;
            m = n / 4;
            m = (m > 40) ? 40 : m;
            m = (m < 2) ? 2 : m;
            s0 = 0;
            for (i = 0; i < n; i++)
            {
                v = p.Y[i] - p.Mean;
                s0 += v * v;
            }
            s0 = (s0 < 1.0e-18) ? 1.0 : s0;
            best = 0;
            bestL = 1;
            for (lag = 1; lag <= m; lag++)
            {
                s = 0;
                for (i = 0; i < (n - lag); i++)
                {
                    s += (p.Y[i] - p.Mean) * (p.Y[i + lag] - p.Mean);
                }
                s = s / s0;
                switch (s > best ? 1 : 0)
                {
                    case 1:
                        best = s;
                        bestL = lag;
                        break;
                    default:
                        break;
                }
            }
            p.AcPeak = best;
            p.AcLagS = bestL / Math.Max(p.Fs, 1.0e-6);
        }

        private static void Fft2(double[] re, double[] im, int n)
        {
            int i;
            int j;
            int k;
            int step;
            int m;
            double ur;
            double ui;
            double wr;
            double wi;
            double tr;
            double ti;
            double ang;
            double nr;
            j = 0;
            for (i = 0; i < n; i++)
            {
                switch (i < j ? 1 : 0)
                {
                    case 1:
                        tr = re[i];
                        re[i] = re[j];
                        re[j] = tr;
                        ti = im[i];
                        im[i] = im[j];
                        im[j] = ti;
                        break;
                    default:
                        break;
                }
                k = n >> 1;
                while ((k >= 1) && (j >= k))
                {
                    j -= k;
                    k >>= 1;
                }
                j += k;
            }
            for (step = 1; step < n; step <<= 1)
            {
                m = step << 1;
                ang = -2.0 * Math.PI / m;
                wr = Math.Cos(ang);
                wi = Math.Sin(ang);
                for (k = 0; k < n; k += m)
                {
                    ur = 1;
                    ui = 0;
                    for (i = 0; i < step; i++)
                    {
                        tr = (ur * re[k + i + step]) - (ui * im[k + i + step]);
                        ti = (ur * im[k + i + step]) + (ui * re[k + i + step]);
                        re[k + i + step] = re[k + i] - tr;
                        im[k + i + step] = im[k + i] - ti;
                        re[k + i] += tr;
                        im[k + i] += ti;
                        nr = (ur * wr) - (ui * wi);
                        ui = (ur * wi) + (ui * wr);
                        ur = nr;
                    }
                }
            }
        }

        #endregion

        #region 结论文本

        private static string MakeMsg(t_SigPack p)
        {
            StringBuilder sb;
            string tone;
            tone = "交流能量偏中频，过程变化为主。";
            switch ((p.HiPct >= 45) || (p.Jump >= 2) || (p.Kurt > 2) ? 1 : 0)
            {
                case 1:
                    tone = "交流里高频/毛刺偏多，先排除干扰再当泄漏。";
                    break;
                default:
                    switch (p.LowPct >= 55 ? 1 : 0)
                    {
                        case 1:
                            tone = "交流能量集中在低频（不含直流），更像慢漂或缓变浓度。";
                            break;
                        default:
                            break;
                    }
                    break;
            }
            sb = new StringBuilder();
            sb.Append(tone);
            sb.Append(" fs=" + F(p.Fs) + " Hz，奈奎斯特 " + F(p.Nyq) + " Hz。");
            switch ((p.JitMs > (0.25 * p.DtMs)) && (p.DtMs > 1) ? 1 : 0)
            {
                case 1:
                    sb.Append(" 采样抖动 " + F(p.JitMs) + " ms，频谱仅供参考。");
                    break;
                default:
                    break;
            }
            switch (p.AcPeak >= 0.40 ? 1 : 0)
            {
                case 1:
                    sb.Append(" 自相关次峰 r=" + F(p.AcPeak)
                        + " @ " + F(p.AcLagS) + " s，可能有周期干扰。");
                    break;
                default:
                    break;
            }
            return sb.ToString();
        }

        private static bool Good(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private static string F(double v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
