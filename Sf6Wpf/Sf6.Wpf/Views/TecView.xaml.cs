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
    /* 第二串口读业贤 TEC 实际温度，与探头 00D0 画 T–R 图并拟合。 */
    public partial class TecView : UserControl
    {
        #region 字段

        private readonly AppHub Hub;
        private readonly Func<string> ProbePort;
        private readonly Action<string> AppLog;
        private readonly List<double> MarkR = new List<double>();
        private readonly List<double> MarkT = new List<double>();
        private readonly Dictionary<int, t_RtBin> Bins = new Dictionary<int, t_RtBin>();
        private ChartLive Live;
        private string HeldPort = "";
        private double FitA = double.NaN;
        private double FitB = double.NaN;
        private double FitC = double.NaN;
        private double FitR25 = double.NaN;
        private int LastRtN;
        private int LastFitBins = -1;
        private double LastFitRmse = double.NaN;
        /* 自动拟合只跑一次，清空温段后才再允许。 */
        private int AutoFitDone;
        private bool Ready;

        private sealed class t_RtBin
        {
            public int N;
            public double SumR;
            public double SumT;

            public double R
            {
                get { return SumR / N; }
            }

            public double T
            {
                get { return SumT / N; }
            }
        }

        private const double BinW = 0.3;
        /* 升温扫过的温段样本少，达到此拍数才参与拟合（约十余秒量级，视监控间隔而定）。 */
        private const int BinNeed = 40;
        private const int ChartPts = ModbusRegisterMap.DefaultMaxPoints;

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
            FillTecFitHist();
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
            EnsureTecFitHist();
            /* TecFitHist 已在 Hub.Cfg，保存配置时一并写出。 */
        }

        public void Tec_Live()
        {
            t_MonitorBuf m;
            switch (Ready ? 1 : 0)
            {
                case 1:
                    m = Hub.State.Monitor;
                    PaintLive(m);
                    IngestRt(m);
                    TryAutoFit();
                    DrawChart(m);
                    PaintMarkLbl();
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

        public int Tec_PeekPtc(out string r25, out string alpha, out string bh, out string bl)
        {
            int ok;
            r25 = (TxtKtyR != null) ? (TxtKtyR.Text ?? "").Trim() : "";
            alpha = (TxtKtyA != null) ? (TxtKtyA.Text ?? "").Trim() : "";
            bh = (TxtKtyBh != null) ? (TxtKtyBh.Text ?? "").Trim() : "";
            bl = (TxtKtyBl != null) ? (TxtKtyBl.Text ?? "").Trim() : "";
            ok = ((r25.Length > 0) && (r25 != "—") && (alpha.Length > 0) && (alpha != "—")) ? 1 : 0;
            return ok;
        }

        public void Tec_SetPtc(string r25, string alpha, string bh, string bl)
        {
            switch (TxtKtyR != null ? 1 : 0)
            {
                case 1:
                    TxtKtyR.Text = r25 ?? "";
                    TxtKtyA.Text = alpha ?? "";
                    TxtKtyBh.Text = bh ?? "";
                    TxtKtyBl.Text = bl ?? "";
                    break;
                default:
                    break;
            }
        }

        public void Tec_ClrChart()
        {
            MarkR.Clear();
            MarkT.Clear();
            ClrBins();
            FitA = double.NaN;
            FitB = double.NaN;
            FitC = double.NaN;
            FitR25 = double.NaN;
            LastFitBins = -1;
            LastFitRmse = double.NaN;
            AutoFitDone = 0;
            switch (Live != null ? 1 : 0)
            {
                case 1:
                    Live.Ch_Reset();
                    Live.Ch_Xy("TEC温度 ℃", "PTC电阻");
                    break;
                default:
                    break;
            }
            LblFit.Text = "图已清空。";
            PaintMarkLbl();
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
                        Live.Ch_Cap(ChartPts);
                        Live.Ch_Xy("TEC温度 ℃", "PTC电阻");
                        Live.Ch_Skin("rt", 2, "#1976D2", 4);
                        Live.Ch_Skin("bin", 2, "#43A047", 10);
                        Live.Ch_Skin("mark", 2, "#E53935", 11);
                        Live.Ch_Skin("now", 2, "#FB8C00", 12);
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
                    TxtKtyBh.Text = ReadReg(ModbusRegisterMap.KtyBhAddr, 2);
                    TxtKtyBl.Text = ReadReg(ModbusRegisterMap.KtyBlAddr, 2);
                    Tip("PTC 参数已读取");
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
                    PaintMarkLbl();
                    TryAutoFit();
                    Tec_Live();
                    Tip("已标记 T=" + t.ToString("F2", CultureInfo.InvariantCulture)
                        + "℃  R=" + r.ToString("F1", CultureInfo.InvariantCulture)
                        + "（共 " + MarkR.Count.ToString(CultureInfo.InvariantCulture) + " 点）");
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
            PaintMarkLbl();
            Tec_Live();
        }

        private void BtnClrBin_Click(object sender, RoutedEventArgs e)
        {
            ClrBins();
            FitA = double.NaN;
            FitB = double.NaN;
            FitC = double.NaN;
            FitR25 = double.NaN;
            LastFitBins = -1;
            LastFitRmse = double.NaN;
            AutoFitDone = 0;
            LblFit.Text = "温段已清空，改目标温扫过去就会重新自动拟合。";
            PaintMarkLbl();
            Tec_Live();
        }

        private void BtnClrTrail_Click(object sender, RoutedEventArgs e)
        {
            lock (Hub.State.DataLock)
            {
                Hub.State.Monitor.ClrTecTrail();
            }
            LblFit.Text = "已清灰轨迹，达标温段与标记仍在。";
            Tec_Live();
        }

        private void ChkAuto_Changed(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    TryAutoFit();
                    DrawChart(Hub.State.Monitor);
                    break;
                default:
                    break;
            }
        }

        private void BtnFit_Click(object sender, RoutedEventArgs e)
        {
            double[] r;
            double[] t;
            double[] w;
            int n;
            string how;
            t_FitAns ans;
            n = TakeFit(out r, out t, out w, out how);
            switch (n < 4 ? 1 : 0)
            {
                case 1:
                    LblFit.Text = "需至少 4 个达标温段或 4 个标记点（升温扫过不算）。当前 "
                        + ReadyBinCount().ToString(CultureInfo.InvariantCulture) + " 达标 / "
                        + MarkR.Count.ToString(CultureInfo.InvariantCulture) + " 标记。";
                    Tip(LblFit.Text);
                    return;
                default:
                    break;
            }
            ans = TempCorr.FitRt(r, t, w, n);
            switch (ans.Ok)
            {
                case 1:
                    ApplyFit(ans, n, 0);
                    LblFit.Text = how + " " + LblFit.Text;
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
            FillPtcBoxes();
            switch (double.IsNaN(FitR25) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Tip("已填 R25/α/β高/β低（需点写入才下发探头）");
                    break;
            }
        }

        private void BtnKtyWriteAll_Click(object sender, RoutedEventArgs e)
        {
            WriteKty("ktyr");
            WriteKty("ktya");
            WriteKty("ktybh");
            WriteKty("ktybl");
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
            double[] w;
            int n;
            double nowR;
            double nowT;
            switch (Live == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            n = CopyPairTail((m != null) ? m.TecTemp : null, (m != null) ? m.PtcRaw : null, ChartPts, out xs, out ys);
            switch (n >= 1 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("rt", "采样", xs, ys, n);
                    break;
                default:
                    Live.Ch_Show("rt", false);
                    break;
            }
            n = CollectReady(out ys, out xs, out w);
            switch (n >= 1 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("bin", "达标温段", xs, ys, n);
                    break;
                default:
                    Live.Ch_Show("bin", false);
                    break;
            }
            switch (MarkR.Count >= 1 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("mark", "标记", MarkT.ToArray(), MarkR.ToArray(), MarkR.Count);
                    break;
                default:
                    Live.Ch_Show("mark", false);
                    break;
            }
            switch (CurPair(out nowR, out nowT) ? 1 : 0)
            {
                case 1:
                    xs = new[] { nowT };
                    ys = new[] { nowR };
                    Live.Ch_PutXy("now", "当前", xs, ys, 1);
                    break;
                default:
                    Live.Ch_Show("now", false);
                    break;
            }
            n = FitLine(out xs, out ys);
            switch (n >= 2 ? 1 : 0)
            {
                case 1:
                    Live.Ch_PutXy("fit", "PTC", xs, ys, n);
                    break;
                default:
                    Live.Ch_Show("fit", false);
                    break;
            }
            Live.Ch_Refresh();
            PaintChartLbl();
        }

        private void IngestRt(t_MonitorBuf m)
        {
            int n;
            int i;
            switch ((m == null) || (m.PtcRaw == null) || (m.TecTemp == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            n = Math.Min(m.PtcRaw.Count, m.TecTemp.Count);
            switch (n < LastRtN ? 1 : 0)
            {
                case 1:
                    LastRtN = 0;
                    break;
                default:
                    break;
            }
            for (i = LastRtN; i < n; i++)
            {
                AddBin(m.PtcRaw[i], m.TecTemp[i]);
            }
            LastRtN = n;
        }

        private void AddBin(double r, double t)
        {
            int k;
            t_RtBin b;
            switch (double.IsNaN(r) || double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            k = (int)Math.Round(t / BinW);
            switch (Bins.TryGetValue(k, out b) ? 1 : 0)
            {
                case 0:
                    b = new t_RtBin();
                    Bins[k] = b;
                    break;
                default:
                    break;
            }
            b.N++;
            b.SumR += r;
            b.SumT += t;
        }

        private void TryAutoFit()
        {
            double[] r;
            double[] t;
            double[] w;
            int n;
            string how;
            t_FitAns ans;
            switch ((ChkAutoFit != null) && (ChkAutoFit.IsChecked == true) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch (AutoFitDone)
            {
                case 1:
                    return;
                default:
                    break;
            }
            n = TakeFit(out r, out t, out w, out how);
            switch ((n < 4) || (SpanOf(t, n) <= 1.0) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            ans = TempCorr.FitRt(r, t, w, n);
            switch (ans.Ok)
            {
                case 1:
                    ApplyFit(ans, n, 1);
                    LblFit.Text = how + " " + LblFit.Text;
                    break;
                default:
                    break;
            }
        }

        private void ApplyFit(t_FitAns ans, int n, int auto)
        {
            FitA = ans.K1;
            FitB = ans.K2;
            FitC = ans.K3;
            FitR25 = ans.K1;
            LastFitBins = n;
            LastFitRmse = ans.Rmse;
            AutoFitDone = 1;
            LblFit.Text = ((auto == 1) ? "自动(仅一次) " : "") + ans.Msg
                + "\n再扫温度不会自动重拟合，点「清空拟合」后才再自动。";
            FillPtcBoxes();
            PushTecFitHist((auto == 1) ? "自动拟合" : "立即拟合");
            switch (auto)
            {
                case 1:
                    AppLog("PTC 自动拟合一次 " + ans.Msg);
                    break;
                default:
                    AppLog("PTC 拟合 " + ans.Msg);
                    break;
            }
        }

        private void BtnTecFitHistSave_Click(object sender, RoutedEventArgs e)
        {
            switch (double.IsNaN(FitR25) || double.IsNaN(FitB) || double.IsNaN(FitC) ? 1 : 0)
            {
                case 1:
                    Tip("请先拟合再保存");
                    break;
                default:
                    PushTecFitHist("手动保存");
                    LblFit.Text = (((Hub.Cfg.TecFitHist != null) && (Hub.Cfg.TecFitHist.Count > 0))
                        ? ("已保存 " + Hub.Cfg.TecFitHist[0].Line()) : "已保存");
                    break;
            }
        }

        private void BtnTecFitHistLoad_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_TecFitSnap s;
            it = CmbTecFitHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_TecFitSnap) : null;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在 TEC 拟合历史里选一项");
                    break;
                default:
                    ApplyTecFitSnap(s);
                    break;
            }
        }

        private void BtnTecFitHistDel_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_TecFitSnap s;
            int i;
            it = CmbTecFitHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_TecFitSnap) : null;
            EnsureTecFitHist();
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在 TEC 拟合历史里选一项");
                    break;
                default:
                    i = Hub.Cfg.TecFitHist.IndexOf(s);
                    switch (i < 0 ? 1 : 0)
                    {
                        case 1:
                            Tip("该项已不在历史中");
                            break;
                        default:
                            Hub.Cfg.TecFitHist.RemoveAt(i);
                            FillTecFitHist();
                            LblFit.Text = "已删除历史项";
                            AppLog("已删除 TEC 拟合历史 " + s.Line());
                            break;
                    }
                    break;
            }
        }

        private void EnsureTecFitHist()
        {
            switch ((Hub == null) || (Hub.Cfg == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (Hub.Cfg.TecFitHist == null ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.TecFitHist = new List<t_TecFitSnap>();
                    break;
                default:
                    break;
            }
        }

        private t_TecFitSnap TakeTecFitSnap(string why)
        {
            t_TecFitSnap s;
            double[] r;
            double[] t;
            int n;
            int i;
            double tMin;
            double tMax;
            s = new t_TecFitSnap();
            s.At = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            s.Why = why ?? "";
            s.R25 = FitR25;
            s.Alpha = FitB;
            s.Beta = FitC;
            s.Rmse = LastFitRmse;
            s.N = LastFitBins;
            n = CollectReady(out r, out t);
            tMin = 0.0;
            tMax = 0.0;
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    tMin = t[0];
                    tMax = t[0];
                    for (i = 1; i < n; i++)
                    {
                        tMin = (t[i] < tMin) ? t[i] : tMin;
                        tMax = (t[i] > tMax) ? t[i] : tMax;
                    }
                    s.N = (s.N > 0) ? s.N : n;
                    break;
                default:
                    break;
            }
            s.TMin = tMin;
            s.TMax = tMax;
            return s;
        }

        private static int SameTecFitSnap(t_TecFitSnap a, t_TecFitSnap b)
        {
            int ok;
            ok = 0;
            switch (((a == null) || (b == null)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ok = ((Math.Abs(a.R25 - b.R25) < 1.0e-6)
                        && (Math.Abs(a.Alpha - b.Alpha) < 1.0e-12)
                        && (Math.Abs(a.Beta - b.Beta) < 1.0e-12)
                        && (a.N == b.N)) ? 1 : 0;
                    break;
            }
            return ok;
        }

        private void PushTecFitHist(string why)
        {
            t_TecFitSnap s;
            switch (double.IsNaN(FitR25) || double.IsNaN(FitB) || double.IsNaN(FitC) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            EnsureTecFitHist();
            s = TakeTecFitSnap(why);
            switch ((Hub.Cfg.TecFitHist.Count > 0) && (SameTecFitSnap(Hub.Cfg.TecFitHist[0], s) == 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Hub.Cfg.TecFitHist.Insert(0, s);
                    switch (Hub.Cfg.TecFitHist.Count > 20 ? 1 : 0)
                    {
                        case 1:
                            Hub.Cfg.TecFitHist.RemoveAt(Hub.Cfg.TecFitHist.Count - 1);
                            break;
                        default:
                            break;
                    }
                    FillTecFitHist();
                    break;
            }
        }

        private void FillTecFitHist()
        {
            int i;
            ComboBoxItem it;
            EnsureTecFitHist();
            switch (CmbTecFitHist == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            CmbTecFitHist.Items.Clear();
            for (i = 0; i < Hub.Cfg.TecFitHist.Count; i++)
            {
                it = new ComboBoxItem();
                it.Content = Hub.Cfg.TecFitHist[i].Line();
                it.Tag = Hub.Cfg.TecFitHist[i];
                CmbTecFitHist.Items.Add(it);
            }
            switch (CmbTecFitHist.Items.Count > 0 ? 1 : 0)
            {
                case 1:
                    CmbTecFitHist.SelectedIndex = 0;
                    break;
                default:
                    break;
            }
        }

        private void ApplyTecFitSnap(t_TecFitSnap s)
        {
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            FitA = s.R25;
            FitB = s.Alpha;
            FitC = s.Beta;
            FitR25 = s.R25;
            LastFitBins = s.N;
            LastFitRmse = s.Rmse;
            FillPtcBoxes();
            LblFit.Text = "已填入 " + s.Line();
            AppLog("已填入 TEC 拟合历史 " + s.Line());
            DrawChart(Hub.State.Monitor);
        }

        public void Tec_ApplyPtcFit(double r25, double alpha, double beta)
        {
            FitA = r25;
            FitB = alpha;
            FitC = beta;
            FitR25 = r25;
            FillPtcBoxes();
            LblFit.Text = "向导填入 R25=" + r25.ToString("F1", CultureInfo.InvariantCulture)
                + " α=" + alpha.ToString("G5", CultureInfo.InvariantCulture)
                + " β=" + beta.ToString("G5", CultureInfo.InvariantCulture);
            DrawChart(Hub.State.Monitor);
        }

        public string Tec_Snap()
        {
            string t;
            string r;
            t = "?";
            r = "?";
            switch ((Hub.State.Monitor.HasPendingTec && !double.IsNaN(Hub.State.Monitor.PendingTecTemp)) ? 1 : 0)
            {
                case 1:
                    t = Hub.State.Monitor.PendingTecTemp.ToString("0.00", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch ((Hub.State.Monitor.HasPendingPtc) ? 1 : 0)
            {
                case 1:
                    r = ((ushort)Hub.State.Monitor.PendingPtcRaw).ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return "TEC连接=" + (Hub.Tec.IsConnected ? "是" : "否")
                + " 实际T=" + t + "℃ PTC=" + r
                + " R25=" + (double.IsNaN(FitR25) ? "无" : FitR25.ToString("F1", CultureInfo.InvariantCulture))
                + " α=" + (double.IsNaN(FitB) ? "无" : FitB.ToString("G5", CultureInfo.InvariantCulture))
                + " β=" + (double.IsNaN(FitC) ? "无" : FitC.ToString("G5", CultureInfo.InvariantCulture))
                + " 温段=" + Bins.Count.ToString(CultureInfo.InvariantCulture)
                + " 标记=" + MarkR.Count.ToString(CultureInfo.InvariantCulture);
        }

        private void FillPtcBoxes()
        {
            int r25;
            int a;
            short hi;
            ushort lo;
            switch (double.IsNaN(FitR25) || double.IsNaN(FitB) || double.IsNaN(FitC) ? 1 : 0)
            {
                case 1:
                    Tip("请先拟合");
                    return;
                default:
                    break;
            }
            r25 = (int)Math.Round(FitR25);
            r25 = (r25 < 0) ? 0 : r25;
            r25 = (r25 > 65535) ? 65535 : r25;
            a = TempCorr.PtcPackAlpha(FitB);
            TempCorr.PtcPackBeta(FitC, out hi, out lo);
            TxtKtyR.Text = r25.ToString(CultureInfo.InvariantCulture);
            TxtKtyA.Text = a.ToString(CultureInfo.InvariantCulture);
            TxtKtyBh.Text = TempCorr.PtcFmtHex16(hi);
            TxtKtyBl.Text = TempCorr.PtcFmtHex16(lo);
        }

        private int CollectReady(out double[] r, out double[] t)
        {
            double[] w;
            return CollectReady(out r, out t, out w);
        }

        private int CollectReady(out double[] r, out double[] t, out double[] w)
        {
            List<double> rs;
            List<double> ts;
            List<double> ws;
            int n;
            r = null;
            t = null;
            w = null;
            rs = new List<double>();
            ts = new List<double>();
            ws = new List<double>();
            foreach (t_RtBin b in Bins.Values)
            {
                switch ((b != null) && (b.N >= BinNeed) ? 1 : 0)
                {
                    case 1:
                        rs.Add(b.R);
                        ts.Add(b.T);
                        ws.Add((double)b.N);
                        break;
                    default:
                        break;
                }
            }
            n = rs.Count;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    SortByRW(rs, ts, ws);
                    r = rs.ToArray();
                    t = ts.ToArray();
                    w = ws.ToArray();
                    return n;
            }
        }

        private int ReadyBinCount()
        {
            int n;
            n = 0;
            foreach (t_RtBin b in Bins.Values)
            {
                n += ((b != null) && (b.N >= BinNeed)) ? 1 : 0;
            }
            return n;
        }

        private int TotalBinCount()
        {
            int n;
            n = 0;
            foreach (t_RtBin b in Bins.Values)
            {
                n += ((b != null) && (b.N > 0)) ? 1 : 0;
            }
            return n;
        }

        private void ClrBins()
        {
            Bins.Clear();
            LastRtN = 0;
            LastFitBins = -1;
            LastFitRmse = double.NaN;
            AutoFitDone = 0;
            PaintMarkLbl();
        }

        private void PaintMarkLbl()
        {
            int ready;
            int total;
            ready = ReadyBinCount();
            total = TotalBinCount();
            LblMark.Text = "达标温段 " + ready.ToString(CultureInfo.InvariantCulture)
                + " / 总段 " + total.ToString(CultureInfo.InvariantCulture)
                + "（≥" + BinNeed.ToString(CultureInfo.InvariantCulture) + " 拍才参与，按拍数加权）"
                + "　　标记 " + MarkR.Count.ToString(CultureInfo.InvariantCulture)
                + "（≥4 则只拟合标记）";
        }

        private void PaintChartLbl()
        {
            int ready;
            string s;
            ready = ReadyBinCount();
            s = "TEC温度℃ → PTC电阻　　达标温段 " + ready.ToString(CultureInfo.InvariantCulture)
                + "/" + TotalBinCount().ToString(CultureInfo.InvariantCulture);
            switch (double.IsNaN(FitR25) ? 1 : 0)
            {
                case 0:
                    s += "　　R25≈" + FitR25.ToString("F1", CultureInfo.InvariantCulture);
                    s += (double.IsNaN(LastFitRmse) ? "" : ("　　RMSE " + LastFitRmse.ToString("F1", CultureInfo.InvariantCulture)));
                    break;
                default:
                    s += (ready < 4) ? "　　稳定停留达标后才会自动拟合" : "　　温度跨度需大于 1℃";
                    break;
            }
            LblChart.Text = s;
        }

        private int FitLine(out double[] xs, out double[] ys)
        {
            double t0;
            double t1;
            double t;
            double step;
            int i;
            int n;
            const int pts = 81;
            double[] br;
            double[] bt;
            int has;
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
            t0 = 0;
            t1 = 1;
            has = 0;
            switch (MarkT.Count >= 2 ? 1 : 0)
            {
                case 1:
                    t0 = MinOf(MarkT);
                    t1 = MaxOf(MarkT);
                    has = 1;
                    break;
                default:
                    break;
            }
            n = CollectReady(out br, out bt);
            switch (n >= 2 ? 1 : 0)
            {
                case 1:
                    t0 = (has == 1) ? Math.Min(t0, MinOf(bt)) : MinOf(bt);
                    t1 = (has == 1) ? Math.Max(t1, MaxOf(bt)) : MaxOf(bt);
                    has = 1;
                    break;
                default:
                    break;
            }
            switch ((Hub.State.Monitor.TecTemp != null) && (Hub.State.Monitor.TecTemp.Count >= 2) ? 1 : 0)
            {
                case 1:
                    t0 = (has == 1) ? Math.Min(t0, MinOf(Hub.State.Monitor.TecTemp)) : MinOf(Hub.State.Monitor.TecTemp);
                    t1 = (has == 1) ? Math.Max(t1, MaxOf(Hub.State.Monitor.TecTemp)) : MaxOf(Hub.State.Monitor.TecTemp);
                    has = 1;
                    break;
                default:
                    break;
            }
            switch (Math.Abs(t1 - t0) < 1e-9 ? 1 : 0)
            {
                case 1:
                    t1 = t0 + 1;
                    break;
                default:
                    break;
            }
            xs = new double[pts];
            ys = new double[pts];
            step = (t1 - t0) / (pts - 1);
            for (i = 0; i < pts; i++)
            {
                t = t0 + (step * i);
                xs[i] = t;
                ys[i] = TempCorr.PtcR(FitA, FitB, FitC, t);
            }
            n = pts;
            return n;
        }

        private int TakeFit(out double[] r, out double[] t, out double[] w, out string how)
        {
            int n;
            int i;
            r = null;
            t = null;
            w = null;
            how = "";
            switch (MarkR.Count >= 4 ? 1 : 0)
            {
                case 1:
                    n = CopyList(MarkR, MarkT, out r, out t);
                    w = new double[n];
                    for (i = 0; i < n; i++)
                    {
                        w[i] = 1.0;
                    }
                    how = "标记点";
                    break;
                default:
                    n = CollectReady(out r, out t, out w);
                    how = "稳定温段(加权)";
                    break;
            }
            return n;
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
                    name = "PTC R25";
                    break;
                case "ktya":
                    addr = ModbusRegisterMap.KtyAAddr;
                    box = TxtKtyA;
                    kind = 1;
                    name = "PTC α";
                    break;
                case "ktybh":
                    addr = ModbusRegisterMap.KtyBhAddr;
                    box = TxtKtyBh;
                    kind = 2;
                    name = "PTC β高";
                    break;
                case "ktybl":
                    addr = ModbusRegisterMap.KtyBlAddr;
                    box = TxtKtyBl;
                    kind = 2;
                    name = "PTC β低";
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
            val = 0;
            switch (kind)
            {
                case 1:
                    val = (ushort)((short)ParseI(box.Text, 0));
                    break;
                case 2:
                    val = (ushort)(ParseWord(box.Text) & 0xFFFF);
                    break;
                default:
                    val = (ushort)ParseI(box.Text, 0);
                    break;
            }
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
                switch (kind)
                {
                    case 1:
                        s = n.ToString(CultureInfo.InvariantCulture);
                        break;
                    case 2:
                        s = TempCorr.PtcFmtHex16(u);
                        break;
                    default:
                        s = u.ToString(CultureInfo.InvariantCulture);
                        break;
                }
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

        private static int CopyPairTail(RingBuffer<double> a, RingBuffer<double> b, int max, out double[] xs, out double[] ys)
        {
            int n;
            int i;
            int start;
            n = CopyPair(a, b, out xs, out ys);
            switch ((n <= max) || (max < 1) ? 1 : 0)
            {
                case 1:
                    return n;
                default:
                    start = n - max;
                    {
                        double[] x2 = new double[max];
                        double[] y2 = new double[max];
                        for (i = 0; i < max; i++)
                        {
                            x2[i] = xs[start + i];
                            y2[i] = ys[start + i];
                        }
                        xs = x2;
                        ys = y2;
                    }
                    return max;
            }
        }

        private static void SortByR(List<double> r, List<double> t)
        {
            List<double> w;
            w = null;
            SortByRW(r, t, w);
        }

        private static void SortByRW(List<double> r, List<double> t, List<double> w)
        {
            int i;
            int j;
            double x;
            double y;
            double z;
            int hasW;
            hasW = ((w != null) && (w.Count == r.Count)) ? 1 : 0;
            for (i = 1; i < r.Count; i++)
            {
                x = r[i];
                y = t[i];
                z = (hasW == 1) ? w[i] : 0.0;
                j = i;
                while ((j > 0) && (r[j - 1] > x))
                {
                    r[j] = r[j - 1];
                    t[j] = t[j - 1];
                    switch (hasW)
                    {
                        case 1:
                            w[j] = w[j - 1];
                            break;
                        default:
                            break;
                    }
                    j--;
                }
                r[j] = x;
                t[j] = y;
                switch (hasW)
                {
                    case 1:
                        w[j] = z;
                        break;
                    default:
                        break;
                }
            }
        }

        private static double SpanOf(double[] v, int n)
        {
            int i;
            double lo;
            double hi;
            switch ((v == null) || (n < 1) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    lo = v[0];
                    hi = v[0];
                    for (i = 1; i < n; i++)
                    {
                        lo = (v[i] < lo) ? v[i] : lo;
                        hi = (v[i] > hi) ? v[i] : hi;
                    }
                    return hi - lo;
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

        private static int ParseWord(string s)
        {
            int n;
            n = 0;
            switch (TempCorr.PtcParseHex16(s, out n))
            {
                case 1:
                    return n;
                default:
                    return 0;
            }
        }

        private static double ParseD(string s, double d)
        {
            double v;
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : d;
        }

        #endregion
    }
}
