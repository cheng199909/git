using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ModbusASCIIClient.Services;

namespace ModbusASCIIClient.Controls
{
    // ==================== 区域：718 数据链路页 ====================
    public sealed class PipeView : UserControl
    {
        #region 配色

        private static readonly Color ColBg = Color.FromArgb(243, 246, 249);
        private static readonly Color ColCard = Color.White;
        private static readonly Color ColCardHi = Color.FromArgb(0, 120, 156);
        private static readonly Color ColText = Color.FromArgb(32, 43, 54);
        private static readonly Color ColMuted = Color.FromArgb(110, 124, 140);
        private static readonly Color ColBar = Color.FromArgb(0, 148, 190);
        private static readonly Color ColBar2 = Color.FromArgb(70, 130, 180);
        private static readonly Color ColBar3 = Color.FromArgb(210, 142, 44);
        private static readonly Color ColBarMed = Color.FromArgb(196, 58, 52);
        private static readonly Color ColArrow = Color.FromArgb(180, 190, 200);
        private static readonly Color ColLine = Color.FromArgb(218, 226, 233);

        #endregion

        #region 控件与状态

        private sealed class t_PaintPanel : Panel
        {
            public t_PaintPanel()
            {
                DoubleBuffered = true;
            }
        }

        private readonly t_PaintPanel Canvas = new t_PaintPanel();
        private readonly DataGridView Grid = new DataGridView();
        private readonly Button BtnAn = new Button();
        private readonly Label LblAn = new Label();
        private t_PipeSnap Snap = new t_PipeSnap();
        private string Hint = "未开始分析。请先在「718设备通信」连接，再点「分析数据链路」。问AI请到「AI诊断」页。";
        private bool AnOn;

        public event Action<bool> AnalyzeWanted;

        #endregion

        public PipeView()
        {
            Dock = DockStyle.Fill;
            BackColor = ColBg;
            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = ColBg,
                Padding = new Padding(8)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
            root.Controls.Add(BuildBar(), 0, 0);
            Canvas.Dock = DockStyle.Fill;
            Canvas.BackColor = ColBg;
            Canvas.Paint += (s, e) => PaintCanvas(e.Graphics);
            Canvas.Resize += (s, e) => Canvas.Invalidate();
            BuildGrid();
            root.Controls.Add(Canvas, 0, 1);
            root.Controls.Add(Grid, 0, 2);
            Controls.Add(root);
        }

        private Control BuildBar()
        {
            Panel bar = new Panel { Dock = DockStyle.Fill, BackColor = ColBg };
            BtnAn.Text = "分析数据链路";
            BtnAn.Width = 140;
            BtnAn.Height = 28;
            BtnAn.Location = new Point(4, 4);
            BtnAn.FlatStyle = FlatStyle.Flat;
            BtnAn.BackColor = ColCardHi;
            BtnAn.ForeColor = Color.White;
            BtnAn.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            BtnAn.Click += (s, e) => ToggleAn();
            LblAn.AutoSize = true;
            LblAn.Location = new Point(156, 9);
            LblAn.ForeColor = ColMuted;
            LblAn.Font = new Font("Microsoft YaHei UI", 9f);
            LblAn.Text = "未分析：只保持快读/上报小包。问AI请到「AI诊断」页。";
            bar.Controls.Add(BtnAn);
            bar.Controls.Add(LblAn);
            return bar;
        }

        private void ToggleAn()
        {
            AnOn = !AnOn;
            switch (AnOn ? 1 : 0)
            {
                case 1:
                    BtnAn.Text = "停止分析";
                    BtnAn.BackColor = Color.FromArgb(196, 58, 52);
                    LblAn.Text = "分析中：按设备中值窗上报完整数组";
                    Hint = "正在向设备请求 H1|RD|P…";
                    break;
                default:
                    BtnAn.Text = "分析数据链路";
                    BtnAn.BackColor = ColCardHi;
                    LblAn.Text = "未分析：只保持快读/上报小包";
                    Hint = "已停止分析，恢复原来的小包通信。";
                    Snap = new t_PipeSnap();
                    FillGrid();
                    break;
            }
            Canvas.Invalidate();
            switch (AnalyzeWanted != null ? 1 : 0)
            {
                case 1:
                    AnalyzeWanted(AnOn);
                    break;
                default:
                    break;
            }
        }

