using System;
using System.Collections.Generic;
using ModbusASCIIClient.Models;
using ScottPlot;
using ScottPlot.Plottables;
using ScottPlot.TickGenerators;
using ScottPlot.WPF;

namespace Sf6.Wpf
{
    // ==================== 区域：类型 ====================
    /* Kind: 0曲线 1折线 2散点。 */

    public sealed class t_Skin
    {
        public int Kind = 1;
        public string Hex = "#1E88E5";
        public float Mark = 5;
    }

    // ==================== 区域：ScottPlot 增量曲线 ====================
    /* 左轴 ppm，右轴 ℃/% ，axis=2 为幅值增量 Δ count。
     * Cap 为数据窗口（最大 10000）；绘图最多 MaxDraw 点，超出均匀抽稀，避免卡顿。 */
    public sealed class ChartLive
    {
        #region 类型

        private sealed class t_Line
        {
            public Scatter Plot;
            public double[] Xs;
            public double[] Ys;
            public int Axis;
        }

        #endregion

        #region 字段

        private const int MaxDraw = 2500;
        private readonly WpfPlot View;
        private readonly Dictionary<string, t_Line> Map = new Dictionary<string, t_Line>();
        private readonly Dictionary<string, t_Skin> Skin = new Dictionary<string, t_Skin>();
        private readonly Dictionary<string, VerticalLine> VLine = new Dictionary<string, VerticalLine>();
        public int Cap = 400;
        private DateTime NextDraw = DateTime.MinValue;
        private string LeftName = "ppm";
        private string RightName = "℃ / %";
        private string BotName = "时间";
        private int AxKind;
        private IYAxis AmpAx;
        private IYAxis RegAx;
        private HorizontalLine BandHi;
        private HorizontalLine BandLo;
        private int BandAxis;
        private bool BandOn;
        private double BandY1 = double.NaN;
        private double BandY2 = double.NaN;
        private Marker MkA;
        private Marker MkB;
        private Scatter PickLn;
        private readonly double[] LnX = new double[2];
        private readonly double[] LnY = new double[2];
        private bool ShowLn;
        private bool HasA;
        private bool HasB;
        private double PaX;
        private double PaY;
        private double PbX;
        private double PbY;
        private int PickAxis;
        private int ZoomHold;
        private int YSet;
        /* 1：每次刷新横纵轴都按当前曲线撑满。0：纵轴保持，成片超出才慢慢撑开。 */
        private int AutoY = 1;

        #endregion

        public ChartLive(WpfPlot view)
            : this(view, 0)
        {
        }

        public ChartLive(WpfPlot view, int xy)
        {
            View = view;
            AxKind = (xy != 0) ? 1 : 0;
            switch (AxKind)
            {
                case 1:
                    BotName = "温度差 ΔT (℃)";
                    LeftName = "浓度差 ΔC (ppm)";
                    RightName = "";
                    break;
                default:
                    break;
            }
            FillDef();
            ApplyAxis();
        }

        #region 对外 Ch_

        public void Ch_AxisName(string left, string right)
        {
            LeftName = left ?? "";
            RightName = right ?? "";
            ApplyAxis();
        }

        public void Ch_Xy(string xName, string yName)
        {
            AxKind = 1;
            BotName = xName ?? "";
            LeftName = yName ?? "";
            RightName = "";
            ApplyAxis();
        }

        public void Ch_Cap(int n)
        {
            int v;
            v = n;
            v = (v < 400) ? 400 : v;
            v = (v > 10000) ? 10000 : v;
            switch (v == Cap ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Cap = v;
                    Ch_Reset();
                    break;
            }
        }

        public void Ch_Skin(string id, int kind, string hex)
        {
            Ch_Skin(id, kind, hex, 5);
        }

        public void Ch_Skin(string id, int kind, string hex, float mark)
        {
            t_Skin s;
            t_Line line;
            s = new t_Skin();
            s.Kind = ((kind < 0) || (kind > 2)) ? 1 : kind;
            s.Hex = string.IsNullOrEmpty(hex) ? "#1E88E5" : hex;
            s.Mark = (mark < 1) ? 1 : mark;
            Skin[id] = s;
            switch (Map.TryGetValue(id, out line) && (line != null) && (line.Plot != null) ? 1 : 0)
            {
                case 1:
                    PaintSkin(id, line.Plot);
                    break;
                default:
                    break;
            }
        }

        public void Ch_Put(string id, string legend, RingBuffer<DateTime> ts, RingBuffer<double> ys)
        {
            Ch_Put(id, legend, ts, ys, 0);
        }

