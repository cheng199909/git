using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace ModbusASCIIClient.Controls
{
    // ==================== 区域：718 设备 Host 监控页 ====================
    public sealed class DeviceHostPanel : UserControl
    {
        #region 配色

        private static readonly Color ColBg = Color.FromArgb(245, 247, 250);
        private static readonly Color ColCard = Color.White;
        private static readonly Color ColAccent = UiTheme.Accent;
        private static readonly Color ColAccentDark = Color.FromArgb(23, 84, 105);
        private static readonly Color ColText = UiTheme.TextPrimary;
        private static readonly Color ColMuted = UiTheme.TextMuted;
        private static readonly Color ColWarn = Color.FromArgb(196, 69, 54);
        private static readonly Color ColOk = Color.FromArgb(46, 125, 90);
        private static readonly Color ColBorder = Color.FromArgb(220, 226, 232);

        #endregion

        #region 控件

        private readonly ComboBox _cmbPort = new ComboBox();
        private readonly ComboBox _cmbBaud = new ComboBox();
        private readonly ComboBox _cmbInterval = new ComboBox();
        private readonly ComboBox _cmbUpMs = new ComboBox();
        private readonly NumericUpDown _numLocalG = new NumericUpDown();
        private readonly NumericUpDown _numLocalA = new NumericUpDown();
        private readonly NumericUpDown _numTargetG = new NumericUpDown();
        private readonly NumericUpDown _numTargetA = new NumericUpDown();
        private readonly NumericUpDown _numCh = new NumericUpDown();
        private readonly NumericUpDown _numAlarm = new NumericUpDown();
        private readonly ComboBox _cmbAir = new ComboBox();
        private readonly Button _btnRefresh = new Button();
        private readonly Button _btnConnect = new Button();
        private readonly Button _btnFill = new Button();
        private readonly Button _btnCfg = new Button();
        private readonly Button _btnLink = new Button();
        private readonly Button _btnPoll = new Button();
        private readonly Button _btnZero = new Button();
        private readonly Button _btnMeasOn = new Button();
        private readonly Button _btnMeasOff = new Button();
        private readonly Button _btnClrPeak = new Button();
        private readonly Button _btnR50 = new Button();
        private readonly Button _btnR1000 = new Button();
        private readonly Button _btnCsv = new Button();
        private readonly Button _btnSave = new Button();
        private readonly Button _btnAlarmCsv = new Button();
        private readonly CheckBox _chkAuto = new CheckBox();
        private readonly CheckBox _chkFast = new CheckBox();
        private readonly CheckBox _chkUp = new CheckBox();
        private readonly CheckBox _chkBeep = new CheckBox();
        private readonly FlowLayoutPanel _chartToggles = new FlowLayoutPanel();
        private readonly Chart _chart = new Chart();
        private readonly VirtualDeviceScreen _virtScreen = new VirtualDeviceScreen();
        private readonly TextBox _txtLog = new TextBox();
        private readonly TextBox _txtRaw = new TextBox();
        private readonly DataGridView _dgvStats = new DataGridView();
        private readonly ListBox _lstAlarm = new ListBox();
        private readonly Label _lblLink = new Label();
        private readonly Label _lblHealth = new Label();
        private readonly Panel _dashPanel = new Panel();
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _upTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _healthTimer = new System.Windows.Forms.Timer();

        private readonly Dictionary<string, Label> _valLabels = new Dictionary<string, Label>();
        private readonly Dictionary<string, Label> _unitLabels = new Dictionary<string, Label>();
        private readonly Dictionary<string, CheckBox> _chkChart = new Dictionary<string, CheckBox>();
        private readonly Dictionary<string, Series> _series = new Dictionary<string, Series>();

        #endregion

        #region 状态

        private readonly DeviceHostClient _client = new DeviceHostClient();
        private readonly Action<string> _appLog;
        private readonly PortGuard _ports;
        private readonly ConfigStore _store;
        private readonly AlarmLog _alarms;
        private readonly SessionLog _sess;
        private readonly List<t_HostChannel> _channels = DeviceHostRegMap.BuildChannels();
        private readonly ConcurrentQueue<Func<bool>> _cmdQ = new ConcurrentQueue<Func<bool>>();
        private readonly List<string> _csvRows = new List<string>();
        private readonly Color[] _palette =
        {
            Color.FromArgb(13, 115, 119), Color.FromArgb(196, 90, 54),
            Color.FromArgb(46, 125, 90), Color.FromArgb(70, 90, 150),
            Color.FromArgb(180, 120, 40), Color.FromArgb(90, 130, 140),
            Color.FromArgb(140, 70, 90), Color.FromArgb(60, 100, 80)
        };
        private readonly t_LinkWatch _hostWatch = new t_LinkWatch();
        private int _busy;
        private const int MaxPoints = 600;
        private DateTime _lastOk = DateTime.MinValue;
        private bool _alarmLatched;
        private bool _measOn = true;
        private bool _range1000;
        private int _uiScr = 2;
        private string _heldPort = string.Empty;
        private string _hostPort = string.Empty;
        private int _hostBaud = 115200;
        private bool _wantLink;
        private bool _hostRetrying;
        private int _pipeMiss;
        private DateTime _lastPipe = DateTime.MinValue;
        private DateTime _pipeNext = DateTime.MinValue;
        private bool _pipeOn;
        private Dictionary<string, double> _lastMap = new Dictionary<string, double>();

        #endregion

        public event Action<t_PipeSnap> PipeReady;
        public event Action<string> PipeHint;

        public DeviceHostPanel(Action<string> appLog, PortGuard ports, ConfigStore store, AlarmLog alarms, SessionLog sess)
        {
            _appLog = appLog;
            _ports = ports;
            _store = store;
            _alarms = alarms ?? new AlarmLog();
            _sess = sess;
            BuildUi();
            _client.LogMessage += OnLog;
            _client.RawFrame += OnRaw;
            _client.UplinkSample += map =>
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => ApplySamples(map, true)));
                }
                else
                {
                    ApplySamples(map, true);
                }
            };
            _timer.Interval = 1000;
            _timer.Tick += async (s, e) =>
            {
                try { await PollAsync(false); }
                catch (Exception ex) { OnLog("轮询异常: " + ex.Message); }
            };
            _upTimer.Interval = 120;
            _upTimer.Tick += async (s, e) =>
            {
                try
                {
                    if (_client.IsConnected && _chkUp.Checked)
                    {
                        await Task.Run(() =>
                        {
                            _client.QuietLog = true;
                            _client.DrainUplink();
                            _client.QuietLog = false;
                        });
                    }
                }
                catch (Exception ex) { OnLog("UP收: " + ex.Message); }
            };
            _healthTimer.Interval = 500;
            _healthTimer.Tick += (s, e) => RefreshHealth();
            _healthTimer.Start();
            LoadPorts();
            FillMatchDevice();
            LoadSettings();
            UpdateLinkUi(false);
            WireVirtualScreen();
            _alarms.Raised += OnAlarmRaised;
        }

        private void WireVirtualScreen()
        {
            _virtScreen.ZeroClick += async () => await RunCmdThenPoll(() => _client.CmdZero());
            _virtScreen.MeasToggleClick += async () =>
            {
                bool next = !_measOn;
                bool ok = await RunCmdThenPoll(() => _client.CmdMeas(next));
                if (!ok)
                {
                    RefreshVirtStatus();
                }
            };
            _virtScreen.ClearPeakClick += async () => await RunCmdThenPoll(() => _client.CmdClearPeak());
            _virtScreen.Range50Click += async () =>
            {
                bool ok = await RunCmdThenPoll(() => _client.CmdRange(false));
                if (!ok)
                {
                    RefreshVirtStatus();
                }
            };
            _virtScreen.Range1000Click += async () =>
            {
                bool ok = await RunCmdThenPoll(() => _client.CmdRange(true));
                if (!ok)
                {
                    RefreshVirtStatus();
                }
            };
            _virtScreen.GotoMeasClick += async () =>
            {
                bool ok = await RunCmd(() => _client.CmdGoto(2));
                if (ok)
                {
                    await RefreshHostStatusAsync();
                }
            };
            _virtScreen.LockChanged += async on =>
            {
                bool ok = await RunCmd(() => _client.CmdLock(on));
                if (!ok)
                {
                    OnLog("远程锁触控需要设备固件支持 H1|CMD|LOCK");
                    _virtScreen.SetLockChecked(!on);
                }
                else
                {
                    await RefreshHostStatusAsync();
                }
            };
        }

        #region UI 构建

        private void BuildUi()
        {
            Dock = DockStyle.Fill;
            BackColor = ColBg;
            Padding = new Padding(12);

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                BackColor = ColBg
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));   /* 标题+连接 */
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));   /* A39 */
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));  /* 仪表盘 */
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));   /* 控制 */
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));   /* 选项 */
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   /* 曲线 */
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));  /* 日志 */
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildA39Bar(), 0, 1);
            root.Controls.Add(BuildDashboard(), 0, 2);
            root.Controls.Add(BuildControlBar(), 0, 3);
            root.Controls.Add(BuildOptBar(), 0, 4);
            root.Controls.Add(BuildChartBlock(), 0, 5);
            root.Controls.Add(BuildLog(), 0, 6);
        }

        private Panel BuildHeader()
        {
            Panel p = MakeCard();
            p.Padding = new Padding(8, 4, 8, 4);

            Label title = new Label
            {
                Text = "718 设备监控",
                Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
                ForeColor = ColText,
                AutoSize = true,
                Location = new Point(10, 8)
            };
            p.Controls.Add(title);

            _lblLink.AutoSize = true;
            _lblLink.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
            _lblLink.Location = new Point(130, 10);
            p.Controls.Add(_lblLink);

            _lblHealth.AutoSize = true;
            _lblHealth.Font = new Font("Microsoft YaHei UI", 8f);
            _lblHealth.ForeColor = ColMuted;
            _lblHealth.Location = new Point(200, 11);
            _lblHealth.Text = "链路 --";
            p.Controls.Add(_lblHealth);

            AddLabel(p, "串口", 290, 10);
            StyleCombo(_cmbPort);
            _cmbPort.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPort.SetBounds(320, 6, 90, 24);
            p.Controls.Add(_cmbPort);

            AddLabel(p, "波特率", 420, 10);
            StyleCombo(_cmbBaud);
            _cmbBaud.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbBaud.Items.AddRange(new object[] { "9600", "115200", "19200" });
            _cmbBaud.SelectedIndex = 0;
            _cmbBaud.SetBounds(460, 6, 72, 24);
            p.Controls.Add(_cmbBaud);

            StyleBtn(_btnRefresh, "刷新", ColMuted, false);
            _btnRefresh.SetBounds(540, 4, 52, 26);
            _btnRefresh.Click += (s, e) => LoadPorts();
            p.Controls.Add(_btnRefresh);

            StyleBtn(_btnConnect, "连接", ColAccent, true);
            _btnConnect.SetBounds(598, 4, 64, 26);
            _btnConnect.Click += BtnConnect_Click;
            p.Controls.Add(_btnConnect);

            StyleBtn(_btnLink, "测连", ColAccentDark, true);
            _btnLink.SetBounds(668, 4, 56, 26);
            _btnLink.Click += async (s, e) => await RunCmd(() =>
            {
                return !string.IsNullOrEmpty(_client.TestCiep());
            });
            p.Controls.Add(_btnLink);

            return p;
        }

        private Panel BuildA39Bar()
        {
            Panel p = MakeCard();
            Label tip = new Label
            {
                Text = "A39",
                Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold),
                ForeColor = ColAccent,
                AutoSize = true,
                Location = new Point(10, 9)
            };
            p.Controls.Add(tip);

            AddLabel(p, "本地", 44, 9);
            SetupNum(_numLocalG, 78, 6, 16);
            SetupNum(_numLocalA, 132, 6, 16);
            p.Controls.Add(_numLocalG);
            p.Controls.Add(_numLocalA);

            AddLabel(p, "目标", 188, 9);
            SetupNum(_numTargetG, 222, 6, 16);
            SetupNum(_numTargetA, 276, 6, 16);
            p.Controls.Add(_numTargetG);
            p.Controls.Add(_numTargetA);

            AddLabel(p, "CH", 336, 9);
            SetupNum(_numCh, 360, 6, 0);
            _numCh.Maximum = 80;
            p.Controls.Add(_numCh);

            AddLabel(p, "空速", 416, 9);
            StyleCombo(_cmbAir);
            _cmbAir.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbAir.Items.AddRange(new object[] { "1.2k", "2.4k", "4.8k", "9.6k", "19.2k", "38.4k", "50k", "62.5k" });
            _cmbAir.SelectedIndex = 7;
            _cmbAir.SetBounds(448, 6, 68, 24);
            p.Controls.Add(_cmbAir);

            StyleBtn(_btnFill, "填16/16", ColMuted, false);
            _btnFill.SetBounds(524, 4, 64, 26);
            _btnFill.Click += (s, e) => FillMatchDevice();
            p.Controls.Add(_btnFill);

            StyleBtn(_btnCfg, "写A39配置", ColAccent, true);
            _btnCfg.SetBounds(596, 4, 82, 26);
            _btnCfg.Click += BtnCfg_Click;
            p.Controls.Add(_btnCfg);

            Label note = new Label
            {
                Text = "配置时 M0=M1=GND@9600；测连前改回透传(M1接地)",
                ForeColor = ColMuted,
                Font = new Font("Microsoft YaHei UI", 8f),
                AutoSize = true,
                Location = new Point(686, 9)
            };
            p.Controls.Add(note);
            return p;
        }

        private Panel BuildDashboard()
        {
            _dashPanel.Dock = DockStyle.Fill;
            _dashPanel.BackColor = ColBg;
            _dashPanel.Padding = new Padding(0);

            string[] ids = { "raw", "conc", "peak", "temp", "bat", "warn" };
            string[] titles = { "原始浓度", "显示浓度", "峰值", "温度", "电池", "告警" };
            string[] units = { "ppm", "ppm", "ppm", "℃", "%", "" };
            for (int i = 0; i < ids.Length; i++)
            {
                Panel card = CreateValueCard(ids[i], titles[i], units[i], 0, 0, 168);
                card.Tag = i;
                _dashPanel.Controls.Add(card);
            }
            _dashPanel.Resize += (s, e) => LayoutDashCards();
            LayoutDashCards();
            return _dashPanel;
        }

        private void LayoutDashCards()
        {
            int n = _dashPanel.Controls.Count;
            if (n <= 0)
            {
                return;
            }
            int gap = 8;
            int w = Math.Max(120, (_dashPanel.ClientSize.Width - gap * (n - 1)) / n);
            int h = Math.Max(84, _dashPanel.ClientSize.Height - 4);
            for (int i = 0; i < n; i++)
            {
                Control c = _dashPanel.Controls[i];
                c.SetBounds(i * (w + gap), 0, w, h);
            }
        }

        private Panel CreateValueCard(string id, string title, string unit, int x, int y, int w)
        {
            Panel card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, 96),
                BackColor = ColCard
            };
            card.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(ColBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
                using (SolidBrush b = new SolidBrush(ColAccent))
                {
                    e.Graphics.FillRectangle(b, 0, 0, 4, card.Height);
                }
            };

            Label t = new Label
            {
                Text = title,
                ForeColor = ColMuted,
                Font = new Font("Microsoft YaHei UI", 8f),
                AutoSize = true,
                Location = new Point(12, 6)
            };
            Label v = new Label
            {
                Text = "--",
                ForeColor = ColText,
                Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(10, 24)
            };
            Label u = new Label
            {
                Text = unit,
                ForeColor = ColMuted,
                Font = new Font("Microsoft YaHei UI", 8f),
                AutoSize = true,
                Location = new Point(12, 58)
            };
            card.Controls.Add(t);
            card.Controls.Add(v);
            card.Controls.Add(u);
            _valLabels[id] = v;
            _unitLabels[id] = u;
            return card;
        }

        private Panel BuildControlBar()
        {
            Panel p = MakeCard();

            StyleBtn(_btnPoll, "立即读取", ColAccent, true);
            _btnPoll.SetBounds(10, 7, 76, 28);
            _btnPoll.Click += async (s, e) => await PollAsync(true);
            p.Controls.Add(_btnPoll);

            _chkAuto.Text = "自动";
            _chkAuto.ForeColor = ColText;
            _chkAuto.AutoSize = true;
            _chkAuto.Location = new Point(94, 11);
            _chkAuto.CheckedChanged += (s, e) => SyncTimers();
            p.Controls.Add(_chkAuto);

            AddLabel(p, "周期", 140, 11);
            StyleCombo(_cmbInterval);
            _cmbInterval.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbInterval.Items.AddRange(new object[] { "200ms", "500ms", "1秒", "2秒", "3秒", "5秒" });
            _cmbInterval.SelectedIndex = 2;
            _cmbInterval.SetBounds(172, 7, 64, 24);
            _cmbInterval.SelectedIndexChanged += (s, e) =>
            {
                int[] ms = { 200, 500, 1000, 2000, 3000, 5000 };
                if (_cmbInterval.SelectedIndex >= 0)
                {
                    _timer.Interval = ms[_cmbInterval.SelectedIndex];
                }
            };
            p.Controls.Add(_cmbInterval);

            StyleBtn(_btnMeasOn, "开始测量", ColOk, true);
            _btnMeasOn.SetBounds(244, 7, 76, 28);
            _btnMeasOn.Click += async (s, e) => await RunCmdThenPoll(() => _client.CmdMeas(true));
            p.Controls.Add(_btnMeasOn);

            StyleBtn(_btnMeasOff, "停止测量", ColMuted, false);
            _btnMeasOff.SetBounds(328, 7, 76, 28);
            _btnMeasOff.Click += async (s, e) => await RunCmdThenPoll(() => _client.CmdMeas(false));
            p.Controls.Add(_btnMeasOff);

            StyleBtn(_btnZero, "校零", ColAccentDark, true);
            _btnZero.SetBounds(412, 7, 56, 28);
            _btnZero.Click += async (s, e) => await RunCmdThenPoll(() => _client.CmdZero());
            p.Controls.Add(_btnZero);

            StyleBtn(_btnClrPeak, "清峰值", ColMuted, false);
            _btnClrPeak.SetBounds(476, 7, 64, 28);
            _btnClrPeak.Click += async (s, e) => await RunCmdThenPoll(() => _client.CmdClearPeak());
            p.Controls.Add(_btnClrPeak);

            StyleBtn(_btnR50, "量程50", ColMuted, false);
            _btnR50.SetBounds(548, 7, 64, 28);
            _btnR50.Click += async (s, e) => await RunCmdThenPoll(() => _client.CmdRange(false));
            p.Controls.Add(_btnR50);

            StyleBtn(_btnR1000, "量程1000", ColMuted, false);
            _btnR1000.SetBounds(620, 7, 72, 28);
            _btnR1000.Click += async (s, e) => await RunCmdThenPoll(() => _client.CmdRange(true));
            p.Controls.Add(_btnR1000);

            return p;
        }

        private Panel BuildOptBar()
        {
            Panel p = MakeCard();

            _chkFast.Text = "原始快读";
            _chkFast.AutoSize = true;
            _chkFast.ForeColor = ColText;
            _chkFast.Location = new Point(10, 9);
            _chkFast.Checked = true;
            p.Controls.Add(_chkFast);

            _chkUp.Text = "主动上报";
            _chkUp.AutoSize = true;
            _chkUp.ForeColor = ColText;
            _chkUp.Location = new Point(100, 9);
            _chkUp.CheckedChanged += async (s, e) => await ApplyUplinkMode();
            p.Controls.Add(_chkUp);

            AddLabel(p, "上报周期", 180, 10);
            StyleCombo(_cmbUpMs);
            _cmbUpMs.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbUpMs.Items.AddRange(new object[] { "200ms", "500ms", "1秒", "2秒" });
            _cmbUpMs.SelectedIndex = 1;
            _cmbUpMs.SetBounds(232, 6, 64, 24);
            _cmbUpMs.SelectedIndexChanged += async (s, e) =>
            {
                if (_chkUp.Checked && _client.IsConnected)
                {
                    await ApplyUplinkMode();
                }
            };
            p.Controls.Add(_cmbUpMs);

            AddLabel(p, "告警ppm", 308, 10);
            _numAlarm.Minimum = 0;
            _numAlarm.Maximum = 10000;
            _numAlarm.DecimalPlaces = 1;
            _numAlarm.Increment = 0.5M;
            _numAlarm.Value = 10;
            _numAlarm.SetBounds(360, 6, 64, 24);
            p.Controls.Add(_numAlarm);

            StyleBtn(_btnCsv, "导出CSV", ColMuted, false);
            _btnCsv.SetBounds(432, 4, 72, 26);
            _btnCsv.Click += (s, e) => ExportCsv();
            p.Controls.Add(_btnCsv);

            StyleBtn(_btnSave, "保存设置", ColAccent, true);
            _btnSave.SetBounds(512, 4, 72, 26);
            _btnSave.Click += (s, e) => { SaveSettings(); OnLog("设置已保存"); };
            p.Controls.Add(_btnSave);

            _chkBeep.Text = "超限提示音";
            _chkBeep.AutoSize = true;
            _chkBeep.ForeColor = ColText;
            _chkBeep.Location = new Point(592, 9);
            _chkBeep.Checked = true;
            p.Controls.Add(_chkBeep);

            return p;
        }

        private Panel BuildChartBlock()
        {
            Panel wrap = new Panel { Dock = DockStyle.Fill, BackColor = ColBg };

            TableLayoutPanel split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = ColBg,
                Margin = new Padding(0)
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            wrap.Controls.Add(split);

            Panel left = MakeCard();
            left.Dock = DockStyle.Fill;
            left.Padding = new Padding(4);
            _virtScreen.Dock = DockStyle.Fill;
            left.Controls.Add(_virtScreen);
            split.Controls.Add(left, 0, 0);

            Panel card = MakeCard();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(8);

            Label tip = new Label
            {
                Text = "曲线通道",
                ForeColor = ColMuted,
                Font = new Font("Microsoft YaHei UI", 8f),
                AutoSize = true,
                Location = new Point(8, 6)
            };
            card.Controls.Add(tip);

            _chartToggles.Dock = DockStyle.Top;
            _chartToggles.Height = 28;
            _chartToggles.WrapContents = true;
            _chartToggles.AutoScroll = false;
            _chartToggles.Padding = new Padding(64, 2, 4, 2);
            card.Controls.Add(_chartToggles);
            card.Controls.SetChildIndex(_chartToggles, 0);

            _chart.Dock = DockStyle.Fill;
            _chart.MinimumSize = new Size(0, 80);
            InitChart();
            BuildChartToggles();
            card.Controls.Add(_chart);

            split.Controls.Add(card, 1, 0);
            return wrap;
        }

        private void ClearChartData()
        {
            foreach (KeyValuePair<string, Series> kv in _series)
            {
                kv.Value.Points.Clear();
            }
            _chart.ResetAutoValues();
            _dgvStats.Rows.Clear();
        }

        private void BuildChartToggles()
        {
            _chartToggles.Controls.Clear();
            _chkChart.Clear();

            // 清理按钮放在最前面
            Button btnClear = new Button
            {
                Text = "清理",
                Font = new Font("Microsoft YaHei UI", 8f),
                ForeColor = ColMuted,
                BackColor = Color.FromArgb(240, 242, 245),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(44, 20),
                Margin = new Padding(4, 2, 8, 2)
            };
            btnClear.FlatAppearance.BorderColor = ColBorder;
            btnClear.Click += (s, e) => ClearChartData();
            _chartToggles.Controls.Add(btnClear);

            foreach (t_HostChannel ch in _channels)
            {
                CheckBox c = new CheckBox
                {
                    Text = ch.Name,
                    Checked = ch.ChartDefault,
                    AutoSize = true,
                    ForeColor = ColText,
                    Margin = new Padding(4, 2, 8, 2)
                };
                string id = ch.Id;
                c.CheckedChanged += (s, e) => EnsureSeries(id, c.Checked);
                _chartToggles.Controls.Add(c);
                _chkChart[ch.Id] = c;
                if (ch.ChartDefault)
                {
                    EnsureSeries(ch.Id, true);
                }
            }
        }

        private Panel BuildLog()
        {
            Panel p = MakeCard();
            p.Padding = new Padding(8);

            // 顶部标签行
            Label tLog = new Label
            {
                Text = "通信日志",
                ForeColor = ColMuted,
                AutoSize = true,
                Location = new Point(8, 4)
            };
            p.Controls.Add(tLog);

            Label tRaw = new Label
            {
                Text = "原始报文",
                ForeColor = ColMuted,
                AutoSize = true,
                Location = new Point(120, 4)
            };
            p.Controls.Add(tRaw);

            Label tStats = new Label
            {
                Text = "通道统计",
                ForeColor = ColMuted,
                AutoSize = true,
                Location = new Point(8, 4)
            };
            p.Controls.Add(tStats);

            Label tAlm = new Label
            {
                Text = "告警记录",
                ForeColor = ColMuted,
                AutoSize = true,
                Location = new Point(8, 4)
            };
            p.Controls.Add(tAlm);

            StyleBtn(_btnAlarmCsv, "导出", ColMuted, false);
            _btnAlarmCsv.Size = new Size(44, 20);
            _btnAlarmCsv.Click += (s, e) => ExportAlarms();
            p.Controls.Add(_btnAlarmCsv);

            // 左侧：通信日志
            _txtLog.Multiline = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.ReadOnly = true;
            _txtLog.BorderStyle = BorderStyle.None;
            _txtLog.BackColor = Color.FromArgb(250, 251, 252);
            _txtLog.ForeColor = ColText;
            _txtLog.Font = new Font("Consolas", 8.5f);
            _txtLog.Location = new Point(8, 24);
            _txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            p.Controls.Add(_txtLog);

            // 中间：原始16进制报文
            _txtRaw.Multiline = true;
            _txtRaw.ScrollBars = ScrollBars.Vertical;
            _txtRaw.ReadOnly = true;
            _txtRaw.BorderStyle = BorderStyle.None;
            _txtRaw.BackColor = Color.FromArgb(250, 251, 252);
            _txtRaw.ForeColor = ColText;
            _txtRaw.Font = new Font("Consolas", 8.5f);
            _txtRaw.Location = new Point(8, 24);
            _txtRaw.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            p.Controls.Add(_txtRaw);

            // 右侧：通道统计表格
            _dgvStats.Dock = DockStyle.None;
            _dgvStats.AllowUserToAddRows = false;
            _dgvStats.AllowUserToDeleteRows = false;
            _dgvStats.ReadOnly = true;
            _dgvStats.RowHeadersVisible = false;
            _dgvStats.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvStats.BackgroundColor = Color.FromArgb(250, 251, 252);
            _dgvStats.BorderStyle = BorderStyle.None;
            _dgvStats.Font = new Font("Microsoft YaHei UI", 8f);
            _dgvStats.Location = new Point(8, 24);
            _dgvStats.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _dgvStats.Columns.Add("Channel", "通道");
            _dgvStats.Columns.Add("Mean", "均值");
            _dgvStats.Columns.Add("StdDev", "σ");
            _dgvStats.Columns.Add("CV", "CV%");
            _dgvStats.Columns.Add("Range", "极差");
            _dgvStats.Columns.Add("Count", "点数");
            p.Controls.Add(_dgvStats);

            _lstAlarm.BorderStyle = BorderStyle.None;
            _lstAlarm.BackColor = Color.FromArgb(250, 251, 252);
            _lstAlarm.ForeColor = ColText;
            _lstAlarm.Font = new Font("Consolas", 8f);
            _lstAlarm.Location = new Point(8, 24);
            _lstAlarm.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            p.Controls.Add(_lstAlarm);

            p.Resize += (s, e) =>
            {
                int w = p.ClientSize.Width - 16;
                int h = p.ClientSize.Height - 32;
                if ((w > 8) && (h > 8))
                {
                    int colW = w / 4;
                    _txtLog.Size = new Size(colW - 8, h);
                    _txtRaw.Size = new Size(colW - 8, h);
                    _txtRaw.Location = new Point(colW + 4, 24);
                    tRaw.Location = new Point(colW + 4, 4);
                    _dgvStats.Size = new Size(colW - 8, h);
                    _dgvStats.Location = new Point(colW * 2 + 8, 24);
                    tStats.Location = new Point(colW * 2 + 8, 4);
                    _lstAlarm.Size = new Size(colW - 8, h);
                    _lstAlarm.Location = new Point(colW * 3 + 8, 24);
                    tAlm.Location = new Point(colW * 3 + 8, 4);
                    _btnAlarmCsv.Location = new Point(colW * 3 + 72, 2);
                }
            };
            return p;
        }

        #endregion

        #region 样式辅助

        private static Panel MakeCard()
        {
            Panel p = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColCard,
                Margin = new Padding(0, 0, 0, 6)
            };
            p.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(ColBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private static void StyleBtn(Button b, string text, Color bg, bool solid)
        {
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = solid ? 0 : 1;
            b.FlatAppearance.BorderColor = ColBorder;
            b.BackColor = solid ? bg : ColCard;
            b.ForeColor = solid ? Color.White : ColText;
            b.Font = new Font("Microsoft YaHei UI", 8.5f);
            b.Cursor = Cursors.Hand;
        }

        private static void StyleCombo(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat;
            c.Font = new Font("Microsoft YaHei UI", 8.5f);
        }

        private static void AddLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = ColMuted,
                Font = new Font("Microsoft YaHei UI", 8f)
            });
        }

        private static void SetupNum(NumericUpDown n, int x, int y, int val)
        {
            n.Minimum = 0;
            n.Maximum = 255;
            n.Value = val;
            n.SetBounds(x, y, 48, 24);
            n.BorderStyle = BorderStyle.FixedSingle;
            n.Font = new Font("Microsoft YaHei UI", 8.5f);
        }

        private void InitChart()
        {
            _chart.ChartAreas.Clear();
            _chart.Series.Clear();
            _series.Clear();
            _chart.BackColor = ColCard;
            ChartArea area = new ChartArea("main");
            area.BackColor = ColCard;
            area.AxisX.MajorGrid.LineColor = Color.FromArgb(235, 238, 242);
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(235, 238, 242);
            area.AxisX.LabelStyle.Format = "HH:mm:ss";
            area.AxisY.Title = "物理量";
            area.AxisY.TitleForeColor = ColMuted;
            area.Position.X = 0;
            area.Position.Y = 8;
            area.Position.Width = 100;
            area.Position.Height = 90;
            ChartArea areaRaw = new ChartArea("raw");
            areaRaw.BackColor = ColCard;
            areaRaw.Visible = false;
            areaRaw.AxisY.Title = "原始";
            areaRaw.AxisY.TitleForeColor = ColMuted;
            areaRaw.AxisX.MajorGrid.LineColor = Color.FromArgb(235, 238, 242);
            areaRaw.AxisY.MajorGrid.LineColor = Color.FromArgb(235, 238, 242);
            _chart.ChartAreas.Add(area);
            _chart.ChartAreas.Add(areaRaw);
            _chart.Legends.Clear();
            _chart.Legends.Add(new Legend("leg")
            {
                Docking = Docking.Top,
                Font = new Font("Segoe UI", 8f),
                BackColor = ColCard
            });
        }

        private void EnsureSeries(string id, bool enabled)
        {
            t_HostChannel ch = _channels.FirstOrDefault(x => x.Id == id);
            Series s;
            if (ch == null)
            {
                return;
            }
            if (_series.TryGetValue(id, out s) && _chart.Series.Contains(s))
            {
                s.Enabled = enabled;
            }
            else
            {
                if (s != null)
                {
                    _series.Remove(id);
                }
                s = new Series(ch.Name)
                {
                    ChartType = SeriesChartType.FastLine,
                    BorderWidth = 2,
                    XValueType = ChartValueType.DateTime,
                    ChartArea = ch.IsRaw ? "raw" : "main",
                    Color = _palette[_series.Count % _palette.Length],
                    Enabled = enabled
                };
                _chart.Series.Add(s);
                _series[id] = s;
            }
            RefreshRawArea();
        }

        private void RefreshRawArea()
        {
            bool needRaw = false;
            foreach (KeyValuePair<string, Series> kv in _series)
            {
                if (kv.Value.Enabled && kv.Value.ChartArea == "raw")
                {
                    needRaw = true;
                    break;
                }
            }
            ChartArea main = _chart.ChartAreas["main"];
            ChartArea raw = _chart.ChartAreas["raw"];
            raw.Visible = needRaw;
            if (needRaw)
            {
                main.Position.X = 0;
                main.Position.Y = 8;
                main.Position.Width = 100;
                main.Position.Height = 45;
                raw.Position.X = 0;
                raw.Position.Y = 55;
                raw.Position.Width = 100;
                raw.Position.Height = 42;
                raw.AlignWithChartArea = "main";
            }
            else
            {
                main.Position.X = 0;
                main.Position.Y = 8;
                main.Position.Width = 100;
                main.Position.Height = 90;
            }
        }

        private void UpdateLinkUi(bool connected)
        {
            if (connected)
            {
                _lblLink.Text = "● 已连接";
                _lblLink.ForeColor = ColOk;
                _btnConnect.Text = "断开";
                _btnConnect.BackColor = ColWarn;
            }
            else
            {
                _lblLink.Text = "○ 未连接";
                _lblLink.ForeColor = ColMuted;
                _btnConnect.Text = "连接";
                _btnConnect.BackColor = ColAccent;
                SyncTimers();
            }
        }

        #endregion

        #region 业务

        private void FillMatchDevice()
        {
            _numLocalG.Value = 16;
            _numLocalA.Value = 16;
            _numTargetG.Value = 16;
            _numTargetA.Value = 16;
            _numCh.Value = 0;
            _cmbAir.SelectedIndex = 7;
            OnLog("已填对称地址 16/16");
        }

        private void LoadPorts()
        {
            string cur = _cmbPort.SelectedItem as string;
            _cmbPort.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports);
            _cmbPort.Items.AddRange(ports);
            if (!string.IsNullOrEmpty(cur) && _cmbPort.Items.Contains(cur))
            {
                _cmbPort.SelectedItem = cur;
            }
            else if (_cmbPort.Items.Count > 0)
            {
                _cmbPort.SelectedIndex = 0;
            }
        }

        public bool Host_IsConnected
        {
            get { return _client.IsConnected; }
        }

        public bool Host_IsWantLink
        {
            get { return _wantLink; }
        }

        public string Host_LinkText
        {
            get { return LinkWatch.Lw_Text(_hostWatch); }
        }

        public string Host_PortName
        {
            get { return _heldPort; }
        }

        public void Host_Stop()
        {
            _wantLink = false;
            LinkWatch.Lw_Reset(_hostWatch);
            if (_client.IsConnected)
            {
                _chkUp.Checked = false;
                SyncTimers();
                try
                {
                    if (_virtScreen.IsLockChecked)
                    {
                        _client.CmdLock(false);
                    }
                }
                catch
                {
                }
                _virtScreen.SetLockChecked(false);
                _client.Disconnect();
            }
            ReleaseHeldPort();
            UpdateLinkUi(false);
            RefreshVirtStatus();
        }

        private void ReleaseHeldPort()
        {
            if ((_ports != null) && !string.IsNullOrEmpty(_heldPort))
            {
                _ports.Release(_heldPort, t_PortOwner.Host718);
            }
            _heldPort = string.Empty;
        }

        private void BtnConnect_Click(object sender, EventArgs e)
        {
            if (_client.IsConnected)
            {
                Host_Stop();
            }
            else
            {
                if (_cmbPort.SelectedItem == null)
                {
                    MessageBox.Show("请选择串口");
                    return;
                }
                string port = _cmbPort.SelectedItem.ToString();
                string reason;
                if ((_ports != null) && !_ports.TryAcquire(port, t_PortOwner.Host718, out reason))
                {
                    MessageBox.Show(reason, "串口占用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    OnLog(reason);
                    return;
                }
                int baud;
                if (!int.TryParse(_cmbBaud.Text, out baud))
                {
                    baud = 115200;
                }
                if (_client.Connect(port, baud))
                {
                    _heldPort = port;
                    _hostPort = port;
                    _hostBaud = baud;
                    _wantLink = true;
                    LinkWatch.Lw_NoteOk(_hostWatch);
                    UpdateLinkUi(true);
                    SyncTimers();
                    SaveSettings();
                    BeginInvoke(new Action(async () => await RefreshHostStatusAsync()));
                }
                else if (_ports != null)
                {
                    _ports.Release(port, t_PortOwner.Host718);
                }
            }
        }

        private void SyncTimers()
        {
            bool conn = _client.IsConnected;
            _timer.Enabled = conn && _chkAuto.Checked && !_chkUp.Checked;
            _upTimer.Enabled = conn && _chkUp.Checked;
        }

        private async Task ApplyUplinkMode()
        {
            if (!_client.IsConnected)
            {
                SyncTimers();
                return;
            }
            int[] ms = { 200, 500, 1000, 2000 };
            int period = ms[Math.Max(0, _cmbUpMs.SelectedIndex)];
            await RunCmd(() => _client.SetUplink(_chkUp.Checked, period));
            if (_chkUp.Checked)
            {
                _chkAuto.Checked = false;
                OnLog("主动上报已开，周期 " + period + "ms（自动轮询已关）");
            }
            SyncTimers();
        }

        private void RefreshHealth()
        {
            if (IsDisposed)
            {
                return;
            }
            t_HostLinkStat st = _client.Stat;
            string mode = !_client.IsConnected ? "未连接"
                : _chkUp.Checked ? "上报"
                : _chkAuto.Checked ? "轮询" : "空闲";
            double age = (_lastOk == DateTime.MinValue)
                ? -1
                : (DateTime.Now - _lastOk).TotalSeconds;
            Color c = ColMuted;
            string tag = "灰";
            if (_client.IsConnected)
            {
                if (age >= 0 && age < 3)
                {
                    c = ColOk;
                    tag = "绿";
                }
                else if (age >= 0 && age < 8)
                {
                    c = Color.FromArgb(180, 140, 40);
                    tag = "黄";
                }
                else if (st.FailCount > 0)
                {
                    c = ColWarn;
                    tag = "红";
                }
            }
            _lblHealth.ForeColor = c;
            string rec = LinkWatch.Lw_Text(_hostWatch);
            if (!string.IsNullOrEmpty(rec) && (_hostWatch.Phase != t_LinkPhase.Idle))
            {
                rec = " " + rec;
            }
            else
            {
                rec = "";
            }
            _lblHealth.Text = string.Format(CultureInfo.InvariantCulture,
                "链路{0} {1} OK:{2} Fail:{3}{4}",
                tag, mode, st.OkCount, st.FailCount, rec);
            TryKickHostReconnect();
        }

        private void TryKickHostReconnect()
        {
            switch ((_wantLink && !_client.IsConnected) ? 1 : 0)
            {
                case 1:
                    LinkWatch.Lw_MarkDropped(_hostWatch);
                    break;
                default:
                    break;
            }
            switch ((_wantLink && !_client.IsConnected && !_hostRetrying &&
                     LinkWatch.Lw_CanRetry(_hostWatch)) ? 1 : 0)
            {
                case 1:
                    _hostRetrying = true;
                    BeginInvoke(new Action(async () => await Rec_HostAsync()));
                    break;
                default:
                    break;
            }
        }

        private async Task Rec_HostAsync()
        {
            try
            {
                LinkWatch.Lw_BeginRetry(_hostWatch);
                OnLog("正在重连 " + _hostPort + " " + LinkWatch.Lw_Text(_hostWatch));
                LoadPorts();
                string reason;
                if ((_ports != null) && !_ports.TryAcquire(_hostPort, t_PortOwner.Host718, out reason))
                {
                    LinkWatch.Lw_NoteRetryFail(_hostWatch);
                    OnLog(reason);
                    return;
                }
                bool ok = false;
                await Task.Run(() => { ok = _client.Connect(_hostPort, _hostBaud); });
                switch (ok ? 1 : 0)
                {
                    case 1:
                        _heldPort = _hostPort;
                        LinkWatch.Lw_NoteRetryOk(_hostWatch);
                        UpdateLinkUi(true);
                        SyncTimers();
                        OnLog("718 已重连 " + _hostPort);
                        await RefreshHostStatusAsync();
                        break;
                    default:
                        if (_ports != null)
                        {
                            _ports.Release(_hostPort, t_PortOwner.Host718);
                        }
                        LinkWatch.Lw_NoteRetryFail(_hostWatch);
                        OnLog("718 重连失败 " + LinkWatch.Lw_Text(_hostWatch));
                        break;
                }
            }
            catch (Exception ex)
            {
                LinkWatch.Lw_NoteRetryFail(_hostWatch);
                OnLog("718 重连异常: " + ex.Message);
            }
            finally
            {
                _hostRetrying = false;
            }
        }

        private void SaveSettings()
        {
            if (_store == null)
            {
                return;
            }
            t_AppConfig cfg = _store.App_Load();
            if (cfg.Host == null)
            {
                cfg.Host = new t_HostCfg();
            }
            cfg.Host.Baud = _cmbBaud.Text;
            cfg.Host.IntervalIndex = _cmbInterval.SelectedIndex;
            cfg.Host.Fast = _chkFast.Checked;
            cfg.Host.UpMsIndex = _cmbUpMs.SelectedIndex;
            cfg.Host.Alarm = _numAlarm.Value;
            cfg.Host.LocalG = _numLocalG.Value;
            cfg.Host.LocalA = _numLocalA.Value;
            cfg.Host.TargetG = _numTargetG.Value;
            cfg.Host.TargetA = _numTargetA.Value;
            cfg.Host.Channel = _numCh.Value;
            cfg.Host.AirIndex = _cmbAir.SelectedIndex;
            _store.App_Save(cfg);
        }

        private void LoadSettings()
        {
            t_HostCfg host = null;
            if (_store != null)
            {
                t_AppConfig cfg = _store.App_Load();
                host = cfg.Host;
            }
            if (host == null)
            {
                return;
            }
            if (_cmbBaud.Items.Contains(host.Baud))
            {
                _cmbBaud.SelectedItem = host.Baud;
            }
            if ((host.IntervalIndex >= 0) && (host.IntervalIndex < _cmbInterval.Items.Count))
            {
                _cmbInterval.SelectedIndex = host.IntervalIndex;
            }
            _chkFast.Checked = host.Fast;
            if ((host.UpMsIndex >= 0) && (host.UpMsIndex < _cmbUpMs.Items.Count))
            {
                _cmbUpMs.SelectedIndex = host.UpMsIndex;
            }
            _numAlarm.Value = Math.Min(_numAlarm.Maximum, Math.Max(_numAlarm.Minimum, host.Alarm));
            SetNum(_numLocalG, host.LocalG.ToString(CultureInfo.InvariantCulture));
            SetNum(_numLocalA, host.LocalA.ToString(CultureInfo.InvariantCulture));
            SetNum(_numTargetG, host.TargetG.ToString(CultureInfo.InvariantCulture));
            SetNum(_numTargetA, host.TargetA.ToString(CultureInfo.InvariantCulture));
            SetNum(_numCh, host.Channel.ToString(CultureInfo.InvariantCulture));
            if ((host.AirIndex >= 0) && (host.AirIndex < _cmbAir.Items.Count))
            {
                _cmbAir.SelectedIndex = host.AirIndex;
            }
        }

        private static void SetComboIndex(ComboBox c, string v)
        {
            int i;
            if (int.TryParse(v, out i) && i >= 0 && i < c.Items.Count)
            {
                c.SelectedIndex = i;
            }
        }

        private static void SetNum(NumericUpDown n, string v)
        {
            decimal d;
            if (decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
            {
                n.Value = Math.Min(n.Maximum, Math.Max(n.Minimum, d));
            }
        }

        private void ExportCsv()
        {
            if (_csvRows.Count == 0)
            {
                MessageBox.Show("暂无数据可导出");
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV|*.csv";
                dlg.FileName = "host_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
                if (dlg.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
                List<string> lines = new List<string>();
                lines.Add("time,raw,conc,peak,temp,bat,warn,alarm");
                lines.AddRange(_csvRows);
                File.WriteAllLines(dlg.FileName, lines, Encoding.UTF8);
                OnLog("已导出 " + _csvRows.Count + " 行 -> " + dlg.FileName);
            }
        }

        private void ExportAlarms()
        {
            if ((_alarms == null) || (_alarms.Alm_Count == 0))
            {
                MessageBox.Show("暂无告警记录");
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV|*.csv";
                dlg.FileName = "alarm_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
                if (dlg.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
                _alarms.Alm_ExportCsv(dlg.FileName);
                OnLog("已导出告警 " + _alarms.Alm_Count + " 条 -> " + dlg.FileName);
            }
        }

        private void OnAlarmRaised(t_AlarmEvt evt)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action<t_AlarmEvt>(OnAlarmRaised), evt);
                return;
            }
            string line = evt.Time.ToString("HH:mm:ss") + "  " + evt.Kind + "  " +
                          evt.Src + "  " + evt.Value.ToString("0.00") + ">=" + evt.Limit.ToString("0.0");
            _lstAlarm.Items.Add(line);
            while (_lstAlarm.Items.Count > AlarmLog.MaxEvt)
            {
                _lstAlarm.Items.RemoveAt(0);
            }
            _lstAlarm.TopIndex = Math.Max(0, _lstAlarm.Items.Count - 1);
        }

        private async void BtnCfg_Click(object sender, EventArgs e)
        {
            if (!_client.IsConnected)
            {
                MessageBox.Show("请先连接");
                return;
            }
            if (MessageBox.Show("确认 M0=M1=GND 且波特率9600？", "配置PC A39",
                    MessageBoxButtons.YesNo) != DialogResult.Yes)
            {
                return;
            }
            if (_cmbBaud.Text != "9600")
            {
                _cmbBaud.SelectedItem = "9600";
                _client.ChangeBaud(9600);
            }
            t_A39Cfg cfg = new t_A39Cfg
            {
                LocalGroup = (byte)_numLocalG.Value,
                LocalAddr = (byte)_numLocalA.Value,
                TargetGroup = (byte)_numTargetG.Value,
                TargetAddr = (byte)_numTargetA.Value,
                Channel = (byte)_numCh.Value,
                Power = 3,
                AirSpeed = (byte)_cmbAir.SelectedIndex
            };
            await RunCmd(() => _client.ConfigPcA39(cfg));
        }

        private async Task PollAsync(bool verbose)
        {
            if (!_client.IsConnected)
            {
                return;
            }
            if (_chkUp.Checked && !verbose)
            {
                return;
            }
            if (Interlocked.Exchange(ref _busy, 1) == 1)
            {
                return;
            }
            try
            {
                await DrainCmdQueue();
                _client.QuietLog = !verbose;
                Dictionary<string, double> map = null;
                bool fast = _chkFast.Checked;
                await Task.Run(() => { map = _client.PollChannels(_channels, fast); });
                if (map != null && map.Count > 0)
                {
                    ApplySamples(map, false);
                    LinkWatch.Lw_NoteOk(_hostWatch);
                    switch (_pipeOn ? 1 : 0)
                    {
                        case 1:
                            await RefreshPipeAsync();
                            break;
                        default:
                            break;
                    }
                    if (verbose)
                    {
                        OnLog(fast ? "快读成功" : "全量读取成功");
                    }
                }
                else
                {
                    if (verbose)
                    {
                        OnLog("读取无数据");
                    }
                }
            }
            catch (Exception ex)
            {
                OnLog("读取异常: " + ex.Message);
            }
            finally
            {
                _client.QuietLog = false;
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        private async Task DrainCmdQueue()
        {
            Func<bool> act;
            while (_cmdQ.TryDequeue(out act))
            {
                await Task.Run(() =>
                {
                    try { act(); }
                    catch (Exception ex) { OnLog("队列命令: " + ex.Message); }
                });
            }
        }

        private void ApplySamples(Dictionary<string, double> map, bool fromUp)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => ApplySamples(map, fromUp)));
                return;
            }
            DateTime t = DateTime.Now;
            _lastOk = t;
            _lastMap = new Dictionary<string, double>(map);
            SetDash("raw", map, "0.00");
            SetDash("conc", map, "0.00");
            SetDash("peak", map, "0.00");
            SetDash("temp", map, "0.0");
            SetDash("bat", map, "0");
            SetDash("warn", map, "0");

            double alarmSrc = map.ContainsKey("raw") ? map["raw"]
                : (map.ContainsKey("conc") ? map["conc"] : 0);
            bool over = map.ContainsKey("raw") || map.ContainsKey("conc");
            over = over && (alarmSrc >= (double)_numAlarm.Value);
            bool deviceWarn = map.ContainsKey("warn") && map["warn"] >= 0.5;
            string extra = (fromUp ? "UP" : "RD")
                + " raw=" + (map.ContainsKey("raw") ? map["raw"].ToString("0.00") : "-")
                + " conc=" + (map.ContainsKey("conc") ? map["conc"].ToString("0.00") : "-");
            if (_valLabels.ContainsKey("warn"))
            {
                if (over || deviceWarn)
                {
                    _valLabels["warn"].Text = over ? "超限" : "告警";
                    _valLabels["warn"].ForeColor = ColWarn;
                    if (over && !_alarmLatched)
                    {
                        _alarmLatched = true;
                        OnLog("浓度超限: " + alarmSrc.ToString("0.00") + " >= " + _numAlarm.Value);
                    }
                    if (_alarms != null)
                    {
                        _alarms.Alm_Feed("718", alarmSrc, (double)_numAlarm.Value, _chkBeep.Checked);
                    }
                }
                else
                {
                    _valLabels["warn"].Text = "正常";
                    _valLabels["warn"].ForeColor = ColOk;
                    _alarmLatched = false;
                    if (_alarms != null)
                    {
                        _alarms.Alm_Feed("718", alarmSrc, (double)_numAlarm.Value, false);
                    }
                }
            }

            string row = string.Format(CultureInfo.InvariantCulture,
                "{0:yyyy-MM-dd HH:mm:ss.fff},{1},{2},{3},{4},{5},{6},{7}",
                t,
                GetMap(map, "raw"), GetMap(map, "conc"), GetMap(map, "peak"),
                GetMap(map, "temp"), GetMap(map, "bat"), GetMap(map, "warn"),
                over ? 1 : 0);
            _csvRows.Add(row);
            if (_csvRows.Count > 20000)
            {
                _csvRows.RemoveRange(0, 5000);
            }
            switch (_sess != null ? 1 : 0)
            {
                case 1:
                    _sess.Log_Samp("718", "raw", alarmSrc,
                        map.ContainsKey("temp") ? map["temp"] : double.NaN,
                        extra);
                    break;
                default:
                    break;
            }

            foreach (KeyValuePair<string, double> kv in map)
            {
                if (_chkChart.ContainsKey(kv.Key) && _chkChart[kv.Key].Checked)
                {
                    EnsureSeries(kv.Key, true);
                    Series s = _series[kv.Key];
                    s.Points.AddXY(t, kv.Value);
                    while (s.Points.Count > MaxPoints)
                    {
                        s.Points.RemoveAt(0);
                    }
                }
            }

            UpdateChannelStats(map);
            RefreshVirtFromMap(map);
            switch (fromUp ? 1 : 0)
            {
                case 1:
                    switch ((_pipeOn && ((DateTime.Now - _lastPipe).TotalMilliseconds > 1500)) ? 1 : 0)
                    {
                        case 1:
                            BeginInvoke(new Action(async () => await RefreshPipeAsync()));
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        public string Host_Ctx()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("718设备通信：");
            sb.AppendLine("连接=" + (_client.IsConnected ? "是" : "否")
                + " 口=" + _hostPort + " 波特=" + _hostBaud
                + " 告警阈=" + _numAlarm.Value.ToString("0.0"));
            switch (_lastMap.Count > 0 ? 1 : 0)
            {
                case 1:
                    foreach (KeyValuePair<string, double> kv in _lastMap)
                    {
                        sb.AppendLine(kv.Key + "=" + kv.Value.ToString("0.00"));
                    }
                    break;
                default:
                    sb.AppendLine("尚无采样。");
                    break;
            }
            return sb.ToString();
        }

        public string Host_Act(t_AiAct a)
        {
            string msg;
            int kind;

            msg = "718不支持该动作";
            kind = HostActKind((a != null) ? a.Op : "");
            switch (kind)
            {
                case 1:
                    msg = HostActLocal(a);
                    break;
                case 2:
                    msg = HostActCmd(a);
                    break;
                default:
                    break;
            }
            return msg;
        }

        private static int HostActKind(string op)
        {
            int k;
            k = 0;
            switch (op)
            {
                case "h718_alarm":
                case "h718_pipe":
                    k = 1;
                    break;
                case "h718_goto":
                case "h718_lock":
                case "h718_meas":
                case "h718_zero":
                case "h718_peak":
                case "h718_clrpeak":
                case "h718_range":
                case "h718_mode":
                case "h718_bright":
                    k = 2;
                    break;
                default:
                    break;
            }
            return k;
        }

        private string HostActLocal(t_AiAct a)
        {
            string msg;
            decimal v;
            msg = a.Title;
            switch (a.Op)
            {
                case "h718_alarm":
                    v = (decimal)a.V;
                    switch (v < _numAlarm.Minimum ? 1 : 0)
                    {
                        case 1:
                            v = _numAlarm.Minimum;
                            break;
                        default:
                            break;
                    }
                    switch (v > _numAlarm.Maximum ? 1 : 0)
                    {
                        case 1:
                            v = _numAlarm.Maximum;
                            break;
                        default:
                            break;
                    }
                    _numAlarm.Value = v;
                    msg = "718告警阈=" + v.ToString("0.0");
                    break;
                case "h718_pipe":
                    Host_PipeAn(a.N != 0);
                    msg = "718链路分析=" + ((a.N != 0) ? "开" : "关");
                    break;
                default:
                    break;
            }
            return msg;
        }

        private string HostActCmd(t_AiAct a)
        {
            string msg;
            bool ok;
            msg = "718未连接";
            ok = false;
            switch (_client.IsConnected ? 1 : 0)
            {
                case 1:
                    ok = Task.Run(() => HostActDispatch(a)).GetAwaiter().GetResult();
                    msg = a.Title + (ok ? " 已ACK" : " 未ACK");
                    OnLog("[AI] " + msg);
                    switch (_sess != null ? 1 : 0)
                    {
                        case 1:
                            _sess.Log_Op("AI-718", msg, "718设备通信");
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return msg;
        }

        private bool HostActDispatch(t_AiAct a)
        {
            bool ok;
            ok = false;
            switch (a.Op)
            {
                case "h718_goto":
                    ok = _client.CmdGoto(a.N);
                    break;
                case "h718_lock":
                    ok = _client.CmdLock(a.N != 0);
                    break;
                case "h718_meas":
                    ok = _client.CmdMeas(a.N != 0);
                    break;
                case "h718_zero":
                    ok = _client.CmdZero();
                    break;
                case "h718_peak":
                    ok = _client.CmdPeak(a.N != 0);
                    break;
                case "h718_clrpeak":
                    ok = _client.CmdClearPeak();
                    break;
                case "h718_range":
                    ok = _client.CmdRange((a.N == 1000) || (a.N == 1));
                    break;
                case "h718_mode":
                    ok = _client.CmdMode(a.N);
                    break;
                case "h718_bright":
                    ok = _client.CmdBright(a.N);
                    break;
                default:
                    break;
            }
            return ok;
        }

        public void Host_PipeAn(bool on)
        {
            _pipeOn = on;
            _pipeMiss = 0;
            _pipeNext = DateTime.MinValue;
            switch (on ? 1 : 0)
            {
                case 1:
                    OnLog("开始分析数据链路（H1|RD|P 完整数组）");
                    switch (_sess != null ? 1 : 0)
                    {
                        case 1:
                            _sess.Log_Op("链路", "开始分析 H1|RD|P", "718设备通信");
                            break;
                        default:
                            break;
                    }
                    switch (IsHandleCreated ? 1 : 0)
                    {
                        case 1:
                            BeginInvoke(new Action(async () => await RefreshPipeAsync()));
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    OnLog("停止分析数据链路，恢复快读/上报小包");
                    switch (_sess != null ? 1 : 0)
                    {
                        case 1:
                            _sess.Log_Op("链路", "停止分析", "718设备通信");
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private async Task RefreshPipeAsync()
        {
            t_PipeSnap snap = null;
            switch ((_pipeOn && _client.IsConnected) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    switch ((DateTime.Now < _pipeNext) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            await Task.Run(() =>
                            {
                                bool old = _client.QuietLog;
                                _client.QuietLog = true;
                                try { snap = _client.ReadPipe(); }
                                finally { _client.QuietLog = old; }
                            });
                            _lastPipe = DateTime.Now;
                            switch ((_pipeOn && (snap != null) && snap.Ok) ? 1 : 0)
                            {
                                case 1:
                                    _pipeMiss = 0;
                                    _pipeNext = DateTime.MinValue;
                                    if (PipeReady != null)
                                    {
                                        PipeReady(snap);
                                    }
                                    break;
                                default:
                                    _pipeMiss++;
                                    switch (_pipeMiss >= 2 ? 1 : 0)
                                    {
                                        case 1:
                                            _pipeNext = DateTime.Now.AddSeconds(4);
                                            if (PipeHint != null)
                                            {
                                                PipeHint(PipeFailHint(snap));
                                            }
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
            }
        }

        private static string PipeFailHint(t_PipeSnap snap)
        {
            string raw;
            string hint;
            int kind;

            raw = "";
            switch ((snap != null) && !string.IsNullOrEmpty(snap.Raw) ? 1 : 0)
            {
                case 1:
                    raw = snap.Raw;
                    break;
                default:
                    break;
            }
            kind = 0;
            switch (raw.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
            {
                case 1:
                    kind = 1;
                    break;
                default:
                    break;
            }
            switch (kind)
            {
                case 1:
                    hint = "串口先收到主动上报 H1|UP，把链路快照挤掉了。请保持连接，新版本会等到 H1|OK|P。最近: " + raw;
                    break;
                default:
                    hint = "设备未应答 H1|RD|P。请用 Keil 烧录含该命令的固件。最近: " +
                           (raw.Length > 0 ? raw : "(空)");
                    break;
            }
            return hint;
        }

        private void RefreshVirtFromMap(Dictionary<string, double> map)
        {
            double conc = map.ContainsKey("conc") ? map["conc"]
                : (map.ContainsKey("raw") ? map["raw"] : 0);
            double peak = map.ContainsKey("peak") ? map["peak"] : 0;
            double temp = map.ContainsKey("temp") ? map["temp"] : 0;
            double bat = map.ContainsKey("bat") ? map["bat"] : 0;
            bool warn = map.ContainsKey("warn") && map["warn"] >= 0.5;
            if (map.ContainsKey("meas"))
            {
                _measOn = map["meas"] >= 0.5;
            }
            _virtScreen.ApplySample(conc, peak, temp, bat, warn);
            RefreshVirtStatus();
        }

        private void RefreshVirtStatus()
        {
            _virtScreen.ApplyStatus(_uiScr, _measOn, _range1000, _virtScreen.IsLockChecked);
        }

        private async Task RefreshHostStatusAsync()
        {
            if (!_client.IsConnected)
            {
                return;
            }
            t_HostUiStatus st = null;
            await Task.Run(() =>
            {
                try { st = _client.ReadStatus(); }
                catch (Exception ex) { OnLog("ST: " + ex.Message); }
            });
            if ((st != null) && st.Supported)
            {
                _uiScr = st.Scr;
                _measOn = st.MeasOn;
                _range1000 = st.Range1000;
                _virtScreen.SetLockChecked(st.Lock);
                _virtScreen.ApplyStatus(st.Scr, st.MeasOn, st.Range1000, st.Lock);
                if (st.Bat > 0 || st.Warn)
                {
                    _virtScreen.ApplySample(
                        _valLabels.ContainsKey("conc") ? ParseLbl(_valLabels["conc"].Text) : 0,
                        _valLabels.ContainsKey("peak") ? ParseLbl(_valLabels["peak"].Text) : 0,
                        _valLabels.ContainsKey("temp") ? ParseLbl(_valLabels["temp"].Text) : 0,
                        st.Bat,
                        st.Warn);
                }
            }
        }

        private static double ParseLbl(string text)
        {
            double v = 0;
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private void UpdateChannelStats(Dictionary<string, double> map)
        {
            _dgvStats.Rows.Clear();
            foreach (KeyValuePair<string, double> kv in map)
            {
                string id = kv.Key;
                List<double> window = GetSeriesWindow(id, MaxPoints);
                if (window.Count == 0)
                {
                    continue;
                }
                double mean = window.Average();
                double min = window.Min();
                double max = window.Max();
                double range = max - min;
                double stdDev = 0;
                if (window.Count > 1)
                {
                    double sumSq = window.Sum(v => (v - mean) * (v - mean));
                    stdDev = Math.Sqrt(sumSq / (window.Count - 1));
                }
                double cv = mean != 0 ? (stdDev / Math.Abs(mean)) * 100 : 0;
                _dgvStats.Rows.Add(id, mean.ToString("0.00"), stdDev.ToString("0.00"), cv.ToString("0.0"), range.ToString("0.00"), window.Count);
            }
        }

        private List<double> GetSeriesWindow(string id, int maxPoints)
        {
            List<double> list = new List<double>();
            if (_series.ContainsKey(id))
            {
                Series s = _series[id];
                int count = Math.Min(s.Points.Count, maxPoints);
                for (int i = s.Points.Count - count; i < s.Points.Count; i++)
                {
                    list.Add(s.Points[i].YValues[0]);
                }
            }
            return list;
        }

        private static string GetMap(Dictionary<string, double> map, string id)
        {
            return map.ContainsKey(id)
                ? map[id].ToString(CultureInfo.InvariantCulture)
                : "";
        }

        private void SetDash(string id, Dictionary<string, double> map, string fmt)
        {
            if (!_valLabels.ContainsKey(id) || !map.ContainsKey(id))
            {
                return;
            }
            if (id == "meas" || id == "warn")
            {
                return;
            }
            _valLabels[id].Text = map[id].ToString(fmt);
            _valLabels[id].ForeColor = ColText;
        }

        private async Task<bool> RunCmd(Func<bool> action)
        {
            bool ok = false;
            if (!_client.IsConnected)
            {
                MessageBox.Show("请先连接");
                return false;
            }
            if (Interlocked.Exchange(ref _busy, 1) == 1)
            {
                _cmdQ.Enqueue(action);
                OnLog("忙，命令已入队");
                return false;
            }
            try
            {
                await Task.Run(() =>
                {
                    try { ok = action(); }
                    catch (Exception ex) { OnLog("错误: " + ex.Message); }
                });
                if (!ok)
                {
                    OnLog("命令未确认ACK");
                }
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
            return ok;
        }

        private async Task<bool> RunCmdThenPoll(Func<bool> action)
        {
            bool ok = false;
            ok = await RunCmd(action);
            switch (ok ? 1 : 0)
            {
                case 1:
                    await Task.Delay(400);
                    if (!_chkUp.Checked)
                    {
                        await PollAsync(true);
                    }
                    await RefreshHostStatusAsync();
                    break;
                default:
                    break;
            }
            return ok;
        }

        private void OnLog(string msg)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnLog(msg)));
                return;
            }
            /* 自动轮询时压制冗长过程日志 */
            if (_chkAuto.Checked &&
                (msg.StartsWith("[Rx..]") || msg.StartsWith("[Tx] H1|RD") || msg.StartsWith("H1重试")))
            {
                return;
            }
            _txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine);
            if (_txtLog.Lines.Length > 400)
            {
                string[] lines = _txtLog.Lines;
                _txtLog.Lines = lines.Skip(lines.Length - 300).ToArray();
            }
            if (_appLog != null)
            {
                _appLog("[设备Host] " + msg);
            }
        }

        private void OnRaw(string rawHex)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnRaw(rawHex)));
                return;
            }
            _txtRaw.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + rawHex + Environment.NewLine);
            if (_txtRaw.Lines.Length > 400)
            {
                string[] lines = _txtRaw.Lines;
                _txtRaw.Lines = lines.Skip(lines.Length - 300).ToArray();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_alarms != null)
                {
                    _alarms.Raised -= OnAlarmRaised;
                }
                Host_Stop();
                _timer.Stop();
                _upTimer.Stop();
                _healthTimer.Stop();
                _timer.Dispose();
                _upTimer.Dispose();
                _healthTimer.Dispose();
                _client.Dispose();
            }
            base.Dispose(disposing);
        }

        #endregion
    }
}
