using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf.Views
{
    public sealed class t_FacIndRow
    {
        public string Gas { get; set; }
        public string A { get; set; }
        public string B { get; set; }
        public string C { get; set; }
        public string Avg { get; set; }
        public string Err { get; set; }
    }

    /* 出厂检验：按报告项从监控缓冲取 000A，导出填好的模板。 */
    public partial class FactoryInspectView : UserControl
    {
        private readonly AppHub Hub;
        private readonly Action<string> AppLog;
        private readonly DispatcherTimer Tick = new DispatcherTimer();
        private readonly t_FacBook Book = new t_FacBook();
        private readonly ObservableCollection<t_FacIndRow> IndRows = new ObservableCollection<t_FacIndRow>();
        private t_FacModel Model;
        private DateTime DriftT0 = DateTime.MinValue;
        private double DriftStart = double.NaN;
        private int RptN;
        private int Stab0N;
        private int StabFsN;
        private int T90N;
        private int T90On;
        private DateTime T90T0;
        private double T90Base = double.NaN;
        private readonly int[] DriftZeroN = new int[3];
        private readonly int[] DriftSpanN = new int[3];
        private readonly StringBuilder LogBuf = new StringBuilder();

        public string Fac_Snap()
        {
            StringBuilder sb;
            int i;
            int k;
            int miss;
            sb = new StringBuilder();
            sb.Append("【出厂检验】型号=").Append(string.IsNullOrEmpty(Book.Model) ? "未选" : Book.Model);
            sb.Append(" SN=").Append(string.IsNullOrEmpty(TxtSn.Text) ? "未读" : TxtSn.Text.Trim());
            sb.Append(" FA0=").Append((Book.Fa0 != null) && !double.IsNaN(Book.Fa0.Fa) ? "已采" : "未采");
            sb.Append(" FAspan=").Append((Book.FaSpan != null) && !double.IsNaN(Book.FaSpan.Fa) ? "已采" : "未采");
            miss = 0;
            if (Model != null)
            {
                for (i = 0; i < Model.Gases.Length; i++)
                {
                    for (k = 0; k < 3; k++)
                    {
                        if (double.IsNaN(Book.Ind[i, k]))
                        {
                            miss++;
                        }
                    }
                }
            }
            sb.Append(" 示值缺=").Append(miss.ToString(CultureInfo.InvariantCulture));
            sb.Append(" 重复性=").Append(RptN.ToString(CultureInfo.InvariantCulture)).Append("/6");
            sb.Append(" 零气稳定=").Append(Stab0N.ToString(CultureInfo.InvariantCulture)).Append("/3");
            sb.Append(" 满度稳定=").Append(StabFsN.ToString(CultureInfo.InvariantCulture)).Append("/3");
            sb.Append(" T90=").Append(T90N.ToString(CultureInfo.InvariantCulture)).Append("/3");
            sb.Append(" 温漂=").Append((ChkDrift != null) && (ChkDrift.IsChecked == true) ? "要做" : "不做");
            sb.Append("\r\n状态 ").Append(LblStat.Text ?? "");
            return sb.ToString();
        }

        public FactoryInspectView(AppHub hub, Action<string> log)
        {
            Hub = hub;
            AppLog = log ?? (s => { });
            InitializeComponent();
            GridInd.ItemsSource = IndRows;
            FillModels();
            CmbDriftT.Items.Add("25");
            CmbDriftT.Items.Add("35");
            CmbDriftT.Items.Add("45");
            CmbDriftT.SelectedIndex = 0;
            Tick.Interval = TimeSpan.FromMilliseconds(250);
            Tick.Tick += Tick_Tick;
            Tick.Start();
            ResetBook();
        }

        private void FillModels()
        {
            int i;
            CmbModel.Items.Clear();
            for (i = 0; i < FactoryReportSpec.Models.Length; i++)
            {
                CmbModel.Items.Add(FactoryReportSpec.Models[i].Name);
            }
            CmbModel.SelectedIndex = 2;
        }

        private void CmbModel_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyModel();
        }

        private void CmbGas_Changed(object sender, SelectionChangedEventArgs e)
        {
            ShowIndHint();
        }

        private void ApplyModel()
        {
            string name;
            int i;
            name = CmbModel.SelectedItem as string;
            Model = FactoryReportSpec.Find(name);
            Book.Model = name ?? "";
            CmbGas.Items.Clear();
            IndRows.Clear();
            if (Model == null)
            {
                return;
            }
            for (i = 0; i < Model.Gases.Length; i++)
            {
                CmbGas.Items.Add(Model.Gases[i].ToString("0.###", CultureInfo.InvariantCulture) + " ppm");
                IndRows.Add(new t_FacIndRow
                {
                    Gas = Model.Gases[i].ToString("0.###", CultureInfo.InvariantCulture)
                });
            }
            CmbGas.SelectedIndex = 0;
            LblRptHint.Text = "重复性 / T90 用气 " + Model.RptGas.ToString("0.###", CultureInfo.InvariantCulture)
                + " ppm。满度 " + Model.SpanGas.ToString("0.###", CultureInfo.InvariantCulture) + " ppm。";
            ShowIndHint();
            RefreshGrid();
        }

        private void ShowIndHint()
        {
            int i;
            i = CmbGas.SelectedIndex;
            if ((Model == null) || (i < 0))
            {
                LblIndHint.Text = "";
                return;
            }
            LblIndHint.Text = "当前档 " + Model.Gases[i].ToString("0.###", CultureInfo.InvariantCulture)
                + " ppm，通气稳定后分别采 3 次。";
        }

        private void Tick_Tick(object sender, EventArgs e)
        {
            t_FacShot live;
            live = LastShot();
            LblLiveC.Text = Fmt(live.Conc, "0.00");
            LblLiveT.Text = Fmt(live.Temp, "0.00");
            LblLiveX.Text = Fmt(live.Sig, "0.0");
            LblLiveY.Text = Fmt(live.Ref, "0.0");
            LblLiveFa.Text = Fmt(live.Fa, "0.000000");
            if (T90On == 1)
            {
                WatchT90(live);
            }
            if (DriftT0 != DateTime.MinValue)
            {
                LblDrift.Text = "起点 " + Fmt(DriftStart, "0.00") + " ppm，已过 "
                    + (DateTime.Now - DriftT0).TotalMinutes.ToString("0.0", CultureInfo.InvariantCulture) + " min";
            }
        }

        private void BtnReadProbe_Click(object sender, RoutedEventArgs e)
        {
            ushort ym;
            ushort day;
            ushort hi;
            ushort lo;
            int a;
            int b;
            if ((Hub == null) || (Hub.Proto == null) || !Hub.Proto.IsConnected)
            {
                Tip("请先连接探头");
                return;
            }
            try
            {
                ym = (ushort)Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.SnYmAddr);
                day = (ushort)Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.SnDayAddr);
                hi = (ushort)Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.SnHiAddr);
                lo = (ushort)Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.SnLoAddr);
                TxtSn.Text = ProbeReg.Pr_Sn(ym, day, hi, lo);
                a = Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.VerAddr);
                b = Hub.Proto.ReadHoldingRegister(ModbusRegisterMap.Ver2Addr);
                TxtVer.Text = a.ToString(CultureInfo.InvariantCulture) + "." + b.ToString(CultureInfo.InvariantCulture);
                TxtAddr.Text = Hub.Proto.SlaveId.ToString(CultureInfo.InvariantCulture);
                Note("已读 SN=" + TxtSn.Text + " 版本=" + TxtVer.Text + " 地址=" + TxtAddr.Text);
            }
            catch (Exception ex)
            {
                Tip("读探头失败: " + ex.Message);
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            ResetBook();
            Note("本页已清空");
        }

        private void BtnFa0_Click(object sender, RoutedEventArgs e)
        {
            t_FacShot s;
            if (!TakeAvg(out s))
            {
                return;
            }
            s.Gas = 0;
            s.Note = "FA0";
            Book.Fa0 = s;
            Book.Raw.Add(s);
            LblFa.Text = "FA0  SIG=" + Fmt(s.Sig, "0.0") + "  REF=" + Fmt(s.Ref, "0.0")
                + "  FA=" + Fmt(s.Fa, "0.000000") + "  000A=" + Fmt(s.Conc, "0.00");
            if (double.IsNaN(ParseD(TxtInspT.Text)))
            {
                TxtInspT.Text = Fmt(s.Temp, "0.00");
            }
            Note("已记 FA0");
        }

        private void BtnFaSpan_Click(object sender, RoutedEventArgs e)
        {
            t_FacShot s;
            if (!TakeAvg(out s))
            {
                return;
            }
            s.Gas = (Model != null) ? Model.SpanGas : double.NaN;
            s.Note = "FAspan";
            Book.FaSpan = s;
            Book.Raw.Add(s);
            LblFa.Text = "FAspan  SIG=" + Fmt(s.Sig, "0.0") + "  REF=" + Fmt(s.Ref, "0.0")
                + "  FA=" + Fmt(s.Fa, "0.000000") + "  000A=" + Fmt(s.Conc, "0.00");
            Note("已记 FAspan");
        }

        private void BtnDrift0_Click(object sender, RoutedEventArgs e)
        {
            t_FacShot s;
            if (!TakeAvg(out s))
            {
                return;
            }
            DriftT0 = DateTime.Now;
            DriftStart = s.Conc;
            Book.Drift3.Start = s.Conc;
            Book.Drift30.Start = s.Conc;
            Note("零点漂移起点 " + Fmt(s.Conc, "0.00") + " ppm");
        }

        private void BtnDrift3_Click(object sender, RoutedEventArgs e)
        {
            TakeDrift(Book.Drift3, 3);
        }

        private void BtnDrift30_Click(object sender, RoutedEventArgs e)
        {
            TakeDrift(Book.Drift30, 30);
        }

        private void TakeDrift(t_FacDriftWin w, int needMin)
        {
            double start;
            double end;
            double min;
            double max;
            double temp;
            double gone;
            if (DriftT0 == DateTime.MinValue)
            {
                Tip("请先记起点");
                return;
            }
            gone = (DateTime.Now - DriftT0).TotalMinutes;
            if (gone + 0.05 < needMin)
            {
                Tip("还不到 " + needMin.ToString(CultureInfo.InvariantCulture) + " 分钟，已过 "
                    + gone.ToString("0.0", CultureInfo.InvariantCulture) + " min");
                return;
            }
            if (!ScanSince(DriftT0, out start, out end, out min, out max, out temp))
            {
                Tip("这段时间没有浓度点");
                return;
            }
            w.Start = DriftStart;
            w.End = end;
            w.Min = min;
            w.Max = max;
            w.Temp = temp;
            Note(needMin.ToString(CultureInfo.InvariantCulture) + " min  最大偏离 "
                + Math.Max(Math.Abs(max - DriftStart), Math.Abs(min - DriftStart)).ToString("0.00", CultureInfo.InvariantCulture)
                + "  终点−起点 " + (end - DriftStart).ToString("0.00", CultureInfo.InvariantCulture));
        }

        private void BtnInd1_Click(object sender, RoutedEventArgs e) { TakeInd(0); }
        private void BtnInd2_Click(object sender, RoutedEventArgs e) { TakeInd(1); }
        private void BtnInd3_Click(object sender, RoutedEventArgs e) { TakeInd(2); }

        private void TakeInd(int nth)
        {
            int i;
            t_FacShot s;
            i = CmbGas.SelectedIndex;
            if ((Model == null) || (i < 0))
            {
                Tip("请先选型号和浓度档");
                return;
            }
            if (!TakeAvg(out s))
            {
                return;
            }
            Book.Ind[i, nth] = s.Conc;
            s.Gas = Model.Gases[i];
            s.Note = "示值误差 第" + (nth + 1).ToString(CultureInfo.InvariantCulture) + "次";
            Book.Raw.Add(s);
            RefreshGrid();
            Note(s.Note + "  " + Fmt(s.Gas, "0.###") + " ppm  读数 " + Fmt(s.Conc, "0.00"));
        }

        private void BtnRpt_Click(object sender, RoutedEventArgs e)
        {
            t_FacShot s;
            if (RptN >= 6)
            {
                Tip("重复性已采满 6 次");
                return;
            }
            if (!TakeAvg(out s))
            {
                return;
            }
            Book.Rpt[RptN] = s.Conc;
            RptN++;
            s.Gas = (Model != null) ? Model.RptGas : double.NaN;
            s.Note = "重复性 第" + RptN.ToString(CultureInfo.InvariantCulture) + "次";
            Book.Raw.Add(s);
            Note(s.Note + "  " + Fmt(s.Conc, "0.00") + "  (" + RptN.ToString(CultureInfo.InvariantCulture) + "/6)");
        }

        private void BtnStab0_Click(object sender, RoutedEventArgs e)
        {
            TakeStab(Book.Stab0, ref Stab0N, 0, "稳定性零气");
        }

        private void BtnStabFs_Click(object sender, RoutedEventArgs e)
        {
            TakeStab(Book.StabFs, ref StabFsN, (Model != null) ? Model.SpanGas : double.NaN, "稳定性满度");
        }

        private void TakeStab(double[] dst, ref int n, double gas, string name)
        {
            t_FacShot s;
            if (n >= 3)
            {
                Tip(name + "已采满 3 次");
                return;
            }
            if (!TakeAvg(out s))
            {
                return;
            }
            dst[n] = s.Conc;
            n++;
            s.Gas = gas;
            s.Note = name + " 第" + n.ToString(CultureInfo.InvariantCulture) + "次";
            Book.Raw.Add(s);
            Note(s.Note + "  " + Fmt(s.Conc, "0.00"));
        }

        private void BtnT90_Click(object sender, RoutedEventArgs e)
        {
            t_FacShot s;
            if (T90N >= 3)
            {
                Tip("T90 已采满 3 次");
                return;
            }
            s = LastShot();
            if (double.IsNaN(s.Conc))
            {
                Tip("请先开始监控");
                return;
            }
            T90On = 1;
            T90T0 = DateTime.Now;
            T90Base = s.Conc;
            LblT90.Text = "T90 计时中，请立刻换到响应气。起点 " + Fmt(T90Base, "0.00") + " ppm";
            Note("开始 T90");
        }

        private void BtnT90Cancel_Click(object sender, RoutedEventArgs e)
        {
            T90On = 0;
            LblT90.Text = "T90 已取消";
        }

        private void WatchT90(t_FacShot live)
        {
            double gas;
            double target;
            double sec;
            if ((Model == null) || double.IsNaN(live.Conc) || double.IsNaN(T90Base))
            {
                return;
            }
            gas = Model.T90Gas;
            target = T90Base + 0.9 * (gas - T90Base);
            sec = (DateTime.Now - T90T0).TotalSeconds;
            LblT90.Text = "T90 计时 " + sec.ToString("0.00", CultureInfo.InvariantCulture)
                + " s  当前 " + Fmt(live.Conc, "0.00") + "  目标 " + Fmt(target, "0.00");
            if (live.Conc >= target)
            {
                Book.T90[T90N] = sec;
                T90N++;
                T90On = 0;
                live.Gas = gas;
                live.T90 = sec;
                live.Note = "T90 第" + T90N.ToString(CultureInfo.InvariantCulture) + "次";
                Book.Raw.Add(live);
                LblT90.Text = live.Note + "  " + sec.ToString("0.00", CultureInfo.InvariantCulture) + " s";
                Note(LblT90.Text);
            }
            else if (sec > 60)
            {
                T90On = 0;
                LblT90.Text = "T90 超过 60 s 未到 90%，已停止";
                Tip(LblT90.Text);
            }
        }

        private void BtnDriftZero_Click(object sender, RoutedEventArgs e)
        {
            TakeTempDrift(Book.DriftZero, Book.DriftZeroT, DriftZeroN, 0, "温漂零气");
        }

        private void BtnDriftSpan_Click(object sender, RoutedEventArgs e)
        {
            TakeTempDrift(Book.DriftSpan, Book.DriftSpanT, DriftSpanN,
                (Model != null) ? Model.SpanGas : double.NaN, "温漂满度");
        }

        private void TakeTempDrift(double[,] dst, double[] temps, int[] ns, double gas, string name)
        {
            int i;
            t_FacShot s;
            i = CmbDriftT.SelectedIndex;
            if (i < 0)
            {
                return;
            }
            if (ns[i] >= 3)
            {
                Tip(name + " 该温度已采满 3 次");
                return;
            }
            if (!TakeAvg(out s))
            {
                return;
            }
            dst[i, ns[i]] = s.Conc;
            temps[i] = s.Temp;
            ns[i]++;
            s.Gas = gas;
            s.Note = name + " " + CmbDriftT.SelectedItem + "℃ 第" + ns[i].ToString(CultureInfo.InvariantCulture) + "次";
            Book.Raw.Add(s);
            Note(s.Note + "  " + Fmt(s.Conc, "0.00"));
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            string tpl;
            string dir;
            string dest;
            SaveFileDialog dlg;
            PullHeader();
            tpl = FactoryReportXlsx.FindTemplate();
            if (string.IsNullOrEmpty(tpl))
            {
                Tip("找不到出厂检验报告模板");
                return;
            }
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "SF6标定档案", string.IsNullOrEmpty(Book.Addr) ? "0" : Book.Addr);
            Directory.CreateDirectory(dir);
            dlg = new SaveFileDialog
            {
                Filter = "Excel|*.xlsx",
                InitialDirectory = dir,
                FileName = "出厂检验_" + (string.IsNullOrEmpty(Book.Sn) ? "SN" : Book.Sn.Replace(" ", ""))
                    + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".xlsx"
            };
            if (dlg.ShowDialog() != true)
            {
                return;
            }
            dest = dlg.FileName;
            try
            {
                FactoryReportXlsx.Write(tpl, dest, Book);
                Note("已导出 " + dest);
                Tip("已导出\n" + dest);
            }
            catch (Exception ex)
            {
                Tip("导出失败: " + ex.Message);
            }
        }

        private void PullHeader()
        {
            Book.DocNo = TxtDoc.Text ?? "";
            Book.Model = (CmbModel.SelectedItem as string) ?? "";
            Book.Pn = TxtPn.Text ?? "";
            Book.Sn = TxtSn.Text ?? "";
            Book.Addr = TxtAddr.Text ?? "";
            Book.Ver = TxtVer.Text ?? "";
            Book.User = TxtUser.Text ?? "";
            Book.Day = DateTime.Today;
            Book.InspTemp = ParseD(TxtInspT.Text);
            Book.DoDrift = ChkDrift.IsChecked == true;
            Book.Look1 = (ChkLook1.IsChecked == true) ? "合格" : "不合格";
            Book.Look2 = (ChkLook2.IsChecked == true) ? "合格" : "不合格";
            Book.Look3 = (ChkLook3.IsChecked == true) ? "合格" : "不合格";
        }

        private void ResetBook()
        {
            int i;
            int k;
            Book.Fa0 = new t_FacShot();
            Book.FaSpan = new t_FacShot();
            Book.Drift3 = new t_FacDriftWin();
            Book.Drift30 = new t_FacDriftWin();
            Book.Raw.Clear();
            for (i = 0; i < 8; i++)
            {
                for (k = 0; k < 3; k++)
                {
                    Book.Ind[i, k] = double.NaN;
                }
            }
            for (i = 0; i < 6; i++)
            {
                Book.Rpt[i] = double.NaN;
            }
            for (i = 0; i < 3; i++)
            {
                Book.Stab0[i] = double.NaN;
                Book.StabFs[i] = double.NaN;
                Book.T90[i] = double.NaN;
                Book.DriftZeroT[i] = double.NaN;
                Book.DriftSpanT[i] = double.NaN;
                DriftZeroN[i] = 0;
                DriftSpanN[i] = 0;
                for (k = 0; k < 3; k++)
                {
                    Book.DriftZero[i, k] = double.NaN;
                    Book.DriftSpan[i, k] = double.NaN;
                }
            }
            RptN = 0;
            Stab0N = 0;
            StabFsN = 0;
            T90N = 0;
            T90On = 0;
            DriftT0 = DateTime.MinValue;
            DriftStart = double.NaN;
            LblFa.Text = "";
            LblDrift.Text = "";
            LblT90.Text = "";
            ApplyModel();
        }

        private bool TakeAvg(out t_FacShot shot)
        {
            double sec;
            shot = new t_FacShot();
            if ((Hub == null) || (Hub.Monitor == null) || !Hub.Monitor.Mon_IsRunning)
            {
                Tip("请先开始监控");
                return false;
            }
            sec = ParseD(TxtAvg.Text);
            if (double.IsNaN(sec) || sec < 2)
            {
                sec = 10;
            }
            if (sec > 60)
            {
                sec = 60;
            }
            shot = AvgShot(sec);
            if (double.IsNaN(shot.Conc))
            {
                Tip("平均窗内没有浓度点");
                return false;
            }
            return true;
        }

        private t_FacShot LastShot()
        {
            t_FacShot s = new t_FacShot();
            t_MonitorBuf m;
            int n;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = (m.TimeStamps == null) ? 0 : m.TimeStamps.Count;
                if (n < 1)
                {
                    return s;
                }
                s.At = m.TimeStamps[n - 1];
                s.Conc = At(m.Concentration, n - 1);
                s.Temp = At(m.Temperature, n - 1);
                s.Sig = At(m.Pa1, n - 1);
                s.Ref = At(m.Pa0, n - 1);
                s.Fa = At(m.Fa, n - 1);
            }
            return s;
        }

        private t_FacShot AvgShot(double sec)
        {
            t_FacShot s = new t_FacShot();
            t_MonitorBuf m;
            DateTime cut;
            int i;
            int n;
            int used;
            double[] c;
            double[] t;
            double[] x;
            double[] y;
            double[] f;
            m = Hub.State.Monitor;
            cut = DateTime.Now.AddSeconds(-sec);
            lock (Hub.State.DataLock)
            {
                n = (m.TimeStamps == null) ? 0 : m.TimeStamps.Count;
                c = new double[n];
                t = new double[n];
                x = new double[n];
                y = new double[n];
                f = new double[n];
                used = 0;
                for (i = 0; i < n; i++)
                {
                    if (m.TimeStamps[i] < cut)
                    {
                        continue;
                    }
                    c[used] = At(m.Concentration, i);
                    t[used] = At(m.Temperature, i);
                    x[used] = At(m.Pa1, i);
                    y[used] = At(m.Pa0, i);
                    f[used] = At(m.Fa, i);
                    used++;
                }
            }
            s.At = DateTime.Now;
            s.Conc = Median(c, used);
            s.Temp = Median(t, used);
            s.Sig = Median(x, used);
            s.Ref = Median(y, used);
            s.Fa = Median(f, used);
            return s;
        }

        private bool ScanSince(DateTime t0, out double start, out double end, out double min, out double max, out double temp)
        {
            t_MonitorBuf m;
            int i;
            int n;
            double v;
            start = double.NaN;
            end = double.NaN;
            min = double.NaN;
            max = double.NaN;
            temp = double.NaN;
            m = Hub.State.Monitor;
            lock (Hub.State.DataLock)
            {
                n = (m.TimeStamps == null) ? 0 : m.TimeStamps.Count;
                for (i = 0; i < n; i++)
                {
                    if (m.TimeStamps[i] < t0)
                    {
                        continue;
                    }
                    v = At(m.Concentration, i);
                    if (double.IsNaN(v))
                    {
                        continue;
                    }
                    if (double.IsNaN(start))
                    {
                        start = v;
                        min = v;
                        max = v;
                    }
                    if (v < min) { min = v; }
                    if (v > max) { max = v; }
                    end = v;
                    temp = At(m.Temperature, i);
                }
            }
            return !double.IsNaN(end);
        }

        private void RefreshGrid()
        {
            int i;
            int k;
            int n;
            double sum;
            double avg;
            t_FacIndRow row;
            if (Model == null)
            {
                return;
            }
            for (i = 0; i < IndRows.Count && i < 8; i++)
            {
                row = IndRows[i];
                row.A = Fmt(Book.Ind[i, 0], "0.00");
                row.B = Fmt(Book.Ind[i, 1], "0.00");
                row.C = Fmt(Book.Ind[i, 2], "0.00");
                n = 0;
                sum = 0;
                for (k = 0; k < 3; k++)
                {
                    if (!double.IsNaN(Book.Ind[i, k]))
                    {
                        sum += Book.Ind[i, k];
                        n++;
                    }
                }
                if (n == 3)
                {
                    avg = sum / 3.0;
                    row.Avg = avg.ToString("0.00", CultureInfo.InvariantCulture);
                    row.Err = (avg - Model.Gases[i]).ToString("0.00", CultureInfo.InvariantCulture);
                }
                else
                {
                    row.Avg = "";
                    row.Err = "";
                }
                IndRows[i] = row;
            }
            GridInd.Items.Refresh();
            LblStat.Text = "重复性 " + RptN.ToString(CultureInfo.InvariantCulture) + "/6    零气稳定 "
                + Stab0N.ToString(CultureInfo.InvariantCulture) + "/3    满度稳定 "
                + StabFsN.ToString(CultureInfo.InvariantCulture) + "/3    T90 "
                + T90N.ToString(CultureInfo.InvariantCulture) + "/3";
        }

        private static double At(RingBuffer<double> buf, int i)
        {
            if ((buf == null) || (i < 0) || (i >= buf.Count))
            {
                return double.NaN;
            }
            return buf[i];
        }

        private static double Median(double[] a, int n)
        {
            double[] b;
            int i;
            int m;
            if ((a == null) || (n < 1))
            {
                return double.NaN;
            }
            b = new double[n];
            m = 0;
            for (i = 0; i < n; i++)
            {
                if (!double.IsNaN(a[i]))
                {
                    b[m] = a[i];
                    m++;
                }
            }
            if (m < 1)
            {
                return double.NaN;
            }
            Array.Sort(b, 0, m);
            if ((m % 2) == 1)
            {
                return b[m / 2];
            }
            return 0.5 * (b[m / 2 - 1] + b[m / 2]);
        }

        private static string Fmt(double v, string fmt)
        {
            if (double.IsNaN(v))
            {
                return "—";
            }
            return v.ToString(fmt, CultureInfo.InvariantCulture);
        }

        private static double ParseD(string s)
        {
            double v;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                return v;
            }
            if (double.TryParse(s, out v))
            {
                return v;
            }
            return double.NaN;
        }

        private void Note(string s)
        {
            LogBuf.Append(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            LogBuf.Append("  ");
            LogBuf.Append(s);
            LogBuf.Append("\r\n");
            TxtLog.Text = LogBuf.ToString();
            TxtLog.ScrollToEnd();
            LblStat.Text = s;
            AppLog("出厂检验 " + s);
        }

        private void Tip(string s)
        {
            LblStat.Text = s;
            AppLog("出厂检验 " + s);
        }
    }
}
