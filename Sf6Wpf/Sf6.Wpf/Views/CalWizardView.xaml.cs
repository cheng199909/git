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
            Done = 90,
            Fail = 99
        }

        private t_Ph Ph;
        private int PauseOn;
        private int GasNeed;
        private int GasAck;
        private int Idx;
        private int GasIdx;
        private int RunA;
        private int RunB;
        private int RunC;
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
            InitializeComponent();
            Tick.Interval = TimeSpan.FromMilliseconds(400);
            Tick.Tick += OnTick;
            SyncAutoUi();
        }

        private void ChkAuto_Changed(object sender, RoutedEventArgs e)
        {
            SyncAutoUi();
        }

        private void ChkStep_Changed(object sender, RoutedEventArgs e)
        {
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
                    return StartByAi(0, 1, 0, out msg);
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
            ChkRunB.IsChecked = (b == 1);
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

        private async void BtnCalExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_ProbeCalPack pack;
            int slave;
            switch ((Hub != null) && (Hub.Proto != null) && Hub.Proto.IsConnected ? 1 : 0)
            {
                case 0:
                    Tip("请先连接探头串口");
                    return;
                default:
                    break;
            }
            slave = (Hub.Cfg != null) && (Hub.Cfg.Comm != null) ? Hub.Cfg.Comm.SlaveId : 248;
            TipBusy("正在读取标定寄存器…");
            try
            {
                pack = await Task.Run(() => ProbeCalPack.Read(Hub.Proto, slave));
                dlg = new SaveFileDialog
                {
                    Filter = ProbeCalPack.FileFilter,
                    FileName = ProbeCalPack.SuggestFileName(pack)
                };
                switch (dlg.ShowDialog() == true ? 1 : 0)
                {
                    case 1:
                        FileAtom.Write(dlg.FileName, ProbeCalPack.ToJson(pack));
                        Note("已导出标定包 " + ProbeCalPack.Summary(pack));
                        AppLog("标定包导出 " + dlg.FileName);
                        Tip("已导出\n" + ProbeCalPack.Summary(pack) + "\n" + dlg.FileName);
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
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
            switch ((Hub != null) && (Hub.Proto != null) && Hub.Proto.IsConnected ? 1 : 0)
            {
                case 0:
                    Tip("请先连接探头串口");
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
            TipBusy("正在写回标定寄存器…");
            try
            {
                io = await Task.Run(() => ProbeCalPack.Write(Hub.Proto, pack, true));
                Note("写回 " + io.Msg);
                AppLog("标定包导入 " + dlg.FileName + " " + io.Msg);
                Tip(io.Msg);
            }
            catch (Exception ex)
            {
                Tip("写回失败: " + ex.Message);
                Note("写回失败: " + ex.Message);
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

        private bool BeginRun()
        {
            string err;
            string plan;
            switch (Hub.Monitor.Mon_IsRunning ? 1 : 0)
            {
                case 0:
                    Tip("请先在通信页开始监控");
                    return false;
                default:
                    break;
            }
            RunA = (ChkRunA.IsChecked == true) ? 1 : 0;
            RunB = (ChkRunB.IsChecked == true) ? 1 : 0;
            RunC = (ChkRunC.IsChecked == true) ? 1 : 0;
            switch (((RunA | RunB | RunC) == 0) ? 1 : 0)
            {
                case 1:
                    Tip("请至少勾选一步（A / B / C）");
                    return false;
                default:
                    break;
            }
            switch (((RunA | RunB | RunC) != 0) && (Hub.Tec.IsConnected == false) ? 1 : 0)
            {
                case 1:
                    Tip("请先连接 TEC");
                    return false;
                default:
                    break;
            }
            WriteOn = (ChkWrite.IsChecked == true) ? 1 : 0;
            switch (LoadParams(out err) ? 1 : 0)
            {
                case 0:
                    Tip(err);
                    return false;
                default:
                    break;
            }
            Bins.Clear();
            FitPts.Clear();
            Idx = 0;
            GasIdx = -1;
            PauseOn = 0;
            GasNeed = 0;
            GasAck = 0;
            BtnPause.Content = "暂停";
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
            plan = "";
            plan += (RunA == 1) ? "A" : "";
            plan += (RunB == 1) ? ((plan.Length > 0) ? "+B" : "B") : "";
            plan += (RunC == 1) ? ((plan.Length > 0) ? "+C" : "C") : "";
            Note("自动标定开始：步骤 " + plan);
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
                    HoldA = ParseD(TxtAHold.Text, 90);
                    EpsA = ParseD(TxtAEps.Text, 0.2);
                    BinNeedA = ParseI(TxtABin.Text, 40);
                    HoldA = (HoldA < 10) ? 10 : HoldA;
                    EpsA = (EpsA < 0.05) ? 0.05 : EpsA;
                    BinNeedA = (BinNeedA < 10) ? 10 : BinNeedA;
                    n = ParseI(TxtASteps.Text, 10);
                    n = (n < 4) ? 4 : n;
                    n = (n > 30) ? 30 : n;
                    TempsA = BuildTemps(ParseD(TxtALo.Text, 25), ParseD(TxtAHi.Text, 45), n);
                    switch ((TempsA == null) || (TempsA.Length < 4) ? 1 : 0)
                    {
                        case 1:
                            err = "A 温度台阶无效";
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
                    HoldC = ParseD(TxtCHold.Text, 90);
                    EpsC = ParseD(TxtCEps.Text, 0.2);
                    HoldC = (HoldC < 10) ? 10 : HoldC;
                    EpsC = (EpsC < 0.05) ? 0.05 : EpsC;
                    n = ParseI(TxtCSteps.Text, 10);
                    n = (n < 4) ? 4 : n;
                    n = (n > 30) ? 30 : n;
                    TempsC = BuildTemps(ParseD(TxtCLo.Text, 25), ParseD(TxtCHi.Text, 45), n);
                    switch ((TempsC == null) || (TempsC.Length < 4) ? 1 : 0)
                    {
                        case 1:
                            err = "C 温度台阶无效";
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
            switch (Hub.Tec.TrySetTemp(TempsA[0], out err) ? 1 : 0)
            {
                case 0:
                    err = "TEC 设温失败: " + err;
                    return false;
                default:
                    break;
            }
            Ph = t_Ph.A_Wait;
            StableSince = DateTime.MinValue;
            HoldUntil = DateTime.MinValue;
            SetPhase("A PTC：目标 " + TempsA[0].ToString("0.##", CultureInfo.InvariantCulture) + " ℃，等待稳定…");
            Note("进入 A：台阶 " + TempsA.Length.ToString(CultureInfo.InvariantCulture)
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
            switch (Hub.Tec.TrySetTemp(T0B, out err) ? 1 : 0)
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
            Ph = t_Ph.C_Gas;
            AskGas(1, "N2（通道扫温）");
            SetPhase("C 请保持 N2，点「已通气」后开始扫温");
            Note("进入 C：台阶 " + TempsC.Length.ToString(CultureInfo.InvariantCulture)
                + " 点，T0=" + T0C.ToString("0.##", CultureInfo.InvariantCulture)
                + " 停留 " + HoldC.ToString("0", CultureInfo.InvariantCulture)
                + " s，判稳 " + EpsC.ToString("0.##", CultureInfo.InvariantCulture) + " ℃");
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
                    break;
            }
            switch (RunC)
            {
                case 1:
                    switch (EnterC(out err) ? 1 : 0)
                    {
                        case 0:
                            Fail(err);
                            break;
                        default:
                            break;
                    }
                    return;
                default:
                    break;
            }
            FinishDone();
        }

        private void AfterB()
        {
            string err;
            switch (RunC)
            {
                case 1:
                    switch (EnterC(out err) ? 1 : 0)
                    {
                        case 0:
                            Fail(err);
                            break;
                        default:
                            break;
                    }
                    return;
                default:
                    break;
            }
            FinishDone();
        }

        private void FinishDone()
        {
            Ph = t_Ph.Done;
            Tick.Stop();
            AskGas(0, "");
            SetPhase("全部完成。手动页仍可复查；写探头请确认寄存器。");
            Note("=== 标定流程结束 ===");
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
                case t_Ph.C_Fit:
                    StepCFit();
                    break;
                default:
                    break;
            }
            PaintProg();
        }

        private void StepAWait()
        {
            double t;
            CurHold = HoldA;
            CurEps = EpsA;
            switch (StableAt(TempsA[Idx], out t) ? 1 : 0)
            {
                case 0:
                    SetPhase("A PTC：" + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                        + " ℃  实际 " + t.ToString("0.00", CultureInfo.InvariantCulture) + " ℃");
                    break;
                default:
                    IngestBin();
                    switch (DateTime.Now >= HoldUntil ? 1 : 0)
                    {
                        case 1:
                            Note("A 点完成 T=" + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                            Idx++;
                            Ph = t_Ph.A_Next;
                            break;
                        default:
                            SetPhase("A PTC：稳定停留中… "
                                + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s");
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
                    switch (Hub.Tec.TrySetTemp(TempsA[Idx], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("TEC 设温失败: " + err);
                            break;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            Ph = t_Ph.A_Wait;
                            SetPhase("A PTC：前往 " + TempsA[Idx].ToString("0.##", CultureInfo.InvariantCulture) + " ℃");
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
                    Note("A 拟合 OK " + ans.Msg);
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
                            Note("A 已填 PTC 框（未写探头）");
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
                    switch (Hub.Tec.TrySetTemp(TempsC[0], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("C 设温失败: " + err);
                            break;
                        default:
                            Idx = 0;
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            Ph = t_Ph.C_Wait;
                            SetPhase("C 通道扫温：目标 " + TempsC[0].ToString("0.##", CultureInfo.InvariantCulture));
                            break;
                    }
                    break;
            }
        }

        private void StepCWait()
        {
            double t;
            CurHold = HoldC;
            CurEps = EpsC;
            switch (StableAt(TempsC[Idx], out t) ? 1 : 0)
            {
                case 0:
                    SetPhase("C 扫温 " + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                        + " 实际 " + t.ToString("0.00", CultureInfo.InvariantCulture));
                    break;
                default:
                    switch (DateTime.Now >= HoldUntil ? 1 : 0)
                    {
                        case 1:
                            Note("C 点完成 T=" + TempsC[Idx].ToString("0.##", CultureInfo.InvariantCulture));
                            Idx++;
                            Ph = t_Ph.C_Next;
                            break;
                        default:
                            SetPhase("C 稳定停留… "
                                + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s");
                            break;
                    }
                    break;
            }
        }

        private void StepCNext()
        {
            string err;
            switch (Idx >= TempsC.Length ? 1 : 0)
            {
                case 1:
                    Ph = t_Ph.C_Fit;
                    break;
                default:
                    switch (Hub.Tec.TrySetTemp(TempsC[Idx], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("C 设温失败: " + err);
                            break;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            Ph = t_Ph.C_Wait;
                            break;
                    }
                    break;
            }
        }

        private void StepCFit()
        {
            t_MonitorBuf m;
            double[] y;
            double[] x;
            double[] ty;
            double[] tx;
            int ny;
            int nx;
            t_FitAns yAns;
            t_FitAns xAns;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                ny = CopyAmpT(m.Pa0, m.Temperature, out y, out ty);
                nx = CopyAmpT(m.Pa1, m.Temperature, out x, out tx);
            }
            yAns = TempCorr.Fit(TempCorr.ModeRat, T0C, y, ty, ny);
            xAns = TempCorr.Fit(TempCorr.ModeRat, T0C, x, tx, nx);
            switch (((yAns.Ok == 1) || (xAns.Ok == 1)) ? 1 : 0)
            {
                case 0:
                    Fail("通道拟合失败: " + yAns.Msg + " | " + xAns.Msg);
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
                                m.Pa1K1 = xAns.K1;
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
                    Note("C 通道拟合完成 " + yAns.Msg + " | " + xAns.Msg);
                    switch (WriteOn)
                    {
                        case 1:
                            WriteCh(m);
                            break;
                        default:
                            Note("C 已填通道框（未写探头）；建议再抓一次零点");
                            break;
                    }
                    FinishDone();
                    break;
            }
        }

        private bool StableAt(double sp, out double t)
        {
            bool ok;
            t = double.NaN;
            ok = false;
            switch ((Hub.State.Monitor.HasPendingTec && !double.IsNaN(Hub.State.Monitor.PendingTecTemp)) ? 1 : 0)
            {
                case 1:
                    t = Hub.State.Monitor.PendingTecTemp;
                    switch (Math.Abs(t - sp) <= CurEps ? 1 : 0)
                    {
                        case 1:
                            switch (StableSince == DateTime.MinValue ? 1 : 0)
                            {
                                case 1:
                                    StableSince = DateTime.Now;
                                    HoldUntil = StableSince.AddSeconds(CurHold);
                                    break;
                                default:
                                    break;
                            }
                            ok = true;
                            break;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            break;
                    }
                    break;
                default:
                    break;
            }
            return ok;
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
                switch ((b != null) && (b.N >= BinNeedA) ? 1 : 0)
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
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.KtyR25Addr, (ushort)r);
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.KtyAAddr, (ushort)(short)a);
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.KtyBhAddr, (ushort)hi);
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.KtyBlAddr, lo);
                Note("已写 PTC 00E0–00E3");
            }
            catch (Exception ex)
            {
                Note("写 PTC 失败: " + ex.Message);
            }
        }

        private void WritePoly(double a, double b, double c)
        {
            try
            {
                WriteI32(ModbusRegisterMap.PolyAHAddr, ModbusRegisterMap.PolyALAddr, a, ModbusRegisterMap.ConcTrimScale);
                WriteI32(ModbusRegisterMap.PolyBHAddr, ModbusRegisterMap.PolyBLAddr, b, ModbusRegisterMap.ConcTrimScale);
                WriteI32(ModbusRegisterMap.PolyCHAddr, ModbusRegisterMap.PolyCLAddr, c, ModbusRegisterMap.ConcTrimScale);
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.ConcModelAddr, 1);
                Note("已写多项式 006C–0071，公式=多项式");
            }
            catch (Exception ex)
            {
                Note("写 a/b/c 失败: " + ex.Message);
            }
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
                Hub.Proto.WriteSingleRegister(ModbusRegisterMap.FitT0Addr,
                    (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(T0C * ModbusRegisterMap.FitT0Scale))));
                Note("已写通道 00E4–00EF 与 T0@0074");
            }
            catch (Exception ex)
            {
                Note("写通道失败: " + ex.Message);
            }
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
            Hub.Proto.WriteSingleRegister(hiAddr, (ushort)hi);
            Hub.Proto.WriteSingleRegister(loAddr, lo);
        }

        private void AskGas(int need, string name)
        {
            GasNeed = need;
            GasAck = 0;
            BtnGas.IsEnabled = (need != 0);
            LblPrompt.Text = (need != 0) ? ("请通入 " + name + "，稳定后点「已通气」") : "";
        }

        private void Fail(string msg)
        {
            Ph = t_Ph.Fail;
            Tick.Stop();
            AskGas(0, "");
            SetPhase("失败: " + msg);
            Note("失败: " + msg);
            Tip(msg);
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
            parts = RunA + RunB + RunC;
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

        private static void Tip(string s)
        {
            MessageBox.Show(s, "标定向导");
        }
    }
}
