using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Text.Json;
using System.Windows.Threading;
using Microsoft.Win32;
using ModbusASCIIClient;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;
using Sf6.Wpf.Views;

namespace Sf6.Wpf
{
    public sealed class t_RecRow
    {
        public string Time { get; set; }
        public string Conc { get; set; }
        public string Temp { get; set; }
        public string Corr { get; set; }
        public string ConcRaw { get; set; }
        public string TempRaw { get; set; }
        public string Flt { get; set; }
        public string Ptc { get; set; }
        public string Pa0 { get; set; }
        public string Pa1 { get; set; }
        public string Ratio { get; set; }
        public string Fa { get; set; }
        public string FaC { get; set; }
        public string A1 { get; set; }
        public string A2 { get; set; }
        public string A3 { get; set; }
        public string A4 { get; set; }
        public string Pa0Hat { get; set; }
        public string Pa1Hat { get; set; }
        public string Pa0Star { get; set; }
        public string Pa1Star { get; set; }
        public string RatioStar { get; set; }
        public string FaStar { get; set; }
        public string CStar { get; set; }
    }

    public sealed class t_AiBox
    {
        public List<t_AiTurn> Hist = new List<t_AiTurn>();
        public List<t_AiAct> Acts = new List<t_AiAct>();
        public string Mark = "";
        public DateTime MarkAt = DateTime.MinValue;
        public bool Busy;
        public DateTime AlmAskAt = DateTime.MinValue;
        public string AlmAskKey = "";
        public t_AiQual LastQual;
        public string LastTwin = "";
        public string AnsRaw = "";
    }

    public sealed class t_RegBox
    {
        public ushort Addr;
        public TextBox Box;
        public int Kind;
    }

    public sealed class t_RegW
    {
        public ushort Addr;
        public ushort Val;
        public string Name;
    }

    public sealed class t_RegSnap
    {
        public string[] Text;
        public string FlagHint = "";
        public string Sn = "";
        public string Ver = "";
        public int Filt;
        public t_CalCoef Coef;
    }

    /* 浓度算法整包。只含算法页的数，不含串口和滤波。 */
    public sealed class t_FaAlgoFile
    {
        public string Kind = "sf6-fa-algo";
        public int ChEn;
        public int ChToFa;
        public int ChMode;
        public double ChT0 = 25;
        public double ChY0;
        public double ChYk1;
        public double ChYk2;
        public double ChX0;
        public double ChXk1;
        public double ChXk2;
        public double R0;
        public int Cmode;
        public double Alpha = 0.001;
        public double AlphaPhys = 0.001;
        public double AlphaFit = 0.001;
        public double FitA;
        public double FitB;
        public double FitC;
        public double PhysSpan;
        public double PhysB;
        public double PhysC;
        public double Gain;
        public double GainFit;
        public double GainPhys;
        public double CalGas = 50;
        public double AvgSec = 10;
        public int DOn;
        public double D;
        public int ExpOn;
        public double ExpT0 = 24.1;
        public double ExpZ;
        public double ExpA;
        public double ExpSpan = 10000;
        public int QuadOn = 1;
        public double QuadT0 = 25;
        public double A0;
        public double A1;
        public double A2;
        public double Bt0;
        public double Bt1;
        public double SplitFa = 0.255;
        public double SplitGas = 100;
        public double SplitFa0;
        public int SplitLoRank = 3;
        public int SplitLoKind = 1;
        public double SplitLoPolyA;
        public double SplitLoPolyB;
        public double SplitLoPolyC;
        public double SplitLoA;
        public double SplitLoB;
        public double SplitLoC;
        public double SplitHiSpan;
        public double SplitHiB;
        public double SplitHiC;
        public int SplitSpanFree;
        /* 1=文件里带了 PTC 00E0–00E3。旧文件缺这项时导入不改当前 PTC。 */
        public int PtcOk;
        public int PtcR25;
        public int PtcA;
        public int PtcBh;
        public int PtcBl;
        public t_FaFitPt[] Pts;
        public t_FaExpPt[] ExpPts;
    }

    public sealed class t_RegFileItem
    {
        public int Addr;
        public int Val;
        public string Name = "";
    }

    public sealed class t_RegFile
    {
        public string Kind = "sf6-regs";
        public t_RegFileItem[] Items;
    }

    /* 新寄存器模式：006A / 0074 / 007A 与 0090–00B1。 */
    public sealed class t_CalCoef
    {
        public int Model;
        public int ModelOk;
        public float InvSpan;
        public float InvB;
        public float InvC;
        public int InvOk;
        public float PolyA;
        public float PolyB;
        public float PolyC;
        public int PolyOk;
        public float HiSpan;
        public float HiB;
        public float HiC;
        public int HiOk;
        public float LoSpan;
        public float LoB;
        public float LoC;
        public int LoOk;
        public float A0;
        public float A1;
        public float A2;
        public float B0;
        public float B1;
        public int DriftOk;
        public double T0;
        public int T0Ok;
        public double SplitGas;
        public int SplitOk;
        public double AlphaPhys;
        public int AlphaPhysOk;
        public double AlphaFit;
        public int AlphaFitOk;
        public double GainPhys;
        public int GainPhysOk;
        public double GainFit;
        public int GainFitOk;
        public double ZeroBias;
        public int ZeroBiasOk;
    }

    // ==================== 区域：主窗口 ====================
    /* 工作模式首页互斥 Tab；UI 定时器只刷新当前页；图表走 ChartLive 尾部增量。 */
    public partial class MainWindow : Window
    {
        #region 字段

        private readonly AppHub Hub = new AppHub();
        private readonly DispatcherTimer UiTimer = new DispatcherTimer();
        private readonly t_AiBox Ai = new t_AiBox();
        private ChartLive TrendLive;
        private ChartLive FltLive;
        private ChartLive RelLive;
        private ChartLive SigTime;
        private ChartLive SigFft;
        private t_SigPack LastSig = new t_SigPack();
        private bool SigForce;
        private DateTime NextSig = DateTime.MinValue;
        private Host718View Host;
        private Host718ChartView HostChart;
        private Host718ConsoleView HostCon;
        private PipeView Pipe;
        private MultiView Multi;
        private TecView TecPage;
        private CalWizardView CalPage;
        private FactoryInspectView FacPage;
        private int WorkMode;
        private string SingleHeldPort = "";
        private bool WantSingle;
        private string SavedPort = "";
        private int SavedBaud = 115200;
        private Parity SavedParity = Parity.None;
        private int SavedDataBits = 8;
        private StopBits SavedStopBits = StopBits.One;
        private int SavedSlave = 248;
        private volatile bool UiDirty;
        private double AbnTh = 50;
        private bool Ready;
        private int FaUiFill;
        private int FaSampOn;
        private DateTime FaSampT0;
        private double FaSampSec;
        private double FaSampGas;
        private double FaSampSum;
        private double FaSampTemp = double.NaN;
        private double FaSampTsum;
        private int FaSampTn;
        private double FaSampYsum;
        private double FaSampXsum;
        private int FaSampChN;
        private double FaSampMin;
        private double FaSampMax;
        private int FaSampN;
        private int ExpSampOn;
        private DateTime ExpSampT0;
        private double ExpSampSec;
        private double ExpSampGas;
        private readonly List<double> ExpSampFa = new List<double>();
        private readonly List<double> ExpSampT = new List<double>();
        private int ExpListBusy;
        private int SplitListBusy;
        private int FaFitListBusy;
        private bool EnMed = true;
        private bool EnKal;
        private bool EnMk;
        private bool EnStd;
        private readonly t_CorrOpt Corr = new t_CorrOpt();
        private readonly LeadLagFilter CorrLl = new LeadLagFilter();
        private int SetPage = -1;
        private double LastCk = 0.01;
        private double LastTk = 0.1;
        private bool BeepOn;
        private int CropIdx = -1;
        private bool PickArm = false;
        private bool CropArm = false;
        private System.Windows.Point CropDown;
        private double BasePa0 = double.NaN;
        private double BasePa1 = double.NaN;
        private double BasePa0s = double.NaN;
        private double BasePa1s = double.NaN;
        private int TrendSeen = -1;
        private int FltSeen = -1;
        private int RelSeen = -1;
        private int RelKindSeen = -2;
        private int RecSeen = -1;
        private int GridPend;
        private int DrawPend;
        private int DrawForce;
        private readonly object LogLock = new object();
        private readonly List<t_LogLn> LogLines = new List<t_LogLn>();
        private int LogHead;
        private int LogShown;
        private int LogFlushOn;
        private int LogKeepMin = 10;
        private const int LogMaxLines = 8000;
        private DateTime NextNoise = DateTime.MinValue;
        private int NoiseSeen = -1;
        private string NoiseKey = "";
        private int NoiseSrcMute;
        private readonly List<string> NoiseSrcPick = new List<string>();
        private string LodText = "";
        private const double LodWinSec = 60.0;
        private const int LodMinN = 60;
        private const double LodMinSpanSec = 30.0;
        private const double LodTempSpan = 0.30;
        private const double LodZeroMean = 0.50;
        private System.Collections.ObjectModel.ObservableCollection<t_RecRow> RecRows;

        private sealed class t_LogLn
        {
            public DateTime T;
            public string S;
        }

        #endregion

        public MainWindow()
        {
            InitializeComponent();
            Loaded += Window_Loaded;
        }

        /* 窗口先显示，再挂图表与子页，避免构造期异常导致进程直接退出。 */
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        Boot();
                        Ready = true;
                    }
                    catch (Exception ex)
                    {
                        try
                        {
                            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"),
                                DateTime.Now + "\r\n" + ex, Encoding.UTF8);
                        }
                        catch
                        {
                        }
                        MessageBox.Show(ex.ToString(), "窗口初始化失败");
                    }
                    break;
            }
        }

        private void Boot()
        {
            Hub.Hub_Init(Log, () => EnMed, () => EnKal, () => EnMk, () => EnStd,
                TempCorrect, OnSample, TryReconnectSingle);
            Hub.Proto.LogMessage += Log;
            Hub.Proto.ConnectionChanged += on => Dispatcher.BeginInvoke(new Action(() => SetConnUi(on)));
            Hub.Sensors.UiRefreshNeeded += () => { UiDirty = true; };
            Hub.Sensors.ConflictDetected += msg => Dispatcher.BeginInvoke(new Action(() => MessageBox.Show(msg, "多传感器冲突")));
            Hub.Alarms.Raised += OnAiAlarm;
            FillCombos();
            LoadPorts();
            try
            {
                TrendLive = new ChartLive(PlotTrend);
                FltLive = new ChartLive(PlotFlt);
                RelLive = new ChartLive(PlotRel, 1);
                SigTime = new ChartLive(PlotSigTime);
                SigFft = new ChartLive(PlotSigFft, 1);
                TrendLive.Ch_AxisName("ppm", "℃");
                FltLive.Ch_AxisName("滤波值", "");
                RelLive.Ch_Xy("温度差 ΔT (℃)", "浓度差 ΔC (ppm)");
                RelLive.Ch_Skin("dt", 2, "#1E88E5");
                RelLive.Ch_Skin("dk", 2, "#8E24AA");
                RelLive.Ch_Skin("mdl", 1, "#E53935");
                SigTime.Ch_AxisName("ppm", "残差 ppm");
                SigTime.Ch_Cap(512);
                SigTime.Ch_Skin("src", 1, "#1E88E5");
                SigTime.Ch_Skin("low", 1, "#2E7D57");
                SigTime.Ch_Skin("hi", 1, "#E53935");
                SigFft.Ch_Xy("频率 Hz", "幅值 ppm");
                SigFft.Ch_Skin("fft", 1, "#5E35B1");
            }
            catch (Exception ex)
            {
                Log("图表初始化: " + ex.Message);
            }
            LoadAppCfg();
            Hub.Sensors.Sns_LoadConfig();
            try
            {
                Pipe = new PipeView();
                TabPipe.Content = Pipe;
            }
            catch (Exception ex)
            {
                Log("链路页初始化: " + ex.Message);
            }
            try
            {
                TecPage = new TecView(Hub, () => CmbPort.Text, Log);
                TabTec.Content = TecPage;
                TecPage.Tec_Load(Hub.Cfg);
            }
            catch (Exception ex)
            {
                Log("TEC页初始化: " + ex.Message);
            }
            try
            {
                CalPage = new CalWizardView(
                    Hub,
                    Log,
                    () => { Tabs.SelectedItem = TabTec; },
                    () => { OpenSet(4); },
                    CalFillPtc,
                    CalFillPoly,
                    CalFillCh);
                TabCal.Content = CalPage;
                CalPage.ConcDo = Cal_Conc;
            }
            catch (Exception ex)
            {
                Log("标定向导初始化: " + ex.Message);
            }
            try
            {
                FacPage = new FactoryInspectView(Hub, Log);
                TabFac.Content = FacPage;
            }
            catch (Exception ex)
            {
                Log("出厂检验页初始化: " + ex.Message);
            }
            LoadAiCfg();
            SyncMonOpt();
            UiTimer.Interval = TimeSpan.FromMilliseconds(ModbusRegisterMap.UiRefreshMs);
            UiTimer.Tick += UiTick;
            UiTimer.Start();
            SetConnUi(false);
            RefreshStatus();
            ApplyMode(0, false);
            WindowState = WindowState.Normal;
            Activate();
            Topmost = true;
            Topmost = false;
        }

        #region 连接

        private void FillCombos()
        {
            CmbBaud.ItemsSource = new[] { "9600", "19200", "38400", "57600", "115200" };
            CmbBaud.SelectedItem = "115200";
            CmbParity.ItemsSource = new[] { "None", "Odd", "Even" };
            CmbParity.SelectedItem = "None";
            CmbDataBits.ItemsSource = new[] { "8", "7" };
            CmbDataBits.SelectedItem = "8";
            CmbStopBits.ItemsSource = new[] { "One", "Two" };
            CmbStopBits.SelectedItem = "One";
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

        private void BtnRefreshPorts_Click(object sender, RoutedEventArgs e) { LoadPorts(); }

        private void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (Hub.Proto.IsConnected)
            {
                WantSingle = false;
                LinkWatch.Lw_Reset(Hub.SingleWatch);
                Hub.Monitor.Mon_Stop();
                Hub.Proto.Disconnect();
                Hub.Ports.Release(SingleHeldPort, t_PortOwner.Single);
                SingleHeldPort = "";
                SetConnUi(false);
                Hub.Hub_RecOp("断开", "单传感器", CurTab());
            }
            else
            {
                string port = CmbPort.Text;
                if (string.IsNullOrWhiteSpace(port))
                {
                    MessageBox.Show("请选择有效的串口");
                    return;
                }
                if (Hub.Tec.IsConnected && string.Equals(port, Hub.Tec.PortName, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("该口已被 TEC 占用，请换探头串口", "串口占用");
                    return;
                }
                string reason;
                if (!Hub.Ports.TryAcquire(port, t_PortOwner.Single, out reason))
                {
                    MessageBox.Show(reason, "串口占用");
                    return;
                }
                int baud = ParseInt(CmbBaud.Text, 115200);
                Parity par = ParseEnum(CmbParity.Text, Parity.None);
                int bits = ParseInt(CmbDataBits.Text, 8);
                StopBits stop = ParseEnum(CmbStopBits.Text, StopBits.One);
                int slave = ParseInt(TxtSlave.Text, 248);
                if (Hub.Proto.Connect(port, baud, par, bits, stop, slave))
                {
                    SingleHeldPort = port;
                    WantSingle = true;
                    SavedPort = port;
                    SavedBaud = baud;
                    SavedParity = par;
                    SavedDataBits = bits;
                    SavedStopBits = stop;
                    SavedSlave = slave;
                    LinkWatch.Lw_NoteOk(Hub.SingleWatch);
                    SetConnUi(true);
                    SaveAppCfg();
                    TryBootT0();
                    Hub.Hub_RecOp("连接", "单传感器 " + port + " @" + slave, CurTab());
                }
                else
                {
                    Hub.Ports.Release(port, t_PortOwner.Single);
                }
            }
            RefreshStatus();
        }

        private bool TryReconnectSingle()
        {
            bool ok = false;
            if (!WantSingle || !LinkWatch.Lw_CanRetry(Hub.SingleWatch)) { return ok; }
            LinkWatch.Lw_BeginRetry(Hub.SingleWatch);
            string reason;
            if (!Hub.Ports.TryAcquire(SavedPort, t_PortOwner.Single, out reason))
            {
                LinkWatch.Lw_NoteRetryFail(Hub.SingleWatch);
                return ok;
            }
            ok = Hub.Proto.Connect(SavedPort, SavedBaud, SavedParity, SavedDataBits, SavedStopBits, SavedSlave);
            if (ok)
            {
                SingleHeldPort = SavedPort;
                LinkWatch.Lw_NoteRetryOk(Hub.SingleWatch);
                Dispatcher.BeginInvoke(new Action(() => { SetConnUi(true); RefreshStatus(); TryBootT0(); }));
            }
            else
            {
                LinkWatch.Lw_NoteRetryFail(Hub.SingleWatch);
            }
            return ok;
        }

        private void SetConnUi(bool on)
        {
            BtnConnect.Content = on ? "断开连接" : "连接";
            LblConn.Text = on ? "● 已连接" : "○ 未连接";
            LblConn.Foreground = on ? new SolidColorBrush(Color.FromRgb(46, 125, 87)) : new SolidColorBrush(Color.FromRgb(196, 58, 52));
            LblConnBig.Text = on ? "已连接" : "未连接";
            LblConnBig.Foreground = LblConn.Foreground;
            BtnStartMon.IsEnabled = on;
            BtnStopMon.IsEnabled = on && Hub.Monitor.Mon_IsRunning;
            switch (on ? 1 : 0)
            {
                case 0:
                    Hub.State.RegMiss.Clear();
                    WipeWu();
                    break;
                default:
                    break;
            }
        }

        private async void BtnScan_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Hub.Proto.IsConnected)
                {
                    Tip("请先连接串口");
                    return;
                }
                int? found = await Task.Run(() => Hub.Proto.ScanDeviceAddress());
                if (found.HasValue)
                {
                    TxtSlave.Text = found.Value.ToString(CultureInfo.InvariantCulture);
                    Hub.Proto.SetSlaveId(found.Value);
                    SavedSlave = found.Value;
                    TxtRegAdr.Text = TxtSlave.Text;
                    Tip("找到地址 " + found.Value);
                }
                else
                {
                    Tip("未扫描到设备");
                }
            }
            catch (Exception ex)
            {
                Tip("扫描失败: " + ex.Message);
            }
        }

        private void BtnAdrRead_Click(object sender, RoutedEventArgs e)
        {
            ushort v;
            switch (NeedLink() ? 1 : 0)
            {
                case 1:
                    v = ReadU16(ModbusRegisterMap.AdrAddr);
                    ApplyAdr(v);
                    Tip("探头地址 " + v.ToString(CultureInfo.InvariantCulture));
                    Hub.Hub_RecOp("读地址", v.ToString(CultureInfo.InvariantCulture), CurTab());
                    break;
                default:
                    break;
            }
        }

        private void BtnAdrWrite_Click(object sender, RoutedEventArgs e)
        {
            switch (NeedLink() ? 1 : 0)
            {
                case 1:
                    AskAdrWrite();
                    break;
                default:
                    break;
            }
        }

        private void AskAdrWrite()
        {
            ushort adr;
            MessageBoxResult ask;
            adr = ProbeReg.Pr_ClampAdr(ParseInt(TxtSlave.Text, 248));
            ask = MessageBox.Show(
                "把探头地址写成 " + adr.ToString(CultureInfo.InvariantCulture) + " ？掉电保存，之后用新地址通信。",
                "写设备地址",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            switch (ask == MessageBoxResult.Yes ? 1 : 0)
            {
                case 1:
                    PutAdr(adr);
                    break;
                default:
                    break;
            }
        }

        private void PutAdr(ushort adr)
        {
            int ok;
            ok = PutReg(new t_RegW
            {
                Addr = ModbusRegisterMap.AdrAddr,
                Val = adr,
                Name = "从站"
            });
            switch (ok)
            {
                case 1:
                    ApplyAdr(adr);
                    SaveAppCfg();
                    Tip("已写入探头地址 " + adr.ToString(CultureInfo.InvariantCulture));
                    break;
                default:
                    Tip("写地址失败");
                    break;
            }
        }

        private void ApplyAdr(ushort adr)
        {
            TxtSlave.Text = adr.ToString(CultureInfo.InvariantCulture);
            TxtRegAdr.Text = TxtSlave.Text;
            SavedSlave = adr;
            Hub.Proto.SetSlaveId(adr);
        }

        #endregion

        #region 读写与监控

        private void BtnReadConc_Click(object sender, RoutedEventArgs e) { ReadConc(); }
        private void BtnReadTemp_Click(object sender, RoutedEventArgs e) { ReadTemp(); }
        private void BtnReadZero_Click(object sender, RoutedEventArgs e) { ReadZero(); }
        private void BtnReadFull_Click(object sender, RoutedEventArgs e) { ReadFull(); }

        private void ReadConc()
        {
            short cr;
            double v;
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    cr = Hub.Proto.ReadRawAt(ModbusRegisterMap.ConcAddr);
                    v = cr * Hub.Proto.ConcK;
                    FillConcUi(v, cr);
                    PushManual(v, Hub.State.Monitor.LastTemperature, cr, Hub.State.Monitor.PendingTempRaw);
                    PaintCorrBox(v, Hub.State.Monitor.LastTemperature);
                    TryReadPtcNow();
                    break;
                default:
                    break;
            }
        }

        private void ReadTemp()
        {
            short tr;
            double v;
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    tr = Hub.Proto.ReadRawAt(ModbusRegisterMap.TempAddr);
                    v = tr * Hub.Proto.TempK;
                    FillTempUi(v, tr);
                    Hub.State.Monitor.LastTemperature = v;
                    Hub.State.Monitor.PendingTempRaw = tr;
                    TryReadPtcNow();
                    switch ((Corr.Src == TempCorr.SrcBoot) && !Corr.Caught ? 1 : 0)
                    {
                        case 1:
                            CatchT0(TempCorr.SrcBoot, v);
                            Log("基准温度已用开机温度 " + v.ToString("F2"));
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private void TryReadPtcNow()
        {
            short raw;
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    try
                    {
                        raw = Hub.Proto.ReadRawAt(ModbusRegisterMap.PtcAddr);
                        Hub.State.Monitor.PendingPtcRaw = raw;
                        Hub.State.Monitor.HasPendingPtc = true;
                        FillPtcUi(raw);
                    }
                    catch (Exception ex)
                    {
                        Log("读 PTC 00D0 失败: " + ex.Message);
                    }
                    break;
                default:
                    break;
            }
        }

        private void ReadZero()
        {
            if (!Hub.Proto.IsConnected) { return; }
            var z = Hub.Proto.ReadZeroPointIntensity();
            TxtZeroDec.Text = z.rawValue.ToString(CultureInfo.InvariantCulture);
            TxtZeroHex.Text = z.hexValue;
        }

        private void ReadFull()
        {
            if (!Hub.Proto.IsConnected) { return; }
            var z = Hub.Proto.ReadFullScaleIntensity();
            TxtFullDec.Text = z.rawValue.ToString(CultureInfo.InvariantCulture);
            TxtFullHex.Text = z.hexValue;
        }

        private void BtnCalZero_Click(object sender, RoutedEventArgs e)
        {
            if (!Hub.Proto.IsConnected) { return; }
            if (MessageBox.Show("确认零点校准？", "校准", MessageBoxButton.YesNo) != MessageBoxResult.Yes) { return; }
            bool ok = Hub.Proto.CalibrateZeroPoint();
            MessageBox.Show(ok ? "成功" : "失败");
            Hub.Hub_RecOp("校准", "零点 " + (ok ? "OK" : "失败"), CurTab());
            switch (ok ? 1 : 0)
            {
                case 1:
                    ReadZero();
                    GrabZeroT();
                    break;
                default:
                    break;
            }
        }

        private void BtnCalFull_Click(object sender, RoutedEventArgs e)
        {
            if (!Hub.Proto.IsConnected) { return; }
            double ppm = ParseDouble(TxtCalGas.Text, 50);
            if (MessageBox.Show("确认满量程校准 标气=" + ppm + " ?", "校准", MessageBoxButton.YesNo) != MessageBoxResult.Yes) { return; }
            bool ok = Hub.Proto.CalibrateFullScale(ppm);
            MessageBox.Show(ok ? "成功" : "失败");
            Hub.Hub_RecOp("校准", "满量程 " + ppm, CurTab());
            if (ok) { ReadFull(); }
        }

        private void BtnWriteFull_Click(object sender, RoutedEventArgs e)
        {
            int gain;
            switch (Hub.Proto.IsConnected ? 0 : 1)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (int.TryParse((TxtFullDec.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out gain) ? 0 : 1)
            {
                case 1:
                    MessageBox.Show("增益请填 0～65535 的整数");
                    return;
                default:
                    break;
            }
            switch ((gain < 0) || (gain > 65535) ? 1 : 0)
            {
                case 1:
                    MessageBox.Show("增益请填 0～65535 的整数");
                    return;
                default:
                    break;
            }
            switch (MessageBox.Show("把增益 " + gain.ToString(CultureInfo.InvariantCulture) + " 写入 0054？", "满量程", MessageBoxButton.YesNo) == MessageBoxResult.Yes ? 0 : 1)
            {
                case 1:
                    return;
                default:
                    break;
            }
            try
            {
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.FullAddr, (ushort)gain);
                Hub.Hub_RecOp("校准", "写入0054=" + gain.ToString(CultureInfo.InvariantCulture), CurTab());
                ReadFull();
                MessageBox.Show("成功");
            }
            catch (Exception ex)
            {
                MessageBox.Show("失败: " + ex.Message);
            }
        }

        private void BtnStartMon_Click(object sender, RoutedEventArgs e)
        {
            SyncMonOpt();
            switch (Corr.Src)
            {
                case TempCorr.SrcBoot:
                    Corr.Caught = false;
                    break;
                default:
                    break;
            }
            Hub.Monitor.Mon_Start(ParseInt(TxtInterval.Text, 500));
            switch (Hub.Monitor.Mon_IsRunning ? 1 : 0)
            {
                case 0:
                    Tip("请先连接串口");
                    break;
                default:
                    WipeWu();
                    BtnStopMon.IsEnabled = true;
                    Hub.Hub_RecOp("监控", "开始", CurTab());
                    RefreshStatus();
                    break;
            }
        }

        private void BtnStopMon_Click(object sender, RoutedEventArgs e)
        {
            Hub.Monitor.Mon_Stop();
            BtnStopMon.IsEnabled = false;
            Hub.Hub_RecOp("监控", "停止", CurTab());
            RefreshStatus();
        }

        /* 后台线程禁止碰 WPF 控件，只写脏标记与落盘。 */
        private void OnSample(double c, double t)
        {
            Hub.Sess.Log_Samp("单传感器", "conc", c, t, "");
            Hub.Alarms.Alm_Feed("单传感器", c, AbnTh, BeepOn);
            UiDirty = true;
        }

        private void PushManual(double c, double t, short cr, short tr)
        {
            DateTime now;
            now = DateTime.Now;
            lock (Hub.State.DataLock)
            {
                t_MonitorBuf m = Hub.State.Monitor;
                m.TimeStamps.Add(now);
                m.Concentration.Add(c);
                m.Temperature.Add(t);
                m.CorrectedConc.Add(TempCorrect(c, t));
                m.ConcRaw.Add(cr);
                m.TempRaw.Add(tr);
                m.Pa0.Add(double.NaN);
                m.Pa1.Add(double.NaN);
                m.Ratio.Add(double.NaN);
                m.Fa.Add(double.NaN);
                m.FaC.Add(double.NaN);
                m.FwFa.Add(double.NaN);
                m.FwFa0.Add(double.NaN);
                m.SegSide.Add(double.NaN);
                m.PendingConc = c;
                m.PendingTemp = t;
                m.PendingConcRaw = cr;
                m.PendingTempRaw = tr;
                m.HasPendingSample = true;
            }
            Hub.Filter.Flt_Process(c, EnMed, EnKal, EnMk, EnStd, now);
            UiDirty = true;
        }

        /* 温度修正只读缓存字段，监控线程可安全调用（已持 DataLock）。 */
        private double TempCorrect(double c, double t)
        {
            t_MonitorBuf m;
            int n;
            BootCatch(t);
            m = Hub.State.Monitor;
            n = m.TimeStamps.Count;
            return CorrAt(c, TakeLlT(t, DtAt(m, n - 1)));
        }

        private void BootCatch(double t)
        {
            switch ((Corr.Src == TempCorr.SrcBoot) && !Corr.Caught ? 1 : 0)
            {
                case 1:
                    CatchT0(TempCorr.SrcBoot, t);
                    break;
                default:
                    break;
            }
        }

        private double CorrAt(double c, double t)
        {
            double r;
            r = c;
            switch (Corr.En ? 1 : 0)
            {
                case 1:
                    r = TempCorr.Apply(Corr.Mode, c, t, Corr.RefT, Corr.K1, Corr.K2);
                    break;
                default:
                    break;
            }
            return r;
        }

        private static double ClampLlDt(double dt)
        {
            double r;
            r = dt;
            r = (r < 0.02) ? 0.02 : r;
            r = (r > 5.0) ? 5.0 : r;
            return r;
        }

        private static double DtAt(t_MonitorBuf m, int i)
        {
            double dt;
            dt = 0.2;
            switch ((m != null) && (i > 0) && (m.TimeStamps.Count > i) ? 1 : 0)
            {
                case 1:
                    dt = ClampLlDt((m.TimeStamps[i] - m.TimeStamps[i - 1]).TotalSeconds);
                    break;
                default:
                    break;
            }
            return dt;
        }

        /* LlEn 时推进滤波器；Rebuild 前须 Reset。调用方持 DataLock。 */
        private double TakeLlT(double t, double dt)
        {
            double y;
            y = t;
            switch (Corr.LlEn ? 1 : 0)
            {
                case 1:
                    CorrLl.TauZSec = (Corr.LlTauZ < 0.0) ? 0.0 : Corr.LlTauZ;
                    CorrLl.TauPSec = (Corr.LlTauP < 0.0) ? 0.0 : Corr.LlTauP;
                    y = CorrLl.Step(t, dt);
                    break;
                default:
                    break;
            }
            return y;
        }

        private void SyncMonOpt()
        {
            int mode;
            int src;
            double k1;
            double k2;
            double t0;
            double tz;
            double tp;
            bool en;
            bool ll;
            SyncFltChk();
            AbnTh = ParseDouble(TxtAbn.Text, 50);
            BeepOn = false;
            Hub.Proto.SetUnit(ParseDouble(TxtConcK.Text, 0.01), ParseDouble(TxtTempK.Text, 0.1));
            ApplyUnit();
            en = ChkTempCorr.IsChecked == true;
            ll = ChkCorrLl.IsChecked == true;
            FlushT0();
            mode = ClampIdx(CmbCorrMode.SelectedIndex, 2);
            src = CmbT0Src.SelectedIndex;
            src = (src < 0) ? TempCorr.SrcBoot : src;
            TakeModeK(mode, out k1, out k2);
            t0 = (src == TempCorr.SrcHand) ? ParseDouble(TxtRefT.Text, Corr.RefT) : Corr.RefT;
            tz = ParseDouble(TxtLlTz.Text, Corr.LlTauZ);
            tp = ParseDouble(TxtLlTp.Text, Corr.LlTauP);
            tz = (tz < 0.0) ? 0.0 : tz;
            tp = (tp < 0.0) ? 0.0 : tp;
            TxtRefT.IsReadOnly = (src != TempCorr.SrcHand);
            NoteSrcChg(src);
            switch (DiffCorr(en, mode, src, t0, k1, k2, ll, tz, tp))
            {
                case 0:
                    break;
                default:
                    Corr.NeedRebuild = true;
                    break;
            }
            Corr.En = en;
            Corr.Mode = mode;
            Corr.Src = src;
            Corr.RefT = t0;
            Corr.K1 = k1;
            Corr.K2 = k2;
            Corr.LlEn = ll;
            Corr.LlTauZ = tz;
            Corr.LlTauP = tp;
            Hub.State.Chart.EnableTempCorrection = en;
            Hub.State.Chart.RefTemperature = t0;
            Hub.State.Chart.TempCoefficient = k1;
            Hub.State.Chart.TempCoefficient2 = k2;
            Hub.State.Chart.TempCorrMode = mode;
            Hub.State.Chart.TempCorrSrc = src;
        }

        private void ApplyUnit()
        {
            double ck;
            double tk;
            int chg;
            ck = Hub.Proto.ConcK;
            tk = Hub.Proto.TempK;
            chg = ((Math.Abs(ck - LastCk) > 1e-12) || (Math.Abs(tk - LastTk) > 1e-12)) ? 1 : 0;
            switch (chg)
            {
                case 1:
                    RescaleBuf(ck, tk);
                    LastCk = ck;
                    LastTk = tk;
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void BtnConcK001_Click(object sender, RoutedEventArgs e)
        {
            TxtConcK.Text = "0.01";
        }

        private void BtnConcK01_Click(object sender, RoutedEventArgs e)
        {
            TxtConcK.Text = "0.1";
        }

        private void BtnTempK01_Click(object sender, RoutedEventArgs e)
        {
            TxtTempK.Text = "0.1";
        }

        private bool FltPanelOn()
        {
            bool on;
            on = (SetPage == 3) && (BoxSet.Visibility == Visibility.Visible);
            return on;
        }

        private void SyncFltChk()
        {
            switch (FltPanelOn() ? 1 : 0)
            {
                case 1:
                    EnMed = ChkFltMed.IsChecked == true;
                    EnKal = ChkFltKal.IsChecked == true;
                    EnMk = ChkFltMk.IsChecked == true;
                    EnStd = ChkFltStd.IsChecked == true;
                    ChkMed.IsChecked = EnMed;
                    ChkKal.IsChecked = EnKal;
                    ChkMk.IsChecked = EnMk;
                    ChkStd.IsChecked = EnStd;
                    break;
                default:
                    EnMed = ChkMed.IsChecked == true;
                    EnKal = ChkKal.IsChecked == true;
                    EnMk = ChkMk.IsChecked == true;
                    EnStd = ChkStd.IsChecked == true;
                    ChkFltMed.IsChecked = EnMed;
                    ChkFltKal.IsChecked = EnKal;
                    ChkFltMk.IsChecked = EnMk;
                    ChkFltStd.IsChecked = EnStd;
                    break;
            }
        }

        private t_FltPar TakeFltPar()
        {
            t_FltPar p;
            p = new t_FltPar();
            p.EnMed = EnMed;
            p.EnKal = EnKal;
            p.EnMk = EnMk;
            p.EnStd = EnStd;
            switch (FltPanelOn() ? 1 : 0)
            {
                case 1:
                    p.MedWin = ParseInt(TxtFltMedWin.Text, 3);
                    p.Alpha = ParseDouble(TxtFltAlpha.Text, 0.2);
                    p.Kq = ParseDouble(TxtFltQ.Text, 1e-4);
                    p.Kr = ParseDouble(TxtFltR.Text, 0.06);
                    p.MkWin = ParseInt(TxtFltMkWin.Text, 3);
                    p.MkQ = ParseDouble(TxtFltMkQ.Text, 1e-4);
                    p.MkR = ParseDouble(TxtFltMkR.Text, 0.1);
                    p.StdWin = ParseInt(TxtFltStdWin.Text, 7);
                    p.StdA = ParseDouble(TxtFltStdA.Text, 0.70);
                    p.StdThr = ParseDouble(TxtFltStdThr.Text, 0.5);
                    p.StdN = ParseInt(TxtFltStdN.Text, 3);
                    break;
                default:
                    p.MedWin = ParseInt(TxtMedWin.Text, 3);
                    p.Alpha = ParseDouble(TxtAlpha.Text, 0.2);
                    p.Kq = ParseDouble(TxtQ.Text, 1e-4);
                    p.Kr = ParseDouble(TxtR.Text, 0.06);
                    p.MkWin = ParseInt(TxtMkWin.Text, 3);
                    p.MkQ = ParseDouble(TxtMkQ.Text, 1e-4);
                    p.MkR = ParseDouble(TxtMkR.Text, 0.1);
                    p.StdWin = ParseInt(TxtStdWin.Text, 7);
                    p.StdA = ParseDouble(TxtStdA.Text, 0.70);
                    p.StdThr = ParseDouble(TxtStdThr.Text, 0.5);
                    p.StdN = ParseInt(TxtStdN.Text, 3);
                    break;
            }
            return p;
        }

        private void CopyFltTxt(int dir)
        {
            switch (dir)
            {
                case 1:
                    TxtMedWin.Text = TxtFltMedWin.Text;
                    TxtAlpha.Text = TxtFltAlpha.Text;
                    TxtQ.Text = TxtFltQ.Text;
                    TxtR.Text = TxtFltR.Text;
                    TxtMkWin.Text = TxtFltMkWin.Text;
                    TxtMkQ.Text = TxtFltMkQ.Text;
                    TxtMkR.Text = TxtFltMkR.Text;
                    TxtStdWin.Text = TxtFltStdWin.Text;
                    TxtStdA.Text = TxtFltStdA.Text;
                    TxtStdThr.Text = TxtFltStdThr.Text;
                    TxtStdN.Text = TxtFltStdN.Text;
                    break;
                default:
                    TxtFltMedWin.Text = TxtMedWin.Text;
                    TxtFltAlpha.Text = TxtAlpha.Text;
                    TxtFltQ.Text = TxtQ.Text;
                    TxtFltR.Text = TxtR.Text;
                    TxtFltMkWin.Text = TxtMkWin.Text;
                    TxtFltMkQ.Text = TxtMkQ.Text;
                    TxtFltMkR.Text = TxtMkR.Text;
                    TxtFltStdWin.Text = TxtStdWin.Text;
                    TxtFltStdA.Text = TxtStdA.Text;
                    TxtFltStdThr.Text = TxtStdThr.Text;
                    TxtFltStdN.Text = TxtStdN.Text;
                    break;
            }
        }

        private void TakeModeK(int mode, out double k1, out double k2)
        {
            switch (mode == Corr.Mode ? 1 : 0)
            {
                case 0:
                    SaveModeK(Corr.Mode, Corr.K1, Corr.K2);
                    PullModeK(mode);
                    k1 = Corr.K1s[mode];
                    k2 = Corr.K2s[mode];
                    break;
                default:
                    k1 = ParseDouble(TxtCoeff.Text, Corr.K1);
                    k2 = ParseDouble(TxtCoeff2.Text, Corr.K2);
                    SaveModeK(mode, k1, k2);
                    break;
            }
        }

        private void SaveModeK(int mode, double k1, double k2)
        {
            int i;
            i = ClampIdx(mode, 2);
            Corr.K1s[i] = k1;
            Corr.K2s[i] = k2;
        }

        private void PullModeK(int mode)
        {
            int i;
            i = ClampIdx(mode, 2);
            TxtCoeff.Text = Corr.K1s[i].ToString("G5", CultureInfo.InvariantCulture);
            TxtCoeff2.Text = Corr.K2s[i].ToString("G5", CultureInfo.InvariantCulture);
        }

        private void FlushT0()
        {
            switch (Corr.DirtyUi ? 1 : 0)
            {
                case 1:
                    TxtRefT.Text = Corr.RefT.ToString("F2", CultureInfo.InvariantCulture);
                    switch (CmbT0Src.SelectedIndex == Corr.Src ? 1 : 0)
                    {
                        case 0:
                            CmbT0Src.SelectedIndex = Corr.Src;
                            break;
                        default:
                            break;
                    }
                    Corr.DirtyUi = false;
                    break;
                default:
                    break;
            }
        }

        private void NoteSrcChg(int src)
        {
            switch ((src == Corr.Src) ? 1 : 0)
            {
                case 0:
                    switch (src)
                    {
                        case TempCorr.SrcBoot:
                            Corr.Caught = false;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private int DiffCorr(bool en, int mode, int src, double t0, double k1, double k2,
            bool ll, double tz, double tp)
        {
            int d;
            d = 0;
            d |= (en == Corr.En) ? 0 : 1;
            d |= (mode == Corr.Mode) ? 0 : 1;
            d |= (src == Corr.Src) ? 0 : 1;
            d |= (Math.Abs(t0 - Corr.RefT) < 1.0e-9) ? 0 : 1;
            d |= (Math.Abs(k1 - Corr.K1) < 1.0e-12) ? 0 : 1;
            d |= (Math.Abs(k2 - Corr.K2) < 1.0e-12) ? 0 : 1;
            d |= (ll == Corr.LlEn) ? 0 : 1;
            d |= (Math.Abs(tz - Corr.LlTauZ) < 1.0e-12) ? 0 : 1;
            d |= (Math.Abs(tp - Corr.LlTauP) < 1.0e-12) ? 0 : 1;
            return d;
        }

        private void CatchT0(int src, double t)
        {
            Corr.RefT = t;
            Corr.Src = src;
            Corr.Caught = true;
            Corr.DirtyUi = true;
            Corr.NeedRebuild = true;
        }

        private void TryBootT0()
        {
            double t;
            switch ((Corr.Src == TempCorr.SrcBoot) && Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    try
                    {
                        t = Hub.Proto.ReadTemperature();
                        CatchT0(TempCorr.SrcBoot, t);
                        Hub.State.Monitor.LastTemperature = t;
                        Log("基准温度已用开机温度 " + t.ToString("F2"));
                    }
                    catch
                    {
                        Corr.Caught = false;
                    }
                    break;
                default:
                    break;
            }
        }

        private void GrabZeroT()
        {
            double t;
            t = Hub.State.Monitor.LastTemperature;
            try
            {
                t = Hub.Proto.ReadTemperature();
                Hub.State.Monitor.LastTemperature = t;
            }
            catch
            {
            }
            CatchT0(TempCorr.SrcZero, t);
            Log("基准温度已用零点温度 " + t.ToString("F2") + "℃");
        }

        private void RebuildCorr()
        {
            t_MonitorBuf m;
            int i;
            int n;
            double tll;
            lock (Hub.State.DataLock)
            {
                m = Hub.State.Monitor;
                n = m.Concentration.Count;
                if (m.Temperature.Count < n) { n = m.Temperature.Count; }
                if (m.CorrectedConc.Count < n) { n = m.CorrectedConc.Count; }
                CorrLl.Reset();
                for (i = 0; i < n; i++)
                {
                    tll = TakeLlT(m.Temperature[i], DtAt(m, i));
                    m.CorrectedConc[i] = CorrAt(m.Concentration[i], tll);
                }
            }
        }

        private void RescaleBuf(double ck, double tk)
        {
            t_MonitorBuf m;
            int n;
            int i;
            int wipe;
            wipe = 0;
            lock (Hub.State.DataLock)
            {
                m = Hub.State.Monitor;
                n = Min3(m.ConcRaw.Count, m.TempRaw.Count, m.Concentration.Count);
                n = Min3(n, m.Temperature.Count, m.CorrectedConc.Count);
                n = Min3(n, m.TimeStamps.Count, n);
                switch ((n > 0) ? 1 : 0)
                {
                    case 1:
                        CorrLl.Reset();
                        for (i = 0; i < n; i++)
                        {
                            m.Concentration[i] = m.ConcRaw[i] * ck;
                            m.Temperature[i] = m.TempRaw[i] * tk;
                            m.CorrectedConc[i] = CorrAt(m.Concentration[i],
                                TakeLlT(m.Temperature[i], DtAt(m, i)));
                        }
                        Hub.Filter.Flt_Replay(TakeFltPar(), m.Concentration, m.TimeStamps, n);
                        m.ChartSyncedCount = 0;
                        break;
                    default:
                        wipe = (m.Concentration.Count > 0) ? 1 : 0;
                        switch (wipe)
                        {
                            case 1:
                                m.Clear();
                                Hub.State.Filter.Clear();
                                break;
                            default:
                                break;
                        }
                        break;
                }
            }
            switch (wipe)
            {
                case 1:
                    switch (TrendLive != null ? 1 : 0)
                    {
                        case 1:
                            TrendLive.Ch_Reset();
                            break;
                        default:
                            break;
                    }
                    switch (FltLive != null ? 1 : 0)
                    {
                        case 1:
                            FltLive.Ch_Reset();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private static int Min3(int a, int b, int c)
        {
            int n;
            n = a;
            n = (b < n) ? b : n;
            n = (c < n) ? c : n;
            return n;
        }

        private void BtnCorrFit_Click(object sender, RoutedEventArgs e)
        {
            t_FitAns ans;
            double[] c;
            double[] t;
            int n;
            int i;
            t_MonitorBuf m;
            SyncMonOpt();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = m.Concentration.Count;
                if (m.Temperature.Count < n) { n = m.Temperature.Count; }
                c = new double[n];
                t = new double[n];
                for (i = 0; i < n; i++)
                {
                    c[i] = m.Concentration[i];
                    t[i] = m.Temperature[i];
                }
            }
            ans = TempCorr.Fit(Corr.Mode, Corr.RefT, c, t, n);
            switch (ans.Ok)
            {
                case 1:
                    PushCorrHist("拟合前");
                    TxtCoeff.Text = ans.K1.ToString("G5", CultureInfo.InvariantCulture);
                    switch (Corr.Mode)
                    {
                        case TempCorr.ModeLin:
                            break;
                        default:
                            TxtCoeff2.Text = ans.K2.ToString("G5", CultureInfo.InvariantCulture);
                            break;
                    }
                    SaveModeK(Corr.Mode, ParseDouble(TxtCoeff.Text, ans.K1),
                        ParseDouble(TxtCoeff2.Text, Corr.K2));
                    ChkTempCorr.IsChecked = true;
                    LblCorrFit.Text = ans.Msg;
                    Log("温补拟合 " + ans.Msg);
                    Corr.NeedRebuild = true;
                    break;
                default:
                    LblCorrFit.Text = ans.Msg;
                    Tip(ans.Msg);
                    break;
            }
        }

        private void BtnCorrLlAuto_Click(object sender, RoutedEventArgs e)
        {
            t_LlFitAns ans;
            double[] c;
            double[] t;
            double[] dt;
            int n;
            int i;
            t_MonitorBuf m;
            SyncMonOpt();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = m.Concentration.Count;
                if (m.Temperature.Count < n) { n = m.Temperature.Count; }
                if (m.TimeStamps.Count < n) { n = m.TimeStamps.Count; }
                c = new double[n];
                t = new double[n];
                dt = new double[n];
                for (i = 0; i < n; i++)
                {
                    c[i] = m.Concentration[i];
                    t[i] = m.Temperature[i];
                    dt[i] = DtAt(m, i);
                }
            }
            ans = LeadLagFit.FitFlatConc(c, t, dt, n, Corr.Mode, Corr.K1, Corr.K2, Corr.RefT);
            switch (ans.Ok)
            {
                case 1:
                    PushCorrHist("自动τ前");
                    TxtLlTz.Text = ans.TauZ.ToString("0.###", CultureInfo.InvariantCulture);
                    TxtLlTp.Text = ans.TauP.ToString("0.###", CultureInfo.InvariantCulture);
                    ChkTempCorr.IsChecked = true;
                    ChkCorrLl.IsChecked = true;
                    Corr.LlTauZ = ans.TauZ;
                    Corr.LlTauP = ans.TauP;
                    Corr.LlEn = true;
                    LblCorrFit.Text = ans.Msg;
                    Log("温补 " + ans.Msg);
                    Hub.Hub_RecOp("温补", ans.Msg, CurTab());
                    Corr.NeedRebuild = true;
                    UiDirty = true;
                    break;
                default:
                    LblCorrFit.Text = ans.Msg;
                    Tip(ans.Msg);
                    break;
            }
        }

        private void BtnCorrLlReset_Click(object sender, RoutedEventArgs e)
        {
            PushCorrHist("复位τ前");
            lock (Hub.State.DataLock)
            {
                CorrLl.Reset();
            }
            TxtLlTz.Text = "5";
            TxtLlTp.Text = "2";
            Corr.LlTauZ = 5.0;
            Corr.LlTauP = 2.0;
            Corr.NeedRebuild = true;
            LblCorrFit.Text = "时间滞后已复位 τz=5s τp=2s";
            Log("时间滞后滤波器已复位");
            Hub.Hub_RecOp("温补", "复位τ", CurTab());
            UiDirty = true;
        }

        private void BtnCorrHistSave_Click(object sender, RoutedEventArgs e)
        {
            SyncMonOpt();
            PushCorrHist("手动保存");
            LblCorrFit.Text = ((Hub.Cfg.CorrHist != null) && (Hub.Cfg.CorrHist.Count > 0))
                ? ("已保存 " + Hub.Cfg.CorrHist[0].Line()) : "已保存";
        }

        private void BtnCorrHistUndo_Click(object sender, RoutedEventArgs e)
        {
            EnsureCorrHist();
            switch (Hub.Cfg.CorrHist.Count > 0 ? 1 : 0)
            {
                case 1:
                    ApplyCorrSnap(Hub.Cfg.CorrHist[0]);
                    break;
                default:
                    Tip("还没有温度补偿历史");
                    break;
            }
        }

        private void BtnCorrHistLoad_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_CorrSnap s;
            it = CmbCorrHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_CorrSnap) : null;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在历史里选一项");
                    break;
                default:
                    ApplyCorrSnap(s);
                    break;
            }
        }

        private void EnsureCorrHist()
        {
            switch (Hub.Cfg.CorrHist == null ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.CorrHist = new List<t_CorrSnap>();
                    break;
                default:
                    break;
            }
        }

        private t_CorrSnap TakeCorrSnap(string why)
        {
            t_CorrSnap s;
            s = new t_CorrSnap();
            s.At = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            s.Why = why ?? "";
            s.En = Corr.En;
            s.Mode = Corr.Mode;
            s.Src = Corr.Src;
            s.RefT = Corr.RefT;
            s.K1 = Corr.K1;
            s.K2 = Corr.K2;
            s.K1s = (double[])Corr.K1s.Clone();
            s.K2s = (double[])Corr.K2s.Clone();
            s.LlEn = Corr.LlEn;
            s.LlTauZ = Corr.LlTauZ;
            s.LlTauP = Corr.LlTauP;
            return s;
        }

        private static int SameCorrSnap(t_CorrSnap a, t_CorrSnap b)
        {
            int d;
            d = 1;
            switch ((a == null) || (b == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    d = 0;
                    d |= (a.En == b.En) ? 0 : 1;
                    d |= (a.Mode == b.Mode) ? 0 : 1;
                    d |= (a.Src == b.Src) ? 0 : 1;
                    d |= (Math.Abs(a.RefT - b.RefT) < 1.0e-9) ? 0 : 1;
                    d |= (Math.Abs(a.K1 - b.K1) < 1.0e-12) ? 0 : 1;
                    d |= (Math.Abs(a.K2 - b.K2) < 1.0e-12) ? 0 : 1;
                    d |= (a.LlEn == b.LlEn) ? 0 : 1;
                    d |= (Math.Abs(a.LlTauZ - b.LlTauZ) < 1.0e-12) ? 0 : 1;
                    d |= (Math.Abs(a.LlTauP - b.LlTauP) < 1.0e-12) ? 0 : 1;
                    break;
            }
            return (d == 0) ? 1 : 0;
        }

        private void PushCorrHist(string why)
        {
            t_CorrSnap s;
            EnsureCorrHist();
            s = TakeCorrSnap(why);
            switch ((Hub.Cfg.CorrHist.Count > 0) && (SameCorrSnap(Hub.Cfg.CorrHist[0], s) == 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Hub.Cfg.CorrHist.Insert(0, s);
                    switch (Hub.Cfg.CorrHist.Count > 20 ? 1 : 0)
                    {
                        case 1:
                            Hub.Cfg.CorrHist.RemoveAt(Hub.Cfg.CorrHist.Count - 1);
                            break;
                        default:
                            break;
                    }
                    FillCorrHist();
                    break;
            }
        }

        private void FillCorrHist()
        {
            int i;
            ComboBoxItem it;
            EnsureCorrHist();
            CmbCorrHist.Items.Clear();
            for (i = 0; i < Hub.Cfg.CorrHist.Count; i++)
            {
                it = new ComboBoxItem();
                it.Content = Hub.Cfg.CorrHist[i].Line();
                it.Tag = Hub.Cfg.CorrHist[i];
                CmbCorrHist.Items.Add(it);
            }
            switch (CmbCorrHist.Items.Count > 0 ? 1 : 0)
            {
                case 1:
                    CmbCorrHist.SelectedIndex = 0;
                    break;
                default:
                    break;
            }
        }

        private void ApplyCorrSnap(t_CorrSnap s)
        {
            int i;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((s.K1s != null) && (s.K1s.Length >= 3) ? 1 : 0)
                    {
                        case 1:
                            for (i = 0; i < 3; i++)
                            {
                                Corr.K1s[i] = s.K1s[i];
                            }
                            break;
                        default:
                            break;
                    }
                    switch ((s.K2s != null) && (s.K2s.Length >= 3) ? 1 : 0)
                    {
                        case 1:
                            for (i = 0; i < 3; i++)
                            {
                                Corr.K2s[i] = s.K2s[i];
                            }
                            break;
                        default:
                            break;
                    }
                    CmbCorrMode.SelectedIndex = ClampIdx(s.Mode, 2);
                    CmbT0Src.SelectedIndex = ClampIdx(s.Src, 2);
                    TxtRefT.Text = s.RefT.ToString("F2", CultureInfo.InvariantCulture);
                    TxtCoeff.Text = s.K1.ToString("G5", CultureInfo.InvariantCulture);
                    TxtCoeff2.Text = s.K2.ToString("G5", CultureInfo.InvariantCulture);
                    ChkTempCorr.IsChecked = s.En;
                    ChkCorrLl.IsChecked = s.LlEn;
                    TxtLlTz.Text = s.LlTauZ.ToString("0.###", CultureInfo.InvariantCulture);
                    TxtLlTp.Text = s.LlTauP.ToString("0.###", CultureInfo.InvariantCulture);
                    Corr.En = s.En;
                    Corr.Mode = ClampIdx(s.Mode, 2);
                    Corr.Src = ClampIdx(s.Src, 2);
                    Corr.RefT = s.RefT;
                    Corr.K1 = s.K1;
                    Corr.K2 = s.K2;
                    Corr.LlEn = s.LlEn;
                    Corr.LlTauZ = s.LlTauZ;
                    Corr.LlTauP = s.LlTauP;
                    Corr.NeedRebuild = true;
                    Corr.DirtyUi = true;
                    FlushT0();
                    LblCorrFit.Text = "已恢复 " + s.Line();
                    Log("温度补偿已恢复 " + s.Line());
                    Hub.Hub_RecOp("温补", "恢复 " + s.Why, CurTab());
                    UiDirty = true;
                    break;
            }
        }

        #endregion

        #region UI 刷新

        private void UiTick(object sender, EventArgs e)
        {
            string tab;
            t_MonitorBuf m;
            int dirty;
            if (!Ready)
            {
                return;
            }
            SyncMonOpt();
            SyncFaParm();
            SyncChParm();
            AccFaFitSamp();
            AccFaExpSamp();
            m = Hub.State.Monitor;
            switch (Corr.NeedRebuild ? 1 : 0)
            {
                case 1:
                    RebuildCorr();
                    Corr.NeedRebuild = false;
                    UiDirty = true;
                    PaintCorrBox(m.PendingConc, m.PendingTemp);
                    break;
                default:
                    break;
            }
            switch (m.ChNeedRebuild ? 1 : 0)
            {
                case 1:
                    RebuildCh();
                    m.ChNeedRebuild = false;
                    UiDirty = true;
                    PaintFaBox(m);
                    break;
                default:
                    break;
            }
            tab = CurTab();
            dirty = (UiDirty || m.HasPendingSample) ? 1 : 0;
            switch ((dirty == 1) || Hub.Monitor.Mon_IsRunning ? 1 : 0)
            {
                case 0:
                    RefreshStatus();
                    break;
                default:
                    UiDirty = false;
                    PaintPending(m);
                    switch (tab)
                    {
                        case "通信设置":
                            break;
                        case "数据趋势":
                            switch ((dirty == 1) || (m.TimeStamps.Count != TrendSeen) ? 1 : 0)
                            {
                                case 1:
                                    RefreshTrend();
                                    SyncCustomBoxes();
                                    TrendSeen = m.TimeStamps.Count;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        case "滤波分析":
                            switch ((dirty == 1) || (Hub.State.Filter.TimeStamps.Count != FltSeen) ? 1 : 0)
                            {
                                case 1:
                                    RefreshFlt();
                                    FltSeen = Hub.State.Filter.TimeStamps.Count;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        case "温差关系":
                            RefreshRel(dirty);
                            break;
                        case "信号分析":
                            RefreshSig();
                            break;
                        case "TEC温控":
                            if (TecPage != null) { TecPage.Tec_Live(); }
                            break;
                        case "数据记录":
                            RefreshGrid(0);
                            break;
                        case "多传感器":
                            if (Multi != null) { Multi.Mv_Live(); }
                            break;
                        default:
                            break;
                    }
                    RefreshStatus();
                    break;
            }
        }

        private void PaintPending(t_MonitorBuf m)
        {
            double conc;
            double temp;
            conc = m.PendingConc;
            temp = m.PendingTemp;
            switch (m.HasPendingSample || !double.IsNaN(conc) ? 1 : 0)
            {
                case 1:
                    switch (double.IsNaN(conc) ? 1 : 0)
                    {
                        case 0:
                            FillConcUi(conc, m.PendingConcRaw);
                            PaintCorrBox(conc, temp);
                            PaintFltBox();
                            PaintPtcBox(m);
                            PaintFaBox(m);
                            break;
                        default:
                            PaintPtcBox(m);
                            break;
                    }
                    switch (double.IsNaN(temp) ? 1 : 0)
                    {
                        case 0:
                            FillTempUi(temp, m.PendingTempRaw);
                            break;
                        default:
                            break;
                    }
                    m.HasPendingSample = false;
                    break;
                default:
                    break;
            }
            PaintMiss();
        }

        private void PaintMiss()
        {
            t_RegMiss miss;
            miss = (Hub != null) ? Hub.State.RegMiss : null;
            switch (miss == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            MarkWu(TxtSegLive, miss, ModbusRegisterMap.SegSideAddr);
            MarkWu(TxtSegSide, miss, ModbusRegisterMap.SegSideAddr);
            MarkWu(TxtSegSideRaw, miss, ModbusRegisterMap.SegSideAddr);
            MarkWu(TxtFwFa, miss, ModbusRegisterMap.FwFaAddr);
            MarkWu(TxtFwFa0, miss, ModbusRegisterMap.FwFa0Addr);
            MarkWu(TxtPtc2, miss, ModbusRegisterMap.PtcAddr);
            MarkWu(TxtRegPtc, miss, ModbusRegisterMap.PtcAddr);
            MarkWu(TxtRawY, miss, ModbusRegisterMap.RefAmpAddr);
            MarkWu(TxtRegPa0, miss, ModbusRegisterMap.RefAmpAddr);
            MarkWu(TxtRawX, miss, ModbusRegisterMap.ActAmpAddr);
            MarkWu(TxtRegPa1, miss, ModbusRegisterMap.ActAmpAddr);
            MarkWu(TxtRegFlag, miss, ModbusRegisterMap.FlagAddr);
        }

        private static void MarkWu(TextBox box, t_RegMiss miss, ushort addr)
        {
            switch ((box == null) || (miss.Dead(addr) == 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    box.Text = "无";
                    break;
            }
        }

        private void WipeWu()
        {
            TextBox[] boxes;
            int i;
            boxes = new TextBox[]
            {
                TxtSegLive, TxtSegSide, TxtSegSideRaw, TxtFwFa, TxtFwFa0,
                TxtPtc2, TxtRegPtc, TxtRawY, TxtRegPa0, TxtRawX, TxtRegPa1, TxtRegFlag,
                TxtB1, TxtB2, TxtB3, TxtB4
            };
            for (i = 0; i < boxes.Length; i++)
            {
                switch ((boxes[i] != null) && (boxes[i].Text == "无") ? 1 : 0)
                {
                    case 1:
                        boxes[i].Text = "—";
                        break;
                    default:
                        break;
                }
            }
        }

        private void FillConcUi(double c, short raw)
        {
            TxtConc.Text = c.ToString("F2");
            TxtConc2.Text = TxtConc.Text;
            TxtConcDec.Text = raw.ToString(CultureInfo.InvariantCulture);
            TxtConcHex.Text = ((ushort)raw).ToString("X4");
        }

        private void FillTempUi(double t, short raw)
        {
            TxtTemp.Text = t.ToString("F2");
            TxtTemp2.Text = TxtTemp.Text;
            TxtTempDec.Text = raw.ToString(CultureInfo.InvariantCulture);
            TxtTempHex.Text = ((ushort)raw).ToString("X4");
        }

        private void PaintPtcBox(t_MonitorBuf m)
        {
            switch ((m != null) && m.HasPendingPtc ? 1 : 0)
            {
                case 1:
                    FillPtcUi(m.PendingPtcRaw);
                    break;
                default:
                    break;
            }
        }

        private void FillPtcUi(short raw)
        {
            string s;
            s = FmtReg(raw, 0);
            TxtPtc2.Text = s;
            TxtRegPtc.Text = s;
        }

        private void PaintCorrBox(double c, double t)
        {
            t_MonitorBuf m;
            double v;
            m = (Hub != null) ? Hub.State.Monitor : null;
            switch (Corr.En && !double.IsNaN(c) && !double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    v = ((m != null) && (m.CorrectedConc.Count > 0))
                        ? m.CorrectedConc.Last() : CorrAt(c, t);
                    TxtCorr2.Text = v.ToString("F2");
                    break;
                default:
                    TxtCorr2.Text = "—";
                    break;
            }
            switch ((TxtSegLive == null) || (m == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (m.PendingSegSide)
                    {
                        case 0:
                            TxtSegLive.Text = "低段";
                            TxtSegSide.Text = "0 低段反演";
                            break;
                        case 1:
                            TxtSegLive.Text = "高段";
                            TxtSegSide.Text = "1 高段反演";
                            break;
                        default:
                            TxtSegLive.Text = "—";
                            break;
                    }
                    break;
            }
        }

        private void PaintFltBox()
        {
            double v;
            v = PickFltLast();
            TxtFlt2.Text = double.IsNaN(v) ? "—" : v.ToString("F2");
        }

        private void PaintHostSeg(t_MonitorBuf m, double fa)
        {
            int high;
            high = 0;
            switch (LblHostSeg == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (((m.FaCmode == MonitorService.FaModeSplit) || (m.ProbeModel == 2) || (m.ProbeModel == 3))
                && !double.IsNaN(fa) ? 1 : 0)
            {
                case 1:
                    MonitorService.InvSegConc(m, fa, out high);
                    LblHostSeg.Text = (high != 0) ? "高段" : "低段";
                    break;
                default:
                    LblHostSeg.Text = "";
                    break;
            }
        }

        private void PaintFaBox(t_MonitorBuf m)
        {
            double fa;
            double faP;
            double c;
            switch (m == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    fa = m.PendingFa;
                    c = m.PendingFaC;
                    faP = double.NaN;
                    switch ((m.ChEn && m.ChToFa) ? 1 : 0)
                    {
                        case 1:
                            fa = m.PendingFaStar;
                            faP = m.PendingFa0;
                            c = m.PendingCStar;
                            break;
                        default:
                            break;
                    }
                    switch (TxtRawY != null ? 1 : 0)
                    {
                        case 1:
                            TxtRawY.Text = double.IsNaN(m.PendingPa0) ? "—" : m.PendingPa0.ToString("0", CultureInfo.InvariantCulture);
                            TxtRawX.Text = double.IsNaN(m.PendingPa1) ? "—" : m.PendingPa1.ToString("0", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    TxtFa.Text = double.IsNaN(fa) ? "—" : fa.ToString("F6", CultureInfo.InvariantCulture);
                    TxtFa.ToolTip = "归一后的 FA = 1 − (X*/Y*) / R0。还没有解 FA₀。";
                    switch (TxtFaP != null ? 1 : 0)
                    {
                        case 1:
                            TxtFaP.Text = double.IsNaN(faP) ? "—" : faP.ToString("F6", CultureInfo.InvariantCulture);
                            TxtFaP.ToolTip = m.FaQuadOn
                                ? ("FA₀：α0=" + m.FaQuadA0.ToString("G4", CultureInfo.InvariantCulture)
                                    + " α1=" + m.FaQuadA1.ToString("G4", CultureInfo.InvariantCulture)
                                    + " α2=" + m.FaQuadA2.ToString("G4", CultureInfo.InvariantCulture)
                                    + " β0=" + m.FaQuadBt0.ToString("G4", CultureInfo.InvariantCulture)
                                    + " β1=" + m.FaQuadBt1.ToString("G4", CultureInfo.InvariantCulture))
                                : "浓度温漂关闭。";
                            break;
                        default:
                            break;
                    }
                    TxtFaC.Text = double.IsNaN(c) ? "—" : c.ToString("F2", CultureInfo.InvariantCulture);
                    PaintHostSeg(m, ((m.ChEn && m.ChToFa) && !double.IsNaN(faP)) ? faP : fa);
                    switch (TxtFwFa0 != null ? 1 : 0)
                    {
                        case 1:
                            TxtFwFa0.Text = double.IsNaN(m.PendingFwFa0) ? "—" : m.PendingFwFa0.ToString("F6", CultureInfo.InvariantCulture);
                            TxtFwFa.Text = double.IsNaN(m.PendingFwFa) ? "—" : m.PendingFwFa.ToString("F6", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    switch (double.IsNaN(m.PendingPa0) ? 1 : 0)
                    {
                        case 0:
                            TxtRegPa0.Text = ((short)m.PendingPa0).ToString(CultureInfo.InvariantCulture);
                            TxtRegPa1.Text = ((short)m.PendingPa1).ToString(CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void FillFaTxt(t_AppConfig cfg)
        {
            double k0;
            double legacy;
            double fitG;
            double physG;
            double span;
            int mode;
            int i;
            int n;
            t_MonitorBuf mon;
            t_FaFitPt pt;
            t_FaExpPt exp;
            k0 = cfg.FaK0;
            legacy = cfg.FaGain;
            fitG = cfg.FaGainFit;
            physG = cfg.FaGainPhys;
            switch (((k0 <= 1.0e-12) && (legacy > 1.0e-12) && (legacy < 5000.0)) ? 1 : 0)
            {
                case 1:
                    k0 = legacy;
                    legacy = ModbusRegisterMap.FaSpanScale;
                    break;
                default:
                    break;
            }
            mode = ClampIdx(cfg.FaCmode, MonitorService.FaModeSplit);
            switch (((fitG <= 1.0e-12) && (physG <= 1.0e-12) && (legacy > 1.0e-12)) ? 1 : 0)
            {
                case 1:
                    switch (mode == MonitorService.FaModePhys ? 1 : 0)
                    {
                        case 1:
                            physG = legacy;
                            break;
                        default:
                            fitG = legacy;
                            break;
                    }
                    break;
                default:
                    break;
            }
            span = (mode == MonitorService.FaModePhys) ? physG : fitG;
            FaUiFill = 1;
            TxtRZero.Text = (cfg.FaRZero > 0) ? cfg.FaRZero.ToString("G7", CultureInfo.InvariantCulture) : "";
            TxtFaCalGas.Text = ((cfg.FaCalGas > 0) ? cfg.FaCalGas : 50).ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitSec.Text = ((cfg.FaFitAvgSec > 0) ? cfg.FaFitAvgSec : 10).ToString("G7", CultureInfo.InvariantCulture);
            CmbFaCmode.SelectedIndex = mode;
            switch (Math.Abs(cfg.FaAlpha) < 1.0e-18 ? 1 : 0)
            {
                case 1:
                    cfg.FaAlpha = 0.001;
                    break;
                default:
                    break;
            }
            switch (((Math.Abs(cfg.FaAlphaPhys) < 1.0e-18) && (Math.Abs(cfg.FaAlphaFit) < 1.0e-18)) ? 1 : 0)
            {
                case 1:
                    cfg.FaAlphaPhys = cfg.FaAlpha;
                    cfg.FaAlphaFit = cfg.FaAlpha;
                    break;
                default:
                    break;
            }
            TxtFaAlpha.Text = ((mode == MonitorService.FaModePhys) ? cfg.FaAlphaPhys : cfg.FaAlphaFit)
                .ToString("G7", CultureInfo.InvariantCulture);
            TxtConcTrim.Text = cfg.FaAlphaPhys.ToString("G7", CultureInfo.InvariantCulture);
            TxtFitAlpha.Text = cfg.FaAlphaFit.ToString("G7", CultureInfo.InvariantCulture);
            TxtFitGain.Text = ((fitG > 0) ? fitG : ModbusRegisterMap.FaSpanScale).ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitA.Text = cfg.FaFitA.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitB.Text = cfg.FaFitB.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitC.Text = (k0 > 0) ? k0.ToString("G7", CultureInfo.InvariantCulture) : "";
            TxtFaPhysSpan.Text = (cfg.FaPhysSpan > 0)
                ? cfg.FaPhysSpan.ToString("G7", CultureInfo.InvariantCulture) : "";
            TxtFaPhysB.Text = (cfg.FaPhysB > 0)
                ? cfg.FaPhysB.ToString("G7", CultureInfo.InvariantCulture) : "";
            TxtFaPhysC.Text = (cfg.FaPhysC > 0)
                ? cfg.FaPhysC.ToString("G7", CultureInfo.InvariantCulture) : "";
            TxtFaGain.Text = (span > 0) ? span.ToString("G7", CultureInfo.InvariantCulture) : "";
            ChkFaDOn.IsChecked = cfg.FaDOn;
            TxtFaD.Text = cfg.FaD.ToString("G7", CultureInfo.InvariantCulture);
            ChkFaExp.IsChecked = cfg.FaExpOn;
            ChkFaQuad.IsChecked = cfg.FaQuadOn;
            TxtFaQuadT0.Text = ((cfg.FaQuadT0 >= 1.0) ? cfg.FaQuadT0 : 25.0).ToString("G7", CultureInfo.InvariantCulture);
            TxtFaQuadA0.Text = cfg.FaQuadA0.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaQuadA1.Text = cfg.FaQuadA1.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaQuadA2.Text = cfg.FaQuadA2.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaQuadBt0.Text = cfg.FaQuadBt0.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaQuadBt1.Text = cfg.FaQuadBt1.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaExpT0.Text = ((cfg.FaExpT0 >= 1.0) ? cfg.FaExpT0 : 24.1).ToString("G7", CultureInfo.InvariantCulture);
            TxtFaExpZ.Text = cfg.FaExpZ.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaExpA.Text = MonitorService.FaExpAlphaOf(
                (cfg.FaExpT0 >= 1.0) ? cfg.FaExpT0 : 24.1, cfg.FaExpAlpha).ToString("G7", CultureInfo.InvariantCulture);
            TxtFaExpSpan.Text = ((cfg.FaExpSpan >= 1.0) ? cfg.FaExpSpan : 10000.0).ToString("G7", CultureInfo.InvariantCulture);
            if (TxtSegHiZero != null)
            {
                TxtSegHiZero.Text = cfg.RegHiZero.ToString("G7", CultureInfo.InvariantCulture);
            }
            switch (((cfg.SplitHiSpan < 0.2) || (Math.Abs(cfg.SplitHiSpan - 0.592) < 0.02)
                || (Math.Abs(cfg.SplitHiSpan - 0.6108) < 0.02)
                || (Math.Abs(cfg.SplitHiSpan - 0.615319) < 0.008)
                || ((cfg.SplitLoKind != 0) && ((cfg.SplitLoA < 0.05) || (cfg.SplitLoA > 2.0)))) ? 1 : 0)
            {
                case 1:
                    cfg.SplitGas = 100.0;
                    cfg.SplitLoKind = 1;
                    cfg.SplitLoA = 0.428676;
                    cfg.SplitLoB = 0.00510573;
                    cfg.SplitLoC = 1.03239;
                    cfg.SplitHiSpan = 0.594914;
                    cfg.SplitHiB = 0.00707348;
                    cfg.SplitHiC = 0.864587;
                    break;
                default:
                    break;
            }
            switch (((cfg.SplitLoKind == 0)
                && (Math.Abs(cfg.SplitLoPolyA) + Math.Abs(cfg.SplitLoPolyB) + Math.Abs(cfg.SplitLoPolyC) < 1.0e-12)
                && (cfg.SplitLoA > 0.05) && (cfg.SplitLoA < 2.0)) ? 1 : 0)
            {
                case 1:
                    cfg.SplitLoKind = 1;
                    break;
                default:
                    break;
            }
            TxtSplitFa.Text = ((cfg.SplitFa > 0.0) ? cfg.SplitFa : 0.255).ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitGas.Text = ((cfg.SplitGas > 1.0) ? cfg.SplitGas : 100.0).ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitFa0.Text = cfg.SplitFa0.ToString("G7", CultureInfo.InvariantCulture);
            CmbSplitRank.SelectedIndex = ((cfg.SplitLoRank >= 1) && (cfg.SplitLoRank <= 3)) ? (cfg.SplitLoRank - 1) : 2;
            switch (CmbSplitLoKind != null ? 1 : 0)
            {
                case 1:
                    CmbSplitLoKind.SelectedIndex = (cfg.SplitLoKind == 0) ? 0 : 1;
                    break;
                default:
                    break;
            }
            switch (TxtSplitLoPolyA != null ? 1 : 0)
            {
                case 1:
                    TxtSplitLoPolyA.Text = cfg.SplitLoPolyA.ToString("G7", CultureInfo.InvariantCulture);
                    TxtSplitLoPolyB.Text = cfg.SplitLoPolyB.ToString("G7", CultureInfo.InvariantCulture);
                    TxtSplitLoPolyC.Text = cfg.SplitLoPolyC.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            TxtSplitLoA.Text = cfg.SplitLoA.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitLoB.Text = cfg.SplitLoB.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitLoC.Text = cfg.SplitLoC.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitHiSpan.Text = ((cfg.SplitHiSpan > 0.05) ? cfg.SplitHiSpan : 0.594914).ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitHiB.Text = ((cfg.SplitHiB > 0.0) ? cfg.SplitHiB : 0.00707348).ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitHiC.Text = ((cfg.SplitHiC > 0.0) ? cfg.SplitHiC : 0.864587).ToString("G7", CultureInfo.InvariantCulture);
            ChkSplitSpan.IsChecked = cfg.SplitSpanFree;
            CmbSplitLoKind_Changed(null, null);
            ApplyFaCmodeUi();
            FaUiFill = 0;
            mon = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                mon.FaRZero = cfg.FaRZero;
                mon.FaK0 = k0;
                mon.FaGainFit = fitG;
                mon.FaGainPhys = physG;
                mon.FaGain = span;
                mon.FaCmode = mode;
                mon.FaAlpha = (mode == MonitorService.FaModePhys) ? cfg.FaAlphaPhys : cfg.FaAlphaFit;
                mon.FaAlphaPhys = cfg.FaAlphaPhys;
                mon.FaAlphaFit = cfg.FaAlphaFit;
                mon.FaFitA = cfg.FaFitA;
                mon.FaFitB = cfg.FaFitB;
                mon.FaPhysSpan = cfg.FaPhysSpan;
                mon.FaPhysB = cfg.FaPhysB;
                mon.FaPhysC = cfg.FaPhysC;
                mon.FaDOn = cfg.FaDOn;
                mon.FaD = cfg.FaD;
                mon.FaExpOn = cfg.FaExpOn;
                mon.FaQuadOn = cfg.FaQuadOn;
                mon.FaQuadT0 = (cfg.FaQuadT0 >= 1.0) ? cfg.FaQuadT0 : 25.0;
                mon.FaQuadA0 = cfg.FaQuadA0;
                mon.FaQuadA1 = cfg.FaQuadA1;
                mon.FaQuadA2 = cfg.FaQuadA2;
                mon.FaQuadBt0 = cfg.FaQuadBt0;
                mon.FaQuadBt1 = cfg.FaQuadBt1;
                mon.FaExpT0 = (cfg.FaExpT0 >= 1.0) ? cfg.FaExpT0 : 24.1;
                mon.FaExpZ = cfg.FaExpZ;
                mon.FaExpAlpha = MonitorService.FaExpAlphaOf(mon.FaExpT0, cfg.FaExpAlpha);
                mon.FaExpSpan = (cfg.FaExpSpan >= 1.0) ? cfg.FaExpSpan : 10000.0;
                mon.DriftKb = (cfg.DriftKb != 0) ? 1 : 0;
                mon.DriftK = cfg.DriftK;
                mon.DriftB = cfg.DriftB;
                mon.DriftT0 = (cfg.DriftT0 >= 1.0) ? cfg.DriftT0 : 28.0;
                mon.RegHiZero = cfg.RegHiZero;
                mon.SplitFa = (cfg.SplitFa > 0.0) ? cfg.SplitFa : 0.255;
                mon.SplitGas = (cfg.SplitGas > 1.0) ? cfg.SplitGas : 100.0;
                mon.SplitFa0 = cfg.SplitFa0;
                mon.SplitLoRank = ((cfg.SplitLoRank >= 1) && (cfg.SplitLoRank <= 3)) ? cfg.SplitLoRank : 3;
                mon.SplitLoKind = (cfg.SplitLoKind == 0) ? 0 : 1;
                mon.SplitLoPolyA = cfg.SplitLoPolyA;
                mon.SplitLoPolyB = cfg.SplitLoPolyB;
                mon.SplitLoPolyC = cfg.SplitLoPolyC;
                mon.SplitLoA = cfg.SplitLoA;
                mon.SplitLoB = cfg.SplitLoB;
                mon.SplitLoC = cfg.SplitLoC;
                mon.SplitHiSpan = (cfg.SplitHiSpan > 0.05) ? cfg.SplitHiSpan : 0.594914;
                mon.SplitHiB = (cfg.SplitHiB > 0.0) ? cfg.SplitHiB : 0.00707348;
                mon.SplitHiC = (cfg.SplitHiC > 0.0) ? cfg.SplitHiC : 0.864587;
                mon.SplitSpanFree = cfg.SplitSpanFree;
                mon.FaFitPts.Clear();
                n = 0;
                switch (((cfg.FaFitGas != null) && (cfg.FaFitFaP != null)) ? 1 : 0)
                {
                    case 1:
                        n = cfg.FaFitGas.Length;
                        n = (cfg.FaFitFaP.Length < n) ? cfg.FaFitFaP.Length : n;
                        break;
                    default:
                        break;
                }
                for (i = 0; i < n; i++)
                {
                    switch (((cfg.FaFitGas[i] < 0.0)
                        || ((cfg.FaFitGas[i] > 0.05) && (Math.Abs(cfg.FaFitFaP[i]) < 1.0e-9))) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            pt = new t_FaFitPt();
                            pt.Gas = cfg.FaFitGas[i];
                            pt.FaP = cfg.FaFitFaP[i];
                            pt.Temp = ((cfg.FaFitT != null) && (i < cfg.FaFitT.Length) && (cfg.FaFitT[i] > 0.0))
                                ? cfg.FaFitT[i] : ModbusRegisterMap.PtcT0;
                            pt.Y = ((cfg.FaFitY != null) && (i < cfg.FaFitY.Length))
                                ? cfg.FaFitY[i] : double.NaN;
                            pt.X = ((cfg.FaFitX != null) && (i < cfg.FaFitX.Length))
                                ? cfg.FaFitX[i] : double.NaN;
                            pt.Role = ((cfg.FaFitRole != null) && (i < cfg.FaFitRole.Length))
                                ? cfg.FaFitRole[i] : MonitorService.SplitAuto;
                            mon.FaFitPts.Add(pt);
                            break;
                    }
                }
                mon.FaExpPts.Clear();
                n = 0;
                switch (((cfg.FaExpPtGas != null) && (cfg.FaExpPtFa != null) && (cfg.FaExpPtT != null)) ? 1 : 0)
                {
                    case 1:
                        n = cfg.FaExpPtGas.Length;
                        n = (cfg.FaExpPtFa.Length < n) ? cfg.FaExpPtFa.Length : n;
                        n = (cfg.FaExpPtT.Length < n) ? cfg.FaExpPtT.Length : n;
                        break;
                    default:
                        break;
                }
                for (i = 0; i < n; i++)
                {
                    exp = new t_FaExpPt();
                    exp.Gas = cfg.FaExpPtGas[i];
                    exp.FaP = cfg.FaExpPtFa[i];
                    exp.Temp = cfg.FaExpPtT[i];
                    exp.N = ((cfg.FaExpPtN != null) && (i < cfg.FaExpPtN.Length)) ? cfg.FaExpPtN[i] : 0;
                    exp.Use = ((cfg.FaExpPtUse != null) && (i < cfg.FaExpPtUse.Length)) ? cfg.FaExpPtUse[i] : 1;
                    mon.FaExpPts.Add(exp);
                }
            }
            ShowFaFitPts();
            ShowFaExpPts();
            FillChTxt(cfg);
        }

        private void CmbConcModel_Changed(object sender, SelectionChangedEventArgs e)
        {
            int model;
            switch ((Hub == null) || (Hub.State == null) || (CmbConcModel == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ReadProbeSeg(Hub.State.Monitor);
                    switch ((Ready && (FaUiFill == 0) && (CmbFaCmode != null)) ? 1 : 0)
                    {
                        case 1:
                            model = CmbConcModel.SelectedIndex;
                            FaUiFill = 1;
                            switch (model)
                            {
                                case 0:
                                    CmbFaCmode.SelectedIndex = MonitorService.FaModePhys;
                                    break;
                                case 1:
                                    CmbFaCmode.SelectedIndex = MonitorService.FaModeFit;
                                    break;
                                default:
                                    CmbFaCmode.SelectedIndex = MonitorService.FaModeSplit;
                                    break;
                            }
                            ApplyFaCmodeUi();
                            FaUiFill = 0;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void CmbFaCmode_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (((PnlFaFit == null) || (PnlFaPhys == null) || (LblFaGain == null)
                || (CmbFaCmode.SelectedIndex < 0)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((Ready && (FaUiFill == 0)) ? 1 : 0)
                    {
                        case 1:
                            StashFaGain();
                            ApplyFaCmodeUi();
                            ShowFaGainTxt();
                            ShowFaAlphaTxt();
                            SyncFaParm();
                            switch (CmbConcModel != null ? 1 : 0)
                            {
                                case 1:
                                    FaUiFill = 1;
                                    CmbConcModel.SelectedIndex = ProbeModelOf(CmbFaCmode.SelectedIndex);
                                    FaUiFill = 0;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            ApplyFaCmodeUi();
                            break;
                    }
                    break;
            }
        }

        private void ApplyFaCmodeUi()
        {
            int mode;
            mode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            PnlFaFit.Visibility = Visibility.Visible;
            switch (PnlFaPoly != null ? 1 : 0)
            {
                case 1:
                    PnlFaPoly.Visibility = (mode == MonitorService.FaModeFit)
                        ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            PnlFaPhys.Visibility = (mode == MonitorService.FaModePhys)
                ? Visibility.Visible : Visibility.Collapsed;
            switch (PnlFaSplit != null ? 1 : 0)
            {
                case 1:
                    PnlFaSplit.Visibility = (mode == MonitorService.FaModeSplit)
                        ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            LblFaGain.Content = (mode == MonitorService.FaModePhys) ? "指数增益" : "三次项增益";
            switch (LblFaAlpha != null ? 1 : 0)
            {
                case 1:
                    LblFaAlpha.Content = (mode == MonitorService.FaModePhys) ? "指数α" : "三次项α";
                    break;
                default:
                    break;
            }
        }

        private void StashFaGain()
        {
            t_MonitorBuf m;
            double g;
            double a;
            m = Hub.State.Monitor;
            g = ParseDouble(TxtFaGain.Text, 0);
            a = ParseDouble(TxtFaAlpha.Text, 0.001);
            lock (Hub.State.DataLock)
            {
                switch (m.FaCmode == MonitorService.FaModePhys ? 1 : 0)
                {
                    case 1:
                        m.FaGainPhys = g;
                        m.FaAlphaPhys = a;
                        break;
                    default:
                        m.FaGainFit = g;
                        m.FaAlphaFit = a;
                        break;
                }
                m.FaGain = g;
                m.FaAlpha = a;
            }
        }

        private void ShowFaAlphaTxt()
        {
            t_MonitorBuf m;
            double a;
            int mode;
            m = Hub.State.Monitor;
            mode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            a = (mode == MonitorService.FaModePhys) ? m.FaAlphaPhys : m.FaAlphaFit;
            TxtFaAlpha.Text = a.ToString("G7", CultureInfo.InvariantCulture);
        }

        private void ShowFaGainTxt()
        {
            t_MonitorBuf m;
            double g;
            int mode;
            m = Hub.State.Monitor;
            mode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            g = (mode == MonitorService.FaModePhys) ? m.FaGainPhys : m.FaGainFit;
            TxtFaGain.Text = (g > 0) ? g.ToString("G7", CultureInfo.InvariantCulture) : "";
        }

        private void PutFaGain(double span)
        {
            t_MonitorBuf m;
            int mode;
            m = Hub.State.Monitor;
            mode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            TxtFaGain.Text = span.ToString("G7", CultureInfo.InvariantCulture);
            lock (Hub.State.DataLock)
            {
                m.FaGain = span;
                switch (mode == MonitorService.FaModePhys ? 1 : 0)
                {
                    case 1:
                        m.FaGainPhys = span;
                        break;
                    default:
                        m.FaGainFit = span;
                        break;
                }
            }
        }

        private void BtnFaQuadFill_Click(object sender, RoutedEventArgs e)
        {
            TxtFaQuadT0.Text = "25";
            TxtFaQuadA0.Text = "9.8968838e-5";
            TxtFaQuadA1.Text = "-0.0017075873";
            TxtFaQuadA2.Text = "0.014483347";
            TxtFaQuadBt0.Text = "-9.0628586e-7";
            TxtFaQuadBt1.Text = "-5.5565344e-6";
            switch (TxtDriftA0 != null ? 1 : 0)
            {
                case 1:
                    TxtDriftA0.Text = TxtFaQuadA0.Text;
                    TxtDriftA1.Text = TxtFaQuadA1.Text;
                    TxtDriftA2.Text = TxtFaQuadA2.Text;
                    TxtDriftB0.Text = TxtFaQuadBt0.Text;
                    TxtDriftB1.Text = TxtFaQuadBt1.Text;
                    break;
                default:
                    break;
            }
            SyncFaParm();
            UiDirty = true;
            Log("已填入本次温漂 T0=25 α0=" + TxtFaQuadA0.Text
                + " α1=" + TxtFaQuadA1.Text
                + " α2=" + TxtFaQuadA2.Text
                + " β0=" + TxtFaQuadBt0.Text
                + " β1=" + TxtFaQuadBt1.Text);
            Tip("已填入温漂 α/β。寄存器页 00F0–00F9 已同步，写入探头需再点写入。");
        }

        private void SyncFaQuadToDrift()
        {
            switch (TxtDriftA0 != null ? 1 : 0)
            {
                case 1:
                    TxtDriftA0.Text = (TxtFaQuadA0 != null) ? TxtFaQuadA0.Text : "";
                    TxtDriftA1.Text = (TxtFaQuadA1 != null) ? TxtFaQuadA1.Text : "";
                    TxtDriftA2.Text = (TxtFaQuadA2 != null) ? TxtFaQuadA2.Text : "";
                    TxtDriftB0.Text = (TxtFaQuadBt0 != null) ? TxtFaQuadBt0.Text : "";
                    TxtDriftB1.Text = (TxtFaQuadBt1 != null) ? TxtFaQuadBt1.Text : "";
                    break;
                default:
                    break;
            }
        }

        private async void BtnFaQuadWriteReg_Click(object sender, RoutedEventArgs e)
        {
            int ok;
            switch (NeedLink() ? 1 : 0)
            {
                case 1:
                    SyncFaQuadToDrift();
                    ok = 1;
                    ok = (PutDrift(TxtDriftA0, TxtFaQuadA0,
                        ModbusRegisterMap.DriftA0HAddr, ModbusRegisterMap.DriftA0LAddr, "温漂α0") == 1) ? ok : 0;
                    ok = (PutDrift(TxtDriftA1, TxtFaQuadA1,
                        ModbusRegisterMap.DriftA1HAddr, ModbusRegisterMap.DriftA1LAddr, "温漂α1") == 1) ? ok : 0;
                    ok = (PutDrift(TxtDriftA2, TxtFaQuadA2,
                        ModbusRegisterMap.DriftA2HAddr, ModbusRegisterMap.DriftA2LAddr, "温漂α2") == 1) ? ok : 0;
                    ok = (PutDrift(TxtDriftB0, TxtFaQuadBt0,
                        ModbusRegisterMap.DriftB0HAddr, ModbusRegisterMap.DriftB0LAddr, "温漂β0") == 1) ? ok : 0;
                    ok = (PutDrift(TxtDriftB1, TxtFaQuadBt1,
                        ModbusRegisterMap.DriftB1HAddr, ModbusRegisterMap.DriftB1LAddr, "温漂β1") == 1) ? ok : 0;
                    switch (ok)
                    {
                        case 1:
                            Hub.Hub_RecOp("写寄存器", "温漂αβ", CurTab());
                            await ReadDriftRegsAsync();
                            Tip(NewRegOn()
                                ? "温漂 α/β 已写入 00A8–00B1，并已读回。"
                                : "温漂 α/β 已写入 00F0–00F9，并已读回。");
                            break;
                        default:
                            Tip("温漂系数请填十进制物理量");
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private async void BtnFaQuadReadReg_Click(object sender, RoutedEventArgs e)
        {
            switch (NeedLink() ? 1 : 0)
            {
                case 1:
                    await ReadDriftRegsAsync();
                    Tip(NewRegOn()
                        ? "已从 00A8–00B1 读回温漂 α/β。"
                        : "已从 00F0–00F9 读回温漂 α/β。");
                    break;
                default:
                    break;
            }
        }

        private async Task ReadDriftRegsAsync()
        {
            string[] hi;
            string[] lo;
            ushort[] addr;
            int i;
            hi = new string[5];
            lo = new string[5];
            addr = new ushort[]
            {
                ModbusRegisterMap.DriftA0HAddr, ModbusRegisterMap.DriftA0LAddr,
                ModbusRegisterMap.DriftA1HAddr, ModbusRegisterMap.DriftA1LAddr,
                ModbusRegisterMap.DriftA2HAddr, ModbusRegisterMap.DriftA2LAddr,
                ModbusRegisterMap.DriftB0HAddr, ModbusRegisterMap.DriftB0LAddr,
                ModbusRegisterMap.DriftB1HAddr, ModbusRegisterMap.DriftB1LAddr
            };
            Tip("正在读取温漂寄存器…");
            try
            {
                switch (NewRegOn() ? 1 : 0)
                {
                    case 1:
                        t_CalCoef coef;
                        coef = new t_CalCoef();
                        await Task.Run(() =>
                        {
                            GrabDriftCoef(coef);
                        });
                        ApplyDriftCoef(coef);
                        break;
                    default:
                        await Task.Run(() =>
                        {
                            for (i = 0; i < 5; i++)
                            {
                                hi[i] = ReadOptText(addr[i * 2], 2);
                                lo[i] = ReadOptText(addr[i * 2 + 1], 2);
                            }
                        });
                        SetDriftHl(TxtDriftA0H, TxtDriftA0L, hi[0], lo[0]);
                        SetDriftHl(TxtDriftA1H, TxtDriftA1L, hi[1], lo[1]);
                        SetDriftHl(TxtDriftA2H, TxtDriftA2L, hi[2], lo[2]);
                        SetDriftHl(TxtDriftB0H, TxtDriftB0L, hi[3], lo[3]);
                        SetDriftHl(TxtDriftB1H, TxtDriftB1L, hi[4], lo[4]);
                        FillDriftFromHl();
                        break;
                }
                Log("温漂寄存器已读取 α0=" + ((TxtFaQuadA0 != null) ? TxtFaQuadA0.Text : "")
                    + " α1=" + ((TxtFaQuadA1 != null) ? TxtFaQuadA1.Text : "")
                    + " α2=" + ((TxtFaQuadA2 != null) ? TxtFaQuadA2.Text : "")
                    + " β0=" + ((TxtFaQuadBt0 != null) ? TxtFaQuadBt0.Text : "")
                    + " β1=" + ((TxtFaQuadBt1 != null) ? TxtFaQuadBt1.Text : ""));
                Hub.Hub_RecOp("读寄存器", "温漂αβ", CurTab());
            }
            catch (Exception ex)
            {
                Tip("读温漂寄存器失败: " + ex.Message);
            }
        }

        private static void SetDriftHl(TextBox hiBox, TextBox loBox, string hi, string lo)
        {
            switch (hiBox != null ? 1 : 0)
            {
                case 1:
                    hiBox.Text = hi ?? "";
                    break;
                default:
                    break;
            }
            switch (loBox != null ? 1 : 0)
            {
                case 1:
                    loBox.Text = lo ?? "";
                    break;
                default:
                    break;
            }
        }

        private void ChkFaQuad_Changed(object sender, RoutedEventArgs e)
        {
            switch ((Ready && (FaUiFill == 0) && (ChkFaQuad != null)) ? 1 : 0)
            {
                case 1:
                    SyncFaParm();
                    break;
                default:
                    break;
            }
        }

        private void ChkFaExp_Changed(object sender, RoutedEventArgs e)
        {
            switch (PnlFaExpBody == null ? 1 : 0)
            {
                case 0:
                    PnlFaExpBody.Visibility = (ChkFaExp.IsChecked == true)
                        ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            switch ((Ready && (FaUiFill == 0) && (ChkFaExp != null)) ? 1 : 0)
            {
                case 1:
                    SyncFaParm();
                    break;
                default:
                    break;
            }
        }

        private void BtnFaExpA_Click(object sender, RoutedEventArgs e)
        {
            double t0;
            double alpha;
            t0 = ParseDouble(TxtFaExpT0.Text, 24.1);
            alpha = MonitorService.FaExpAlphaOf(t0, 0.0);
            TxtFaExpA.Text = alpha.ToString("G7", CultureInfo.InvariantCulture);
            SyncFaParm();
            Log("理想气体膨胀系数 α=" + TxtFaExpA.Text + " /℃");
            UiDirty = true;
        }

        private void BtnFaExpSamp_Click(object sender, RoutedEventArgs e)
        {
            double sec;
            double gas;
            switch (ExpSampOn)
            {
                case 1:
                    ExpSampOn = 0;
                    BtnFaExpSamp.Content = "本档采点";
                    LblFaExpLive.Text = "已停止";
                    return;
                default:
                    break;
            }
            gas = ParseDouble(TxtFaExpGas.Text, 0);
            switch (gas < 0.0 ? 1 : 0)
            {
                case 1:
                    Tip("标气不能小于 0");
                    return;
                default:
                    break;
            }
            sec = ParseDouble(TxtFaExpSec.Text, 10);
            sec = (sec < 1.0) ? 1.0 : sec;
            ExpSampGas = gas;
            ExpSampSec = sec;
            ExpSampFa.Clear();
            ExpSampT.Clear();
            ExpSampT0 = DateTime.Now;
            ExpSampOn = 1;
            BtnFaExpSamp.Content = "停止";
            LblFaExpLive.Text = "采点中 0/" + sec.ToString("G4", CultureInfo.InvariantCulture) + " s";
        }

        private void BtnFaExpClr_Click(object sender, RoutedEventArgs e)
        {
            ExpSampOn = 0;
            switch (BtnFaExpSamp == null ? 1 : 0)
            {
                case 0:
                    BtnFaExpSamp.Content = "本档采点";
                    break;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                Hub.State.Monitor.FaExpPts.Clear();
            }
            ShowFaExpPts();
            LblFaExpLive.Text = "已清除阶梯";
            UiDirty = true;
        }

        private void AccFaExpSamp()
        {
            t_MonitorBuf m;
            t_FaExpPt pt;
            double fa;
            double t;
            double sec;
            double faM;
            double tM;
            double[] faA;
            double[] tA;
            int kept;
            int i;
            int hit;
            int ok;
            switch (ExpSampOn)
            {
                case 0:
                    return;
                default:
                    break;
            }
            m = Hub.State.Monitor;
            fa = ((m.ChEn && m.ChToFa) ? m.PendingFaStar : m.PendingFa);
            t = double.IsNaN(m.PendingTemp) ? m.LastTemperature : m.PendingTemp;
            switch ((m.HasPendingSample && !double.IsNaN(fa) && !double.IsNaN(t)) ? 1 : 0)
            {
                case 1:
                    ExpSampFa.Add(fa);
                    ExpSampT.Add(t);
                    break;
                default:
                    break;
            }
            sec = (DateTime.Now - ExpSampT0).TotalSeconds;
            LblFaExpLive.Text = "采点中 " + sec.ToString("F1", CultureInfo.InvariantCulture)
                + "/" + ExpSampSec.ToString("G4", CultureInfo.InvariantCulture)
                + " s  n=" + ExpSampFa.Count.ToString(CultureInfo.InvariantCulture);
            switch (sec >= ExpSampSec ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            ExpSampOn = 0;
            BtnFaExpSamp.Content = "本档采点";
            faA = ExpSampFa.ToArray();
            tA = ExpSampT.ToArray();
            ok = MonitorService.TrimPair(faA, tA, faA.Length, out faM, out tM, out kept);
            switch (ok)
            {
                case 0:
                    LblFaExpLive.Text = "有效点数不足 5，温度稳住后再采";
                    Tip("有效点数不足 5，温度稳住后再采");
                    return;
                default:
                    break;
            }
            hit = -1;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaExpPts.Count; i++)
                {
                    switch ((Math.Abs(m.FaExpPts[i].Gas - ExpSampGas) < 0.05)
                        && (Math.Abs(m.FaExpPts[i].Temp - tM) < 0.5) ? 1 : 0)
                    {
                        case 1:
                            hit = i;
                            break;
                        default:
                            break;
                    }
                }
                switch (hit >= 0 ? 1 : 0)
                {
                    case 1:
                        m.FaExpPts[hit].FaP = faM;
                        m.FaExpPts[hit].Temp = tM;
                        m.FaExpPts[hit].N = kept;
                        m.FaExpPts[hit].Use = 1;
                        break;
                    default:
                        pt = new t_FaExpPt();
                        pt.Gas = ExpSampGas;
                        pt.FaP = faM;
                        pt.Temp = tM;
                        pt.N = kept;
                        pt.Use = 1;
                        m.FaExpPts.Add(pt);
                        break;
                }
            }
            ShowFaExpPts();
            LblFaExpLive.Text = ExpSampGas.ToString("G7", CultureInfo.InvariantCulture)
                + " ppm  " + tM.ToString("F2", CultureInfo.InvariantCulture)
                + "℃  FA=" + faM.ToString("G6", CultureInfo.InvariantCulture)
                + "  保留 " + kept.ToString(CultureInfo.InvariantCulture);
            Log(LblFaExpLive.Text);
            UiDirty = true;
        }

        private void ShowFaExpPts()
        {
            t_MonitorBuf m;
            t_FaExpPt pt;
            DockPanel row;
            CheckBox box;
            TextBlock lab;
            Button del;
            int i;
            switch ((SpFaExpPts == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            ExpListBusy = 1;
            SpFaExpPts.Children.Clear();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaExpPts.Count; i++)
                {
                    pt = m.FaExpPts[i];
                    row = new DockPanel();
                    row.Margin = new Thickness(0, 2, 0, 2);
                    del = new Button();
                    del.Content = "删除";
                    del.Style = (Style)FindResource("DangerBtn");
                    del.Tag = pt;
                    del.Click += FaExpDel_Click;
                    DockPanel.SetDock(del, Dock.Right);
                    box = new CheckBox();
                    box.Content = "参加";
                    box.IsChecked = pt.Use != 0;
                    box.Tag = pt;
                    box.Margin = new Thickness(0, 0, 8, 0);
                    box.Checked += FaExpUse_Changed;
                    box.Unchecked += FaExpUse_Changed;
                    DockPanel.SetDock(box, Dock.Left);
                    lab = new TextBlock();
                    lab.VerticalAlignment = VerticalAlignment.Center;
                    lab.Text = pt.Gas.ToString("G7", CultureInfo.InvariantCulture) + " ppm  "
                        + pt.Temp.ToString("F2", CultureInfo.InvariantCulture) + "℃  FA="
                        + pt.FaP.ToString("G6", CultureInfo.InvariantCulture)
                        + "  n=" + pt.N.ToString(CultureInfo.InvariantCulture);
                    row.Children.Add(del);
                    row.Children.Add(box);
                    row.Children.Add(lab);
                    SpFaExpPts.Children.Add(row);
                }
            }
            ExpListBusy = 0;
        }

        private void FaExpUse_Changed(object sender, RoutedEventArgs e)
        {
            CheckBox box;
            t_FaExpPt pt;
            switch (ExpListBusy)
            {
                case 1:
                    return;
                default:
                    break;
            }
            box = sender as CheckBox;
            pt = (box != null) ? (box.Tag as t_FaExpPt) : null;
            switch (pt == null ? 1 : 0)
            {
                case 0:
                    pt.Use = (box.IsChecked == true) ? 1 : 0;
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void FaExpDel_Click(object sender, RoutedEventArgs e)
        {
            Button btn;
            t_FaExpPt pt;
            btn = sender as Button;
            pt = (btn != null) ? (btn.Tag as t_FaExpPt) : null;
            switch (pt == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                Hub.State.Monitor.FaExpPts.Remove(pt);
            }
            ShowFaExpPts();
            UiDirty = true;
        }

        private int CopyExpPts(int zero, out double[] gas, out double[] temp, out double[] fa)
        {
            t_MonitorBuf m;
            t_FaExpPt pt;
            int i;
            int n;
            gas = null;
            temp = null;
            fa = null;
            n = 0;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                gas = new double[m.FaExpPts.Count];
                temp = new double[m.FaExpPts.Count];
                fa = new double[m.FaExpPts.Count];
                for (i = 0; i < m.FaExpPts.Count; i++)
                {
                    pt = m.FaExpPts[i];
                    switch ((pt.Use != 0) && ((zero != 0) ? (pt.Gas <= 0.05) : (pt.Gas > 0.05)) ? 1 : 0)
                    {
                        case 1:
                            gas[n] = pt.Gas;
                            temp[n] = pt.Temp;
                            fa[n] = pt.FaP;
                            n += 1;
                            break;
                        default:
                            break;
                    }
                }
            }
            return n;
        }

        private void BtnFaExpZ_Click(object sender, RoutedEventArgs e)
        {
            double[] gas;
            double[] temp;
            double[] fa;
            double z;
            double rmse;
            string msg;
            int n;
            int ok;
            n = CopyExpPts(1, out gas, out temp, out fa);
            ok = MonitorService.FitExpZ(temp, fa, n, out z, out rmse, out msg);
            switch (ok)
            {
                case 0:
                    LblFaExpZ.Text = msg;
                    Tip(msg);
                    return;
                default:
                    break;
            }
            TxtFaExpZ.Text = z.ToString("G7", CultureInfo.InvariantCulture);
            SyncFaParm();
            LblFaExpZ.Text = msg;
            Log(msg);
            UiDirty = true;
        }

        private void BtnFaExpAlpha_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            double[] gas;
            double[] temp;
            double[] fa;
            double alpha;
            string msg;
            int n;
            int ok;
            n = CopyExpPts(0, out gas, out temp, out fa);
            m = Hub.State.Monitor;
            SyncFaParm();
            ok = MonitorService.FitExpAlpha(m, gas, temp, fa, n, out alpha, out msg);
            switch (ok)
            {
                case 0:
                    LblFaExpA.Text = msg;
                    Tip(msg);
                    return;
                default:
                    break;
            }
            TxtFaExpA.Text = alpha.ToString("G7", CultureInfo.InvariantCulture);
            SyncFaParm();
            LblFaExpA.Text = msg;
            Log(msg);
            UiDirty = true;
        }

        private void BtnFaExpSpan_Click(object sender, RoutedEventArgs e)
        {
            double gas;
            double fa;
            double temp;
            double c0;
            double span;
            double neu;
            int nMed;
            t_MonitorBuf m;
            switch (TakeFaMed(out fa, out temp, out nMed))
            {
                case 0:
                    Tip("扫描窗内没有有效 FA，请先监控并通入标气");
                    return;
                default:
                    break;
            }
            gas = ParseDouble(TxtFaExpGas.Text, 0);
            switch (gas > 0.05 ? 0 : 1)
            {
                case 1:
                    gas = ParseDouble(TxtFaCalGas.Text, 50);
                    break;
                default:
                    break;
            }
            switch (gas > 0.0 ? 1 : 0)
            {
                case 0:
                    Tip("标气浓度要大于 0");
                    return;
                default:
                    break;
            }
            m = Hub.State.Monitor;
            SyncFaParm();
            span = m.FaExpSpan;
            switch (span < 1.0 ? 1 : 0)
            {
                case 1:
                    span = ModbusRegisterMap.FaSpanScale;
                    break;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                m.FaExpOn = true;
                m.FaExpSpan = ModbusRegisterMap.FaSpanScale;
                c0 = MonitorService.FaConc(m, fa, temp);
                m.FaExpSpan = span;
                m.FaExpOn = ChkFaExp.IsChecked == true;
            }
            switch ((double.IsNaN(c0) || (Math.Abs(c0) < 1.0e-9)) ? 1 : 0)
            {
                case 1:
                    Tip("当前算不出 C，请先填好拟合曲线");
                    return;
                default:
                    break;
            }
            neu = span * gas / c0;
            switch ((neu < 1.0) || (neu > 1000000.0) ? 1 : 0)
            {
                case 1:
                    Tip("满度超出 1～1000000");
                    return;
                default:
                    break;
            }
            TxtFaExpSpan.Text = neu.ToString("G7", CultureInfo.InvariantCulture);
            ChkFaExp.IsChecked = true;
            SyncFaParm();
            Log("膨胀校正满度=" + TxtFaExpSpan.Text
                + " 标气 " + gas.ToString("G7", CultureInfo.InvariantCulture) + " ppm");
            UiDirty = true;
        }

        private void SyncFaParm()
        {
            t_MonitorBuf m;
            double z;
            double g;
            double alphaP;
            double alphaF;
            double fitA;
            double fitB;
            double fitC;
            double pSpan;
            double pB;
            double pC;
            double d;
            double oldFit;
            double oldPhys;
            int mode;
            int dOn;
            int chg;
            m = Hub.State.Monitor;
            z = ParseDouble(TxtRZero.Text, 0);
            g = ParseDouble(TxtFaGain.Text, 0);
            mode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            fitA = ParseDouble(TxtFaFitA.Text, 0);
            fitB = ParseDouble(TxtFaFitB.Text, 0);
            fitC = ParseDouble(TxtFaFitC.Text, 0);
            pSpan = ParseDouble(TxtFaPhysSpan.Text, 0);
            pB = ParseDouble(TxtFaPhysB.Text, 0);
            pC = ParseDouble(TxtFaPhysC.Text, 0);
            d = ParseDouble(TxtFaD.Text, 0);
            dOn = (ChkFaDOn.IsChecked == true) ? 1 : 0;
            m.FaExpOn = ChkFaExp.IsChecked == true;
            switch (TxtFaQuadA0 != null ? 1 : 0)
            {
                case 1:
                    m.FaQuadOn = ChkFaQuad.IsChecked == true;
                    m.FaQuadT0 = ParseDouble(TxtFaQuadT0.Text, 25);
                    m.FaQuadA0 = ParseDouble(TxtFaQuadA0.Text, 9.8968838e-5);
                    m.FaQuadA1 = ParseDouble(TxtFaQuadA1.Text, -0.0017075873);
                    m.FaQuadA2 = ParseDouble(TxtFaQuadA2.Text, 0.014483347);
                    m.FaQuadBt0 = ParseDouble(TxtFaQuadBt0.Text, -9.0628586e-7);
                    m.FaQuadBt1 = ParseDouble(TxtFaQuadBt1.Text, -5.5565344e-6);
                    break;
                default:
                    break;
            }
            m.FaExpT0 = ParseDouble(TxtFaExpT0.Text, 24.1);
            m.FaExpZ = ParseDouble(TxtFaExpZ.Text, 0);
            m.FaExpAlpha = MonitorService.FaExpAlphaOf(m.FaExpT0, ParseDouble(TxtFaExpA.Text, 0));
            m.FaExpSpan = ParseDouble(TxtFaExpSpan.Text, 10000);
            alphaP = m.FaAlphaPhys;
            alphaF = m.FaAlphaFit;
            switch (mode == MonitorService.FaModePhys ? 1 : 0)
            {
                case 1:
                    oldPhys = g;
                    oldFit = m.FaGainFit;
                    alphaP = ParseDouble(TxtFaAlpha.Text, 0.001);
                    break;
                default:
                    oldFit = g;
                    oldPhys = m.FaGainPhys;
                    alphaF = ParseDouble(TxtFaAlpha.Text, 0.001);
                    break;
            }
            chg = ((Math.Abs(m.FaRZero - z) > 1.0e-12) || (Math.Abs(m.FaGainFit - oldFit) > 1.0e-12)
                || (Math.Abs(m.FaGainPhys - oldPhys) > 1.0e-12)
                || (mode != m.FaCmode) || (Math.Abs(m.FaAlphaPhys - alphaP) > 1.0e-18)
                || (Math.Abs(m.FaAlphaFit - alphaF) > 1.0e-18)
                || (Math.Abs(m.FaFitA - fitA) > 1.0e-18) || (Math.Abs(m.FaFitB - fitB) > 1.0e-18)
                || (Math.Abs(m.FaK0 - fitC) > 1.0e-18)
                || (Math.Abs(m.FaPhysSpan - pSpan) > 1.0e-18)
                || (Math.Abs(m.FaPhysB - pB) > 1.0e-18)
                || (Math.Abs(m.FaPhysC - pC) > 1.0e-18)
                || ((m.FaDOn ? 1 : 0) != dOn)
                || (Math.Abs(m.FaD - d) > 1.0e-18)) ? 1 : 0;
            switch (chg)
            {
                case 1:
                    lock (Hub.State.DataLock)
                    {
                        m.FaRZero = z;
                        m.FaGainFit = oldFit;
                        m.FaGainPhys = oldPhys;
                        m.FaGain = g;
                        m.FaCmode = mode;
                        m.FaAlphaPhys = alphaP;
                        m.FaAlphaFit = alphaF;
                        m.FaAlpha = (mode == MonitorService.FaModePhys) ? alphaP : alphaF;
                        m.FaFitA = fitA;
                        m.FaFitB = fitB;
                        m.FaK0 = fitC;
                        m.FaPhysSpan = pSpan;
                        m.FaPhysB = pB;
                        m.FaPhysC = pC;
                        m.FaDOn = (dOn != 0);
                        m.FaD = d;
                        ReadSplitUi(m);
                        ReadProbeSeg(m);
                    }
                    TxtConcTrim.Text = alphaP.ToString("G7", CultureInfo.InvariantCulture);
                    TxtFitAlpha.Text = alphaF.ToString("G7", CultureInfo.InvariantCulture);
                    switch (oldPhys > 0 ? 1 : 0)
                    {
                        case 1:
                            TxtRegSpan.Text = oldPhys.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    switch (oldFit > 0 ? 1 : 0)
                    {
                        case 1:
                            TxtFitGain.Text = oldFit.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    RebuildFa();
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void FillChTxt(t_AppConfig cfg)
        {
            t_MonitorBuf m;
            int mode;
            m = Hub.State.Monitor;
            mode = ChModeIdx(cfg.ChMode);
            switch ((!cfg.ChEn && (mode == TempCorr.ModeLin)) ? 1 : 0)
            {
                case 1:
                    mode = TempCorr.ModeRat;
                    break;
                default:
                    break;
            }
            ChkChCorr.IsChecked = cfg.ChEn;
            ChkChToFa.IsChecked = cfg.ChToFa;
            CmbChMode.SelectedIndex = mode;
            TxtChT0.Text = ((cfg.ChT0 > 0) ? cfg.ChT0 : 25.0).ToString("F2", CultureInfo.InvariantCulture);
            switch (TxtFitT0 != null ? 1 : 0)
            {
                case 1:
                    TxtFitT0.Text = ((cfg.ChT0 > 0) ? cfg.ChT0 : 25.0).ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            ApplyChModeUi();
            lock (Hub.State.DataLock)
            {
                m.ChEn = cfg.ChEn;
                m.ChToFa = ChkChToFa.IsChecked == true;
                m.ChMode = mode;
                m.ChT0 = ParseDouble(TxtChT0.Text, 25.0);
                m.Pa0Y0 = cfg.ChY0;
                m.Pa0K1 = cfg.ChYk1;
                m.Pa0K2 = cfg.ChYk2;
                m.Pa1X0 = cfg.ChX0;
                m.Pa1K1 = cfg.ChXk1;
                m.Pa1K2 = cfg.ChXk2;
            }
            LblChFit.Text = ChFitLine(m);
        }

        private void CmbChMode_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    ApplyChModeUi();
                    SyncChParm();
                    break;
                default:
                    break;
            }
        }

        private void ApplyChModeUi()
        {
            int mode;
            double t0;
            mode = ChModeIdx(CmbChMode.SelectedIndex);
            TxtChT0.IsEnabled = true;
            t0 = ParseDouble(TxtChT0.Text, 0);
            switch ((t0 <= 0) ? 1 : 0)
            {
                case 1:
                    TxtChT0.Text = ModbusRegisterMap.PtcT0.ToString("F2", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (mode == TempCorr.ModeRat ? 1 : 0)
            {
                case 1:
                    ChkChToFa.IsChecked = true;
                    break;
                default:
                    break;
            }
        }

        private static string ChFitLine(t_MonitorBuf m)
        {
            string s;
            s = "";
            switch (m == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    s = CorrName(m.ChMode)
                        + "  T0=" + m.ChT0.ToString("F2", CultureInfo.InvariantCulture)
                        + "℃\n参考 " + ChAmpEq((m.ChMode == TempCorr.ModeRat) ? "Y" : "Ŷ",
                            m.ChMode, m.ChT0, m.Pa0Y0, m.Pa0K1, m.Pa0K2)
                        + ChRatHint("Y", "m", "n", m.ChMode, m.Pa0K1, m.Pa0K2)
                        + "\n测量 " + ChAmpEq((m.ChMode == TempCorr.ModeRat) ? "X" : "X̂",
                            m.ChMode, m.ChT0, m.Pa1X0, m.Pa1K1, m.Pa1K2)
                        + ChRatHint("X", "a", "b", m.ChMode, m.Pa1K1, m.Pa1K2);
                    break;
            }
            return s;
        }

        private static string ChRatHint(string ch, string p1, string p2, int mode, double k1, double k2)
        {
            string s;
            s = "";
            switch (mode == TempCorr.ModeRat ? 1 : 0)
            {
                case 1:
                    s = "\n  " + ch + "25=" + ch + "/(1+" + p1 + "ΔT+" + p2 + "ΔT²)  "
                        + p1 + "=" + k1.ToString("G7", CultureInfo.InvariantCulture)
                        + "  " + p2 + "=" + k2.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string ChAmpEq(string lhs, int mode, double t0, double y0, double k1, double k2)
        {
            string s;
            s = "未拟合";
            switch (((Math.Abs(y0) > 1.0e-6) || (Math.Abs(k1) > 1.0e-18) || (Math.Abs(k2) > 1.0e-18)) ? 1 : 0)
            {
                case 1:
                    s = TempCorr.AmpEq(lhs, mode, t0, y0, k1, k2);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string ChFitRmse(t_FitAns a, string name)
        {
            string s;
            s = name + " " + ((a != null) ? a.Msg : "");
            switch ((a != null) && (a.Ok == 1) ? 1 : 0)
            {
                case 1:
                    s = name + " RMSE=" + a.Rmse.ToString("F2", CultureInfo.InvariantCulture)
                        + " n=" + a.N.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private void SyncChParm()
        {
            t_MonitorBuf m;
            bool en;
            bool toFa;
            int mode;
            double t0;
            int chg;
            m = Hub.State.Monitor;
            en = ChkChCorr.IsChecked == true;
            toFa = ChkChToFa.IsChecked == true;
            mode = ChModeIdx(CmbChMode.SelectedIndex);
            t0 = ParseDouble(TxtChT0.Text, m.ChT0);
            t0 = (t0 <= 0) ? ModbusRegisterMap.PtcT0 : t0;
            chg = ((en != m.ChEn) || (toFa != m.ChToFa) || (mode != m.ChMode)
                || (Math.Abs(m.ChT0 - t0) > 1.0e-12)) ? 1 : 0;
            switch (chg)
            {
                case 1:
                    lock (Hub.State.DataLock)
                    {
                        m.ChEn = en;
                        m.ChToFa = toFa;
                        m.ChMode = mode;
                        m.ChT0 = t0;
                        m.ChNeedRebuild = true;
                    }
                    UiDirty = true;
                    break;
                default:
                    break;
            }
            switch (TxtFitT0 != null ? 1 : 0)
            {
                case 1:
                    TxtFitT0.Text = t0.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
        }

        private void RebuildFa()
        {
            t_MonitorBuf m;
            int i;
            int n;
            double ratio;
            double fa;
            double c;
            double t;
            int nt;
            short x;
            short y;
            lock (Hub.State.DataLock)
            {
                m = Hub.State.Monitor;
                n = m.Pa0.Count;
                n = (m.Pa1.Count < n) ? m.Pa1.Count : n;
                n = (m.Ratio.Count < n) ? m.Ratio.Count : n;
                n = (m.Fa.Count < n) ? m.Fa.Count : n;
                n = (m.FaC.Count < n) ? m.FaC.Count : n;
                nt = m.Temperature.Count;
                for (i = 0; i < n; i++)
                {
                    t = (i < nt) ? m.Temperature[i] : double.NaN;
                    switch ((double.IsNaN(m.Pa0[i]) || double.IsNaN(m.Pa1[i])) ? 1 : 0)
                    {
                        case 1:
                            m.Ratio[i] = double.NaN;
                            m.Fa[i] = double.NaN;
                            m.FaC[i] = double.NaN;
                            break;
                        default:
                            y = (short)m.Pa0[i];
                            x = (short)m.Pa1[i];
                            MonitorService.FaEval(x, y, m.FaRZero, m, t, out ratio, out fa, out c);
                            m.Ratio[i] = ratio;
                            m.Fa[i] = fa;
                            m.FaC[i] = c;
                            break;
                    }
                }
                switch ((double.IsNaN(m.PendingPa0) || double.IsNaN(m.PendingPa1)) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        y = (short)m.PendingPa0;
                        x = (short)m.PendingPa1;
                        MonitorService.FaEval(x, y, m.FaRZero, m, m.PendingTemp, out ratio, out fa, out c);
                        m.PendingRatio = ratio;
                        m.PendingFa = fa;
                        m.PendingFaC = c;
                        break;
                }
            }
            RebuildCh();
        }

        private void RebuildCh()
        {
            t_MonitorBuf m;
            int i;
            int n;
            double yHat;
            double yStar;
            double xHat;
            double xStar;
            double ratio;
            double fa;
            double fa0;
            double c;
            double t;
            int side;
            lock (Hub.State.DataLock)
            {
                m = Hub.State.Monitor;
                n = m.Pa0.Count;
                n = (m.Pa1.Count < n) ? m.Pa1.Count : n;
                n = (m.Temperature.Count < n) ? m.Temperature.Count : n;
                n = (m.Pa0Hat.Count < n) ? m.Pa0Hat.Count : n;
                n = (m.Pa1Hat.Count < n) ? m.Pa1Hat.Count : n;
                n = (m.Pa0Star.Count < n) ? m.Pa0Star.Count : n;
                n = (m.Pa1Star.Count < n) ? m.Pa1Star.Count : n;
                n = (m.RatioStar.Count < n) ? m.RatioStar.Count : n;
                n = (m.FaStar.Count < n) ? m.FaStar.Count : n;
                n = (m.CStar.Count < n) ? m.CStar.Count : n;
                for (i = 0; i < n; i++)
                {
                    t = m.Temperature[i];
                    switch ((double.IsNaN(m.Pa0[i]) || double.IsNaN(m.Pa1[i]) || double.IsNaN(t)) ? 1 : 0)
                    {
                        case 1:
                            m.Pa0Hat[i] = double.NaN;
                            m.Pa1Hat[i] = double.NaN;
                            m.Pa0Star[i] = double.NaN;
                            m.Pa1Star[i] = double.NaN;
                            m.RatioStar[i] = double.NaN;
                            m.FaStar[i] = double.NaN;
                            m.CStar[i] = double.NaN;
                            break;
                        default:
                            TempCorr.AmpEval(m.ChMode, m.Pa0[i], t, m.ChT0,
                                m.Pa0Y0, m.Pa0K1, m.Pa0K2, out yHat, out yStar);
                            TempCorr.AmpEval(m.ChMode, m.Pa1[i], t, m.ChT0,
                                m.Pa1X0, m.Pa1K1, m.Pa1K2, out xHat, out xStar);
                            MonitorService.FaEvalD(xStar, yStar, m.FaRZero, m, t, out ratio, out fa, out c);
                            MonitorService.NormToConc(m, fa, t, out fa0, out c, out side);
                            m.Pa0Hat[i] = yHat;
                            m.Pa1Hat[i] = xHat;
                            m.Pa0Star[i] = yStar;
                            m.Pa1Star[i] = xStar;
                            m.RatioStar[i] = ratio;
                            m.FaStar[i] = fa;
                            m.CStar[i] = c;
                            break;
                    }
                }
                MonitorService.ChEval(m, m.PendingTemp, out yHat, out yStar, out xHat, out xStar,
                    out ratio, out fa, out c);
                m.PendingPa0Hat = yHat;
                m.PendingPa1Hat = xHat;
                m.PendingPa0Star = yStar;
                m.PendingPa1Star = xStar;
                m.PendingRatioStar = ratio;
                m.PendingFaStar = fa;
                m.PendingCStar = c;
            }
        }

        private void BtnFaZero_Click(object sender, RoutedEventArgs e)
        {
            double ratio;
            double xMed;
            double yMed;
            double tMed;
            int nMed;
            string how;
            switch (TakeRZeroMed(out ratio, out tMed, out xMed, out yMed, out nMed, out how))
            {
                case 0:
                    Tip("扫描窗内没有有效比值，请先开始监控并通氮气稳定后再抓");
                    break;
                default:
                    switch ((ratio <= 1.0e-12) || double.IsNaN(ratio) ? 1 : 0)
                    {
                        case 1:
                            Tip("参考通道比值无效，不能做零点");
                            break;
                        default:
                            TxtRZero.Text = ratio.ToString("G7", CultureInfo.InvariantCulture);
                            Hub.State.Monitor.FaRZero = ratio;
                            RebuildFa();
                            PaintFaBox(Hub.State.Monitor);
                            PushFaZeroHist("抓零点", how, ratio, xMed, yMed, tMed);
                            Log("已抓零点比值 R_ZERO=" + TxtRZero.Text
                                + " (" + how + " 中值 n=" + nMed.ToString(CultureInfo.InvariantCulture)
                                + " T=" + tMed.ToString("F2", CultureInfo.InvariantCulture)
                                + " X=" + xMed.ToString("G6", CultureInfo.InvariantCulture)
                                + " Y=" + yMed.ToString("G6", CultureInfo.InvariantCulture) + ")");
                            Hub.Hub_RecOp("FA", "抓零点比值 " + TxtRZero.Text, CurTab());
                            UiDirty = true;
                            SaveAppCfg();
                            break;
                    }
                    break;
            }
        }

        /* 零点用扫描窗内比值/温度/幅值中值。窗长≈平均秒 / 采样间隔（与满度一致）。 */
        private int TakeRZeroMed(out double rMed, out double tMed, out double xMed, out double yMed,
            out int nUsed, out string how)
        {
            t_MonitorBuf m;
            RingBuffer<double> rBuf;
            RingBuffer<double> tBuf;
            RingBuffer<double> xBuf;
            RingBuffer<double> yBuf;
            double[] rA;
            double[] tA;
            double[] xA;
            double[] yA;
            int win;
            int ms;
            double sec;
            int n;
            int i;
            int k;
            double v;
            rMed = double.NaN;
            tMed = double.NaN;
            xMed = double.NaN;
            yMed = double.NaN;
            nUsed = 0;
            how = "R";
            m = Hub.State.Monitor;
            ms = ParseInt(TxtInterval.Text, 500);
            ms = (ms < 50) ? 50 : ms;
            sec = ParseDouble(TxtFaFitSec.Text, 10);
            sec = (sec < 1.0) ? 1.0 : sec;
            win = (int)Math.Round(sec * 1000.0 / (double)ms);
            win = (win < 5) ? 5 : win;
            win = (win > 400) ? 400 : win;
            lock (Hub.State.DataLock)
            {
                switch (m.ChEn ? 1 : 0)
                {
                    case 1:
                        rBuf = m.RatioStar;
                        xBuf = m.Pa1Star;
                        yBuf = m.Pa0Star;
                        how = (m.ChMode == TempCorr.ModeRat) ? "R25" : "R*";
                        break;
                    default:
                        rBuf = m.Ratio;
                        xBuf = m.Pa1;
                        yBuf = m.Pa0;
                        how = "R";
                        break;
                }
                tBuf = m.Temperature;
                switch (((rBuf == null) || (rBuf.Count < 1)) ? 1 : 0)
                {
                    case 1:
                        return 0;
                    default:
                        break;
                }
                n = (rBuf.Count < win) ? rBuf.Count : win;
                rA = new double[n];
                tA = new double[n];
                xA = new double[n];
                yA = new double[n];
                k = 0;
                for (i = rBuf.Count - n; i < rBuf.Count; i++)
                {
                    v = rBuf[i];
                    switch ((double.IsNaN(v) || (v <= 1.0e-12)) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            rA[k] = v;
                            tA[k] = ((tBuf != null) && (i < tBuf.Count) && !double.IsNaN(tBuf[i]))
                                ? tBuf[i]
                                : (double.IsNaN(m.PendingTemp) ? m.LastTemperature : m.PendingTemp);
                            xA[k] = ((xBuf != null) && (i < xBuf.Count) && !double.IsNaN(xBuf[i]))
                                ? xBuf[i] : double.NaN;
                            yA[k] = ((yBuf != null) && (i < yBuf.Count) && !double.IsNaN(yBuf[i]))
                                ? yBuf[i] : double.NaN;
                            k++;
                            break;
                    }
                }
            }
            switch (k < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    Array.Resize(ref rA, k);
                    Array.Resize(ref tA, k);
                    Array.Sort(rA);
                    Array.Sort(tA);
                    rMed = rA[k / 2];
                    tMed = tA[k / 2];
                    xMed = MedOf(xA, k);
                    yMed = MedOf(yA, k);
                    nUsed = k;
                    return 1;
            }
        }

        private static double MedOf(double[] a, int n)
        {
            double[] b;
            int i;
            int k;
            double med;
            med = double.NaN;
            switch ((a == null) || (n < 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    b = new double[n];
                    k = 0;
                    for (i = 0; i < n; i++)
                    {
                        switch (double.IsNaN(a[i]) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                b[k] = a[i];
                                k++;
                                break;
                        }
                    }
                    switch (k < 1 ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            Array.Resize(ref b, k);
                            Array.Sort(b);
                            med = b[k / 2];
                            break;
                    }
                    break;
            }
            return med;
        }

        private void BtnFaZeroHistSave_Click(object sender, RoutedEventArgs e)
        {
            double r0;
            r0 = ParseDouble(TxtRZero.Text, 0);
            switch (r0 <= 1.0e-12 ? 1 : 0)
            {
                case 1:
                    Tip("请先抓零点或填入 R0");
                    break;
                default:
                    PushFaZeroHist("手动保存", "R0", r0, double.NaN, double.NaN, double.NaN);
                    Tip(((Hub.Cfg.FaZeroHist != null) && (Hub.Cfg.FaZeroHist.Count > 0))
                        ? ("已保存 " + Hub.Cfg.FaZeroHist[0].Line()) : "已保存");
                    break;
            }
        }

        private void BtnFaZeroHistLoad_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_FaZeroSnap s;
            it = CmbFaZeroHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_FaZeroSnap) : null;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在零点历史里选一项");
                    break;
                default:
                    ApplyFaZeroSnap(s);
                    break;
            }
        }

        private void BtnFaZeroHistDel_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_FaZeroSnap s;
            int i;
            it = CmbFaZeroHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_FaZeroSnap) : null;
            EnsureFaZeroHist();
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在零点历史里选一项");
                    break;
                default:
                    i = Hub.Cfg.FaZeroHist.IndexOf(s);
                    switch (i < 0 ? 1 : 0)
                    {
                        case 1:
                            Tip("该项已不在历史中");
                            break;
                        default:
                            Hub.Cfg.FaZeroHist.RemoveAt(i);
                            FillFaZeroHist();
                            Tip("已删除零点历史项");
                            Log("已删除零点历史 " + s.Line());
                            Hub.Hub_RecOp("FA", "删除零点历史", CurTab());
                            break;
                    }
                    break;
            }
        }

        private void EnsureFaZeroHist()
        {
            switch (Hub.Cfg.FaZeroHist == null ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.FaZeroHist = new List<t_FaZeroSnap>();
                    break;
                default:
                    break;
            }
        }

        private void PushFaZeroHist(string why, string how, double r0, double x, double y)
        {
            PushFaZeroHist(why, how, r0, x, y, double.NaN);
        }

        private void PushFaZeroHist(string why, string how, double r0, double x, double y, double temp)
        {
            t_FaZeroSnap s;
            t_MonitorBuf m;
            EnsureFaZeroHist();
            m = Hub.State.Monitor;
            s = new t_FaZeroSnap();
            s.At = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            s.Why = why ?? "";
            s.R0 = r0;
            s.How = string.IsNullOrEmpty(how) ? "R0" : how;
            s.X = x;
            s.Y = y;
            s.Temp = !double.IsNaN(temp) ? temp
                : (double.IsNaN(m.PendingTemp) ? m.LastTemperature : m.PendingTemp);
            s.ChT0 = (m.ChT0 > 1.0) ? m.ChT0 : ModbusRegisterMap.PtcT0;
            switch ((Hub.Cfg.FaZeroHist.Count > 0) && (SameFaZeroSnap(Hub.Cfg.FaZeroHist[0], s) == 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Hub.Cfg.FaZeroHist.Insert(0, s);
                    switch (Hub.Cfg.FaZeroHist.Count > 30 ? 1 : 0)
                    {
                        case 1:
                            Hub.Cfg.FaZeroHist.RemoveAt(Hub.Cfg.FaZeroHist.Count - 1);
                            break;
                        default:
                            break;
                    }
                    FillFaZeroHist();
                    break;
            }
        }

        private static int SameFaZeroSnap(t_FaZeroSnap a, t_FaZeroSnap b)
        {
            int ok;
            ok = 0;
            switch (((a == null) || (b == null)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ok = ((Math.Abs(a.R0 - b.R0) < 1.0e-12)
                        && (Math.Abs(a.Temp - b.Temp) < 0.05)
                        && (Math.Abs(a.ChT0 - b.ChT0) < 1.0e-6)) ? 1 : 0;
                    break;
            }
            return ok;
        }

        private void FillFaZeroHist()
        {
            int i;
            ComboBoxItem it;
            EnsureFaZeroHist();
            switch (CmbFaZeroHist == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            CmbFaZeroHist.Items.Clear();
            for (i = 0; i < Hub.Cfg.FaZeroHist.Count; i++)
            {
                it = new ComboBoxItem();
                it.Content = Hub.Cfg.FaZeroHist[i].Line();
                it.Tag = Hub.Cfg.FaZeroHist[i];
                CmbFaZeroHist.Items.Add(it);
            }
            switch (CmbFaZeroHist.Items.Count > 0 ? 1 : 0)
            {
                case 1:
                    CmbFaZeroHist.SelectedIndex = 0;
                    break;
                default:
                    break;
            }
        }

        private void ApplyFaZeroSnap(t_FaZeroSnap s)
        {
            switch ((s == null) || (s.R0 <= 1.0e-12) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            TxtRZero.Text = s.R0.ToString("G7", CultureInfo.InvariantCulture);
            lock (Hub.State.DataLock)
            {
                Hub.State.Monitor.FaRZero = s.R0;
            }
            RebuildFa();
            PaintFaBox(Hub.State.Monitor);
            Tip("已填入零点 " + s.Line());
            Log("已填入零点历史 " + s.Line());
            Hub.Hub_RecOp("FA", "填入零点历史", CurTab());
            UiDirty = true;
        }

        private void BtnFaGain_Click(object sender, RoutedEventArgs e)
        {
            double gas;
            double fa;
            double faP;
            double cp;
            double den;
            double k0;
            double span;
            double temp;
            int nMed;
            t_MonitorBuf m;
            string tag;
            switch (TakeFaMed(out fa, out temp, out nMed))
            {
                case 0:
                    Tip("扫描窗内没有有效 FA，请先监控并通入标气");
                    return;
                default:
                    break;
            }
            gas = ParseDouble(TxtFaCalGas.Text, 50);
            m = Hub.State.Monitor;
            switch ((Math.Abs(fa) < 1.0e-9) || (gas <= 0) ? 1 : 0)
            {
                case 1:
                    Tip("先抓零点并通入标气，待 FA 不为 0 后再做满度");
                    break;
                default:
                    faP = MonitorService.FaPrime(m, fa, temp);
                    den = MonitorService.FaDens(m, temp);
                    k0 = m.FaK0;
                    span = MonitorService.FaGainOf(m);
                    switch (((m.FaCmode != MonitorService.FaModePhys)
                        && (Math.Abs(m.FaFitA) < 1.0e-18)
                        && (Math.Abs(m.FaFitB) < 1.0e-18)
                        && (k0 <= 1.0e-12)) ? 1 : 0)
                    {
                        case 1:
                            switch ((double.IsNaN(faP) || (Math.Abs(faP) < 1.0e-12)) ? 1 : 0)
                            {
                                case 1:
                                    Tip("密度系数使 (1+αΔT) 无效，请检查 α");
                                    return;
                                default:
                                    k0 = gas / faP;
                                    span = ModbusRegisterMap.FaSpanScale;
                                    TxtFaFitC.Text = k0.ToString("G7", CultureInfo.InvariantCulture);
                                    break;
                            }
                            break;
                        default:
                            cp = MonitorService.FaCprime(m, fa);
                            switch ((double.IsNaN(cp) || double.IsNaN(den)
                                || (Math.Abs(cp * den) < 1.0e-9)) ? 1 : 0)
                            {
                                case 1:
                                    Tip((m.FaCmode == MonitorService.FaModePhys)
                                        ? "指数模型请先填饱和 SPAN、b、c，或先采点拟合"
                                        : "三次项 C′ 为 0，请先填 a/b/c 或先采点拟合");
                                    return;
                                default:
                                    span = ModbusRegisterMap.FaSpanScale * gas / (cp * den);
                                    break;
                            }
                            break;
                    }
                    lock (Hub.State.DataLock)
                    {
                        m.FaK0 = k0;
                    }
                    PutFaGain(span);
                    RebuildFa();
                    PaintFaBox(Hub.State.Monitor);
                    tag = (m.FaCmode == MonitorService.FaModePhys) ? "指数尺子" : "三次项尺子";
                    Log(tag + "=" + TxtFaGain.Text
                        + " （10000=增益1，标气 " + gas.ToString("G7", CultureInfo.InvariantCulture)
                        + " ppm，FA中值 n=" + nMed.ToString(CultureInfo.InvariantCulture)
                        + " FA=" + fa.ToString("G6", CultureInfo.InvariantCulture)
                        + " T=" + temp.ToString("F2", CultureInfo.InvariantCulture) + "）");
                    Hub.Hub_RecOp("FA", tag + " " + TxtFaGain.Text, CurTab());
                    UiDirty = true;
                    break;
            }
        }

        private void ChkFaDOn_Changed(object sender, RoutedEventArgs e)
        {
            switch ((Ready && (FaUiFill == 0)) ? 1 : 0)
            {
                case 1:
                    SyncFaParm();
                    break;
                default:
                    break;
            }
        }

        private void BtnFaD_Click(object sender, RoutedEventArgs e)
        {
            double fa;
            double temp;
            double cRaw;
            double d;
            int nMed;
            int wasOn;
            t_MonitorBuf m;
            switch (TakeFaMed(out fa, out temp, out nMed))
            {
                case 0:
                    Tip("扫描窗内没有有效 FA，请先监控并通氮气后再抓零偏");
                    return;
                default:
                    break;
            }
            m = Hub.State.Monitor;
            SyncFaParm();
            lock (Hub.State.DataLock)
            {
                wasOn = m.FaDOn ? 1 : 0;
                m.FaDOn = false;
                cRaw = MonitorService.FaConc(m, fa, temp);
                m.FaDOn = (wasOn != 0);
            }
            switch (double.IsNaN(cRaw) ? 1 : 0)
            {
                case 1:
                    Tip("无法由 FA 算出 C，请先填好模型与尺子");
                    break;
                default:
                    d = -cRaw;
                    TxtFaD.Text = d.ToString("G7", CultureInfo.InvariantCulture);
                    ChkFaDOn.IsChecked = true;
                    lock (Hub.State.DataLock)
                    {
                        m.FaD = d;
                        m.FaDOn = true;
                    }
                    RebuildFa();
                    PaintFaBox(m);
                    Log("已抓零偏 d=" + TxtFaD.Text
                        + " （未加d的C中值 n=" + nMed.ToString(CultureInfo.InvariantCulture)
                        + " C=" + cRaw.ToString("G6", CultureInfo.InvariantCulture)
                        + " T=" + temp.ToString("F2", CultureInfo.InvariantCulture) + "）");
                    Hub.Hub_RecOp("FA", "抓零偏 d=" + TxtFaD.Text, CurTab());
                    Tip("已启用零偏 d=" + TxtFaD.Text + " ppm");
                    UiDirty = true;
                    break;
            }
        }

        /* 满度用扫描窗内 FA/温度中值。窗长≈平均秒 / 采样间隔。 */
        private int TakeFaMed(out double faMed, out double tMed, out int nUsed)
        {
            t_MonitorBuf m;
            RingBuffer<double> faBuf;
            RingBuffer<double> tBuf;
            double[] faA;
            double[] tA;
            int win;
            int ms;
            double sec;
            int n;
            int i;
            int k;
            double v;
            faMed = double.NaN;
            tMed = double.NaN;
            nUsed = 0;
            m = Hub.State.Monitor;
            ms = ParseInt(TxtInterval.Text, 500);
            ms = (ms < 50) ? 50 : ms;
            sec = ParseDouble(TxtFaFitSec.Text, 10);
            sec = (sec < 1.0) ? 1.0 : sec;
            win = (int)Math.Round(sec * 1000.0 / (double)ms);
            win = (win < 5) ? 5 : win;
            win = (win > 400) ? 400 : win;
            lock (Hub.State.DataLock)
            {
                faBuf = ((m.ChEn && m.ChToFa) ? m.FaStar : m.Fa);
                tBuf = m.Temperature;
                switch (((faBuf == null) || (faBuf.Count < 1)) ? 1 : 0)
                {
                    case 1:
                        return 0;
                    default:
                        break;
                }
                n = (faBuf.Count < win) ? faBuf.Count : win;
                faA = new double[n];
                tA = new double[n];
                k = 0;
                for (i = faBuf.Count - n; i < faBuf.Count; i++)
                {
                    v = faBuf[i];
                    switch (double.IsNaN(v) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            faA[k] = v;
                            tA[k] = ((tBuf != null) && (i < tBuf.Count) && !double.IsNaN(tBuf[i]))
                                ? tBuf[i]
                                : (double.IsNaN(m.PendingTemp) ? m.LastTemperature : m.PendingTemp);
                            k++;
                            break;
                    }
                }
            }
            switch (k < 1 ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    Array.Resize(ref faA, k);
                    Array.Resize(ref tA, k);
                    Array.Sort(faA);
                    Array.Sort(tA);
                    faMed = faA[k / 2];
                    tMed = tA[k / 2];
                    nUsed = k;
                    return 1;
            }
        }

        private int TakeFaPrime(out double faP)
        {
            t_MonitorBuf m;
            double fa;
            int ok;
            faP = double.NaN;
            ok = 0;
            m = Hub.State.Monitor;
            fa = m.PendingFa;
            switch ((m.ChEn && m.ChToFa) ? 1 : 0)
            {
                case 1:
                    fa = m.PendingFaStar;
                    break;
                default:
                    break;
            }
            switch ((double.IsNaN(fa) || (Math.Abs(fa) < 1.0e-9)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    faP = fa;
                    ok = 1;
                    break;
            }
            return ok;
        }

        private void BtnFaFitAdd_Click(object sender, RoutedEventArgs e)
        {
            double gas;
            double sec;
            switch (FaSampOn)
            {
                case 1:
                    StopFaSamp();
                    ShowFaFitPts();
                    Log("已停止采点");
                    Hub.Hub_RecOp("FA", "停止采点", CurTab());
                    break;
                default:
                    SyncFaParm();
                    gas = ParseDouble(TxtFaCalGas.Text, 0);
                    sec = ParseDouble(TxtFaFitSec.Text, 10);
                    sec = (sec < 2.0) ? 2.0 : sec;
                    sec = (sec > 60.0) ? 60.0 : sec;
                    TxtFaFitSec.Text = sec.ToString("G7", CultureInfo.InvariantCulture);
                    switch ((gas <= 0.0) || (!Hub.Monitor.Mon_IsRunning) ? 1 : 0)
                    {
                        case 1:
                            Tip((gas <= 0.0) ? "请先填标气 ppm" : "请先开始监控，再按平均秒采点");
                            break;
                        default:
                            FaSampOn = 1;
                            FaSampT0 = DateTime.Now;
                            FaSampSec = sec;
                            FaSampGas = gas;
                            FaSampSum = 0.0;
                            FaSampTemp = double.NaN;
                            FaSampTsum = 0.0;
                            FaSampTn = 0;
                            FaSampYsum = 0.0;
                            FaSampXsum = 0.0;
                            FaSampChN = 0;
                            FaSampMin = 1.0e99;
                            FaSampMax = -1.0e99;
                            FaSampN = 0;
                            BtnFaFitAdd.Content = "停止";
                            LblFaFitPts.Text = "采点中 0/" + sec.ToString("G4", CultureInfo.InvariantCulture)
                                + " s  n=0";
                            Log("开始采点 " + gas.ToString("G7", CultureInfo.InvariantCulture)
                                + " ppm  平均 " + sec.ToString("G4", CultureInfo.InvariantCulture) + " s");
                            Hub.Hub_RecOp("FA", "开始采点 " + gas.ToString("G7", CultureInfo.InvariantCulture) + " ppm", CurTab());
                            break;
                    }
                    break;
            }
        }

        private void StopFaSamp()
        {
            FaSampOn = 0;
            FaSampN = 0;
            FaSampSum = 0.0;
            FaSampTemp = double.NaN;
            FaSampTsum = 0.0;
            FaSampTn = 0;
            FaSampYsum = 0.0;
            FaSampXsum = 0.0;
            FaSampChN = 0;
            BtnFaFitAdd.Content = "采点";
        }

        private void AccFaFitSamp()
        {
            t_MonitorBuf m;
            t_FaFitPt pt;
            double faP;
            double sec;
            double mean;
            double tOne;
            double yMean;
            double xMean;
            int i;
            int hit;
            switch (FaSampOn)
            {
                case 0:
                    break;
                default:
                    m = Hub.State.Monitor;
                    faP = 0.0;
                    switch ((m.HasPendingSample && (TakeFaPrime(out faP) == 1)) ? 1 : 0)
                    {
                        case 1:
                            FaSampSum += faP;
                            switch (double.IsNaN(m.PendingTemp) ? 1 : 0)
                            {
                                case 0:
                                    FaSampTemp = m.PendingTemp;
                                    FaSampTsum += m.PendingTemp;
                                    FaSampTn += 1;
                                    break;
                                default:
                                    break;
                            }
                            switch ((double.IsNaN(m.PendingPa0) || double.IsNaN(m.PendingPa1)) ? 1 : 0)
                            {
                                case 0:
                                    FaSampYsum += m.PendingPa0;
                                    FaSampXsum += m.PendingPa1;
                                    FaSampChN += 1;
                                    break;
                                default:
                                    break;
                            }
                            FaSampMin = (faP < FaSampMin) ? faP : FaSampMin;
                            FaSampMax = (faP > FaSampMax) ? faP : FaSampMax;
                            FaSampN += 1;
                            break;
                        default:
                            break;
                    }
                    sec = (DateTime.Now - FaSampT0).TotalSeconds;
                    LblFaFitPts.Text = "采点中 " + sec.ToString("F1", CultureInfo.InvariantCulture)
                        + "/" + FaSampSec.ToString("G4", CultureInfo.InvariantCulture)
                        + " s  n=" + FaSampN.ToString(CultureInfo.InvariantCulture)
                        + ((FaSampN > 0)
                            ? ("  FA=" + (FaSampSum / FaSampN).ToString("G6", CultureInfo.InvariantCulture))
                            : "");
                    switch (sec >= FaSampSec ? 1 : 0)
                    {
                        case 1:
                            switch (FaSampN < 3 ? 1 : 0)
                            {
                                case 1:
                                    StopFaSamp();
                                    ShowFaFitPts();
                                    Tip("有效点数不足，请通标气并保持监控后再采");
                                    break;
                                default:
                                    mean = FaSampSum / FaSampN;
                                    tOne = (FaSampTn > 0) ? (FaSampTsum / FaSampTn) : m.PendingTemp;
                                    switch (double.IsNaN(tOne) ? 1 : 0)
                                    {
                                        case 1:
                                            tOne = double.IsNaN(FaSampTemp)
                                                ? ModbusRegisterMap.PtcT0 : FaSampTemp;
                                            break;
                                        default:
                                            break;
                                    }
                                    yMean = (FaSampChN > 0) ? (FaSampYsum / FaSampChN) : double.NaN;
                                    xMean = (FaSampChN > 0) ? (FaSampXsum / FaSampChN) : double.NaN;
                                    hit = -1;
                                    lock (Hub.State.DataLock)
                                    {
                                        for (i = 0; i < m.FaFitPts.Count; i++)
                                        {
                                            switch (Math.Abs(m.FaFitPts[i].Gas - FaSampGas) < 0.05 ? 1 : 0)
                                            {
                                                case 1:
                                                    switch ((FaSampGas <= 0.05)
                                                        && (Math.Abs(m.FaFitPts[i].Temp - tOne) >= 0.5) ? 1 : 0)
                                                    {
                                                        case 1:
                                                            break;
                                                        default:
                                                            hit = i;
                                                            break;
                                                    }
                                                    break;
                                                default:
                                                    break;
                                            }
                                        }
                                        switch (hit >= 0 ? 1 : 0)
                                        {
                                            case 1:
                                                m.FaFitPts[hit].FaP = mean;
                                                m.FaFitPts[hit].Temp = tOne;
                                                m.FaFitPts[hit].Y = yMean;
                                                m.FaFitPts[hit].X = xMean;
                                                m.FaFitPts[hit].N = FaSampN;
                                                break;
                                            default:
                                                pt = new t_FaFitPt();
                                                pt.Gas = FaSampGas;
                                                pt.FaP = mean;
                                                pt.Temp = tOne;
                                                pt.Y = yMean;
                                                pt.X = xMean;
                                                pt.N = FaSampN;
                                                m.FaFitPts.Add(pt);
                                                break;
                                        }
                                    }
                                    switch (((FaSampGas > 20.0) && (FaSampGas < 80.0)
                                        && ((FaSampMax - FaSampMin) > 0.001)) ? 1 : 0)
                                    {
                                        case 1:
                                            Log("50 ppm 附近 FA 极差 "
                                                + (FaSampMax - FaSampMin).ToString("G4", CultureInfo.InvariantCulture)
                                                + "，实时读数可能过不了 1%");
                                            break;
                                        default:
                                            break;
                                    }
                                    Log("拟合采点 " + FaSampGas.ToString("G7", CultureInfo.InvariantCulture)
                                        + " ppm  T=" + tOne.ToString("F2", CultureInfo.InvariantCulture)
                                        + "  FA=" + mean.ToString("G7", CultureInfo.InvariantCulture)
                                        + "  n=" + FaSampN.ToString(CultureInfo.InvariantCulture)
                                        + "  " + FaSampSec.ToString("G4", CultureInfo.InvariantCulture) + " s");
                                    Hub.Hub_RecOp("FA", "采点均值 " + FaSampGas.ToString("G7", CultureInfo.InvariantCulture) + " ppm", CurTab());
                                    StopFaSamp();
                                    ShowFaFitPts();
                                    UiDirty = true;
                                    SaveAppCfg();
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void BtnFaFitClr_Click(object sender, RoutedEventArgs e)
        {
            StopFaSamp();
            lock (Hub.State.DataLock)
            {
                Hub.State.Monitor.FaFitPts.Clear();
            }
            ShowFaFitPts();
            Log("已清除拟合采点");
            Hub.Hub_RecOp("FA", "清除采点", CurTab());
            UiDirty = true;
        }

        private void BtnFaFitCsv_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            StringBuilder sb;
            t_MonitorBuf m;
            t_FaFitPt pt;
            int n;
            int i;
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            m = Hub.State.Monitor;
            sb = new StringBuilder();
            sb.AppendLine("标气ppm,温度℃,参考,测量,FA,点数");
            lock (Hub.State.DataLock)
            {
                n = m.FaFitPts.Count;
                for (i = 0; i < n; i++)
                {
                    pt = m.FaFitPts[i];
                    sb.Append(pt.Gas.ToString("G7", CultureInfo.InvariantCulture));
                    sb.Append(',');
                    sb.Append(pt.Temp.ToString("F2", CultureInfo.InvariantCulture));
                    sb.Append(',');
                    sb.Append(FaCsvNum(pt.Y));
                    sb.Append(',');
                    sb.Append(FaCsvNum(pt.X));
                    sb.Append(',');
                    sb.Append(pt.FaP.ToString("G7", CultureInfo.InvariantCulture));
                    sb.Append(',');
                    sb.AppendLine(pt.N.ToString(CultureInfo.InvariantCulture));
                }
            }
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    Tip("还没有采点");
                    return;
                default:
                    break;
            }
            dlg = new SaveFileDialog
            {
                Filter = "CSV|*.csv",
                FileName = "浓度采点_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".csv"
            };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    Log("采点文件 " + dlg.FileName);
                    Hub.Hub_RecOp("FA", "生成采点文件", CurTab());
                    Tip("已保存: " + dlg.FileName);
                    break;
                default:
                    break;
            }
        }

        private static string FaCsvNum(double v)
        {
            string s;
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 1:
                    s = "";
                    break;
                default:
                    s = v.ToString("G7", CultureInfo.InvariantCulture);
                    break;
            }
            return s;
        }

        private void BtnFaFitCsvLoad_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg;
            string body;
            List<t_FaFitPt> pts;
            int skip;
            int n;
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            dlg = new OpenFileDialog { Filter = "CSV 或算法文件|*.csv;*.json|CSV|*.csv|JSON|*.json" };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            try
            {
                body = File.ReadAllText(dlg.FileName, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Tip("打不开采点文件: " + ex.Message);
                return;
            }
            pts = ReadFaPtsFile(body, out skip);
            n = (pts != null) ? pts.Count : 0;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    Tip("文件里没有可用的采点");
                    return;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                Hub.State.Monitor.FaFitPts.Clear();
                Hub.State.Monitor.FaFitPts.AddRange(pts);
            }
            ShowFaFitPts();
            UiDirty = true;
            SaveAppCfg();
            Log("从文件取点 " + n.ToString(CultureInfo.InvariantCulture)
                + " 个，跳过 " + skip.ToString(CultureInfo.InvariantCulture)
                + "  " + FaFitTempLine());
            Hub.Hub_RecOp("FA", "从文件取点", CurTab());
            Tip("已取 " + n.ToString(CultureInfo.InvariantCulture)
                + " 个点，跳过 " + skip.ToString(CultureInfo.InvariantCulture) + " 行。"
                + FaFitTempLine() + FaFitTempWarn());
        }

        private static List<t_FaFitPt> ReadFaPtsFile(string body, out int skip)
        {
            List<t_FaFitPt> pts;
            t_FaAlgoFile algo;
            string t;
            int i;
            skip = 0;
            pts = new List<t_FaFitPt>();
            t = (body != null) ? body.TrimStart('\uFEFF', ' ', '\t', '\r', '\n') : "";
            switch ((t.Length > 0) && (t[0] == '{') ? 1 : 0)
            {
                case 1:
                    try
                    {
                        algo = JsonSerializer.Deserialize<t_FaAlgoFile>(t, PackOpt());
                    }
                    catch
                    {
                        algo = null;
                    }
                    switch ((algo != null) && (algo.Pts != null) ? 1 : 0)
                    {
                        case 1:
                            for (i = 0; i < algo.Pts.Length; i++)
                            {
                                switch ((algo.Pts[i] == null) || (algo.Pts[i].Gas < 0.0) ? 1 : 0)
                                {
                                    case 1:
                                        skip = skip + 1;
                                        break;
                                    default:
                                        pts.Add(algo.Pts[i]);
                                        break;
                                }
                            }
                            break;
                        default:
                            skip = skip + 1;
                            break;
                    }
                    break;
                default:
                    pts = ReadFaPtsCsv(t, out skip);
                    break;
            }
            return pts;
        }

        private static List<t_FaFitPt> ReadFaPtsCsv(string body, out int skip)
        {
            List<t_FaFitPt> pts;
            string[] lines;
            string[] col;
            t_FaFitPt pt;
            double gas;
            double fa;
            int i;
            fa = 0.0;
            int n;
            skip = 0;
            pts = new List<t_FaFitPt>();
            lines = (body != null) ? body.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries) : new string[0];
            for (i = 0; i < lines.Length; i++)
            {
                col = lines[i].Split(',');
                n = col.Length;
                switch (n < 5 ? 1 : 0)
                {
                    case 1:
                        skip = skip + ((col[0].IndexOf("标气", StringComparison.Ordinal) >= 0) ? 0 : 1);
                        break;
                    default:
                        switch (FaCsvDbl(col[0], out gas) && FaCsvDbl(col[4], out fa) && (gas >= 0.0) ? 1 : 0)
                        {
                            case 0:
                                skip = skip + ((col[0].IndexOf("标气", StringComparison.Ordinal) >= 0) ? 0 : 1);
                                break;
                            default:
                                pt = new t_FaFitPt();
                                pt.Gas = gas;
                                pt.FaP = fa;
                                pt.Temp = FaCsvDblOr(n > 1 ? col[1] : "", 25.0);
                                pt.Y = FaCsvDblOrNaN(n > 2 ? col[2] : "");
                                pt.X = FaCsvDblOrNaN(n > 3 ? col[3] : "");
                                pt.N = (int)FaCsvDblOr(n > 5 ? col[5] : "", 0.0);
                                pts.Add(pt);
                                break;
                        }
                        break;
                }
            }
            return pts;
        }

        private static bool FaCsvDbl(string s, out double v)
        {
            string t;
            int ok;
            v = 0.0;
            t = (s != null) ? s.Trim().Trim('"') : "";
            switch (t.Length == 0 ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    break;
            }
            ok = double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? 1 : 0;
            switch (ok)
            {
                case 0:
                    ok = double.TryParse(t, NumberStyles.Float, CultureInfo.CurrentCulture, out v) ? 1 : 0;
                    break;
                default:
                    break;
            }
            return ok != 0;
        }

        private static double FaCsvDblOr(string s, double def)
        {
            double v;
            switch (FaCsvDbl(s, out v) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    v = def;
                    break;
            }
            return v;
        }

        private static double FaCsvDblOrNaN(string s)
        {
            double v;
            switch (FaCsvDbl(s, out v) ? 1 : 0)
            {
                case 0:
                    v = double.NaN;
                    break;
                default:
                    break;
            }
            return v;
        }

        private static JsonSerializerOptions PackOpt()
        {
            JsonSerializerOptions opt;
            opt = new JsonSerializerOptions();
            opt.IncludeFields = true;
            opt.WriteIndented = true;
            return opt;
        }

        private t_FaAlgoFile TakeFaAlgo()
        {
            t_FaAlgoFile f;
            t_MonitorBuf m;
            int n;
            int i;
            SyncFaParm();
            SyncChParm();
            m = Hub.State.Monitor;
            f = new t_FaAlgoFile();
            f.ChEn = (ChkChCorr.IsChecked == true) ? 1 : 0;
            f.ChToFa = (ChkChToFa.IsChecked == true) ? 1 : 0;
            f.ChMode = ChModeIdx(CmbChMode.SelectedIndex);
            f.ChT0 = ParseDouble(TxtChT0.Text, 25);
            f.ChY0 = m.Pa0Y0;
            f.ChYk1 = m.Pa0K1;
            f.ChYk2 = m.Pa0K2;
            f.ChX0 = m.Pa1X0;
            f.ChXk1 = m.Pa1K1;
            f.ChXk2 = m.Pa1K2;
            f.R0 = ParseDouble(TxtRZero.Text, 0);
            f.Cmode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            f.Alpha = ParseDouble(TxtFaAlpha.Text, 0.001);
            f.AlphaPhys = m.FaAlphaPhys;
            f.AlphaFit = m.FaAlphaFit;
            f.FitA = ParseDouble(TxtFaFitA.Text, 0);
            f.FitB = ParseDouble(TxtFaFitB.Text, 0);
            f.FitC = ParseDouble(TxtFaFitC.Text, 0);
            f.PhysSpan = ParseDouble(TxtFaPhysSpan.Text, 0);
            f.PhysB = ParseDouble(TxtFaPhysB.Text, 0);
            f.PhysC = ParseDouble(TxtFaPhysC.Text, 0);
            f.Gain = ParseDouble(TxtFaGain.Text, 0);
            f.GainFit = m.FaGainFit;
            f.GainPhys = m.FaGainPhys;
            f.CalGas = ParseDouble(TxtFaCalGas.Text, 50);
            f.AvgSec = ParseDouble(TxtFaFitSec.Text, 10);
            f.DOn = (ChkFaDOn.IsChecked == true) ? 1 : 0;
            f.D = ParseDouble(TxtFaD.Text, 0);
            f.ExpOn = (ChkFaExp.IsChecked == true) ? 1 : 0;
            f.ExpT0 = ParseDouble(TxtFaExpT0.Text, 24.1);
            f.ExpZ = ParseDouble(TxtFaExpZ.Text, 0);
            f.ExpA = ParseDouble(TxtFaExpA.Text, 0);
            f.ExpSpan = ParseDouble(TxtFaExpSpan.Text, 10000);
            f.QuadOn = (ChkFaQuad.IsChecked == true) ? 1 : 0;
            f.QuadT0 = ParseDouble(TxtFaQuadT0.Text, 25);
            f.A0 = ParseDouble(TxtFaQuadA0.Text, 0);
            f.A1 = ParseDouble(TxtFaQuadA1.Text, 0);
            f.A2 = ParseDouble(TxtFaQuadA2.Text, 0);
            f.Bt0 = ParseDouble(TxtFaQuadBt0.Text, 0);
            f.Bt1 = ParseDouble(TxtFaQuadBt1.Text, 0);
            f.SplitFa = ParseDouble(TxtSplitFa.Text, 0.255);
            f.SplitGas = ParseDouble(TxtSplitGas.Text, 100);
            f.SplitFa0 = ParseDouble(TxtSplitFa0.Text, 0);
            f.SplitLoRank = CmbSplitRank.SelectedIndex + 1;
            f.SplitLoKind = ((CmbSplitLoKind != null) && (CmbSplitLoKind.SelectedIndex == 0)) ? 0 : 1;
            f.SplitLoPolyA = ParseDouble((TxtSplitLoPolyA != null) ? TxtSplitLoPolyA.Text : "0", 0);
            f.SplitLoPolyB = ParseDouble((TxtSplitLoPolyB != null) ? TxtSplitLoPolyB.Text : "0", 0);
            f.SplitLoPolyC = ParseDouble((TxtSplitLoPolyC != null) ? TxtSplitLoPolyC.Text : "0", 0);
            f.SplitLoA = ParseDouble(TxtSplitLoA.Text, 0);
            f.SplitLoB = ParseDouble(TxtSplitLoB.Text, 0);
            f.SplitLoC = ParseDouble(TxtSplitLoC.Text, 0);
            f.SplitHiSpan = ParseDouble(TxtSplitHiSpan.Text, 0);
            f.SplitHiB = ParseDouble(TxtSplitHiB.Text, 0);
            f.SplitHiC = ParseDouble(TxtSplitHiC.Text, 0);
            f.SplitSpanFree = (ChkSplitSpan.IsChecked == true) ? 1 : 0;
            TakeAlgoPtc(f);
            lock (Hub.State.DataLock)
            {
                n = m.FaFitPts.Count;
                f.Pts = new t_FaFitPt[n];
                for (i = 0; i < n; i++)
                {
                    f.Pts[i] = m.FaFitPts[i];
                }
                n = m.FaExpPts.Count;
                f.ExpPts = new t_FaExpPt[n];
                for (i = 0; i < n; i++)
                {
                    f.ExpPts[i] = m.FaExpPts[i];
                }
            }
            return f;
        }

        private t_AppConfig AlgoToCfg(t_FaAlgoFile f, out int skip)
        {
            t_AppConfig cfg;
            List<t_FaFitPt> pts;
            List<t_FaExpPt> exps;
            int i;
            int n;
            cfg = new t_AppConfig();
            skip = 0;
            try
            {
                cfg.ChEn = f.ChEn != 0;
                cfg.ChToFa = f.ChToFa != 0;
                cfg.ChMode = f.ChMode;
                cfg.ChT0 = f.ChT0;
                cfg.ChY0 = f.ChY0;
                cfg.ChYk1 = f.ChYk1;
                cfg.ChYk2 = f.ChYk2;
                cfg.ChX0 = f.ChX0;
                cfg.ChXk1 = f.ChXk1;
                cfg.ChXk2 = f.ChXk2;
                cfg.FaRZero = f.R0;
                cfg.FaCmode = f.Cmode;
                cfg.FaAlpha = f.Alpha;
                cfg.FaAlphaPhys = f.AlphaPhys;
                cfg.FaAlphaFit = f.AlphaFit;
                cfg.FaFitA = f.FitA;
                cfg.FaFitB = f.FitB;
                cfg.FaK0 = f.FitC;
                cfg.FaPhysSpan = f.PhysSpan;
                cfg.FaPhysB = f.PhysB;
                cfg.FaPhysC = f.PhysC;
                cfg.FaGain = f.Gain;
                cfg.FaGainFit = f.GainFit;
                cfg.FaGainPhys = f.GainPhys;
                cfg.FaCalGas = f.CalGas;
                cfg.FaFitAvgSec = f.AvgSec;
                cfg.FaDOn = f.DOn != 0;
                cfg.FaD = f.D;
                cfg.FaExpOn = f.ExpOn != 0;
                cfg.FaExpT0 = f.ExpT0;
                cfg.FaExpZ = f.ExpZ;
                cfg.FaExpAlpha = f.ExpA;
                cfg.FaExpSpan = f.ExpSpan;
                cfg.FaQuadOn = f.QuadOn != 0;
                cfg.FaQuadT0 = f.QuadT0;
                cfg.FaQuadA0 = f.A0;
                cfg.FaQuadA1 = f.A1;
                cfg.FaQuadA2 = f.A2;
                cfg.FaQuadBt0 = f.Bt0;
                cfg.FaQuadBt1 = f.Bt1;
                cfg.SplitFa = f.SplitFa;
                cfg.SplitGas = f.SplitGas;
                cfg.SplitFa0 = f.SplitFa0;
                cfg.SplitLoRank = f.SplitLoRank;
                cfg.SplitLoKind = f.SplitLoKind;
                cfg.SplitLoPolyA = f.SplitLoPolyA;
                cfg.SplitLoPolyB = f.SplitLoPolyB;
                cfg.SplitLoPolyC = f.SplitLoPolyC;
                cfg.SplitLoA = f.SplitLoA;
                cfg.SplitLoB = f.SplitLoB;
                cfg.SplitLoC = f.SplitLoC;
                cfg.SplitHiSpan = f.SplitHiSpan;
                cfg.SplitHiB = f.SplitHiB;
                cfg.SplitHiC = f.SplitHiC;
                cfg.SplitSpanFree = f.SplitSpanFree != 0;
            }
            catch
            {
                skip = skip + 1;
            }
            pts = new List<t_FaFitPt>();
            n = (f.Pts != null) ? f.Pts.Length : 0;
            for (i = 0; i < n; i++)
            {
                try
                {
                    switch ((f.Pts[i] == null) || (f.Pts[i].Gas < 0.0) ? 1 : 0)
                    {
                        case 1:
                            skip = skip + 1;
                            break;
                        default:
                            pts.Add(f.Pts[i]);
                            break;
                    }
                }
                catch
                {
                    skip = skip + 1;
                }
            }
            cfg.FaFitGas = new double[pts.Count];
            cfg.FaFitFaP = new double[pts.Count];
            cfg.FaFitT = new double[pts.Count];
            cfg.FaFitY = new double[pts.Count];
            cfg.FaFitX = new double[pts.Count];
            cfg.FaFitRole = new int[pts.Count];
            for (i = 0; i < pts.Count; i++)
            {
                cfg.FaFitGas[i] = pts[i].Gas;
                cfg.FaFitFaP[i] = pts[i].FaP;
                cfg.FaFitT[i] = pts[i].Temp;
                cfg.FaFitY[i] = pts[i].Y;
                cfg.FaFitX[i] = pts[i].X;
                cfg.FaFitRole[i] = pts[i].Role;
            }
            exps = new List<t_FaExpPt>();
            n = (f.ExpPts != null) ? f.ExpPts.Length : 0;
            for (i = 0; i < n; i++)
            {
                try
                {
                    switch (f.ExpPts[i] == null ? 1 : 0)
                    {
                        case 1:
                            skip = skip + 1;
                            break;
                        default:
                            exps.Add(f.ExpPts[i]);
                            break;
                    }
                }
                catch
                {
                    skip = skip + 1;
                }
            }
            cfg.FaExpPtGas = new double[exps.Count];
            cfg.FaExpPtFa = new double[exps.Count];
            cfg.FaExpPtT = new double[exps.Count];
            cfg.FaExpPtN = new int[exps.Count];
            cfg.FaExpPtUse = new int[exps.Count];
            for (i = 0; i < exps.Count; i++)
            {
                cfg.FaExpPtGas[i] = exps[i].Gas;
                cfg.FaExpPtFa[i] = exps[i].FaP;
                cfg.FaExpPtT[i] = exps[i].Temp;
                cfg.FaExpPtN[i] = exps[i].N;
                cfg.FaExpPtUse[i] = exps[i].Use;
            }
            return cfg;
        }

        private void TakeAlgoPtc(t_FaAlgoFile f)
        {
            string r25;
            string alpha;
            string bh;
            string bl;
            int ok;
            r25 = "";
            alpha = "";
            bh = "";
            bl = "";
            ok = 0;
            switch ((TecPage != null) && (TecPage.Tec_PeekPtc(out r25, out alpha, out bh, out bl) == 1) ? 1 : 0)
            {
                case 1:
                    ok = 1;
                    break;
                default:
                    r25 = (TxtKtyR != null) ? (TxtKtyR.Text ?? "").Trim() : "";
                    alpha = (TxtKtyA != null) ? (TxtKtyA.Text ?? "").Trim() : "";
                    bh = (TxtKtyBh != null) ? (TxtKtyBh.Text ?? "").Trim() : "";
                    bl = (TxtKtyBl != null) ? (TxtKtyBl.Text ?? "").Trim() : "";
                    ok = ((r25.Length > 0) && (alpha.Length > 0)) ? 1 : 0;
                    break;
            }
            switch (ok)
            {
                case 1:
                    f.PtcR25 = ParseInt(r25, 0);
                    f.PtcA = ParseInt(alpha, 0);
                    f.PtcBh = ParseWord16(bh, 0);
                    f.PtcBl = ParseWord16(bl, 0);
                    f.PtcOk = (f.PtcR25 > 0) ? 1 : 0;
                    break;
                default:
                    f.PtcOk = 0;
                    break;
            }
        }

        private void ApplyAlgoPtc(t_FaAlgoFile f)
        {
            string r25;
            string alpha;
            string bh;
            string bl;
            switch ((f == null) || (f.PtcOk != 1) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            r25 = f.PtcR25.ToString(CultureInfo.InvariantCulture);
            alpha = f.PtcA.ToString(CultureInfo.InvariantCulture);
            bh = TempCorr.PtcFmtHex16(f.PtcBh);
            bl = TempCorr.PtcFmtHex16(f.PtcBl);
            switch (TxtKtyR != null ? 1 : 0)
            {
                case 1:
                    TxtKtyR.Text = r25;
                    TxtKtyA.Text = alpha;
                    TxtKtyBh.Text = bh;
                    TxtKtyBl.Text = bl;
                    break;
                default:
                    break;
            }
            switch (TecPage != null ? 1 : 0)
            {
                case 1:
                    TecPage.Tec_SetPtc(r25, alpha, bh, bl);
                    break;
                default:
                    break;
            }
        }

        private int ReadLiveYxt(out double t, out double y, out double x)
        {
            t_MonitorBuf m;
            short tr;
            short yr;
            short xr;
            int ok;
            t = double.NaN;
            y = double.NaN;
            x = double.NaN;
            ok = 0;
            tr = 0;
            yr = 0;
            xr = 0;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                switch ((!double.IsNaN(m.PendingPa0) && !double.IsNaN(m.PendingPa1)
                    && !double.IsNaN(m.PendingTemp)) ? 1 : 0)
                {
                    case 1:
                        t = m.PendingTemp;
                        y = m.PendingPa0;
                        x = m.PendingPa1;
                        ok = 1;
                        break;
                    default:
                        break;
                }
            }
            switch ((ok == 0) && Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    switch ((Hub.Proto.TryReadOnce(ModbusRegisterMap.TempAddr, out tr) == 1)
                        && (Hub.Proto.TryReadOnce(ModbusRegisterMap.RefAmpAddr, out yr) == 1)
                        && (Hub.Proto.TryReadOnce(ModbusRegisterMap.ActAmpAddr, out xr) == 1) ? 1 : 0)
                    {
                        case 1:
                            t = tr / ModbusRegisterMap.TempScale;
                            y = yr;
                            x = xr;
                            ok = 1;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static int PredAmp(int mode, double t, double t0, double y0, double k1, double k2, out double hat)
        {
            double star;
            int ok;
            hat = double.NaN;
            ok = 0;
            switch (Math.Abs(y0) > 1.0e-6 ? 1 : 0)
            {
                case 1:
                    TempCorr.AmpEval(mode, 0.0, t, t0, y0, k1, k2, out hat, out star);
                    ok = double.IsNaN(hat) ? 0 : 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static int AmpClose(double live, double pred)
        {
            double tol;
            double d;
            int ok;
            ok = 0;
            switch ((double.IsNaN(live) || double.IsNaN(pred)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    d = Math.Abs(live - pred);
                    tol = 0.015 * Math.Abs(pred);
                    tol = (tol < 80.0) ? 80.0 : tol;
                    ok = (d <= tol) ? 1 : 0;
                    break;
            }
            return ok;
        }

        private int AskAmpMatch(string title, int liveOk, int predOk, double t,
            double yLive, double xLive, double yHat, double xHat)
        {
            string msg;
            int go;
            go = 0;
            switch ((liveOk == 0) || (predOk == 0) ? 1 : 0)
            {
                case 1:
                    msg = (liveOk == 0)
                        ? "读不到当前温度或参考/测量，无法判断是否同一支传感器。仍要导入？"
                        : "文件里没有通道系数，无法按当前温度推算参考/测量。仍要导入？";
                    go = (MessageBox.Show(msg, title, MessageBoxButton.YesNo) == MessageBoxResult.Yes) ? 1 : 0;
                    return go;
                default:
                    break;
            }
            switch (AmpClose(yLive, yHat) == 1 ? 1 : 0)
            {
                case 1:
                    switch (AmpClose(xLive, xHat) == 1 ? 1 : 0)
                    {
                        case 0:
                            Log(title + " 参考相近，测量差 "
                                + (xLive - xHat).ToString("F1", CultureInfo.InvariantCulture)
                                + "，测量受气体影响，仅提示");
                            Tip("参考相近，已按同一支传感器导入。测量与推算不一致，多半是气体不同。");
                            break;
                        default:
                            Log(title + " 参考/测量相近，直接导入  T="
                                + t.ToString("F1", CultureInfo.InvariantCulture)
                                + " 参考 " + yLive.ToString("F0", CultureInfo.InvariantCulture)
                                + "/" + yHat.ToString("F0", CultureInfo.InvariantCulture)
                                + " 测量 " + xLive.ToString("F0", CultureInfo.InvariantCulture)
                                + "/" + xHat.ToString("F0", CultureInfo.InvariantCulture));
                            break;
                    }
                    return 1;
                default:
                    break;
            }
            msg = "当前温度 " + t.ToString("F2", CultureInfo.InvariantCulture) + "℃\n"
                + "按文件通道公式推算后，参考与当前探头不一致。\n\n"
                + "参考  当前 " + yLive.ToString("F0", CultureInfo.InvariantCulture)
                + "    推算 " + yHat.ToString("F1", CultureInfo.InvariantCulture)
                + "    差 " + (yLive - yHat).ToString("F1", CultureInfo.InvariantCulture) + "\n"
                + "测量  当前 " + xLive.ToString("F0", CultureInfo.InvariantCulture)
                + "    推算 " + xHat.ToString("F1", CultureInfo.InvariantCulture)
                + "    差 " + (xLive - xHat).ToString("F1", CultureInfo.InvariantCulture)
                + "（测量受气体影响，仅供参考）\n\n"
                + "仍要导入？";
            go = (MessageBox.Show(msg, title, MessageBoxButton.YesNo) == MessageBoxResult.Yes) ? 1 : 0;
            return go;
        }

        private int ConfirmAlgoSensor(t_FaAlgoFile f)
        {
            double t;
            double y;
            double x;
            double yHat;
            double xHat;
            int liveOk;
            int predOk;
            int mode;
            double t0;
            t = double.NaN;
            y = double.NaN;
            x = double.NaN;
            yHat = double.NaN;
            xHat = double.NaN;
            liveOk = ReadLiveYxt(out t, out y, out x);
            mode = ChModeIdx(f.ChMode);
            t0 = (f.ChT0 > 0.0) ? f.ChT0 : 25.0;
            predOk = ((PredAmp(mode, t, t0, f.ChY0, f.ChYk1, f.ChYk2, out yHat) == 1)
                && (PredAmp(mode, t, t0, f.ChX0, f.ChXk1, f.ChXk2, out xHat) == 1)) ? 1 : 0;
            return AskAmpMatch("导入算法", liveOk, predOk, t, y, x, yHat, xHat);
        }

        private static int FindRegVal(t_RegFile file, ushort addr, out ushort val)
        {
            int i;
            int ok;
            val = 0;
            ok = 0;
            switch ((file == null) || (file.Items == null) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            for (i = 0; i < file.Items.Length; i++)
            {
                switch ((file.Items[i] != null) && (file.Items[i].Addr == addr) ? 1 : 0)
                {
                    case 1:
                        val = (ushort)file.Items[i].Val;
                        ok = 1;
                        i = file.Items.Length;
                        break;
                    default:
                        break;
                }
            }
            return ok;
        }

        private static int JoinOpt(t_RegFile file, ushort hiAddr, double scale, out double v)
        {
            ushort hi;
            ushort lo;
            int n;
            int ok;
            v = 0.0;
            ok = 0;
            hi = 0;
            lo = 0;
            switch ((FindRegVal(file, hiAddr, out hi) == 1)
                && (FindRegVal(file, (ushort)(hiAddr + 1), out lo) == 1) ? 1 : 0)
            {
                case 1:
                    n = TempCorr.PtcJoinI32(hi, lo);
                    v = TempCorr.OptUnpack(n, scale);
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private int ConfirmRegSensor(t_RegFile file)
        {
            double t;
            double y;
            double x;
            double yHat;
            double xHat;
            double t0;
            double y25;
            double m;
            double n;
            double x25;
            double a;
            double b;
            ushort rawT0;
            int liveOk;
            int predOk;
            t = double.NaN;
            y = double.NaN;
            x = double.NaN;
            yHat = double.NaN;
            xHat = double.NaN;
            t0 = 25.0;
            y25 = 0.0;
            m = 0.0;
            n = 0.0;
            x25 = 0.0;
            a = 0.0;
            b = 0.0;
            rawT0 = 0;
            liveOk = ReadLiveYxt(out t, out y, out x);
            switch (FindRegVal(file, ModbusRegisterMap.FitT0Addr, out rawT0) == 1 ? 1 : 0)
            {
                case 1:
                    t0 = rawT0 / ModbusRegisterMap.FitT0Scale;
                    t0 = (t0 > 0.0) ? t0 : 25.0;
                    break;
                default:
                    break;
            }
            predOk = ((JoinOpt(file, ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.OptAmpScale, out y25) == 1)
                && (JoinOpt(file, ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.OptAScale, out m) == 1)
                && (JoinOpt(file, ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.OptBScale, out n) == 1)
                && (JoinOpt(file, ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.OptAmpScale, out x25) == 1)
                && (JoinOpt(file, ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.OptAScale, out a) == 1)
                && (JoinOpt(file, ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.OptBScale, out b) == 1)
                && (PredAmp(TempCorr.ModeRat, t, t0, y25, m, n, out yHat) == 1)
                && (PredAmp(TempCorr.ModeRat, t, t0, x25, a, b, out xHat) == 1)) ? 1 : 0;
            return AskAmpMatch("导入寄存器", liveOk, predOk, t, y, x, yHat, xHat);
        }

        private int ConfirmPackSensor(t_ProbeCalPack pack)
        {
            double t;
            double y;
            double x;
            double yHat;
            double xHat;
            double t0;
            double y25;
            double m;
            double n;
            double x25;
            double a;
            double b;
            ushort rawT0;
            int liveOk;
            int predOk;
            t = double.NaN;
            y = double.NaN;
            x = double.NaN;
            yHat = double.NaN;
            xHat = double.NaN;
            t0 = 25.0;
            y25 = 0.0;
            m = 0.0;
            n = 0.0;
            x25 = 0.0;
            a = 0.0;
            b = 0.0;
            rawT0 = 0;
            liveOk = ReadLiveYxt(out t, out y, out x);
            switch (FindPackVal(pack, ModbusRegisterMap.FitT0Addr, out rawT0) == 1 ? 1 : 0)
            {
                case 1:
                    t0 = rawT0 / ModbusRegisterMap.FitT0Scale;
                    t0 = (t0 > 0.0) ? t0 : 25.0;
                    break;
                default:
                    break;
            }
            predOk = ((JoinPackOpt(pack, ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.OptAmpScale, out y25) == 1)
                && (JoinPackOpt(pack, ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.OptAScale, out m) == 1)
                && (JoinPackOpt(pack, ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.OptBScale, out n) == 1)
                && (JoinPackOpt(pack, ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.OptAmpScale, out x25) == 1)
                && (JoinPackOpt(pack, ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.OptAScale, out a) == 1)
                && (JoinPackOpt(pack, ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.OptBScale, out b) == 1)
                && (PredAmp(TempCorr.ModeRat, t, t0, y25, m, n, out yHat) == 1)
                && (PredAmp(TempCorr.ModeRat, t, t0, x25, a, b, out xHat) == 1)) ? 1 : 0;
            return AskAmpMatch("导入标定包", liveOk, predOk, t, y, x, yHat, xHat);
        }

        private static int FindPackVal(t_ProbeCalPack pack, ushort addr, out ushort val)
        {
            int i;
            val = 0;
            switch ((pack == null) || (pack.Regs == null) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            for (i = 0; i < pack.Regs.Count; i++)
            {
                switch ((pack.Regs[i] != null) && (pack.Regs[i].Addr == addr) ? 1 : 0)
                {
                    case 1:
                        val = pack.Regs[i].Val;
                        return 1;
                    default:
                        break;
                }
            }
            return 0;
        }

        private static int JoinPackOpt(t_ProbeCalPack pack, ushort hiAddr, double scale, out double v)
        {
            ushort hi;
            ushort lo;
            int raw;
            v = 0.0;
            hi = 0;
            lo = 0;
            switch ((FindPackVal(pack, hiAddr, out hi) == 1)
                && (FindPackVal(pack, (ushort)(hiAddr + 1), out lo) == 1) ? 1 : 0)
            {
                case 1:
                    raw = TempCorr.PtcJoinI32(hi, lo);
                    v = TempCorr.OptUnpack(raw, scale);
                    return 1;
                default:
                    return 0;
            }
        }

        private void ApplyRegPtcFromFile(t_RegFile file)
        {
            ushort r25;
            ushort alpha;
            ushort bh;
            ushort bl;
            string rs;
            string als;
            string bhs;
            string bls;
            r25 = 0;
            alpha = 0;
            bh = 0;
            bl = 0;
            switch ((FindRegVal(file, ModbusRegisterMap.KtyR25Addr, out r25) == 1)
                && (FindRegVal(file, ModbusRegisterMap.KtyAAddr, out alpha) == 1)
                && (FindRegVal(file, ModbusRegisterMap.KtyBhAddr, out bh) == 1)
                && (FindRegVal(file, ModbusRegisterMap.KtyBlAddr, out bl) == 1) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            rs = r25.ToString(CultureInfo.InvariantCulture);
            als = ((short)alpha).ToString(CultureInfo.InvariantCulture);
            bhs = TempCorr.PtcFmtHex16(bh);
            bls = TempCorr.PtcFmtHex16(bl);
            switch (TxtKtyR != null ? 1 : 0)
            {
                case 1:
                    TxtKtyR.Text = rs;
                    TxtKtyA.Text = als;
                    TxtKtyBh.Text = bhs;
                    TxtKtyBl.Text = bls;
                    break;
                default:
                    break;
            }
            switch (TecPage != null ? 1 : 0)
            {
                case 1:
                    TecPage.Tec_SetPtc(rs, als, bhs, bls);
                    break;
                default:
                    break;
            }
        }

        private void BtnFaAlgoSave_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_FaAlgoFile f;
            string body;
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            f = TakeFaAlgo();
            body = JsonSerializer.Serialize(f, PackOpt());
            dlg = new SaveFileDialog
            {
                Filter = "JSON|*.json",
                FileName = "浓度算法_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".json"
            };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    File.WriteAllText(dlg.FileName, body, Encoding.UTF8);
                    Log("已保存浓度算法 " + dlg.FileName);
                    Hub.Hub_RecOp("FA", "保存算法", CurTab());
                    Tip("已保存: " + dlg.FileName);
                    break;
                default:
                    break;
            }
        }

        private void BtnFaAlgoLoad_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg;
            t_FaAlgoFile f;
            t_AppConfig cfg;
            string body;
            int skip;
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            dlg = new OpenFileDialog { Filter = "JSON|*.json" };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            try
            {
                body = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                f = JsonSerializer.Deserialize<t_FaAlgoFile>(body, PackOpt());
            }
            catch (Exception ex)
            {
                Tip("打不开算法文件: " + ex.Message);
                return;
            }
            switch ((f == null) || (f.Kind != "sf6-fa-algo") ? 1 : 0)
            {
                case 1:
                    Tip("这不是浓度算法文件");
                    return;
                default:
                    break;
            }
            switch (ConfirmAlgoSensor(f))
            {
                case 0:
                    Tip("已放弃导入算法");
                    return;
                default:
                    break;
            }
            cfg = AlgoToCfg(f, out skip);
            try
            {
                FillFaTxt(cfg);
                ApplyAlgoPtc(f);
            }
            catch (Exception ex)
            {
                skip = skip + 1;
                Log("导入算法时有一项失败: " + ex.Message);
            }
            Log("已导入浓度算法，跳过 " + skip.ToString(CultureInfo.InvariantCulture) + " 项");
            Hub.Hub_RecOp("FA", "导入算法", CurTab());
            Tip("算法已导入。跳过 " + skip.ToString(CultureInfo.InvariantCulture) + " 项");
            UiDirty = true;
        }

        private async void BtnFaAlgoFromProbe_Click(object sender, RoutedEventArgs e)
        {
            t_CalCoef coef;
            switch (NewRegOn() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch (NeedLink() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            coef = new t_CalCoef();
            Tip("正在从探头导入浓度算法…");
            try
            {
                await Task.Run(() =>
                {
                    GrabCalCoef(coef);
                });
                ApplyCalCoef(coef);
                Hub.Hub_RecOp("FA", "一键导入", CurTab());
                Tip(CalCoefTip(coef));
            }
            catch (Exception ex)
            {
                Tip("从探头导入失败: " + ex.Message);
            }
        }

        private void BtnRegPackSave_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_RegFile file;
            t_RegW[] rows;
            t_RegFileItem it;
            int i;
            int n;
            rows = RegSaveList();
            file = new t_RegFile();
            n = 0;
            for (i = 0; i < rows.Length; i++)
            {
                switch ((rows[i].Addr == ModbusRegisterMap.ZeroAddr) && (rows[i].Val == 1) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        n = n + 1;
                        break;
                }
            }
            file.Items = new t_RegFileItem[n];
            n = 0;
            for (i = 0; i < rows.Length; i++)
            {
                switch ((rows[i].Addr == ModbusRegisterMap.ZeroAddr) && (rows[i].Val == 1) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        it = new t_RegFileItem();
                        it.Addr = rows[i].Addr;
                        it.Val = rows[i].Val;
                        it.Name = rows[i].Name ?? "";
                        file.Items[n] = it;
                        n = n + 1;
                        break;
                }
            }
            dlg = new SaveFileDialog
            {
                Filter = "JSON|*.json",
                FileName = "可写寄存器_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".json"
            };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(file, PackOpt()), Encoding.UTF8);
                    Log("已保存寄存器 " + dlg.FileName + "  共 " + n.ToString(CultureInfo.InvariantCulture)
                        + " 项，浓度算法保持寄存器已全部写入");
                    Hub.Hub_RecOp("写寄存器", "保存寄存器", CurTab());
                    Tip("已保存 " + n.ToString(CultureInfo.InvariantCulture) + " 项: " + dlg.FileName);
                    break;
                default:
                    break;
            }
        }

        private async void BtnRegPackLoad_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg;
            t_RegFile file;
            string body;
            List<ushort> bad;
            List<string> badName;
            int i;
            int k;
            int wrote;
            switch (NeedLink() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            dlg = new OpenFileDialog { Filter = "JSON|*.json" };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            try
            {
                body = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                file = JsonSerializer.Deserialize<t_RegFile>(body, PackOpt());
            }
            catch (Exception ex)
            {
                Tip("打不开寄存器文件: " + ex.Message);
                return;
            }
            switch ((file == null) || (file.Kind != "sf6-regs") || (file.Items == null) ? 1 : 0)
            {
                case 1:
                    Tip("这不是可写寄存器文件");
                    return;
                default:
                    break;
            }
            switch (ConfirmRegSensor(file))
            {
                case 0:
                    Tip("已放弃导入寄存器");
                    return;
                default:
                    break;
            }
            bad = new List<ushort>();
            badName = new List<string>();
            wrote = 0;
            Tip("正在导入寄存器…");
            await Task.Run(() =>
            {
                int j;
                int hit;
                ushort a;
                ushort v;
                for (j = 0; j < file.Items.Length; j++)
                {
                    switch ((file.Items[j] == null) ? 1 : 0)
                    {
                        case 1:
                            continue;
                        default:
                            break;
                    }
                    a = (ushort)file.Items[j].Addr;
                    v = (ushort)file.Items[j].Val;
                    switch ((a == ModbusRegisterMap.ZeroAddr) && (v == 1) ? 1 : 0)
                    {
                        case 1:
                            bad.Add(a);
                            badName.Add("0047 触发零点");
                            continue;
                        default:
                            break;
                    }
                    hit = 0;
                    for (k = 0; k < 3; k++)
                    {
                        switch (Hub.Proto.TryWriteOnce(a, v))
                        {
                            case 1:
                                hit = 1;
                                k = 3;
                                break;
                            default:
                                break;
                        }
                    }
                    switch (hit)
                    {
                        case 1:
                            wrote = wrote + 1;
                            break;
                        default:
                            bad.Add(a);
                            badName.Add(file.Items[j].Name ?? "");
                            break;
                    }
                }
            });
            for (i = 0; i < bad.Count; i++)
            {
                MarkRegWu(bad[i]);
                Log("导入跳过 0x" + bad[i].ToString("X4") + " " + badName[i]);
            }
            Log("寄存器导入 写入 " + wrote.ToString(CultureInfo.InvariantCulture)
                + "  跳过 " + bad.Count.ToString(CultureInfo.InvariantCulture));
            ApplyRegPtcFromFile(file);
            Hub.Hub_RecOp("写寄存器", "导入可写项", CurTab());
            Tip("写入 " + wrote.ToString(CultureInfo.InvariantCulture)
                + " 项，跳过 " + bad.Count.ToString(CultureInfo.InvariantCulture) + " 项");
        }

        private void MarkRegWu(ushort addr)
        {
            t_RegBox[] rows;
            int i;
            rows = RegReadList();
            for (i = 0; i < rows.Length; i++)
            {
                switch ((rows[i].Addr == addr) && (rows[i].Box != null) ? 1 : 0)
                {
                    case 1:
                        rows[i].Box.Text = "无";
                        break;
                    default:
                        break;
                }
            }
            switch (addr)
            {
                case ModbusRegisterMap.RefTcAmpHAddr:
                case ModbusRegisterMap.RefTcAmpLAddr:
                    TxtOptRefAmp.Text = "无";
                    break;
                case ModbusRegisterMap.RefTcAHAddr:
                case ModbusRegisterMap.RefTcALAddr:
                    TxtOptRefA.Text = "无";
                    break;
                case ModbusRegisterMap.RefTcBHAddr:
                case ModbusRegisterMap.RefTcBLAddr:
                    TxtOptRefB.Text = "无";
                    break;
                case ModbusRegisterMap.ActTcAmpHAddr:
                case ModbusRegisterMap.ActTcAmpLAddr:
                    TxtOptActAmp.Text = "无";
                    break;
                case ModbusRegisterMap.ActTcAHAddr:
                case ModbusRegisterMap.ActTcALAddr:
                    TxtOptActA.Text = "无";
                    break;
                case ModbusRegisterMap.ActTcBHAddr:
                case ModbusRegisterMap.ActTcBLAddr:
                    TxtOptActB.Text = "无";
                    break;
                case ModbusRegisterMap.PolyAHAddr:
                case ModbusRegisterMap.PolyALAddr:
                    TxtPolyA.Text = "无";
                    break;
                case ModbusRegisterMap.PolyBHAddr:
                case ModbusRegisterMap.PolyBLAddr:
                    TxtPolyB.Text = "无";
                    break;
                case ModbusRegisterMap.PolyCHAddr:
                case ModbusRegisterMap.PolyCLAddr:
                    TxtPolyC.Text = "无";
                    break;
                case ModbusRegisterMap.DriftA0HAddr:
                case ModbusRegisterMap.DriftA0LAddr:
                    TxtDriftA0.Text = "无";
                    break;
                case ModbusRegisterMap.DriftA1HAddr:
                case ModbusRegisterMap.DriftA1LAddr:
                    TxtDriftA1.Text = "无";
                    break;
                case ModbusRegisterMap.DriftA2HAddr:
                case ModbusRegisterMap.DriftA2LAddr:
                    TxtDriftA2.Text = "无";
                    break;
                case ModbusRegisterMap.DriftB0HAddr:
                case ModbusRegisterMap.DriftB0LAddr:
                    TxtDriftB0.Text = "无";
                    break;
                case ModbusRegisterMap.DriftB1HAddr:
                case ModbusRegisterMap.DriftB1LAddr:
                    TxtDriftB1.Text = "无";
                    break;
                default:
                    break;
            }
        }

        private void BtnFaFitGo_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            t_FaFitAns ans;
            double[] x;
            double[] y;
            double den;
            int n;
            int i;
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            SyncFaParm();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = 0;
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    n += (m.FaFitPts[i].Role == MonitorService.SplitOff) ? 0 : 1;
                }
                x = new double[n];
                y = new double[n];
                n = 0;
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    switch (m.FaFitPts[i].Role == MonitorService.SplitOff ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            x[n] = m.FaFitPts[i].FaP;
                            den = MonitorService.FaDens(m, m.FaFitPts[i].Temp);
                            y[n] = double.IsNaN(den) ? double.NaN : (m.FaFitPts[i].Gas / den);
                            n += 1;
                            break;
                    }
                }
            }
            ans = MonitorService.FitFaPoly(x, y, n);
            switch (ans.Ok)
            {
                case 1:
                    TxtFaFitA.Text = ans.A.ToString("G7", CultureInfo.InvariantCulture);
                    TxtFaFitB.Text = ans.B.ToString("G7", CultureInfo.InvariantCulture);
                    TxtFaFitC.Text = ans.C.ToString("G7", CultureInfo.InvariantCulture);
                    lock (Hub.State.DataLock)
                    {
                        m.FaFitA = ans.A;
                        m.FaFitB = ans.B;
                        m.FaK0 = ans.C;
                    }
                    PutFaGain(ModbusRegisterMap.FaSpanScale);
                    LblFaFitPts.Text = FaFitPtsLine() + "\n" + ans.Msg + "  " + FaFitTempLine() + FaFitTempWarn();
                    PushFaFitHist("自动拟合");
                    Log("三次项拟合 " + ans.Msg
                        + " a=" + ans.A.ToString("G7", CultureInfo.InvariantCulture)
                        + " b=" + ans.B.ToString("G7", CultureInfo.InvariantCulture)
                        + " c=" + ans.C.ToString("G7", CultureInfo.InvariantCulture));
                    Hub.Hub_RecOp("FA", "拟合三次项 " + ans.Msg, CurTab());
                    RebuildFa();
                    PaintFaBox(m);
                    UiDirty = true;
                    SaveAppCfg();
                    FillCalRegs(0);
                    Tip(ans.Msg + "  " + FaFitTempLine() + FaFitTempWarn() + "  已填寄存器框，未写探头");
                    break;
                default:
                    LblFaFitPts.Text = FaFitPtsLine() + "\n" + ans.Msg;
                    Tip(ans.Msg);
                    break;
            }
        }

        private void BtnFaInvGo_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            t_FaFitAns ans;
            double[] fa;
            double[] y;
            double den;
            double spanPad;
            double maxFa;
            int n;
            int i;
            switch (FaSampOn)
            {
                case 1:
                    Tip("请等采点结束，或先点停止");
                    return;
                default:
                    break;
            }
            SyncFaParm();
            m = Hub.State.Monitor;
            maxFa = 0.0;
            lock (Hub.State.DataLock)
            {
                n = 0;
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    n += (m.FaFitPts[i].Role == MonitorService.SplitOff) ? 0 : 1;
                }
                fa = new double[n];
                y = new double[n];
                n = 0;
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    switch (m.FaFitPts[i].Role == MonitorService.SplitOff ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            fa[n] = m.FaFitPts[i].FaP;
                            den = MonitorService.FaDens(m, m.FaFitPts[i].Temp);
                            y[n] = double.IsNaN(den) ? double.NaN : (m.FaFitPts[i].Gas / den);
                            switch ((!double.IsNaN(fa[n]) && (fa[n] > maxFa)) ? 1 : 0)
                            {
                                case 1:
                                    maxFa = fa[n];
                                    break;
                                default:
                                    break;
                            }
                            n += 1;
                            break;
                    }
                }
            }
            spanPad = 0.5;
            switch ((maxFa + spanPad) < 0.8 ? 1 : 0)
            {
                case 1:
                    spanPad = 0.8 - maxFa;
                    break;
                default:
                    break;
            }
            ans = MonitorService.FitSplitInv(fa, y, null, n, ParseDouble(TxtFaPhysSpan.Text, 0.5), 1, spanPad);
            switch (ans.Ok)
            {
                case 1:
                    TxtFaPhysB.Text = ans.A.ToString("G7", CultureInfo.InvariantCulture);
                    TxtFaPhysC.Text = ans.B.ToString("G7", CultureInfo.InvariantCulture);
                    TxtFaPhysSpan.Text = ans.C.ToString("G7", CultureInfo.InvariantCulture);
                    SyncFaParm();
                    LblFaInv.Text = ans.Msg.Replace("高段反演", "指数");
                    LblFaFitPts.Text = FaFitPtsLine() + "\n" + LblFaInv.Text + "  " + FaFitTempLine() + FaFitTempWarn();
                    Log("指数拟合 " + LblFaInv.Text
                        + " Span=" + ans.C.ToString("G7", CultureInfo.InvariantCulture)
                        + " b=" + ans.A.ToString("G7", CultureInfo.InvariantCulture)
                        + " c=" + ans.B.ToString("G7", CultureInfo.InvariantCulture));
                    Hub.Hub_RecOp("FA", "拟合指数 " + LblFaInv.Text, CurTab());
                    RebuildFa();
                    PaintFaBox(m);
                    UiDirty = true;
                    SaveAppCfg();
                    FillCalRegs(0);
                    Tip(LblFaInv.Text + "  " + FaFitTempLine() + FaFitTempWarn() + "  已填寄存器框，未写探头");
                    break;
                default:
                    LblFaInv.Text = ans.Msg;
                    LblFaFitPts.Text = FaFitPtsLine() + "\n" + ans.Msg;
                    Tip(ans.Msg);
                    break;
            }
        }

        private string FaFitTempLine()
        {
            t_MonitorBuf m;
            double tSum;
            double tMin;
            double tMax;
            int n;
            int i;
            string s;
            m = Hub.State.Monitor;
            tSum = 0.0;
            tMin = 1.0e99;
            tMax = -1.0e99;
            n = 0;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    switch ((m.FaFitPts[i].Role == MonitorService.SplitOff)
                        || double.IsNaN(m.FaFitPts[i].Temp) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            tSum += m.FaFitPts[i].Temp;
                            tMin = (m.FaFitPts[i].Temp < tMin) ? m.FaFitPts[i].Temp : tMin;
                            tMax = (m.FaFitPts[i].Temp > tMax) ? m.FaFitPts[i].Temp : tMax;
                            n += 1;
                            break;
                    }
                }
            }
            s = "";
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    s = "采点温度 " + (tSum / n).ToString("F2", CultureInfo.InvariantCulture) + "℃";
                    switch ((tMax - tMin) > 0.3 ? 1 : 0)
                    {
                        case 1:
                            s = s + "（" + tMin.ToString("F2", CultureInfo.InvariantCulture)
                                + "～" + tMax.ToString("F2", CultureInfo.InvariantCulture) + "）";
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

        private string FaFitTempWarn()
        {
            t_MonitorBuf m;
            double tFit;
            double tNow;
            double tSum;
            int n;
            int i;
            string s;
            m = Hub.State.Monitor;
            tSum = 0.0;
            n = 0;
            s = "";
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    switch ((m.FaFitPts[i].Role == MonitorService.SplitOff)
                        || double.IsNaN(m.FaFitPts[i].Temp) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            tSum += m.FaFitPts[i].Temp;
                            n += 1;
                            break;
                    }
                }
            }
            tFit = (n > 0) ? (tSum / n) : double.NaN;
            tNow = double.IsNaN(m.PendingTemp) ? m.LastTemperature : m.PendingTemp;
            switch ((!double.IsNaN(tFit) && !double.IsNaN(tNow) && (Math.Abs(tFit - tNow) > 2.0)) ? 1 : 0)
            {
                case 1:
                    s = "  当前温度 " + tNow.ToString("F2", CultureInfo.InvariantCulture)
                        + "℃，和采点温度差超过 2℃，这条曲线不能直接拿到当前温度用。";
                    break;
                default:
                    break;
            }
            return s;
        }

        private string FaFitPtsLine()
        {
            t_MonitorBuf m;
            string s;
            int i;
            int n;
            m = Hub.State.Monitor;
            s = "";
            lock (Hub.State.DataLock)
            {
                n = m.FaFitPts.Count;
                for (i = 0; i < n; i++)
                {
                    s += (i == 0) ? "" : "；";
                    s += m.FaFitPts[i].Gas.ToString("G4", CultureInfo.InvariantCulture) + " ppm  "
                        + m.FaFitPts[i].Temp.ToString("F2", CultureInfo.InvariantCulture) + "℃  FA="
                        + m.FaFitPts[i].FaP.ToString("G6", CultureInfo.InvariantCulture);
                    switch (m.FaFitPts[i].N > 0 ? 1 : 0)
                    {
                        case 1:
                            s += " n=" + m.FaFitPts[i].N.ToString(CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                }
            }
            switch (s.Length == 0 ? 1 : 0)
            {
                case 1:
                    s = "通不同浓度标气后点采点，按平均秒取 FA 均值。1 档只定 c，3 档才有 a、b。密度在 C′ 之后乘。";
                    break;
                default:
                    break;
            }
            return s;
        }

        private void ShowFaFitPts()
        {
            LblFaFitPts.Text = FaFitPtsLine();
            RefreshFaFitChecks();
            RefreshSplitPts();
        }

        private void RefreshFaFitChecks()
        {
            t_MonitorBuf m;
            List<t_FaFitPt> pts;
            t_FaFitPt pt;
            DockPanel row;
            CheckBox box;
            TextBlock lab;
            int i;
            switch (SpFaFitPts == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            pts = new List<t_FaFitPt>();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    pts.Add(m.FaFitPts[i]);
                }
            }
            pts.Sort(delegate (t_FaFitPt a, t_FaFitPt b) { return a.Gas.CompareTo(b.Gas); });
            FaFitListBusy = 1;
            SpFaFitPts.Children.Clear();
            for (i = 0; i < pts.Count; i++)
            {
                pt = pts[i];
                row = new DockPanel();
                row.Margin = new Thickness(0, 1, 0, 1);
                box = new CheckBox();
                box.Content = "参加";
                box.IsChecked = pt.Role != MonitorService.SplitOff;
                box.Tag = pt;
                box.Margin = new Thickness(0, 0, 8, 0);
                box.Checked += FaFitUse_Changed;
                box.Unchecked += FaFitUse_Changed;
                DockPanel.SetDock(box, Dock.Left);
                lab = new TextBlock();
                lab.Text = pt.Gas.ToString("G4", CultureInfo.InvariantCulture) + " ppm  "
                    + pt.Temp.ToString("F1", CultureInfo.InvariantCulture) + "℃  FA="
                    + pt.FaP.ToString("G5", CultureInfo.InvariantCulture);
                lab.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(box);
                row.Children.Add(lab);
                SpFaFitPts.Children.Add(row);
            }
            FaFitListBusy = 0;
        }

        private void FaFitUse_Changed(object sender, RoutedEventArgs e)
        {
            CheckBox box;
            t_FaFitPt pt;
            switch (FaFitListBusy)
            {
                case 1:
                    return;
                default:
                    break;
            }
            box = sender as CheckBox;
            pt = (box != null) ? (box.Tag as t_FaFitPt) : null;
            switch (pt == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (box.IsChecked == true ? 1 : 0)
            {
                case 1:
                    switch (pt.Role == MonitorService.SplitOff ? 1 : 0)
                    {
                        case 1:
                            pt.Role = MonitorService.SplitAuto;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    pt.Role = MonitorService.SplitOff;
                    break;
            }
            RefreshSplitPts();
            UiDirty = true;
        }

        private void ReadProbeSeg(t_MonitorBuf m)
        {
            int model;
            switch ((m == null) || (CmbConcModel == null) || (TxtInvBLo == null) || (TxtSegTh == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            model = CmbConcModel.SelectedIndex;
            m.ProbeModel = ((model >= 0) && (model <= 3)) ? model : 0;
            m.RegInvBLo = ParseDouble(TxtInvBLo.Text, 0);
            m.RegInvCLo = ParseDouble(TxtInvCLo.Text, 0);
            m.RegInvSpanLo = ParseDouble(TxtInvSpanLo.Text, 0);
            m.RegInvBHi = ParseDouble(TxtInvBHi.Text, 0);
            m.RegInvCHi = ParseDouble(TxtInvCHi.Text, 0);
            m.RegInvSpanHi = ParseDouble(TxtInvSpanHi.Text, 0);
            m.RegPolyALo = ParseDouble(TxtPolyALo.Text, 0);
            m.RegPolyBLo = ParseDouble(TxtPolyBLo.Text, 0);
            m.RegPolyCLo = ParseDouble(TxtPolyCLo.Text, 0);
            m.RegSegPpm = ParseDouble(TxtSegTh.Text, 100);
            m.RegGainLo = ParseDouble(TxtSegGainLo.Text, 10000);
            m.RegGainHi = ParseDouble(TxtSegGainHi.Text, 10000);
            m.RegHiZero = (TxtSegHiZero != null) ? ParseDouble(TxtSegHiZero.Text, 0) : m.RegHiZero;
            m.SplitGas = (m.RegSegPpm > 0.0) ? m.RegSegPpm : 100.0;
        }

        private void BtnSegThCal_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            double th;
            double fa;
            double t;
            double lo;
            double hi;
            double d;
            double neu;
            int g;
            m = Hub.State.Monitor;
            switch (Hub.Proto.IsConnected ? 0 : 1)
            {
                case 1:
                    MessageBox.Show("未连接探头");
                    return;
                default:
                    break;
            }
            ReadProbeSeg(m);
            th = (m.RegSegPpm > 0.0) ? m.RegSegPpm : 100.0;
            fa = m.PendingFa;
            t = m.LastTemperature;
            switch ((double.IsNaN(fa) || (fa <= 0.0)) ? 1 : 0)
            {
                case 1:
                    MessageBox.Show("还没有 FA，请先开始监测");
                    return;
                default:
                    break;
            }
            switch (MessageBox.Show(
                "通临界标气 " + th.ToString("F1", CultureInfo.InvariantCulture)
                + " ppm。写入低段满量程 0104，并把高段零点定在这个浓度。继续？",
                "临界校准", MessageBoxButton.YesNo) == MessageBoxResult.Yes ? 0 : 1)
            {
                case 1:
                    return;
                default:
                    break;
            }
            g = (int)Math.Round(m.RegGainLo);
            try
            {
                g = Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.SegGainLoAddr);
            }
            catch (Exception ex)
            {
                Log("读 0104 失败，用界面值: " + ex.Message);
            }
            switch (g < 0 ? 1 : 0)
            {
                case 1:
                    g = g & 0xFFFF;
                    break;
                default:
                    break;
            }
            switch (g < 1 ? 1 : 0)
            {
                case 1:
                    g = 10000;
                    break;
                default:
                    break;
            }
            m.RegGainLo = g;
            lo = MonitorService.SegSideCore(m, fa, t, 0);
            hi = MonitorService.SegSideCore(m, fa, t, 1);
            d = m.FaDOn ? m.FaD : 0.0;
            switch ((double.IsNaN(lo) || (Math.Abs(lo) < 1.0e-6) || double.IsNaN(hi)) ? 1 : 0)
            {
                case 1:
                    MessageBox.Show("当前低段或高段浓度算不出来");
                    return;
                default:
                    break;
            }
            neu = ((th - d) / lo) * g;
            switch ((neu < 0.0) || (neu > 65535.0) ? 1 : 0)
            {
                case 1:
                    MessageBox.Show("0104 超出 0～65535：" + neu.ToString("F0", CultureInfo.InvariantCulture));
                    return;
                default:
                    break;
            }
            g = (int)Math.Round(neu);
            try
            {
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.SegGainLoAddr, (ushort)g);
            }
            catch (Exception ex)
            {
                MessageBox.Show("写 0104 失败: " + ex.Message);
                return;
            }
            m.RegHiZero = th - hi;
            TxtSegGainLo.Text = g.ToString(CultureInfo.InvariantCulture);
            TxtSegHiZero.Text = m.RegHiZero.ToString("G7", CultureInfo.InvariantCulture);
            ReadProbeSeg(m);
            Log("临界校准 0104=" + g.ToString(CultureInfo.InvariantCulture)
                + " 高段零偏=" + m.RegHiZero.ToString("G7", CultureInfo.InvariantCulture));
            MessageBox.Show("已写 0104=" + g.ToString(CultureInfo.InvariantCulture)
                + "\n高段零偏 " + m.RegHiZero.ToString("G6", CultureInfo.InvariantCulture) + " ppm");
        }

        private int SegRegOn()
        {
            switch ((CmbConcModel != null) && (CmbConcModel.SelectedIndex >= 2) ? 1 : 0)
            {
                case 1:
                    return 1;
                default:
                    return 0;
            }
        }

        private int FitSegInvSide(t_MonitorBuf m, List<t_FaFitPt> use, int low)
        {
            t_FaFitAns ans;
            double[] fa;
            double[] y;
            double[] w;
            double den;
            int i;
            int n;
            n = use.Count;
            fa = new double[n];
            y = new double[n];
            w = new double[n];
            for (i = 0; i < n; i++)
            {
                den = MonitorService.FaDens(m, use[i].Temp);
                fa[i] = use[i].FaP;
                y[i] = double.IsNaN(den) ? double.NaN : (use[i].Gas / den);
                w[i] = 1.0 / (SplitTol(use[i].Gas) * SplitTol(use[i].Gas));
            }
            ans = MonitorService.FitSplitInv(fa, y, w, n, (low != 0) ? ParseDouble(TxtInvSpanLo.Text, 0.5) : m.SplitHiSpan, 1);
            switch (ans.Ok)
            {
                case 0:
                    return 0;
                default:
                    break;
            }
            switch (low)
            {
                case 1:
                    TxtInvBLo.Text = ans.A.ToString("G7", CultureInfo.InvariantCulture);
                    TxtInvCLo.Text = ans.B.ToString("G7", CultureInfo.InvariantCulture);
                    TxtInvSpanLo.Text = ans.C.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            ReadProbeSeg(m);
            Log(ans.Msg);
            return 1;
        }

        private void ReadSplitUi(t_MonitorBuf m)
        {
            int rank;
            switch ((TxtSplitFa == null) || (m == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    m.SplitFa = ParseDouble(TxtSplitFa.Text, 0.255);
                    m.SplitFa = (m.SplitFa > 0.0) ? m.SplitFa : 0.255;
                    m.SplitGas = ParseDouble(TxtSplitGas.Text, 100.0);
                    m.SplitGas = (m.SplitGas > 0.0) ? m.SplitGas : 100.0;
                    m.SplitFa0 = ParseDouble(TxtSplitFa0.Text, 0.0);
                    rank = CmbSplitRank.SelectedIndex + 1;
                    m.SplitLoRank = ((rank >= 1) && (rank <= 3)) ? rank : 3;
                    m.SplitLoKind = ((CmbSplitLoKind != null) && (CmbSplitLoKind.SelectedIndex == 0)) ? 0 : 1;
                    m.SplitLoPolyA = ParseDouble((TxtSplitLoPolyA != null) ? TxtSplitLoPolyA.Text : "0", 0.0);
                    m.SplitLoPolyB = ParseDouble((TxtSplitLoPolyB != null) ? TxtSplitLoPolyB.Text : "0", 0.0);
                    m.SplitLoPolyC = ParseDouble((TxtSplitLoPolyC != null) ? TxtSplitLoPolyC.Text : "0", 0.0);
                    m.SplitLoA = ParseDouble(TxtSplitLoA.Text, 0.0);
                    m.SplitLoB = ParseDouble(TxtSplitLoB.Text, 0.0);
                    m.SplitLoC = ParseDouble(TxtSplitLoC.Text, 0.0);
                    m.SplitHiSpan = ParseDouble(TxtSplitHiSpan.Text, 0.594914);
                    m.SplitHiB = ParseDouble(TxtSplitHiB.Text, 0.00707348);
                    m.SplitHiC = ParseDouble(TxtSplitHiC.Text, 0.864587);
                    m.SplitSpanFree = ChkSplitSpan.IsChecked == true;
                    break;
            }
        }

        private void WriteSplitLo(t_MonitorBuf m)
        {
            switch (TxtSplitLoPolyA != null ? 1 : 0)
            {
                case 1:
                    TxtSplitLoPolyA.Text = m.SplitLoPolyA.ToString("G7", CultureInfo.InvariantCulture);
                    TxtSplitLoPolyB.Text = m.SplitLoPolyB.ToString("G7", CultureInfo.InvariantCulture);
                    TxtSplitLoPolyC.Text = m.SplitLoPolyC.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            TxtSplitLoA.Text = m.SplitLoA.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitLoB.Text = m.SplitLoB.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitLoC.Text = m.SplitLoC.ToString("G7", CultureInfo.InvariantCulture);
        }

        private void CmbSplitLoKind_Changed(object sender, SelectionChangedEventArgs e)
        {
            int cubic;
            cubic = ((CmbSplitLoKind != null) && (CmbSplitLoKind.SelectedIndex == 0)) ? 1 : 0;
            switch (PanSplitLoPoly != null ? 1 : 0)
            {
                case 1:
                    PanSplitLoPoly.Visibility = (cubic == 1) ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            switch (PanSplitLoExp != null ? 1 : 0)
            {
                case 1:
                    PanSplitLoExp.Visibility = (cubic == 1) ? Visibility.Collapsed : Visibility.Visible;
                    break;
                default:
                    break;
            }
            switch ((Ready && (FaUiFill == 0) && (Hub != null) && (Hub.State.Monitor != null)) ? 1 : 0)
            {
                case 1:
                    Hub.State.Monitor.SplitLoKind = (cubic == 1) ? 0 : 1;
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void BtnSplitBoth_Click(object sender, RoutedEventArgs e)
        {
            BtnSplitLo_Click(sender, e);
            switch ((LblFaSplit != null) && ((LblFaSplit.Text ?? "").IndexOf("至少", StringComparison.Ordinal) >= 0) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            BtnSplitHi_Click(sender, e);
        }

        private void WriteSplitHi(t_MonitorBuf m)
        {
            TxtSplitHiSpan.Text = m.SplitHiSpan.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitHiB.Text = m.SplitHiB.ToString("G7", CultureInfo.InvariantCulture);
            TxtSplitHiC.Text = m.SplitHiC.ToString("G7", CultureInfo.InvariantCulture);
        }

        private static double SplitTol(double gas)
        {
            double tol;
            switch (Math.Abs(gas - 50.0) < 1.0 ? 1 : 0)
            {
                case 1:
                    tol = 0.5;
                    break;
                default:
                    switch (gas >= 500.0 ? 1 : 0)
                    {
                        case 1:
                            tol = (0.03 * gas);
                            tol = (tol < 20.0) ? 20.0 : tol;
                            break;
                        default:
                            tol = 0.05 * gas;
                            tol = (tol < 5.0) ? 5.0 : tol;
                            break;
                    }
                    break;
            }
            return tol;
        }

        private void BtnSplitLo_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            t_FaFitAns ans;
            List<t_FaFitPt> use;
            double[] fa;
            double[] y;
            double[] w;
            double den;
            string msg;
            int i;
            int n;
            m = Hub.State.Monitor;
            ReadSplitUi(m);
            ReadProbeSeg(m);
            use = SplitPick(m, 1);
            n = use.Count;
            switch (n < 2 ? 1 : 0)
            {
                case 1:
                    LblFaSplit.Text = "低端至少两档";
                    return;
                default:
                    break;
            }
            fa = new double[n];
            y = new double[n];
            w = new double[n];
            for (i = 0; i < n; i++)
            {
                den = MonitorService.FaDens(m, use[i].Temp);
                fa[i] = use[i].FaP;
                y[i] = double.IsNaN(den) ? double.NaN : (use[i].Gas / den);
                w[i] = 1.0;
            }
            switch (m.SplitLoKind == 0 ? 1 : 0)
            {
                case 1:
                    ans = MonitorService.FitFaPoly(fa, y, n);
                    switch (ans.Ok)
                    {
                        case 0:
                            LblFaSplit.Text = ans.Msg;
                            return;
                        default:
                            break;
                    }
                    m.SplitLoPolyA = ans.A;
                    m.SplitLoPolyB = ans.B;
                    m.SplitLoPolyC = ans.C;
                    msg = "低端三次项 " + ans.Msg;
                    break;
                default:
                    ans = MonitorService.FitSplitInv(fa, y, w, n, m.SplitLoA, 1, 0.5);
                    switch (ans.Ok)
                    {
                        case 0:
                            LblFaSplit.Text = ans.Msg;
                            return;
                        default:
                            break;
                    }
                    m.SplitLoB = ans.A;
                    m.SplitLoC = ans.B;
                    m.SplitLoA = ans.C;
                    msg = ans.Msg.Replace("高段反演", "低端指数");
                    break;
            }
            WriteSplitLo(m);
            LblFaSplit.Text = msg + "\n" + SplitCheckLine(m);
            Log(msg);
            UiDirty = true;
            SaveAppCfg();
            FillCalRegs(0);
        }

        private void BtnSplitHi_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            t_FaFitAns ans;
            List<t_FaFitPt> use;
            double[] fa;
            double[] y;
            double[] w;
            double den;
            double jump;
            string msg;
            int i;
            int n;
            m = Hub.State.Monitor;
            ReadSplitUi(m);
            ReadProbeSeg(m);
            use = SplitPick(m, 0);
            n = use.Count;
            switch (n < 2 ? 1 : 0)
            {
                case 1:
                    LblFaSplit.Text = "全程至少两档";
                    return;
                default:
                    break;
            }
            fa = new double[n];
            y = new double[n];
            w = new double[n];
            for (i = 0; i < n; i++)
            {
                den = MonitorService.FaDens(m, use[i].Temp);
                fa[i] = use[i].FaP;
                y[i] = double.IsNaN(den) ? double.NaN : (use[i].Gas / den);
                w[i] = (use[i].Gas + 0.05 >= m.SplitGas) ? 9.0 : 1.0;
            }
            ans = MonitorService.FitSplitInv(fa, y, w, n, m.SplitHiSpan, 1, 0.4);
            switch (ans.Ok)
            {
                case 0:
                    LblFaSplit.Text = ans.Msg;
                    return;
                default:
                    break;
            }
            m.SplitHiB = ans.A;
            m.SplitHiC = ans.B;
            m.SplitHiSpan = ans.C;
            WriteSplitHi(m);
            switch ((CmbConcModel != null) && (CmbConcModel.SelectedIndex >= 2) ? 1 : 0)
            {
                case 1:
                    TxtInvBHi.Text = ans.A.ToString("G7", CultureInfo.InvariantCulture);
                    TxtInvCHi.Text = ans.B.ToString("G7", CultureInfo.InvariantCulture);
                    TxtInvSpanHi.Text = ans.C.ToString("G7", CultureInfo.InvariantCulture);
                    ReadProbeSeg(m);
                    msg = ans.Msg;
                    break;
                default:
                    msg = ans.Msg.Replace("高段反演", "全程指数");
                    break;
            }
            jump = SplitJump(m);
            switch (double.IsNaN(jump) ? 1 : 0)
            {
                case 0:
                    msg += "  切换处差 " + jump.ToString("F2", CultureInfo.InvariantCulture) + " ppm";
                    break;
                default:
                    break;
            }
            LblFaSplit.Text = msg + "\n" + SplitCheckLine(m);
            Log(msg);
            UiDirty = true;
            SaveAppCfg();
            FillCalRegs(0);
        }

        private List<t_FaFitPt> SplitPick(t_MonitorBuf m, int low)
        {
            List<t_FaFitPt> raw;
            List<t_FaFitPt> use;
            t_FaFitPt pt;
            int i;
            int role;
            int take;
            raw = new List<t_FaFitPt>();
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    raw.Add(m.FaFitPts[i]);
                }
            }
            raw.Sort(delegate (t_FaFitPt a, t_FaFitPt b) { return a.Gas.CompareTo(b.Gas); });
            use = new List<t_FaFitPt>();
            for (i = 0; i < raw.Count; i++)
            {
                pt = raw[i];
                role = MonitorService.SplitRoleOf(pt, m.SplitGas);
                take = 0;
                switch (low)
                {
                    case 1:
                        take = ((role != MonitorService.SplitOff)
                            && ((role == MonitorService.SplitLow) || (role == MonitorService.SplitBoth)
                            || (pt.Gas <= (m.SplitGas + 0.5)))) ? 1 : 0;
                        break;
                    default:
                        take = (role != MonitorService.SplitOff) ? 1 : 0;
                        break;
                }
                switch ((take == 1) && (i > 0) && (pt.FaP <= raw[i - 1].FaP) ? 1 : 0)
                {
                    case 1:
                        Log(pt.Gas.ToString("G4", CultureInfo.InvariantCulture)
                            + " ppm 的 FA 不高于上一档，本次不参加");
                        take = 0;
                        break;
                    default:
                        break;
                }
                switch (take)
                {
                    case 1:
                        use.Add(pt);
                        break;
                    default:
                        break;
                }
            }
            return use;
        }

        private double SplitGasErr(t_MonitorBuf m, List<t_FaFitPt> use, double a, double b, double c, double gas)
        {
            double den;
            double pred;
            double g;
            int i;
            g = (m.FaGainFit > 1.0e-12) ? m.FaGainFit : ModbusRegisterMap.FaSpanScale;
            for (i = 0; i < use.Count; i++)
            {
                switch (Math.Abs(use[i].Gas - gas) < 1.0 ? 1 : 0)
                {
                    case 1:
                        den = MonitorService.FaDens(m, use[i].Temp);
                        pred = MonitorService.PolyPrime(use[i].FaP - m.SplitFa0, a, b, c);
                        pred = pred * den * (g / ModbusRegisterMap.FaSpanScale);
                        return pred - use[i].Gas;
                    default:
                        break;
                }
            }
            return double.NaN;
        }

        private double SplitJump(t_MonitorBuf m)
        {
            double lo;
            double hi;
            double den;
            double g;
            switch ((m.SplitHiSpan <= 0.0) || (m.SplitHiB <= 1.0e-8) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            den = MonitorService.FaDens(m, ModbusRegisterMap.PtcT0);
            g = (m.FaGainFit > 1.0e-12) ? m.FaGainFit : ModbusRegisterMap.FaSpanScale;
            lo = MonitorService.SplitLoPrime(m, SplitCritFa(m));
            hi = MonitorService.InvPrime(SplitCritFa(m), m.SplitHiSpan, m.SplitHiB, m.SplitHiC);
            switch ((double.IsNaN(lo) || double.IsNaN(hi) || double.IsNaN(den)) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    return (lo - hi) * den * (g / ModbusRegisterMap.FaSpanScale);
            }
        }

        private double SplitCritFa(t_MonitorBuf m)
        {
            t_FaFitPt pt;
            double fa;
            double best;
            int i;
            fa = m.SplitFa;
            best = 1.0e9;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    pt = m.FaFitPts[i];
                    switch (Math.Abs(pt.Gas - m.SplitGas) < best ? 1 : 0)
                    {
                        case 1:
                            best = Math.Abs(pt.Gas - m.SplitGas);
                            fa = pt.FaP;
                            break;
                        default:
                            break;
                    }
                }
            }
            switch (best < 1.0 ? 1 : 0)
            {
                case 1:
                    return fa;
                default:
                    return m.SplitFa;
            }
        }

        private string SplitCheckLine(t_MonitorBuf m)
        {
            StringBuilder sb;
            t_FaFitPt pt;
            double den;
            double pred;
            double err;
            double g;
            int i;
            int role;
            sb = new StringBuilder();
            g = (m.FaGainFit > 1.0e-12) ? m.FaGainFit : ModbusRegisterMap.FaSpanScale;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    pt = m.FaFitPts[i];
                    role = MonitorService.SplitRoleOf(pt, m.SplitGas);
                    switch (role == MonitorService.SplitOff ? 1 : 0)
                    {
                        case 0:
                            den = MonitorService.FaDens(m, pt.Temp);
                            pred = MonitorService.InvSegConc(m, pt.FaP, out role);
                            switch ((double.IsNaN(pred) || double.IsNaN(den)) ? 1 : 0)
                            {
                                case 1:
                                    break;
                                default:
                                    err = pred * den * (g / ModbusRegisterMap.FaSpanScale) - pt.Gas;
                                    sb.Append(pt.Gas.ToString("G4", CultureInfo.InvariantCulture));
                                    sb.Append(" 核查 ");
                                    sb.Append(err.ToString("F2", CultureInfo.InvariantCulture));
                                    sb.Append(" ppm  ");
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                }
            }
            return sb.ToString();
        }

        private void RefreshSplitPts()
        {
            t_MonitorBuf m;
            t_FaFitPt pt;
            DockPanel row;
            TextBlock lab;
            ComboBox box;
            int i;
            int role;
            string[] names;
            switch ((SpFaSplitPts == null) || (PnlFaSplit == null)
                || (PnlFaSplit.Visibility != Visibility.Visible) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            names = new string[] { "自动", "不参加", "低段", "高段", "两边" };
            SplitListBusy = 1;
            SpFaSplitPts.Children.Clear();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                for (i = 0; i < m.FaFitPts.Count; i++)
                {
                    pt = m.FaFitPts[i];
                    row = new DockPanel();
                    row.Margin = new Thickness(0, 2, 0, 2);
                    box = new ComboBox();
                    box.Width = 88;
                    box.Tag = pt;
                    box.ItemsSource = names;
                    role = pt.Role;
                    box.SelectedIndex = (role < 0) ? 0 : (role + 1);
                    box.SelectionChanged += SplitRole_Changed;
                    DockPanel.SetDock(box, Dock.Right);
                    lab = new TextBlock();
                    lab.Text = pt.Gas.ToString("G4", CultureInfo.InvariantCulture)
                        + " ppm  FA=" + pt.FaP.ToString("G5", CultureInfo.InvariantCulture);
                    lab.VerticalAlignment = VerticalAlignment.Center;
                    row.Children.Add(box);
                    row.Children.Add(lab);
                    SpFaSplitPts.Children.Add(row);
                }
            }
            SplitListBusy = 0;
        }

        private void SplitRole_Changed(object sender, SelectionChangedEventArgs e)
        {
            ComboBox box;
            t_FaFitPt pt;
            switch (SplitListBusy)
            {
                case 1:
                    return;
                default:
                    break;
            }
            box = sender as ComboBox;
            pt = (box != null) ? (box.Tag as t_FaFitPt) : null;
            switch ((pt == null) || (box.SelectedIndex < 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    pt.Role = box.SelectedIndex - 1;
                    RefreshFaFitChecks();
                    break;
            }
        }

        private void SaveFaFitPts(t_AppConfig cfg)
        {
            t_MonitorBuf m;
            int n;
            int i;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = m.FaFitPts.Count;
                cfg.FaFitGas = new double[n];
                cfg.FaFitFaP = new double[n];
                cfg.FaFitT = new double[n];
                cfg.FaFitY = new double[n];
                cfg.FaFitX = new double[n];
                cfg.FaFitRole = new int[n];
                for (i = 0; i < n; i++)
                {
                    cfg.FaFitGas[i] = m.FaFitPts[i].Gas;
                    cfg.FaFitFaP[i] = m.FaFitPts[i].FaP;
                    cfg.FaFitT[i] = m.FaFitPts[i].Temp;
                    cfg.FaFitY[i] = m.FaFitPts[i].Y;
                    cfg.FaFitX[i] = m.FaFitPts[i].X;
                    cfg.FaFitRole[i] = m.FaFitPts[i].Role;
                }
            }
        }

        private void SaveFaExpPts(t_AppConfig cfg)
        {
            t_MonitorBuf m;
            int n;
            int i;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = m.FaExpPts.Count;
                cfg.FaExpPtGas = new double[n];
                cfg.FaExpPtFa = new double[n];
                cfg.FaExpPtT = new double[n];
                cfg.FaExpPtN = new int[n];
                cfg.FaExpPtUse = new int[n];
                for (i = 0; i < n; i++)
                {
                    cfg.FaExpPtGas[i] = m.FaExpPts[i].Gas;
                    cfg.FaExpPtFa[i] = m.FaExpPts[i].FaP;
                    cfg.FaExpPtT[i] = m.FaExpPts[i].Temp;
                    cfg.FaExpPtN[i] = m.FaExpPts[i].N;
                    cfg.FaExpPtUse[i] = m.FaExpPts[i].Use;
                }
            }
        }

        private void BtnFaFitHistSave_Click(object sender, RoutedEventArgs e)
        {
            SyncFaParm();
            PushFaFitHist("手动保存");
            LblFaFitPts.Text = FaFitPtsLine() + "\n"
                + (((Hub.Cfg.FaFitHist != null) && (Hub.Cfg.FaFitHist.Count > 0))
                    ? ("已保存 " + Hub.Cfg.FaFitHist[0].Line()) : "已保存");
        }

        private void BtnFaFitHistLoad_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_FaFitSnap s;
            it = CmbFaFitHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_FaFitSnap) : null;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在拟合历史里选一项");
                    break;
                default:
                    ApplyFaFitSnap(s);
                    break;
            }
        }

        private void BtnFaFitHistDel_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_FaFitSnap s;
            int i;
            it = CmbFaFitHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_FaFitSnap) : null;
            EnsureFaFitHist();
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在拟合历史里选一项");
                    break;
                default:
                    i = Hub.Cfg.FaFitHist.IndexOf(s);
                    switch (i < 0 ? 1 : 0)
                    {
                        case 1:
                            Tip("该项已不在历史中");
                            break;
                        default:
                            Hub.Cfg.FaFitHist.RemoveAt(i);
                            FillFaFitHist();
                            LblFaFitPts.Text = FaFitPtsLine() + "\n已删除历史项";
                            Log("已删除拟合历史 " + s.Line());
                            Hub.Hub_RecOp("FA", "删除拟合历史", CurTab());
                            break;
                    }
                    break;
            }
        }

        private void EnsureFaFitHist()
        {
            switch (Hub.Cfg.FaFitHist == null ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.FaFitHist = new List<t_FaFitSnap>();
                    break;
                default:
                    break;
            }
        }

        private t_FaFitSnap TakeFaFitSnap(string why)
        {
            t_MonitorBuf m;
            t_FaFitSnap s;
            int n;
            int i;
            double tSum;
            m = Hub.State.Monitor;
            s = new t_FaFitSnap();
            s.At = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            s.Why = why ?? "";
            SyncFaParm();
            s.A = ParseDouble(TxtFaFitA.Text, 0);
            s.B = ParseDouble(TxtFaFitB.Text, 0);
            s.C = ParseDouble(TxtFaFitC.Text, 0);
            s.Gain = ParseDouble(TxtFaGain.Text, MonitorService.FaGainOf(m));
            s.Alpha = ParseDouble(TxtFaAlpha.Text, m.FaAlphaFit);
            lock (Hub.State.DataLock)
            {
                n = m.FaFitPts.Count;
                s.Gas = new double[n];
                s.FaP = new double[n];
                s.T = new double[n];
                s.N = new int[n];
                tSum = 0.0;
                for (i = 0; i < n; i++)
                {
                    s.Gas[i] = m.FaFitPts[i].Gas;
                    s.FaP[i] = m.FaFitPts[i].FaP;
                    s.T[i] = m.FaFitPts[i].Temp;
                    s.N[i] = m.FaFitPts[i].N;
                    tSum += m.FaFitPts[i].Temp;
                }
                s.Temp = (n > 0)
                    ? (tSum / (double)n)
                    : (double.IsNaN(m.PendingTemp) ? m.LastTemperature : m.PendingTemp);
            }
            return s;
        }

        private static int SameFaFitSnap(t_FaFitSnap a, t_FaFitSnap b)
        {
            int n;
            int i;
            int ok;
            ok = 0;
            switch (((a == null) || (b == null)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    n = (a.Gas != null) ? a.Gas.Length : 0;
                    switch ((((b.Gas != null) ? b.Gas.Length : 0) != n) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            ok = ((Math.Abs(a.A - b.A) < 1.0e-12)
                                && (Math.Abs(a.B - b.B) < 1.0e-12)
                                && (Math.Abs(a.C - b.C) < 1.0e-12)
                                && (Math.Abs(a.Temp - b.Temp) < 1.0e-6)) ? 1 : 0;
                            for (i = 0; (ok == 1) && (i < n); i++)
                            {
                                ok = ((Math.Abs(a.Gas[i] - b.Gas[i]) < 1.0e-9)
                                    && (Math.Abs(a.FaP[i] - b.FaP[i]) < 1.0e-12)) ? 1 : 0;
                            }
                            break;
                    }
                    break;
            }
            return ok;
        }

        private void PushFaFitHist(string why)
        {
            t_FaFitSnap s;
            EnsureFaFitHist();
            s = TakeFaFitSnap(why);
            switch ((Hub.Cfg.FaFitHist.Count > 0) && (SameFaFitSnap(Hub.Cfg.FaFitHist[0], s) == 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Hub.Cfg.FaFitHist.Insert(0, s);
                    switch (Hub.Cfg.FaFitHist.Count > 20 ? 1 : 0)
                    {
                        case 1:
                            Hub.Cfg.FaFitHist.RemoveAt(Hub.Cfg.FaFitHist.Count - 1);
                            break;
                        default:
                            break;
                    }
                    FillFaFitHist();
                    break;
            }
        }

        private void FillFaFitHist()
        {
            int i;
            ComboBoxItem it;
            EnsureFaFitHist();
            switch (CmbFaFitHist == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            CmbFaFitHist.Items.Clear();
            for (i = 0; i < Hub.Cfg.FaFitHist.Count; i++)
            {
                it = new ComboBoxItem();
                it.Content = Hub.Cfg.FaFitHist[i].Line();
                it.Tag = Hub.Cfg.FaFitHist[i];
                CmbFaFitHist.Items.Add(it);
            }
            switch (CmbFaFitHist.Items.Count > 0 ? 1 : 0)
            {
                case 1:
                    CmbFaFitHist.SelectedIndex = 0;
                    break;
                default:
                    break;
            }
        }

        private void ApplyFaFitSnap(t_FaFitSnap s)
        {
            t_MonitorBuf m;
            t_FaFitPt pt;
            int n;
            int i;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            FaUiFill = 1;
            TxtFaFitA.Text = s.A.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitB.Text = s.B.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitC.Text = s.C.ToString("G7", CultureInfo.InvariantCulture);
            switch (s.Gain > 0 ? 1 : 0)
            {
                case 1:
                    TxtFaGain.Text = s.Gain.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (Math.Abs(s.Alpha) > 1.0e-18 ? 1 : 0)
            {
                case 1:
                    TxtFaAlpha.Text = s.Alpha.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            FaUiFill = 0;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                m.FaFitA = s.A;
                m.FaFitB = s.B;
                m.FaK0 = s.C;
                m.FaAlphaFit = (Math.Abs(s.Alpha) > 1.0e-18) ? s.Alpha : m.FaAlphaFit;
                switch ((m.FaCmode != MonitorService.FaModePhys) ? 1 : 0)
                {
                    case 1:
                        m.FaAlpha = m.FaAlphaFit;
                        switch (s.Gain > 0 ? 1 : 0)
                        {
                            case 1:
                                m.FaGainFit = s.Gain;
                                m.FaGain = s.Gain;
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
                m.FaFitPts.Clear();
                n = (s.Gas != null) ? s.Gas.Length : 0;
                n = ((s.FaP != null) && (s.FaP.Length < n)) ? s.FaP.Length : n;
                for (i = 0; i < n; i++)
                {
                    pt = new t_FaFitPt();
                    pt.Gas = s.Gas[i];
                    pt.FaP = s.FaP[i];
                    pt.Temp = ((s.T != null) && (i < s.T.Length) && (s.T[i] > 0.0))
                        ? s.T[i] : s.Temp;
                    pt.N = ((s.N != null) && (i < s.N.Length)) ? s.N[i] : 0;
                    m.FaFitPts.Add(pt);
                }
            }
            ShowFaFitPts();
            LblFaFitPts.Text = FaFitPtsLine() + "\n已填入 " + s.Line();
            RebuildFa();
            PaintFaBox(m);
            Log("已填入拟合历史 " + s.Line());
            Hub.Hub_RecOp("FA", "填入拟合历史", CurTab());
            UiDirty = true;
        }

        private void BtnChFitHistSave_Click(object sender, RoutedEventArgs e)
        {
            SyncChParm();
            PushChFitHist("手动保存");
            LblChFit.Text = ChFitLine(Hub.State.Monitor) + "\n"
                + (((Hub.Cfg.ChFitHist != null) && (Hub.Cfg.ChFitHist.Count > 0))
                    ? ("已保存 " + Hub.Cfg.ChFitHist[0].Line()) : "已保存");
        }

        private void BtnChFitHistLoad_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_ChFitSnap s;
            it = CmbChFitHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_ChFitSnap) : null;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在通道拟合历史里选一项");
                    break;
                default:
                    ApplyChFitSnap(s);
                    break;
            }
        }

        private void BtnChFitHistDel_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem it;
            t_ChFitSnap s;
            int i;
            it = CmbChFitHist.SelectedItem as ComboBoxItem;
            s = (it != null) ? (it.Tag as t_ChFitSnap) : null;
            EnsureChFitHist();
            switch (s == null ? 1 : 0)
            {
                case 1:
                    Tip("请先在通道拟合历史里选一项");
                    break;
                default:
                    i = Hub.Cfg.ChFitHist.IndexOf(s);
                    switch (i < 0 ? 1 : 0)
                    {
                        case 1:
                            Tip("该项已不在历史中");
                            break;
                        default:
                            Hub.Cfg.ChFitHist.RemoveAt(i);
                            FillChFitHist();
                            LblChFit.Text = ChFitLine(Hub.State.Monitor) + "\n已删除历史项";
                            Log("已删除通道拟合历史 " + s.Line());
                            Hub.Hub_RecOp("通道温补", "删除拟合历史", CurTab());
                            break;
                    }
                    break;
            }
        }

        private void EnsureChFitHist()
        {
            switch (Hub.Cfg.ChFitHist == null ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.ChFitHist = new List<t_ChFitSnap>();
                    break;
                default:
                    break;
            }
        }

        private t_ChFitSnap TakeChFitSnap(string why)
        {
            t_MonitorBuf m;
            t_ChFitSnap s;
            m = Hub.State.Monitor;
            s = new t_ChFitSnap();
            s.At = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            s.Why = why ?? "";
            lock (Hub.State.DataLock)
            {
                s.Mode = m.ChMode;
                s.T0 = m.ChT0;
                s.Y0 = m.Pa0Y0;
                s.Yk1 = m.Pa0K1;
                s.Yk2 = m.Pa0K2;
                s.X0 = m.Pa1X0;
                s.Xk1 = m.Pa1K1;
                s.Xk2 = m.Pa1K2;
                s.En = m.ChEn;
                s.ToFa = m.ChToFa;
            }
            return s;
        }

        private static int SameChFitSnap(t_ChFitSnap a, t_ChFitSnap b)
        {
            int ok;
            ok = 0;
            switch (((a == null) || (b == null)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ok = ((a.Mode == b.Mode)
                        && (Math.Abs(a.T0 - b.T0) < 1.0e-6)
                        && (Math.Abs(a.Y0 - b.Y0) < 1.0e-9)
                        && (Math.Abs(a.Yk1 - b.Yk1) < 1.0e-12)
                        && (Math.Abs(a.Yk2 - b.Yk2) < 1.0e-12)
                        && (Math.Abs(a.X0 - b.X0) < 1.0e-9)
                        && (Math.Abs(a.Xk1 - b.Xk1) < 1.0e-12)
                        && (Math.Abs(a.Xk2 - b.Xk2) < 1.0e-12)) ? 1 : 0;
                    break;
            }
            return ok;
        }

        private void PushChFitHist(string why)
        {
            t_ChFitSnap s;
            EnsureChFitHist();
            s = TakeChFitSnap(why);
            switch ((Hub.Cfg.ChFitHist.Count > 0) && (SameChFitSnap(Hub.Cfg.ChFitHist[0], s) == 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Hub.Cfg.ChFitHist.Insert(0, s);
                    switch (Hub.Cfg.ChFitHist.Count > 20 ? 1 : 0)
                    {
                        case 1:
                            Hub.Cfg.ChFitHist.RemoveAt(Hub.Cfg.ChFitHist.Count - 1);
                            break;
                        default:
                            break;
                    }
                    FillChFitHist();
                    break;
            }
        }

        private void FillChFitHist()
        {
            int i;
            ComboBoxItem it;
            EnsureChFitHist();
            switch (CmbChFitHist == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            CmbChFitHist.Items.Clear();
            for (i = 0; i < Hub.Cfg.ChFitHist.Count; i++)
            {
                it = new ComboBoxItem();
                it.Content = Hub.Cfg.ChFitHist[i].Line();
                it.Tag = Hub.Cfg.ChFitHist[i];
                CmbChFitHist.Items.Add(it);
            }
            switch (CmbChFitHist.Items.Count > 0 ? 1 : 0)
            {
                case 1:
                    CmbChFitHist.SelectedIndex = 0;
                    break;
                default:
                    break;
            }
        }

        private void ApplyChFitSnap(t_ChFitSnap s)
        {
            t_MonitorBuf m;
            int mode;
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            mode = ChModeIdx(s.Mode);
            CmbChMode.SelectedIndex = mode;
            TxtChT0.Text = s.T0.ToString("F2", CultureInfo.InvariantCulture);
            ChkChCorr.IsChecked = s.En;
            ChkChToFa.IsChecked = s.ToFa;
            ApplyChModeUi();
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                m.ChMode = mode;
                m.ChT0 = s.T0;
                m.Pa0Y0 = s.Y0;
                m.Pa0K1 = s.Yk1;
                m.Pa0K2 = s.Yk2;
                m.Pa1X0 = s.X0;
                m.Pa1K1 = s.Xk1;
                m.Pa1K2 = s.Xk2;
                m.ChEn = s.En;
                m.ChToFa = s.ToFa;
                m.ChNeedRebuild = true;
            }
            LblChFit.Text = ChFitLine(m) + "\n已填入 " + s.Line();
            Log("已填入通道拟合历史 " + s.Line());
            Hub.Hub_RecOp("通道温补", "填入拟合历史", CurTab());
            UiDirty = true;
        }

        private void BtnChFit_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            t_FitAns yAns;
            t_FitAns xAns;
            double[] y;
            double[] x;
            double[] ty;
            double[] tx;
            int ny;
            int nx;
            int mode;
            double t0;
            string msg;
            SyncChParm();
            m = Hub.State.Monitor;
            mode = ChModeIdx(CmbChMode.SelectedIndex);
            lock (Hub.State.DataLock)
            {
                ny = CopyAmpT(m.Pa0, m.Temperature, out y, out ty);
                nx = CopyAmpT(m.Pa1, m.Temperature, out x, out tx);
            }
            t0 = ParseDouble(TxtChT0.Text, 0);
            switch (mode == TempCorr.ModeRat ? 1 : 0)
            {
                case 1:
                    t0 = (t0 <= 0) ? ModbusRegisterMap.PtcT0 : t0;
                    break;
                default:
                    switch ((t0 <= 0) && (ny > 0) ? 1 : 0)
                    {
                        case 1:
                            t0 = MeanOf(ty, ny);
                            break;
                        default:
                            t0 = (t0 <= 0) ? Corr.RefT : t0;
                            break;
                    }
                    break;
            }
            yAns = TempCorr.Fit(mode, t0, y, ty, ny);
            xAns = TempCorr.Fit(mode, t0, x, tx, nx);
            switch (((yAns.Ok == 1) || (xAns.Ok == 1)) ? 1 : 0)
            {
                case 0:
                    msg = yAns.Msg + "  |  " + xAns.Msg;
                    LblChFit.Text = msg;
                    Tip(msg);
                    break;
                default:
                    TxtChT0.Text = t0.ToString("F2", CultureInfo.InvariantCulture);
                    lock (Hub.State.DataLock)
                    {
                        m.ChMode = mode;
                        m.ChT0 = t0;
                        switch (yAns.Ok)
                        {
                            case 1:
                                m.Pa0Y0 = yAns.Y0;
                                m.Pa0K1 = yAns.K1;
                                m.Pa0K2 = (mode == TempCorr.ModeLin) ? 0.0 : yAns.K2;
                                break;
                            default:
                                break;
                        }
                        switch (xAns.Ok)
                        {
                            case 1:
                                m.Pa1X0 = xAns.Y0;
                                m.Pa1K1 = xAns.K1;
                                m.Pa1K2 = (mode == TempCorr.ModeLin) ? 0.0 : xAns.K2;
                                break;
                            default:
                                break;
                        }
                        m.ChEn = true;
                        m.ChToFa = true;
                        m.ChNeedRebuild = true;
                    }
                    ChkChCorr.IsChecked = true;
                    ChkChToFa.IsChecked = true;
                    msg = ChFitLine(m) + "\n" + ChFitRmse(yAns, "参考") + "  " + ChFitRmse(xAns, "测量");
                    LblChFit.Text = msg;
                    PushChFitHist("自动拟合");
                    Log("通道温补拟合 " + msg);
                    Hub.Hub_RecOp("通道温补", msg, CurTab());
                    UiDirty = true;
                    break;
            }
        }

        private void BtnChFitToOpt_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            string msg;
            m = Hub.State.Monitor;
            switch (m.ChMode == TempCorr.ModeRat ? 1 : 0)
            {
                case 0:
                    Tip("请先用比例(方案B)拟合。一阶/二阶的 k 符号约定不同，不能写入 00E4–00EF");
                    break;
                default:
                    TxtOptRefAmp.Text = m.Pa0Y0.ToString("G9", CultureInfo.InvariantCulture);
                    TxtOptRefA.Text = m.Pa0K1.ToString("G9", CultureInfo.InvariantCulture);
                    TxtOptRefB.Text = m.Pa0K2.ToString("G9", CultureInfo.InvariantCulture);
                    TxtOptActAmp.Text = m.Pa1X0.ToString("G9", CultureInfo.InvariantCulture);
                    TxtOptActA.Text = m.Pa1K1.ToString("G9", CultureInfo.InvariantCulture);
                    TxtOptActB.Text = m.Pa1K2.ToString("G9", CultureInfo.InvariantCulture);
                    msg = "已填入 Yref/m/n 与 Xref/a/b，需点写入才会下发探头";
                    switch (Math.Abs(m.ChT0 - ModbusRegisterMap.PtcT0) > 0.5 ? 1 : 0)
                    {
                        case 1:
                            msg = msg + "。注意：上位机归一 T0="
                                + m.ChT0.ToString("F2", CultureInfo.InvariantCulture)
                                + "℃，探头 00E4 方案 B 仍按 25℃ 约定，系数语义可能不一致";
                            break;
                        default:
                            break;
                    }
                    LblChFit.Text = ChFitLine(m) + "\n" + msg;
                    Tip(msg);
                    Log(msg);
                    break;
            }
        }

        private void BtnOptToCh_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            double y25;
            double km;
            double kn;
            double x25;
            double ka;
            double kb;
            y25 = ParseDouble(TxtOptRefAmp.Text, 0);
            km = ParseDouble(TxtOptRefA.Text, 0);
            kn = ParseDouble(TxtOptRefB.Text, 0);
            x25 = ParseDouble(TxtOptActAmp.Text, 0);
            ka = ParseDouble(TxtOptActA.Text, 0);
            kb = ParseDouble(TxtOptActB.Text, 0);
            switch (((Math.Abs(y25) < 1.0e-6) && (Math.Abs(x25) < 1.0e-6)) ? 1 : 0)
            {
                case 1:
                    Tip("请先读取 00E4–00EF");
                    break;
                default:
                    CmbChMode.SelectedIndex = TempCorr.ModeRat;
                    TxtChT0.Text = ModbusRegisterMap.PtcT0.ToString("F2", CultureInfo.InvariantCulture);
                    ChkChCorr.IsChecked = true;
                    ChkChToFa.IsChecked = true;
                    ApplyChModeUi();
                    m = Hub.State.Monitor;
                    lock (Hub.State.DataLock)
                    {
                        m.ChMode = TempCorr.ModeRat;
                        m.ChT0 = ModbusRegisterMap.PtcT0;
                        m.Pa0Y0 = y25;
                        m.Pa0K1 = km;
                        m.Pa0K2 = kn;
                        m.Pa1X0 = x25;
                        m.Pa1K1 = ka;
                        m.Pa1K2 = kb;
                        m.ChEn = true;
                        m.ChToFa = true;
                        m.ChNeedRebuild = true;
                    }
                    LblChFit.Text = ChFitLine(m) + "\n已从 00E4–00EF 载入比例(方案B)";
                    Log("通道温补从 00E4–00EF 载入");
                    Hub.Hub_RecOp("通道温补", "从 00E4–00EF 载入", CurTab());
                    UiDirty = true;
                    break;
            }
        }

        private static int CopyAmpT(RingBuffer<double> amp, RingBuffer<double> tbuf,
            out double[] a, out double[] t)
        {
            int i;
            int n;
            int k;
            n = 0;
            a = new double[0];
            t = new double[0];
            switch ((amp == null) || (tbuf == null) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            n = amp.Count;
            n = (tbuf.Count < n) ? tbuf.Count : n;
            k = 0;
            for (i = 0; i < n; i++)
            {
                k += (double.IsNaN(amp[i]) || double.IsNaN(tbuf[i])) ? 0 : 1;
            }
            a = new double[k];
            t = new double[k];
            k = 0;
            for (i = 0; i < n; i++)
            {
                switch ((double.IsNaN(amp[i]) || double.IsNaN(tbuf[i])) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        a[k] = amp[i];
                        t[k] = tbuf[i];
                        k++;
                        break;
                }
            }
            return k;
        }

        private static double MeanOf(double[] v, int n)
        {
            int i;
            double s;
            s = 0.0;
            for (i = 0; i < n; i++)
            {
                s += v[i];
            }
            return (n > 0) ? (s / n) : 0.0;
        }

        private bool TryTakeAmp(out short x, out short y)
        {
            bool ok;
            t_MonitorBuf m;
            ok = false;
            x = 0;
            y = 0;
            m = Hub.State.Monitor;
            switch ((!double.IsNaN(m.PendingPa0) && !double.IsNaN(m.PendingPa1) && (m.PendingPa0 != 0)) ? 1 : 0)
            {
                case 1:
                    y = (short)m.PendingPa0;
                    x = (short)m.PendingPa1;
                    ok = true;
                    break;
                default:
                    switch (Hub.Proto.IsConnected ? 1 : 0)
                    {
                        case 1:
                            try
                            {
                                y = Hub.Proto.ReadRawAt(ModbusRegisterMap.RefAmpAddr);
                                x = Hub.Proto.ReadRawAt(ModbusRegisterMap.ActAmpAddr);
                                ok = (y != 0);
                            }
                            catch (Exception ex)
                            {
                                Log("读 0067/0068 失败: " + ex.Message);
                            }
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return ok;
        }

        private double PickFltLast()
        {
            t_FilterBuf f;
            double v;
            f = Hub.State.Filter;
            v = EnStd ? LastOf(f.Std718) : double.NaN;
            v = (double.IsNaN(v) && EnMed) ? LastOf(f.MedianExp) : v;
            v = (double.IsNaN(v) && EnKal) ? LastOf(f.Kalman) : v;
            v = (double.IsNaN(v) && EnMk) ? LastOf(f.MedianKalman) : v;
            return v;
        }

        private double PickFltAt(int i)
        {
            t_FilterBuf f;
            double v;
            f = Hub.State.Filter;
            v = AtOf(f.Std718, i, EnStd);
            v = double.IsNaN(v) ? AtOf(f.MedianExp, i, EnMed) : v;
            v = double.IsNaN(v) ? AtOf(f.Kalman, i, EnKal) : v;
            v = double.IsNaN(v) ? AtOf(f.MedianKalman, i, EnMk) : v;
            return v;
        }

        private static double AtOf(RingBuffer<double> xs, int i, bool on)
        {
            double v;
            v = double.NaN;
            switch (on && (xs != null) && (i >= 0) && (i < xs.Count) ? 1 : 0)
            {
                case 1:
                    v = xs[i];
                    break;
                default:
                    break;
            }
            return v;
        }

        private static double LastOf(RingBuffer<double> xs)
        {
            double v;
            v = double.NaN;
            switch ((xs != null) && (xs.Count > 0) ? 1 : 0)
            {
                case 1:
                    v = xs[xs.Count - 1];
                    break;
                default:
                    break;
            }
            return v;
        }

        /* 趋势图按图表设置的点数画尾部。 */
        private void RefreshTrend()
        {
            t_MonitorBuf m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                switch ((TrendLive != null) && (m.TimeStamps.Count >= 2) ? 1 : 0)
                {
                    case 1:
                        PutTrend("c", "浓度", m.TimeStamps, m.Concentration, 0, ChartOn(ChkShowConc));
                        PutTrend("k", "修正", m.TimeStamps, m.CorrectedConc, 0, ChartOn(ChkShowCorr));
                        PutTrend("t", "温度", m.TimeStamps, m.Temperature, 1, ChartOn(ChkShowTemp));
                        PutTrend("tec", "TEC", m.TimeStamps, m.TecTemp, 1, ChartOn(ChkShowTec));
                        PutTrend("fa", "FA", m.TimeStamps,
                            ((m.ChEn && m.ChToFa) ? m.FaStar : m.Fa), 1, ChartOn(ChkShowFa));
                        PutTrend("fac", "C", m.TimeStamps,
                            ((m.ChEn && m.ChToFa) ? m.CStar : m.FaC), 0, ChartOn(ChkShowFaC));
                        PutAmpDelta(m);
                        AddCustom();
                        AddFltOnTrend();
                        break;
                    default:
                        break;
                }
            }
            PaintNoise();
            PaintTecWarn();
            switch (TrendLive != null ? 1 : 0)
            {
                case 1:
                    if (LblBand != null)
                    {
                        LblBand.Text = PickArm ? TrendLive.Ch_PickRead() : LblBand.Text;
                    }
                    ScheduleDraw();
                    break;
                default:
                    break;
            }
        }

        private void PaintTecWarn()
        {
            int on;
            int linked;
            on = ChartOn(ChkShowTec) ? 1 : 0;
            linked = ((Hub != null) && (Hub.Tec != null) && Hub.Tec.IsConnected) ? 1 : 0;
            switch (LblTecWarn == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch ((on == 1) && (linked == 0) ? 1 : 0)
            {
                case 1:
                    LblTecWarn.Text = "TEC 未连接，没有 TEC 温度";
                    break;
                default:
                    LblTecWarn.Text = "";
                    break;
            }
        }

        private void PutTrend(string id, string name, RingBuffer<DateTime> ts, RingBuffer<double> ys,
            int axis, bool on)
        {
            switch ((TrendLive != null) && on && (ts != null) && (ys != null) && (ys.Count >= 2) ? 1 : 0)
            {
                case 1:
                    TrendLive.Ch_Put(id, name, ts, ys, axis);
                    break;
                default:
                    switch (TrendLive != null ? 1 : 0)
                    {
                        case 1:
                            TrendLive.Ch_Show(id, false);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static bool ChartOn(CheckBox c)
        {
            return (c != null) && (c.IsChecked == true);
        }

        private void PutAmpDelta(t_MonitorBuf m)
        {
            switch ((TrendLive == null) || (m == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    PutOneAmpDelta(m, "pa0d", "参考Δ", m.Pa0, ChartOn(ChkShowPa0d), ref BasePa0);
                    PutOneAmpDelta(m, "pa1d", "测量Δ", m.Pa1, ChartOn(ChkShowPa1d), ref BasePa1);
                    PutOneAmpDelta(m, "pa0s", "参考补偿Δ", m.Pa0Star, ChartOn(ChkShowPa0s), ref BasePa0s);
                    PutOneAmpDelta(m, "pa1s", "测量补偿Δ", m.Pa1Star, ChartOn(ChkShowPa1s), ref BasePa1s);
                    break;
            }
        }

        private void PutOneAmpDelta(t_MonitorBuf m, string id, string name, RingBuffer<double> ys, bool on, ref double sticky)
        {
            DateTime[] ts;
            double[] d;
            int n;
            int cap;
            switch ((TrendLive == null) || !on || (ys == null) ? 1 : 0)
            {
                case 1:
                    switch (TrendLive != null ? 1 : 0)
                    {
                        case 1:
                            TrendLive.Ch_Show(id, false);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    cap = TrendLive.Cap;
                    n = m.TimeStamps.Count;
                    n = (ys.Count < n) ? ys.Count : n;
                    n = (n > cap) ? cap : n;
                    switch (n >= 2 ? 1 : 0)
                    {
                        case 0:
                            TrendLive.Ch_Show(id, false);
                            break;
                        default:
                            ts = new DateTime[n];
                            d = new double[n];
                            FillAmpDelta(m.TimeStamps, ys, n, ts, d, ref sticky);
                            TrendLive.Ch_PutArr(id, name, ts, d, n, 2);
                            break;
                    }
                    break;
            }
        }

        private static void FillAmpDelta(RingBuffer<DateTime> tsSrc, RingBuffer<double> ys,
            int n, DateTime[] ts, double[] dst, ref double sticky)
        {
            int i;
            int t0;
            int y0;
            double v;
            switch (double.IsNaN(sticky) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < ys.Count; i++)
                    {
                        switch (double.IsNaN(ys[i]) ? 1 : 0)
                        {
                            case 0:
                                sticky = ys[i];
                                i = ys.Count;
                                break;
                            default:
                                break;
                        }
                    }
                    break;
                default:
                    break;
            }
            t0 = tsSrc.Count - n;
            y0 = ys.Count - n;
            for (i = 0; i < n; i++)
            {
                ts[i] = tsSrc[t0 + i];
                v = ys[y0 + i];
                dst[i] = (double.IsNaN(v) || double.IsNaN(sticky)) ? double.NaN : (v - sticky);
            }
        }

        private void RefreshFlt()
        {
            t_FilterBuf f = Hub.State.Filter;
            lock (Hub.State.DataLock)
            {
                switch ((FltLive != null) && (f.TimeStamps.Count >= 2) ? 1 : 0)
                {
                    case 1:
                        FltLive.Ch_Put("raw", "原始", f.TimeStamps, f.Raw);
                        PutFltLine(FltLive, "med", "中值+一阶", EnMed, f.TimeStamps, f.MedianExp);
                        PutFltLine(FltLive, "kal", "卡尔曼", EnKal, f.TimeStamps, f.Kalman);
                        PutFltLine(FltLive, "mk", "中值+卡尔曼", EnMk, f.TimeStamps, f.MedianKalman);
                        PutFltLine(FltLive, "std", "718标准", EnStd, f.TimeStamps, f.Std718);
                        break;
                    default:
                        break;
                }
            }
            if (FltLive != null)
            {
                ScheduleDraw();
            }
        }

        private void RelKind_Changed(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    RelSeen = -1;
                    UiDirty = true;
                    RefreshRel(1);
                    break;
                default:
                    break;
            }
        }

        private void RefreshRel(int force)
        {
            t_RelPack p;
            t_MonitorBuf m;
            switch (TabRelOn() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            double[] c;
            double[] t;
            double[] k;
            int n;
            int cap;
            int onRaw;
            int onCorr;
            int onMod;
            int kind;
            switch (RelLive == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    kind = ClampIdx(CmbRelKind.SelectedIndex, 2);
                    n = Hub.State.Monitor.TimeStamps.Count;
                    switch ((force == 0) && (n == RelSeen) && (kind == RelKindSeen) ? 1 : 0)
                    {
                        case 1:
                            return;
                        default:
                            break;
                    }
                    cap = RelLive.Cap;
                    c = new double[cap];
                    t = new double[cap];
                    k = new double[cap];
                    lock (Hub.State.DataLock)
                    {
                        m = Hub.State.Monitor;
                        n = CopyTail(m.Concentration, c, cap);
                        n = Min3(n, CopyTail(m.Temperature, t, cap), CopyTail(m.CorrectedConc, k, cap));
                    }
                    p = TempCorr.RelPack(kind,
                        Corr.RefT, Corr.Mode, Corr.K1, Corr.K2, c, t, k, n);
                    onRaw = (ChkRelRaw.IsChecked == true) ? 1 : 0;
                    onCorr = (ChkRelCorr.IsChecked == true) ? 1 : 0;
                    onMod = (ChkRelMod.IsChecked == true) ? 1 : 0;
                    PutRel("dt", "原始 ΔC", p.Dt, p.Dc, p.N, onRaw);
                    PutRel("dk", "修正 ΔC", p.Dt, p.Dk, p.N, onCorr);
                    PutRel("mdl", "温补模型", p.Mx, p.My, p.Mn, onMod);
                    LblRel.Text = p.Msg;
                    RelSeen = Hub.State.Monitor.TimeStamps.Count;
                    RelKindSeen = kind;
                    ScheduleDraw();
                    break;
            }
        }

        private void SigOpt_Changed(object sender, SelectionChangedEventArgs e)
        {
            SigOpt_Changed(sender, (RoutedEventArgs)e);
        }

        private void SigOpt_Changed(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    UiDirty = true;
                    SigForce = true;
                    RefreshSig();
                    break;
                default:
                    break;
            }
        }

        private void BtnSigGo_Click(object sender, RoutedEventArgs e)
        {
            SigForce = true;
            RefreshSig();
        }

        private void BtnSigCsv_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            StringBuilder sb;
            int i;
            t_SigPack p;
            dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "sig.csv" };
            p = LastSig ?? new t_SigPack();
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    sb = new StringBuilder();
                    sb.AppendLine("# " + SigAnal.Sig_Line(p));
                    sb.AppendLine("t,src,low,hi");
                    for (i = 0; i < p.Used; i++)
                    {
                        sb.AppendLine(p.Ts[i].ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)
                            + "," + p.Y[i].ToString("G7", CultureInfo.InvariantCulture)
                            + "," + p.Low[i].ToString("G7", CultureInfo.InvariantCulture)
                            + "," + p.Hi[i].ToString("G7", CultureInfo.InvariantCulture));
                    }
                    sb.AppendLine("Hz,Amp");
                    for (i = 0; i < p.Fn; i++)
                    {
                        sb.AppendLine(p.Hz[i].ToString("G7", CultureInfo.InvariantCulture)
                            + "," + p.Amp[i].ToString("G7", CultureInfo.InvariantCulture));
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    break;
                default:
                    break;
            }
        }

        private void RefreshSig()
        {
            t_SigPack p;
            switch (TabSigOn() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            t_SigIn x;
            int hold;
            DateTime now;
            hold = ((ChkSigHold.IsChecked == true) && !SigForce) ? 1 : 0;
            now = DateTime.Now;
            switch (((hold == 1) || ((SigForce == false) && (now < NextSig))) ? 1 : 0)
            {
                case 1:
                    SigForce = false;
                    break;
                default:
                    SigForce = false;
                    NextSig = now.AddMilliseconds(1000);
                    switch ((SigTime == null) || (SigFft == null) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            x = TakeSig();
                            p = SigAnal.Sig_Pack(x);
                            LastSig = p;
                            PutSigTxt(p);
                            PaintSig(p);
                            break;
                    }
                    break;
            }
        }

        private t_SigIn TakeSig()
        {
            t_SigIn x;
            t_MonitorBuf m;
            t_FilterBuf f;
            int cap;
            int n;
            int src;
            ComboBoxItem it;
            x = new t_SigIn();
            cap = 512;
            x.Y = new double[cap];
            x.T = new DateTime[cap];
            x.NomHz = 1000.0 / Math.Max(50, ParseInt(TxtInterval.Text, 500));
            it = CmbSigWin.SelectedItem as ComboBoxItem;
            x.Win = ParseInt((it != null) ? (it.Content as string) : "256", 256);
            src = CmbSigSrc.SelectedIndex;
            switch ((src == 2) && !(EnMed || EnKal || EnMk || EnStd) ? 1 : 0)
            {
                case 1:
                    src = 0;
                    x.Note = "未开上位机滤波，残差无效，已改用原始浓度。";
                    break;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                m = Hub.State.Monitor;
                f = Hub.State.Filter;
                n = FillSigY(src, m, f, x.Y, cap);
                n = Min2(n, CopyTailT((src == 2) ? f.TimeStamps : m.TimeStamps, x.T, cap));
            }
            x.N = n;
            return x;
        }

        private int FillSigY(int src, t_MonitorBuf m, t_FilterBuf f, double[] dst, int cap)
        {
            int n;
            int i;
            double[] tmp;
            n = 0;
            switch (src)
            {
                case 1:
                    n = CopyTail(m.CorrectedConc, dst, cap);
                    break;
                case 2:
                    tmp = new double[cap];
                    n = CopyTail(f.Raw, dst, cap);
                    n = Min2(n, CopyTail(PickFlt(f), tmp, cap));
                    for (i = 0; i < n; i++)
                    {
                        dst[i] = dst[i] - tmp[i];
                    }
                    break;
                default:
                    n = CopyTail(m.Concentration, dst, cap);
                    break;
            }
            return n;
        }

        private RingBuffer<double> PickFlt(t_FilterBuf f)
        {
            RingBuffer<double> r;
            int k;
            k = 0;
            k = EnStd ? 4 : k;
            k = EnMk ? 3 : k;
            k = EnKal ? 2 : k;
            k = EnMed ? 1 : k;
            r = f.Raw;
            switch (k)
            {
                case 1:
                    r = f.MedianExp;
                    break;
                case 2:
                    r = f.Kalman;
                    break;
                case 3:
                    r = f.MedianKalman;
                    break;
                case 4:
                    r = f.Std718;
                    break;
                default:
                    break;
            }
            return r;
        }

        private void PutSigTxt(t_SigPack p)
        {
            t_SigTxt t;
            t = SigAnal.Sig_Text(p);
            LblSigAcq.Text = t.Acq;
            LblSigBand.Text = t.Band;
            LblSigJudge.Text = t.Judge;
        }

        private void PaintSig(t_SigPack p)
        {
            int onLow;
            int onHi;
            int g;
            int i;
            double[] hs;
            string hname;
            onLow = (ChkSigLow.IsChecked == true) ? 1 : 0;
            onHi = (ChkSigHi.IsChecked == true) ? 1 : 0;
            switch ((p != null) && (p.Ok == 1) && (p.Used >= 2) ? 1 : 0)
            {
                case 1:
                    SigTime.Ch_PutArr("src", "源", p.Ts, p.Y, p.Used, 0);
                    switch (onLow)
                    {
                        case 1:
                            SigTime.Ch_PutArr("low", "低频", p.Ts, p.Low, p.Used, 0);
                            break;
                        default:
                            SigTime.Ch_Show("low", false);
                            break;
                    }
                    switch (onHi)
                    {
                        case 1:
                            g = HiGain(p);
                            hs = new double[p.Used];
                            for (i = 0; i < p.Used; i++)
                            {
                                hs[i] = p.Hi[i] * g;
                            }
                            hname = (g > 1) ? ("高频残差 ×" + g) : "高频残差";
                            SigTime.Ch_PutArr("hi", hname, p.Ts, hs, p.Used, 1);
                            break;
                        default:
                            SigTime.Ch_Show("hi", false);
                            break;
                    }
                    SigFft.Ch_PutXy("fft", "频谱", p.Hz, p.Amp, p.Fn);
                    SigFft.Ch_VLine("lo", Math.Min(SigAnal.LoHz, p.Nyq), "#E67E22", "低 0.05Hz≈20s");
                    SigFft.Ch_VLine("mid", Math.Min(SigAnal.MidHz, p.Nyq), "#8E24AA", "中 0.3Hz≈3s");
                    ScheduleDraw();
                    break;
                default:
                    PutSigTxt(p);
                    break;
            }
        }

        private static int HiGain(t_SigPack p)
        {
            int i;
            double hmax;
            double g;
            int r;
            hmax = 0;
            r = 1;
            switch ((p != null) && (p.Hi != null) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < p.Hi.Length; i++)
                    {
                        hmax = (Math.Abs(p.Hi[i]) > hmax) ? Math.Abs(p.Hi[i]) : hmax;
                    }
                    switch ((p.P2p > 1.0e-6) && (hmax > 1.0e-9) ? 1 : 0)
                    {
                        case 1:
                            g = p.P2p / hmax;
                            r = (g >= 20) ? 20 : ((g >= 8) ? 10 : 1);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return r;
        }

        private static int Min2(int a, int b)
        {
            return (a < b) ? a : b;
        }

        private static int CopyTailT(RingBuffer<DateTime> src, DateTime[] dst, int take)
        {
            int i;
            int n;
            int start;
            n = 0;
            switch ((src != null) && (dst != null) ? 1 : 0)
            {
                case 1:
                    n = src.Count;
                    n = (n > take) ? take : n;
                    n = (n > dst.Length) ? dst.Length : n;
                    start = src.Count - n;
                    for (i = 0; i < n; i++)
                    {
                        dst[i] = src[start + i];
                    }
                    break;
                default:
                    break;
            }
            return n;
        }

        private void PutRel(string id, string name, double[] xs, double[] ys, int n, int on)
        {
            switch ((RelLive != null) && (on == 1) && (n >= 2) ? 1 : 0)
            {
                case 1:
                    RelLive.Ch_PutXy(id, name, xs, ys, n);
                    break;
                default:
                    switch (RelLive != null ? 1 : 0)
                    {
                        case 1:
                            RelLive.Ch_Show(id, false);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static int CopyTail(RingBuffer<double> src, double[] dst, int take)
        {
            int i;
            int n;
            int start;
            n = 0;
            switch ((src != null) && (dst != null) ? 1 : 0)
            {
                case 1:
                    n = src.Count;
                    n = (n > take) ? take : n;
                    n = (n > dst.Length) ? dst.Length : n;
                    start = src.Count - n;
                    for (i = 0; i < n; i++)
                    {
                        dst[i] = src[start + i];
                    }
                    break;
                default:
                    break;
            }
            return n;
        }

        private void AddFltOnTrend()
        {
            t_FilterBuf f;
            f = Hub.State.Filter;
            PutFltLine(TrendLive, "med", "中值+一阶", EnMed && ChartOn(ChkShowMed), f.TimeStamps, f.MedianExp);
            PutFltLine(TrendLive, "kal", "卡尔曼", EnKal && ChartOn(ChkShowKal), f.TimeStamps, f.Kalman);
            PutFltLine(TrendLive, "mk", "中值+卡尔曼", EnMk && ChartOn(ChkShowMk), f.TimeStamps, f.MedianKalman);
            PutFltLine(TrendLive, "std", "718标准", EnStd && ChartOn(ChkShowStd), f.TimeStamps, f.Std718);
        }

        private static void PutFltLine(ChartLive live, string id, string name, bool on,
            RingBuffer<DateTime> ts, RingBuffer<double> ys)
        {
            switch ((live != null) && on && (ts != null) && (ys != null) && (ys.Count >= 2) ? 1 : 0)
            {
                case 1:
                    live.Ch_Put(id, name, ts, ys, 0);
                    break;
                default:
                    if (live != null) { live.Ch_Show(id, false); }
                    break;
            }
        }

        private void AddCustom()
        {
            CheckBox[] chks = { ChkC1, ChkC2, ChkC3, ChkC4 };
            CustomRegChannel ch;
            string id;
            int i;
            for (i = 0; i < 4; i++)
            {
                ch = Hub.State.CustomChannels[i];
                id = "u" + i;
                switch ((ch != null) && ChartOn(chks[i]) && (ch.Data.Count >= 2) ? 1 : 0)
                {
                    case 1:
                        TrendLive.Ch_Put(id, "A" + (i + 1), ch.TimeStamps, ch.Data, 3);
                        break;
                    default:
                        TrendLive.Ch_Show(id, false);
                        break;
                }
            }
        }

        private void ScheduleDraw()
        {
            switch (DrawPend == 1 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    DrawPend = 1;
                    Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(DrawCharts));
                    break;
            }
        }

        /* 数据已经写进曲线。缩放和绘制放到本次界面操作之后，先让页面画出来。 */
        private void DrawCharts()
        {
            string tab;
            int force;
            DrawPend = 0;
            force = DrawForce;
            DrawForce = 0;
            tab = CurTab();
            switch (tab)
            {
                case "数据趋势":
                    switch (TrendLive == null ? 1 : 0)
                    {
                        case 0:
                            switch (force == 1 ? 1 : 0)
                            {
                                case 1:
                                    TrendLive.Ch_Flush();
                                    break;
                                default:
                                    TrendLive.Ch_Refresh();
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
                case "滤波分析":
                    switch (FltLive == null ? 1 : 0)
                    {
                        case 0:
                            switch (force == 1 ? 1 : 0)
                            {
                                case 1:
                                    FltLive.Ch_Flush();
                                    break;
                                default:
                                    FltLive.Ch_Refresh();
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
                case "温差关系":
                    switch (RelLive == null ? 1 : 0)
                    {
                        case 0:
                            switch (force == 1 ? 1 : 0)
                            {
                                case 1:
                                    RelLive.Ch_Flush();
                                    break;
                                default:
                                    RelLive.Ch_Refresh();
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
                case "信号分析":
                    switch (SigTime == null ? 1 : 0)
                    {
                        case 0:
                            switch (force == 1 ? 1 : 0)
                            {
                                case 1:
                                    SigTime.Ch_Flush();
                                    break;
                                default:
                                    SigTime.Ch_Refresh();
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    switch (SigFft == null ? 1 : 0)
                    {
                        case 0:
                            switch (force == 1 ? 1 : 0)
                            {
                                case 1:
                                    SigFft.Ch_Flush();
                                    break;
                                default:
                                    SigFft.Ch_Refresh();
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

        private void RefreshGrid(int now)
        {
            t_MonitorBuf m;
            int from;
            int n;
            int i;
            m = Hub.State.Monitor;
            n = m.TimeStamps.Count;
            from = Math.Max(0, n - 400);
            switch (RecRows == null ? 1 : 0)
            {
                case 1:
                    RecRows = new System.Collections.ObjectModel.ObservableCollection<t_RecRow>();
                    break;
                default:
                    break;
            }
            switch ((n == RecSeen) && (GridRec.ItemsSource == RecRows) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch ((RecSeen >= 0) && (n == RecSeen + 1) && (RecRows.Count > 0) ? 1 : 0)
            {
                case 1:
                    RecRows.Add(MakeRecRow(m, n - 1, n));
                    switch (RecRows.Count > 400 ? 1 : 0)
                    {
                        case 1:
                            RecRows.RemoveAt(0);
                            break;
                        default:
                            break;
                    }
                    RecSeen = n;
                    switch (GridRec.ItemsSource == RecRows ? 1 : 0)
                    {
                        case 0:
                            GridRec.ItemsSource = RecRows;
                            break;
                        default:
                            break;
                    }
                    return;
                default:
                    break;
            }
            switch ((now == 0) ? 1 : 0)
            {
                case 1:
                    switch (GridPend == 1 ? 1 : 0)
                    {
                        case 1:
                            return;
                        default:
                            GridPend = 1;
                            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(delegate
                            {
                                GridPend = 0;
                                RefreshGrid(1);
                            }));
                            return;
                    }
                default:
                    break;
            }
            ApplyRecCols();
            RecRows.Clear();
            for (i = from; i < n; i++)
            {
                RecRows.Add(MakeRecRow(m, i, n));
            }
            GridRec.ItemsSource = RecRows;
            RecSeen = n;
        }

        private t_RecRow MakeRecRow(t_MonitorBuf m, int i, int n)
        {
            t_RecRow r;
            double fv;
            fv = PickFltAt(i);
            r = new t_RecRow();
            r.Time = m.TimeStamps[i].ToString("HH:mm:ss.fff");
            r.Conc = RecDbl(m.Concentration, i, n, "0.00");
            r.Temp = RecDbl(m.Temperature, i, n, "0.00");
            r.Corr = RecDbl(m.CorrectedConc, i, n, "0.00");
            r.ConcRaw = RecShort(m.ConcRaw, i, n);
            r.TempRaw = RecShort(m.TempRaw, i, n);
            r.Flt = double.IsNaN(fv) ? "" : fv.ToString("0.00", CultureInfo.InvariantCulture);
            r.Ptc = RecDbl(m.PtcRaw, i, n, "0");
            r.Pa0 = RecDbl(m.Pa0, i, n, "0");
            r.Pa1 = RecDbl(m.Pa1, i, n, "0");
            r.Ratio = RecDbl(m.Ratio, i, n, "G7");
            r.Fa = RecDbl(m.Fa, i, n, "G7");
            r.FaC = RecDbl(m.FaC, i, n, "0.00");
            r.A1 = RecCustom(0, i, n);
            r.A2 = RecCustom(1, i, n);
            r.A3 = RecCustom(2, i, n);
            r.A4 = RecCustom(3, i, n);
            r.Pa0Hat = RecDbl(m.Pa0Hat, i, n, "0.0");
            r.Pa1Hat = RecDbl(m.Pa1Hat, i, n, "0.0");
            r.Pa0Star = RecDbl(m.Pa0Star, i, n, "0.0");
            r.Pa1Star = RecDbl(m.Pa1Star, i, n, "0.0");
            r.RatioStar = RecDbl(m.RatioStar, i, n, "G7");
            r.FaStar = RecDbl(m.FaStar, i, n, "G7");
            r.CStar = RecDbl(m.CStar, i, n, "0.00");
            return r;
        }

        private static int TailIdx(int srcCount, int i, int nMon)
        {
            int j;
            j = -1;
            switch ((srcCount > 0) && (nMon > 0) ? 1 : 0)
            {
                case 1:
                    j = i - (nMon - srcCount);
                    j = ((j < 0) || (j >= srcCount)) ? -1 : j;
                    break;
                default:
                    break;
            }
            return j;
        }

        private static string RecDbl(RingBuffer<double> xs, int i, int n, string fmt)
        {
            int j;
            string s;
            s = "";
            j = (xs == null) ? -1 : TailIdx(xs.Count, i, n);
            switch ((j >= 0) && !double.IsNaN(xs[j]) ? 1 : 0)
            {
                case 1:
                    s = xs[j].ToString(fmt, CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string RecShort(RingBuffer<short> xs, int i, int n)
        {
            int j;
            string s;
            s = "";
            j = (xs == null) ? -1 : TailIdx(xs.Count, i, n);
            switch (j >= 0 ? 1 : 0)
            {
                case 1:
                    s = xs[j].ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private string RecCustom(int k, int i, int n)
        {
            CustomRegChannel ch;
            string s;
            s = "";
            ch = ((Hub.State.CustomChannels != null) && (k >= 0) && (k < Hub.State.CustomChannels.Length))
                ? Hub.State.CustomChannels[k] : null;
            switch (ch == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    s = RecDbl(ch.Data, i, n, "0.00");
                    break;
            }
            return s;
        }

        private CheckBox[] RecBoxes()
        {
            return new CheckBox[]
            {
                ChkRecConc, ChkRecTemp, ChkRecCorr, ChkRecConcRaw, ChkRecTempRaw, ChkRecFlt,
                ChkRecPtc, ChkRecPa0, ChkRecPa1, ChkRecRatio, ChkRecFa, ChkRecFaC,
                ChkRecA1, ChkRecA2, ChkRecA3, ChkRecA4,
                ChkRecPa0Hat, ChkRecPa1Hat, ChkRecPa0Star, ChkRecPa1Star,
                ChkRecRatioStar, ChkRecFaStar, ChkRecCStar
            };
        }

        private DataGridColumn[] RecGridCols()
        {
            return new DataGridColumn[]
            {
                ColRecConc, ColRecTemp, ColRecCorr, ColRecConcRaw, ColRecTempRaw, ColRecFlt,
                ColRecPtc, ColRecPa0, ColRecPa1, ColRecRatio, ColRecFa, ColRecFaC,
                ColRecA1, ColRecA2, ColRecA3, ColRecA4,
                ColRecPa0Hat, ColRecPa1Hat, ColRecPa0Star, ColRecPa1Star,
                ColRecRatioStar, ColRecFaStar, ColRecCStar
            };
        }

        private static bool RecOn(CheckBox c)
        {
            return (c != null) && (c.IsChecked == true);
        }

        private void RecCol_Changed(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    ApplyRecCols();
                    switch (CurTab() == "数据记录" ? 1 : 0)
                    {
                        case 1:
                            RefreshGrid(1);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private void ApplyRecCols()
        {
            CheckBox[] chks;
            DataGridColumn[] cols;
            int i;
            chks = RecBoxes();
            cols = RecGridCols();
            for (i = 0; i < cols.Length; i++)
            {
                cols[i].Visibility = RecOn(chks[i]) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void LoadRecCols(t_AppConfig cfg)
        {
            CheckBox[] chks;
            bool[] def;
            bool[] src;
            int i;
            def = RecColDef();
            chks = RecBoxes();
            src = ((cfg != null) && (cfg.RecCols != null) && (cfg.RecCols.Length > 0)) ? cfg.RecCols : def;
            for (i = 0; i < chks.Length; i++)
            {
                chks[i].IsChecked = (i < src.Length) ? src[i] : def[i];
            }
            ApplyRecCols();
        }

        private void SaveRecCols(t_AppConfig cfg)
        {
            CheckBox[] chks;
            int i;
            chks = RecBoxes();
            cfg.RecCols = new bool[chks.Length];
            for (i = 0; i < chks.Length; i++)
            {
                cfg.RecCols[i] = RecOn(chks[i]);
            }
        }

        private static bool[] RecColDef()
        {
            return new bool[]
            {
                true, true, true, true, true, true,
                false, false, false, false, false, false,
                false, false, false, false,
                false, false, false, false, false, false, false
            };
        }

        private string RecCsvHead()
        {
            CheckBox[] chks;
            string[] names;
            StringBuilder sb;
            int i;
            names = new string[]
            {
                "浓度", "温度", "修正浓度", "浓度原始", "温度原始", "滤波",
                "PTC", "参考0067", "测量0068", "R", "FA", "C",
                "A1", "A2", "A3", "A4",
                "参考拟合", "测量拟合", "参考补偿", "测量补偿", "R补偿", "FA补偿", "C补偿"
            };
            chks = RecBoxes();
            sb = new StringBuilder();
            for (i = 0; i < chks.Length; i++)
            {
                switch (RecOn(chks[i]) ? 1 : 0)
                {
                    case 1:
                        sb.Append(',');
                        sb.Append(names[i]);
                        break;
                    default:
                        break;
                }
            }
            return sb.ToString();
        }

        private static void CsvOpt(StringBuilder sb, bool on, string v)
        {
            switch (on ? 1 : 0)
            {
                case 1:
                    sb.Append(',');
                    sb.Append(v ?? "");
                    break;
                default:
                    break;
            }
        }

        private void SyncCustomBoxes()
        {
            TextBox[] addr = { TxtA1, TxtA2, TxtA3, TxtA4 };
            TextBox[] val = { TxtB1, TxtB2, TxtB3, TxtB4 };
            CheckBox[] show = { ChkC1, ChkC2, ChkC3, ChkC4 };
            int i;
            for (i = 0; i < 4; i++)
            {
                CustomRegChannel ch = Hub.State.CustomChannels[i];
                ch.AddressText = addr[i].Text;
                ushort u;
                ch.HasCachedAddr = ushort.TryParse(ch.AddressText, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u);
                ch.CachedAddr = u;
                ch.ShowCurve = show[i].IsChecked == true;
                ch.IsEnabled = ch.HasCachedAddr && ch.ShowCurve;
                switch (ch.HasCachedAddr && (Hub.State.RegMiss.Dead(ch.CachedAddr) != 0) ? 1 : 0)
                {
                    case 1:
                        val[i].Text = "无";
                        break;
                    default:
                        if (!double.IsNaN(ch.LatestValue))
                        {
                            val[i].Text = ch.LatestValue.ToString("0.00");
                        }
                        break;
                }
            }
        }

        private void RefreshStatus()
        {
            string mode = "空闲";
            if ((Host != null) && Host.Host_IsConnected) { mode = "718设备"; }
            else if (ChkMultiMode.IsChecked == true) { mode = "多传感器"; }
            else if (Hub.Proto.IsConnected) { mode = (WorkMode == 4) ? "新寄存器" : "单传感器"; }
            string extra = Hub.State.Run.IsMonitoring ? "  |  监控中" : "";
            string rec = LinkWatch.Lw_Text(Hub.SingleWatch);
            if (!string.IsNullOrEmpty(rec) && (Hub.SingleWatch.Phase != t_LinkPhase.Idle) && (Hub.SingleWatch.Phase != t_LinkPhase.Ok))
            {
                extra += "  |  " + rec;
            }
            if ((Host != null) && Host.Host_IsWantLink && !Host.Host_IsConnected)
            {
                extra += "  |  718" + Host.Host_LinkText;
            }
            extra += "  |  告警" + Hub.Alarms.Alm_Count;
            extra += "  |  记录S" + Hub.Sess.Log_SampCount + "/O" + Hub.Sess.Log_OpCount;
            extra += "  |  模式" + ModeName(WorkMode);
            LblStatus.Text = mode + "  |  " + Hub.Ports.Describe() + extra;
            switch (LblModeTop != null ? 1 : 0)
            {
                case 1:
                    LblModeTop.Text = ModeName(WorkMode);
                    break;
                default:
                    break;
            }
            PaintFlag();
            PaintDual();
        }

        private void PaintFlag()
        {
            t_ProbeLive p;
            string s;
            p = Hub.State.Probe;
            s = "";
            switch ((p != null) && (p.At != DateTime.MinValue) ? 1 : 0)
            {
                case 1:
                    s = "FLAGS 0x" + p.Flag.ToString("X4") + "  " + p.Text;
                    break;
                default:
                    break;
            }
            LblFlag.Text = s;
        }

        private void PaintDual()
        {
            int host;
            int dev;
            string s;
            host = (EnMed || EnKal || EnMk || EnStd) ? 1 : 0;
            dev = Hub.State.Probe.FiltMode;
            s = ((host == 1) && (dev == 1)) ? "注意：探头 0x0065=滤波 且上位机滤波已开，会滤两遍" : "";
            LblDual.Text = s;
            LblDualFlt.Text = s;
        }

        private void Tip(string msg)
        {
            if (LblTip != null)
            {
                LblTip.Text = msg ?? "";
            }
            if (!string.IsNullOrEmpty(msg))
            {
                Log(msg);
            }
        }

        private static string ModeName(int m)
        {
            string s;
            switch (m)
            {
                case 1:
                    s = "单机";
                    break;
                case 2:
                    s = "多机";
                    break;
                case 3:
                    s = "718";
                    break;
                case 4:
                    s = "新寄存器";
                    break;
                default:
                    s = "未选";
                    break;
            }
            return s;
        }

        private void ApplyMode(int mode, bool save)
        {
            int i;
            int found;
            TabItem tab;

            WorkMode = mode;
            Hub.Cfg.WorkMode = mode;
            switch (LblModeTop != null ? 1 : 0)
            {
                case 1:
                    LblModeTop.Text = ModeName(mode);
                    break;
                default:
                    break;
            }
            Hub.State.IsMultiMode = (mode == 2);
            switch (mode)
            {
                case 2:
                    EnsureMulti();
                    Mode_LeaveSingle();
                    break;
                case 3:
                    EnsureHost();
                    break;
                default:
                    break;
            }
            ModeMask.Visibility = (mode == 0) ? Visibility.Visible : Visibility.Collapsed;
            switch (mode)
            {
                case 0:
                    ModeMask.IsHitTestVisible = true;
                    Panel.SetZIndex(ModeMask, 100);
                    break;
                default:
                    ModeMask.IsHitTestVisible = false;
                    break;
            }
            SetTab(TabComm, (mode == 1) || (mode == 4) || (mode == 0));
            SetTab(TabTrend, (mode == 1) || (mode == 4));
            SetTab(TabRec, (mode == 1) || (mode == 4));
            SetTab(TabDbg, (mode == 1) || (mode == 4));
            SetTab(TabFlt, (mode == 1) || (mode == 4));
            SetTab(TabRel, ((mode == 1) || (mode == 4)) && TabRelOn());
            SetTab(TabSig, ((mode == 1) || (mode == 4)) && TabSigOn());
            SyncTabMenu();
            SetTab(TabTec, (mode == 1) || (mode == 4));
            SetTab(TabFac, (mode == 1) || (mode == 4));
            SetTab(TabMulti, mode == 2);
            SetTab(TabHost, mode == 3);
            SetTab(TabHostChart, mode == 3);
            SetTab(TabHostCon, mode == 3);
            SetTab(TabPipe, mode == 3);
            SetTab(TabCal, mode != 0);
            SetTab(TabLog, mode != 0);
            SetTab(TabAi, mode != 0);
            switch ((mode != 1) && (mode != 4) && (TecPage != null) ? 1 : 0)
            {
                case 1:
                    TecPage.Tec_Disconnect();
                    break;
                default:
                    break;
            }
            found = -1;
            for (i = 0; i < Tabs.Items.Count; i++)
            {
                tab = Tabs.Items[i] as TabItem;
                switch ((found < 0) && (tab != null) && (tab.Visibility == Visibility.Visible) ? 1 : 0)
                {
                    case 1:
                        found = i;
                        break;
                    default:
                        break;
                }
            }
            switch (found >= 0 ? 1 : 0)
            {
                case 1:
                    Tabs.SelectedIndex = found;
                    break;
                default:
                    break;
            }
            ApplyNewRegUi();
            switch (save ? 1 : 0)
            {
                case 1:
                    SaveAppCfg();
                    break;
                default:
                    break;
            }
            RefreshStatus();
        }

        private void Mode_LeaveSingle()
        {
            WantSingle = false;
            switch (Hub.Monitor != null ? 1 : 0)
            {
                case 1:
                    Hub.Monitor.Mon_Stop();
                    break;
                default:
                    break;
            }
            switch ((Hub.Proto != null) && Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    Hub.Proto.Disconnect();
                    Hub.Ports.ReleaseOwner(t_PortOwner.Single);
                    SetConnUi(false);
                    break;
                default:
                    break;
            }
            switch (TecPage != null ? 1 : 0)
            {
                case 1:
                    TecPage.Tec_Disconnect();
                    break;
                default:
                    break;
            }
        }

        private static void SetTab(TabItem tab, bool on)
        {
            if (tab != null)
            {
                tab.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void EnsureHost()
        {
            switch (Host != null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        Host = new Host718View(Log, Hub.Ports, Hub.Store, Hub.Alarms, Hub.Sess);
                        if (CalPage != null)
                        {
                            Host.CalLive += s => CalPage.PushWireless(s);
                        }
                        HostChart = new Host718ChartView();
                        HostCon = new Host718ConsoleView(Log, Hub.Ports, Hub.Store, Hub.Sess);
                        Host.Host_BindChart(HostChart);
                        TabHost.Content = Host;
                        TabHostChart.Content = HostChart;
                        TabHostCon.Content = HostCon;
                        switch (Pipe != null ? 1 : 0)
                        {
                            case 1:
                                Pipe.AnalyzeWanted += on => Host.Host_PipeAn(on);
                                Host.PipeReady += snap => Dispatcher.BeginInvoke(new Action(() => Pipe.Pv_Apply(snap)));
                                Host.PipeHint += t => Dispatcher.BeginInvoke(new Action(() => Pipe.Pv_Hint(t)));
                                break;
                            default:
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Tip("718页打开失败: " + ex.Message);
                    }
                    break;
            }
            if (Host != null)
            {
                Host.SensorAdr = ProbeAdr;
            }
        }

        private void EnsureMulti()
        {
            switch (Multi != null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        Multi = new MultiView(Hub.State, Hub.Sensors);
                        TabMulti.Content = Multi;
                        Multi.WantRefresh += () => Multi.Mv_Refresh();
                        Multi.Mv_Refresh();
                    }
                    catch (Exception ex)
                    {
                        Tip("多传感器页打开失败: " + ex.Message);
                    }
                    break;
            }
        }

        private void BtnModePick_Click(object sender, RoutedEventArgs e) { ApplyMode(0, true); }
        private void BtnModeSingle_Click(object sender, RoutedEventArgs e) { ApplyMode(1, true); }
        private void BtnModeMulti_Click(object sender, RoutedEventArgs e) { ApplyMode(2, true); }
        private void BtnModeHost_Click(object sender, RoutedEventArgs e) { ApplyMode(3, true); }
        private void BtnModeNewReg_Click(object sender, RoutedEventArgs e) { ApplyMode(4, true); }

        private bool TabRelOn()
        {
            return (Hub != null) && (Hub.Cfg != null) && Hub.Cfg.ShowTabRel;
        }

        private bool TabSigOn()
        {
            return (Hub != null) && (Hub.Cfg != null) && Hub.Cfg.ShowTabSig;
        }

        private void SyncTabMenu()
        {
            switch (MiTabRel != null ? 1 : 0)
            {
                case 1:
                    MiTabRel.IsChecked = TabRelOn();
                    break;
                default:
                    break;
            }
            switch (MiTabSig != null ? 1 : 0)
            {
                case 1:
                    MiTabSig.IsChecked = TabSigOn();
                    break;
                default:
                    break;
            }
        }

        private void MiTabRel_Click(object sender, RoutedEventArgs e)
        {
            SetTabRel((MiTabRel != null) && (MiTabRel.IsChecked == true));
        }

        private void MiTabSig_Click(object sender, RoutedEventArgs e)
        {
            SetTabSig((MiTabSig != null) && (MiTabSig.IsChecked == true));
        }

        private void BtnHideRel_Click(object sender, RoutedEventArgs e)
        {
            SetTabRel(false);
        }

        private void BtnHideSig_Click(object sender, RoutedEventArgs e)
        {
            SetTabSig(false);
        }

        private void SetTabRel(bool on)
        {
            switch ((Hub != null) && (Hub.Cfg != null) ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.ShowTabRel = on;
                    break;
                default:
                    break;
            }
            ApplyMode(WorkMode, true);
            switch (on && ((WorkMode == 1) || (WorkMode == 4)) ? 1 : 0)
            {
                case 1:
                    Tabs.SelectedItem = TabRel;
                    RelSeen = -1;
                    RefreshRel(1);
                    DrawForce = 1;
                    ScheduleDraw();
                    Tip("已显示温差关系");
                    break;
                default:
                    switch ((TabTrend != null) && (TabTrend.Visibility == Visibility.Visible) ? 1 : 0)
                    {
                        case 1:
                            Tabs.SelectedItem = TabTrend;
                            break;
                        default:
                            break;
                    }
                    Tip("已隐藏温差关系");
                    break;
            }
        }

        private void SetTabSig(bool on)
        {
            switch ((Hub != null) && (Hub.Cfg != null) ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.ShowTabSig = on;
                    break;
                default:
                    break;
            }
            ApplyMode(WorkMode, true);
            switch (on && ((WorkMode == 1) || (WorkMode == 4)) ? 1 : 0)
            {
                case 1:
                    Tabs.SelectedItem = TabSig;
                    SigForce = true;
                    RefreshSig();
                    DrawForce = 1;
                    ScheduleDraw();
                    Tip("已显示信号分析");
                    break;
                default:
                    switch ((TabTrend != null) && (TabTrend.Visibility == Visibility.Visible) ? 1 : 0)
                    {
                        case 1:
                            Tabs.SelectedItem = TabTrend;
                            break;
                        default:
                            break;
                    }
                    Tip("已隐藏信号分析");
                    break;
            }
        }

        private bool ProbeUiOn()
        {
            return (WorkMode == 1) || (WorkMode == 4);
        }

        private bool NewRegOn()
        {
            return WorkMode == 4;
        }

        private void ApplyNewRegUi()
        {
            Visibility v;
            v = NewRegOn() ? Visibility.Visible : Visibility.Collapsed;
            switch (PanNewCal != null ? 1 : 0)
            {
                case 1:
                    PanNewCal.Visibility = v;
                    break;
                default:
                    break;
            }
            switch (PanFaAlgoImport != null ? 1 : 0)
            {
                case 1:
                    PanFaAlgoImport.Visibility = v;
                    break;
                default:
                    break;
            }
            SetPanVis(PanTrim006B, NewRegOn() ? Visibility.Collapsed : Visibility.Visible);
            SetPanVis(PanFitAlpha0072, NewRegOn() ? Visibility.Collapsed : Visibility.Visible);
            SetPanVis(PanFitGain0073, NewRegOn() ? Visibility.Collapsed : Visibility.Visible);
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    switch (Lbl006A != null ? 1 : 0)
                    {
                        case 1:
                            Lbl006A.Text = "006A：默认 2 分段反演；0 纯反演（满量程 0054）；1 三次多项式。分段低段满量程校准是 007A。007B 只读：0 低段，1 高段。浓度系数在 0090–00B1，float32，高 16 位在前。";
                            break;
                        default:
                            break;
                    }
                    SetCmbText(CmbModel0, "0 纯反演");
                    SetCmbText(CmbModel1, "1 三次多项式");
                    SetCmbText(CmbModel2, "2 分段反演");
                    SetCmbText(CmbModel3, "3 分段反演");
                    SetLblText(LblPolyA, "拟合a 0096");
                    SetLblText(LblPolyB, "拟合b 0098");
                    SetLblText(LblPolyC, "拟合c 009A");
                    switch (LblDriftHint != null ? 1 : 0)
                    {
                        case 1:
                            LblDriftHint.Text = "温漂 00A8–00B1：α0 α1 α2 β0 β1，float32。读回后填到浓度温漂的对应框。";
                            break;
                        default:
                            break;
                    }
                    SetLblText(LblDriftA0, "α0 00A8");
                    SetLblText(LblDriftA1, "α1 00AA");
                    SetLblText(LblDriftA2, "α2 00AC");
                    SetLblText(LblDriftB0, "β0 00AE");
                    SetLblText(LblDriftB1, "β1 00B0");
                    SetHintText(LblFaAlphaHint, "新寄存器模式不再使用 006B、0072、0073。浓度系数走 0090–00B1。");
                    SetHintText(LblFaPolyHint, "用下方勾选的采点拟合。拟合后按当前标定填对应寄存器框，不自动写探头；需写入时到寄存器页点写入。");
                    SetHintText(LblFaGainHint, "10000 = 增益 1。满量程写 0054。标气 ppm 在上方模型区填写（与采点共用）。");
                    SetBtnTip(BtnFaQuadFill, "填入 2026-12-18 合成温漂：T0=25，α0 α1 α2 β0 β1。同时填到寄存器页 00A8–00B1，不写探头。");
                    SetBtnTip(BtnFaQuadWrite, "把这里的 α0 α1 α2 β0 β1 写入探头 00A8–00B1。");
                    SetBtnTip(BtnFaQuadRead, "读取探头 00A8–00B1，填到这里的 α0 α1 α2 β0 β1。");
                    break;
                default:
                    switch (Lbl006A != null ? 1 : 0)
                    {
                        case 1:
                            Lbl006A.Text = "006A：0 反演（满量程 0054），1 多项式（满量程 0073），2 和 3 都是双反演。低段 Span 0.428676，高段 Span 0.594914，分界 100 ppm。007B 只读：0 低段，1 高段。007C 是固件温度归一化 FA，007D 是固件 FA₀。";
                            break;
                        default:
                            break;
                    }
                    SetCmbText(CmbModel0, "0 反演");
                    SetCmbText(CmbModel1, "1 多项式");
                    SetCmbText(CmbModel2, "2 双反演");
                    SetCmbText(CmbModel3, "3 双反演");
                    SetHintText(LblFaAlphaHint, "三次项 α 是 0072，指数 α 是 006B。三次项增益是 0073，指数增益是 0054。默认 0.001，指数值约 0.0036。");
                    SetHintText(LblFaPolyHint, "用下方勾选的采点拟合。拟合后按当前标定填对应寄存器框，不自动写探头；需写入时到寄存器页点写入。");
                    SetHintText(LblFaGainHint, "10000 = 增益 1。指数写 0054，三次项写 0073。标气 ppm 在上方模型区填写（与采点共用）。");
                    SetBtnTip(BtnFaQuadFill, "填入 2026-12-18 合成温漂：T0=25，α0 α1 α2 β0 β1。同时填到寄存器页 00F0–00F9，不写探头。");
                    SetBtnTip(BtnFaQuadWrite, "把这里的 α0 α1 α2 β0 β1 写入探头 00F0–00F9。");
                    SetBtnTip(BtnFaQuadRead, "读取探头 00F0–00F9，填到这里的 α0 α1 α2 β0 β1。");
                    SetLblText(LblPolyA, "拟合a");
                    SetLblText(LblPolyB, "拟合b");
                    SetLblText(LblPolyC, "拟合c");
                    switch (LblDriftHint != null ? 1 : 0)
                    {
                        case 1:
                            LblDriftHint.Text = "温漂 00F0–00F9：α0 α1 α2 β0 β1，有符号 32 位，物理量×1e10。读回后填到浓度温漂的对应框。";
                            break;
                        default:
                            break;
                    }
                    SetLblText(LblDriftA0, "α0 00F0");
                    SetLblText(LblDriftA1, "α1 00F2");
                    SetLblText(LblDriftA2, "α2 00F4");
                    SetLblText(LblDriftB0, "β0 00F6");
                    SetLblText(LblDriftB1, "β1 00F8");
                    break;
            }
        }

        private static void SetCmbText(ComboBoxItem item, string text)
        {
            switch (item != null ? 1 : 0)
            {
                case 1:
                    item.Content = text;
                    break;
                default:
                    break;
            }
        }

        private static void SetLblText(Label lab, string text)
        {
            switch (lab != null ? 1 : 0)
            {
                case 1:
                    lab.Content = text;
                    break;
                default:
                    break;
            }
        }

        private static void SetPanVis(FrameworkElement pan, Visibility vis)
        {
            switch (pan != null ? 1 : 0)
            {
                case 1:
                    pan.Visibility = vis;
                    break;
                default:
                    break;
            }
        }

        private static void SetHintText(TextBlock lab, string text)
        {
            switch (lab != null ? 1 : 0)
            {
                case 1:
                    lab.Text = text;
                    break;
                default:
                    break;
            }
        }

        private static void SetBtnTip(Button btn, string text)
        {
            switch (btn != null ? 1 : 0)
            {
                case 1:
                    btn.ToolTip = text;
                    break;
                default:
                    break;
            }
        }

        /* 新寄存器模式里，这些旧系数地址已被 0090–00B1 替换。 */
        private bool NewRegSkipAddr(ushort addr)
        {
            int skip;
            skip = 0;
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    switch (addr)
                    {
                        case ModbusRegisterMap.ConcTrimAddr:
                        case ModbusRegisterMap.PolyAHAddr:
                        case ModbusRegisterMap.PolyALAddr:
                        case ModbusRegisterMap.PolyBHAddr:
                        case ModbusRegisterMap.PolyBLAddr:
                        case ModbusRegisterMap.PolyCHAddr:
                        case ModbusRegisterMap.PolyCLAddr:
                        case ModbusRegisterMap.FitAlphaAddr:
                        case ModbusRegisterMap.FitGainAddr:
                        case ModbusRegisterMap.DriftA0HAddr:
                        case ModbusRegisterMap.DriftA0LAddr:
                        case ModbusRegisterMap.DriftA1HAddr:
                        case ModbusRegisterMap.DriftA1LAddr:
                        case ModbusRegisterMap.DriftA2HAddr:
                        case ModbusRegisterMap.DriftA2LAddr:
                        case ModbusRegisterMap.DriftB0HAddr:
                        case ModbusRegisterMap.DriftB0LAddr:
                        case ModbusRegisterMap.DriftB1HAddr:
                        case ModbusRegisterMap.DriftB1LAddr:
                            skip = 1;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return skip == 1;
        }

        #endregion

        #region 探头寄存器 / 调试 / 日志

        private int HoldMon()
        {
            int was;
            was = 0;
            switch ((Hub != null) && (Hub.Monitor != null) ? 1 : 0)
            {
                case 1:
                    was = Hub.Monitor.Mon_Hold();
                    break;
                default:
                    break;
            }
            return was;
        }

        private void ReleaseMon(int was)
        {
            int interval;
            switch (was)
            {
                case 1:
                    interval = ((Hub.State != null) && (Hub.State.Run != null) && (Hub.State.Run.IntervalMs > 0))
                        ? Hub.State.Run.IntervalMs : 500;
                    Hub.Monitor.Mon_Resume(interval);
                    RefreshStatus();
                    break;
                default:
                    break;
            }
        }

        private t_ProbeCalPack ReadCalPack(int slave)
        {
            return ProbeCalPack.Read(Hub.Proto, slave, Hub.State.RegMiss, NewRegOn() ? 1 : 0);
        }

        private bool NeedLink()
        {
            bool ok;
            ok = Hub.Proto.IsConnected;
            switch (ok ? 1 : 0)
            {
                case 0:
                    MessageBox.Show("请先连接");
                    break;
                default:
                    break;
            }
            return ok;
        }

        private async void BtnRegRead_Click(object sender, RoutedEventArgs e)
        {
            await ReadRegsAsync();
        }

        private async void BtnRegWrite_Click(object sender, RoutedEventArgs e)
        {
            t_RegW[] rows;
            int i;
            int split;
            switch (NeedLink() ? 1 : 0)
            {
                case 1:
                    split = SyncKtyB32ToHl();
                    switch (split)
                    {
                        case -1:
                            Tip("β 请填十进制（如 297073）或十六进制 00048871");
                            return;
                        default:
                            break;
                    }
                    rows = RegWriteList();
                    switch (rows.Length < 1 ? 1 : 0)
                    {
                        case 1:
                            Tip("请先勾选要写入的组");
                            return;
                        default:
                            break;
                    }
                    for (i = 0; i < rows.Length; i++)
                    {
                        switch (ConfirmZeroWrite(rows[i]) ? 1 : 0)
                        {
                            case 1:
                                ApplyPutReg(rows[i]);
                                break;
                            default:
                                break;
                        }
                    }
                    Hub.Hub_RecOp("写寄存器", "可写项", CurTab());
                    await ReadWroteRegsAsync(rows);
                    break;
                default:
                    break;
            }
        }

        private async void BtnRegWriteOne_Click(object sender, RoutedEventArgs e)
        {
            Button btn;
            string key;
            t_RegW row;
            int ok;
            btn = sender as Button;
            key = (btn != null) ? (btn.Tag as string) : "";
            switch (NeedLink() && !string.IsNullOrEmpty(key) ? 1 : 0)
            {
                case 1:
                    switch (key)
                    {
                        case "ktyb32":
                            ok = PutKtyB32();
                            switch (ok)
                            {
                                case 1:
                                    Hub.Hub_RecOp("写寄存器", "PTC β32", CurTab());
                                    await ReadRegsAsync();
                                    break;
                                default:
                                    Tip("β 请填十进制（如 297073）或十六进制 00048871");
                                    break;
                            }
                            break;
                        case "refamp":
                            ok = PutOptI32(TxtOptRefAmp, ModbusRegisterMap.OptAmpScale,
                                ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.RefTcAmpLAddr, "REF AMP");
                            await FinishOptWrite(ok, "REF AMP");
                            break;
                        case "refa":
                            ok = PutOptI32(TxtOptRefA, ModbusRegisterMap.OptAScale,
                                ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.RefTcALAddr, "REF A");
                            await FinishOptWrite(ok, "REF A");
                            break;
                        case "refb":
                            ok = PutOptI32(TxtOptRefB, ModbusRegisterMap.OptBScale,
                                ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.RefTcBLAddr, "REF B");
                            await FinishOptWrite(ok, "REF B");
                            break;
                        case "actamp":
                            ok = PutOptI32(TxtOptActAmp, ModbusRegisterMap.OptAmpScale,
                                ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.ActTcAmpLAddr, "ACT AMP");
                            await FinishOptWrite(ok, "ACT AMP");
                            break;
                        case "acta":
                            ok = PutOptI32(TxtOptActA, ModbusRegisterMap.OptAScale,
                                ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.ActTcALAddr, "ACT A");
                            await FinishOptWrite(ok, "ACT A");
                            break;
                        case "actb":
                            ok = PutOptI32(TxtOptActB, ModbusRegisterMap.OptBScale,
                                ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.ActTcBLAddr, "ACT B");
                            await FinishOptWrite(ok, "ACT B");
                            break;
                        case "calinvspan":
                            ok = PutF32(TxtCalInvSpan, ModbusRegisterMap.CalInvSpanHAddr, "纯反演Span");
                            await FinishF32Write(ok, "纯反演Span");
                            break;
                        case "calinvb":
                            ok = PutF32(TxtCalInvB, ModbusRegisterMap.CalInvBHAddr, "纯反演b");
                            await FinishF32Write(ok, "纯反演b");
                            break;
                        case "calinvc":
                            ok = PutF32(TxtCalInvC, ModbusRegisterMap.CalInvCHAddr, "纯反演c");
                            await FinishF32Write(ok, "纯反演c");
                            break;
                        case "polya":
                            ok = NewRegOn()
                                ? PutF32(TxtPolyA, ModbusRegisterMap.CalPolyAHAddr, "拟合a")
                                : PutOptI32(TxtPolyA, ModbusRegisterMap.ConcTrimScale,
                                    ModbusRegisterMap.PolyAHAddr, ModbusRegisterMap.PolyALAddr, "拟合a");
                            await FinishPolyWrite(ok, "拟合a");
                            break;
                        case "polyb":
                            ok = NewRegOn()
                                ? PutF32(TxtPolyB, ModbusRegisterMap.CalPolyBHAddr, "拟合b")
                                : PutOptI32(TxtPolyB, ModbusRegisterMap.ConcTrimScale,
                                    ModbusRegisterMap.PolyBHAddr, ModbusRegisterMap.PolyBLAddr, "拟合b");
                            await FinishPolyWrite(ok, "拟合b");
                            break;
                        case "polyc":
                            ok = NewRegOn()
                                ? PutF32(TxtPolyC, ModbusRegisterMap.CalPolyCHAddr, "拟合c")
                                : PutOptI32(TxtPolyC, ModbusRegisterMap.ConcTrimScale,
                                    ModbusRegisterMap.PolyCHAddr, ModbusRegisterMap.PolyCLAddr, "拟合c");
                            await FinishPolyWrite(ok, "拟合c");
                            break;
                        case "calhispan":
                            ok = PutF32(TxtCalHiSpan, ModbusRegisterMap.CalHiSpanHAddr, "高段Span");
                            await FinishF32Write(ok, "高段Span");
                            break;
                        case "calhib":
                            ok = PutF32(TxtCalHiB, ModbusRegisterMap.CalHiBHAddr, "高段b");
                            await FinishF32Write(ok, "高段b");
                            break;
                        case "calhic":
                            ok = PutF32(TxtCalHiC, ModbusRegisterMap.CalHiCHAddr, "高段c");
                            await FinishF32Write(ok, "高段c");
                            break;
                        case "callospan":
                            ok = PutF32(TxtCalLoSpan, ModbusRegisterMap.CalLoSpanHAddr, "低段Span");
                            await FinishF32Write(ok, "低段Span");
                            break;
                        case "callob":
                            ok = PutF32(TxtCalLoB, ModbusRegisterMap.CalLoBHAddr, "低段b");
                            await FinishF32Write(ok, "低段b");
                            break;
                        case "calloc":
                            ok = PutF32(TxtCalLoC, ModbusRegisterMap.CalLoCHAddr, "低段c");
                            await FinishF32Write(ok, "低段c");
                            break;
                        case "drifta0":
                            ok = PutDrift(TxtDriftA0, TxtFaQuadA0,
                                ModbusRegisterMap.DriftA0HAddr, ModbusRegisterMap.DriftA0LAddr, "温漂α0");
                            await FinishOptWrite(ok, "温漂α0");
                            break;
                        case "drifta1":
                            ok = PutDrift(TxtDriftA1, TxtFaQuadA1,
                                ModbusRegisterMap.DriftA1HAddr, ModbusRegisterMap.DriftA1LAddr, "温漂α1");
                            await FinishOptWrite(ok, "温漂α1");
                            break;
                        case "drifta2":
                            ok = PutDrift(TxtDriftA2, TxtFaQuadA2,
                                ModbusRegisterMap.DriftA2HAddr, ModbusRegisterMap.DriftA2LAddr, "温漂α2");
                            await FinishOptWrite(ok, "温漂α2");
                            break;
                        case "driftb0":
                            ok = PutDrift(TxtDriftB0, TxtFaQuadBt0,
                                ModbusRegisterMap.DriftB0HAddr, ModbusRegisterMap.DriftB0LAddr, "温漂β0");
                            await FinishOptWrite(ok, "温漂β0");
                            break;
                        case "driftb1":
                            ok = PutDrift(TxtDriftB1, TxtFaQuadBt1,
                                ModbusRegisterMap.DriftB1HAddr, ModbusRegisterMap.DriftB1LAddr, "温漂β1");
                            await FinishOptWrite(ok, "温漂β1");
                            break;
                        case "invblo":
                            ok = PutOptI32(TxtInvBLo, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.InvBLoHAddr, ModbusRegisterMap.InvBLoLAddr, "低反演b");
                            await FinishPolyWrite(ok, "低反演b");
                            break;
                        case "invclo":
                            ok = PutOptI32(TxtInvCLo, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.InvCLoHAddr, ModbusRegisterMap.InvCLoLAddr, "低反演c");
                            await FinishPolyWrite(ok, "低反演c");
                            break;
                        case "invspanlo":
                            ok = PutOptI32(TxtInvSpanLo, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.InvSpanLoHAddr, ModbusRegisterMap.InvSpanLoLAddr, "低SPAN");
                            await FinishPolyWrite(ok, "低SPAN");
                            break;
                        case "invbhi":
                            ok = PutOptI32(TxtInvBHi, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.InvBHiHAddr, ModbusRegisterMap.InvBHiLAddr, "高反演b");
                            await FinishPolyWrite(ok, "高反演b");
                            break;
                        case "invchi":
                            ok = PutOptI32(TxtInvCHi, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.InvCHiHAddr, ModbusRegisterMap.InvCHiLAddr, "高反演c");
                            await FinishPolyWrite(ok, "高反演c");
                            break;
                        case "invspanhi":
                            ok = PutOptI32(TxtInvSpanHi, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.InvSpanHiHAddr, ModbusRegisterMap.InvSpanHiLAddr, "高SPAN");
                            await FinishPolyWrite(ok, "高SPAN");
                            break;
                        case "polyalo":
                            ok = PutOptI32(TxtPolyALo, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.PolyALoHAddr, ModbusRegisterMap.PolyALoLAddr, "低多项a");
                            await FinishPolyWrite(ok, "低多项a");
                            break;
                        case "polyblo":
                            ok = PutOptI32(TxtPolyBLo, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.PolyBLoHAddr, ModbusRegisterMap.PolyBLoLAddr, "低多项b");
                            await FinishPolyWrite(ok, "低多项b");
                            break;
                        case "polyclo":
                            ok = PutOptI32(TxtPolyCLo, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.PolyCLoHAddr, ModbusRegisterMap.PolyCLoLAddr, "低多项c");
                            await FinishPolyWrite(ok, "低多项c");
                            break;
                        case "zerobiascal":
                            await TrigZeroBiasCalAsync();
                            break;
                        case "facreset":
                            await TrigFacResetAsync();
                            break;
                        default:
                            ok = TryRegWriteOne(key, out row);
                            switch (ok)
                            {
                                case 1:
                                    switch (ConfirmZeroWrite(row) ? 1 : 0)
                                    {
                                        case 1:
                                            ApplyPutReg(row);
                                            Hub.Hub_RecOp("写寄存器", row.Name, CurTab());
                                            await ReadRegsAsync();
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                                case 0:
                                    Tip("该项为空或无效，无法写入");
                                    break;
                                default:
                                    Tip("未知可写项: " + key);
                                    break;
                            }
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        /* 写 0047=1 会触发探头零点校准；会先清零偏 0075 */
        private static bool ConfirmZeroWrite(t_RegW row)
        {
            bool go;
            go = true;
            switch ((row.Addr == ModbusRegisterMap.ZeroAddr) && (row.Val == 1) ? 1 : 0)
            {
                case 1:
                    go = MessageBox.Show(
                        "将先写 0075=0 清零偏 d，再向 0047 写 1 触发传统零点校准，确认？",
                        "零点写入", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
                    break;
                default:
                    break;
            }
            return go;
        }

        private void ApplyPutReg(t_RegW row)
        {
            int ok;
            ushort adr;
            switch ((row.Addr == ModbusRegisterMap.ZeroAddr) && (row.Val == 1) ? 1 : 0)
            {
                case 1:
                    ok = PutReg(new t_RegW
                    {
                        Addr = ModbusRegisterMap.ZeroBiasAddr,
                        Val = 0,
                        Name = "零偏d清零"
                    });
                    switch (ok)
                    {
                        case 1:
                            break;
                        default:
                            Tip("清零偏 0075 失败，已中止传统零点");
                            return;
                    }
                    break;
                default:
                    break;
            }
            ok = PutReg(row);
            switch ((ok == 1) && (row.Addr == ModbusRegisterMap.AdrAddr) ? 1 : 0)
            {
                case 1:
                    adr = row.Val;
                    Hub.Proto.SetSlaveId(adr);
                    TxtSlave.Text = adr.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
        }

        /* 读 0076 触发探头零偏校准，再刷新 0075 */
        private async Task TrigZeroBiasCalAsync()
        {
            bool go;
            go = MessageBox.Show(
                "通氮气稳定后，读 0076 将触发探头零偏校准（不改 R0）。继续？",
                "零偏校准", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
            switch (go ? 1 : 0)
            {
                case 1:
                    Tip("正在触发零偏校准…");
                    try
                    {
                        await Task.Run(() => Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.ZeroBiasCalAddr));
                        Hub.Hub_RecOp("写寄存器", "零偏校准读0076", CurTab());
                        Log("已读 0x0076 触发零偏校准");
                        await ReadRegsAsync();
                        Tip("零偏校准已触发，0075 已刷新");
                    }
                    catch (Exception ex)
                    {
                        Tip("零偏校准失败: " + ex.Message);
                    }
                    break;
                default:
                    break;
            }
        }

        /* 写 0077=1 恢复探头出厂设置 */
        private async Task TrigFacResetAsync()
        {
            bool go;
            t_RegW row;
            go = MessageBox.Show(
                "向 0077 写入 1 将恢复探头出厂设置，确认？",
                "恢复出厂", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
            switch (go ? 1 : 0)
            {
                case 1:
                    row = new t_RegW
                    {
                        Addr = ModbusRegisterMap.FacResetAddr,
                        Val = 1,
                        Name = "恢复出厂"
                    };
                    ApplyPutReg(row);
                    Hub.Hub_RecOp("写寄存器", row.Name, CurTab());
                    await ReadRegsAsync();
                    Tip("已写 0077=1");
                    break;
                default:
                    break;
            }
        }

        private async void BtnCalPackExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_ProbeCalPack pack;
            int slave;
            int hold;
            hold = 0;
            switch (NeedLink() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            slave = ParseInt(TxtSlave.Text, 248);
            Tip("正在读取标定寄存器…");
            hold = HoldMon();
            try
            {
                pack = await Task.Run(() => ReadCalPack(slave));
                dlg = new SaveFileDialog
                {
                    Filter = ProbeCalPack.FileFilter,
                    FileName = ProbeCalPack.SuggestFileName(pack, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
                };
                switch (dlg.ShowDialog() == true ? 1 : 0)
                {
                    case 1:
                        FileAtom.Write(dlg.FileName, ProbeCalPack.ToJson(pack));
                        Log("标定包导出 " + dlg.FileName + " " + ProbeCalPack.Summary(pack));
                        Hub.Hub_RecOp("标定包", "导出", CurTab());
                        Tip("已导出\n" + ProbeCalPack.Summary(pack));
                        await ReadRegsAsync();
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                Tip("导出失败: " + ex.Message);
            }
            ReleaseMon(hold);
        }

        private async void BtnCalPackImport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg;
            t_ProbeCalPack pack;
            t_ProbeCalIo io;
            string json;
            bool go;
            switch (NeedLink() ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            dlg = new OpenFileDialog { Filter = ProbeCalPack.FileFilter };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            try
            {
                json = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                pack = ProbeCalPack.FromJson(json);
            }
            catch (Exception ex)
            {
                Tip("打开标定包失败: " + ex.Message);
                return;
            }
            switch (ConfirmPackSensor(pack))
            {
                case 0:
                    Tip("已放弃导入标定包");
                    return;
                default:
                    break;
            }
            go = MessageBox.Show(
                "将把下列标定写回当前探头（回读校验）：\n"
                + ProbeCalPack.Summary(pack) + "\n\n"
                + "文件: " + Path.GetFileName(dlg.FileName) + "\n确认写入？",
                "导入标定包", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
            switch (go ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            Tip("正在写回标定寄存器…");
            try
            {
                io = await Task.Run(() => ProbeCalPack.Write(Hub.Proto, pack, true));
                ApplyPackAdr(io);
                Log("标定包导入 " + dlg.FileName + " " + io.Msg);
                Hub.Hub_RecOp("标定包", "导入写回", CurTab());
                Tip(io.Msg);
                await ReadRegsAsync();
            }
            catch (Exception ex)
            {
                Tip("写回失败: " + ex.Message);
            }
        }

        private void ApplyPackAdr(t_ProbeCalIo io)
        {
            switch ((io == null) || (io.NewAdr <= 0) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    Hub.Proto.SetSlaveId(io.NewAdr);
                    TxtSlave.Text = io.NewAdr.ToString(CultureInfo.InvariantCulture);
                    switch ((Hub.Cfg != null) && (Hub.Cfg.Comm != null) ? 1 : 0)
                    {
                        case 1:
                            Hub.Cfg.Comm.SlaveId = io.NewAdr;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private async Task ReadRegsAsync()
        {
            t_RegSnap snap;
            int hold;
            hold = 0;
            switch (NeedLink() ? 1 : 0)
            {
                case 1:
                    BtnRegAll.IsEnabled = false;
                    Tip("正在读取寄存器…");
                    hold = HoldMon();
                    try
                    {
                        snap = await Task.Run(() => GrabRegs());
                        ApplySnap(snap);
                        Log("探头寄存器已读取");
                        Hub.Hub_RecOp("读寄存器", "全部", CurTab());
                    }
                    catch (Exception ex)
                    {
                        Tip("读寄存器失败: " + ex.Message);
                    }
                    ReleaseMon(hold);
                    BtnRegAll.IsEnabled = true;
                    break;
                default:
                    break;
            }
        }

        private async Task ReadWroteRegsAsync(t_RegW[] wrote)
        {
            t_RegBox[] rows;
            ushort[] vals;
            int[] oks;
            int hold;
            int i;
            int j;
            hold = HoldMon();
            try
            {
                vals = new ushort[wrote.Length];
                oks = new int[wrote.Length];
                await Task.Run(() =>
                {
                    short raw;
                    int k;
                    for (k = 0; k < wrote.Length; k++)
                    {
                        raw = 0;
                        switch (Hub.Proto.TryReadOnce(wrote[k].Addr, out raw))
                        {
                            case 1:
                                vals[k] = (ushort)raw;
                                oks[k] = 1;
                                break;
                            default:
                                oks[k] = 0;
                                break;
                        }
                    }
                });
                rows = RegReadList();
                for (i = 0; i < wrote.Length; i++)
                {
                    switch (oks[i])
                    {
                        case 1:
                            for (j = 0; j < rows.Length; j++)
                            {
                                switch ((rows[j].Addr == wrote[i].Addr) && (rows[j].Box != null) ? 1 : 0)
                                {
                                    case 1:
                                        rows[j].Box.Text = FmtReg(vals[i], rows[j].Kind);
                                        break;
                                    default:
                                        break;
                                }
                            }
                            break;
                        default:
                            break;
                    }
                }
                switch (NewRegOn() ? 1 : 0)
                {
                    case 1:
                        t_CalCoef coef;
                        coef = new t_CalCoef();
                        await Task.Run(() => GrabCalCoef(coef));
                        ApplyCalCoef(coef);
                        break;
                    default:
                        FillPolyFromHl();
                        FillDriftFromHl();
                        break;
                }
                Tip("已按写入地址回读");
            }
            catch (Exception ex)
            {
                Tip("回读失败: " + ex.Message);
            }
            ReleaseMon(hold);
        }

        private t_RegSnap GrabRegs()
        {
            t_RegSnap s;
            t_RegBox[] rows;
            int i;
            int raw;
            int skipPoly;
            int skipCh;
            int skipPtc;
            int skipDrift;
            ushort ym;
            ushort day;
            ushort hi;
            ushort lo;
            s = new t_RegSnap();
            rows = RegReadList();
            s.Text = new string[rows.Length];
            skipPoly = 0;
            skipCh = 0;
            skipPtc = 0;
            skipDrift = 0;
            for (i = 0; i < rows.Length; i++)
            {
                s.Text[i] = "失败";
                switch (SkipGrab(rows[i].Addr, skipPoly, skipCh, skipPtc, skipDrift) ? 1 : 0)
                {
                    case 1:
                        s.Text[i] = "无";
                        break;
                    default:
                        switch (t_RegMiss.Keep(rows[i].Addr))
                        {
                            case 1:
                                try
                                {
                                    raw = Hub.Proto.ReadHoldingRegister(rows[i].Addr);
                                    s.Text[i] = FmtReg(raw, rows[i].Kind);
                                }
                                catch (Exception ex)
                                {
                                    Log("读 0x" + rows[i].Addr.ToString("X4") + " " + ex.Message);
                                }
                                break;
                            default:
                                s.Text[i] = ReadOptText(rows[i].Addr, rows[i].Kind);
                                switch ((s.Text[i] == "失败") || (s.Text[i] == "无") ? 1 : 0)
                                {
                                    case 1:
                                        skipPoly = InOldPoly(rows[i].Addr) ? 1 : skipPoly;
                                        skipCh = InCh(rows[i].Addr) ? 1 : skipCh;
                                        skipPtc = InPtc(rows[i].Addr) ? 1 : skipPtc;
                                        skipDrift = InDrift(rows[i].Addr) ? 1 : skipDrift;
                                        break;
                                    default:
                                        break;
                                }
                                break;
                        }
                        break;
                }
            }
            s.FlagHint = ProbeReg.Pr_Flag(ParseHexU16(s.Text[0]));
            ym = ReadU16(ModbusRegisterMap.SnYmAddr);
            switch (Hub.State.RegMiss.Dead(ModbusRegisterMap.SnYmAddr) != 0 ? 1 : 0)
            {
                case 1:
                    day = 0;
                    hi = 0;
                    lo = 0;
                    s.Sn = "";
                    break;
                default:
                    day = ReadU16(ModbusRegisterMap.SnDayAddr);
                    hi = ReadU16(ModbusRegisterMap.SnHiAddr);
                    lo = ReadU16(ModbusRegisterMap.SnLoAddr);
                    s.Sn = ProbeReg.Pr_Sn(ym, day, hi, lo);
                    break;
            }
            switch (Hub.State.RegMiss.Dead(ModbusRegisterMap.VerAddr) != 0 ? 1 : 0)
            {
                case 1:
                    s.Ver = "";
                    break;
                default:
                    s.Ver = ReadU16(ModbusRegisterMap.VerAddr).ToString(CultureInfo.InvariantCulture)
                        + "." + ReadU16(ModbusRegisterMap.Ver2Addr).ToString(CultureInfo.InvariantCulture);
                    break;
            }
            s.Filt = ProbeReg.Pr_FiltMode(ReadU16(ModbusRegisterMap.ConcFiltAddr));
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    s.Coef = new t_CalCoef();
                    GrabCalCoef(s.Coef);
                    break;
                default:
                    break;
            }
            return s;
        }

        private void ApplySnap(t_RegSnap s)
        {
            t_RegBox[] rows;
            int i;
            int n;
            rows = RegReadList();
            n = (s.Text == null) ? 0 : s.Text.Length;
            n = (n > rows.Length) ? rows.Length : n;
            for (i = 0; i < n; i++)
            {
                rows[i].Box.Text = s.Text[i];
            }
            LblRegFlag.Text = s.FlagHint;
            TxtRegSn.Text = s.Sn;
            TxtRegVer.Text = s.Ver;
            FillKtyB32FromHl();
            FillOptFromHl();
            FillPolyFromHl();
            FillDriftFromHl();
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    ApplyCalCoef(s.Coef);
                    break;
                default:
                    break;
            }
            FillZeroTc();
            CmbRegFilt.SelectedIndex = s.Filt;
            TxtPtc2.Text = string.IsNullOrWhiteSpace(TxtRegPtc.Text) ? "—" : TxtRegPtc.Text;
            Hub.State.Probe.FiltMode = s.Filt;
            Hub.State.Probe.Text = s.FlagHint;
            Hub.State.Probe.At = DateTime.Now;
            Hub.State.Probe.Flag = ParseHexU16(((s.Text != null) && (s.Text.Length > 0)) ? s.Text[0] : "0");
            PaintFlag();
            PaintDual();
        }

        private t_RegBox[] RegReadList()
        {
            t_RegBox[] all;
            List<t_RegBox> xs;
            int i;
            all = new t_RegBox[]
            {
                new t_RegBox { Addr = ModbusRegisterMap.FlagAddr, Box = TxtRegFlag, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ConcAddr, Box = TxtRegConc, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.TempAddr, Box = TxtRegTemp, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.UnitAddr, Box = TxtRegUnit, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.AdrAddr, Box = TxtRegAdr, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.PwmAddr, Box = TxtRegPwm, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.LockinAddr, Box = TxtLockin, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.RefAmpAddr, Box = TxtRegPa0, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.ActAmpAddr, Box = TxtRegPa1, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.ZeroTcAddr, Box = TxtRegR69, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.ZeroAddr, Box = TxtRegZero, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.FullAddr, Box = TxtRegSpan, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.FacZeroAddr, Box = TxtFacZero, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.FacSpanAddr, Box = TxtFacSpan, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.PtcAddr, Box = TxtRegPtc, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.KtyR25Addr, Box = TxtKtyR, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.KtyAAddr, Box = TxtKtyA, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.KtyBhAddr, Box = TxtKtyBh, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.KtyBlAddr, Box = TxtKtyBl, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.RefTcAmpHAddr, Box = TxtOptRefAmpH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.RefTcAmpLAddr, Box = TxtOptRefAmpL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.RefTcAHAddr, Box = TxtOptRefAH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.RefTcALAddr, Box = TxtOptRefAL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.RefTcBHAddr, Box = TxtOptRefBH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.RefTcBLAddr, Box = TxtOptRefBL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ActTcAmpHAddr, Box = TxtOptActAmpH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ActTcAmpLAddr, Box = TxtOptActAmpL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ActTcAHAddr, Box = TxtOptActAH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ActTcALAddr, Box = TxtOptActAL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ActTcBHAddr, Box = TxtOptActBH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ActTcBLAddr, Box = TxtOptActBL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftA0HAddr, Box = TxtDriftA0H, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftA0LAddr, Box = TxtDriftA0L, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftA1HAddr, Box = TxtDriftA1H, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftA1LAddr, Box = TxtDriftA1L, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftA2HAddr, Box = TxtDriftA2H, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftA2LAddr, Box = TxtDriftA2L, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftB0HAddr, Box = TxtDriftB0H, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftB0LAddr, Box = TxtDriftB0L, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftB1HAddr, Box = TxtDriftB1H, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.DriftB1LAddr, Box = TxtDriftB1L, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.ConcModelAddr, Box = TxtConcModelRaw, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.ConcTrimAddr, Box = TxtConcTrimRaw, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.PolyAHAddr, Box = TxtPolyAH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.PolyALAddr, Box = TxtPolyAL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.PolyBHAddr, Box = TxtPolyBH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.PolyBLAddr, Box = TxtPolyBL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.PolyCHAddr, Box = TxtPolyCH, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.PolyCLAddr, Box = TxtPolyCL, Kind = 2 },
                new t_RegBox { Addr = ModbusRegisterMap.SegLoFsAddr, Box = TxtSegLoFs, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.SegSideAddr, Box = TxtSegSideRaw, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.FitAlphaAddr, Box = TxtFitAlphaRaw, Kind = 1 },
                new t_RegBox { Addr = ModbusRegisterMap.FitGainAddr, Box = TxtFitGain, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.FitT0Addr, Box = TxtFitT0Raw, Kind = 0 },
                new t_RegBox { Addr = ModbusRegisterMap.ZeroBiasAddr, Box = TxtZeroBiasRaw, Kind = 1 }
            };
            xs = new List<t_RegBox>();
            for (i = 0; i < all.Length; i++)
            {
                switch (NewRegSkipAddr(all[i].Addr) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        xs.Add(all[i]);
                        break;
                }
            }
            return xs.ToArray();
        }

        private t_RegW[] RegWriteList()
        {
            string[] keys;
            List<t_RegW> xs;
            t_RegW row;
            int i;
            int ok;
            keys = RegWriteKeys();
            xs = new List<t_RegW>();
            for (i = 0; i < keys.Length; i++)
            {
                switch (KeepWriteKey(keys[i]) ? 1 : 0)
                {
                    case 1:
                        ok = TryRegWriteOne(keys[i], out row);
                        switch (ok)
                        {
                            case 1:
                                xs.Add(row);
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            switch (WrOn(ChkWrCh) ? 1 : 0)
            {
                case 1:
                    AddOptPair(xs, TxtOptRefAmp, ModbusRegisterMap.OptAmpScale,
                        ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.RefTcAmpLAddr, "REF AMP");
                    AddOptPair(xs, TxtOptRefA, ModbusRegisterMap.OptAScale,
                        ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.RefTcALAddr, "REF A");
                    AddOptPair(xs, TxtOptRefB, ModbusRegisterMap.OptBScale,
                        ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.RefTcBLAddr, "REF B");
                    AddOptPair(xs, TxtOptActAmp, ModbusRegisterMap.OptAmpScale,
                        ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.ActTcAmpLAddr, "ACT AMP");
                    AddOptPair(xs, TxtOptActA, ModbusRegisterMap.OptAScale,
                        ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.ActTcALAddr, "ACT A");
                    AddOptPair(xs, TxtOptActB, ModbusRegisterMap.OptBScale,
                        ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.ActTcBLAddr, "ACT B");
                    break;
                default:
                    break;
            }
            switch (WrOn(ChkWrConc) ? 1 : 0)
            {
                case 1:
                    AddCalCoefWrites(xs);
                    break;
                default:
                    break;
            }
            switch (WrOn(ChkWrDrift) ? 1 : 0)
            {
                case 1:
                    switch (NewRegOn() ? 1 : 0)
                    {
                        case 1:
                            AddF32Pair(xs, TxtDriftA0, ModbusRegisterMap.Fa2tA0HAddr, "温漂α0");
                            AddF32Pair(xs, TxtDriftA1, ModbusRegisterMap.Fa2tA1HAddr, "温漂α1");
                            AddF32Pair(xs, TxtDriftA2, ModbusRegisterMap.Fa2tA2HAddr, "温漂α2");
                            AddF32Pair(xs, TxtDriftB0, ModbusRegisterMap.Fa2tB0HAddr, "温漂β0");
                            AddF32Pair(xs, TxtDriftB1, ModbusRegisterMap.Fa2tB1HAddr, "温漂β1");
                            break;
                        default:
                            AddOptPair(xs, TxtDriftA0, ModbusRegisterMap.DriftScale,
                                ModbusRegisterMap.DriftA0HAddr, ModbusRegisterMap.DriftA0LAddr, "温漂α0");
                            AddOptPair(xs, TxtDriftA1, ModbusRegisterMap.DriftScale,
                                ModbusRegisterMap.DriftA1HAddr, ModbusRegisterMap.DriftA1LAddr, "温漂α1");
                            AddOptPair(xs, TxtDriftA2, ModbusRegisterMap.DriftScale,
                                ModbusRegisterMap.DriftA2HAddr, ModbusRegisterMap.DriftA2LAddr, "温漂α2");
                            AddOptPair(xs, TxtDriftB0, ModbusRegisterMap.DriftScale,
                                ModbusRegisterMap.DriftB0HAddr, ModbusRegisterMap.DriftB0LAddr, "温漂β0");
                            AddOptPair(xs, TxtDriftB1, ModbusRegisterMap.DriftScale,
                                ModbusRegisterMap.DriftB1HAddr, ModbusRegisterMap.DriftB1LAddr, "温漂β1");
                            break;
                    }
                    break;
                default:
                    break;
            }
            return xs.ToArray();
        }

        /* 保存时浓度算法保持寄存器始终全收，不跟当前公式和勾选走。 */
        private t_RegW[] RegSaveList()
        {
            List<t_RegW> xs;
            t_RegW[] extra;
            int i;
            int k;
            int dup;
            xs = new List<t_RegW>();
            AddAllConcRegs(xs);
            extra = RegWriteList();
            for (i = 0; i < extra.Length; i++)
            {
                dup = 0;
                for (k = 0; k < xs.Count; k++)
                {
                    switch (xs[k].Addr == extra[i].Addr ? 1 : 0)
                    {
                        case 1:
                            dup = 1;
                            break;
                        default:
                            break;
                    }
                }
                switch (dup)
                {
                    case 0:
                        xs.Add(extra[i]);
                        break;
                    default:
                        break;
                }
            }
            return xs.ToArray();
        }

        private void AddAllConcRegs(List<t_RegW> xs)
        {
            switch (xs != null ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            AddSaveKey(xs, "span");
            AddSaveKey(xs, "cmodel");
            AddSaveKey(xs, "fitt0");
            AddSaveKey(xs, "zerobias");
            AddSaveKey(xs, "seglow");
            AddSaveKey(xs, "segth");
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    AddF32Pair(xs, TxtCalInvSpan, ModbusRegisterMap.CalInvSpanHAddr, "纯反演Span");
                    AddF32Pair(xs, TxtCalInvB, ModbusRegisterMap.CalInvBHAddr, "纯反演b");
                    AddF32Pair(xs, TxtCalInvC, ModbusRegisterMap.CalInvCHAddr, "纯反演c");
                    AddF32Pair(xs, TxtPolyA, ModbusRegisterMap.CalPolyAHAddr, "拟合a");
                    AddF32Pair(xs, TxtPolyB, ModbusRegisterMap.CalPolyBHAddr, "拟合b");
                    AddF32Pair(xs, TxtPolyC, ModbusRegisterMap.CalPolyCHAddr, "拟合c");
                    AddF32Pair(xs, TxtCalHiSpan, ModbusRegisterMap.CalHiSpanHAddr, "高段Span");
                    AddF32Pair(xs, TxtCalHiB, ModbusRegisterMap.CalHiBHAddr, "高段b");
                    AddF32Pair(xs, TxtCalHiC, ModbusRegisterMap.CalHiCHAddr, "高段c");
                    AddF32Pair(xs, TxtCalLoSpan, ModbusRegisterMap.CalLoSpanHAddr, "低段Span");
                    AddF32Pair(xs, TxtCalLoB, ModbusRegisterMap.CalLoBHAddr, "低段b");
                    AddF32Pair(xs, TxtCalLoC, ModbusRegisterMap.CalLoCHAddr, "低段c");
                    AddF32Pair(xs, TxtDriftA0, ModbusRegisterMap.Fa2tA0HAddr, "温漂α0");
                    AddF32Pair(xs, TxtDriftA1, ModbusRegisterMap.Fa2tA1HAddr, "温漂α1");
                    AddF32Pair(xs, TxtDriftA2, ModbusRegisterMap.Fa2tA2HAddr, "温漂α2");
                    AddF32Pair(xs, TxtDriftB0, ModbusRegisterMap.Fa2tB0HAddr, "温漂β0");
                    AddF32Pair(xs, TxtDriftB1, ModbusRegisterMap.Fa2tB1HAddr, "温漂β1");
                    break;
                default:
                    AddSaveKey(xs, "ctrim");
                    AddSaveKey(xs, "fitalpha");
                    AddSaveKey(xs, "fitgain");
                    AddOptPair(xs, TxtPolyA, ModbusRegisterMap.ConcTrimScale,
                        ModbusRegisterMap.PolyAHAddr, ModbusRegisterMap.PolyALAddr, "拟合a");
                    AddOptPair(xs, TxtPolyB, ModbusRegisterMap.ConcTrimScale,
                        ModbusRegisterMap.PolyBHAddr, ModbusRegisterMap.PolyBLAddr, "拟合b");
                    AddOptPair(xs, TxtPolyC, ModbusRegisterMap.ConcTrimScale,
                        ModbusRegisterMap.PolyCHAddr, ModbusRegisterMap.PolyCLAddr, "拟合c");
                    AddOptPair(xs, TxtDriftA0, ModbusRegisterMap.DriftScale,
                        ModbusRegisterMap.DriftA0HAddr, ModbusRegisterMap.DriftA0LAddr, "温漂α0");
                    AddOptPair(xs, TxtDriftA1, ModbusRegisterMap.DriftScale,
                        ModbusRegisterMap.DriftA1HAddr, ModbusRegisterMap.DriftA1LAddr, "温漂α1");
                    AddOptPair(xs, TxtDriftA2, ModbusRegisterMap.DriftScale,
                        ModbusRegisterMap.DriftA2HAddr, ModbusRegisterMap.DriftA2LAddr, "温漂α2");
                    AddOptPair(xs, TxtDriftB0, ModbusRegisterMap.DriftScale,
                        ModbusRegisterMap.DriftB0HAddr, ModbusRegisterMap.DriftB0LAddr, "温漂β0");
                    AddOptPair(xs, TxtDriftB1, ModbusRegisterMap.DriftScale,
                        ModbusRegisterMap.DriftB1HAddr, ModbusRegisterMap.DriftB1LAddr, "温漂β1");
                    AddSaveKey(xs, "segglo");
                    AddSaveKey(xs, "segghi");
                    break;
            }
        }

        private void AddSaveKey(List<t_RegW> xs, string key)
        {
            t_RegW row;
            int ok;
            row = new t_RegW();
            ok = TryRegWriteOne(key, out row);
            switch ((xs != null) && (ok == 1) ? 1 : 0)
            {
                case 1:
                    xs.Add(row);
                    break;
                default:
                    break;
            }
        }

        private static bool WrOn(CheckBox box)
        {
            return (box != null) && (box.IsChecked == true);
        }

        private bool KeepWriteKey(string key)
        {
            switch (key)
            {
                case "filt":
                case "lockin":
                case "adr":
                case "pwm":
                case "zero":
                    return WrOn(ChkWrMisc);
                case "ktyr":
                case "ktya":
                case "ktybh":
                case "ktybl":
                    return WrOn(ChkWrPtc);
                case "fitt0":
                    return WrOn(ChkWrCh) || WrOn(ChkWrConc);
                case "span":
                case "cmodel":
                case "seglow":
                case "zerobias":
                case "fitgain":
                case "ctrim":
                case "fitalpha":
                    return WrOn(ChkWrConc);
                default:
                    return false;
            }
        }

        private int CurProbeModel()
        {
            int model;
            model = (CmbConcModel != null) ? CmbConcModel.SelectedIndex : 0;
            switch (((model >= 0) && (model <= 3)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    model = ProbeModelOf(ClampIdx((CmbFaCmode != null) ? CmbFaCmode.SelectedIndex : 0,
                        MonitorService.FaModeSplit));
                    break;
            }
            return model;
        }

        private string[] RegWriteKeys()
        {
            int model;
            model = CurProbeModel();
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    switch (model)
                    {
                        case 0:
                            return new[] { "filt", "lockin", "adr", "pwm", "zero", "span", "fitt0", "cmodel", "zerobias", "ktyr", "ktya", "ktybh", "ktybl" };
                        case 1:
                            return new[] { "filt", "lockin", "adr", "pwm", "zero", "fitt0", "cmodel", "zerobias", "ktyr", "ktya", "ktybh", "ktybl" };
                        default:
                            return new[] { "filt", "lockin", "adr", "pwm", "zero", "fitt0", "cmodel", "seglow", "zerobias", "ktyr", "ktya", "ktybh", "ktybl" };
                    }
                default:
                    switch (model)
                    {
                        case 0:
                            return new[] { "filt", "lockin", "adr", "pwm", "zero", "span", "fitt0", "cmodel", "ctrim", "zerobias", "ktyr", "ktya", "ktybh", "ktybl" };
                        case 1:
                            return new[] { "filt", "lockin", "adr", "pwm", "zero", "fitgain", "fitt0", "cmodel", "fitalpha", "zerobias", "ktyr", "ktya", "ktybh", "ktybl" };
                        default:
                            return new[] { "filt", "lockin", "adr", "pwm", "zero", "fitt0", "cmodel", "seglow", "zerobias", "ktyr", "ktya", "ktybh", "ktybl" };
                    }
            }
        }

        private void AddCalCoefWrites(List<t_RegW> xs)
        {
            int model;
            model = CurProbeModel();
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    switch (model)
                    {
                        case 0:
                            AddF32Pair(xs, TxtCalInvSpan, ModbusRegisterMap.CalInvSpanHAddr, "纯反演Span");
                            AddF32Pair(xs, TxtCalInvB, ModbusRegisterMap.CalInvBHAddr, "纯反演b");
                            AddF32Pair(xs, TxtCalInvC, ModbusRegisterMap.CalInvCHAddr, "纯反演c");
                            break;
                        case 1:
                            AddF32Pair(xs, TxtPolyA, ModbusRegisterMap.CalPolyAHAddr, "拟合a");
                            AddF32Pair(xs, TxtPolyB, ModbusRegisterMap.CalPolyBHAddr, "拟合b");
                            AddF32Pair(xs, TxtPolyC, ModbusRegisterMap.CalPolyCHAddr, "拟合c");
                            break;
                        default:
                            AddF32Pair(xs, TxtCalHiSpan, ModbusRegisterMap.CalHiSpanHAddr, "高段Span");
                            AddF32Pair(xs, TxtCalHiB, ModbusRegisterMap.CalHiBHAddr, "高段b");
                            AddF32Pair(xs, TxtCalHiC, ModbusRegisterMap.CalHiCHAddr, "高段c");
                            AddF32Pair(xs, TxtCalLoSpan, ModbusRegisterMap.CalLoSpanHAddr, "低段Span");
                            AddF32Pair(xs, TxtCalLoB, ModbusRegisterMap.CalLoBHAddr, "低段b");
                            AddF32Pair(xs, TxtCalLoC, ModbusRegisterMap.CalLoCHAddr, "低段c");
                            break;
                    }
                    break;
                default:
                    switch (model)
                    {
                        case 1:
                            AddOptPair(xs, TxtPolyA, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.PolyAHAddr, ModbusRegisterMap.PolyALAddr, "拟合a");
                            AddOptPair(xs, TxtPolyB, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.PolyBHAddr, ModbusRegisterMap.PolyBLAddr, "拟合b");
                            AddOptPair(xs, TxtPolyC, ModbusRegisterMap.ConcTrimScale,
                                ModbusRegisterMap.PolyCHAddr, ModbusRegisterMap.PolyCLAddr, "拟合c");
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void TxtKtyB32_TextChanged(object sender, TextChangedEventArgs e)
        {
            SyncKtyB32ToHl();
        }

        /* 1=已拆 0=空未填 -1=格式无效 */
        private int SyncKtyB32ToHl()
        {
            int n;
            short hi;
            ushort lo;
            int ok;
            string t;
            ok = 0;
            t = (TxtKtyB32 != null) ? (TxtKtyB32.Text ?? "") : "";
            t = t.Trim();
            switch ((t.Length == 0) || (t == "失败") ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (TempCorr.PtcParseI32(t, out n))
                    {
                        case 1:
                            TempCorr.PtcSplitI32(n, out hi, out lo);
                            TxtKtyBh.Text = TempCorr.PtcFmtHex16(hi);
                            TxtKtyBl.Text = TempCorr.PtcFmtHex16(lo);
                            ok = 1;
                            break;
                        default:
                            ok = -1;
                            break;
                    }
                    break;
            }
            return ok;
        }

        private int PutKtyB32()
        {
            int ok;
            int n;
            short hi;
            ushort lo;
            string t;
            t_RegW rowH;
            t_RegW rowL;
            ok = 0;
            t = (TxtKtyB32 != null) ? (TxtKtyB32.Text ?? "") : "";
            t = t.Trim();
            switch (TempCorr.PtcParseI32(t, out n))
            {
                case 1:
                    TempCorr.PtcSplitI32(n, out hi, out lo);
                    TxtKtyBh.Text = TempCorr.PtcFmtHex16(hi);
                    TxtKtyBl.Text = TempCorr.PtcFmtHex16(lo);
                    rowH = new t_RegW { Addr = ModbusRegisterMap.KtyBhAddr, Val = (ushort)hi, Name = "PTC β高" };
                    rowL = new t_RegW { Addr = ModbusRegisterMap.KtyBlAddr, Val = lo, Name = "PTC β低" };
                    ApplyPutReg(rowH);
                    ApplyPutReg(rowL);
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private int PutOptI32(TextBox box, double scale, ushort hiAddr, ushort loAddr, string name)
        {
            int n;
            int ok;
            short hi;
            ushort lo;
            n = 0;
            ok = 0;
            switch ((box != null) && (TempCorr.OptParse(box.Text, scale, out n) == 1) ? 1 : 0)
            {
                case 1:
                    TempCorr.PtcSplitI32(n, out hi, out lo);
                    ApplyPutReg(new t_RegW { Addr = hiAddr, Val = (ushort)hi, Name = name + "高" });
                    ApplyPutReg(new t_RegW { Addr = loAddr, Val = lo, Name = name + "低" });
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static void AddOptPair(List<t_RegW> xs, TextBox box, double scale,
            ushort hiAddr, ushort loAddr, string name)
        {
            int n;
            short hi;
            ushort lo;
            n = 0;
            switch ((box != null) && (TempCorr.OptParse(box.Text, scale, out n) == 1) ? 1 : 0)
            {
                case 1:
                    TempCorr.PtcSplitI32(n, out hi, out lo);
                    xs.Add(new t_RegW { Addr = hiAddr, Val = (ushort)hi, Name = name + "高" });
                    xs.Add(new t_RegW { Addr = loAddr, Val = lo, Name = name + "低" });
                    break;
                default:
                    break;
            }
        }

        private async Task FinishOptWrite(int ok, string name)
        {
            switch (ok)
            {
                case 1:
                    Hub.Hub_RecOp("写寄存器", name, CurTab());
                    await ReadRegsAsync();
                    break;
                default:
                    Tip(name + " 请填十进制物理量（AMP×1e5，A×1e9，B×1e10）");
                    break;
            }
        }

        private void FillZeroTc()
        {
            int raw;
            switch (int.TryParse((TxtRegR69 != null) ? TxtRegR69.Text : "", NumberStyles.Integer,
                CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtRegR69.Text = raw.ToString(CultureInfo.InvariantCulture)
                        + "  (" + (raw / ModbusRegisterMap.ZeroScale).ToString("G7", CultureInfo.InvariantCulture) + ")";
                    break;
                default:
                    break;
            }
        }

        private int PutDrift(TextBox box, TextBox faBox, ushort hiAddr, ushort loAddr, string name)
        {
            int ok;
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    ok = PutF32(box, DriftF32Hi(hiAddr), name);
                    break;
                default:
                    ok = PutOptI32(box, ModbusRegisterMap.DriftScale, hiAddr, loAddr, name);
                    break;
            }
            switch ((ok == 1) && (faBox != null) && (box != null) ? 1 : 0)
            {
                case 1:
                    faBox.Text = box.Text;
                    SyncFaParm();
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static ushort DriftF32Hi(ushort oldHi)
        {
            ushort addr;
            addr = ModbusRegisterMap.Fa2tA0HAddr;
            switch (oldHi)
            {
                case ModbusRegisterMap.DriftA1HAddr:
                    addr = ModbusRegisterMap.Fa2tA1HAddr;
                    break;
                case ModbusRegisterMap.DriftA2HAddr:
                    addr = ModbusRegisterMap.Fa2tA2HAddr;
                    break;
                case ModbusRegisterMap.DriftB0HAddr:
                    addr = ModbusRegisterMap.Fa2tB0HAddr;
                    break;
                case ModbusRegisterMap.DriftB1HAddr:
                    addr = ModbusRegisterMap.Fa2tB1HAddr;
                    break;
                default:
                    break;
            }
            return addr;
        }

        private int PutF32(TextBox box, ushort hiAddr, string name)
        {
            float v;
            ushort hi;
            ushort lo;
            int ok;
            v = 0;
            ok = 0;
            hi = 0;
            lo = 0;
            switch ((box != null) && float.TryParse((box.Text ?? "").Trim(),
                NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                && !float.IsNaN(v) && !float.IsInfinity(v) ? 1 : 0)
            {
                case 1:
                    TempCorr.F32Split(v, out hi, out lo);
                    ok = PutReg(new t_RegW { Addr = hiAddr, Val = hi, Name = name + "高" });
                    ok = (PutReg(new t_RegW
                    {
                        Addr = (ushort)(hiAddr + 1),
                        Val = lo,
                        Name = name + "低"
                    }) == 1) ? ok : 0;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static void AddF32Pair(List<t_RegW> xs, TextBox box, ushort hiAddr, string name)
        {
            float v;
            ushort hi;
            ushort lo;
            v = 0;
            hi = 0;
            lo = 0;
            switch ((box != null) && float.TryParse((box.Text ?? "").Trim(),
                NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                && !float.IsNaN(v) && !float.IsInfinity(v) ? 1 : 0)
            {
                case 1:
                    TempCorr.F32Split(v, out hi, out lo);
                    xs.Add(new t_RegW { Addr = hiAddr, Val = hi, Name = name + "高" });
                    xs.Add(new t_RegW { Addr = (ushort)(hiAddr + 1), Val = lo, Name = name + "低" });
                    break;
                default:
                    break;
            }
        }

        private async Task FinishF32Write(int ok, string name)
        {
            switch (ok)
            {
                case 1:
                    Hub.Hub_RecOp("写寄存器", name, CurTab());
                    await ReadRegsAsync();
                    break;
                default:
                    Tip(name + " 请填十进制物理量");
                    break;
            }
        }

        private int TryReadU16(ushort addr, out ushort v)
        {
            short raw;
            int ok;
            v = 0;
            ok = 0;
            raw = 0;
            switch (Hub.Proto.TryReadOnce(addr, out raw))
            {
                case 1:
                    v = (ushort)raw;
                    Hub.State.RegMiss.Ok(addr);
                    ok = 1;
                    break;
                default:
                    NoteOptFail(addr);
                    break;
            }
            return ok;
        }

        private int TryReadF32(ushort hiAddr, out float v)
        {
            ushort hi;
            ushort lo;
            int ok;
            v = 0;
            ok = 0;
            hi = 0;
            lo = 0;
            switch ((TryReadU16(hiAddr, out hi) == 1)
                && (TryReadU16((ushort)(hiAddr + 1), out lo) == 1) ? 1 : 0)
            {
                case 1:
                    v = TempCorr.F32Join(hi, lo);
                    switch (float.IsNaN(v) || float.IsInfinity(v) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            ok = 1;
                            break;
                    }
                    break;
                default:
                    break;
            }
            return ok;
        }

        private void GrabDriftCoef(t_CalCoef coef)
        {
            switch (coef == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            coef.DriftOk = 0;
            switch ((TryReadF32(ModbusRegisterMap.Fa2tA0HAddr, out coef.A0) == 1)
                && (TryReadF32(ModbusRegisterMap.Fa2tA1HAddr, out coef.A1) == 1)
                && (TryReadF32(ModbusRegisterMap.Fa2tA2HAddr, out coef.A2) == 1)
                && (TryReadF32(ModbusRegisterMap.Fa2tB0HAddr, out coef.B0) == 1)
                && (TryReadF32(ModbusRegisterMap.Fa2tB1HAddr, out coef.B1) == 1) ? 1 : 0)
            {
                case 1:
                    coef.DriftOk = 1;
                    break;
                default:
                    break;
            }
        }

        private void GrabCalCoef(t_CalCoef coef)
        {
            ushort raw;
            short sraw;
            raw = 0;
            sraw = 0;
            switch (coef == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (TryReadU16(ModbusRegisterMap.ConcModelAddr, out raw))
            {
                case 1:
                    coef.Model = raw;
                    coef.ModelOk = 1;
                    break;
                default:
                    break;
            }
            switch ((TryReadF32(ModbusRegisterMap.CalInvSpanHAddr, out coef.InvSpan) == 1)
                && (TryReadF32(ModbusRegisterMap.CalInvBHAddr, out coef.InvB) == 1)
                && (TryReadF32(ModbusRegisterMap.CalInvCHAddr, out coef.InvC) == 1) ? 1 : 0)
            {
                case 1:
                    coef.InvOk = 1;
                    switch ((TryReadF32(ModbusRegisterMap.CalPolyAHAddr, out coef.PolyA) == 1)
                        && (TryReadF32(ModbusRegisterMap.CalPolyBHAddr, out coef.PolyB) == 1)
                        && (TryReadF32(ModbusRegisterMap.CalPolyCHAddr, out coef.PolyC) == 1) ? 1 : 0)
                    {
                        case 1:
                            coef.PolyOk = 1;
                            break;
                        default:
                            break;
                    }
                    switch ((TryReadF32(ModbusRegisterMap.CalHiSpanHAddr, out coef.HiSpan) == 1)
                        && (TryReadF32(ModbusRegisterMap.CalHiBHAddr, out coef.HiB) == 1)
                        && (TryReadF32(ModbusRegisterMap.CalHiCHAddr, out coef.HiC) == 1) ? 1 : 0)
                    {
                        case 1:
                            coef.HiOk = 1;
                            break;
                        default:
                            break;
                    }
                    switch ((TryReadF32(ModbusRegisterMap.CalLoSpanHAddr, out coef.LoSpan) == 1)
                        && (TryReadF32(ModbusRegisterMap.CalLoBHAddr, out coef.LoB) == 1)
                        && (TryReadF32(ModbusRegisterMap.CalLoCHAddr, out coef.LoC) == 1) ? 1 : 0)
                    {
                        case 1:
                            coef.LoOk = 1;
                            break;
                        default:
                            break;
                    }
                    GrabDriftCoef(coef);
                    break;
                default:
                    break;
            }
            switch (TryReadU16(ModbusRegisterMap.FitT0Addr, out raw))
            {
                case 1:
                    coef.T0 = raw / ModbusRegisterMap.FitT0Scale;
                    coef.T0Ok = ((coef.T0 >= 1.0) && (coef.T0 <= 80.0)) ? 1 : 0;
                    break;
                default:
                    break;
            }
            switch (TryReadU16(ModbusRegisterMap.SegLoFsAddr, out raw))
            {
                case 1:
                    coef.SplitGas = raw / 100.0;
                    coef.SplitOk = (coef.SplitGas > 1.0) ? 1 : 0;
                    break;
                default:
                    break;
            }
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (Hub.Proto.TryReadOnce(ModbusRegisterMap.ConcTrimAddr, out sraw))
                    {
                        case 1:
                            coef.AlphaPhys = sraw / ModbusRegisterMap.ConcTrimScale;
                            coef.AlphaPhysOk = 1;
                            break;
                        default:
                            break;
                    }
                    switch (Hub.Proto.TryReadOnce(ModbusRegisterMap.FitAlphaAddr, out sraw))
                    {
                        case 1:
                            coef.AlphaFit = sraw / ModbusRegisterMap.ConcTrimScale;
                            coef.AlphaFitOk = 1;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            switch (TryReadU16(ModbusRegisterMap.FullAddr, out raw))
            {
                case 1:
                    coef.GainPhys = raw;
                    coef.GainPhysOk = (raw > 0) ? 1 : 0;
                    break;
                default:
                    break;
            }
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (TryReadU16(ModbusRegisterMap.FitGainAddr, out raw))
                    {
                        case 1:
                            coef.GainFit = raw;
                            coef.GainFitOk = (raw > 0) ? 1 : 0;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            switch (Hub.Proto.TryReadOnce(ModbusRegisterMap.ZeroBiasAddr, out sraw))
            {
                case 1:
                    coef.ZeroBias = sraw / ModbusRegisterMap.ZeroBiasScale;
                    coef.ZeroBiasOk = 1;
                    break;
                default:
                    break;
            }
        }

        private static void SetBoxF32(TextBox box, float v)
        {
            switch (box != null ? 1 : 0)
            {
                case 1:
                    box.Text = TempCorr.F32Fmt(v);
                    break;
                default:
                    break;
            }
        }

        private void ApplyDriftCoef(t_CalCoef coef)
        {
            switch ((coef != null) && (coef.DriftOk == 1) ? 1 : 0)
            {
                case 1:
                    SetBoxF32(TxtDriftA0, coef.A0);
                    SetBoxF32(TxtDriftA1, coef.A1);
                    SetBoxF32(TxtDriftA2, coef.A2);
                    SetBoxF32(TxtDriftB0, coef.B0);
                    SetBoxF32(TxtDriftB1, coef.B1);
                    SetBoxF32(TxtFaQuadA0, coef.A0);
                    SetBoxF32(TxtFaQuadA1, coef.A1);
                    SetBoxF32(TxtFaQuadA2, coef.A2);
                    SetBoxF32(TxtFaQuadBt0, coef.B0);
                    SetBoxF32(TxtFaQuadBt1, coef.B1);
                    break;
                default:
                    break;
            }
        }

        private void ApplyCalCoef(t_CalCoef coef)
        {
            int mode;
            switch ((coef == null) || !NewRegOn() ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            FaUiFill = 1;
            switch (coef.ModelOk)
            {
                case 1:
                    switch (CmbConcModel != null ? 1 : 0)
                    {
                        case 1:
                            CmbConcModel.SelectedIndex = ((coef.Model >= 0) && (coef.Model <= 3)) ? coef.Model : 0;
                            break;
                        default:
                            break;
                    }
                    switch (coef.Model)
                    {
                        case 0:
                            mode = MonitorService.FaModePhys;
                            break;
                        case 1:
                            mode = MonitorService.FaModeFit;
                            break;
                        default:
                            mode = MonitorService.FaModeSplit;
                            break;
                    }
                    switch (CmbFaCmode != null ? 1 : 0)
                    {
                        case 1:
                            CmbFaCmode.SelectedIndex = mode;
                            ApplyFaCmodeUi();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (coef.InvOk)
            {
                case 1:
                    SetBoxF32(TxtCalInvSpan, coef.InvSpan);
                    SetBoxF32(TxtCalInvB, coef.InvB);
                    SetBoxF32(TxtCalInvC, coef.InvC);
                    SetBoxF32(TxtFaPhysSpan, coef.InvSpan);
                    SetBoxF32(TxtFaPhysB, coef.InvB);
                    SetBoxF32(TxtFaPhysC, coef.InvC);
                    break;
                default:
                    break;
            }
            switch (coef.PolyOk)
            {
                case 1:
                    SetBoxF32(TxtPolyA, coef.PolyA);
                    SetBoxF32(TxtPolyB, coef.PolyB);
                    SetBoxF32(TxtPolyC, coef.PolyC);
                    SetBoxF32(TxtFaFitA, coef.PolyA);
                    SetBoxF32(TxtFaFitB, coef.PolyB);
                    SetBoxF32(TxtFaFitC, coef.PolyC);
                    break;
                default:
                    break;
            }
            switch (coef.HiOk)
            {
                case 1:
                    SetBoxF32(TxtCalHiSpan, coef.HiSpan);
                    SetBoxF32(TxtCalHiB, coef.HiB);
                    SetBoxF32(TxtCalHiC, coef.HiC);
                    SetBoxF32(TxtSplitHiSpan, coef.HiSpan);
                    SetBoxF32(TxtSplitHiB, coef.HiB);
                    SetBoxF32(TxtSplitHiC, coef.HiC);
                    break;
                default:
                    break;
            }
            switch (coef.LoOk)
            {
                case 1:
                    SetBoxF32(TxtCalLoSpan, coef.LoSpan);
                    SetBoxF32(TxtCalLoB, coef.LoB);
                    SetBoxF32(TxtCalLoC, coef.LoC);
                    SetBoxF32(TxtSplitLoA, coef.LoSpan);
                    SetBoxF32(TxtSplitLoB, coef.LoB);
                    SetBoxF32(TxtSplitLoC, coef.LoC);
                    switch (CmbSplitLoKind != null ? 1 : 0)
                    {
                        case 1:
                            CmbSplitLoKind.SelectedIndex = 1;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            ApplyDriftCoef(coef);
            switch (coef.T0Ok)
            {
                case 1:
                    TxtFaQuadT0.Text = coef.T0.ToString("G7", CultureInfo.InvariantCulture);
                    TxtChT0.Text = coef.T0.ToString("G7", CultureInfo.InvariantCulture);
                    TxtFitT0.Text = coef.T0.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (coef.SplitOk)
            {
                case 1:
                    TxtSplitGas.Text = coef.SplitGas.ToString("G7", CultureInfo.InvariantCulture);
                    TxtSegLoFs.Text = coef.SplitGas.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (coef.AlphaPhysOk)
            {
                case 1:
                    TxtConcTrim.Text = coef.AlphaPhys.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (coef.AlphaFitOk)
            {
                case 1:
                    TxtFitAlpha.Text = coef.AlphaFit.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (coef.GainPhysOk)
            {
                case 1:
                    TxtRegSpan.Text = coef.GainPhys.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (coef.GainFitOk)
            {
                case 1:
                    TxtFitGain.Text = coef.GainFit.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (coef.ZeroBiasOk)
            {
                case 1:
                    TxtFaD.Text = coef.ZeroBias.ToString("G7", CultureInfo.InvariantCulture);
                    TxtZeroBias.Text = coef.ZeroBias.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            FaUiFill = 0;
            PushConcRegs();
            SyncFaParm();
            UiDirty = true;
            Log("已从探头导入浓度算法 " + CalCoefTip(coef));
        }

        private static string CalCoefTip(t_CalCoef coef)
        {
            string s;
            s = "浓度算法已导入";
            switch (coef == null ? 1 : 0)
            {
                case 1:
                    return s;
                default:
                    break;
            }
            s = s + ((coef.ModelOk == 1) ? ("  公式" + coef.Model.ToString(CultureInfo.InvariantCulture)) : "  公式未读到");
            s = s + ((coef.InvOk == 1) ? "  纯反演" : "");
            s = s + ((coef.PolyOk == 1) ? "  多项式" : "");
            s = s + (((coef.LoOk == 1) && (coef.HiOk == 1)) ? "  分段" : "");
            s = s + ((coef.DriftOk == 1) ? "  温漂" : "");
            return s;
        }

        private void FillDriftFromHl()
        {
            int n;
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            FillOptOne(TxtDriftA0H, TxtDriftA0L, TxtDriftA0, ModbusRegisterMap.DriftScale);
            FillOptOne(TxtDriftA1H, TxtDriftA1L, TxtDriftA1, ModbusRegisterMap.DriftScale);
            FillOptOne(TxtDriftA2H, TxtDriftA2L, TxtDriftA2, ModbusRegisterMap.DriftScale);
            FillOptOne(TxtDriftB0H, TxtDriftB0L, TxtDriftB0, ModbusRegisterMap.DriftScale);
            FillOptOne(TxtDriftB1H, TxtDriftB1L, TxtDriftB1, ModbusRegisterMap.DriftScale);
            n = 0;
            n += CopyDrift(TxtDriftA0H, TxtDriftA0L, TxtDriftA0, TxtFaQuadA0);
            n += CopyDrift(TxtDriftA1H, TxtDriftA1L, TxtDriftA1, TxtFaQuadA1);
            n += CopyDrift(TxtDriftA2H, TxtDriftA2L, TxtDriftA2, TxtFaQuadA2);
            n += CopyDrift(TxtDriftB0H, TxtDriftB0L, TxtDriftB0, TxtFaQuadBt0);
            n += CopyDrift(TxtDriftB1H, TxtDriftB1L, TxtDriftB1, TxtFaQuadBt1);
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    SyncFaParm();
                    break;
                default:
                    break;
            }
        }

        private static int CopyDrift(TextBox hi, TextBox lo, TextBox src, TextBox dst)
        {
            string h;
            string l;
            string t;
            int ok;
            ok = 0;
            h = (hi != null) ? (hi.Text ?? "") : "";
            l = (lo != null) ? (lo.Text ?? "") : "";
            t = (src != null) ? (src.Text ?? "") : "";
            h = h.Trim();
            l = l.Trim();
            t = t.Trim();
            switch ((dst == null) || (h.Length == 0) || (l.Length == 0)
                || (h == "失败") || (l == "失败") || (h == "无") || (l == "无")
                || (t.Length == 0) || (t == "失败") || (t == "无") ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    dst.Text = t;
                    ok = 1;
                    break;
            }
            return ok;
        }

        private void FillOptFromHl()
        {
            FillOptOne(TxtOptRefAmpH, TxtOptRefAmpL, TxtOptRefAmp, ModbusRegisterMap.OptAmpScale);
            FillOptOne(TxtOptRefAH, TxtOptRefAL, TxtOptRefA, ModbusRegisterMap.OptAScale);
            FillOptOne(TxtOptRefBH, TxtOptRefBL, TxtOptRefB, ModbusRegisterMap.OptBScale);
            FillOptOne(TxtOptActAmpH, TxtOptActAmpL, TxtOptActAmp, ModbusRegisterMap.OptAmpScale);
            FillOptOne(TxtOptActAH, TxtOptActAL, TxtOptActA, ModbusRegisterMap.OptAScale);
            FillOptOne(TxtOptActBH, TxtOptActBL, TxtOptActB, ModbusRegisterMap.OptBScale);
        }

        private void FillPolyFromHl()
        {
            int raw;
            string t;
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    FillOptOne(TxtPolyAH, TxtPolyAL, TxtPolyA, ModbusRegisterMap.ConcTrimScale);
                    FillOptOne(TxtPolyBH, TxtPolyBL, TxtPolyB, ModbusRegisterMap.ConcTrimScale);
                    FillOptOne(TxtPolyCH, TxtPolyCL, TxtPolyC, ModbusRegisterMap.ConcTrimScale);
                    break;
            }
            FillOptOne(TxtInvBLoH, TxtInvBLoL, TxtInvBLo, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtInvCLoH, TxtInvCLoL, TxtInvCLo, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtInvSpanLoH, TxtInvSpanLoL, TxtInvSpanLo, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtInvBHiH, TxtInvBHiL, TxtInvBHi, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtInvCHiH, TxtInvCHiL, TxtInvCHi, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtInvSpanHiH, TxtInvSpanHiL, TxtInvSpanHi, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtPolyALoH, TxtPolyALoL, TxtPolyALo, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtPolyBLoH, TxtPolyBLoL, TxtPolyBLo, ModbusRegisterMap.ConcTrimScale);
            FillOptOne(TxtPolyCLoH, TxtPolyCLoL, TxtPolyCLo, ModbusRegisterMap.ConcTrimScale);
            FillSegPlain();
            ReadProbeSeg(Hub.State.Monitor);
            t = (TxtConcModelRaw != null) ? (TxtConcModelRaw.Text ?? "") : "";
            t = t.Trim();
            switch (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    CmbConcModel.SelectedIndex = ((raw >= 0) && (raw <= 3)) ? raw : 0;
                    break;
                default:
                    break;
            }
            t = (TxtConcTrimRaw != null) ? (TxtConcTrimRaw.Text ?? "") : "";
            t = t.Trim();
            switch (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtConcTrim.Text = (raw / ModbusRegisterMap.ConcTrimScale).ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            t = (TxtFitAlphaRaw != null) ? (TxtFitAlphaRaw.Text ?? "") : "";
            t = t.Trim();
            switch (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtFitAlpha.Text = (raw / ModbusRegisterMap.ConcTrimScale).ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            FillFitT0FromRaw();
            FillZeroBiasFromRaw();
            PushConcRegs();
        }

        private void FillZeroBiasFromRaw()
        {
            int raw;
            double d;
            string t;
            t = (TxtZeroBiasRaw != null) ? (TxtZeroBiasRaw.Text ?? "") : "";
            t = t.Trim();
            switch ((t.Length == 0) || (t == "失败") ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
                    {
                        case 1:
                            d = raw / ModbusRegisterMap.ZeroBiasScale;
                            TxtZeroBias.Text = d.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void FillFitT0FromRaw()
        {
            int raw;
            double t0;
            string t;
            t = (TxtFitT0Raw != null) ? (TxtFitT0Raw.Text ?? "") : "";
            t = t.Trim();
            switch ((t.Length == 0) || (t == "失败") ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
                    {
                        case 1:
                            t0 = raw / ModbusRegisterMap.FitT0Scale;
                            switch ((t0 >= 1.0) && (t0 <= 80.0) ? 1 : 0)
                            {
                                case 1:
                                    TxtFitT0.Text = t0.ToString("G7", CultureInfo.InvariantCulture);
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
        }

        private void BtnFaPolyFill_Click(object sender, RoutedEventArgs e)
        {
            FillCalRegs(1);
        }

        private int ProbeModelOf(int faMode)
        {
            int model;
            model = 1;
            switch (faMode)
            {
                case MonitorService.FaModePhys:
                    model = 0;
                    break;
                case MonitorService.FaModeSplit:
                    model = 2;
                    break;
                default:
                    model = 1;
                    break;
            }
            return model;
        }

        private void FillCalRegs(int tipOn)
        {
            t_MonitorBuf m;
            int mode;
            int model;
            string msg;
            SyncFaParm();
            m = Hub.State.Monitor;
            mode = ClampIdx((CmbFaCmode != null) ? CmbFaCmode.SelectedIndex : m.FaCmode, MonitorService.FaModeSplit);
            model = ProbeModelOf(mode);
            switch (CmbConcModel != null ? 1 : 0)
            {
                case 1:
                    CmbConcModel.SelectedIndex = model;
                    break;
                default:
                    break;
            }
            msg = "";
            switch (mode)
            {
                case MonitorService.FaModePhys:
                    msg = FillInvRegs(m);
                    break;
                case MonitorService.FaModeSplit:
                    msg = FillSplitRegs(m);
                    break;
                default:
                    msg = FillPolyRegs(m);
                    break;
            }
            switch (tipOn)
            {
                case 1:
                    Tip(msg);
                    break;
                default:
                    break;
            }
            Log(msg);
            Hub.Hub_RecOp("FA", "填入当前标定到寄存器框", CurTab());
        }

        private string FillPolyRegs(t_MonitorBuf m)
        {
            double a;
            double b;
            double c;
            a = ParseDouble((TxtFaFitA != null) ? TxtFaFitA.Text : "0", m.FaFitA);
            b = ParseDouble((TxtFaFitB != null) ? TxtFaFitB.Text : "0", m.FaFitB);
            c = ParseDouble((TxtFaFitC != null) ? TxtFaFitC.Text : "0", m.FaK0);
            TxtPolyA.Text = a.ToString("G7", CultureInfo.InvariantCulture);
            TxtPolyB.Text = b.ToString("G7", CultureInfo.InvariantCulture);
            TxtPolyC.Text = c.ToString("G7", CultureInfo.InvariantCulture);
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    return "已填三次项 006A=1，系数 0096–009B（未写探头）";
                default:
                    switch (TxtFitAlpha != null ? 1 : 0)
                    {
                        case 1:
                            TxtFitAlpha.Text = m.FaAlphaFit.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    switch ((TxtFitGain != null) && (m.FaGainFit > 0) ? 1 : 0)
                    {
                        case 1:
                            TxtFitGain.Text = m.FaGainFit.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    return "已填三次项 006A=1，系数 006C–0071、0072、0073（未写探头）";
            }
        }

        private string FillInvRegs(t_MonitorBuf m)
        {
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    SetBoxF32(TxtCalInvSpan, (float)ParseDouble((TxtFaPhysSpan != null) ? TxtFaPhysSpan.Text : "0", m.FaPhysSpan));
                    SetBoxF32(TxtCalInvB, (float)ParseDouble((TxtFaPhysB != null) ? TxtFaPhysB.Text : "0", m.FaPhysB));
                    SetBoxF32(TxtCalInvC, (float)ParseDouble((TxtFaPhysC != null) ? TxtFaPhysC.Text : "0", m.FaPhysC));
                    return "已填指数 006A=0，系数 0090–0095（未写探头）";
                default:
                    switch ((TxtRegSpan != null) && (m.FaGainPhys > 0) ? 1 : 0)
                    {
                        case 1:
                            TxtRegSpan.Text = m.FaGainPhys.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    switch (TxtConcTrim != null ? 1 : 0)
                    {
                        case 1:
                            TxtConcTrim.Text = m.FaAlphaPhys.ToString("G7", CultureInfo.InvariantCulture);
                            break;
                        default:
                            break;
                    }
                    return "已填指数 006A=0，满量程 0054、物理α 006B（未写探头）";
            }
        }

        private string FillSplitRegs(t_MonitorBuf m)
        {
            double gas;
            gas = (m.SplitGas > 1.0) ? m.SplitGas : ParseDouble((TxtSplitGas != null) ? TxtSplitGas.Text : "100", 100);
            switch (TxtSegLoFs != null ? 1 : 0)
            {
                case 1:
                    TxtSegLoFs.Text = gas.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    SetBoxF32(TxtCalHiSpan, (float)m.SplitHiSpan);
                    SetBoxF32(TxtCalHiB, (float)m.SplitHiB);
                    SetBoxF32(TxtCalHiC, (float)m.SplitHiC);
                    switch (((Math.Abs(m.SplitLoA) > 0.05) ? 1 : 0))
                    {
                        case 1:
                            SetBoxF32(TxtCalLoSpan, (float)m.SplitLoA);
                            SetBoxF32(TxtCalLoB, (float)m.SplitLoB);
                            SetBoxF32(TxtCalLoC, (float)m.SplitLoC);
                            break;
                        default:
                            break;
                    }
                    switch (m.SplitLoKind == 0 ? 1 : 0)
                    {
                        case 1:
                            return "已填双函数 006A=2，高段 009C–00A1，007A。探头分段用低段指数；低端三次项只留在上位机。写探头前请先拟合低端指数（未写探头）";
                        default:
                            return "已填双函数 006A=2，低段 00A2–00A7，高段 009C–00A1，007A（未写探头）";
                    }
                default:
                    return "已填双函数 006A=2，低段满量程 007A（未写探头）";
            }
        }

        private void PushConcRegs()
        {
            t_MonitorBuf m;
            double aP;
            double aF;
            double gP;
            double gF;
            int mode;
            m = Hub.State.Monitor;
            aP = m.FaAlphaPhys;
            aF = m.FaAlphaFit;
            gP = m.FaGainPhys;
            gF = m.FaGainFit;
            switch (double.TryParse((TxtConcTrim.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out aP) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    aP = m.FaAlphaPhys;
                    break;
            }
            switch (double.TryParse((TxtFitAlpha.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out aF) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    aF = m.FaAlphaFit;
                    break;
            }
            switch (double.TryParse((TxtRegSpan.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out gP) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    gP = m.FaGainPhys;
                    break;
            }
            switch (double.TryParse((TxtFitGain.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out gF) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    gF = m.FaGainFit;
                    break;
            }
            mode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            lock (Hub.State.DataLock)
            {
                m.FaAlphaPhys = aP;
                m.FaAlphaFit = aF;
                m.FaGainPhys = gP;
                m.FaGainFit = gF;
                m.FaAlpha = (mode == MonitorService.FaModePhys) ? aP : aF;
                m.FaGain = (mode == MonitorService.FaModePhys) ? gP : gF;
            }
            TxtFaAlpha.Text = m.FaAlpha.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaGain.Text = (m.FaGain > 0) ? m.FaGain.ToString("G7", CultureInfo.InvariantCulture) : "";
            RebuildFa();
        }

        private int FillTrim(TextBox box, ushort addr, string name, out t_RegW row)
        {
            double a;
            int n;
            int ok;
            row = new t_RegW();
            ok = 0;
            a = 0;
            switch ((box != null) && double.TryParse((box.Text ?? "").Trim(),
                NumberStyles.Float, CultureInfo.InvariantCulture, out a) ? 1 : 0)
            {
                case 1:
                    n = (int)Math.Round(a * ModbusRegisterMap.ConcTrimScale);
                    n = (n > 32767) ? 32767 : n;
                    n = (n < -32768) ? -32768 : n;
                    row = new t_RegW
                    {
                        Addr = addr,
                        Val = (ushort)(short)n,
                        Name = name
                    };
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private async Task FinishPolyWrite(int ok, string name)
        {
            switch (ok)
            {
                case 1:
                    Hub.Hub_RecOp("写寄存器", name, CurTab());
                    await ReadRegsAsync();
                    break;
                default:
                    Tip(name + " 请填十进制。寄存器为该数×100000，再拆成高低 16 位");
                    break;
            }
        }

        private static void FillOptOne(TextBox hiBox, TextBox loBox, TextBox dst, double scale)
        {
            int hi;
            int lo;
            int n;
            string a;
            string b;
            a = (hiBox != null) ? (hiBox.Text ?? "") : "";
            b = (loBox != null) ? (loBox.Text ?? "") : "";
            a = a.Trim();
            b = b.Trim();
            switch ((a.Length == 0) || (b.Length == 0) || (a == "失败") || (b == "失败") ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    hi = ParseWord16(a, 0);
                    lo = ParseWord16(b, 0);
                    n = TempCorr.PtcJoinI32(hi, lo);
                    dst.Text = TempCorr.OptFmt(n, scale);
                    hiBox.Text = TempCorr.PtcFmtHex16(hi);
                    loBox.Text = TempCorr.PtcFmtHex16(lo);
                    break;
            }
        }

        private void FillKtyB32FromHl()
        {
            int hi;
            int lo;
            int n;
            string a;
            string b;
            a = (TxtKtyBh != null) ? (TxtKtyBh.Text ?? "") : "";
            b = (TxtKtyBl != null) ? (TxtKtyBl.Text ?? "") : "";
            a = a.Trim();
            b = b.Trim();
            switch ((a.Length == 0) || (b.Length == 0) || (a == "失败") || (b == "失败") ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    hi = ParseWord16(a, 0);
                    lo = ParseWord16(b, 0);
                    n = TempCorr.PtcJoinI32(hi, lo);
                    TxtKtyB32.Text = n.ToString(CultureInfo.InvariantCulture);
                    TxtKtyBh.Text = TempCorr.PtcFmtHex16(hi);
                    TxtKtyBl.Text = TempCorr.PtcFmtHex16(lo);
                    break;
            }
        }

        /* 1=可写 0=空/无效 -1=未知 key */
        private int TryRegWriteOne(string key, out t_RegW row)
        {
            int mode;
            int ok;
            row = new t_RegW();
            ok = -1;
            switch (NewRegOn() && (((key ?? "") == "ctrim") || ((key ?? "") == "fitalpha")
                || ((key ?? "") == "fitgain")) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            switch (key ?? "")
            {
                case "filt":
                    mode = CmbRegFilt.SelectedIndex;
                    mode = (mode < 0) ? 0 : mode;
                    mode = (mode > 1) ? 1 : mode;
                    row = new t_RegW { Addr = ModbusRegisterMap.ConcFiltAddr, Val = (ushort)mode, Name = "输出模式" };
                    ok = 1;
                    break;
                case "lockin":
                    ok = FillOne(TxtLockin, ModbusRegisterMap.LockinAddr,
                        ProbeReg.Pr_ClampLock(ParseInt(TxtLockin.Text, 3)), "锁相周期", out row);
                    break;
                case "adr":
                    row = new t_RegW
                    {
                        Addr = ModbusRegisterMap.AdrAddr,
                        Val = ProbeReg.Pr_ClampAdr(ParseInt(TxtRegAdr.Text, 248)),
                        Name = "从站"
                    };
                    ok = 1;
                    break;
                case "pwm":
                    ok = FillOne(TxtRegPwm, ModbusRegisterMap.PwmAddr,
                        ProbeReg.Pr_ClampPwm(ParseInt(TxtRegPwm.Text, 50)), "PWM", out row);
                    break;
                case "zero":
                    ok = FillOne(TxtRegZero, ModbusRegisterMap.ZeroAddr,
                        ToU16(ParseInt(TxtRegZero.Text, 1)), "零点", out row);
                    break;
                case "span":
                    ok = FillOne(TxtRegSpan, ModbusRegisterMap.FullAddr,
                        ToU16(ParseInt(TxtRegSpan.Text, 10000)), "满度", out row);
                    break;
                case "ktyr":
                    ok = FillOne(TxtKtyR, ModbusRegisterMap.KtyR25Addr,
                        ToU16(ParseInt(TxtKtyR.Text, 10000)), "PTC R25", out row);
                    break;
                case "ktya":
                    ok = FillOne(TxtKtyA, ModbusRegisterMap.KtyAAddr,
                        ToI16(ParseInt(TxtKtyA.Text, 2800)), "PTC α", out row);
                    break;
                case "ktybh":
                    ok = FillOne(TxtKtyBh, ModbusRegisterMap.KtyBhAddr,
                        ToU16(ParseWord16(TxtKtyBh.Text, 0)), "PTC β高", out row);
                    break;
                case "ktybl":
                    ok = FillOne(TxtKtyBl, ModbusRegisterMap.KtyBlAddr,
                        ToU16(ParseWord16(TxtKtyBl.Text, 0)), "PTC β低", out row);
                    break;
                case "cmodel":
                    mode = (CmbConcModel != null) ? CmbConcModel.SelectedIndex : 0;
                    mode = ((mode >= 0) && (mode <= 3)) ? mode : 0;
                    row = new t_RegW { Addr = ModbusRegisterMap.ConcModelAddr, Val = (ushort)mode, Name = "浓度公式" };
                    ok = 1;
                    break;
                case "ctrim":
                    ok = FillTrim(TxtConcTrim, ModbusRegisterMap.ConcTrimAddr, "物理α", out row);
                    break;
                case "fitalpha":
                    ok = FillTrim(TxtFitAlpha, ModbusRegisterMap.FitAlphaAddr, "拟合α", out row);
                    break;
                case "fitgain":
                    ok = FillOne(TxtFitGain, ModbusRegisterMap.FitGainAddr,
                        ToU16(ParseInt(TxtFitGain.Text, 10000)), "拟合增益", out row);
                    break;
                case "fitt0":
                    ok = FillFitT0(out row);
                    break;
                case "seglow":
                    ok = FillOne(TxtSegLoFs, ModbusRegisterMap.SegLoFsAddr,
                        ToU16((int)Math.Round(ParseDouble(TxtSegLoFs.Text, 100) * 100.0)), "低段满量程", out row);
                    break;
                case "segth":
                    ok = FillOne(TxtSegTh, ModbusRegisterMap.SegThAddr,
                        ToU16((int)Math.Round(ParseDouble(TxtSegTh.Text, 100) * 100.0)), "分段临界", out row);
                    break;
                case "segglo":
                    ok = FillOne(TxtSegGainLo, ModbusRegisterMap.SegGainLoAddr,
                        ToU16(ParseInt(TxtSegGainLo.Text, 10000)), "低段增益", out row);
                    break;
                case "segghi":
                    ok = FillOne(TxtSegGainHi, ModbusRegisterMap.SegGainHiAddr,
                        ToU16(ParseInt(TxtSegGainHi.Text, 10000)), "高段增益", out row);
                    break;
                case "zerobias":
                    ok = FillZeroBias(out row);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private void FillSegPlain()
        {
            int raw;
            string t;
            t = (TxtSegThRaw != null) ? (TxtSegThRaw.Text ?? "") : "";
            switch (int.TryParse(t.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtSegTh.Text = (raw / 100.0).ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            t = (TxtSegLoFs != null) ? (TxtSegLoFs.Text ?? "") : "";
            switch (int.TryParse(t.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtSegLoFs.Text = (raw / 100.0).ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            t = (TxtSegSideRaw != null) ? (TxtSegSideRaw.Text ?? "") : "";
            switch (int.TryParse(t.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtSegSide.Text = (raw == 0) ? "0 低段反演" : "1 高段反演";
                    break;
                default:
                    break;
            }
            t = (TxtSegActiveRaw != null) ? (TxtSegActiveRaw.Text ?? "") : "";
            switch (int.TryParse(t.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out raw) ? 1 : 0)
            {
                case 1:
                    TxtSegActive.Text = (raw == 0) ? "0 低段" : "1 高段";
                    break;
                default:
                    break;
            }
        }

        private int FillZeroBias(out t_RegW row)
        {
            double d;
            int n;
            int ok;
            row = new t_RegW();
            ok = 0;
            d = 0;
            switch ((TxtZeroBias != null) && double.TryParse((TxtZeroBias.Text ?? "").Trim(),
                NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? 1 : 0)
            {
                case 1:
                    n = (int)Math.Round(d * ModbusRegisterMap.ZeroBiasScale);
                    n = (n > 32767) ? 32767 : n;
                    n = (n < -32768) ? -32768 : n;
                    row = new t_RegW
                    {
                        Addr = ModbusRegisterMap.ZeroBiasAddr,
                        Val = (ushort)(short)n,
                        Name = "零偏d"
                    };
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private int FillFitT0(out t_RegW row)
        {
            double t0;
            int n;
            int ok;
            row = new t_RegW();
            ok = 0;
            t0 = ParseDouble((TxtFitT0 != null) ? TxtFitT0.Text : "", 25.0);
            switch ((t0 < 1.0) || (t0 > 80.0) ? 1 : 0)
            {
                case 1:
                    Tip("T0 请填 1～80 ℃");
                    break;
                default:
                    n = (int)Math.Round(t0 * ModbusRegisterMap.FitT0Scale);
                    n = (n < 0) ? 0 : n;
                    n = (n > 65535) ? 65535 : n;
                    row = new t_RegW
                    {
                        Addr = ModbusRegisterMap.FitT0Addr,
                        Val = (ushort)n,
                        Name = "T0"
                    };
                    ok = 1;
                    break;
            }
            return ok;
        }

        private static int FillOne(TextBox box, ushort addr, ushort val, string name, out t_RegW row)
        {
            int ok;
            row = new t_RegW();
            ok = 0;
            switch ((box != null) && !string.IsNullOrWhiteSpace(box.Text) && (box.Text != "失败") ? 1 : 0)
            {
                case 1:
                    row = new t_RegW { Addr = addr, Val = val, Name = name };
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static void AddIfFill(List<t_RegW> xs, TextBox box, ushort addr, ushort val, string name)
        {
            t_RegW row;
            switch (FillOne(box, addr, val, name, out row))
            {
                case 1:
                    xs.Add(row);
                    break;
                default:
                    break;
            }
        }

        private string ReadFiltMode()
        {
            string r;
            int raw;
            r = "未连接";
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    raw = ReadU16(ModbusRegisterMap.ConcFiltAddr);
                    CmbRegFilt.SelectedIndex = ProbeReg.Pr_FiltMode(raw);
                    r = "探头输出=" + ((raw != 0) ? "滤波" : "原始");
                    break;
                default:
                    break;
            }
            return r;
        }

        private string WriteFiltMode(int mode)
        {
            string r;
            int m;
            m = ProbeReg.Pr_FiltMode(mode);
            r = "未连接";
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    try
                    {
                        Hub.Proto.WriteSingleRegister(ModbusRegisterMap.ConcFiltAddr, (ushort)m);
                        CmbRegFilt.SelectedIndex = m;
                        r = "探头输出=" + ((m == 1) ? "滤波" : "原始");
                    }
                    catch (Exception ex)
                    {
                        r = "写输出模式失败: " + ex.Message;
                    }
                    break;
                default:
                    break;
            }
            return r;
        }

        private void FillReg(t_RegBox row)
        {
            int raw;
            string s;
            s = "失败";
            try
            {
                raw = Hub.Proto.ReadHoldingRegister(row.Addr);
                s = FmtReg(raw, row.Kind);
            }
            catch (Exception ex)
            {
                Log("读 0x" + row.Addr.ToString("X4") + " " + ex.Message);
            }
            row.Box.Text = s;
        }

        private int PutReg(t_RegW row)
        {
            int ok;
            ok = 0;
            try
            {
                Hub.Proto.WriteSingleRegister(row.Addr, row.Val);
                Log("写 " + row.Name + " 0x" + row.Addr.ToString("X4") + "=" + row.Val);
                ok = 1;
            }
            catch (Exception ex)
            {
                Log("写 " + row.Name + " 失败: " + ex.Message);
            }
            return ok;
        }

        private void FillFlagHint()
        {
            ushort f;
            f = ParseHexU16(TxtRegFlag.Text);
            LblRegFlag.Text = ProbeReg.Pr_Flag(f);
        }

        private void FillSn()
        {
            ushort ym;
            ushort day;
            ushort hi;
            ushort lo;
            ym = ReadU16(ModbusRegisterMap.SnYmAddr);
            day = ReadU16(ModbusRegisterMap.SnDayAddr);
            hi = ReadU16(ModbusRegisterMap.SnHiAddr);
            lo = ReadU16(ModbusRegisterMap.SnLoAddr);
            TxtRegSn.Text = ProbeReg.Pr_Sn(ym, day, hi, lo);
        }

        private void FillVer()
        {
            int a;
            int b;
            a = ReadU16(ModbusRegisterMap.VerAddr);
            b = ReadU16(ModbusRegisterMap.Ver2Addr);
            TxtRegVer.Text = a.ToString(CultureInfo.InvariantCulture) + "." + b.ToString(CultureInfo.InvariantCulture);
        }

        private void FillFiltCmb()
        {
            int raw;
            raw = ReadU16(ModbusRegisterMap.ConcFiltAddr);
            CmbRegFilt.SelectedIndex = ProbeReg.Pr_FiltMode(raw);
        }

        private ushort ReadU16(ushort addr)
        {
            ushort v;
            short raw;
            v = 0;
            switch (t_RegMiss.Keep(addr))
            {
                case 1:
                    try
                    {
                        v = (ushort)Hub.Proto.ReadHoldingRegister(addr);
                    }
                    catch (Exception ex)
                    {
                        Log("读 0x" + addr.ToString("X4") + " " + ex.Message);
                    }
                    break;
                default:
                    switch (Hub.State.RegMiss.Dead(addr))
                    {
                        case 1:
                            break;
                        default:
                            switch (Hub.Proto.TryReadOnce(addr, out raw))
                            {
                                case 1:
                                    Hub.State.RegMiss.Ok(addr);
                                    v = (ushort)raw;
                                    break;
                                default:
                                    NoteOptFail(addr);
                                    break;
                            }
                            break;
                    }
                    break;
            }
            return v;
        }

        private static bool InOldPoly(ushort addr)
        {
            return (addr >= ModbusRegisterMap.PolyAHAddr) && (addr <= ModbusRegisterMap.PolyCLAddr);
        }

        private static bool InCh(ushort addr)
        {
            return (addr >= ModbusRegisterMap.RefTcAmpHAddr) && (addr <= ModbusRegisterMap.ActTcBLAddr);
        }

        private static bool InPtc(ushort addr)
        {
            return (addr >= ModbusRegisterMap.KtyR25Addr) && (addr <= ModbusRegisterMap.KtyBlAddr);
        }

        private bool InDrift(ushort addr)
        {
            switch (NewRegOn() ? 1 : 0)
            {
                case 1:
                    return (addr >= ModbusRegisterMap.Fa2tA0HAddr) && (addr <= ModbusRegisterMap.Fa2tB1HAddr + 1);
                default:
                    return (addr >= ModbusRegisterMap.DriftA0HAddr) && (addr <= ModbusRegisterMap.DriftB1LAddr);
            }
        }

        private bool SkipGrab(ushort addr, int skipPoly, int skipCh, int skipPtc, int skipDrift)
        {
            switch ((skipPoly != 0) && InOldPoly(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch ((skipCh != 0) && InCh(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch ((skipPtc != 0) && InPtc(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch ((skipDrift != 0) && InDrift(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            return false;
        }

        /* 手动读取仍试一次。读到则取消「无」并恢复时刻读。 */
        private string ReadOptText(ushort addr, int kind)
        {
            short raw;
            string text;
            text = "失败";
            switch (Hub.Proto.TryReadOnce(addr, out raw))
            {
                case 1:
                    Hub.State.RegMiss.Ok(addr);
                    text = FmtReg(raw, kind);
                    break;
                default:
                    NoteOptFail(addr);
                    text = (Hub.State.RegMiss.Dead(addr) != 0) ? "无" : "失败";
                    break;
            }
            return text;
        }

        private void NoteOptFail(ushort addr)
        {
            int n;
            n = Hub.State.RegMiss.Fail(addr);
            switch (n >= t_RegMiss.StopAfter ? 1 : 0)
            {
                case 1:
                    Log("寄存器 0x" + addr.ToString("X4") + " 连续超时 "
                        + n.ToString(CultureInfo.InvariantCulture) + " 次，标为无，停止读取");
                    break;
                default:
                    switch (n > 0 ? 1 : 0)
                    {
                        case 1:
                            Log("读 0x" + addr.ToString("X4") + " 无响应 "
                                + n.ToString(CultureInfo.InvariantCulture) + "/"
                                + t_RegMiss.StopAfter.ToString(CultureInfo.InvariantCulture));
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static string FmtReg(int raw, int kind)
        {
            string s;
            ushort u;
            short n;
            u = (ushort)raw;
            n = (short)raw;
            s = u.ToString(CultureInfo.InvariantCulture);
            switch (kind)
            {
                case 1:
                    s = n.ToString(CultureInfo.InvariantCulture);
                    break;
                case 2:
                    s = "0x" + u.ToString("X4");
                    break;
                default:
                    break;
            }
            return s;
        }

        private static ushort ParseHexU16(string t)
        {
            ushort v;
            string s;
            s = (t ?? "").Trim();
            switch (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            {
                case 1:
                    s = s.Substring(2);
                    break;
                default:
                    break;
            }
            v = 0;
            ushort.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private static ushort ToU16(int v)
        {
            return (ushort)v;
        }

        private static ushort ToI16(int v)
        {
            return (ushort)(short)v;
        }

        private void BtnApplyFlt_Click(object sender, RoutedEventArgs e)
        {
            switch (FltPanelOn() ? 1 : 0)
            {
                case 1:
                    CopyFltTxt(1);
                    break;
                default:
                    CopyFltTxt(0);
                    break;
            }
            Hub.Filter.Flt_Recompute(TakeFltPar());
            UiDirty = true;
        }

        private void BtnResetFlt_Click(object sender, RoutedEventArgs e)
        {
            switch (FltPanelOn() ? 1 : 0)
            {
                case 1:
                    CopyFltTxt(1);
                    break;
                default:
                    CopyFltTxt(0);
                    break;
            }
            Hub.Filter.Flt_Reset(TakeFltPar());
            UiDirty = true;
        }

        private void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            if (!Hub.Proto.IsConnected) { return; }
            string rsp = Hub.Proto.SendCustomMessage(TxtFrame.Text);
            TxtRsp.Text = string.IsNullOrEmpty(rsp) ? "无响应或超时" : rsp;
            Hub.Hub_RecOp("ASCII", TxtFrame.Text, CurTab());
        }

        private void BtnLrc_Click(object sender, RoutedEventArgs e)
        {
            TxtLrcOut.Text = LRCHelper.CalculateLRC(TxtLrcIn.Text) + "  帧=" + LRCHelper.BuildASCIIFrame(TxtLrcIn.Text).Trim();
        }

        private void Plot_UserZoom(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            ChartLive live;
            live = null;
            switch (sender == PlotTrend ? 1 : 0)
            {
                case 1:
                    live = TrendLive;
                    break;
                default:
                    break;
            }
            switch (sender == PlotFlt ? 1 : 0)
            {
                case 1:
                    live = FltLive;
                    break;
                default:
                    break;
            }
            switch (sender == PlotRel ? 1 : 0)
            {
                case 1:
                    live = RelLive;
                    break;
                default:
                    break;
            }
            switch (live == null ? 1 : 0)
            {
                case 0:
                    live.Ch_UserZoom();
                    break;
                default:
                    break;
            }
        }

        private void BtnZoomReset_Click(object sender, RoutedEventArgs e)
        {
            switch (TrendLive == null ? 1 : 0)
            {
                case 0:
                    TrendLive.Ch_ZoomReset();
                    break;
                default:
                    PlotTrend.Plot.Axes.AutoScale();
                    PlotTrend.Refresh();
                    break;
            }
        }

        private void BtnPick_Click(object sender, RoutedEventArgs e)
        {
            switch (TrendLive == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    PickArm = !PickArm;
                    CropArm = false;
                    LblBand.Text = PickArm ? "单击曲线取第一个点" : "";
                    PaintToolArm();
                    break;
            }
        }

        private void BtnPickClear_Click(object sender, RoutedEventArgs e)
        {
            switch (TrendLive == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    TrendLive.Ch_PickClear();
                    LblBand.Text = PickArm ? "单击曲线取第一个点" : "";
                    SyncPickLine();
                    break;
            }
        }

        private void ChkPickLn_Changed(object sender, RoutedEventArgs e)
        {
            SyncPickLine();
        }

        private void SyncPickLine()
        {
            bool pair;
            pair = (TrendLive != null) && TrendLive.Ch_PickPair();
            switch (ChkPickLn == null ? 1 : 0)
            {
                case 0:
                    ChkPickLn.IsEnabled = pair;
                    break;
                default:
                    break;
            }
            switch (TrendLive == null ? 1 : 0)
            {
                case 0:
                    TrendLive.Ch_PickLine(pair && (ChkPickLn != null) && (ChkPickLn.IsChecked == true));
                    break;
                default:
                    break;
            }
        }

        private void BtnCropArm_Click(object sender, RoutedEventArgs e)
        {
            CropArm = true;
            PickArm = false;
            if (LblCrop != null) { LblCrop.Text = "单击图上确定切点"; }
            PaintToolArm();
        }

        private void PaintToolArm()
        {
            PaintArmBtn(BtnPick, PickArm);
            PaintArmBtn(BtnCrop, CropArm);
            switch (BtnPick == null ? 1 : 0)
            {
                case 0:
                    BtnPick.Content = PickArm ? "取点中" : "取点";
                    break;
                default:
                    break;
            }
            switch (BtnCrop == null ? 1 : 0)
            {
                case 0:
                    BtnCrop.Content = CropArm ? "切点中" : "设切点";
                    break;
                default:
                    break;
            }
        }

        private void PaintArmBtn(Button b, bool on)
        {
            switch (b == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (on ? 1 : 0)
                    {
                        case 1:
                            b.Background = (Brush)FindResource("Accent");
                            b.Foreground = Brushes.White;
                            b.BorderBrush = (Brush)FindResource("Accent");
                            break;
                        default:
                            b.ClearValue(Button.BackgroundProperty);
                            b.ClearValue(Button.ForegroundProperty);
                            b.ClearValue(Button.BorderBrushProperty);
                            break;
                    }
                    break;
            }
        }

        private void BtnCropClear_Click(object sender, RoutedEventArgs e)
        {
            CropArm = false;
            CropIdx = -1;
            switch (TrendLive != null ? 1 : 0)
            {
                case 1:
                    TrendLive.Ch_VLineHide("crop");
                    TrendLive.Ch_Flush();
                    break;
                default:
                    break;
            }
            if (LblCrop != null) { LblCrop.Text = ""; }
            PaintToolArm();
        }

        private void CmbBandAx_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch ((TrendLive == null) || !PickArm ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    TrendLive.Ch_PickClear();
                    LblBand.Text = "单击曲线取第一个点";
                    SyncPickLine();
                    break;
            }
        }

        private int BandAxis()
        {
            int i;
            i = (CmbBandAx == null) ? 0 : CmbBandAx.SelectedIndex;
            i = (i < 0) ? 0 : i;
            i = (i > 3) ? 3 : i;
            return i;
        }

        private void PlotTrend_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            ScottPlot.Coordinates xy;
            int i;
            string s;
            double corr;
            double tmp;
            double fv;
            t_MonitorBuf m;
            s = "";
            i = -1;
            corr = double.NaN;
            tmp = double.NaN;
            fv = double.NaN;
            m = Hub.State.Monitor;
            try
            {
                ScottPlot.Pixel pix;
                pix = PlotTrend.GetPlotPixelPosition(e);
                xy = PlotTrend.Plot.GetCoordinates(pix.X, pix.Y);
                i = ChartLive.Ch_Near(xy.X, m.TimeStamps);
            }
            catch
            {
            }
            switch ((i >= 0) && (i < m.Concentration.Count) ? 1 : 0)
            {
                case 1:
                    corr = (i < m.CorrectedConc.Count) ? m.CorrectedConc[i] : double.NaN;
                    tmp = (i < m.Temperature.Count) ? m.Temperature[i] : double.NaN;
                    fv = PickFltAt(i);
                    s = m.TimeStamps[i].ToString("HH:mm:ss")
                        + "  浓度 " + m.Concentration[i].ToString("F2")
                        + "  修正 " + (double.IsNaN(corr) ? "—" : corr.ToString("F2"))
                        + "  滤波 " + (double.IsNaN(fv) ? "—" : fv.ToString("F2"))
                        + "  温度 " + (double.IsNaN(tmp) ? "—" : tmp.ToString("F2"));
                    break;
                default:
                    break;
            }
            LblCross.Text = s;
            LblCross.Visibility = (s.Length > 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PlotTrend_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            LblCross.Text = "";
            LblCross.Visibility = Visibility.Collapsed;
        }

        private void PlotTrend_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            CropDown = e.GetPosition(PlotTrend);
        }

        private void PlotTrend_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            System.Windows.Point p;
            ScottPlot.Coordinates xy;
            int i;
            t_MonitorBuf m;
            double dx;
            double dy;
            ScottPlot.Pixel pix;
            p = e.GetPosition(PlotTrend);
            dx = p.X - CropDown.X;
            dy = p.Y - CropDown.Y;
            pix = PlotTrend.GetPlotPixelPosition(e);
            switch (((dx * dx) + (dy * dy)) > 36 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch ((PickArm && (TrendLive != null)) ? 1 : 0)
            {
                case 1:
                    switch (TrendLive.Ch_PickClick(pix.X, pix.Y, BandAxis()) ? 1 : 0)
                    {
                        case 1:
                            LblBand.Text = TrendLive.Ch_PickRead();
                            SyncPickLine();
                            break;
                        default:
                            LblBand.Text = "没点到该轴的曲线";
                            break;
                    }
                    e.Handled = true;
                    return;
                default:
                    break;
            }
            switch (CropArm ? 0 : 1)
            {
                case 1:
                    return;
                default:
                    CropArm = false;
                    break;
            }
            m = Hub.State.Monitor;
            i = -1;
            try
            {
                xy = PlotTrend.Plot.GetCoordinates(pix.X, pix.Y);
                i = ChartLive.Ch_Near(xy.X, m.TimeStamps);
            }
            catch
            {
            }
            switch ((TrendLive != null) && TrendLive.Ch_VLineHit("crop", pix.X, pix.Y) ? 1 : 0)
            {
                case 1:
                    TrendLive.Ch_VLineHide("crop");
                    TrendLive.Ch_Flush();
                    CropIdx = -1;
                    switch (LblCrop != null ? 1 : 0)
                    {
                        case 1:
                            LblCrop.Text = "";
                            break;
                        default:
                            break;
                    }
                    return;
                default:
                    break;
            }
            switch ((i >= 0) && (i < m.TimeStamps.Count) ? 1 : 0)
            {
                case 1:
                    CropIdx = i;
                    switch (TrendLive != null ? 1 : 0)
                    {
                        case 1:
                            TrendLive.Ch_VLine("crop", m.TimeStamps[i].ToOADate(), "#C43A34", "切点");
                            TrendLive.Ch_Flush();
                            break;
                        default:
                            break;
                    }
                    switch (LblCrop != null ? 1 : 0)
                    {
                        case 1:
                            LblCrop.Text = "切点 " + m.TimeStamps[i].ToString("HH:mm:ss")
                                + "  (#" + (i + 1).ToString(CultureInfo.InvariantCulture)
                                + "/" + m.TimeStamps.Count.ToString(CultureInfo.InvariantCulture) + ")";
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private void BtnCropBefore_Click(object sender, RoutedEventArgs e)
        {
            DoCrop(0);
        }

        private void BtnCropAfter_Click(object sender, RoutedEventArgs e)
        {
            DoCrop(1);
        }

        private void BtnDropPoint_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            t_FilterBuf f;
            DateTime t;
            int n;
            int j;
            m = Hub.State.Monitor;
            n = m.TimeStamps.Count;
            switch ((CropIdx < 0) || (CropIdx >= n) ? 1 : 0)
            {
                case 1:
                    Tip("请先设切点，点在要删除的废点上。");
                    return;
                default:
                    break;
            }
            t = m.TimeStamps[CropIdx];
            switch (MessageBox.Show("只删除 "
                + t.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)
                + " 这一点？后面的数据保持原值。", "删除废点", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                == MessageBoxResult.Yes ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                m.DropAt(CropIdx);
                f = Hub.State.Filter;
                j = TimeEq(f.TimeStamps, t);
                switch (j >= 0 ? 1 : 0)
                {
                    case 1:
                        f.DropAt(j);
                        break;
                    default:
                        break;
                }
                DropCustomAt(t);
                CropIdx = -1;
            }
            RecSeen = -1;
            TrendSeen = -1;
            FltSeen = -1;
            RelSeen = -1;
            switch (TrendLive != null ? 1 : 0)
            {
                case 1:
                    TrendLive.Ch_VLineHide("crop");
                    TrendLive.Ch_Flush();
                    break;
                default:
                    break;
            }
            UiDirty = true;
            Hub.Hub_RecOp("图表", "删除废点 " + t.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture), CurTab());
            switch (LblCrop != null ? 1 : 0)
            {
                case 1:
                    LblCrop.Text = "已删除 1 点，剩 " + m.TimeStamps.Count.ToString(CultureInfo.InvariantCulture) + " 点";
                    break;
                default:
                    break;
            }
            PaintToolArm();
        }

        private static int TimeEq(RingBuffer<DateTime> ts, DateTime t)
        {
            int i;
            switch (ts == null ? 1 : 0)
            {
                case 1:
                    return -1;
                default:
                    break;
            }
            for (i = 0; i < ts.Count; i++)
            {
                switch (ts[i] == t ? 1 : 0)
                {
                    case 1:
                        return i;
                    default:
                        break;
                }
            }
            return -1;
        }

        private void DropCustomAt(DateTime t)
        {
            CustomRegChannel[] xs;
            CustomRegChannel ch;
            int i;
            int j;
            xs = Hub.State.CustomChannels;
            switch (xs == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            for (i = 0; i < xs.Length; i++)
            {
                ch = xs[i];
                switch (ch == null ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        lock (ch)
                        {
                            j = TimeEq(ch.TimeStamps, t);
                            switch (j >= 0 ? 1 : 0)
                            {
                                case 1:
                                    ch.DropAt(j);
                                    break;
                                default:
                                    break;
                            }
                        }
                        break;
                }
            }
        }

        /* side=0 删此前（保留切点及之后）；side=1 删此后（保留切点及之前）。 */
        private void DoCrop(int side)
        {
            t_MonitorBuf m;
            t_FilterBuf f;
            int n;
            int start;
            int end;
            DateTime t0;
            DateTime t1;
            string msg;
            m = Hub.State.Monitor;
            n = m.TimeStamps.Count;
            switch (((CropIdx < 0) || (CropIdx >= n)) ? 1 : 0)
            {
                case 1:
                    Tip("请先在趋势图上单击，定位要裁切的时刻。");
                    return;
                default:
                    break;
            }
            switch (side)
            {
                case 1:
                    start = 0;
                    end = CropIdx + 1;
                    msg = "删除切点之后的数据？切点时刻保留。";
                    break;
                default:
                    start = CropIdx;
                    end = n;
                    msg = "删除切点之前的数据？切点时刻保留。";
                    break;
            }
            switch (MessageBox.Show(msg, "裁切图表", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                == MessageBoxResult.Yes ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                t0 = m.TimeStamps[start];
                t1 = m.TimeStamps[end - 1];
                m.Crop(start, end);
                f = Hub.State.Filter;
                CropByTime(f.TimeStamps, f, t0, t1);
                CropCustomByTime(t0, t1);
                CropIdx = (m.TimeStamps.Count < 1) ? -1 : ((side == 1) ? (m.TimeStamps.Count - 1) : 0);
            }
            switch (TrendLive != null ? 1 : 0)
            {
                case 1:
                    TrendLive.Ch_Reset();
                    TrendLive.Ch_AxisName("ppm", "℃");
                    switch ((CropIdx >= 0) && (CropIdx < m.TimeStamps.Count) ? 1 : 0)
                    {
                        case 1:
                            TrendLive.Ch_VLine("crop", m.TimeStamps[CropIdx].ToOADate(), "#C43A34", "切点");
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (FltLive != null ? 1 : 0)
            {
                case 1:
                    FltLive.Ch_Reset();
                    FltLive.Ch_AxisName("滤波值", "");
                    break;
                default:
                    break;
            }
            switch (RelLive != null ? 1 : 0)
            {
                case 1:
                    RelLive.Ch_Reset();
                    RelLive.Ch_Xy("温度差 ΔT (℃)", "浓度差 ΔC (ppm)");
                    break;
                default:
                    break;
            }
            UiDirty = true;
            RecSeen = -1;
            TrendSeen = -1;
            FltSeen = -1;
            RelSeen = -1;
            Hub.Hub_RecOp("图表", (side == 1) ? "删此后" : "删此前", CurTab());
            switch (LblCrop != null ? 1 : 0)
            {
                case 1:
                    LblCrop.Text = "已裁切，剩 " + m.TimeStamps.Count.ToString(CultureInfo.InvariantCulture) + " 点";
                    break;
                default:
                    break;
            }
        }

        private void CropByTime(RingBuffer<DateTime> ts, t_FilterBuf f, DateTime t0, DateTime t1)
        {
            int a;
            int b;
            switch (ts == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            a = TimeFrom(ts, t0);
            b = TimeTo(ts, t1);
            f.Crop(a, b);
        }

        private void CropCustomByTime(DateTime t0, DateTime t1)
        {
            CustomRegChannel[] xs;
            CustomRegChannel ch;
            int i;
            int a;
            int b;
            xs = Hub.State.CustomChannels;
            switch (xs == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            for (i = 0; i < xs.Length; i++)
            {
                ch = xs[i];
                switch (ch == null ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        lock (ch)
                        {
                            a = TimeFrom(ch.TimeStamps, t0);
                            b = TimeTo(ch.TimeStamps, t1);
                            ch.Crop(a, b);
                        }
                        break;
                }
            }
        }

        private static int TimeFrom(RingBuffer<DateTime> ts, DateTime t0)
        {
            int i;
            switch ((ts == null) || (ts.Count < 1) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            for (i = 0; i < ts.Count; i++)
            {
                switch (ts[i] >= t0 ? 1 : 0)
                {
                    case 1:
                        return i;
                    default:
                        break;
                }
            }
            return ts.Count;
        }

        private static int TimeTo(RingBuffer<DateTime> ts, DateTime t1)
        {
            int i;
            switch ((ts == null) || (ts.Count < 1) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            for (i = ts.Count - 1; i >= 0; i--)
            {
                switch (ts[i] <= t1 ? 1 : 0)
                {
                    case 1:
                        return i + 1;
                    default:
                        break;
                }
            }
            return 0;
        }

        #region 趋势设置

        private void Cal_Conc(string op, string gas, string sec)
        {
            switch (string.IsNullOrEmpty(sec) ? 1 : 0)
            {
                case 0:
                    TxtFaFitSec.Text = sec;
                    break;
                default:
                    break;
            }
            switch (string.IsNullOrEmpty(gas) ? 1 : 0)
            {
                case 0:
                    TxtFaCalGas.Text = gas;
                    break;
                default:
                    break;
            }
            switch (op)
            {
                case "zero":
                    BtnFaZero_Click(null, null);
                    break;
                case "add":
                    BtnFaFitAdd_Click(null, null);
                    break;
                case "fit":
                    BtnFaFitGo_Click(null, null);
                    break;
                case "clr":
                    BtnFaFitClr_Click(null, null);
                    break;
                default:
                    break;
            }
        }

        private void CalFillPtc(double r25, double alpha, double beta)
        {
            switch (TecPage != null ? 1 : 0)
            {
                case 1:
                    TecPage.Tec_ApplyPtcFit(r25, alpha, beta);
                    break;
                default:
                    break;
            }
        }

        private void CalFillPoly(double a, double b, double c)
        {
            TxtFaFitA.Text = a.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitB.Text = b.ToString("G7", CultureInfo.InvariantCulture);
            TxtFaFitC.Text = c.ToString("G7", CultureInfo.InvariantCulture);
            TxtPolyA.Text = a.ToString("G7", CultureInfo.InvariantCulture);
            TxtPolyB.Text = b.ToString("G7", CultureInfo.InvariantCulture);
            TxtPolyC.Text = c.ToString("G7", CultureInfo.InvariantCulture);
            CmbFaCmode.SelectedIndex = MonitorService.FaModeFit;
            ShowFaFitPts();
            FillCalRegs(0);
        }

        private void CalFillCh(double t0, double y0, double yk1, double yk2, double x0, double xk1, double xk2)
        {
            TxtChT0.Text = t0.ToString("F2", CultureInfo.InvariantCulture);
            switch (TxtFitT0 != null ? 1 : 0)
            {
                case 1:
                    TxtFitT0.Text = t0.ToString("G7", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            CmbChMode.SelectedIndex = TempCorr.ModeRat;
            ChkChCorr.IsChecked = true;
            ChkChToFa.IsChecked = true;
            ApplyChModeUi();
            TxtOptRefAmp.Text = y0.ToString("G9", CultureInfo.InvariantCulture);
            TxtOptRefA.Text = yk1.ToString("G9", CultureInfo.InvariantCulture);
            TxtOptRefB.Text = yk2.ToString("G9", CultureInfo.InvariantCulture);
            TxtOptActAmp.Text = x0.ToString("G9", CultureInfo.InvariantCulture);
            TxtOptActA.Text = xk1.ToString("G9", CultureInfo.InvariantCulture);
            TxtOptActB.Text = xk2.ToString("G9", CultureInfo.InvariantCulture);
            LblChFit.Text = ChFitLine(Hub.State.Monitor) + "\n向导已填入通道系数";
        }

        private void BtnSetCorr_Click(object sender, RoutedEventArgs e) { OpenSet(0); }
        private void BtnSetChart_Click(object sender, RoutedEventArgs e) { OpenSet(1); }
        private void BtnSetReg_Click(object sender, RoutedEventArgs e) { OpenSet(2); }
        private void BtnSetFlt_Click(object sender, RoutedEventArgs e) { OpenSet(3); }
        private void BtnSetConc_Click(object sender, RoutedEventArgs e) { OpenSet(4); }
        private void BtnSetBand_Click(object sender, RoutedEventArgs e) { OpenSet(5); }
        private void BtnSetNoise_Click(object sender, RoutedEventArgs e) { OpenSet(6); }

        private void BtnSetClose_Click(object sender, RoutedEventArgs e)
        {
            BoxSet.Visibility = Visibility.Collapsed;
            SetPage = -1;
            switch (BarRegWrite != null ? 1 : 0)
            {
                case 1:
                    BarRegWrite.Visibility = Visibility.Collapsed;
                    break;
                default:
                    break;
            }
        }

        private void OpenSet(int p)
        {
            switch ((BoxSet.Visibility == Visibility.Visible) && (SetPage == p) ? 1 : 0)
            {
                case 1:
                    BoxSet.Visibility = Visibility.Collapsed;
                    SetPage = -1;
                    switch (BarRegWrite != null ? 1 : 0)
                    {
                        case 1:
                            BarRegWrite.Visibility = Visibility.Collapsed;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    SetPage = p;
                    BoxSet.Visibility = Visibility.Visible;
                    PanCorr.Visibility = (p == 0) ? Visibility.Visible : Visibility.Collapsed;
                    PanChart.Visibility = (p == 1) ? Visibility.Visible : Visibility.Collapsed;
                    PanReg.Visibility = (p == 2) ? Visibility.Visible : Visibility.Collapsed;
                    PanFlt.Visibility = (p == 3) ? Visibility.Visible : Visibility.Collapsed;
                    PanConc.Visibility = (p == 4) ? Visibility.Visible : Visibility.Collapsed;
                    PanBand.Visibility = (p == 5) ? Visibility.Visible : Visibility.Collapsed;
                    PanNoise.Visibility = (p == 6) ? Visibility.Visible : Visibility.Collapsed;
                    switch (BarRegWrite != null ? 1 : 0)
                    {
                        case 1:
                            BarRegWrite.Visibility = (p == 2) ? Visibility.Visible : Visibility.Collapsed;
                            break;
                        default:
                            break;
                    }
                    BoxSet.Width = (p == 4) ? 500 : ((p == 2) ? 460 : ((p == 5) ? 300 : 360));
                    LblSetTitle.Text = SetTitle(p);
                    switch (p)
                    {
                        case 3:
                            CopyFltTxt(0);
                            break;
                        case 6:
                            FillNoiseSrc();
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static string SetTitle(int p)
        {
            string s;
            s = "设置";
            switch (p)
            {
                case 0:
                    s = "温度补偿";
                    break;
                case 1:
                    s = "图表设置";
                    break;
                case 2:
                    s = "寄存器";
                    break;
                case 3:
                    s = "滤波设置";
                    break;
                case 4:
                    s = "浓度算法";
                    break;
                case 5:
                    s = "标线";
                    break;
                case 6:
                    s = "噪声设置";
                    break;
                default:
                    break;
            }
            return s;
        }

        private void CmbChartN_Changed(object sender, SelectionChangedEventArgs e)
        {
            ComboBoxItem it;
            int n;
            switch (Ready && (TrendLive != null) ? 1 : 0)
            {
                case 1:
                    it = CmbChartN.SelectedItem as ComboBoxItem;
                    n = ParseInt((it != null) ? (it.Content as string) : "400", 400);
                    TrendLive.Ch_Cap(n);
                    if (FltLive != null) { FltLive.Ch_Cap(n); }
                    if (RelLive != null) { RelLive.Ch_Cap(n); }
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void ChkAutoY_Changed(object sender, RoutedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    ApplyAutoY((ChkAutoY.IsChecked == true) ? 1 : 0);
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void ApplyAutoY(int on)
        {
            switch (TrendLive == null ? 1 : 0)
            {
                case 0:
                    TrendLive.Ch_AutoY(on);
                    break;
                default:
                    break;
            }
            switch (FltLive == null ? 1 : 0)
            {
                case 0:
                    FltLive.Ch_AutoY(on);
                    break;
                default:
                    break;
            }
            switch (RelLive == null ? 1 : 0)
            {
                case 0:
                    RelLive.Ch_AutoY(on);
                    break;
                default:
                    break;
            }
        }

        private void ChartSkin_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    PushSkins();
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void ReadVis_Changed(object sender, RoutedEventArgs e)
        {
            ApplyReadVis();
            FillNoiseSrc();
            switch (Ready ? 1 : 0)
            {
                case 1:
                    UiDirty = true;
                    break;
                default:
                    break;
            }
        }

        private void SetReadDefaults()
        {
            switch (ChkReadTemp == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            ChkReadConc.IsChecked = false;
            ChkReadFwFa0.IsChecked = false;
            ChkReadFwFa.IsChecked = false;
            ChkReadCorr.IsChecked = false;
            ChkReadSeg.IsChecked = false;
            ChkReadPtc.IsChecked = false;
            ChkReadTemp.IsChecked = true;
            ChkReadFlt.IsChecked = false;
            ChkReadY.IsChecked = true;
            ChkReadX.IsChecked = true;
            ChkReadFa.IsChecked = true;
            ChkReadFa0.IsChecked = true;
            ChkReadC.IsChecked = true;
            ApplyReadVis();
        }

        private void FillReadVis(t_AppConfig cfg)
        {
            switch ((cfg != null) && cfg.ReadVisSet && (ChkReadTemp != null) ? 1 : 0)
            {
                case 1:
                    ChkReadConc.IsChecked = cfg.ReadConc;
                    ChkReadFwFa0.IsChecked = cfg.ReadFwFa0;
                    ChkReadFwFa.IsChecked = cfg.ReadFwFa;
                    ChkReadCorr.IsChecked = cfg.ReadCorr;
                    ChkReadSeg.IsChecked = cfg.ReadSeg;
                    ChkReadPtc.IsChecked = cfg.ReadPtc;
                    ChkReadTemp.IsChecked = cfg.ReadTemp;
                    ChkReadFlt.IsChecked = cfg.ReadFlt;
                    ChkReadY.IsChecked = cfg.ReadY;
                    ChkReadX.IsChecked = cfg.ReadX;
                    ChkReadFa.IsChecked = cfg.ReadFa;
                    ChkReadFa0.IsChecked = cfg.ReadFa0;
                    ChkReadC.IsChecked = cfg.ReadC;
                    break;
                default:
                    SetReadDefaults();
                    return;
            }
            ApplyReadVis();
            FillNoiseSrc();
        }

        private void ApplyReadVis()
        {
            ShowRead(BoxReadConc, ChkReadConc);
            ShowRead(BoxReadFwFa0, ChkReadFwFa0);
            ShowRead(BoxReadFwFa, ChkReadFwFa);
            ShowRead(BoxReadCorr, ChkReadCorr);
            ShowRead(BoxReadSeg, ChkReadSeg);
            ShowRead(BoxReadPtc, ChkReadPtc);
            ShowRead(BoxReadTemp, ChkReadTemp);
            ShowRead(BoxReadFlt, ChkReadFlt);
            ShowRead(BoxReadY, ChkReadY);
            ShowRead(BoxReadX, ChkReadX);
            ShowRead(BoxReadFa, ChkReadFa);
            ShowRead(BoxReadFa0, ChkReadFa0);
            ShowRead(BoxReadC, ChkReadC);
        }

        private static void ShowRead(FrameworkElement box, CheckBox chk)
        {
            switch (box == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    box.Visibility = ((chk != null) && (chk.IsChecked == true))
                        ? Visibility.Visible : Visibility.Collapsed;
                    break;
            }
        }

        private void ChartOpt_Changed(object sender, RoutedEventArgs e)
        {
            SyncChartA(sender as CheckBox);
            switch (Ready ? 1 : 0)
            {
                case 1:
                    UiDirty = true;
                    PaintTecWarn();
                    break;
                default:
                    break;
            }
        }

        private void SyncChartA(CheckBox src)
        {
            CheckBox[] chart;
            CheckBox[] reg;
            int i;
            chart = new CheckBox[] { ChkShowU0, ChkShowU1, ChkShowU2, ChkShowU3 };
            reg = new CheckBox[] { ChkC1, ChkC2, ChkC3, ChkC4 };
            for (i = 0; i < 4; i++)
            {
                switch ((src == chart[i]) ? 1 : ((src == reg[i]) ? 2 : 0))
                {
                    case 1:
                        reg[i].IsChecked = chart[i].IsChecked;
                        break;
                    case 2:
                        chart[i].IsChecked = reg[i].IsChecked;
                        break;
                    default:
                        break;
                }
            }
        }

        private void BtnCol_Click(object sender, RoutedEventArgs e)
        {
            Button b;
            System.Windows.Forms.ColorDialog dlg;
            SolidColorBrush br;
            System.Windows.Media.Color mc;
            b = sender as Button;
            switch (b == null ? 1 : 0)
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
                            b.Background = new SolidColorBrush(mc);
                            PushSkins();
                            UiDirty = true;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void BtnChartDef_Click(object sender, RoutedEventArgs e)
        {
            string[] hex;
            int i;
            Button[] btns;
            ComboBox[] cmbs;
            hex = new string[]
            {
                "#1E88E5", "#8E24AA", "#FB8C00", "#43A047", "#E53935", "#00ACC1", "#6D4C41",
                "#00897B", "#5E35B1", "#C0CA33", "#D81B60", "#00838F", "#F9A825",
                "#2E7D32", "#C62828", "#81C784", "#EF9A9A", "#0277BD"
            };
            btns = ColBtns();
            cmbs = StBoxes();
            CmbChartN.SelectedIndex = 0;
            for (i = 0; i < btns.Length; i++)
            {
                cmbs[i].SelectedIndex = 1;
                btns[i].Background = BrushOf(hex[i]);
            }
            ChkShowConc.IsChecked = true;
            ChkShowCorr.IsChecked = true;
            ChkShowTemp.IsChecked = false;
            ChkShowTec.IsChecked = false;
            ChkShowU0.IsChecked = false;
            ChkShowU1.IsChecked = false;
            ChkShowU2.IsChecked = false;
            ChkShowU3.IsChecked = false;
            ChkC1.IsChecked = false;
            ChkC2.IsChecked = false;
            ChkC3.IsChecked = false;
            ChkC4.IsChecked = false;
            ChkShowMed.IsChecked = true;
            ChkShowKal.IsChecked = true;
            ChkShowMk.IsChecked = true;
            ChkShowStd.IsChecked = true;
            ChkShowFa.IsChecked = false;
            ChkShowFaC.IsChecked = false;
            ChkShowPa0d.IsChecked = true;
            ChkShowPa1d.IsChecked = true;
            ChkShowPa0s.IsChecked = false;
            ChkShowPa1s.IsChecked = false;
            SetReadDefaults();
            PushSkins();
            if (TrendLive != null) { TrendLive.Ch_Cap(400); }
            if (FltLive != null) { FltLive.Ch_Cap(400); }
            if (RelLive != null) { RelLive.Ch_Cap(400); }
            UiDirty = true;
        }

        private void PushSkins()
        {
            ComboBox[] cmbs;
            Button[] btns;
            string[] ids;
            int i;
            int k;
            switch (TrendLive == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    ids = new string[] { "c", "k", "t", "u0", "u1", "u2", "u3", "med", "kal", "mk", "std", "fa", "fac", "pa0d", "pa1d", "pa0s", "pa1s", "tec" };
                    cmbs = StBoxes();
                    btns = ColBtns();
                    for (i = 0; i < ids.Length; i++)
                    {
                        k = cmbs[i].SelectedIndex;
                        k = (k < 0) ? 1 : k;
                        TrendLive.Ch_Skin(ids[i], k, HexOf(btns[i]));
                        switch (FltLive == null ? 1 : 0)
                        {
                            case 0:
                                FltLive.Ch_Skin(ids[i], k, HexOf(btns[i]));
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
        }

        private ComboBox[] StBoxes()
        {
            return new ComboBox[]
            {
                CmbStC, CmbStK, CmbStT, CmbStU0, CmbStU1, CmbStU2, CmbStU3,
                CmbStMed, CmbStKal, CmbStMk, CmbStStd, CmbStFa, CmbStFaC,
                CmbStPa0d, CmbStPa1d, CmbStPa0s, CmbStPa1s, CmbStTec
            };
        }

        private Button[] ColBtns()
        {
            return new Button[]
            {
                BtnColC, BtnColK, BtnColT, BtnColU0, BtnColU1, BtnColU2, BtnColU3,
                BtnColMed, BtnColKal, BtnColMk, BtnColStd, BtnColFa, BtnColFaC,
                BtnColPa0d, BtnColPa1d, BtnColPa0s, BtnColPa1s, BtnColTec
            };
        }

        private static string HexOf(Button b)
        {
            SolidColorBrush br;
            System.Windows.Media.Color c;
            string s;
            s = "#1E88E5";
            br = (b != null) ? (b.Background as SolidColorBrush) : null;
            switch (br == null ? 1 : 0)
            {
                case 0:
                    c = br.Color;
                    s = string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
                    break;
                default:
                    break;
            }
            return s;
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

        private void FillChartVis(t_AppConfig cfg)
        {
            switch ((cfg != null) && cfg.ChartVisSet ? 1 : 0)
            {
                case 1:
                    ChkShowConc.IsChecked = cfg.ShowConc;
                    ChkShowCorr.IsChecked = cfg.ShowCorr;
                    ChkShowTemp.IsChecked = cfg.ShowTemp;
                    ChkShowTec.IsChecked = cfg.ShowTec;
                    ChkShowMed.IsChecked = cfg.ShowMed;
                    ChkShowKal.IsChecked = cfg.ShowKal;
                    ChkShowMk.IsChecked = cfg.ShowMk;
                    ChkShowStd.IsChecked = cfg.ShowStd;
                    ChkShowFa.IsChecked = cfg.ShowFa;
                    ChkShowFaC.IsChecked = cfg.ShowFaC;
                    ChkShowPa0d.IsChecked = (cfg.ShowPa0d != false);
                    ChkShowPa1d.IsChecked = (cfg.ShowPa1d != false);
                    ChkShowPa0s.IsChecked = (cfg.ShowPa0s == true);
                    ChkShowPa1s.IsChecked = (cfg.ShowPa1s == true);
                    break;
                default:
                    ChkShowConc.IsChecked = true;
                    ChkShowCorr.IsChecked = true;
                    ChkShowTemp.IsChecked = (cfg != null) && cfg.ShowTemp;
                    ChkShowTec.IsChecked = (cfg != null) && cfg.ShowTec;
                    ChkShowMed.IsChecked = true;
                    ChkShowKal.IsChecked = true;
                    ChkShowMk.IsChecked = true;
                    ChkShowStd.IsChecked = true;
                    ChkShowFa.IsChecked = (cfg != null) && cfg.ShowFa;
                    ChkShowFaC.IsChecked = (cfg != null) && cfg.ShowFaC;
                    ChkShowPa0d.IsChecked = true;
                    ChkShowPa1d.IsChecked = true;
                    ChkShowPa0s.IsChecked = false;
                    ChkShowPa1s.IsChecked = false;
                    break;
            }
        }

        private void LoadChartUi(t_AppConfig cfg)
        {
            int i;
            int cap;
            ComboBox[] cmbs;
            Button[] btns;
            TextBox[] addr;
            CheckBox[] show;
            cap = cfg.ChartCap;
            cap = (cap < 400) ? 400 : cap;
            cap = (cap > 10000) ? 10000 : cap;
            CmbChartN.SelectedIndex = CapIdx(cap);
            ChkAutoY.IsChecked = cfg.ChartAutoY;
            ApplyAutoY(cfg.ChartAutoY ? 1 : 0);
            FillChartVis(cfg);
            FillReadVis(cfg);
            FillFaTxt(cfg);
            FillNoiseFs(cfg);
            cmbs = StBoxes();
            btns = ColBtns();
            LoadSkinArr(cmbs, btns, cfg.ChartKind, cfg.ChartHex);
            addr = new TextBox[] { TxtA1, TxtA2, TxtA3, TxtA4 };
            show = new CheckBox[] { ChkC1, ChkC2, ChkC3, ChkC4 };
            switch ((cfg.RegAddr != null) && (cfg.RegAddr.Length >= 4) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < 4; i++)
                    {
                        addr[i].Text = cfg.RegAddr[i] ?? "";
                    }
                    break;
                default:
                    break;
            }
            switch ((cfg.RegShow != null) && (cfg.RegShow.Length >= 4) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < 4; i++)
                    {
                        show[i].IsChecked = cfg.RegShow[i];
                    }
                    break;
                default:
                    break;
            }
            ChkShowU0.IsChecked = ChkC1.IsChecked == true;
            ChkShowU1.IsChecked = ChkC2.IsChecked == true;
            ChkShowU2.IsChecked = ChkC3.IsChecked == true;
            ChkShowU3.IsChecked = ChkC4.IsChecked == true;
            LoadFltUi(cfg);
            PushSkins();
            switch (TrendLive == null ? 1 : 0)
            {
                case 0:
                    TrendLive.Ch_Cap(cap);
                    break;
                default:
                    break;
            }
            switch (FltLive == null ? 1 : 0)
            {
                case 0:
                    FltLive.Ch_Cap(cap);
                    break;
                default:
                    break;
            }
            switch (RelLive == null ? 1 : 0)
            {
                case 0:
                    RelLive.Ch_Cap(cap);
                    break;
                default:
                    break;
            }
        }

        private void SaveChartUi(t_AppConfig cfg)
        {
            int i;
            ComboBox[] cmbs;
            Button[] btns;
            ComboBoxItem it;
            cmbs = StBoxes();
            btns = ColBtns();
            it = CmbChartN.SelectedItem as ComboBoxItem;
            cfg.ChartCap = ParseInt((it != null) ? (it.Content as string) : "400", 400);
            cfg.ChartAutoY = ChkAutoY.IsChecked == true;
            cfg.ChartVisSet = true;
            cfg.ShowConc = ChartOn(ChkShowConc);
            cfg.ShowCorr = ChartOn(ChkShowCorr);
            cfg.ShowTemp = ChartOn(ChkShowTemp);
            cfg.ShowTec = ChartOn(ChkShowTec);
            cfg.ShowMed = ChartOn(ChkShowMed);
            cfg.ShowKal = ChartOn(ChkShowKal);
            cfg.ShowMk = ChartOn(ChkShowMk);
            cfg.ShowStd = ChartOn(ChkShowStd);
            cfg.ShowFa = ChartOn(ChkShowFa);
            cfg.ShowFaC = ChartOn(ChkShowFaC);
            cfg.ShowPa0d = ChartOn(ChkShowPa0d);
            cfg.ShowPa1d = ChartOn(ChkShowPa1d);
            cfg.ShowPa0s = ChartOn(ChkShowPa0s);
            cfg.ShowPa1s = ChartOn(ChkShowPa1s);
            cfg.ReadVisSet = true;
            cfg.ReadConc = ChartOn(ChkReadConc);
            cfg.ReadFwFa0 = ChartOn(ChkReadFwFa0);
            cfg.ReadFwFa = ChartOn(ChkReadFwFa);
            cfg.ReadCorr = ChartOn(ChkReadCorr);
            cfg.ReadSeg = ChartOn(ChkReadSeg);
            cfg.ReadPtc = ChartOn(ChkReadPtc);
            cfg.ReadTemp = ChartOn(ChkReadTemp);
            cfg.ReadFlt = ChartOn(ChkReadFlt);
            cfg.ReadY = ChartOn(ChkReadY);
            cfg.ReadX = ChartOn(ChkReadX);
            cfg.ReadFa = ChartOn(ChkReadFa);
            cfg.ReadFa0 = ChartOn(ChkReadFa0);
            cfg.ReadC = ChartOn(ChkReadC);
            SyncFaParm();
            cfg.FaRZero = ParseDouble(TxtRZero.Text, 0);
            cfg.FaK0 = Hub.State.Monitor.FaK0;
            cfg.FaGain = ParseDouble(TxtFaGain.Text, 0);
            cfg.FaGainFit = Hub.State.Monitor.FaGainFit;
            cfg.FaGainPhys = Hub.State.Monitor.FaGainPhys;
            cfg.FaCalGas = ParseDouble(TxtFaCalGas.Text, 50);
            cfg.FaFitAvgSec = ParseDouble(TxtFaFitSec.Text, 10);
            cfg.FaCmode = ClampIdx(CmbFaCmode.SelectedIndex, MonitorService.FaModeSplit);
            cfg.FaAlpha = ParseDouble(TxtFaAlpha.Text, 0.001);
            cfg.FaAlphaPhys = Hub.State.Monitor.FaAlphaPhys;
            cfg.FaAlphaFit = Hub.State.Monitor.FaAlphaFit;
            cfg.FaFitA = ParseDouble(TxtFaFitA.Text, 0);
            cfg.FaFitB = ParseDouble(TxtFaFitB.Text, 0);
            cfg.FaPhysSpan = ParseDouble(TxtFaPhysSpan.Text, 0);
            cfg.FaPhysB = ParseDouble(TxtFaPhysB.Text, 0);
            cfg.FaPhysC = ParseDouble(TxtFaPhysC.Text, 0);
            cfg.FaDOn = ChkFaDOn.IsChecked == true;
            cfg.FaD = ParseDouble(TxtFaD.Text, 0);
            cfg.FaExpOn = ChkFaExp.IsChecked == true;
            cfg.FaQuadOn = (ChkFaQuad != null) && (ChkFaQuad.IsChecked == true);
            cfg.FaQuadT0 = (TxtFaQuadT0 != null) ? ParseDouble(TxtFaQuadT0.Text, 25) : 25;
            cfg.FaQuadA0 = (TxtFaQuadA0 != null) ? ParseDouble(TxtFaQuadA0.Text, 9.8968838e-5) : 9.8968838e-5;
            cfg.FaQuadA1 = (TxtFaQuadA1 != null) ? ParseDouble(TxtFaQuadA1.Text, -0.0017075873) : -0.0017075873;
            cfg.FaQuadA2 = (TxtFaQuadA2 != null) ? ParseDouble(TxtFaQuadA2.Text, 0.014483347) : 0.014483347;
            cfg.FaQuadBt0 = (TxtFaQuadBt0 != null) ? ParseDouble(TxtFaQuadBt0.Text, -9.0628586e-7) : -9.0628586e-7;
            cfg.FaQuadBt1 = (TxtFaQuadBt1 != null) ? ParseDouble(TxtFaQuadBt1.Text, -5.5565344e-6) : -5.5565344e-6;
            cfg.FaExpT0 = ParseDouble(TxtFaExpT0.Text, 24.1);
            cfg.FaExpZ = ParseDouble(TxtFaExpZ.Text, 0);
            cfg.FaExpAlpha = MonitorService.FaExpAlphaOf(cfg.FaExpT0, ParseDouble(TxtFaExpA.Text, 0));
            cfg.FaExpSpan = ParseDouble(TxtFaExpSpan.Text, 10000);
            cfg.DriftKb = (Hub.State.Monitor.DriftKb != 0) ? 1 : 0;
            cfg.DriftK = Hub.State.Monitor.DriftK;
            cfg.DriftB = Hub.State.Monitor.DriftB;
            cfg.DriftT0 = (Hub.State.Monitor.DriftT0 >= 1.0) ? Hub.State.Monitor.DriftT0 : 28.0;
            SaveFaExpPts(cfg);
            cfg.RegHiZero = (TxtSegHiZero != null) ? ParseDouble(TxtSegHiZero.Text, 0) : 0;
            cfg.SplitFa = ParseDouble(TxtSplitFa.Text, 0.255);
            cfg.SplitGas = ParseDouble(TxtSplitGas.Text, 100);
            cfg.SplitFa0 = ParseDouble(TxtSplitFa0.Text, 0);
            cfg.SplitLoRank = CmbSplitRank.SelectedIndex + 1;
            cfg.SplitLoKind = ((CmbSplitLoKind != null) && (CmbSplitLoKind.SelectedIndex == 0)) ? 0 : 1;
            cfg.SplitLoPolyA = ParseDouble((TxtSplitLoPolyA != null) ? TxtSplitLoPolyA.Text : "0", 0);
            cfg.SplitLoPolyB = ParseDouble((TxtSplitLoPolyB != null) ? TxtSplitLoPolyB.Text : "0", 0);
            cfg.SplitLoPolyC = ParseDouble((TxtSplitLoPolyC != null) ? TxtSplitLoPolyC.Text : "0", 0);
            cfg.SplitLoA = ParseDouble(TxtSplitLoA.Text, 0);
            cfg.SplitLoB = ParseDouble(TxtSplitLoB.Text, 0);
            cfg.SplitLoC = ParseDouble(TxtSplitLoC.Text, 0);
            cfg.SplitHiSpan = ParseDouble(TxtSplitHiSpan.Text, 0.594914);
            cfg.SplitHiB = ParseDouble(TxtSplitHiB.Text, 0.00707348);
            cfg.SplitHiC = ParseDouble(TxtSplitHiC.Text, 0.864587);
            cfg.SplitSpanFree = ChkSplitSpan.IsChecked == true;
            SaveFaFitPts(cfg);
            cfg.ChEn = ChkChCorr.IsChecked == true;
            cfg.ChToFa = ChkChToFa.IsChecked == true;
            cfg.ChMode = ChModeIdx(CmbChMode.SelectedIndex);
            cfg.ChT0 = ParseDouble(TxtChT0.Text, Hub.State.Monitor.ChT0);
            cfg.ChY0 = Hub.State.Monitor.Pa0Y0;
            cfg.ChYk1 = Hub.State.Monitor.Pa0K1;
            cfg.ChYk2 = Hub.State.Monitor.Pa0K2;
            cfg.ChX0 = Hub.State.Monitor.Pa1X0;
            cfg.ChXk1 = Hub.State.Monitor.Pa1K1;
            cfg.ChXk2 = Hub.State.Monitor.Pa1K2;
            cfg.ChartKind = new int[cmbs.Length];
            cfg.ChartHex = new string[btns.Length];
            for (i = 0; i < cmbs.Length; i++)
            {
                cfg.ChartKind[i] = ClampIdx(cmbs[i].SelectedIndex, 2);
                cfg.ChartHex[i] = HexOf(btns[i]);
            }
            cfg.RegAddr = new string[] { TxtA1.Text, TxtA2.Text, TxtA3.Text, TxtA4.Text };
            cfg.RegShow = new bool[]
            {
                ChkC1.IsChecked == true, ChkC2.IsChecked == true,
                ChkC3.IsChecked == true, ChkC4.IsChecked == true
            };
            SaveFltUi(cfg);
        }

        private static void LoadSkinArr(ComboBox[] cmbs, Button[] btns, int[] kind, string[] hex)
        {
            int i;
            int n;
            n = (cmbs != null) ? cmbs.Length : 0;
            switch ((kind != null) && (kind.Length > 0) && (n > 0) ? 1 : 0)
            {
                case 1:
                    n = (kind.Length < n) ? kind.Length : n;
                    for (i = 0; i < n; i++)
                    {
                        cmbs[i].SelectedIndex = ClampIdx(kind[i], 2);
                    }
                    break;
                default:
                    break;
            }
            n = (btns != null) ? btns.Length : 0;
            switch ((hex != null) && (hex.Length > 0) && (n > 0) ? 1 : 0)
            {
                case 1:
                    n = (hex.Length < n) ? hex.Length : n;
                    for (i = 0; i < n; i++)
                    {
                        btns[i].Background = BrushOf(hex[i]);
                    }
                    break;
                default:
                    break;
            }
        }

        private void LoadFltUi(t_AppConfig cfg)
        {
            ChkMed.IsChecked = cfg.FltMed;
            ChkKal.IsChecked = cfg.FltKal;
            ChkMk.IsChecked = cfg.FltMk;
            ChkStd.IsChecked = cfg.FltStd;
            ChkFltMed.IsChecked = cfg.FltMed;
            ChkFltKal.IsChecked = cfg.FltKal;
            ChkFltMk.IsChecked = cfg.FltMk;
            ChkFltStd.IsChecked = cfg.FltStd;
            TxtMedWin.Text = ((cfg.FltMedWin > 0) ? cfg.FltMedWin : 3).ToString(CultureInfo.InvariantCulture);
            TxtAlpha.Text = cfg.FltAlpha.ToString("G5", CultureInfo.InvariantCulture);
            TxtQ.Text = cfg.FltQ.ToString("G5", CultureInfo.InvariantCulture);
            TxtR.Text = cfg.FltR.ToString("G5", CultureInfo.InvariantCulture);
            TxtMkWin.Text = ((cfg.FltMkWin > 0) ? cfg.FltMkWin : 3).ToString(CultureInfo.InvariantCulture);
            TxtMkQ.Text = cfg.FltMkQ.ToString("G5", CultureInfo.InvariantCulture);
            TxtMkR.Text = cfg.FltMkR.ToString("G5", CultureInfo.InvariantCulture);
            TxtStdWin.Text = ((cfg.FltStdWin > 0) ? cfg.FltStdWin : 7).ToString(CultureInfo.InvariantCulture);
            TxtStdA.Text = ((cfg.FltStdA > 0) ? cfg.FltStdA : 0.70).ToString("0.00", CultureInfo.InvariantCulture);
            TxtStdThr.Text = ((cfg.FltStdThr > 0) ? cfg.FltStdThr : 0.5).ToString("0.0", CultureInfo.InvariantCulture);
            TxtStdN.Text = ((cfg.FltStdN > 0) ? cfg.FltStdN : 3).ToString(CultureInfo.InvariantCulture);
            CopyFltTxt(0);
            EnMed = cfg.FltMed;
            EnKal = cfg.FltKal;
            EnMk = cfg.FltMk;
            EnStd = cfg.FltStd;
        }

        private void SaveFltUi(t_AppConfig cfg)
        {
            t_FltPar p;
            p = TakeFltPar();
            cfg.FltMed = p.EnMed;
            cfg.FltKal = p.EnKal;
            cfg.FltMk = p.EnMk;
            cfg.FltStd = p.EnStd;
            cfg.FltMedWin = p.MedWin;
            cfg.FltAlpha = p.Alpha;
            cfg.FltQ = p.Kq;
            cfg.FltR = p.Kr;
            cfg.FltMkWin = p.MkWin;
            cfg.FltMkQ = p.MkQ;
            cfg.FltMkR = p.MkR;
            cfg.FltStdWin = p.StdWin;
            cfg.FltStdA = p.StdA;
            cfg.FltStdThr = p.StdThr;
            cfg.FltStdN = p.StdN;
        }

        private static int CapIdx(int n)
        {
            int i;
            i = 0;
            switch (n)
            {
                case 1000:
                    i = 1;
                    break;
                case 2000:
                    i = 2;
                    break;
                case 3000:
                    i = 3;
                    break;
                case 5000:
                    i = 4;
                    break;
                case 10000:
                    i = 5;
                    break;
                default:
                    i = 0;
                    break;
            }
            return i;
        }

        #endregion

        private void BtnClearCharts_Click(object sender, RoutedEventArgs e)
        {
            Hub.State.Monitor.Clear();
            Hub.State.Filter.Clear();
            ClearCustom();
            CorrLl.Reset();
            BasePa0 = double.NaN;
            BasePa1 = double.NaN;
            BasePa0s = double.NaN;
            BasePa1s = double.NaN;
            RecSeen = -1;
            TrendSeen = -1;
            FltSeen = -1;
            RelSeen = -1;
            if (TrendLive != null) { TrendLive.Ch_Reset(); }
            if (FltLive != null) { FltLive.Ch_Reset(); }
            if (RelLive != null) { RelLive.Ch_Reset(); RelLive.Ch_Xy("温度差 ΔT (℃)", "浓度差 ΔC (ppm)"); }
            if (SigTime != null) { SigTime.Ch_Reset(); SigTime.Ch_AxisName("ppm", "残差 ppm"); }
            if (SigFft != null) { SigFft.Ch_Reset(); SigFft.Ch_Xy("频率 Hz", "幅值 ppm"); }
            if (TecPage != null) { TecPage.Tec_ClrChart(); }
            LastSig = new t_SigPack();
            switch (Host != null ? 1 : 0)
            {
                case 1:
                    Host.Host_ClrChart();
                    break;
                default:
                    break;
            }
            UiDirty = true;
        }

        private void ClearCustom()
        {
            TextBox[] val;
            CustomRegChannel ch;
            int i;
            val = new TextBox[] { TxtB1, TxtB2, TxtB3, TxtB4 };
            for (i = 0; i < 4; i++)
            {
                ch = Hub.State.CustomChannels[i];
                switch (ch == null ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        lock (ch)
                        {
                            ch.Clear();
                        }
                        break;
                }
                val[i].Text = "";
            }
        }

        private void BtnClearLog_Click(object sender, RoutedEventArgs e)
        {
            lock (LogLock)
            {
                LogLines.Clear();
                LogHead = 0;
                LogShown = 0;
            }
            TxtLog.Clear();
        }

        private void CmbLogKeep_Changed(object sender, SelectionChangedEventArgs e)
        {
            ComboBoxItem it;
            int n;
            switch (Ready ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    it = CmbLogKeep.SelectedItem as ComboBoxItem;
                    n = ParseInt(((it != null) && (it.Tag != null)) ? it.Tag.ToString() : "10", 10);
                    LogKeepMin = (n < 0) ? 10 : n;
                    lock (LogLock)
                    {
                        TrimLogLocked();
                        LogShown = -1;
                    }
                    ScheduleLogFlush();
                    break;
            }
        }

        private void PickLogKeep(int min)
        {
            ComboBoxItem it;
            int i;
            int n;
            int hit;
            hit = 2;
            for (i = 0; i < CmbLogKeep.Items.Count; i++)
            {
                it = CmbLogKeep.Items[i] as ComboBoxItem;
                n = ParseInt(((it != null) && (it.Tag != null)) ? it.Tag.ToString() : "", -1);
                switch (n == min ? 1 : 0)
                {
                    case 1:
                        hit = i;
                        i = CmbLogKeep.Items.Count;
                        break;
                    default:
                        break;
                }
            }
            CmbLogKeep.SelectedIndex = hit;
            it = CmbLogKeep.SelectedItem as ComboBoxItem;
            LogKeepMin = ParseInt(((it != null) && (it.Tag != null)) ? it.Tag.ToString() : "10", 10);
        }

        private void PaintNoise()
        {
            string s;
            string key;
            int n;
            DateTime now;
            switch ((ChkNoise == null) || (ChkNoise.IsChecked != true) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            now = DateTime.Now;
            n = (Hub.State.Monitor.TimeStamps == null) ? 0 : Hub.State.Monitor.TimeStamps.Count;
            key = ((CmbNoise == null) ? "" : (CmbNoise.Text ?? ""))
                + "|" + NoiseSrcKey()
                + "|" + NoiseFsKey();
            switch ((now < NextNoise) && (n == NoiseSeen) && (key == NoiseKey) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    NextNoise = now.AddSeconds(1);
                    NoiseSeen = n;
                    NoiseKey = key;
                    break;
            }
            s = NoiseText();
            switch (LblNoise == null ? 1 : 0)
            {
                case 0:
                    LblNoise.Text = s;
                    break;
                default:
                    break;
            }
        }

        private void ChkNoise_Changed(object sender, RoutedEventArgs e)
        {
            Visibility v;
            v = (ChkNoise.IsChecked == true) ? Visibility.Visible : Visibility.Collapsed;
            ShowNoiseFs();
            switch (v == Visibility.Visible ? 1 : 0)
            {
                case 1:
                    FillNoiseSrc();
                    break;
                default:
                    break;
            }
            ShowNoiseBox();
            switch (LblNoise == null ? 1 : 0)
            {
                case 0:
                    LblNoise.Text = "";
                    break;
                default:
                    break;
            }
            NextNoise = DateTime.MinValue;
            PaintNoise();
            PaintLod();
            PaintNoiseBtn();
        }

        private void ShowNoiseBox()
        {
            int on;
            on = (((ChkNoise != null) && (ChkNoise.IsChecked == true))
                || !string.IsNullOrEmpty(LodText)) ? 1 : 0;
            switch (BoxNoise == null ? 1 : 0)
            {
                case 0:
                    BoxNoise.Visibility = (on == 1) ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
        }

        private void PaintLod()
        {
            string s;
            s = LodText ?? "";
            switch (LblLod == null ? 1 : 0)
            {
                case 0:
                    LblLod.Text = s;
                    break;
                default:
                    break;
            }
            switch (LblLodSet == null ? 1 : 0)
            {
                case 0:
                    LblLodSet.Text = string.IsNullOrEmpty(s) ? "未测基线" : s;
                    break;
                default:
                    break;
            }
            ShowNoiseBox();
        }

        private void PaintNoiseBtn()
        {
            switch ((BtnNoise == null) || (ChkNoise == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    BtnNoise.Style = (ChkNoise.IsChecked == true)
                        ? (Style)FindResource("PrimaryBtn")
                        : (Style)FindResource("NeutralBtn");
                    break;
            }
        }

        private void BtnNoiseZero_Click(object sender, RoutedEventArgs e)
        {
            double x;
            double y;
            switch (TakeNoiseAmp(out x, out y) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            Hub.Cfg.NoiseZeroRef = y;
            Hub.Cfg.NoiseZeroSig = x;
            SaveAppCfg();
            ShowNoiseFs();
            NextNoise = DateTime.MinValue;
            PaintNoise();
            Tip("已记零气幅值  参考 " + y.ToString("0.0", CultureInfo.InvariantCulture)
                + "  测量 " + x.ToString("0.0", CultureInfo.InvariantCulture));
            Log("噪声零气幅值 参考=" + y.ToString("0.0", CultureInfo.InvariantCulture)
                + " 测量=" + x.ToString("0.0", CultureInfo.InvariantCulture));
        }

        private void BtnNoiseSpan_Click(object sender, RoutedEventArgs e)
        {
            double x;
            double y;
            double gas;
            gas = ParseDouble((TxtNoiseFsGas == null) ? "" : TxtNoiseFsGas.Text, 0);
            switch (gas > 0.05 ? 1 : 0)
            {
                case 0:
                    Tip("请先填满度标气 ppm");
                    return;
                default:
                    break;
            }
            switch ((Hub.Cfg == null) || (Hub.Cfg.NoiseZeroSig <= 1.0) ? 1 : 0)
            {
                case 1:
                    Tip("请先通氮气记零气幅值");
                    return;
                default:
                    break;
            }
            switch (TakeNoiseAmp(out x, out y) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch ((Hub.Cfg.NoiseZeroSig - x) > 1.0 ? 1 : 0)
            {
                case 0:
                    Tip("满度测量幅值应低于零气测量幅值，请确认已通满量程气");
                    return;
                default:
                    break;
            }
            Hub.Cfg.NoiseSpanSig = x;
            Hub.Cfg.NoiseSpanGas = gas;
            SaveAppCfg();
            ShowNoiseFs();
            NextNoise = DateTime.MinValue;
            PaintNoise();
            Tip("已记满度幅值  测量 " + x.ToString("0.0", CultureInfo.InvariantCulture)
                + "  标气 " + gas.ToString("0.###", CultureInfo.InvariantCulture) + " ppm");
            Log("噪声满度幅值 测量=" + x.ToString("0.0", CultureInfo.InvariantCulture)
                + " 标气=" + gas.ToString("0.###", CultureInfo.InvariantCulture) + " ppm");
        }

        private void BtnLodBase_Click(object sender, RoutedEventArgs e)
        {
            string why;
            double mean;
            double sigma;
            double tSpan;
            double sec;
            int n;
            why = "";
            mean = double.NaN;
            sigma = double.NaN;
            tSpan = double.NaN;
            sec = 0;
            n = 0;
            switch (LodMeasure(LodSrcName(), out n, out sec, out mean, out sigma, out tSpan, out why) ? 1 : 0)
            {
                case 0:
                    LodText = "测量下限  " + LodSrcName() + "  " + why;
                    break;
                default:
                    LodText = LodResultText(LodSrcName(), n, sec, mean, sigma, tSpan);
                    break;
            }
            PaintLod();
            Tip(LodText.Replace("\n", "  "));
            Hub.Hub_RecOp("噪声", "测基线", CurTab());
        }

        private string LodSrcName()
        {
            string s;
            s = "浓度";
            switch ((CmbLodSrc == null) || (CmbLodSrc.SelectedIndex != 1) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    s = "C";
                    break;
            }
            return s;
        }

        private bool LodMeasure(string src, out int n, out double sec, out double mean, out double sigma,
            out double tSpan, out string why)
        {
            DateTime[] ts;
            double[] conc;
            double[] temp;
            int ok;
            n = 0;
            sec = 0;
            mean = double.NaN;
            sigma = double.NaN;
            tSpan = double.NaN;
            why = "";
            ok = 0;
            switch (LodCopy(src, out ts, out conc, out temp) ? 1 : 0)
            {
                case 0:
                    why = (src == "C") ? "C 点数不足，请先抓零点" : "点数不足";
                    return false;
                default:
                    break;
            }
            switch (LodWindow(ts, conc, temp, out n, out sec, out mean, out sigma, out tSpan) ? 1 : 0)
            {
                case 0:
                    why = (src == "C") ? "C 点数不足，请先抓零点" : "点数不足";
                    break;
                default:
                    switch ((tSpan > LodTempSpan) ? 1 : 0)
                    {
                        case 1:
                            why = "温度未稳  变化 "
                                + tSpan.ToString("0.00", CultureInfo.InvariantCulture)
                                + " ℃，需不超过 "
                                + LodTempSpan.ToString("0.00", CultureInfo.InvariantCulture) + " ℃";
                            break;
                        default:
                            ok = 1;
                            break;
                    }
                    break;
            }
            return ok == 1;
        }

        private bool LodCopy(string src, out DateTime[] ts, out double[] conc, out double[] temp)
        {
            t_MonitorBuf m;
            RingBuffer<double> xs;
            int i;
            int n;
            ts = null;
            conc = null;
            temp = null;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = (m.TimeStamps == null) ? 0 : m.TimeStamps.Count;
                xs = m.Concentration;
                switch (src == "C" ? 1 : 0)
                {
                    case 1:
                        xs = (m.ChEn && m.ChToFa) ? m.CStar : m.FaC;
                        break;
                    default:
                        break;
                }
                switch ((n < 1) || (xs == null) || (m.Temperature == null)
                    || (xs.Count != n) || (m.Temperature.Count != n) ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        break;
                }
                ts = new DateTime[n];
                conc = new double[n];
                temp = new double[n];
                for (i = 0; i < n; i++)
                {
                    ts[i] = m.TimeStamps[i];
                    conc[i] = xs[i];
                    temp[i] = m.Temperature[i];
                }
            }
            return true;
        }

        private bool LodWindow(DateTime[] ts, double[] conc, double[] temp,
            out int n, out double sec, out double mean, out double sigma, out double tSpan)
        {
            int i;
            int i0;
            int used;
            double sum;
            double sum2;
            double tMin;
            double tMax;
            double v;
            DateTime cut;
            n = 0;
            sec = 0;
            mean = double.NaN;
            sigma = double.NaN;
            tSpan = double.NaN;
            switch ((ts == null) || (ts.Length < LodMinN) ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    break;
            }
            cut = ts[ts.Length - 1].AddSeconds(-LodWinSec);
            i0 = 0;
            for (i = 0; i < ts.Length; i++)
            {
                switch ((ts[i] >= cut) ? 1 : 0)
                {
                    case 1:
                        i0 = i;
                        i = ts.Length;
                        break;
                    default:
                        break;
                }
            }
            sum = 0;
            sum2 = 0;
            used = 0;
            tMin = double.PositiveInfinity;
            tMax = double.NegativeInfinity;
            for (i = i0; i < ts.Length; i++)
            {
                v = conc[i];
                switch ((!double.IsNaN(v) && !double.IsInfinity(v)) ? 1 : 0)
                {
                    case 1:
                        sum = sum + v;
                        sum2 = sum2 + (v * v);
                        used = used + 1;
                        break;
                    default:
                        break;
                }
                switch ((!double.IsNaN(temp[i]) && !double.IsInfinity(temp[i])) ? 1 : 0)
                {
                    case 1:
                        tMin = (temp[i] < tMin) ? temp[i] : tMin;
                        tMax = (temp[i] > tMax) ? temp[i] : tMax;
                        break;
                    default:
                        break;
                }
            }
            n = used;
            sec = (ts[ts.Length - 1] - ts[i0]).TotalSeconds;
            switch ((used < LodMinN) || (sec < LodMinSpanSec) || double.IsInfinity(tMin) ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    break;
            }
            mean = sum / used;
            sigma = Math.Sqrt(Math.Max(0.0, (sum2 - (sum * sum / used)) / (used - 1)));
            tSpan = tMax - tMin;
            return true;
        }

        private static string LodResultText(string src, int n, double sec, double mean, double sigma, double tSpan)
        {
            string st;
            st = (Math.Abs(mean) > LodZeroMean) ? "基线未回零" : "已算出";
            return "测量下限  " + src + "  " + st
                + "\n点数 " + n.ToString(CultureInfo.InvariantCulture)
                + "  时长 " + sec.ToString("0", CultureInfo.InvariantCulture) + " s"
                + "  温度变化 " + tSpan.ToString("0.00", CultureInfo.InvariantCulture) + " ℃"
                + "\n均值 " + mean.ToString("0.00", CultureInfo.InvariantCulture) + " ppm"
                + "  σ " + sigma.ToString("0.00", CultureInfo.InvariantCulture) + " ppm"
                + "\n检出限 3σ  " + (3.0 * sigma).ToString("0.00", CultureInfo.InvariantCulture) + " ppm"
                + "\n测量下限 10σ  " + (10.0 * sigma).ToString("0.00", CultureInfo.InvariantCulture) + " ppm";
        }

        private bool TakeNoiseAmp(out double x, out double y)
        {
            t_MonitorBuf m;
            DateTime cut;
            double sec;
            int i;
            int n;
            int used;
            double[] xa;
            double[] ya;
            x = double.NaN;
            y = double.NaN;
            switch ((Hub.Monitor == null) || !Hub.Monitor.Mon_IsRunning ? 1 : 0)
            {
                case 1:
                    Tip("请先开始监控");
                    return false;
                default:
                    break;
            }
            sec = ParseDouble((TxtFaFitSec == null) ? "" : TxtFaFitSec.Text, 10);
            sec = (sec < 2.0) ? 2.0 : sec;
            sec = (sec > 60.0) ? 60.0 : sec;
            m = Hub.State.Monitor;
            cut = DateTime.Now.AddSeconds(-sec);
            lock (Hub.State.DataLock)
            {
                n = (m.TimeStamps == null) ? 0 : m.TimeStamps.Count;
                xa = new double[n];
                ya = new double[n];
                used = 0;
                for (i = 0; i < n; i++)
                {
                    switch (m.TimeStamps[i] < cut ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            xa[used] = ((m.Pa1 != null) && (i < m.Pa1.Count)) ? m.Pa1[i] : double.NaN;
                            ya[used] = ((m.Pa0 != null) && (i < m.Pa0.Count)) ? m.Pa0[i] : double.NaN;
                            used++;
                            break;
                    }
                }
            }
            x = NoiseMed(xa, used);
            y = NoiseMed(ya, used);
            switch ((double.IsNaN(x) || double.IsNaN(y) || (x <= 1.0) || (y <= 1.0)) ? 1 : 0)
            {
                case 1:
                    Tip("平均窗内没有有效的参考、测量幅值");
                    return false;
                default:
                    return true;
            }
        }

        private static double NoiseMed(double[] a, int n)
        {
            double[] b;
            int i;
            int m;
            switch ((a == null) || (n < 1) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            b = new double[n];
            m = 0;
            for (i = 0; i < n; i++)
            {
                switch (double.IsNaN(a[i]) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        b[m] = a[i];
                        m++;
                        break;
                }
            }
            switch (m < 1 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            Array.Sort(b, 0, m);
            switch ((m % 2) == 1 ? 1 : 0)
            {
                case 1:
                    return b[m / 2];
                default:
                    return 0.5 * (b[m / 2 - 1] + b[m / 2]);
            }
        }

        private void FillNoiseFs(t_AppConfig cfg)
        {
            switch ((cfg != null) && (TxtNoiseFsGas != null) ? 1 : 0)
            {
                case 1:
                    TxtNoiseFsGas.Text = ((cfg.NoiseSpanGas > 0.05) ? cfg.NoiseSpanGas
                        : ((cfg.FaCalGas > 0.05) ? cfg.FaCalGas : 50)).ToString("0.###", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            ShowNoiseFs();
        }

        private void ShowNoiseFs()
        {
            string s;
            switch (LblNoiseFs == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            s = "噪声满量程：";
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseZeroRef > 1.0) && (Hub.Cfg.NoiseZeroSig > 1.0) ? 1 : 0)
            {
                case 1:
                    s = s + "零气 参考 " + Hub.Cfg.NoiseZeroRef.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  测量 " + Hub.Cfg.NoiseZeroSig.ToString("0.0", CultureInfo.InvariantCulture);
                    break;
                default:
                    s = s + "未记零气幅值";
                    break;
            }
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseSpanSig > 1.0) && (Hub.Cfg.NoiseSpanGas > 0.05) ? 1 : 0)
            {
                case 1:
                    s = s + "    满度 测量 " + Hub.Cfg.NoiseSpanSig.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  " + Hub.Cfg.NoiseSpanGas.ToString("0.###", CultureInfo.InvariantCulture) + " ppm"
                        + "  光学跨度 " + (Hub.Cfg.NoiseZeroSig - Hub.Cfg.NoiseSpanSig).ToString("0.0", CultureInfo.InvariantCulture);
                    break;
                default:
                    s = s + "    未记满度幅值";
                    break;
            }
            LblNoiseFs.Text = s;
        }

        private void CmbNoise_Changed(object sender, SelectionChangedEventArgs e)
        {
            NextNoise = DateTime.MinValue;
            PaintNoise();
        }

        private void CmbNoiseSrc_Sel(object sender, SelectionChangedEventArgs e)
        {
            switch (NoiseSrcMute)
            {
                case 1:
                    return;
                default:
                    break;
            }
            SyncNoiseSrcText();
        }

        private void CmbNoiseSrc_DropDownClosed(object sender, EventArgs e)
        {
            SyncNoiseSrcText();
            NextNoise = DateTime.MinValue;
            PaintNoise();
        }

        private void NoiseSrcBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            CheckBox box;
            int on;
            switch (NoiseSrcMute)
            {
                case 1:
                    return;
                default:
                    break;
            }
            box = sender as CheckBox;
            switch (box == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            on = (box.IsChecked == true) ? 0 : 1;
            box.IsChecked = on == 1;
            e.Handled = true;
        }

        private void NoiseSrcBox_Changed(object sender, RoutedEventArgs e)
        {
            CheckBox box;
            string name;
            switch (NoiseSrcMute)
            {
                case 1:
                    return;
                default:
                    break;
            }
            box = sender as CheckBox;
            switch (box == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            name = (box.Content == null) ? "" : box.Content.ToString();
            switch (name == "全部" ? 1 : 0)
            {
                case 1:
                    SetNoiseSrcAll((box.IsChecked == true) ? 1 : 0);
                    break;
                default:
                    SyncNoiseSrcAllBox();
                    break;
            }
            TakeNoiseSrcPick();
            SyncNoiseSrcText();
            NextNoise = DateTime.MinValue;
            PaintNoise();
        }

        private void CmbNoise_LostFocus(object sender, RoutedEventArgs e)
        {
            NextNoise = DateTime.MinValue;
            PaintNoise();
        }

        private void CmbNoise_Key(object sender, System.Windows.Input.KeyEventArgs e)
        {
            switch (e.Key == System.Windows.Input.Key.Enter ? 1 : 0)
            {
                case 1:
                    NextNoise = DateTime.MinValue;
                    PaintNoise();
                    break;
                default:
                    break;
            }
        }

        private string NoiseText()
        {
            string[] names;
            string s;
            int i;
            names = NoiseSrcNames();
            switch (names.Length < 1 ? 1 : 0)
            {
                case 1:
                    return (SpNoiseSrc != null) && (SpNoiseSrc.Children.Count > 0) ? "未选读数" : "";
                default:
                    break;
            }
            s = "";
            for (i = 0; i < names.Length; i++)
            {
                switch (i > 0 ? 1 : 0)
                {
                    case 1:
                        s = s + "\n";
                        break;
                    default:
                        break;
                }
                s = s + NoiseOne(names[i]);
            }
            return s;
        }

        private string NoiseOne(string name)
        {
            double[] b;
            double p0;
            double p1;
            double lo;
            double hi;
            int n;
            string pct;
            string fmt;
            switch (string.IsNullOrEmpty(name) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    break;
            }
            b = NoiseSorted(name, out fmt);
            n = (b == null) ? 0 : b.Length;
            switch (n < 2 ? 1 : 0)
            {
                case 1:
                    return name + "  点数不足";
                default:
                    break;
            }
            NoiseSpan(out pct, out p0, out p1);
            lo = NoiseAt(b, p0);
            hi = NoiseAt(b, p1);
            return name + "  " + pct + "  " + lo.ToString(fmt, CultureInfo.InvariantCulture)
                + " ~ " + hi.ToString(fmt, CultureInfo.InvariantCulture)
                + "  宽 " + (hi - lo).ToString(fmt, CultureInfo.InvariantCulture)
                + NoiseRelText(name, b, hi - lo);
        }

        private string NoiseRelText(string name, double[] b, double width)
        {
            double mid;
            double rel;
            double fs;
            string s;
            mid = b[b.Length / 2];
            s = "";
            switch ((Math.Abs(mid) >= NoiseRelMin(name)) ? 1 : 0)
            {
                case 1:
                    rel = width / Math.Abs(mid) * 100.0;
                    s = "  相对 " + rel.ToString("0.00", CultureInfo.InvariantCulture) + "%";
                    break;
                default:
                    break;
            }
            fs = NoiseFs(name, mid);
            switch ((fs > 1.0e-9) ? 1 : 0)
            {
                case 1:
                    s = s + "  " + (width / fs * 100.0).ToString("0.00", CultureInfo.InvariantCulture) + "%FS";
                    break;
                default:
                    switch (NoiseNeedFs(name) ? 1 : 0)
                    {
                        case 1:
                            s = s + "  满度未定";
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return s;
        }

        private static double NoiseRelMin(string name)
        {
            switch (name)
            {
                case "浓度":
                case "修正":
                case "滤波":
                case "C":
                    return 0.5;
                case "FA":
                case "FA₀":
                case "固件FA":
                case "固件FA₀":
                    return 0.001;
                default:
                    return 1.0;
            }
        }

        private bool NoiseNeedFs(string name)
        {
            switch (name)
            {
                case "浓度":
                case "修正":
                case "滤波":
                case "C":
                case "参考":
                case "测量":
                    return true;
                default:
                    return false;
            }
        }

        private double NoiseFs(string name, double mid)
        {
            double fs;
            double sig0;
            double sigFs;
            double ref0;
            fs = double.NaN;
            switch (name)
            {
                case "浓度":
                case "修正":
                case "滤波":
                case "C":
                    fs = NoiseConcFs();
                    break;
                case "参考":
                    ref0 = NoiseRef0(mid);
                    fs = ref0;
                    break;
                case "测量":
                    sig0 = NoiseSig0();
                    sigFs = NoiseSigFs();
                    switch ((!double.IsNaN(sig0) && !double.IsNaN(sigFs) && ((sig0 - sigFs) > 1.0)) ? 1 : 0)
                    {
                        case 1:
                            fs = sig0 - sigFs;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return fs;
        }

        private double NoiseConcFs()
        {
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseSpanGas > 0.05) ? 1 : 0)
            {
                case 1:
                    return Hub.Cfg.NoiseSpanGas;
                default:
                    return double.NaN;
            }
        }

        private double NoiseRef0(double mid)
        {
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseZeroRef > 1.0) ? 1 : 0)
            {
                case 1:
                    return Hub.Cfg.NoiseZeroRef;
                default:
                    return double.NaN;
            }
        }

        private double NoiseSig0()
        {
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseZeroSig > 1.0) ? 1 : 0)
            {
                case 1:
                    return Hub.Cfg.NoiseZeroSig;
                default:
                    return double.NaN;
            }
        }

        private double NoiseSigFs()
        {
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseSpanSig > 1.0) ? 1 : 0)
            {
                case 1:
                    return Hub.Cfg.NoiseSpanSig;
                default:
                    return double.NaN;
            }
        }

        private string NoiseFsKey()
        {
            double x0;
            double y0;
            double xFs;
            x0 = NoiseSig0();
            y0 = NoiseRef0(double.NaN);
            xFs = NoiseSigFs();
            return NoiseConcFs().ToString("G7", CultureInfo.InvariantCulture)
                + "," + (double.IsNaN(y0) ? "" : y0.ToString("G7", CultureInfo.InvariantCulture))
                + "," + (double.IsNaN(x0) ? "" : x0.ToString("G7", CultureInfo.InvariantCulture))
                + "," + (double.IsNaN(xFs) ? "" : xFs.ToString("G7", CultureInfo.InvariantCulture));
        }

        private string NoiseSrcKey()
        {
            return string.Join(",", NoiseSrcNames());
        }

        private string[] NoiseSrcNames()
        {
            string[] names;
            int i;
            int n;
            n = NoiseSrcPick.Count;
            names = new string[n];
            for (i = 0; i < n; i++)
            {
                names[i] = NoiseSrcPick[i];
            }
            return names;
        }

        private CheckBox MakeNoiseSrcBox(string name, int on)
        {
            CheckBox box;
            box = new CheckBox();
            box.Content = name;
            box.IsChecked = on == 1;
            box.Margin = new Thickness(0, 0, 0, 4);
            box.Checked += NoiseSrcBox_Changed;
            box.Unchecked += NoiseSrcBox_Changed;
            return box;
        }

        private int NoiseSrcHas(string name)
        {
            int i;
            for (i = 0; i < NoiseSrcPick.Count; i++)
            {
                switch (NoiseSrcPick[i] == name ? 1 : 0)
                {
                    case 1:
                        return 1;
                    default:
                        break;
                }
            }
            return 0;
        }

        private void TakeNoiseSrcPick()
        {
            CheckBox box;
            string name;
            int i;
            NoiseSrcPick.Clear();
            switch (SpNoiseSrc == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            for (i = 0; i < SpNoiseSrc.Children.Count; i++)
            {
                box = SpNoiseSrc.Children[i] as CheckBox;
                switch ((box == null) || (box.IsChecked != true) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        name = (box.Content == null) ? "" : box.Content.ToString();
                        switch ((string.IsNullOrEmpty(name) || (name == "全部")) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                NoiseSrcPick.Add(name);
                                break;
                        }
                        break;
                }
            }
        }

        private void SetNoiseSrcAll(int on)
        {
            CheckBox box;
            int i;
            switch (SpNoiseSrc == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            NoiseSrcMute = 1;
            for (i = 0; i < SpNoiseSrc.Children.Count; i++)
            {
                box = SpNoiseSrc.Children[i] as CheckBox;
                switch (box == null ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        box.IsChecked = on == 1;
                        break;
                }
            }
            NoiseSrcMute = 0;
        }

        private void SyncNoiseSrcAllBox()
        {
            CheckBox box;
            CheckBox all;
            int i;
            int n;
            int hit;
            switch ((SpNoiseSrc == null) || (SpNoiseSrc.Children.Count < 1) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            all = SpNoiseSrc.Children[0] as CheckBox;
            switch ((all == null) || (((all.Content == null) ? "" : all.Content.ToString()) != "全部") ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            n = 0;
            hit = 0;
            for (i = 1; i < SpNoiseSrc.Children.Count; i++)
            {
                box = SpNoiseSrc.Children[i] as CheckBox;
                switch (box == null ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        n = n + 1;
                        switch (box.IsChecked == true ? 1 : 0)
                        {
                            case 1:
                                hit = hit + 1;
                                break;
                            default:
                                break;
                        }
                        break;
                }
            }
            NoiseSrcMute = 1;
            all.IsChecked = (n > 0) && (hit == n);
            NoiseSrcMute = 0;
        }

        private void SyncNoiseSrcText()
        {
            switch (SpNoiseSrc == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    return;
            }
        }

        /* 噪声设置只收趋势栏上已勾选的读数，可勾多项同时看噪声。 */
        private void FillNoiseSrc()
        {
            string[] names;
            string[] keep;
            CheckBox[] boxes;
            int i;
            int n;
            switch ((SpNoiseSrc == null) || (ChkReadConc == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            names = new string[]
            {
                "浓度", "固件FA", "固件FA₀", "修正", "段位", "PTC", "温度",
                "滤波", "参考", "测量", "FA", "FA₀", "C"
            };
            boxes = new CheckBox[]
            {
                ChkReadConc, ChkReadFwFa, ChkReadFwFa0, ChkReadCorr, ChkReadSeg, ChkReadPtc, ChkReadTemp,
                ChkReadFlt, ChkReadY, ChkReadX, ChkReadFa, ChkReadFa0, ChkReadC
            };
            keep = NoiseSrcNames();
            NoiseSrcPick.Clear();
            n = 0;
            for (i = 0; i < names.Length; i++)
            {
                switch ((boxes[i] != null) && (boxes[i].IsChecked == true) ? 1 : 0)
                {
                    case 1:
                        n = n + 1;
                        switch (NoiseSrcKeep(keep, names[i]) ? 1 : 0)
                        {
                            case 1:
                                NoiseSrcPick.Add(names[i]);
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            switch ((NoiseSrcPick.Count < 1) && (n > 0) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < names.Length; i++)
                    {
                        switch ((boxes[i] != null) && (boxes[i].IsChecked == true) && (NoiseSrcPick.Count < 1) ? 1 : 0)
                        {
                            case 1:
                                NoiseSrcPick.Add(names[i]);
                                break;
                            default:
                                break;
                        }
                    }
                    break;
                default:
                    break;
            }
            NoiseSrcMute = 1;
            SpNoiseSrc.Children.Clear();
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    SpNoiseSrc.Children.Add(MakeNoiseSrcBox("全部", (NoiseSrcPick.Count == n) ? 1 : 0));
                    for (i = 0; i < names.Length; i++)
                    {
                        switch ((boxes[i] != null) && (boxes[i].IsChecked == true) ? 1 : 0)
                        {
                            case 1:
                                SpNoiseSrc.Children.Add(MakeNoiseSrcBox(names[i], NoiseSrcHas(names[i])));
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
            SyncNoiseSrcText();
            NoiseSrcMute = 0;
            NextNoise = DateTime.MinValue;
            PaintNoise();
        }

        private static bool NoiseSrcKeep(string[] keep, string name)
        {
            int i;
            switch (keep == null ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    break;
            }
            for (i = 0; i < keep.Length; i++)
            {
                switch (keep[i] == name ? 1 : 0)
                {
                    case 1:
                        return true;
                    default:
                        break;
                }
            }
            return false;
        }

        private double[] NoiseSorted(string name, out string fmt)
        {
            t_MonitorBuf m;
            double[] raw;
            fmt = "0.00";
            raw = null;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                switch (name)
                {
                    case "浓度":
                        raw = CopyRing(m.Concentration);
                        break;
                    case "修正":
                        raw = CopyRing(m.CorrectedConc);
                        break;
                    case "温度":
                        raw = CopyRing(m.Temperature);
                        break;
                    case "PTC":
                        raw = CopyRing(m.PtcRaw);
                        fmt = "0";
                        break;
                    case "参考":
                        raw = CopyRing(m.Pa0);
                        fmt = "0.0";
                        break;
                    case "测量":
                        raw = CopyRing(m.Pa1);
                        fmt = "0.0";
                        break;
                    case "FA":
                        raw = CopyRing((m.ChEn && m.ChToFa) ? m.FaStar : m.Fa);
                        fmt = "0.000000";
                        break;
                    case "FA₀":
                        raw = CopyFa0(m);
                        fmt = "0.000000";
                        break;
                    case "C":
                        raw = CopyRing((m.ChEn && m.ChToFa) ? m.CStar : m.FaC);
                        break;
                    case "滤波":
                        raw = CopyFilter();
                        break;
                    case "固件FA":
                        raw = CopyRing(m.FwFa);
                        fmt = "0.000000";
                        break;
                    case "固件FA₀":
                        raw = CopyRing(m.FwFa0);
                        fmt = "0.000000";
                        break;
                    case "段位":
                        raw = CopyRing(m.SegSide);
                        fmt = "0";
                        break;
                    default:
                        break;
                }
            }
            return SortFinite(raw);
        }

        private static double[] CopyRing(RingBuffer<double> xs)
        {
            double[] b;
            int i;
            switch ((xs == null) || (xs.Count < 1) ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            b = new double[xs.Count];
            for (i = 0; i < xs.Count; i++)
            {
                b[i] = xs[i];
            }
            return b;
        }

        private double[] CopyFilter()
        {
            t_FilterBuf f;
            double[] b;
            int i;
            int n;
            f = Hub.State.Filter;
            switch ((f == null) || (f.TimeStamps == null) ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            n = f.TimeStamps.Count;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            b = new double[n];
            for (i = 0; i < n; i++)
            {
                b[i] = PickFltAt(i);
            }
            return b;
        }

        private static double[] CopyFa0(t_MonitorBuf m)
        {
            RingBuffer<double> fa;
            double[] b;
            double t;
            int i;
            int n;
            switch (m == null ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            fa = (m.ChEn && m.ChToFa) ? m.FaStar : m.Fa;
            switch ((fa == null) || (m.Temperature == null) ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            n = fa.Count;
            n = (m.Temperature.Count < n) ? m.Temperature.Count : n;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            b = new double[n];
            for (i = 0; i < n; i++)
            {
                t = m.Temperature[i];
                switch (m.FaQuadOn ? 1 : 0)
                {
                    case 1:
                        b[i] = MonitorService.FaQuadSolve(fa[i], t, m.FaQuadT0,
                            m.FaQuadA0, m.FaQuadA1, m.FaQuadA2, m.FaQuadBt0, m.FaQuadBt1);
                        break;
                    default:
                        b[i] = fa[i];
                        break;
                }
            }
            return b;
        }

        private static double[] SortFinite(double[] raw)
        {
            double[] b;
            int i;
            int k;
            switch ((raw == null) || (raw.Length < 2) ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            b = new double[raw.Length];
            k = 0;
            for (i = 0; i < raw.Length; i++)
            {
                switch (double.IsNaN(raw[i]) ? 1 : 0)
                {
                    case 0:
                        b[k] = raw[i];
                        k++;
                        break;
                    default:
                        break;
                }
            }
            switch (k < 2 ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    Array.Resize(ref b, k);
                    Array.Sort(b);
                    return b;
            }
        }

        private void NoiseSpan(out string pct, out double p0, out double p1)
        {
            string t;
            double p;
            double tail;
            t = (CmbNoise == null) ? "90" : (CmbNoise.Text ?? "");
            t = t.Replace("%", "").Trim();
            switch (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out p) ? 1 : 0)
            {
                case 0:
                    switch (double.TryParse(t, NumberStyles.Float, CultureInfo.CurrentCulture, out p) ? 1 : 0)
                    {
                        case 0:
                            p = 90;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            p = (p < 0) ? 0 : p;
            p = (p > 100) ? 100 : p;
            tail = (100.0 - p) / 200.0;
            pct = p.ToString("0.##", CultureInfo.InvariantCulture) + "%";
            p0 = tail;
            p1 = 1.0 - tail;
        }

        private static double NoiseAt(double[] b, double p)
        {
            int i;
            i = (int)Math.Round((b.Length - 1) * p);
            i = (i < 0) ? 0 : i;
            i = (i >= b.Length) ? (b.Length - 1) : i;
            return b[i];
        }

        private static void AppendNoise(StringBuilder sb, double[] b, double pct)
        {
            double tail;
            double lo;
            double hi;
            tail = (100.0 - pct) / 200.0;
            lo = NoiseAt(b, tail);
            hi = NoiseAt(b, 1.0 - tail);
            sb.Append(pct.ToString("0.##", CultureInfo.InvariantCulture)).Append("%  ");
            sb.Append(lo.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(hi.ToString("0.00", CultureInfo.InvariantCulture)).Append("  宽 ");
            sb.Append((hi - lo).ToString("0.00", CultureInfo.InvariantCulture)).Append("\r\n");
        }

        private static int SameNoise(string pct, double v)
        {
            double p;
            string t;
            t = (pct ?? "").Replace("%", "").Trim();
            switch (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out p) ? 1 : 0)
            {
                case 0:
                    return 0;
                default:
                    return (Math.Abs(p - v) < 0.001) ? 1 : 0;
            }
        }

        private static int IsListedNoise(string pct)
        {
            switch ((SameNoise(pct, 100) == 1) || (SameNoise(pct, 99) == 1) || (SameNoise(pct, 98) == 1)
                || (SameNoise(pct, 97) == 1) || (SameNoise(pct, 95) == 1) || (SameNoise(pct, 90) == 1) ? 1 : 0)
            {
                case 1:
                    return 1;
                default:
                    return 0;
            }
        }

        private void BtnSaveChart_Click(object sender, RoutedEventArgs e)
        {
            string dir;
            string stem;
            string png;
            string txt;
            StringBuilder sb;
            double p0;
            double p1;
            double chosen;
            string pct;
            int adr;
            switch ((PlotTrend == null) || (TrendLive == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            NoiseSpan(out pct, out p0, out p1);
            chosen = double.Parse(pct.Replace("%", ""), CultureInfo.InvariantCulture);
            adr = ProbeAdr();
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", adr.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            stem = adr.ToString(CultureInfo.InvariantCulture) + "-图表-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            png = Path.Combine(dir, stem + ".png");
            txt = Path.Combine(dir, stem + ".txt");
            try
            {
                PlotTrend.Plot.SavePng(png, 1400, 800);
                sb = new StringBuilder();
                sb.Append("来源 直连  地址 ").Append(adr.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                WriteChartNote(sb, chosen);
                sb.Append("图 ").Append(png).Append("\r\n");
                File.WriteAllText(txt, sb.ToString(), Encoding.UTF8);
                Tip("已保存图表 " + png);
            }
            catch (Exception ex)
            {
                Tip("保存图表失败: " + ex.Message);
            }
        }

        private int ProbeAdr()
        {
            return ProbeAdrOf(Hub.Cfg, Hub.Proto.SlaveId);
        }

        public static int ProbeAdrOf(t_AppConfig cfg, int protoSlave)
        {
            int a;
            a = ((cfg != null) && (cfg.Comm != null)) ? cfg.Comm.SlaveId : 0;
            a = (a > 0) ? a : protoSlave;
            a = (a > 0) ? a : 248;
            return a;
        }

        private void BtnSaveData_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "sf6.csv" };
            StringBuilder sb;
            t_MonitorBuf m;
            int i;
            int n;
            double fv;
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    sb = new StringBuilder();
                    m = Hub.State.Monitor;
                    sb.AppendLine("# ConcK=" + Hub.Proto.ConcK.ToString("G5", CultureInfo.InvariantCulture)
                        + " TempK=" + Hub.Proto.TempK.ToString("G5", CultureInfo.InvariantCulture)
                        + " T0=" + Corr.RefT.ToString("F2", CultureInfo.InvariantCulture)
                        + " 温补=" + (Corr.En ? CorrName(Corr.Mode) : "关")
                        + (Corr.LlEn
                            ? (" 滞后τz=" + Corr.LlTauZ.ToString("0.###") + "s τp=" + Corr.LlTauP.ToString("0.###") + "s")
                            : "")
                        + " 上位机滤波=" + HostFltName()
                        + " 0065=" + ((Hub.State.Probe.FiltMode == 1) ? "滤波" : "原始")
                        + " FLAGS=0x" + Hub.State.Probe.Flag.ToString("X4")
                        + " " + Hub.State.Probe.Text
                        + " 通道温补=" + (m.ChEn ? (CorrName(m.ChMode)
                            + " T0=" + m.ChT0.ToString("F2", CultureInfo.InvariantCulture)
                            + " Y0=" + m.Pa0Y0.ToString("F1", CultureInfo.InvariantCulture)
                            + " X0=" + m.Pa1X0.ToString("F1", CultureInfo.InvariantCulture))
                            : "关"));
                    sb.AppendLine("时间" + RecCsvHead());
                    n = m.TimeStamps.Count;
                    for (i = 0; i < n; i++)
                    {
                        fv = PickFltAt(i);
                        sb.Append(m.TimeStamps[i].ToString("yyyy-MM-dd HH:mm:ss.fff"));
                        CsvOpt(sb, RecOn(ChkRecConc), RecDbl(m.Concentration, i, n, "0.00"));
                        CsvOpt(sb, RecOn(ChkRecTemp), RecDbl(m.Temperature, i, n, "0.00"));
                        CsvOpt(sb, RecOn(ChkRecCorr), RecDbl(m.CorrectedConc, i, n, "0.00"));
                        CsvOpt(sb, RecOn(ChkRecConcRaw), RecShort(m.ConcRaw, i, n));
                        CsvOpt(sb, RecOn(ChkRecTempRaw), RecShort(m.TempRaw, i, n));
                        CsvOpt(sb, RecOn(ChkRecFlt),
                            double.IsNaN(fv) ? "" : fv.ToString("0.00", CultureInfo.InvariantCulture));
                        CsvOpt(sb, RecOn(ChkRecPtc), RecDbl(m.PtcRaw, i, n, "0"));
                        CsvOpt(sb, RecOn(ChkRecPa0), RecDbl(m.Pa0, i, n, "0"));
                        CsvOpt(sb, RecOn(ChkRecPa1), RecDbl(m.Pa1, i, n, "0"));
                        CsvOpt(sb, RecOn(ChkRecRatio), RecDbl(m.Ratio, i, n, "G7"));
                        CsvOpt(sb, RecOn(ChkRecFa), RecDbl(m.Fa, i, n, "G7"));
                        CsvOpt(sb, RecOn(ChkRecFaC), RecDbl(m.FaC, i, n, "0.00"));
                        CsvOpt(sb, RecOn(ChkRecA1), RecCustom(0, i, n));
                        CsvOpt(sb, RecOn(ChkRecA2), RecCustom(1, i, n));
                        CsvOpt(sb, RecOn(ChkRecA3), RecCustom(2, i, n));
                        CsvOpt(sb, RecOn(ChkRecA4), RecCustom(3, i, n));
                        CsvOpt(sb, RecOn(ChkRecPa0Hat), RecDbl(m.Pa0Hat, i, n, "0.0"));
                        CsvOpt(sb, RecOn(ChkRecPa1Hat), RecDbl(m.Pa1Hat, i, n, "0.0"));
                        CsvOpt(sb, RecOn(ChkRecPa0Star), RecDbl(m.Pa0Star, i, n, "0.0"));
                        CsvOpt(sb, RecOn(ChkRecPa1Star), RecDbl(m.Pa1Star, i, n, "0.0"));
                        CsvOpt(sb, RecOn(ChkRecRatioStar), RecDbl(m.RatioStar, i, n, "G7"));
                        CsvOpt(sb, RecOn(ChkRecFaStar), RecDbl(m.FaStar, i, n, "G7"));
                        CsvOpt(sb, RecOn(ChkRecCStar), RecDbl(m.CStar, i, n, "0.00"));
                        sb.AppendLine();
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    break;
                default:
                    break;
            }
        }

        private static string CsvNum(RingBuffer<double> xs, int i, string fmt)
        {
            string s;
            s = "";
            switch ((xs != null) && (i >= 0) && (i < xs.Count) ? 1 : 0)
            {
                case 1:
                    s = xs[i].ToString(fmt, CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string CsvShort(RingBuffer<short> xs, int i)
        {
            string s;
            s = "";
            switch ((xs != null) && (i >= 0) && (i < xs.Count) ? 1 : 0)
            {
                case 1:
                    s = xs[i].ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string CorrName(int m)
        {
            string s;
            switch (m)
            {
                case TempCorr.ModeLin:
                    s = "一阶";
                    break;
                case TempCorr.ModeQuad:
                    s = "二阶";
                    break;
                case TempCorr.ModeRat:
                    s = "比例";
                    break;
                default:
                    s = "未知";
                    break;
            }
            return s;
        }

        private string HostFltName()
        {
            StringBuilder sb;
            sb = new StringBuilder();
            switch (EnMed ? 1 : 0)
            {
                case 1:
                    sb.Append("中值一阶");
                    break;
                default:
                    break;
            }
            switch (EnKal ? 1 : 0)
            {
                case 1:
                    sb.Append((sb.Length > 0) ? "+卡尔曼" : "卡尔曼");
                    break;
                default:
                    break;
            }
            switch (EnMk ? 1 : 0)
            {
                case 1:
                    sb.Append((sb.Length > 0) ? "+MK" : "MK");
                    break;
                default:
                    break;
            }
            switch (EnStd ? 1 : 0)
            {
                case 1:
                    sb.Append((sb.Length > 0) ? "+718标准" : "718标准");
                    break;
                default:
                    break;
            }
            return (sb.Length > 0) ? sb.ToString() : "关";
        }

        private void BtnOpenLog_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo { FileName = Hub.Sess.Log_Dir, UseShellExecute = true });
        }

        private void BtnAskLog_Click(object sender, RoutedEventArgs e)
        {
            StartAiAsk("请根据会话记录分析近期操作与浓度变化。", 1);
        }

        private void Log(string msg)
        {
            t_LogLn ln;
            ln = new t_LogLn();
            ln.T = DateTime.Now;
            ln.S = ln.T.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + (msg ?? "");
            lock (LogLock)
            {
                LogLines.Add(ln);
                TrimLogLocked();
            }
            ScheduleLogFlush();
        }

        private void ScheduleLogFlush()
        {
            lock (LogLock)
            {
                switch (LogFlushOn == 1 ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        LogFlushOn = 1;
                        break;
                }
            }
            try
            {
                Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(FlushLog));
            }
            catch
            {
                lock (LogLock)
                {
                    LogFlushOn = 0;
                }
            }
        }

        private void TrimLogLocked()
        {
            int keep;
            DateTime cut;
            keep = LogKeepMin;
            switch (keep > 0 ? 1 : 0)
            {
                case 1:
                    cut = DateTime.Now.AddMinutes(-keep);
                    while ((LogHead < LogLines.Count) && (LogLines[LogHead].T < cut))
                    {
                        LogHead++;
                    }
                    break;
                default:
                    break;
            }
            while ((LogLines.Count - LogHead) > LogMaxLines)
            {
                LogHead++;
            }
            switch (LogHead > 2000 ? 1 : 0)
            {
                case 1:
                    LogLines.RemoveRange(0, LogHead);
                    switch (LogShown < 0 ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            LogShown = LogShown - LogHead;
                            LogShown = (LogShown < 0) ? 0 : LogShown;
                            break;
                    }
                    LogHead = 0;
                    break;
                default:
                    break;
            }
        }

        private string JoinLog(int from, int to)
        {
            StringBuilder sb;
            int i;
            sb = new StringBuilder();
            from = (from < LogHead) ? LogHead : from;
            to = (to > LogLines.Count) ? LogLines.Count : to;
            for (i = from; i < to; i++)
            {
                sb.Append(LogLines[i].S);
                sb.Append("\r\n");
            }
            return sb.ToString();
        }

        private bool LogNearEnd()
        {
            ScrollViewer sv;
            sv = FindLogScroll(TxtLog);
            switch (sv == null ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    return (sv.VerticalOffset + sv.ViewportHeight) >= (sv.ExtentHeight - 24.0);
            }
        }

        private static ScrollViewer FindLogScroll(DependencyObject root)
        {
            int i;
            int n;
            ScrollViewer hit;
            switch (root == null ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            switch (root is ScrollViewer ? 1 : 0)
            {
                case 1:
                    return (ScrollViewer)root;
                default:
                    break;
            }
            n = VisualTreeHelper.GetChildrenCount(root);
            for (i = 0; i < n; i++)
            {
                hit = FindLogScroll(VisualTreeHelper.GetChild(root, i));
                switch (hit != null ? 1 : 0)
                {
                    case 1:
                        return hit;
                    default:
                        break;
                }
            }
            return null;
        }

        private void FlushLog()
        {
            string chunk;
            int mode;
            int more;
            chunk = "";
            mode = 0;
            lock (LogLock)
            {
                LogFlushOn = 0;
                TrimLogLocked();
                switch (CurTab() == "通信日志" ? 1 : 0)
                {
                    case 0:
                        LogShown = -1;
                        return;
                    default:
                        break;
                }
                switch ((LogShown < 0) || (LogShown < LogHead) ? 1 : 0)
                {
                    case 1:
                        chunk = JoinLog(LogHead, LogLines.Count);
                        LogShown = LogLines.Count;
                        mode = 1;
                        break;
                    default:
                        switch (LogShown < LogLines.Count ? 1 : 0)
                        {
                            case 1:
                                chunk = JoinLog(LogShown, LogLines.Count);
                                LogShown = LogLines.Count;
                                mode = 2;
                                break;
                            default:
                                return;
                        }
                        break;
                }
            }
            switch (mode)
            {
                case 1:
                    TxtLog.Text = chunk;
                    break;
                default:
                    TxtLog.AppendText(chunk);
                    break;
            }
            switch (LogNearEnd() ? 1 : 0)
            {
                case 1:
                    TxtLog.ScrollToEnd();
                    break;
                default:
                    break;
            }
            lock (LogLock)
            {
                more = ((LogShown >= 0) && (LogShown < LogLines.Count)) ? 1 : 0;
            }
            switch (more)
            {
                case 1:
                    ScheduleLogFlush();
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region 多模式 / 配置

        private void ChkMulti_Changed(object sender, RoutedEventArgs e)
        {
            if (!Ready || (Hub.Monitor == null))
            {
                return;
            }
            Hub.State.IsMultiMode = ChkMultiMode.IsChecked == true;
            if (Hub.State.IsMultiMode)
            {
                WantSingle = false;
                Hub.Monitor.Mon_Stop();
                if (Hub.Proto.IsConnected)
                {
                    Hub.Proto.Disconnect();
                    Hub.Ports.ReleaseOwner(t_PortOwner.Single);
                    SetConnUi(false);
                }
            }
            SaveAppCfg();
            RefreshStatus();
        }

        private void LoadAppCfg()
        {
            t_CommCfg c = Hub.Cfg.Comm;
            if (c == null) { return; }
            SelectCmb(CmbBaud, c.Baud);
            SelectCmb(CmbParity, c.Parity);
            SelectCmb(CmbDataBits, c.DataBits);
            SelectCmb(CmbStopBits, c.StopBits);
            TxtSlave.Text = c.SlaveId.ToString(CultureInfo.InvariantCulture);
            TxtInterval.Text = c.IntervalMs.ToString(CultureInfo.InvariantCulture);
            TxtConcK.Text = ((c.ConcK > 0) ? c.ConcK : 0.01).ToString("G5", CultureInfo.InvariantCulture);
            TxtTempK.Text = ((c.TempK > 0) ? c.TempK : 0.1).ToString("G5", CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(c.Port)) { CmbPort.Text = c.Port; }
            ChkMultiMode.IsChecked = Hub.Cfg.MultiMode;
            WorkMode = Hub.Cfg.WorkMode;
            CmbCorrMode.SelectedIndex = ClampIdx(Hub.Cfg.CorrMode, 2);
            CmbT0Src.SelectedIndex = ClampIdx(Hub.Cfg.CorrSrc, 2);
            LoadCorrK(Hub.Cfg);
            Corr.Mode = ClampIdx(Hub.Cfg.CorrMode, 2);
            Corr.K1 = Corr.K1s[Corr.Mode];
            Corr.K2 = Corr.K2s[Corr.Mode];
            ChkTempCorr.IsChecked = Hub.Cfg.CorrOn;
            ChkCorrLl.IsChecked = Hub.Cfg.CorrLlOn;
            TxtLlTz.Text = ((Hub.Cfg.CorrLlTauZ > 0) ? Hub.Cfg.CorrLlTauZ : 5.0)
                .ToString("0.###", CultureInfo.InvariantCulture);
            TxtLlTp.Text = ((Hub.Cfg.CorrLlTauP > 0) ? Hub.Cfg.CorrLlTauP : 2.0)
                .ToString("0.###", CultureInfo.InvariantCulture);
            Corr.LlEn = Hub.Cfg.CorrLlOn;
            Corr.LlTauZ = ParseDouble(TxtLlTz.Text, 5.0);
            Corr.LlTauP = ParseDouble(TxtLlTp.Text, 2.0);
            CorrLl.TauZSec = Corr.LlTauZ;
            CorrLl.TauPSec = Corr.LlTauP;
            TxtRefT.IsReadOnly = (Hub.Cfg.CorrSrc != TempCorr.SrcHand);
            FillCorrHist();
            FillFaFitHist();
            FillChFitHist();
            FillFaZeroHist();
            LoadRecCols(Hub.Cfg);
            LoadChartUi(Hub.Cfg);
            PickLogKeep((Hub.Cfg.LogKeepMin < 0) ? 10 : Hub.Cfg.LogKeepMin);
            Hub.Filter.Flt_Init(TakeFltPar());
        }

        private void SaveAppCfg()
        {
            if (Hub.Cfg.Comm == null) { Hub.Cfg.Comm = new t_CommCfg(); }
            Hub.Cfg.Comm.Port = CmbPort.Text ?? "";
            Hub.Cfg.Comm.Baud = CmbBaud.Text;
            Hub.Cfg.Comm.Parity = CmbParity.Text;
            Hub.Cfg.Comm.DataBits = CmbDataBits.Text;
            Hub.Cfg.Comm.StopBits = CmbStopBits.Text;
            Hub.Cfg.Comm.SlaveId = ParseInt(TxtSlave.Text, 248);
            Hub.Cfg.Comm.IntervalMs = ParseInt(TxtInterval.Text, 500);
            Hub.Cfg.Comm.ConcK = ParseDouble(TxtConcK.Text, 0.01);
            Hub.Cfg.Comm.TempK = ParseDouble(TxtTempK.Text, 0.1);
            Hub.Cfg.MultiMode = ChkMultiMode.IsChecked == true;
            Hub.Cfg.WorkMode = WorkMode;
            Hub.Cfg.ShowTabRel = TabRelOn();
            Hub.Cfg.ShowTabSig = TabSigOn();
            Hub.Cfg.LogKeepMin = LogKeepMin;
            Hub.Cfg.CorrMode = ClampIdx(CmbCorrMode.SelectedIndex, 2);
            Hub.Cfg.CorrSrc = ClampIdx(CmbT0Src.SelectedIndex, 2);
            Hub.Cfg.CorrK1 = ParseDouble(TxtCoeff.Text, -0.3);
            Hub.Cfg.CorrK2 = ParseDouble(TxtCoeff2.Text, 0);
            Hub.Cfg.CorrK1s = (double[])Corr.K1s.Clone();
            Hub.Cfg.CorrK2s = (double[])Corr.K2s.Clone();
            Hub.Cfg.CorrOn = ChkTempCorr.IsChecked == true;
            Hub.Cfg.CorrLlOn = ChkCorrLl.IsChecked == true;
            Hub.Cfg.CorrLlTauZ = ParseDouble(TxtLlTz.Text, 5.0);
            Hub.Cfg.CorrLlTauP = ParseDouble(TxtLlTp.Text, 2.0);
            SaveRecCols(Hub.Cfg);
            SaveChartUi(Hub.Cfg);
            if (Hub.Cfg.Host == null) { Hub.Cfg.Host = new t_HostCfg(); }
            Hub.Cfg.Host.DeepSeekKey = TxtAiKey.Password ?? "";
            Hub.Cfg.Host.AiReason = ChkAiReason.IsChecked == true;
            Hub.Cfg.Host.AiAllPage = ChkAiAll.IsChecked == true;
            Hub.Cfg.Host.AiAutoAlm = ChkAiAlm.IsChecked == true;
            Hub.Cfg.Host.AiUrl = AiUrlText();
            Hub.Cfg.Host.AiModel = AiModelText();
            Hub.Cfg.Host.AiSeeChart = (ChkAiChart != null) && (ChkAiChart.IsChecked == true);
            switch (TecPage != null ? 1 : 0)
            {
                case 1:
                    TecPage.Tec_Save(Hub.Cfg);
                    break;
                default:
                    break;
            }
            Hub.Store.App_Save(Hub.Cfg);
        }

        private void LoadCorrK(t_AppConfig cfg)
        {
            int i;
            int m;
            i = 0;
            switch ((cfg.CorrK1s != null) && (cfg.CorrK1s.Length >= 3) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < 3; i++)
                    {
                        Corr.K1s[i] = cfg.CorrK1s[i];
                    }
                    break;
                default:
                    Corr.K1s[0] = cfg.CorrK1;
                    Corr.K1s[1] = cfg.CorrK1;
                    Corr.K1s[2] = cfg.CorrK1;
                    break;
            }
            switch ((cfg.CorrK2s != null) && (cfg.CorrK2s.Length >= 3) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < 3; i++)
                    {
                        Corr.K2s[i] = cfg.CorrK2s[i];
                    }
                    break;
                default:
                    Corr.K2s[0] = cfg.CorrK2;
                    Corr.K2s[1] = cfg.CorrK2;
                    Corr.K2s[2] = cfg.CorrK2;
                    break;
            }
            m = ClampIdx(cfg.CorrMode, 2);
            PullModeK(m);
        }

        private void LoadAiCfg()
        {
            t_HostCfg h = Hub.Cfg.Host;
            if (h == null) { return; }
            TxtAiKey.Password = h.DeepSeekKey ?? "";
            ChkAiReason.IsChecked = h.AiReason;
            ChkAiAll.IsChecked = h.AiAllPage;
            ChkAiAlm.IsChecked = h.AiAutoAlm;
            switch (TxtAiUrl != null ? 1 : 0)
            {
                case 1:
                    TxtAiUrl.Text = string.IsNullOrWhiteSpace(h.AiUrl)
                        ? DeepSeekClient.DefaultUrl : h.AiUrl;
                    break;
                default:
                    break;
            }
            switch (CmbAiModel != null ? 1 : 0)
            {
                case 1:
                    CmbAiModel.Text = string.IsNullOrWhiteSpace(h.AiModel)
                        ? DeepSeekClient.ModelFlash : h.AiModel;
                    break;
                default:
                    break;
            }
            switch (ChkAiChart != null ? 1 : 0)
            {
                case 1:
                    ChkAiChart.IsChecked = h.AiSeeChart;
                    break;
                default:
                    break;
            }
        }

        private string AiUrlText()
        {
            string s;
            s = (TxtAiUrl != null) ? (TxtAiUrl.Text ?? "").Trim() : "";
            return (s.Length > 0) ? s : DeepSeekClient.DefaultUrl;
        }

        private string AiModelText()
        {
            string s;
            s = (CmbAiModel != null) ? (CmbAiModel.Text ?? "").Trim() : "";
            switch (s.Length > 0 ? 1 : 0)
            {
                case 1:
                    return s;
                default:
                    return ((ChkAiReason != null) && (ChkAiReason.IsChecked == true))
                        ? DeepSeekClient.ModelPro : DeepSeekClient.ModelFlash;
            }
        }

        private static void SelectCmb(ComboBox box, string v)
        {
            if ((box != null) && !string.IsNullOrEmpty(v) && box.Items.Contains(v)) { box.SelectedItem = v; }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            switch (Ready ? 1 : 0)
            {
                case 1:
                    SaveAppCfg();
                    Hub.Monitor.Mon_Stop();
                    Hub.Sensors.Sns_DisconnectAll();
                    if (Host != null) { Host.Host_Stop(); }
                    if (HostCon != null) { HostCon.Con_Stop(); }
                    if (TecPage != null) { TecPage.Tec_Disconnect(); }
                    Hub.Proto.Disconnect();
                    Hub.Sess.Log_Flush();
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region AI

        private void BtnAi_Click(object sender, RoutedEventArgs e)
        {
            StartAiAsk(TxtAiQ.Text, ChkAiAll.IsChecked == true ? 1 : 0);
        }

        private void BtnSelf_Click(object sender, RoutedEventArgs e)
        {
            string note;
            note = "";
            switch ((Hub.Proto.IsConnected) && ProbeUiOn() ? 1 : 0)
            {
                case 1:
                    note = ReadFlagNow() + " | " + ReadRegsNow();
                    try
                    {
                        ReadConc();
                        ReadTemp();
                    }
                    catch
                    {
                    }
                    break;
                default:
                    break;
            }
            TxtAiQ.Text = "现场自检";
            StartAiAsk("请做现场自检：先逐条表态【机器结论】（同意/反驳/数据不足），再按优先级给出处理步骤。"
                + ((note.Length > 0) ? (" 刚读：" + note) : " 当前未连单机探头，只根据缓存判断。"), 1);
        }

        private void BtnLocal_Click(object sender, RoutedEventArgs e)
        {
            t_DiagIn d;
            RefreshAiBoard();
            d = MakeDiag();
            SetAiAns(AiBoost.Qual_Line(Ai.LastQual) + "\r\n\r\n"
                + (Ai.LastTwin ?? "") + "\r\n\r\n"
                + AiDiag.Diag_Pack(d));
            FillNext(d);
            Ai.Acts.Clear();
            LblAi.Text = "本机结论（未问云端）";
        }

        private void BtnAiBoard_Click(object sender, RoutedEventArgs e)
        {
            RefreshAiBoard();
            LblAi.Text = "态势已刷新";
        }

        private void BtnAiTask_Click(object sender, RoutedEventArgs e)
        {
            Button b;
            string[] tips;
            int i;
            b = sender as Button;
            tips = AiBoost.Task_Tips();
            i = 0;
            switch (b != null ? 1 : 0)
            {
                case 1:
                    int.TryParse((b.Tag as string) ?? "0", out i);
                    break;
                default:
                    break;
            }
            i = (i < 0) ? 0 : i;
            i = (i >= tips.Length) ? 0 : i;
            TxtAiQ.Text = tips[i];
            StartAiAsk(tips[i], 1);
        }

        private void BtnAiRep_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            string body;
            RefreshAiBoard();
            body = AiBoost.Rep_Build(
                ProbeSn(),
                Ai.LastQual,
                Ai.LastTwin,
                CalSnap(),
                TecSnap(),
                AiDiag.Diag_Verdict(MakeDiag()),
                Hub.Alarms.Alm_Ctx(12),
                Hub.Sess.Log_Ctx(20, 24));
            dlg = new SaveFileDialog
            {
                Filter = "TXT|*.txt",
                FileName = "SF6现场报告_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".txt"
            };
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 1:
                    File.WriteAllText(dlg.FileName, body, Encoding.UTF8);
                    LblAi.Text = "报告已保存";
                    Tip("已保存: " + dlg.FileName);
                    break;
                default:
                    break;
            }
        }

        private void BtnAiMem_Click(object sender, RoutedEventArgs e)
        {
            t_ProbeMemItem it;
            t_MonitorBuf m;
            RefreshAiBoard();
            m = Hub.State.Monitor;
            it = new t_ProbeMemItem();
            it.Sn = ProbeSn();
            it.Note = ClipText(GetAiAnsPlain().Replace("\r", " ").Replace("\n", " "), 120);
            it.Qual = (Ai.LastQual != null) ? Ai.LastQual.Title : "";
            it.Twin = ClipText(Ai.LastTwin ?? "", 160);
            it.FaA = m.FaFitA;
            it.FaB = m.FaFitB;
            it.FaC = m.FaK0;
            it.FaRmse = AiBoost.Twin_FaRmse(m);
            AiBoost.Mem_Push(AppDomain.CurrentDomain.BaseDirectory, it);
            LblAi.Text = "已记入探头记忆 SN=" + (string.IsNullOrEmpty(it.Sn) ? "?" : it.Sn);
            Tip(LblAi.Text);
        }

        private void BtnQ_Click(object sender, RoutedEventArgs e)
        {
            Button b = sender as Button;
            string q = (b != null) ? (b.Tag as string) : "";
            TxtAiQ.Text = q;
            StartAiAsk(q, 0);
        }

        private void BtnSaveKey_Click(object sender, RoutedEventArgs e)
        {
            SaveAppCfg();
            LblAi.Text = "Key已保存";
        }

        private void BtnMark_Click(object sender, RoutedEventArgs e)
        {
            Ai.Mark = BuildAiCtx(0);
            Ai.MarkAt = DateTime.Now;
            LblAi.Text = "已记下 " + Ai.MarkAt.ToString("HH:mm:ss");
        }

        private void BtnCmp_Click(object sender, RoutedEventArgs e)
        {
            StartAiAsk("对比记下的快照与当前数据，指出变化。", 2);
        }

        private void BtnExpAi_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "ai.txt" };
            if (dlg.ShowDialog() == true)
            {
                File.WriteAllText(dlg.FileName, GetAiAnsPlain(), Encoding.UTF8);
            }
        }

        private void BtnClrAi_Click(object sender, RoutedEventArgs e)
        {
            Ai.Hist.Clear();
            Ai.Acts.Clear();
            PnlAiNext.Children.Clear();
            SetAiAns("对话已清空。");
        }

        private void BtnAiDo_Click(object sender, RoutedEventArgs e)
        {
            if ((Ai.Acts == null) || (Ai.Acts.Count == 0))
            {
                MessageBox.Show("没有可执行的建议。");
                return;
            }
            if (MessageBox.Show("确认按下列建议操作设备？\r\n\r\n" + AiAct.Act_Sum(Ai.Acts),
                "执行AI建议", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }
            StringBuilder sb = new StringBuilder();
            int i;
            for (i = 0; i < Ai.Acts.Count; i++)
            {
                string one = ExecAiAct(Ai.Acts[i]);
                sb.AppendLine(one);
                Log("[AI执行] " + one);
            }
            Hub.Hub_RecOp("AI执行", ClipText(sb.ToString(), 160), CurTab());
            SetAiAns("已执行：\r\n" + sb);
            Ai.Acts.Clear();
        }

        private async void StartAiAsk(string q, int mode)
        {
            switch (Ai.Busy ? 1 : 0)
            {
                case 1:
                    LblAi.Text = "正在提问…";
                    break;
                default:
                    Ai.Busy = true;
                    LblAi.Text = "提问中…";
                    try
                    {
                        await RunAiAsk(q, mode);
                    }
                    catch (Exception ex)
                    {
                        Tip("问AI失败: " + ex.Message);
                        SetAiAns(ex.Message);
                    }
                    Ai.Busy = false;
                    break;
            }
        }

        private async Task RunAiAsk(string q, int mode)
        {
            t_DiagIn d;
            t_AiAsk ask;
            List<t_AiTurn> extra;
            List<t_AiAct> pend;
            t_AiRsp rsp;
            int round;
            int stop;
            int fail;
            int i;
            string note;
            string ans;

            d = MakeDiag();
            SetAiAns("");
            PutAi(AiDiag.Diag_Verdict(d) + "\r\n\r\n");
            FillNext(d);
            extra = new List<t_AiTurn>();
            extra.Add(new t_AiTurn { Role = "user", Text = BuildAiCtx(mode) + "\n用户问题：" + q });
            pend = new List<t_AiAct>();
            ask = new t_AiAsk
            {
                Key = TxtAiKey.Password,
                Ctx = "",
                Q = q,
                Reason = (ChkAiReason.IsChecked == true) || AiDiag.Diag_NeedReason(q),
                Mode = WorkMode,
                Hist = new List<t_AiTurn>(Ai.Hist),
                Url = AiUrlText(),
                Model = AiAskModel(),
                ImageB64 = AiChartB64()
            };
            stop = 0;
            fail = 0;
            ans = "";
            for (round = 0; round < 3; round++)
            {
                switch (stop)
                {
                    case 1:
                        break;
                    default:
                        rsp = await Task.Run(() => DeepSeekClient.Ds_Round(ask, extra, 1));
                        switch (rsp.Ok)
                        {
                            case 0:
                                PutAi("\r\n" + rsp.Err);
                                stop = 1;
                                fail = 1;
                                break;
                            default:
                                switch ((rsp.Calls != null) && (rsp.Calls.Count > 0) ? 1 : 0)
                                {
                                    case 0:
                                        ans = rsp.Text ?? "";
                                        stop = 1;
                                        break;
                                    default:
                                        extra.Add(new t_AiTurn { Role = "assistant", Text = rsp.Text ?? "", Calls = rsp.Calls });
                                        for (i = 0; i < rsp.Calls.Count; i++)
                                        {
                                            note = RunAiTool(rsp.Calls[i], pend);
                                            PutAi("\r\n【工具】" + rsp.Calls[i].Name + " → " + note + "\r\n");
                                            extra.Add(new t_AiTurn
                                            {
                                                Role = "tool",
                                                ToolId = rsp.Calls[i].Id,
                                                Text = note
                                            });
                                        }
                                        break;
                                }
                                break;
                        }
                        break;
                }
            }
            switch (fail)
            {
                case 0:
                    PutAi("\r\n—— 云端分析 ——\r\n");
                    rsp = await Task.Run(() => DeepSeekClient.Ds_Stream(ask, extra, s =>
                    {
                        Dispatcher.Invoke(new Action(() => PutAi(s)));
                    }));
                    ans = (rsp.Ok == 1) ? rsp.Text : ((ans.Length > 0) ? ans : rsp.Err);
                    switch (string.IsNullOrWhiteSpace(Ai.AnsRaw) || Ai.AnsRaw.StartsWith("提问中") ? 1 : 0)
                    {
                        case 1:
                            SetAiAns(ans ?? "");
                            break;
                        default:
                            switch ((rsp.Ok == 0) && !string.IsNullOrEmpty(rsp.Err) ? 1 : 0)
                            {
                                case 1:
                                    PutAi("\r\n" + rsp.Err);
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    break;
                default:
                    ans = Ai.AnsRaw ?? "";
                    break;
            }
            Ai.Hist.Add(new t_AiTurn { Role = "user", Text = q });
            Ai.Hist.Add(new t_AiTurn { Role = "assistant", Text = ans ?? "" });
            Ai.Acts = AiAct.Act_Parse(ans ?? "");
            MergeActs(pend);
            RefreshAiBoard();
            FillNext(MakeDiag());
            LblAi.Text = (Ai.Acts.Count > 0) ? ("建议 " + Ai.Acts.Count + " 条，点「执行建议」") : "完成";
            PaintAiAns();
        }

        private void SetAiAns(string raw)
        {
            Ai.AnsRaw = raw ?? "";
            PaintAiAns();
        }

        private void PutAi(string s)
        {
            switch ((s != null) && (s.Length > 0) ? 1 : 0)
            {
                case 1:
                    switch ((Ai.AnsRaw ?? "").StartsWith("提问中") ? 1 : 0)
                    {
                        case 1:
                            Ai.AnsRaw = "";
                            break;
                        default:
                            break;
                    }
                    Ai.AnsRaw = (Ai.AnsRaw ?? "") + s;
                    PaintAiAns();
                    break;
                default:
                    break;
            }
        }

        private void PaintAiAns()
        {
            switch (RtfAiA != null ? 1 : 0)
            {
                case 1:
                    AiMdUi.Fill(RtfAiA.Document, Ai.AnsRaw ?? "");
                    RtfAiA.ScrollToEnd();
                    break;
                default:
                    break;
            }
        }

        private string GetAiAnsPlain()
        {
            return AiMd.Md_ToPlain(Ai.AnsRaw ?? "");
        }

        private string RunAiTool(t_AiCall c, List<t_AiAct> pend)
        {
            t_AiAct a;
            string r;
            a = AiAct.Act_FromTool((c != null) ? c.Name : "", (c != null) ? c.Args : "{}");
            r = "未执行";
            switch (AiAct.Act_IsRead(a.Op) ? 1 : 0)
            {
                case 1:
                    r = ExecAiAct(a);
                    break;
                default:
                    pend.Add(a);
                    r = "已登记，待点「执行建议」: " + a.Title;
                    break;
            }
            return r;
        }

        private void MergeActs(List<t_AiAct> pend)
        {
            int i;
            switch ((pend != null) && (pend.Count > 0) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < pend.Count; i++)
                    {
                        Ai.Acts.Add(pend[i]);
                    }
                    break;
                default:
                    break;
            }
        }

        private void OnAiAlarm(t_AlarmEvt e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                string key;
                t_AiQual q;
                switch (((ChkAiAlm.IsChecked == true) && (e != null) && (e.Kind == "超限")) ? 1 : 0)
                {
                    case 1:
                        key = (e.Src ?? "") + "|" + e.Limit.ToString("0.0", CultureInfo.InvariantCulture);
                        switch (((Ai.AlmAskKey == key) && ((DateTime.Now - Ai.AlmAskAt).TotalSeconds < 120)) ? 1 : 0)
                        {
                            case 1:
                                LblAi.Text = "告警已合并（冷却中）";
                                break;
                            default:
                                RefreshAiBoard();
                                q = Ai.LastQual;
                                switch ((q != null) && (q.Level == 0) ? 1 : 0)
                                {
                                    case 1:
                                        LblAi.Text = "告警但合格灯绿：本机暂不追问云端";
                                        break;
                                    default:
                                        Ai.AlmAskAt = DateTime.Now;
                                        Ai.AlmAskKey = key;
                                        StartAiAsk("告警超限 src=" + e.Src
                                            + " 值=" + e.Value.ToString("0.00", CultureInfo.InvariantCulture)
                                            + " 阈=" + e.Limit.ToString("0.00", CultureInfo.InvariantCulture)
                                            + "。请引用合格灯与残差判断真泄漏还是干扰。"
                                            + " 本机：" + ((q != null) ? q.Title : "") + "；建议=" + ((q != null) ? q.Redo : ""), 1);
                                        break;
                                }
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }));
        }

        private string BuildAiCtx(int mode)
        {
            StringBuilder sb = new StringBuilder();
            t_AiQual q;
            RefreshAiBoard();
            q = Ai.LastQual;
            sb.Append(AiDiag.Diag_Pack(MakeDiag()));
            sb.AppendLine(AiBoost.Qual_Line(q));
            sb.AppendLine(Ai.LastTwin ?? "");
            sb.AppendLine("【向导】" + CalSnap());
            sb.AppendLine("【TEC】" + TecSnap());
            sb.Append(FitSnap());
            sb.AppendLine(NoiseSnap());
            sb.AppendLine(FaSnap());
            sb.AppendLine(CoefSnap());
            sb.AppendLine(FacSnap());
            sb.Append(AiBoost.Mem_Ctx(AppDomain.CurrentDomain.BaseDirectory, ProbeSn(), 5));
            switch (mode)
            {
                case 2:
                    sb.AppendLine("【记下的快照】 " + ((Ai.MarkAt == DateTime.MinValue) ? "尚无" : Ai.MarkAt.ToString("HH:mm:ss")));
                    sb.AppendLine(string.IsNullOrEmpty(Ai.Mark) ? "请先点「记下此刻」。" : Ai.Mark);
                    sb.AppendLine("【当前】");
                    sb.Append(PageCtx(ChkAiAll.IsChecked == true ? "" : CurTab()));
                    break;
                case 1:
                    sb.Append(PageCtx(""));
                    break;
                default:
                    sb.AppendLine("当前页=" + CurTab());
                    sb.Append(PageCtx(CurTab()));
                    break;
            }
            sb.Append(Hub.Sess.Log_Ctx(24, 30));
            sb.AppendLine(AiAct.Act_Hint());
            return sb.ToString();
        }

        private t_DiagIn MakeDiag()
        {
            t_DiagIn x;
            x = new t_DiagIn();
            x.Conc = Hub.State.Monitor.Concentration.ToList();
            x.Temp = Hub.State.Monitor.Temperature.ToList();
            x.Corr = Hub.State.Monitor.CorrectedConc.ToList();
            x.Raw = Hub.State.Filter.Raw.ToList();
            x.Med = Hub.State.Filter.MedianExp.ToList();
            x.Kal = Hub.State.Filter.Kalman.ToList();
            x.Mk = Hub.State.Filter.MedianKalman.ToList();
            x.Std = Hub.State.Filter.Std718.ToList();
            x.Pipe = (Pipe != null) ? Pipe.Pv_Snap() : null;
            x.Alarm = AbnTh;
            x.ConcK = Hub.Proto.ConcK;
            x.TempK = Hub.Proto.TempK;
            x.T0 = Corr.RefT;
            x.CorrOn = Corr.En;
            x.CorrMode = Corr.Mode;
            x.Filt0065 = Hub.State.Probe.FiltMode;
            x.Flag = Hub.State.Probe.Flag;
            x.FlagText = Hub.State.Probe.Text;
            x.EnMed = EnMed;
            x.EnKal = EnKal;
            x.EnMk = EnMk;
            x.EnStd = EnStd;
            x.LastC = (Hub.State.Monitor.Concentration.Count > 0)
                ? Hub.State.Monitor.Concentration.Last() : double.NaN;
            x.LastT = (Hub.State.Monitor.Temperature.Count > 0)
                ? Hub.State.Monitor.Temperature.Last() : double.NaN;
            x.HasRaw = (Hub.State.Monitor.ConcRaw.Count > 0) ? 1 : 0;
            x.LastCr = Hub.State.Monitor.ConcRaw.Last();
            x.LastTr = Hub.State.Monitor.TempRaw.Last();
            x.K1 = Corr.K1;
            x.Conn = Hub.Proto.IsConnected ? 1 : 0;
            x.MonOn = Hub.Monitor.Mon_IsRunning ? 1 : 0;
            x.LinkText = LinkWatch.Lw_Text(Hub.SingleWatch);
            x.LinkPhase = (int)Hub.SingleWatch.Phase;
            x.FailCnt = Hub.SingleWatch.FailCnt;
            x.Tx = TxtFrame.Text ?? "";
            x.Rx = TxtRsp.Text ?? "";
            x.AlmText = Hub.Alarms.Alm_Ctx(8);
            FillDiagMode(x);
            FillDiagAlm(x);
            x.SigText = SigAnal.Sig_Line(LastSig.Ok == 1 ? LastSig : SigAnal.Sig_Pack(TakeSig()));
            x.NoiseText = NoiseSnap();
            x.FaText = FaSnap();
            x.CoefText = CoefSnap();
            x.FacText = FacSnap();
            x.WorkMode = WorkMode;
            x.NoiseZeroOk = ((Hub.Cfg != null) && (Hub.Cfg.NoiseZeroRef > 1.0) && (Hub.Cfg.NoiseZeroSig > 1.0)) ? 1 : 0;
            x.NoiseSpanOk = ((Hub.Cfg != null) && (Hub.Cfg.NoiseSpanSig > 1.0) && (Hub.Cfg.NoiseSpanGas > 0.05)) ? 1 : 0;
            x.CoefOk = CoefReady();
            return x;
        }

        private void FillDiagMode(t_DiagIn x)
        {
            switch (WorkMode)
            {
                case 2:
                    x.Conn = 1;
                    x.LinkPhase = (int)t_LinkPhase.Ok;
                    x.FailCnt = 0;
                    x.LinkText = "多传感器";
                    break;
                case 3:
                    x.Conn = ((Host != null) && Host.Host_IsConnected) ? 1 : 0;
                    x.MonOn = x.Conn;
                    x.LinkText = (Host != null) ? Host.Host_LinkText : "";
                    x.LinkPhase = (x.Conn == 1) ? (int)t_LinkPhase.Ok : (int)t_LinkPhase.Dropped;
                    x.FailCnt = (x.Conn == 1) ? 0 : 3;
                    break;
                default:
                    break;
            }
        }

        private void FillDiagAlm(t_DiagIn x)
        {
            List<t_AlarmEvt> al;
            al = Hub.Alarms.Alm_Snapshot();
            x.AlmHit = 0;
            switch (al.Count > 0 ? 1 : 0)
            {
                case 1:
                    x.AlmHit = (al[al.Count - 1].Kind == "超限") ? 1 : 0;
                    break;
                default:
                    break;
            }
        }

        private string PageCtx(string name)
        {
            StringBuilder sb = new StringBuilder();
            if (string.IsNullOrEmpty(name) || name == "通信设置" || name == "数据趋势")
            {
                sb.AppendLine("单机浓度=" + TxtConc.Text + " 温度=" + TxtTemp.Text + " 监控=" + Hub.Monitor.Mon_IsRunning);
                sb.AppendLine("ConcK=" + Hub.Proto.ConcK.ToString("G5", CultureInfo.InvariantCulture)
                    + " TempK=" + Hub.Proto.TempK.ToString("G5", CultureInfo.InvariantCulture)
                    + " T0=" + Corr.RefT.ToString("F2", CultureInfo.InvariantCulture)
                    + " 温补=" + (Corr.En ? CorrName(Corr.Mode) : "关")
                    + " 0065=" + ((Hub.State.Probe.FiltMode == 1) ? "滤波" : "原始")
                    + " FLAGS=0x" + Hub.State.Probe.Flag.ToString("X4") + " " + Hub.State.Probe.Text
                    + " 双滤波=" + (((EnMed || EnKal || EnMk || EnStd) && (Hub.State.Probe.FiltMode == 1)) ? "是" : "否"));
            }
            if (string.IsNullOrEmpty(name) || name == "标定向导")
            {
                sb.AppendLine("【向导】" + CalSnap());
            }
            if (string.IsNullOrEmpty(name) || name == "TEC温控")
            {
                sb.AppendLine("【TEC】" + TecSnap());
            }
            if (string.IsNullOrEmpty(name) || name == "浓度算法" || name.Contains("浓度"))
            {
                sb.Append(FitSnap());
            }
            if (string.IsNullOrEmpty(name) || name == "信号分析")
            {
                sb.AppendLine(SigAnal.Sig_Line(LastSig));
            }
            if ((Host != null) && (string.IsNullOrEmpty(name) || name == "718设备通信" || name == "718图表"))
            {
                sb.Append(Host.Host_Ctx());
            }
            if ((Pipe != null) && (string.IsNullOrEmpty(name) || name == "718数据链路"))
            {
                sb.Append(DeepSeekClient.Ds_Snap(Pipe.Pv_Snap()));
            }
            if (string.IsNullOrEmpty(name) || name == "多传感器")
            {
                sb.AppendLine(MultiSensorAnalytics.Anl_Compute(Hub.State.Sensors, "", 200).Summary);
            }
            return sb.ToString();
        }

        private void RefreshAiBoard()
        {
            t_DiagIn d;
            t_AiQual q;
            string twin;
            SolidColorBrush bar;
            SolidColorBrush bg;
            SolidColorBrush bd;
            SolidColorBrush fg;
            d = MakeDiag();
            twin = AiBoost.Twin_Pack(Hub.State.Monitor);
            q = AiBoost.Qual_Eval(d, Hub.State.Monitor, CalSnap(), TecSnap());
            Ai.LastQual = q;
            Ai.LastTwin = twin;
            switch (q.Level)
            {
                case 2:
                    bar = new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28));
                    bg = new SolidColorBrush(Color.FromRgb(0xFF, 0xEB, 0xEE));
                    bd = new SolidColorBrush(Color.FromRgb(0xEF, 0x9A, 0x9A));
                    fg = new SolidColorBrush(Color.FromRgb(0xB7, 0x1C, 0x1C));
                    break;
                case 1:
                    bar = new SolidColorBrush(Color.FromRgb(0xEF, 0x6C, 0x00));
                    bg = new SolidColorBrush(Color.FromRgb(0xFF, 0xF8, 0xF0));
                    bd = new SolidColorBrush(Color.FromRgb(0xF0, 0xC9, 0xA0));
                    fg = new SolidColorBrush(Color.FromRgb(0xBF, 0x36, 0x0C));
                    break;
                default:
                    bar = new SolidColorBrush(Color.FromRgb(0x2E, 0x7D, 0x32));
                    bg = new SolidColorBrush(Color.FromRgb(0xE8, 0xF5, 0xE9));
                    bd = new SolidColorBrush(Color.FromRgb(0xA5, 0xD6, 0xA7));
                    fg = new SolidColorBrush(Color.FromRgb(0x1B, 0x5E, 0x20));
                    break;
            }
            switch (LblAiLight != null ? 1 : 0)
            {
                case 1:
                    LblAiLight.Text = "合格灯 · " + q.Title;
                    LblAiLight.Foreground = fg;
                    LblAiTwin.Text = ClipText(q.Detail.Replace("\r\n", " · "), 180)
                        + (string.IsNullOrEmpty(q.Redo) ? "" : ("  →  " + q.Redo));
                    break;
                default:
                    break;
            }
            switch (BoxAiLight != null ? 1 : 0)
            {
                case 1:
                    BoxAiLight.Background = bg;
                    BoxAiLight.BorderBrush = bd;
                    BarAiLight.Background = bar;
                    break;
                default:
                    break;
            }
        }

        private string CalSnap()
        {
            return (CalPage != null) ? CalPage.Cal_Snap() : "向导未加载";
        }

        private string TecSnap()
        {
            return (TecPage != null) ? TecPage.Tec_Snap() : "TEC页未加载";
        }

        private string FitSnap()
        {
            StringBuilder sb;
            t_MonitorBuf m;
            double rmse;
            m = Hub.State.Monitor;
            rmse = AiBoost.Twin_FaRmse(m);
            sb = new StringBuilder();
            sb.AppendLine("【拟合】a=" + m.FaFitA.ToString("G5", CultureInfo.InvariantCulture)
                + " b=" + m.FaFitB.ToString("G5", CultureInfo.InvariantCulture)
                + " c=" + m.FaK0.ToString("G5", CultureInfo.InvariantCulture)
                + " R0=" + m.FaRZero.ToString("G6", CultureInfo.InvariantCulture)
                + " 采点=" + m.FaFitPts.Count.ToString(CultureInfo.InvariantCulture)
                + " RMSE=" + (double.IsNaN(rmse) ? "无" : rmse.ToString("G4", CultureInfo.InvariantCulture))
                + " 通道Y0=" + m.Pa0Y0.ToString("G5", CultureInfo.InvariantCulture)
                + " X0=" + m.Pa1X0.ToString("G5", CultureInfo.InvariantCulture)
                + " ChT0=" + m.ChT0.ToString("0.##", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private string NoiseSnap()
        {
            string s;
            s = "【噪声】";
            switch ((ChkNoise != null) && (ChkNoise.IsChecked == true) ? 1 : 0)
            {
                case 1:
                    s = s + ((LblNoise != null) ? (LblNoise.Text ?? "") : "");
                    s = s + "  " + ((LblNoiseFs != null) ? (LblNoiseFs.Text ?? "") : "");
                    break;
                default:
                    s = s + "未打开噪声显示";
                    break;
            }
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseZeroRef > 1.0) && (Hub.Cfg.NoiseZeroSig > 1.0) ? 1 : 0)
            {
                case 1:
                    s = s + "  已记零气幅值";
                    break;
                default:
                    s = s + "  未记零气幅值";
                    break;
            }
            switch ((Hub.Cfg != null) && (Hub.Cfg.NoiseSpanSig > 1.0) && (Hub.Cfg.NoiseSpanGas > 0.05) ? 1 : 0)
            {
                case 1:
                    s = s + "  已记满度幅值";
                    break;
                default:
                    s = s + "  未记满度幅值，%FS 未定";
                    break;
            }
            return s;
        }

        private string FaSnap()
        {
            return "【FA】参考=" + ((TxtRawY != null) ? TxtRawY.Text : "—")
                + " 测量=" + ((TxtRawX != null) ? TxtRawX.Text : "—")
                + " FA=" + ((TxtFa != null) ? TxtFa.Text : "—")
                + " C=" + ((TxtFaC != null) ? TxtFaC.Text : "—");
        }

        private string CoefSnap()
        {
            StringBuilder sb;
            t_MonitorBuf m;
            m = Hub.State.Monitor;
            sb = new StringBuilder();
            sb.Append("【浓度系数】模式=").Append(WorkMode.ToString(CultureInfo.InvariantCulture));
            sb.Append(" 006A=").Append(((CmbConcModel != null) ? CmbConcModel.SelectedIndex : -1)
                .ToString(CultureInfo.InvariantCulture));
            sb.Append(" 算法页模型=").Append(((CmbFaCmode != null) ? CmbFaCmode.SelectedIndex : -1)
                .ToString(CultureInfo.InvariantCulture));
            sb.Append(" 拟合 a/b/c=").Append(m.FaFitA.ToString("G5", CultureInfo.InvariantCulture))
                .Append("/").Append(m.FaFitB.ToString("G5", CultureInfo.InvariantCulture))
                .Append("/").Append(m.FaK0.ToString("G5", CultureInfo.InvariantCulture));
            sb.Append(" 指数 Span/b/c=").Append(((TxtFaPhysSpan != null) ? TxtFaPhysSpan.Text : ""))
                .Append("/").Append(((TxtFaPhysB != null) ? TxtFaPhysB.Text : ""))
                .Append("/").Append(((TxtFaPhysC != null) ? TxtFaPhysC.Text : ""));
            sb.Append(" 低段=").Append(((TxtSplitLoA != null) ? TxtSplitLoA.Text : ""))
                .Append("/").Append(((TxtSplitLoB != null) ? TxtSplitLoB.Text : ""))
                .Append("/").Append(((TxtSplitLoC != null) ? TxtSplitLoC.Text : ""));
            sb.Append(" 高段=").Append(((TxtSplitHiSpan != null) ? TxtSplitHiSpan.Text : ""))
                .Append("/").Append(((TxtSplitHiB != null) ? TxtSplitHiB.Text : ""))
                .Append("/").Append(((TxtSplitHiC != null) ? TxtSplitHiC.Text : ""));
            sb.Append(" 温漂 α0/α1/α2/β0/β1=")
                .Append(((TxtFaQuadA0 != null) ? TxtFaQuadA0.Text : "")).Append("/")
                .Append(((TxtFaQuadA1 != null) ? TxtFaQuadA1.Text : "")).Append("/")
                .Append(((TxtFaQuadA2 != null) ? TxtFaQuadA2.Text : "")).Append("/")
                .Append(((TxtFaQuadBt0 != null) ? TxtFaQuadBt0.Text : "")).Append("/")
                .Append(((TxtFaQuadBt1 != null) ? TxtFaQuadBt1.Text : ""));
            switch (WorkMode == 4 ? 1 : 0)
            {
                case 1:
                    sb.Append(" 新寄存器纯反演=").Append(((TxtCalInvSpan != null) ? TxtCalInvSpan.Text : ""))
                        .Append("/").Append(((TxtCalInvB != null) ? TxtCalInvB.Text : ""))
                        .Append("/").Append(((TxtCalInvC != null) ? TxtCalInvC.Text : ""));
                    sb.Append((CoefReady() == 1) ? " 已导入" : " 未导入或未读齐");
                    break;
                default:
                    break;
            }
            return sb.ToString();
        }

        private int CoefReady()
        {
            int ok;
            ok = 1;
            switch (WorkMode == 4 ? 1 : 0)
            {
                case 1:
                    switch ((TxtPolyA == null) || string.IsNullOrWhiteSpace(TxtPolyA.Text)
                        || (TxtCalInvSpan == null) || string.IsNullOrWhiteSpace(TxtCalInvSpan.Text)
                        || (TxtFaQuadA0 == null) || string.IsNullOrWhiteSpace(TxtFaQuadA0.Text) ? 1 : 0)
                    {
                        case 1:
                            ok = 0;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    switch ((Math.Abs(Hub.State.Monitor.FaFitA) + Math.Abs(Hub.State.Monitor.FaFitB)
                        + Math.Abs(Hub.State.Monitor.FaK0)) < 1.0e-12 ? 1 : 0)
                    {
                        case 1:
                            ok = 0;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return ok;
        }

        private string FacSnap()
        {
            return (FacPage != null) ? FacPage.Fac_Snap() : "【出厂检验】页未加载";
        }

        private string AiAskModel()
        {
            string s;
            int reason;
            s = AiModelText();
            reason = ((ChkAiReason != null) && (ChkAiReason.IsChecked == true)) ? 1 : 0;
            switch ((reason == 1) && (s == DeepSeekClient.ModelFlash) ? 1 : 0)
            {
                case 1:
                    return DeepSeekClient.ModelPro;
                default:
                    return s;
            }
        }

        private string AiChartB64()
        {
            string path;
            string b64;
            b64 = "";
            switch ((ChkAiChart != null) && (ChkAiChart.IsChecked == true) && (PlotTrend != null) ? 1 : 0)
            {
                case 1:
                    path = Path.Combine(Path.GetTempPath(), "sf6-ai-trend.png");
                    try
                    {
                        PlotTrend.Plot.SavePng(path, 1200, 700);
                        b64 = Convert.ToBase64String(File.ReadAllBytes(path));
                    }
                    catch
                    {
                        b64 = "";
                    }
                    break;
                default:
                    break;
            }
            return b64;
        }

        private string ProbeSn()
        {
            string s;
            s = "";
            switch (TxtRegSn != null ? 1 : 0)
            {
                case 1:
                    s = (TxtRegSn.Text ?? "").Trim();
                    break;
                default:
                    break;
            }
            return s;
        }

        private string ExecAiAct(t_AiAct a)
        {
            string r = "未执行";
            string msg;
            switch ((a != null) ? a.Op : "")
            {
                case "read_conc": ReadConc(); r = "已读浓度 " + TxtConc.Text; break;
                case "read_temp": ReadTemp(); r = "已读温度 " + TxtTemp.Text; break;
                case "read_zero": ReadZero(); r = "已读零点 " + TxtZeroDec.Text; break;
                case "read_full": ReadFull(); r = "已读满量程 " + TxtFullDec.Text; break;
                case "read_filter":
                    r = ReadFiltMode();
                    break;
                case "read_flag":
                    r = ReadFlagNow();
                    break;
                case "read_regs":
                    r = ReadRegsNow();
                    break;
                case "read_alarm":
                    r = Hub.Alarms.Alm_Ctx(12);
                    break;
                case "read_sess":
                    r = Hub.Sess.Log_Ctx(16, 16);
                    break;
                case "read_frame":
                    r = "TX=" + (TxtFrame.Text ?? "") + " RX=" + (TxtRsp.Text ?? "");
                    break;
                case "read_cal":
                    r = CalSnap();
                    break;
                case "read_tec":
                    r = TecSnap();
                    break;
                case "read_fit":
                    RefreshAiBoard();
                    r = FitSnap() + "\n" + (Ai.LastTwin ?? "");
                    break;
                case "read_noise":
                    r = NoiseSnap();
                    break;
                case "read_fa":
                    r = FaSnap();
                    break;
                case "read_calcoef":
                    r = CoefSnap();
                    break;
                case "read_fac":
                    r = FacSnap();
                    break;
                case "write_filter":
                case "write_0065":
                    r = WriteFiltMode(a.N);
                    break;
                case "set_conck":
                    r = SetConcK(a);
                    break;
                case "set_corr":
                    r = SetCorrAct(a);
                    break;
                case "set_host_filter":
                    r = SetHostFlt(a);
                    break;
                case "start_mon": BtnStartMon_Click(this, new RoutedEventArgs()); r = "已开始监控"; break;
                case "stop_mon": Hub.Monitor.Mon_Stop(); r = "已停止监控"; break;
                case "set_alarm": TxtAbn.Text = a.V.ToString("0.0"); AbnTh = a.V; r = "告警阈=" + a.V; break;
                case "cal_zero": r = DoCalZero(); break;
                case "cal_full": r = Hub.Proto.IsConnected && Hub.Proto.CalibrateFullScale(a.V) ? "满量程校准成功" : "满量程校准失败"; break;
                case "send_ascii":
                    TxtFrame.Text = a.S;
                    r = Hub.Proto.IsConnected ? ("已发送 " + a.S) : "未连接";
                    if (Hub.Proto.IsConnected) { TxtRsp.Text = Hub.Proto.SendCustomMessage(a.S) ?? ""; }
                    break;
                case "cal_start":
                case "cal_start_a":
                case "cal_start_b":
                case "cal_start_c":
                case "cal_start_abc":
                case "cal_gas":
                case "cal_abort":
                case "cal_pause":
                    msg = "";
                    switch (CalPage != null ? 1 : 0)
                    {
                        case 1:
                            Tabs.SelectedItem = TabCal;
                            r = CalPage.Cal_TryCmd(a.Op, out msg) ? msg : ("向导失败: " + msg);
                            break;
                        default:
                            r = "标定向导未加载";
                            break;
                    }
                    break;
                default:
                    r = (Host != null) ? Host.Host_Act(a) : "请先进入718模式";
                    break;
            }
            return r;
        }

        private string ReadFlagNow()
        {
            string r;
            ushort f;
            r = "未连接";
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    try
                    {
                        f = (ushort)Hub.Proto.ReadRawAt(ModbusRegisterMap.FlagAddr);
                        Hub.State.Probe.Flag = f;
                        Hub.State.Probe.Text = ProbeReg.Pr_Flag(f);
                        Hub.State.Probe.At = DateTime.Now;
                        PaintFlag();
                        r = "FLAGS 0x" + f.ToString("X4") + " " + Hub.State.Probe.Text;
                    }
                    catch (Exception ex)
                    {
                        r = "读 FLAGS 失败: " + ex.Message;
                    }
                    break;
                default:
                    break;
            }
            return r;
        }

        private string ReadRegsNow()
        {
            t_RegSnap s;
            string r;
            int hold;
            s = null;
            r = "未连接";
            hold = 0;
            switch (Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    hold = HoldMon();
                    try
                    {
                        s = GrabRegs();
                        ApplySnap(s);
                    }
                    finally
                    {
                        ReleaseMon(hold);
                    }
                    r = "FLAGS " + s.FlagHint + " 输出=" + ((s.Filt == 1) ? "滤波" : "原始")
                        + " 版本=" + s.Ver + " SN=" + s.Sn;
                    break;
                default:
                    break;
            }
            return r;
        }

        private string SetConcK(t_AiAct a)
        {
            string r;
            switch (((a.S ?? "").ToLowerInvariant() == "temp") ? 1 : 0)
            {
                case 1:
                    TxtTempK.Text = a.V.ToString("G5", CultureInfo.InvariantCulture);
                    r = "TempK=" + TxtTempK.Text;
                    break;
                default:
                    TxtConcK.Text = a.V.ToString("G5", CultureInfo.InvariantCulture);
                    r = "ConcK=" + TxtConcK.Text;
                    break;
            }
            SyncMonOpt();
            return r;
        }

        private string SetCorrAct(t_AiAct a)
        {
            CmbCorrMode.SelectedIndex = ClampIdx(a.N, 2);
            TxtCoeff.Text = a.V.ToString("G5", CultureInfo.InvariantCulture);
            ChkTempCorr.IsChecked = ((a.S ?? "").ToLowerInvariant() != "off");
            SyncMonOpt();
            return "温补=" + ((ChkTempCorr.IsChecked == true) ? CorrName(Corr.Mode) : "关")
                + " k1=" + TxtCoeff.Text;
        }

        private string SetHostFlt(t_AiAct a)
        {
            int on;
            on = (a.N == 1) ? 1 : 0;
            switch ((a.S ?? "").ToLowerInvariant())
            {
                case "med":
                    EnMed = (on == 1);
                    ChkFltMed.IsChecked = EnMed;
                    ChkMed.IsChecked = EnMed;
                    break;
                case "kal":
                    EnKal = (on == 1);
                    ChkFltKal.IsChecked = EnKal;
                    ChkKal.IsChecked = EnKal;
                    break;
                case "mk":
                    EnMk = (on == 1);
                    ChkFltMk.IsChecked = EnMk;
                    ChkMk.IsChecked = EnMk;
                    break;
                case "std":
                    EnStd = (on == 1);
                    ChkFltStd.IsChecked = EnStd;
                    ChkStd.IsChecked = EnStd;
                    break;
                default:
                    break;
            }
            Hub.Filter.Flt_Recompute(TakeFltPar());
            return "上位机滤波 " + a.S + "=" + ((on == 1) ? "开" : "关");
        }

        private void FillNext(t_DiagIn d)
        {
            string[] qs;
            int i;
            Button b;
            PnlAiNext.Children.Clear();
            qs = AiDiag.Diag_Next(d);
            for (i = 0; i < qs.Length; i++)
            {
                b = new Button();
                b.Content = (qs[i].Length > 18) ? (qs[i].Substring(0, 18) + "…") : qs[i];
                b.Tag = qs[i];
                b.Style = (Style)FindResource("NeutralBtn");
                b.Click += BtnQ_Click;
                PnlAiNext.Children.Add(b);
            }
        }

        private string CurTab()
        {
            TabItem t = Tabs.SelectedItem as TabItem;
            return (t != null) ? (t.Header as string) : "";
        }

        private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            switch ((Ready && (e.Source == Tabs)) ? 1 : 0)
            {
                case 1:
                    Hub.Hub_RecOp("切页", CurTab(), CurTab());
                    UiDirty = true;
                    DrawForce = 1;
                    switch (CurTab() == "通信日志" ? 1 : 0)
                    {
                        case 1:
                            ScheduleLogFlush();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region 工具

        private static int ChModeIdx(int v)
        {
            return ClampIdx(v, TempCorr.ModeRat);
        }

        private static int ClampIdx(int v, int max)
        {
            int r;
            r = v;
            r = (r < 0) ? 0 : r;
            r = (r > max) ? 0 : r;
            return r;
        }

        private string DoCalZero()
        {
            string r;
            r = "零点校准失败";
            switch (Hub.Proto.IsConnected && Hub.Proto.CalibrateZeroPoint() ? 1 : 0)
            {
                case 1:
                    GrabZeroT();
                    r = "零点校准成功 T0=" + Corr.RefT.ToString("F2");
                    break;
                default:
                    break;
            }
            return r;
        }

        private static int ParseWord16(string s, int def)
        {
            int n;
            n = def;
            switch (TempCorr.PtcParseHex16(s, out n))
            {
                case 1:
                    return n;
                default:
                    return def;
            }
        }

        private static int ParseInt(string s, int def)
        {
            int n;
            return int.TryParse(s, out n) ? n : def;
        }

        private static double ParseDouble(string s, double def)
        {
            double n;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n)
                || double.TryParse(s, out n) ? n : def;
        }

        private static T ParseEnum<T>(string s, T def) where T : struct
        {
            T v;
            return Enum.TryParse(s, true, out v) ? v : def;
        }

        private static string ClipText(string t, int n)
        {
            string s = (t ?? "").Replace("\r", " ").Replace("\n", "; ");
            if (s.Length > n) { s = s.Substring(0, n) + "..."; }
            return s;
        }

        #endregion
    }
}
