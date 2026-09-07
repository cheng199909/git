using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ModbusASCIIClient;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：单机 TEC 温控页 ====================
    /* 第二串口读业贤 TEC 实际温度，与探头 00D0 画 R–T 图并拟合。 */
    public partial class TecView : UserControl
    {
        #region 字段

        private readonly AppHub Hub;
        private readonly Func<string> ProbePort;
        private readonly Action<string> AppLog;
        private readonly List<double> MarkR = new List<double>();
        private readonly List<double> MarkT = new List<double>();
        private ChartLive Live;
        private string HeldPort = "";
        private double FitA = double.NaN;
        private double FitB = double.NaN;
        private double FitC = double.NaN;
        private double FitR25 = double.NaN;
        private bool Ready;

        #endregion

        public TecView(AppHub hub, Func<string> probePort, Action<string> log)
        {
            Hub = hub;
            ProbePort = probePort;
            AppLog = log ?? (s => { });
            InitializeComponent();
            Loaded += OnLoaded;
        }

        #region 对外 Tec_

        public void Tec_Load(t_AppConfig cfg)
        {
            t_CommCfg c;
            c = (cfg != null) ? cfg.Comm : null;
            switch (c != null ? 1 : 0)
            {
                case 1:
                    FillPorts();
                    if (!string.IsNullOrEmpty(c.TecPort)) { CmbPort.Text = c.TecPort; }
                    SelectBaud(c.TecBaud);
                    TxtTempK.Text = ((c.TempK > 0) ? c.TempK : 0.1).ToString("G5", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
        }

        public void Tec_Save(t_AppConfig cfg)
        {
            switch ((cfg != null) && (cfg.Comm != null) ? 1 : 0)
            {
                case 1:
                    cfg.Comm.TecPort = CmbPort.Text ?? "";
                    cfg.Comm.TecBaud = CmbBaud.Text ?? "57600";
                    cfg.Comm.TempK = ParseD(TxtTempK.Text, 0.1);
                    break;
                default:
                    break;
            }
        }

        public void Tec_Live()
        {
            t_MonitorBuf m;
            switch (Ready ? 1 : 0)
            {
                case 1:
                    m = Hub.State.Monitor;
                    PaintLive(m);
                    DrawChart(m);
                    break;
                default:
                    break;
            }
        }

        public void Tec_Disconnect()
        {
            Hub.Tec.Disconnect();
            Hub.Ports.Release(HeldPort, t_PortOwner.Tec);
            HeldPort = "";
            PaintConn(false);
        }

        public void Tec_ClrChart()
        {
            MarkR.Clear();
            MarkT.Clear();
            FitA = double.NaN;
            FitB = double.NaN;
            FitC = double.NaN;
            FitR25 = double.NaN;
            switch (Live != null ? 1 : 0)
            {
                case 1:
                    Live.Ch_Reset();
                    Live.Ch_Xy("00D0 电阻", "TEC 温度 ℃");
                    break;
                default:
                    break;
            }
            LblFit.Text = "图已清空。";
            LblMark.Text = "记录点 0";
        }

        #endregion

        #region 事件

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    CmbBaud.ItemsSource = new[] { "9600", "19200", "38400", "57600", "115200" };
                    switch (string.IsNullOrEmpty(CmbBaud.Text) ? 1 : 0)
                    {
                        case 1:
                            CmbBaud.SelectedItem = "57600";
                            break;
                        default:
                            SelectBaud(CmbBaud.Text);
                            break;
                    }
                    FillPorts();
                    try
                    {
                        Live = new ChartLive(PlotRt, 1);
                        Live.Ch_Xy("00D0 电阻", "TEC 温度 ℃");
                        Live.Ch_Skin("rt", 2, "#1E88E5");
                        Live.Ch_Skin("mark", 2, "#E53935");
                        Live.Ch_Skin("fit", 1, "#8E24AA");
                    }
                    catch (Exception ex)
                    {
                        AppLog("TEC 图表: " + ex.Message);
                    }
                    Ready = true;
                    break;
            }
        }

        private void BtnPorts_Click(object sender, RoutedEventArgs e)
        {
            FillPorts();
        }

        private void BtnConn_Click(object sender, RoutedEventArgs e)
        {
            switch (Hub.Tec.IsConnected ? 1 : 0)
            {
                case 1:
                    Tec_Disconnect();
                    AppLog("TEC 已断开");
                    break;
                default:
                    ConnectTec();
                    break;
            }
        }

        private void BtnReadNow_Click(object sender, RoutedEventArgs e)
        {
            double t;
            double sp;
            string err;
            switch (NeedTec(out err) ? 1 : 0)
            {
                case 0:
                    Tip(err);
                    break;
                default:
                    switch (Hub.Tec.TryActTemp(out t) ? 1 : 0)
                    {
                        case 1:
                            TxtAct.Text = t.ToString("0.00", CultureInfo.InvariantCulture);
                            Hub.State.Monitor.PendingTecTemp = t;
                            Hub.State.Monitor.HasPendingTec = true;
                            break;
                        default:
                            Tip("读实际温度失败");
                            break;
                    }
                    switch (Hub.Tec.TrySetpoint(out sp) ? 1 : 0)
                    {
                        case 1:
                            TxtSp.Text = sp.ToString("0.##", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void BtnSetSp_Click(object sender, RoutedEventArgs e)
        {
            string err;
            double t;
            t = ParseD(TxtSp.Text, 25);
            switch (NeedTec(out err) && Hub.Tec.TrySetTemp(t, out err) ? 1 : 0)
            {
                case 1:
                    Tip("已下发目标 " + t.ToString("0.##", CultureInfo.InvariantCulture) + " ℃");
                    break;
                default:
                    Tip("下发失败: " + err);
                    break;
            }
        }

        private void BtnTecOn_Click(object sender, RoutedEventArgs e) { SwitchTec(true); }
        private void BtnTecOff_Click(object sender, RoutedEventArgs e) { SwitchTec(false); }

        private void BtnTempK_Click(object sender, RoutedEventArgs e)
        {
            double ck;
            double tk;
            tk = ParseD(TxtTempK.Text, 0.1);
            ck = (Hub.Proto.ConcK > 0) ? Hub.Proto.ConcK : 0.01;
            Hub.Proto.SetUnit(ck, tk);
            Tip("TempK=" + tk.ToString("G5", CultureInfo.InvariantCulture));
        }

        private void BtnKtyRead_Click(object sender, RoutedEventArgs e)
        {
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    TxtKtyR.Text = ReadReg(ModbusRegisterMap.KtyR25Addr, 0);
                    TxtKtyA.Text = ReadReg(ModbusRegisterMap.KtyAAddr, 1);
                    TxtKtyBh.Text = ReadReg(ModbusRegisterMap.KtyBhAddr, 1);
                    TxtKtyBl.Text = ReadReg(ModbusRegisterMap.KtyBlAddr, 0);
                    Tip("KTY 已读取");
                    break;
                default:
                    Tip("请先连接探头");
                    break;
            }
        }

        private void BtnKtyWrite_Click(object sender, RoutedEventArgs e)
        {
            Button b;
            string key;
            b = sender as Button;
            key = (b != null) ? (b.Tag as string) : "";
            WriteKty(key);
        }

        private void BtnMark_Click(object sender, RoutedEventArgs e)
        {
            double r;
            double t;
            switch (CurPair(out r, out t) ? 1 : 0)
            {
                case 1:
                    MarkR.Add(r);
                    MarkT.Add(t);
                    LblMark.Text = "记录点 " + MarkR.Count.ToString(CultureInfo.InvariantCulture)
                        + "  末点 R=" + r.ToString("F0", CultureInfo.InvariantCulture)
                        + "  T=" + t.ToString("0.00", CultureInfo.InvariantCulture);
                    Tec_Live();
                    break;
                default:
                    Tip("当前没有成对的 00D0 与 TEC 温度");
                    break;
            }
        }

        private void BtnClrMark_Click(object sender, RoutedEventArgs e)
        {
            MarkR.Clear();
            MarkT.Clear();
            LblMark.Text = "记录点 0";
            Tec_Live();
        }

        private void BtnFit_Click(object sender, RoutedEventArgs e)
        {
            double[] r;
            double[] t;
            int n;
            t_FitAns ans;
            n = TakeFit(out r, out t);
            ans = TempCorr.FitRt(r, t, n);
            switch (ans.Ok)
            {
                case 1:
                    FitA = ans.K1;
                    FitB = ans.K2;
                    FitC = ans.K3;
                    FitR25 = TempCorr.RtAtTemp(FitA, FitB, FitC, 25.0, MeanHint(r, n));
                    LblFit.Text = ans.Msg;
                    AppLog("TEC 拟合 " + ans.Msg);
                    Tec_Live();
                    break;
                default:
                    LblFit.Text = ans.Msg;
                    Tip(ans.Msg);
                    break;
            }
        }

        private void BtnFillR25_Click(object sender, RoutedEventArgs e)
        {
            int v;
            switch (double.IsNaN(FitR25) ? 1 : 0)
            {
                case 1:
                    Tip("请先拟合");
                    break;
                default:
                    v = (int)Math.Round(FitR25);
                    v = (v < 0) ? 0 : v;
                    v = (v > 65535) ? 65535 : v;
                    TxtKtyR.Text = v.ToString(CultureInfo.InvariantCulture);
                    Tip("已填建议 R25=" + TxtKtyR.Text + "（需点写入才下发探头）");
                    break;
            }
        }

        #endregion

        #region 内部

        private void ConnectTec()
        {
            string port;
            string probe;
            string reason;
            string err;
            int baud;
            port = (CmbPort.Text ?? "").Trim();
            probe = (ProbePort != null) ? (ProbePort() ?? "").Trim() : "";
            switch (string.IsNullOrEmpty(port) ? 1 : 0)
            {
                case 1:
                    Tip("请选择 TEC 串口");
                    return;
                default:
                    break;
            }
            switch (string.Equals(port, probe, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            {
                case 1:
                    Tip("TEC 串口不能与探头串口相同");
                    return;
                default:
                    break;
            }
            switch (Hub.Ports.TryAcquire(port, t_PortOwner.Tec, out reason) ? 1 : 0)
            {
                case 0:
                    Tip(reason);
                    return;
                default:
                    break;
            }
            baud = ParseI(CmbBaud.Text, 57600);
            switch (Hub.Tec.Connect(port, baud, out err) ? 1 : 0)
            {
                case 1:
                    HeldPort = port;
                    PaintConn(true);
                    BtnReadNow_Click(null, null);
                    AppLog("TEC 已连接 " + port);
                    break;
                default:
                    Hub.Ports.Release(port, t_PortOwner.Tec);
                    Tip("TEC 连接失败: " + err);
                    break;
            }
        }

        private void SwitchTec(bool on)
        {
            string err;
            switch (NeedTec(out err) && Hub.Tec.TrySwitch(on, out err) ? 1 : 0)
            {
                case 1:
                    Tip(on ? "TEC 已开" : "TEC 已关");
                    break;
                default:
                    Tip("开关失败: " + err);
                    break;
            }
        }

        private void PaintLive(t_MonitorBuf m)
        {
            switch ((m != null) && m.HasPendingPtc ? 1 : 0)
            {
                case 1:
                    TxtPtc.Text = ((ushort)m.PendingPtcRaw).ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch ((m != null) && !double.IsNaN(m.PendingTemp) ? 1 : 0)
            {
                case 1:
                    TxtProbeT.Text = m.PendingTemp.ToString("0.00", CultureInfo.InvariantCulture);
                    TxtProbeRaw.Text = m.PendingTempRaw.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch ((m != null) && m.HasPendingTec && !double.IsNaN(m.PendingTecTemp) ? 1 : 0)
            {
                case 1:
                    TxtAct.Text = m.PendingTecTemp.ToString("0.00", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
        }

        private void DrawChart(t_MonitorBuf m)
        {
            double[] xs;
            double[] ys;
            int n;
            switch (Live == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            n = CopyPair((m != null) ? m.PtcRaw : null, (m != null) ? m.TecTemp : null, out xs, out ys);
            switch (n >= 1 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("rt", "实时", xs, ys, n);
                    break;
                default:
                    Live.Ch_Show("rt", false);
                    break;
            }
            n = CopyList(MarkR, MarkT, out xs, out ys);
            switch (n >= 1 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("mark", "记录点", xs, ys, n);
                    break;
                default:
                    Live.Ch_Show("mark", false);
                    break;
            }
            n = FitLine(out xs, out ys);
            switch (n >= 2 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("fit", "二阶拟合", xs, ys, n);
                    break;
                default:
                    Live.Ch_Show("fit", false);
                    break;
            }
            Live.Ch_Refresh();
        }

        private int FitLine(out double[] xs, out double[] ys)
        {
            double r0;
            double r1;
            double step;
            int i;
            int n;
            const int pts = 41;
            xs = null;
            ys = null;
            n = 0;
            switch (double.IsNaN(FitA) || double.IsNaN(FitB) || double.IsNaN(FitC) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            r0 = 0;
            r1 = 1;
            switch (MarkR.Count >= 2 ? 1 : 0)
            {
                case 1:
                    r0 = MinOf(MarkR);
                    r1 = MaxOf(MarkR);
                    break;
                default:
                    break;
            }
            switch ((Hub.State.Monitor.PtcRaw != null) && (Hub.State.Monitor.PtcRaw.Count >= 2) ? 1 : 0)
            {
                case 1:
                    r0 = Math.Min(r0, MinOf(Hub.State.Monitor.PtcRaw));
                    r1 = Math.Max(r1, MaxOf(Hub.State.Monitor.PtcRaw));
                    break;
                default:
                    break;
            }
            switch (Math.Abs(r1 - r0) < 1e-9 ? 1 : 0)
            {
                case 1:
                    r1 = r0 + 1;
                    break;
                default:
                    break;
            }
            xs = new double[pts];
            ys = new double[pts];
            step = (r1 - r0) / (pts - 1);
            for (i = 0; i < pts; i++)
            {
                xs[i] = r0 + (step * i);
                ys[i] = TempCorr.RtPred(FitA, FitB, FitC, xs[i]);
            }
            n = pts;
            return n;
        }

        private int TakeFit(out double[] r, out double[] t)
        {
            int n;
            switch (MarkR.Count >= 4 ? 1 : 0)
            {
                case 1:
                    n = CopyList(MarkR, MarkT, out r, out t);
                    break;
                default:
                    n = CopyPair(Hub.State.Monitor.PtcRaw, Hub.State.Monitor.TecTemp, out r, out t);
                    break;
            }
            return n;
        }

        private static double MeanHint(double[] r, int n)
        {
            int i;
            int m;
            double s;
            s = 0;
            m = (r == null) ? 0 : n;
            m = ((r != null) && (m > r.Length)) ? r.Length : m;
            switch (m < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    for (i = 0; i < m; i++)
                    {
                        s += r[i];
                    }
                    return s / m;
            }
        }

        private bool CurPair(out double r, out double t)
        {
            t_MonitorBuf m;
            r = 0;
            t = 0;
            m = Hub.State.Monitor;
            switch ((m != null) && m.HasPendingPtc && m.HasPendingTec && !double.IsNaN(m.PendingTecTemp) ? 1 : 0)
            {
                case 1:
                    r = (ushort)m.PendingPtcRaw;
                    t = m.PendingTecTemp;
                    return true;
                default:
                    return false;
            }
        }

        private void WriteKty(string key)
        {
            ushort addr;
            ushort val;
            int kind;
            TextBox box;
            string name;
            box = null;
            name = "";
            addr = 0;
            kind = 0;
            switch (key ?? "")
            {
                case "ktyr":
                    addr = ModbusRegisterMap.KtyR25Addr;
                    box = TxtKtyR;
                    kind = 0;
                    name = "KTY R25";
                    break;
                case "ktya":
                    addr = ModbusRegisterMap.KtyAAddr;
                    box = TxtKtyA;
                    kind = 1;
                    name = "KTY α";
                    break;
                case "ktybh":
                    addr = ModbusRegisterMap.KtyBhAddr;
                    box = TxtKtyBh;
                    kind = 1;
                    name = "KTY βH";
                    break;
                case "ktybl":
                    addr = ModbusRegisterMap.KtyBlAddr;
                    box = TxtKtyBl;
                    kind = 0;
                    name = "KTY βL";
                    break;
                default:
                    Tip("未知参数");
                    return;
            }
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 0:
                    Tip("请先连接探头");
                    return;
                default:
                    break;
            }
            val = (kind == 1)
                ? (ushort)((short)ParseI(box.Text, 0))
                : (ushort)ParseI(box.Text, 0);
            try
            {
                Hub.Proto.WriteSingleRegister(addr, val);
                Tip("已写 " + name);
                AppLog("写 " + name + " = " + box.Text);
            }
            catch (Exception ex)
            {
                Tip("写失败: " + ex.Message);
            }
        }

        private string ReadReg(ushort addr, int kind)
        {
            int raw;
            ushort u;
            short n;
            string s;
            s = "失败";
            try
            {
                raw = Hub.Proto.ReadHoldingRegister(addr);
                u = (ushort)raw;
                n = (short)raw;
                s = (kind == 1) ? n.ToString(CultureInfo.InvariantCulture) : u.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                AppLog("读 0x" + addr.ToString("X4") + " " + ex.Message);
            }
            return s;
        }

        private void FillPorts()
        {
            string cur;
            string[] ports;
            cur = CmbPort.Text;
            ports = ModbusASCIIProtocol.GetAvailablePorts();
            CmbPort.ItemsSource = ports;
            switch (!string.IsNullOrEmpty(cur) ? 1 : 0)
            {
                case 1:
                    CmbPort.Text = cur;
                    break;
                default:
                    break;
            }
        }

        private void SelectBaud(string v)
        {
            switch (!string.IsNullOrEmpty(v) && (CmbBaud.Items != null) && CmbBaud.Items.Contains(v) ? 1 : 0)
            {
                case 1:
                    CmbBaud.SelectedItem = v;
                    break;
                default:
                    CmbBaud.SelectedItem = "57600";
                    break;
            }
        }

        private void PaintConn(bool on)
        {
            BtnConn.Content = on ? "断开 TEC" : "连接 TEC";
            LblConn.Text = on ? ("TEC 已连接 " + HeldPort) : "TEC 未连接";
            LblConn.Foreground = on
                ? (Brush)FindResource("Success")
                : (Brush)FindResource("Danger");
        }

        private bool NeedTec(out string err)
        {
            err = "请先连接 TEC";
            return Hub.Tec.IsConnected;
        }

        private void Tip(string msg)
        {
            LblTecMsg.Text = msg ?? "";
            switch (string.IsNullOrEmpty(msg) ? 1 : 0)
            {
                case 0:
                    AppLog(msg);
                    break;
                default:
                    break;
            }
        }

        private static int CopyPair(RingBuffer<double> a, RingBuffer<double> b, out double[] xs, out double[] ys)
        {
            int n;
            int i;
            n = 0;
            xs = null;
            ys = null;
            switch ((a != null) && (b != null) ? 1 : 0)
            {
                case 1:
                    n = Math.Min(a.Count, b.Count);
                    break;
                default:
                    break;
            }
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    xs = new double[n];
                    ys = new double[n];
                    for (i = 0; i < n; i++)
                    {
                        xs[i] = a[i];
                        ys[i] = b[i];
                    }
                    return n;
            }
        }

        private static int CopyList(List<double> a, List<double> b, out double[] xs, out double[] ys)
        {
            int n;
            int i;
            n = Math.Min(a.Count, b.Count);
            xs = null;
            ys = null;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    xs = new double[n];
                    ys = new double[n];
                    for (i = 0; i < n; i++)
                    {
                        xs[i] = a[i];
                        ys[i] = b[i];
                    }
                    return n;
            }
        }

        private static double MinOf(IList<double> xs)
        {
            int i;
            double v;
            v = xs[0];
            for (i = 1; i < xs.Count; i++)
            {
                v = (xs[i] < v) ? xs[i] : v;
            }
            return v;
        }

        private static double MaxOf(IList<double> xs)
        {
            int i;
            double v;
            v = xs[0];
            for (i = 1; i < xs.Count; i++)
            {
                v = (xs[i] > v) ? xs[i] : v;
            }
            return v;
        }

        private static double MinOf(RingBuffer<double> xs)
        {
            int i;
            double v;
            v = xs[0];
            for (i = 1; i < xs.Count; i++)
            {
                v = (xs[i] < v) ? xs[i] : v;
            }
            return v;
        }

        private static double MaxOf(RingBuffer<double> xs)
        {
            int i;
            double v;
            v = xs[0];
            for (i = 1; i < xs.Count; i++)
            {
                v = (xs[i] > v) ? xs[i] : v;
            }
            return v;
        }

        private static int ParseI(string s, int d)
        {
            int v;
            return int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : d;
        }

        private static double ParseD(string s, double d)
        {
            double v;
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : d;
        }

        #endregion
    }
}
