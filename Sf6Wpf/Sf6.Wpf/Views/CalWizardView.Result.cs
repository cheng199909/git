using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;
using ScottPlot;
using ScottPlot.Plottables;

namespace Sf6.Wpf.Views
{
    public sealed class t_CalShowRow
    {
        public string Group { get; set; }
        public string Name { get; set; }
        public string Fit { get; set; }
        public string Read { get; set; }
        public string Before { get; set; }
        public string Hist { get; set; }
        public string Note { get; set; }
        public int Bad { get; set; }
    }

    public partial class CalWizardView
    {
        private readonly ObservableCollection<t_CalShowRow> RegRows = new ObservableCollection<t_CalShowRow>();
        private readonly List<t_ChPt> ChPts = new List<t_ChPt>();
        private t_ProbeCalPack LastPack;
        private t_ProbeCalPack BeforePack;
        private DateTime NextDraw = DateTime.MinValue;
        private int ViewMute;
        private string Shown = "";
        private readonly List<double> ChTs = new List<double>();
        private readonly List<double> ChRs = new List<double>();
        private readonly List<double> ChYs = new List<double>();
        private readonly List<double> ChXs = new List<double>();
        private readonly List<double> ChCs = new List<double>();
        private DateTime ChSeen = DateTime.MinValue;
        private int FitAOk;
        private double FitR25;
        private double FitAlpha;
        private double FitBeta;
        private double FitARmse;
        private int FitBOk;
        private double FitBA;
        private double FitBB;
        private double FitBC;
        private double FitBRmse;
        private int FitYOk;
        private int FitXOk;
        private double FitY0;
        private double FitY1;
        private double FitY2;
        private double FitYRmse;
        private double FitX0;
        private double FitX1;
        private double FitX2;
        private double FitXRmse;
        private int FitZeroOk;
        private double FitZero;

        private sealed class t_ChPt
        {
            public double T;
            public double Traw;
            public double R;
            public double Y;
            public double X;
            public double C;
            public int N;
            public bool Use;
        }

        private void InitResult()
        {
            if (GridReg != null)
            {
                GridReg.ItemsSource = RegRows;
            }
            ViewMute = 1;
            if (CmbView != null)
            {
                CmbView.SelectedIndex = 0;
            }
            ViewMute = 0;
            ShowRegs(null);
            ShowHandFromMonitor();
            ApplyPtGridVis();
            ShowPtcGrid();
        }

        private void ClearResult()
        {
            ChPts.Clear();
            ShowPtGrid();
            ShowPtcGrid();
            ChReset();
            FitAOk = 0;
            FitBOk = 0;
            FitYOk = 0;
            FitXOk = 0;
            Shown = "";
            ShowRegs(LastPack);
            RefreshCalUi(1);
        }

        private void ChReset()
        {
            ChTs.Clear();
            ChRs.Clear();
            ChYs.Clear();
            ChXs.Clear();
            ChCs.Clear();
            HoldIr.Clear();
            HoldTec.Clear();
            ChSeen = DateTime.MinValue;
        }

        private void AccCh()
        {
            t_MonitorBuf m;
            DateTime ts;
            double raw;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                if (double.IsNaN(m.PendingPa0) || double.IsNaN(m.PendingPa1) || double.IsNaN(m.PendingTemp))
                {
                    return;
                }
                ts = (m.TimeStamps.Count > 0) ? m.TimeStamps[m.TimeStamps.Count - 1] : DateTime.MinValue;
                if ((ts != DateTime.MinValue) && (ts == ChSeen))
                {
                    return;
                }
                ChSeen = ts;
                raw = m.PendingTemp;
                switch ((IrFixOk == 1) ? 1 : 0)
                {
                    case 1:
                        raw = (IrFixK * raw) + IrFixB;
                        break;
                    default:
                        break;
                }
                ChTs.Add(raw);
                ChRs.Add(m.HasPendingPtc ? (double)(ushort)m.PendingPtcRaw : double.NaN);
                ChYs.Add(m.PendingPa0);
                ChXs.Add(m.PendingPa1);
                ChCs.Add(m.PendingConc);
            }
        }

        /* 稳定段：每 5 点取中值，再把这些中值平均。 */
        private void FlushCh()
        {
            t_ChPt pt;
            if (ChTs.Count < PlateauNeed())
            {
                Note("本段有效点不足，不画点");
                ChReset();
                return;
            }
            pt = new t_ChPt();
            pt.Traw = MedMean(ChTs);
            pt.T = pt.Traw;
            pt.R = MedPtc(ChRs);
            pt.Y = MedMean(ChYs);
            pt.X = MedMean(ChXs);
            pt.C = MedMean(ChCs);
            pt.N = ChTs.Count;
            pt.Use = (pt.N >= 2);
            ChPts.Add(pt);
            ChReset();
            if (pt.Use)
            {
                Note("记入一档 " + pt.T.ToString("0.00", CultureInfo.InvariantCulture)
                    + "℃  " + pt.N.ToString(CultureInfo.InvariantCulture) + " 点");
            }
            else
            {
                Note("本档只有 " + pt.N.ToString(CultureInfo.InvariantCulture)
                    + " 个点，默认不参加拟合。需要时在表里勾上。");
            }
            ShowPtGrid();
            RefreshCalUi(1);
        }

        private int CopyKept(List<t_ChPt> dst)
        {
            int i;
            dst.Clear();
            for (i = 0; i < ChPts.Count; i++)
            {
                if (ChPts[i].Use)
                {
                    dst.Add(ChPts[i]);
                }
            }
            return dst.Count;
        }

        private void ShowPtGrid()
        {
            List<t_CalPtRow> rows;
            t_CalPtRow row;
            int i;
            if (GridPts == null)
            {
                return;
            }
            rows = new List<t_CalPtRow>();
            for (i = 0; i < ChPts.Count; i++)
            {
                double yHat;
                double xHat;
                double star;
                row = new t_CalPtRow();
                row.Index = i;
                row.Temp = ChPts[i].T.ToString("0.00", CultureInfo.InvariantCulture);
                row.N = ChPts[i].N;
                row.Ref = ChPts[i].Y.ToString("0", CultureInfo.InvariantCulture);
                row.Act = ChPts[i].X.ToString("0", CultureInfo.InvariantCulture);
                row.Conc = double.IsNaN(ChPts[i].C) ? "—" : ChPts[i].C.ToString("0.00", CultureInfo.InvariantCulture);
                yHat = double.NaN;
                xHat = double.NaN;
                switch (FitYOk == 1 ? 1 : 0)
                {
                    case 1:
                        TempCorr.AmpEval(TempCorr.ModeRat, ChPts[i].Y, ChPts[i].T, T0C, FitY0, FitY1, FitY2, out yHat, out star);
                        break;
                    default:
                        break;
                }
                switch (FitXOk == 1 ? 1 : 0)
                {
                    case 1:
                        TempCorr.AmpEval(TempCorr.ModeRat, ChPts[i].X, ChPts[i].T, T0C, FitX0, FitX1, FitX2, out xHat, out star);
                        break;
                    default:
                        break;
                }
                row.YFit = double.IsNaN(yHat) ? "—" : yHat.ToString("0.0", CultureInfo.InvariantCulture);
                row.YErr = double.IsNaN(yHat) ? "—" : (ChPts[i].Y - yHat).ToString("0.0", CultureInfo.InvariantCulture);
                row.XFit = double.IsNaN(xHat) ? "—" : xHat.ToString("0.0", CultureInfo.InvariantCulture);
                row.XErr = double.IsNaN(xHat) ? "—" : (ChPts[i].X - xHat).ToString("0.0", CultureInfo.InvariantCulture);
                switch (ChPts[i].N < 2 ? 1 : 0)
                {
                    case 1:
                        row.State = ChPts[i].Use ? "单点已参加" : "单点未参加";
                        break;
                    default:
                        row.State = ChPts[i].Use ? "已参加" : "未参加";
                        break;
                }
                row.OnUse = OnPtUse;
                row.SetUse(ChPts[i].Use);
                rows.Add(row);
            }
            GridPts.ItemsSource = rows;
        }

        private void OnPtUse(int index, bool use)
        {
            string word;
            if ((index < 0) || (index >= ChPts.Count))
            {
                return;
            }
            ChPts[index].Use = use;
            word = use ? "参加拟合" : "不参加拟合";
            Note(ChPts[index].T.ToString("0.00", CultureInfo.InvariantCulture) + "℃ " + word);
            RefitKept();
        }

        public sealed class t_CalPtRow
        {
            private bool _use;
            private int _mute;
            public int Index;
            public string Temp { get; set; }
            public int N { get; set; }
            public string Ref { get; set; }
            public string Act { get; set; }
            public string Conc { get; set; }
            public string YFit { get; set; }
            public string YErr { get; set; }
            public string XFit { get; set; }
            public string XErr { get; set; }
            public string State { get; set; }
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
        }

        private static double MedMean(List<double> src)
        {
            List<double> raw;
            double[] meds;
            int n;
            int i;
            int groups;
            int left;
            int g;
            double sum;
            const int win = 5;
            raw = new List<double>();
            n = (src == null) ? 0 : src.Count;
            for (i = 0; i < n; i++)
            {
                if (!double.IsNaN(src[i]))
                {
                    raw.Add(src[i]);
                }
            }
            n = raw.Count;
            if (n < 1)
            {
                return double.NaN;
            }
            if (n < win)
            {
                return MedSlice(raw, 0, n);
            }
            groups = n / win;
            left = n % win;
            if (left >= 3)
            {
                groups++;
            }
            meds = new double[groups];
            g = 0;
            for (i = 0; i + win <= n; i += win)
            {
                meds[g] = MedSlice(raw, i, win);
                g++;
            }
            if (left >= 3)
            {
                meds[g] = MedSlice(raw, n - left, left);
            }
            sum = 0;
            for (i = 0; i < groups; i++)
            {
                sum += meds[i];
            }
            return sum / groups;
        }

        private static double MedSlice(List<double> src, int start, int n)
        {
            double[] b;
            int i;
            b = new double[n];
            for (i = 0; i < n; i++)
            {
                b[i] = src[start + i];
            }
            Array.Sort(b);
            return b[n / 2];
        }

