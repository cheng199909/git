using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;
using ScottPlot;

namespace Sf6.Wpf.Views
{
    /* 多标气温漂。z = b + K·FA0。不改通道系数，不抓 R0，不写探头。 */
    public partial class CalWizardView
    {
        private double T0D = 28.0;
        private double HoldD = 240.0;
        private double EpsD = 0.2;
        private double[] TempsD;
        private readonly List<t_DriftPt> DriftPts = new List<t_DriftPt>();
        private readonly List<double> DriftTs = new List<double>();
        private readonly List<double> DriftYs = new List<double>();
        private readonly List<double> DriftXs = new List<double>();
        private readonly List<double> DriftTecs = new List<double>();
        private readonly List<double> DriftCs = new List<double>();
        private DateTime DriftSeen = DateTime.MinValue;
        private string DriftFile = "";
        private string DriftNote = "";
        private int DriftQuadSaved;
        private int DriftQuadBack;
        private int DriftKb;
        private double DriftK;
        private double DriftB;
        private double DriftFitRmse = double.NaN;

        private sealed class t_DriftPt
        {
            public double Gas;
            public double Target;
            public double T;
            public double Tec;
            public double Y;
            public double X;
            public double Ratio;
            public double Fa;
            public double FaN;
            public double FaP;
            public double C;
            public int N;
            public double Z;
            public double Fa0;
            public bool Use = true;
        }

        public sealed class t_DriftShow
        {
            private bool _use;
            private int _mute;
            public int Index;
            public Action<int, bool> OnUse;
            public bool Use
            {
                get { return _use; }
                set
                {
                    if (_use == value)
                    {
                        return;
                    }
                    _use = value;
                    if ((_mute == 0) && (OnUse != null))
                    {
                        OnUse(Index, value);
                    }
                }
            }
            public void SetUse(bool v)
            {
                _mute = 1;
                _use = v;
                _mute = 0;
            }
            public string Gas { get; set; }
            public string Target { get; set; }
            public string Temp { get; set; }
            public string Tec { get; set; }
            public string Ref { get; set; }
            public string Act { get; set; }
            public string Ratio { get; set; }
            public string Fa { get; set; }
            public string FaN { get; set; }
            public string FaP { get; set; }
            public string Conc { get; set; }
            public string N { get; set; }
            public string Z { get; set; }
            public string Fa0 { get; set; }
        }

        private void DriftClear()
        {
            DriftPts.Clear();
            DriftReset();
            DriftFile = "";
            DriftNote = "";
            DriftKb = 0;
            DriftK = 0.0;
            DriftB = 0.0;
            DriftFitRmse = double.NaN;
            TempsD = null;
            ShowDrift();
        }

        private void DriftReset()
        {
            DriftTs.Clear();
            DriftYs.Clear();
            DriftXs.Clear();
            DriftTecs.Clear();
            DriftCs.Clear();
            DriftSeen = DateTime.MinValue;
        }

        private bool InDSweep()
        {
            return (Ph == t_Ph.D_Gas) || (Ph == t_Ph.D_Next) || (Ph == t_Ph.D_Wait) || (Ph == t_Ph.D_Fit);
        }

        private bool EnterD(out string err)
        {
            int n;
            double[] gases;
            double[] temps;
            err = "";
            T0D = ParseD(TxtDT0.Text, 28);
            HoldD = ParseD(TxtDHold.Text, 240);
            EpsD = ParseD(TxtDEps.Text, 0.2);
            HoldD = (HoldD < 10) ? 10 : HoldD;
            EpsD = (EpsD < 0.05) ? 0.05 : EpsD;
            n = ParseI(TxtDSteps.Text, 4);
            n = (n < 2) ? 2 : n;
            n = (n > 30) ? 30 : n;
            temps = BuildTemps(ParseD(TxtDLo.Text, 28), ParseD(TxtDHi.Text, 40), n);
            switch (temps == null ? 1 : 0)
            {
                case 1:
                    err = "温漂温度台阶无效";
                    return false;
                default:
                    break;
            }
            gases = ParseDriftGases(TxtDGases.Text);
            switch ((gases == null) || (gases.Length < 1) ? 1 : 0)
            {
                case 1:
                    err = "请填写标气，0 表示零气";
                    return false;
                default:
                    break;
            }
            DriftClear();
            DriftQuadBack = Hub.State.Monitor.FaQuadOn ? 1 : 0;
            DriftQuadSaved = 1;
            Hub.State.Monitor.FaQuadOn = false;
            TempsD = temps;
            Gases = gases;
            GasIdx = 0;
            Idx = 0;
            DriftNote = "T0=" + T0D.ToString("0.00", CultureInfo.InvariantCulture) + "℃  模型 z=b+K·FA₀";
            AskGas(1, GasLabel(Gases[0]));
            Ph = t_Ph.D_Gas;
            SetPhase("请通入 " + GasLabel(Gases[0]) + "，点「已通气」后开始升温");
            Note("温漂采集已暂时关闭浓度温漂，记下的是归一后的 FA");
            Note("温漂 T0=" + T0D.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃  标气 " + Gases.Length.ToString(CultureInfo.InvariantCulture)
                + " 瓶  温度 " + TempsD.Length.ToString(CultureInfo.InvariantCulture)
                + " 档  停留 " + HoldD.ToString("0", CultureInfo.InvariantCulture) + " s");
            switch (CoolOn)
            {
                case 1:
                    Note("温漂试验只升温");
                    break;
                default:
                    break;
            }
            return true;
        }

