using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScottPlot.WPF;
using Microsoft.Win32;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;
using Sf6.Wpf;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：DMT143 露点页 ====================
    /* 维萨拉 ASCII。轮询与设置都走同一条后台线程，避免和界面抢串口。 */

    public partial class Dmt143View : UserControl
    {
        #region 字段

        private readonly Action<string> AppLog;
        private readonly PortGuard Ports;
        private readonly AlarmLog Alarms;
        private readonly SessionLog Sess;
        private readonly Dmt143Client Client = new Dmt143Client();
        private readonly object JobLock = new object();
        private readonly Queue<Action> Jobs = new Queue<Action>();
        private readonly AutoResetEvent Wake = new AutoResetEvent(false);
        private const int MaxPts = 10000;
        private readonly RingBuffer<DateTime> Ts = new RingBuffer<DateTime>(MaxPts);
        private readonly RingBuffer<double> Ytdf = new RingBuffer<double>(MaxPts);
        private readonly RingBuffer<double> Ytdfa = new RingBuffer<double>(MaxPts);
        private readonly RingBuffer<double> Yh2o = new RingBuffer<double>(MaxPts);
        private readonly RingBuffer<double> Yrh = new RingBuffer<double>(MaxPts);
        private readonly RingBuffer<string> Ystat = new RingBuffer<string>(MaxPts);
        private readonly RingBuffer<string> Yerr = new RingBuffer<string>(MaxPts);
        private int CropIdx = -1;
        private System.Windows.Point CropDown;
        private bool UiReady;
        private string InfoModel = "";
        private string InfoSerial = "";
        private string InfoPress = "";
        private string InfoFilt = "";
        private string InfoMode = "";
        private string AxisT = "露点";
        private Thread Th;
        private volatile bool Alive = true;
        private volatile bool Auto;
        private volatile bool Stream;
        private volatile bool Poll;
        private int IntervalMs = 1000;
        private int Addr;
        private int FailN;
        private int PollN;
        private string LastErr = "";
        private string Held = "";
        private ChartLive Live;
        private bool ChartOn;
        private Dmt143ChartView Chart;
        private Dmt143RecView Rec;
        private t_DmtUiCfg CfgMem;
        private readonly object LogGate = new object();
        private readonly StringBuilder LogPend = new StringBuilder();
        private int LogPendOn;
        private DateTime NextRec = DateTime.MinValue;

        #endregion

        #region 对外

        public bool Dmt_IsConnected
        {
            get { return Client.IsConnected; }
        }

        public Dmt143View(Action<string> appLog, PortGuard ports, AlarmLog alarms, SessionLog sess)
        {
            AppLog = appLog;
            Ports = ports;
            Alarms = alarms;
            Sess = sess;
            InitializeComponent();
            Client.Log = UiLog;
            FillBoxes();
            LoadCfg();
            LoadPorts();
            Th = new Thread(Loop);
            Th.IsBackground = true;
            Th.Name = "DMT143";
            Th.Start();
            UiReady = true;
        }

        public void Dmt_BindChart(Dmt143ChartView chart)
        {
            Chart = chart;
            switch (chart == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    chart.Dc_Hook(this);
                    break;
            }
            try
            {
                Live = new ChartLive(chart.PlotDew);
                Live.Ch_AxisName(AxisT, "ppm");
                ApplySavedChart();
                ApplyCap();
                PushSkin();
                ChartOn = true;
                Paint();
                PushHeadLast();
            }
            catch (Exception ex)
            {
                UiLog("曲线初始化失败: " + ex.Message);
            }
        }

        public void Dmt_BindRec(Dmt143RecView rec)
        {
            Rec = rec;
            RefreshRec();
        }

        private WpfPlot PlotDew
        {
            get { return (Chart == null) ? null : Chart.PlotDew; }
        }

        private TextBlock LblCross
        {
            get { return (Chart == null) ? null : Chart.LblCross; }
        }

        private TextBlock LblCrop
        {
            get { return (Chart == null) ? null : Chart.LblCrop; }
        }

        private ComboBox CmbChartN
        {
            get { return (Chart == null) ? null : Chart.CmbChartN; }
        }

        private CheckBox ChkShowTdf
        {
            get { return (Chart == null) ? null : Chart.ChkShowTdf; }
        }

        private CheckBox ChkShowTdfa
        {
            get { return (Chart == null) ? null : Chart.ChkShowTdfa; }
        }

        private CheckBox ChkShowH2o
        {
            get { return (Chart == null) ? null : Chart.ChkShowH2o; }
        }

        private ComboBox CmbStTdf
        {
            get { return (Chart == null) ? null : Chart.CmbStTdf; }
        }

        private ComboBox CmbStTdfa
        {
            get { return (Chart == null) ? null : Chart.CmbStTdfa; }
        }

        private ComboBox CmbStH2o
        {
            get { return (Chart == null) ? null : Chart.CmbStH2o; }
        }

        private Button BtnColTdf
        {
            get { return (Chart == null) ? null : Chart.BtnColTdf; }
        }

        private Button BtnColTdfa
        {
            get { return (Chart == null) ? null : Chart.BtnColTdfa; }
        }

        private Button BtnColH2o
        {
            get { return (Chart == null) ? null : Chart.BtnColH2o; }
        }

        public void Dmt_ClrChart()
        {
            Ts.Clear();
            Ytdf.Clear();
            Ytdfa.Clear();
            Yh2o.Clear();
            Yrh.Clear();
            Ystat.Clear();
            Yerr.Clear();
            CropIdx = -1;
            switch (LblCrop != null ? 1 : 0)
            {
                case 1:
                    LblCrop.Text = "";
                    break;
                default:
                    break;
            }
            switch (Live != null ? 1 : 0)
            {
                case 1:
                    Live.Ch_Reset();
                    Live.Ch_AxisName(AxisT, "ppm");
                    break;
                default:
                    break;
            }
            RefreshRec();
        }

        public void Dmt_Save()
        {
            SaveFileDialog dlg;
            StringBuilder sb;
            int i;
            int n;
            dlg = new SaveFileDialog();
            dlg.Filter = "CSV|*.csv";
            dlg.FileName = "dmt143.csv";
            switch (dlg.ShowDialog() == true ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            sb = new StringBuilder();
            sb.Append("# 型号=");
            sb.Append(InfoModel);
            sb.Append(" 序列号=");
            sb.Append(InfoSerial);
            sb.Append(" 压力=");
            sb.Append(InfoPress);
            sb.Append(" 滤波=");
            sb.Append(InfoFilt);
            sb.Append(" 模式=");
            sb.Append(InfoMode);
            sb.Append(" 单位=");
            sb.Append(AxisT);
            sb.Append(" 点数=");
            sb.AppendLine(Ts.Count.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("时间,露点,大气露点,H2O,RH,状态,错误");
            n = Ts.Count;
            for (i = 0; i < n; i++)
            {
                sb.Append(Ts[i].ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(CsvAt(Ytdf, i));
                sb.Append(',');
                sb.Append(CsvAt(Ytdfa, i));
                sb.Append(',');
                sb.Append(CsvAt(Yh2o, i));
                sb.Append(',');
                sb.Append(CsvAt(Yrh, i));
                sb.Append(',');
                sb.Append(AtText(Ystat, i));
                sb.Append(',');
                sb.Append(AtText(Yerr, i));
                sb.AppendLine();
            }
            try
            {
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                UiLog("已保存 " + n.ToString(CultureInfo.InvariantCulture) + " 点");
            }
            catch (Exception ex)
            {
                UiLog(ex.Message);
            }
        }

        public void Dmt_Stop()
        {
            Auto = false;
            Stream = false;
            ManualResetEvent done;
            done = new ManualResetEvent(false);
            Enqueue(delegate
            {
                try
                {
                    HardClose();
                }
                finally
                {
                    done.Set();
                }
            });
            switch ((Th != null) && (Thread.CurrentThread != Th) ? 1 : 0)
            {
                case 1:
                    done.WaitOne(8000);
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region 线程

        private void Loop()
        {
            Action job;
            string chunk;
            string err;
            while (Alive)
            {
                job = null;
                lock (JobLock)
                {
                    switch (Jobs.Count > 0 ? 1 : 0)
                    {
                        case 1:
                            job = Jobs.Dequeue();
                            break;
                        default:
                            break;
                    }
                }
                switch (job != null ? 1 : 0)
                {
                    case 1:
                        try
                        {
                            job();
                        }
                        catch (Exception ex)
                        {
                            UiLog(ex.Message);
                        }
                        continue;
                    default:
                        break;
                }
                switch (Stream && Client.IsConnected ? 1 : 0)
                {
                    case 1:
                        switch (Client.TryRead(700, out chunk, out err) && !string.IsNullOrEmpty(chunk) ? 1 : 0)
                        {
                            case 1:
                                TakeText(chunk, true);
                                break;
                            default:
                                break;
                        }
                        continue;
                    default:
                        break;
                }
                switch (Auto && Client.IsConnected ? 1 : 0)
                {
                    case 1:
                        PollOnce();
                        Wake.WaitOne(IntervalMs);
                        continue;
                    default:
                        Wake.WaitOne(200);
                        break;
                }
            }
        }

        private void Enqueue(Action job)
        {
            lock (JobLock)
            {
                switch (Jobs.Count > 40 ? 1 : 0)
                {
                    case 1:
                        Jobs.Dequeue();
                        break;
                    default:
                        break;
                }
                Jobs.Enqueue(job);
            }
            Wake.Set();
        }

        #endregion

        #region 连接与轮询

        private void DoConnect(string port, int baud, Parity parity, int data, StopBits stop, bool wantAuto)
        {
            string reason;
            string err;
            string resp;
            reason = "";
            switch (string.IsNullOrEmpty(port) ? 1 : 0)
            {
                case 1:
                    UiLog("请选择串口");
                    return;
                default:
                    break;
            }
            switch ((Ports != null) && !Ports.TryAcquire(port, t_PortOwner.Dmt143, out reason) ? 1 : 0)
            {
                case 1:
                    UiLog(reason);
                    return;
                default:
                    break;
            }
            switch (Client.Connect(port, baud, parity, data, stop, out err) ? 1 : 0)
            {
                case 0:
                    if (Ports != null) { Ports.Release(port, t_PortOwner.Dmt143); }
                    UiLog("连接失败: " + err);
                    return;
                default:
                    Held = port;
                    break;
            }
            Client.TryStopOutput(out err);
            Thread.Sleep(120);
            resp = "";
            switch (Client.TryCommand("?", out resp, out err) && Dmt143Parse.LooksLikeInfo(resp) ? 1 : 0)
            {
                case 0:
                    UiLog("? 无设备信息，改发 ??（总线上应只有一台）");
                    Client.TryCommand("??", out resp, out err);
                    break;
                default:
                    break;
            }
            ApplyInfo(resp);
            Client.TryCommand("ERRS", out resp, out err);
            ApplyErrs(resp);
            FailN = 0;
            Dispatcher.BeginInvoke(new Action(SaveCfg));
            Sess?.Log_Op("连接", "DMT143 " + port + " @" + baud.ToString(CultureInfo.InvariantCulture), "DMT143露点");
            UiLink(true, port);
            Auto = wantAuto;
        }

        private void HardClose()
        {
            string err;
            Auto = false;
            Stream = false;
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    Client.TryStopOutput(out err);
                    break;
                default:
                    break;
            }
            Client.Disconnect();
            switch (string.IsNullOrEmpty(Held) ? 1 : 0)
            {
                case 0:
                    if (Ports != null) { Ports.Release(Held, t_PortOwner.Dmt143); }
                    Held = "";
                    break;
                default:
                    break;
            }
            UiLink(false, "");
        }

        private void PollOnce()
        {
            string cmd;
            string resp;
            string err;
            cmd = "SEND";
            switch (Poll ? 1 : 0)
            {
                case 1:
                    cmd = "SEND " + Addr.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            UiLog("> " + cmd);
            switch (Client.TryCommand(cmd, out resp, out err) ? 1 : 0)
            {
                case 1:
                    FailN = 0;
                    TakeText(resp, true);
                    PollN++;
                    switch ((PollN % 8) == 0 ? 1 : 0)
                    {
                        case 1:
                            switch (Client.TryCommand("ERRS", out resp, out err) ? 1 : 0)
                            {
                                case 1:
                                    ApplyErrs(resp);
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
                    FailN++;
                    switch (FailN == 3 ? 1 : 0)
                    {
                        case 1:
                            UiLog("连续无应答。检查接线、模式和地址。RUN 模式请先停止输出。");
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void TakeText(string text, bool note)
        {
            List<t_DmtSample> list;
            int i;
            switch (Dmt143Parse.LooksLikeInfo(text) ? 1 : 0)
            {
                case 1:
                    ApplyInfo(text);
                    break;
                default:
                    break;
            }
            list = Dmt143Parse.ParseSamples(text);
            for (i = 0; i < list.Count; i++)
            {
                ApplySample(list[i]);
            }
            switch ((note && (list.Count > 0)) ? 1 : 0)
            {
                case 1:
                    UiLog(list[list.Count - 1].Raw);
                    break;
                default:
                    break;
            }
        }

        private bool WithLine(string cmd, out string resp, out string err)
        {
            string openResp;
            bool opened;
            resp = "";
            err = "";
            opened = false;
            switch (Client.IsConnected ? 0 : 1)
            {
                case 1:
                    err = "未连接";
                    return false;
                default:
                    break;
            }
            switch (Poll ? 1 : 0)
            {
                case 1:
                    switch (Client.TryCommand("OPEN " + Addr.ToString(CultureInfo.InvariantCulture), out openResp, out err) ? 1 : 0)
                    {
                        case 0:
                            return false;
                        default:
                            opened = true;
                            UiLog(openResp);
                            break;
                    }
                    break;
                default:
                    break;
            }
            UiLog("> " + cmd);
            switch (Client.TryCommand(cmd, out resp, out err) ? 1 : 0)
            {
                case 0:
                    if (opened) { Client.TryCommand("CLOSE", out openResp, out err); }
                    return false;
                default:
                    if (opened) { Client.TryCommand("CLOSE", out openResp, out err); }
                    UiLog(resp);
                    return true;
            }
        }

        #endregion

        #region 界面回填

        private void ApplySample(t_DmtSample s)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                string unit;
                double alarm;
                unit = (s.UnitT.Length > 0) ? s.UnitT : "°C";
                LblUnitT.Text = unit;
                LblUnitA.Text = unit;
                switch (s.UnitH.Length > 0 ? 1 : 0)
                {
                    case 1:
                        LblUnitH.Text = s.UnitH;
                        break;
                    default:
                        break;
                }
                LblTdf.Text = Num(s.Tdf);
                LblTdfa.Text = Num(s.Tdfa);
                LblH2o.Text = Num(s.H2o);
                PushHead(Num(s.Tdf), Num(s.Tdfa), Num(s.H2o), unit, (s.UnitH.Length > 0) ? s.UnitH : "");
                switch (s.Stars ? 1 : 0)
                {
                    case 1:
                        LblStat.Text = "测量无效";
                        break;
                    default:
                        LblStat.Text = Dmt143Parse.StatText(s.Stat);
                        break;
                }
                switch (s.ErrBits.Length > 0 ? 1 : 0)
                {
                    case 1:
                        LblErr.Text = Dmt143Parse.ErrText(s.ErrBits);
                        break;
                    default:
                        break;
                }
                switch ((s.UnitT.Length > 0) && (s.UnitT != AxisT) ? 1 : 0)
                {
                    case 1:
                        AxisT = s.UnitT;
                        switch (Live != null ? 1 : 0)
                        {
                            case 1:
                                Live.Ch_AxisName(AxisT, "ppm");
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
                Ts.Add(s.At);
                Ytdf.Add(s.Tdf);
                Ytdfa.Add(s.Tdfa);
                Yh2o.Add(s.H2o);
                Yrh.Add(s.Rh);
                Ystat.Add(s.Stars ? "无效" : (s.Stat ?? ""));
                Yerr.Add(s.ErrBits ?? "");
                Paint();
                switch (double.TryParse(TxtAlarm.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out alarm)
                    && !double.IsNaN(s.Tdf) ? 1 : 0)
                {
                    case 1:
                        if (Alarms != null) { Alarms.Alm_Feed("DMT143露点", s.Tdf, alarm, ChkBeep.IsChecked == true); }
                        break;
                    default:
                        break;
                }
                if (Sess != null)
                {
                    Sess.Log_Samp("DMT143", "Tdf", double.IsNaN(s.H2o) ? 0 : s.H2o, double.IsNaN(s.Tdf) ? 0 : s.Tdf,
                        LblStat.Text);
                }
                TouchRec();
            }));
        }

        private void ApplyInfo(string text)
        {
            t_DmtInfo info;
            info = Dmt143Parse.ParseInfo(text);
            switch (Dmt143Parse.LooksLikeInfo(text) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            Dispatcher.BeginInvoke(new Action(delegate
            {
                StringBuilder sb;
                double pres;
                int addr;
                sb = new StringBuilder();
                sb.AppendLine(info.Model.Length > 0 ? info.Model : "DMT143");
                Line(sb, "序列号", info.Serial);
                Line(sb, "批次", info.Batch);
                Line(sb, "传感器号", info.SensorNo);
                Line(sb, "传感器", info.SensorModel);
                Line(sb, "校准日期", info.CalDate);
                Line(sb, "校准信息", info.CalInfo);
                Line(sb, "运行时间", info.Time);
                Line(sb, "串口模式", info.SerialMode);
                Line(sb, "串口参数", info.Sci);
                Line(sb, "输出间隔", info.Interval);
                Line(sb, "响应延迟", info.Delay);
                Line(sb, "地址", info.Address);
                Line(sb, "压力", info.Pressure);
                Line(sb, "滤波", info.Filter);
                sb.AppendLine();
                sb.Append("上电后约 2 秒才有测量。化学清除或自动校准时读数可能暂停。");
                LblInfo.Text = sb.ToString();
                InfoModel = info.Model;
                InfoSerial = info.Serial;
                InfoPress = info.Pressure;
                InfoFilt = info.Filter;
                InfoMode = info.SerialMode;
                switch (info.SerialMode.IndexOf("POLL", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
                {
                    case 1:
                        ChkPoll.IsChecked = true;
                        Poll = true;
                        break;
                    default:
                        break;
                }
                switch (int.TryParse(info.Address, NumberStyles.Integer, CultureInfo.InvariantCulture, out addr) ? 1 : 0)
                {
                    case 1:
                        TxtAddr.Text = addr.ToString(CultureInfo.InvariantCulture);
                        Addr = addr;
                        break;
                    default:
                        break;
                }
                pres = FirstNum(info.Pressure);
                switch (double.IsNaN(pres) ? 0 : 1)
                {
                    case 1:
                        TxtPres.Text = pres.ToString("0.####", CultureInfo.InvariantCulture);
                        break;
                    default:
                        break;
                }
                pres = FirstNum(info.Filter);
                switch (double.IsNaN(pres) ? 0 : 1)
                {
                    case 1:
                        TxtFilt.Text = pres.ToString("0.###", CultureInfo.InvariantCulture);
                        break;
                    default:
                        break;
                }
                pres = FirstNum(info.Delay);
                switch (double.IsNaN(pres) ? 0 : 1)
                {
                    case 1:
                        TxtDelay.Text = ((int)pres).ToString(CultureInfo.InvariantCulture);
                        break;
                    default:
                        break;
                }
                SplitIntv(info.Interval);
                PickMode(info.SerialMode);
            }));
        }

        private void ApplyErrs(string text)
        {
            string hint;
            switch (string.IsNullOrEmpty(text) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    hint = Dmt143Parse.ErrHint(text);
                    break;
            }
            Dispatcher.BeginInvoke(new Action(delegate
            {
                LblErr.Text = hint;
            }));
            switch (hint == LastErr ? 1 : 0)
            {
                case 0:
                    LastErr = hint;
                    UiLog(hint);
                    break;
                default:
                    break;
            }
        }

        private void Paint()
        {
            switch (ChartOn && (Live != null) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    PutLine("tdf", "露点", ChkShowTdf, Ytdf, 0);
                    PutLine("tdfa", "大气露点", ChkShowTdfa, Ytdfa, 0);
                    PutLine("h2o", "湿度", ChkShowH2o, Yh2o, 1);
                    Live.Ch_Refresh();
                    break;
            }
        }

        private void PutLine(string id, string name, CheckBox chk, RingBuffer<double> ys, int axis)
        {
            switch ((chk != null) && (chk.IsChecked == true) && (Ts.Count > 0) ? 1 : 0)
            {
                case 1:
                    Live.Ch_Put(id, name, Ts, ys, axis);
                    break;
                default:
                    Live.Ch_Show(id, false);
                    break;
            }
        }

        private void PushSkin()
        {
            switch (Live == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    Live.Ch_Skin("tdf", SkinOf(CmbStTdf), HexOf(BtnColTdf));
                    Live.Ch_Skin("tdfa", SkinOf(CmbStTdfa), HexOf(BtnColTdfa));
                    Live.Ch_Skin("h2o", SkinOf(CmbStH2o), HexOf(BtnColH2o));
                    break;
            }
        }

        private static int SkinOf(ComboBox box)
        {
            int i;
            i = (box == null) ? 1 : box.SelectedIndex;
            switch ((i < 0) || (i > 2) ? 1 : 0)
            {
                case 1:
                    return 1;
                default:
                    return i;
            }
        }

        private static string HexOf(Button b)
        {
            SolidColorBrush br;
            Color c;
            br = (b == null) ? null : (b.Background as SolidColorBrush);
            switch (br == null ? 1 : 0)
            {
                case 1:
                    return "#00789C";
                default:
                    c = br.Color;
                    return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            }
        }

        private void UiLog(string msg)
        {
            string line;
            switch (string.IsNullOrEmpty(msg) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    line = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + msg.Trim();
                    break;
            }
            if (AppLog != null) { AppLog("[DMT143] " + msg.Trim()); }
            switch (Dispatcher.CheckAccess() ? 1 : 0)
            {
                case 1:
                    PushLog(line);
                    break;
                default:
                    Dispatcher.BeginInvoke(new Action(delegate { PushLog(line); }));
                    break;
            }
        }

        private void PushLog(string line)
        {
            lock (LogGate)
            {
                LogPend.Append(line);
                LogPend.Append("\r\n");
                switch (LogPendOn == 1 ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        LogPendOn = 1;
                        break;
                }
            }
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle, new Action(FlushLogBox));
        }

        private void FlushLogBox()
        {
            string chunk;
            int more;
            lock (LogGate)
            {
                chunk = LogPend.ToString();
                LogPend.Clear();
                LogPendOn = 0;
            }
            switch (chunk.Length > 0 ? 1 : 0)
            {
                case 1:
                    TxtLog.AppendText(chunk);
                    switch (TxtLog.LineCount > 400 ? 1 : 0)
                    {
                        case 1:
                            TxtLog.Text = "";
                            break;
                        default:
                            break;
                    }
                    TxtLog.ScrollToEnd();
                    break;
                default:
                    break;
            }
            more = 0;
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
                    Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle, new Action(FlushLogBox));
                    break;
                default:
                    break;
            }
        }

        private void UiLink(bool on, string port)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                switch (on ? 1 : 0)
                {
                    case 1:
                        LblLink.Text = "● 已连接 " + port;
                        BtnConnect.Content = "断开";
                        break;
                    default:
                        LblLink.Text = "○ 未连接";
                        BtnConnect.Content = "连接";
                        break;
                }
            }));
        }

        #endregion

        #region 按钮

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) { LoadPorts(); }

        private void BtnClrLog_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Clear();
        }

        private void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    Dmt_Stop();
                    break;
                default:
                    PullFlags();
                    {
                        string port = (CmbPort.Text ?? "").Trim();
                        int baud = BaudOf();
                        Parity parity = ParityOf();
                        int data = DataOf();
                        StopBits stop = StopOf();
                        bool wantAuto = ChkAuto.IsChecked == true;
                        Enqueue(delegate { DoConnect(port, baud, parity, data, stop, wantAuto); });
                    }
                    break;
            }
        }

        private void BtnOnce_Click(object sender, RoutedEventArgs e)
        {
            PullFlags();
            Enqueue(PollOnce);
        }

        private void BtnRun_Click(object sender, RoutedEventArgs e)
        {
            PullFlags();
            Auto = false;
            Enqueue(delegate
            {
                string err;
                switch (Client.TryWrite("R", out err) ? 1 : 0)
                {
                    case 1:
                        Stream = true;
                        UiLog("已开始连续输出，按设备 INTV 推送");
                        break;
                    default:
                        UiLog(err);
                        break;
                }
            });
        }

        private void BtnStopOut_Click(object sender, RoutedEventArgs e)
        {
            Stream = false;
            Enqueue(delegate
            {
                string err;
                switch (Client.TryStopOutput(out err) ? 1 : 0)
                {
                    case 1:
                        UiLog("已停止连续输出");
                        break;
                    default:
                        UiLog(err);
                        break;
                }
            });
        }

        private void BtnInfo_Click(object sender, RoutedEventArgs e)
        {
            Enqueue(delegate
            {
                string resp;
                string err;
                switch (WithLine("?", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        ApplyInfo(resp);
                        break;
                    default:
                        switch (Client.TryCommand("??", out resp, out err) ? 1 : 0)
                        {
                            case 1:
                                ApplyInfo(resp);
                                break;
                            default:
                                UiLog(err);
                                break;
                        }
                        break;
                }
            });
        }

        private void BtnErr_Click(object sender, RoutedEventArgs e)
        {
            Enqueue(delegate
            {
                string resp;
                string err;
                switch (WithLine("ERRS", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        ApplyErrs(resp);
                        break;
                    default:
                        UiLog(err);
                        break;
                }
            });
        }

        public void BtnCsv_Click(object sender, RoutedEventArgs e) { Dmt_Save(); }

        public void BtnClr_Click(object sender, RoutedEventArgs e) { Dmt_ClrChart(); }

        public void BtnZoomReset_Click(object sender, RoutedEventArgs e)
        {
            switch ((Live == null) || (PlotDew == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    PlotDew.Plot.Axes.AutoScale();
                    PlotDew.Refresh();
                    break;
            }
        }

        public void BtnCropBefore_Click(object sender, RoutedEventArgs e) { DoCrop(0); }

        public void BtnCropAfter_Click(object sender, RoutedEventArgs e) { DoCrop(1); }

        public void Plot_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            System.Windows.Point p;
            switch ((PlotDew == null) || (LblCross == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            ScottPlot.Coordinates xy;
            int i;
            string s;
            p = e.GetPosition(PlotDew);
            s = "";
            i = -1;
            try
            {
                xy = PlotDew.Plot.GetCoordinates((float)p.X, (float)p.Y);
                i = ChartLive.Ch_Near(xy.X, Ts);
            }
            catch
            {
            }
            switch ((i >= 0) && (i < Ts.Count) ? 1 : 0)
            {
                case 1:
                    s = Ts[i].ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)
                        + "  露点 " + Hover(Ytdf, i)
                        + "  大气 " + Hover(Ytdfa, i)
                        + "  H2O " + Hover(Yh2o, i);
                    break;
                default:
                    break;
            }
            LblCross.Text = s;
            LblCross.Visibility = (s.Length > 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        public void Plot_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            switch (LblCross == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    LblCross.Text = "";
                    LblCross.Visibility = Visibility.Collapsed;
                    break;
            }
        }

        public void Plot_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            switch (PlotDew == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    CropDown = e.GetPosition(PlotDew);
                    break;
            }
        }

        public void Plot_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            System.Windows.Point p;
            switch ((PlotDew == null) || (LblCrop == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            ScottPlot.Coordinates xy;
            int i;
            double dx;
            double dy;
            p = e.GetPosition(PlotDew);
            dx = p.X - CropDown.X;
            dy = p.Y - CropDown.Y;
            switch (((dx * dx) + (dy * dy)) > 36 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            i = -1;
            try
            {
                xy = PlotDew.Plot.GetCoordinates((float)p.X, (float)p.Y);
                i = ChartLive.Ch_Near(xy.X, Ts);
            }
            catch
            {
            }
            switch ((i >= 0) && (i < Ts.Count) && (Live != null) ? 1 : 0)
            {
                case 1:
                    CropIdx = i;
                    Live.Ch_VLine("crop", Ts[i].ToOADate(), "#C43A34", "切点");
                    Live.Ch_Flush();
                    LblCrop.Text = "切点 " + Ts[i].ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                        + "  (#" + (i + 1).ToString(CultureInfo.InvariantCulture)
                        + "/" + Ts.Count.ToString(CultureInfo.InvariantCulture) + ")";
                    break;
                default:
                    break;
            }
        }

        /* side=0 删此前（保留切点及之后）；side=1 删此后（保留切点及之前）。 */
        private void DoCrop(int side)
        {
            int n;
            int start;
            int end;
            string msg;
            n = Ts.Count;
            switch ((CropIdx < 0) || (CropIdx >= n) ? 1 : 0)
            {
                case 1:
                    UiLog("请先在图上单击，定位要裁切的时刻。");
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
            Ts.KeepRange(start, end);
            Ytdf.KeepRange(start, end);
            Ytdfa.KeepRange(start, end);
            Yh2o.KeepRange(start, end);
            Yrh.KeepRange(start, end);
            Ystat.KeepRange(start, end);
            Yerr.KeepRange(start, end);
            CropIdx = (Ts.Count < 1) ? -1 : ((side == 1) ? (Ts.Count - 1) : 0);
            switch (Live != null ? 1 : 0)
            {
                case 1:
                    Live.Ch_Reset();
                    Live.Ch_AxisName(AxisT, "ppm");
                    Paint();
                    switch ((CropIdx >= 0) && (CropIdx < Ts.Count) ? 1 : 0)
                    {
                        case 1:
                            Live.Ch_VLine("crop", Ts[CropIdx].ToOADate(), "#C43A34", "切点");
                            Live.Ch_Flush();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (LblCrop == null ? 1 : 0)
            {
                case 0:
                    LblCrop.Text = "已裁切，剩 " + Ts.Count.ToString(CultureInfo.InvariantCulture) + " 点";
                    break;
                default:
                    break;
            }
            RefreshRec();
        }

        public void CmbChartN_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (UiReady ? 1 : 0)
            {
                case 1:
                    ApplyCap();
                    Paint();
                    break;
                default:
                    break;
            }
        }

        public void ChartSkin_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (UiReady ? 1 : 0)
            {
                case 1:
                    PushSkin();
                    Paint();
                    break;
                default:
                    break;
            }
        }

        public void ChartOpt_Changed(object sender, RoutedEventArgs e)
        {
            switch (UiReady ? 1 : 0)
            {
                case 1:
                    Paint();
                    break;
                default:
                    break;
            }
        }

        public void BtnCol_Click(object sender, RoutedEventArgs e)
        {
            Button b;
            System.Windows.Forms.ColorDialog dlg;
            SolidColorBrush br;
            b = sender as Button;
            switch (b == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    dlg = new System.Windows.Forms.ColorDialog();
                    br = b.Background as SolidColorBrush;
                    switch (br == null ? 1 : 0)
                    {
                        case 0:
                            dlg.Color = System.Drawing.Color.FromArgb(br.Color.R, br.Color.G, br.Color.B);
                            break;
                        default:
                            break;
                    }
                    switch (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK ? 1 : 0)
                    {
                        case 1:
                            b.Background = new SolidColorBrush(Color.FromRgb(dlg.Color.R, dlg.Color.G, dlg.Color.B));
                            PushSkin();
                            Paint();
                            SaveCfg();
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void PushHead(string tdf, string tdfa, string h2o, string unitT, string unitH)
        {
            switch (Chart == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    Chart.LblHeadTdf.Text = tdf;
                    Chart.LblHeadTdfa.Text = tdfa;
                    Chart.LblHeadH2o.Text = h2o;
                    switch (string.IsNullOrEmpty(unitT) ? 1 : 0)
                    {
                        case 0:
                            Chart.LblHeadUnitT.Text = unitT;
                            Chart.LblHeadUnitA.Text = unitT;
                            break;
                        default:
                            break;
                    }
                    switch (string.IsNullOrEmpty(unitH) ? 1 : 0)
                    {
                        case 0:
                            Chart.LblHeadUnitH.Text = unitH;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private void PushHeadLast()
        {
            int i;
            i = Ts.Count - 1;
            switch (i < 0 ? 1 : 0)
            {
                case 1:
                    PushHead("--", "--", "--", AxisT, "");
                    break;
                default:
                    PushHead(Num(Ytdf[i]), Num(Ytdfa[i]), Num(Yh2o[i]), AxisT, "");
                    break;
            }
        }

        private void ApplySavedChart()
        {
            bool was;
            switch ((CfgMem == null) || (CmbChartN == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            was = UiReady;
            UiReady = false;
            ChkShowTdf.IsChecked = CfgMem.ShowTdf;
            ChkShowTdfa.IsChecked = CfgMem.ShowTdfa;
            ChkShowH2o.IsChecked = CfgMem.ShowH2o;
            switch ((CfgMem.ChartIndex >= 0) && (CfgMem.ChartIndex < CmbChartN.Items.Count) ? 1 : 0)
            {
                case 1:
                    CmbChartN.SelectedIndex = CfgMem.ChartIndex;
                    break;
                default:
                    break;
            }
            UiReady = was;
        }

        private void TouchRec()
        {
            switch (DateTime.Now < NextRec ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    NextRec = DateTime.Now.AddMilliseconds(400);
                    RefreshRec();
                    break;
            }
        }

        private void RefreshRec()
        {
            List<t_DmtRecRow> rows;
            t_DmtRecRow row;
            int n;
            int from;
            int i;
            switch (Rec == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            n = Ts.Count;
            from = n - 400;
            switch (from < 0 ? 1 : 0)
            {
                case 1:
                    from = 0;
                    break;
                default:
                    break;
            }
            rows = new List<t_DmtRecRow>();
            for (i = from; i < n; i++)
            {
                row = new t_DmtRecRow();
                row.Time = Ts[i].ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                row.Tdf = CsvAt(Ytdf, i);
                row.Tdfa = CsvAt(Ytdfa, i);
                row.H2o = CsvAt(Yh2o, i);
                row.Rh = CsvAt(Yrh, i);
                row.Stat = AtText(Ystat, i);
                row.Err = AtText(Yerr, i);
                rows.Add(row);
            }
            Rec.GridRec.ItemsSource = rows;
            switch (rows.Count > 0 ? 1 : 0)
            {
                case 1:
                    Rec.GridRec.ScrollIntoView(rows[rows.Count - 1]);
                    break;
                default:
                    break;
            }
        }

        private void ApplyCap()
        {
            ComboBoxItem it;
            int n;
            switch ((Live == null) || (CmbChartN == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    it = CmbChartN.SelectedItem as ComboBoxItem;
                    n = 400;
                    switch (it == null ? 1 : 0)
                    {
                        case 0:
                            int.TryParse(it.Content as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                            break;
                        default:
                            break;
                    }
                    switch (n < 400 ? 1 : 0)
                    {
                        case 1:
                            n = 400;
                            break;
                        default:
                            break;
                    }
                    Live.Ch_Cap(n);
                    break;
            }
        }

        private void BtnPres_Click(object sender, RoutedEventArgs e) { SendSet(PresCmd(false)); }
        private void BtnXpres_Click(object sender, RoutedEventArgs e) { SendSet(PresCmd(true)); }
        private void BtnXclr_Click(object sender, RoutedEventArgs e) { SendSet("XPRES 0"); }
        private void BtnFilt_Click(object sender, RoutedEventArgs e) { SendSet(FiltCmd()); }
        private void BtnUnit_Click(object sender, RoutedEventArgs e) { SendSet(UnitCmd()); }
        private void BtnAlarm_Click(object sender, RoutedEventArgs e) { SendSet(AlarmCmd()); }
        private void BtnIntv_Click(object sender, RoutedEventArgs e) { SendSet(IntvCmd()); }
        private void BtnSmode_Click(object sender, RoutedEventArgs e)
        {
            SendSet(ModeCmd());
            UiLog("串口模式在重置或重新上电后生效");
        }
        private void BtnDelay_Click(object sender, RoutedEventArgs e) { SendSet(DelayCmd()); }
        private void BtnForm_Click(object sender, RoutedEventArgs e)
        {
            SendSet("form 6.2 \"Tdf=\" Tdf \" \" U3 6.2 \"Tdfa=\" Tdfa \" \" U3 8.2 \"H2O=\" H2O \" \" U3 \" \" STAT \" \" ERR #r #n");
        }
        private void BtnFormDef_Click(object sender, RoutedEventArgs e) { SendSet("FORM /"); }

        private void BtnOff_Click(object sender, RoutedEventArgs e)
        {
            double v;
            PullFlags();
            switch (double.TryParse(TxtOff.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? 1 : 0)
            {
                case 0:
                    UiLog("偏移不是数字");
                    return;
                default:
                    break;
            }
            Enqueue(delegate
            {
                string all;
                string err;
                string resp;
                switch (Poll ? 1 : 0)
                {
                    case 1:
                        switch (Client.TryCommand("OPEN " + Addr.ToString(CultureInfo.InvariantCulture), out resp, out err) ? 0 : 1)
                        {
                            case 1:
                                UiLog(err);
                                return;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
                switch (Client.TryTdfOffset(v, out all, out err) ? 1 : 0)
                {
                    case 1:
                        UiLog(all);
                        Sess?.Log_Op("调校", "Tdf offset " + v.ToString(CultureInfo.InvariantCulture), "DMT143露点");
                        break;
                    default:
                        UiLog(err + " " + all);
                        break;
                }
                switch (Poll ? 1 : 0)
                {
                    case 1:
                        Client.TryCommand("CLOSE", out resp, out err);
                        break;
                    default:
                        break;
                }
            });
        }

        private void BtnReadSet_Click(object sender, RoutedEventArgs e)
        {
            Enqueue(delegate
            {
                string resp;
                string err;
                switch (WithLine("?", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        ApplyInfo(resp);
                        break;
                    default:
                        UiLog(err);
                        break;
                }
                switch (WithLine("ALARM", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        TakeAlarm(resp);
                        break;
                    default:
                        break;
                }
                switch (WithLine("L", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        TakeOffset(resp);
                        break;
                    default:
                        break;
                }
                switch (WithLine("AMODE", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        ShowAmode(resp);
                        break;
                    default:
                        break;
                }
            });
        }

        private void BtnAmode_Click(object sender, RoutedEventArgs e)
        {
            Enqueue(delegate
            {
                string resp;
                string err;
                switch (WithLine("AMODE", out resp, out err) ? 1 : 0)
                {
                    case 1:
                        ShowAmode(resp);
                        break;
                    default:
                        UiLog(err);
                        break;
                }
            });
        }

        private void BtnAsel_Click(object sender, RoutedEventArgs e)
        {
            string par;
            string lo;
            string hi;
            par = (CmbApar.SelectedItem as string) ?? "tdf";
            lo = (TxtLo.Text ?? "").Trim();
            hi = (TxtHi.Text ?? "").Trim();
            SendSet("ASEL " + par + " " + lo + " " + hi);
        }

        private void BtnAerr_Click(object sender, RoutedEventArgs e)
        {
            SendSet("AERR " + (TxtAerr.Text ?? "").Trim());
        }

        private void BtnAoutOn_Click(object sender, RoutedEventArgs e) { SendSet("AOUT ON"); }
        private void BtnAoutOff_Click(object sender, RoutedEventArgs e) { SendSet("AOUT OFF"); }
        private void BtnAoverOn_Click(object sender, RoutedEventArgs e) { SendSet("AOVER ON"); }
        private void BtnAoverOff_Click(object sender, RoutedEventArgs e) { SendSet("AOVER OFF"); }

        private void BtnAtest_Click(object sender, RoutedEventArgs e)
        {
            switch (MessageBox.Show("模拟输出会被强制到设定值，直到退出测试。", "DMT143", MessageBoxButton.OKCancel) == MessageBoxResult.OK ? 1 : 0)
            {
                case 1:
                    SendSet("ATEST " + (TxtAtest.Text ?? "").Trim());
                    break;
                default:
                    break;
            }
        }

        private void BtnAtestEnd_Click(object sender, RoutedEventArgs e) { SendSet("ATEST"); }

        private void BtnHash_Click(object sender, RoutedEventArgs e)
        {
            Enqueue(delegate
            {
                switch (Client.IsConnected ? 1 : 0)
                {
                    case 0:
                        UiLog("请先用 19200 8N1 连接");
                        break;
                    default:
                        Client.WriteHash();
                        UiLog("已发送 #。若此刻变送器刚上电，启动会被打断，随后可用默认串口发 ?");
                        break;
                }
            });
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            switch (MessageBox.Show("重置变送器。用户设置保留，串口会按已保存的模式重新启动。", "DMT143", MessageBoxButton.OKCancel) == MessageBoxResult.OK ? 1 : 0)
            {
                case 1:
                    Enqueue(delegate
                    {
                        string resp;
                        string err;
                        switch (WithLine("RESET", out resp, out err) ? 1 : 0)
                        {
                            case 1:
                                UiLog(resp);
                                break;
                            default:
                                UiLog(err);
                                break;
                        }
                        Thread.Sleep(300);
                        HardClose();
                        UiLog("变送器正在重启，请稍后再连接");
                    });
                    break;
                default:
                    break;
            }
        }

        private void BtnFactory_Click(object sender, RoutedEventArgs e)
        {
            switch (MessageBox.Show("恢复出厂设置会清除压力、滤波、地址、报警和串口模式，然后重置。", "DMT143", MessageBoxButton.OKCancel) == MessageBoxResult.OK ? 1 : 0)
            {
                case 1:
                    Enqueue(delegate
                    {
                        string resp;
                        string err;
                        switch (WithLine("FRESTORE", out resp, out err) ? 1 : 0)
                        {
                            case 1:
                                UiLog(resp);
                                Client.TryCommand("RESET", out resp, out err);
                                break;
                            default:
                                UiLog(err);
                                break;
                        }
                        Thread.Sleep(300);
                        HardClose();
                        UiLog("已恢复出厂并断开。请用 19200 8N1 再连接");
                    });
                    break;
                default:
                    break;
            }
        }

        private void BtnCmd_Click(object sender, RoutedEventArgs e)
        {
            string cmd;
            cmd = (TxtCmd.Text ?? "").Trim();
            switch (cmd.Length == 0 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (cmd.Equals("FRESTORE", StringComparison.OrdinalIgnoreCase)
                || cmd.Equals("RESET", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            {
                case 1:
                    switch (MessageBox.Show("确认发送 " + cmd + " ？", "DMT143", MessageBoxButton.OKCancel) == MessageBoxResult.OK ? 0 : 1)
                    {
                        case 1:
                            return;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            PullFlags();
            Enqueue(delegate
            {
                string resp;
                string err;
                switch (WithLine(cmd, out resp, out err) ? 1 : 0)
                {
                    case 1:
                        TakeText(resp, false);
                        break;
                    default:
                        UiLog(err);
                        break;
                }
            });
        }

        private void SendSet(string cmd)
        {
            switch (string.IsNullOrEmpty(cmd) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            PullFlags();
            Enqueue(delegate
            {
                string resp;
                string err;
                switch (WithLine(cmd, out resp, out err) ? 1 : 0)
                {
                    case 1:
                        Sess?.Log_Op("设置", cmd, "DMT143露点");
                        break;
                    default:
                        UiLog(err);
                        break;
                }
            });
        }

        #endregion

        #region 命令拼装

        private string PresCmd(bool temp)
        {
            string box;
            double v;
            box = temp ? TxtXpres.Text : TxtPres.Text;
            switch (double.TryParse(box, NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                && (v >= 0.001) && (v <= 50) ? 1 : 0)
            {
                case 0:
                    UiLog("压力范围 0.001…50 bar");
                    return "";
                default:
                    return (temp ? "XPRES " : "PRES ") + v.ToString("0.#####", CultureInfo.InvariantCulture);
            }
        }

        private string FiltCmd()
        {
            double v;
            switch (double.TryParse(TxtFilt.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                && (v >= 0.001) && (v <= 1) ? 1 : 0)
            {
                case 0:
                    UiLog("滤波范围 0.001…1");
                    return "";
                default:
                    return "FILT " + v.ToString("0.###", CultureInfo.InvariantCulture);
            }
        }

        private string UnitCmd()
        {
            switch ((CmbUnit.SelectedIndex == 1) ? 1 : 0)
            {
                case 1:
                    return "UNIT N";
                default:
                    return "UNIT M";
            }
        }

        private string AlarmCmd()
        {
            double sp;
            string led;
            string alm;
            led = (ChkLed.IsChecked == true) ? "ON" : "OFF";
            alm = (ChkDevAlm.IsChecked == true) ? "ON" : "OFF";
            switch (ChkLed.IsChecked == true ? 0 : 1)
            {
                case 1:
                    return "ALARM OFF";
                default:
                    break;
            }
            switch (double.TryParse(TxtSp.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out sp)
                && (sp >= -70) && (sp <= 60) ? 1 : 0)
            {
                case 0:
                    UiLog("报警露点范围 -70…60 °C");
                    return "";
                default:
                    return "ALARM " + led + " " + alm + " " + sp.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }

        private string IntvCmd()
        {
            int n;
            string u;
            switch (int.TryParse(TxtIntv.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)
                && (n >= 0) && (n <= 255) ? 1 : 0)
            {
                case 0:
                    UiLog("间隔范围 0…255");
                    return "";
                default:
                    u = (CmbIunit.SelectedItem as string) ?? "S";
                    return "INTV " + n.ToString(CultureInfo.InvariantCulture) + " " + u;
            }
        }

        private string ModeCmd()
        {
            string m;
            m = (CmbMode.SelectedItem as string) ?? "STOP";
            return "SMODE " + m;
        }

        private string DelayCmd()
        {
            int n;
            switch (int.TryParse(TxtDelay.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)
                && (n >= 0) && (n <= 255) ? 1 : 0)
            {
                case 0:
                    UiLog("延迟范围 0…255");
                    return "";
                default:
                    return "SDELAY " + n.ToString(CultureInfo.InvariantCulture);
            }
        }

        #endregion

        #region 解析回填

        private void TakeAlarm(string text)
        {
            string led;
            string alm;
            double sp;
            led = Field(text, "LED display");
            alm = Field(text, "Alarm display");
            sp = FirstNum(Field(text, "Setpoint"));
            Dispatcher.BeginInvoke(new Action(delegate
            {
                switch (led.Equals("ON", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                {
                    case 1:
                        ChkLed.IsChecked = true;
                        break;
                    default:
                        ChkLed.IsChecked = false;
                        break;
                }
                switch (alm.Equals("ON", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                {
                    case 1:
                        ChkDevAlm.IsChecked = true;
                        break;
                    default:
                        ChkDevAlm.IsChecked = false;
                        break;
                }
                switch (double.IsNaN(sp) ? 0 : 1)
                {
                    case 1:
                        TxtSp.Text = sp.ToString("0.##", CultureInfo.InvariantCulture);
                        break;
                    default:
                        break;
                }
            }));
        }

        private void TakeOffset(string text)
        {
            double v;
            int p;
            string line;
            string[] lines;
            int i;
            v = double.NaN;
            lines = (text ?? "").Replace("\r", "\n").Split('\n');
            for (i = 0; i < lines.Length; i++)
            {
                switch (lines[i].IndexOf("Tdf offset", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
                {
                    case 1:
                        line = lines[i];
                        p = line.IndexOf(':');
                        switch (p >= 0 ? 1 : 0)
                        {
                            case 1:
                                v = FirstNum(line.Substring(p + 1));
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            switch (double.IsNaN(v) ? 0 : 1)
            {
                case 1:
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        TxtOff.Text = v.ToString("0.####", CultureInfo.InvariantCulture);
                    }));
                    break;
                default:
                    break;
            }
        }

        private void ShowAmode(string text)
        {
            string s;
            s = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            Dispatcher.BeginInvoke(new Action(delegate { LblAmode.Text = s; }));
        }

        private void SplitIntv(string text)
        {
            string[] p;
            switch (string.IsNullOrEmpty(text) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    p = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    break;
            }
            switch (p.Length >= 1 ? 1 : 0)
            {
                case 1:
                    TxtIntv.Text = p[0];
                    break;
                default:
                    break;
            }
            switch (p.Length >= 2 ? 1 : 0)
            {
                case 1:
                    CmbIunit.SelectedItem = p[1].ToUpperInvariant();
                    break;
                default:
                    break;
            }
        }

        private void PickMode(string mode)
        {
            string u;
            u = (mode ?? "").ToUpperInvariant();
            switch (u.IndexOf("POLL", StringComparison.Ordinal) >= 0 ? 1 : 0)
            {
                case 1:
                    CmbMode.SelectedItem = "POLL";
                    return;
                default:
                    break;
            }
            switch (u.IndexOf("RUN", StringComparison.Ordinal) >= 0 ? 1 : 0)
            {
                case 1:
                    CmbMode.SelectedItem = "RUN";
                    return;
                default:
                    CmbMode.SelectedItem = "STOP";
                    break;
            }
        }

        private static string Field(string text, string name)
        {
            string[] lines;
            int i;
            int p;
            lines = (text ?? "").Replace("\r", "\n").Split('\n');
            for (i = 0; i < lines.Length; i++)
            {
                switch (lines[i].IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
                {
                    case 1:
                        p = lines[i].IndexOf(':');
                        switch (p >= 0 ? 1 : 0)
                        {
                            case 1:
                                return lines[i].Substring(p + 1).Trim();
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            return "";
        }

        private static double FirstNum(string text)
        {
            int i;
            int n;
            double v;
            string s;
            switch (string.IsNullOrEmpty(text) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            i = 0;
            while ((i < text.Length) && !IsNumChar(text[i])) { i++; }
            n = i;
            while ((n < text.Length) && IsNumChar(text[n])) { n++; }
            switch (n > i ? 1 : 0)
            {
                case 0:
                    return double.NaN;
                default:
                    s = text.Substring(i, n - i);
                    break;
            }
            switch (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? 1 : 0)
            {
                case 1:
                    return v;
                default:
                    return double.NaN;
            }
        }

        private static bool IsNumChar(char c)
        {
            return ((c >= '0') && (c <= '9')) || (c == '.') || (c == '-') || (c == '+') || (c == 'E') || (c == 'e');
        }

        #endregion

        #region 界面辅助

        private void FillBoxes()
        {
            CmbBaud.Items.Add("4800");
            CmbBaud.Items.Add("9600");
            CmbBaud.Items.Add("19200");
            CmbBaud.SelectedIndex = 2;
            CmbParity.Items.Add("N");
            CmbParity.Items.Add("E");
            CmbParity.Items.Add("O");
            CmbParity.SelectedIndex = 0;
            CmbData.Items.Add("7");
            CmbData.Items.Add("8");
            CmbData.SelectedIndex = 1;
            CmbStop.Items.Add("1");
            CmbStop.Items.Add("2");
            CmbStop.SelectedIndex = 0;
            CmbInterval.Items.Add("0.5s");
            CmbInterval.Items.Add("1s");
            CmbInterval.Items.Add("2s");
            CmbInterval.Items.Add("5s");
            CmbInterval.SelectedIndex = 1;
            CmbUnit.Items.Add("公制");
            CmbUnit.Items.Add("非公制");
            CmbUnit.SelectedIndex = 0;
            CmbIunit.Items.Add("S");
            CmbIunit.Items.Add("MIN");
            CmbIunit.Items.Add("H");
            CmbIunit.SelectedIndex = 0;
            CmbMode.Items.Add("STOP");
            CmbMode.Items.Add("RUN");
            CmbMode.Items.Add("POLL");
            CmbMode.SelectedIndex = 0;
            CmbApar.Items.Add("tdf");
            CmbApar.Items.Add("tdfa");
            CmbApar.Items.Add("h2o");
            CmbApar.Items.Add("rh");
            CmbApar.SelectedIndex = 0;
            ChkAuto.Checked += delegate { Auto = Client.IsConnected && (ChkAuto.IsChecked == true); PullFlags(); };
            ChkAuto.Unchecked += delegate { Auto = false; };
            ChkPoll.Checked += delegate { Poll = true; Addr = AddrOf(); };
            ChkPoll.Unchecked += delegate { Poll = false; };
            CmbInterval.SelectionChanged += delegate { IntervalMs = IntervalOf(); };
        }

        private void PullFlags()
        {
            Addr = AddrOf();
            Poll = ChkPoll.IsChecked == true;
            Client.RtsToggle = ChkRts.IsChecked == true;
            IntervalMs = IntervalOf();
            switch (Client.IsConnected ? 1 : 0)
            {
                case 1:
                    Auto = (ChkAuto.IsChecked == true) && !Stream;
                    break;
                default:
                    break;
            }
        }

        private void LoadPorts()
        {
            string cur;
            string[] ports;
            cur = CmbPort.Text;
            ports = SerialPort.GetPortNames();
            Array.Sort(ports);
            CmbPort.ItemsSource = ports;
            switch (string.IsNullOrEmpty(cur) ? 0 : 1)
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

        private int BaudOf()
        {
            int b;
            switch (int.TryParse(CmbBaud.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out b) ? 1 : 0)
            {
                case 1:
                    return b;
                default:
                    return 19200;
            }
        }

        private Parity ParityOf()
        {
            switch ((CmbParity.SelectedItem as string) ?? "N")
            {
                case "E":
                    return Parity.Even;
                case "O":
                    return Parity.Odd;
                default:
                    return Parity.None;
            }
        }

        private int DataOf()
        {
            switch ((CmbData.SelectedItem as string) ?? "8")
            {
                case "7":
                    return 7;
                default:
                    return 8;
            }
        }

        private StopBits StopOf()
        {
            switch ((CmbStop.SelectedItem as string) ?? "1")
            {
                case "2":
                    return StopBits.Two;
                default:
                    return StopBits.One;
            }
        }

        private int AddrOf()
        {
            int a;
            switch (int.TryParse(TxtAddr.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out a)
                && (a >= 0) && (a <= 255) ? 1 : 0)
            {
                case 1:
                    return a;
                default:
                    return 0;
            }
        }

        private int IntervalOf()
        {
            switch (CmbInterval.SelectedIndex)
            {
                case 0:
                    return 500;
                case 2:
                    return 2000;
                case 3:
                    return 5000;
                default:
                    return 1000;
            }
        }

        private static string Num(double v)
        {
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 1:
                    return "--";
                default:
                    return v.ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        private static string Hover(RingBuffer<double> xs, int i)
        {
            switch ((xs == null) || (i < 0) || (i >= xs.Count) || double.IsNaN(xs[i]) ? 1 : 0)
            {
                case 1:
                    return "—";
                default:
                    return xs[i].ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        private static string CsvAt(RingBuffer<double> xs, int i)
        {
            switch ((xs == null) || (i < 0) || (i >= xs.Count) || double.IsNaN(xs[i]) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    return xs[i].ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        private static string AtText(RingBuffer<string> xs, int i)
        {
            string s;
            switch ((xs == null) || (i < 0) || (i >= xs.Count) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    s = xs[i] ?? "";
                    return s.Replace(",", " ").Replace("\r", " ").Replace("\n", " ");
            }
        }

        private static void Line(StringBuilder sb, string name, string val)
        {
            switch (string.IsNullOrEmpty(val) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    sb.Append(name);
                    sb.Append("  ");
                    sb.AppendLine(val);
                    break;
            }
        }

        private string CfgPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dmt143_host.json");
        }

        private void LoadCfg()
        {
            t_DmtUiCfg cfg;
            try
            {
                switch (File.Exists(CfgPath()) ? 0 : 1)
                {
                    case 1:
                        return;
                    default:
                        cfg = JsonSerializer.Deserialize<t_DmtUiCfg>(File.ReadAllText(CfgPath()));
                        break;
                }
                switch (cfg == null ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        break;
                }
                CfgMem = cfg;
                if (!string.IsNullOrEmpty(cfg.Port)) { CmbPort.Text = cfg.Port; }
                CmbBaud.Text = cfg.Baud.ToString(CultureInfo.InvariantCulture);
                CmbParity.SelectedItem = cfg.Parity;
                CmbData.SelectedItem = cfg.DataBits.ToString(CultureInfo.InvariantCulture);
                CmbStop.SelectedItem = cfg.StopBits.ToString(CultureInfo.InvariantCulture);
                TxtAddr.Text = cfg.Addr.ToString(CultureInfo.InvariantCulture);
                CmbInterval.SelectedIndex = cfg.IntervalIndex;
                TxtAlarm.Text = cfg.Alarm.ToString("0.##", CultureInfo.InvariantCulture);
                ChkBeep.IsChecked = cfg.Beep;
                ChkPoll.IsChecked = cfg.Poll;
                ChkRts.IsChecked = cfg.Rts;
                ApplySavedChart();
            }
            catch
            {
            }
        }

        private void SaveCfg()
        {
            t_DmtUiCfg cfg;
            try
            {
                cfg = new t_DmtUiCfg();
                cfg.Port = CmbPort.Text ?? "";
                cfg.Baud = BaudOf();
                cfg.Parity = (CmbParity.SelectedItem as string) ?? "N";
                cfg.DataBits = DataOf();
                cfg.StopBits = (CmbStop.SelectedIndex == 1) ? 2 : 1;
                cfg.Addr = AddrOf();
                cfg.IntervalIndex = CmbInterval.SelectedIndex;
                cfg.Poll = ChkPoll.IsChecked == true;
                cfg.Rts = ChkRts.IsChecked == true;
                cfg.Beep = ChkBeep.IsChecked == true;
                switch (ChkShowTdf != null ? 1 : 0)
                {
                    case 1:
                        cfg.ShowTdf = ChkShowTdf.IsChecked == true;
                        cfg.ShowTdfa = ChkShowTdfa.IsChecked == true;
                        cfg.ShowH2o = ChkShowH2o.IsChecked == true;
                        cfg.ChartIndex = CmbChartN.SelectedIndex;
                        break;
                    default:
                        switch (CfgMem == null ? 1 : 0)
                        {
                            case 0:
                                cfg.ShowTdf = CfgMem.ShowTdf;
                                cfg.ShowTdfa = CfgMem.ShowTdfa;
                                cfg.ShowH2o = CfgMem.ShowH2o;
                                cfg.ChartIndex = CfgMem.ChartIndex;
                                break;
                            default:
                                break;
                        }
                        break;
                }
                CfgMem = cfg;
                double a;
                switch (double.TryParse(TxtAlarm.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out a) ? 1 : 0)
                {
                    case 1:
                        cfg.Alarm = a;
                        break;
                    default:
                        break;
                }
                File.WriteAllText(CfgPath(), JsonSerializer.Serialize(cfg));
            }
            catch
            {
            }
        }

        #endregion
    }

    public sealed class t_DmtUiCfg
    {
        public string Port { get; set; } = "";
        public int Baud { get; set; } = 19200;
        public string Parity { get; set; } = "N";
        public int DataBits { get; set; } = 8;
        public int StopBits { get; set; } = 1;
        public int Addr { get; set; }
        public int IntervalIndex { get; set; } = 1;
        public double Alarm { get; set; } = -20;
        public bool Beep { get; set; }
        public bool Poll { get; set; }
        public bool Rts { get; set; }
        public bool ShowTdf { get; set; } = true;
        public bool ShowTdfa { get; set; } = true;
        public bool ShowH2o { get; set; } = true;
        public int ChartIndex { get; set; }
    }
}