        private static double MedPtc(List<double> src)
        {
            List<double> ok;
            int i;
            ok = new List<double>();
            switch (src == null ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            for (i = 0; i < src.Count; i++)
            {
                switch ((!double.IsNaN(src[i])) && (src[i] > 1.0) ? 1 : 0)
                {
                    case 1:
                        ok.Add(src[i]);
                        break;
                    default:
                        break;
                }
            }
            switch (ok.Count < 1 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    return MedMean(ok);
            }
        }

        /* PTC 重拟合后，用该档电阻按新 R25/α/β 重算通道温度。 */
        private void ApplyChPtcTemp()
        {
            int i;
            int n;
            double t;
            n = 0;
            switch (FitAOk == 1 ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            for (i = 0; i < ChPts.Count; i++)
            {
                switch ((!double.IsNaN(ChPts[i].R)) && (ChPts[i].R > 1.0) ? 1 : 0)
                {
                    case 1:
                        t = TempCorr.PtcT(ChPts[i].R, FitR25, FitAlpha, FitBeta);
                        switch ((!double.IsNaN(t)) && (t >= -20.0) && (t <= 80.0) ? 1 : 0)
                        {
                            case 1:
                                ChPts[i].T = t;
                                n++;
                                break;
                            default:
                                ChPts[i].T = double.IsNaN(ChPts[i].Traw) ? ChPts[i].T : ChPts[i].Traw;
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    Note("通道温度已按新 PTC 重算 " + n.ToString(CultureInfo.InvariantCulture) + " 档");
                    break;
                default:
                    break;
            }
        }

        private void KeepFitA(t_FitAns ans)
        {
            FitAOk = 1;
            FitR25 = ans.K1;
            FitAlpha = ans.K2;
            FitBeta = ans.K3;
            FitARmse = ans.Rmse;
            PushTecHist();
            ShowRegs(LastPack);
            RefreshCalUi(1);
        }

        private void KeepFitB(t_FaFitAns ans)
        {
            FitBOk = 1;
            FitBA = ans.A;
            FitBB = ans.B;
            FitBC = ans.C;
            FitBRmse = ans.Rmse;
            ShowRegs(LastPack);
            RefreshCalUi(1);
        }

        private void KeepFitC(t_FitAns yAns, t_FitAns xAns, int save)
        {
            FitYOk = (yAns != null) && (yAns.Ok == 1) ? 1 : 0;
            FitXOk = (xAns != null) && (xAns.Ok == 1) ? 1 : 0;
            if (FitYOk == 1)
            {
                FitY0 = yAns.Y0;
                FitY1 = yAns.K1;
                FitY2 = yAns.K2;
                FitYRmse = yAns.Rmse;
            }
            if (FitXOk == 1)
            {
                FitX0 = xAns.Y0;
                FitX1 = xAns.K1;
                FitX2 = xAns.K2;
                FitXRmse = xAns.Rmse;
            }
            PushChHist();
            ShowRegs(LastPack);
            RefreshCalUi(1);
            ShowHandFromMonitor();
            if (save == 1)
            {
                try
                {
                    Note("拟合已存 " + WriteFitPack(null));
                }
                catch (Exception ex)
                {
                    Note("拟合结果没能存盘: " + ex.Message);
                }
            }
        }

        private void BtnSaveFit_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg;
            t_ProbeCalPack pack;
            string dir;
            string why;
            pack = BuildFitPack(out why);
            if (pack == null)
            {
                Tip(why);
                return;
            }
            dir = FitPackDir();
            Directory.CreateDirectory(dir);
            dlg = new SaveFileDialog
            {
                Filter = ProbeCalPack.FileFilter,
                InitialDirectory = dir,
                FileName = FitPackName()
            };
            if (dlg.ShowDialog() != true)
            {
                return;
            }
            try
            {
                FileAtom.Write(dlg.FileName, ProbeCalPack.ToJson(pack));
                Note("拟合已存 " + dlg.FileName);
                Tip("已保存拟合\n之后用单探头串口打开标定页，点「导入并写回」。\n" + dlg.FileName);
            }
            catch (Exception ex)
            {
                Tip("保存失败: " + ex.Message);
                Note("保存拟合失败: " + ex.Message);
            }
        }

        private string WriteFitPack(string path)
        {
            t_ProbeCalPack pack;
            string why;
            string dir;
            pack = BuildFitPack(out why);
            if (pack == null)
            {
                throw new InvalidOperationException(why);
            }
            if (string.IsNullOrEmpty(path))
            {
                dir = FitPackDir();
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, FitPackName());
            }
            FileAtom.Write(path, ProbeCalPack.ToJson(pack));
            return path;
        }

        private string FitPackDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "SF6标定档案", ProbeAdrNow().ToString(CultureInfo.InvariantCulture));
        }

        private string FitPackName()
        {
            return ProbeAdrNow().ToString(CultureInfo.InvariantCulture)
                + "-拟合-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                + ".json";
        }