        private void StepDGas()
        {
            string err;
            switch (GasAck)
            {
                case 0:
                    return;
                default:
                    GasAck = 0;
                    AskGas(0, "");
                    Idx = 0;
                    switch (HeatTo(TempsD[0], out err) ? 1 : 0)
                    {
                        case 0:
                            Fail("设温失败: " + err);
                            return;
                        default:
                            StableSince = DateTime.MinValue;
                            HoldUntil = DateTime.MinValue;
                            StepArm = DateTime.Now;
                            DriftReset();
                            Ph = t_Ph.D_Wait;
                            SetPhase("温漂 " + GasLabel(Gases[GasIdx])
                                + "  目标 " + TempsD[0].ToString("0.##", CultureInfo.InvariantCulture) + "℃");
                            break;
                    }
                    break;
            }
        }

        private void StepDNext()
        {
            string err;
            TouchDrift();
            switch ((TempsD == null) || (Idx >= TempsD.Length) ? 1 : 0)
            {
                case 1:
                    CloseDriftGas();
                    return;
                default:
                    break;
            }
            switch (HeatTo(TempsD[Idx], out err) ? 1 : 0)
            {
                case 0:
                    Fail("设温失败: " + err);
                    return;
                default:
                    StableSince = DateTime.MinValue;
                    HoldUntil = DateTime.MinValue;
                    StepArm = DateTime.Now;
                    DriftReset();
                    Ph = t_Ph.D_Wait;
                    SetPhase("温漂 " + GasLabel(Gases[GasIdx])
                        + "  目标 " + TempsD[Idx].ToString("0.##", CultureInfo.InvariantCulture) + "℃");
                    break;
            }
        }

