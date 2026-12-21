using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using ModbusASCIIClient;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;
using Sf6.Wpf;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：718 设备通信页 ====================
    /* 单 Dispatcher 循环调度上报/轮询/链路P，避免多 Timer 并发占口。 */
    public partial class Host718View : UserControl
    {
        #region 字段

        private readonly DeviceHostClient Client = new DeviceHostClient();
        private readonly List<t_HostChannel> Channels = DeviceHostRegMap.BuildChannels();
        private readonly Dictionary<string, TextBlock> ValLabels = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, CheckBox> ChkChart = new Dictionary<string, CheckBox>();
        private readonly Dictionary<string, RingBuffer<double>> SeriesY = new Dictionary<string, RingBuffer<double>>();
        private readonly Dictionary<string, Button> ColBtn = new Dictionary<string, Button>();
        private readonly Dictionary<string, string> LineHex = new Dictionary<string, string>();
        private RingBuffer<DateTime> SeriesT = new RingBuffer<DateTime>(800);
        private readonly List<string> CsvRows = new List<string>();
        private readonly t_LinkWatch HostWatch = new t_LinkWatch();
        private readonly DispatcherTimer LoopTimer = new DispatcherTimer();
        private readonly PortGuard Ports;
        private readonly ConfigStore Store;
        private readonly AlarmLog Alarms;
        private readonly SessionLog Sess;
        private readonly Action<string> AppLog;
        private Dictionary<string, double> LastMap = new Dictionary<string, double>();
        /* 上一有效原始浓度：抑制偶发 raw=0 造成的温补尖刺 */
        private double LastGoodRaw = double.NaN;
        private DateTime LastSampleT = DateTime.MinValue;
        private string HeldPort = "";
        private string HostPort = "";
        private int HostBaud = 115200;
        private bool WantLink;
        private int AirGrpNow;
        private int AirReady;
        private bool HostRetrying;
        private bool PipeOn;
        private int PipeMiss;
        private DateTime LastPipe = DateTime.MinValue;
        private DateTime PipeNext = DateTime.MinValue;
        private bool MeasOn = true;
        private bool Range1000;
        private int UiScr = 2;
        private bool Locked;
        private bool PeakEn = true;
        private int Bright = 100;
        private int Mode;
        private int StApply;
        private int Busy;
        private int CapPts = 800;
        private int CapLock;
        private ChartLive Live;
        private Host718ChartView Chart;
        public Func<int> SensorAdr;
        private readonly object LogGate = new object();
        private readonly StringBuilder LogPend = new StringBuilder();
        private readonly StringBuilder RawPend = new StringBuilder();
        private int LogPendOn;
        private int RawPendOn;
        private DateTime NextPoll = DateTime.MinValue;
        private DateTime NextHealth = DateTime.MinValue;
        private DateTime NextChart = DateTime.MinValue;
        private DateTime NextSt = DateTime.MinValue;
        private int PollMs = 1000;
        private bool LoopBusy;
        private TextBox[] BoxS;
        private TextBox[] BoxR;
        private bool TecEn;
        /* false=停用上位机 TEC/红外温补与 τ 延时（设备已内温补）；改 true 可恢复旧面板逻辑 */
        private const bool LegacyHostTempCorrEn = false;

        private double TecK = -0.3;
        private double TecT0 = 25.0;
        private bool TecCaught;
        private bool IrEn;
        private double IrK = -0.3;
        private double IrT0 = 25.0;
        private bool IrCaught;
        private const string IdCorrTec = "corr_tec";
        private const string IdCorrIr = "corr_ir";
        private const string IdIrLl = "ir1t_ll";
        private const string IdCorrIrLl = "corr_ir_ll";
        private readonly LeadLagFilter IrLl = new LeadLagFilter();
        private double IrLlTauZ = 5.0;
        private double IrLlTauP = 2.0;
        private bool IrLlCorrEn = true;
        private DateTime IrLlLastT = DateTime.MinValue;
        private double LastSett = 40.0;
        private int DbgSett;

        public void Host_BindChart(Host718ChartView chart)
        {
            Chart = chart;
            switch (chart == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Live = new ChartLive(chart.Plot);
                    Live.Ch_AxisName("ppm", "℃");
                    Live.Ch_Cap(CapPts);
                    chart.Hc_Hook(this);
                    PutToggles();
                    LoadTecUi();
                    FillCapUi();
                    break;
            }
        }

        public void Host_SaveChart()
        {
            DateTime[] ts;
            double[] conc;
            double[] temp;
            string cname;
            string tname;
            string dir;
            string stem;
            string png;
            string txt;
            StringBuilder sb;
            int n;
            int adr;
            if ((Chart == null) || (Chart.Plot == null))
            {
                OnLog("没有无线图表");
                return;
            }
            n = CopyHostWin(out ts, out conc, out temp, out cname, out tname);
            adr = (SensorAdr != null) ? SensorAdr() : 248;
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", adr.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            stem = adr.ToString(CultureInfo.InvariantCulture) + "-图表-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            png = Path.Combine(dir, stem + ".png");
            txt = Path.Combine(dir, stem + ".txt");
            try
            {
                Chart.Plot.Plot.SavePng(png, 1400, 800);
                sb = new StringBuilder();
                sb.Append("来源 无线  地址 ").Append(adr.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append("浓度 ").Append(cname).Append("  温度 ").Append(tname).Append("\r\n");
                sb.Append("噪声只统计温度走平的时段。温度变化单独记滞后，速度 = 幅度 / 用时。\r\n");
                MainWindow.WriteRuns(sb, 90, ts, conc, temp, null, null, null, null);
                sb.Append("图 ").Append(png).Append("\r\n");
                File.WriteAllText(txt, sb.ToString(), Encoding.UTF8);
                OnLog("已保存图表 " + png);
            }
            catch (Exception ex)
            {
                OnLog("保存图表失败: " + ex.Message);
            }
        }

        private int CopyHostWin(out DateTime[] ts, out double[] conc, out double[] temp, out string cname, out string tname)
        {
            string cid;
            string tid;
            int n;
            int cap;
            int i;
            int at;
            int ac;
            int ah;
            ts = null;
            conc = null;
            temp = null;
            cid = PickSeries(new string[] { "raw", "conc", "ir1c" });
            tid = PickSeries(new string[] { "ir1t", "temp", "ir2t" });
            cname = SeriesName(cid);
            tname = SeriesName(tid);
            n = (SeriesT == null) ? 0 : SeriesT.Count;
            if ((cid != null) && (SeriesY[cid].Count < n))
            {
                n = SeriesY[cid].Count;
            }
            if ((tid != null) && (SeriesY[tid].Count < n))
            {
                n = SeriesY[tid].Count;
            }
            cap = (Live != null) ? Live.Cap : CapPts;
            if (n > cap)
            {
                n = cap;
            }
            if ((n < 2) || (cid == null) || (tid == null))
            {
                return 0;
            }
            ts = new DateTime[n];
            conc = new double[n];
            temp = new double[n];
            at = SeriesT.Count - n;
            ac = SeriesY[cid].Count - n;
            ah = SeriesY[tid].Count - n;
            for (i = 0; i < n; i++)
            {
                ts[i] = SeriesT[at + i];
                conc[i] = SeriesY[cid][ac + i];
                temp[i] = SeriesY[tid][ah + i];
            }
            return n;
        }

        private string PickSeries(string[] ids)
        {
            string any;
            int i;
            any = null;
            for (i = 0; i < ids.Length; i++)
            {
                if (!SeriesY.ContainsKey(ids[i]) || (SeriesY[ids[i]].Count < 2))
                {
                    continue;
                }
                if (any == null)
                {
                    any = ids[i];
                }
                if (ChartChecked(ids[i]) == 1)
                {
                    return ids[i];
                }
            }
            return any;
        }

        private int ChartChecked(string id)
        {
            CheckBox c;
            if (ChkChart.TryGetValue(id, out c) && (c.IsChecked == true))
            {
                return 1;
            }
            return 0;
        }

        private string SeriesName(string id)
        {
            int i;
            if (string.IsNullOrEmpty(id))
            {
                return "—";
            }
            for (i = 0; i < Channels.Count; i++)
            {
                if (Channels[i].Id == id)
                {
                    return Channels[i].Name;
                }
            }
            return id;
        }

        public void Host_ClrChart()
        {
            ClrChart();
        }

        public void Host_TecChg()
        {
            /* 仅同步开关/参数并刷新显隐；整段重算由抓T0/拟合/应用τ触发 */
            TecSync();
            PaintLive();
            RefreshChart(1);
        }

        public void Host_CatchT0()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 TEC/红外温补已停用"); return; }
            CatchTecT0(1);
            RebuildCorr();
            PaintLive();
            RefreshChart(1);
        }

        public void Host_FitTec()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 TEC/红外温补已停用"); return; }
            FitTec();
        }

        public void Host_CatchIr()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 TEC/红外温补已停用"); return; }
            CatchIrT0(1);
            RebuildCorr();
            PaintLive();
            RefreshChart(1);
        }

        public void Host_FitIr()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 TEC/红外温补已停用"); return; }
            FitIr();
        }

        public void Host_IrLlApply()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 τ 延时补偿已停用"); return; }
            TecSync();
            RebuildIrLl();
            PaintLive();
            RefreshChart(1);
            OnLog("红外温度补偿 τz=" + IrLlTauZ.ToString("0.###") + "s τp=" + IrLlTauP.ToString("0.###") + "s");
        }

        public void Host_IrLlAuto()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 τ 延时补偿已停用"); return; }
            AutoIrLlTau();
        }

        public void Host_IrLlReset()
        {
            if (!LegacyHostTempCorrEn) { OnLog("上位机 τ 延时补偿已停用"); return; }
            IrLl.Reset();
            IrLlLastT = DateTime.MinValue;
            OnLog("红外温度补偿滤波器已复位");
        }

        public void Host_Paint()
        {
            PaintLive();
            RefreshChart(1);
        }

        public void Host_Cap()
        {
            int n;
            switch (CapLock)
            {
                case 1:
                    break;
                default:
                    n = ReadCap();
                    ApplyCap(n);
                    SaveSettings();
                    break;
            }
        }

        public event Action<t_PipeSnap> PipeReady;
        public event Action<string> PipeHint;
        public event Action<t_CalUc> CalLive;
        public static Host718View Active { get; private set; }
        public DeviceHostClient Link { get { return Client; } }

        #endregion

        public Host718View(Action<string> appLog, PortGuard ports, ConfigStore store, AlarmLog alarms, SessionLog sess)
        {
            InitializeComponent();
            Active = this;
            AppLog = appLog;
            Ports = ports;
            Store = store;
            Alarms = alarms ?? new AlarmLog();
            Sess = sess;
            FillCombos();
            BuildDash();
            if (LegacyHostTempCorrEn)
            {
                AddCorrChan();
                AddIrLlChan();
            }
            Client.LogMessage += OnLog;
            Client.RawFrame += OnRaw;
            Client.UplinkSample += map => Dispatcher.BeginInvoke(new Action(() => ApplySamples(map, true)));
            Client.CalSample += OnCalSample;
            /* 单循环：上报/轮询/健康检查共用，避免三 Timer 抢串口。 */
            LoopTimer.Interval = TimeSpan.FromMilliseconds(200);
            LoopTimer.Tick += async (s, e) =>
            {
                switch (LoopBusy ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        LoopBusy = true;
                        try { await LoopAsync(); }
                        catch (Exception ex) { OnLog("调度异常: " + ex.Message); }
                        finally { LoopBusy = false; }
                        break;
                }
            };
            LoadPorts();
            FillMatchDevice();
            LoadSettings();
            UpdateLinkUi(false);
            Alarms.Raised += OnAlarmRaised;
            ChkAuto.Checked += (s, e) => SyncTimers();
            ChkAuto.Unchecked += (s, e) => SyncTimers();
            ChkUp.Checked += (s, e) => SyncTimers();
            ChkUp.Unchecked += (s, e) => SyncTimers();
        }

        #region 对外 Host_

        public bool Host_IsConnected
        {
            get { return Client.IsConnected; }
        }

        public bool Host_IsWantLink
        {
            get { return WantLink; }
        }

        public string Host_LinkText
        {
            get { return LinkWatch.Lw_Text(HostWatch); }
        }

        public string Host_PortName
        {
            get { return HeldPort; }
        }

        public void Host_Stop()
        {
            Host_StopCore();
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    Client.Disconnect();
                    break;
                default:
                    break;
            }
            Host_FinishStop();
        }

        public async Task Host_StopAsync()
        {
            Host_StopCore();
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    await Task.Run(() => Client.Disconnect());
                    break;
                default:
                    break;
            }
            Host_FinishStop();
        }

        private void Host_StopCore()
        {
            WantLink = false;
            LoopTimer.Stop();
            LoopBusy = false;
            LinkWatch.Lw_Reset(HostWatch);
            Locked = false;
        }

        private void Host_FinishStop()
        {
            ReleaseHeldPort();
            UpdateLinkUi(false);
            RefreshVirt();
        }

        public string Host_Ctx()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("718设备通信：");
            sb.AppendLine("连接=" + (Client.IsConnected ? "是" : "否")
                + " 口=" + HostPort + " 波特=" + HostBaud
                + " 屏=" + UiScr + " " + ScrName(UiScr)
                + " 告警阈=" + TxtAlarm.Text
                + " 设备阈=" + TxtDevWarn.Text
                + " 亮度=" + Bright + " 模式=" + Mode);
            switch (LastMap.Count > 0 ? 1 : 0)
            {
                case 1:
                    foreach (KeyValuePair<string, double> kv in LastMap)
                    {
                        sb.AppendLine(kv.Key + "=" + kv.Value.ToString("0.00", CultureInfo.InvariantCulture));
                    }
                    break;
                default:
                    sb.AppendLine("尚无采样。");
                    break;
            }
            return sb.ToString();
        }

        public string Host_Act(t_AiAct a)
        {
            string msg = "718不支持该动作";
            int kind = HostActKind((a != null) ? a.Op : "");
            switch (kind)
            {
                case 1:
                    msg = HostActLocal(a);
                    break;
                case 2:
                    msg = HostActCmd(a);
                    break;
                default:
                    break;
            }
            return msg;
        }

        public void Host_PipeAn(bool on)
        {
            PipeOn = on;
            PipeMiss = 0;
            PipeNext = DateTime.MinValue;
            switch (on ? 1 : 0)
            {
                case 1:
                    OnLog("开始分析数据链路（H1|RD|P 完整数组）");
                    Sess?.Log_Op("链路", "开始分析 H1|RD|P", "718设备通信");
                    _ = RefreshPipeAsync();
                    break;
                default:
                    OnLog("停止分析数据链路，恢复快读/上报小包");
                    Sess?.Log_Op("链路", "停止分析", "718设备通信");
                    break;
            }
        }

        #endregion

        #region 调度

        private async Task LoopAsync()
        {
            DateTime now;
            int phase;

            now = DateTime.Now;
            switch (now >= NextHealth ? 1 : 0)
            {
                case 1:
                    RefreshHealth();
                    NextHealth = now.AddMilliseconds(800);
                    break;
                default:
                    break;
            }
            phase = Client.IsConnected ? 1 : 0;
            switch (phase)
            {
                case 0:
                    switch (WantLink ? 1 : 0)
                    {
                        case 1:
                            await RecHostAsync();
                            break;
                        default:
                            LoopTimer.Stop();
                            break;
                    }
                    break;
                default:
                    await Task.Run(() =>
                    {
                        Client.QuietLog = true;
                        Client.DrainUplink();
                        Client.QuietLog = false;
                    });
                    switch (LoopPhase(now))
                    {
                        case 1:
                            NextPoll = now.AddMilliseconds(PollMs);
                            await PollAsync(false);
                            break;
                        case 2:
                            await RefreshPipeAsync();
                            break;
                        case 3:
                            NextSt = now.AddMilliseconds(2500);
                            await RefreshStAsync();
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        #endregion

        #region 按钮

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) { LoadPorts(); }

        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            string port;
            string reason;
            int baud;
            bool ok;

            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    await Host_StopAsync();
                    break;
                default:
                    port = CmbPort.Text;
                    switch (string.IsNullOrWhiteSpace(port) ? 1 : 0)
                    {
                        case 1:
                            MessageBox.Show("请选择串口");
                            break;
                        default:
                            reason = "";
                            switch ((Ports != null) && !Ports.TryAcquire(port, t_PortOwner.Host718, out reason) ? 1 : 0)
                            {
                                case 1:
                                    MessageBox.Show(reason, "串口占用");
                                    OnLog(reason);
                                    break;
                                default:
                                    if (!int.TryParse(CmbBaud.Text, out baud)) { baud = 115200; }
                                    BtnConnect.IsEnabled = false;
                                    try
                                    {
                                        ok = await Task.Run(() => Client.Connect(port, baud));
                                    }
                                    catch (Exception ex)
                                    {
                                        ok = false;
                                        OnLog("连接异常: " + ex.Message);
                                    }
                                    BtnConnect.IsEnabled = true;
                                    switch (ok ? 1 : 0)
                                    {
                                        case 1:
                                            HeldPort = port;
                                            HostPort = port;
                                            HostBaud = baud;
                                            WantLink = true;
                                            LinkWatch.Lw_NoteOk(HostWatch);
                                            UpdateLinkUi(true);
                                            SaveSettings();
                                            LoopTimer.Start();
                                            SyncTimers();
                                            Sess?.Log_Op("连接", "718 " + port + " @" + baud, "718设备通信");
                                            await RefreshParmAsync();
                                            await RefreshProbeParmAsync(false);
                                            break;
                                        default:
                                            if (Ports != null) { Ports.Release(port, t_PortOwner.Host718); }
                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private void BtnFill_Click(object sender, RoutedEventArgs e) { FillMatchDevice(); }

        private async void BtnCfg_Click(object sender, RoutedEventArgs e)
        {
            t_A39Cfg cfg = new t_A39Cfg
            {
                LocalGroup = (byte)ParseInt(TxtLocalG.Text, 16),
                LocalAddr = (byte)ParseInt(TxtLocalA.Text, 16),
                TargetGroup = (byte)ParseInt(TxtTargetG.Text, 16),
                TargetAddr = (byte)ParseInt(TxtTargetA.Text, 16),
                Channel = (byte)ParseInt(TxtCh.Text, 0),
                AirSpeed = (byte)Math.Max(0, CmbAir.SelectedIndex)
            };
            await RunCmd(() => Client.ConfigPcA39(cfg));
        }

        private async void CmbAirGrp_Changed(object sender, SelectionChangedEventArgs e)
        {
            int idx;
            int prev;
            byte g;
            bool ok;
            t_A39Cfg cfg;
            if (AirReady == 0)
            {
                return;
            }
            idx = CmbAirGrp.SelectedIndex;
            if ((idx < 0) || (idx > 3) || (idx == AirGrpNow))
            {
                return;
            }
            prev = AirGrpNow;
            if (CalWizardView.Cal_IsRunning())
            {
                AirReady = 0;
                CmbAirGrp.SelectedIndex = prev;
                AirReady = 1;
                OnLog("标定采点中，不切换无线组");
                return;
            }
            g = (byte)(16 + idx);
            TxtLocalG.Text = g.ToString(CultureInfo.InvariantCulture);
            TxtLocalA.Text = g.ToString(CultureInfo.InvariantCulture);
            TxtTargetG.Text = g.ToString(CultureInfo.InvariantCulture);
            TxtTargetA.Text = g.ToString(CultureInfo.InvariantCulture);
            if (!Client.IsConnected)
            {
                AirGrpNow = idx;
                OnLog("未连接设备，本机无线组已改为 " + g.ToString(CultureInfo.InvariantCulture)
                    + "/" + g.ToString(CultureInfo.InvariantCulture) + "，连接后需要再配一次 A39");
                return;
            }
            ok = false;
            try
            {
                ok = await Task.Run(() => Client.CmdSetAir(idx));
            }
            catch (Exception ex)
            {
                OnLog("设备切组失败: " + ex.Message);
            }
            if (!ok)
            {
                AirReady = 0;
                CmbAirGrp.SelectedIndex = prev;
                AirReady = 1;
                g = (byte)(16 + prev);
                TxtLocalG.Text = g.ToString(CultureInfo.InvariantCulture);
                TxtLocalA.Text = g.ToString(CultureInfo.InvariantCulture);
                TxtTargetG.Text = g.ToString(CultureInfo.InvariantCulture);
                TxtTargetA.Text = g.ToString(CultureInfo.InvariantCulture);
                OnLog("设备没有确认切组，地址保持 " + g.ToString(CultureInfo.InvariantCulture));
                return;
            }
            AirGrpNow = idx;
            cfg = new t_A39Cfg
            {
                LocalGroup = g,
                LocalAddr = g,
                TargetGroup = g,
                TargetAddr = g,
                Channel = (byte)ParseInt(TxtCh.Text, 0),
                AirSpeed = (byte)Math.Max(0, CmbAir.SelectedIndex)
            };
            await RunCmd(() => Client.ConfigPcA39(cfg));
            OnLog("无线组 " + (idx + 1).ToString(CultureInfo.InvariantCulture)
                + "  " + g.ToString(CultureInfo.InvariantCulture) + "/" + g.ToString(CultureInfo.InvariantCulture));
        }

        private async void BtnLink_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await Task.Run(() => Client.TestCiep());
            }
            catch (Exception ex)
            {
                OnLog("链路测试失败: " + ex.Message);
            }
        }

        private async void BtnPoll_Click(object sender, RoutedEventArgs e) { await PollAsync(true); }
        private async void BtnZero_Click(object sender, RoutedEventArgs e)
        {
            bool ok;
            /* 与设备一致：Host ZERO → 探头零偏 0076，不是传统 0047 */
            if (MessageBox.Show(
                    "确认触发零偏校准？\n通氮气后读 0076（不改 RZERO）。\n传统零点仅设备 7118 后台。",
                    "零偏", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            ok = await RunCmdThenPoll(() => Client.CmdZero());
            switch (ok ? 1 : 0)
            {
                case 1:
                    CatchTecT0(1);
                    CatchIrT0(1);
                    RebuildCorr();
                    PaintLive();
                    OnLog("零偏校准已触发（0076）");
                    await RefreshBiasAsync(false);
                    break;
                default:
                    break;
            }
        }
        private async void BtnMeasOn_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmdThenPoll(() => Client.CmdMeas(true));
            if (ok) { MeasOn = true; RefreshVirt(); }
        }
        private async void BtnMeasOff_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmdThenPoll(() => Client.CmdMeas(false));
            if (ok) { MeasOn = false; RefreshVirt(); }
        }
        private async void BtnClrPeak_Click(object sender, RoutedEventArgs e) { await RunCmdThenPoll(() => Client.CmdClearPeak()); }
        private async void BtnR50_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmdThenPoll(() => Client.CmdRange(false));
            if (ok) { Range1000 = false; RefreshVirt(); }
        }
        private async void BtnR1000_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmdThenPoll(() => Client.CmdRange(true));
            if (ok) { Range1000 = true; RefreshVirt(); }
        }
        private async void BtnLock_Click(object sender, RoutedEventArgs e)
        {
            bool next = !Locked;
            bool ok = await RunCmd(() => Client.CmdLock(next));
            if (ok) { Locked = next; RefreshVirt(); }
        }
        private async void BtnGotoN_Click(object sender, RoutedEventArgs e)
        {
            Button btn;
            int scr;
            bool ok;
            btn = sender as Button;
            scr = ParseInt((btn != null) && (btn.Tag != null) ? btn.Tag.ToString() : "2", 2);
            ok = await RunCmd(() => Client.CmdGoto(scr));
            switch (ok ? 1 : 0)
            {
                case 1:
                    UiScr = scr;
                    RefreshVirt();
                    await RefreshStAsync();
                    break;
                default:
                    break;
            }
        }

        private async void BtnSt_Click(object sender, RoutedEventArgs e)
        {
            await RefreshStAsync();
            await RefreshParmAsync();
            await RefreshProbeParmAsync(true);
            await RefreshT0Async(false);
            await RefreshBiasAsync(false);
            await RefreshFloorAsync(false);
        }

        private async void ChkPeak_Changed(object sender, RoutedEventArgs e)
        {
            bool on;
            bool ok;
            switch (StApply)
            {
                case 1:
                    break;
                default:
                    on = ChkPeak.IsChecked == true;
                    ok = await RunCmd(() => Client.CmdPeak(on));
                    switch (ok ? 1 : 0)
                    {
                        case 1:
                            PeakEn = on;
                            RefreshVirt();
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private async void BtnApplyUi_Click(object sender, RoutedEventArgs e)
        {
            int br;
            int md;
            bool ok;
            br = ParseInt(TxtBright.Text, 100);
            md = CmbMode.SelectedIndex;
            if (md < 0) { md = 0; }
            ok = await RunCmd(() => Client.CmdBright(br));
            switch (ok ? 1 : 0)
            {
                case 1:
                    Bright = br;
                    ok = await RunCmd(() => Client.CmdMode(md));
                    break;
                default:
                    break;
            }
            switch (ok ? 1 : 0)
            {
                case 1:
                    Mode = md;
                    RefreshVirt();
                    OnLog("已写亮度=" + br + " 模式=" + md);
                    break;
                default:
                    break;
            }
        }

        private async void BtnApplyWarn_Click(object sender, RoutedEventArgs e)
        {
            int v;
            bool ok;
            v = ParseInt(TxtDevWarn.Text, 10);
            ok = await RunCmd(() => Client.CmdSet("WARN", v));
            switch (ok ? 1 : 0)
            {
                case 1:
                    TxtAlarm.Text = v.ToString(CultureInfo.InvariantCulture);
                    OnLog("设备告警阈=" + v);
                    break;
                default:
                    OnLog("写设备告警阈失败（需 H1_V6 固件）");
                    break;
            }
        }

        private async void BtnReadProbe_Click(object sender, RoutedEventArgs e)
        {
            await RefreshProbeParmAsync(true);
            await RefreshT0Async(false);
            await RefreshBiasAsync(false);
            await RefreshFloorAsync(false);
        }

        private void PaintSpanRegHint(int concModel)
        {
            int m;
            m = ((concModel >= 0) && (concModel <= 3)) ? concModel : 0;
            if (LblSpanReg != null)
            {
                LblSpanReg.Text = (m == 0) ? "Span 0054"
                    : ((m == 1) ? "Span 0073" : "Span 007A");
            }
        }

        private void OnCalSample(t_CalUc s)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Action<t_CalUc> h;
                if (LblCalLive != null)
                {
                    LblCalLive.Text = "TEC " + s.ActC.ToString("0.0", CultureInfo.InvariantCulture)
                        + "℃  设定 " + s.SetC.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  " + s.Kind
                        + "  a=" + (s.MissA ? "MISS" : s.A.ToString(CultureInfo.InvariantCulture))
                        + "  b=" + (s.MissB ? "MISS" : s.B.ToString(CultureInfo.InvariantCulture))
                        + "  浓度 " + s.RawPpm.ToString("0.00", CultureInfo.InvariantCulture)
                        + "  探头 " + s.TmodC.ToString("0.00", CultureInfo.InvariantCulture) + "℃";
                }
                if ((s.Kind == "C" || s.Kind == "T") && !s.MissA && !s.MissB)
                {
                    StampAmp("ref", s.A);
                    StampAmp("act", s.B);
                }
                h = CalLive;
                if (h != null)
                {
                    h(s);
                }
            }));
        }

        private void StampAmp(string id, int raw)
        {
            TextBlock tb;
            RingBuffer<double> ys;
            LastMap[id] = raw;
            if (ValLabels.TryGetValue(id, out tb))
            {
                tb.Text = raw.ToString(CultureInfo.InvariantCulture);
            }
            if (SeriesY.TryGetValue(id, out ys) && (ys.Count > 0))
            {
                ys[ys.Count - 1] = raw;
            }
        }

        private async void BtnCalTec_Click(object sender, RoutedEventArgs e)
        {
            double c;
            int x10;
            bool ok;
            c = ParseDouble(TxtCalTec != null ? TxtCalTec.Text : "25", 25.0);
            x10 = (int)Math.Round(c * 10.0);
            ok = await RunCmd(() => Client.CmdSetTecX10(x10));
            OnLog(ok ? ("已设 TEC " + (x10 / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + " ℃") : "设温失败");
        }

        private async void BtnCalT_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmd(() => Client.CmdCal("T", 1000));
            OnLog(ok ? "标定采样 T 已开" : "标定采样 T 失败");
        }

        private async void BtnCalA_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmd(() => Client.CmdCal("A", 1000));
            OnLog(ok ? "标定采样 A 已开" : "标定采样 A 失败");
        }

        private async void BtnCalC_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmd(() => Client.CmdCal("C", 1000));
            OnLog(ok ? "标定采样 C 已开" : "标定采样 C 失败");
        }

        private async void BtnCalOff_Click(object sender, RoutedEventArgs e)
        {
            bool ok = await RunCmd(() => Client.CmdCalOff());
            OnLog(ok ? "标定采样已关" : "关闭标定采样失败");
        }

        private async void BtnHostCalExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_ProbeCalPack pack;
            List<t_CalRegRead> rows;
            if (!Client.IsConnected)
            {
                OnLog("请先连接 718");
                return;
            }
            rows = await Task.Run(() => Client.ReadCalAll());
            pack = ProbeCalPack.FromReads(rows);
            dlg = new SaveFileDialog
            {
                Filter = ProbeCalPack.FileFilter,
                FileName = ProbeCalPack.SuggestFileName(pack, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
            };
            if (dlg.ShowDialog() == true)
            {
                FileAtom.Write(dlg.FileName, ProbeCalPack.ToJson(pack));
                OnLog("已导出标定包 " + ProbeCalPack.Summary(pack));
            }
        }

        private async void BtnHostCalImport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg;
            t_ProbeCalPack pack;
            List<KeyValuePair<ushort, ushort>> regs;
            bool ok;
            int i;
            if (!Client.IsConnected)
            {
                OnLog("请先连接 718");
                return;
            }
            dlg = new OpenFileDialog { Filter = ProbeCalPack.FileFilter };
            if (dlg.ShowDialog() != true)
            {
                return;
            }
            try
            {
                pack = ProbeCalPack.FromJson(File.ReadAllText(dlg.FileName, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                OnLog("打开标定包失败: " + ex.Message);
                return;
            }
            if (MessageBox.Show("经无线写回标定包？\n" + ProbeCalPack.Summary(pack),
                "导入标定包", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            regs = new List<KeyValuePair<ushort, ushort>>();
            if (pack.Regs != null)
            {
                for (i = 0; i < pack.Regs.Count; i++)
                {
                    if ((pack.Regs[i] == null) || ((pack.Regs[i].Def != 0) && (pack.Regs[i].Val == 0)))
                    {
                        continue;
                    }
                    regs.Add(new KeyValuePair<ushort, ushort>(pack.Regs[i].Addr, pack.Regs[i].Val));
                }
            }
            ok = await Task.Run(() => Client.WriteCalRegs(regs));
            OnLog(ok ? ("标定包已写回 " + regs.Count + " 个寄存器") : "标定包写回失败");
        }

        private async void BtnReadT0_Click(object sender, RoutedEventArgs e)
        {
            await RefreshT0Async(true);
        }

        private async void BtnApplyT0_Click(object sender, RoutedEventArgs e)
        {
            double t0 = ParseDouble(TxtFitT0Host != null ? TxtFitT0Host.Text : "25", 25.0);
            if (t0 < -40.0) { t0 = -40.0; }
            if (t0 > 120.0) { t0 = 120.0; }
            int x100 = (int)Math.Round(t0 * 100.0);
            bool ok = await RunCmd(() => Client.CmdSetT0(x100));
            OnLog(ok
                ? ("已写 T0=" + (x100 / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + " ℃（0074=" + x100 + "）")
                : "写 T0 失败（需新固件 H1|SET|T0）");
            if (ok) { await RefreshT0Async(false); }
        }

        private async Task RefreshT0Async(bool showFail)
        {
            if (!Client.IsConnected) { return; }
            t_HostT0Parm p = null;
            Busy++;
            try
            {
                p = await Task.Run(() => Client.ReadT0());
                if ((p != null) && p.Ok && (TxtFitT0Host != null))
                {
                    TxtFitT0Host.Text = p.T0C.ToString("0.00", CultureInfo.InvariantCulture);
                    if (showFail) { OnLog("T0=" + TxtFitT0Host.Text + " ℃"); }
                }
                else if (showFail)
                {
                    OnLog("读 T0 失败（需新固件 H1|T0）");
                }
            }
            finally
            {
                Busy--;
            }
        }

        private async void BtnReadBias_Click(object sender, RoutedEventArgs e)
        {
            await RefreshBiasAsync(true);
        }

        private async void BtnApplyBias_Click(object sender, RoutedEventArgs e)
        {
            double ppm = ParseDouble(TxtBiasD != null ? TxtBiasD.Text : "0", 0.0);
            int dx100 = (int)Math.Round(ppm * 100.0);
            if (dx100 < short.MinValue) { dx100 = short.MinValue; }
            if (dx100 > short.MaxValue) { dx100 = short.MaxValue; }
            bool ok = await RunCmd(() => Client.CmdSetBias(dx100));
            OnLog(ok
                ? ("已写零偏 d=" + (dx100 / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + " ppm（0075=" + dx100 + "）")
                : "写零偏 d 失败（需新固件 H1|SET|BIAS）");
            if (ok) { await RefreshBiasAsync(false); }
        }

        private async void BtnReadFloor_Click(object sender, RoutedEventArgs e)
        {
            await RefreshFloorAsync(true);
        }

        private async void BtnApplyFloor_Click(object sender, RoutedEventArgs e)
        {
            double ppm = ParseDouble(TxtDispFloor != null ? TxtDispFloor.Text : "0.2", 0.2);
            if (ppm < 0.0) { ppm = 0.0; }
            if (ppm > 100.0) { ppm = 100.0; }
            int x100 = (int)Math.Round(ppm * 100.0);
            bool ok = await RunCmd(() => Client.CmdSetFloor(x100));
            OnLog(ok
                ? ("已写显示门限=" + (x100 / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + " ppm")
                : "写显示门限失败（需新固件 H1|SET|FLOOR）");
            if (ok) { await RefreshFloorAsync(false); }
        }

        private async Task RefreshBiasAsync(bool showFail)
        {
            if (!Client.IsConnected) { return; }
            t_HostBiasParm p = null;
            Busy++;
            try
            {
                p = await Task.Run(() => Client.ReadBias());
                if ((p != null) && p.Ok && (TxtBiasD != null))
                {
                    TxtBiasD.Text = p.Dppm.ToString("0.00", CultureInfo.InvariantCulture);
                    if (showFail) { OnLog("零偏 d=" + TxtBiasD.Text + " ppm"); }
                }
                else if (showFail)
                {
                    OnLog("读零偏 d 失败（需新固件 H1|BIAS）");
                }
            }
            finally
            {
                Busy--;
            }
        }

        private async Task RefreshFloorAsync(bool showFail)
        {
            if (!Client.IsConnected) { return; }
            t_HostFloorParm p = null;
            Busy++;
            try
            {
                p = await Task.Run(() => Client.ReadFloor());
                if ((p != null) && p.Ok && (TxtDispFloor != null))
                {
                    TxtDispFloor.Text = p.FloorPpm.ToString("0.00", CultureInfo.InvariantCulture);
                    if (showFail) { OnLog("显示门限=" + TxtDispFloor.Text + " ppm"); }
                }
                else if (showFail)
                {
                    OnLog("读显示门限失败（需新固件 H1|FLOOR）");
                }
            }
            finally
            {
                Busy--;
            }
        }

        private async void BtnApplyProbe_Click(object sender, RoutedEventArgs e)
        {
            int mode = (CmbProbe50Filt.SelectedIndex == 1) ? 1 : 0;
            int lockin = ProbeReg.Pr_ClampLock(ParseInt(TxtProbe50Lock.Text, 3));
            int model = 0;
            if ((CmbConcModelHost != null) && (CmbConcModelHost.SelectedIndex >= 0)
                && (CmbConcModelHost.SelectedIndex <= 3))
            {
                model = CmbConcModelHost.SelectedIndex;
            }
            TxtProbe50Lock.Text = lockin.ToString(CultureInfo.InvariantCulture);
            PaintSpanRegHint(model);

            bool ok = await RunCmd(() => Client.CmdSetProbeParm(mode, lockin, model));
            OnLog(ok
                ? ("探头已写：0065=" + mode + "，0066=" + lockin + "，006A=" + model
                   + ((model >= 2) ? "（低段满量程 007A）" : ("（Span " + ((model == 1) ? "0073" : "0054") + "）")))
                : "写探头失败（需 H1_V8 PRB：filt|lock|model；旧固件可只写两参）");
            if (!ok)
            {
                /* 旧固件无第三参时回退为两参数写入 */
                ok = await RunCmd(() => Client.CmdSetProbeParm(mode, lockin));
                OnLog(ok
                    ? ("已回退写 0065/0066（固件无 ConcModel 字段）")
                    : "写 50ppm 探头失败");
            }
            if (ok) { await RefreshProbeParmAsync(true); }
        }

        private async void BtnApplyFlt_Click(object sender, RoutedEventArgs e)
        {
            int[] vs;
            bool ok;
            vs = new[]
            {
                (int)Math.Round(ParseDouble(TxtAlphaDev.Text, 0.70) * 100.0),
                ParseInt(TxtWinDev.Text, 7),
                Milli(TxtKq.Text, 0.010),
                Milli(TxtKr.Text, 0.020),
                (int)Math.Round(ParseDouble(TxtThr.Text, 0.5) * 10.0),
                ParseInt(TxtStabn.Text, 3)
            };
            ok = await RunCmd(() => Client.CmdSetPack("FLT", vs));
            OnLog(ok ? "已写滤波 α/窗/Q/R/稳阈/N" : "写滤波失败（需新固件，看日志是否 ACK|FLT）");
            await RefreshParmAsync();
        }

        private async void BtnSaveFlt_Click(object sender, RoutedEventArgs e)
        {
            bool ok;
            switch (MessageBox.Show("确认把滤波参数写入设备 EEPROM？", "保存", MessageBoxButton.YesNo) == MessageBoxResult.Yes ? 1 : 0)
            {
                case 1:
                    ok = await RunCmd(() => Client.CmdSet("SAVE", 1));
                    OnLog(ok ? "滤波已保存到 EEPROM" : "保存失败（需新固件）");
                    break;
                default:
                    break;
            }
        }

        private async void BtnApplyLin_Click(object sender, RoutedEventArgs e)
        {
            int[] vs;
            bool ok;
            vs = new[] { Milli(TxtX0.Text, 0), Milli(TxtY0.Text, 0), Milli(TxtX1.Text, 0), Milli(TxtY1.Text, 0) };
            switch (vs[0] == vs[2] ? 1 : 0)
            {
                case 1:
                    OnLog("X0 与 X1 相同，设备不会启用线性修正（浓度不变）");
                    break;
                default:
                    break;
            }
            ok = await RunCmd(() => Client.CmdSetPack("LIN", vs));
            OnLog(ok ? "已写线性 X0/Y0/X1/Y1" : "写线性失败（需新固件，看日志是否 ACK|LIN）");
            await RefreshParmAsync();
        }

        private async void BtnApplyCal_Click(object sender, RoutedEventArgs e)
        {
            int[] vs;
            int i;
            int n;
            bool ok;
            vs = CalPack();
            ok = true;
            for (i = 0; i < 7; i++)
            {
                n = i;
                switch (ok ? 1 : 0)
                {
                    case 1:
                        ok = await RunCmd(() => Client.CmdSetPack("PT", new[] { n, vs[n], vs[7 + n] }));
                        break;
                    default:
                        break;
                }
            }
            switch (ok ? 1 : 0)
            {
                case 1:
                    ok = await RunCmd(() => Client.CmdSetPack("LIN", new[] { vs[14], vs[15], vs[16], vs[17] }));
                    break;
                default:
                    break;
            }
            OnLog(ok ? "已写7点分段+线性" : "写分段失败（需新固件，看日志 ACK|PT）");
            await RefreshParmAsync();
        }

        private async void BtnSaveLin_Click(object sender, RoutedEventArgs e)
        {
            bool ok;
            switch (MessageBox.Show("确认把7点分段和线性修正写入设备配置文件？", "保存", MessageBoxButton.YesNo) == MessageBoxResult.Yes ? 1 : 0)
            {
                case 1:
                    ok = await RunCmd(() => Client.CmdSet("SAVELIN", 1));
                    OnLog(ok ? "分段+线性已保存" : "保存标定失败（需新固件）");
                    break;
                default:
                    break;
            }
        }

        private async void BtnApplyOth_Click(object sender, RoutedEventArgs e)
        {
            int[] vs;
            bool ok;
            vs = OthPack(LastSett);
            ok = await RunCmd(() => Client.CmdSetPack("OTH", vs));
            OnLog(ok ? "已写标气/泵/TEC滞回（温系已停用，未改目标温）" : "写其它失败（需新固件，看日志是否 ACK|OTH）");
            await RefreshParmAsync();
        }

        private async void BtnDbgSett_Click(object sender, RoutedEventArgs e)
        {
            double sp;
            int[] vs;
            bool ok;
            MessageBoxResult ans;
            sp = ParseDouble(TxtSett.Text, LastSett);
            ans = MessageBox.Show(
                "仅调试求参：把 TEC 目标改为 " + sp.ToString("0.0") + " ℃，会覆盖预热锁定。\n日常测量请取消。下发后不要点「保存其它」。",
                "调试控温",
                MessageBoxButton.OKCancel);
            switch (ans == MessageBoxResult.OK ? 1 : 0)
            {
                case 1:
                    vs = OthPack(sp);
                    ok = await RunCmd(() => Client.CmdSetPack("OTH", vs));
                    DbgSett = ok ? 1 : DbgSett;
                    OnLog(ok ? ("调试已下发目标温=" + sp.ToString("0.0") + " ℃，勿保存到 EEPROM") : "调试下发失败");
                    await RefreshParmAsync();
                    break;
                default:
                    break;
            }
        }

        private int[] OthPack(double sett)
        {
            double sp;
            sp = sett;
            sp = (sp < 0.0) ? 0.0 : sp;
            sp = (sp > 80.0) ? 80.0 : sp;
            return new[]
            {
                /* 温系已停用：写其它时强制 0，避免把旧系数刷回设备 */
                LegacyHostTempCorrEn ? Milli(TxtTco.Text, 0) : 0,
                ParseInt(TxtGas50.Text, 50),
                ParseInt(TxtGas1000.Text, 1000),
                ParseInt(TxtPwm.Text, 0),
                (int)Math.Round(sp * 10.0),
                (int)Math.Round(ParseDouble(TxtTecO.Text, 1.0) * 100.0),
                (int)Math.Round(ParseDouble(TxtTecU.Text, 1.0) * 100.0)
            };
        }

        private async void BtnSaveOth_Click(object sender, RoutedEventArgs e)
        {
            bool ok;
            string tip;
            tip = "确认把其它参数写入 EEPROM？";
            switch (DbgSett)
            {
                case 1:
                    tip = "当前目标温可能是调试值。保存后下次开机也会用它。日常请取消。仍要保存？";
                    break;
                default:
                    break;
            }
            switch (MessageBox.Show(tip, "保存", MessageBoxButton.YesNo) == MessageBoxResult.Yes ? 1 : 0)
            {
                case 1:
                    ok = await RunCmd(() => Client.CmdSet("SAVEOTH", 1));
                    DbgSett = ok ? 0 : DbgSett;
                    OnLog(ok ? "其它参数已保存" : "保存失败（需新固件）");
                    break;
                default:
                    break;
            }
        }

        private void BtnCsv_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "host718.csv" };
            if (dlg.ShowDialog() == true)
            {
                File.WriteAllLines(dlg.FileName, CsvRows, Encoding.UTF8);
                OnLog("已导出 " + CsvRows.Count + " 行");
            }
        }

        private void BtnAlarmCsv_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "alarms.csv" };
            if (dlg.ShowDialog() == true)
            {
                Alarms.Alm_ExportCsv(dlg.FileName);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            SaveSettings();
            OnLog("设置已保存");
        }

        private void ClrChart()
        {
            int i;
            string id;
            TextBlock tb;
            LastGoodRaw = double.NaN;
            LastSampleT = DateTime.MinValue;
            SeriesT.Clear();
            for (i = 0; i < Channels.Count; i++)
            {
                id = Channels[i].Id;
                switch (SeriesY.ContainsKey(id) ? 1 : 0)
                {
                    case 1:
                        SeriesY[id].Clear();
                        break;
                    default:
                        break;
                }
            }
            switch (SeriesY.ContainsKey(IdCorrTec) ? 1 : 0)
            {
                case 1:
                    SeriesY[IdCorrTec].Clear();
                    break;
                default:
                    break;
            }
            switch (SeriesY.ContainsKey(IdCorrIr) ? 1 : 0)
            {
                case 1:
                    SeriesY[IdCorrIr].Clear();
                    break;
                default:
                    break;
            }
            switch (SeriesY.ContainsKey(IdCorrIrLl) ? 1 : 0)
            {
                case 1:
                    SeriesY[IdCorrIrLl].Clear();
                    break;
                default:
                    break;
            }
            switch (SeriesY.ContainsKey(IdIrLl) ? 1 : 0)
            {
                case 1:
                    SeriesY[IdIrLl].Clear();
                    break;
                default:
                    break;
            }
            IrLl.Reset();
            IrLlLastT = DateTime.MinValue;
            switch (Live != null ? 1 : 0)
            {
                case 1:
                    Live.Ch_Reset();
                    break;
                default:
                    break;
            }
            tb = StatLbl();
            switch (tb != null ? 1 : 0)
            {
                case 1:
                    tb.Text = "";
                    break;
                default:
                    break;
            }
            OnLog("已清曲线");
        }

        private void BtnClrLog_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Clear();
            TxtRaw.Clear();
        }

        private void BtnClrAlm_Click(object sender, RoutedEventArgs e)
        {
            LstAlarm.Items.Clear();
        }

        #endregion

        #region 轮询与采样

        private async Task PollAsync(bool force)
        {
            if (!Client.IsConnected)
            {
                if (WantLink) { await RecHostAsync(); }
                return;
            }
            if ((Busy > 0) && !force) { return; }
            Busy++;
            try
            {
                Dictionary<string, double> map;
                map = null;
                await Task.Run(() =>
                {
                    Client.QuietLog = !force;
                    /* 全量含 IR 温度等；快读覆盖 raw/conc/peak/temp/bat/warn */
                    map = Client.PollChannelsMerged(Channels);
                    Client.QuietLog = false;
                });
                if ((map != null) && (map.Count > 0))
                {
                    LinkWatch.Lw_NoteOk(HostWatch);
                    ApplySamples(map, false);
                    if (PipeOn) { await RefreshPipeAsync(); }
                }
                else
                {
                    if (LinkWatch.Lw_NoteFail(HostWatch))
                    {
                        OnLog("718连续失败，准备重连");
                    }
                }
            }
            finally
            {
                Busy--;
            }
        }

        private void CarryFwd(Dictionary<string, double> map)
        {
            int i;
            string id;
            double v;
            int keep;
            v = 0.0;
            switch (map == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    for (i = 0; i < Channels.Count; i++)
                    {
                        id = Channels[i].Id;
                        /* 全量字段(ir1t)与快读字段(raw)在 UP/缺帧时都向前补 */
                        keep = ((Channels[i].SnapIndex >= 0) || (Channels[i].FastIndex >= 0)) ? 1 : 0;
                        switch ((keep == 1)
                            && !map.ContainsKey(id) && LastMap.TryGetValue(id, out v) ? 1 : 0)
                        {
                            case 1:
                                map[id] = v;
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
        }

        /* 合并轮询偶发 raw=0.00（温度不变）会把 TEC/红外修正打成竖刺；沿用上一有效 raw。 */
        private void SanitizeRaw(Dictionary<string, double> map)
        {
            double raw;
            double prev;
            int bad;
            switch (map == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    prev = LastGoodRaw;
                    switch (map.TryGetValue("raw", out raw) ? 1 : 0)
                    {
                        case 0:
                            switch (double.IsNaN(prev) ? 1 : 0)
                            {
                                case 0:
                                    map["raw"] = prev;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            bad = 0;
                            switch (double.IsNaN(prev) ? 1 : 0)
                            {
                                case 0:
                                    switch ((Math.Abs(raw) < 0.05) && (Math.Abs(prev) >= 0.5) ? 1 : 0)
                                    {
                                        case 1:
                                            bad = 1;
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                                default:
                                    break;
                            }
                            switch (bad)
                            {
                                case 1:
                                    map["raw"] = prev;
                                    break;
                                default:
                                    LastGoodRaw = raw;
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private DateTime NextSampleTime()
        {
            DateTime now;
            now = DateTime.Now;
            switch (LastSampleT == DateTime.MinValue ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (now <= LastSampleT ? 1 : 0)
                    {
                        case 1:
                            now = LastSampleT.AddMilliseconds(1);
                            break;
                        default:
                            break;
                    }
                    break;
            }
            LastSampleT = now;
            return now;
        }

        private void ApplySamples(Dictionary<string, double> map, bool fromUp)
        {
            if ((map == null) || (map.Count == 0)) { return; }
            CarryFwd(map);
            SanitizeRaw(map);
            LastMap = new Dictionary<string, double>(map);
            DateTime now = NextSampleTime();
            SeriesT.Add(now);
            foreach (t_HostChannel ch in Channels)
            {
                double v;
                if (!map.TryGetValue(ch.Id, out v)) { continue; }
                TextBlock tb;
                if (ValLabels.TryGetValue(ch.Id, out tb))
                {
                    tb.Text = ch.IsRaw ? v.ToString("0") : v.ToString("0.00");
                }
                switch (ch.CanChart ? 1 : 0)
                {
                    case 0:
                        break;
                    default:
                        RingBuffer<double> ys;
                        if (!SeriesY.TryGetValue(ch.Id, out ys))
                        {
                            ys = new RingBuffer<double>(CapPts);
                            SeriesY[ch.Id] = ys;
                        }
                        ys.Add(v);
                        break;
                }
            }
            if (LegacyHostTempCorrEn)
            {
                PushCorr(map);
                PushIrLl(map, now);
            }
            double alarm = ParseDouble(TxtAlarm.Text, 10);
            double src = map.ContainsKey("raw") ? map["raw"] : (map.ContainsKey("conc") ? map["conc"] : double.NaN);
            if (!double.IsNaN(src))
            {
                Alarms.Alm_Feed("718原始", src, alarm, ChkBeep.IsChecked == true);
                Sess?.Log_Samp("718", "raw", src,
                    map.ContainsKey("temp") ? map["temp"] : double.NaN,
                    "raw=" + src.ToString("0.00") + " conc=" + (map.ContainsKey("conc") ? map["conc"].ToString("0.00") : "-"));
            }
            StringBuilder csv = new StringBuilder();
            csv.Append(now.ToString("HH:mm:ss.fff"));
            foreach (t_HostChannel ch in Channels)
            {
                csv.Append(',');
                if (map.ContainsKey(ch.Id)) { csv.Append(map[ch.Id].ToString("0.00", CultureInfo.InvariantCulture)); }
            }
            csv.Append(',');
            csv.Append(LegacyHostTempCorrEn
                ? CorrOne(map, 0).ToString("0.00", CultureInfo.InvariantCulture) : "");
            csv.Append(',');
            csv.Append(LegacyHostTempCorrEn
                ? CorrOne(map, 1).ToString("0.00", CultureInfo.InvariantCulture) : "");
            CsvRows.Add(csv.ToString());
            switch (CsvRows.Count > 8000 ? 1 : 0)
            {
                case 1:
                    CsvRows.RemoveRange(0, CsvRows.Count - 4000);
                    break;
                default:
                    break;
            }
            RefreshVirtFromMap(map);
            PaintLive();
            switch (((Chart != null) && Chart.Hc_Hold) ? 1 : ((DateTime.Now >= NextChart) ? 2 : 0))
            {
                case 2:
                    NextChart = DateTime.Now.AddMilliseconds(300);
                    RefreshChart(0);
                    break;
                default:
                    break;
            }
        }

        private async Task RecHostAsync()
        {
            if (HostRetrying || !LinkWatch.Lw_CanRetry(HostWatch)) { return; }
            HostRetrying = true;
            LinkWatch.Lw_BeginRetry(HostWatch);
            try
            {
                string reason;
                if ((Ports != null) && !Ports.TryAcquire(HostPort, t_PortOwner.Host718, out reason))
                {
                    LinkWatch.Lw_NoteRetryFail(HostWatch);
                    return;
                }
                bool ok = await Task.Run(() => Client.Connect(HostPort, HostBaud));
                if (ok)
                {
                    HeldPort = HostPort;
                    LinkWatch.Lw_NoteRetryOk(HostWatch);
                    UpdateLinkUi(true);
                    LoopTimer.Start();
                    OnLog("718已重连 " + HostPort);
                }
                else
                {
                    LinkWatch.Lw_NoteRetryFail(HostWatch);
                    if (Ports != null) { Ports.Release(HostPort, t_PortOwner.Host718); }
                }
            }
            finally { HostRetrying = false; }
        }

        private async Task RefreshPipeAsync()
        {
            if (!PipeOn || !Client.IsConnected) { return; }
            if (DateTime.Now < PipeNext) { return; }
            t_PipeSnap snap = null;
            await Task.Run(() =>
            {
                bool old = Client.QuietLog;
                Client.QuietLog = true;
                try { snap = Client.ReadPipe(); }
                finally { Client.QuietLog = old; }
            });
            LastPipe = DateTime.Now;
            if (PipeOn && (snap != null) && snap.Ok)
            {
                PipeMiss = 0;
                PipeNext = DateTime.MinValue;
                PipeReady?.Invoke(snap);
            }
            else
            {
                PipeMiss++;
                if (PipeMiss >= 2)
                {
                    PipeNext = DateTime.Now.AddSeconds(4);
                    PipeHint?.Invoke(PipeFailHint(snap));
                }
            }
        }

        private static string PipeFailHint(t_PipeSnap snap)
        {
            string raw = (snap != null) ? (snap.Raw ?? "") : "";
            string hint;
            if (raw.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                hint = "串口先收到主动上报 H1|UP。最近: " + raw;
            }
            else
            {
                hint = "设备未应答 H1|RD|P。请烧录含该命令的固件。最近: " + (raw.Length > 0 ? raw : "(空)");
            }
            return hint;
        }

        #endregion

        #region 命令与 UI

        private async Task<bool> RunCmd(Func<bool> fn)
        {
            bool ok = false;
            switch (Client.IsConnected ? 1 : 0)
            {
                case 0:
                    OnLog("未连接");
                    break;
                default:
                    Busy++;
                    try
                    {
                        await Task.Run(() => { ok = fn(); });
                    }
                    catch (Exception ex)
                    {
                        OnLog("命令失败: " + ex.Message);
                        ok = false;
                    }
                    finally
                    {
                        Busy--;
                    }
                    break;
            }
            return ok;
        }

        private async Task<bool> RunCmdThenPoll(Func<bool> fn)
        {
            bool ok = await RunCmd(fn);
            if (ok) { await PollAsync(true); }
            return ok;
        }

        private void SyncTimers()
        {
            PollMs = 1000;
            string t = CmbInterval.Text ?? "";
            if (t.Contains("2000")) { PollMs = 2000; }
            else if (t.Contains("500")) { PollMs = 500; }
            int up = 500;
            string u = CmbUpMs.Text ?? "";
            if (u.Contains("200")) { up = 200; }
            else if (u.Contains("1000")) { up = 1000; }
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    LoopTimer.Start();
                    if (ChkUp.IsChecked == true)
                    {
                        Task.Run(() => Client.SetUplink(true, up));
                    }
                    else
                    {
                        Task.Run(() => Client.SetUplink(false, 0));
                    }
                    break;
                default:
                    LoopTimer.Stop();
                    break;
            }
        }

        private void FillCombos()
        {
            CmbBaud.ItemsSource = new[] { "9600", "19200", "38400", "57600", "115200" };
            CmbBaud.SelectedItem = "115200";
            CmbInterval.ItemsSource = new[] { "500ms", "1000ms", "2000ms" };
            CmbInterval.SelectedIndex = 2;
            CmbUpMs.ItemsSource = new[] { "200ms", "500ms", "1000ms" };
            CmbUpMs.SelectedIndex = 1;
            CmbAir.ItemsSource = new[] { "1.2k", "2.4k", "4.8k", "9.6k", "19.2k", "38.4k", "50k", "62.5k" };
            CmbAir.SelectedIndex = 7;
            CmbAirGrp.ItemsSource = new[] { "16/16", "17/17", "18/18", "19/19" };
            CmbAirGrp.SelectedIndex = 0;
            AirGrpNow = 0;
            AirReady = 1;
            StApply = 1;
            CmbMode.ItemsSource = new[] { "快测", "标准", "精密" };
            CmbMode.SelectedIndex = 0;
            ChkPeak.IsChecked = true;
            StApply = 0;
            BoxS = new[] { TxtS0, TxtS1, TxtS2, TxtS3, TxtS4, TxtS5, TxtS6 };
            BoxR = new[] { TxtR0, TxtR1, TxtR2, TxtR3, TxtR4, TxtR5, TxtR6 };
        }

        private void BuildDash()
        {
            DashPanel.Children.Clear();
            foreach (t_HostChannel ch in Channels)
            {
                TextBlock name = new TextBlock { Text = ch.Name, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(110, 124, 140)) };
                TextBlock val = new TextBlock { Text = "--", FontWeight = FontWeights.Bold, FontSize = 16, Margin = new Thickness(0, 0, 0, 8) };
                ValLabels[ch.Id] = val;
                DashPanel.Children.Add(name);
                DashPanel.Children.Add(val);
                switch (ch.CanChart ? 1 : 0)
                {
                    case 1:
                        CheckBox chk = new CheckBox
                        {
                            Content = ch.Name,
                            IsChecked = ch.ChartDefault,
                            Margin = new Thickness(0, 0, 0, 0),
                            VerticalAlignment = System.Windows.VerticalAlignment.Center
                        };
                        chk.Checked += (s, e) => RefreshChart(1);
                        chk.Unchecked += (s, e) => RefreshChart(1);
                        ChkChart[ch.Id] = chk;
                        SeriesY[ch.Id] = new RingBuffer<double>(CapPts);
                        break;
                    default:
                        break;
                }
            }
        }

        private void AddCorrChan()
        {
            AddOneCorr(IdCorrIrLl, "补偿温浓度修正", 156, 39, 176);
            AddOneCorr(IdCorrIr, "红外修正", 0, 137, 123);
            AddOneCorr(IdCorrTec, "TEC修正", 46, 125, 87);
        }

        private void AddIrLlChan()
        {
            AddOneCorr(IdIrLl, "红外温度补偿", 206, 147, 216);
            switch (ChkChart.ContainsKey(IdIrLl) ? 1 : 0)
            {
                case 1:
                    ChkChart[IdIrLl].IsChecked = true;
                    break;
                default:
                    break;
            }
            switch (ChkChart.ContainsKey(IdCorrIrLl) ? 1 : 0)
            {
                case 1:
                    ChkChart[IdCorrIrLl].IsChecked = true;
                    break;
                default:
                    break;
            }
            IrLl.TauZSec = IrLlTauZ;
            IrLl.TauPSec = IrLlTauP;
            IrLl.Reset();
        }

        private void AddOneCorr(string id, string name, byte r, byte g, byte b)
        {
            CheckBox chk;
            TextBlock tbName;
            TextBlock val;
            tbName = new TextBlock { Text = name, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b)) };
            val = new TextBlock { Text = "--", FontWeight = FontWeights.Bold, FontSize = 16, Margin = new Thickness(0, 0, 0, 8) };
            ValLabels[id] = val;
            DashPanel.Children.Insert(0, val);
            DashPanel.Children.Insert(0, tbName);
            chk = new CheckBox
            {
                Content = name,
                IsChecked = true,
                Margin = new Thickness(0, 0, 0, 0),
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            };
            chk.Checked += (s, e) => RefreshChart(1);
            chk.Unchecked += (s, e) => RefreshChart(1);
            ChkChart[id] = chk;
            SeriesY[id] = new RingBuffer<double>(CapPts);
        }

        private void PutToggles()
        {
            WrapPanel p;
            int i;
            p = (Chart != null) ? Chart.ChartToggles : null;
            switch (p == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    p.Children.Clear();
                    ColBtn.Clear();
                    PutOneToggle(p, IdCorrTec);
                    PutOneToggle(p, IdCorrIr);
                    PutOneToggle(p, IdCorrIrLl);
                    PutOneToggle(p, IdIrLl);
                    for (i = 0; i < Channels.Count; i++)
                    {
                        switch (Channels[i].CanChart ? 1 : 0)
                        {
                            case 1:
                                PutOneToggle(p, Channels[i].Id);
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
        }

        private void PutOneToggle(WrapPanel p, string id)
        {
            DockPanel row;
            CheckBox chk;
            Button col;
            Style st;
            string hex;
            FrameworkElement old;
            Panel oldPanel;
            chk = null;
            switch ((p == null) || !ChkChart.TryGetValue(id, out chk) || (chk == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    /* 避免 CheckBox 仍挂在旧父节点上导致二次 PutToggles 失败 */
                    old = chk.Parent as FrameworkElement;
                    oldPanel = (old != null) ? (old as Panel) : null;
                    switch ((oldPanel != null) && oldPanel.Children.Contains(chk) ? 1 : 0)
                    {
                        case 1:
                            oldPanel.Children.Remove(chk);
                            break;
                        default:
                            switch ((old is Panel) ? 0 : ((old != null) ? 1 : 0))
                            {
                                case 1:
                                    oldPanel = old.Parent as Panel;
                                    switch ((oldPanel != null) && oldPanel.Children.Contains(old) ? 1 : 0)
                                    {
                                        case 1:
                                            oldPanel.Children.Remove(old);
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    hex = HexOfId(id);
                    LineHex[id] = hex;
                    col = new Button();
                    col.Width = 22;
                    col.Height = 18;
                    col.Margin = new Thickness(6, 0, 0, 0);
                    col.Tag = id;
                    col.Background = BrushOf(hex);
                    col.Click += Col_Click;
                    st = TryFindResource("ColorBtn") as Style;
                    switch (st != null ? 1 : 0)
                    {
                        case 1:
                            col.Style = st;
                            break;
                        default:
                            break;
                    }
                    row = new DockPanel();
                    row.LastChildFill = true;
                    row.Margin = new Thickness(0, 0, 0, 4);
                    DockPanel.SetDock(col, Dock.Right);
                    row.Children.Add(col);
                    row.Children.Add(chk);
                    p.Children.Add(row);
                    ColBtn[id] = col;
                    switch (Live != null ? 1 : 0)
                    {
                        case 1:
                            Live.Ch_Skin(id, 1, hex);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void Col_Click(object sender, RoutedEventArgs e)
        {
            Button b;
            System.Windows.Forms.ColorDialog dlg;
            SolidColorBrush br;
            System.Windows.Media.Color mc;
            string id;
            string hex;
            b = sender as Button;
            id = (b != null) ? (b.Tag as string) : "";
            switch (string.IsNullOrEmpty(id) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    br = b.Background as SolidColorBrush;
                    mc = (br != null) ? br.Color : System.Windows.Media.Color.FromRgb(30, 136, 229);
                    dlg = new System.Windows.Forms.ColorDialog();
                    dlg.Color = System.Drawing.Color.FromArgb(mc.R, mc.G, mc.B);
                    switch (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK ? 1 : 0)
                    {
                        case 1:
                            mc = System.Windows.Media.Color.FromRgb(dlg.Color.R, dlg.Color.G, dlg.Color.B);
                            hex = string.Format("#{0:X2}{1:X2}{2:X2}", mc.R, mc.G, mc.B);
                            b.Background = new SolidColorBrush(mc);
                            LineHex[id] = hex;
                            switch (Live != null ? 1 : 0)
                            {
                                case 1:
                                    Live.Ch_Skin(id, 1, hex);
                                    break;
                                default:
                                    break;
                            }
                            RefreshChart(1);
                            SaveSettings();
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private string HexOfId(string id)
        {
            string h;
            h = "";
            switch (LineHex.TryGetValue(id, out h) && !string.IsNullOrEmpty(h) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    h = DefHex(id);
                    break;
            }
            return h;
        }

        private static string DefHex(string id)
        {
            string h;
            switch (id ?? "")
            {
                case "corr_tec":
                    h = "#2E7D57";
                    break;
                case "corr_ir":
                    h = "#00897B";
                    break;
                case "corr_ir_ll":
                    h = "#9C27B0";
                    break;
                case "raw":
                    h = "#90A4AE";
                    break;
                case "conc":
                    h = "#1E88E5";
                    break;
                case "temp":
                    h = "#FB8C00";
                    break;
                case "ir1c":
                    h = "#43A047";
                    break;
                case "ir1t":
                    h = "#8E24AA";
                    break;
                case "ir1t_ll":
                    h = "#CE93D8";
                    break;
                case "ir1z":
                    h = "#00ACC1";
                    break;
                case "ir1s":
                    h = "#6D4C41";
                    break;
                case "ir2c":
                    h = "#E53935";
                    break;
                case "ir2t":
                    h = "#D81B60";
                    break;
                case "ir2z":
                    h = "#5E35B1";
                    break;
                case "ir2s":
                    h = "#C0CA33";
                    break;
                default:
                    h = "#1E88E5";
                    break;
            }
            return h;
        }

        private static SolidColorBrush BrushOf(string hex)
        {
            SolidColorBrush b;
            b = new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 136, 229));
            try
            {
                b = (SolidColorBrush)new BrushConverter().ConvertFrom(hex);
            }
            catch
            {
            }
            return b;
        }

        private int ReadCap()
        {
            ComboBoxItem it;
            int n;
            n = CapPts;
            it = null;
            switch ((Chart != null) && (Chart.CmbCap != null) ? 1 : 0)
            {
                case 1:
                    it = Chart.CmbCap.SelectedItem as ComboBoxItem;
                    n = ParseInt((it != null) ? (it.Content as string) : "", CapPts);
                    break;
                default:
                    break;
            }
            n = NormCap(n);
            return n;
        }

        private static int NormCap(int n)
        {
            int v;
            switch (n)
            {
                case 400:
                    v = 400;
                    break;
                case 800:
                    v = 800;
                    break;
                case 2000:
                    v = 2000;
                    break;
                case 5000:
                    v = 5000;
                    break;
                case 10000:
                    v = 10000;
                    break;
                default:
                    v = 800;
                    break;
            }
            return v;
        }

        private void FillCapUi()
        {
            int idx;
            idx = 1;
            switch (CapPts)
            {
                case 400:
                    idx = 0;
                    break;
                case 800:
                    idx = 1;
                    break;
                case 2000:
                    idx = 2;
                    break;
                case 5000:
                    idx = 3;
                    break;
                case 10000:
                    idx = 4;
                    break;
                default:
                    idx = 1;
                    break;
            }
            CapLock = 1;
            switch ((Chart != null) && (Chart.CmbCap != null) ? 1 : 0)
            {
                case 1:
                    Chart.CmbCap.SelectedIndex = idx;
                    break;
                default:
                    break;
            }
            CapLock = 0;
        }

        private void ApplyCap(int n)
        {
            List<string> ids;
            int i;
            string id;
            switch (n == CapPts ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    CapPts = n;
                    SeriesT = CopyTail(SeriesT, n);
                    ids = new List<string>(SeriesY.Keys);
                    for (i = 0; i < ids.Count; i++)
                    {
                        id = ids[i];
                        SeriesY[id] = CopyTail(SeriesY[id], n);
                    }
                    switch (Live != null ? 1 : 0)
                    {
                        case 1:
                            Live.Ch_Cap(n);
                            RefreshChart(1);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static RingBuffer<T> CopyTail<T>(RingBuffer<T> src, int cap)
        {
            RingBuffer<T> dst;
            int n;
            int i;
            int start;
            dst = new RingBuffer<T>(cap);
            n = 0;
            start = 0;
            switch (src == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    n = src.Count;
                    n = (n > cap) ? cap : n;
                    start = src.Count - n;
                    for (i = 0; i < n; i++)
                    {
                        dst.Add(src[start + i]);
                    }
                    break;
            }
            return dst;
        }

        private void LoadTecUi()
        {
            switch ((Chart != null) && (Chart.ChkTecCorr != null) ? 1 : 0)
            {
                case 1:
                    FillBox(Chart.TxtTecK, TecK.ToString("G4", CultureInfo.InvariantCulture));
                    FillBox(Chart.TxtTecT0, TecT0.ToString("0.00", CultureInfo.InvariantCulture));
                    Chart.ChkTecCorr.IsChecked = TecEn;
                    FillBox(Chart.TxtIrK, IrK.ToString("G4", CultureInfo.InvariantCulture));
                    FillBox(Chart.TxtIrT0, IrT0.ToString("0.00", CultureInfo.InvariantCulture));
                    Chart.ChkIrCorr.IsChecked = IrEn;
                    FillBox(Chart.TxtIrLlTz, IrLlTauZ.ToString("0.###", CultureInfo.InvariantCulture));
                    FillBox(Chart.TxtIrLlTp, IrLlTauP.ToString("0.###", CultureInfo.InvariantCulture));
                    switch (Chart.ChkIrLlCorr != null ? 1 : 0)
                    {
                        case 1:
                            Chart.ChkIrLlCorr.IsChecked = IrLlCorrEn;
                            break;
                        default:
                            break;
                    }
                    Chart.LblIrLl.Text = "τz=" + IrLlTauZ.ToString("0.###") + "s τp=" + IrLlTauP.ToString("0.###")
                        + "s｜通道：红外温度补偿 + 补偿温浓度修正";
                    break;
                default:
                    break;
            }
        }

        private TextBlock StatLbl()
        {
            TextBlock tb;
            tb = null;
            switch (Chart != null ? 1 : 0)
            {
                case 1:
                    tb = Chart.LblChartStat;
                    break;
                default:
                    break;
            }
            return tb;
        }

        private void TecSync()
        {
            switch ((Chart != null) && (Chart.ChkTecCorr != null) ? 1 : 0)
            {
                case 1:
                    TecEn = Chart.ChkTecCorr.IsChecked == true;
                    TecK = ParseDouble(Chart.TxtTecK.Text, TecK);
                    TecT0 = ParseDouble(Chart.TxtTecT0.Text, TecT0);
                    IrEn = Chart.ChkIrCorr.IsChecked == true;
                    IrK = ParseDouble(Chart.TxtIrK.Text, IrK);
                    IrT0 = ParseDouble(Chart.TxtIrT0.Text, IrT0);
                    IrLlTauZ = ParseDouble(Chart.TxtIrLlTz.Text, IrLlTauZ);
                    IrLlTauP = ParseDouble(Chart.TxtIrLlTp.Text, IrLlTauP);
                    if (IrLlTauZ < 0.0) { IrLlTauZ = 0.0; }
                    if (IrLlTauP < 0.0) { IrLlTauP = 0.0; }
                    IrLl.TauZSec = IrLlTauZ;
                    IrLl.TauPSec = IrLlTauP;
                    switch (Chart.ChkIrLlCorr != null ? 1 : 0)
                    {
                        case 1:
                            IrLlCorrEn = Chart.ChkIrLlCorr.IsChecked == true;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            if (!LegacyHostTempCorrEn)
            {
                TecEn = false;
                IrEn = false;
                IrLlCorrEn = false;
            }
        }

        private static double StepCorr(double c, int en, double t, double t0, double k)
        {
            double r;
            r = c;
            switch (en)
            {
                case 1:
                    r = TempCorr.Apply(TempCorr.ModeLin, c, t, t0, k, 0.0);
                    break;
                default:
                    break;
            }
            return r;
        }

        private double CorrOne(Dictionary<string, double> map, int kind)
        {
            double raw;
            double t;
            double t0;
            double k;
            double r;
            string idT;
            TecSync();
            raw = 0.0;
            t0 = 25.0;
            k = 0.0;
            idT = "temp";
            r = 0.0;
            switch (kind)
            {
                case 0:
                    idT = "temp";
                    t0 = TecT0;
                    k = TecK;
                    break;
                default:
                    idT = "ir1t";
                    t0 = IrT0;
                    k = IrK;
                    break;
            }
            t = t0;
            switch (map != null ? 1 : 0)
            {
                case 1:
                    raw = map.ContainsKey("raw") ? map["raw"] : (map.ContainsKey("conc") ? map["conc"] : 0.0);
                    t = map.ContainsKey(idT) ? map[idT] : t0;
                    r = StepCorr(raw, 1, t, t0, k);
                    break;
                default:
                    break;
            }
            return r;
        }

        private void PushCorr(Dictionary<string, double> map)
        {
            switch (map.ContainsKey("temp") ? 1 : 0)
            {
                case 1:
                    CatchTecT0(0);
                    break;
                default:
                    break;
            }
            switch (map.ContainsKey("ir1t") ? 1 : 0)
            {
                case 1:
                    CatchIrT0(0);
                    break;
                default:
                    break;
            }
            PushOne(IdCorrTec, CorrOne(map, 0));
            PushOne(IdCorrIr, CorrOne(map, 1));
        }

        private void PushIrLl(Dictionary<string, double> map, DateTime now)
        {
            double ir;
            double y;
            double c;
            double raw;
            double dt;
            TextBlock tb;

            y = double.NaN;
            c = double.NaN;
            switch ((map != null) && map.ContainsKey("ir1t") ? 1 : 0)
            {
                case 0:
                    switch (LastMap.TryGetValue(IdIrLl, out y) ? 1 : 0)
                    {
                        case 1:
                            PushOne(IdIrLl, y);
                            break;
                        default:
                            break;
                    }
                    switch (LastMap.TryGetValue(IdCorrIrLl, out c) ? 1 : 0)
                    {
                        case 1:
                            PushOne(IdCorrIrLl, c);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    ir = map["ir1t"];
                    dt = 0.2;
                    switch (IrLlLastT == DateTime.MinValue ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            dt = (now - IrLlLastT).TotalSeconds;
                            if (dt < 0.02) { dt = 0.02; }
                            if (dt > 5.0) { dt = 5.0; }
                            break;
                    }
                    IrLl.TauZSec = IrLlTauZ;
                    IrLl.TauPSec = IrLlTauP;
                    y = IrLl.Step(ir, dt);
                    IrLlLastT = now;
                    raw = map.ContainsKey("raw") ? map["raw"] : (map.ContainsKey("conc") ? map["conc"] : 0.0);
                    c = StepCorr(raw, 1, y, IrT0, IrK);
                    map[IdIrLl] = y;
                    map[IdCorrIrLl] = c;
                    LastMap[IdIrLl] = y;
                    LastMap[IdCorrIrLl] = c;
                    PushOne(IdIrLl, y);
                    PushOne(IdCorrIrLl, c);
                    switch (ValLabels.TryGetValue(IdIrLl, out tb) ? 1 : 0)
                    {
                        case 1:
                            tb.Text = y.ToString("0.00");
                            break;
                        default:
                            break;
                    }
                    switch (ValLabels.TryGetValue(IdCorrIrLl, out tb) ? 1 : 0)
                    {
                        case 1:
                            tb.Text = c.ToString("0.00");
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        /* 用历史 ir1t 按当前 τ 重建温度补偿 + 补偿温浓度修正 */
        private void RebuildIrLl()
        {
            RingBuffer<double> src;
            RingBuffer<double> dst;
            RingBuffer<double> raw;
            RingBuffer<double> corr;
            int i;
            int n;
            double dt;
            double y;
            double c;
            double r;

            src = null;
            dst = null;
            raw = null;
            corr = null;
            IrLl.Reset();
            IrLl.TauZSec = IrLlTauZ;
            IrLl.TauPSec = IrLlTauP;
            IrLlLastT = DateTime.MinValue;
            switch (SeriesY.TryGetValue("ir1t", out src)
                && SeriesY.TryGetValue(IdIrLl, out dst)
                && SeriesY.TryGetValue("raw", out raw)
                && SeriesY.TryGetValue(IdCorrIrLl, out corr) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    dst.Clear();
                    corr.Clear();
                    n = src.Count;
                    n = (SeriesT.Count < n) ? SeriesT.Count : n;
                    n = (raw.Count < n) ? raw.Count : n;
                    for (i = 0; i < n; i++)
                    {
                        dt = 0.2;
                        switch (i == 0 ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                dt = (SeriesT[i] - SeriesT[i - 1]).TotalSeconds;
                                if (dt < 0.02) { dt = 0.02; }
                                if (dt > 5.0) { dt = 5.0; }
                                break;
                        }
                        y = IrLl.Step(src[i], dt);
                        r = raw[i];
                        c = StepCorr(r, 1, y, IrT0, IrK);
                        dst.Add(y);
                        corr.Add(c);
                    }
                    switch (n > 0 ? 1 : 0)
                    {
                        case 1:
                            IrLlLastT = SeriesT[n - 1];
                            LastMap[IdIrLl] = dst[n - 1];
                            LastMap[IdCorrIrLl] = corr[n - 1];
                            break;
                        default:
                            break;
                    }
                    switch ((Chart != null) && (Chart.LblIrLl != null) ? 1 : 0)
                    {
                        case 1:
                            Chart.LblIrLl.Text = "τz=" + IrLlTauZ.ToString("0.###") + "s τp=" + IrLlTauP.ToString("0.###")
                                + "s｜红外温度补偿 + 补偿温浓度修正已重建";
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void AutoIrLlTau()
        {
            RingBuffer<double> rawB;
            RingBuffer<double> irB;
            t_LlFitAns ans;
            double[] raw;
            double[] ir;
            double[] dt;
            int n;
            int i;

            TecSync();
            rawB = null;
            irB = null;
            ans = new t_LlFitAns();
            switch (SeriesY.TryGetValue("raw", out rawB) && SeriesY.TryGetValue("ir1t", out irB) ? 1 : 0)
            {
                case 0:
                    ans.Msg = "请先采集原始浓度和红外温度";
                    break;
                default:
                    n = rawB.Count;
                    n = (irB.Count < n) ? irB.Count : n;
                    n = (SeriesT.Count < n) ? SeriesT.Count : n;
                    raw = new double[n];
                    ir = new double[n];
                    dt = new double[n];
                    for (i = 0; i < n; i++)
                    {
                        raw[i] = rawB[i];
                        ir[i] = irB[i];
                        dt[i] = 0.2;
                        switch (i == 0 ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                dt[i] = (SeriesT[i] - SeriesT[i - 1]).TotalSeconds;
                                break;
                        }
                    }
                    ans = LeadLagFit.FitFlatConc(raw, ir, dt, n, IrK, IrT0);
                    break;
            }
            switch (ans.Ok)
            {
                case 1:
                    IrLlTauZ = ans.TauZ;
                    IrLlTauP = ans.TauP;
                    FillBox((Chart != null) ? Chart.TxtIrLlTz : null, IrLlTauZ.ToString("0.###", CultureInfo.InvariantCulture));
                    FillBox((Chart != null) ? Chart.TxtIrLlTp : null, IrLlTauP.ToString("0.###", CultureInfo.InvariantCulture));
                    IrLlCorrEn = true;
                    switch ((Chart != null) && (Chart.ChkIrLlCorr != null) ? 1 : 0)
                    {
                        case 1:
                            Chart.ChkIrLlCorr.IsChecked = true;
                            break;
                        default:
                            break;
                    }
                    RebuildIrLl();
                    PaintLive();
                    RefreshChart(1);
                    OnLog(ans.Msg);
                    switch ((Chart != null) && (Chart.LblIrLl != null) ? 1 : 0)
                    {
                        case 1:
                            Chart.LblIrLl.Text = ans.Msg;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    OnLog(ans.Msg);
                    switch ((Chart != null) && (Chart.LblIrLl != null) ? 1 : 0)
                    {
                        case 1:
                            Chart.LblIrLl.Text = ans.Msg;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void PushOne(string id, double c)
        {
            RingBuffer<double> ys;
            TextBlock tb;
            ys = null;
            tb = null;
            switch (SeriesY.TryGetValue(id, out ys) ? 1 : 0)
            {
                case 1:
                    ys.Add(c);
                    break;
                default:
                    break;
            }
            switch (ValLabels.TryGetValue(id, out tb) ? 1 : 0)
            {
                case 1:
                    tb.Text = c.ToString("0.00");
                    break;
                default:
                    break;
            }
        }

        private void CatchTecT0(int force)
        {
            double t;
            t = LastMap.ContainsKey("temp") ? LastMap["temp"] : double.NaN;
            switch (double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((force == 1) || !TecCaught ? 1 : 0)
                    {
                        case 1:
                            TecT0 = t;
                            TecCaught = true;
                            FillBox((Chart != null) ? Chart.TxtTecT0 : null, TecT0.ToString("0.00", CultureInfo.InvariantCulture));
                            OnLog("TEC T0=" + TecT0.ToString("0.00") + " ℃");
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void CatchIrT0(int force)
        {
            double t;
            t = LastMap.ContainsKey("ir1t") ? LastMap["ir1t"] : double.NaN;
            switch (double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((force == 1) || !IrCaught ? 1 : 0)
                    {
                        case 1:
                            IrT0 = t;
                            IrCaught = true;
                            FillBox((Chart != null) ? Chart.TxtIrT0 : null, IrT0.ToString("0.00", CultureInfo.InvariantCulture));
                            OnLog("红外 T0=" + IrT0.ToString("0.00") + " ℃");
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void RebuildCorr()
        {
            TecSync();
            RebuildOne(IdCorrTec, "temp", TecT0, TecK);
            RebuildOne(IdCorrIr, "ir1t", IrT0, IrK);
            RebuildIrLl();
        }

        private void RebuildOne(string idC, string idT, double t0, double k)
        {
            RingBuffer<double> raw = null;
            RingBuffer<double> srcT = null;
            RingBuffer<double> corr = null;
            int n;
            int i;
            switch (SeriesY.TryGetValue("raw", out raw)
                && SeriesY.TryGetValue(idT, out srcT)
                && SeriesY.TryGetValue(idC, out corr) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    n = raw.Count;
                    n = (srcT.Count < n) ? srcT.Count : n;
                    n = (corr.Count < n) ? corr.Count : n;
                    for (i = 0; i < n; i++)
                    {
                        corr[i] = StepCorr(raw[i], 1, srcT[i], t0, k);
                    }
                    break;
            }
        }

        private void PutCorrLine()
        {
            /* 曲线显隐只看通道勾选，不再要求左侧温补开关（否则勾了通道也不显示） */
            PutOneCorr(IdCorrTec, "TEC修正");
            PutOneCorr(IdCorrIr, "红外修正");
            PutOneCorr(IdCorrIrLl, "补偿温浓度修正");
            PutOneVirt(IdIrLl, "红外温度补偿", 1);
        }

        private void PutOneCorr(string id, string name)
        {
            CheckBox chk = null;
            RingBuffer<double> ys = null;
            int on;
            on = 0;
            switch (ChkChart.TryGetValue(id, out chk) && (chk.IsChecked == true) ? 1 : 0)
            {
                case 1:
                    switch (SeriesY.TryGetValue(id, out ys) && (ys.Count >= 2) ? 1 : 0)
                    {
                        case 1:
                            Live.Ch_Put(id, name, SeriesT, ys, 0);
                            on = 1;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (on)
            {
                case 1:
                    break;
                default:
                    Live.Ch_Show(id, false);
                    break;
            }
        }

        /* 虚拟温度通道（不在 Channels 列表里，须单独上图） */
        private void PutOneVirt(string id, string name, int axis)
        {
            CheckBox chk = null;
            RingBuffer<double> ys = null;
            int on;
            on = 0;
            switch (ChkChart.TryGetValue(id, out chk) && (chk.IsChecked == true) ? 1 : 0)
            {
                case 1:
                    switch (SeriesY.TryGetValue(id, out ys) && (ys.Count >= 2) ? 1 : 0)
                    {
                        case 1:
                            Live.Ch_Put(id, name, SeriesT, ys, axis);
                            on = 1;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (on)
            {
                case 1:
                    break;
                default:
                    Live.Ch_Show(id, false);
                    break;
            }
        }

        private int FillFit(string idT, out double[] c, out double[] t)
        {
            RingBuffer<double> raw = null;
            RingBuffer<double> srcT = null;
            int n;
            int i;
            c = null;
            t = null;
            n = 0;
            switch (SeriesY.TryGetValue("raw", out raw) && SeriesY.TryGetValue(idT, out srcT) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    n = raw.Count;
                    n = (srcT.Count < n) ? srcT.Count : n;
                    c = new double[n];
                    t = new double[n];
                    for (i = 0; i < n; i++)
                    {
                        c[i] = raw[i];
                        t[i] = srcT[i];
                    }
                    break;
            }
            return n;
        }

        private void FitTec()
        {
            t_FitAns ans;
            double[] c;
            double[] t;
            int n;
            TecSync();
            ans = new t_FitAns();
            c = null;
            t = null;
            n = FillFit("temp", out c, out t);
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    ans.Msg = "请先采集原始浓度和 TEC 温度";
                    break;
                default:
                    ans = TempCorr.Fit(TempCorr.ModeLin, TecT0, c, t, n);
                    break;
            }
            switch (ans.Ok)
            {
                case 1:
                    TecK = ans.K1;
                    FillBox((Chart != null) ? Chart.TxtTecK : null, TecK.ToString("G5", CultureInfo.InvariantCulture));
                    switch (Chart != null ? 1 : 0)
                    {
                        case 1:
                            Chart.ChkTecCorr.IsChecked = true;
                            Chart.LblTecFit.Text = ans.Msg;
                            break;
                        default:
                            break;
                    }
                    TecEn = true;
                    RebuildCorr();
                    PaintLive();
                    RefreshChart(1);
                    OnLog("TEC拟合 " + ans.Msg);
                    break;
                default:
                    switch (Chart != null ? 1 : 0)
                    {
                        case 1:
                            Chart.LblTecFit.Text = ans.Msg;
                            break;
                        default:
                            break;
                    }
                    OnLog(ans.Msg);
                    break;
            }
        }

        private void FitIr()
        {
            t_FitAns ans;
            double[] c;
            double[] t;
            int n;
            TecSync();
            ans = new t_FitAns();
            c = null;
            t = null;
            n = FillFit("ir1t", out c, out t);
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    ans.Msg = "请先采集原始浓度和红外温度";
                    break;
                default:
                    ans = TempCorr.Fit(TempCorr.ModeLin, IrT0, c, t, n);
                    break;
            }
            switch (ans.Ok)
            {
                case 1:
                    IrK = ans.K1;
                    FillBox((Chart != null) ? Chart.TxtIrK : null, IrK.ToString("G5", CultureInfo.InvariantCulture));
                    switch (Chart != null ? 1 : 0)
                    {
                        case 1:
                            Chart.ChkIrCorr.IsChecked = true;
                            Chart.LblIrFit.Text = ans.Msg;
                            break;
                        default:
                            break;
                    }
                    IrEn = true;
                    RebuildCorr();
                    PaintLive();
                    RefreshChart(1);
                    OnLog("红外拟合 " + ans.Msg);
                    break;
                default:
                    switch (Chart != null ? 1 : 0)
                    {
                        case 1:
                            Chart.LblIrFit.Text = ans.Msg;
                            break;
                        default:
                            break;
                    }
                    OnLog(ans.Msg);
                    break;
            }
        }

        private void LoadPorts()
        {
            string cur = CmbPort.Text;
            string[] ports = ModbusASCIIProtocol.GetAvailablePorts();
            Array.Sort(ports);
            CmbPort.ItemsSource = ports;
            if (!string.IsNullOrEmpty(cur)) { CmbPort.Text = cur; }
            else if (ports.Length > 0) { CmbPort.SelectedIndex = 0; }
        }

        private void FillMatchDevice()
        {
            TxtLocalG.Text = "16";
            TxtLocalA.Text = "16";
            TxtTargetG.Text = "16";
            TxtTargetA.Text = "16";
            TxtCh.Text = "0";
            CmbAir.SelectedIndex = 7;
            OnLog("已填对称地址 16/16");
        }

        private void SaveSettings()
        {
            if (Store == null) { return; }
            t_AppConfig cfg = Store.App_Load() ?? new t_AppConfig();
            if (cfg.Host == null) { cfg.Host = new t_HostCfg(); }
            cfg.Host.Baud = CmbBaud.Text;
            cfg.Host.IntervalIndex = CmbInterval.SelectedIndex;
            cfg.Host.Fast = ChkFast.IsChecked == true;
            cfg.Host.UpMsIndex = CmbUpMs.SelectedIndex;
            cfg.Host.Alarm = (decimal)ParseDouble(TxtAlarm.Text, 10);
            cfg.Host.LocalG = ParseInt(TxtLocalG.Text, 16);
            cfg.Host.LocalA = ParseInt(TxtLocalA.Text, 16);
            cfg.Host.TargetG = ParseInt(TxtTargetG.Text, 16);
            cfg.Host.TargetA = ParseInt(TxtTargetA.Text, 16);
            cfg.Host.Channel = ParseInt(TxtCh.Text, 0);
            cfg.Host.AirIndex = CmbAir.SelectedIndex;
            TecSync();
            cfg.Host.TecCorrOn = TecEn;
            cfg.Host.TecK = TecK;
            cfg.Host.TecT0 = TecT0;
            cfg.Host.IrCorrOn = IrEn;
            cfg.Host.IrK = IrK;
            cfg.Host.IrT0 = IrT0;
            cfg.Host.IrLlTauZ = IrLlTauZ;
            cfg.Host.IrLlTauP = IrLlTauP;
            cfg.Host.IrLlCorrOn = IrLlCorrEn;
            cfg.Host.ChartCap = CapPts;
            cfg.Host.ChartHex = new Dictionary<string, string>(LineHex);
            Store.App_Save(cfg);
        }

        private void LoadSettings()
        {
            if (Store == null) { return; }
            t_HostCfg host = Store.App_Load()?.Host;
            if (host == null) { return; }
            if (CmbBaud.Items.Contains(host.Baud)) { CmbBaud.SelectedItem = host.Baud; }
            if ((host.IntervalIndex >= 0) && (host.IntervalIndex < CmbInterval.Items.Count)) { CmbInterval.SelectedIndex = host.IntervalIndex; }
            ChkFast.IsChecked = host.Fast;
            if ((host.UpMsIndex >= 0) && (host.UpMsIndex < CmbUpMs.Items.Count)) { CmbUpMs.SelectedIndex = host.UpMsIndex; }
            TxtAlarm.Text = host.Alarm.ToString(CultureInfo.InvariantCulture);
            TxtLocalG.Text = host.LocalG.ToString(CultureInfo.InvariantCulture);
            TxtLocalA.Text = host.LocalA.ToString(CultureInfo.InvariantCulture);
            TxtTargetG.Text = host.TargetG.ToString(CultureInfo.InvariantCulture);
            TxtTargetA.Text = host.TargetA.ToString(CultureInfo.InvariantCulture);
            TxtCh.Text = host.Channel.ToString(CultureInfo.InvariantCulture);
            if ((host.AirIndex >= 0) && (host.AirIndex < CmbAir.Items.Count)) { CmbAir.SelectedIndex = host.AirIndex; }
            TecEn = host.TecCorrOn;
            TecK = host.TecK;
            TecT0 = (host.TecT0 > 0) ? host.TecT0 : 25.0;
            TecCaught = host.TecT0 > 0;
            IrEn = host.IrCorrOn;
            IrK = host.IrK;
            IrT0 = (host.IrT0 > 0) ? host.IrT0 : 25.0;
            IrCaught = host.IrT0 > 0;
            IrLlTauZ = (host.IrLlTauZ >= 0) ? host.IrLlTauZ : 5.0;
            IrLlTauP = (host.IrLlTauP >= 0) ? host.IrLlTauP : 2.0;
            IrLlCorrEn = host.IrLlCorrOn;
            IrLl.TauZSec = IrLlTauZ;
            IrLl.TauPSec = IrLlTauP;
            LineHex.Clear();
            switch (host.ChartHex != null ? 1 : 0)
            {
                case 1:
                    foreach (KeyValuePair<string, string> kv in host.ChartHex)
                    {
                        switch (string.IsNullOrEmpty(kv.Value) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                LineHex[kv.Key] = kv.Value;
                                break;
                        }
                    }
                    break;
                default:
                    break;
            }
            ApplyCap(NormCap(host.ChartCap));
            LoadTecUi();
        }

        private void UpdateLinkUi(bool on)
        {
            BtnConnect.Content = on ? "断开" : "连接";
            LblLink.Text = on ? "● 已连接" : "○ 未连接";
            LblLink.Foreground = on
                ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(46, 125, 87))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(196, 58, 52));
            RefreshVirt();
        }

        private void RefreshHealth()
        {
            LblHealth.Text = Client.Stat.OkCount + " OK / " + Client.Stat.FailCount + " Fail  " + LinkWatch.Lw_Text(HostWatch);
        }

        private void RefreshVirtFromMap(Dictionary<string, double> map)
        {
            double conc = map.ContainsKey("conc") ? map["conc"] : (map.ContainsKey("raw") ? map["raw"] : 0);
            double peak = map.ContainsKey("peak") ? map["peak"] : 0;
            double temp = map.ContainsKey("temp") ? map["temp"] : 0;
            double bat = map.ContainsKey("bat") ? map["bat"] : 0;
            double raw = map.ContainsKey("raw") ? map["raw"] : conc;
            double irt = map.ContainsKey("ir1t") ? map["ir1t"] : (map.ContainsKey("ir2t") ? map["ir2t"] : double.NaN);
            LblVirtConc.Text = conc.ToString("0.00");
            LblVirtPeak.Text = "峰值 " + peak.ToString("0.00");
            LblVirtTemp.Text = "TEC " + temp.ToString("0.00") + " ℃";
            LblVirtBat.Text = "电 " + bat.ToString("0") + "%";
            switch (LblVirtRaw == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    LblVirtRaw.Text = "原始 " + raw.ToString("0.00");
                    if (LegacyHostTempCorrEn)
                    {
                        LblVirtCorrTec.Text = "TEC修正 " + CorrOne(map, 0).ToString("0.00");
                        LblVirtCorrIr.Text = "红外修正 " + CorrOne(map, 1).ToString("0.00");
                    }
                    break;
            }
            switch (LblVirtIr == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    LblVirtIr.Text = double.IsNaN(irt) ? "红外 -- ℃" : ("红外 " + irt.ToString("0.00") + " ℃");
                    break;
            }
            if (map.ContainsKey("meas")) { MeasOn = map["meas"] >= 0.5; }
            RefreshVirt();
        }

        private void PaintLive()
        {
            Dictionary<string, double> map;
            double raw;
            double cTec;
            double cIr;
            double ir;
            double tec;
            map = LastMap;
            raw = double.NaN;
            cTec = double.NaN;
            cIr = double.NaN;
            ir = double.NaN;
            tec = double.NaN;
            switch ((map == null) || (map.Count == 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    raw = map.ContainsKey("raw") ? map["raw"] : (map.ContainsKey("conc") ? map["conc"] : double.NaN);
                    if (LegacyHostTempCorrEn)
                    {
                        cTec = CorrOne(map, 0);
                        cIr = CorrOne(map, 1);
                    }
                    ir = map.ContainsKey("ir1t") ? map["ir1t"] : double.NaN;
                    tec = map.ContainsKey("temp") ? map["temp"] : double.NaN;
                    break;
            }
            PutLivePair(LblLiveRaw, (Chart != null) ? Chart.LblLiveRaw : null, NumDash(raw, "0.00"));
            if (LegacyHostTempCorrEn)
            {
                PutLivePair(LblLiveCorrTec, (Chart != null) ? Chart.LblLiveCorrTec : null, NumDash(cTec, "0.00"));
                PutLivePair(LblLiveCorrIr, (Chart != null) ? Chart.LblLiveCorrIr : null, NumDash(cIr, "0.00"));
            }
            PutLivePair(LblLiveIr, (Chart != null) ? Chart.LblLiveIr : null, NumDash(ir, "0.00"));
            PutLivePair(LblLiveTec, (Chart != null) ? Chart.LblLiveTec : null, NumDash(tec, "0.00"));
        }

        private static string NumDash(double v, string fmt)
        {
            string s;
            s = "--";
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    s = v.ToString(fmt);
                    break;
            }
            return s;
        }

        private static void PutLivePair(TextBlock a, TextBlock b, string s)
        {
            PutLiveTxt(a, s);
            PutLiveTxt(b, s);
        }

        private static void PutLiveTxt(TextBlock tb, string s)
        {
            switch (tb == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    tb.Text = s;
                    break;
            }
        }

        private void RefreshVirt()
        {
            string page;
            page = ScrName(UiScr);
            LblVirtPage.Text = page;
            LblVirtSta.Text = (Client.IsConnected ? "已连接" : "未连接")
                + " " + page
                + (MeasOn ? " 测量开" : " 测量关")
                + (Range1000 ? " 1000ppm" : " 50ppm")
                + (Locked ? " 锁定" : "")
                + (PeakEn ? " 峰值开" : " 峰值关")
                + " 亮" + Bright
                + " 模式" + Mode;
        }

        private static string ScrName(int scr)
        {
            string n;
            switch (scr)
            {
                case 2:
                    n = "测量";
                    break;
                case 3:
                    n = "设置";
                    break;
                case 4:
                    n = "设备";
                    break;
                case 5:
                    n = "标定";
                    break;
                case 6:
                    n = "记录";
                    break;
                default:
                    n = "屏" + scr;
                    break;
            }
            return n;
        }

        private int LoopPhase(DateTime now)
        {
            int p;
            p = 0;
            switch ((now >= NextPoll) && ((ChkAuto.IsChecked == true) || (ChkUp.IsChecked == true)) ? 1 : 0)
            {
                case 1:
                    p = 1;
                    break;
                default:
                    break;
            }
            switch ((p == 0) && PipeOn && (Busy == 0) ? 1 : 0)
            {
                case 1:
                    p = 2;
                    break;
                default:
                    break;
            }
            switch ((p == 0) && !PipeOn && (now >= NextSt) && (Busy == 0) ? 1 : 0)
            {
                case 1:
                    p = 3;
                    break;
                default:
                    break;
            }
            return p;
        }

        private async Task RefreshStAsync()
        {
            t_HostUiStatus st;
            switch (Client.IsConnected ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    Busy++;
                    try
                    {
                        st = await Task.Run(() => Client.ReadStatus());
                        switch ((st != null) && st.Supported ? 1 : 0)
                        {
                            case 1:
                                ApplySt(st);
                                Dictionary<string, double> sampleMap = await Task.Run(() =>
                                {
                                    Client.QuietLog = true;
                                    Dictionary<string, double> values = Client.PollChannelsMerged(Channels);
                                    Client.QuietLog = false;
                                    return values;
                                });
                                if ((sampleMap != null) && (sampleMap.Count > 0))
                                {
                                    LinkWatch.Lw_NoteOk(HostWatch);
                                    ApplySamples(sampleMap, false);
                                }
                                break;
                            default:
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        OnLog("读状态失败: " + ex.Message);
                    }
                    finally
                    {
                        Busy--;
                    }
                    break;
            }
        }

        private async Task RefreshParmAsync()
        {
            t_HostParm p;
            switch (Client.IsConnected ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    Busy++;
                    try
                    {
                        p = await Task.Run(() => Client.ReadParm());
                        switch ((p != null) && p.Ok ? 1 : 0)
                        {
                            case 1:
                                ApplyParm(p);
                                break;
                            default:
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        OnLog("读参数失败: " + ex.Message);
                    }
                    finally
                    {
                        Busy--;
                    }
                    break;
            }
        }

        private async Task RefreshProbeParmAsync(bool showUnsupported)
        {
            if (!Client.IsConnected) { return; }
            t_HostProbeParm p = null;
            Busy++;
            try
            {
                p = await Task.Run(() => Client.ReadProbeParm());
                if ((p != null) && p.Ok)
                {
                    CmbProbe50Filt.SelectedIndex = p.Filt50;
                    TxtProbe50Lock.Text = p.Lock50.ToString(CultureInfo.InvariantCulture);
                    if ((p.ConcModel >= 0) && (p.ConcModel <= 3) && (CmbConcModelHost != null))
                    {
                        CmbConcModelHost.SelectedIndex = p.ConcModel;
                        PaintSpanRegHint(p.ConcModel);
                        LblProbeParm.Text = "已同步(含006A)";
                    }
                    else
                    {
                        PaintSpanRegHint((CmbConcModelHost != null) ? CmbConcModelHost.SelectedIndex : 0);
                        LblProbeParm.Text = "已同步";
                    }
                    LblProbeParm.Foreground = System.Windows.Media.Brushes.LightGreen;
                }
                else
                {
                    string error = (p != null) ? p.Error.ToUpperInvariant() : "";
                    switch (error)
                    {
                        case "TIMEOUT":
                            LblProbeParm.Text = "探头无应答";
                            break;
                        case "READ":
                            LblProbeParm.Text = "探头读取失败";
                            break;
                        case "VERIFY":
                            LblProbeParm.Text = "参数值异常";
                            break;
                        default:
                            LblProbeParm.Text = "固件不支持";
                            break;
                    }
                    LblProbeParm.Foreground = System.Windows.Media.Brushes.Orange;
                    if (showUnsupported)
                    {
                        OnLog(string.IsNullOrEmpty(error)
                            ? "读取探头参数失败：718 固件需实现 H1|PRB"
                            : "读取探头参数失败：" + LblProbeParm.Text);
                    }
                }
            }
            catch (Exception ex)
            {
                LblProbeParm.Text = "读取失败";
                LblProbeParm.Foreground = System.Windows.Media.Brushes.OrangeRed;
                OnLog("读取探头参数失败: " + ex.Message);
            }
            finally
            {
                Busy--;
            }
        }

        private void ApplyParm(t_HostParm p)
        {
            FillBox(TxtAlphaDev, p.Alpha.ToString("0.00", CultureInfo.InvariantCulture));
            FillBox(TxtWinDev, p.Win.ToString(CultureInfo.InvariantCulture));
            FillBox(TxtKq, p.Kq.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtKr, p.Kr.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtThr, p.Thr.ToString("0.0", CultureInfo.InvariantCulture));
            FillBox(TxtStabn, p.Stabn.ToString(CultureInfo.InvariantCulture));
            FillBox(TxtTco, p.Tco.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtGas50, p.Gas50.ToString(CultureInfo.InvariantCulture));
            FillBox(TxtGas1000, p.Gas1000.ToString(CultureInfo.InvariantCulture));
            FillBox(TxtPwm, p.Pwm.ToString(CultureInfo.InvariantCulture));
            LastSett = p.Sett;
            FillBox(TxtSett, p.Sett.ToString("0.0", CultureInfo.InvariantCulture));
            switch (LblSettNow == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    LblSettNow.Text = "设备目标温 " + p.Sett.ToString("0.0") + " ℃（预热锁定，写其它不改）";
                    break;
            }
            FillBox(TxtX0, p.X0.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtY0, p.Y0.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtX1, p.X1.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtY1, p.Y1.ToString("0.000", CultureInfo.InvariantCulture));
            FillBox(TxtTecO, p.TecO.ToString("0.00", CultureInfo.InvariantCulture));
            FillBox(TxtTecU, p.TecU.ToString("0.00", CultureInfo.InvariantCulture));
            LblLinEn.Text = (p.LinEn != 0) ? "线性已启用" : "线性未启用（X0≈X1）";
            FillCal(p);
        }

        private void FillCal(t_HostParm p)
        {
            int i;
            int hit;
            double[] ds;
            hit = 0;
            ds = new[] { 0.0, 0.5, 1.0, 5.0, 10.0, 20.0, 50.0 };
            switch ((BoxS != null) && (BoxR != null) && (p != null) && (p.Std != null) && (p.Real != null) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < 7; i++)
                    {
                        switch ((Math.Abs(p.Std[i]) > 1e-9) || (Math.Abs(p.Real[i]) > 1e-9) ? 1 : 0)
                        {
                            case 1:
                                hit = 1;
                                break;
                            default:
                                break;
                        }
                    }
                    for (i = 0; i < 7; i++)
                    {
                        switch (hit)
                        {
                            case 1:
                                FillBox(BoxS[i], p.Std[i].ToString("0.###", CultureInfo.InvariantCulture));
                                FillBox(BoxR[i], p.Real[i].ToString("0.###", CultureInfo.InvariantCulture));
                                break;
                            default:
                                FillBox(BoxS[i], ds[i].ToString("0.###", CultureInfo.InvariantCulture));
                                FillBox(BoxR[i], ds[i].ToString("0.###", CultureInfo.InvariantCulture));
                                break;
                        }
                    }
                    break;
                default:
                    break;
            }
        }

        private int[] CalPack()
        {
            int[] vs;
            double[] ds;
            int i;
            vs = new int[18];
            ds = new[] { 0.0, 0.5, 1.0, 5.0, 10.0, 20.0, 50.0 };
            for (i = 0; i < 7; i++)
            {
                vs[i] = Milli(BoxS[i].Text, ds[i]);
                vs[7 + i] = Milli(BoxR[i].Text, ds[i]);
            }
            vs[14] = Milli(TxtX0.Text, 0);
            vs[15] = Milli(TxtY0.Text, 0);
            vs[16] = Milli(TxtX1.Text, 0);
            vs[17] = Milli(TxtY1.Text, 0);
            return vs;
        }

        private static int Milli(string s, double def)
        {
            int n;
            n = (int)Math.Round(ParseDouble(s, def) * 1000.0);
            return n;
        }

        private void ApplySt(t_HostUiStatus st)
        {
            UiScr = st.Scr;
            MeasOn = st.MeasOn;
            Range1000 = st.Range1000;
            Locked = st.Lock;
            PeakEn = st.PeakEn;
            Bright = st.Bright;
            Mode = st.Mode;
            StApply = 1;
            ChkPeak.IsChecked = PeakEn;
            switch ((Mode >= 0) && (Mode <= 2) ? 1 : 0)
            {
                case 1:
                    CmbMode.SelectedIndex = Mode;
                    break;
                default:
                    break;
            }
            FillBox(TxtBright, Bright.ToString(CultureInfo.InvariantCulture));
            switch (st.WarnVal > 0 ? 1 : 0)
            {
                case 1:
                    FillBox(TxtDevWarn, st.WarnVal.ToString(CultureInfo.InvariantCulture));
                    break;
                default:
                    break;
            }
            switch (st.Alpha > 0 ? 1 : 0)
            {
                case 1:
                    FillBox(TxtAlphaDev, (st.Alpha / 100.0).ToString("0.00", CultureInfo.InvariantCulture));
                    break;
                default:
                    break;
            }
            switch (st.Win >= 3 ? 1 : 0)
            {
                case 1:
                    FillBox(TxtWinDev, st.Win.ToString(CultureInfo.InvariantCulture));
                    break;
                default:
                    break;
            }
            StApply = 0;
            RefreshVirt();
        }

        private static void FillBox(TextBox box, string text)
        {
            switch ((box != null) && (box.IsKeyboardFocused == false) ? 1 : 0)
            {
                case 1:
                    box.Text = text;
                    break;
                default:
                    break;
            }
        }

        private void RefreshChart()
        {
            RefreshChart(0);
        }

        /* flush=1 立刻重绘（勾选变化）；0 跟随节流。 */
        private void RefreshChart(int flush)
        {
            CheckBox chk = null;
            RingBuffer<double> ys = null;
            t_HostChannel ch;
            int i;
            int on;
            switch (Live == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    for (i = 0; i < Channels.Count; i++)
                    {
                        ch = Channels[i];
                        on = 0;
                        switch (ChkChart.TryGetValue(ch.Id, out chk) && (chk.IsChecked == true) ? 1 : 0)
                        {
                            case 1:
                                switch (SeriesY.TryGetValue(ch.Id, out ys) && (ys.Count >= 2) ? 1 : 0)
                                {
                                    case 1:
                                        Live.Ch_Put(ch.Id, ch.Name, SeriesT, ys, AxOf(ch));
                                        on = 1;
                                        break;
                                    default:
                                        break;
                                }
                                break;
                            default:
                                break;
                        }
                        switch (on)
                        {
                            case 1:
                                break;
                            default:
                                Live.Ch_Show(ch.Id, false);
                                break;
                        }
                    }
                    PutCorrLine();
                    switch (flush)
                    {
                        case 1:
                            Live.Ch_Flush();
                            break;
                        default:
                            Live.Ch_Refresh();
                            break;
                    }
                    PaintChartStat();
                    break;
            }
        }

        /* 浓度类走左轴，温度/电池/强度走右轴。 */
        private static int AxOf(t_HostChannel ch)
        {
            int ax;
            switch ((ch != null) ? ch.Id : "")
            {
                case "raw":
                case "conc":
                case "peak":
                case "corr_tec":
                case "corr_ir":
                case "corr_ir_ll":
                case "ir1c":
                case "ir2c":
                    ax = 0;
                    break;
                default:
                    ax = 1;
                    break;
            }
            return ax;
        }

        private void PaintChartStat()
        {
            string s;
            string id;
            RingBuffer<double> ys = null;
            int i;
            int k;
            double v;
            double mn;
            double mx;
            double last;

            s = "";
            id = PickStatId();
            switch ((StatLbl() == null) || string.IsNullOrEmpty(id) || !SeriesY.TryGetValue(id, out ys) || (ys.Count < 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    last = ys.Last();
                    mn = last;
                    mx = last;
                    for (i = 0; i < ys.Count; i++)
                    {
                        v = ys[i];
                        if (v < mn) { mn = v; }
                        if (v > mx) { mx = v; }
                    }
                    for (k = 0; k < Channels.Count; k++)
                    {
                        switch (Channels[k].Id == id ? 1 : 0)
                        {
                            case 1:
                                s = Channels[k].Name + " 现=" + last.ToString("0.00")
                                    + " 最大=" + mx.ToString("0.00")
                                    + " 最小=" + mn.ToString("0.00")
                                    + " n=" + ys.Count;
                                break;
                            default:
                                break;
                        }
                    }
                    switch ((s.Length == 0) && ((id == IdCorrTec) || (id == IdCorrIr) || (id == IdCorrIrLl) || (id == IdIrLl)) ? 1 : 0)
                    {
                        case 1:
                            s = ((id == IdCorrTec) ? "TEC修正"
                                : ((id == IdCorrIr) ? "红外修正"
                                : ((id == IdCorrIrLl) ? "补偿温浓度修正" : "红外温度补偿")))
                                + " 现=" + last.ToString("0.00")
                                + " 最大=" + mx.ToString("0.00")
                                + " 最小=" + mn.ToString("0.00")
                                + " n=" + ys.Count;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            switch (StatLbl() == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    StatLbl().Text = s;
                    break;
            }
        }

        private string PickStatId()
        {
            string id;
            CheckBox chk = null;
            int i;
            t_HostChannel ch;
            string[] keys;

            id = "";
            keys = new[] { "raw", IdCorrTec, IdCorrIr, IdCorrIrLl, IdIrLl, "conc" };
            for (i = 0; i < keys.Length; i++)
            {
                switch (string.IsNullOrEmpty(id) && ChkChart.TryGetValue(keys[i], out chk) && (chk.IsChecked == true) ? 1 : 0)
                {
                    case 1:
                        id = keys[i];
                        break;
                    default:
                        break;
                }
            }
            for (i = 0; i < Channels.Count; i++)
            {
                ch = Channels[i];
                switch (string.IsNullOrEmpty(id) && ChkChart.TryGetValue(ch.Id, out chk) && (chk.IsChecked == true) ? 1 : 0)
                {
                    case 1:
                        id = ch.Id;
                        break;
                    default:
                        break;
                }
            }
            return id;
        }

        private void ReleaseHeldPort()
        {
            if ((Ports != null) && !string.IsNullOrEmpty(HeldPort))
            {
                Ports.Release(HeldPort, t_PortOwner.Host718);
            }
            HeldPort = "";
        }

        private void OnLog(string msg)
        {
            string line;
            line = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " " + (msg ?? "") + "\r\n";
            lock (LogGate)
            {
                LogPend.Append(line);
                switch (LogPendOn == 1 ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        LogPendOn = 1;
                        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(FlushPendLog));
                        break;
                }
            }
            switch (AppLog == null ? 1 : 0)
            {
                case 0:
                    AppLog("[718] " + msg);
                    break;
                default:
                    break;
            }
        }

        private void FlushPendLog()
        {
            string chunk;
            int more;
            lock (LogGate)
            {
                chunk = LogPend.ToString();
                LogPend.Clear();
                LogPendOn = 0;
                more = 0;
            }
            switch (chunk.Length > 0 ? 1 : 0)
            {
                case 1:
                    switch (TxtLog.Text.Length > 24000 ? 1 : 0)
                    {
                        case 1:
                            TxtLog.Clear();
                            break;
                        default:
                            break;
                    }
                    TxtLog.AppendText(chunk);
                    TxtLog.ScrollToEnd();
                    break;
                default:
                    break;
            }
            lock (LogGate)
            {
                switch ((LogPend.Length > 0) && (LogPendOn == 0) ? 1 : 0)
                {
                    case 1:
                        LogPendOn = 1;
                        more = 1;
                        break;
                    default:
                        break;
                }
            }
            switch (more)
            {
                case 1:
                    Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(FlushPendLog));
                    break;
                default:
                    break;
            }
        }

        private void OnRaw(string hex)
        {
            lock (LogGate)
            {
                RawPend.Append(hex ?? "");
                RawPend.Append("\r\n");
                switch (RawPendOn == 1 ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        RawPendOn = 1;
                        break;
                }
            }
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(FlushPendRaw));
        }

        private void FlushPendRaw()
        {
            string chunk;
            int more;
            lock (LogGate)
            {
                chunk = RawPend.ToString();
                RawPend.Clear();
                RawPendOn = 0;
            }
            switch (chunk.Length > 0 ? 1 : 0)
            {
                case 1:
                    switch (TxtRaw.Text.Length > 16000 ? 1 : 0)
                    {
                        case 1:
                            TxtRaw.Clear();
                            break;
                        default:
                            break;
                    }
                    TxtRaw.AppendText(chunk);
                    TxtRaw.ScrollToEnd();
                    break;
                default:
                    break;
            }
            more = 0;
            lock (LogGate)
            {
                switch ((RawPend.Length > 0) && (RawPendOn == 0) ? 1 : 0)
                {
                    case 1:
                        RawPendOn = 1;
                        more = 1;
                        break;
                    default:
                        break;
                }
            }
            switch (more)
            {
                case 1:
                    Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(FlushPendRaw));
                    break;
                default:
                    break;
            }
        }

        private void OnAlarmRaised(t_AlarmEvt e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                LstAlarm.Items.Insert(0, e.Time.ToString("HH:mm:ss") + " " + e.Src + " " + e.Kind + " " + e.Value.ToString("0.00"));
            }));
        }

        private static int HostActKind(string op)
        {
            int k = 0;
            switch (op)
            {
                case "h718_alarm":
                case "h718_pipe":
                    k = 1;
                    break;
                case "h718_goto":
                case "h718_lock":
                case "h718_meas":
                case "h718_zero":
                case "h718_peak":
                case "h718_clrpeak":
                case "h718_range":
                case "h718_mode":
                case "h718_bright":
                case "h718_set":
                    k = 2;
                    break;
                default:
                    break;
            }
            return k;
        }

        private string HostActLocal(t_AiAct a)
        {
            string msg = a.Title;
            switch (a.Op)
            {
                case "h718_alarm":
                    TxtAlarm.Text = a.V.ToString("0.0", CultureInfo.InvariantCulture);
                    TxtDevWarn.Text = ((int)Math.Round(a.V)).ToString(CultureInfo.InvariantCulture);
                    msg = "718告警阈=" + TxtAlarm.Text;
                    switch (Client.IsConnected ? 1 : 0)
                    {
                        case 1:
                            _ = Task.Run(() => Client.CmdSet("WARN", (int)Math.Round(a.V)));
                            break;
                        default:
                            break;
                    }
                    break;
                case "h718_pipe":
                    Host_PipeAn(a.N != 0);
                    msg = "718链路分析=" + ((a.N != 0) ? "开" : "关");
                    break;
                default:
                    break;
            }
            return msg;
        }

        private string HostActCmd(t_AiAct a)
        {
            string msg = "718未连接";
            if (!Client.IsConnected) { return msg; }
            bool ok = Task.Run(() => HostActDispatch(a)).GetAwaiter().GetResult();
            msg = a.Title + (ok ? " 已ACK" : " 未ACK");
            OnLog("[AI] " + msg);
            Sess?.Log_Op("AI-718", msg, "718设备通信");
            return msg;
        }

        private bool HostActDispatch(t_AiAct a)
        {
            bool ok = false;
            switch (a.Op)
            {
                case "h718_goto": ok = Client.CmdGoto(a.N); break;
                case "h718_lock": ok = Client.CmdLock(a.N != 0); break;
                case "h718_meas": ok = Client.CmdMeas(a.N != 0); break;
                case "h718_zero": ok = Client.CmdZero(); break;
                case "h718_peak": ok = Client.CmdPeak(a.N != 0); break;
                case "h718_clrpeak": ok = Client.CmdClearPeak(); break;
                case "h718_range": ok = Client.CmdRange((a.N == 1000) || (a.N == 1)); break;
                case "h718_mode": ok = Client.CmdMode(a.N); break;
                case "h718_bright": ok = Client.CmdBright(a.N); break;
                case "h718_set": ok = Client.CmdSet(SetName(a), SetArg(a)); break;
                default: break;
            }
            return ok;
        }

        private static string SetName(t_AiAct a)
        {
            string n;
            n = ((a != null) && (a.S != null)) ? a.S.Trim().ToUpperInvariant() : "";
            return n;
        }

        private static int SetArg(t_AiAct a)
        {
            int n;
            string nm;
            n = (a != null) ? a.N : 0;
            nm = SetName(a);
            switch ((nm == "ALPHA") && (n == 0) && (a != null) && (a.V > 0) ? 1 : 0)
            {
                case 1:
                    n = (int)Math.Round(a.V * 100.0);
                    break;
                default:
                    break;
            }
            return n;
        }

        private static int ParseInt(string s, int def)
        {
            int n;
            return int.TryParse(s, out n) ? n : def;
        }

        private static double ParseDouble(string s, double def)
        {
            double n;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? n : def;
        }

        #endregion
    }
}
