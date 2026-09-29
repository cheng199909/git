using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf.Views
{
    /* 半自动标定向导：勾选自动后跑 A/B/C；不勾选则仅手动指引。换气需人工确认。 */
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
        private double[] Temps;
        private double[] Gases;
        private DateTime HoldUntil;
        private DateTime StableSince;
        private double HoldSec;
        private double EpsT;
        private double AvgSec;
        private double T0;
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

        private void SyncAutoUi()
        {
            BoxAuto.IsEnabled = ChkAuto.IsChecked == true;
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
            int n;
            string err;
            switch (Hub.Monitor.Mon_IsRunning ? 1 : 0)
            {
                case 0:
                    Tip("请先在通信页开始监控");
                    return false;
                default:
                    break;
            }
            switch (Hub.Tec.IsConnected ? 1 : 0)
            {
                case 0:
                    Tip("请先连接 TEC");
                    return false;
                default:
                    break;
            }
            T0 = ParseD(TxtT0.Text, 25);
            HoldSec = ParseD(TxtHold.Text, 90);
            EpsT = ParseD(TxtEps.Text, 0.2);
            AvgSec = ParseD(TxtAvg.Text, 60);
            WriteOn = (ChkWrite.IsChecked == true) ? 1 : 0;
            HoldSec = (HoldSec < 10) ? 10 : HoldSec;
            AvgSec = (AvgSec < 5) ? 5 : AvgSec;
            n = ParseI(TxtSteps.Text, 10);
            n = (n < 4) ? 4 : n;
            n = (n > 30) ? 30 : n;
            Temps = BuildTemps(ParseD(TxtTLo.Text, 25), ParseD(TxtTHi.Text, 45), n);
            Gases = ParseGases(TxtGases.Text);
            switch ((Temps == null) || (Temps.Length < 4) ? 1 : 0)
            {
                case 1:
                    Tip("温度台阶无效");
                    return false;
                default:
                    break;
            }
            switch ((Gases == null) || (Gases.Length < 1) ? 1 : 0)
            {
                case 1:
                    Tip("标气列表无效");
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
                Hub.State.Monitor.ChT0 = T0;
                Hub.State.Monitor.FaCmode = MonitorService.FaModeFit;
                Hub.State.Monitor.ChNeedRebuild = true;
            }
            err = "";
            switch (Hub.Tec.TrySetTemp(Temps[0], out err) ? 1 : 0)
            {
                case 0:
                    Tip("TEC 设温失败: " + err);
                    return false;
                default:
                    break;
            }
            Ph = t_Ph.A_Wait;
            StableSince = DateTime.MinValue;
            HoldUntil = DateTime.MinValue;
            SetPhase("A PTC：目标 " + Temps[0].ToString("0.##", CultureInfo.InvariantCulture) + " ℃，等待稳定…");
            AskGas(0, "");
            Note("自动标定开始：台阶 " + Temps.Length.ToString(CultureInfo.InvariantCulture)
                + " 点，标气 " + Gases.Length.ToString(CultureInfo.InvariantCulture) + " 档");
            PaintProg();
            return true;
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
            switch (StableAt(Temps[Idx], out t) ? 1 : 0)
            {
                case 0:
                    SetPhase("A PTC：" + Temps[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                        + " ℃  实际 " + t.ToString("0.00", CultureInfo.InvariantCulture) + " ℃");
                    break;
                default:
                    IngestBin();
                    switch (DateTime.Now >= HoldUntil ? 1 : 0)
                    {
                        case 1:
                            Note("A 点完成 T=" + Temps[Idx].ToString("0.##", CultureInfo.InvariantCulture));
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
            switch (Idx >= Temps.Length ? 1 : 0)
            {
                case 1:
                    Ph = t_Ph.A_Fit;
                    break;
                default:
                    switch (Hub.Tec.TrySetTemp(Temps[Idx], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("TEC 设温失败: " + err);
                            break;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            Ph = t_Ph.A_Wait;
                            SetPhase("A PTC：前往 " + Temps[Idx].ToString("0.##", CultureInfo.InvariantCulture) + " ℃");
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
                    Idx = 0;
                    GasIdx = -1;
                    Ph = t_Ph.B_T0;
                    SetPhase("B 浓度：控温到 T0=" + T0.ToString("0.##", CultureInfo.InvariantCulture));
                    break;
            }
        }

        private void StepBT0()
        {
            double t;
            string err;
            switch (Hub.Tec.TrySetTemp(T0, out err) ? 1 : 0)
            {
                case 0:
                    Fail("TEC→T0 失败: " + err);
                    return;
                default:
                    break;
            }
            switch (StableAt(T0, out t) ? 1 : 0)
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
                    HoldUntil = DateTime.Now.AddSeconds(HoldSec);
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
                    SetPhase("B 停留 "
                        + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture) + " s");
                    break;
                default:
                    SampUntil = DateTime.Now.AddSeconds(AvgSec);
                    SumFa = 0;
                    NFa = 0;
                    Ph = t_Ph.B_Samp;
                    SetPhase("B 采点窗 " + AvgSec.ToString("0", CultureInfo.InvariantCulture) + " s");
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
                    Idx = 0;
                    Bins.Clear();
                    Ph = t_Ph.C_Gas;
                    AskGas(1, "N2（通道扫温）");
                    SetPhase("C 请保持 N2，点「已通气」后开始扫温");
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
                    switch (Hub.Tec.TrySetTemp(Temps[0], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("C 设温失败: " + err);
                            break;
                        default:
                            Idx = 0;
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            Ph = t_Ph.C_Wait;
                            SetPhase("C 通道扫温：目标 " + Temps[0].ToString("0.##", CultureInfo.InvariantCulture));
                            break;
                    }
                    break;
            }
        }

        private void StepCWait()
        {
            double t;
            switch (StableAt(Temps[Idx], out t) ? 1 : 0)
            {
                case 0:
                    SetPhase("C 扫温 " + Temps[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                        + " 实际 " + t.ToString("0.00", CultureInfo.InvariantCulture));
                    break;
                default:
                    switch (DateTime.Now >= HoldUntil ? 1 : 0)
                    {
                        case 1:
                            Note("C 点完成 T=" + Temps[Idx].ToString("0.##", CultureInfo.InvariantCulture));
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
            switch (Idx >= Temps.Length ? 1 : 0)
            {
                case 1:
                    Ph = t_Ph.C_Fit;
                    break;
                default:
                    switch (Hub.Tec.TrySetTemp(Temps[Idx], out err) ? 1 : 0)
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
            yAns = TempCorr.Fit(TempCorr.ModeRat, T0, y, ty, ny);
            xAns = TempCorr.Fit(TempCorr.ModeRat, T0, x, tx, nx);
            switch (((yAns.Ok == 1) || (xAns.Ok == 1)) ? 1 : 0)
            {
                case 0:
                    Fail("通道拟合失败: " + yAns.Msg + " | " + xAns.Msg);
                    break;
                default:
                    lock (Hub.State.DataLock)
                    {
                        m.ChMode = TempCorr.ModeRat;
                        m.ChT0 = T0;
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
                            FillChUi(T0, m.Pa0Y0, m.Pa0K1, m.Pa0K2, m.Pa1X0, m.Pa1K1, m.Pa1K2);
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
                    Ph = t_Ph.Done;
                    Tick.Stop();
                    SetPhase("全部完成。手动页仍可复查；写探头请确认寄存器。");
                    Note("=== 标定流程结束 ===");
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
                    switch (Math.Abs(t - sp) <= EpsT ? 1 : 0)
                    {
                        case 1:
                            switch (StableSince == DateTime.MinValue ? 1 : 0)
                            {
                                case 1:
                                    StableSince = DateTime.Now;
                                    HoldUntil = StableSince.AddSeconds(HoldSec);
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
                switch ((b != null) && (b.N >= 40) ? 1 : 0)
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
            double v;
            double med;
            m = Hub.State.Monitor;
            win = (int)Math.Round(AvgSec * 2.0);
            win = (win < 5) ? 5 : win;
            win = (win > 400) ? 400 : win;
            lock (Hub.State.DataLock)
            {
                rBuf = m.ChEn ? m.RatioStar : m.Ratio;
                switch (((rBuf == null) || (rBuf.Count < 1)) ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
                        break;
                }
                n = (rBuf.Count < win) ? rBuf.Count : win;
                a = new double[n];
                k = 0;
                for (i = rBuf.Count - n; i < rBuf.Count; i++)
                {
                    v = rBuf[i];
                    switch ((double.IsNaN(v) || (v <= 1.0e-12)) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            a[k] = v;
                            k++;
                            break;
                    }
                }
                switch (k < 1 ? 1 : 0)
                {
                    case 1:
                        return false;
                    default:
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
                    (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(T0 * ModbusRegisterMap.FitT0Scale))));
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
            p = 0;
            switch (Ph)
            {
                case t_Ph.A_Wait:
                case t_Ph.A_Next:
                case t_Ph.A_Fit:
                    p = 5 + (Idx * 25.0 / Math.Max(1, Temps != null ? Temps.Length : 1));
                    break;
                case t_Ph.B_T0:
                case t_Ph.B_Gas:
                case t_Ph.B_Hold:
                case t_Ph.B_Samp:
                case t_Ph.B_Fit:
                    p = 35 + ((GasIdx + 1) * 30.0 / Math.Max(1, Gases != null ? Gases.Length : 1));
                    break;
                case t_Ph.C_Gas:
                case t_Ph.C_Wait:
                case t_Ph.C_Next:
                case t_Ph.C_Fit:
                    p = 70 + (Idx * 25.0 / Math.Max(1, Temps != null ? Temps.Length : 1));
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
