using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WenduHost
{
    public partial class MainWindow : Window
    {
        static readonly string[] Palette =
        {
            "#00789C", "#2E7D57", "#C43A34", "#E09F3E", "#3D5A80", "#6A4C93", "#00897B", "#8D6E63"
        };

        readonly ObservableCollection<PortVm> _ports = new ObservableCollection<PortVm>();
        readonly ObservableCollection<CorrRecord> _shown = new ObservableCollection<CorrRecord>();
        readonly ObservableCollection<BatchVm> _batch = new ObservableCollection<BatchVm>();
        readonly List<CorrRecord> _records = new List<CorrRecord>();
        readonly JsonStore _store = new JsonStore();
        readonly PortHub _hub = new PortHub();
        readonly DispatcherTimer _timer = new DispatcherTimer();
        int _color;
        int _tick;
        bool _closing;
        bool _busy;

        public MainWindow()
        {
            InitializeComponent();
            GridPorts.ItemsSource = _ports;
            GridRec.ItemsSource = _shown;
            GridBatch.ItemsSource = _batch;
            CmbBaud.ItemsSource = new int[] { 9600, 19200, 38400, 57600, 115200 };
            CmbBaud.SelectedItem = 9600;
            InitPlot();
            LoadSaved();
            _timer.Interval = TimeSpan.FromMilliseconds(250);
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        void InitPlot()
        {
            Plot.Plot.FigureBackground.Color = ScottPlot.Color.FromHex("#FFFFFF");
            Plot.Plot.DataBackground.Color = ScottPlot.Color.FromHex("#FFFFFF");
            Plot.Plot.Axes.Left.Label.Text = "温度 ℃";
            Plot.Plot.Axes.DateTimeTicksBottom();
        }

        void LoadSaved()
        {
            t_Settings set;
            List<t_PortSave> rows;
            int i;
            set = _store.LoadSettings();
            if ((set.Baud == 9600) || (set.Baud == 19200) || (set.Baud == 38400) || (set.Baud == 57600) || (set.Baud == 115200))
            {
                CmbBaud.SelectedItem = set.Baud;
            }
            TxtAddr.Text = string.IsNullOrWhiteSpace(set.Addr) ? "01" : set.Addr;
            TxtModel.Text = string.IsNullOrWhiteSpace(set.Model) ? "PT100" : set.Model;
            ChkStream.IsChecked = set.UseStream;
            ChkRts.IsChecked = set.Rts;
            _hub.UseStream = set.UseStream;
            _hub.Rts = set.Rts;
            rows = _store.LoadPorts();
            for (i = 0; i < rows.Count; i++)
            {
                AddVm(rows[i].Port, rows[i].Addr, rows[i].Model, rows[i].Baud, rows[i].Color);
            }
            _records.AddRange(_store.LoadRecords());
            ShowRecords();
            LblStatus.Text = "档案 " + _records.Count.ToString(CultureInfo.InvariantCulture) + " 条";
        }

        void AddVm(string port, string addr, string model, int baud, string color)
        {
            PortVm vm;
            if (string.IsNullOrWhiteSpace(port))
            {
                return;
            }
            if (_ports.Any(p => string.Equals(p.PortName, port.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }
            vm = new PortVm();
            vm.PortName = port.Trim();
            vm.Addr = Proto.NormAddr(addr);
            vm.Model = string.IsNullOrWhiteSpace(model) ? "PT100" : model.Trim();
            vm.Baud = (baud > 0) ? baud : 9600;
            if (string.IsNullOrWhiteSpace(color))
            {
                vm.ColorHex = Palette[_color % Palette.Length];
                _color = _color + 1;
            }
            else
            {
                vm.ColorHex = color;
            }
            _ports.Add(vm);
        }

        void Timer_Tick(object sender, EventArgs e)
        {
            string[] lines;
            int i;
            int up;
            PortVm sel;
            if (_closing)
            {
                return;
            }
            up = 0;
            for (i = 0; i < _ports.Count; i++)
            {
                Publish(_ports[i]);
                if (_ports[i].Connected)
                {
                    up = up + 1;
                }
            }
            LblStatus.Text = "已连接 " + up.ToString(CultureInfo.InvariantCulture)
                + " / " + _ports.Count.ToString(CultureInfo.InvariantCulture);
            sel = GridPorts.SelectedItem as PortVm;
            ShowBig(sel);
            lines = _hub.TakeLogs();
            for (i = 0; i < lines.Length; i++)
            {
                TxtLog.AppendText(lines[i] + Environment.NewLine);
            }
            if (TxtLog.Text.Length > 60000)
            {
                TxtLog.Text = TxtLog.Text.Substring(TxtLog.Text.Length - 30000);
            }
            if (lines.Length > 0)
            {
                TxtLog.ScrollToEnd();
            }
            _tick = _tick + 1;
            if ((_tick % 2) == 0)
            {
                DrawChart();
            }
        }

        static void Publish(PortVm vm)
        {
            bool has;
            bool hasR;
            bool hasV;
            bool hasAdc;
            bool hasCoef;
            bool link;
            double t;
            double r;
            double v;
            double r0;
            double a;
            double b;
            int adc;
            int liveAddr;
            string status;
            string fb;
            lock (vm.Gate)
            {
                has = vm.HasSample;
                hasR = vm.HasR;
                hasV = vm.HasV;
                hasAdc = vm.HasAdc;
                hasCoef = vm.HasCoef;
                link = vm.LinkUp;
                liveAddr = vm.LiveAddr;
                t = vm.T;
                r = vm.R;
                v = vm.V;
                adc = vm.Adc;
                r0 = vm.R0;
                a = vm.A;
                b = vm.B;
                status = vm.LiveStatus;
                fb = vm.LiveFeedback;
            }
            vm.Connected = link;
            if (link && (liveAddr >= 0))
            {
                string shown;
                shown = Proto.NormAddr(liveAddr.ToString(CultureInfo.InvariantCulture));
                if (!string.Equals(vm.Addr, shown, StringComparison.Ordinal))
                {
                    vm.Addr = shown;
                }
            }
            vm.Status = status ?? "";
            vm.Feedback = fb ?? "";
            vm.TempText = has ? t.ToString("0.00", CultureInfo.InvariantCulture) : "—";
            vm.RText = (has && hasR) ? r.ToString("0.00", CultureInfo.InvariantCulture) : "—";
            vm.VText = (has && hasV) ? v.ToString("0.000", CultureInfo.InvariantCulture) : "—";
            vm.AdcText = (has && hasAdc) ? adc.ToString(CultureInfo.InvariantCulture) : "—";
            vm.R0Text = hasCoef ? r0.ToString("0.0000", CultureInfo.InvariantCulture) : "—";
            vm.AText = hasCoef ? a.ToString("0.0000000", CultureInfo.InvariantCulture) : "—";
            vm.BText = hasCoef ? b.ToString("0.0000000000", CultureInfo.InvariantCulture) : "—";
        }

        void ShowBig(PortVm vm)
        {
            if (vm == null)
            {
                TxtBig.Text = "—";
                LblBigMeta.Text = "选中一路后，这里显示它的温度。";
                TxtCorrT.Text = "—";
                LblCorrPort.Text = "未选择";
                LblCorrMeta.Text = "在实时页点选一路传感器";
                return;
            }
            TxtBig.Text = vm.TempText;
            LblBigMeta.Text = vm.PortName + "   地址 " + vm.Addr + "   型号 " + vm.ModelKey()
                + "   " + vm.Status + "   R " + vm.RText + "   V " + vm.VText + "   ADC " + vm.AdcText;
            TxtCorrT.Text = vm.TempText;
            LblCorrPort.Text = vm.PortName + "  ·  " + vm.ModelKey();
            LblCorrMeta.Text = "地址 " + vm.Addr + "    " + vm.Status
                + "    R " + vm.RText + "    V " + vm.VText + "    ADC " + vm.AdcText
                + "    当前 R0 " + vm.R0Text + "  A " + vm.AText + "  B " + vm.BText;
        }

        void DrawChart()
        {
            ScottPlot.Plot plt;
            int i;
            int k;
            bool any;
            double xmin;
            double xmax;
            double ymin;
            double ymax;
            double span;
            double mid;
            double half;
            double xpad;
            plt = Plot.Plot;
            plt.Clear();
            any = false;
            xmin = double.MaxValue;
            xmax = double.MinValue;
            ymin = double.MaxValue;
            ymax = double.MinValue;
            for (i = 0; i < _ports.Count; i++)
            {
                double[] xs;
                double[] ys;
                ScottPlot.Plottables.Scatter sc;
                CopyPts(_ports[i], out xs, out ys);
                if (ys.Length == 0)
                {
                    continue;
                }
                for (k = 0; k < ys.Length; k++)
                {
                    if (xs[k] < xmin)
                    {
                        xmin = xs[k];
                    }
                    if (xs[k] > xmax)
                    {
                        xmax = xs[k];
                    }
                    if (ys[k] < ymin)
                    {
                        ymin = ys[k];
                    }
                    if (ys[k] > ymax)
                    {
                        ymax = ys[k];
                    }
                }
                sc = plt.Add.Scatter(xs, ys);
                sc.LegendText = _ports[i].PortName;
                sc.Color = ScottPlot.Color.FromHex(_ports[i].ColorHex);
                sc.LineWidth = 2;
                sc.MarkerSize = 0;
                any = true;
            }
            plt.Axes.Left.Label.Text = "温度 ℃";
            plt.Axes.DateTimeTicksBottom();
            if (any)
            {
                /* 温度只晃 0.0几度时，贴着最小最大缩放会把噪声拉满整张图。纵轴至少 2℃。 */
                span = ymax - ymin;
                mid = (ymin + ymax) * 0.5;
                half = span * 0.6;
                if (half < 1.0)
                {
                    half = 1.0;
                }
                if (xmax <= xmin)
                {
                    xmax = xmin + (1.0 / 86400.0);
                }
                xpad = (xmax - xmin) * 0.02;
                plt.Axes.SetLimits(xmin - xpad, xmax + xpad, mid - half, mid + half);
                plt.ShowLegend();
            }
            Plot.Refresh();
        }

        static void CopyPts(PortVm vm, out double[] xs, out double[] ys)
        {
            int n;
            int step;
            int i;
            int k;
            lock (vm.Gate)
            {
                n = vm.Temps.Count;
                step = 1;
                if (n > 600)
                {
                    step = (n / 600) + 1;
                }
                k = 0;
                for (i = 0; i < n; i += step)
                {
                    k = k + 1;
                }
                xs = new double[k];
                ys = new double[k];
                k = 0;
                for (i = 0; i < n; i += step)
                {
                    xs[k] = vm.Times[i].ToOADate();
                    ys[k] = vm.Temps[i];
                    k = k + 1;
                }
            }
        }

        void BtnAddFree_Click(object sender, RoutedEventArgs e)
        {
            HashSet<string> have;
            string[] names;
            int n;
            int i;
            have = new HashSet<string>(_ports.Select(p => p.PortName), StringComparer.OrdinalIgnoreCase);
            names = SerialPort.GetPortNames().OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray();
            n = 0;
            for (i = 0; i < names.Length; i++)
            {
                if (!have.Contains(names[i]))
                {
                    AddVm(names[i], TxtAddr.Text, TxtModel.Text, SelectedBaud(), "");
                    n = n + 1;
                }
            }
            SavePorts();
            if (n == 0)
            {
                MessageBox.Show("没有新的空闲串口。", "温度上位机");
            }
        }

        void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            string name;
            name = (TxtManual.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("先填写串口名。", "温度上位机");
                return;
            }
            AddVm(name, TxtAddr.Text, TxtModel.Text, SelectedBaud(), "");
            SavePorts();
        }

        void BtnDel_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            vm = GridPorts.SelectedItem as PortVm;
            if (vm == null)
            {
                return;
            }
            _hub.Disconnect(vm);
            _ports.Remove(vm);
            SavePorts();
        }

        void BtnConnAll_Click(object sender, RoutedEventArgs e)
        {
            int i;
            for (i = 0; i < _ports.Count; i++)
            {
                ConnectOne(_ports[i], false);
            }
        }

        void BtnDiscAll_Click(object sender, RoutedEventArgs e)
        {
            _hub.DisconnectAll(_ports.ToList());
        }

        void BtnConnSel_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            vm = GridPorts.SelectedItem as PortVm;
            if (vm == null)
            {
                MessageBox.Show("先选中一路。", "温度上位机");
                return;
            }
            ConnectOne(vm, true);
        }

        void BtnDiscSel_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            vm = GridPorts.SelectedItem as PortVm;
            if (vm != null)
            {
                _hub.Disconnect(vm);
            }
        }

        void ConnectOne(PortVm vm, bool tell)
        {
            string err;
            int baud;
            if (vm.Connected)
            {
                return;
            }
            baud = vm.Baud;
            if (baud <= 0)
            {
                baud = SelectedBaud();
                vm.Baud = baud;
            }
            vm.Addr = Proto.NormAddr(vm.Addr);
            if (_hub.Connect(vm, baud, out err))
            {
                return;
            }
            lock (vm.Gate)
            {
                vm.LiveStatus = "打开失败";
                vm.LiveFeedback = "打开失败";
                vm.LinkUp = false;
            }
            if (tell)
            {
                MessageBox.Show(vm.PortName + " 打开失败：" + err, "温度上位机");
            }
        }

        int SelectedBaud()
        {
            if (CmbBaud.SelectedItem is int n)
            {
                return n;
            }
            return 9600;
        }

        void ChkStream_Changed(object sender, RoutedEventArgs e)
        {
            if (_hub == null)
            {
                return;
            }
            _hub.UseStream = ChkStream.IsChecked == true;
        }

        void ChkRts_Changed(object sender, RoutedEventArgs e)
        {
            if (_hub == null)
            {
                return;
            }
            _hub.Rts = ChkRts.IsChecked == true;
        }

        void BtnClearChart_Click(object sender, RoutedEventArgs e)
        {
            int i;
            for (i = 0; i < _ports.Count; i++)
            {
                lock (_ports[i].Gate)
                {
                    _ports[i].Times.Clear();
                    _ports[i].Temps.Clear();
                }
            }
            DrawChart();
        }

        void GridPorts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            PortVm vm;
            vm = GridPorts.SelectedItem as PortVm;
            ShowBig(vm);
            FillCoefBoxes(vm);
        }

        void FillCoefBoxes(PortVm vm)
        {
            if ((vm != null) && vm.R0Text != "—")
            {
                TxtR0.Text = vm.R0Text;
                TxtA.Text = vm.AText;
                TxtB.Text = vm.BText;
            }
        }

        void GridPorts_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            PortVm vm;
            string header;
            vm = e.Row.Item as PortVm;
            header = e.Column.Header as string;
            if ((vm != null) && vm.Connected && ((header == "地址") || (header == "波特率")))
            {
                e.Cancel = true;
            }
        }

        void GridPorts_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(SavePorts));
        }

        async void BtnReadCoef_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            JobResult result;
            vm = NeedPort();
            if ((vm == null) || _busy)
            {
                return;
            }
            _busy = true;
            try
            {
                result = await _hub.ReadCoefAsync(vm);
                Publish(vm);
                FillCoefBoxes(vm);
                PaintFeedback(result.Feedback, Describe(result));
            }
            finally
            {
                _busy = false;
            }
        }

        async void BtnReadAddr_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            JobResult result;
            vm = NeedPort();
            if ((vm == null) || _busy)
            {
                return;
            }
            _busy = true;
            try
            {
                result = await _hub.ReadAddrAsync(vm);
                Publish(vm);
                PaintFeedback(result.Feedback, AddrDetail(result));
            }
            finally
            {
                _busy = false;
            }
        }

        async void BtnSetAddr_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            int n;
            JobResult result;
            vm = NeedPort();
            if ((vm == null) || _busy)
            {
                return;
            }
            if (!int.TryParse((TxtNewAddr.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || (n < 1) || (n > 254))
            {
                MessageBox.Show("新地址用 1 到 254。255 是广播地址。", "温度上位机");
                return;
            }
            if (MessageBox.Show("把 " + vm.PortName + " 的地址改成 " + n.ToString(CultureInfo.InvariantCulture) + "？\n改完以后这条口上的命令都会用新地址。", "修改地址", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            _busy = true;
            try
            {
                result = await _hub.SetAddrAsync(vm, n);
                Publish(vm);
                SavePorts();
                PaintFeedback(result.Feedback, AddrDetail(result));
            }
            finally
            {
                _busy = false;
            }
        }

        async void BtnFactory_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            JobResult result;
            vm = NeedPort();
            if ((vm == null) || _busy)
            {
                return;
            }
            if (MessageBox.Show("恢复 " + vm.PortName + " 出厂？\n地址回到 1，R0/A/B 回到默认值，并写入 Flash。", "恢复出厂", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            _busy = true;
            try
            {
                result = await _hub.FactoryAsync(vm);
                Publish(vm);
                FillCoefBoxes(vm);
                SavePorts();
                PaintFeedback(result.Feedback, Describe(result));
            }
            finally
            {
                _busy = false;
            }
        }

        static string AddrDetail(JobResult r)
        {
            if (r.HasNewAddr)
            {
                return "地址 " + r.NewAddr.ToString(CultureInfo.InvariantCulture) + (string.IsNullOrEmpty(r.Reply) ? "" : "\n原文  " + r.Reply);
            }
            if (!string.IsNullOrEmpty(r.Reply))
            {
                return "原文  " + r.Reply;
            }
            return "没有读到设备回复。";
        }

        void BtnIec_Click(object sender, RoutedEventArgs e)
        {
            TxtR0.Text = "100";
            TxtA.Text = "0.0039083";
            TxtB.Text = "-0.0000005775";
        }

        async void BtnWrite_Click(object sender, RoutedEventArgs e)
        {
            PortVm vm;
            double r0;
            double a;
            double b;
            string err;
            string note;
            JobResult result;
            vm = NeedPort();
            if ((vm == null) || _busy)
            {
                return;
            }
            if (!TryCoef(out r0, out a, out b, out err))
            {
                MessageBox.Show(err, "温度上位机");
                return;
            }
            if (MessageBox.Show(ConfirmText(vm, r0, a, b), "写入修正", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            note = (TxtNote.Text ?? "").Trim();
            _busy = true;
            try
            {
                result = await _hub.WriteAsync(vm, r0, a, b);
                Publish(vm);
                Remember(vm, result, note, "");
                PaintFeedback(result.Feedback, Describe(result));
            }
            finally
            {
                _busy = false;
            }
        }

        PortVm NeedPort()
        {
            PortVm vm;
            vm = GridPorts.SelectedItem as PortVm;
            if (vm == null)
            {
                MessageBox.Show("先在实时页选中一路。", "温度上位机");
                return null;
            }
            if (!vm.Connected)
            {
                MessageBox.Show(vm.PortName + " 还没有连接。", "温度上位机");
                return null;
            }
            return vm;
        }

        bool TryCoef(out double r0, out double a, out double b, out string err)
        {
            err = "";
            r0 = 0;
            a = 0;
            b = 0;
            if (!TryNum(TxtR0.Text, out r0))
            {
                err = "R0 不是数字";
                return false;
            }
            if (!TryNum(TxtA.Text, out a))
            {
                err = "A 不是数字";
                return false;
            }
            if (!TryNum(TxtB.Text, out b))
            {
                err = "B 不是数字";
                return false;
            }
            return true;
        }

        static bool TryNum(string text, out double v)
        {
            string s;
            s = (text ?? "").Trim();
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                return !double.IsNaN(v) && !double.IsInfinity(v);
            }
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out v))
            {
                return !double.IsNaN(v) && !double.IsInfinity(v);
            }
            return false;
        }

        static string ConfirmText(PortVm vm, double r0, double a, double b)
        {
            return "确认写入 " + vm.PortName + "（型号 " + vm.ModelKey() + "，地址 " + Proto.NormAddr(vm.Addr) + "）？\n"
                + "R0 = " + Proto.FmtR0(r0) + "\n"
                + "A = " + Proto.FmtA(a) + "\n"
                + "B = " + Proto.FmtB(b) + "\n"
                + "要先收到 OK SET_ALL，再收到 OK SAVE，并且 GET_COEF 回读一致，才能拿去批发。";
        }

        void Remember(PortVm vm, JobResult result, string note, string recipeId)
        {
            CorrRecord rec;
            rec = new CorrRecord();
            rec.Id = DateTime.Now.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture) + "-" + vm.PortName;
            rec.At = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            rec.Model = vm.ModelKey();
            rec.Port = vm.PortName;
            rec.Addr = Proto.NormAddr(vm.Addr);
            rec.HasTemp = result.HasTemp;
            rec.Temp = result.Temp;
            rec.HasBefore = result.HasBefore;
            rec.BeforeR0 = result.BeforeR0;
            rec.BeforeA = result.BeforeA;
            rec.BeforeB = result.BeforeB;
            rec.R0 = result.R0;
            rec.A = result.A;
            rec.B = result.B;
            rec.HasBack = result.HasBack;
            rec.BackR0 = result.BackR0;
            rec.BackA = result.BackA;
            rec.BackB = result.BackB;
            rec.Ok = result.Ok;
            rec.Feedback = result.Feedback ?? "";
            rec.Note = note ?? "";
            rec.Reply = result.Reply ?? "";
            rec.RecipeId = recipeId ?? "";
            _records.Insert(0, rec);
            try
            {
                _store.SaveRecords(_records);
            }
            catch (Exception ex)
            {
                _hub.Log("保存档案失败 " + ex.Message);
            }
            ShowRecords();
        }

        static string Describe(JobResult r)
        {
            StringBuilder sb;
            sb = new StringBuilder();
            if (r.HasTemp)
            {
                sb.Append("当时温度 ").Append(r.Temp.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ℃    ");
            }
            if (r.HasBefore)
            {
                sb.Append("改前 R0=").Append(Proto.FmtR0(r.BeforeR0))
                    .Append(" A=").Append(Proto.FmtA(r.BeforeA))
                    .Append(" B=").Append(Proto.FmtB(r.BeforeB)).Append("    ");
            }
            if (r.Done && ((r.Feedback == "回读一致") || (r.Feedback == "回读不一致") || (r.R0 != 0) || (r.A != 0) || (r.B != 0)))
            {
                sb.Append("写入 R0=").Append(Proto.FmtR0(r.R0))
                    .Append(" A=").Append(Proto.FmtA(r.A))
                    .Append(" B=").Append(Proto.FmtB(r.B)).Append("    ");
            }
            if (r.HasBack)
            {
                sb.Append("回读 R0=").Append(Proto.FmtR0(r.BackR0))
                    .Append(" A=").Append(Proto.FmtA(r.BackA))
                    .Append(" B=").Append(Proto.FmtB(r.BackB));
            }
            if (!string.IsNullOrEmpty(r.Reply))
            {
                sb.Append("\n原文  ").Append(r.Reply);
            }
            if (sb.Length == 0)
            {
                return "没有读到设备回复。";
            }
            return sb.ToString();
        }

        void PaintFeedback(string feedback, string detail)
        {
            string fb;
            fb = feedback ?? "";
            LblFeedback.Text = (fb.Length == 0) ? "无反馈" : fb;
            LblReply.Text = detail ?? "";
            if (fb.Contains("不一致") || fb.Contains("超时") || fb.Contains("未确认") || fb.Contains("断开") || fb.Contains("失败") || fb.Contains("未存"))
            {
                BoxFb.Background = new SolidColorBrush(Color.FromRgb(0xFD, 0xEC, 0xEA));
                LblFeedback.Foreground = new SolidColorBrush(Color.FromRgb(0xC4, 0x3A, 0x34));
            }
            else if (fb.Contains("一致") || fb.Contains("已读取") || fb.Contains("地址已改") || fb.Contains("已恢复"))
            {
                BoxFb.Background = new SolidColorBrush(Color.FromRgb(0xE7, 0xF4, 0xEC));
                LblFeedback.Foreground = new SolidColorBrush(Color.FromRgb(0x2E, 0x7D, 0x57));
            }
            else
            {
                BoxFb.Background = new SolidColorBrush(Color.FromRgb(0xEE, 0xF3, 0xF6));
                LblFeedback.Foreground = new SolidColorBrush(Color.FromRgb(0x20, 0x2B, 0x36));
            }
        }

        void ShowRecords()
        {
            CorrRecord keep;
            int i;
            keep = GridRec.SelectedItem as CorrRecord;
            _shown.Clear();
            for (i = 0; i < _records.Count; i++)
            {
                if ((ChkOkOnly.IsChecked == true) && !_records[i].Ok)
                {
                    continue;
                }
                _shown.Add(_records[i]);
            }
            if ((keep != null) && _shown.Contains(keep))
            {
                GridRec.SelectedItem = keep;
            }
        }

        void ChkOkOnly_Changed(object sender, RoutedEventArgs e)
        {
            if (_shown == null)
            {
                return;
            }
            ShowRecords();
        }

        void GridRec_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_busy)
            {
                return;
            }
            RefreshBatch();
        }

        void GridRec_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            BtnLoadRec_Click(sender, e);
        }

        void BtnLoadRec_Click(object sender, RoutedEventArgs e)
        {
            CorrRecord rec;
            PortVm vm;
            rec = GridRec.SelectedItem as CorrRecord;
            if (rec == null)
            {
                return;
            }
            TxtR0.Text = rec.R0Text;
            TxtA.Text = rec.AText;
            TxtB.Text = rec.BText;
            TxtNote.Text = rec.Note ?? "";
            vm = _ports.FirstOrDefault(p => string.Equals(p.PortName, rec.Port, StringComparison.OrdinalIgnoreCase));
            if (vm != null)
            {
                GridPorts.SelectedItem = vm;
                GridPorts.ScrollIntoView(vm);
            }
            PaintFeedback("已载入档案", rec.At + "  " + rec.Model + "  " + rec.Port + "  " + rec.ResultText);
        }

        void BtnDelRec_Click(object sender, RoutedEventArgs e)
        {
            CorrRecord rec;
            rec = GridRec.SelectedItem as CorrRecord;
            if (rec == null)
            {
                return;
            }
            if (MessageBox.Show("删除这条修正记录？", "档案", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            _records.Remove(rec);
            _store.SaveRecords(_records);
            ShowRecords();
            RefreshBatch();
        }

        void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            StringBuilder sb;
            int i;
            CorrRecord r;
            dlg = new SaveFileDialog();
            dlg.Filter = "CSV|*.csv";
            dlg.FileName = "温度修正档案.csv";
            if (dlg.ShowDialog() != true)
            {
                return;
            }
            sb = new StringBuilder();
            sb.AppendLine("时间,型号,串口,地址,结果,温度,改前R0,改前A,改前B,写入R0,写入A,写入B,回读R0,回读A,回读B,备注,来源,原文");
            for (i = 0; i < _records.Count; i++)
            {
                r = _records[i];
                sb.Append(Csv(r.At)).Append(',')
                    .Append(Csv(r.Model)).Append(',')
                    .Append(Csv(r.Port)).Append(',')
                    .Append(Csv(r.Addr)).Append(',')
                    .Append(Csv(r.ResultText)).Append(',')
                    .Append(r.HasTemp ? r.Temp.ToString("0.00", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(r.HasBefore ? r.BeforeR0.ToString("G9", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(r.HasBefore ? r.BeforeA.ToString("G9", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(r.HasBefore ? r.BeforeB.ToString("G9", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(r.R0.ToString("G9", CultureInfo.InvariantCulture)).Append(',')
                    .Append(r.A.ToString("G9", CultureInfo.InvariantCulture)).Append(',')
                    .Append(r.B.ToString("G9", CultureInfo.InvariantCulture)).Append(',')
                    .Append(r.HasBack ? r.BackR0.ToString("G9", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(r.HasBack ? r.BackA.ToString("G9", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(r.HasBack ? r.BackB.ToString("G9", CultureInfo.InvariantCulture) : "").Append(',')
                    .Append(Csv(r.Note)).Append(',')
                    .Append(Csv(r.RecipeId)).Append(',')
                    .Append(Csv(r.Reply))
                    .AppendLine();
            }
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        }

        static string Csv(string s)
        {
            s = s ?? "";
            if (s.IndexOfAny(new char[] { ',', '"', '\n', '\r' }) < 0)
            {
                return s;
            }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        void BtnRefreshBatch_Click(object sender, RoutedEventArgs e)
        {
            RefreshBatch();
        }

        void RefreshBatch()
        {
            CorrRecord rec;
            int i;
            BatchVm row;
            if (_batch == null)
            {
                return;
            }
            rec = GridRec.SelectedItem as CorrRecord;
            _batch.Clear();
            if (rec == null)
            {
                LblRecipe.Text = "先在左边选一条回读一致的档案。";
                return;
            }
            LblRecipe.Text = rec.At + "  " + rec.Model + "  " + rec.ResultText
                + "\nR0 " + rec.R0Text + "    A " + rec.AText + "    B " + rec.BText;
            for (i = 0; i < _ports.Count; i++)
            {
                if (!string.Equals(_ports[i].ModelKey(), (rec.Model ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                row = new BatchVm();
                row.PortName = _ports[i].PortName;
                row.Addr = _ports[i].Addr;
                row.Model = _ports[i].ModelKey();
                row.Linked = _ports[i].Connected;
                row.Pick = _ports[i].Connected;
                row.Status = _ports[i].Connected ? "已连接" : "未连接";
                _batch.Add(row);
            }
            if (_batch.Count == 0)
            {
                LblBatchSum.Text = "列表里没有型号为 " + rec.Model + " 的串口。";
            }
            else
            {
                LblBatchSum.Text = "同型号 " + _batch.Count.ToString(CultureInfo.InvariantCulture) + " 路。未连接的不会写入。";
            }
        }

        async void BtnBatch_Click(object sender, RoutedEventArgs e)
        {
            CorrRecord rec;
            List<BatchVm> picks;
            List<Task<JobResult>> tasks;
            JobResult[] results;
            PortVm vm;
            int i;
            int ok;
            int bad;
            if (_busy)
            {
                return;
            }
            rec = GridRec.SelectedItem as CorrRecord;
            if ((rec == null) || !rec.Ok)
            {
                MessageBox.Show("请选择一条回读一致的档案。", "批发");
                return;
            }
            picks = _batch.Where(b => b.Pick && b.Linked).ToList();
            if (picks.Count == 0)
            {
                MessageBox.Show("没有勾选已连接的同型号传感器。", "批发");
                return;
            }
            if (MessageBox.Show(
                "把这条修正写到 " + picks.Count.ToString(CultureInfo.InvariantCulture) + " 路 " + rec.Model + "？\n"
                + string.Join("、", picks.Select(p => p.PortName)) + "\n"
                + "R0 " + rec.R0Text + "  A " + rec.AText + "  B " + rec.BText,
                "批发", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            _busy = true;
            try
            {
                tasks = new List<Task<JobResult>>();
                for (i = 0; i < picks.Count; i++)
                {
                    picks[i].Status = "写入中";
                    vm = _ports.First(p => string.Equals(p.PortName, picks[i].PortName, StringComparison.OrdinalIgnoreCase));
                    tasks.Add(_hub.WriteAsync(vm, rec.R0, rec.A, rec.B));
                }
                results = await Task.WhenAll(tasks);
                ok = 0;
                bad = 0;
                for (i = 0; i < results.Length; i++)
                {
                    vm = _ports.First(p => string.Equals(p.PortName, picks[i].PortName, StringComparison.OrdinalIgnoreCase));
                    picks[i].Status = results[i].Feedback;
                    Remember(vm, results[i], rec.Note, rec.Id);
                    if (results[i].Ok)
                    {
                        ok = ok + 1;
                    }
                    else
                    {
                        bad = bad + 1;
                    }
                }
                RefreshBatch();
                LblBatchSum.Text = "完成。回读一致 " + ok.ToString(CultureInfo.InvariantCulture)
                    + " 路，未通过 " + bad.ToString(CultureInfo.InvariantCulture) + " 路。";
                PaintFeedback(
                    (bad == 0) ? "回读一致" : "批发结束",
                    LblBatchSum.Text);
            }
            finally
            {
                _busy = false;
            }
        }

        void BtnClrLog_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Clear();
        }

        void SavePorts()
        {
            List<t_PortSave> rows;
            int i;
            t_PortSave row;
            rows = new List<t_PortSave>();
            for (i = 0; i < _ports.Count; i++)
            {
                row = new t_PortSave();
                row.Port = _ports[i].PortName;
                row.Addr = Proto.NormAddr(_ports[i].Addr);
                row.Model = _ports[i].ModelKey();
                row.Baud = _ports[i].Baud;
                row.Color = _ports[i].ColorHex;
                rows.Add(row);
            }
            try
            {
                _store.SavePorts(rows);
            }
            catch (Exception ex)
            {
                _hub.Log("保存串口列表失败 " + ex.Message);
            }
        }

        void SaveSettings()
        {
            t_Settings set;
            set = new t_Settings();
            set.Baud = SelectedBaud();
            set.Addr = TxtAddr.Text;
            set.Model = TxtModel.Text;
            set.UseStream = ChkStream.IsChecked == true;
            set.Rts = ChkRts.IsChecked == true;
            try
            {
                _store.SaveSettings(set);
            }
            catch
            {
            }
        }

        void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _closing = true;
            _timer.Stop();
            _hub.DisconnectAll(_ports.ToList());
            SavePorts();
            SaveSettings();
        }
    }
}
