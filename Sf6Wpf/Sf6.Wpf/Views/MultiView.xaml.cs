using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;
using ScottPlot;
using Sf6.Wpf;

namespace Sf6.Wpf.Views
{
    public sealed class t_SnsRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public bool Enabled { get; set; }
        public string Name { get; set; }
        public string PortName { get; set; }
        public int BaudRate { get; set; }
        public int SlaveId { get; set; }
        public int IntervalMs { get; set; }
        public bool ShowOnChart { get; set; }

        private string LinkedV = "--";
        private string ConcV = "--";
        private string TempV = "--";
        private string LockinV = "--";

        public string Linked
        {
            get { return LinkedV; }
            set { Row_Set(ref LinkedV, value, "Linked"); }
        }

        public string Conc
        {
            get { return ConcV; }
            set { Row_Set(ref ConcV, value, "Conc"); }
        }

        public string Temp
        {
            get { return TempV; }
            set { Row_Set(ref TempV, value, "Temp"); }
        }

        public string Lockin
        {
            get { return LockinV; }
            set { Row_Set(ref LockinV, value, "Lockin"); }
        }

        private void Row_Set(ref string slot, string value, string prop)
        {
            switch (string.Equals(slot, value, StringComparison.Ordinal) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    slot = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
                    break;
            }
        }
    }

    // ==================== 区域：多传感器工作台 ====================
    /* 配置表 + ChartLive 叠加各路浓度；连接走 SensorManager。 */
    public partial class MultiView : UserControl
    {
        #region 字段

        private readonly t_AppState State;
        private readonly SensorManager Mgr;
        private readonly ChartLive Live;
        private bool Suppress;
        private bool Editing;

        #endregion

        #region 事件

        public event Action WantRefresh;

        #endregion

        public MultiView(t_AppState state, SensorManager mgr)
        {
            InitializeComponent();
            State = state;
            Mgr = mgr;
            Live = new ChartLive(Plot);
            Live.Ch_AxisName("ppm", "℃");
            Loaded += Mv_Loaded;
        }

        public double GasPpm
        {
            get
            {
                double v;
                return double.TryParse(TxtGas.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 1000;
            }
        }

        public bool ShowTemperature
        {
            get { return ChkTemp.IsChecked == true; }
        }

        public SensorConfig SelectedSensor()
        {
            SensorConfig s = null;
            int i;
            i = Grid.SelectedIndex;
            switch ((i >= 0) && (i < State.Sensors.Count) ? 1 : 0)
            {
                case 1:
                    s = State.Sensors[i];
                    break;
                default:
                    break;
            }
            return s;
        }

        public void Mv_Refresh()
        {
            Editing = false;
            Mv_Bind(true);
            Mv_Stat();
            Mv_Sta();
            DrawChart();
        }

        public void Mv_Live()
        {
            switch (Editing ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Mv_Bind(false);
                    break;
            }
            Mv_Stat();
            Mv_Sta();
            DrawChart();
        }

        private void Mv_Bind(bool force)
        {
            List<t_SnsRow> rows;
            int sel;
            int n;
            int oldN;
            int kind;
            rows = Grid.ItemsSource as List<t_SnsRow>;
            n = State.Sensors.Count;
            oldN = (rows == null) ? 0 : rows.Count;
            kind = force ? 1 : 0;
            kind = ((kind == 0) && ((rows == null) || (rows.Count != n))) ? 1 : kind;
            switch (kind)
            {
                case 1:
                    sel = Grid.SelectedIndex;
                    sel = (n > oldN) ? (n - 1) : sel;
                    sel = (sel < 0) ? (n - 1) : sel;
                    sel = (sel >= n) ? (n - 1) : sel;
                    Suppress = true;
                    Grid.ItemsSource = Mv_MakeRows();
                    Mv_SyncBase();
                    switch ((sel >= 0) && (sel < n) ? 1 : 0)
                    {
                        case 1:
                            Grid.SelectedIndex = sel;
                            break;
                        default:
                            break;
                    }
                    Suppress = false;
                    break;
                default:
                    Mv_Patch(rows);
                    break;
            }
        }

        private List<t_SnsRow> Mv_MakeRows()
        {
            List<t_SnsRow> rows = new List<t_SnsRow>();
            foreach (SensorConfig s in State.Sensors)
            {
                rows.Add(new t_SnsRow
                {
                    Enabled = s.Enabled,
                    Name = s.Name,
                    PortName = s.PortName,
                    BaudRate = s.BaudRate,
                    SlaveId = s.SlaveId,
                    IntervalMs = s.IntervalMs,
                    ShowOnChart = s.ShowOnChart,
                    Linked = s.IsConnected ? "已连" : "未连",
                    Conc = double.IsNaN(s.LastConc) ? "--" : s.LastConc.ToString("0.00"),
                    Temp = double.IsNaN(s.LastTemp) ? "--" : s.LastTemp.ToString("0.00"),
                    Lockin = Mv_LockTxt(s.Lockin)
                });
            }
            return rows;
        }

        private void Mv_Patch(List<t_SnsRow> rows)
        {
            int i;
            SensorConfig s;
            for (i = 0; i < rows.Count; i++)
            {
                s = State.Sensors[i];
                rows[i].Linked = s.IsConnected ? "已连" : "未连";
                rows[i].Conc = double.IsNaN(s.LastConc) ? "--" : s.LastConc.ToString("0.00");
                rows[i].Temp = double.IsNaN(s.LastTemp) ? "--" : s.LastTemp.ToString("0.00");
                rows[i].Lockin = Mv_LockTxt(s.Lockin);
            }
        }

        private void Mv_Stat()
        {
            t_MultiAnalyticsResult an;
            an = MultiSensorAnalytics.Anl_Compute(State.Sensors, CmbBase.Text, 200);
            LblSum.Text = an.Summary;
            GridStat.ItemsSource = an.Rows;
        }

        private void Mv_SyncBase()
        {
            string cur;
            List<string> names;
            List<string> old;
            cur = CmbBase.Text;
            names = State.Sensors.Select(s => s.Name).ToList();
            old = CmbBase.ItemsSource as List<string>;
            switch (Mv_Same(old, names) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    CmbBase.ItemsSource = names;
                    switch (!string.IsNullOrEmpty(cur) && names.Contains(cur) ? 1 : 0)
                    {
                        case 1:
                            CmbBase.Text = cur;
                            break;
                        default:
                            switch (names.Count > 0 ? 1 : 0)
                            {
                                case 1:
                                    CmbBase.SelectedIndex = 0;
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private static bool Mv_Same(List<string> a, List<string> b)
        {
            bool result = false;
            int i;
            int n;
            switch ((a != null) && (b != null) && (a.Count == b.Count) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    result = true;
                    n = a.Count;
                    for (i = 0; i < n; i++)
                    {
                        switch (string.Equals(a[i], b[i], StringComparison.Ordinal) ? 1 : 0)
                        {
                            case 0:
                                result = false;
                                i = n;
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
            return result;
        }

        private static string Mv_LockTxt(int v)
        {
            string result = "--";
            switch ((v >= 2) && (v <= 6) ? 1 : 0)
            {
                case 1:
                    result = v.ToString();
                    break;
                default:
                    break;
            }
            return result;
        }

        private void DrawChart()
        {
            int i;
            SensorConfig s;
            string tid;
            switch (Live == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    for (i = 0; i < State.Sensors.Count; i++)
                    {
                        s = State.Sensors[i];
                        tid = s.Name + "_t";
                        switch (s.ShowOnChart && (s.TimeStamps.Count >= 2) ? 1 : 0)
                        {
                            case 1:
                                Live.Ch_Put(s.Name, s.Name, s.TimeStamps, s.ConcentrationData, 0);
                                switch (ShowTemperature && (s.TemperatureData.Count >= 2) ? 1 : 0)
                                {
                                    case 1:
                                        Live.Ch_Put(tid, s.Name + "温度", s.TimeStamps, s.TemperatureData, 1);
                                        break;
                                    default:
                                        Live.Ch_Show(tid, false);
                                        break;
                                }
                                break;
                            default:
                                Live.Ch_Show(s.Name, false);
                                Live.Ch_Show(tid, false);
                                break;
                        }
                    }
                    Live.Ch_Refresh();
                    break;
            }
        }

        private void Mv_Commit()
        {
            try
            {
                Grid.CommitEdit(DataGridEditingUnit.Cell, true);
                Grid.CommitEdit(DataGridEditingUnit.Row, true);
            }
            catch
            {
            }
            Editing = false;
            PushGrid();
        }

        private void PushGrid()
        {
            List<t_SnsRow> rows = Grid.ItemsSource as List<t_SnsRow>;
            int i;
            switch (rows == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    for (i = 0; i < rows.Count && i < State.Sensors.Count; i++)
                    {
                        SensorConfig s = State.Sensors[i];
                        t_SnsRow r = rows[i];
                        s.Enabled = r.Enabled;
                        s.Name = r.Name;
                        s.PortName = r.PortName;
                        s.BaudRate = r.BaudRate;
                        s.SlaveId = r.SlaveId;
                        s.IntervalMs = r.IntervalMs;
                        s.ShowOnChart = r.ShowOnChart;
                    }
                    Mgr.Sns_SaveConfig();
                    Mv_SyncBase();
                    break;
            }
        }

        private void Mv_Loaded(object sender, RoutedEventArgs e)
        {
            Mv_LoadPorts();
        }

        private void Mv_LoadPorts()
        {
            string cur;
            List<string> ports;
            string next;
            cur = CmbPort.Text;
            ports = Mgr.Sns_ListPorts();
            CmbPort.ItemsSource = ports;
            ColPort.ItemsSource = ports;
            next = Mgr.Sns_NextFree();
            Mv_PickCmb(cur, ports, next);
        }

        private void Mv_PickCmb(string cur, List<string> ports, string next)
        {
            int kind;
            kind = 0;
            kind = (!string.IsNullOrEmpty(cur)
                && ports.Contains(cur, StringComparer.OrdinalIgnoreCase)) ? 1 : kind;
            kind = ((kind == 0) && !string.IsNullOrEmpty(next)) ? 2 : kind;
            kind = ((kind == 0) && (ports.Count > 0)) ? 3 : kind;
            switch (kind)
            {
                case 1:
                    CmbPort.Text = cur;
                    break;
                case 2:
                    CmbPort.Text = next;
                    break;
                case 3:
                    CmbPort.SelectedIndex = 0;
                    break;
                default:
                    CmbPort.Text = "";
                    break;
            }
        }

        private void BtnPorts_Click(object sender, RoutedEventArgs e)
        {
            Mv_LoadPorts();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            string port;
            SensorConfig s;
            Mv_Commit();
            Mv_LoadPorts();
            port = (CmbPort.Text == null) ? "" : CmbPort.Text.Trim();
            switch (port.Length > 0 ? 1 : 0)
            {
                case 0:
                    MessageBox.Show("没有检测到串口，请接上探头后点「刷新串口」");
                    break;
                default:
                    s = Mgr.Sns_AddPort(port);
                    switch (s == null ? 1 : 0)
                    {
                        case 1:
                            MessageBox.Show("添加失败");
                            break;
                        default:
                            WantRefresh?.Invoke();
                            Mv_LoadPorts();
                            Mv_PickCmb("", Mgr.Sns_ListPorts(), Mgr.Sns_NextFree());
                            break;
                    }
                    break;
            }
        }

        private void BtnAddFree_Click(object sender, RoutedEventArgs e)
        {
            int n;
            int live;
            Mv_Commit();
            live = Mgr.Sns_LiveN();
            n = Mgr.Sns_AddFree();
            switch ((n > 0) ? 1 : ((live <= 0) ? 2 : 3))
            {
                case 1:
                    WantRefresh?.Invoke();
                    Mv_LoadPorts();
                    break;
                case 2:
                    MessageBox.Show("没有检测到串口，请接上探头后点「刷新串口」");
                    break;
                default:
                    MessageBox.Show("本机串口都已在列表中。同一串口再添加请改从站地址。");
                    break;
            }
        }

        private void BtnDel_Click(object sender, RoutedEventArgs e)
        {
            SensorConfig s;
            Mv_Commit();
            s = SelectedSensor();
            switch (s == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Mgr.Sns_DisconnectOne(s);
                    State.Sensors.Remove(s);
                    Mgr.Sns_SaveConfig();
                    WantRefresh?.Invoke();
                    break;
            }
        }

        private async void BtnConnSel_Click(object sender, RoutedEventArgs e)
        {
            SensorConfig s = SelectedSensor();
            try
            {
                switch (s != null ? 1 : 0)
                {
                    case 1:
                        Mv_Commit();
                        await Mgr.Sns_ConnectOneAsync(s);
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "连接失败");
            }
        }

        private void BtnDiscSel_Click(object sender, RoutedEventArgs e)
        {
            SensorConfig s = SelectedSensor();
            if (s != null) { Mgr.Sns_DisconnectOne(s); }
        }

        private async void BtnConnAll_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Mv_Commit();
                await Mgr.Sns_ConnectAllAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "连接失败");
            }
        }

        private void BtnDiscAll_Click(object sender, RoutedEventArgs e)
        {
            Mgr.Sns_DisconnectAll();
        }

        private void BtnShowAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (SensorConfig s in State.Sensors) { s.ShowOnChart = true; }
            Mgr.Sns_SaveConfig();
            WantRefresh?.Invoke();
        }

        private void BtnHideAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (SensorConfig s in State.Sensors) { s.ShowOnChart = false; }
            Mgr.Sns_SaveConfig();
            WantRefresh?.Invoke();
        }

        private void BtnExp_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "multi.csv" };
            if (dlg.ShowDialog() == true)
            {
                MultiSensorExport.Exp_WriteWideCsv(dlg.FileName, State.Sensors);
            }
        }

        private void BtnZero_Click(object sender, RoutedEventArgs e)
        {
            SensorConfig s = SelectedSensor();
            if ((s == null) || (s.Protocol == null) || !s.Protocol.IsConnected)
            {
                MessageBox.Show("请先连接选中传感器");
                return;
            }
            if (MessageBox.Show("确认零点校准 " + s.Name + " ?", "校准", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            s.Protocol.SetSlaveId(s.SlaveId);
            bool ok = s.Protocol.CalibrateZeroPoint(s.SlaveId);
            MessageBox.Show(ok ? "成功" : "失败");
        }

        private void BtnFull_Click(object sender, RoutedEventArgs e)
        {
            SensorConfig s = SelectedSensor();
            if ((s == null) || (s.Protocol == null) || !s.Protocol.IsConnected)
            {
                MessageBox.Show("请先连接选中传感器");
                return;
            }
            if (MessageBox.Show("确认满量程校准 " + s.Name + " 标气=" + GasPpm + " ?", "校准", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                return;
            }
            s.Protocol.SetSlaveId(s.SlaveId);
            bool ok = s.Protocol.CalibrateFullScale(GasPpm, s.SlaveId);
            MessageBox.Show(ok ? "成功" : "失败");
        }

        private void Opt_Changed(object sender, RoutedEventArgs e)
        {
            if (!Suppress) { DrawChart(); }
        }

        private void CmbBase_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (Suppress ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Mv_Stat();
                    DrawChart();
                    break;
            }
        }

        private void Grid_BeginEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            Editing = true;
        }

        private void Grid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Editing = false;
            Dispatcher.BeginInvoke(new Action(PushGrid));
        }

        private void BtnReadLock_Click(object sender, RoutedEventArgs e)
        {
            string err;
            err = Mgr.Sns_ReadLockAll();
            switch (string.IsNullOrEmpty(err) ? 1 : 0)
            {
                case 1:
                    WantRefresh?.Invoke();
                    break;
                default:
                    MessageBox.Show(err, "读取锁相");
                    break;
            }
        }

        private void BtnWriteLock_Click(object sender, RoutedEventArgs e)
        {
            SensorConfig s;
            int n;
            int parsed;
            s = SelectedSensor();
            n = 3;
            parsed = 3;
            switch (int.TryParse(TxtLock.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? 1 : 0)
            {
                case 1:
                    n = parsed;
                    break;
                default:
                    break;
            }
            n = ProbeReg.Pr_ClampLock(n);
            TxtLock.Text = n.ToString();
            Mv_ApplyLock(s, n);
        }

        private void Mv_ApplyLock(SensorConfig s, int n)
        {
            string err;
            string hint;
            switch ((s != null) && (s.Protocol != null) && s.Protocol.IsConnected ? 1 : 0)
            {
                case 0:
                    MessageBox.Show("请先连接选中传感器");
                    break;
                default:
                    err = Mgr.Sns_WriteLock(s, n);
                    hint = Mv_LockHint(n);
                    Mv_LockMsg(s, n, err, hint);
                    break;
            }
        }

        private void Mv_LockMsg(SensorConfig s, int n, string err, string hint)
        {
            switch (string.IsNullOrEmpty(err) ? 1 : 0)
            {
                case 1:
                    WantRefresh?.Invoke();
                    MessageBox.Show("已写入 " + s.Name + " 锁相=" + n.ToString() + hint, "锁相");
                    break;
                default:
                    MessageBox.Show(err, "写入锁相失败");
                    break;
            }
        }

        private static string Mv_LockHint(int n)
        {
            string result;
            switch (n)
            {
                case 2:
                    result = "（快响应）";
                    break;
                case 5:
                    result = "（较稳）";
                    break;
                case 6:
                    result = "（很稳）";
                    break;
                default:
                    result = "（默认）";
                    break;
            }
            return result;
        }

        private void Mv_Sta()
        {
            int n;
            int live;
            int show;
            n = State.Sensors.Count;
            live = 0;
            show = 0;
            foreach (SensorConfig s in State.Sensors)
            {
                live += s.IsConnected ? 1 : 0;
                show += s.ShowOnChart ? 1 : 0;
            }
            switch (LblSta == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    LblSta.Text = (n == 0)
                        ? "未添加探头，点设置添加"
                        : ("探头 " + live.ToString() + "/" + n.ToString() + " 已连  上图 " + show.ToString());
                    break;
            }
        }

        private void BtnSet_Click(object sender, RoutedEventArgs e)
        {
            BoxSet.Visibility = Visibility.Visible;
        }

        private void BtnSetClose_Click(object sender, RoutedEventArgs e)
        {
            Mv_Commit();
            BoxSet.Visibility = Visibility.Collapsed;
            DrawChart();
        }
    }
}