        /* axis=0 左轴 ppm；axis=1 右轴 ℃/%；axis=2 幅值 Δ count。 */
        public void Ch_Put(string id, string legend, RingBuffer<DateTime> ts, RingBuffer<double> ys, int axis)
        {
            int n;
            int start;
            int y0;
            int i;
            int dn;
            int draw;
            int src;
            t_Line line;
            switch ((ts == null) || (ys == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    n = ts.Count;
                    n = (ys.Count < n) ? ys.Count : n;
                    n = (n > Cap) ? Cap : n;
                    start = ts.Count - n;
                    y0 = ys.Count - n;
                    dn = DrawLen();
                    if (!Map.TryGetValue(id, out line) || (line.Axis != axis) || (line.Xs.Length != dn))
                    {
                        line = Make(id, legend, axis);
                    }
                    draw = (n <= dn) ? n : dn;
                    switch (n <= dn ? 1 : 0)
                    {
                        case 1:
                            for (i = 0; i < draw; i++)
                            {
                                line.Xs[i] = ts[start + i].ToOADate();
                                line.Ys[i] = ys[y0 + i];
                            }
                            break;
                        default:
                            for (i = 0; i < draw; i++)
                            {
                                src = (i * (n - 1)) / (draw - 1);
                                line.Xs[i] = ts[start + src].ToOADate();
                                line.Ys[i] = ys[y0 + src];
                            }
                            break;
                    }
                    line.Plot.LegendText = legend;
                    line.Plot.MaxRenderIndex = (draw > 0) ? (draw - 1) : 0;
                    line.Plot.IsVisible = true;
                    PaintSkin(id, line.Plot);
                    break;
            }
        }

        public void Ch_PutArr(string id, string legend, DateTime[] ts, double[] ys, int n)
        {
            Ch_PutArr(id, legend, ts, ys, n, 0);
        }

        public void Ch_PutArr(string id, string legend, DateTime[] ts, double[] ys, int n, int axis)
        {
            int i;
            int take;
            int start;
            int dn;
            int draw;
            int src;
            t_Line line;
            take = n;
            if (take > Cap) { take = Cap; }
            if (take < 0) { take = 0; }
            start = n - take;
            dn = DrawLen();
            if (!Map.TryGetValue(id, out line) || (line.Axis != axis) || (line.Xs.Length != dn))
            {
                line = Make(id, legend, axis);
            }
            draw = (take <= dn) ? take : dn;
            switch (take <= dn ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < draw; i++)
                    {
                        line.Xs[i] = ts[start + i].ToOADate();
                        line.Ys[i] = ys[start + i];
                    }
                    break;
                default:
                    for (i = 0; i < draw; i++)
                    {
                        src = (i * (take - 1)) / (draw - 1);
                        line.Xs[i] = ts[start + src].ToOADate();
                        line.Ys[i] = ys[start + src];
                    }
                    break;
            }
            line.Plot.LegendText = legend;
            line.Plot.MaxRenderIndex = (draw > 0) ? (draw - 1) : 0;
            line.Plot.IsVisible = true;
            PaintSkin(id, line.Plot);
        }

        public void Ch_PutXy(string id, string legend, double[] xs, double[] ys, int n)
        {
            int i;
            int take;
            int start;
            int dn;
            int draw;
            int src;
            t_Line line;
            take = n;
            take = (take > Cap) ? Cap : take;
            take = (take < 0) ? 0 : take;
            start = n - take;
            switch ((xs == null) || (ys == null) || (take < 1) ? 1 : 0)
            {
                case 1:
                    Ch_Show(id, false);
                    break;
                default:
                    dn = DrawLen();
                    switch (Map.TryGetValue(id, out line) && (line != null) && (line.Xs.Length == dn) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            line = Make(id, legend, 0);
                            break;
                    }
                    ApplyAxis();
                    draw = (take <= dn) ? take : dn;
                    switch (take <= dn ? 1 : 0)
                    {
                        case 1:
                            for (i = 0; i < draw; i++)
                            {
                                line.Xs[i] = xs[start + i];
                                line.Ys[i] = ys[start + i];
                            }
                            break;
                        default:
                            for (i = 0; i < draw; i++)
                            {
                                src = (i * (take - 1)) / (draw - 1);
                                line.Xs[i] = xs[start + src];
                                line.Ys[i] = ys[start + src];
                            }
                            break;
                    }
                    line.Plot.LegendText = legend;
                    line.Plot.MaxRenderIndex = draw - 1;
                    line.Plot.IsVisible = true;
                    PaintSkin(id, line.Plot);
                    break;
            }
        }

        public void Ch_Show(string id, bool on)
        {
            t_Line line;
            switch (Map.TryGetValue(id, out line) && (line != null) && (line.Plot != null) ? 1 : 0)
            {
                case 1:
                    line.Plot.IsVisible = on;
                    break;
                default:
                    break;
            }
        }

        public void Ch_VLine(string id, double x, string hex, string lab)
        {
            VerticalLine ln;
            string h;
            h = string.IsNullOrEmpty(hex) ? "#E67E22" : hex;
            switch (VLine.TryGetValue(id, out ln) && (ln != null) ? 1 : 0)
            {
                case 0:
                    ln = View.Plot.Add.VerticalLine(x);
                    VLine[id] = ln;
                    break;
                default:
                    break;
            }
            try
            {
                ln.Position = x;
                ln.LineColor = ScottPlot.Color.FromHex(h);
                ln.Text = lab ?? "";
                ln.IsVisible = true;
            }
            catch
            {
            }
        }

        public void Ch_VLineHide(string id)
        {
            VerticalLine ln;
            switch (VLine.TryGetValue(id, out ln) && (ln != null) ? 1 : 0)
            {
                case 1:
                    ln.IsVisible = false;
                    break;
                default:
                    break;
            }
        }

        public bool Ch_VLineHit(string id, float px, float py)
        {
            VerticalLine ln;
            Pixel pix;
            switch (VLine.TryGetValue(id, out ln) && (ln != null) && ln.IsVisible ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    try
                    {
                        pix = View.Plot.GetPixel(new Coordinates(ln.Position, 0), View.Plot.Axes.Bottom, View.Plot.Axes.Left);
                        return Math.Abs(pix.X - px) <= PickSlop();
                    }
                    catch
                    {
                        return false;
                    }
            }
        }

        public void Ch_UserZoom()
        {
            switch (AutoY == 1 ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ZoomHold = 1;
                    break;
            }
        }

        public void Ch_AutoY(int on)
        {
            AutoY = (on != 0) ? 1 : 0;
            ZoomHold = 0;
            switch (AutoY == 1 ? 1 : 0)
            {
                case 1:
                    YSet = 0;
                    break;
                default:
                    YSet = 1;
                    break;
            }
            NextDraw = DateTime.MinValue;
            Ch_Refresh();
        }

        public void Ch_ZoomReset()
        {
            ZoomHold = 0;
            YSet = 0;
            NextDraw = DateTime.MinValue;
            Ch_Refresh();
        }

