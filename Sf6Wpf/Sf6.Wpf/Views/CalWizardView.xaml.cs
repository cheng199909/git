using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf.Views
{
    /* 半自动标定向导：分步勾选 A/B/C，每步参数独立；换气需人工确认。 */
    public partial class CalWizardView : UserControl
    {
        private readonly AppHub Hub;
        private readonly Action<string> AppLog;
        private readonly Action OpenTec;
        private readonly Action OpenConc;
        private readonly Action<double, double, double> FillPtcUi;
        private readonly Action<double, double, double> FillPolyUi;
        private readonly Action<double, double, double, double, double, double, double> FillChUi;
        public Action<string, string, string> ConcDo;

        private readonly DispatcherTimer Tick = new DispatcherTimer();
        private readonly StringBuilder LogBuf = new StringBuilder();

        private enum t_Ph
        {
            Idle = 0,
            A_Next = 1,
            A_Wait = 2,
            A_Fit = 3,
            B_T0 = 10,
            B_Gas = 11,
            B_Hold = 12,
            B_Samp = 13,
            B_Fit = 14,
            C_Gas = 20,
            C_Next = 21,
            C_Wait = 22,
            C_Fit = 23,
            C_Fall = 24,
            C_Blank = 25,
            D_Gas = 30,
            D_Next = 31,
            D_Wait = 32,
            D_Fit = 33,
            Done = 90,
            Fail = 99
        }

        private t_Ph Ph;
        private readonly List<ushort> WroteAddr = new List<ushort>();
        private int PauseOn;
        private int GasNeed;
        private int GasAck;
        private int Idx;
        private int GasIdx;
        private int RunA;
        private int RunB;
        private int RunC;
        private int RunD;
        private int StepMute;
        private int CoolOn;
        private int Descending;
        private int Joint;
        private int IrFixOk;
        private double IrFixK;
        private double IrFixB;
        private double IrFixWorst;
        private double Noise95;
        private double Step100;
        private DateTime StepArm;
        private readonly List<double> FixIrs = new List<double>();
        private readonly List<double> FixTecs = new List<double>();
        private readonly List<double> HoldIr = new List<double>();
        private readonly List<double> HoldTec = new List<double>();
        private readonly List<double> BlankCs = new List<double>();
        private double[] TempsA;
        private double[] TempsC;
        private double[] Gases;
        private DateTime HoldUntil;
        private DateTime StableSince;
        private double HoldA;
        private double EpsA;
        private int BinNeedA;
        private double T0B;
        private double EpsB;
        private double HoldBT0;
        private double HoldBGas;
        private double AvgB;
        private double T0C;
        private double HoldC;
        private double EpsC;
        private double CurHold;
        private double CurEps;
        private int WriteOn;
        private string CalSent = "";
        private DateTime CalFlip = DateTime.MinValue;
        private double WantC = double.NaN;
        private double StepTgt = double.NaN;
        private static CalWizardView LiveWiz;
        private int TecCut;

        private readonly Dictionary<int, t_Bin> Bins = new Dictionary<int, t_Bin>();
        private readonly List<t_FaFitPt> FitPts = new List<t_FaFitPt>();
        private double LastFa;
        private double SumFa;
        private int NFa;
        private DateTime SampUntil;

        private sealed class t_Bin
        {
            public int N;
            public double SumR;
            public double SumT;
            public bool Use = true;
            public double R { get { return SumR / N; } }
            public double T { get { return SumT / N; } }
        }

        public CalWizardView(
            AppHub hub,
            Action<string> log,
            Action openTec,
            Action openConc,
            Action<double, double, double> fillPtc,
            Action<double, double, double> fillPoly,
            Action<double, double, double, double, double, double, double> fillCh)
        {
            Hub = hub;
            AppLog = log ?? (s => { });
            OpenTec = openTec;
            OpenConc = openConc;
            FillPtcUi = fillPtc;
            FillPolyUi = fillPoly;
            FillChUi = fillCh;
            LiveWiz = this;
            InitializeComponent();
            Tick.Interval = TimeSpan.FromMilliseconds(400);
            Tick.Tick += OnTick;
            SyncAutoUi();
            InitResult();
        }

        private void ChkAuto_Changed(object sender, RoutedEventArgs e)
        {
            SyncAutoUi();
        }

        private void ChkStep_Changed(object sender, RoutedEventArgs e)
        {
            CheckBox box;
            switch (StepMute)
            {
                case 1:
                    return;
                default:
                    break;
            }
            box = sender as CheckBox;
            switch ((box == null) || (ChkRunA == null) || (ChkRunC == null) || (ChkRunD == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            StepMute = 1;
            switch ((box == ChkRunD) && (ChkRunD.IsChecked == true) ? 1 : 0)
            {
                case 1:
                    ChkRunA.IsChecked = false;
                    ChkRunC.IsChecked = false;
                    break;
                default:
                    switch (((box == ChkRunA) || (box == ChkRunC)) && (box.IsChecked == true) ? 1 : 0)
                    {
                        case 1:
                            ChkRunD.IsChecked = false;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            StepMute = 0;
            SyncStepBoxes();
        }

        private void SyncAutoUi()
        {
            BoxAuto.IsEnabled = ChkAuto.IsChecked == true;
            SyncStepBoxes();
        }

        private void SyncStepBoxes()
        {
            switch (BoxA != null ? 1 : 0)
            {
                case 1:
                    BoxA.IsEnabled = ChkRunA.IsChecked == true;
                    BoxB.IsEnabled = ChkRunB.IsChecked == true;
                    BoxC.IsEnabled = ChkRunC.IsChecked == true;
                    switch (BoxD != null ? 1 : 0)
                    {
                        case 1:
                            BoxD.IsEnabled = ChkRunD.IsChecked == true;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        public string Cal_Snap()
        {
            return "阶段=" + Ph
                + " 自动=" + ((ChkAuto.IsChecked == true) ? "开" : "关")
                + " A=" + ((ChkRunA.IsChecked == true) ? "1" : "0")
                + " B=" + ((ChkRunB.IsChecked == true) ? "1" : "0")
                + " C=" + ((ChkRunC.IsChecked == true) ? "1" : "0")
                + " D=" + ((ChkRunD.IsChecked == true) ? "1" : "0")
                + " 暂停=" + PauseOn
                + " 待换气=" + GasNeed
                + " 台阶Idx=" + Idx
                + " 标气Idx=" + GasIdx
                + " 提示=" + (LblPhase != null ? (LblPhase.Text ?? "") : "");
        }

        public bool Cal_TryCmd(string op, out string msg)
        {
            string o;
            o = (op ?? "").Trim().ToLowerInvariant();
            msg = "";
            switch (o)
            {
                case "cal_gas":
                    GasAck = 1;
                    BtnGas.IsEnabled = false;
                    Note("AI/外部确认通气");
                    msg = "已确认通气";
                    return true;
                case "cal_abort":
                    Fail("AI中止");
                    msg = "已中止向导";
                    return true;
                case "cal_pause":
                    PauseOn = (PauseOn == 0) ? 1 : 0;
                    BtnPause.Content = (PauseOn == 1) ? "继续" : "暂停";
                    msg = (PauseOn == 1) ? "已暂停" : "已继续";
                    return true;
                case "cal_start":
                case "cal_start_abc":
                    return StartByAi(1, 1, 1, out msg);
                case "cal_start_a":
                    return StartByAi(1, 0, 0, out msg);
                case "cal_start_b":
                    msg = "a/b/c 在数据趋势的浓度算法里拟合";
                    return false;
                case "cal_start_c":
                    return StartByAi(0, 0, 1, out msg);
                default:
                    msg = "未知向导命令: " + o;
                    return false;
            }
        }

        private bool StartByAi(int a, int b, int c, out string msg)
        {
            msg = "";
            switch (((Ph != t_Ph.Idle) && (Ph != t_Ph.Done) && (Ph != t_Ph.Fail)) ? 1 : 0)
            {
                case 1:
                    msg = "向导正在运行，请先中止";
                    return false;
                default:
                    break;
            }
            ChkAuto.IsChecked = true;
            ChkRunA.IsChecked = (a == 1);
            ChkRunB.IsChecked = false;
            ChkRunC.IsChecked = (c == 1);
            SyncAutoUi();
            switch (BeginRun() ? 1 : 0)
            {
                case 1:
                    Tick.Start();
                    msg = "已开始向导 " + ((a == 1) ? "A" : "") + ((b == 1) ? "B" : "") + ((c == 1) ? "C" : "");
                    return true;
                default:
                    msg = "向导启动失败（检查监控/TEC/参数）";
                    return false;
            }
        }

        private void BtnOpenTec_Click(object sender, RoutedEventArgs e)
        {
            switch (OpenTec != null ? 1 : 0)
            {
                case 1:
                    OpenTec();
                    break;
                default:
                    break;
            }
        }

        private void BtnOpenConc_Click(object sender, RoutedEventArgs e)
        {
            switch (OpenConc != null ? 1 : 0)
            {
                case 1:
                    OpenConc();
                    break;
                default:
                    break;
            }
        }

        private int NewRegOn()
        {
            return ((Hub != null) && (Hub.Cfg != null) && (Hub.Cfg.WorkMode == 4)) ? 1 : 0;
        }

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
                    break;
                default:
                    break;
            }
        }

        private t_ProbeCalPack ReadCalPack(int slave)
        {
            t_RegMiss miss;
            miss = ((Hub != null) && (Hub.State != null)) ? Hub.State.RegMiss : null;
            return ProbeCalPack.Read(Hub.Proto, slave, miss, NewRegOn());
        }

        private async Task<t_ProbeCalPack> ReadWroteHeld()
        {
            t_ProbeCalPack pack;
            int hold;
            hold = HoldMon();
            try
            {
                pack = await Task.Run(() => ReadWroteNow());
            }
            finally
            {
                ReleaseMon(hold);
            }
            return pack;
        }

        private t_ProbeCalPack ReadWroteNow()
        {
            t_ProbeCalPack pack;
            t_ProbeCalReg row;
            int i;
            int j;
            short raw;
            pack = LastPack;
            switch (pack == null ? 1 : 0)
            {
                case 1:
                    pack = new t_ProbeCalPack();
                    pack.Regs = new List<t_ProbeCalReg>();
                    break;
                default:
                    break;
            }
            for (i = 0; i < WroteAddr.Count; i++)
            {
                raw = 0;
                row = null;
                switch (Hub.Proto.TryReadOnce(WroteAddr[i], out raw))
                {
                    case 1:
                        for (j = 0; j < pack.Regs.Count; j++)
                        {
                            switch ((pack.Regs[j] != null) && (pack.Regs[j].Addr == WroteAddr[i]) ? 1 : 0)
                            {
                                case 1:
                                    row = pack.Regs[j];
                                    break;
                                default:
                                    break;
                            }
                        }
                        switch (row == null ? 1 : 0)
                        {
                            case 1:
                                row = new t_ProbeCalReg();
                                row.Addr = WroteAddr[i];
                                pack.Regs.Add(row);
                                break;
                            default:
                                break;
                        }
                        row.Val = (ushort)raw;
                        row.Def = 0;
                        row.Hex = "0x" + row.Val.ToString("X4", CultureInfo.InvariantCulture);
                        break;
                    default:
                        break;
                }
            }
            LastPack = pack;
            return pack;
        }

        private async Task<t_ProbeCalPack> ReadPackHeld(int slave)
        {
            t_ProbeCalPack pack;
            int hold;
            hold = HoldMon();
            try
            {
                pack = await Task.Run(() => ReadCalPack(slave));
            }
            finally
            {
                ReleaseMon(hold);
            }
            return pack;
        }

        private async void BtnCalExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_ProbeCalPack pack;
            int slave;
            DeviceHostClient link;
            link = null;
            if (UseWireless())
            {
                link = WirelessLink();
                if (link == null)
                {
                    Tip("请先连接 718 无线");
                    return;
                }
            }
            else
            {
            switch ((Hub != null) && (Hub.Proto != null) && Hub.Proto.IsConnected ? 1 : 0)
            {
                case 0:
                    Tip("请先连接探头串口");
                    return;
                default:
                    break;
            }
            }
            slave = (Hub.Cfg != null) && (Hub.Cfg.Comm != null) ? Hub.Cfg.Comm.SlaveId : 248;
            TipBusy("正在读取标定寄存器…");
            try
            {
                if (link != null)
                {
                    pack = ProbeCalPack.FromReads(await Task.Run(() => link.ReadCalAll()));
                    ResumeCalAfterRead();
                }
                else
                {
                pack = await ReadPackHeld(slave);
                }
                ShowRegs(pack);
                dlg = new SaveFileDialog
                {
                    Filter = ProbeCalPack.FileFilter,
                    FileName = ProbeCalPack.SuggestFileName(pack, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
                };
                switch (dlg.ShowDialog() == true ? 1 : 0)
                {
                    case 1:
                        FileAtom.Write(dlg.FileName, ProbeCalPack.ToJson(pack));
                        Note("已导出标定包 " + ProbeCalPack.Summary(pack));
                        AppLog("标定包导出 " + dlg.FileName);
                        TipBusy("已导出标定包");
                        Tip("已导出\n" + ProbeCalPack.Summary(pack) + "\n" + dlg.FileName);
                        break;
                    default:
                        TipBusy("已取消导出");
                        break;
                }
            }
            catch (Exception ex)
            {
                TipBusy("导出失败");
                Tip("导出失败: " + ex.Message);
                Note("导出失败: " + ex.Message);
            }
        }

        private async void BtnCalImport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg;
            t_ProbeCalPack pack;
            t_ProbeCalIo io;
            string json;
            bool go;
            DeviceHostClient link;
            List<KeyValuePair<ushort, ushort>> regs;
            int i;
            bool wrote;
            bool fitPack;
            link = UseWireless() ? WirelessLink() : null;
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
                ShowRegs(pack);
            }
            catch (Exception ex)
            {
                Tip("打开标定包失败: " + ex.Message);
                return;
            }
            fitPack = (pack.Note != null) && pack.Note.StartsWith("拟合结果", StringComparison.Ordinal);
            if (fitPack)
            {
                link = null;
                if ((Hub == null) || (Hub.Proto == null) || !Hub.Proto.IsConnected)
                {
                    Tip("这是拟合结果，请先连接单探头串口，不要经无线写入。");
                    return;
                }
            }
            else if (UseWireless())
            {
                if (link == null)
                {
                    Tip("请先连接 718 无线");
                    return;
                }
            }
            else if ((Hub == null) || (Hub.Proto == null) || !Hub.Proto.IsConnected)
            {
                Tip("请先连接探头串口");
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
                ((fitPack)
                    ? "将用单探头串口写回拟合系数（回读校验）：\n"
                    : "将把下列标定写回当前探头（回读校验）：\n")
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
            TipBusy("正在写回标定寄存器…");
            try
            {
                if (fitPack)
                {
                    link = null;
                }
                if (link != null)
                {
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
                    wrote = await Task.Run(() => link.WriteCalRegs(regs));
                    io = new t_ProbeCalIo();
                    io.Ok = wrote ? regs.Count : 0;
                    io.Fail = wrote ? 0 : regs.Count;
                    io.Msg = wrote
                        ? ("无线写回 " + regs.Count.ToString(CultureInfo.InvariantCulture) + " 个寄存器")
                        : "无线写回失败";
                    if (wrote)
                    {
                        ReadBackAsync();
                    }
                }
                else
                {
                io = await Task.Run(() => ProbeCalPack.Write(Hub.Proto, pack, true));
                ApplyPackAdr(io);
                }
                Note("写回 " + io.Msg);
                AppLog("标定包导入 " + dlg.FileName + " " + io.Msg);
                TipBusy(io.Msg);
                Tip(io.Msg);
            }
            catch (Exception ex)
            {
                TipBusy("写回失败");
                Tip("写回失败: " + ex.Message);
                Note("写回失败: " + ex.Message);
            }
        }

        private void ApplyPackAdr(t_ProbeCalIo io)
        {
            switch ((io == null) || (io.NewAdr <= 0) || (Hub == null) || (Hub.Proto == null) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    Hub.Proto.SetSlaveId(io.NewAdr);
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

        private void TipBusy(string s)
        {
            switch (LblPhase != null ? 1 : 0)
            {
                case 1:
                    LblPhase.Text = s;
                    break;
                default:
                    break;
            }
        }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            switch (ChkAuto.IsChecked == true ? 1 : 0)
            {
                case 0:
                    Tip("请先勾选「启用自动」；手动请用下方快捷打开原页面。");
                    return;
                default:
                    break;
            }
            switch (BeginRun() ? 1 : 0)
            {
                case 1:
                    Tick.Start();
                    break;
                default:
                    break;
            }
        }

        private void BtnGas_Click(object sender, RoutedEventArgs e)
        {
            GasAck = 1;
            BtnGas.IsEnabled = false;
            Note("已确认通气");
        }

        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            PauseOn = (PauseOn == 0) ? 1 : 0;
            BtnPause.Content = (PauseOn == 1) ? "继续" : "暂停";
            Note((PauseOn == 1) ? "已暂停" : "继续运行");
        }

        private void BtnAbort_Click(object sender, RoutedEventArgs e)
        {
            Fail("用户中止");
        }

        private void BtnDropStep_Click(object sender, RoutedEventArgs e)
        {
            switch (InASweep() ? 1 : 0)
            {
                case 1:
                    DropAStep();
                    return;
                default:
                    break;
            }
            switch ((InCSweep() || InDSweep()) ? 1 : 0)
            {
                case 1:
                    DropCStep();
                    return;
                default:
                    break;
            }
            switch (ViewKind() == "A" ? 1 : 0)
            {
                case 1:
                    DropAStep();
                    return;
                default:
                    break;
            }
            DropCStep();
        }

        private void BtnDropFirst_Click(object sender, RoutedEventArgs e)
        {
            switch (InASweep() ? 1 : 0)
            {
                case 1:
                    DropPtcFirst();
                    return;
                default:
                    break;
            }
            switch ((InCSweep() || InDSweep()) ? 1 : 0)
            {
                case 1:
                    DropFirstSaved();
                    return;
                default:
                    break;
            }
            switch (ViewKind() == "A" ? 1 : 0)
            {
                case 1:
                    DropPtcFirst();
                    return;
                default:
                    break;
            }
            DropFirstSaved();
        }

        private void BtnPtAll_Click(object sender, RoutedEventArgs e)
        {
            SetPtUseAll(true);
        }

        private void BtnPtNone_Click(object sender, RoutedEventArgs e)
        {
            SetPtUseAll(false);
        }

        private void BtnFitNow_Click(object sender, RoutedEventArgs e)
        {
            switch ((RunD == 1) || (DriftPts.Count > 0) ? 1 : 0)
            {
                case 1:
                    FitDriftClose(0);
                    return;
                default:
                    break;
            }
            switch (ViewKind() == "A" ? 1 : 0)
            {
                case 1:
                    RefitPtcKept();
                    return;
                default:
                    break;
            }
            FitCEarly();
        }

        private void BtnSaveDrift_Click(object sender, RoutedEventArgs e)
        {
            SaveDriftCsv();
        }

        private bool UseWireless()
        {
            if (WirelessLink() != null)
            {
                if ((Chk718 != null) && (Chk718.IsChecked != true))
                {
                    Chk718.IsChecked = true;
                }
                return true;
            }
            return (Chk718 != null) && (Chk718.IsChecked == true);
        }

        private DeviceHostClient WirelessLink()
        {
            Host718View view;
            view = Host718View.Active;
            if ((view == null) || (view.Link == null) || !view.Link.IsConnected)
            {
                return null;
            }
            return view.Link;
        }

        private bool SetTemp(double c, out string err)
        {
            DeviceHostClient link;
            int x10;
            err = "";
            if (!UseWireless())
            {
                return Hub.Tec.TrySetTemp(c, out err);
            }
            link = WirelessLink();
            if (link == null)
            {
                err = "718 未连接";
                return false;
            }
            x10 = (int)Math.Round(c * 10.0);
            if (!link.CmdSetTecX10(x10))
            {
                err = "无线设温失败";
                return false;
            }
            WantC = c;
            return true;
        }

        private void SyncCal()
        {
            string kind;
            DeviceHostClient link;
            if (!UseWireless())
            {
                return;
            }
            kind = "OFF";
            switch (Ph)
            {
                case t_Ph.A_Next:
                case t_Ph.C_Next:
                case t_Ph.C_Gas:
                    kind = "T";
                    break;
                case t_Ph.A_Wait:
                case t_Ph.A_Fit:
                    kind = "A";
                    break;
                case t_Ph.B_T0:
                case t_Ph.B_Gas:
                case t_Ph.B_Hold:
                case t_Ph.B_Samp:
                case t_Ph.B_Fit:
                    kind = "C";
                    break;
                case t_Ph.C_Wait:
                    kind = "C";
                    break;
                case t_Ph.C_Fit:
                    kind = "C";
                    break;
                default:
                    kind = "OFF";
                    break;
            }
            if (kind == CalSent)
            {
                return;
            }
            link = WirelessLink();
            if (link == null)
            {
                return;
            }
            if (kind == "OFF")
            {
                link.CmdCalOff();
            }
            else if (!link.CmdCal(kind, 1000))
            {
                Note("切换采样 " + kind + " 失败");
                return;
            }
            CalSent = kind;
        }

        /* 读寄存器会先停采样。扫温还没结束时再把采样开回去。 */
        private void ResumeCalAfterRead()
        {
            CalSent = "";
            SyncCal();
        }

        public void PushWireless(t_CalUc s)
        {
            short? ptc;
            bool amp;
            short ax;
            short ay;
            short raw;
            short tmod;
            if ((s == null) || !UseWireless())
            {
                return;
            }
            if (!double.IsNaN(WantC))
            {
                bool nearWant = Math.Abs(s.SetC - WantC) <= 0.15;
                bool nearStep = !double.IsNaN(StepTgt) && (Math.Abs(s.SetC - StepTgt) <= 0.55);
                if (!nearWant && !nearStep)
                {
                    return;
                }
            }
            ptc = null;
            amp = false;
            ax = 0;
            ay = 0;
            if (s.HasPtc && (s.Ptc >= 0))
            {
                ptc = (short)s.Ptc;
            }
            else if ((s.Kind == "A") && !s.MissA)
            {
                ptc = (short)s.A;
            }
            if (((s.Kind == "C") || ((s.Kind == "T") && s.HasPtc)) && !s.MissA && !s.MissB)
            {
                ay = (short)s.A;
                ax = (short)s.B;
                amp = true;
            }
            raw = (short)Math.Round(s.RawPpm * 100.0);
            tmod = (short)Math.Round(s.TmodC * 100.0);
            MonitorService.ApplyCalSample(Hub.State, s.RawPpm, s.TmodC, raw, tmod, ptc, s.ActC, amp, ax, ay);
        }

        private bool BeginRun()
        {
            string err;
            string plan;
            if (UseWireless())
            {
                if (WirelessLink() == null)
                {
                    Tip("请先在 718 设备页连接手持机");
                    return false;
                }
            }
            else
            {
                switch (Hub.Monitor.Mon_IsRunning ? 1 : 0)
                {
                    case 0:
                        Tip("718 未连接。请先在 718 设备页连接手持机；直连探头时才需要在通信页开始监控。");
                        return false;
                    default:
                        break;
                }
            }
            RunD = (ChkRunD.IsChecked == true) ? 1 : 0;
            RunB = 0;
            switch (RunD)
            {
                case 1:
                    RunA = 0;
                    RunC = 0;
                    break;
                default:
                    RunA = (ChkRunA.IsChecked == true) ? 1 : 0;
                    RunC = (ChkRunC.IsChecked == true) ? 1 : 0;
                    break;
            }
            switch (((RunA | RunC | RunD) == 0) ? 1 : 0)
            {
                case 1:
                    Tip("请勾选 PTC、通道扫温或温漂试验");
                    return false;
                default:
                    break;
            }
            switch (((RunA | RunB | RunC | RunD) != 0) && !UseWireless() && (Hub.Tec.IsConnected == false) ? 1 : 0)
            {
                case 1:
                    Tip("请先连接 TEC");
                    return false;
                default:
                    break;
            }
            WriteOn = 0;
            switch (LoadParams(out err) ? 1 : 0)
            {
                case 0:
                    Tip(err);
                    return false;
                default:
                    break;
            }
            Bins.Clear();
            ShowPtcGrid();
            FitPts.Clear();
            ClearResult();
            DriftClear();
            CalSent = "";
            WantC = double.NaN;
            StepTgt = double.NaN;
            Idx = 0;
            GasIdx = -1;
            PauseOn = 0;
            GasNeed = 0;
            GasAck = 0;
            BtnPause.Content = "暂停";
            switch (RunD)
            {
                case 1:
                    break;
                default:
                    lock (Hub.State.DataLock)
                    {
                        switch (RunB)
                        {
                            case 1:
                                Hub.State.Monitor.ChT0 = T0B;
                                break;
                            default:
                                break;
                        }
                        switch (RunC)
                        {
                            case 1:
                                Hub.State.Monitor.ChT0 = T0C;
                                break;
                            default:
                                break;
                        }
                        Hub.State.Monitor.FaCmode = MonitorService.FaModeFit;
                        Hub.State.Monitor.ChNeedRebuild = true;
                    }
                    break;
            }
            plan = "";
            plan += (RunA == 1) ? "PTC" : "";
            plan += (RunC == 1) ? ((plan.Length > 0) ? "+通道" : "通道") : "";
            plan += (RunD == 1) ? "温漂" : "";
            switch (RunD)
            {
                case 1:
                    Note("温漂试验开始。不改通道系数，不改 R0，不写探头。");
                    break;
                default:
                    Note("自动标定开始：步骤 " + plan);
                    break;
            }
            AskGas(0, "");
            switch (EnterFirst() ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    PaintProg();
                    return true;
            }
        }

        private bool LoadParams(out string err)
        {
            int n;
            err = "";
            TempsA = null;
            TempsC = null;
            Gases = null;
            switch (RunA)
            {
                case 1:
                    HoldA = ParseD(TxtAHold.Text, 240);
                    EpsA = ParseD(TxtAEps.Text, 0.2);
                    BinNeedA = ParseI(TxtABin.Text, 40);
                    HoldA = (HoldA < 10) ? 10 : HoldA;
                    EpsA = (EpsA < 0.05) ? 0.05 : EpsA;
                    BinNeedA = (BinNeedA < 10) ? 10 : BinNeedA;
                    n = ParseI(TxtASteps.Text, 11);
                    n = (n < 4) ? 4 : n;
                    n = (n > 30) ? 30 : n;
                    TempsA = BuildTemps(ParseD(TxtALo.Text, 25), ParseD(TxtAHi.Text, 45), n);
                    switch ((TempsA == null) || (TempsA.Length < 4) ? 1 : 0)
                    {
                        case 1:
                            err = "PTC 温度台阶无效";
                            return false;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (RunB)
            {
                case 1:
                    T0B = ParseD(TxtBT0.Text, 25);
                    EpsB = ParseD(TxtBEps.Text, 0.2);
                    HoldBT0 = ParseD(TxtBHoldT0.Text, 60);
                    HoldBGas = ParseD(TxtBHoldGas.Text, 45);
                    AvgB = ParseD(TxtBAvg.Text, 60);
                    EpsB = (EpsB < 0.05) ? 0.05 : EpsB;
                    HoldBT0 = (HoldBT0 < 5) ? 5 : HoldBT0;
                    HoldBGas = (HoldBGas < 5) ? 5 : HoldBGas;
                    AvgB = (AvgB < 5) ? 5 : AvgB;
                    Gases = ParseGases(TxtBGases.Text);
                    switch ((Gases == null) || (Gases.Length < 1) ? 1 : 0)
                    {
                        case 1:
                            err = "B 标气列表无效";
                            return false;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (RunC)
            {
                case 1:
                    T0C = ParseD(TxtCT0.Text, 25);
                    HoldC = ParseD(TxtCHold.Text, 240);
                    EpsC = ParseD(TxtCEps.Text, 0.2);
                    HoldC = (HoldC < 10) ? 10 : HoldC;
                    EpsC = (EpsC < 0.05) ? 0.05 : EpsC;
                    n = ParseI(TxtCSteps.Text, 11);
                    n = (n < 4) ? 4 : n;
                    n = (n > 30) ? 30 : n;
                    TempsC = BuildTemps(ParseD(TxtCLo.Text, 25), ParseD(TxtCHi.Text, 45), n);
                    switch ((TempsC == null) || (TempsC.Length < 4) ? 1 : 0)
                    {
                        case 1:
                            err = "通道温度台阶无效";
                            return false;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return true;
        }

        private bool EnterFirst()
        {
            string err;
            err = "";
            Joint = ((RunA == 1) && (RunC == 1)) ? 1 : 0;
            CoolOn = (ChkCool != null) && (ChkCool.IsChecked == true) ? 1 : 0;
            Descending = 0;
            switch (RunD)
            {
                case 1:
                    switch (EnterD(out err) ? 1 : 0)
                    {
                        case 0:
                            Tip(err);
                            return false;
                        default:
                            return true;
                    }
                default:
                    break;
            }
            switch (RunC)
            {
                case 1:
                    switch (EnterC(out err) ? 1 : 0)
                    {
                        case 0:
                            Tip(err);
                            return false;
                        default:
                            return true;
                    }
                default:
                    break;
            }
            switch (RunA)
            {
                case 1:
                    switch (EnterA(out err) ? 1 : 0)
                    {
                        case 0:
                            Tip(err);
                            return false;
                        default:
                            return true;
                    }
                default:
                    break;
            }
            switch (RunB)
            {
                case 1:
                    switch (EnterB(out err) ? 1 : 0)
                    {
                        case 0:
                            Tip(err);
                            return false;
                        default:
                            return true;
                    }
                default:
                    break;
            }
            Tip("无可用步骤");
            return false;
        }

        private bool EnterA(out string err)
        {
            err = "";
            CurHold = HoldA;
            CurEps = EpsA;
            Idx = 0;
            Bins.Clear();
            ShowPtcGrid();
            switch (SetTemp(TempsA[0], out err) ? 1 : 0)
            {
                case 0:
                    err = "TEC设温失败: " + err;
                    return false;
                default:
                    break;
            }
            Ph = t_Ph.A_Wait;
            StableSince = DateTime.MinValue;
            HoldUntil = DateTime.MinValue;
            SetPhase("PTC：目标 " + TempsA[0].ToString("0.##", CultureInfo.InvariantCulture) + " ℃，等待稳定…");
            Note("进入 PTC：台阶 " + TempsA.Length.ToString(CultureInfo.InvariantCulture)
                + " 点，停留 " + HoldA.ToString("0", CultureInfo.InvariantCulture)
                + " s，判稳 " + EpsA.ToString("0.##", CultureInfo.InvariantCulture) + " ℃");
            return true;
        }

        private bool EnterB(out string err)
        {
            err = "";
            CurHold = HoldBT0;
            CurEps = EpsB;
            GasIdx = -1;
            FitPts.Clear();
            switch (SetTemp(T0B, out err) ? 1 : 0)
            {
                case 0:
                    err = "TEC→T0 失败: " + err;
                    return false;
                default:
                    break;
            }
            Ph = t_Ph.B_T0;
            StableSince = DateTime.MinValue;
            HoldUntil = DateTime.MinValue;
            SetPhase("B 浓度：控温到 T0=" + T0B.ToString("0.##", CultureInfo.InvariantCulture));
            Note("进入 B：T0=" + T0B.ToString("0.##", CultureInfo.InvariantCulture)
                + " 标气 " + Gases.Length.ToString(CultureInfo.InvariantCulture) + " 档"
                + " 换气停留 " + HoldBGas.ToString("0", CultureInfo.InvariantCulture)
                + " s 采点 " + AvgB.ToString("0", CultureInfo.InvariantCulture) + " s");
            return true;
        }

        private bool EnterC(out string err)
        {
            err = "";
            CurHold = HoldC;
            CurEps = EpsC;
            Idx = 0;
            IrFixOk = 0;
            FixIrs.Clear();
            FixTecs.Clear();
            Ph = t_Ph.C_Gas;
            AskGas(1, "N2");
            SetPhase("请保持 N2，点「已通气」后一次采齐");
            Note("一趟采齐：先拟合 PTC 对 TEC，再按红外拟合通道并抓零点。红外对 TEC 的修正每次都给出。");
            return true;
        }

        private void AfterA()
        {
            string err;
            switch (RunB)
            {
                case 1:
                    switch (EnterB(out err) ? 1 : 0)
                    {
                        case 0:
                            Fail(err);
                            break;
                        default:
                            break;
                    }
                    return;
                default:
                    FinishDone();
                    break;
            }
        }

        private void AfterB()
        {
            FinishDone();
        }

        private void FinishDone()
        {
            RestoreDriftQuad();
            Ph = t_Ph.Done;
            Tick.Stop();
            AskGas(0, "");
            SetPhase("全部完成。手动页仍可复查；写探头请确认寄存器。");
            switch (((FitYOk == 1) || (FitXOk == 1)) && (FitBOk == 0) ? 1 : 0)
            {
                case 1:
                    Note("通道已拟合。下一步：到浓度算法页抓零点、采点，按所选标定拟合。");
                    switch (LblPrompt != null ? 1 : 0)
                    {
                        case 1:
                            LblPrompt.Text = "通道已拟合。请到浓度算法页抓零点、采点、拟合。";
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            Note("=== 标定流程结束 ===");
            SyncCal();
        }

        private void OnTick(object sender, EventArgs e)
        {
            switch ((PauseOn == 1) || (Ph == t_Ph.Idle) || (Ph == t_Ph.Done) || (Ph == t_Ph.Fail) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            SyncCal();
            switch (Ph)
            {
                case t_Ph.A_Wait:
                    StepAWait();
                    break;
                case t_Ph.A_Next:
                    StepANext();
                    break;
                case t_Ph.A_Fit:
                    StepAFit();
                    break;
                case t_Ph.B_T0:
                    StepBT0();
                    break;
                case t_Ph.B_Gas:
                    StepBGas();
                    break;
                case t_Ph.B_Hold:
                    StepBHold();
                    break;
                case t_Ph.B_Samp:
                    StepBSamp();
                    break;
                case t_Ph.B_Fit:
                    StepBFit();
                    break;
                case t_Ph.C_Gas:
                    StepCGas();
                    break;
                case t_Ph.C_Wait:
                    StepCWait();
                    break;
                case t_Ph.C_Next:
                    StepCNext();
                    break;
                case t_Ph.C_Fall:
                    StepCFall();
                    break;
                case t_Ph.C_Fit:
                    StepCFit();
                    break;
                case t_Ph.C_Blank:
                    StepCBlank();
                    break;
                case t_Ph.D_Gas:
                    StepDGas();
                    break;
                case t_Ph.D_Next:
                    StepDNext();
                    break;
                case t_Ph.D_Wait:
                    StepDWait();
                    break;
                case t_Ph.D_Fit:
                    StepDFit();
                    break;
                default:
                    break;
            }
            PaintProg();
            RefreshCalUi(0);
        }

        private void StepAWait()
        {
            double t;
            CurHold = HoldA;
            CurEps = EpsA;
            switch (StableAt(TempsA[Idx], out t) ? 1 : 0)
            {
                case 0:
                    SetPhase("PTC：" + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                        + " ℃  实际 " + t.ToString("0.00", CultureInfo.InvariantCulture) + " ℃");
                    break;
                default:
                    switch ((HoldUntil == DateTime.MinValue) && !TailFlat(0) ? 1 : 0)
                    {
                        case 1:
                            SetPhase("PTC 等走平 " + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                                + " 红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture));
                            break;
                        default:
                            ArmHold();
                            IngestBin();
                            switch (DateTime.Now >= HoldUntil ? 1 : 0)
                            {
                                case 1:
                                    Note("PTC 点完成 T=" + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                                    Idx++;
                                    Ph = t_Ph.A_Next;
                                    break;
                                default:
                                    SetPhase("PTC 保温… "
                                        + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s");
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private void StepANext()
        {
            string err;
            switch (Idx >= TempsA.Length ? 1 : 0)
            {
                case 1:
                    Ph = t_Ph.A_Fit;
                    break;
                default:
                    switch (SetTemp(TempsA[Idx], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("TEC设温失败: " + err);
                            break;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            Ph = t_Ph.A_Wait;
                            SetPhase("PTC：前往 " + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture) + " ℃");
                            break;
                    }
                    break;
            }
        }

        private void StepAFit()
        {
            double[] r;
            double[] t;
            double[] w;
            int n;
            t_FitAns ans;
            n = CollectBins(out r, out t, out w);
            ans = TempCorr.FitRt(r, t, w, n);
            switch (ans.Ok)
            {
                case 0:
                    Fail("PTC 拟合失败: " + ans.Msg);
                    break;
                default:
                    Note("PTC 拟合 OK " + ans.Msg);
                    KeepFitA(ans);
                    ShowPtcGrid();
                    switch (FillPtcUi != null ? 1 : 0)
                    {
                        case 1:
                            FillPtcUi(ans.K1, ans.K2, ans.K3);
                            break;
                        default:
                            break;
                    }
                    switch (WriteOn)
                    {
                        case 1:
                            WritePtc(ans.K1, ans.K2, ans.K3);
                            break;
                        default:
                            Note("PTC 已填 PTC 框（未写探头）");
                            break;
                    }
                    AfterA();
                    break;
            }
        }

        private void StepBT0()
        {
            double t;
            CurHold = HoldBT0;
            CurEps = EpsB;
            switch (StableAt(T0B, out t) ? 1 : 0)
            {
                case 0:
                    SetPhase("B 等待 T0 稳定 实际 " + t.ToString("0.00", CultureInfo.InvariantCulture));
                    break;
                default:
                    ArmHold();
                    switch (DateTime.Now >= HoldUntil ? 1 : 0)
                    {
                        case 1:
                            GasIdx = -1;
                            Ph = t_Ph.B_Gas;
                            AskGas(1, "N2（零点）");
                            SetPhase("B 请通 N2，稳定后点「已通气」");
                            break;
                        default:
                            SetPhase("B T0 停留… "
                                + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s");
                            break;
                    }
                    break;
            }
        }

        private void StepBGas()
        {
            switch (GasAck)
            {
                case 0:
                    return;
                default:
                    GasAck = 0;
                    AskGas(0, "");
                    HoldUntil = DateTime.Now.AddSeconds(HoldBGas);
                    SumFa = 0;
                    NFa = 0;
                    Ph = t_Ph.B_Hold;
                    SetPhase((GasIdx < 0) ? "B 通 N2 后停留采零点…" : ("B 通 "
                        + Gases[GasIdx].ToString("G4", CultureInfo.InvariantCulture) + " ppm 后停留采点…"));
                    break;
            }
        }

        private void StepBHold()
        {
            AccFa();
            switch (DateTime.Now >= HoldUntil ? 1 : 0)
            {
                case 0:
                    SetPhase("B 换气后停留 "
                        + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s");
                    break;
                default:
                    SampUntil = DateTime.Now.AddSeconds(AvgB);
                    SumFa = 0;
                    NFa = 0;
                    Ph = t_Ph.B_Samp;
                    SetPhase("B 采点窗 " + AvgB.ToString("0", CultureInfo.InvariantCulture) + " s");
                    break;
            }
        }

        private void StepBSamp()
        {
            double med;
            AccFa();
            switch (DateTime.Now >= SampUntil ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    med = (NFa > 0) ? (SumFa / NFa) : double.NaN;
                    switch (GasIdx < 0 ? 1 : 0)
                    {
                        case 1:
                            switch (GrabZero() ? 1 : 0)
                            {
                                case 0:
                                    Fail("抓零点失败：比值无效，请确认 N2 与通道幅值");
                                    return;
                                default:
                                    Note("B 已抓零点 R0=" + Hub.State.Monitor.FaRZero.ToString("G6", CultureInfo.InvariantCulture));
                                    GasIdx = 0;
                                    Ph = t_Ph.B_Gas;
                                    AskGas(1, Gases[0].ToString("G4", CultureInfo.InvariantCulture) + " ppm");
                                    SetPhase("B 请通 " + Gases[0].ToString("G4", CultureInfo.InvariantCulture) + " ppm");
                                    break;
                            }
                            break;
                        default:
                            switch ((double.IsNaN(med) || (Math.Abs(med) < 1.0e-12)) ? 1 : 0)
                            {
                                case 1:
                                    Fail("采点 FA 无效");
                                    return;
                                default:
                                    PushFitPt(Gases[GasIdx], med);
                                    Note("B 采点 " + Gases[GasIdx].ToString("G4", CultureInfo.InvariantCulture)
                                        + " ppm FA=" + med.ToString("G6", CultureInfo.InvariantCulture));
                                    GasIdx++;
                                    switch (GasIdx >= Gases.Length ? 1 : 0)
                                    {
                                        case 1:
                                            Ph = t_Ph.B_Fit;
                                            break;
                                        default:
                                            Ph = t_Ph.B_Gas;
                                            AskGas(1, Gases[GasIdx].ToString("G4", CultureInfo.InvariantCulture) + " ppm");
                                            SetPhase("B 请通 " + Gases[GasIdx].ToString("G4", CultureInfo.InvariantCulture) + " ppm");
                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private void StepBFit()
        {
            double[] x;
            double[] y;
            double den;
            int n;
            int i;
            t_FaFitAns ans;
            n = FitPts.Count;
            x = new double[n];
            y = new double[n];
            for (i = 0; i < n; i++)
            {
                x[i] = FitPts[i].FaP;
                den = MonitorService.FaDens(Hub.State.Monitor, FitPts[i].Temp);
                y[i] = double.IsNaN(den) ? double.NaN : (FitPts[i].Gas / den);
            }
            ans = MonitorService.FitFaPoly(x, y, n);
            switch (ans.Ok)
            {
                case 0:
                    Fail("浓度拟合失败: " + ans.Msg);
                    break;
                default:
                    lock (Hub.State.DataLock)
                    {
                        Hub.State.Monitor.FaFitA = ans.A;
                        Hub.State.Monitor.FaFitB = ans.B;
                        Hub.State.Monitor.FaK0 = ans.C;
                        Hub.State.Monitor.FaFitPts.Clear();
                        Hub.State.Monitor.FaFitPts.AddRange(FitPts);
                    }
                    switch (FillPolyUi != null ? 1 : 0)
                    {
                        case 1:
                            FillPolyUi(ans.A, ans.B, ans.C);
                            break;
                        default:
                            break;
                    }
                    KeepFitB(ans);
                    Note("B 拟合 OK a=" + ans.A.ToString("G5", CultureInfo.InvariantCulture)
                        + " b=" + ans.B.ToString("G5", CultureInfo.InvariantCulture)
                        + " c=" + ans.C.ToString("G5", CultureInfo.InvariantCulture));
                    switch (WriteOn)
                    {
                        case 1:
                            WritePoly(ans.A, ans.B, ans.C);
                            break;
                        default:
                            Note("B 已填 a/b/c 框（未写探头）");
                            break;
                    }
                    AfterB();
                    break;
            }
        }

        private void StepCGas()
        {
            string err;
            switch (GasAck)
            {
                case 0:
                    return;
                default:
                    GasAck = 0;
                    AskGas(0, "");
                    CurHold = HoldC;
                    CurEps = EpsC;
                    switch (HeatTo(TempsC[0], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("设温失败: " + err);
                            break;
                        default:
                            Idx = 0;
                            Descending = 0;
                            CoastReset();
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            StepArm = DateTime.Now;
                            ChReset();
                            Ph = t_Ph.C_Wait;
                            SetPhase("通道扫温：目标 " + TempsC[0].ToString("0.##", CultureInfo.InvariantCulture));
                            break;
                    }
                    break;
            }
        }

        private void StepCWait()
        {
            double t;
            string coast;
            TouchStep();
            CurHold = HoldC;
            CurEps = EpsC;
            OverTempCut();
            coast = CoastApproach();
            switch ((DateTime.Now - StepArm).TotalMinutes > 15.0 ? 1 : 0)
            {
                case 1:
                    switch (KeepWirelessStep("无线本档未走平，按已有点记入 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture)) ? 1 : 0)
                    {
                        case 1:
                            return;
                        default:
                            SkipCStep("通道扫温超时未走平，跳过 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                            return;
                    }
                default:
                    break;
            }
            switch ((UseWireless() && (HoldUntil != DateTime.MinValue)) ? 1 : 0)
            {
                case 1:
                    t = Hub.State.Monitor.PendingTecTemp;
                    break;
                default:
                    switch (StableAt(TempsC[Idx], out t) ? 1 : 0)
                    {
                        case 0:
                            ChReset();
                            SetPhase("升温 目标 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                                + " 红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture)
                                + " TEC " + t.ToString("0.00", CultureInfo.InvariantCulture)
                                + coast);
                            return;
                        default:
                            break;
                    }
                    break;
            }
            switch (UseWireless() ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (TailFlat(1) ? 1 : 0)
                    {
                        case 0:
                            switch (HoldUntil == DateTime.MinValue ? 1 : 0)
                            {
                                case 1:
                                    ChReset();
                                    SetPhase("等走平 目标 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                                        + " 红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture)
                                        + coast);
                                    return;
                                default:
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
            }
            AccPlateau();
            ArmHold();
            switch (DateTime.Now >= HoldUntil ? 1 : 0)
            {
                case 1:
                    FlushPlateau(t);
                    switch (Descending)
                    {
                        case 1:
                            Idx--;
                            break;
                        default:
                            Idx++;
                            break;
                    }
                    Ph = t_Ph.C_Next;
                    break;
                default:
                    SetPhase("保温… "
                        + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s"
                        + " 红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture)
                        + coast);
                    break;
            }
        }

        private void StepCNext()
        {
            string err;
            TouchStep();
            switch (Descending)
            {
                case 1:
                    switch (Idx < 0 ? 1 : 0)
                    {
                        case 1:
                            EndCSweep();
                            return;
                        default:
                            switch (TecSwitch(false, out err) ? 1 : 0)
                            {
                                case 0:
                                    Note("关 TEC 失败，跳过降温: " + err);
                                    EndCSweep();
                                    return;
                                default:
                                    StepArm = DateTime.Now;
                                    Ph = t_Ph.C_Fall;
                                    SetPhase("关 TEC 降温，目标 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                                    return;
                            }
                    }
                default:
                    break;
            }
            switch (Idx >= TempsC.Length ? 1 : 0)
            {
                case 1:
                    switch ((CoolOn == 1) && (TempsC.Length > 1) ? 1 : 0)
                    {
                        case 1:
                            Descending = 1;
                            Idx = TempsC.Length - 2;
                            switch (TecSwitch(false, out err) ? 1 : 0)
                            {
                                case 0:
                                    Note("关 TEC 失败，只保留升温: " + err);
                                    EndCSweep();
                                    return;
                                default:
                                    StepArm = DateTime.Now;
                                    Ph = t_Ph.C_Fall;
                                    SetPhase("升温结束，关 TEC 降温到 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                                    return;
                            }
                        default:
                            EndCSweep();
                            return;
                    }
                default:
                    break;
            }
            switch (HeatTo(TempsC[Idx], out err) ? 1 : 0)
            {
                case 0:
                    Fail("设温失败: " + err);
                    break;
                default:
                    StableSince = DateTime.MinValue;
                    HoldUntil = DateTime.MinValue;
                    StepArm = DateTime.Now;
                    ChReset();
                    if (Descending == 0)
                    {
                        CoastReset();
                    }
                    Ph = t_Ph.C_Wait;
                    break;
            }
        }

        private void StepCFall()
        {
            string err;
            double t;
            TouchStep();
            t = Hub.State.Monitor.PendingTecTemp;
            switch (double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    t = IrNow();
                    break;
                default:
                    break;
            }
            switch ((DateTime.Now - StepArm).TotalMinutes > 20.0 ? 1 : 0)
            {
                case 1:
                    Note("降温超时，跳过 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                    Idx--;
                    Ph = t_Ph.C_Next;
                    return;
                default:
                    break;
            }
            switch (t <= (TempsC[Idx] + EpsC) ? 1 : 0)
            {
                case 1:
                    switch (HeatTo(TempsC[Idx], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("降温后保温失败: " + err);
                            return;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            StepArm = DateTime.Now;
                            ChReset();
                            Ph = t_Ph.C_Wait;
                            SetPhase("降到 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture) + "，开始保温");
                            break;
                    }
                    break;
                default:
                    SetPhase("降温中 目标 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                        + " 当前 " + t.ToString("0.00", CultureInfo.InvariantCulture));
                    break;
            }
        }

        private int PlateauNeed()
        {
            return UseWireless() ? 1 : 3;
        }

        /* 无线不要求走平。没有累计点时先抓当前这一拍，有温度或两个通道就记成一档。 */
        private bool KeepWirelessStep(string why)
        {
            double tec;
            if (!UseWireless())
            {
                return false;
            }
            if ((ChTs.Count < 1) && (HoldIr.Count < 1))
            {
                AccPlateau();
            }
            if ((ChTs.Count < 1) && (HoldIr.Count < 1))
            {
                return false;
            }
            tec = Hub.State.Monitor.PendingTecTemp;
            if (double.IsNaN(tec))
            {
                tec = 0;
            }
            Note(why);
            FlushPlateau(tec);
            switch (Descending)
            {
                case 1:
                    Idx--;
                    break;
                default:
                    Idx++;
                    break;
            }
            Ph = t_Ph.C_Next;
            return true;
        }

        private void SkipCStep(string why)
        {
            Note(why);
            ChReset();
            switch (Descending)
            {
                case 1:
                    Idx--;
                    break;
                default:
                    Idx++;
                    break;
            }
            Ph = t_Ph.C_Next;
        }

        private void EndCSweep()
        {
            EndCSweep("最后一档已走平，停在这一档拟合，不再降回 T0。");
        }

        private void EndCSweep(string why)
        {
            FitIrTec();
            Note(why);
            StepTgt = double.NaN;
            WantC = double.NaN;
            BlankCs.Clear();
            ChSeen = DateTime.MinValue;
            StepArm = DateTime.Now;
            Ph = t_Ph.C_Fit;
        }

        private void AccPlateau()
        {
            t_MonitorBuf m;
            DateTime ts;
            double tec;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                if (double.IsNaN(m.PendingTemp))
                {
                    return;
                }
                ts = (m.TimeStamps.Count > 0) ? m.TimeStamps[m.TimeStamps.Count - 1] : DateTime.MinValue;
                if ((ts != DateTime.MinValue) && (ts == ChSeen))
                {
                    return;
                }
                ChSeen = ts;
                tec = m.PendingTecTemp;
                if (!double.IsNaN(tec))
                {
                    HoldIr.Add(m.PendingTemp);
                    HoldTec.Add(tec);
                }
                if (!double.IsNaN(m.PendingPa0) && !double.IsNaN(m.PendingPa1))
                {
                    ChTs.Add(m.PendingTemp);
                    ChRs.Add(m.HasPendingPtc ? (double)(ushort)m.PendingPtcRaw : double.NaN);
                    ChYs.Add(m.PendingPa0);
                    ChXs.Add(m.PendingPa1);
                    ChCs.Add(m.PendingConc);
                }
            }
            if (RunA == 1)
            {
                IngestBin();
            }
        }

        private void FlushPlateau(double tecNow)
        {
            if (HoldIr.Count >= PlateauNeed())
            {
                FixIrs.Add(MedMean(HoldIr));
                FixTecs.Add(MedMean(HoldTec));
            }
            else
            {
                Note("红外温度档有效点不足");
            }
            HoldIr.Clear();
            HoldTec.Clear();
            FlushCh();
            Note("温段完成 目标 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                + " 红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture)
                + " TEC " + tecNow.ToString("0.00", CultureInfo.InvariantCulture)
                + " 浓度档 " + ChPts.Count.ToString(CultureInfo.InvariantCulture));
        }

        private void AccFix()
        {
            t_MonitorBuf m;
            DateTime ts;
            double tec;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                tec = m.PendingTecTemp;
                if (double.IsNaN(m.PendingTemp) || double.IsNaN(tec))
                {
                    return;
                }
                ts = (m.TimeStamps.Count > 0) ? m.TimeStamps[m.TimeStamps.Count - 1] : DateTime.MinValue;
                if ((ts != DateTime.MinValue) && (ts == ChSeen))
                {
                    return;
                }
                ChSeen = ts;
                ChTs.Add(m.PendingTemp);
                ChYs.Add(tec);
            }
        }

        private void FlushFix()
        {
            switch (ChTs.Count < 3 ? 1 : 0)
            {
                case 1:
                    Note("温度档有效点不足");
                    ChReset();
                    return;
                default:
                    FixIrs.Add(MedMean(ChTs));
                    FixTecs.Add(MedMean(ChYs));
                    ChReset();
                    break;
            }
        }

        /* 红外对 TEC。每次都拟合。不改通道温度，也不因偏差停掉后面的拟合。 */
        private void FitIrTec()
        {
            int n;
            int i;
            double sir;
            double stec;
            double sir2;
            double sc;
            double den;
            double k;
            double b;
            double e;
            double worst;
            n = FixIrs.Count;
            IrFixOk = 0;
            switch ((n < 4) || (n != FixTecs.Count) ? 1 : 0)
            {
                case 1:
                    Note("红外–TEC 点不足，温度修正未拟合");
                    ShowRegs(null);
                    return;
                default:
                    break;
            }
            sir = 0;
            stec = 0;
            sir2 = 0;
            sc = 0;
            for (i = 0; i < n; i++)
            {
                sir += FixIrs[i];
                stec += FixTecs[i];
                sir2 += FixIrs[i] * FixIrs[i];
                sc += FixIrs[i] * FixTecs[i];
            }
            den = (n * sir2) - (sir * sir);
            switch (Math.Abs(den) < 1.0e-6 ? 1 : 0)
            {
                case 1:
                    Note("红外温度没有拉开，温度修正未拟合");
                    ShowRegs(null);
                    return;
                default:
                    break;
            }
            k = ((n * sc) - (sir * stec)) / den;
            b = (stec - (k * sir)) / n;
            worst = 0;
            for (i = 0; i < n; i++)
            {
                e = Math.Abs(((k * FixIrs[i]) + b) - FixTecs[i]);
                worst = (e > worst) ? e : worst;
            }
            IrFixK = k;
            IrFixB = b;
            IrFixWorst = worst;
            IrFixOk = 1;
            Note("温度修正 TEC=" + k.ToString("0.0000", CultureInfo.InvariantCulture)
                + "*红外+" + b.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃，最大偏差 " + worst.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃。通道仍用红外。");
            PushIrHist();
            ShowRegs(null);
        }

        private bool HeatTo(double c, out string err)
        {
            switch (TecSwitch(true, out err) ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    switch (SetTemp(c, out err) ? 1 : 0)
                    {
                        case 0:
                            return false;
                        default:
                            TecCut = 0;
                            return true;
                    }
            }
        }

        private bool TecSwitch(bool on, out string err)
        {
            DeviceHostClient link;
            err = "";
            switch (UseWireless() ? 1 : 0)
            {
                case 1:
                    link = WirelessLink();
                    switch (link == null ? 1 : 0)
                    {
                        case 1:
                            err = "718 未连接";
                            return false;
                        default:
                            break;
                    }
                    switch (link.CmdSetTecSw(on) ? 1 : 0)
                    {
                        case 0:
                            err = on ? "无线开 TEC 失败" : "无线关 TEC 失败";
                            return false;
                        default:
                            return true;
                    }
                default:
                    return Hub.Tec.TrySwitch(on, out err);
            }
        }

        private bool TailFlat(int needAmp)
        {
            t_MonitorBuf m;
            int n;
            int i0;
            int i;
            double t0;
            double t1;
            double y0;
            double y1;
            double span;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = m.TimeStamps.Count;
                switch ((n < 4) || (m.Temperature.Count < n) ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        break;
                }
                switch ((needAmp == 1) && (m.Pa0.Count < n) ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        break;
                }
                i = n - 1;
                i0 = i;
                while ((i0 > 0) && ((m.TimeStamps[i] - m.TimeStamps[i0]).TotalSeconds < 20.0))
                {
                    i0--;
                }
                switch ((m.TimeStamps[i] - m.TimeStamps[i0]).TotalSeconds < 15.0 ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        break;
                }
                t0 = m.Temperature[i0];
                t1 = m.Temperature[i];
                switch (double.IsNaN(t0) || double.IsNaN(t1) ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        break;
                }
                switch (needAmp)
                {
                    case 1:
                        y0 = m.Pa0[i0];
                        y1 = m.Pa0[i];
                        switch (double.IsNaN(y0) || double.IsNaN(y1) ? 1 : 0)
                        {
                            case 1:
                                return false;
                            default:
                                break;
                        }
                        span = Math.Abs(y1);
                        span = (span < 1.0) ? 1.0 : span;
                        return (Math.Abs(t1 - t0) <= 0.05) && (Math.Abs(y1 - y0) <= Math.Max(8.0, 0.003 * span));
                    default:
                        return Math.Abs(t1 - t0) <= 0.05;
                }
            }
        }

        private double IrNow()
        {
            double t;
            t = Hub.State.Monitor.PendingTemp;
            switch (double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    t = Hub.State.Monitor.LastTemperature;
                    break;
                default:
                    break;
            }
            return t;
        }

        private string ChIrAt(int i)
        {
            string s;
            s = "—";
            switch ((i >= 0) && (i < ChPts.Count) ? 1 : 0)
            {
                case 1:
                    s = ChPts[i].T.ToString("0.00", CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return s;
        }

        private void ZeroAtT0()
        {
            int i;
            int best;
            double d;
            double bestD;
            double yHat;
            double yStar;
            double xHat;
            double xStar;
            double ratio;
            t_ChPt p;
            best = -1;
            bestD = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (!ChPts[i].Use)
                {
                    continue;
                }
                d = Math.Abs(ChPts[i].T - T0C);
                switch ((best < 0) || (d < bestD) ? 1 : 0)
                {
                    case 1:
                        best = i;
                        bestD = d;
                        break;
                    default:
                        break;
                }
            }
            switch ((best < 0) || ((FitYOk == 0) && (FitXOk == 0)) ? 1 : 0)
            {
                case 1:
                    Note("没有靠近 T0 的通道点，未抓零点");
                    return;
                default:
                    break;
            }
            p = ChPts[best];
            yStar = p.Y;
            xStar = p.X;
            switch (FitYOk)
            {
                case 1:
                    TempCorr.AmpEval(TempCorr.ModeRat, p.Y, p.T, T0C, FitY0, FitY1, FitY2, out yHat, out yStar);
                    break;
                default:
                    break;
            }
            switch (FitXOk)
            {
                case 1:
                    TempCorr.AmpEval(TempCorr.ModeRat, p.X, p.T, T0C, FitX0, FitX1, FitX2, out xHat, out xStar);
                    break;
                default:
                    break;
            }
            switch ((Math.Abs(yStar) < 1.0e-9) || double.IsNaN(yStar) || double.IsNaN(xStar) ? 1 : 0)
            {
                case 1:
                    Note("补偿后比值无效，未抓零点");
                    return;
                default:
                    break;
            }
            ratio = xStar / yStar;
            FitZeroOk = 1;
            FitZero = ratio;
            Hub.State.Monitor.FaRZero = ratio;
            Note("零点 ZERO=" + ratio.ToString("G6", CultureInfo.InvariantCulture)
                + "  红外 " + p.T.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃  距 T0 " + bestD.ToString("0.00", CultureInfo.InvariantCulture) + "℃");
            PushZeroHist(p.T, ratio, xStar, yStar);
            ShowRegs(null);
        }

        private void BtnConcZero_Click(object sender, RoutedEventArgs e)
        {
            RunConc("zero");
        }

        private void BtnConcAdd_Click(object sender, RoutedEventArgs e)
        {
            RunConc("add");
        }

        private void BtnConcFit_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            RunConc("fit");
            m = Hub.State.Monitor;
            switch ((Math.Abs(m.FaFitA) + Math.Abs(m.FaFitB) + Math.Abs(m.FaK0)) > 0 ? 1 : 0)
            {
                case 1:
                    FitBOk = 1;
                    FitBA = m.FaFitA;
                    FitBB = m.FaFitB;
                    FitBC = m.FaK0;
                    ShowRegs(null);
                    break;
                default:
                    break;
            }
            PaintConc();
        }

        private void BtnConcClr_Click(object sender, RoutedEventArgs e)
        {
            RunConc("clr");
        }

        private void RunConc(string op)
        {
            string gas;
            string sec;
            gas = "";
            sec = "";
            switch (ConcDo == null ? 1 : 0)
            {
                case 1:
                    Note("浓度操作未接上");
                    return;
                default:
                    ConcDo(op, gas, sec);
                    PaintConc();
                    break;
            }
        }

        private void PaintConc()
        {
            t_MonitorBuf m;
            int n;
            m = Hub.State.Monitor;
            n = (m.FaFitPts == null) ? 0 : m.FaFitPts.Count;
            switch (LblConc == null ? 1 : 0)
            {
                case 0:
                    LblConc.Text = "R0=" + m.FaRZero.ToString("G6", CultureInfo.InvariantCulture)
                        + "  采点 " + n.ToString(CultureInfo.InvariantCulture)
                        + "  " + ConcWriteNote(m);
                    break;
                default:
                    break;
            }
        }

        private void RefitKept()
        {
            ApplyChPtcTemp();
            double[] y;
            double[] x;
            double[] ty;
            double[] tx;
            int n;
            int i;
            int k;
            t_FitAns yAns;
            t_FitAns xAns;
            t_MonitorBuf m;
            n = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (ChPts[i].Use)
                {
                    n++;
                }
            }
            if (n < 4)
            {
                Note("参加拟合 " + n.ToString(CultureInfo.InvariantCulture) + " 档，还不到 4 档");
                DrawCal();
                return;
            }
            y = new double[n];
            x = new double[n];
            ty = new double[n];
            tx = new double[n];
            k = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (!ChPts[i].Use)
                {
                    continue;
                }
                y[k] = ChPts[i].Y;
                x[k] = ChPts[i].X;
                ty[k] = ChPts[i].T;
                tx[k] = ChPts[i].T;
                k++;
            }
            yAns = TempCorr.Fit(TempCorr.ModeRat, T0C, y, ty, n);
            xAns = TempCorr.Fit(TempCorr.ModeRat, T0C, x, tx, n);
            if ((yAns.Ok != 1) && (xAns.Ok != 1))
            {
                Note("重新拟合未完成: " + yAns.Msg + " | " + xAns.Msg);
                DrawCal();
                return;
            }
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                m.ChMode = TempCorr.ModeRat;
                m.ChT0 = T0C;
                m.ChEn = true;
                m.ChToFa = true;
                if (yAns.Ok == 1)
                {
                    m.Pa0Y0 = yAns.Y0;
                    m.Pa0K1 = yAns.K1;
                    m.Pa0K2 = yAns.K2;
                }
                if (xAns.Ok == 1)
                {
                    m.Pa1X0 = xAns.Y0;
                    switch (SweepIsZero())
                    {
                        case 1:
                            m.Pa1K1 = xAns.K1;
                            break;
                        default:
                            break;
                    }
                    m.Pa1K2 = xAns.K2;
                }
                m.ChNeedRebuild = true;
            }
            if (FillChUi != null)
            {
                FillChUi(T0C, m.Pa0Y0, m.Pa0K1, m.Pa0K2, m.Pa1X0, m.Pa1K1, m.Pa1K2);
            }
            KeepFitC(yAns, xAns, 0);
            Note("已按勾选重新拟合，参加 " + n.ToString(CultureInfo.InvariantCulture) + " 档");
            switch (SweepIsZero())
            {
                case 0:
                    Note("本趟浓度不是零气，测量通道 a 保持原值，不写入 00E4–00EF 的 a。");
                    break;
                default:
                    break;
            }
        }

        /* 参加拟合的浓度中值大于 5 ppm 时，测量通道 a 只属于零气，不采用这次拟合。 */
        private int SweepIsZero()
        {
            List<double> cs;
            int i;
            int n;
            cs = new List<double>();
            for (i = 0; i < ChPts.Count; i++)
            {
                switch ((!ChPts[i].Use) || double.IsNaN(ChPts[i].C) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        cs.Add(ChPts[i].C);
                        break;
                }
            }
            n = cs.Count;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return 1;
                default:
                    break;
            }
            cs.Sort();
            return (cs[n / 2] <= 5.0) ? 1 : 0;
        }

        private void StepCFit()
        {
            t_MonitorBuf m;
            double[] y;
            double[] x;
            double[] ty;
            double[] tx;
            int n;
            int i;
            double wasY0;
            double wasY1;
            double wasY2;
            double wasX0;
            double wasX1;
            double wasX2;
            t_FitAns yAns;
            t_FitAns xAns;
            m = Hub.State.Monitor;
            wasY0 = m.Pa0Y0;
            wasY1 = m.Pa0K1;
            wasY2 = m.Pa0K2;
            wasX0 = m.Pa1X0;
            wasX1 = m.Pa1K1;
            wasX2 = m.Pa1K2;
            switch (Joint)
            {
                case 1:
                    FitJointA();
                    break;
                default:
                    break;
            }
            ApplyChPtcTemp();
            n = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (ChPts[i].Use)
                {
                    n++;
                }
            }
            if (n < 4)
            {
                Note("参加拟合 " + n.ToString(CultureInfo.InvariantCulture)
                    + " 档，共 " + ChPts.Count.ToString(CultureInfo.InvariantCulture)
                    + " 档。单点档默认不参加，勾上后会重新拟合。二阶至少 4 档。");
                ShowPtGrid();
                AfterC();
                return;
            }
            y = new double[n];
            x = new double[n];
            ty = new double[n];
            tx = new double[n];
            n = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (!ChPts[i].Use)
                {
                    continue;
                }
                y[n] = ChPts[i].Y;
                x[n] = ChPts[i].X;
                ty[n] = ChPts[i].T;
                tx[n] = ChPts[i].T;
                n++;
            }
            yAns = TempCorr.Fit(TempCorr.ModeRat, T0C, y, ty, n);
            xAns = TempCorr.Fit(TempCorr.ModeRat, T0C, x, tx, n);
            switch (((yAns.Ok == 1) || (xAns.Ok == 1)) ? 1 : 0)
            {
                case 0:
                    Note("通道拟合未完成: " + yAns.Msg + " | " + xAns.Msg);
                    AfterC();
                    break;
                default:
                    lock (Hub.State.DataLock)
                    {
                        m.ChMode = TempCorr.ModeRat;
                        m.ChT0 = T0C;
                        m.ChEn = true;
                        m.ChToFa = true;
                        switch (yAns.Ok)
                        {
                            case 1:
                                m.Pa0Y0 = yAns.Y0;
                                m.Pa0K1 = yAns.K1;
                                m.Pa0K2 = yAns.K2;
                                break;
                            default:
                                break;
                        }
                        switch (xAns.Ok)
                        {
                            case 1:
                                m.Pa1X0 = xAns.Y0;
                                switch (SweepIsZero())
                                {
                                    case 1:
                                        m.Pa1K1 = xAns.K1;
                                        break;
                                    default:
                                        break;
                                }
                                m.Pa1K2 = xAns.K2;
                                break;
                            default:
                                break;
                        }
                        m.ChNeedRebuild = true;
                    }
                    switch (FillChUi != null ? 1 : 0)
                    {
                        case 1:
                            FillChUi(T0C, m.Pa0Y0, m.Pa0K1, m.Pa0K2, m.Pa1X0, m.Pa1K1, m.Pa1K2);
                            break;
                        default:
                            break;
                    }
                    KeepFitC(yAns, xAns, 1);
                    switch (SweepIsZero())
                    {
                        case 1:
                            ZeroAtT0();
                            break;
                        default:
                            Note("本趟浓度不是零气，R0 不重抓。");
                            break;
                    }
                    Note("通道拟合完成 " + yAns.Msg + " | " + xAns.Msg);
                    switch (SweepIsZero())
                    {
                        case 0:
                            Note("本趟浓度不是零气，测量通道 a 保持原值，不写入 00E4–00EF 的 a。");
                            break;
                        default:
                            break;
                    }
                    Note("对比 本次 Y25=" + m.Pa0Y0.ToString("0.0", CultureInfo.InvariantCulture)
                        + " 拟合前 " + wasY0.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  m " + m.Pa0K1.ToString("G6", CultureInfo.InvariantCulture)
                        + " / " + wasY1.ToString("G6", CultureInfo.InvariantCulture)
                        + "  n " + m.Pa0K2.ToString("G6", CultureInfo.InvariantCulture)
                        + " / " + wasY2.ToString("G6", CultureInfo.InvariantCulture)
                        + "  X25=" + m.Pa1X0.ToString("0.0", CultureInfo.InvariantCulture)
                        + " 拟合前 " + wasX0.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  a " + m.Pa1K1.ToString("G6", CultureInfo.InvariantCulture)
                        + " / " + wasX1.ToString("G6", CultureInfo.InvariantCulture)
                        + "  b " + m.Pa1K2.ToString("G6", CultureInfo.InvariantCulture)
                        + " / " + wasX2.ToString("G6", CultureInfo.InvariantCulture));
                    Note(ChConcBand());
                    Note("未写入。确认比较表后点「写入探头」。单点档可在表里勾上再拟合。");
                    AfterC();
                    ReadBackAsync();
                    break;
            }
        }

        private void StepCBlank()
        {
            t_MonitorBuf m;
            DateTime ts;
            double c;
            m = Hub.State.Monitor;
            SetPhase("空跑 T0，剩余 "
                + Math.Max(0, HoldC - (DateTime.Now - StepArm).TotalSeconds).ToString("0", CultureInfo.InvariantCulture)
                + " s");
            switch ((DateTime.Now - StepArm).TotalSeconds >= HoldC ? 1 : 0)
            {
                case 1:
                    JudgeBlank();
                    AfterC();
                    return;
                default:
                    break;
            }
            lock (Hub.State.DataLock)
            {
                c = m.PendingConc;
                ts = (m.TimeStamps.Count > 0) ? m.TimeStamps[m.TimeStamps.Count - 1] : DateTime.MinValue;
                switch (double.IsNaN(c) || ((ts != DateTime.MinValue) && (ts == ChSeen)) ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        ChSeen = ts;
                        BlankCs.Add(c);
                        break;
                }
            }
        }

        private void JudgeBlank()
        {
            double noise;
            double span;
            noise = BandWidth(BlankCs, 0.025, 0.975);
            span = BandWidth(StepConc(), 0.0, 1.0);
            Noise95 = noise;
            Step100 = span;
            switch ((BlankCs.Count < 5) || double.IsNaN(noise) || double.IsNaN(span) ? 1 : 0)
            {
                case 1:
                    Note("空跑点不足，不能判断噪声");
                    SaveRun();
                    return;
                default:
                    break;
            }
            switch (span <= noise ? 1 : 0)
            {
                case 1:
                    Note("各档浓度 100% 宽度 " + span.ToString("0.00", CultureInfo.InvariantCulture)
                        + "，空跑 95% 宽度 " + noise.ToString("0.00", CultureInfo.InvariantCulture)
                        + "。残留没有大于空跑。");
                    break;
                default:
                    Note("各档浓度 100% 宽度 " + span.ToString("0.00", CultureInfo.InvariantCulture)
                        + "，大于空跑 95% 宽度 " + noise.ToString("0.00", CultureInfo.InvariantCulture)
                        + "。");
                    break;
            }
            SaveRun();
            NoteHist();
        }

        private List<double> StepConc()
        {
            List<double> xs;
            int i;
            xs = new List<double>();
            for (i = 0; i < ChPts.Count; i++)
            {
                switch (double.IsNaN(ChPts[i].C) ? 1 : 0)
                {
                    case 0:
                        xs.Add(ChPts[i].C);
                        break;
                    default:
                        break;
                }
            }
            return xs;
        }

        private static double BandWidth(List<double> src, double p0, double p1)
        {
            double[] b;
            int n;
            int i;
            int k;
            switch ((src == null) || (src.Count < 1) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            b = new double[src.Count];
            k = 0;
            for (i = 0; i < src.Count; i++)
            {
                switch (double.IsNaN(src[i]) ? 1 : 0)
                {
                    case 0:
                        b[k] = src[i];
                        k++;
                        break;
                    default:
                        break;
                }
            }
            n = k;
            switch (n < 2 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    Array.Resize(ref b, n);
                    Array.Sort(b);
                    return AtPct(b, p1) - AtPct(b, p0);
            }
        }

        private void AfterC()
        {
            FinishDone();
        }

        private void FitJointA()
        {
            double[] r;
            double[] t;
            double[] w;
            int n;
            t_FitAns ans;
            n = CollectBins(out r, out t, out w);
            ans = TempCorr.FitRt(r, t, w, n);
            switch (ans.Ok)
            {
                case 0:
                    Note("PTC 拟合失败: " + ans.Msg);
                    break;
                default:
                    Note("PTC 拟合 OK " + ans.Msg);
                    KeepFitA(ans);
                    ShowPtcGrid();
                    switch (FillPtcUi != null ? 1 : 0)
                    {
                        case 1:
                            FillPtcUi(ans.K1, ans.K2, ans.K3);
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private string ChConcBand()
        {
            List<double> xs;
            double[] b;
            int i;
            int n;
            xs = new List<double>();
            for (i = 0; i < ChPts.Count; i++)
            {
                switch (double.IsNaN(ChPts[i].C) ? 1 : 0)
                {
                    case 0:
                        xs.Add(ChPts[i].C);
                        break;
                    default:
                        break;
                }
            }
            n = xs.Count;
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return "浓度档不足，未算覆盖率";
                default:
                    b = xs.ToArray();
                    Array.Sort(b);
                    return "停稳浓度 中值 " + b[n / 2].ToString("0.00", CultureInfo.InvariantCulture)
                        + "  100% " + (b[n - 1] - b[0]).ToString("0.00", CultureInfo.InvariantCulture)
                        + "  95% " + (AtPct(b, 0.975) - AtPct(b, 0.025)).ToString("0.00", CultureInfo.InvariantCulture)
                        + "  90% " + (AtPct(b, 0.95) - AtPct(b, 0.05)).ToString("0.00", CultureInfo.InvariantCulture)
                        + "  50% " + (AtPct(b, 0.75) - AtPct(b, 0.25)).ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        private static double AtPct(double[] b, double p)
        {
            int i;
            i = (int)Math.Round((b.Length - 1) * p);
            i = (i < 0) ? 0 : i;
            i = (i >= b.Length) ? (b.Length - 1) : i;
            return b[i];
        }

        private void SaveRun()
        {
            StringBuilder sb;
            string dir;
            string name;
            int i;
            int adr;
            try
            {
                adr = Hub.Proto.SlaveId;
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", adr.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(dir);
                name = adr.ToString(CultureInfo.InvariantCulture) + "-" + DateTime.Now.ToString("yyyyMMdd-HH", CultureInfo.InvariantCulture) + ".json";
                name = Path.Combine(dir, name);
                switch (File.Exists(name) ? 1 : 0)
                {
                    case 1:
                        name = Path.Combine(dir, adr.ToString(CultureInfo.InvariantCulture) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json");
                        break;
                    default:
                        break;
                }
                sb = new StringBuilder();
                sb.Append("{\"addr\":").Append(adr.ToString(CultureInfo.InvariantCulture));
                sb.Append(",\"t0\":").Append(T0C.ToString("0.###", CultureInfo.InvariantCulture));
                sb.Append(",\"cool\":").Append(CoolOn.ToString(CultureInfo.InvariantCulture));
                sb.Append(",\"y25\":").Append(FitY0.ToString("0.###", CultureInfo.InvariantCulture));
                sb.Append(",\"noise95\":").Append(Noise95.ToString("0.###", CultureInfo.InvariantCulture));
                sb.Append(",\"step100\":").Append(Step100.ToString("0.###", CultureInfo.InvariantCulture));
                sb.Append(",\"steps\":[");
                for (i = 0; i < ChPts.Count; i++)
                {
                    switch (i > 0 ? 1 : 0)
                    {
                        case 1:
                            sb.Append(',');
                            break;
                        default:
                            break;
                    }
                    sb.Append("{\"t\":").Append(ChPts[i].T.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.Append(",\"traw\":").Append(ChPts[i].Traw.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.Append(",\"r\":").Append(double.IsNaN(ChPts[i].R) ? "null" : ChPts[i].R.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.Append(",\"y\":").Append(ChPts[i].Y.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.Append(",\"x\":").Append(ChPts[i].X.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.Append(",\"c\":").Append(ChPts[i].C.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.Append(",\"n\":").Append(ChPts[i].N.ToString(CultureInfo.InvariantCulture)).Append('}');
                }
                sb.Append("]}");
                File.WriteAllText(name, sb.ToString());
                Note("已留档 " + name);
            }
            catch (Exception ex)
            {
                Note("留档失败: " + ex.Message);
            }
        }

        private void NoteHist()
        {
            string dir;
            string[] files;
            int n;
            try
            {
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", Hub.Proto.SlaveId.ToString(CultureInfo.InvariantCulture));
                files = Directory.GetFiles(dir, "*.json");
                n = (files == null) ? 0 : files.Length;
                Note("这支探头已留档 " + n.ToString(CultureInfo.InvariantCulture) + " 次。写入前的系数已在上面的对比里。");
            }
            catch
            {
                Note("还没有这支探头的历史档案");
            }
        }

        private bool StableAt(double sp, out double t)
        {
            t = double.NaN;
            switch ((Hub.State.Monitor.HasPendingTec && !double.IsNaN(Hub.State.Monitor.PendingTecTemp)) ? 1 : 0)
            {
                case 1:
                    t = Hub.State.Monitor.PendingTecTemp;
                    switch (Math.Abs(t - sp) <= CurEps ? 1 : 0)
                    {
                        case 1:
                            return true;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            StableSince = DateTime.MinValue;
            HoldUntil = DateTime.MinValue;
            return false;
        }

        private void ArmHold()
        {
            switch (HoldUntil == DateTime.MinValue ? 1 : 0)
            {
                case 1:
                    StableSince = DateTime.Now;
                    HoldUntil = StableSince.AddSeconds(CurHold);
                    break;
                default:
                    break;
            }
        }

        private void IngestBin()
        {
            t_MonitorBuf m;
            int k;
            t_Bin b;
            m = Hub.State.Monitor;
            switch ((m.HasPendingPtc && m.HasPendingTec && !double.IsNaN(m.PendingTecTemp)) ? 1 : 0)
            {
                case 1:
                    k = (int)Math.Round(m.PendingTecTemp / 0.3);
                    switch (Bins.TryGetValue(k, out b) ? 1 : 0)
                    {
                        case 0:
                            b = new t_Bin();
                            Bins[k] = b;
                            break;
                        default:
                            break;
                    }
                    b.N++;
                    b.SumR += (ushort)m.PendingPtcRaw;
                    b.SumT += m.PendingTecTemp;
                    switch (b.N >= BinNeedA ? 1 : 0)
                    {
                        case 1:
                            ShowPtcGrid();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private int CollectBins(out double[] r, out double[] t, out double[] w)
        {
            List<double> rs;
            List<double> ts;
            List<double> ws;
            rs = new List<double>();
            ts = new List<double>();
            ws = new List<double>();
            foreach (t_Bin b in Bins.Values)
            {
                switch ((b != null) && (b.N >= BinNeedA) && b.Use ? 1 : 0)
                {
                    case 1:
                        rs.Add(b.R);
                        ts.Add(b.T);
                        ws.Add(b.N);
                        break;
                    default:
                        break;
                }
            }
            r = rs.ToArray();
            t = ts.ToArray();
            w = ws.ToArray();
            return r.Length;
        }

        private void AccFa()
        {
            double fa;
            t_MonitorBuf m;
            m = Hub.State.Monitor;
            fa = (m.ChEn && m.ChToFa) ? m.PendingFaStar : m.PendingFa;
            switch (double.IsNaN(fa) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    LastFa = fa;
                    SumFa += fa;
                    NFa++;
                    break;
            }
        }

        private bool GrabZero()
        {
            t_MonitorBuf m;
            RingBuffer<double> rBuf;
            double[] a;
            int win;
            int n;
            int i;
            int k;
            double med;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                rBuf = m.Ratio;
                n = (rBuf == null) ? 0 : rBuf.Count;
                win = 21;
                switch (n < 3 ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        win = (win > n) ? n : win;
                        a = new double[win];
                        k = 0;
                        for (i = n - win; i < n; i++)
                        {
                            switch (double.IsNaN(rBuf[i]) ? 1 : 0)
                            {
                                case 1:
                                    break;
                                default:
                                    a[k] = rBuf[i];
                                    k++;
                                    break;
                            }
                        }
                        switch (k < 3 ? 1 : 0)
                        {
                            case 1:
                                return false;
                            default:
                                break;
                        }
                        Array.Resize(ref a, k);
                        Array.Sort(a);
                        med = a[k / 2];
                        m.FaRZero = med;
                        return true;
                }
            }
        }

        private void PushFitPt(double gas, double faP)
        {
            t_FaFitPt pt;
            pt = new t_FaFitPt();
            pt.Gas = gas;
            pt.FaP = faP;
            pt.Temp = double.IsNaN(Hub.State.Monitor.PendingTemp)
                ? Hub.State.Monitor.LastTemperature : Hub.State.Monitor.PendingTemp;
            pt.N = NFa;
            FitPts.Add(pt);
        }

        private static int CopyAmpT(RingBuffer<double> amp, RingBuffer<double> temp, out double[] y, out double[] t)
        {
            int n;
            int i;
            int k;
            y = null;
            t = null;
            switch (((amp == null) || (temp == null)) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    n = (amp.Count < temp.Count) ? amp.Count : temp.Count;
                    y = new double[n];
                    t = new double[n];
                    k = 0;
                    for (i = 0; i < n; i++)
                    {
                        switch ((double.IsNaN(amp[i]) || double.IsNaN(temp[i])) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                y[k] = amp[i];
                                t[k] = temp[i];
                                k++;
                                break;
                        }
                    }
                    Array.Resize(ref y, k);
                    Array.Resize(ref t, k);
                    return k;
            }
        }

        private void WritePtc(double r25, double alpha, double beta)
        {
            int r;
            int a;
            short hi;
            ushort lo;
            try
            {
                r = (int)Math.Round(r25);
                r = (r < 0) ? 0 : r;
                r = (r > 65535) ? 65535 : r;
                a = TempCorr.PtcPackAlpha(alpha);
                TempCorr.PtcPackBeta(beta, out hi, out lo);
                WritePack(new ushort[]
                {
                    ModbusRegisterMap.KtyR25Addr,
                    ModbusRegisterMap.KtyAAddr,
                    ModbusRegisterMap.KtyBhAddr,
                    ModbusRegisterMap.KtyBlAddr
                }, new ushort[]
                {
                    (ushort)r,
                    (ushort)(short)a,
                    (ushort)hi,
                    lo
                });
                Note("已写 PTC 00E0–00E3");
            }
            catch (Exception ex)
            {
                Note("写 PTC 失败: " + ex.Message);
            }
        }

        private void WritePoly(double a, double b, double c)
        {
            WriteConcByMode();
        }

        private string ConcWriteNote(t_MonitorBuf m)
        {
            string s;
            s = "浓度 ";
            switch ((m != null) ? m.FaCmode : 0)
            {
                case MonitorService.FaModePhys:
                    s = s + "指数 Span=" + m.FaPhysSpan.ToString("G6", CultureInfo.InvariantCulture)
                        + "  b=" + m.FaPhysB.ToString("G6", CultureInfo.InvariantCulture)
                        + "  c=" + m.FaPhysC.ToString("G6", CultureInfo.InvariantCulture);
                    break;
                case MonitorService.FaModeSplit:
                    s = s + "双函数 低=" + m.SplitLoA.ToString("G6", CultureInfo.InvariantCulture)
                        + "/" + m.SplitLoB.ToString("G6", CultureInfo.InvariantCulture)
                        + "/" + m.SplitLoC.ToString("G6", CultureInfo.InvariantCulture)
                        + "  高=" + m.SplitHiSpan.ToString("G6", CultureInfo.InvariantCulture)
                        + "/" + m.SplitHiB.ToString("G6", CultureInfo.InvariantCulture)
                        + "/" + m.SplitHiC.ToString("G6", CultureInfo.InvariantCulture);
                    break;
                default:
                    s = s + "三次项 a=" + m.FaFitA.ToString("G6", CultureInfo.InvariantCulture)
                        + "  b=" + m.FaFitB.ToString("G6", CultureInfo.InvariantCulture)
                        + "  c=" + m.FaK0.ToString("G6", CultureInfo.InvariantCulture);
                    break;
            }
            return s;
        }

        private static int LoInvReady(t_MonitorBuf m)
        {
            switch (m == null ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    return ((Math.Abs(m.SplitLoA) > 0.05) && (Math.Abs(m.SplitHiSpan) > 0.05)) ? 1 : 0;
            }
        }

        private static bool CalWrOn(CheckBox box)
        {
            return (box != null) && (box.IsChecked == true);
        }

        private int ConcReady()
        {
            t_MonitorBuf m;
            int ok;
            ok = 0;
            m = (Hub != null) ? Hub.State.Monitor : null;
            switch (m == null ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            switch (m.FaCmode)
            {
                case MonitorService.FaModePhys:
                    ok = ((Math.Abs(m.FaPhysSpan) > 1.0e-12) || (Math.Abs(m.FaPhysB) > 1.0e-12)
                        || (m.FaGainPhys > 0)) ? 1 : 0;
                    break;
                case MonitorService.FaModeSplit:
                    ok = LoInvReady(m);
                    break;
                default:
                    ok = ((Math.Abs(m.FaFitA) + Math.Abs(m.FaFitB) + Math.Abs(m.FaK0)) > 0) ? 1 : 0;
                    break;
            }
            switch ((ok == 0) && (FitBOk == 1) ? 1 : 0)
            {
                case 1:
                    ok = 1;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private void WriteConcByMode()
        {
            t_MonitorBuf m;
            int model;
            try
            {
                m = Hub.State.Monitor;
                switch (m.FaCmode)
                {
                    case MonitorService.FaModePhys:
                        model = 0;
                        WriteInvRegs(m);
                        break;
                    case MonitorService.FaModeSplit:
                        model = 2;
                        WriteSplitRegs(m);
                        break;
                    default:
                        model = 1;
                        WritePolyRegs(m);
                        break;
                }
                WritePack(new ushort[] { ModbusRegisterMap.ConcModelAddr }, new ushort[] { (ushort)model });
            }
            catch (Exception ex)
            {
                Note("写浓度系数失败: " + ex.Message);
            }
        }

        private void WritePolyRegs(t_MonitorBuf m)
        {
            double a;
            double b;
            double c;
            a = (FitBOk == 1) ? FitBA : m.FaFitA;
            b = (FitBOk == 1) ? FitBB : m.FaFitB;
            c = (FitBOk == 1) ? FitBC : m.FaK0;
            switch (NewRegOn())
            {
                case 1:
                    WriteF32(ModbusRegisterMap.CalPolyAHAddr, a);
                    WriteF32(ModbusRegisterMap.CalPolyBHAddr, b);
                    WriteF32(ModbusRegisterMap.CalPolyCHAddr, c);
                    Note("已写三次项 0096–009B，006A=1");
                    break;
                default:
                    WriteI32(ModbusRegisterMap.PolyAHAddr, ModbusRegisterMap.PolyALAddr, a, ModbusRegisterMap.ConcTrimScale);
                    WriteI32(ModbusRegisterMap.PolyBHAddr, ModbusRegisterMap.PolyBLAddr, b, ModbusRegisterMap.ConcTrimScale);
                    WriteI32(ModbusRegisterMap.PolyCHAddr, ModbusRegisterMap.PolyCLAddr, c, ModbusRegisterMap.ConcTrimScale);
                    WritePack(new ushort[] { ModbusRegisterMap.FitAlphaAddr },
                        new ushort[] { (ushort)(short)Math.Round(m.FaAlphaFit * ModbusRegisterMap.ConcTrimScale) });
                    switch (m.FaGainFit > 0 ? 1 : 0)
                    {
                        case 1:
                            WritePack(new ushort[] { ModbusRegisterMap.FitGainAddr },
                                new ushort[] { (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(m.FaGainFit))) });
                            break;
                        default:
                            break;
                    }
                    Note("已写三次项 006C–0071、0072、0073，006A=1");
                    break;
            }
        }

        private void WriteInvRegs(t_MonitorBuf m)
        {
            switch (NewRegOn())
            {
                case 1:
                    WriteF32(ModbusRegisterMap.CalInvSpanHAddr, m.FaPhysSpan);
                    WriteF32(ModbusRegisterMap.CalInvBHAddr, m.FaPhysB);
                    WriteF32(ModbusRegisterMap.CalInvCHAddr, m.FaPhysC);
                    Note("已写指数 0090–0095，006A=0");
                    break;
                default:
                    switch (m.FaGainPhys > 0 ? 1 : 0)
                    {
                        case 1:
                            WritePack(new ushort[] { ModbusRegisterMap.FullAddr },
                                new ushort[] { (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(m.FaGainPhys))) });
                            break;
                        default:
                            break;
                    }
                    WritePack(new ushort[] { ModbusRegisterMap.ConcTrimAddr },
                        new ushort[] { (ushort)(short)Math.Round(m.FaAlphaPhys * ModbusRegisterMap.ConcTrimScale) });
                    Note("已写指数 0054、006B，006A=0");
                    break;
            }
        }

        private void WriteSplitRegs(t_MonitorBuf m)
        {
            ushort gas;
            gas = (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(((m.SplitGas > 1.0) ? m.SplitGas : 100.0) * 100.0)));
            WritePack(new ushort[] { ModbusRegisterMap.SegLoFsAddr }, new ushort[] { gas });
            switch (NewRegOn())
            {
                case 1:
                    WriteF32(ModbusRegisterMap.CalHiSpanHAddr, m.SplitHiSpan);
                    WriteF32(ModbusRegisterMap.CalHiBHAddr, m.SplitHiB);
                    WriteF32(ModbusRegisterMap.CalHiCHAddr, m.SplitHiC);
                    WriteF32(ModbusRegisterMap.CalLoSpanHAddr, m.SplitLoA);
                    WriteF32(ModbusRegisterMap.CalLoBHAddr, m.SplitLoB);
                    WriteF32(ModbusRegisterMap.CalLoCHAddr, m.SplitLoC);
                    switch (m.SplitLoKind == 0 ? 1 : 0)
                    {
                        case 1:
                            Note("已写双函数低段 00A2–00A7、高段 009C–00A1、007A，006A=2。低端三次项只留在上位机");
                            break;
                        default:
                            Note("已写双函数低段 00A2–00A7、高段 009C–00A1、007A，006A=2");
                            break;
                    }
                    break;
                default:
                    Note("已写双函数 007A，006A=2");
                    break;
            }
        }

        private async void BtnWriteFit_Click(object sender, RoutedEventArgs e)
        {
            t_MonitorBuf m;
            string ask;
            switch (((Ph != t_Ph.Idle) && (Ph != t_Ph.Done) && (Ph != t_Ph.Fail)) ? 1 : 0)
            {
                case 1:
                    Tip("向导正在运行，请先结束再写入");
                    return;
                default:
                    break;
            }
            switch ((UseWireless() && (WirelessLink() == null)) ? 1 : 0)
            {
                case 1:
                    Tip("请先在 718 设备页连接手持机");
                    return;
                default:
                    break;
            }
            switch ((!UseWireless() && (Hub.Proto.IsConnected == false)) ? 1 : 0)
            {
                case 1:
                    Tip("请先连接探头串口，或连接 718");
                    return;
                default:
                    break;
            }
            m = Hub.State.Monitor;
            ApplyHandCh(m);
            switch (((FitAOk == 0) && (ConcReady() == 0)
                && (Math.Abs(m.Pa0Y0) < 1.0e-6) && (Math.Abs(m.Pa1X0) < 1.0e-6)) ? 1 : 0)
            {
                case 1:
                    Tip("没有可写的拟合。请先完成 PTC/通道标定，或到浓度算法页拟合");
                    return;
                default:
                    break;
            }
            switch ((CalWrOn(ChkCalWrCh) || CalWrOn(ChkCalWrPtc) || CalWrOn(ChkCalWrConc)) ? 1 : 0)
            {
                case 0:
                    Tip("请先勾选要写入的组：通道、PTC 或浓度");
                    return;
                default:
                    break;
            }
            switch ((CalWrOn(ChkCalWrConc) && (Hub.State.Monitor.FaCmode == MonitorService.FaModeSplit)
                && (LoInvReady(Hub.State.Monitor) == 0)) ? 1 : 0)
            {
                case 1:
                    Tip("双函数写探头需要先拟合低端指数。低端三次项只留在上位机。");
                    return;
                default:
                    break;
            }
            switch (T0C > 1.0 ? 1 : 0)
            {
                case 0:
                    T0C = (m.ChT0 > 1.0) ? m.ChT0 : ParseD(TxtCT0.Text, 25);
                    break;
                default:
                    break;
            }
            ask = (UseWireless() ? "经无线写入探头？\n" : "写入探头？\n");
            ask = ask + "写入前会先把探头现在的寄存器存成标定包。\n";
            switch (CalWrOn(ChkCalWrCh) && ((Math.Abs(m.Pa0Y0) > 1.0e-6) || (Math.Abs(m.Pa1X0) > 1.0e-6)) ? 1 : 0)
            {
                case 1:
                    ask = ask + "通道 T0=" + T0C.ToString("0.00", CultureInfo.InvariantCulture)
                        + "℃  Y25=" + m.Pa0Y0.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  m=" + m.Pa0K1.ToString("G6", CultureInfo.InvariantCulture)
                        + "  n=" + m.Pa0K2.ToString("G6", CultureInfo.InvariantCulture)
                        + "  X25=" + m.Pa1X0.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  a=" + m.Pa1K1.ToString("G6", CultureInfo.InvariantCulture)
                        + "  b=" + m.Pa1K2.ToString("G6", CultureInfo.InvariantCulture) + "\n";
                    break;
                default:
                    break;
            }
            switch (CalWrOn(ChkCalWrPtc) && (FitAOk == 1) ? 1 : 0)
            {
                case 1:
                    ask = ask + "PTC R25=" + FitR25.ToString("0.0", CultureInfo.InvariantCulture)
                        + "  α=" + FitAlpha.ToString("G6", CultureInfo.InvariantCulture)
                        + "  β=" + FitBeta.ToString("G6", CultureInfo.InvariantCulture) + "\n";
                    break;
                default:
                    break;
            }
            switch (CalWrOn(ChkCalWrConc) && (ConcReady() == 1) ? 1 : 0)
            {
                case 1:
                    ask = ask + ConcWriteNote(m) + "\n";
                    break;
                default:
                    break;
            }
            ask = ask + WriteDiffNote();
            switch (MessageBox.Show(ask, "写入探头", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            WroteAddr.Clear();
            try
            {
                Note("写入前的寄存器已存成标定包 " + await SaveBeforePackAsync());
            }
            catch (Exception ex)
            {
                Tip("没能留下写入前的标定包，已取消写入。\n" + ex.Message);
                Note("取消写入: " + ex.Message);
                return;
            }
            switch (CalWrOn(ChkCalWrCh) && ((Math.Abs(m.Pa0Y0) > 1.0e-6) || (Math.Abs(m.Pa1X0) > 1.0e-6)) ? 1 : 0)
            {
                case 1:
                    WriteCh(m);
                    break;
                default:
                    break;
            }
            switch (CalWrOn(ChkCalWrPtc) && (FitAOk == 1) ? 1 : 0)
            {
                case 1:
                    WritePtc(FitR25, FitAlpha, FitBeta);
                    break;
                default:
                    break;
            }
            switch (CalWrOn(ChkCalWrConc) && (ConcReady() == 1) ? 1 : 0)
            {
                case 1:
                    WriteConcByMode();
                    break;
                default:
                    break;
            }
            await ReadBackAfterWriteAsync();
        }

        private async Task<string> SaveBeforePackAsync()
        {
            t_ProbeCalPack pack;
            DeviceHostClient link;
            int slave;
            int adr;
            string dir;
            string path;
            link = UseWireless() ? WirelessLink() : null;
            if (link != null)
            {
                pack = ProbeCalPack.FromReads(await Task.Run(() => link.ReadCalAll()));
                ResumeCalAfterRead();
            }
            else
            {
                slave = (Hub.Cfg != null) && (Hub.Cfg.Comm != null) ? Hub.Cfg.Comm.SlaveId : 248;
                pack = await ReadPackHeld(slave);
            }
            if ((pack == null) || (pack.Regs == null) || (pack.Regs.Count < 1))
            {
                throw new InvalidOperationException("没有读到寄存器");
            }
            if ((pack.Miss != null) && (pack.Miss.Count == pack.Regs.Count))
            {
                throw new InvalidOperationException("探头没有应答，不能把 0 当成旧值");
            }
            pack.Note = "写入新值之前的探头寄存器";
            BeforePack = pack;
            adr = ProbeAdrNow();
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", adr.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            path = Path.Combine(dir, adr.ToString(CultureInfo.InvariantCulture)
                + "-写入前-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                + ".json");
            FileAtom.Write(path, ProbeCalPack.ToJson(pack));
            ShowRegs(LastPack);
            return path;
        }

        private async Task ReadBackAfterWriteAsync()
        {
            t_ProbeCalPack pack;
            DeviceHostClient link;
            try
            {
                link = UseWireless() ? WirelessLink() : null;
                if (link != null)
                {
                    pack = ProbeCalPack.FromReads(await Task.Run(() => link.ReadCalAll()));
                    ResumeCalAfterRead();
                }
                else
                {
                    pack = await ReadWroteHeld();
                }
                ShowRegs(pack);
                Note("写入后回读 " + ReadText(pack));
            }
            catch (Exception ex)
            {
                ShowRegs(LastPack);
                Note("写入后回读失败，写入前的数仍在表里和标定包中: " + ex.Message);
            }
        }

        private void ApplyHandCh(t_MonitorBuf m)
        {
            double v;
            switch ((PnlHandCh == null) || (PnlHandCh.Visibility != Visibility.Visible) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            v = HandOr(TxtManT0, double.NaN);
            switch ((!double.IsNaN(v) && (v > 1.0)) ? 1 : 0)
            {
                case 1:
                    T0C = v;
                    m.ChT0 = v;
                    break;
                default:
                    break;
            }
            v = HandOr(TxtManY25, double.NaN);
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    m.Pa0Y0 = v;
                    break;
                default:
                    break;
            }
            v = HandOr(TxtManM, double.NaN);
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    m.Pa0K1 = v;
                    break;
                default:
                    break;
            }
            v = HandOr(TxtManN, double.NaN);
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    m.Pa0K2 = v;
                    break;
                default:
                    break;
            }
            v = HandOr(TxtManX25, double.NaN);
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    m.Pa1X0 = v;
                    break;
                default:
                    break;
            }
            v = HandOr(TxtManA, double.NaN);
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    m.Pa1K1 = v;
                    break;
                default:
                    break;
            }
            v = HandOr(TxtManB, double.NaN);
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    m.Pa1K2 = v;
                    break;
                default:
                    break;
            }
            m.ChMode = TempCorr.ModeRat;
            m.ChEn = true;
            m.ChToFa = true;
        }

        private double HandOr(TextBox box, double fallback)
        {
            string s;
            double v;
            if ((box == null) || string.IsNullOrWhiteSpace(box.Text))
            {
                return fallback;
            }
            s = box.Text.Trim();
            v = ParseD(s, double.NaN);
            return double.IsNaN(v) ? fallback : v;
        }

        private void ShowHandFromMonitor()
        {
            t_MonitorBuf m;
            m = Hub.State.Monitor;
            switch ((TxtManT0 == null) || (PnlHandCh == null)
                || (PnlHandCh.Visibility != Visibility.Visible) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            TxtManT0.Text = ((m.ChT0 > 1.0) ? m.ChT0 : T0C).ToString("0.00", CultureInfo.InvariantCulture);
            if ((Math.Abs(m.Pa0Y0) < 1.0e-6) && (Math.Abs(m.Pa1X0) < 1.0e-6))
            {
                return;
            }
            TxtManY25.Text = m.Pa0Y0.ToString("0.0", CultureInfo.InvariantCulture);
            TxtManM.Text = m.Pa0K1.ToString("G8", CultureInfo.InvariantCulture);
            TxtManN.Text = m.Pa0K2.ToString("G8", CultureInfo.InvariantCulture);
            TxtManX25.Text = m.Pa1X0.ToString("0.0", CultureInfo.InvariantCulture);
            TxtManA.Text = m.Pa1K1.ToString("G8", CultureInfo.InvariantCulture);
            TxtManB.Text = m.Pa1K2.ToString("G8", CultureInfo.InvariantCulture);
        }

        private void WriteCh(t_MonitorBuf m)
        {
            try
            {
                WriteI32(ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.RefTcAmpLAddr, m.Pa0Y0, ModbusRegisterMap.OptAmpScale);
                WriteI32(ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.RefTcALAddr, m.Pa0K1, ModbusRegisterMap.OptAScale);
                WriteI32(ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.RefTcBLAddr, m.Pa0K2, ModbusRegisterMap.OptBScale);
                WriteI32(ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.ActTcAmpLAddr, m.Pa1X0, ModbusRegisterMap.OptAmpScale);
                WriteI32(ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.ActTcALAddr, m.Pa1K1, ModbusRegisterMap.OptAScale);
                WriteI32(ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.ActTcBLAddr, m.Pa1K2, ModbusRegisterMap.OptBScale);
                WritePack(new ushort[] { ModbusRegisterMap.FitT0Addr },
                    new ushort[] { (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(T0C * ModbusRegisterMap.FitT0Scale))) });
                Note("已写通道 00E4–00EF 与 T0@0074");
            }
            catch (Exception ex)
            {
                Note("写通道失败: " + ex.Message);
            }
        }

        private void WriteF32(ushort hiAddr, double v)
        {
            ushort hi;
            ushort lo;
            TempCorr.F32Split((float)v, out hi, out lo);
            WritePack(new ushort[] { hiAddr, (ushort)(hiAddr + 1) }, new ushort[] { hi, lo });
        }

        private void WriteI32(ushort hiAddr, ushort loAddr, double v, double scale)
        {
            long n;
            short hi;
            ushort lo;
            n = (long)Math.Round(v * scale);
            n = (n > int.MaxValue) ? int.MaxValue : n;
            n = (n < int.MinValue) ? int.MinValue : n;
            TempCorr.PtcSplitI32((int)n, out hi, out lo);
            WritePack(new ushort[] { hiAddr, loAddr }, new ushort[] { (ushort)hi, lo });
        }

        private void WritePack(ushort[] addr, ushort[] val)
        {
            List<KeyValuePair<ushort, ushort>> regs;
            DeviceHostClient link;
            string err;
            int i;
            if (UseWireless())
            {
                link = WirelessLink();
                if (link == null)
                {
                    throw new InvalidOperationException("718 未连接");
                }
                regs = new List<KeyValuePair<ushort, ushort>>();
                for (i = 0; i < addr.Length; i++)
                {
                    regs.Add(new KeyValuePair<ushort, ushort>(addr[i], val[i]));
                }
                if (!link.WriteCalRegs(regs))
                {
                    err = (link.Stat != null) ? link.Stat.LastErr : "";
                    throw new InvalidOperationException(
                        (err != null && err.Length > 0) ? ("无线写寄存器失败: " + err) : "无线写寄存器失败");
                }
                return;
            }
            for (i = 0; i < addr.Length; i++)
            {
                Hub.Proto.WriteSingleRegister(addr[i], val[i]);
                switch (WroteAddr.Contains(addr[i]) ? 1 : 0)
                {
                    case 0:
                        WroteAddr.Add(addr[i]);
                        break;
                    default:
                        break;
                }
            }
        }

        private void AskGas(int need, string name)
        {
            GasNeed = need;
            GasAck = 0;
            BtnGas.IsEnabled = (need != 0);
            LblPrompt.Text = (need != 0) ? ("请通入 " + name + "，稳定后点「已通气」") : "";
        }

        private void RestoreDriftQuad()
        {
            switch (DriftQuadSaved)
            {
                case 1:
                    Hub.State.Monitor.FaQuadOn = (DriftQuadBack != 0);
                    DriftQuadSaved = 0;
                    break;
                default:
                    break;
            }
        }

        private void Fail(string msg)
        {
            RestoreDriftQuad();
            switch (RunD)
            {
                case 1:
                    FitDriftClose(0);
                    break;
                default:
                    break;
            }
            Ph = t_Ph.Fail;
            Tick.Stop();
            AskGas(0, "");
            SetPhase("失败: " + msg);
            Note("失败: " + msg);
            Tip(msg);
            SyncCal();
        }

        private void SetPhase(string s)
        {
            LblPhase.Text = s;
        }

        private void PaintProg()
        {
            double p;
            double span;
            int parts;
            parts = RunA + RunB + RunC + RunD;
            parts = (parts < 1) ? 1 : parts;
            span = 100.0 / parts;
            p = 0;
            switch (Ph)
            {
                case t_Ph.A_Wait:
                case t_Ph.A_Next:
                case t_Ph.A_Fit:
                    p = ((TempsA != null) && (TempsA.Length > 0))
                        ? (Idx * span / TempsA.Length) : 0;
                    break;
                case t_Ph.B_T0:
                case t_Ph.B_Gas:
                case t_Ph.B_Hold:
                case t_Ph.B_Samp:
                case t_Ph.B_Fit:
                    p = (RunA * span)
                        + (((Gases != null) && (Gases.Length > 0))
                            ? ((GasIdx + 1) * span / (Gases.Length + 1)) : (span * 0.5));
                    break;
                case t_Ph.C_Gas:
                case t_Ph.C_Wait:
                case t_Ph.C_Next:
                case t_Ph.C_Fit:
                    p = ((RunA + RunB) * span)
                        + (((TempsC != null) && (TempsC.Length > 0))
                            ? (Idx * span / TempsC.Length) : (span * 0.5));
                    break;
                case t_Ph.D_Gas:
                case t_Ph.D_Wait:
                case t_Ph.D_Next:
                case t_Ph.D_Fit:
                    p = DriftProg();
                    break;
                case t_Ph.Done:
                    p = 100;
                    break;
                default:
                    break;
            }
            Bar.Value = Math.Max(0, Math.Min(100, p));
            LblProg.Text = Ph.ToString();
        }

        private void Note(string s)
        {
            string line;
            line = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + s;
            LogBuf.AppendLine(line);
            TxtLog.Text = LogBuf.ToString();
            TxtLog.ScrollToEnd();
            AppLog("[标定] " + s);
        }

        private static double[] BuildTemps(double lo, double hi, int n)
        {
            double[] a;
            int i;
            double step;
            switch ((n < 2) || (hi <= lo) ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    a = new double[n];
                    step = (hi - lo) / (n - 1);
                    for (i = 0; i < n; i++)
                    {
                        a[i] = lo + (step * i);
                    }
                    return a;
            }
        }

        private static double[] ParseGases(string s)
        {
            string[] parts;
            List<double> xs;
            int i;
            double v;
            xs = new List<double>();
            parts = (s ?? "").Split(new[] { ',', '，', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (i = 0; i < parts.Length; i++)
            {
                switch (double.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? 1 : 0)
                {
                    case 1:
                        switch (v > 0 ? 1 : 0)
                        {
                            case 1:
                                xs.Add(v);
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            return xs.ToArray();
        }

        private static double ParseD(string s, double def)
        {
            double v;
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private static int ParseI(string s, int def)
        {
            int v;
            return int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private void CoastReset()
        {
            TecCut = 0;
        }

        /* 当前保温档的目标温度。通道扫温和温漂试验共用。 */
        private int ActiveTarget(out double target)
        {
            target = double.NaN;
            switch ((Ph == t_Ph.D_Wait) && (TempsD != null) && (Idx >= 0) && (Idx < TempsD.Length) ? 1 : 0)
            {
                case 1:
                    target = TempsD[Idx];
                    return 1;
                default:
                    break;
            }
            switch ((Descending == 0) && (TempsC != null) && (Idx >= 0) && (Idx < TempsC.Length)
                && (Ph == t_Ph.C_Wait) ? 1 : 0)
            {
                case 1:
                    target = TempsC[Idx];
                    return 1;
                default:
                    return 0;
            }
        }

        /* 只有明显高于目标才关 TEC。到点后继续按目标控温，避免关开造成振荡。 */
        private void OverTempCut()
        {
            double t;
            double target;
            double th2;
            double over;
            string err;
            switch (ActiveTarget(out target))
            {
                case 0:
                    return;
                default:
                    break;
            }
            switch (Hub.State.Monitor.HasPendingTec ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    t = Hub.State.Monitor.PendingTecTemp;
                    break;
            }
            switch (double.IsNaN(t) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            th2 = ParseD((TxtCoast2 == null) ? "" : TxtCoast2.Text, 0.5);
            switch (Ph == t_Ph.D_Wait ? 1 : 0)
            {
                case 1:
                    over = ParseD((TxtDOver == null) ? "" : TxtDOver.Text, 0.8);
                    th2 = ParseD((TxtDBack == null) ? "" : TxtDBack.Text, 0.5);
                    break;
                default:
                    over = ParseD((TxtCOver == null) ? "" : TxtCOver.Text, 0.8);
                    break;
            }
            switch (over < 0.5 ? 1 : 0)
            {
                case 1:
                    over = 0.5;
                    break;
                default:
                    break;
            }
            switch (over > 5.0 ? 1 : 0)
            {
                case 1:
                    over = 5.0;
                    break;
                default:
                    break;
            }
            switch (th2 < 0.05 ? 1 : 0)
            {
                case 1:
                    th2 = 0.05;
                    break;
                default:
                    break;
            }
            switch (t >= (target + over) ? 1 : 0)
            {
                case 1:
                    switch (TecCut)
                    {
                        case 0:
                            switch (TecSwitch(false, out err) ? 1 : 0)
                            {
                                case 0:
                                    Note(err);
                                    break;
                                default:
                                    TecCut = 1;
                                    Note("过温 " + t.ToString("0.00", CultureInfo.InvariantCulture)
                                        + "℃ ≥ 目标 " + (target + over).ToString("0.00", CultureInfo.InvariantCulture)
                                        + "℃，关闭 TEC");
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    return;
                default:
                    break;
            }
            switch ((TecCut != 0) && (t < (target - th2)) ? 1 : 0)
            {
                case 1:
                    switch (HeatTo(target, out err) ? 1 : 0)
                    {
                        case 0:
                            Note(err);
                            break;
                        default:
                            Note("低于目标 " + th2.ToString("0.00", CultureInfo.InvariantCulture)
                                + "℃，打开 TEC");
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        /* 保温期间始终按目标控温。不再把设定降到当前温度以下，避免和过温关断叠成振荡。 */
        private string CoastApproach()
        {
            double target;
            string err;
            target = 0;
            switch ((Descending != 0) || (TecCut != 0) || (ActiveTarget(out target) == 0) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    break;
            }
            switch ((double.IsNaN(WantC) || (Math.Abs(WantC - target) > 0.05)) ? 1 : 0)
            {
                case 1:
                    switch (SetTemp(target, out err) ? 1 : 0)
                    {
                        case 0:
                            Note(err);
                            break;
                        default:
                            WantC = target;
                            break;
                    }
                    break;
                default:
                    break;
            }
            return "";
        }

        private bool InCSweep()
        {
            return (Ph == t_Ph.C_Wait) || (Ph == t_Ph.C_Next) || (Ph == t_Ph.C_Fall);
        }

        private bool InASweep()
        {
            return (Ph == t_Ph.A_Wait) || (Ph == t_Ph.A_Next) || (Ph == t_Ph.A_Fit);
        }

        private void DropAStep()
        {
            double binT;
            List<int> keys;
            switch (InASweep() && (TempsA != null) && (Idx >= 0) && (Idx < TempsA.Length) ? 1 : 0)
            {
                case 1:
                    binT = TempsA[Idx];
                    HoldUntil = DateTime.MinValue;
                    StripBinsNear(binT);
                    Idx++;
                    Ph = t_Ph.A_Next;
                    ShowPtcGrid();
                    RefreshCalUi(1);
                    Note("PTC 本档不记入，去下一档 " + binT.ToString("0.##", CultureInfo.InvariantCulture));
                    return;
                default:
                    break;
            }
            keys = ReadyPtcKeys();
            switch (keys.Count < 1 ? 1 : 0)
            {
                case 1:
                    Note("还没有可丢掉的 PTC 温段");
                    return;
                default:
                    break;
            }
            Bins.Remove(keys[keys.Count - 1]);
            ShowPtcGrid();
            RefitPtcKept();
            Note("已丢掉最后一档 PTC 温段");
        }

        private void DropPtcFirst()
        {
            List<int> keys;
            keys = ReadyPtcKeys();
            switch (keys.Count < 1 ? 1 : 0)
            {
                case 1:
                    Note("还没有可丢掉的 PTC 温段");
                    return;
                default:
                    break;
            }
            Bins.Remove(keys[0]);
            ShowPtcGrid();
            RefitPtcKept();
            Note("已丢掉最早一档 PTC 温段");
        }

        public static bool Cal_IsRunning()
        {
            CalWizardView w;
            w = LiveWiz;
            if (w == null)
            {
                return false;
            }
            return w.InCSweep();
        }

        private void TouchStep()
        {
            if ((TempsC != null) && (Idx >= 0) && (Idx < TempsC.Length))
            {
                StepTgt = TempsC[Idx];
            }
        }

        private void DropCStep()
        {
            double binT;
            switch (InDSweep() ? 1 : 0)
            {
                case 1:
                    DropDStep();
                    return;
                default:
                    break;
            }
            if (!InCSweep() || (TempsC == null) || (Idx < 0) || (Idx >= TempsC.Length))
            {
                Note("只有扫温时能丢掉一档");
                return;
            }
            if ((ChTs.Count > 0) || (HoldIr.Count > 0) || (HoldUntil != DateTime.MinValue))
            {
                binT = TempsC[Idx];
                ChReset();
                HoldUntil = DateTime.MinValue;
                StripBinsNear(binT);
                SkipCStep("本档不记入，去下一档 " + binT.ToString("0.##", CultureInfo.InvariantCulture));
                return;
            }
            if (ChPts.Count > 0)
            {
                DropLastSaved();
                return;
            }
            binT = TempsC[Idx];
            StripBinsNear(binT);
            SkipCStep("跳过当前目标 " + binT.ToString("0.##", CultureInfo.InvariantCulture));
        }

        private void DropLastSaved()
        {
            double binT;
            int ch;
            int fx;
            ch = ChPts.Count;
            fx = FixIrs.Count;
            binT = ChPts[ch - 1].T;
            if ((FixTecs.Count > 0) && (fx >= ch))
            {
                binT = FixTecs[fx - 1];
            }
            ChPts.RemoveAt(ch - 1);
            if ((fx > 0) && (fx >= ch))
            {
                FixIrs.RemoveAt(fx - 1);
                if (FixTecs.Count >= fx)
                {
                    FixTecs.RemoveAt(fx - 1);
                }
            }
            StripBinsNear(binT);
            RefreshCalUi(1);
            ShowPtGrid();
            ShowPtcGrid();
            Note("已删除最后一档，还剩 " + ChPts.Count.ToString(CultureInfo.InvariantCulture) + " 档");
        }

        private void DropFirstSaved()
        {
            double binT;
            double shown;
            int ch;
            int fx;
            if (ChPts.Count < 1)
            {
                Note("还没有已记入的档");
                return;
            }
            ch = ChPts.Count;
            fx = FixIrs.Count;
            shown = ChPts[0].T;
            binT = shown;
            if ((FixTecs.Count > 0) && (fx >= ch))
            {
                binT = FixTecs[0];
            }
            ChPts.RemoveAt(0);
            if ((fx > 0) && (fx >= ch))
            {
                FixIrs.RemoveAt(0);
                if (FixTecs.Count > 0)
                {
                    FixTecs.RemoveAt(0);
                }
            }
            StripBinsNear(binT);
            RefreshCalUi(1);
            ShowPtGrid();
            ShowPtcGrid();
            Note("已删除最早一档 红外 " + shown.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃，还剩 " + ChPts.Count.ToString(CultureInfo.InvariantCulture) + " 档");
        }

        private void StripBinsNear(double t)
        {
            List<int> kill;
            int i;
            double mean;
            kill = new List<int>();
            foreach (KeyValuePair<int, t_Bin> kv in Bins)
            {
                if (kv.Value.N < 1)
                {
                    continue;
                }
                mean = kv.Value.SumT / kv.Value.N;
                if (Math.Abs(mean - t) <= 0.8)
                {
                    kill.Add(kv.Key);
                }
            }
            for (i = 0; i < kill.Count; i++)
            {
                Bins.Remove(kill[i]);
            }
        }

        private void FitCEarly()
        {
            double lo;
            double hi;
            int i;
            bool live;
            live = InCSweep();
            if (!live && (ChPts.Count < 1))
            {
                Note("还没有档");
                return;
            }
            int kept;
            kept = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (ChPts[i].Use)
                {
                    kept++;
                }
            }
            if (kept < 4)
            {
                Note("参加拟合 " + kept.ToString(CultureInfo.InvariantCulture)
                    + " 档，共 " + ChPts.Count.ToString(CultureInfo.InvariantCulture)
                    + " 档。单点档默认不参加。二阶至少 4 档。");
                return;
            }
            lo = double.NaN;
            hi = double.NaN;
            for (i = 0; i < ChPts.Count; i++)
            {
                if (!ChPts[i].Use)
                {
                    continue;
                }
                if (double.IsNaN(lo) || (ChPts[i].T < lo))
                {
                    lo = ChPts[i].T;
                }
                if (double.IsNaN(hi) || (ChPts[i].T > hi))
                {
                    hi = ChPts[i].T;
                }
            }
            if ((hi - lo) <= 1.0)
            {
                Note("温度只拉开 " + (hi - lo).ToString("0.00", CultureInfo.InvariantCulture) + "℃，需要大于 1℃");
                return;
            }
            if (live)
            {
                switch (Joint)
                {
                    case 1:
                        RefitPtcKept();
                        break;
                    default:
                        break;
                }
                FitIrTec();
                RefitKept();
                ShowPtGrid();
                DrawCal();
                Note("已用参加拟合的 " + kept.ToString(CultureInfo.InvariantCulture)
                    + " 档预览拟合，后面的温度档继续走。当前未走完的档不记入。");
                return;
            }
            FitIrTec();
            Note("已用参加拟合的 " + kept.ToString(CultureInfo.InvariantCulture) + " 档重新拟合。");
            StepCFit();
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
            string msg;
            t_MonitorBuf mon;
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
            liveOk = 0;
            mon = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                switch ((!double.IsNaN(mon.PendingPa0) && !double.IsNaN(mon.PendingPa1)
                    && !double.IsNaN(mon.PendingTemp)) ? 1 : 0)
                {
                    case 1:
                        t = mon.PendingTemp;
                        y = mon.PendingPa0;
                        x = mon.PendingPa1;
                        liveOk = 1;
                        break;
                    default:
                        break;
                }
            }
            switch (PackU16(pack, ModbusRegisterMap.FitT0Addr, out rawT0) == 1 ? 1 : 0)
            {
                case 1:
                    t0 = rawT0 / ModbusRegisterMap.FitT0Scale;
                    t0 = (t0 > 0.0) ? t0 : 25.0;
                    break;
                default:
                    break;
            }
            predOk = ((PackOpt(pack, ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.OptAmpScale, out y25) == 1)
                && (PackOpt(pack, ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.OptAScale, out m) == 1)
                && (PackOpt(pack, ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.OptBScale, out n) == 1)
                && (PackOpt(pack, ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.OptAmpScale, out x25) == 1)
                && (PackOpt(pack, ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.OptAScale, out a) == 1)
                && (PackOpt(pack, ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.OptBScale, out b) == 1)) ? 1 : 0;
            switch (predOk)
            {
                case 1:
                    {
                        double starY;
                        double starX;
                        TempCorr.AmpEval(TempCorr.ModeRat, 0.0, t, t0, y25, m, n, out yHat, out starY);
                        TempCorr.AmpEval(TempCorr.ModeRat, 0.0, t, t0, x25, a, b, out xHat, out starX);
                    }
                    break;
                default:
                    break;
            }
            switch ((liveOk == 0) || (predOk == 0) ? 1 : 0)
            {
                case 1:
                    msg = (liveOk == 0)
                        ? "读不到当前温度或参考/测量，无法判断是否同一支传感器。仍要导入？"
                        : "文件里没有通道系数，无法按当前温度推算参考/测量。仍要导入？";
                    return (MessageBox.Show(msg, "导入标定包", MessageBoxButton.YesNo) == MessageBoxResult.Yes) ? 1 : 0;
                default:
                    break;
            }
            switch (AmpCloseWiz(y, yHat) == 1 ? 1 : 0)
            {
                case 1:
                    switch (AmpCloseWiz(x, xHat) == 1 ? 1 : 0)
                    {
                        case 0:
                            Note("参考相近，测量与推算差 "
                                + (x - xHat).ToString("F1", CultureInfo.InvariantCulture)
                                + "，测量受气体影响，仅提示");
                            break;
                        default:
                            break;
                    }
                    return 1;
                default:
                    break;
            }
            msg = "当前温度 " + t.ToString("F2", CultureInfo.InvariantCulture) + "℃\n"
                + "按文件通道公式推算后，参考与当前探头不一致。\n\n"
                + "参考  当前 " + y.ToString("F0", CultureInfo.InvariantCulture)
                + "    推算 " + yHat.ToString("F1", CultureInfo.InvariantCulture)
                + "    差 " + (y - yHat).ToString("F1", CultureInfo.InvariantCulture) + "\n"
                + "测量  当前 " + x.ToString("F0", CultureInfo.InvariantCulture)
                + "    推算 " + xHat.ToString("F1", CultureInfo.InvariantCulture)
                + "    差 " + (x - xHat).ToString("F1", CultureInfo.InvariantCulture) + "\n\n"
                + "仍要导入？";
            return (MessageBox.Show(msg, "导入标定包", MessageBoxButton.YesNo) == MessageBoxResult.Yes) ? 1 : 0;
        }

        private static int PackU16(t_ProbeCalPack pack, ushort addr, out ushort val)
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

        private static int PackOpt(t_ProbeCalPack pack, ushort hiAddr, double scale, out double v)
        {
            ushort hi;
            ushort lo;
            int raw;
            v = 0.0;
            hi = 0;
            lo = 0;
            switch ((PackU16(pack, hiAddr, out hi) == 1)
                && (PackU16(pack, (ushort)(hiAddr + 1), out lo) == 1) ? 1 : 0)
            {
                case 1:
                    raw = TempCorr.PtcJoinI32(hi, lo);
                    v = TempCorr.OptUnpack(raw, scale);
                    return 1;
                default:
                    return 0;
            }
        }

        private static int AmpCloseWiz(double live, double pred)
        {
            double tol;
            double d;
            switch ((double.IsNaN(live) || double.IsNaN(pred)) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    d = Math.Abs(live - pred);
                    tol = 0.015 * Math.Abs(pred);
                    tol = (tol < 80.0) ? 80.0 : tol;
                    return (d <= tol) ? 1 : 0;
            }
        }

        private static void Tip(string s)
        {
            MessageBox.Show(s, "标定向导");
        }
    }
}