        private void StepDWait()
        {
            double t;
            TouchDrift();
            CurHold = HoldD;
            CurEps = EpsD;
            OverTempCut();
            CoastApproach();
            switch ((DateTime.Now - StepArm).TotalMinutes > 15.0 ? 1 : 0)
            {
                case 1:
                    switch (DriftTs.Count >= PlateauNeed() ? 1 : 0)
                    {
                        case 1:
                            FlushDrift(Hub.State.Monitor.PendingTecTemp);
                            Idx++;
                            Ph = t_Ph.D_Next;
                            Note("超时，按已有点记入 " + TempsD[Idx - 1].ToString("0.##", CultureInfo.InvariantCulture) + "℃");
                            return;
                        default:
                            SkipDStep("温漂超时未走平，跳过 " + TempsD[Idx].ToString("0.##", CultureInfo.InvariantCulture) + "℃");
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
                    switch (StableAt(TempsD[Idx], out t) ? 1 : 0)
                    {
                        case 0:
                            DriftReset();
                            SetPhase("升温 " + GasLabel(Gases[GasIdx])
                                + "  目标 " + TempsD[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                                + "℃  红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture)
                                + "  TEC " + t.ToString("0.00", CultureInfo.InvariantCulture));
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
                                    DriftReset();
                                    SetPhase("等走平 " + GasLabel(Gases[GasIdx])
                                        + "  目标 " + TempsD[Idx].ToString("0.##", CultureInfo.InvariantCulture)
                                        + "℃  红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture));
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
            AccDrift();
            ArmHold();
            switch (DateTime.Now >= HoldUntil ? 1 : 0)
            {
                case 1:
                    FlushDrift(t);
                    Idx++;
                    Ph = t_Ph.D_Next;
                    break;
                default:
                    SetPhase("保温 " + GasLabel(Gases[GasIdx])
                        + "  " + ((HoldUntil - DateTime.Now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture)
                        + " s  红外 " + IrNow().ToString("0.00", CultureInfo.InvariantCulture));
                    break;
            }
        }

        private void StepDFit()
        {
            FitDriftClose(0);
            FinishDone();
        }

        private void CloseDriftGas()
        {
            double gas;
            gas = Gases[GasIdx];
            FitGas(gas);
            ShowDrift();
            SaveDriftCsv();
            Note(GasLabel(gas) + " 完成，共 " + CountGas(gas).ToString(CultureInfo.InvariantCulture) + " 档");
            GasIdx++;
            Idx = 0;
            HoldUntil = DateTime.MinValue;
            DriftReset();
            switch ((Gases == null) || (GasIdx >= Gases.Length) ? 1 : 0)
            {
                case 1:
                    Ph = t_Ph.D_Fit;
                    SetPhase("采点结束，拟合 z=b+K·FA₀");
                    return;
                default:
                    AskGas(1, GasLabel(Gases[GasIdx]));
                    Ph = t_Ph.D_Gas;
                    SetPhase("请换 " + GasLabel(Gases[GasIdx]) + "，稳定后点「已通气」");
                    return;
            }
        }

        private void SkipDStep(string why)
        {
            Note(why);
            DriftReset();
            HoldUntil = DateTime.MinValue;
            Idx++;
            Ph = t_Ph.D_Next;
        }

        private void DropDStep()
        {
            switch ((Ph == t_Ph.D_Gas) || (Ph == t_Ph.D_Fit) ? 1 : 0)
            {
                case 1:
                    Note("换气或拟合时不能丢掉一档");
                    return;
                default:
                    break;
            }
            switch (DriftTs.Count > 0 ? 1 : 0)
            {
                case 1:
                    SkipDStep("丢掉正在采集的这一档");
                    return;
                default:
                    break;
            }
            switch (DriftPts.Count > 0 ? 1 : 0)
            {
                case 1:
                    DriftPts.RemoveAt(DriftPts.Count - 1);
                    RefitDriftGases();
                    ShowDrift();
                    Note("已删除最后一档，还剩 " + DriftPts.Count.ToString(CultureInfo.InvariantCulture) + " 档");
                    return;
                default:
                    SkipDStep("跳过当前目标");
                    break;
            }
        }

        private void TouchDrift()
        {
            switch ((TempsD != null) && (Idx >= 0) && (Idx < TempsD.Length) ? 1 : 0)
            {
                case 1:
                    StepTgt = TempsD[Idx];
                    break;
                default:
                    break;
            }
        }

        private double DriftProg()
        {
            int ng;
            int nt;
            int done;
            ng = ((Gases == null) || (Gases.Length < 1)) ? 1 : Gases.Length;
            nt = ((TempsD == null) || (TempsD.Length < 1)) ? 1 : TempsD.Length;
            done = (GasIdx * nt) + Idx;
            switch (done < 0 ? 1 : 0)
            {
                case 1:
                    done = 0;
                    break;
                default:
                    break;
            }
            switch (done > (ng * nt) ? 1 : 0)
            {
                case 1:
                    done = ng * nt;
                    break;
                default:
                    break;
            }
            return (100.0 * done) / (ng * nt);
        }

        private void AccDrift()
        {
            t_MonitorBuf m;
            DateTime ts;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                switch ((double.IsNaN(m.PendingPa0) || double.IsNaN(m.PendingPa1) || double.IsNaN(m.PendingTemp)) ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        break;
                }
                ts = (m.TimeStamps.Count > 0) ? m.TimeStamps[m.TimeStamps.Count - 1] : DateTime.MinValue;
                switch ((ts != DateTime.MinValue) && (ts == DriftSeen) ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        DriftSeen = ts;
                        DriftTs.Add(m.PendingTemp);
                        DriftYs.Add(m.PendingPa0);
                        DriftXs.Add(m.PendingPa1);
                        DriftCs.Add(m.PendingConc);
                        DriftTecs.Add(m.PendingTecTemp);
                        break;
                }
            }
        }

        private void FlushDrift(double tecNow)
        {
            t_DriftPt pt;
            t_MonitorBuf m;
            double r0;
            switch (DriftTs.Count < PlateauNeed() ? 1 : 0)
            {
                case 1:
                    Note("本档有效点不足，不记入");
                    DriftReset();
                    return;
                default:
                    break;
            }
            pt = new t_DriftPt();
            pt.Gas = Gases[GasIdx];
            pt.Target = TempsD[Idx];
            pt.T = MedMean(DriftTs);
            pt.Y = MedMean(DriftYs);
            pt.X = MedMean(DriftXs);
            pt.C = MedMean(DriftCs);
            pt.Tec = MedMean(DriftTecs);
            switch (double.IsNaN(pt.Tec) ? 1 : 0)
            {
                case 1:
                    pt.Tec = tecNow;
                    break;
                default:
                    break;
            }
            pt.N = DriftTs.Count;
            pt.Z = double.NaN;
            pt.Fa0 = double.NaN;
            pt.FaP = double.NaN;
            pt.Ratio = (Math.Abs(pt.Y) < 1.0e-9) ? double.NaN : (pt.X / pt.Y);
            m = Hub.State.Monitor;
            r0 = m.FaRZero;
            switch ((r0 > 1.0e-12) && !double.IsNaN(pt.Ratio) ? 1 : 0)
            {
                case 1:
                    pt.Fa = 1.0 - (pt.Ratio / r0);
                    break;
                default:
                    pt.Fa = double.NaN;
                    Note("无 R0 或比值无效，本档 FA 空白");
                    break;
            }
            pt.FaN = FaNormOf(pt.X, pt.Y, pt.T, r0, pt.Fa);
            DriftPts.Add(pt);
            DriftReset();
            FitGas(pt.Gas);
            ShowDrift();
            Note("记入 " + GasLabel(pt.Gas)
                + "  " + pt.T.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃  参考 " + pt.Y.ToString("0", CultureInfo.InvariantCulture)
                + "  测量 " + pt.X.ToString("0", CultureInfo.InvariantCulture)
                + "  FA " + FmtNum(pt.Fa, "0.000000")
                + "  " + pt.N.ToString(CultureInfo.InvariantCulture) + " 点");
        }

        private double FaNormOf(double x, double y, double t, double r0, double faRaw)
        {
            t_MonitorBuf m;
            double yHat;
            double yStar;
            double xHat;
            double xStar;
            double ratio;
            m = Hub.State.Monitor;
            switch ((!m.ChEn) || double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(t) || (r0 <= 1.0e-12) ? 1 : 0)
            {
                case 1:
                    return faRaw;
                default:
                    break;
            }
            TempCorr.AmpEval(m.ChMode, y, t, m.ChT0, m.Pa0Y0, m.Pa0K1, m.Pa0K2, out yHat, out yStar);
            TempCorr.AmpEval(m.ChMode, x, t, m.ChT0, m.Pa1X0, m.Pa1K1, m.Pa1K2, out xHat, out xStar);
            switch (Math.Abs(yStar) < 1.0e-9 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    ratio = xStar / yStar;
                    return 1.0 - (ratio / r0);
            }
        }

        private void FitDriftClose(int unused)
        {
            switch (unused)
            {
                default:
                    break;
            }
            switch (DriftPts.Count < 1 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            RefitDriftGases();
            FitGlobal();
            ShowDrift();
            SaveDriftCsv();
            RefreshCalUi(1);
        }

        private void RefitDriftGases()
        {
            List<double> seen;
            int i;
            seen = new List<double>();
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (SeenGas(seen, DriftPts[i].Gas) ? 1 : 0)
                {
                    case 0:
                        seen.Add(DriftPts[i].Gas);
                        FitGas(DriftPts[i].Gas);
                        break;
                    default:
                        break;
                }
            }
        }

        private void FitGas(double gas)
        {
            double[] ts;
            double[] fs;
            int n;
            int i;
            int m;
            double z;
            double icept;
            double rmse;
            double tMin;
            double tMax;
            double fa0;
            string msg;
            n = CountGas(gas);
            switch (n < 1 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            ts = new double[n];
            fs = new double[n];
            m = 0;
            tMin = 0.0;
            tMax = 0.0;
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (DriftPts[i].Use && SameGas(DriftPts[i].Gas, gas) && !double.IsNaN(DriftPts[i].Fa) && !double.IsNaN(DriftPts[i].T) ? 1 : 0)
                {
                    case 1:
                        ts[m] = DriftPts[i].T;
                        fs[m] = DriftPts[i].Fa;
                        switch (m)
                        {
                            case 0:
                                tMin = ts[m];
                                tMax = ts[m];
                                break;
                            default:
                                tMin = (ts[m] < tMin) ? ts[m] : tMin;
                                tMax = (ts[m] > tMax) ? ts[m] : tMax;
                                break;
                        }
                        m++;
                        break;
                    default:
                        break;
                }
            }
            z = double.NaN;
            icept = 0.0;
            rmse = double.NaN;
            fa0 = double.NaN;
            msg = "";
            switch ((m >= 2) && ((tMax - tMin) >= 1.0) && (FitLine(ts, fs, m, out z, out icept, out rmse, out msg) == 1) ? 1 : 0)
            {
                case 1:
                    fa0 = icept + (z * T0D);
                    Note(GasLabel(gas) + "  z=" + z.ToString("G6", CultureInfo.InvariantCulture)
                        + " /℃  FA0=" + fa0.ToString("0.000000", CultureInfo.InvariantCulture)
                        + "  残差=" + rmse.ToString("G4", CultureInfo.InvariantCulture));
                    break;
                default:
                    break;
            }
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (SameGas(DriftPts[i].Gas, gas) ? 1 : 0)
                {
                    case 1:
                        DriftPts[i].Z = z;
                        DriftPts[i].Fa0 = fa0;
                        switch (double.IsNaN(z) ? 1 : 0)
                        {
                            case 1:
                                DriftPts[i].FaP = double.NaN;
                                break;
                            default:
                                DriftPts[i].FaP = MonitorService.FaDriftPrime(DriftPts[i].Fa, DriftPts[i].T, T0D, 0.0, z);
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
        }

        private void FitGlobal()
        {
            double[] xs;
            double[] ys;
            int i;
            int m;
            double k;
            double b;
            double rmse;
            double lo;
            double hi;
            string msg;
            List<double> seen;
            seen = new List<double>();
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (double.IsNaN(DriftPts[i].Z) || double.IsNaN(DriftPts[i].Fa0) || SeenGas(seen, DriftPts[i].Gas) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        seen.Add(DriftPts[i].Gas);
                        break;
                }
            }
            switch (seen.Count < 2 ? 1 : 0)
            {
                case 1:
                    DriftKb = 0;
                    DriftNote = "z=b+K·FA₀ 至少要两个标气。当前 "
                        + seen.Count.ToString(CultureInfo.InvariantCulture)
                        + " 个。表里的 FA′ 先用该瓶自己的 z 拉回 T0。";
                    Note(DriftNote);
                    return;
                default:
                    break;
            }
            xs = new double[seen.Count];
            ys = new double[seen.Count];
            lo = 0.0;
            hi = 0.0;
            m = 0;
            for (i = 0; i < seen.Count; i++)
            {
                xs[m] = DriftPts[IndexOfGas(seen[i])].Fa0;
                ys[m] = DriftPts[IndexOfGas(seen[i])].Z;
                switch (m)
                {
                    case 0:
                        lo = xs[m];
                        hi = xs[m];
                        break;
                    default:
                        lo = (xs[m] < lo) ? xs[m] : lo;
                        hi = (xs[m] > hi) ? xs[m] : hi;
                        break;
                }
                m++;
            }
            switch (FitLine(xs, ys, m, out k, out b, out rmse, out msg) == 1 ? 1 : 0)
            {
                case 0:
                    DriftKb = 0;
                    DriftNote = "z=b+K·FA₀ 没有拟合出来：" + msg;
                    Note(DriftNote);
                    return;
                default:
                    DriftKb = 1;
                    DriftK = k;
                    DriftB = b;
                    DriftFitRmse = rmse;
                    DriftNote = "z=b+K·FA₀  b=" + b.ToString("G6", CultureInfo.InvariantCulture)
                        + " /℃  K=" + k.ToString("G6", CultureInfo.InvariantCulture)
                        + " /℃  FA₀跨度 " + (hi - lo).ToString("0.000", CultureInfo.InvariantCulture)
                        + "  残差=" + rmse.ToString("G4", CultureInfo.InvariantCulture)
                        + "  FA′=(FA−b·ΔT)/(1+K·ΔT)";
                    ApplyGlobalPrime();
                    PublishDrift();
                    Note(DriftNote);
                    break;
            }
        }

        private void ApplyGlobalPrime()
        {
            int i;
            switch (DriftKb)
            {
                case 0:
                    return;
                default:
                    break;
            }
            for (i = 0; i < DriftPts.Count; i++)
            {
                DriftPts[i].FaP = MonitorService.FaDriftPrime(DriftPts[i].Fa, DriftPts[i].T, T0D, DriftK, DriftB);
            }
        }

        private void PublishDrift()
        {
            t_MonitorBuf m;
            switch (DriftKb)
            {
                case 0:
                    return;
                default:
                    break;
            }
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                m.DriftKb = 1;
                m.DriftK = DriftK;
                m.DriftB = DriftB;
                m.DriftT0 = T0D;
            }
            switch (Hub.Cfg != null ? 1 : 0)
            {
                case 1:
                    Hub.Cfg.DriftKb = 1;
                    Hub.Cfg.DriftK = DriftK;
                    Hub.Cfg.DriftB = DriftB;
                    Hub.Cfg.DriftT0 = T0D;
                    break;
                default:
                    break;
            }
        }

        private void ShowDrift()
        {
            List<t_DriftShow> rows;
            t_DriftShow row;
            t_DriftPt pt;
            int i;
            rows = new List<t_DriftShow>();
            for (i = 0; i < DriftPts.Count; i++)
            {
                pt = DriftPts[i];
                row = new t_DriftShow();
                row.Index = i;
                row.OnUse = OnDriftUse;
                row.SetUse(pt.Use);
                row.Gas = GasLabel(pt.Gas);
                row.Target = pt.Target.ToString("0.##", CultureInfo.InvariantCulture);
                row.Temp = FmtNum(pt.T, "0.00");
                row.Tec = FmtNum(pt.Tec, "0.00");
                row.Ref = FmtNum(pt.Y, "0");
                row.Act = FmtNum(pt.X, "0");
                row.Ratio = FmtNum(pt.Ratio, "0.000000");
                row.Fa = FmtNum(pt.Fa, "0.000000");
                row.FaN = FmtNum(pt.FaN, "0.000000");
                row.FaP = FmtNum(pt.FaP, "0.000000");
                row.Conc = FmtNum(pt.C, "0.00");
                row.N = pt.N.ToString(CultureInfo.InvariantCulture);
                row.Z = FmtNum(pt.Z, "G6");
                row.Fa0 = FmtNum(pt.Fa0, "0.000000");
                rows.Add(row);
            }
            switch (GridDrift != null ? 1 : 0)
            {
                case 1:
                    GridDrift.ItemsSource = rows;
                    break;
                default:
                    break;
            }
        }

        private void OnDriftUse(int index, bool use)
        {
            switch ((index < 0) || (index >= DriftPts.Count) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            DriftPts[index].Use = use;
            Note(GasLabel(DriftPts[index].Gas) + " "
                + DriftPts[index].T.ToString("0.00", CultureInfo.InvariantCulture)
                + "℃ " + (use ? "参加拟合" : "不参加拟合"));
            FitDriftClose(0);
        }

        private void DrawDrift(Plot plot)
        {
            string[] col;
            List<double> seen;
            List<double> tx;
            List<double> fa;
            int i;
            int g;
            int k;
            col = new string[] { "#546E7A", "#1565C0", "#00838F", "#2E7D32", "#EF6C00", "#C62828", "#6A1B9A" };
            seen = new List<double>();
            HideFaAxis(plot);
            plot.Axes.Bottom.Label.Text = "探头温度 ℃";
            plot.Axes.Left.Label.Text = "FA";
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (SeenGas(seen, DriftPts[i].Gas) ? 1 : 0)
                {
                    case 0:
                        seen.Add(DriftPts[i].Gas);
                        break;
                    default:
                        break;
                }
            }
            for (g = 0; g < seen.Count; g++)
            {
                tx = new List<double>();
                fa = new List<double>();
                for (i = 0; i < DriftPts.Count; i++)
                {
                    switch (DriftPts[i].Use && SameGas(DriftPts[i].Gas, seen[g]) && !double.IsNaN(DriftPts[i].T) && !double.IsNaN(DriftPts[i].Fa) ? 1 : 0)
                    {
                        case 1:
                            tx.Add(DriftPts[i].T);
                            fa.Add(DriftPts[i].Fa);
                            break;
                        default:
                            break;
                    }
                }
                k = g % col.Length;
                switch (fa.Count > 0 ? 1 : 0)
                {
                    case 1:
                        PutDots(plot, tx, fa, GasLabel(seen[g]) + " FA", col[k]);
                        break;
                    default:
                        break;
                }
                PutDriftPrime(plot, seen[g], GasLabel(seen[g]) + " FA′", col[k]);
            }
        }

        private void PutDriftPrime(Plot plot, double gas, string name, string hex)
        {
            List<t_DriftPt> rows;
            double[] xs;
            double[] ys;
            int i;
            int j;
            int n;
            t_DriftPt tmp;
            rows = new List<t_DriftPt>();
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (SameGas(DriftPts[i].Gas, gas) && !double.IsNaN(DriftPts[i].FaP) && !double.IsNaN(DriftPts[i].T) ? 1 : 0)
                {
                    case 1:
                        rows.Add(DriftPts[i]);
                        break;
                    default:
                        break;
                }
            }
            n = rows.Count;
            switch (n < 2 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            for (i = 0; i < n; i++)
            {
                for (j = i + 1; j < n; j++)
                {
                    switch (rows[j].T < rows[i].T ? 1 : 0)
                    {
                        case 1:
                            tmp = rows[i];
                            rows[i] = rows[j];
                            rows[j] = tmp;
                            break;
                        default:
                            break;
                    }
                }
            }
            xs = new double[n];
            ys = new double[n];
            for (i = 0; i < n; i++)
            {
                xs[i] = rows[i].T;
                ys[i] = rows[i].FaP;
            }
            PutLine(plot, xs, ys, name, hex);
        }

        private void SaveDriftCsv()
        {
            StringBuilder sb;
            t_MonitorBuf m;
            string dir;
            int adr;
            int i;
            switch (DriftPts.Count < 1 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            try
            {
                switch (DriftFile.Length > 0 ? 1 : 0)
                {
                    case 0:
                        adr = ProbeAdrNow();
                        dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", adr.ToString(CultureInfo.InvariantCulture));
                        Directory.CreateDirectory(dir);
                        DriftFile = Path.Combine(dir, adr.ToString(CultureInfo.InvariantCulture)
                            + "-温漂-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv");
                        break;
                    default:
                        break;
                }
                m = Hub.State.Monitor;
                sb = new StringBuilder();
                sb.Append("# 温漂试验。不改通道系数，不改 R0，不写探头。\r\n");
                sb.Append("# T0=").Append(T0D.ToString("0.00", CultureInfo.InvariantCulture));
                sb.Append(" R0=").Append(m.FaRZero.ToString("G8", CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append("# 通道启用=").Append(m.ChEn ? "1" : "0");
                sb.Append(" 应用到FA=").Append(m.ChToFa ? "1" : "0");
                sb.Append(" 通道T0=").Append(m.ChT0.ToString("0.00", CultureInfo.InvariantCulture));
                sb.Append(" Y25=").Append(m.Pa0Y0.ToString("G8", CultureInfo.InvariantCulture));
                sb.Append(" m=").Append(m.Pa0K1.ToString("G8", CultureInfo.InvariantCulture));
                sb.Append(" n=").Append(m.Pa0K2.ToString("G8", CultureInfo.InvariantCulture));
                sb.Append(" X25=").Append(m.Pa1X0.ToString("G8", CultureInfo.InvariantCulture));
                sb.Append(" a=").Append(m.Pa1K1.ToString("G8", CultureInfo.InvariantCulture));
                sb.Append(" bCh=").Append(m.Pa1K2.ToString("G8", CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append("# FA 为原始值。每个标气先拟合 z、FA0。再拟合 z=b+K*FA0。\r\n");
                sb.Append("# b 为零气斜率，K*FA0 随浓度变。");
                switch (DriftKb)
                {
                    case 1:
                        sb.Append(" b=").Append(DriftB.ToString("G8", CultureInfo.InvariantCulture));
                        sb.Append(" K=").Append(DriftK.ToString("G8", CultureInfo.InvariantCulture));
                        sb.Append("  FA'=(FA-b*(T-T0))/(1+K*(T-T0))");
                        break;
                    default:
                        sb.Append(" b、K 尚未拟合。FA' 暂为该瓶 FA-z*(T-T0)");
                        break;
                }
                sb.Append("\r\n");
                switch (DriftNote.Length > 0 ? 1 : 0)
                {
                    case 1:
                        sb.Append("# ").Append(DriftNote).Append("\r\n");
                        break;
                    default:
                        break;
                }
                sb.Append("标气ppm,目标℃,探头℃,TEC℃,参考,测量,比值,FA,归一FA,FA′,浓度,点数,z,FA0\r\n");
                for (i = 0; i < DriftPts.Count; i++)
                {
                    sb.Append(CsvNum(DriftPts[i].Gas, "0.##")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Target, "0.##")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].T, "0.00")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Tec, "0.00")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Y, "0.0")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].X, "0.0")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Ratio, "0.000000")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Fa, "0.000000")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].FaN, "0.000000")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].FaP, "0.000000")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].C, "0.00")).Append(',');
                    sb.Append(DriftPts[i].N.ToString(CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Z, "G8")).Append(',');
                    sb.Append(CsvNum(DriftPts[i].Fa0, "0.000000"));
                    sb.Append("\r\n");
                }
                File.WriteAllText(DriftFile, sb.ToString(), new UTF8Encoding(true));
                Note("已保存温漂 " + DriftFile);
            }
            catch (Exception ex)
            {
                Note("保存温漂失败: " + ex.Message);
            }
        }

        private string DriftLiveText()
        {
            string gas;
            switch ((Gases != null) && (GasIdx >= 0) && (GasIdx < Gases.Length) ? 1 : 0)
            {
                case 1:
                    gas = GasLabel(Gases[GasIdx]);
                    break;
                default:
                    gas = "—";
                    break;
            }
            return "温漂 " + gas
                + "  已记 " + DriftPts.Count.ToString(CultureInfo.InvariantCulture)
                + " 档  本段 " + DriftTs.Count.ToString(CultureInfo.InvariantCulture) + " 点";
        }

        private int CountGas(double gas)
        {
            int i;
            int n;
            n = 0;
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (DriftPts[i].Use && SameGas(DriftPts[i].Gas, gas) ? 1 : 0)
                {
                    case 1:
                        n++;
                        break;
                    default:
                        break;
                }
            }
            return n;
        }

        private int IndexOfGas(double gas)
        {
            int i;
            for (i = 0; i < DriftPts.Count; i++)
            {
                switch (DriftPts[i].Use && SameGas(DriftPts[i].Gas, gas) && !double.IsNaN(DriftPts[i].Z) ? 1 : 0)
                {
                    case 1:
                        return i;
                    default:
                        break;
                }
            }
            return 0;
        }

        private static bool SameGas(double a, double b)
        {
            return Math.Abs(a - b) < 0.001;
        }

        private static bool SeenGas(List<double> seen, double gas)
        {
            int i;
            for (i = 0; i < seen.Count; i++)
            {
                switch (SameGas(seen[i], gas) ? 1 : 0)
                {
                    case 1:
                        return true;
                    default:
                        break;
                }
            }
            return false;
        }

        private static string GasLabel(double gas)
        {
            switch (gas <= 0.05 ? 1 : 0)
            {
                case 1:
                    return "0 ppm";
                default:
                    return gas.ToString("0.##", CultureInfo.InvariantCulture) + " ppm";
            }
        }

        private static double[] ParseDriftGases(string s)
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
                        switch (v >= 0.0 ? 1 : 0)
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

        private static int FitLine(double[] x, double[] y, int n, out double slope, out double icept, out double rmse, out string msg)
        {
            double sumX;
            double sumY;
            double sumXX;
            double sumXY;
            double den;
            double e;
            int i;
            int m;
            slope = 0.0;
            icept = 0.0;
            rmse = double.NaN;
            msg = "";
            sumX = 0.0;
            sumY = 0.0;
            sumXX = 0.0;
            sumXY = 0.0;
            m = 0;
            switch ((x == null) || (y == null) || (n < 2) ? 1 : 0)
            {
                case 1:
                    msg = "至少两个点";
                    return 0;
                default:
                    break;
            }
            for (i = 0; i < n; i++)
            {
                switch (double.IsNaN(x[i]) || double.IsNaN(y[i]) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        sumX += x[i];
                        sumY += y[i];
                        sumXX += x[i] * x[i];
                        sumXY += x[i] * y[i];
                        m++;
                        break;
                }
            }
            switch (m < 2 ? 1 : 0)
            {
                case 1:
                    msg = "有效点不足";
                    return 0;
                default:
                    break;
            }
            den = (m * sumXX) - (sumX * sumX);
            switch (Math.Abs(den) < 1.0e-12 ? 1 : 0)
            {
                case 1:
                    msg = "横坐标没有拉开";
                    return 0;
                default:
                    break;
            }
            slope = ((m * sumXY) - (sumX * sumY)) / den;
            icept = (sumY - (slope * sumX)) / m;
            e = 0.0;
            for (i = 0; i < n; i++)
            {
                switch (double.IsNaN(x[i]) || double.IsNaN(y[i]) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        e += (y[i] - (icept + (slope * x[i]))) * (y[i] - (icept + (slope * x[i])));
                        break;
                }
            }
            rmse = Math.Sqrt(e / m);
            return 1;
        }

        private static string FmtNum(double v, string spec)
        {
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 1:
                    return "—";
                default:
                    return v.ToString(spec, CultureInfo.InvariantCulture);
            }
        }

        private static string CsvNum(double v, string spec)
        {
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    return v.ToString(spec, CultureInfo.InvariantCulture);
            }
        }
    }
}
