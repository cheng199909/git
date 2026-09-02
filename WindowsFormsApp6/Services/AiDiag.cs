using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：本地预判（先算再问） ====================
    public static class AiDiag
    {
        #region 对外 Diag_

        public static string Diag_Pack(
            IList<double> conc,
            IList<double> temp,
            IList<double> raw,
            IList<double> med,
            IList<double> kal,
            t_PipeSnap pipe,
            double alarm)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("【机器预判】以下数字由上位机算出，回答必须引用，禁止编造。");
            sb.AppendLine(Feat("浓度", conc, alarm));
            sb.AppendLine(Feat("温度", temp, 0));
            sb.AppendLine(Feat("滤波原始", raw, 0));
            sb.AppendLine(Lag("中值+一阶滞后", raw, med));
            sb.AppendLine(Lag("卡尔曼", raw, kal));
            sb.AppendLine(Pipe(pipe));
            sb.AppendLine(Tail("浓度最近", conc, 20));
            sb.AppendLine(Tail("原始最近", raw, 16));
            return sb.ToString();
        }

        public static bool Diag_NeedReason(string q)
        {
            bool need;
            string s;
            s = q ?? "";
            need = (s.IndexOf("尖峰", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("毛刺", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("漂移", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("拖尾", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("卡哪", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("告警", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("操作", StringComparison.Ordinal) >= 0)
                || (s.IndexOf("记录", StringComparison.Ordinal) >= 0);
            return need;
        }

        #endregion

        #region 内部

        private static string Feat(string name, IList<double> xs, double alarm)
        {
            t_Feat f;
            StringBuilder sb;
            f = Calc(xs);
            sb = new StringBuilder();
            switch (f.N > 0 ? 1 : 0)
            {
                case 0:
                    sb.Append(name + "：无有效点");
                    break;
                default:
                    sb.Append(name + " n=" + f.N
                        + " 末=" + F(f.Last)
                        + " min=" + F(f.Min)
                        + " max=" + F(f.Max)
                        + " 均=" + F(f.Mean)
                        + " σ=" + F(f.Std)
                        + " 斜率=" + F(f.Slope) + "/点"
                        + " 跳变=" + f.Jump
                        + " 离群=" + f.Out);
                    sb.Append(" 走势=" + TrendWord(f));
                    switch (alarm > 0 ? 1 : 0)
                    {
                        case 1:
                            sb.Append(" 距阈=" + F(f.Last - alarm)
                                + (f.Last >= alarm ? " 已超限" : " 未超限"));
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return sb.ToString();
        }

        private static string Lag(string name, IList<double> raw, IList<double> filt)
        {
            int n;
            int i;
            int used;
            double d;
            double sum;
            double last;
            string s;

            n = MinLen(raw, filt);
            used = 0;
            sum = 0;
            last = 0;
            for (i = Math.Max(0, n - 40); i < n; i++)
            {
                switch (Good(raw[i]) && Good(filt[i]) ? 1 : 0)
                {
                    case 1:
                        d = Math.Abs(raw[i] - filt[i]);
                        sum += d;
                        last = raw[i] - filt[i];
                        used++;
                        break;
                    default:
                        break;
                }
            }
            switch (used > 0 ? 1 : 0)
            {
                case 0:
                    s = name + "滞后：无法比较";
                    break;
                default:
                    s = name + " 均差=" + F(sum / used)
                        + " 末差(原-滤)=" + F(last)
                        + " " + ((Math.Abs(last) > 0.15) ? "有滞后/压峰" : "跟随尚可");
                    break;
            }
            return s;
        }

        private static string Pipe(t_PipeSnap p)
        {
            string s;
            double[] d;
            string[] lab;
            int i;
            int mx;
            t_PipeSnap x;

            x = p ?? new t_PipeSnap();
            switch (x.Ok ? 1 : 0)
            {
                case 0:
                    s = "718链路：无快照（请先在数据链路页点「分析数据链路」）";
                    break;
                default:
                    d = new[]
                    {
                        Math.Abs(x.Lin - x.Phys),
                        Math.Abs(x.Med - x.Lin),
                        Math.Abs(x.Iir - x.Med),
                        Math.Abs(x.Kal - x.Iir),
                        Math.Abs(x.Disp - x.Kal)
                    };
                    lab = new[] { "物理→线性", "线性→中值", "中值→一阶", "一阶→卡尔曼", "卡尔曼→显示" };
                    mx = 0;
                    for (i = 1; i < d.Length; i++)
                    {
                        switch (d[i] > d[mx] ? 1 : 0)
                        {
                            case 1:
                                mx = i;
                                break;
                            default:
                                break;
                        }
                    }
                    s = "718链路 HEX=0x" + x.Hex + " DEC=" + x.Dec
                        + " 物理=" + F(x.Phys) + " 线性=" + F(x.Lin)
                        + " 中值=" + F(x.Med) + " 一阶=" + F(x.Iir)
                        + " 卡尔曼=" + F(x.Kal) + " 显示=" + F(x.Disp)
                        + " 窗=" + x.Win + " α=" + F(x.Alpha)
                        + " 最大落差=" + lab[mx] + "(" + F(d[mx]) + ")"
                        + ((d[mx] < 0.05) ? " 各级接近" : " 优先查这一级");
                    break;
            }
            return s;
        }

        private static string Tail(string name, IList<double> xs, int k)
        {
            int n;
            int from;
            int i;
            StringBuilder sb;

            n = (xs != null) ? xs.Count : 0;
            from = (n > k) ? (n - k) : 0;
            sb = new StringBuilder();
            sb.Append(name + "(" + (n - from) + "): ");
            switch (n > 0 ? 1 : 0)
            {
                case 0:
                    sb.Append("(空)");
                    break;
                default:
                    for (i = from; i < n; i++)
                    {
                        if (i > from) { sb.Append(','); }
                        sb.Append(Good(xs[i]) ? F(xs[i]) : "-");
                    }
                    break;
            }
            return sb.ToString();
        }

        private sealed class t_Feat
        {
            public int N;
            public double Last;
            public double Min;
            public double Max;
            public double Mean;
            public double Std;
            public double Slope;
            public int Jump;
            public int Out;
        }

        private static t_Feat Calc(IList<double> xs)
        {
            t_Feat f = new t_Feat();
            int n;
            int i;
            int from;
            double v;
            double sum;
            double var;
            double sx;
            double sy;
            double sxx;
            double sxy;
            double meanD;
            double prev;
            int k;

            n = (xs != null) ? xs.Count : 0;
            from = (n > 80) ? (n - 80) : 0;
            sum = 0;
            k = 0;
            prev = double.NaN;
            for (i = from; i < n; i++)
            {
                v = xs[i];
                switch (Good(v) ? 1 : 0)
                {
                    case 1:
                        switch (k)
                        {
                            case 0:
                                f.Min = v;
                                f.Max = v;
                                break;
                            default:
                                if (v < f.Min) { f.Min = v; }
                                if (v > f.Max) { f.Max = v; }
                                break;
                        }
                        f.Last = v;
                        sum += v;
                        k++;
                        break;
                    default:
                        break;
                }
            }
            f.N = k;
            switch (k > 0 ? 1 : 0)
            {
                case 1:
                    f.Mean = sum / k;
                    break;
                default:
                    break;
            }
            var = 0;
            sx = 0;
            sy = 0;
            sxx = 0;
            sxy = 0;
            meanD = 0;
            k = 0;
            for (i = from; i < n; i++)
            {
                v = xs[i];
                switch (Good(v) ? 1 : 0)
                {
                    case 1:
                        var += (v - f.Mean) * (v - f.Mean);
                        sx += k;
                        sy += v;
                        sxx += k * k;
                        sxy += k * v;
                        switch (Good(prev) ? 1 : 0)
                        {
                            case 1:
                                meanD += Math.Abs(v - prev);
                                break;
                            default:
                                break;
                        }
                        prev = v;
                        k++;
                        break;
                    default:
                        break;
                }
            }
            switch (k > 1 ? 1 : 0)
            {
                case 1:
                    f.Std = Math.Sqrt(var / k);
                    f.Slope = ((k * sxy) - (sx * sy)) / Math.Max(1e-9, (k * sxx) - (sx * sx));
                    meanD = meanD / (k - 1);
                    break;
                default:
                    break;
            }
            prev = double.NaN;
            k = 0;
            for (i = from; i < n; i++)
            {
                v = xs[i];
                switch (Good(v) ? 1 : 0)
                {
                    case 1:
                        switch ((f.Std > 1e-6) && (Math.Abs(v - f.Mean) > (3.0 * f.Std)) ? 1 : 0)
                        {
                            case 1:
                                f.Out++;
                                break;
                            default:
                                break;
                        }
                        switch (Good(prev) && (Math.Abs(v - prev) > Math.Max(0.20, 2.5 * meanD)) ? 1 : 0)
                        {
                            case 1:
                                f.Jump++;
                                break;
                            default:
                                break;
                        }
                        prev = v;
                        k++;
                        break;
                    default:
                        break;
                }
            }
            return f;
        }

        private static string TrendWord(t_Feat f)
        {
            string w;
            w = "平稳";
            switch ((f.Jump >= 2) || (f.Out >= 2) ? 1 : 0)
            {
                case 1:
                    w = "有尖峰/毛刺";
                    break;
                default:
                    switch (Math.Abs(f.Slope) > Math.Max(0.01, 0.15 * f.Std) ? 1 : 0)
                    {
                        case 1:
                            w = (f.Slope > 0) ? "缓慢上升" : "缓慢下降";
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return w;
        }

        private static int MinLen(IList<double> a, IList<double> b)
        {
            int na;
            int nb;
            na = (a != null) ? a.Count : 0;
            nb = (b != null) ? b.Count : 0;
            return (na < nb) ? na : nb;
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