        /* 横轴跟着新数据。纵轴保持，只有成片数据超出时才缓慢撑开。手动缩放后不再改轴。 */
        private void StickAxes()
        {
            switch (ZoomHold == 1 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (YSet == 0 ? 1 : 0)
            {
                case 1:
                    View.Plot.Axes.AutoScale();
                    YSet = 1;
                    return;
                default:
                    break;
            }
            FollowX();
            EaseY(View.Plot.Axes.Left, 0);
            EaseY(View.Plot.Axes.Right, 1);
            EaseY(AmpAx, 2);
            EaseY(RegAx, 3);
        }

        private void FollowX()
        {
            double x0;
            double x1;
            int seen;
            x0 = 0;
            x1 = 0;
            seen = SpanX(out x0, out x1);
            switch (seen == 1 ? 1 : 0)
            {
                case 1:
                    View.Plot.Axes.SetLimitsX(x0, x1);
                    break;
                default:
                    break;
            }
        }

        private int SpanX(out double x0, out double x1)
        {
            int seen;
            t_Line line;
            int i;
            int n;
            double x;
            x0 = 0;
            x1 = 0;
            seen = 0;
            foreach (t_Line item in Map.Values)
            {
                line = item;
                switch ((line == null) || (line.Plot == null) || !line.Plot.IsVisible ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        n = line.Plot.MaxRenderIndex + 1;
                        n = (n > line.Xs.Length) ? line.Xs.Length : n;
                        for (i = 0; i < n; i++)
                        {
                            x = line.Xs[i];
                            switch (double.IsNaN(x) || double.IsInfinity(x) ? 1 : 0)
                            {
                                case 1:
                                    break;
                                default:
                                    switch (seen == 0 ? 1 : 0)
                                    {
                                        case 1:
                                            x0 = x;
                                            x1 = x;
                                            seen = 1;
                                            break;
                                        default:
                                            x0 = (x < x0) ? x : x0;
                                            x1 = (x > x1) ? x : x1;
                                            break;
                                    }
                                    break;
                            }
                        }
                        break;
                }
            }
            switch ((seen == 1) && (x1 <= x0) ? 1 : 0)
            {
                case 1:
                    x1 = x0 + (1.0 / 86400.0);
                    break;
                default:
                    break;
            }
            return seen;
        }

        private void EaseY(IYAxis ax, int axis)
        {
            double lo;
            double hi;
            double pad;
            double c0;
            double c1;
            switch ((ax == null) || !ax.IsVisible ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (RobustY(axis, out lo, out hi) == 1 ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            pad = (hi - lo) * 0.08;
            pad = (pad < 1.0e-9) ? (Math.Abs(hi) * 0.02 + 0.01) : pad;
            lo = lo - pad;
            hi = hi + pad;
            c0 = ax.Min;
            c1 = ax.Max;
            switch (double.IsNaN(c0) || double.IsNaN(c1) || (c1 <= c0) ? 1 : 0)
            {
                case 1:
                    ax.Min = lo;
                    ax.Max = hi;
                    return;
                default:
                    break;
            }
            switch (lo < c0 ? 1 : 0)
            {
                case 1:
                    c0 = c0 + (0.35 * (lo - c0));
                    break;
                default:
                    break;
            }
            switch (hi > c1 ? 1 : 0)
            {
                case 1:
                    c1 = c1 + (0.35 * (hi - c1));
                    break;
                default:
                    break;
            }
            ax.Min = c0;
            ax.Max = c1;
        }

        /* 用 2%～98%，单个废点不撑开纵轴。 */
        private int RobustY(int axis, out double lo, out double hi)
        {
            List<double> ys;
            t_Line line;
            int i;
            int n;
            int a;
            int b;
            double y;
            lo = 0;
            hi = 0;
            ys = new List<double>();
            foreach (t_Line item in Map.Values)
            {
                line = item;
                switch ((line == null) || (line.Axis != axis) || (line.Plot == null) || !line.Plot.IsVisible ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        n = line.Plot.MaxRenderIndex + 1;
                        n = (n > line.Ys.Length) ? line.Ys.Length : n;
                        for (i = 0; i < n; i++)
                        {
                            y = line.Ys[i];
                            switch (double.IsNaN(y) || double.IsInfinity(y) ? 1 : 0)
                            {
                                case 0:
                                    ys.Add(y);
                                    break;
                                default:
                                    break;
                            }
                        }
                        break;
                }
            }
            switch (ys.Count < 2 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            ys.Sort();
            a = (int)Math.Round((ys.Count - 1) * 0.02);
            b = (int)Math.Round((ys.Count - 1) * 0.98);
            a = (a < 0) ? 0 : a;
            b = (b >= ys.Count) ? (ys.Count - 1) : b;
            b = (b < a) ? a : b;
            lo = ys[a];
            hi = ys[b];
            switch (hi < lo ? 1 : 0)
            {
                case 1:
                    hi = lo;
                    break;
                default:
                    break;
            }
            return 1;
        }

        public void Ch_Flush()
        {
            NextDraw = DateTime.MinValue;
            Ch_Refresh();
        }

        public void Ch_Refresh()
        {
            DateTime now = DateTime.Now;
            switch (now >= NextDraw ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    NextDraw = now.AddMilliseconds((Cap > MaxDraw) ? 400 : 300);
                    try
                    {
                        DropExtraRight(true);
                        ShowAmpAx();
                        ShowRegAx();
                        ShowRightAx();
                        PaintBandText();
                        switch (AutoY == 1 ? 1 : 0)
                        {
                            case 1:
                                View.Plot.Axes.AutoScale();
                                break;
                            default:
                                StickAxes();
                                break;
                        }
                        View.Refresh();
                    }
                    catch
                    {
                    }
                    break;
            }
        }

        public void Ch_Reset()
        {
            Map.Clear();
            VLine.Clear();
            NextDraw = DateTime.MinValue;
            ZoomHold = 0;
            YSet = 0;
            BandHi = null;
            BandLo = null;
            MkA = null;
            MkB = null;
            PickLn = null;
            try
            {
                DropExtraRight(false);
                View.Plot.Clear();
                ApplyAxis();
                if (BandOn)
                {
                    RestoreBand();
                }
                RestorePicks();
                View.Refresh();
                View.Refresh();
            }
            catch
            {
            }
        }

        public static int Ch_Near(double oa, RingBuffer<DateTime> ts)
        {
            int i;
            int n;
            int best;
            double d;
            double bestD;
            n = (ts == null) ? 0 : ts.Count;
            best = -1;
            bestD = 1e300;
            for (i = 0; i < n; i++)
            {
                d = Math.Abs(ts[i].ToOADate() - oa);
                switch (d < bestD ? 1 : 0)
                {
                    case 1:
                        bestD = d;
                        best = i;
                        break;
                    default:
                        break;
                }
            }
            return best;
        }

        #endregion

        #region 内部

        private int DrawLen()
        {
            return (Cap <= MaxDraw) ? Cap : MaxDraw;
        }

        private void FillDef()
        {
            PutSkin("c", 1, "#1E88E5");
            PutSkin("k", 1, "#8E24AA");
            PutSkin("t", 1, "#FB8C00");
            PutSkin("u0", 1, "#43A047");
            PutSkin("u1", 1, "#E53935");
            PutSkin("u2", 1, "#00ACC1");
            PutSkin("u3", 1, "#6D4C41");
            PutSkin("raw", 1, "#90A4AE");
            PutSkin("corr", 1, "#2E7D57");
            PutSkin("corr_ir_ll", 1, "#9C27B0");
            PutSkin("conc", 1, "#1E88E5");
            PutSkin("temp", 1, "#FB8C00");
            PutSkin("ir1c", 1, "#43A047");
            PutSkin("ir1t", 1, "#8E24AA");
            PutSkin("ir1t_ll", 1, "#CE93D8");
            PutSkin("ir1z", 1, "#00ACC1");
            PutSkin("ir1s", 1, "#6D4C41");
            PutSkin("ir2c", 1, "#E53935");
            PutSkin("ir2t", 1, "#D81B60");
            PutSkin("ir2z", 1, "#5E35B1");
            PutSkin("ir2s", 1, "#C0CA33");
            PutSkin("med", 1, "#00897B");
            PutSkin("kal", 1, "#5E35B1");
            PutSkin("mk", 1, "#C0CA33");
            PutSkin("std", 1, "#D81B60");
            PutSkin("dt", 2, "#1E88E5");
            PutSkin("dk", 2, "#8E24AA");
            PutSkin("mdl", 1, "#E53935");
            PutSkin("rt", 2, "#1E88E5");
            PutSkin("bin", 2, "#43A047");
            PutSkin("mark", 2, "#E53935");
            PutSkin("fit", 1, "#8E24AA");
            PutSkin("low", 1, "#2E7D57");
            PutSkin("hi", 1, "#E53935");
            PutSkin("fa", 1, "#00838F");
            PutSkin("fac", 1, "#F9A825");
            PutSkin("pa0d", 1, "#2E7D32");
            PutSkin("pa1d", 1, "#C62828");
            PutSkin("pa0s", 1, "#81C784");
            PutSkin("pa1s", 1, "#EF9A9A");
        }

        private void PutSkin(string id, int kind, string hex)
        {
            t_Skin s;
            s = new t_Skin();
            s.Kind = kind;
            s.Hex = hex;
            s.Mark = 5;
            Skin[id] = s;
        }

        private void ApplyAxis()
        {
            NumericAutomatic bot;
            NumericAutomatic left;
            NumericAutomatic right;
            try
            {
                View.Plot.Legend.IsVisible = true;
                View.Plot.Axes.Left.Label.Text = LeftName;
                View.Plot.Axes.Right.Label.Text = RightName;
                View.Plot.Axes.Bottom.Label.Text = (AxKind == 1) ? BotName : "时间";
                EnsureAmpAx();
                EnsureRegAx();
                ShowRightAx();
                switch (AxKind)
                {
                    case 1:
                        bot = new NumericAutomatic();
                        bot.LabelFormatter = FmtAxis;
                        left = new NumericAutomatic();
                        left.LabelFormatter = FmtAxis;
                        View.Plot.Axes.Bottom.TickGenerator = bot;
                        View.Plot.Axes.Left.TickGenerator = left;
                        break;
                    default:
                        View.Plot.Axes.DateTimeTicksBottom();
                        right = new NumericAutomatic();
                        right.LabelFormatter = FmtAxis;
                        View.Plot.Axes.Right.TickGenerator = right;
                        break;
                }
            }
            catch
            {
            }
        }

        private t_Line Make(string id, string legend, int axis)
        {
            t_Line line;
            switch (Map.ContainsKey(id) && (Map[id].Plot != null) ? 1 : 0)
            {
                case 1:
                    try { View.Plot.Remove(Map[id].Plot); }
                    catch { }
                    break;
                default:
                    break;
            }
            line = new t_Line
            {
                Xs = new double[DrawLen()],
                Ys = new double[DrawLen()],
                Axis = axis
            };
            line.Plot = View.Plot.Add.Scatter(line.Xs, line.Ys);
            line.Plot.LegendText = legend;
            line.Plot.MaxRenderIndex = 0;
            switch (axis)
            {
                case 1:
                    line.Plot.Axes.YAxis = View.Plot.Axes.Right;
                    break;
                case 2:
                    EnsureAmpAx();
                    line.Plot.Axes.YAxis = AmpAx;
                    break;
                case 3:
                    EnsureRegAx();
                    line.Plot.Axes.YAxis = RegAx;
                    break;
                default:
                    line.Plot.Axes.YAxis = View.Plot.Axes.Left;
                    break;
            }
            PaintSkin(id, line.Plot);
            Map[id] = line;
            return line;
        }

        private void PaintSkin(string id, Scatter p)
        {
            t_Skin s;
            int kind;
            string hex;
            kind = 1;
            hex = "#1E88E5";
            switch (Skin.TryGetValue(id, out s) && (s != null) ? 1 : 0)
            {
                case 1:
                    kind = s.Kind;
                    hex = s.Hex;
                    break;
                default:
                    break;
            }
            try
            {
                p.Color = ScottPlot.Color.FromHex(hex);
            }
            catch
            {
                p.Color = ScottPlot.Color.FromHex("#1E88E5");
            }
            switch (kind)
            {
                case 0:
                    p.LineWidth = 1.8f;
                    p.MarkerSize = 0;
                    p.Smooth = true;
                    break;
                case 2:
                    p.LineWidth = 0;
                    p.MarkerSize = (s != null) ? s.Mark : 5;
                    p.Smooth = false;
                    break;
                default:
                    p.LineWidth = 1.5f;
                    p.MarkerSize = 0;
                    p.Smooth = false;
                    break;
            }
        }

        private void EnsureAmpAx()
        {
            NumericAutomatic ticks;
            switch ((AxKind == 0) && (AmpAx == null) ? 1 : 0)
            {
                case 1:
                    AmpAx = View.Plot.Axes.AddRightAxis();
                    AmpAx.Label.Text = "Δ count";
                    ticks = new NumericAutomatic();
                    ticks.LabelFormatter = delegate(double v) { return FmtSpan(v, AmpAx); };
                    AmpAx.TickGenerator = ticks;
                    break;
                default:
                    break;
            }
            ShowAmpAx();
        }

        private void ShowAmpAx()
        {
            int on;
            on = 0;
            switch ((AmpAx == null) || (AxKind != 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    foreach (t_Line line in Map.Values)
                    {
                        on = ((line != null) && (line.Axis == 2) && (line.Plot != null) && line.Plot.IsVisible) ? 1 : on;
                    }
                    AmpAx.IsVisible = (on == 1) || (BandOn && (BandAxis == 2));
                    AmpAx.Label.Text = "Δ count";
                    break;
            }
        }

        /* 温度或 FA 有曲线时才显示右侧 ℃ 轴 */
        private void ShowRightAx()
        {
            int on;
            on = 0;
            switch ((AxKind != 0) || string.IsNullOrEmpty(RightName) ? 1 : 0)
            {
                case 1:
                    View.Plot.Axes.Right.IsVisible = false;
                    break;
                default:
                    foreach (t_Line line in Map.Values)
                    {
                        on = ((line != null) && (line.Axis == 1) && (line.Plot != null) && line.Plot.IsVisible) ? 1 : on;
                    }
                    View.Plot.Axes.Right.IsVisible = (on == 1) || (BandOn && (BandAxis == 1));
                    break;
            }
        }

        private void EnsureRegAx()
        {
            NumericAutomatic ticks;
            switch ((AxKind == 0) && (RegAx == null) ? 1 : 0)
            {
                case 1:
                    RegAx = View.Plot.Axes.AddRightAxis();
                    RegAx.Label.Text = "A";
                    ticks = new NumericAutomatic();
                    ticks.LabelFormatter = delegate(double v) { return FmtSpan(v, RegAx); };
                    RegAx.TickGenerator = ticks;
                    break;
                default:
                    break;
            }
            ShowRegAx();
        }

        private void ShowRegAx()
        {
            int on;
            on = 0;
            switch ((RegAx == null) || (AxKind != 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    foreach (t_Line line in Map.Values)
                    {
                        on = ((line != null) && (line.Axis == 3) && (line.Plot != null) && line.Plot.IsVisible) ? 1 : on;
                    }
                    RegAx.IsVisible = (on == 1) || (BandOn && (BandAxis == 3));
                    RegAx.Label.Text = "A";
                    break;
            }
        }

        public void Ch_Band(bool on, int axis)
        {
            switch (on && ((axis != BandAxis) || !BandOn) ? 1 : 0)
            {
                case 1:
                    BandY1 = double.NaN;
                    BandY2 = double.NaN;
                    break;
                default:
                    break;
            }
            BandOn = on && (AxKind == 0);
            BandAxis = axis;
            switch (BandOn ? 1 : 0)
            {
                case 0:
                    HideBand();
                    break;
                default:
                    HideBand();
                    break;
            }
            ShowAmpAx();
            ShowRegAx();
            ShowRightAx();
            try
            {
                View.Refresh();
            }
            catch
            {
            }
        }

        public void Ch_PickClear()
        {
            HasA = false;
            HasB = false;
            HidePick(MkA);
            HidePick(MkB);
            HidePickLine();
            try
            {
                View.Refresh();
            }
            catch
            {
            }
        }

        public bool Ch_PickClick(float px, float py, int axis)
        {
            double oa;
            double y;
            switch (PickAt(px, py, axis, out oa, out y) ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    break;
            }
            switch (axis != PickAxis ? 1 : 0)
            {
                case 1:
                    HasA = false;
                    HasB = false;
                    PickAxis = axis;
                    break;
                default:
                    break;
            }
            switch (HasA && HasB ? 1 : (HasA ? 2 : 0))
            {
                case 0:
                    HasA = true;
                    PaX = oa;
                    PaY = y;
                    break;
                case 2:
                    HasB = true;
                    PbX = oa;
                    PbY = y;
                    break;
                default:
                    PbX = oa;
                    PbY = y;
                    break;
            }
            ShowPicks();
            try
            {
                View.Refresh();
            }
            catch
            {
            }
            return true;
        }

        public bool Ch_PickPair()
        {
            return HasA && HasB;
        }

        /* 两个点都在时，按选择画出连接它们的直线。 */
        public void Ch_PickLine(bool on)
        {
            ShowLn = on;
            ShowPicks();
            try
            {
                View.Refresh();
            }
            catch
            {
            }
        }

        public string Ch_PickRead()
        {
            IYAxis ax;
            double d;
            double dt;
            string ta;
            string tb;
            switch (HasA ? 1 : 0)
            {
                case 0:
                    return "单击曲线取第一个点";
                default:
                    break;
            }
            ax = AxisOf(PickAxis);
            ta = FmtSpan(PaY, ax) + "  " + DateTime.FromOADate(PaX).ToString("HH:mm:ss");
            switch (HasB ? 1 : 0)
            {
                case 0:
                    return ta + "    再单击第二个点";
                default:
                    tb = FmtSpan(PbY, ax) + "  " + DateTime.FromOADate(PbX).ToString("HH:mm:ss");
                    d = PaY - PbY;
                    d = (d < 0) ? -d : d;
                    dt = (PaX - PbX) * 86400.0;
                    dt = (dt < 0) ? -dt : dt;
                    return ta + "  /  " + tb + "    Δ " + FmtSpan(d, ax)
                        + "    " + dt.ToString("0.0") + " s";
            }
        }

        public void Ch_BandClick(float px, float py)
        {
            double y;
            int which;
            switch (BandOn ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch (TryBandY(px, py, out y) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch (double.IsNaN(BandY1) ? 1 : (double.IsNaN(BandY2) ? 2 : 0))
            {
                case 1:
                    which = 1;
                    break;
                case 2:
                    which = 2;
                    break;
                default:
                    which = (BandDist(BandHi, py) <= BandDist(BandLo, py)) ? 1 : 2;
                    break;
            }
            PutBand(which, y);
            ShowAmpAx();
            ShowRegAx();
            ShowRightAx();
            try
            {
                View.Refresh();
            }
            catch
            {
            }
        }

        public string Ch_BandRead()
        {
            double a;
            double b;
            double d;
            IYAxis ax;
            switch (BandOn ? 1 : 0)
            {
                case 0:
                    return "";
                default:
                    break;
            }
            switch (double.IsNaN(BandY1) && double.IsNaN(BandY2) ? 1 : 0)
            {
                case 1:
                    return "单击放置蓝线";
                default:
                    break;
            }
            ax = BandY();
            switch (double.IsNaN(BandY2) ? 1 : (double.IsNaN(BandY1) ? 2 : 0))
            {
                case 1:
                    return FmtSpan(BandY1, ax) + "    再单击放置橙线";
                case 2:
                    return FmtSpan(BandY2, ax) + "    再单击放置蓝线";
                default:
                    a = BandY1;
                    b = BandY2;
                    d = a - b;
                    d = (d < 0) ? -d : d;
                    return FmtSpan(a, ax) + " / " + FmtSpan(b, ax) + "    Δ " + FmtSpan(d, ax);
            }
        }

        public int Ch_BandHit(float px, float py)
        {
            switch (BandOn ? 1 : 0)
            {
                case 0:
                    return 0;
                default:
                    switch (NearBand(BandHi, py) ? 1 : 0)
                    {
                        case 1:
                            return 1;
                        default:
                            break;
                    }
                    switch (NearBand(BandLo, py) ? 1 : 0)
                    {
                        case 1:
                            return 2;
                        default:
                            return 0;
                    }
            }
        }

        public void Ch_BandMove(int which, float px, float py)
        {
            HorizontalLine h;
            IYAxis ax;
            Coordinates c;
            h = (which == 1) ? BandHi : BandLo;
            ax = BandY();
            switch ((h == null) || (ax == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        c = View.Plot.GetCoordinates(new Pixel(px, py), View.Plot.Axes.Bottom, ax);
                        h.Position = c.Y;
                        switch (which)
                        {
                            case 1:
                                BandY1 = c.Y;
                                break;
                            default:
                                BandY2 = c.Y;
                                break;
                        }
                        PaintBandText();
                        View.Refresh();
                    }
                    catch
                    {
                    }
                    break;
            }
        }

        private void HideBand()
        {
            switch (BandHi != null ? 1 : 0)
            {
                case 1:
                    BandHi.IsVisible = false;
                    break;
                default:
                    break;
            }
            switch (BandLo != null ? 1 : 0)
            {
                case 1:
                    BandLo.IsVisible = false;
                    break;
                default:
                    break;
            }
        }

        private void RestoreBand()
        {
            switch (double.IsNaN(BandY1) ? 1 : 0)
            {
                case 0:
                    PutBand(1, BandY1);
                    break;
                default:
                    break;
            }
            switch (double.IsNaN(BandY2) ? 1 : 0)
            {
                case 0:
                    PutBand(2, BandY2);
                    break;
                default:
                    break;
            }
        }

        private void PutBand(int which, double y)
        {
            IYAxis ax;
            ax = BandY();
            switch (ax == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (which)
            {
                case 1:
                    BandY1 = y;
                    switch (BandHi == null ? 1 : 0)
                    {
                        case 1:
                            BandHi = View.Plot.Add.HorizontalLine(y);
                            BandHi.LineColor = ScottPlot.Color.FromHex("#1565C0");
                            BandHi.LineWidth = 2;
                            break;
                        default:
                            break;
                    }
                    BandHi.Axes.YAxis = ax;
                    BandHi.Position = y;
                    BandHi.IsVisible = true;
                    break;
                default:
                    BandY2 = y;
                    switch (BandLo == null ? 1 : 0)
                    {
                        case 1:
                            BandLo = View.Plot.Add.HorizontalLine(y);
                            BandLo.LineColor = ScottPlot.Color.FromHex("#EF6C00");
                            BandLo.LineWidth = 2;
                            break;
                        default:
                            break;
                    }
                    BandLo.Axes.YAxis = ax;
                    BandLo.Position = y;
                    BandLo.IsVisible = true;
                    break;
            }
            PaintBandText();
        }

        private bool TryBandY(float px, float py, out double y)
        {
            IYAxis ax;
            Coordinates c;
            y = double.NaN;
            ax = BandY();
            switch (ax == null ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    try
                    {
                        c = View.Plot.GetCoordinates(new Pixel(px, py), View.Plot.Axes.Bottom, ax);
                        y = c.Y;
                        return !double.IsNaN(y);
                    }
                    catch
                    {
                        return false;
                    }
            }
        }

        private double BandDist(HorizontalLine h, float py)
        {
            Pixel pix;
            IYAxis ax;
            switch ((h == null) || !h.IsVisible ? 1 : 0)
            {
                case 1:
                    return 1e300;
                default:
                    ax = BandY();
                    switch (ax == null ? 1 : 0)
                    {
                        case 1:
                            return 1e300;
                        default:
                            try
                            {
                                pix = View.Plot.GetPixel(new Coordinates(0, h.Position), View.Plot.Axes.Bottom, ax);
                                return Math.Abs(pix.Y - py);
                            }
                            catch
                            {
                                return 1e300;
                            }
                    }
            }
        }

        private void PaintBandText()
        {
            IYAxis ax;
            double a;
            double b;
            double d;
            string mark;
            bool hi;
            bool lo;
            hi = (BandHi != null) && BandHi.IsVisible;
            lo = (BandLo != null) && BandLo.IsVisible;
            switch (BandOn && (hi || lo) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            ax = BandY();
            switch (hi && !lo ? 1 : (!hi && lo ? 2 : 0))
            {
                case 1:
                    BandHi.Text = FmtSpan(BandY1, ax);
                    return;
                case 2:
                    BandLo.Text = FmtSpan(BandY2, ax);
                    return;
                default:
                    break;
            }
            a = BandHi.Position;
            b = BandLo.Position;
            d = a - b;
            d = (d < 0) ? -d : d;
            mark = "Δ " + FmtSpan(d, ax);
            switch (a >= b ? 1 : 0)
            {
                case 1:
                    BandHi.Text = FmtSpan(a, ax) + "   " + mark;
                    BandLo.Text = FmtSpan(b, ax);
                    break;
                default:
                    BandLo.Text = FmtSpan(b, ax) + "   " + mark;
                    BandHi.Text = FmtSpan(a, ax);
                    break;
            }
        }

        private bool NearBand(HorizontalLine h, float py)
        {
            Pixel pix;
            IYAxis ax;
            switch ((h == null) || !h.IsVisible ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    ax = BandY();
                    switch (ax == null ? 1 : 0)
                    {
                        case 1:
                            return false;
                        default:
                            try
                            {
                                pix = View.Plot.GetPixel(new Coordinates(0, h.Position), View.Plot.Axes.Bottom, ax);
                                return Math.Abs(pix.Y - py) <= 8f;
                            }
                            catch
                            {
                                return false;
                            }
                    }
            }
        }

        /* 点击已是绘图像素。在所选轴的可见折线上找离鼠标最近的线段，读数落在这段线上。 */
        private bool PickAt(float px, float py, int axis, out double oa, out double y)
        {
            t_Line line;
            Pixel p0;
            Pixel p1;
            int i;
            int n;
            double x0;
            double y0;
            double x1;
            double y1;
            double bestD;
            double d;
            double t;
            double hitX;
            double hitY;
            float slop;
            bool found;
            bool have0;
            bool ok;
            oa = 0;
            y = 0;
            found = false;
            have0 = false;
            bestD = 1e300;
            hitX = 0;
            hitY = 0;
            p0 = default(Pixel);
            x0 = 0;
            y0 = 0;
            slop = PickSlop();
            foreach (t_Line item in Map.Values)
            {
                line = item;
                switch ((line == null) || (line.Plot == null) || !line.Plot.IsVisible || (line.Axis != axis) ? 1 : 0)
                {
                    case 1:
                        continue;
                    default:
                        break;
                }
                n = line.Plot.MaxRenderIndex;
                have0 = false;
                for (i = 0; i <= n; i++)
                {
                    p1 = default(Pixel);
                    ok = !double.IsNaN(line.Ys[i]) && TryPix(line, line.Xs[i], line.Ys[i], out p1);
                    switch (ok ? 0 : 1)
                    {
                        case 1:
                            have0 = false;
                            break;
                        default:
                            x1 = line.Xs[i];
                            y1 = line.Ys[i];
                            switch (have0 ? 1 : 0)
                            {
                                case 1:
                                    d = SegD2(px, py, p0, p1, out t);
                                    switch (d < bestD ? 1 : 0)
                                    {
                                        case 1:
                                            found = true;
                                            bestD = d;
                                            hitX = x0 + (t * (x1 - x0));
                                            hitY = y0 + (t * (y1 - y0));
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                                default:
                                    d = ((p1.X - px) * (p1.X - px)) + ((p1.Y - py) * (p1.Y - py));
                                    switch (d < bestD ? 1 : 0)
                                    {
                                        case 1:
                                            found = true;
                                            bestD = d;
                                            hitX = x1;
                                            hitY = y1;
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                            }
                            have0 = true;
                            p0 = p1;
                            x0 = x1;
                            y0 = y1;
                            break;
                    }
                }
            }
            switch (found && (bestD <= (slop * slop)) ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    oa = hitX;
                    y = hitY;
                    return true;
            }
        }

        private float PickSlop()
        {
            float s;
            s = View.DisplayScale;
            s = (s < 0.5f) ? 1f : s;
            return 18f * s;
        }

        private bool TryPix(t_Line line, double x, double yy, out Pixel pix)
        {
            IYAxis ax;
            pix = default(Pixel);
            ax = AxisOf(line.Axis);
            switch (ax == null ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    try
                    {
                        pix = View.Plot.GetPixel(new Coordinates(x, yy), View.Plot.Axes.Bottom, ax);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
            }
        }

        private static double SegD2(float px, float py, Pixel a, Pixel b, out double t)
        {
            double dx;
            double dy;
            double len2;
            dx = b.X - a.X;
            dy = b.Y - a.Y;
            len2 = (dx * dx) + (dy * dy);
            t = 0;
            switch (len2 > 1e-8 ? 1 : 0)
            {
                case 1:
                    t = (((px - a.X) * dx) + ((py - a.Y) * dy)) / len2;
                    t = (t < 0) ? 0 : t;
                    t = (t > 1) ? 1 : t;
                    break;
                default:
                    break;
            }
            dx = (a.X + (t * (b.X - a.X))) - px;
            dy = (a.Y + (t * (b.Y - a.Y))) - py;
            return (dx * dx) + (dy * dy);
        }

        private void ShowPicks()
        {
            IYAxis ax;
            ax = AxisOf(PickAxis);
            switch (ax == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (HasA ? 1 : 0)
            {
                case 1:
                    MkA = EnsureMark(MkA, PaX, PaY, "#1565C0", ax);
                    break;
                default:
                    HidePick(MkA);
                    break;
            }
            switch (HasB ? 1 : 0)
            {
                case 1:
                    MkB = EnsureMark(MkB, PbX, PbY, "#EF6C00", ax);
                    break;
                default:
                    HidePick(MkB);
                    break;
            }
            ShowPickLine(ax);
        }

        private void ShowPickLine(IYAxis ax)
        {
            switch (ShowLn && HasA && HasB && (ax != null) ? 1 : 0)
            {
                case 0:
                    HidePickLine();
                    break;
                default:
                    LnX[0] = PaX;
                    LnY[0] = PaY;
                    LnX[1] = PbX;
                    LnY[1] = PbY;
                    switch (PickLn == null ? 1 : 0)
                    {
                        case 1:
                            PickLn = View.Plot.Add.Scatter(LnX, LnY);
                            PickLn.LegendText = "";
                            PickLn.LineWidth = 1.6f;
                            PickLn.MarkerSize = 0;
                            PickLn.Smooth = false;
                            try
                            {
                                PickLn.Color = ScottPlot.Color.FromHex("#37474F");
                                PickLn.LinePattern = LinePattern.Dashed;
                            }
                            catch
                            {
                            }
                            break;
                        default:
                            break;
                    }
                    PickLn.Axes.YAxis = ax;
                    PickLn.Axes.XAxis = View.Plot.Axes.Bottom;
                    PickLn.IsVisible = true;
                    break;
            }
        }

        private void HidePickLine()
        {
            switch (PickLn == null ? 1 : 0)
            {
                case 0:
                    PickLn.IsVisible = false;
                    break;
                default:
                    break;
            }
        }

        private void RestorePicks()
        {
            MkA = null;
            MkB = null;
            PickLn = null;
            ShowPicks();
        }

        private Marker EnsureMark(Marker m, double x, double y, string hex, IYAxis ax)
        {
            switch (m == null ? 1 : 0)
            {
                case 1:
                    m = View.Plot.Add.Marker(x, y);
                    m.Size = 12;
                    m.Shape = MarkerShape.FilledCircle;
                    break;
                default:
                    break;
            }
            m.X = x;
            m.Y = y;
            m.Axes.YAxis = ax;
            m.IsVisible = true;
            try
            {
                m.Color = ScottPlot.Color.FromHex(hex);
            }
            catch
            {
            }
            return m;
        }

        private static void HidePick(Marker m)
        {
            switch (m == null ? 1 : 0)
            {
                case 0:
                    m.IsVisible = false;
                    break;
                default:
                    break;
            }
        }

        private IYAxis BandY()
        {
            return AxisOf(BandAxis);
        }

        private IYAxis AxisOf(int axis)
        {
            switch (axis)
            {
                case 1:
                    return View.Plot.Axes.Right;
                case 2:
                    EnsureAmpAx();
                    return AmpAx;
                case 3:
                    EnsureRegAx();
                    return RegAx;
                default:
                    return View.Plot.Axes.Left;
            }
        }

        private static string FmtSpan(double v, IAxis ax)
        {
            double span;
            span = 1;
            try
            {
                span = Math.Abs(ax.Max - ax.Min);
                switch ((span <= 0) || double.IsNaN(span) || double.IsInfinity(span) ? 1 : 0)
                {
                    case 1:
                        span = 1;
                        break;
                    default:
                        break;
                }
            }
            catch
            {
                span = 1;
            }
            switch (span >= 1000 ? 1 : (span >= 100 ? 2 : (span >= 10 ? 3 : 0)))
            {
                case 1:
                    return v.ToString("0.0");
                case 2:
                    return v.ToString("0.00");
                case 3:
                    return v.ToString("0.000");
                default:
                    return v.ToString("0.0000");
            }
        }

        /* keepAmp=false 时连当前 Δ 轴一起删掉，避免 Clear 后再 Add 叠出多根右轴 */
        private void DropExtraRight(bool keepAmp)
        {
            List<IAxis> axes;
            int i;
            axes = new List<IAxis>();
            foreach (IAxis ax in View.Plot.Axes.GetAxes(Edge.Right))
            {
                axes.Add(ax);
            }
            for (i = 0; i < axes.Count; i++)
            {
                switch ((axes[i] == View.Plot.Axes.Right)
                    || (keepAmp && ((axes[i] == AmpAx) || (axes[i] == RegAx))) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        try
                        {
                            View.Plot.Axes.Remove(axes[i]);
                        }
                        catch
                        {
                        }
                        break;
                }
            }
            switch (keepAmp ? 1 : 0)
            {
                case 0:
                    AmpAx = null;
                    RegAx = null;
                    break;
                default:
                    break;
            }
        }

        private static string FmtAxis(double v)
        {
            string s;
            s = v.ToString("F2");
            return s;
        }

        #endregion
    }
}