        #region 对外方法 Pv_

        public void Pv_Apply(t_PipeSnap snap)
        {
            Snap = snap ?? new t_PipeSnap();
            Hint = "";
            FillGrid();
            Canvas.Invalidate();
        }

        public void Pv_Hint(string text)
        {
            Hint = text ?? "";
            Canvas.Invalidate();
        }

        public t_PipeSnap Pv_Snap()
        {
            return Snap;
        }

        #endregion

        #region 表格

        private void BuildGrid()
        {
            Grid.Dock = DockStyle.Fill;
            Grid.AllowUserToAddRows = false;
            Grid.AllowUserToDeleteRows = false;
            Grid.ReadOnly = true;
            Grid.RowHeadersVisible = false;
            Grid.BackgroundColor = Color.White;
            Grid.BorderStyle = BorderStyle.FixedSingle;
            Grid.GridColor = ColLine;
            Grid.EnableHeadersVisualStyles = false;
            Grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(34, 45, 58);
            Grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            Grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(34, 45, 58);
            Grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            Grid.DefaultCellStyle.BackColor = Color.White;
            Grid.DefaultCellStyle.ForeColor = ColText;
            Grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 238, 244);
            Grid.DefaultCellStyle.SelectionForeColor = ColText;
            Grid.Font = new Font("Consolas", 9.5f);
            Grid.RowTemplate.Height = 22;
            Grid.ScrollBars = ScrollBars.Vertical;
            Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            Grid.Columns.Add("Idx", "序号");
            Grid.Columns.Add("Lin", "线性灌窗");
            Grid.Columns.Add("Med", "中值历史");
            Grid.Columns.Add("Sort", "本拍排序窗");
            Grid.Columns[0].FillWeight = 40;
        }

        private void FillGrid()
        {
            Grid.Rows.Clear();
            int n = Max3(Len(Snap.ArrLin), Len(Snap.ArrMed), Len(Snap.ArrSort));
            int i;
            int mid = (Len(Snap.ArrSort) > 0) ? ((Snap.ArrSort.Length - 1) / 2) : -1;
            for (i = 0; i < n; i++)
            {
                string a = Cell(Snap.ArrLin, i);
                string b = Cell(Snap.ArrMed, i);
                string c = Cell(Snap.ArrSort, i);
                int row = Grid.Rows.Add((i + 1).ToString(), a, b, c);
                switch ((i == mid) ? 1 : 0)
                {
                    case 1:
                        Grid.Rows[row].Cells[3].Style.ForeColor = ColBarMed;
                        Grid.Rows[row].Cells[3].Style.Font = new Font("Consolas", 9.5f, FontStyle.Bold);
                        break;
                    default:
                        break;
                }
            }
        }

        private static string Cell(double[] a, int i)
        {
            string s = "";
            switch ((a != null) && (i >= 0) && (i < a.Length) ? 1 : 0)
            {
                case 1:
                    s = a[i].ToString("0.000");
                    break;
                default:
                    break;
            }
            return s;
        }

        private static int Len(double[] a)
        {
            return (a == null) ? 0 : a.Length;
        }

        private static int Max3(int a, int b, int c)
        {
            int m = a;
            if (b > m) { m = b; }
            if (c > m) { m = c; }
            return m;
        }

        #endregion

        #region 绘制

        private void PaintCanvas(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(ColBg);
            DrawFlow(g);
            switch (Snap.Ok ? 1 : 0)
            {
                case 0:
                    DrawHint(g);
                    break;
                default:
                    DrawBands(g);
                    break;
            }
        }

        private void DrawHint(Graphics g)
        {
            int y = 86;
            using (Font f = new Font("Microsoft YaHei UI", 10f))
            using (SolidBrush br = new SolidBrush(ColMuted))
            {
                string t = string.IsNullOrEmpty(Hint)
                    ? "等待 H1|RD|P。请保持「718设备通信」已连接并自动轮询；三个数组需要烧录支持该命令的固件。"
                    : Hint;
                g.DrawString(t, f, br, new RectangleF(16, y, Canvas.Width - 32, 80));
            }
        }