        /* 只放已拟合的寄存器。缺的不放，导入时不会把 0 写进探头。 */
        private t_ProbeCalPack BuildFitPack(out string why)
        {
            t_ProbeCalPack pack;
            int yOk;
            int xOk;
            double t0;
            double y0;
            double y1;
            double y2;
            double x0;
            double x1;
            double x2;
            why = "";
            yOk = FitYOk;
            xOk = FitXOk;
            t0 = T0C;
            y0 = FitY0;
            y1 = FitY1;
            y2 = FitY2;
            x0 = FitX0;
            x1 = FitX1;
            x2 = FitX2;
            if ((yOk != 1) && (xOk != 1))
            {
                t_ChFitSnap s;
                s = (Hub.Cfg != null && Hub.Cfg.ChFitHist != null && Hub.Cfg.ChFitHist.Count > 0)
                    ? Hub.Cfg.ChFitHist[0] : null;
                if (s == null)
                {
                    why = "还没有通道拟合";
                    return null;
                }
                yOk = 1;
                xOk = 1;
                t0 = s.T0;
                y0 = s.Y0;
                y1 = s.Yk1;
                y2 = s.Yk2;
                x0 = s.X0;
                x1 = s.Xk1;
                x2 = s.Xk2;
            }
            pack = new t_ProbeCalPack();
            pack.At = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            pack.SlaveId = ProbeAdrNow();
            pack.Note = "拟合结果。用单探头串口导入写回，不要经无线。只含已拟合的系数。";
            pack.Regs = new List<t_ProbeCalReg>();
            pack.Miss = new List<string>();
            FillFitPackHead(pack);
            if (yOk == 1)
            {
                AddFitI32(pack, ModbusRegisterMap.RefTcAmpHAddr, ModbusRegisterMap.RefTcAmpLAddr, "参考Y25", y0, ModbusRegisterMap.OptAmpScale);
                AddFitI32(pack, ModbusRegisterMap.RefTcAHAddr, ModbusRegisterMap.RefTcALAddr, "参考m", y1, ModbusRegisterMap.OptAScale);
                AddFitI32(pack, ModbusRegisterMap.RefTcBHAddr, ModbusRegisterMap.RefTcBLAddr, "参考n", y2, ModbusRegisterMap.OptBScale);
            }
            if (xOk == 1)
            {
                AddFitI32(pack, ModbusRegisterMap.ActTcAmpHAddr, ModbusRegisterMap.ActTcAmpLAddr, "测量X25", x0, ModbusRegisterMap.OptAmpScale);
                AddFitI32(pack, ModbusRegisterMap.ActTcAHAddr, ModbusRegisterMap.ActTcALAddr, "测量a", x1, ModbusRegisterMap.OptAScale);
                AddFitI32(pack, ModbusRegisterMap.ActTcBHAddr, ModbusRegisterMap.ActTcBLAddr, "测量b", x2, ModbusRegisterMap.OptBScale);
            }
            AddFitU16(pack, ModbusRegisterMap.FitT0Addr, "T0", "B浓度",
                (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(t0 * ModbusRegisterMap.FitT0Scale))));
            if (FitAOk == 1)
            {
                short bhi;
                ushort blo;
                AddFitU16(pack, ModbusRegisterMap.KtyR25Addr, "PTC R25", "A-PTC",
                    (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(FitR25))));
                AddFitU16(pack, ModbusRegisterMap.KtyAAddr, "PTC α", "A-PTC",
                    (ushort)(short)TempCorr.PtcPackAlpha(FitAlpha));
                TempCorr.PtcPackBeta(FitBeta, out bhi, out blo);
                AddFitU16(pack, ModbusRegisterMap.KtyBhAddr, "PTC β高", "A-PTC", (ushort)bhi);
                AddFitU16(pack, ModbusRegisterMap.KtyBlAddr, "PTC β低", "A-PTC", blo);
            }
            switch (ConcReady())
            {
                case 1:
                    AddFitConc(pack);
                    break;
                default:
                    break;
            }
            why = "";
            return pack;
        }

        private void FillFitPackHead(t_ProbeCalPack pack)
        {
            short yr;
            short dr;
            short hr;
            short lr;
            short vr;
            short v2;
            switch ((Hub == null) || (Hub.Proto == null) || !Hub.Proto.IsConnected ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            yr = 0;
            dr = 0;
            hr = 0;
            lr = 0;
            vr = 0;
            v2 = 0;
            switch ((Hub.Proto.TryReadOnce(ModbusRegisterMap.SnYmAddr, out yr) == 1)
                && (Hub.Proto.TryReadOnce(ModbusRegisterMap.SnDayAddr, out dr) == 1)
                && (Hub.Proto.TryReadOnce(ModbusRegisterMap.SnHiAddr, out hr) == 1)
                && (Hub.Proto.TryReadOnce(ModbusRegisterMap.SnLoAddr, out lr) == 1) ? 1 : 0)
            {
                case 1:
                    pack.Sn = ProbeReg.Pr_Sn((ushort)yr, (ushort)dr, (ushort)hr, (ushort)lr);
                    break;
                default:
                    pack.Sn = "";
                    break;
            }
            switch ((Hub.Proto.TryReadOnce(ModbusRegisterMap.VerAddr, out vr) == 1)
                && (Hub.Proto.TryReadOnce(ModbusRegisterMap.Ver2Addr, out v2) == 1) ? 1 : 0)
            {
                case 1:
                    pack.ProbeVer = ((ushort)vr).ToString(CultureInfo.InvariantCulture)
                        + "." + ((ushort)v2).ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    pack.ProbeVer = "";
                    break;
            }
        }

        private static void AddFitU16(t_ProbeCalPack pack, ushort addr, string name, string group, ushort val)
        {
            t_ProbeCalReg row;
            row = new t_ProbeCalReg();
            row.Addr = addr;
            row.Name = name;
            row.Group = group;
            row.Val = val;
            row.Def = 0;
            row.Hex = "0x" + val.ToString("X4", CultureInfo.InvariantCulture);
            pack.Regs.Add(row);
        }

        private void AddFitConc(t_ProbeCalPack pack)
        {
            t_MonitorBuf m;
            m = Hub.State.Monitor;
            AddFitU16(pack, ModbusRegisterMap.ConcModelAddr, "浓度公式", "B浓度",
                (ushort)((m.FaCmode == MonitorService.FaModePhys) ? 0
                    : ((m.FaCmode == MonitorService.FaModeSplit) ? 2 : 1)));
            switch (m.FaCmode)
            {
                case MonitorService.FaModePhys:
                    switch (NewRegOn())
                    {
                        case 1:
                            AddFitF32(pack, ModbusRegisterMap.CalInvSpanHAddr, "纯反演Span", m.FaPhysSpan);
                            AddFitF32(pack, ModbusRegisterMap.CalInvBHAddr, "纯反演b", m.FaPhysB);
                            AddFitF32(pack, ModbusRegisterMap.CalInvCHAddr, "纯反演c", m.FaPhysC);
                            break;
                        default:
                            switch (m.FaGainPhys > 0 ? 1 : 0)
                            {
                                case 1:
                                    AddFitU16(pack, ModbusRegisterMap.FullAddr, "物理增益", "B浓度",
                                        (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(m.FaGainPhys))));
                                    break;
                                default:
                                    break;
                            }
                            AddFitU16(pack, ModbusRegisterMap.ConcTrimAddr, "物理α", "B浓度",
                                (ushort)(short)Math.Round(m.FaAlphaPhys * ModbusRegisterMap.ConcTrimScale));
                            break;
                    }
                    break;
                case MonitorService.FaModeSplit:
                    AddFitU16(pack, ModbusRegisterMap.SegLoFsAddr, "低段满量程", "分段",
                        (ushort)Math.Max(0, Math.Min(65535, (int)Math.Round(((m.SplitGas > 1.0) ? m.SplitGas : 100.0) * 100.0))));
                    switch (NewRegOn())
                    {
                        case 1:
                            AddFitF32(pack, ModbusRegisterMap.CalLoSpanHAddr, "低段Span", m.SplitLoA);
                            AddFitF32(pack, ModbusRegisterMap.CalLoBHAddr, "低段b", m.SplitLoB);
                            AddFitF32(pack, ModbusRegisterMap.CalLoCHAddr, "低段c", m.SplitLoC);
                            AddFitF32(pack, ModbusRegisterMap.CalHiSpanHAddr, "高段Span", m.SplitHiSpan);
                            AddFitF32(pack, ModbusRegisterMap.CalHiBHAddr, "高段b", m.SplitHiB);
                            AddFitF32(pack, ModbusRegisterMap.CalHiCHAddr, "高段c", m.SplitHiC);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    switch (NewRegOn())
                    {
                        case 1:
                            AddFitF32(pack, ModbusRegisterMap.CalPolyAHAddr, "拟合a", (FitBOk == 1) ? FitBA : m.FaFitA);
                            AddFitF32(pack, ModbusRegisterMap.CalPolyBHAddr, "拟合b", (FitBOk == 1) ? FitBB : m.FaFitB);
                            AddFitF32(pack, ModbusRegisterMap.CalPolyCHAddr, "拟合c", (FitBOk == 1) ? FitBC : m.FaK0);
                            break;
                        default:
                            AddFitI32(pack, ModbusRegisterMap.PolyAHAddr, ModbusRegisterMap.PolyALAddr, "拟合a",
                                (FitBOk == 1) ? FitBA : m.FaFitA, ModbusRegisterMap.ConcTrimScale);
                            AddFitI32(pack, ModbusRegisterMap.PolyBHAddr, ModbusRegisterMap.PolyBLAddr, "拟合b",
                                (FitBOk == 1) ? FitBB : m.FaFitB, ModbusRegisterMap.ConcTrimScale);
                            AddFitI32(pack, ModbusRegisterMap.PolyCHAddr, ModbusRegisterMap.PolyCLAddr, "拟合c",
                                (FitBOk == 1) ? FitBC : m.FaK0, ModbusRegisterMap.ConcTrimScale);
                            break;
                    }
                    break;
            }
        }

        private static void AddFitF32(t_ProbeCalPack pack, ushort hiAddr, string name, double v)
        {
            ushort hi;
            ushort lo;
            TempCorr.F32Split((float)v, out hi, out lo);
            AddFitU16(pack, hiAddr, name + "高", "B浓度", hi);
            AddFitU16(pack, (ushort)(hiAddr + 1), name + "低", "B浓度", lo);
        }

        private static void AddFitI32(t_ProbeCalPack pack, ushort hiAddr, ushort loAddr, string name, double v, double scale)
        {
            long n;
            short hi;
            ushort lo;
            n = (long)Math.Round(v * scale);
            n = (n > int.MaxValue) ? int.MaxValue : n;
            n = (n < int.MinValue) ? int.MinValue : n;
            TempCorr.PtcSplitI32((int)n, out hi, out lo);
            AddFitU16(pack, hiAddr, name + "高", "C通道", (ushort)hi);
            AddFitU16(pack, loAddr, name + "低", "C通道", lo);
        }

        private void RefreshCalUi(int force)
        {
            FollowView();
            PaintLive();
            switch (ViewKind() == "A" ? 1 : 0)
            {
                case 1:
                    ShowPtcGrid();
                    break;
                default:
                    break;
            }
            if ((force == 0) && (DateTime.Now < NextDraw))
            {
                return;
            }
            NextDraw = DateTime.Now.AddSeconds(1);
            DrawCal();
        }

        private void FollowView()
        {
            string k;
            int ix;
            k = KindOf(Ph);
            if ((k.Length == 0) || (k == Shown) || (CmbView == null))
            {
                return;
            }
            Shown = k;
            switch (k)
            {
                case "C":
                    ix = 1;
                    break;
                case "D":
                    ix = 2;
                    break;
                default:
                    ix = 0;
                    break;
            }
            if (CmbView.SelectedIndex == ix)
            {
                return;
            }
            ViewMute = 1;
            CmbView.SelectedIndex = ix;
            ViewMute = 0;
        }

        private static string KindOf(t_Ph ph)
        {
            switch (ph)
            {
                case t_Ph.A_Next:
                case t_Ph.A_Wait:
                case t_Ph.A_Fit:
                    return "A";
                case t_Ph.B_T0:
                case t_Ph.B_Gas:
                case t_Ph.B_Hold:
                case t_Ph.B_Samp:
                case t_Ph.B_Fit:
                    return "B";
                case t_Ph.C_Gas:
                case t_Ph.C_Next:
                case t_Ph.C_Wait:
                case t_Ph.C_Fit:
                    return "C";
                case t_Ph.D_Gas:
                case t_Ph.D_Next:
                case t_Ph.D_Wait:
                case t_Ph.D_Fit:
                    return "D";
                default:
                    return "";
            }
        }

        private string ViewKind()
        {
            int ix;
            ix = (CmbView != null) ? CmbView.SelectedIndex : 0;
            switch (ix)
            {
                case 1:
                    return "C";
                case 2:
                    return "D";
                default:
                    return "A";
            }
        }

        private void CmbView_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (ViewMute != 0)
            {
                return;
            }
            ApplyPtGridVis();
            ShowPtcGrid();
            DrawCal();
            PaintLive();
        }

        private void ApplyPtGridVis()
        {
            string kind;
            kind = ViewKind();
            switch (GridPtc != null ? 1 : 0)
            {
                case 1:
                    GridPtc.Visibility = (kind == "A") ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            switch (GridPts != null ? 1 : 0)
            {
                case 1:
                    GridPts.Visibility = (kind == "C") ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            switch (GridPtc != null ? 1 : 0)
            {
                case 1:
                    Grid.SetRowSpan(GridPtc, (kind == "A") ? 2 : 1);
                    break;
                default:
                    break;
            }
            switch (GridPts != null ? 1 : 0)
            {
                case 1:
                    Grid.SetRowSpan(GridPts, (kind == "C") ? 2 : 1);
                    break;
                default:
                    break;
            }
            switch (GridDrift != null ? 1 : 0)
            {
                case 1:
                    GridDrift.Visibility = (kind == "D") ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            switch (BtnPtAll != null ? 1 : 0)
            {
                case 1:
                    BtnPtAll.Visibility = ((kind == "A") || (kind == "C") || (kind == "D")) ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
            switch (BtnPtNone != null ? 1 : 0)
            {
                case 1:
                    BtnPtNone.Visibility = ((kind == "A") || (kind == "C") || (kind == "D")) ? Visibility.Visible : Visibility.Collapsed;
                    break;
                default:
                    break;
            }
        }

        private void SetPtUseAll(bool use)
        {
            List<int> keys;
            int i;
            string kind;
            kind = ViewKind();
            switch (kind == "A" ? 1 : 0)
            {
                case 1:
                    keys = ReadyPtcKeys();
                    for (i = 0; i < keys.Count; i++)
                    {
                        Bins[keys[i]].Use = use;
                    }
                    ShowPtcGrid();
                    RefitPtcKept();
                    return;
                default:
                    break;
            }
            switch (kind == "C" ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < ChPts.Count; i++)
                    {
                        ChPts[i].Use = use;
                    }
                    ShowPtGrid();
                    RefitKept();
                    break;
                default:
                    break;
            }
            switch (kind == "D" ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < DriftPts.Count; i++)
                    {
                        DriftPts[i].Use = use;
                    }
                    ShowDrift();
                    FitDriftClose(0);
                    break;
                default:
                    break;
            }
        }

        private List<int> ReadyPtcKeys()
        {
            List<int> keys;
            t_Bin b;
            keys = new List<int>();
            foreach (KeyValuePair<int, t_Bin> kv in Bins)
            {
                b = kv.Value;
                switch ((b != null) && (b.N >= BinNeedA) ? 1 : 0)
                {
                    case 1:
                        keys.Add(kv.Key);
                        break;
                    default:
                        break;
                }
            }
            keys.Sort(delegate(int a, int c)
            {
                t_Bin ba;
                t_Bin bc;
                ba = Bins[a];
                bc = Bins[c];
                return ba.T.CompareTo(bc.T);
            });
            return keys;
        }

        private void ShowPtcGrid()
        {
            List<t_PtcPtRow> rows;
            List<int> keys;
            t_PtcPtRow row;
            int i;
            switch (GridPtc != null ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            keys = ReadyPtcKeys();
            rows = GridPtc.ItemsSource as List<t_PtcPtRow>;
            switch ((rows != null) && (rows.Count == keys.Count) && (PtcKeysSame(rows, keys) == 1) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < keys.Count; i++)
                    {
                        FillPtcRow(rows[i], keys[i]);
                    }
                    return;
                default:
                    break;
            }
            rows = new List<t_PtcPtRow>();
            for (i = 0; i < keys.Count; i++)
            {
                row = new t_PtcPtRow();
                FillPtcRow(row, keys[i]);
                rows.Add(row);
            }
            GridPtc.ItemsSource = rows;
        }

        private static int PtcKeysSame(List<t_PtcPtRow> rows, List<int> keys)
        {
            int i;
            for (i = 0; i < keys.Count; i++)
            {
                switch (rows[i].Key == keys[i] ? 1 : 0)
                {
                    case 0:
                        return 0;
                    default:
                        break;
                }
            }
            return 1;
        }

        private void FillPtcRow(t_PtcPtRow row, int key)
        {
            t_Bin b;
            double pred;
            b = Bins[key];
            row.Key = key;
            row.Temp = b.T.ToString("0.00", CultureInfo.InvariantCulture);
            row.R = b.R.ToString("0.0", CultureInfo.InvariantCulture);
            row.N = b.N;
            switch (FitAOk == 1 ? 1 : 0)
            {
                case 1:
                    pred = TempCorr.PtcR(FitR25, FitAlpha, FitBeta, b.T);
                    row.Fit = pred.ToString("0.0", CultureInfo.InvariantCulture);
                    row.Err = (b.R - pred).ToString("0.0", CultureInfo.InvariantCulture);
                    break;
                default:
                    row.Fit = "—";
                    row.Err = "—";
                    break;
            }
            row.OnUse = OnPtcUse;
            row.SetUse(b.Use);
        }

        private void OnPtcUse(int key, bool use)
        {
            t_Bin b;
            string word;
            switch (Bins.TryGetValue(key, out b) && (b != null) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            b.Use = use;
            word = use ? "参加拟合" : "不参加拟合";
            Note("PTC " + b.T.ToString("0.00", CultureInfo.InvariantCulture) + "℃ " + word);
            RefitPtcKept();
        }

        private void RefitPtcKept()
        {
            double[] r;
            double[] t;
            double[] w;
            int n;
            t_FitAns ans;
            n = CollectBins(out r, out t, out w);
            switch (n < 4 ? 1 : 0)
            {
                case 1:
                    FitAOk = 0;
                    Note("参加拟合 " + n.ToString(CultureInfo.InvariantCulture) + " 档，PTC 二阶至少 4 档");
                    RefreshCalUi(1);
                    DrawCal();
                    return;
                default:
                    break;
            }
            ans = TempCorr.FitRt(r, t, w, n);
            switch (ans.Ok)
            {
                case 0:
                    FitAOk = 0;
                    Note("PTC 拟合失败: " + ans.Msg);
                    RefreshCalUi(1);
                    break;
                default:
                    Note("已按勾选重新拟合 PTC，参加 " + n.ToString(CultureInfo.InvariantCulture) + " 档"
                        + (InASweep() ? "。扫温继续。" : ""));
                    KeepFitA(ans);
                    switch (FillPtcUi != null ? 1 : 0)
                    {
                        case 1:
                            FillPtcUi(ans.K1, ans.K2, ans.K3);
                            break;
                        default:
                            break;
                    }
                    ApplyChPtcTemp();
                    break;
            }
            DrawCal();
        }

        public sealed class t_PtcPtRow : System.ComponentModel.INotifyPropertyChanged
        {
            private bool _use;
            private int _mute;
            private string _temp;
            private string _r;
            private string _fit;
            private string _err;
            private int _n;
            public int Key;
            public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
            public string Temp
            {
                get { return _temp; }
                set { SetStr(ref _temp, value, "Temp"); }
            }
            public string R
            {
                get { return _r; }
                set { SetStr(ref _r, value, "R"); }
            }
            public string Fit
            {
                get { return _fit; }
                set { SetStr(ref _fit, value, "Fit"); }
            }
            public string Err
            {
                get { return _err; }
                set { SetStr(ref _err, value, "Err"); }
            }
            public int N
            {
                get { return _n; }
                set
                {
                    switch (_n == value ? 1 : 0)
                    {
                        case 1:
                            return;
                        default:
                            _n = value;
                            Raise("N");
                            break;
                    }
                }
            }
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
                        OnUse(Key, value);
                    }
                }
            }
            public void SetUse(bool v)
            {
                _mute = 1;
                _use = v;
                _mute = 0;
                Raise("Use");
            }

            private void SetStr(ref string field, string value, string name)
            {
                switch (string.Equals(field, value, StringComparison.Ordinal) ? 1 : 0)
                {
                    case 1:
                        return;
                    default:
                        field = value;
                        Raise(name);
                        break;
                }
            }

            private void Raise(string name)
            {
                switch (PropertyChanged != null ? 1 : 0)
                {
                    case 1:
                        PropertyChanged(this, new System.ComponentModel.PropertyChangedEventArgs(name));
                        break;
                    default:
                        break;
                }
            }
        }

        private int ProbeAdrNow()
        {
            int slave;
            slave = ((Hub != null) && (Hub.Proto != null)) ? Hub.Proto.SlaveId : 0;
            return MainWindow.ProbeAdrOf((Hub != null) ? Hub.Cfg : null, slave);
        }

        private void BtnSaveCalChart_Click(object sender, RoutedEventArgs e)
        {
            string dir;
            string stem;
            string png;
            string txt;
            string kind;
            int adr;
            if (PlotCal == null)
            {
                return;
            }
            kind = ViewKind();
            adr = ProbeAdrNow();
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SF6标定档案", adr.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            stem = adr.ToString(CultureInfo.InvariantCulture)
                + ((kind == "D") ? "-温漂-" : ((kind == "C") ? "-通道阶梯-" : "-PTC阶梯-"))
                + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            png = Path.Combine(dir, stem + ".png");
            txt = Path.Combine(dir, stem + ".txt");
            try
            {
                PlotCal.Plot.SavePng(png, 1400, 800);
                switch (kind)
                {
                    case "D":
                        SaveDriftCsv();
                        Note("已保存温漂图 " + png);
                        break;
                    case "C":
                        File.WriteAllText(txt, StairText(png), Encoding.UTF8);
                        Note("已保存图表 " + png);
                        break;
                    default:
                        File.WriteAllText(txt, PtcText(png), Encoding.UTF8);
                        Note("已保存图表 " + png);
                        break;
                }
            }
            catch (Exception ex)
            {
                Note("保存图表失败: " + ex.Message);
            }
        }

        private string StairText(string png)
        {
            StringBuilder sb;
            double[] ys;
            double[] xs;
            double[] cs;
            double[] rs;
            int i;
            int n;
            int kc;
            int kr;
            double ratio;
            double mid;
            sb = new StringBuilder();
            n = ChPts.Count;
            sb.Append("标定阶梯（通道扫温）\r\n");
            sb.Append("横轴是停稳后的红外温度。参考、测量是该档中值，浓度是同一档的中值。\r\n");
            if (n < 1)
            {
                sb.Append("还没有停稳档。\r\n");
                sb.Append("图 ").Append(png).Append("\r\n");
                return sb.ToString();
            }
            ys = new double[n];
            xs = new double[n];
            cs = new double[n];
            rs = new double[n];
            kc = 0;
            kr = 0;
            sb.Append("档  红外℃  参考  测量  比值  浓度  点数  参考差  测量差  参加\r\n");
            for (i = 0; i < n; i++)
            {
                double yHat;
                double xHat;
                double star;
                ys[i] = ChPts[i].Y;
                xs[i] = ChPts[i].X;
                ratio = (Math.Abs(ChPts[i].Y) < 1.0e-6) ? double.NaN : (ChPts[i].X / ChPts[i].Y);
                yHat = double.NaN;
                xHat = double.NaN;
                switch (FitYOk == 1 ? 1 : 0)
                {
                    case 1:
                        TempCorr.AmpEval(TempCorr.ModeRat, ChPts[i].Y, ChPts[i].T, T0C, FitY0, FitY1, FitY2, out yHat, out star);
                        break;
                    default:
                        break;
                }
                switch (FitXOk == 1 ? 1 : 0)
                {
                    case 1:
                        TempCorr.AmpEval(TempCorr.ModeRat, ChPts[i].X, ChPts[i].T, T0C, FitX0, FitX1, FitX2, out xHat, out star);
                        break;
                    default:
                        break;
                }
                sb.Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(ChPts[i].T.ToString("0.00", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(ChPts[i].Y.ToString("0", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(ChPts[i].X.ToString("0", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(double.IsNaN(ratio) ? "—" : ratio.ToString("0.0000", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(double.IsNaN(ChPts[i].C) ? "—" : ChPts[i].C.ToString("0.00", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(ChPts[i].N.ToString(CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(double.IsNaN(yHat) ? "—" : (ChPts[i].Y - yHat).ToString("0.0", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(double.IsNaN(xHat) ? "—" : (ChPts[i].X - xHat).ToString("0.0", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(ChPts[i].Use ? "是" : "否").Append("\r\n");
                if (!double.IsNaN(ChPts[i].C))
                {
                    cs[kc] = ChPts[i].C;
                    kc++;
                }
                if (!double.IsNaN(ratio))
                {
                    rs[kr] = ratio;
                    kr++;
                }
            }
            Array.Resize(ref cs, kc);
            Array.Resize(ref rs, kr);
            mid = double.NaN;
            if (kc >= 1)
            {
                Array.Sort(cs);
                mid = cs[kc / 2];
            }
            sb.Append("\r\n各档浓度\r\n");
            AppendStepBands(sb, cs, "0.00");
            if (!double.IsNaN(mid))
            {
                sb.Append("各档相对浓度中值\r\n");
                for (i = 0; i < n; i++)
                {
                    if (double.IsNaN(ChPts[i].C))
                    {
                        continue;
                    }
                    sb.Append("档").Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append("  ");
                    sb.Append((ChPts[i].C - mid).ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture)).Append("\r\n");
                }
            }
            sb.Append("\r\n参考幅值\r\n");
            ys = FiniteOf(ys);
            Array.Sort(ys);
            AppendStepBands(sb, ys, "0");
            sb.Append("\r\n测量幅值\r\n");
            xs = FiniteOf(xs);
            Array.Sort(xs);
            AppendStepBands(sb, xs, "0");
            sb.Append("\r\n比值 测量/参考\r\n");
            if (kr >= 2)
            {
                Array.Sort(rs);
            }
            AppendStepBands(sb, rs, "0.0000");
            sb.Append("\r\n相关参数\r\n");
            sb.Append("T0 ").Append(T0C.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ℃\r\n");
            if (FitYOk == 1)
            {
                sb.Append("参考 Y25 ").Append(FitY0.ToString("0.0", CultureInfo.InvariantCulture));
                sb.Append("  m ").Append(FitY1.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  n ").Append(FitY2.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  RMSE ").Append(FitYRmse.ToString("0.0", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            else
            {
                sb.Append("参考尚未拟合\r\n");
            }
            if (FitXOk == 1)
            {
                sb.Append("测量 X25 ").Append(FitX0.ToString("0.0", CultureInfo.InvariantCulture));
                sb.Append("  a ").Append(FitX1.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  b ").Append(FitX2.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  RMSE ").Append(FitXRmse.ToString("0.0", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            else
            {
                sb.Append("测量尚未拟合\r\n");
            }
            if (IrFixOk == 1)
            {
                sb.Append("红外修正  TEC=").Append(IrFixK.ToString("0.0000", CultureInfo.InvariantCulture));
                sb.Append("*红外+").Append(IrFixB.ToString("0.00", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            if ((Noise95 > 0) && !double.IsNaN(Noise95))
            {
                sb.Append("空跑 95% 宽度 ").Append(Noise95.ToString("0.00", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            if ((Step100 > 0) && !double.IsNaN(Step100))
            {
                sb.Append("各档浓度 100% 宽度 ").Append(Step100.ToString("0.00", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            if (FitAOk == 1)
            {
                sb.Append("PTC R25 ").Append(FitR25.ToString("0.0", CultureInfo.InvariantCulture));
                sb.Append("  α ").Append(FitAlpha.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  β ").Append(FitBeta.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  RMSE ").Append(FitARmse.ToString("0.0", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            sb.Append("图 ").Append(png).Append("\r\n");
            return sb.ToString();
        }

        private string PtcText(string png)
        {
            StringBuilder sb;
            List<t_Bin> rows;
            double[] r;
            double[] t;
            int i;
            int n;
            sb = new StringBuilder();
            rows = new List<t_Bin>();
            foreach (t_Bin b in Bins.Values)
            {
                if ((b != null) && (b.N >= BinNeedA))
                {
                    rows.Add(b);
                }
            }
            rows.Sort(delegate(t_Bin a, t_Bin b) { return a.T.CompareTo(b.T); });
            n = rows.Count;
            sb.Append("标定阶梯（PTC 电阻–温度）\r\n");
            sb.Append("横轴是 TEC，纵轴是停稳后的 PTC。\r\n");
            if (n < 1)
            {
                sb.Append("还没有够点数的温段。\r\n");
                sb.Append("图 ").Append(png).Append("\r\n");
                return sb.ToString();
            }
            r = new double[n];
            t = new double[n];
            sb.Append("档  TEC℃  PTC  拟合  差  点数  参加\r\n");
            for (i = 0; i < n; i++)
            {
                double pred;
                t[i] = rows[i].T;
                r[i] = rows[i].R;
                sb.Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(rows[i].T.ToString("0.00", CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(rows[i].R.ToString("0.0", CultureInfo.InvariantCulture)).Append("  ");
                switch (FitAOk == 1 ? 1 : 0)
                {
                    case 1:
                        pred = TempCorr.PtcR(FitR25, FitAlpha, FitBeta, rows[i].T);
                        sb.Append(pred.ToString("0.0", CultureInfo.InvariantCulture)).Append("  ");
                        sb.Append((rows[i].R - pred).ToString("0.0", CultureInfo.InvariantCulture)).Append("  ");
                        break;
                    default:
                        sb.Append("—  —  ");
                        break;
                }
                sb.Append(rows[i].N.ToString(CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(rows[i].Use ? "是" : "否").Append("\r\n");
            }
            sb.Append("\r\nPTC\r\n");
            Array.Sort(r);
            AppendStepBands(sb, r, "0.0");
            sb.Append("\r\nTEC\r\n");
            Array.Sort(t);
            AppendStepBands(sb, t, "0.00");
            sb.Append("\r\n相关参数\r\n");
            if (FitAOk == 1)
            {
                sb.Append("R25 ").Append(FitR25.ToString("0.0", CultureInfo.InvariantCulture));
                sb.Append("  α ").Append(FitAlpha.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  β ").Append(FitBeta.ToString("G6", CultureInfo.InvariantCulture));
                sb.Append("  RMSE ").Append(FitARmse.ToString("0.0", CultureInfo.InvariantCulture)).Append("\r\n");
            }
            else
            {
                sb.Append("尚未拟合\r\n");
            }
            sb.Append("图 ").Append(png).Append("\r\n");
            return sb.ToString();
        }

        private static void AppendStepBands(StringBuilder sb, double[] sorted, string fmt)
        {
            double[] pcts;
            int i;
            if ((sorted == null) || (sorted.Length < 2))
            {
                sb.Append("点不足\r\n");
                return;
            }
            sb.Append("中值 ").Append(sorted[sorted.Length / 2].ToString(fmt, CultureInfo.InvariantCulture)).Append("\r\n");
            pcts = new double[] { 100, 99, 98, 97, 95, 90 };
            for (i = 0; i < pcts.Length; i++)
            {
                AppendOneBand(sb, sorted, pcts[i], fmt);
            }
        }

        private static void AppendOneBand(StringBuilder sb, double[] sorted, double pct, string fmt)
        {
            double tail;
            double lo;
            double hi;
            tail = (100.0 - pct) / 200.0;
            lo = AtSorted(sorted, tail);
            hi = AtSorted(sorted, 1.0 - tail);
            sb.Append(pct.ToString("0.##", CultureInfo.InvariantCulture)).Append("%  ");
            sb.Append(lo.ToString(fmt, CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(hi.ToString(fmt, CultureInfo.InvariantCulture)).Append("  宽 ");
            sb.Append((hi - lo).ToString(fmt, CultureInfo.InvariantCulture)).Append("\r\n");
        }

        private static double[] FiniteOf(double[] src)
        {
            double[] b;
            int i;
            int k;
            b = new double[(src == null) ? 0 : src.Length];
            k = 0;
            for (i = 0; i < b.Length; i++)
            {
                if (!double.IsNaN(src[i]))
                {
                    b[k] = src[i];
                    k++;
                }
            }
            Array.Resize(ref b, k);
            return b;
        }

        private static double AtSorted(double[] b, double p)
        {
            int i;
            i = (int)Math.Round((b.Length - 1) * p);
            i = (i < 0) ? 0 : i;
            i = (i >= b.Length) ? (b.Length - 1) : i;
            return b[i];
        }

        private void PaintLive()
        {
            string live;
            string fit;
            int done;
            int curN;
            double tec;
            live = "尚未采样";
            fit = "点不够时不画拟合线";
            done = 0;
            curN = 0;
            tec = double.NaN;
            foreach (t_Bin b in Bins.Values)
            {
                if ((b != null) && (b.N >= BinNeedA) && b.Use)
                {
                    done++;
                }
            }
            lock (Hub.State.DataLock)
            {
                if (Hub.State.Monitor.HasPendingTec && !double.IsNaN(Hub.State.Monitor.PendingTecTemp))
                {
                    tec = Hub.State.Monitor.PendingTecTemp;
                    int k = (int)Math.Round(tec / 0.3);
                    t_Bin b;
                    if (Bins.TryGetValue(k, out b) && (b != null))
                    {
                        curN = b.N;
                    }
                }
            }
            switch (KindOf(Ph))
            {
                case "A":
                    live = "当前 "
                        + (double.IsNaN(tec) ? "—" : tec.ToString("0.00", CultureInfo.InvariantCulture))
                        + "℃  本段 " + curN.ToString(CultureInfo.InvariantCulture)
                        + "/" + BinNeedA.ToString(CultureInfo.InvariantCulture)
                        + "  已完成温段 " + done.ToString(CultureInfo.InvariantCulture);
                    break;
                case "B":
                    live = "B 已有标气点 " + FitPts.Count.ToString(CultureInfo.InvariantCulture)
                        + "  本窗 " + NFa.ToString(CultureInfo.InvariantCulture) + " 点";
                    break;
                case "C":
                    live = "本段 " + ChTs.Count.ToString(CultureInfo.InvariantCulture)
                        + " 点  已完成温段 " + ChPts.Count.ToString(CultureInfo.InvariantCulture)
                        + (double.IsNaN(tec) ? "" : ("  TEC " + tec.ToString("0.00", CultureInfo.InvariantCulture) + "℃"))
                        + FaLiveText();
                    break;
                case "D":
                    live = DriftLiveText();
                    break;
                default:
                    break;
            }
            switch (ViewKind())
            {
                case "A":
                    fit = (FitAOk == 1)
                        ? ("R25=" + FitR25.ToString("0.0", CultureInfo.InvariantCulture)
                            + "  α=" + FitAlpha.ToString("G5", CultureInfo.InvariantCulture)
                            + "  β=" + FitBeta.ToString("G5", CultureInfo.InvariantCulture)
                            + "  RMSE=" + FitARmse.ToString("0.0", CultureInfo.InvariantCulture))
                        : ((done < 4) ? "温段不足 4 个，还不能拟合" : "等待 A 拟合");
                    break;
                case "B":
                    fit = (FitBOk == 1)
                        ? ("a=" + FitBA.ToString("G5", CultureInfo.InvariantCulture)
                            + "  b=" + FitBB.ToString("G5", CultureInfo.InvariantCulture)
                            + "  c=" + FitBC.ToString("G5", CultureInfo.InvariantCulture)
                            + "  RMSE=" + FitBRmse.ToString("0.000", CultureInfo.InvariantCulture) + " ppm")
                        : ((FitPts.Count < 1) ? "还没有标气点，不画曲线" : "等待 B 拟合");
                    break;
                case "D":
                    fit = (DriftNote.Length > 0) ? DriftNote : "温漂：各标气至少两个温度后才有 z，两个标气以上才拟合 K、b";
                    break;
                default:
                    fit = ((FitYOk == 1) || (FitXOk == 1))
                        ? ("T0=" + T0C.ToString("0.00", CultureInfo.InvariantCulture)
                            + "℃  参考 RMSE=" + ((FitYOk == 1) ? FitYRmse.ToString("0.0", CultureInfo.InvariantCulture) : "—")
                            + "  测量 RMSE=" + ((FitXOk == 1) ? FitXRmse.ToString("0.0", CultureInfo.InvariantCulture) : "—"))
                        : ((ChPts.Count < 4) ? "通道温段不足，还不能拟合" : "等待 C 拟合");
                    fit = fit + FaFitNote();
                    break;
            }
            if (LblLive != null)
            {
                LblLive.Text = live;
            }
            if (LblFit != null)
            {
                LblFit.Text = fit;
            }
        }

        private void DrawCal()
        {
            Plot plot;
            if (PlotCal == null)
            {
                return;
            }
            plot = PlotCal.Plot;
            plot.Clear();
            switch (ViewKind())
            {
                case "B":
                    DrawB(plot);
                    break;
                case "C":
                    DrawC(plot);
                    break;
                case "D":
                    DrawDrift(plot);
                    break;
                default:
                    DrawA(plot);
                    break;
            }
            plot.Axes.AutoScale();
            plot.ShowLegend();
            PlotCal.Refresh();
        }

        private void DrawA(Plot plot)
        {
            List<double> xs;
            List<double> ys;
            double t0;
            double t1;
            double[] fx;
            double[] fy;
            int i;
            xs = new List<double>();
            ys = new List<double>();
            List<double> ux;
            List<double> uy;
            ux = new List<double>();
            uy = new List<double>();
            foreach (t_Bin b in Bins.Values)
            {
                if ((b == null) || (b.N < BinNeedA))
                {
                    continue;
                }
                switch (b.Use ? 1 : 0)
                {
                    case 1:
                        xs.Add(b.T);
                        ys.Add(b.R);
                        break;
                    default:
                        ux.Add(b.T);
                        uy.Add(b.R);
                        break;
                }
            }
            HideFaAxis(plot);
            plot.Axes.Bottom.Label.Text = "TEC ℃";
            plot.Axes.Left.Label.Text = "PTC";
            if (ux.Count >= 1)
            {
                PutDots(plot, ux, uy, "不参加", "#90A4AE");
            }
            if (xs.Count >= 1)
            {
                PutDots(plot, xs, ys, "温段", "#1565C0");
            }
            if ((FitAOk != 1) || (xs.Count < 2))
            {
                return;
            }
            t0 = xs[0];
            t1 = xs[0];
            for (i = 1; i < xs.Count; i++)
            {
                t0 = (xs[i] < t0) ? xs[i] : t0;
                t1 = (xs[i] > t1) ? xs[i] : t1;
            }
            fx = new double[41];
            fy = new double[41];
            for (i = 0; i < 41; i++)
            {
                fx[i] = t0 + ((t1 - t0) * i / 40.0);
                fy[i] = TempCorr.PtcR(FitR25, FitAlpha, FitBeta, fx[i]);
            }
            PutLine(plot, fx, fy, "拟合", "#E65100");
        }

        private void DrawB(Plot plot)
        {
            List<double> xs;
            List<double> ys;
            double fa0;
            double fa1;
            double den;
            double fa;
            double[] fx;
            double[] fy;
            int i;
            xs = new List<double>();
            ys = new List<double>();
            for (i = 0; i < FitPts.Count; i++)
            {
                xs.Add(FitPts[i].Gas);
                ys.Add(FitPts[i].FaP);
            }
            HideFaAxis(plot);
            plot.Axes.Bottom.Label.Text = "标气 ppm";
            plot.Axes.Left.Label.Text = "Fa";
            if (xs.Count >= 1)
            {
                PutDots(plot, xs, ys, "标气", "#2E7D32");
            }
            if ((FitBOk != 1) || (ys.Count < 2))
            {
                return;
            }
            fa0 = ys[0];
            fa1 = ys[0];
            for (i = 1; i < ys.Count; i++)
            {
                fa0 = (ys[i] < fa0) ? ys[i] : fa0;
                fa1 = (ys[i] > fa1) ? ys[i] : fa1;
            }
            den = MonitorService.FaDens(Hub.State.Monitor, T0B);
            if (double.IsNaN(den) || (den < 1.0e-6))
            {
                den = 1.0;
            }
            fx = new double[41];
            fy = new double[41];
            for (i = 0; i < 41; i++)
            {
                fa = fa0 + ((fa1 - fa0) * i / 40.0);
                fy[i] = fa;
                fx[i] = ((((FitBA * fa) + FitBB) * fa) + FitBC) * fa * den;
            }
            PutLine(plot, fx, fy, "拟合", "#EF6C00");
        }

        private void DrawC(Plot plot)
        {
            List<double> tx;
            List<double> y;
            List<double> x;
            List<double> ux;
            List<double> uy;
            List<double> uz;
            int i;
            tx = new List<double>();
            y = new List<double>();
            x = new List<double>();
            ux = new List<double>();
            uy = new List<double>();
            uz = new List<double>();
            for (i = 0; i < ChPts.Count; i++)
            {
                if (ChPts[i].Use)
                {
                    tx.Add(ChPts[i].T);
                    y.Add(ChPts[i].Y);
                    x.Add(ChPts[i].X);
                }
                else
                {
                    ux.Add(ChPts[i].T);
                    uy.Add(ChPts[i].Y);
                    uz.Add(ChPts[i].X);
                }
            }
            HideFaAxis(plot);
            plot.Axes.Bottom.Label.Text = (FitAOk == 1) ? "通道温度 ℃" : "探头温度 ℃";
            plot.Axes.Left.Label.Text = "幅值";
            if (ux.Count >= 1)
            {
                PutDots(plot, ux, uy, "参考不参加", "#90A4AE");
                PutDots(plot, ux, uz, "测量不参加", "#B0BEC5");
            }
            if (tx.Count >= 1)
            {
                PutDots(plot, tx, y, "参考", "#1565C0");
                PutDots(plot, tx, x, "测量", "#6A1B9A");
            }
            if (tx.Count >= 2)
            {
                if (FitYOk == 1)
                {
                    PutAmpLine(plot, tx, FitY0, FitY1, FitY2, "参考拟合", "#0D47A1");
                }
                if (FitXOk == 1)
                {
                    PutAmpLine(plot, tx, FitX0, FitX1, FitX2, "测量拟合", "#4A148C");
                }
            }
            DrawCFa(plot, tx, y, x);
            DrawConc(plot, tx);
        }

        private void DrawConc(Plot plot, List<double> tx)
        {
            List<double> tt;
            List<double> cc;
            int i;
            double mid;
            double[] xs;
            double[] lo;
            double[] hi;
            tt = new List<double>();
            cc = new List<double>();
            for (i = 0; i < ChPts.Count; i++)
            {
                if (double.IsNaN(ChPts[i].C))
                {
                    continue;
                }
                tt.Add(ChPts[i].T);
                cc.Add(ChPts[i].C);
            }
            if (tt.Count < 1)
            {
                return;
            }
            plot.Axes.Right.IsVisible = true;
            plot.Axes.Right.Label.Text = "浓度";
            PutOn(plot, tt, cc, "停稳浓度", "#C62828", 0, plot.Axes.Right);
            if ((tt.Count < 2) || (Noise95 <= 0) || double.IsNaN(Noise95))
            {
                return;
            }
            mid = 0;
            for (i = 0; i < cc.Count; i++)
            {
                mid += cc[i];
            }
            mid = mid / cc.Count;
            xs = new double[] { tt[0], tt[tt.Count - 1] };
            lo = new double[] { mid - (Noise95 / 2.0), mid - (Noise95 / 2.0) };
            hi = new double[] { mid + (Noise95 / 2.0), mid + (Noise95 / 2.0) };
            PutOn(plot, xs, lo, "空跑95%下", "#90A4AE", 1, plot.Axes.Right);
            PutOn(plot, xs, hi, "空跑95%上", "#90A4AE", 1, plot.Axes.Right);
        }

        private void DrawCFa(Plot plot, List<double> tx, List<double> y, List<double> x)
        {
            List<double> ft;
            List<double> raw;
            List<double> st;
            List<double> sf;
            double r0;
            double fa;
            double t0;
            double t1;
            int i;
            r0 = R0Now();
            if ((tx.Count < 1) || (r0 <= 1.0e-12))
            {
                return;
            }
            ft = new List<double>();
            raw = new List<double>();
            st = new List<double>();
            sf = new List<double>();
            for (i = 0; i < tx.Count; i++)
            {
                fa = FaRaw(x[i], y[i], r0);
                if (double.IsNaN(fa))
                {
                    continue;
                }
                ft.Add(tx[i]);
                raw.Add(fa);
                fa = FaStarAt(x[i], y[i], tx[i], r0);
                if (double.IsNaN(fa))
                {
                    continue;
                }
                st.Add(tx[i]);
                sf.Add(fa);
            }
            if (ft.Count < 1)
            {
                return;
            }
            plot.Axes.Right.IsVisible = true;
            plot.Axes.Right.Label.Text = "FA";
            PutOn(plot, ft, raw, "原始 FA", "#EF6C00", 0, plot.Axes.Right);
            t0 = ft[0];
            t1 = ft[0];
            for (i = 1; i < ft.Count; i++)
            {
                t0 = (ft[i] < t0) ? ft[i] : t0;
                t1 = (ft[i] > t1) ? ft[i] : t1;
            }
            if (t1 <= t0)
            {
                t0 = t0 - 1.0;
                t1 = t1 + 1.0;
            }
            PutZero(plot, t0, t1);
            if ((FitYOk != 1) || (FitXOk != 1))
            {
                return;
            }
            if (st.Count >= 1)
            {
                PutOn(plot, st, sf, "补偿后 FA*", "#2E7D32", 1, plot.Axes.Right);
            }
        }

        private string FaLiveText()
        {
            double y;
            double x;
            double t;
            double r0;
            double raw;
            double star;
            string s;
            lock (Hub.State.DataLock)
            {
                r0 = Hub.State.Monitor.FaRZero;
                y = Hub.State.Monitor.PendingPa0;
                x = Hub.State.Monitor.PendingPa1;
                t = Hub.State.Monitor.PendingTemp;
            }
            if (r0 <= 1.0e-12)
            {
                return "  FA 需先做 B 抓零点";
            }
            raw = FaRaw(x, y, r0);
            s = "  FA " + (double.IsNaN(raw) ? "—" : raw.ToString("0.000", CultureInfo.InvariantCulture));
            if ((FitYOk == 1) && (FitXOk == 1))
            {
                star = FaStarAt(x, y, t, r0);
                s = s + "  FA* " + (double.IsNaN(star) ? "—" : star.ToString("0.000", CultureInfo.InvariantCulture));
            }
            return s;
        }

        private string FaFitNote()
        {
            double r0;
            double sum;
            double fa;
            int n;
            int i;
            r0 = R0Now();
            if (r0 <= 1.0e-12)
            {
                return "  无 R0，不画 FA";
            }
            if ((FitYOk != 1) || (FitXOk != 1) || (ChPts.Count < 1))
            {
                return "";
            }
            sum = 0;
            n = 0;
            for (i = 0; i < ChPts.Count; i++)
            {
                fa = FaStarAt(ChPts[i].X, ChPts[i].Y, ChPts[i].T, r0);
                if (double.IsNaN(fa))
                {
                    continue;
                }
                sum += fa;
                n++;
            }
            if (n < 1)
            {
                return "";
            }
            return "  FA*均=" + (sum / n).ToString("0.000", CultureInfo.InvariantCulture);
        }

        private double R0Now()
        {
            double r0;
            lock (Hub.State.DataLock)
            {
                r0 = Hub.State.Monitor.FaRZero;
            }
            return r0;
        }

        private static double FaRaw(double x, double y, double r0)
        {
            if (double.IsNaN(x) || double.IsNaN(y) || (Math.Abs(y) < 1.0e-12) || (r0 <= 1.0e-12))
            {
                return double.NaN;
            }
            return 1.0 - ((x / y) / r0);
        }

        private double FaStarAt(double x, double y, double t, double r0)
        {
            double yHat;
            double yStar;
            double xHat;
            double xStar;
            if ((FitYOk != 1) || (FitXOk != 1) || double.IsNaN(t))
            {
                return double.NaN;
            }
            TempCorr.AmpEval(TempCorr.ModeRat, y, t, T0C, FitY0, FitY1, FitY2, out yHat, out yStar);
            TempCorr.AmpEval(TempCorr.ModeRat, x, t, T0C, FitX0, FitX1, FitX2, out xHat, out xStar);
            return FaRaw(xStar, yStar, r0);
        }

        private static void PutZero(Plot plot, double t0, double t1)
        {
            Scatter s;
            s = plot.Add.Scatter(new double[] { t0, t1 }, new double[] { 0.0, 0.0 });
            s.LegendText = "FA=0";
            s.Color = Color.FromHex("#757575");
            s.MarkerSize = 0;
            s.LineWidth = 1;
            s.LinePattern = LinePattern.Dashed;
            s.Axes.YAxis = plot.Axes.Right;
        }

        private static void HideFaAxis(Plot plot)
        {
            plot.Axes.Right.IsVisible = false;
            plot.Axes.Right.Label.Text = "";
        }

        private static void PutOn(Plot plot, IList<double> xs, IList<double> ys, string name, string hex, int line, IYAxis axis)
        {
            Scatter s;
            s = plot.Add.Scatter(ToArray(xs), ToArray(ys));
            s.LegendText = name;
            s.Color = Color.FromHex(hex);
            if (line == 1)
            {
                s.MarkerSize = 0;
                s.LineWidth = 2;
            }
            else
            {
                s.LineWidth = 0;
                s.MarkerSize = 8;
            }
            if (axis != null)
            {
                s.Axes.YAxis = axis;
            }
        }

        private static double[] ToArray(IList<double> src)
        {
            double[] a;
            int i;
            a = new double[src.Count];
            for (i = 0; i < src.Count; i++)
            {
                a[i] = src[i];
            }
            return a;
        }

        private void PutAmpLine(Plot plot, List<double> tx, double y0, double k1, double k2, string name, string hex)
        {
            double t0;
            double t1;
            double hat;
            double star;
            double[] fx;
            double[] fy;
            int i;
            t0 = tx[0];
            t1 = tx[0];
            for (i = 1; i < tx.Count; i++)
            {
                t0 = (tx[i] < t0) ? tx[i] : t0;
                t1 = (tx[i] > t1) ? tx[i] : t1;
            }
            fx = new double[41];
            fy = new double[41];
            for (i = 0; i < 41; i++)
            {
                fx[i] = t0 + ((t1 - t0) * i / 40.0);
                TempCorr.AmpEval(TempCorr.ModeRat, 0, fx[i], T0C, y0, k1, k2, out hat, out star);
                fy[i] = hat;
            }
            PutLine(plot, fx, fy, name, hex);
        }

        private static void PutDots(Plot plot, List<double> xs, List<double> ys, string name, string hex)
        {
            Scatter s;
            s = plot.Add.Scatter(xs.ToArray(), ys.ToArray());
            s.LegendText = name;
            s.LineWidth = 0;
            s.MarkerSize = 8;
            s.Color = Color.FromHex(hex);
        }

        private static void PutLine(Plot plot, double[] xs, double[] ys, string name, string hex)
        {
            Scatter s;
            s = plot.Add.Scatter(xs, ys);
            s.LegendText = name;
            s.MarkerSize = 0;
            s.LineWidth = 2;
            s.Color = Color.FromHex(hex);
        }

        private async void BtnReadRegs_Click(object sender, RoutedEventArgs e)
        {
            DeviceHostClient link;
            t_ProbeCalPack pack;
            int slave;
            if (UseWireless())
            {
                link = WirelessLink();
                if (link == null)
                {
                    Tip("请先连接 718 无线");
                    return;
                }
                TipBusy("正在读取标定寄存器…");
                try
                {
                    pack = ProbeCalPack.FromReads(await Task.Run(() => link.ReadCalAll()));
                    ShowRegs(pack);
                    TipBusy(ReadTip(pack));
                    Note("已读取 " + ReadText(pack));
                    ResumeCalAfterRead();
                }
                catch (Exception ex)
                {
                    TipBusy("读取失败");
                    Note("读取失败: " + ex.Message);
                }
                return;
            }
            if ((Hub == null) || (Hub.Proto == null) || !Hub.Proto.IsConnected)
            {
                Tip("请先连接 718，或连接探头串口");
                return;
            }
            slave = (Hub.Cfg != null) && (Hub.Cfg.Comm != null) ? Hub.Cfg.Comm.SlaveId : 248;
            TipBusy("正在读取标定寄存器…");
            try
            {
                pack = await ReadPackHeld(slave);
                ShowRegs(pack);
                TipBusy("寄存器已显示");
                Note("已读取 " + ProbeCalPack.Summary(pack));
            }
            catch (Exception ex)
            {
                TipBusy("读取失败");
                Note("读取失败: " + ex.Message);
            }
        }

        private async void ReadBackAsync()
        {
            DeviceHostClient link;
            t_ProbeCalPack pack;
            if (!UseWireless())
            {
                ShowRegs(LastPack);
                return;
            }
            link = WirelessLink();
            if (link == null)
            {
                return;
            }
            TipBusy("正在回读标定寄存器…");
            try
            {
                pack = ProbeCalPack.FromReads(await Task.Run(() => link.ReadCalAll()));
                ShowRegs(pack);
                TipBusy(ReadTip(pack));
                Note("回读 " + ReadText(pack));
                ResumeCalAfterRead();
            }
            catch (Exception ex)
            {
                TipBusy("回读失败");
                Note("回读失败: " + ex.Message);
            }
        }

        private static string ReadText(t_ProbeCalPack pack)
        {
            string s;
            s = ProbeCalPack.Summary(pack);
            if ((pack != null) && (pack.Regs != null) && (pack.Miss != null)
                && (pack.Regs.Count > 0) && (pack.Miss.Count == pack.Regs.Count))
            {
                s = s + "  探头没有应答，这些 0 是占位，不能用来判断标定";
            }
            return s;
        }

        private static string ReadTip(t_ProbeCalPack pack)
        {
            if ((pack != null) && (pack.Regs != null) && (pack.Miss != null)
                && (pack.Regs.Count > 0) && (pack.Miss.Count == pack.Regs.Count))
            {
                return "探头没有应答";
            }
            return "寄存器已显示";
        }

        private void PushTecHist()
        {
            t_TecFitSnap s;
            switch (Hub.Cfg == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            if (Hub.Cfg.TecFitHist == null)
            {
                Hub.Cfg.TecFitHist = new List<t_TecFitSnap>();
            }
            s = new t_TecFitSnap();
            s.At = DateTime.Now.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
            s.Why = "标定";
            s.R25 = FitR25;
            s.Alpha = FitAlpha;
            s.Beta = FitBeta;
            s.Rmse = FitARmse;
            s.N = Bins.Count;
            Hub.Cfg.TecFitHist.Insert(0, s);
            if (Hub.Cfg.TecFitHist.Count > 20)
            {
                Hub.Cfg.TecFitHist.RemoveAt(Hub.Cfg.TecFitHist.Count - 1);
            }
        }

        private void PushChHist()
        {
            t_ChFitSnap s;
            if (Hub.Cfg == null)
            {
                return;
            }
            if (Hub.Cfg.ChFitHist == null)
            {
                Hub.Cfg.ChFitHist = new List<t_ChFitSnap>();
            }
            s = new t_ChFitSnap();
            s.At = DateTime.Now.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
            s.Why = "标定";
            s.Mode = TempCorr.ModeRat;
            s.T0 = T0C;
            s.Y0 = FitY0;
            s.Yk1 = FitY1;
            s.Yk2 = FitY2;
            s.X0 = FitX0;
            s.Xk1 = FitX1;
            s.Xk2 = FitX2;
            s.En = true;
            s.ToFa = true;
            Hub.Cfg.ChFitHist.Insert(0, s);
            if (Hub.Cfg.ChFitHist.Count > 20)
            {
                Hub.Cfg.ChFitHist.RemoveAt(Hub.Cfg.ChFitHist.Count - 1);
            }
        }

        private void PushZeroHist(double t, double ratio, double x, double y)
        {
            t_FaZeroSnap s;
            if (Hub.Cfg == null)
            {
                return;
            }
            if (Hub.Cfg.FaZeroHist == null)
            {
                Hub.Cfg.FaZeroHist = new List<t_FaZeroSnap>();
            }
            s = new t_FaZeroSnap();
            s.At = DateTime.Now.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
            s.Why = "标定";
            s.R0 = ratio;
            s.Temp = t;
            s.ChT0 = T0C;
            s.How = "补偿比值";
            s.X = x;
            s.Y = y;
            Hub.Cfg.FaZeroHist.Insert(0, s);
            if (Hub.Cfg.FaZeroHist.Count > 20)
            {
                Hub.Cfg.FaZeroHist.RemoveAt(Hub.Cfg.FaZeroHist.Count - 1);
            }
        }

        private void PushIrHist()
        {
            t_IrFixSnap s;
            if (Hub.Cfg == null)
            {
                return;
            }
            if (Hub.Cfg.IrFixHist == null)
            {
                Hub.Cfg.IrFixHist = new List<t_IrFixSnap>();
            }
            s = new t_IrFixSnap();
            s.At = DateTime.Now.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
            s.K = IrFixK;
            s.B = IrFixB;
            s.Worst = IrFixWorst;
            s.N = FixIrs.Count;
            Hub.Cfg.IrFixHist.Insert(0, s);
            if (Hub.Cfg.IrFixHist.Count > 20)
            {
                Hub.Cfg.IrFixHist.RemoveAt(Hub.Cfg.IrFixHist.Count - 1);
            }
        }

        private string WriteDiffNote()
        {
            StringBuilder sb;
            int i;
            int n;
            ShowRegs(LastPack);
            sb = new StringBuilder();
            n = 0;
            for (i = 0; i < RegRows.Count; i++)
            {
                switch ((RegRows[i] != null) && (RegRows[i].Bad == 1)
                    && !string.IsNullOrEmpty(RegRows[i].Fit) ? 1 : 0)
                {
                    case 1:
                        switch (n == 0 ? 1 : 0)
                        {
                            case 1:
                                sb.Append("与探头当前值不同：\n");
                                break;
                            default:
                                break;
                        }
                        sb.Append(RegRows[i].Name).Append(" 拟合 ").Append(RegRows[i].Fit);
                        switch (string.IsNullOrEmpty(RegRows[i].Read) ? 1 : 0)
                        {
                            case 0:
                                sb.Append("  探头 ").Append(RegRows[i].Read);
                                break;
                            default:
                                break;
                        }
                        sb.Append("\n");
                        n++;
                        break;
                    default:
                        break;
                }
            }
            switch (n == 0 ? 1 : 0)
            {
                case 1:
                    sb.Append("已读到的探头值与本次拟合一致，或尚未读取寄存器。\n");
                    break;
                default:
                    break;
            }
            return sb.ToString();
        }

        private void ShowRegs(t_ProbeCalPack pack)
        {
            List<t_CalShowRow> rows;
            if (pack != null)
            {
                LastPack = pack;
            }
            rows = new List<t_CalShowRow>();
            AddScaled(rows, "PTC", "R25", FitAOk, FitR25, 0x00E0, 1.0, 0, "0.0", 1.0, HistTec("r25", "0.0"));
            AddI16(rows, "PTC", "α", FitAOk, FitAlpha, 0x00E1, ModbusRegisterMap.PtcAlphaScale, "G6", 1.0e-8, HistTec("a", "G6"));
            AddI32(rows, "PTC", "β", FitAOk, FitBeta, 0x00E2, 0x00E3, ModbusRegisterMap.PtcBetaScale, "G6", 1.0e-12, HistTec("b", "G6"));
            AddOnly(rows, "温度", "比例 k", IrFixOk, IrFixK, "0.0000", HistIr("k", "0.0000"));
            AddOnly(rows, "温度", "偏移 ℃", IrFixOk, IrFixB, "0.00", HistIr("b", "0.00"));
            AddOnly(rows, "温度", "最大偏差 ℃", IrFixOk, IrFixWorst, "0.00", HistIr("w", "0.00"));
            AddConcShow(rows);
            AddScaled(rows, "通道", "T0 ℃", (FitYOk | FitXOk), T0C, 0x0074, ModbusRegisterMap.FitT0Scale, 0, "0.00", 0.05, HistCh("t0", "0.00"));
            AddScaled(rows, "通道", "ZERO", FitZeroOk, FitZero, ModbusRegisterMap.ZeroAddr, ModbusRegisterMap.ZeroScale, 0, "G6", 1.0e-5, HistZero("G6"));
            AddI32(rows, "通道", "参考 Y25", FitYOk, FitY0, 0x00E4, 0x00E5, ModbusRegisterMap.OptAmpScale, "0.0", 1.0, HistCh("y0", "0.0"));
            AddI32(rows, "通道", "参考 m", FitYOk, FitY1, 0x00E6, 0x00E7, ModbusRegisterMap.OptAScale, "G6", 1.0e-8, HistCh("y1", "G6"));
            AddI32(rows, "通道", "参考 n", FitYOk, FitY2, 0x00E8, 0x00E9, ModbusRegisterMap.OptBScale, "G6", 1.0e-10, HistCh("y2", "G6"));
            AddI32(rows, "通道", "测量 X25", FitXOk, FitX0, 0x00EA, 0x00EB, ModbusRegisterMap.OptAmpScale, "0.0", 1.0, HistCh("x0", "0.0"));
            AddI32(rows, "通道", "测量 a", FitXOk, FitX1, 0x00EC, 0x00ED, ModbusRegisterMap.OptAScale, "G6", 1.0e-8, HistCh("x1", "G6"));
            AddI32(rows, "通道", "测量 b", FitXOk, FitX2, 0x00EE, 0x00EF, ModbusRegisterMap.OptBScale, "G6", 1.0e-10, HistCh("x2", "G6"));
            RegRows.Clear();
            foreach (t_CalShowRow row in rows)
            {
                RegRows.Add(row);
            }
        }

        private void AddRaw(List<t_CalShowRow> rows, string group, string name, ushort addr)
        {
            int st;
            ushort raw;
            st = Take(addr, out raw);
            AddNum(rows, group, name, 0, 0, (st == 1) ? 1 : 0, raw, (st == 2) ? 1 : 0, "0", 1.0, (st == 0) ? 1 : 0, null);
        }

        private void AddScaled(List<t_CalShowRow> rows, string group, string name, int hasFit, double fit,
            ushort addr, double scale, int signed, string fmt, double tol, string hist)
        {
            int st;
            ushort raw;
            double v;
            st = Take(addr, out raw);
            v = (signed != 0) ? ((short)raw / scale) : (raw / scale);
            AddNum(rows, group, name, hasFit, fit, (st == 1) ? 1 : 0, v,
                (st == 2) ? 1 : 0, fmt, tol, (st == 0) ? 1 : 0, hist);
            StampBefore(rows, BeforeOne(addr, scale, signed, fmt));
        }

        private void AddI16(List<t_CalShowRow> rows, string group, string name, int hasFit, double fit,
            ushort addr, double scale, string fmt, double tol, string hist)
        {
            int st;
            ushort raw;
            st = Take(addr, out raw);
            AddNum(rows, group, name, hasFit, fit, (st == 1) ? 1 : 0, ((short)raw) / scale,
                (st == 2) ? 1 : 0, fmt, tol, (st == 0) ? 1 : 0, hist);
            StampBefore(rows, BeforeOne(addr, scale, 1, fmt));
        }

        private void AddConcShow(List<t_CalShowRow> rows)
        {
            t_MonitorBuf m;
            int ready;
            m = Hub.State.Monitor;
            ready = ConcReady();
            switch (m.FaCmode)
            {
                case MonitorService.FaModePhys:
                    switch (NewRegOn())
                    {
                        case 1:
                            AddF32(rows, "浓度", "Span", ready, m.FaPhysSpan, ModbusRegisterMap.CalInvSpanHAddr, "G6", 1.0e-6);
                            AddF32(rows, "浓度", "b", ready, m.FaPhysB, ModbusRegisterMap.CalInvBHAddr, "G6", 1.0e-8);
                            AddF32(rows, "浓度", "c", ready, m.FaPhysC, ModbusRegisterMap.CalInvCHAddr, "G6", 1.0e-8);
                            break;
                        default:
                            AddScaled(rows, "浓度", "满量程", ready, m.FaGainPhys, ModbusRegisterMap.FullAddr, 1.0, 0, "0", 1.0, null);
                            AddI16(rows, "浓度", "物理α", ready, m.FaAlphaPhys, ModbusRegisterMap.ConcTrimAddr, ModbusRegisterMap.ConcTrimScale, "G6", 1.0e-8, null);
                            break;
                    }
                    break;
                case MonitorService.FaModeSplit:
                    AddScaled(rows, "浓度", "低段满量程", ready, (m.SplitGas > 1.0) ? m.SplitGas : 100.0,
                        ModbusRegisterMap.SegLoFsAddr, 100.0, 0, "0.##", 0.05, null);
                    switch (NewRegOn())
                    {
                        case 1:
                            AddF32(rows, "浓度", "低段Span", ready, m.SplitLoA, ModbusRegisterMap.CalLoSpanHAddr, "G6", 1.0e-6);
                            AddF32(rows, "浓度", "低段b", ready, m.SplitLoB, ModbusRegisterMap.CalLoBHAddr, "G6", 1.0e-8);
                            AddF32(rows, "浓度", "低段c", ready, m.SplitLoC, ModbusRegisterMap.CalLoCHAddr, "G6", 1.0e-8);
                            AddF32(rows, "浓度", "高段Span", ready, m.SplitHiSpan, ModbusRegisterMap.CalHiSpanHAddr, "G6", 1.0e-6);
                            AddF32(rows, "浓度", "高段b", ready, m.SplitHiB, ModbusRegisterMap.CalHiBHAddr, "G6", 1.0e-8);
                            AddF32(rows, "浓度", "高段c", ready, m.SplitHiC, ModbusRegisterMap.CalHiCHAddr, "G6", 1.0e-8);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    switch (NewRegOn())
                    {
                        case 1:
                            AddF32(rows, "浓度", "a", ready, (FitBOk == 1) ? FitBA : m.FaFitA, ModbusRegisterMap.CalPolyAHAddr, "G6", 1.0e-6);
                            AddF32(rows, "浓度", "b", ready, (FitBOk == 1) ? FitBB : m.FaFitB, ModbusRegisterMap.CalPolyBHAddr, "G6", 1.0e-6);
                            AddF32(rows, "浓度", "c", ready, (FitBOk == 1) ? FitBC : m.FaK0, ModbusRegisterMap.CalPolyCHAddr, "G6", 1.0e-6);
                            break;
                        default:
                            AddI32(rows, "浓度", "a", ready, (FitBOk == 1) ? FitBA : m.FaFitA, 0x006C, 0x006D, ModbusRegisterMap.ConcTrimScale, "G6", 1.0e-6, HistFa("a", "G6"));
                            AddI32(rows, "浓度", "b", ready, (FitBOk == 1) ? FitBB : m.FaFitB, 0x006E, 0x006F, ModbusRegisterMap.ConcTrimScale, "G6", 1.0e-6, HistFa("b", "G6"));
                            AddI32(rows, "浓度", "c", ready, (FitBOk == 1) ? FitBC : m.FaK0, 0x0070, 0x0071, ModbusRegisterMap.ConcTrimScale, "G6", 1.0e-6, HistFa("c", "G6"));
                            break;
                    }
                    break;
            }
        }

        private void AddF32(List<t_CalShowRow> rows, string group, string name, int hasFit, double fit,
            ushort hiAddr, string fmt, double tol)
        {
            int sh;
            int sl;
            ushort hi;
            ushort lo;
            float v;
            sh = Take(hiAddr, out hi);
            sl = Take((ushort)(hiAddr + 1), out lo);
            v = TempCorr.F32Join(hi, lo);
            AddNum(rows, group, name, hasFit, fit, ((sh == 1) && (sl == 1)) ? 1 : 0, v,
                ((sh == 2) || (sl == 2)) ? 1 : 0, fmt, tol, ((sh == 0) || (sl == 0)) ? 1 : 0, null);
        }

        private void AddI32(List<t_CalShowRow> rows, string group, string name, int hasFit, double fit,
            ushort hiAddr, ushort loAddr, double scale, string fmt, double tol, string hist)
        {
            int sh;
            int sl;
            ushort hi;
            ushort lo;
            int n;
            sh = Take(hiAddr, out hi);
            sl = Take(loAddr, out lo);
            n = TempCorr.PtcJoinI32(hi, lo);
            AddNum(rows, group, name, hasFit, fit, ((sh == 1) && (sl == 1)) ? 1 : 0, n / scale,
                ((sh == 2) || (sl == 2)) ? 1 : 0, fmt, tol, ((sh == 0) || (sl == 0)) ? 1 : 0, hist);
            StampBefore(rows, BeforePair(hiAddr, loAddr, scale, fmt));
        }

        private void AddOnly(List<t_CalShowRow> rows, string group, string name, int hasFit, double fit, string fmt, string hist)
        {
            AddNum(rows, group, name, hasFit, fit, 0, 0, 0, fmt, 0, 1, hist);
        }

        private void AddNum(List<t_CalShowRow> rows, string group, string name, int hasFit, double fit,
            int hasRead, double read, int miss, string fmt, double tol, int absent, string hist)
        {
            t_CalShowRow row;
            double lim;
            double hv;
            row = new t_CalShowRow();
            row.Group = group;
            row.Name = name;
            row.Fit = (hasFit == 1) ? fit.ToString(fmt, CultureInfo.InvariantCulture) : "";
            row.Read = "";
            row.Before = "";
            row.Hist = hist ?? "";
            row.Note = "";
            row.Bad = 0;
            if ((absent == 0) && (miss == 1))
            {
                row.Read = "0";
                row.Note = "缺测，0 是占位";
                row.Bad = 1;
            }
            else if ((absent == 0) && (hasRead == 1))
            {
                row.Read = read.ToString(fmt, CultureInfo.InvariantCulture);
                if (hasFit == 1)
                {
                    lim = Math.Max(Math.Abs(fit) * 0.01, tol);
                    if (Math.Abs(fit - read) > lim)
                    {
                        row.Note = "回读不同";
                        row.Bad = 1;
                    }
                    else
                    {
                        row.Note = "回读一致";
                    }
                }
            }
            if ((hasFit == 1) && !string.IsNullOrEmpty(hist)
                && double.TryParse(hist, NumberStyles.Float, CultureInfo.InvariantCulture, out hv))
            {
                lim = Math.Max(Math.Abs(fit) * 0.01, (tol > 0) ? tol : 1.0e-6);
                if (Math.Abs(fit - hv) > lim)
                {
                    row.Note = (row.Note.Length > 0) ? (row.Note + "，历史不同") : "历史不同";
                    row.Bad = 1;
                }
                else if (row.Note.Length == 0)
                {
                    row.Note = "历史一致";
                }
            }
            rows.Add(row);
        }

        private string HistTec(string key, string fmt)
        {
            t_TecFitSnap s;
            double v;
            s = null;
            switch ((Hub.Cfg != null) && (Hub.Cfg.TecFitHist != null) && (Hub.Cfg.TecFitHist.Count > 0) ? 1 : 0)
            {
                case 1:
                    s = Hub.Cfg.TecFitHist[0];
                    switch ((Hub.Cfg.TecFitHist.Count > 1) && (FitAOk == 1) && (Math.Abs(s.R25 - FitR25) < 0.05) ? 1 : 0)
                    {
                        case 1:
                            s = Hub.Cfg.TecFitHist[1];
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    v = (key == "a") ? s.Alpha : ((key == "b") ? s.Beta : s.R25);
                    return v.ToString(fmt, CultureInfo.InvariantCulture);
            }
        }

        private string HistCh(string key, string fmt)
        {
            t_ChFitSnap s;
            double v;
            s = null;
            switch ((Hub.Cfg != null) && (Hub.Cfg.ChFitHist != null) && (Hub.Cfg.ChFitHist.Count > 0) ? 1 : 0)
            {
                case 1:
                    s = Hub.Cfg.ChFitHist[0];
                    switch ((Hub.Cfg.ChFitHist.Count > 1) && (FitYOk == 1) && (Math.Abs(s.Y0 - FitY0) < 0.5) ? 1 : 0)
                    {
                        case 1:
                            s = Hub.Cfg.ChFitHist[1];
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    v = s.T0;
                    switch (key)
                    {
                        case "y0":
                            v = s.Y0;
                            break;
                        case "y1":
                            v = s.Yk1;
                            break;
                        case "y2":
                            v = s.Yk2;
                            break;
                        case "x0":
                            v = s.X0;
                            break;
                        case "x1":
                            v = s.Xk1;
                            break;
                        case "x2":
                            v = s.Xk2;
                            break;
                        default:
                            break;
                    }
                    return v.ToString(fmt, CultureInfo.InvariantCulture);
            }
        }

        private string HistZero(string fmt)
        {
            t_FaZeroSnap s;
            s = null;
            switch ((Hub.Cfg != null) && (Hub.Cfg.FaZeroHist != null) && (Hub.Cfg.FaZeroHist.Count > 0) ? 1 : 0)
            {
                case 1:
                    s = Hub.Cfg.FaZeroHist[0];
                    switch ((Hub.Cfg.FaZeroHist.Count > 1) && (FitZeroOk == 1) && (Math.Abs(s.R0 - FitZero) < 1.0e-6) ? 1 : 0)
                    {
                        case 1:
                            s = Hub.Cfg.FaZeroHist[1];
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return (s == null) ? "" : s.R0.ToString(fmt, CultureInfo.InvariantCulture);
        }

        private string HistFa(string key, string fmt)
        {
            t_FaFitSnap s;
            double v;
            s = null;
            switch ((Hub.Cfg != null) && (Hub.Cfg.FaFitHist != null) && (Hub.Cfg.FaFitHist.Count > 0) ? 1 : 0)
            {
                case 1:
                    s = Hub.Cfg.FaFitHist[0];
                    switch ((Hub.Cfg.FaFitHist.Count > 1) && (FitBOk == 1) && (Math.Abs(s.A - FitBA) < 1.0e-8) ? 1 : 0)
                    {
                        case 1:
                            s = Hub.Cfg.FaFitHist[1];
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    v = (key == "b") ? s.B : ((key == "c") ? s.C : s.A);
                    return v.ToString(fmt, CultureInfo.InvariantCulture);
            }
        }

        private string HistIr(string key, string fmt)
        {
            t_IrFixSnap s;
            double v;
            s = null;
            switch ((Hub.Cfg != null) && (Hub.Cfg.IrFixHist != null) && (Hub.Cfg.IrFixHist.Count > 0) ? 1 : 0)
            {
                case 1:
                    s = Hub.Cfg.IrFixHist[0];
                    switch ((Hub.Cfg.IrFixHist.Count > 1) && (IrFixOk == 1) && (Math.Abs(s.K - IrFixK) < 1.0e-6) ? 1 : 0)
                    {
                        case 1:
                            s = Hub.Cfg.IrFixHist[1];
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (s == null ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    v = (key == "b") ? s.B : ((key == "w") ? s.Worst : s.K);
                    return v.ToString(fmt, CultureInfo.InvariantCulture);
            }
        }

        private void StampBefore(List<t_CalShowRow> rows, string text)
        {
            if ((rows == null) || (rows.Count < 1))
            {
                return;
            }
            rows[rows.Count - 1].Before = text ?? "";
        }

        private string BeforeOne(ushort addr, double scale, int signed, string fmt)
        {
            int st;
            ushort raw;
            double v;
            st = TakeFrom(BeforePack, addr, out raw);
            if (st != 1)
            {
                return "";
            }
            v = (signed != 0) ? (((short)raw) / scale) : (raw / scale);
            return v.ToString(fmt, CultureInfo.InvariantCulture);
        }

        private string BeforePair(ushort hiAddr, ushort loAddr, double scale, string fmt)
        {
            int sh;
            int sl;
            ushort hi;
            ushort lo;
            sh = TakeFrom(BeforePack, hiAddr, out hi);
            sl = TakeFrom(BeforePack, loAddr, out lo);
            if ((sh != 1) || (sl != 1))
            {
                return "";
            }
            return (TempCorr.PtcJoinI32(hi, lo) / scale).ToString(fmt, CultureInfo.InvariantCulture);
        }

        private int Take(ushort addr, out ushort val)
        {
            return TakeFrom(LastPack, addr, out val);
        }

        private static int TakeFrom(t_ProbeCalPack pack, ushort addr, out ushort val)
        {
            int i;
            val = 0;
            if ((pack == null) || (pack.Regs == null))
            {
                return 0;
            }
            for (i = 0; i < pack.Regs.Count; i++)
            {
                if ((pack.Regs[i] == null) || (pack.Regs[i].Addr != addr))
                {
                    continue;
                }
                val = pack.Regs[i].Val;
                return (pack.Regs[i].Def != 0) ? 2 : 1;
            }
            return 0;
        }
    }
}
