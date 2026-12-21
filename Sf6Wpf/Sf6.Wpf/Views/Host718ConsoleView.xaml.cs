using System;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：718 设备串口调试页 ====================
    /* 直连设备 console（uart1/msh），与 LoRa Host 页互斥占同一 COM，可分口并行。 */
    public partial class Host718ConsoleView : UserControl
    {
        #region 字段

        private readonly SerialConsoleClient Client = new SerialConsoleClient();
        private readonly PortGuard Ports;
        private readonly ConfigStore Store;
        private readonly SessionLog Sess;
        private readonly Action<string> AppLog;
        private readonly StringBuilder Buf = new StringBuilder(65536);
        private string HeldPort = "";
        private const int MaxChars = 400000;
        /* 上翻或点暂停后为 true：仍收包，不滚到底，便于盯着某条报文 */
        private bool FollowPaused;
        private ScrollViewer LogScroll;
        private bool IgnoreScrollEvt;

        #endregion

        #region 构造

        public Host718ConsoleView(Action<string> appLog, PortGuard ports, ConfigStore store, SessionLog sess)
        {
            InitializeComponent();
            AppLog = appLog;
            Ports = ports;
            Store = store;
            Sess = sess;
            Client.LineRx += OnLine;
            Client.Log += OnClientLog;
            Client.Closed += OnClosed;
            FillBaud();
            FillQuick();
            RefreshPorts();
            LoadCfg();
            UpdateLinkUi(false);
            UpdateFollowUi();
            ChkAutoScroll.Checked += ChkAutoScroll_Changed;
            ChkAutoScroll.Unchecked += ChkAutoScroll_Changed;
        }

        #endregion

        #region 对外

        public bool Con_IsConnected
        {
            get { return Client.IsConnected; }
        }

        public void Con_Stop()
        {
            Client.Disconnect();
            ReleaseHeld();
            UpdateLinkUi(false);
        }

        #endregion

        #region 事件

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshPorts();
        }

        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            string port;
            string reason;
            int baud;
            bool ok;

            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    Con_Stop();
                    AppendUi("[本机] 已断开");
                    break;
                default:
                    port = (CmbPort.Text ?? "").Trim();
                    switch (string.IsNullOrWhiteSpace(port) ? 1 : 0)
                    {
                        case 1:
                            MessageBox.Show("请选择串口");
                            break;
                        default:
                            reason = "";
                            switch ((Ports != null) && !Ports.TryAcquire(port, t_PortOwner.HostConsole, out reason) ? 1 : 0)
                            {
                                case 1:
                                    MessageBox.Show(reason, "串口占用");
                                    break;
                                default:
                                    if (!int.TryParse((CmbBaud.Text ?? "").Trim(), out baud))
                                    {
                                        baud = 115200;
                                    }
                                    BtnConnect.IsEnabled = false;
                                    try
                                    {
                                        ok = await Task.Run(() => Client.Connect(port, baud));
                                    }
                                    catch (Exception ex)
                                    {
                                        ok = false;
                                        AppendUi("[本机] 连接异常: " + ex.Message);
                                    }
                                    BtnConnect.IsEnabled = true;
                                    switch (ok ? 1 : 0)
                                    {
                                        case 1:
                                            HeldPort = port;
                                            UpdateLinkUi(true);
                                            SaveCfg(port, baud);
                                            Sess?.Log_Op("连接", "718调试串口 " + port + " @" + baud, "718串口调试");
                                            AppendUi("[本机] 已连接 " + port + " @" + baud);
                                            break;
                                        default:
                                            if (Ports != null)
                                            {
                                                Ports.Release(port, t_PortOwner.HostConsole);
                                            }
                                            UpdateLinkUi(false);
                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            DoSend();
        }

        private void TxtSend_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key == Key.Enter ? 1 : 0)
            {
                case 1:
                    DoSend();
                    e.Handled = true;
                    break;
                default:
                    break;
            }
        }

        private void BtnClr_Click(object sender, RoutedEventArgs e)
        {
            Buf.Length = 0;
            TxtLog.Text = "";
        }

        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            switch (FollowPaused ? 1 : 0)
            {
                case 1:
                    ResumeFollow(true);
                    break;
                default:
                    FollowPaused = true;
                    UpdateFollowUi();
                    break;
            }
        }

        private void BtnJump_Click(object sender, RoutedEventArgs e)
        {
            ResumeFollow(true);
        }

        private void ChkAutoScroll_Changed(object sender, RoutedEventArgs e)
        {
            switch ((ChkAutoScroll.IsChecked == true) && !FollowPaused ? 1 : 0)
            {
                case 1:
                    ScrollToLatest();
                    break;
                default:
                    break;
            }
            UpdateFollowUi();
        }

        private void TxtLog_Loaded(object sender, RoutedEventArgs e)
        {
            switch (LogScroll != null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    LogScroll = FindScrollViewer(TxtLog);
                    switch (LogScroll != null ? 1 : 0)
                    {
                        case 1:
                            LogScroll.ScrollChanged += LogScroll_Changed;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void LogScroll_Changed(object sender, ScrollChangedEventArgs e)
        {
            switch (IgnoreScrollEvt ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (IsAtBottom() ? 1 : 0)
                    {
                        case 1:
                            /* 用户自己滚回底部：若开了自动跟新则恢复 */
                            switch ((ChkAutoScroll.IsChecked == true) && FollowPaused ? 1 : 0)
                            {
                                case 1:
                                    FollowPaused = false;
                                    UpdateFollowUi();
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            /* 上翻查看：自动暂停，避免新报文抢走视线 */
                            switch ((e.ExtentHeightChange == 0) && !FollowPaused ? 1 : 0)
                            {
                                case 1:
                                    FollowPaused = true;
                                    UpdateFollowUi();
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            dlg = new SaveFileDialog();
            dlg.Filter = "日志 (*.txt)|*.txt|全部|*.*";
            dlg.FileName = "718_console_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    try
                    {
                        File.WriteAllText(dlg.FileName, Buf.ToString(), Encoding.UTF8);
                        AppendUi("[本机] 已保存 " + dlg.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("保存失败: " + ex.Message);
                    }
                    break;
                default:
                    break;
            }
        }

        private void CmbQuick_Changed(object sender, SelectionChangedEventArgs e)
        {
            string s;
            s = (CmbQuick.SelectedItem as string) ?? "";
            switch (string.IsNullOrEmpty(s) || (s.IndexOf('—') >= 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    TxtSend.Text = s;
                    TxtSend.CaretIndex = TxtSend.Text.Length;
                    TxtSend.Focus();
                    break;
            }
        }

        #endregion

        #region 内部

        private void FillBaud()
        {
            CmbBaud.Items.Clear();
            CmbBaud.Items.Add("115200");
            CmbBaud.Items.Add("921600");
            CmbBaud.Items.Add("57600");
            CmbBaud.Items.Add("38400");
            CmbBaud.Items.Add("19200");
            CmbBaud.Items.Add("9600");
            CmbBaud.SelectedIndex = 0;
        }

        private void FillQuick()
        {
            CmbQuick.Items.Clear();
            CmbQuick.Items.Add("— 常用命令 —");
            CmbQuick.Items.Add("help");
            CmbQuick.Items.Add("version");
            CmbQuick.Items.Add("list_device");
            CmbQuick.Items.Add("ps");
            CmbQuick.Items.Add("free");
            CmbQuick.Items.Add("set_params <model> <sn>");
            CmbQuick.Items.Add("show_sf6_full_debug_info");
            CmbQuick.Items.Add("close_sf6_full_debug_info");
            CmbQuick.Items.Add("show_50ppm_debug_info");
            CmbQuick.Items.Add("close_50ppm_debug_info");
            CmbQuick.Items.Add("show_1000ppm_debug_info");
            CmbQuick.Items.Add("close_1000ppm_debug_info");
            CmbQuick.SelectedIndex = 0;
            CmbQuick.SelectionChanged += CmbQuick_Changed;
        }

        private void RefreshPorts()
        {
            string cur;
            string[] ports;
            int i;

            cur = (CmbPort.Text ?? "").Trim();
            ports = SerialPort.GetPortNames();
            Array.Sort(ports, StringComparer.OrdinalIgnoreCase);
            CmbPort.Items.Clear();
            for (i = 0; i < ports.Length; i++)
            {
                CmbPort.Items.Add(ports[i]);
            }
            switch (!string.IsNullOrEmpty(cur) ? 1 : 0)
            {
                case 1:
                    CmbPort.Text = cur;
                    break;
                default:
                    switch (ports.Length > 0 ? 1 : 0)
                    {
                        case 1:
                            CmbPort.SelectedIndex = 0;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void LoadCfg()
        {
            t_HostCfg h;
            t_AppConfig cfg;
            switch (Store != null ? 1 : 0)
            {
                case 1:
                    cfg = Store.App_Load();
                    h = (cfg != null) ? cfg.Host : null;
                    switch (h != null ? 1 : 0)
                    {
                        case 1:
                            switch (!string.IsNullOrWhiteSpace(h.ConsolePort) ? 1 : 0)
                            {
                                case 1:
                                    CmbPort.Text = h.ConsolePort;
                                    break;
                                default:
                                    break;
                            }
                            switch (!string.IsNullOrWhiteSpace(h.ConsoleBaud) ? 1 : 0)
                            {
                                case 1:
                                    CmbBaud.Text = h.ConsoleBaud;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private void SaveCfg(string port, int baud)
        {
            t_AppConfig cfg;
            switch (Store != null ? 1 : 0)
            {
                case 1:
                    cfg = Store.App_Load() ?? new t_AppConfig();
                    switch (cfg.Host != null ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            cfg.Host = new t_HostCfg();
                            break;
                    }
                    cfg.Host.ConsolePort = port ?? "";
                    cfg.Host.ConsoleBaud = baud.ToString();
                    Store.App_Save(cfg);
                    break;
                default:
                    break;
            }
        }

        private void BtnWriteId_Click(object sender, RoutedEventArgs e)
        {
            string model;
            string sn;
            string cmd;
            bool crlf;
            model = (TxtModel.Text ?? "").Trim();
            sn = (TxtSn.Text ?? "").Trim();
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    MessageBox.Show("请先连接调试串口");
                    return;
            }
            switch ((model.Length >= 1) && (model.Length <= 16)
                    && (sn.Length >= 1) && (sn.Length <= 16)
                    && (model.IndexOf(' ') < 0) && (sn.IndexOf(' ') < 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    MessageBox.Show("Model 和 Serial No 各为 1～16 个字符，不能含空格。");
                    return;
            }
            switch (MessageBox.Show(
                "写入 Model = " + model + "\nSerial No = " + sn + "\n设备会立刻保存。",
                "确认",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) == MessageBoxResult.Yes ? 1 : 0)
            {
                case 1:
                    cmd = "set_params " + model + " " + sn;
                    crlf = true;
                    switch (Client.SendLine(cmd, crlf) ? 1 : 0)
                    {
                        case 1:
                            AppendUi("> " + cmd);
                            break;
                        default:
                            MessageBox.Show("发送失败");
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private void DoSend()
        {
            string t;
            bool crlf;
            t = TxtSend.Text ?? "";
            crlf = (ChkCrLf.IsChecked == true);
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    switch (Client.SendLine(t, crlf) ? 1 : 0)
                    {
                        case 1:
                            AppendUi("> " + t);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    MessageBox.Show("请先连接调试串口");
                    break;
            }
        }

        private void OnLine(string line)
        {
            Dispatcher.BeginInvoke(new Action(() => AppendUi(line ?? "")));
        }

        private void OnClientLog(string msg)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                AppendUi("[本机] " + (msg ?? ""));
                AppLog?.Invoke(msg);
            }));
        }

        private void OnClosed()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                ReleaseHeld();
                UpdateLinkUi(false);
            }));
        }

        private void AppendUi(string line)
        {
            string stamp;
            string row;
            stamp = "";
            switch ((ChkStamp.IsChecked == true) ? 1 : 0)
            {
                case 1:
                    stamp = DateTime.Now.ToString("HH:mm:ss.fff") + " ";
                    break;
                default:
                    break;
            }
            row = stamp + (line ?? "");
            Buf.AppendLine(row);
            switch (Buf.Length > MaxChars ? 1 : 0)
            {
                case 1:
                    /* 暂停查看时不整表重写，避免视口跳动 */
                    switch (FollowPaused ? 1 : 0)
                    {
                        case 1:
                            Buf.Remove(0, Buf.Length - (MaxChars / 2));
                            break;
                        default:
                            Buf.Remove(0, Buf.Length - (MaxChars / 2));
                            TxtLog.Text = Buf.ToString();
                            break;
                    }
                    break;
                default:
                    switch (string.IsNullOrEmpty(TxtLog.Text) ? 1 : 0)
                    {
                        case 1:
                            TxtLog.Text = row + Environment.NewLine;
                            break;
                        default:
                            TxtLog.AppendText(row + Environment.NewLine);
                            break;
                    }
                    break;
            }
            switch (ShouldFollow() ? 1 : 0)
            {
                case 1:
                    ScrollToLatest();
                    break;
                default:
                    break;
            }
        }

        private bool ShouldFollow()
        {
            return (ChkAutoScroll.IsChecked == true) && !FollowPaused;
        }

        private void ResumeFollow(bool scroll)
        {
            FollowPaused = false;
            switch ((ChkAutoScroll.IsChecked != true) ? 1 : 0)
            {
                case 1:
                    ChkAutoScroll.IsChecked = true;
                    break;
                default:
                    break;
            }
            switch (scroll ? 1 : 0)
            {
                case 1:
                    ScrollToLatest();
                    break;
                default:
                    break;
            }
            UpdateFollowUi();
        }

        private void ScrollToLatest()
        {
            IgnoreScrollEvt = true;
            try
            {
                TxtLog.CaretIndex = TxtLog.Text.Length;
                TxtLog.ScrollToEnd();
                switch (LogScroll != null ? 1 : 0)
                {
                    case 1:
                        LogScroll.ScrollToEnd();
                        break;
                    default:
                        break;
                }
            }
            finally
            {
                IgnoreScrollEvt = false;
            }
        }

        private bool IsAtBottom()
        {
            bool at;
            at = true;
            switch (LogScroll != null ? 1 : 0)
            {
                case 1:
                    at = (LogScroll.ScrollableHeight <= 1.0)
                        || ((LogScroll.VerticalOffset + 4.0) >= LogScroll.ScrollableHeight);
                    break;
                default:
                    break;
            }
            return at;
        }

        private void UpdateFollowUi()
        {
            switch (FollowPaused ? 1 : 0)
            {
                case 1:
                    BtnPause.Content = "继续跟新";
                    LblFollow.Text = "已暂停（可上翻细看）";
                    LblFollow.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xB8, 0x6C));
                    break;
                default:
                    BtnPause.Content = "暂停跟新";
                    switch ((ChkAutoScroll.IsChecked == true) ? 1 : 0)
                    {
                        case 1:
                            LblFollow.Text = "跟新中";
                            break;
                        default:
                            LblFollow.Text = "未自动跟新";
                            break;
                    }
                    LblFollow.Foreground = (TryFindResource("Muted") as Brush) ?? Brushes.Gray;
                    break;
            }
        }

        private static ScrollViewer FindScrollViewer(DependencyObject root)
        {
            ScrollViewer found;
            int n;
            int i;
            DependencyObject child;
            found = null;
            switch (root == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (root is ScrollViewer ? 1 : 0)
                    {
                        case 1:
                            found = (ScrollViewer)root;
                            break;
                        default:
                            n = VisualTreeHelper.GetChildrenCount(root);
                            for (i = 0; (i < n) && (found == null); i++)
                            {
                                child = VisualTreeHelper.GetChild(root, i);
                                found = FindScrollViewer(child);
                            }
                            break;
                    }
                    break;
            }
            return found;
        }

        private void UpdateLinkUi(bool on)
        {
            System.Windows.Media.Brush brush;
            BtnConnect.Content = on ? "断开" : "连接";
            LblLink.Text = on ? ("● 已连接 " + (Client.PortName ?? "")) : "○ 未连接";
            brush = on
                ? (TryFindResource("Accent") as System.Windows.Media.Brush)
                : (TryFindResource("Muted") as System.Windows.Media.Brush);
            switch (brush != null ? 1 : 0)
            {
                case 1:
                    LblLink.Foreground = brush;
                    break;
                default:
                    break;
            }
        }

        private void ReleaseHeld()
        {
            switch (!string.IsNullOrEmpty(HeldPort) && (Ports != null) ? 1 : 0)
            {
                case 1:
                    Ports.Release(HeldPort, t_PortOwner.HostConsole);
                    HeldPort = "";
                    break;
                default:
                    HeldPort = "";
                    break;
            }
        }

        #endregion
    }
}