        private void DrawFlow(Graphics g)
        {
            string[] titles =
            {
                "原始HEX", "原始DEC", "物理ppm", "线性修正",
                "中值", "一阶滤波", "卡尔曼", "显示浓度"
            };
            string[] vals;
            string[] notes;
            switch (Snap.Ok ? 1 : 0)
            {
                case 1:
                    vals = new string[]
                    {
                        HexText(),
                        Snap.Dec.ToString(),
                        Snap.Phys.ToString("0.00"),
                        Snap.Lin.ToString("0.00"),
                        Snap.Med.ToString("0.00"),
                        Snap.Iir.ToString("0.00"),
                        Snap.Kal.ToString("0.00"),
                        Snap.Disp.ToString("0.00")
                    };
                    notes = new string[]
                    {
                        "传感器报文",
                        "×" + Snap.Fu.ToString("0.####"),
                        "对应原始浓度",
                        "k·x+b",
                        "窗=" + Snap.Win,
                        "α=" + Snap.Alpha.ToString("0.00"),
                        KalNote(),
                        ModeText()
                    };
                    break;
                default:
                    vals = new string[] { "—", "—", "—", "—", "—", "—", "—", "—" };
                    notes = new string[]
                    {
                        "传感器报文", "计数", "未线性", "k·x+b",
                        "滑动窗", "IIR", "精确模式", "界面值"
                    };
                    break;
            }
            int src = Snap.Ok ? DispSrc() : -1;
            int n = 8;
            int pad = 10;
            int gap = 10;
            int top = 8;
            int h = 72;
            int w = Math.Max(70, (Canvas.Width - pad * 2 - gap * (n - 1)) / n);
            int i;
            for (i = 0; i < n; i++)
            {
                int x = pad + i * (w + gap);
                bool hi = (i == src) || (Snap.Ok && (i == 7));
                DrawStage(g, x, top, w, h, titles[i], vals[i], notes[i], hi);
                switch (i < n - 1 ? 1 : 0)
                {
                    case 1:
                        DrawArrow(g, x + w, top + h / 2, gap);
                        break;
                    default:
                        break;
                }
            }
        }

        private string HexText()
        {
            string h = string.IsNullOrEmpty(Snap.Hex) ? "0000" : Snap.Hex.Trim();
            return "0x" + h;
        }

        private string KalNote()
        {
            string t;
            switch (Snap.Mode)
            {
                case 2:
                    t = "精确用";
                    break;
                default:
                    t = "备用";
                    break;
            }
            return t;
        }

