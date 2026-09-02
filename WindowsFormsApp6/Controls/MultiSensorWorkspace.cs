using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace ModbusASCIIClient.Controls
{
    // ==================== 区域：多传感器工作台 ====================
    public sealed class MultiSensorWorkspace : UserControl
    {
        #region 字段

        private readonly TableLayoutPanel _root;
        private readonly Panel _toolbar;
        private readonly DataGridView _dgv;
        private readonly Chart _chart;
        private readonly DataGridView _dgvStats;
        private readonly ComboBox _cmbBaseline;
        private readonly Label _lblSummary;
        private CheckBox _chkShowAvg;
        private CheckBox _chkShowMax;
        private CheckBox _chkShowMin;
        private CheckBox _chkShowTemp;
        private NumericUpDown _numGasPpm;
        private Series _avgSeries;
        private Series _maxSeries;
        private Series _minSeries;
        private bool _suppressCellEvent;

        #endregion

        #region 属性

        public DataGridView Grid { get { return _dgv; } }
        public Chart CompareChart { get { return _chart; } }
        public ComboBox BaselineCombo { get { return _cmbBaseline; } }

        #endregion

        #region 事件

        public event EventHandler AddClick;
        public event EventHandler DeleteClick;
        public event EventHandler ConnectSelectedClick;
        public event EventHandler DisconnectSelectedClick;
        public event EventHandler ConnectAllClick;
        public event EventHandler DisconnectAllClick;
        public event EventHandler ExportClick;
        public event EventHandler ShowAllClick;
        public event EventHandler HideAllClick;
        public event EventHandler ConfigChanged;
        public event EventHandler ColorClick;
        public event EventHandler BaselineChanged;
        public event EventHandler AggOptionsChanged;
        public event EventHandler ShowTempChanged;
        public event EventHandler CalibrateZeroClick;
        public event EventHandler CalibrateFullClick;

        #endregion

        #region 属性扩展

        public bool ShowTemperature
        {
            get { return _chkShowTemp != null && _chkShowTemp.Checked; }
        }

        public double GasPpm
        {
            get { return _numGasPpm != null ? (double)_numGasPpm.Value : 1000.0; }
        }

        #endregion

        #region 构造

        public MultiSensorWorkspace()
        {
            SuspendLayout();
            Dock = DockStyle.Fill;
            BackColor = UiTheme.BgApp;
            Font = UiTheme.FontUi;
            MinimumSize = new Size(640, 420);

            _toolbar = BuildToolbar();
            _dgv = BuildGrid();
            _chart = BuildChart();
            Panel analytics = BuildAnalyticsPanel(out _dgvStats, out _cmbBaseline, out _lblSummary);

            TableLayoutPanel mid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
            mid.Controls.Add(_dgv, 0, 0);
            mid.Controls.Add(_chart, 1, 0);

            _root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(4)
            };
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 70F));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
            _root.Controls.Add(_toolbar, 0, 0);
            _root.Controls.Add(mid, 0, 1);
            _root.Controls.Add(analytics, 0, 2);

            Controls.Add(_root);
            InitAggSeries();
            ResumeLayout(true);
        }

        #endregion

        #region 对外方法

        public void RefreshGrid(IList<SensorConfig> sensors)
        {
            _suppressCellEvent = true;
            int sel = _dgv.CurrentCell != null ? _dgv.CurrentCell.RowIndex : -1;
            _dgv.Rows.Clear();
            string baseName = _cmbBaseline.SelectedItem as string;
            _cmbBaseline.Items.Clear();
            foreach (SensorConfig s in sensors)
            {
                string status = BuildStatusText(s);
                int idx = _dgv.Rows.Add(
                    s.Name,
                    s.PortName,
                    s.BaudRate,
                    s.SlaveId,
                    s.IntervalMs,
                    s.Enabled,
                    s.ShowOnChart,
                    "",
                    status,
                    FormatOrDash(s.LastConc, "F2"),
                    FormatOrDash(s.LastTemp, "F2"),
                    s.LastUpdate == DateTime.MinValue ? "-" : s.LastUpdate.ToString("HH:mm:ss"),
                    s.FailCount);
                _dgv.Rows[idx].Cells["Color"].Style.BackColor = s.CurveColor;
                _dgv.Rows[idx].Cells["Status"].Style.ForeColor = StatusColor(s);
                _cmbBaseline.Items.Add(s.Name);
            }
            if (!string.IsNullOrEmpty(baseName) && _cmbBaseline.Items.Contains(baseName))
            {
                _cmbBaseline.SelectedItem = baseName;
            }
            else if (_cmbBaseline.Items.Count > 0)
            {
                _cmbBaseline.SelectedIndex = 0;
            }
            if (sel >= 0 && sel < _dgv.Rows.Count)
            {
                _dgv.CurrentCell = _dgv.Rows[sel].Cells[0];
            }
            _suppressCellEvent = false;
        }

        public void RefreshOverviewOnly(IList<SensorConfig> sensors)
        {
            _suppressCellEvent = true;
            int n = Math.Min(_dgv.Rows.Count, sensors.Count);
            int i;
            for (i = 0; i < n; i++)
            {
                SensorConfig s = sensors[i];
                DataGridViewRow row = _dgv.Rows[i];
                row.Cells["Status"].Value = BuildStatusText(s);
                row.Cells["Status"].Style.ForeColor = StatusColor(s);
                row.Cells["Conc"].Value = FormatOrDash(s.LastConc, "F2");
                row.Cells["Temp"].Value = FormatOrDash(s.LastTemp, "F2");
                row.Cells["Updated"].Value = s.LastUpdate == DateTime.MinValue ? "-" : s.LastUpdate.ToString("HH:mm:ss");
                row.Cells["Fail"].Value = s.FailCount;
            }
            _suppressCellEvent = false;
        }

        public void EnsureSeries(SensorConfig sensor)
        {
            if (sensor.ConcentrationSeries == null || _chart.Series.IndexOf(sensor.ConcentrationSeries) < 0)
            {
                Series conc = new Series($"{sensor.Name}_浓度")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = sensor.CurveColor,
                    BorderWidth = 2,
                    XValueType = ChartValueType.DateTime,
                    LegendText = sensor.Name,
                    Enabled = sensor.ShowOnChart,
                    ChartArea = "MultiArea"
                };
                _chart.Series.Add(conc);
                sensor.ConcentrationSeries = conc;
            }
            else
            {
                sensor.ConcentrationSeries.Enabled = sensor.ShowOnChart;
                sensor.ConcentrationSeries.Color = sensor.CurveColor;
            }

            if (sensor.TemperatureSeries == null || _chart.Series.IndexOf(sensor.TemperatureSeries) < 0)
            {
                Series temp = new Series($"{sensor.Name}_温度")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = ControlPaint.Light(sensor.CurveColor),
                    BorderWidth = 1,
                    XValueType = ChartValueType.DateTime,
                    YAxisType = AxisType.Secondary,
                    Enabled = false,
                    LegendText = sensor.Name + "温度",
                    ChartArea = "MultiArea"
                };
                _chart.Series.Add(temp);
                sensor.TemperatureSeries = temp;
            }

            ApplyTempSeriesVisibility(sensor);
        }

        public void ApplyTempDisplay()
        {
            bool show = ShowTemperature;
            if (_chart.ChartAreas.Count > 0)
            {
                ChartArea area = _chart.ChartAreas[0];
                area.AxisY2.Enabled = show ? AxisEnabled.True : AxisEnabled.False;
                area.AxisY2.MajorGrid.Enabled = false;
                area.AxisY2.Title = "温度 ℃";
                area.AxisY2.IsStartedFromZero = false;
            }
            foreach (Series s in _chart.Series)
            {
                if (s.Name.EndsWith("_温度"))
                {
                    // 具体可见性按站点 ShowOnChart 在 ApplyTempSeriesVisibility 中处理
                }
            }
        }

        public void ApplyTempSeriesVisibility(SensorConfig sensor)
        {
            if (sensor == null || sensor.TemperatureSeries == null)
            {
                return;
            }
            sensor.TemperatureSeries.Enabled = ShowTemperature && sensor.ShowOnChart;
        }

        public void RemoveSeries(SensorConfig sensor)
        {
            if (sensor.ConcentrationSeries != null)
            {
                _chart.Series.Remove(sensor.ConcentrationSeries);
                sensor.ConcentrationSeries = null;
            }
            if (sensor.TemperatureSeries != null)
            {
                _chart.Series.Remove(sensor.TemperatureSeries);
                sensor.TemperatureSeries = null;
            }
        }

        public void UpdateAggSeries(IList<SensorConfig> sensors)
        {
            _avgSeries.Enabled = _chkShowAvg.Checked;
            _maxSeries.Enabled = _chkShowMax.Checked;
            _minSeries.Enabled = _chkShowMin.Checked;
            if (!_chkShowAvg.Checked && !_chkShowMax.Checked && !_chkShowMin.Checked)
            {
                _avgSeries.Points.Clear();
                _maxSeries.Points.Clear();
                _minSeries.Points.Clear();
                return;
            }

            List<SensorConfig> shown = sensors.Where(s => s.ShowOnChart && s.TimeStamps.Count > 0).ToList();
            if (shown.Count == 0)
            {
                return;
            }

            SortedSet<DateTime> keys = new SortedSet<DateTime>();
            foreach (SensorConfig s in shown)
            {
                lock (s)
                {
                    int i;
                    int take = Math.Min(200, s.TimeStamps.Count);
                    int start = s.TimeStamps.Count - take;
                    for (i = start; i < s.TimeStamps.Count; i++)
                    {
                        keys.Add(FloorSecond(s.TimeStamps[i]));
                    }
                }
            }

            _avgSeries.Points.Clear();
            _maxSeries.Points.Clear();
            _minSeries.Points.Clear();
            foreach (DateTime t in keys)
            {
                List<double> vals = new List<double>();
                foreach (SensorConfig s in shown)
                {
                    double v = ValueAtSecond(s, t);
                    if (!double.IsNaN(v))
                    {
                        vals.Add(v);
                    }
                }
                if (vals.Count == 0)
                {
                    continue;
                }
                if (_chkShowAvg.Checked)
                {
                    _avgSeries.Points.AddXY(t, vals.Average());
                }
                if (_chkShowMax.Checked)
                {
                    _maxSeries.Points.AddXY(t, vals.Max());
                }
                if (_chkShowMin.Checked)
                {
                    _minSeries.Points.AddXY(t, vals.Min());
                }
            }
        }

        public void ApplyAnalytics(t_MultiAnalyticsResult result)
        {
            _dgvStats.Rows.Clear();
            foreach (t_SensorStatRow row in result.Rows)
            {
                _dgvStats.Rows.Add(
                    row.Name,
                    FormatOrDash(row.Latest, "F2"),
                    FormatOrDash(row.Mean, "F2"),
                    FormatOrDash(row.Max, "F2"),
                    FormatOrDash(row.Min, "F2"),
                    FormatOrDash(row.Delta, "F2"),
                    FormatOrDash(row.StdDev, "F2"),
                    FormatOrDash(row.CV, "F1"),
                    row.Count);
            }
            _lblSummary.Text = result.Summary;
        }

        public List<int> GetSelectedRowIndexes()
        {
            HashSet<int> set = new HashSet<int>();
            foreach (DataGridViewCell cell in _dgv.SelectedCells)
            {
                set.Add(cell.RowIndex);
            }
            foreach (DataGridViewRow row in _dgv.SelectedRows)
            {
                set.Add(row.Index);
            }
            if (set.Count == 0 && _dgv.CurrentCell != null)
            {
                set.Add(_dgv.CurrentCell.RowIndex);
            }
            return set.Where(i => i >= 0).OrderBy(i => i).ToList();
        }

        public void SyncGridToSensors(IList<SensorConfig> sensors)
        {
            int n = Math.Min(_dgv.Rows.Count, sensors.Count);
            int i;
            for (i = 0; i < n; i++)
            {
                DataGridViewRow row = _dgv.Rows[i];
                SensorConfig s = sensors[i];
                s.Name = Convert.ToString(row.Cells["Name"].Value) ?? s.Name;
                s.PortName = Convert.ToString(row.Cells["Port"].Value) ?? s.PortName;
                int baud;
                if (int.TryParse(Convert.ToString(row.Cells["Baud"].Value), out baud))
                {
                    s.BaudRate = baud;
                }
                int slave;
                if (int.TryParse(Convert.ToString(row.Cells["SlaveId"].Value), out slave))
                {
                    s.SlaveId = slave;
                }
                int interval;
                if (int.TryParse(Convert.ToString(row.Cells["Interval"].Value), out interval))
                {
                    s.IntervalMs = Math.Max(50, interval);
                }
                s.Enabled = ToBool(row.Cells["Enabled"].Value, s.Enabled);
                s.ShowOnChart = ToBool(row.Cells["Show"].Value, s.ShowOnChart);
            }
        }

        #endregion

        #region 内部 UI 构建

        private Panel BuildToolbar()
        {
            Panel bar = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.BgPanel,
                Padding = new Padding(6),
                Margin = new Padding(0)
            };

            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(2, 2, 2, 2),
                Margin = new Padding(0)
            };
            bar.Controls.Add(flow);

            int row1BtnW = 76;
            AddFlowBtn(flow, "添加", row1BtnW, (s, e) => AddClick?.Invoke(s, e));
            AddFlowBtn(flow, "删除", row1BtnW, (s, e) => DeleteClick?.Invoke(s, e));
            AddFlowBtn(flow, "连接所选", row1BtnW + 14, (s, e) => ConnectSelectedClick?.Invoke(s, e));
            AddFlowBtn(flow, "断开所选", row1BtnW + 14, (s, e) => DisconnectSelectedClick?.Invoke(s, e));
            AddFlowBtn(flow, "连接全部", row1BtnW + 14, (s, e) => ConnectAllClick?.Invoke(s, e));
            AddFlowBtn(flow, "断开全部", row1BtnW + 14, (s, e) => DisconnectAllClick?.Invoke(s, e));
            AddFlowBtn(flow, "导出CSV", row1BtnW + 14, (s, e) => ExportClick?.Invoke(s, e));

            // 行分隔：强制换到第二行
            Panel sep = new Panel { Size = new Size(1, 1), Margin = Padding.Empty };
            flow.Controls.Add(sep);
            flow.SetFlowBreak(sep, true);

            int row2BtnW = 84;
            AddFlowBtn(flow, "全选显示", row2BtnW, (s, e) => ShowAllClick?.Invoke(s, e));
            AddFlowBtn(flow, "全不显示", row2BtnW, (s, e) => HideAllClick?.Invoke(s, e));

            _chkShowAvg = MakeFlowCheck("平均线");
            _chkShowMax = MakeFlowCheck("最大线");
            _chkShowMin = MakeFlowCheck("最小线");
            _chkShowTemp = MakeFlowCheck("显示温度");
            _chkShowAvg.CheckedChanged += (s, e) => AggOptionsChanged?.Invoke(s, e);
            _chkShowMax.CheckedChanged += (s, e) => AggOptionsChanged?.Invoke(s, e);
            _chkShowMin.CheckedChanged += (s, e) => AggOptionsChanged?.Invoke(s, e);
            _chkShowTemp.CheckedChanged += (s, e) =>
            {
                ApplyTempDisplay();
                ShowTempChanged?.Invoke(s, e);
            };
            flow.Controls.Add(_chkShowAvg);
            flow.Controls.Add(_chkShowMax);
            flow.Controls.Add(_chkShowMin);
            flow.Controls.Add(_chkShowTemp);

            Label lblGas = new Label
            {
                Text = "标气ppm",
                AutoSize = true,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(12, 8, 2, 2)
            };
            flow.Controls.Add(lblGas);

            _numGasPpm = new NumericUpDown
            {
                Width = 88,
                DecimalPlaces = 1,
                Minimum = 1,
                Maximum = 100000,
                Value = 1000,
                Increment = 10,
                Margin = new Padding(0, 4, 8, 2)
            };
            flow.Controls.Add(_numGasPpm);

            AddFlowBtn(flow, "零点校准", 88, (s, e) => CalibrateZeroClick?.Invoke(s, e));
            AddFlowBtn(flow, "满量程校准", 96, (s, e) => CalibrateFullClick?.Invoke(s, e));
            return bar;
        }

        private Button AddFlowBtn(FlowLayoutPanel host, string text, int w, EventHandler onClick)
        {
            Button btn = new Button
            {
                Text = text,
                Width = w,
                Height = 30,
                Margin = new Padding(3, 4, 3, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = UiTheme.Accent,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += onClick;
            host.Controls.Add(btn);
            return btn;
        }

        private CheckBox MakeFlowCheck(string text)
        {
            CheckBox chk = new CheckBox
            {
                Text = text,
                AutoSize = true,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(10, 8, 4, 2)
            };
            return chk;
        }

        private DataGridView BuildGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                EditMode = DataGridViewEditMode.EditOnEnter,
                Margin = new Padding(2),
                BackgroundColor = Color.White
            };
            dgv.Columns.Add("Name", "名称");
            dgv.Columns.Add("Port", "端口");
            dgv.Columns.Add("Baud", "波特率");
            dgv.Columns.Add("SlaveId", "地址");
            dgv.Columns.Add("Interval", "周期ms");
            dgv.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Enabled", HeaderText = "启用" });
            dgv.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Show", HeaderText = "显示" });
            dgv.Columns.Add("Color", "颜色");
            dgv.Columns.Add("Status", "状态");
            dgv.Columns.Add("Conc", "浓度");
            dgv.Columns.Add("Temp", "温度");
            dgv.Columns.Add("Updated", "更新");
            dgv.Columns.Add("Fail", "失败");
            dgv.Columns["Color"].ReadOnly = true;
            dgv.Columns["Status"].ReadOnly = true;
            dgv.Columns["Conc"].ReadOnly = true;
            dgv.Columns["Temp"].ReadOnly = true;
            dgv.Columns["Updated"].ReadOnly = true;
            dgv.Columns["Fail"].ReadOnly = true;
            dgv.CellValueChanged += (s, e) =>
            {
                if (!_suppressCellEvent)
                {
                    ConfigChanged?.Invoke(s, e);
                }
            };
            dgv.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgv.IsCurrentCellDirty)
                {
                    dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            dgv.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && dgv.Columns[e.ColumnIndex].Name == "Color")
                {
                    ColorClick?.Invoke(s, e);
                }
            };
            UiTheme.StyleDataGrid(dgv);
            return dgv;
        }

        private Chart BuildChart()
        {
            Chart chart = new Chart
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(2)
            };
            ChartArea area = new ChartArea("MultiArea")
            {
                AxisX =
                {
                    Title = "时间",
                    LabelStyle = { Format = "HH:mm:ss" },
                    MajorGrid = { LineColor = UiTheme.GridLine }
                },
                AxisY =
                {
                    Title = "浓度",
                    IsStartedFromZero = false,
                    MajorGrid = { LineColor = UiTheme.GridLine }
                },
                AxisY2 =
                {
                    Enabled = AxisEnabled.False,
                    Title = "温度"
                }
            };
            chart.ChartAreas.Add(area);
            chart.Legends.Add(new Legend("Legend") { Docking = Docking.Top });
            return chart;
        }

        private Panel BuildAnalyticsPanel(out DataGridView stats, out ComboBox baseline, out Label summary)
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(4),
                Margin = new Padding(0),
                BackColor = UiTheme.BgCard
            };
            Panel top = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = UiTheme.BgPanel };
            Label lbl = new Label { Text = "基准站", AutoSize = true, Location = new Point(6, 9) };
            baseline = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(72, 5),
                Width = 160
            };
            baseline.SelectedIndexChanged += (s, e) => BaselineChanged?.Invoke(s, e);
            summary = new Label
            {
                AutoSize = false,
                Location = new Point(244, 5),
                Size = new Size(400, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Text = "对比分析"
            };
            top.Controls.Add(lbl);
            top.Controls.Add(baseline);
            top.Controls.Add(summary);

            stats = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            stats.Columns.Add("Name", "站名");
            stats.Columns.Add("Latest", "最新");
            stats.Columns.Add("Mean", "均值");
            stats.Columns.Add("Max", "最大");
            stats.Columns.Add("Min", "最小");
            stats.Columns.Add("Delta", "相对基准Δ");
            stats.Columns.Add("StdDev", "标准差σ");
            stats.Columns.Add("CV", "变异系数%");
            stats.Columns.Add("Count", "点数");
            UiTheme.StyleDataGrid(stats);

            panel.Controls.Add(stats);
            panel.Controls.Add(top);
            return panel;
        }

        private void InitAggSeries()
        {
            _avgSeries = new Series("平均")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.DarkOrange,
                BorderWidth = 2,
                Enabled = false,
                ChartArea = "MultiArea",
                XValueType = ChartValueType.DateTime
            };
            _maxSeries = new Series("最大")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.Firebrick,
                BorderWidth = 2,
                BorderDashStyle = ChartDashStyle.Dash,
                Enabled = false,
                ChartArea = "MultiArea",
                XValueType = ChartValueType.DateTime
            };
            _minSeries = new Series("最小")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.SeaGreen,
                BorderWidth = 2,
                BorderDashStyle = ChartDashStyle.Dash,
                Enabled = false,
                ChartArea = "MultiArea",
                XValueType = ChartValueType.DateTime
            };
            _chart.Series.Add(_avgSeries);
            _chart.Series.Add(_maxSeries);
            _chart.Series.Add(_minSeries);
        }

        #endregion

        #region 内部工具

        private static int AddBtn(Panel bar, string text, int x, EventHandler handler)
        {
            return AddBtnAt(bar, text, x, 6, handler);
        }

        private static int AddBtnAt(Panel bar, string text, int x, int y, EventHandler handler)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(88, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = UiTheme.Accent,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += handler;
            bar.Controls.Add(btn);
            return x + 94;
        }

        private static string FormatOrDash(double v, string fmt)
        {
            string result = "-";
            if (!double.IsNaN(v))
            {
                result = v.ToString(fmt);
            }
            return result;
        }

        private static string BuildStatusText(SensorConfig s)
        {
            string result = "未连接";
            switch (s.IsConnected)
            {
                case true:
                    if (s.LastUpdate != DateTime.MinValue
                        && (DateTime.Now - s.LastUpdate).TotalMilliseconds > Math.Max(1500, s.IntervalMs * 3))
                    {
                        result = "超时";
                    }
                    else
                    {
                        result = "已连接";
                    }
                    break;
                default:
                    if (s.FailCount > 0)
                    {
                        result = "失败";
                    }
                    break;
            }
            return result;
        }

        private static Color StatusColor(SensorConfig s)
        {
            Color c = UiTheme.Danger;
            string st = BuildStatusText(s);
            switch (st)
            {
                case "已连接":
                    c = UiTheme.Success;
                    break;
                case "超时":
                    c = Color.DarkOrange;
                    break;
                default:
                    break;
            }
            return c;
        }

        private static bool ToBool(object value, bool def)
        {
            bool result = def;
            if (value is bool)
            {
                result = (bool)value;
            }
            else if (value != null)
            {
                bool.TryParse(value.ToString(), out result);
            }
            return result;
        }

        private static DateTime FloorSecond(DateTime t)
        {
            return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second);
        }

        private static double ValueAtSecond(SensorConfig s, DateTime sec)
        {
            double result = double.NaN;
            int i;
            lock (s)
            {
                for (i = s.TimeStamps.Count - 1; i >= 0; i--)
                {
                    if (FloorSecond(s.TimeStamps[i]) == sec)
                    {
                        result = s.ConcentrationData[i];
                        break;
                    }
                    if (s.TimeStamps[i] < sec)
                    {
                        break;
                    }
                }
            }
            return result;
        }

        #endregion
    }
}
