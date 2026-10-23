using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf.Views
{
    public sealed class t_PipeRow
    {
        public string Idx { get; set; }
        public string Lin { get; set; }
        public string Med { get; set; }
        public string Sort { get; set; }
    }

    // ==================== 区域：718 数据链路页 ====================
    /* 展示 HEX→物理→线性→中值→一阶→精密→屏显；窗表来自 t_PipeSnap。精密档已不是卡尔曼。 */
    public partial class PipeView : UserControl
    {
        #region 字段

        private t_PipeSnap Snap = new t_PipeSnap();
        private string Hint = "未开始分析。请先在「718设备通信」连接，再点「分析数据链路」。";
        private bool AnOn;

        #endregion

        #region 事件

        public event Action<bool> AnalyzeWanted;

        #endregion

        public PipeView()
        {
            InitializeComponent();
        }

        #region 对外 Pv_

        public void Pv_Apply(t_PipeSnap snap)
        {
            Snap = snap ?? new t_PipeSnap();
            Hint = "";
            FillGrid();
            Draw();
        }

        public void Pv_Hint(string text)
        {
            Hint = text ?? "";
            Draw();
        }

        public t_PipeSnap Pv_Snap()
        {
            return Snap;
        }

        public bool Pv_IsOn
        {
            get { return AnOn; }
        }

        #endregion

        #region 事件

        private void BtnAn_Click(object sender, RoutedEventArgs e)
        {
            AnOn = !AnOn;
            switch (AnOn ? 1 : 0)
            {
                case 1:
                    BtnAn.Content = "停止分析";
                    BtnAn.Style = (Style)FindResource("DangerBtn");
                    LblAn.Text = "分析中：按设备中值窗上报完整数组";
                    Hint = "正在向设备请求 H1|RD|P…";
                    break;
                default:
                    BtnAn.Content = "分析数据链路";
                    BtnAn.Style = (Style)FindResource("PrimaryBtn");
                    LblAn.Text = "未分析：只保持快读/上报小包";
                    Hint = "已停止分析，恢复原来的小包通信。";
                    Snap = new t_PipeSnap();
                    FillGrid();
                    break;
            }
            Draw();
            AnalyzeWanted?.Invoke(AnOn);
        }

        private void Canvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Draw();
        }

        #endregion

        #region 内部

        private void FillGrid()
        {
            List<t_PipeRow> rows = new List<t_PipeRow>();
            int n = Max3(Len(Snap.ArrLin), Len(Snap.ArrMed), Len(Snap.ArrSort));
            int i;
            for (i = 0; i < n; i++)
            {
                rows.Add(new t_PipeRow
                {
                    Idx = (i + 1).ToString(CultureInfo.InvariantCulture),
                    Lin = Cell(Snap.ArrLin, i),
                    Med = Cell(Snap.ArrMed, i),
                    Sort = Cell(Snap.ArrSort, i)
                });
            }
            Grid.ItemsSource = rows;
        }

        private void Draw()
        {
            Canvas.Children.Clear();
            double w = Canvas.ActualWidth;
            double h = Canvas.ActualHeight;
            if ((w < 40) || (h < 40))
            {
                return;
            }
            string[] names = { "HEX", "DEC", "物理", "线性", "中值", "一阶", "精密", "显示" };
            string[] vals =
            {
                "0x" + (Snap.Hex ?? "0000"),
                Snap.Dec.ToString(CultureInfo.InvariantCulture),
                F(Snap.Phys), F(Snap.Lin), F(Snap.Med), F(Snap.Iir), F(Snap.Kal), F(Snap.Disp)
            };
            int n = 8;
            double boxW = Math.Min(110, (w - 40) / n - 8);
            double boxH = Math.Min(78, h * 0.42);
            double y = 18;
            int i;
            for (i = 0; i < n; i++)
            {
                double x = 16 + i * ((w - 24) / n);
                bool hi = Snap.Ok && (i == 7);
                AddBox(x, y, boxW, boxH, names[i], vals[i], hi);
                if (i < n - 1)
                {
                    AddArrow(x + boxW + 2, y + boxH / 2, ((w - 24) / n) - boxW - 4);
                }
            }
            AddText(16, y + boxH + 16,
                Snap.Ok
                    ? ("窗=" + Snap.Win + "  α=" + Snap.Alpha.ToString("0.00") + "  系数=" + Snap.Fu.ToString("0.####") + "  稳定=" + Snap.Stab)
                    : Hint,
                Snap.Ok);
        }

        private void AddBox(double x, double y, double w, double h, string title, string val, bool hi)
        {
            Rectangle r = new Rectangle
            {
                Width = w,
                Height = h,
                RadiusX = 6,
                RadiusY = 6,
                Fill = hi ? new SolidColorBrush(Color.FromRgb(0, 120, 156)) : Brushes.White,
                Stroke = new SolidColorBrush(Color.FromRgb(218, 226, 233)),
                StrokeThickness = 1
            };
            Canvas.SetLeft(r, x);
            Canvas.SetTop(r, y);
            Canvas.Children.Add(r);
            AddLabel(x + 8, y + 8, title, hi, 11, false);
            AddLabel(x + 8, y + 32, val, hi, 14, true);
        }

        private void AddArrow(double x, double y, double w)
        {
            if (w < 6)
            {
                return;
            }
            Line line = new Line
            {
                X1 = x,
                Y1 = y,
                X2 = x + w - 4,
                Y2 = y,
                Stroke = new SolidColorBrush(Color.FromRgb(180, 190, 200)),
                StrokeThickness = 2
            };
            Canvas.Children.Add(line);
        }

        private void AddLabel(double x, double y, string t, bool hi, double size, bool bold)
        {
            TextBlock tb = new TextBlock
            {
                Text = t,
                FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = hi ? Brushes.White : new SolidColorBrush(Color.FromRgb(32, 43, 54))
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            Canvas.Children.Add(tb);
        }

        private void AddText(double x, double y, string t, bool ok)
        {
            TextBlock tb = new TextBlock
            {
                Text = t,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Width = Math.Max(80, Canvas.ActualWidth - 32),
                Foreground = ok
                    ? new SolidColorBrush(Color.FromRgb(32, 43, 54))
                    : new SolidColorBrush(Color.FromRgb(110, 124, 140))
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            Canvas.Children.Add(tb);
        }

        private static int Len(double[] a)
        {
            return a == null ? 0 : a.Length;
        }

        private static int Max3(int a, int b, int c)
        {
            int m = a;
            if (b > m) { m = b; }
            if (c > m) { m = c; }
            return m;
        }

        private static string Cell(double[] a, int i)
        {
            string s = "";
            switch ((a != null) && (i >= 0) && (i < a.Length) ? 1 : 0)
            {
                case 1:
                    s = a[i].ToString("0.000", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string F(double v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
