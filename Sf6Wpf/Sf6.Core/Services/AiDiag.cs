using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ModbusASCIIClient.Services
{
    public sealed class t_DiagIn
    {
        public IList<double> Conc;
        public IList<double> Temp;
        public IList<double> Corr;
        public IList<double> Raw;
        public IList<double> Med;
        public IList<double> Kal;
        public IList<double> Mk;
        public IList<double> Std;
        public t_PipeSnap Pipe;
        public double Alarm;
        public double ConcK = 0.01;
        public double TempK = 0.1;
        public double T0 = 25;
        public bool CorrOn;
        public int CorrMode;
        public int Filt0065;
        public ushort Flag;
        public string FlagText = "";
        public bool EnMed;
        public bool EnKal;
        public bool EnMk;
        public bool EnStd;
        public double LastC = double.NaN;
        public double LastT = double.NaN;
        public short LastCr;
        public short LastTr;
        public int HasRaw;
        public int Conn;
        public int MonOn;
        public int LinkPhase;
        public int FailCnt;
        public string LinkText = "";
        public string AlmText = "";
        public int AlmHit;
        public string Tx = "";
        public string Rx = "";
        public double K1;
        public string SigText = "";
        public string NoiseText = "";
        public string CoefText = "";
        public string FacText = "";
        public string FaText = "";
        public int WorkMode;
        public int NoiseZeroOk;
        public int NoiseSpanOk;
        public int CoefOk;
    }

    // ==================== 区域：本地预判（先算再问） ====================
    /* 斜率/跳变/离群/均差先本地算好，再作为【机器预判】交给 DeepSeek。 */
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
            t_DiagIn x;
            x = new t_DiagIn();
            x.Conc = conc;
            x.Temp = temp;
            x.Raw = raw;
            x.Med = med;
            x.Kal = kal;
            x.Pipe = pipe;
            x.Alarm = alarm;
            return Diag_Pack(x);
        }

        public static string Diag_Pack(t_DiagIn x)
        {
            t_DiagIn d;
            StringBuilder sb;
            d = (x != null) ? x : new t_DiagIn();
            sb = new StringBuilder();
            sb.AppendLine("【机器预判】以下数字由上位机算出，回答必须引用，禁止编造。");
            sb.AppendLine(Feat("浓度", d.Conc, d.Alarm));
            sb.AppendLine(Feat("温度", d.Temp, 0));
            sb.AppendLine(Feat("修正浓度", d.Corr, 0));
            sb.AppendLine(Feat("滤波原始", d.Raw, 0));
            sb.AppendLine(Lag("中值+一阶滞后", d.Raw, d.Med));
            sb.AppendLine(Lag("卡尔曼", d.Raw, d.Kal));
            sb.AppendLine(Lag("中值+卡尔曼", d.Raw, d.Mk));
            sb.AppendLine(Lag("718标准", d.Raw, d.Std));
            sb.AppendLine(UnitLine(d));
            sb.AppendLine(CorrLine(d));
            sb.AppendLine(FlagLine(d));
            sb.AppendLine(RelLine(d));
            sb.AppendLine(LinkLine(d));
            sb.AppendLine(AlmLine(d));
            sb.AppendLine(FrameLine(d));
            sb.AppendLine(Pipe(d.Pipe));
            sb.AppendLine(Verdict(d));
            sb.AppendLine(string.IsNullOrEmpty(d.SigText) ? "信号分析：尚未计算" : d.SigText);
            sb.AppendLine(string.IsNullOrEmpty(d.NoiseText) ? "噪声：尚未计算" : d.NoiseText);
            sb.AppendLine(string.IsNullOrEmpty(d.FaText) ? "FA/C：尚未刷新" : d.FaText);
            sb.AppendLine(string.IsNullOrEmpty(d.CoefText) ? "浓度系数：尚未汇总" : d.CoefText);
            sb.AppendLine(string.IsNullOrEmpty(d.FacText) ? "出厂检验：页未加载" : d.FacText);
            sb.AppendLine(Tail("浓度最近", d.Conc, 20));
            sb.AppendLine(Tail("原始最近", d.Raw, 16));
            return sb.ToString();
        }

        public static string Diag_Verdict(t_DiagIn x)
        {
            return Verdict((x != null) ? x : new t_DiagIn());
        }

        public static string[] Diag_Next(t_DiagIn x)
        {
            t_DiagIn d;
            List<string> xs;
            string[] a;
            d = (x != null) ? x : new t_DiagIn();
            xs = new List<string>();
            PushHit(xs, DualRule(d), "探头和上位机是不是滤了两遍？该关 0x0065 还是关上位机滤波？");
            PushHit(xs, FlagRule(d), "FLAGS 异常位怎么处理？要不要等预热结束再测？");
            PushHit(xs, UnitRule(d), "ConcK/TempK 该用 0.01 还是 0.1？请对照十进制与物理值。");
            PushHit(xs, DriftRule(d), "若是温漂，T0 和温补系数怎么设？");
            PushHit(xs, LagRule(d), "滤波滞后明显的话，该关哪一路或改哪组参数？");
            PushHit(xs, SigRule(d), "高频毛刺多还是低频慢漂？频谱能量在哪一段？");
            PushHit(xs, LinkRule(d), "通信掉线该先查串口、地址还是供电？");
            PushHit(xs, ((d.NoiseZeroOk == 0) || (d.NoiseSpanOk == 0))
                ? "噪声满度未定" : "", "噪声 %FS 还没记零气或满度幅值，该先通哪一种气？");
            PushHit(xs, (d.CoefOk == 0) ? "浓度系数未齐" : "", "浓度系数还缺哪一项？");
            switch (xs.Count > 0 ? 1 : 0)
            {
                case 0:
                    xs.Add("当前读数是否平稳？有没有必要开监控再采一段？");
                    xs.Add("FLAGS 和 0x0065 现在是什么状态？");
                    break;
                default:
                    break;
            }
            a = xs.ToArray();
            switch (a.Length > 4 ? 1 : 0)
            {
                case 1:
                    Array.Resize(ref a, 4);
                    break;
                default:
                    break;
            }
            return a;
        }

        public static bool Diag_NeedReason(string q)
        {
            bool need;
            string s;
            s = q ?? "";
            need = (s.Trim().Length >= 4);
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
                    lab = new[] { "物理→线性", "线性→中值", "中值→一阶", "一阶→精密", "精密→显示" };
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
                        + " 精密=" + F(x.Kal) + " 显示=" + F(x.Disp)
                        + " 窗=" + x.Win + " α=" + F(x.Alpha)
                        + " 最大落差=" + lab[mx] + "(" + F(d[mx]) + ")"
                        + ((d[mx] < 0.05) ? " 各级接近" : " 优先查这一级");
                    break;
            }
            return s;
        }

        private static string UnitLine(t_DiagIn d)
        {
            int host;
            int dual;
            string names;
            host = (d.EnMed || d.EnKal || d.EnMk || d.EnStd) ? 1 : 0;
            dual = ((host == 1) && (d.Filt0065 == 1)) ? 1 : 0;
            names = "";
            names = d.EnMed ? "中值一阶" : names;
            names = d.EnKal ? ((names.Length > 0) ? (names + "+卡尔曼") : "卡尔曼") : names;
            names = d.EnMk ? ((names.Length > 0) ? (names + "+MK") : "MK") : names;
            names = d.EnStd ? ((names.Length > 0) ? (names + "+718标准") : "718标准") : names;
            names = (names.Length > 0) ? names : "关";
            return "ConcK=" + d.ConcK.ToString("G5", CultureInfo.InvariantCulture)
                + " TempK=" + d.TempK.ToString("G5", CultureInfo.InvariantCulture)
                + " 0065=" + ((d.Filt0065 == 1) ? "滤波" : "原始")
                + " 上位机滤波=" + names
                + " 双滤波=" + ((dual == 1) ? "是" : "否");
        }

        private static string CorrLine(t_DiagIn d)
        {
            string m;
            m = "关";
            switch (d.CorrOn ? d.CorrMode : -1)
            {
                case 0:
                    m = "一阶";
                    break;
                case 1:
                    m = "二阶";
                    break;
                case 2:
                    m = "比例";
                    break;
                default:
                    break;
            }
            return "温补=" + m + " T0=" + F(d.T0) + "℃";
        }

        private static string FlagLine(t_DiagIn d)
        {
            return "FLAGS=0x" + d.Flag.ToString("X4") + " "
                + (string.IsNullOrEmpty(d.FlagText) ? "尚未读取" : d.FlagText);
        }

        private static string RelLine(t_DiagIn d)
        {
            t_RelPack p;
            double[] c;
            double[] t;
            double[] k;
            int n;
            double r;
            c = ArrOf(d.Conc, 400);
            t = ArrOf(d.Temp, 400);
            k = ArrOf(d.Corr, 400);
            n = c.Length;
            n = (t.Length < n) ? t.Length : n;
            n = (k.Length < n) ? k.Length : n;
            p = TempCorr.RelPack(0, d.T0, d.CorrMode, d.K1, 0, c, t, k, n);
            r = Pearson(d.Conc, d.Temp);
            return "温差关系 T0=" + F(p.T0) + "℃ C0=" + F(p.C0)
                + "ppm n=" + p.N + " 斜率ΔC/ΔT="
                + p.Slope.ToString("F4", CultureInfo.InvariantCulture) + " ppm/℃"
                + " 相关r=" + (double.IsNaN(r) ? "-" : F(r));
        }

        private static string LinkLine(t_DiagIn d)
        {
            return "连接=" + ((d.Conn == 1) ? "是" : "否")
                + " 监控=" + ((d.MonOn == 1) ? "开" : "关")
                + " 链路=" + (string.IsNullOrEmpty(d.LinkText) ? "未知" : d.LinkText)
                + " FailCnt=" + d.FailCnt;
        }

        private static string AlmLine(t_DiagIn d)
        {
            string s;
            s = string.IsNullOrWhiteSpace(d.AlmText) ? "告警：无" : d.AlmText.Trim();
            s = (s.Length > 240) ? (s.Substring(0, 240) + "...") : s;
            return s.Replace("\r", " ").Replace("\n", " | ");
        }

        private static string FrameLine(t_DiagIn d)
        {
            return "末帧 TX=" + Clip(d.Tx, 72) + " RX=" + Clip(d.Rx, 72);
        }

        private static string Verdict(t_DiagIn d)
        {
            StringBuilder sb;
            int n;
            sb = new StringBuilder();
            n = 0;
            n += AddHit(sb, n, DualRule(d));
            n += AddHit(sb, n, FlagRule(d));
            n += AddHit(sb, n, UnitRule(d));
            n += AddHit(sb, n, DriftRule(d));
            n += AddHit(sb, n, CorrRule(d));
            n += AddHit(sb, n, LagRule(d));
            n += AddHit(sb, n, JumpRule(d));
            n += AddHit(sb, n, SigRule(d));
            n += AddHit(sb, n, AlmRule(d));
            n += AddHit(sb, n, LinkRule(d));
            switch (n)
            {
                case 0:
                    sb.AppendLine("暂无异常线索：读数平稳或数据不足。");
                    break;
                default:
                    break;
            }
            return "【机器结论】" + n + " 条（须逐条同意或反驳）\r\n" + sb.ToString().TrimEnd();
        }

        private static int AddHit(StringBuilder sb, int n, string line)
        {
            int add;
            add = 0;
            switch (string.IsNullOrEmpty(line) ? 1 : 0)
            {
                case 0:
                    sb.AppendLine((n + 1) + ". " + line);
                    add = 1;
                    break;
                default:
                    break;
            }
            return add;
        }

        private static void PushHit(List<string> xs, string rule, string q)
        {
            switch (string.IsNullOrEmpty(rule) ? 1 : 0)
            {
                case 0:
                    xs.Add(q);
                    break;
                default:
                    break;
            }
        }

        private static string SigRule(t_DiagIn d)
        {
            string t;
            string s;
            s = "";
            t = d.SigText ?? "";
            switch ((t.IndexOf("高频", StringComparison.Ordinal) >= 0)
                || (t.IndexOf("毛刺", StringComparison.Ordinal) >= 0)
                || (t.IndexOf("低频", StringComparison.Ordinal) >= 0) ? 1 : 0)
            {
                case 1:
                    s = (t.Length > 160) ? (t.Substring(0, 160) + "...") : t;
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string DualRule(t_DiagIn d)
        {
            int host;
            string s;
            host = (d.EnMed || d.EnKal || d.EnMk || d.EnStd) ? 1 : 0;
            s = "";
            switch (((host == 1) && (d.Filt0065 == 1)) ? 1 : 0)
            {
                case 1:
                    s = "双滤波：探头 0x0065=滤波，且上位机滤波已开，峰值会被压两次。";
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string FlagRule(t_DiagIn d)
        {
            string s;
            s = "";
            switch (string.IsNullOrWhiteSpace(d.FlagText) ? 1 : 0)
            {
                case 1:
                    s = "尚未读取 FLAGS(0x0009)，自检前应先读。";
                    break;
                default:
                    switch (((Bit(d.Flag, 15) == 1) || (Bit(d.Flag, 12) == 1)
                        || (Bit(d.Flag, 13) == 1) || (Bit(d.Flag, 2) == 1)
                        || (Bit(d.Flag, 1) == 1) || (Bit(d.Flag, 5) == 1)) ? 1 : 0)
                    {
                        case 1:
                            s = "FLAGS 异常：" + d.FlagText
                                + ((Bit(d.Flag, 1) == 1) || (Bit(d.Flag, 5) == 1)
                                    ? " 预热/启动未完成，浓度勿当真。" : "");
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return s;
        }

        private static string UnitRule(t_DiagIn d)
        {
            string s;
            s = "";
            switch (((Near(d.ConcK, 0.01) == 0) && (Near(d.ConcK, 0.1) == 0)) ? 1 : 0)
            {
                case 1:
                    s = "ConcK=" + d.ConcK.ToString("G5", CultureInfo.InvariantCulture)
                        + " 不是常用 0.01/0.1，物理值可能差十倍。";
                    break;
                default:
                    break;
            }
            switch (((Near(d.TempK, 0.1) == 0) && (Near(d.TempK, 0.01) == 0)) ? 1 : 0)
            {
                case 1:
                    s = (s.Length > 0) ? (s + " ") : s;
                    s += "TempK=" + d.TempK.ToString("G5", CultureInfo.InvariantCulture)
                        + " 不是常用 0.1。";
                    break;
                default:
                    break;
            }
            switch ((d.HasRaw == 1) && Good(d.LastC) ? 1 : 0)
            {
                case 1:
                    s = UnitRaw(d, s);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string UnitRaw(t_DiagIn d, string old)
        {
            double e01;
            double e10;
            double ek;
            string s;
            s = old;
            e01 = Math.Abs(d.LastC - (d.LastCr * 0.01));
            e10 = Math.Abs(d.LastC - (d.LastCr * 0.1));
            ek = Math.Abs(d.LastC - (d.LastCr * d.ConcK));
            switch (((ek > 0.5) && (Math.Min(e01, e10) + 0.2 < ek)) ? 1 : 0)
            {
                case 1:
                    s = (s.Length > 0) ? (s + " ") : s;
                    s += "末浓度=" + F(d.LastC) + " 与 ConcRaw×ConcK 对不上（×0.01差="
                        + F(e01) + " ×0.1差=" + F(e10) + "）。";
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string DriftRule(t_DiagIn d)
        {
            double r;
            t_Feat fc;
            string s;
            s = "";
            r = Pearson(d.Conc, d.Temp);
            fc = Calc(d.Conc);
            switch (double.IsNaN(r) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((Math.Abs(r) >= 0.70) && (fc.N >= 8) ? 1 : 0)
                    {
                        case 1:
                            s = "浓度与温度相关 r=" + F(r) + "，更像温漂而不是泄漏。";
                            break;
                        default:
                            switch ((Math.Abs(r) <= 0.25) && (Math.Abs(fc.Slope) > Math.Max(0.01, 0.15 * fc.Std)) ? 1 : 0)
                            {
                                case 1:
                                    s = "浓度在变且与温度几乎无关 r=" + F(r) + "，更像真实浓度变化。";
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    break;
            }
            return s;
        }

        private static string CorrRule(t_DiagIn d)
        {
            t_RelPack p;
            double[] c;
            double[] t;
            double[] k;
            int n;
            string s;
            s = "";
            c = ArrOf(d.Conc, 400);
            t = ArrOf(d.Temp, 400);
            k = ArrOf(d.Corr, 400);
            n = c.Length;
            n = (t.Length < n) ? t.Length : n;
            n = (k.Length < n) ? k.Length : n;
            p = TempCorr.RelPack(0, d.T0, d.CorrMode, d.K1, 0, c, t, k, n);
            switch ((!d.CorrOn) && (p.N >= 8) && (Math.Abs(p.Slope) > 0.30) ? 1 : 0)
            {
                case 1:
                    s = "未开温补，但 ΔC/ΔT="
                        + p.Slope.ToString("F3", CultureInfo.InvariantCulture)
                        + " ppm/℃，温漂可能已经进浓度。";
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string LagRule(t_DiagIn d)
        {
            string s;
            s = "";
            s = PickLag(s, d.EnMed, "中值一阶", d.Raw, d.Med);
            s = PickLag(s, d.EnKal, "卡尔曼", d.Raw, d.Kal);
            s = PickLag(s, d.EnMk, "MK", d.Raw, d.Mk);
            s = PickLag(s, d.EnStd, "718标准", d.Raw, d.Std);
            return s;
        }

        private static string PickLag(string old, bool on, string name, IList<double> raw, IList<double> filt)
        {
            string one;
            string s;
            s = old;
            one = "";
            switch (on ? 1 : 0)
            {
                case 1:
                    one = Lag(name, raw, filt);
                    switch ((one.IndexOf("有滞后", StringComparison.Ordinal) >= 0) ? 1 : 0)
                    {
                        case 1:
                            s = (s.Length > 0) ? (s + "；" + one) : one;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string JumpRule(t_DiagIn d)
        {
            t_Feat f;
            string s;
            s = "";
            f = Calc(d.Conc);
            switch ((f.Jump >= 2) || (f.Out >= 2) ? 1 : 0)
            {
                case 1:
                    s = "浓度有尖峰/离群：跳变=" + f.Jump + " 离群=" + f.Out + "，先排除毛刺再当泄漏。";
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string AlmRule(t_DiagIn d)
        {
            t_Feat f;
            string s;
            s = "";
            f = Calc(d.Conc);
            switch ((d.AlmHit == 1) || ((d.Alarm > 0) && (f.N > 0) && (f.Last >= d.Alarm)) ? 1 : 0)
            {
                case 1:
                    s = "告警：末浓度=" + F(f.Last) + " 阈=" + F(d.Alarm)
                        + ((d.AlmHit == 1) ? "，近期有超限边沿。" : "，当前已超限。");
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string LinkRule(t_DiagIn d)
        {
            string s;
            s = "";
            switch (d.Conn)
            {
                case 0:
                    s = "串口未连接，云端只能根据缓存猜，结论不可靠。";
                    break;
                default:
                    switch ((d.LinkPhase == (int)t_LinkPhase.Dropped)
                        || (d.LinkPhase == (int)t_LinkPhase.GaveUp)
                        || (d.LinkPhase == (int)t_LinkPhase.Retrying)
                        || (d.FailCnt >= 3) ? 1 : 0)
                    {
                        case 1:
                            s = "通信不稳：" + (string.IsNullOrEmpty(d.LinkText) ? ("FailCnt=" + d.FailCnt) : d.LinkText)
                                + "，先恢复链路再谈浓度。";
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return s;
        }

        private static double Pearson(IList<double> a, IList<double> b)
        {
            int n;
            int i;
            int from;
            int used;
            double sx;
            double sy;
            double sxx;
            double syy;
            double sxy;
            double x;
            double y;
            double den;
            double r;

            r = double.NaN;
            n = MinLen(a, b);
            from = (n > 80) ? (n - 80) : 0;
            used = 0;
            sx = 0;
            sy = 0;
            sxx = 0;
            syy = 0;
            sxy = 0;
            for (i = from; i < n; i++)
            {
                x = a[i];
                y = b[i];
                switch (Good(x) && Good(y) ? 1 : 0)
                {
                    case 1:
                        used++;
                        sx += x;
                        sy += y;
                        sxx += x * x;
                        syy += y * y;
                        sxy += x * y;
                        break;
                    default:
                        break;
                }
            }
            switch (used >= 8 ? 1 : 0)
            {
                case 1:
                    den = Math.Sqrt(Math.Max(0, (used * sxx) - (sx * sx))
                        * Math.Max(0, (used * syy) - (sy * sy)));
                    r = (den < 1.0e-12) ? double.NaN : (((used * sxy) - (sx * sy)) / den);
                    break;
                default:
                    break;
            }
            return r;
        }

        private static int Bit(ushort f, int i)
        {
            return (f >> i) & 1;
        }

        private static int Near(double v, double t)
        {
            return (Math.Abs(v - t) <= ((0.15 * Math.Abs(t)) + 1.0e-9)) ? 1 : 0;
        }

        private static string Clip(string t, int n)
        {
            string s;
            s = t ?? "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            switch ((s.Length == 0) ? 1 : 0)
            {
                case 1:
                    s = "(空)";
                    break;
                default:
                    switch (s.Length > n ? 1 : 0)
                    {
                        case 1:
                            s = s.Substring(0, n) + "...";
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return s;
        }

        private static double[] ArrOf(IList<double> xs, int cap)
        {
            int n;
            int i;
            int start;
            double[] a;
            n = (xs != null) ? xs.Count : 0;
            n = (n > cap) ? cap : n;
            a = new double[n];
            start = ((xs != null) ? xs.Count : 0) - n;
            for (i = 0; i < n; i++)
            {
                a[i] = xs[start + i];
            }
            return a;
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