        private void DrawBands(Graphics g)
        {
            int top = 88;
            int h = Canvas.Height - top - 6;
            int band = h / 3;
            switch (band < 36 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            DrawBand(g, top, band, "线性灌窗  共" + Snap.Win + "点（左旧→右新）",
                Snap.ArrLin, ColBar, -1, Snap.Lin);
            DrawBand(g, top + band, band, "中值历史  共" + Snap.Win + "点（左旧→右新）",
                Snap.ArrMed, ColBar2, -1, Snap.Med);
            int mid = (Len(Snap.ArrSort) > 0) ? ((Snap.ArrSort.Length - 1) / 2) : -1;
            DrawBand(g, top + band * 2, band, "本拍排序窗  共" + Snap.Win + "点（红格=中值）",
                Snap.ArrSort, ColBar3, mid, Snap.Med);
        }

        private void DrawBand(Graphics g, int top, int h, string title, double[] arr, Color bar, int hiIdx, double med)
        {
            using (Font f = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
            using (SolidBrush br = new SolidBrush(ColMuted))
            {
                g.DrawString(title, f, br, 10, top + 2);
            }
            int n = Len(arr);
            int barTop = top + 20;
            int barH = h - 24;
            switch ((n <= 0) || (barH < 10) ? 1 : 0)
            {
                case 1:
                    using (Font fe = new Font("Microsoft YaHei UI", 8.5f))
                    using (SolidBrush be = new SolidBrush(ColMuted))
                    {
                        g.DrawString("（本拍无数组，固件需带三个窗口上报）", fe, be, 12, barTop);
                    }
                    return;
                default:
                    break;
            }
            double min = arr[0];
            double max = arr[0];
            int i;
            for (i = 1; i < n; i++)
            {
                if (arr[i] < min) { min = arr[i]; }
                if (arr[i] > max) { max = arr[i]; }
            }
            if (med < min) { min = med; }
            if (med > max) { max = med; }
            double span = max - min;
            if (span < 0.01) { span = 0.01; min -= 0.05; }
            int gap = 4;
            int bw = Math.Max(10, (Canvas.Width - 24 - gap * (n - 1)) / n);
            using (SolidBrush fill = new SolidBrush(bar))
            using (SolidBrush fillHi = new SolidBrush(ColBarMed))
            using (SolidBrush vbr = new SolidBrush(ColText))
            using (Font fv = new Font("Consolas", 8f))
            using (Pen medPen = new Pen(Color.FromArgb(180, ColBarMed), 1.5f) { DashStyle = DashStyle.Dash })
            {
                int medY = barTop + barH - (int)((med - min) / span * barH);
                g.DrawLine(medPen, 10, medY, Canvas.Width - 10, medY);
                for (i = 0; i < n; i++)
                {
                    int x = 12 + i * (bw + gap);
                    int bh = (int)((arr[i] - min) / span * barH);
                    if (bh < 3) { bh = 3; }
                    int y = barTop + barH - bh;
                    g.FillRectangle((i == hiIdx) ? fillHi : fill, x, y, bw, bh);
                    g.DrawString(arr[i].ToString("0.00"), fv, vbr, x, Math.Max(barTop, y - 13));
                }
            }
        }

        private void DrawStage(Graphics g, int x, int y, int w, int h,
            string title, string val, string note, bool hi)
        {
            using (GraphicsPath path = RoundRect(x, y, w, h, 8))
            using (SolidBrush fill = new SolidBrush(hi ? ColCardHi : ColCard))
            using (Pen pen = new Pen(hi ? ColCardHi : ColLine, hi ? 2f : 1f))
            using (SolidBrush tbr = new SolidBrush(hi ? Color.FromArgb(210, 232, 240) : ColMuted))
            using (SolidBrush vbr = new SolidBrush(hi ? Color.White : ColText))
            using (SolidBrush nbr = new SolidBrush(hi ? Color.FromArgb(200, 228, 236) : ColMuted))
            using (Font ft = new Font("Microsoft YaHei UI", 8f))
            using (Font fv = new Font("Consolas", 12f, FontStyle.Bold))
            using (Font fn = new Font("Microsoft YaHei UI", 7.5f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
                StringFormat ctr = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(title, ft, tbr, new RectangleF(x, y + 4, w, 16), ctr);
                g.DrawString(val, fv, vbr, new RectangleF(x + 2, y + 18, w - 4, 28), ctr);
                g.DrawString(note, fn, nbr, new RectangleF(x, y + 48, w, 18), ctr);
            }
        }

        private void DrawArrow(Graphics g, int x, int cy, int gap)
        {
            using (Pen p = new Pen(ColArrow, 2f))
            {
                p.EndCap = LineCap.ArrowAnchor;
                g.DrawLine(p, x + 2, cy, x + gap - 2, cy);
            }
        }

        private int DispSrc()
        {
            int src;
            switch (Snap.Mode)
            {
                case 1:
                    src = (Snap.Stab != 0) ? 5 : 3;
                    break;
                case 2:
                    src = (Snap.Stab != 0) ? 6 : 3;
                    break;
                default:
                    src = 3;
                    break;
            }
            return src;
        }

        private string ModeText()
        {
            string t;
            switch (Snap.Mode)
            {
                case 1:
                    t = (Snap.Stab != 0) ? "标准·滤波" : "标准·快跟";
                    break;
                case 2:
                    t = (Snap.Stab != 0) ? "精确·滤波" : "精确·快跟";
                    break;
                default:
                    t = "快速·线性";
                    break;
            }
            return t;
        }

        private static GraphicsPath RoundRect(int x, int y, int w, int h, int r)
        {
            GraphicsPath p = new GraphicsPath();
            int d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        #endregion
    }
}
