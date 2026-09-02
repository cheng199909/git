using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using ModbusASCIIClient.Controls;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace ModbusASCIIClient
{
    public sealed class t_AiState
    {
        public List<t_AiAct> Acts = new List<t_AiAct>();
        public List<t_AiTurn> Hist = new List<t_AiTurn>();
        public string Mark = "";
        public DateTime MarkAt;
        public DateTime AlmAt;
        public string LastQ = "";
        public string LastCtx = "";
        public string LastA = "";
        public string LastDo = "";
        public string LastTab = "";
        public bool Busy;
    }

    public partial class MainForm : Form
    {
        #region ==================== 全局状态与服务 ====================

        private readonly t_AppState _state = new t_AppState();
        private ConfigStore _configStore;
        private RateLimitedLog _rateLog;
        private FilterPipeline _filterPipe;
        private ChartPresenter _chartPres;
        private MonitorService _monitorSvc;
        private SensorManager _sensorMgr;
        private MultiSensorPanel _multiPanel;
        private MultiSensorWorkspace _multiWs;
        private DeviceHostPanel _deviceHostPanel;
        private TabPage _tabPageDeviceHost;
        private TabPage _tabPagePipe;
        private TabPage _tabPageAi;
        private PipeView _pipeView;
        private AiAskPanel _aiAsk;
        private readonly t_AiState _ai = new t_AiState();
        private PortGuard _portGuard;
        private AlarmLog _alarmLog;
        private SessionLog _sessLog;
        private Label _lblAppStatus;
        private string _singleHeldPort = string.Empty;
        private bool _wantSingle;
        private readonly t_LinkWatch _singleWatch = new t_LinkWatch();
        private string _savedPort = string.Empty;
        private int _savedBaud = 115200;
        private Parity _savedParity = Parity.None;
        private int _savedDataBits = 8;
        private StopBits _savedStopBits = StopBits.One;
        private int _savedSlaveId = 17;
        private t_AppConfig _appCfg;
        private System.Windows.Forms.Timer _uiTimer;
        private int _mainChartSynced;
        private int _filterChartSynced;
        private volatile bool _uiDirty;
        private int _multiAnalyticsTick;

        private Series _simFilterSeries;
        private bool _simulateFilterEnabled;
        private MedianExponentialFilter _simFilter;

        private List<SensorConfig> _sensors => _state.Sensors;
        private CheckBox _chkMultiMode;
        private bool _isMultiMode;

        private ModbusASCIIProtocol _modbusProtocol;
        private List<double> _concentrationData = new List<double>();
        private List<double> _temperatureData = new List<double>();
        private List<DateTime> _timeStamps = new List<DateTime>();
        private int _maxDataPoints = ModbusRegisterMap.DefaultMaxPoints;
        private readonly object _dataLock = new object();

        private Series _temperatureSeries;
        private Annotation _statisticsAnnotation;
        private bool _showTemperature;
        private bool _showStatistics;
        private bool _highlightAbnormalPoints;
        private double _abnormalThreshold = 50.0;

        private List<double> _rawData = new List<double>();
        private List<double> _filteredData1 = new List<double>();
        private List<double> _filteredData2 = new List<double>();
        private List<double> _filteredData3 = new List<double>();
        private List<DateTime> _filterTimeStamps = new List<DateTime>();
        private const int MAX_FILTER_POINTS = ModbusRegisterMap.DefaultMaxPoints;

        private List<double> _simFilteredData = new List<double>();
        private MedianExponentialFilter _medianExpFilter;
        private KalmanFilter _kalmanFilter;
        private MedianKalmanFilter _medianKalmanFilter;

        private Series _medianExpSeries;
        private Series _kalmanSeries;
        private Series _medianKalmanSeries;
        private bool _enableTempCorrection;
        private double _refTemperature = 25.0;
        private double _tempCoefficient = -0.3;
        private double _lastTemperature = 25.0;
        private List<double> _correctedConcentrationData = new List<double>();
        private Series _correctedConcSeries;

        private TextBox txtCorrectedConcentration;

        [DllImport("user32.dll")]
        private static extern int GetScrollPos(IntPtr hWnd, int nBar);

        [DllImport("user32.dll")]
        private static extern int SetScrollPos(IntPtr hWnd, int nBar, int nPos, bool bRedraw);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern bool GetScrollInfo(IntPtr hwnd, int fnBar, ref SCROLLINFO lpsi);

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private const int WM_SETREDRAW = 0x000B;
        private const int SB_VERT = 1;
        private const int WM_VSCROLL = 0x115;
        private const int SB_THUMBPOSITION = 4;
        private const int SIF_ALL = 0x17;

        private struct SCROLLINFO
        {
            public uint cbSize;
            public uint fMask;
            public int nMin;
            public int nMax;
            public uint nPage;
            public int nPos;
            public int nTrackPos;
        }

        private List<LineAnnotation> _avgLineAnnotations = new List<LineAnnotation>();
        private List<TextAnnotation> _avgTextAnnotations = new List<TextAnnotation>();
        private int _avgLineColorIndex = 0;
        private readonly Color[] _avgLineColors = new Color[]
        {
            Color.Red, Color.Blue, Color.Green, Color.Purple, Color.Orange,
            Color.Magenta, Color.Teal, Color.Brown
        };

        private VerticalLineAnnotation _markerLine1;
        private VerticalLineAnnotation _markerLine2;
        private double? _clickPoint1 = null;
        private Series _verticalMarkerSeries;
        private Series _rangeAvgSeries;
        private int _rangeColorIndex = 0;
        private List<Color> _rangeColors = new List<Color>();
        private CustomRegChannel[] _customRegChannels;
        private List<TextAnnotation> _peakToPeakAnnotations = new List<TextAnnotation>();
        private bool _avgLinesVisible = true;

        #endregion

        #region ==================== 构造与设计器安全初始化 ====================

        public MainForm()
        {
            InitializeComponent();
            // 先创建/排布（含原动态控件），再套样式，设计期也可预览
            ApplyControlLayout();
            ApplySharedControlStyles();

            if (IsDesignTime())
            {
                return;
            }

            InitRuntime();
        }

        private static bool IsDesignTime()
        {
            bool result = false;
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                result = true;
            }
            return result;
        }

        private void InitRuntime()
        {
            InitServices();
            InitializeChart();
            LayoutChartPage();
            InitializeFilterChart();
            InitializeProtocol();
            InitializeFilters();
            LoadFilterParameters();
            LoadPorts();
            InitializeDefaultValues();
            WireMultiSensorEvents();
            LoadSensorsConfiguration();
            InitDeviceHostTab();
            BuildAppStatusBar();
            LoadAppConfig();
            tabControl1.SelectedIndexChanged += (s, e) =>
            {
                RememberAiTab();
                RefreshAppStatus();
            };

            _state.CustomChannels[0] = new CustomRegChannel { AddressBox = textBoxA1, ValueBox = textBoxB1, CurveColor = Color.DarkCyan, ShowCurveCheckBox = checkBoxCurve1 };
            _state.CustomChannels[1] = new CustomRegChannel { AddressBox = textBoxA2, ValueBox = textBoxB2, CurveColor = Color.DarkOrange, ShowCurveCheckBox = checkBoxCurve2 };
            _state.CustomChannels[2] = new CustomRegChannel { AddressBox = textBoxA3, ValueBox = textBoxB3, CurveColor = Color.DarkMagenta, ShowCurveCheckBox = checkBoxCurve3 };
            _state.CustomChannels[3] = new CustomRegChannel { AddressBox = textBoxA4, ValueBox = textBoxB4, CurveColor = Color.DarkGreen, ShowCurveCheckBox = checkBoxCurve4 };
            _customRegChannels = _state.CustomChannels;

            checkBoxCurve1.CheckedChanged += CustomCurveCheckBox_CheckedChanged;
            checkBoxCurve2.CheckedChanged += CustomCurveCheckBox_CheckedChanged;
            checkBoxCurve3.CheckedChanged += CustomCurveCheckBox_CheckedChanged;
            checkBoxCurve4.CheckedChanged += CustomCurveCheckBox_CheckedChanged;

            // 样式已在 Form1.Designer.cs 的 ApplySharedControlStyles 中设置，方便设计器后期修改
            StartUiTimer();
        }

        private void SaveSensorsConfiguration()
        {
            _sensorMgr?.Sns_SaveConfig();
        }

        private void LoadSensorsConfiguration()
        {
            _sensorMgr?.Sns_LoadConfig();
            RefreshSensorGrid();
        }

        #endregion

        private void InitDeviceHostTab()
        {
            _tabPageDeviceHost = new TabPage("718设备通信");
            _deviceHostPanel = new DeviceHostPanel(LogMessage, _portGuard, _configStore, _alarmLog, _sessLog)
            {
                Dock = DockStyle.Fill
            };
            _tabPageDeviceHost.Controls.Add(_deviceHostPanel);
            tabControl1.TabPages.Add(_tabPageDeviceHost);

            _pipeView = new PipeView { Dock = DockStyle.Fill };
            _tabPagePipe = new TabPage("718数据链路");
            _tabPagePipe.BackColor = Color.FromArgb(243, 246, 249);
            _tabPagePipe.Controls.Add(_pipeView);
            tabControl1.TabPages.Add(_tabPagePipe);
            _deviceHostPanel.PipeReady += snap =>
            {
                if (_pipeView.IsHandleCreated && _pipeView.InvokeRequired)
                {
                    _pipeView.BeginInvoke(new Action(() => _pipeView.Pv_Apply(snap)));
                }
                else
                {
                    _pipeView.Pv_Apply(snap);
                }
            };
            _deviceHostPanel.PipeHint += msg =>
            {
                if (_pipeView.IsHandleCreated && _pipeView.InvokeRequired)
                {
                    _pipeView.BeginInvoke(new Action(() => _pipeView.Pv_Hint(msg)));
                }
                else
                {
                    _pipeView.Pv_Hint(msg);
                }
            };
            _pipeView.AnalyzeWanted += on => _deviceHostPanel.Host_PipeAn(on);
            InitAiTab();
        }

        private void InitAiTab()
        {
            _aiAsk = new AiAskPanel { Dock = DockStyle.Fill };
            _tabPageAi = new TabPage("AI诊断");
            _tabPageAi.BackColor = Color.FromArgb(236, 241, 245);
            _tabPageAi.Controls.Add(_aiAsk);
            tabControl1.TabPages.Add(_tabPageAi);
        }

        private void BuildAppStatusBar()
        {
            _lblAppStatus = new Label
            {
                Dock = DockStyle.Top,
                Height = 26,
                AutoSize = false,
                Padding = new Padding(10, 4, 10, 0),
                Font = new Font("Microsoft YaHei UI", 9f),
                ForeColor = Color.FromArgb(40, 50, 60),
                BackColor = Color.FromArgb(232, 236, 240),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "空闲  |  未连接"
            };
            Controls.Add(_lblAppStatus);
            _lblAppStatus.SendToBack();
            BuildAiPanel();
            tabControl1.BringToFront();
        }

        private void BuildAiPanel()
        {
            t_AppConfig ac = _configStore != null ? _configStore.App_Load() : null;
            switch ((ac != null) && (ac.Host != null) ? 1 : 0)
            {
                case 1:
                    _aiAsk.Ai_SetKey(ac.Host.DeepSeekKey);
                    _aiAsk.Ai_SetOpt(new t_AiOpt
                    {
                        Reason = ac.Host.AiReason,
                        AllPage = ac.Host.AiAllPage,
                        AutoAlm = ac.Host.AiAutoAlm
                    });
                    break;
                default:
                    break;
            }
            _aiAsk.KeySave += k => SaveAiCfg(k, _aiAsk.Ai_Opt());
            _aiAsk.OptChanged += () => SaveAiCfg(_aiAsk.Ai_Key(), _aiAsk.Ai_Opt());
            _aiAsk.AskWanted += q =>
            {
                RecOp("AI问", ClipTail(q, 80));
                StartAiAsk(q, 0);
            };
            _aiAsk.DoWanted += RunAiActs;
            _aiAsk.MarkWanted += MarkAiNow;
            _aiAsk.CmpWanted += () =>
            {
                RecOp("AI对比", "对比刚才");
                StartAiAsk("请对比【记下的快照】和【当前】，判断漂移还是突变，并给出依据。", 2);
            };
            _aiAsk.ExpWanted += ExportAiNote;
            _aiAsk.ClrWanted += ClearAiTalk;
            _aiAsk.HistWanted += () => StartAiAsk(
                "请根据【会话记录】里的最近采样和操作，总结：我做了什么、数据如何变化、有无异常，并给出下一步建议。", 1);
            _aiAsk.OpenLogWanted += OpenSessLog;
            switch (_alarmLog != null ? 1 : 0)
            {
                case 1:
                    _alarmLog.Raised += OnAiAlarm;
                    break;
                default:
                    break;
            }
        }

        private void SaveAiCfg(string key, t_AiOpt opt)
        {
            t_AppConfig c;
            c = _configStore.App_Load();
            if (c.Host == null)
            {
                c.Host = new t_HostCfg();
            }
            c.Host.DeepSeekKey = key ?? "";
            switch (opt != null ? 1 : 0)
            {
                case 1:
                    c.Host.AiReason = opt.Reason;
                    c.Host.AiAllPage = opt.AllPage;
                    c.Host.AiAutoAlm = opt.AutoAlm;
                    break;
                default:
                    break;
            }
            _configStore.App_Save(c);
            LogMessage("AI 设置已保存");
        }

        private void StartAiAsk(string q, int mode)
        {
            t_AiAsk ask;
            t_AiOpt opt;
            switch (_ai.Busy ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    opt = _aiAsk.Ai_Opt();
                    ask = new t_AiAsk();
                    ask.Key = _aiAsk.Ai_Key();
                    ask.Q = q ?? "";
                    ask.Reason = opt.Reason || AiDiag.Diag_NeedReason(q);
                    ask.Hist = new List<t_AiTurn>(_ai.Hist);
                    ask.Ctx = BuildAiCtx((mode == 2) ? 2 : (opt.AllPage ? 1 : 0));
                    _ai.Busy = true;
                    _ai.LastQ = ask.Q;
                    _ai.LastCtx = ask.Ctx;
                    _aiAsk.Ai_Busy(true);
                    Task.Run(() => DeepSeekClient.Ds_Ask(ask))
                        .ContinueWith(t =>
                        {
                            string a = t.IsFaulted
                                ? t.Exception.GetBaseException().Message
                                : t.Result;
                            if (_aiAsk.IsHandleCreated)
                            {
                                _aiAsk.BeginInvoke(new Action(() => ShowAiAns(a, ask.Q)));
                            }
                        });
                    break;
            }
        }

        private void MarkAiNow()
        {
            _ai.Mark = BuildAiCtx(_aiAsk.Ai_Opt().AllPage ? 1 : 0);
            _ai.MarkAt = DateTime.Now;
            _aiAsk.Ai_Ans("已记下 " + _ai.MarkAt.ToString("HH:mm:ss") + " 的快照，稍后可点「对比刚才」。", 0);
        }

        private void ClearAiTalk()
        {
            _ai.Hist.Clear();
            _ai.Acts.Clear();
            _aiAsk.Ai_Ans("对话已清空。下一问不再带上文。", 0);
        }

        private void ExportAiNote()
        {
            SaveFileDialog dlg;
            StringBuilder sb;
            dlg = new SaveFileDialog();
            dlg.Filter = "文本|*.txt";
            dlg.FileName = "ai_diag_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
            switch (dlg.ShowDialog() == DialogResult.OK ? 1 : 0)
            {
                case 1:
                    sb = new StringBuilder();
                    sb.AppendLine("时间=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine("问题=" + _ai.LastQ);
                    sb.AppendLine("------ 数据 ------");
                    sb.AppendLine(_ai.LastCtx);
                    sb.AppendLine("------ 回答 ------");
                    sb.AppendLine(_ai.LastA);
                    sb.AppendLine("------ 执行 ------");
                    sb.AppendLine(string.IsNullOrEmpty(_ai.LastDo) ? "(未执行)" : _ai.LastDo);
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    LogMessage("已导出诊断 " + dlg.FileName);
                    break;
                default:
                    break;
            }
        }

        private void OnAiAlarm(t_AlarmEvt evt)
        {
            t_AiOpt opt;
            int go;
            go = 0;
            opt = (_aiAsk != null) ? _aiAsk.Ai_Opt() : null;
            switch ((evt != null) && (opt != null) && opt.AutoAlm && (evt.Kind == "超限") && !_ai.Busy ? 1 : 0)
            {
                case 1:
                    go = ((DateTime.Now - _ai.AlmAt).TotalSeconds >= 60) ? 1 : 0;
                    break;
                default:
                    break;
            }
            switch (go)
            {
                case 1:
                    _ai.AlmAt = DateTime.Now;
                    switch (_tabPageAi != null ? 1 : 0)
                    {
                        case 1:
                            tabControl1.SelectedTab = _tabPageAi;
                            break;
                        default:
                            break;
                    }
                    switch (InvokeRequired ? 1 : 0)
                    {
                        case 1:
                            BeginInvoke(new Action(() => StartAiAsk(
                                "刚发生告警 " + evt.Src + " " + evt.Value.ToString("0.00")
                                + ">=" + evt.Limit.ToString("0.00") + "，判断真超限还是毛刺。", 0)));
                            break;
                        default:
                            StartAiAsk(
                                "刚发生告警 " + evt.Src + " " + evt.Value.ToString("0.00")
                                + ">=" + evt.Limit.ToString("0.00") + "，判断真超限还是毛刺。", 0);
                            break;
                    }
                    break;
                default:
                    break;
            }
        }

        private void ShowAiAns(string a, string q)
        {
            string text;
            _ai.Busy = false;
            _ai.LastA = a ?? "";
            _ai.Acts = AiAct.Act_Parse(a);
            _ai.Hist.Add(new t_AiTurn { Role = "user", Text = q ?? "" });
            _ai.Hist.Add(new t_AiTurn { Role = "assistant", Text = _ai.LastA });
            switch (_ai.Hist.Count > 12 ? 1 : 0)
            {
                case 1:
                    _ai.Hist.RemoveRange(0, _ai.Hist.Count - 12);
                    break;
                default:
                    break;
            }
            text = a ?? "";
            switch (_ai.Acts.Count > 0 ? 1 : 0)
            {
                case 1:
                    text = text + "\r\n\r\n—— 待确认动作 ——\r\n" + AiAct.Act_Sum(_ai.Acts);
                    break;
                default:
                    break;
            }
            _aiAsk.Ai_Ans(text, _ai.Acts.Count);
            switch ((_alarmLog != null) && !string.IsNullOrEmpty(_ai.LastA)
                && ((q ?? "").IndexOf("告警", StringComparison.Ordinal) >= 0) ? 1 : 0)
            {
                case 1:
                    _alarmLog.Alm_Note(_ai.LastA);
                    break;
                default:
                    break;
            }
        }

        private void RunAiActs()
        {
            DialogResult ask;
            int i;
            string one;
            StringBuilder sb;

            ask = DialogResult.No;
            sb = new StringBuilder();
            switch ((_ai.Acts != null) && (_ai.Acts.Count > 0) ? 1 : 0)
            {
                case 0:
                    MessageBox.Show("没有可执行的建议。请先问AI并让它给出动作。");
                    break;
                default:
                    ask = MessageBox.Show(
                        "确认按下列建议操作设备？\r\n\r\n" + AiAct.Act_Sum(_ai.Acts),
                        "执行AI建议",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);
                    switch (ask)
                    {
                        case DialogResult.Yes:
                            for (i = 0; i < _ai.Acts.Count; i++)
                            {
                                one = ExecAiAct(_ai.Acts[i]);
                                sb.AppendLine(one);
                                LogMessage("[AI执行] " + one);
                            }
                            _ai.LastDo = sb.ToString();
                            RecOp("AI执行", ClipTail(_ai.LastDo.Replace("\r", " ").Replace("\n", "; "), 160));
                            _aiAsk.Ai_Did();
                            _aiAsk.Ai_Ans("已执行：\r\n" + sb, 0);
                            _ai.Acts.Clear();
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private string ExecAiAct(t_AiAct a)
        {
            string r;
            r = "未执行 " + ((a != null) ? a.Op : "");
            switch ((a != null) ? a.Op : "")
            {
                case "read_conc":
                    ReadConcentration();
                    r = "已读浓度 " + (txtConcentration.Text ?? "");
                    break;
                case "read_temp":
                    ReadTemperature();
                    r = "已读温度 " + (txtTemperature.Text ?? "");
                    break;
                case "read_zero":
                    ReadZeroPoint();
                    r = "已读零点 " + (txtZeroPointDec.Text ?? "");
                    break;
                case "read_full":
                    ReadFullScale();
                    r = "已读满量程 " + (txtFullScaleDec.Text ?? "");
                    break;
                case "read_filter":
                    BtnReadFilterParams_Click(this, EventArgs.Empty);
                    r = "已读滤波 窗=" + numFilterWindow.Value + " α=" + numFilterCoeff.Value;
                    break;
                case "write_filter":
                    r = DoAiWriteFilter(a);
                    break;
                case "start_mon":
                    btnStartMonitor_Click(this, EventArgs.Empty);
                    r = "已开始监控";
                    break;
                case "stop_mon":
                    StopMonitoring();
                    r = "已停止监控";
                    break;
                case "set_alarm":
                    _abnormalThreshold = a.V;
                    r = "单传感器告警阈=" + a.V.ToString("0.0");
                    break;
                case "cal_zero":
                    r = DoAiCalZero();
                    break;
                case "cal_full":
                    r = DoAiCalFull(a.V);
                    break;
                case "send_ascii":
                    r = DoAiSendAscii(a.S);
                    break;
                default:
                    r = (_deviceHostPanel != null) ? _deviceHostPanel.Host_Act(a) : "无718面板";
                    break;
            }
            return r;
        }

        private string DoAiWriteFilter(t_AiAct a)
        {
            string r;
            decimal w;
            decimal c;
            r = "写入滤波失败：未连接";
            switch ((_modbusProtocol != null) && _modbusProtocol.IsConnected ? 1 : 0)
            {
                case 1:
                    w = ClampNum(a.N, numFilterWindow);
                    c = ClampNum((decimal)a.V, numFilterCoeff);
                    numFilterWindow.Value = w;
                    numFilterCoeff.Value = c;
                    _modbusProtocol.WriteSingleRegister(0x0001, (ushort)w);
                    _modbusProtocol.WriteSingleRegister(0x0002, (ushort)(c * 100));
                    r = "已写滤波 窗=" + w + " α=" + c;
                    break;
                default:
                    break;
            }
            return r;
        }

        private string DoAiCalZero()
        {
            string r;
            r = "零点校准失败：未连接";
            switch ((_modbusProtocol != null) && _modbusProtocol.IsConnected ? 1 : 0)
            {
                case 1:
                    r = _modbusProtocol.CalibrateZeroPoint() ? "零点校准成功" : "零点校准失败";
                    switch (r.IndexOf("成功", StringComparison.Ordinal) >= 0 ? 1 : 0)
                    {
                        case 1:
                            ReadZeroPoint();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return r;
        }

        private string DoAiCalFull(double ppm)
        {
            string r;
            r = "满量程校准失败：未连接";
            switch ((_modbusProtocol != null) && _modbusProtocol.IsConnected ? 1 : 0)
            {
                case 1:
                    r = _modbusProtocol.CalibrateFullScale(ppm) ? "满量程校准成功" : "满量程校准失败";
                    switch (r.IndexOf("成功", StringComparison.Ordinal) >= 0 ? 1 : 0)
                    {
                        case 1:
                            ReadFullScale();
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return r;
        }

        private string DoAiSendAscii(string frame)
        {
            string r;
            string rsp;
            r = "发送失败：未连接";
            switch ((_modbusProtocol != null) && _modbusProtocol.IsConnected ? 1 : 0)
            {
                case 1:
                    txtCustomMessage.Text = frame;
                    rsp = _modbusProtocol.SendCustomMessage(frame);
                    txtResponse.Text = string.IsNullOrEmpty(rsp) ? "无响应或超时" : rsp;
                    r = "已发送 " + frame + " 响应=" + ClipTail(txtResponse.Text, 80);
                    break;
                default:
                    break;
            }
            return r;
        }

        private static decimal ClampNum(decimal v, NumericUpDown box)
        {
            decimal x;
            x = v;
            switch (x < box.Minimum ? 1 : 0)
            {
                case 1:
                    x = box.Minimum;
                    break;
                default:
                    break;
            }
            switch (x > box.Maximum ? 1 : 0)
            {
                case 1:
                    x = box.Maximum;
                    break;
                default:
                    break;
            }
            return x;
        }

        private string BuildAiCtx(int mode)
        {
            StringBuilder sb;
            sb = new StringBuilder();
            sb.Append(AiDiag.Diag_Pack(
                _concentrationData,
                _temperatureData,
                _rawData,
                _filteredData1,
                _filteredData2,
                (_pipeView != null) ? _pipeView.Pv_Snap() : null,
                _abnormalThreshold));
            switch (mode)
            {
                case 2:
                    sb.AppendLine("【记下的快照】 " + ((_ai.MarkAt == DateTime.MinValue)
                        ? "尚无"
                        : _ai.MarkAt.ToString("HH:mm:ss")));
                    sb.AppendLine(string.IsNullOrEmpty(_ai.Mark) ? "请先点「记下此刻」。" : _ai.Mark);
                    sb.AppendLine("【当前】");
                    sb.Append(PageAiCtx(_aiAsk.Ai_Opt().AllPage ? "" : CurTabName()));
                    break;
                case 1:
                    sb.AppendLine("跨页汇总：");
                    sb.Append(PageAiCtx(""));
                    break;
                default:
                    sb.AppendLine("当前页=" + CurTabName());
                    sb.Append(PageAiCtx(CurTabName()));
                    break;
            }
            sb.Append(CtxAlarms());
            switch (_sessLog != null ? 1 : 0)
            {
                case 1:
                    sb.Append(_sessLog.Log_Ctx(24, 30));
                    break;
                default:
                    break;
            }
            sb.AppendLine(AiAct.Act_Hint());
            return sb.ToString();
        }

        private void RecOp(string kind, string detail)
        {
            string page;
            page = (tabControl1.SelectedTab != null) ? tabControl1.SelectedTab.Text : "";
            switch (_sessLog != null ? 1 : 0)
            {
                case 1:
                    _sessLog.Log_Op(kind, detail, page);
                    break;
                default:
                    break;
            }
        }

        private void OpenSessLog()
        {
            string dir;
            dir = (_sessLog != null) ? _sessLog.Log_Dir : "";
            switch (string.IsNullOrEmpty(dir) ? 1 : 0)
            {
                case 0:
                    _sessLog.Log_Flush();
                    switch (Directory.Exists(dir) ? 1 : 0)
                    {
                        case 1:
                            System.Diagnostics.Process.Start("explorer.exe", dir);
                            break;
                        default:
                            MessageBox.Show("记录目录尚不存在: " + dir);
                            break;
                    }
                    break;
                default:
                    MessageBox.Show("会话记录未初始化");
                    break;
            }
        }

        private void RememberAiTab()
        {
            string name;
            name = (tabControl1.SelectedTab != null) ? tabControl1.SelectedTab.Text : "";
            switch ((name != "AI诊断") && !string.IsNullOrEmpty(name) ? 1 : 0)
            {
                case 1:
                    _ai.LastTab = name;
                    break;
                default:
                    break;
            }
        }

        private string CurTabName()
        {
            string name;
            name = (tabControl1.SelectedTab != null) ? tabControl1.SelectedTab.Text : "";
            switch (name == "AI诊断" ? 1 : 0)
            {
                case 1:
                    name = string.IsNullOrEmpty(_ai.LastTab) ? "" : _ai.LastTab;
                    break;
                default:
                    break;
            }
            return name;
        }

        private string PageAiCtx(string name)
        {
            StringBuilder sb;
            sb = new StringBuilder();
            switch (string.IsNullOrEmpty(name) ? 1 : 0)
            {
                case 1:
                    sb.Append(CtxSingle());
                    sb.Append(CtxTrend());
                    sb.Append(CtxRecord());
                    sb.Append(CtxFilter());
                    sb.Append(CtxMulti());
                    sb.Append((_deviceHostPanel != null) ? _deviceHostPanel.Host_Ctx() : "");
                    sb.Append(DeepSeekClient.Ds_Snap(_pipeView != null ? _pipeView.Pv_Snap() : null));
                    sb.Append(CtxDebug());
                    break;
                default:
                    sb.Append(OnePageCtx(name));
                    break;
            }
            return sb.ToString();
        }

        private string OnePageCtx(string name)
        {
            string ctx;
            switch (name)
            {
                case "718数据链路":
                    ctx = DeepSeekClient.Ds_Snap(_pipeView != null ? _pipeView.Pv_Snap() : null);
                    break;
                case "718设备通信":
                    ctx = (_deviceHostPanel != null) ? _deviceHostPanel.Host_Ctx() : "无718面板";
                    break;
                case "多传感器":
                    ctx = CtxMulti();
                    break;
                case "滤波分析":
                    ctx = CtxFilter();
                    break;
                case "数据趋势":
                    ctx = CtxTrend();
                    break;
                case "数据记录":
                    ctx = CtxRecord();
                    break;
                case "手动调试":
                    ctx = CtxDebug();
                    break;
                case "通信日志":
                    ctx = CtxLog();
                    break;
                default:
                    ctx = CtxSingle();
                    break;
            }
            return ctx;
        }

        private string CtxSingle()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("单传感器：");
            sb.AppendLine("串口=" + (cmbPort.Text ?? "") + " 波特=" + (cmbBaudRate.Text ?? "")
                + " 从站=" + numSlaveId.Value + " 状态=" + (lblStatus.Text ?? ""));
            sb.AppendLine("浓度=" + (txtConcentration.Text ?? "") + " 温度=" + (txtTemperature.Text ?? ""));
            sb.AppendLine("监控=" + (_state.Run.IsMonitoring ? "开" : "关")
                + " 告警阈=" + _abnormalThreshold.ToString("0.0"));
            sb.AppendLine("零点HEX=" + (txtZeroPointHex.Text ?? "") + " DEC=" + (txtZeroPointDec.Text ?? ""));
            sb.AppendLine("满量程HEX=" + (txtFullScaleHex.Text ?? "") + " DEC=" + (txtFullScaleDec.Text ?? ""));
            return sb.ToString();
        }

        private string CtxTrend()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(CtxSingle());
            sb.AppendLine("趋势页浓度=" + (txtConcentration1.Text ?? "")
                + " 温度=" + (txtTemperature1.Text ?? ""));
            sb.AppendLine(AiAct.Act_Stat("浓度", _concentrationData));
            sb.AppendLine(AiAct.Act_Stat("温度", _temperatureData));
            return sb.ToString();
        }

        private string CtxRecord()
        {
            StringBuilder sb = new StringBuilder();
            int n;
            int from;
            int i;
            DataGridViewRow r;
            n = dataGridView1.Rows.Count;
            sb.AppendLine("数据记录行数=" + n);
            sb.AppendLine(AiAct.Act_Stat("记录浓度", _concentrationData));
            from = (n > 5) ? (n - 5) : 0;
            for (i = from; i < n; i++)
            {
                r = dataGridView1.Rows[i];
                sb.AppendLine(GridCell(r, 0) + " 浓度=" + GridCell(r, 1)
                    + " 温=" + GridCell(r, 2));
            }
            return sb.ToString();
        }

        private string CtxDebug()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("手动调试：");
            sb.AppendLine("发送=" + ClipTail(txtCustomMessage.Text, 160));
            sb.AppendLine("响应=" + ClipTail(txtResponse.Text, 240));
            return sb.ToString();
        }

        private string CtxLog()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("通信日志末尾：");
            sb.AppendLine(ClipTail(txtLog.Text, 800));
            return sb.ToString();
        }

        private static string GridCell(DataGridViewRow r, int i)
        {
            string s;
            s = "";
            switch ((r != null) && (i < r.Cells.Count) && (r.Cells[i].Value != null) ? 1 : 0)
            {
                case 1:
                    s = Convert.ToString(r.Cells[i].Value);
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string ClipTail(string t, int n)
        {
            string s;
            s = t ?? "";
            switch (s.Length > n ? 1 : 0)
            {
                case 1:
                    s = s.Substring(s.Length - n);
                    break;
                default:
                    break;
            }
            return s;
        }

        private string CtxFilter()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("滤波分析：");
            sb.AppendLine("温度修正=" + (_enableTempCorrection ? "开" : "关")
                + " 参考温=" + _refTemperature.ToString("0.0")
                + " 当前温=" + _lastTemperature.ToString("0.0"));
            sb.AppendLine(AiAct.Act_Stat("原始", _rawData));
            sb.AppendLine(AiAct.Act_Stat("中值+一阶", _filteredData1));
            sb.AppendLine(AiAct.Act_Stat("卡尔曼", _filteredData2));
            sb.AppendLine(AiAct.Act_Stat("中值+卡尔曼", _filteredData3));
            return sb.ToString();
        }

        private string CtxMulti()
        {
            StringBuilder sb = new StringBuilder();
            int i;
            SensorConfig s;
            sb.AppendLine("多传感器：");
            switch ((_sensors != null) && (_sensors.Count > 0) ? 1 : 0)
            {
                case 0:
                    sb.AppendLine("无传感器配置。");
                    break;
                default:
                    for (i = 0; i < _sensors.Count; i++)
                    {
                        s = _sensors[i];
                        if (s == null) { continue; }
                        sb.AppendLine(s.Name + " 口=" + s.PortName
                            + " 连=" + (s.IsConnected ? "是" : "否")
                            + " 浓度=" + (double.IsNaN(s.LastConc) ? "--" : s.LastConc.ToString("0.00")));
                    }
                    break;
            }
            return sb.ToString();
        }

        private string CtxAlarms()
        {
            StringBuilder sb = new StringBuilder();
            List<t_AlarmEvt> ev;
            int i;
            int from;
            t_AlarmEvt e;
            sb.AppendLine("告警条数=" + ((_alarmLog != null) ? _alarmLog.Alm_Count : 0));
            switch (_alarmLog != null ? 1 : 0)
            {
                case 1:
                    ev = _alarmLog.Alm_Snapshot();
                    from = (ev.Count > 5) ? (ev.Count - 5) : 0;
                    for (i = from; i < ev.Count; i++)
                    {
                        e = ev[i];
                        sb.AppendLine(e.Time.ToString("HH:mm:ss") + " " + e.Src
                            + " " + e.Kind + " " + e.Value.ToString("0.00")
                            + ">=" + e.Limit.ToString("0.00")
                            + (string.IsNullOrEmpty(e.Note) ? "" : " " + e.Note));
                    }
                    break;
                default:
                    break;
            }
            return sb.ToString();
        }

        private void LoadAppConfig()
        {
            _appCfg = _configStore.App_Load();
            if (_appCfg == null)
            {
                _appCfg = new t_AppConfig();
            }
            t_CommCfg c = _appCfg.Comm;
            if (c == null)
            {
                return;
            }
            SelectCombo(cmbBaudRate, c.Baud);
            SelectCombo(cmbParity, c.Parity);
            SelectCombo(cmbDataBits, c.DataBits);
            SelectCombo(cmbStopBits, c.StopBits);
            if ((c.SlaveId >= (int)numSlaveId.Minimum) && (c.SlaveId <= (int)numSlaveId.Maximum))
            {
                numSlaveId.Value = c.SlaveId;
            }
            if ((c.IntervalMs >= (int)numMonitorInterval.Minimum) && (c.IntervalMs <= (int)numMonitorInterval.Maximum))
            {
                numMonitorInterval.Value = c.IntervalMs;
            }
            if (!string.IsNullOrEmpty(c.Port) && cmbPort.Items.Contains(c.Port))
            {
                cmbPort.SelectedItem = c.Port;
            }
        }

        private void SaveAppConfig()
        {
            if (_appCfg == null)
            {
                _appCfg = new t_AppConfig();
            }
            if (_appCfg.Comm == null)
            {
                _appCfg.Comm = new t_CommCfg();
            }
            _appCfg.Comm.Port = cmbPort.SelectedItem != null ? cmbPort.SelectedItem.ToString() : "";
            _appCfg.Comm.Baud = cmbBaudRate.Text;
            _appCfg.Comm.Parity = cmbParity.Text;
            _appCfg.Comm.DataBits = cmbDataBits.Text;
            _appCfg.Comm.StopBits = cmbStopBits.Text;
            _appCfg.Comm.SlaveId = (int)numSlaveId.Value;
            _appCfg.Comm.IntervalMs = (int)numMonitorInterval.Value;
            _appCfg.MultiMode = _isMultiMode;
            _configStore.App_Save(_appCfg);
        }

        private static void SelectCombo(ComboBox box, string value)
        {
            if ((box == null) || string.IsNullOrEmpty(value))
            {
                return;
            }
            if (box.Items.Contains(value))
            {
                box.SelectedItem = value;
            }
        }

        private void RefreshAppStatus()
        {
            if (_lblAppStatus == null)
            {
                return;
            }
            string mode = "空闲";
            if ((_deviceHostPanel != null) && _deviceHostPanel.Host_IsConnected)
            {
                mode = "718设备";
            }
            else if (_isMultiMode)
            {
                mode = "多传感器";
            }
            else if ((_modbusProtocol != null) && _modbusProtocol.IsConnected)
            {
                mode = "单传感器";
            }
            string link = _portGuard != null ? _portGuard.Describe() : "未连接";
            string extra = _state.Run.IsMonitoring ? "  |  监控中" : "";
            string rec = LinkWatch.Lw_Text(_singleWatch);
            if (!string.IsNullOrEmpty(rec) && (_singleWatch.Phase != t_LinkPhase.Idle) && (_singleWatch.Phase != t_LinkPhase.Ok))
            {
                extra += "  |  " + rec;
            }
            if ((_deviceHostPanel != null) && _deviceHostPanel.Host_IsWantLink && !_deviceHostPanel.Host_IsConnected)
            {
                extra += "  |  718" + _deviceHostPanel.Host_LinkText;
            }
            if ((_alarmLog != null) && (_alarmLog.Alm_Count > 0))
            {
                extra += "  |  告警" + _alarmLog.Alm_Count;
            }
            switch (_sessLog != null ? 1 : 0)
            {
                case 1:
                    extra += "  |  记录S" + _sessLog.Log_SampCount + "/O" + _sessLog.Log_OpCount;
                    break;
                default:
                    break;
            }
            _lblAppStatus.Text = mode + "  |  " + link + extra;
        }

        private void StopSingleSession()
        {
            _wantSingle = false;
            LinkWatch.Lw_Reset(_singleWatch);
            StopMonitoring();
            if ((_modbusProtocol != null) && _modbusProtocol.IsConnected)
            {
                _modbusProtocol.Disconnect();
                UpdateUIAfterDisconnect();
            }
            if (_portGuard != null)
            {
                _portGuard.ReleaseOwner(t_PortOwner.Single);
            }
            _singleHeldPort = string.Empty;
        }

        private void InitServices()
        {
            _rateLog = new RateLimitedLog(LogMessage);
            _configStore = new ConfigStore(AppDomain.CurrentDomain.BaseDirectory, LogMessage);
            _portGuard = new PortGuard();
            _alarmLog = new AlarmLog();
            _sessLog = new SessionLog(AppDomain.CurrentDomain.BaseDirectory);
            _filterPipe = new FilterPipeline(_state, LogMessage);
            _chartPres = new ChartPresenter(_state);
            _monitorSvc = new MonitorService(
                _state,
                () => _modbusProtocol,
                _filterPipe,
                _rateLog,
                () => chkEnableMedianExp.Checked,
                () => chkEnableKalman.Checked,
                () => chkEnableMedianKalman.Checked,
                ApplyTemperatureCorrection,
                OnMonitorSample,
                TryReconnectSingle);
            _sensorMgr = new SensorManager(_state, _configStore, _chartPres, _rateLog, LogMessage, _portGuard, _sessLog);
            _sensorMgr.UiRefreshNeeded += () => { _uiDirty = true; };
            _sensorMgr.ConflictDetected += msg =>
            {
                if (IsHandleCreated)
                {
                    BeginInvoke(new Action(() => MessageBox.Show(msg, "多传感器冲突", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                }
            };
        }

        private void OnMonitorSample(double concentration, double temperature)
        {
            _filterPipe.Flt_Process(
                concentration,
                chkEnableMedianExp.Checked,
                chkEnableKalman.Checked,
                chkEnableMedianKalman.Checked);
            ProcessFilterData(concentration);
            switch (_sessLog != null ? 1 : 0)
            {
                case 1:
                    _sessLog.Log_Samp("单传感器", "conc", concentration, temperature, "");
                    break;
                default:
                    break;
            }
            if (_alarmLog != null)
            {
                _alarmLog.Alm_Feed("单传感器", concentration, _abnormalThreshold, false);
            }
            _uiDirty = true;
        }

        private void StartUiTimer()
        {
            _uiTimer = new System.Windows.Forms.Timer { Interval = ModbusRegisterMap.UiRefreshMs };
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            if (!_uiDirty && !_state.Run.IsMonitoring && !_isMultiMode)
            {
                return;
            }
            _uiDirty = false;
            try
            {
                TabPage tab = tabControl1.SelectedTab;
                bool isTrend = tab == tabPage2;
                bool isRecord = tab == tabPage3;
                bool isFilter = tab == tabPage6;
                bool isMulti = (tabPageMulti != null) && (tab == tabPageMulti);
                if (isTrend || isRecord)
                {
                    RefreshMonitorUi(isTrend, isRecord);
                }
                if (isFilter)
                {
                    UpdateFilterChartIncremental();
                    if (_state.Monitor.TimeStamps.Count > 0)
                    {
                        UpdateFilterStatistics();
                        UpdateCorrectedConcentrationDisplay();
                    }
                }
                if (isMulti && _isMultiMode)
                {
                    RefreshMultiSensorUi();
                }
                if (_isMultiMode && (_alarmLog != null) && (_sensors != null))
                {
                    int i;
                    for (i = 0; i < _sensors.Count; i++)
                    {
                        SensorConfig s = _sensors[i];
                        if ((s != null) && s.IsConnected && !double.IsNaN(s.LastConc))
                        {
                            _alarmLog.Alm_Feed(s.Name, s.LastConc, _abnormalThreshold, false);
                        }
                    }
                }
                RefreshAppStatus();
            }
            catch (Exception ex)
            {
                _rateLog.LogThrottled("ui_tick", $"UI刷新失败: {ex.Message}");
            }

            if (!_state.Run.IsMonitoring && btnStopMonitor.Enabled && (_monitorSvc == null || !_monitorSvc.Mon_IsRunning))
            {
                btnStartMonitor.Enabled = true;
                btnStopMonitor.Enabled = false;
            }
        }

        private void RefreshMultiSensorUi()
        {
            if (_multiWs == null)
            {
                return;
            }
            bool showTemp = _multiWs.ShowTemperature;
            _multiWs.ApplyTempDisplay();
            foreach (SensorConfig sensor in _sensors)
            {
                _multiWs.EnsureSeries(sensor);
                if (sensor.ConcentrationSeries != null)
                {
                    sensor.ConcentrationSeries.Enabled = sensor.ShowOnChart;
                }
                _multiWs.ApplyTempSeriesVisibility(sensor);
                _chartPres.Ch_AppendSensor(sensor, showTemp);
            }
            _multiWs.RefreshOverviewOnly(_sensors);
            _multiWs.UpdateAggSeries(_sensors);
            _multiAnalyticsTick++;
            if ((_multiAnalyticsTick % 5) == 0)
            {
                RefreshMultiAnalytics();
            }
        }

        private void RefreshMultiAnalytics()
        {
            if (_multiWs == null)
            {
                return;
            }
            string baseline = _multiWs.BaselineCombo.SelectedItem as string;
            t_MultiAnalyticsResult result = MultiSensorAnalytics.Anl_Compute(_sensors, baseline, 0);
            _multiWs.ApplyAnalytics(result);
        }

        private void RefreshMonitorUi(bool updateChart, bool updateGrid)
        {
            t_MonitorBuf mon = _state.Monitor;
            if (mon.TimeStamps.Count > 0)
            {
                double conc = mon.Concentration.Last();
                double temp = mon.Temperature.Last();
                txtConcentration.Text = conc.ToString("F2");
                txtConcentration1.Text = conc.ToString("F2");
                txtTemperature.Text = temp.ToString("F2");
                txtTemperature1.Text = temp.ToString("F2");
            }

            if (updateChart)
            {
                UpdateChartIncremental();
            }
            if (updateGrid && (mon.TimeStamps.Count > 0))
            {
                UpdateDataGridView();
            }

            for (int i = 0; i < 4; i++)
            {
                var ch = _customRegChannels[i];
                if (ch == null || !ch.IsEnabled)
                {
                    continue;
                }
                if (!double.IsNaN(ch.LatestValue))
                {
                    ch.ValueBox.Text = ch.LatestValue.ToString("F2");
                }
                if (updateChart)
                {
                    _chartPres.Ch_AppendCustom(ch);
                }
            }
        }

        private void UpdateChartIncremental()
        {
            try
            {
                if (chartConcentration.Series.IndexOf("原始浓度") < 0)
                {
                    return;
                }
                Series concentrationSeries = chartConcentration.Series["原始浓度"];
                _state.Chart.ShowTemperature = _showTemperature;
                _state.Chart.EnableTempCorrection = _enableTempCorrection;
                _state.Chart.SimulateFilter = _simulateFilterEnabled;
                _chartPres.Ch_SyncMainSeries(
                    concentrationSeries,
                    _correctedConcSeries,
                    _temperatureSeries,
                    _medianExpSeries,
                    _kalmanSeries,
                    _medianKalmanSeries,
                    _simFilterSeries,
                    chkEnableMedianExp.Checked,
                    chkEnableKalman.Checked,
                    chkEnableMedianKalman.Checked);
                _mainChartSynced = _state.Monitor.ChartSyncedCount;
                if (_medianExpSeries != null)
                {
                    _medianExpSeries.Enabled = chkEnableMedianExp.Checked;
                }
                if (_kalmanSeries != null)
                {
                    _kalmanSeries.Enabled = chkEnableKalman.Checked;
                }
                if (_medianKalmanSeries != null)
                {
                    _medianKalmanSeries.Enabled = chkEnableMedianKalman.Checked;
                }
                if (_simFilterSeries != null)
                {
                    _simFilterSeries.Enabled = _simulateFilterEnabled;
                }
                if (_showStatistics)
                {
                    UpdateStatistics();
                }
                if (_highlightAbnormalPoints)
                {
                    HighlightAbnormalPoints();
                }
            }
            catch (Exception ex)
            {
                _rateLog.LogThrottled("chart_inc", $"增量更新图表失败: {ex.Message}");
            }
        }

        private void UpdateFilterChartIncremental()
        {
            try
            {
                Series rawSeries = chartFilterResults.Series["原始数据"];
                Series filter1Series = chartFilterResults.Series["中值+一阶滞后"];
                Series filter2Series = chartFilterResults.Series["卡尔曼滤波"];
                Series filter3Series = chartFilterResults.Series["中值+卡尔曼"];
                filter1Series.Enabled = chkEnableMedianExp.Checked;
                filter2Series.Enabled = chkEnableKalman.Checked;
                filter3Series.Enabled = chkEnableMedianKalman.Checked;

                lock (_dataLock)
                {
                    while (_filterChartSynced < _rawData.Count)
                    {
                        int i = _filterChartSynced;
                        DateTime t = _filterTimeStamps[i];
                        rawSeries.Points.AddXY(t, _rawData[i]);
                        if (chkEnableMedianExp.Checked && !double.IsNaN(_filteredData1[i]))
                        {
                            filter1Series.Points.AddXY(t, _filteredData1[i]);
                        }
                        if (chkEnableKalman.Checked && !double.IsNaN(_filteredData2[i]))
                        {
                            filter2Series.Points.AddXY(t, _filteredData2[i]);
                        }
                        if (chkEnableMedianKalman.Checked && !double.IsNaN(_filteredData3[i]))
                        {
                            filter3Series.Points.AddXY(t, _filteredData3[i]);
                        }
                        _filterChartSynced++;
                        TrimSeriesPoints(rawSeries);
                        TrimSeriesPoints(filter1Series);
                        TrimSeriesPoints(filter2Series);
                        TrimSeriesPoints(filter3Series);
                    }
                }
            }
            catch (Exception ex)
            {
                _rateLog.LogThrottled("fchart_inc", $"增量更新滤波图失败: {ex.Message}");
            }
        }

        private void TrimSeriesPoints(Series series)
        {
            if (series == null)
            {
                return;
            }
            while (series.Points.Count > _maxDataPoints)
            {
                series.Points.RemoveAt(0);
            }
        }
        #region ==================== 自定义寄存器读取 ====================

        /// <summary>
        /// 重置图表缩放（btnZoomIn 的点击事件，之前缺失）
        /// </summary>
        private void btnZoomIn_Click(object sender, EventArgs e)
        {
            try
            {
                var area = chartConcentration.ChartAreas[0];
                area.AxisX.ScaleView.ZoomReset();
                area.AxisY.ScaleView.ZoomReset();
                LogMessage("图表缩放已重置");
            }
            catch (Exception ex)
            {
                LogMessage($"重置缩放失败: {ex.Message}");
            }
        }

        // 四个按钮的 Click 事件，分别读取对应 TextBox 中的地址
        private void button1_Click(object sender, EventArgs e) => ToggleCustomChannel(0);
        private void button2_Click(object sender, EventArgs e) => ToggleCustomChannel(1);
        private void button3_Click(object sender, EventArgs e) => ToggleCustomChannel(2);
        private void button4_Click(object sender, EventArgs e) => ToggleCustomChannel(3);

        /// <summary>
        /// 从地址文本框读取十六进制寄存器地址，读取保持寄存器并显示在值文本框中
        /// </summary>
        private async void ReadCustomRegister(TextBox addrBox, TextBox valueBox)
        {
            if (!_modbusProtocol.IsConnected)
            {
                MessageBox.Show("请先连接串口", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string addrText = addrBox.Text.Trim();
            if (string.IsNullOrEmpty(addrText))
            {
                MessageBox.Show("请输入寄存器地址(十六进制)", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ushort address = Convert.ToUInt16(addrText, 16);
                Cursor = Cursors.WaitCursor;
                // 异步读取，避免 UI 卡顿
                int rawValue = await Task.Run(() => _modbusProtocol.ReadHoldingRegister(address));
                // 根据实际需求转换（如除以100等），这里原样显示
                valueBox.Text = rawValue.ToString();
                LogMessage($"读取寄存器 0x{address:X4} 成功，值：{rawValue}");
            }
            catch (FormatException)
            {
                MessageBox.Show("地址格式错误，请输入有效的十六进制数（如 000A）", "格式错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                LogMessage($"读取寄存器失败: {ex.Message}");
                MessageBox.Show($"读取失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        #endregion

        private void WireMultiSensorEvents()
        {
            try
            {
                _multiPanel = multiSensorPanel;
                _multiWs = multiWorkspace;
                if (_multiPanel != null)
                {
                    _chkMultiMode = _multiPanel.ChkMultiMode;
                    _multiPanel.MultiModeChanged += (s, e) => ChkMultiMode_CheckedChanged(s, e);
                    _multiPanel.OpenWorkspaceClick += (s, e) =>
                    {
                        EnsureMultiSensorTab();
                        if (tabPageMulti != null && tabControl1.TabPages.Contains(tabPageMulti))
                        {
                            tabControl1.SelectedTab = tabPageMulti;
                            LayoutMultiPage();
                        }
                    };
                }
                if (_multiWs == null)
                {
                    return;
                }
                _multiWs.AddClick += (s, e) => BtnAddDevice_Click(s, e);
                _multiWs.DeleteClick += (s, e) => BtnDeleteSelectedSensors_Click();
                _multiWs.ConnectSelectedClick += async (s, e) => await BtnConnectSelected_Click();
                _multiWs.DisconnectSelectedClick += (s, e) => BtnDisconnectSelected_Click();
                _multiWs.ConnectAllClick += async (s, e) => await BtnConnectAll_Click(s, e);
                _multiWs.DisconnectAllClick += (s, e) => BtnDisconnectAll_Click(s, e);
                _multiWs.ExportClick += (s, e) => BtnExportMultiCsv_Click();
                _multiWs.ShowAllClick += (s, e) => SetAllShowOnChart(true);
                _multiWs.HideAllClick += (s, e) => SetAllShowOnChart(false);
                _multiWs.ConfigChanged += (s, e) => OnMultiGridConfigChanged();
                _multiWs.ColorClick += (s, e) => OnMultiColorClick();
                _multiWs.BaselineChanged += (s, e) => RefreshMultiAnalytics();
                _multiWs.AggOptionsChanged += (s, e) => _multiWs.UpdateAggSeries(_sensors);
                _multiWs.ShowTempChanged += (s, e) => OnMultiShowTempChanged();
                _multiWs.CalibrateZeroClick += (s, e) => BtnMultiCalibrateZero_Click();
                _multiWs.CalibrateFullClick += (s, e) => BtnMultiCalibrateFull_Click();
            }
            catch (Exception ex)
            {
                MessageBox.Show("多传感器管理界面绑定失败: " + ex.Message, "初始化错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage("WireMultiSensorEvents 失败: " + ex.ToString());
            }
        }

        private void OnMultiShowTempChanged()
        {
            if (_multiWs == null)
            {
                return;
            }
            _multiWs.ApplyTempDisplay();
            foreach (SensorConfig s in _sensors)
            {
                _multiWs.ApplyTempSeriesVisibility(s);
                if (_multiWs.ShowTemperature && s.TemperatureSeries != null && s.ShowOnChart)
                {
                    // 勾选后补画已有温度点（限长，防止长时间运行后内存膨胀）
                    lock (s)
                    {
                        if (s.TemperatureSeries.Points.Count == 0 && s.TemperatureData.Count > 0)
                        {
                            int maxBackfill = Math.Min(s.TemperatureData.Count, _maxDataPoints);
                            int start = s.TemperatureData.Count - maxBackfill;
                            int i;
                            for (i = start; i < s.TemperatureData.Count; i++)
                            {
                                if (i < s.TimeStamps.Count)
                                {
                                    s.TemperatureSeries.Points.AddXY(s.TimeStamps[i], s.TemperatureData[i]);
                                }
                            }
                        }
                    }
                }
                else if (s.TemperatureSeries != null && !_multiWs.ShowTemperature)
                {
                    s.TemperatureSeries.Enabled = false;
                }
            }
            LogMessage(_multiWs.ShowTemperature ? "多传感器温度曲线已显示" : "多传感器温度曲线已隐藏");
        }

        private List<SensorConfig> GetSelectedConnectedSensors()
        {
            List<SensorConfig> list = new List<SensorConfig>();
            if (_multiWs == null)
            {
                return list;
            }
            foreach (int idx in _multiWs.GetSelectedRowIndexes())
            {
                if (idx < 0 || idx >= _sensors.Count)
                {
                    continue;
                }
                SensorConfig s = _sensors[idx];
                if (s.IsConnected && s.Protocol != null && s.Protocol.IsConnected)
                {
                    list.Add(s);
                }
            }
            return list;
        }

        private void BtnMultiCalibrateZero_Click()
        {
            List<SensorConfig> targets = GetSelectedConnectedSensors();
            if (targets.Count == 0)
            {
                MessageBox.Show("请先选中已连接的传感器", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string names = string.Join("、", targets.ConvertAll(s => s.Name).ToArray());
            if (MessageBox.Show($"确认对以下传感器进行零点校准？\n{names}", "零点校准确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            Cursor = Cursors.WaitCursor;
            int ok = 0;
            int fail = 0;
            try
            {
                foreach (SensorConfig s in targets)
                {
                    try
                    {
                        if (s.Protocol.CalibrateZeroPoint(s.SlaveId))
                        {
                            ok++;
                            LogMessage($"[{s.Name}] 零点校准成功");
                        }
                        else
                        {
                            fail++;
                            LogMessage($"[{s.Name}] 零点校准失败");
                        }
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        LogMessage($"[{s.Name}] 零点校准异常: {ex.Message}");
                    }
                }
                MessageBox.Show($"零点校准完成：成功 {ok}，失败 {fail}", "结果",
                    MessageBoxButtons.OK, fail > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnMultiCalibrateFull_Click()
        {
            List<SensorConfig> targets = GetSelectedConnectedSensors();
            if (targets.Count == 0)
            {
                MessageBox.Show("请先选中已连接的传感器", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            double gasPpm = _multiWs.GasPpm;
            string names = string.Join("、", targets.ConvertAll(s => s.Name).ToArray());
            if (MessageBox.Show($"确认对以下传感器进行满量程校准？\n标气浓度: {gasPpm:F1} ppm\n{names}",
                "满量程校准确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            Cursor = Cursors.WaitCursor;
            int ok = 0;
            int fail = 0;
            try
            {
                foreach (SensorConfig s in targets)
                {
                    try
                    {
                        if (s.Protocol.CalibrateFullScale(gasPpm, s.SlaveId))
                        {
                            ok++;
                            LogMessage($"[{s.Name}] 满量程校准成功");
                        }
                        else
                        {
                            fail++;
                            LogMessage($"[{s.Name}] 满量程校准失败");
                        }
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        LogMessage($"[{s.Name}] 满量程校准异常: {ex.Message}");
                    }
                }
                MessageBox.Show($"满量程校准完成：成功 {ok}，失败 {fail}", "结果",
                    MessageBoxButtons.OK, fail > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void chkEnableTempCorrection_CheckedChanged(object sender, EventArgs e)
        {
            _enableTempCorrection = chkEnableTempCorrection.Checked;
            _state.Chart.EnableTempCorrection = _enableTempCorrection;
            LogMessage(_enableTempCorrection ? "已启用温度修正" : "已禁用温度修正");
            UpdateChart();
            UpdateCorrectedConcentrationDisplay();
        }

        private void numRefTemp_ValueChanged(object sender, EventArgs e)
        {
            _refTemperature = (double)numRefTemp.Value;
            LogMessage($"参考温度已设为 {_refTemperature}°C");
        }

        private void numTempCoeff_ValueChanged(object sender, EventArgs e)
        {
            _tempCoefficient = (double)numTempCoeff.Value;
            LogMessage($"温度系数已设为 {_tempCoefficient}");
        }

        public class FilterParamsStorage
        {
            // 中值+一阶滞后
            public decimal MedianWindow { get; set; } = 3;
            public decimal Alpha { get; set; } = 0.2m;
            // 卡尔曼
            public decimal KalmanQ { get; set; } = 0.0001m;
            public decimal KalmanR { get; set; } = 0.06m;
            // 中值+卡尔曼
            public decimal MedianKalmanWindow { get; set; } = 3;
            public decimal MedianKalmanQ { get; set; } = 0.0001m;
            public decimal MedianKalmanR { get; set; } = 0.06m;
            // 单片机滤波参数 (0x0001/0x0002)
            public decimal FilterWindow { get; set; } = 3;
            public decimal FilterCoeff { get; set; } = 0.20m;
        }
        private void SaveFilterParameters()
        {
            try
            {
                var settings = new FilterParamsStorage
                {
                    MedianWindow = numMedianWindow.Value,
                    Alpha = numAlpha.Value,
                    KalmanQ = numKalmanQ.Value,
                    KalmanR = numKalmanR.Value,
                    MedianKalmanWindow = numMedianKalmanWindow.Value,
                    MedianKalmanQ = numMedianKalmanQ.Value,
                    MedianKalmanR = numMedianKalmanR.Value,
                    FilterWindow = numFilterWindow.Value,
                    FilterCoeff = numFilterCoeff.Value
                };
                _configStore.Flt_Save(settings);
                SyncFilterPipe();
            }
            catch (Exception ex)
            {
                LogMessage($"保存滤波参数失败: {ex.Message}");
            }
        }

        private void LoadFilterParameters()
        {
            try
            {
                var settings = _configStore.Flt_Load<FilterParamsStorage>();
                if (settings == null)
                {
                    return;
                }
                numMedianWindow.Value = settings.MedianWindow;
                numAlpha.Value = settings.Alpha;
                numKalmanQ.Value = settings.KalmanQ;
                numKalmanR.Value = settings.KalmanR;
                numMedianKalmanWindow.Value = settings.MedianKalmanWindow;
                numMedianKalmanQ.Value = settings.MedianKalmanQ;
                numMedianKalmanR.Value = settings.MedianKalmanR;
                numFilterWindow.Value = settings.FilterWindow;
                numFilterCoeff.Value = settings.FilterCoeff;
                SyncFilterPipe();
            }
            catch (Exception ex)
            {
                LogMessage($"加载滤波参数失败: {ex.Message}");
            }
        }

        private void SetupDefaultSensors()
        {
            Color[] colors = new[] { Color.Black, Color.Blue, Color.Red, Color.Green, Color.Purple };
            int i;
            for (i = 0; i < 2; i++)
            {
                SensorConfig sensor = new SensorConfig
                {
                    PortName = $"COM{3 + i}",
                    BaudRate = 115200,
                    SlaveId = 248,
                    Name = $"传感器 {i + 1}",
                    CurveColor = colors[i % colors.Length],
                    Enabled = true,
                    IntervalMs = 500,
                    ShowOnChart = true
                };
                _sensors.Add(sensor);
            }
            RefreshSensorGrid();
        }

        private void RefreshSensorGrid()
        {
            if (_multiWs != null)
            {
                _multiWs.RefreshGrid(_sensors);
                foreach (SensorConfig s in _sensors)
                {
                    _multiWs.EnsureSeries(s);
                }
            }
        }

        private void OnMultiGridConfigChanged()
        {
            if (_multiWs == null)
            {
                return;
            }
            _multiWs.SyncGridToSensors(_sensors);
            foreach (SensorConfig s in _sensors)
            {
                _multiWs.EnsureSeries(s);
                if (s.ConcentrationSeries != null)
                {
                    s.ConcentrationSeries.Enabled = s.ShowOnChart;
                    s.ConcentrationSeries.Color = s.CurveColor;
                }
                _multiWs.ApplyTempSeriesVisibility(s);
            }
            SaveSensorsConfiguration();
            _uiDirty = true;
        }

        private void OnMultiColorClick()
        {
            if (_multiWs == null)
            {
                return;
            }
            List<int> rows = _multiWs.GetSelectedRowIndexes();
            if (rows.Count == 0 || rows[0] >= _sensors.Count)
            {
                return;
            }
            SensorConfig sensor = _sensors[rows[0]];
            using (ColorDialog cd = new ColorDialog())
            {
                cd.Color = sensor.CurveColor;
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    sensor.CurveColor = cd.Color;
                    if (sensor.ConcentrationSeries != null)
                    {
                        sensor.ConcentrationSeries.Color = cd.Color;
                    }
                    RefreshSensorGrid();
                    SaveSensorsConfiguration();
                }
            }
        }

        private void SetAllShowOnChart(bool show)
        {
            foreach (SensorConfig s in _sensors)
            {
                s.ShowOnChart = show;
                if (s.ConcentrationSeries != null)
                {
                    s.ConcentrationSeries.Enabled = show;
                }
                _multiWs?.ApplyTempSeriesVisibility(s);
            }
            RefreshSensorGrid();
            SaveSensorsConfiguration();
            _multiWs?.UpdateAggSeries(_sensors);
        }

        private void BtnReadFilterParams_Click(object sender, EventArgs e)
        {
            if (!_modbusProtocol.IsConnected)
            {
                MessageBox.Show("请先连接串口");
                return;
            }
            try
            {
                int window = _modbusProtocol.ReadHoldingRegister(0x0001);
                int coeffRaw = _modbusProtocol.ReadHoldingRegister(0x0002);

                numFilterWindow.Value = window;
                numFilterCoeff.Value = (decimal)(coeffRaw / 100.0);
                LogMessage($"读取滤波参数：窗口={window}，系数={coeffRaw}（{coeffRaw / 100.0:F2}）");
            }
            catch (Exception ex)
            {
                LogMessage($"读取滤波参数失败: {ex.Message}");
            }
        }
        private void BtnWriteFilterParams_Click(object sender, EventArgs e)
        {
            if (!_modbusProtocol.IsConnected)
            {
                MessageBox.Show("请先连接串口");
                return;
            }
            try
            {
                ushort window = (ushort)numFilterWindow.Value;
                ushort coeff = (ushort)(numFilterCoeff.Value * 100);

                _modbusProtocol.WriteSingleRegister(0x0001, window);
                _modbusProtocol.WriteSingleRegister(0x0002, coeff);
                LogMessage($"写入滤波参数：窗口={window}，系数={coeff}（{(coeff / 100.0):F2}）");
                RecOp("写滤波", "窗=" + window + " α=" + (coeff / 100.0).ToString("0.00"));
            }
            catch (Exception ex)
            {
                LogMessage($"写入滤波参数失败: {ex.Message}");
            }
        }

        private void BtnAddDevice_Click(object sender, EventArgs e)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "添加传感器";
                dlg.Size = new Size(340, 320);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                TextBox txtName = new TextBox { Location = new Point(120, 20), Width = 160, Text = "新传感器" };
                ComboBox cmbPort = new ComboBox { Location = new Point(120, 50), Width = 160, DataSource = ModbusASCIIProtocol.GetAvailablePorts() };
                NumericUpDown numBaud = new NumericUpDown { Location = new Point(120, 80), Width = 160, Minimum = 1200, Maximum = 921600, Value = 115200 };
                NumericUpDown numAddr = new NumericUpDown { Location = new Point(120, 110), Width = 160, Minimum = 1, Maximum = 249, Value = 248 };
                NumericUpDown numInterval = new NumericUpDown { Location = new Point(120, 140), Width = 160, Minimum = 50, Maximum = 60000, Value = 500 };
                Button btnColor = new Button { Location = new Point(120, 170), Width = 160, Text = "选择颜色", BackColor = Color.Green };
                Button btnOK = new Button { Location = new Point(120, 220), Width = 160, Text = "确定" };

                dlg.Controls.Add(new Label { Location = new Point(10, 20), Text = "名称:" });
                dlg.Controls.Add(txtName);
                dlg.Controls.Add(new Label { Location = new Point(10, 50), Text = "端口:" });
                dlg.Controls.Add(cmbPort);
                dlg.Controls.Add(new Label { Location = new Point(10, 80), Text = "波特率:" });
                dlg.Controls.Add(numBaud);
                dlg.Controls.Add(new Label { Location = new Point(10, 110), Text = "地址:" });
                dlg.Controls.Add(numAddr);
                dlg.Controls.Add(new Label { Location = new Point(10, 140), Text = "周期ms:" });
                dlg.Controls.Add(numInterval);
                dlg.Controls.Add(btnColor);
                dlg.Controls.Add(btnOK);
                Color selectedColor = Color.Black;
                btnColor.Click += (s, ev) =>
                {
                    using (ColorDialog cd = new ColorDialog())
                    {
                        if (cd.ShowDialog() == DialogResult.OK)
                        {
                            selectedColor = cd.Color;
                            btnColor.BackColor = selectedColor;
                        }
                    }
                };

                btnOK.Click += (s, ev) =>
                {
                    SensorConfig sensor = new SensorConfig
                    {
                        Name = txtName.Text,
                        PortName = cmbPort.Text,
                        BaudRate = (int)numBaud.Value,
                        SlaveId = (int)numAddr.Value,
                        IntervalMs = (int)numInterval.Value,
                        CurveColor = selectedColor,
                        Enabled = true,
                        ShowOnChart = true
                    };
                    _sensors.Add(sensor);
                    RefreshSensorGrid();
                    SaveSensorsConfiguration();
                    dlg.Close();
                };

                dlg.ShowDialog(this);
            }
        }

        private void BtnDeleteSelectedSensors_Click()
        {
            if (_multiWs == null)
            {
                return;
            }
            List<int> rows = _multiWs.GetSelectedRowIndexes();
            if (rows.Count == 0)
            {
                return;
            }
            if (MessageBox.Show($"删除选中的 {rows.Count} 个设备？", "确认", MessageBoxButtons.YesNo) != DialogResult.Yes)
            {
                return;
            }
            rows.Reverse();
            foreach (int idx in rows)
            {
                if (idx < 0 || idx >= _sensors.Count)
                {
                    continue;
                }
                SensorConfig sensor = _sensors[idx];
                _sensorMgr.Sns_DisconnectOne(sensor);
                _multiWs.RemoveSeries(sensor);
                _sensors.RemoveAt(idx);
            }
            RefreshSensorGrid();
            SaveSensorsConfiguration();
        }

        private async Task BtnConnectSelected_Click()
        {
            if (_multiWs == null)
            {
                return;
            }
            _multiWs.SyncGridToSensors(_sensors);
            List<int> rows = _multiWs.GetSelectedRowIndexes();
            foreach (int idx in rows)
            {
                if (idx >= 0 && idx < _sensors.Count)
                {
                    await _sensorMgr.Sns_ConnectOneAsync(_sensors[idx]);
                }
            }
            RefreshSensorGrid();
        }

        private void BtnDisconnectSelected_Click()
        {
            if (_multiWs == null)
            {
                return;
            }
            List<int> rows = _multiWs.GetSelectedRowIndexes();
            foreach (int idx in rows)
            {
                if (idx >= 0 && idx < _sensors.Count)
                {
                    _sensorMgr.Sns_DisconnectOne(_sensors[idx]);
                }
            }
            RefreshSensorGrid();
        }

        private async Task BtnConnectAll_Click(object sender, EventArgs e)
        {
            if (_multiWs != null)
            {
                _multiWs.SyncGridToSensors(_sensors);
            }
            if (!_isMultiMode && _chkMultiMode != null)
            {
                _chkMultiMode.Checked = true;
            }
            await _sensorMgr.Sns_ConnectAllAsync();
            RefreshSensorGrid();
            LogMessage("已连接全部启用的传感器");
        }

        private void ChkMultiMode_CheckedChanged(object sender, EventArgs e)
        {
            _isMultiMode = _chkMultiMode != null && _chkMultiMode.Checked;
            _state.IsMultiMode = _isMultiMode;

            switch (_isMultiMode)
            {
                case true:
                    StopSingleSession();
                    if (_deviceHostPanel != null)
                    {
                        _deviceHostPanel.Host_Stop();
                    }
                    foreach (Series s in chartConcentration.Series)
                    {
                        if (!s.Name.EndsWith("_浓度") && !s.Name.EndsWith("_温度"))
                        {
                            s.Enabled = false;
                        }
                    }
                    foreach (SensorConfig sensor in _sensors)
                    {
                        _multiWs?.EnsureSeries(sensor);
                    }
                    if (tabPageMulti != null)
                    {
                        EnsureMultiSensorTab();
                        if (tabControl1.TabPages.Contains(tabPageMulti))
                        {
                            tabControl1.SelectedTab = tabPageMulti;
                            LayoutMultiPage();
                        }
                    }
                    break;
                default:
                    _sensorMgr?.Sns_DisconnectAll();
                    foreach (SensorConfig sensor in _sensors)
                    {
                        if (sensor.ConcentrationSeries != null)
                        {
                            sensor.ConcentrationSeries.Enabled = false;
                        }
                    }
                    foreach (Series s in chartConcentration.Series)
                    {
                        if (!s.Name.EndsWith("_浓度") && !s.Name.EndsWith("_温度"))
                        {
                            s.Enabled = true;
                        }
                    }
                    break;
            }
            RefreshSensorGrid();
            RefreshAppStatus();
            SaveAppConfig();
        }

        private void BtnExportMultiCsv_Click()
        {
            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "CSV|*.csv";
                    sfd.FileName = $"多传感器数据_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                    if (sfd.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }
                    MultiSensorExport.Exp_WriteWideCsv(sfd.FileName, _sensors);
                    LogMessage($"多传感器数据已导出: {sfd.FileName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "导出失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LogMessage($"导出多传感器数据失败: {ex.Message}");
            }
        }

        private void BtnDisconnectAll_Click(object sender, EventArgs e)
        {
            _sensorMgr.Sns_DisconnectAll();
            RefreshSensorGrid();
            LogMessage("已断开所有传感器");
        }

        private async void btnScanDevice_Click(object sender, EventArgs e)
        {
            if (!_modbusProtocol.IsConnected)
            {
                MessageBox.Show("请先连接串口", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnScanDevice.Enabled = false;
            LogMessage("开始扫描设备地址...");

            // 后台扫描，避免卡 UI
            int? foundAddr = await Task.Run(() => _modbusProtocol.ScanDeviceAddress(1, 247));

            if (foundAddr.HasValue)
            {
                // 更新从站地址控件
                numSlaveId.Value = foundAddr.Value;
                LogMessage($"扫描完成：找到设备地址 {foundAddr.Value}");

                // 重新连接到新地址
                StopMonitoring();
                _modbusProtocol.Disconnect();
                if (_portGuard != null)
                {
                    _portGuard.Release(_singleHeldPort, t_PortOwner.Single);
                }
                _singleHeldPort = string.Empty;

                string port = cmbPort.Text;
                int baud = int.Parse(cmbBaudRate.Text);
                Parity parity = GetParity(cmbParity.Text);
                int dataBits = GetDataBits(cmbDataBits.Text);
                StopBits stopBits = GetStopBits(cmbStopBits.Text);
                string reason;
                if ((_portGuard != null) && !_portGuard.TryAcquire(port, t_PortOwner.Single, out reason))
                {
                    MessageBox.Show(reason, "串口占用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateUIAfterDisconnect();
                    return;
                }

                if (_modbusProtocol.Connect(port, baud, parity, dataBits, stopBits, foundAddr.Value))
                {
                    _singleHeldPort = port;
                    UpdateUIAfterConnect();
                    LogMessage($"已使用新地址 {foundAddr.Value} 重新连接");
                }
                else if (_portGuard != null)
                {
                    _portGuard.Release(port, t_PortOwner.Single);
                    UpdateUIAfterDisconnect();
                }
            }
            else
            {
                LogMessage("扫描完成：未找到设备地址");
            }
            btnScanDevice.Enabled = true;
        }

        private void BtnToggleAllAvgLines_Click(object sender, EventArgs e)
        {
            _avgLinesVisible = !_avgLinesVisible;
            foreach (var line in _avgLineAnnotations)
                line.Visible = _avgLinesVisible;
            foreach (var text in _avgTextAnnotations)
                text.Visible = _avgLinesVisible;

            btnToggleAllAvgLines.Text = _avgLinesVisible ? "隐藏所有平均线" : "显示所有平均线";
            LogMessage(_avgLinesVisible ? "已显示所有平均值线" : "已隐藏所有平均值线");
        }
        // private bool _avgLinesVisible = true;  // 初始为可见

        /*private void BtnToggleAllAvgLines_Click(object sender, EventArgs e)
        {
            _avgLinesVisible = !_avgLinesVisible;

            // 批量控制所有动态生成的平均值线和标注
            foreach (var line in _avgLineAnnotations)
                line.Visible = _avgLinesVisible;
            foreach (var text in _avgTextAnnotations)
                text.Visible = _avgLinesVisible;

            btnToggleAllAvgLines.Text = _avgLinesVisible ? "隐藏所有平均线" : "显示所有平均线";
            LogMessage(_avgLinesVisible ? "已显示所有平均值线" : "已隐藏所有平均值线");
        }*/

        /*private void ChartConcentration_SelectionRangeChanged(object sender, CursorEventArgs e)
        {
            try
            {
                var area = chartConcentration.ChartAreas[0];

                // 使用事件提供的新选择范围
                double xMin = e.NewSelectionStart;
                double xMax = e.NewSelectionEnd;

                if (xMin >= xMax)
                {
                    LogMessage("无效的框选范围，请从左到右拖拽");
                    return;
                }

                // 后续代码保持不变……
                DateTime startTime = DateTime.FromOADate(xMin);
                DateTime endTime = DateTime.FromOADate(xMax);

                lock (_dataLock)
                {
                    var selectedData = new List<double>();
                    for (int i = 0; i < _timeStamps.Count; i++)
                    {
                        if (_timeStamps[i] >= startTime && _timeStamps[i] <= endTime)
                            selectedData.Add(_concentrationData[i]);
                    }

                    if (selectedData.Count == 0)
                    {
                        LogMessage("框选范围内无有效数据");
                        return;
                    }

                    double avgValue = selectedData.Average();

                    // 颜色循环
                    Color lineColor = _avgLineColors[_avgLineColorIndex % _avgLineColors.Length];
                    _avgLineColorIndex++;

                    // 创建平均线
                    LineAnnotation newLine = new LineAnnotation()
                    {
                        AxisX = area.AxisX,
                        AxisY = area.AxisY,
                        LineColor = lineColor,
                        LineWidth = 2,
                        LineDashStyle = ChartDashStyle.Dash,
                        X = xMin,
                        Width = xMax - xMin,
                        Y = avgValue,
                        Height = 0,
                        Visible = true
                    };
                    chartConcentration.Annotations.Add(newLine);
                    _avgLineAnnotations.Add(newLine);

                    // 创建文本标注
                    TextAnnotation newText = new TextAnnotation()
                    {
                        AxisX = area.AxisX,
                        AxisY = area.AxisY,
                        Text = $"平均值: {avgValue:F3}",
                        ForeColor = lineColor,
                        Font = new Font("Arial", 10, FontStyle.Bold),
                        X = xMax, // 放在框选范围右侧
                        Y = avgValue,
                        Visible = true
                    };
                    chartConcentration.Annotations.Add(newText);
                    _avgTextAnnotations.Add(newText);

                    LogMessage($"第{_avgLineAnnotations.Count}条平均值线添加完成：{avgValue:F3}，数据点数：{selectedData.Count}");
                }
            }
            catch (Exception ex)
            {
                LogMessage($"添加平均值线失败: {ex.Message}");
            }
        }*/















        private ChartArea GetMainChartArea()
        {
            if (chartConcentration.ChartAreas.Count == 0)
            {
                chartConcentration.ChartAreas.Add(new ChartArea("ConcentrationArea"));
            }
            return chartConcentration.ChartAreas[0];
        }

        private void InitializeProtocol()
        {
            _modbusProtocol = new ModbusASCIIProtocol();
            _modbusProtocol.LogMessage += OnLogMessage;
            _modbusProtocol.ConnectionChanged += OnConnectionChanged;
        }

        private void InitializeChart()
        {
            chartConcentration.SuspendLayout();
            try
            {
                // 先准备新区，避免 Clear 后短时间为空触发 ChartAreas[0] 越界
                ChartArea concentrationArea = new ChartArea("ConcentrationArea")
                {
                    BackColor = Color.White,
                    BorderColor = UiTheme.Border,
                    AxisX = {
                        Title = "时间",
                        TitleForeColor = UiTheme.TextMuted,
                        LabelStyle = { Format = "HH:mm:ss", ForeColor = UiTheme.TextMuted },
                        IntervalType = DateTimeIntervalType.Seconds,
                        MajorGrid = { LineColor = UiTheme.GridLine },
                        MinorGrid = { Enabled = false },
                        LineColor = UiTheme.Border
                    },
                    AxisY = {
                        Title = "浓度值",
                        TitleForeColor = UiTheme.Accent,
                        LabelStyle = { ForeColor = UiTheme.Accent },
                        IsStartedFromZero = false,
                        MajorGrid = { LineColor = UiTheme.GridLine },
                        MinorGrid = { Enabled = false },
                        LineColor = UiTheme.Border
                    },
                    AxisY2 = {
                        Enabled = AxisEnabled.True,
                        Title = "温度 ℃",
                        TitleForeColor = Color.FromArgb(52, 120, 180),
                        LabelStyle = { ForeColor = Color.FromArgb(52, 120, 180) },
                        Minimum = 20,
                        Maximum = 40,
                        Interval = 2,
                        MajorGrid = { Enabled = false },
                        LineColor = UiTheme.Border
                    },
                    CursorX = { IsUserEnabled = true, IsUserSelectionEnabled = true, LineColor = UiTheme.Danger },
                    CursorY = { IsUserEnabled = true, IsUserSelectionEnabled = true, LineColor = UiTheme.Accent }
                };

                chartConcentration.Series.Clear();
                chartConcentration.Annotations.Clear();
                chartConcentration.ChartAreas.Clear();
                chartConcentration.ChartAreas.Add(concentrationArea);

                ChartArea area0 = chartConcentration.ChartAreas[0];
                area0.AxisX.ScaleView.Zoomable = true;
                area0.AxisY.ScaleView.Zoomable = true;

            _verticalMarkerSeries = new Series("VerticalMarkers")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.Red,
                BorderWidth = 3,
                XValueType = ChartValueType.DateTime,
                IsVisibleInLegend = false,
                Enabled = true
            };
            chartConcentration.Series.Add(_verticalMarkerSeries);

            // 存放所有平均线的 Series（每个范围单独一条水平线段）
            _rangeAvgSeries = new Series("RangeAvgLines")
            {
                ChartType = SeriesChartType.FastLine,
                BorderWidth = 3,
                XValueType = ChartValueType.DateTime,
                IsVisibleInLegend = false,
                Enabled = true
            };
            chartConcentration.Series.Add(_rangeAvgSeries);
            Series concentrationSeries = new Series("原始浓度")
            {
                ChartType = SeriesChartType.Spline,
                Color = Color.FromArgb(28, 49, 68),
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                ToolTip = "#VALX{HH:mm:ss}\n浓度: #VALY{F2}ppm",
                YAxisType = AxisType.Primary
            };
            chartConcentration.Series.Add(concentrationSeries);

            _medianExpSeries = new Series("中值+一阶滞后")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.FromArgb(31, 111, 139),
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                MarkerStyle = MarkerStyle.None,
                Enabled = false,
                YAxisType = AxisType.Primary,
                ChartArea = "ConcentrationArea"
            };
            chartConcentration.Series.Add(_medianExpSeries);

            _kalmanSeries = new Series("卡尔曼滤波")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.FromArgb(196, 90, 60),
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                MarkerStyle = MarkerStyle.None,
                Enabled = false,
                YAxisType = AxisType.Primary,
                ChartArea = "ConcentrationArea"
            };
            chartConcentration.Series.Add(_kalmanSeries);

            _medianKalmanSeries = new Series("中值+卡尔曼")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.FromArgb(39, 128, 84),
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                MarkerStyle = MarkerStyle.None,
                Enabled = false,
                YAxisType = AxisType.Primary,
                ChartArea = "ConcentrationArea"
            };
            chartConcentration.Series.Add(_medianKalmanSeries);

            // 温度曲线（初始隐藏）
            _temperatureSeries = new Series("温度")
            {
                ChartType = SeriesChartType.Spline,
                Color = Color.Orange,
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                MarkerStyle = MarkerStyle.Square,
                MarkerSize = 3,
                MarkerColor = Color.Orange,
                ToolTip = "#VALX{HH:mm:ss}\n温度: #VALY{F2}°C",
                Enabled = false,
                YAxisType = AxisType.Secondary
            };
            chartConcentration.Series.Add(_temperatureSeries);

            // 添加统计信息标注
            _statisticsAnnotation = new TextAnnotation()
            {
                Text = "",
                Visible = false,
                X = 5,
                Y = 5,
                Font = new Font("Arial", 10),
                ForeColor = Color.DarkBlue,
                BackColor = Color.FromArgb(200, 255, 255, 255),
                LineColor = Color.Gray,
                Alignment = ContentAlignment.TopLeft,
                IsMultiline = true
            };
            chartConcentration.Annotations.Add(_statisticsAnnotation);

            // 添加十字线标注
            CalloutAnnotation crosshairAnnotation = new CalloutAnnotation()
            {
                Name = "Crosshair",
                Visible = false,
                Font = new Font("Arial", 8),
                ForeColor = Color.DarkGreen,
                BackColor = Color.LightYellow,
                LineColor = Color.Green
            };
            chartConcentration.Annotations.Add(crosshairAnnotation);

            // 初始化数值框
            numYAxisMin.Value = 0;
            numYAxisMax.Value = 100;
            if (cmbChartType.Items.Count > 0)
            {
                cmbChartType.SelectedIndex = 0;
            }
            // 添加到 chartConcentration.Series 的合适位置，例如在温度曲线之后
            _correctedConcSeries = new Series("温度修正浓度")
            {
                ChartType = SeriesChartType.Spline,
                Color = Color.DarkViolet,
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                YAxisType = AxisType.Primary,
                Enabled = false
            };
            chartConcentration.Series.Add(_correctedConcSeries);

            //
            // 在 _correctedConcSeries 之后添加
            _simFilterSeries = new Series("模拟滤波")
            {
                ChartType = SeriesChartType.FastLine,
                Color = Color.DarkGreen,
                BorderWidth = 2,
                XValueType = ChartValueType.DateTime,
                YAxisType = AxisType.Primary,
                Enabled = false
            };
            chartConcentration.Series.Add(_simFilterSeries);


            // 添加鼠标移动事件
            chartConcentration.MouseMove += ChartConcentration_MouseMove;

            // 添加右键菜单
            ContextMenuStrip chartContextMenu = new ContextMenuStrip();
            chartContextMenu.Items.Add("复制数据到剪贴板", null, CopyChartDataToClipboard);
            chartContextMenu.Items.Add("显示/隐藏网格线", null, ToggleGridLines);
            chartContextMenu.Items.Add("显示/隐藏标记点", null, ToggleMarkers);
            chartConcentration.ContextMenuStrip = chartContextMenu;

            // 放在 InitializeChart() 方法的末尾
            // 平均值参考线（水平直线）
            /* LineAnnotation avgLineAnnotation = new LineAnnotation()
             {
                 Name = "AvgLine",
                 AxisX = chartConcentration.ChartAreas[0].AxisX,
                 AxisY = chartConcentration.ChartAreas[0].AxisY,
                 LineColor = Color.Red,
                 LineWidth = 2,
                 LineDashStyle = ChartDashStyle.Dash,
                 Visible = false
             };
             chartConcentration.Annotations.Add(avgLineAnnotation);

             // 平均值数值标注
             TextAnnotation avgTextAnnotation = new TextAnnotation()
             {
                 Name = "AvgText",
                 AxisX = chartConcentration.ChartAreas[0].AxisX,
                 AxisY = chartConcentration.ChartAreas[0].AxisY,
                 Text = "",
                 ForeColor = Color.Red,
                 Font = new Font("Arial", 10, FontStyle.Bold),
                 Visible = false
             };
             chartConcentration.Annotations.Add(avgTextAnnotation);*/
            //chartConcentration.SelectionRangeChanged += ChartConcentration_SelectionRangeChanged;
            }
            finally
            {
                chartConcentration.ResumeLayout();
            }
        }

        private void ChartConcentration_SelectionRangeChanged(object sender, CursorEventArgs e)
        {
            try
            {
                var area = chartConcentration.ChartAreas[0];

                double xMin = e.NewSelectionStart;
                double xMax = e.NewSelectionEnd;

                // ① 过滤无效值（单击、误触、缩放导致）
                if (double.IsNaN(xMin) || double.IsNaN(xMax) ||
                    double.IsInfinity(xMin) || double.IsInfinity(xMax))
                {
                    // 这类情况不提示，避免刷屏，直接忽略
                    return;
                }

                // ② 检查拖拽方向与最小有效范围
                if (xMax - xMin < 0.0001)  // 拖拽幅度太小，忽略
                {
                    LogMessage("框选范围太小或方向错误，请从左到右拖拽明显一段区域");
                    return;
                }

                if (xMin >= xMax)
                {
                    LogMessage("无效的框选范围，请从左到右拖拽");
                    return;
                }

                DateTime startTime = DateTime.FromOADate(xMin);
                DateTime endTime = DateTime.FromOADate(xMax);

                lock (_dataLock)
                {
                    // 筛选范围内的浓度数据
                    var selectedData = new List<double>();
                    for (int i = 0; i < _timeStamps.Count; i++)
                    {
                        if (_timeStamps[i] >= startTime && _timeStamps[i] <= endTime)
                        {
                            selectedData.Add(_concentrationData[i]);
                        }
                    }

                    if (selectedData.Count == 0)
                    {
                        LogMessage("框选范围内无有效数据，请框选有曲线的区域");
                        return;
                    }

                    double avgValue = selectedData.Average();

                    Color lineColor = _avgLineColors[_avgLineColorIndex % _avgLineColors.Length];
                    _avgLineColorIndex++;

                    // 画线
                    LineAnnotation newLine = new LineAnnotation()
                    {
                        AxisX = area.AxisX,
                        AxisY = area.AxisY,
                        LineColor = lineColor,
                        LineWidth = 2,
                        LineDashStyle = ChartDashStyle.Dash,
                        X = xMin,
                        Width = xMax - xMin,
                        Y = avgValue,
                        Height = 0,
                        Visible = true
                    };
                    chartConcentration.Annotations.Add(newLine);
                    _avgLineAnnotations.Add(newLine);

                    TextAnnotation newText = new TextAnnotation()
                    {
                        AxisX = area.AxisX,
                        AxisY = area.AxisY,
                        Text = $"平均值: {avgValue:F3}",
                        ForeColor = lineColor,
                        Font = new Font("Arial", 10, FontStyle.Bold),
                        X = xMax,
                        Y = avgValue,
                        Visible = true
                    };
                    chartConcentration.Annotations.Add(newText);
                    _avgTextAnnotations.Add(newText);

                    LogMessage($"第{_avgLineAnnotations.Count}条平均值线添加完成：{avgValue:F3}，数据点：{selectedData.Count}");
                }
            }
            catch (Exception ex)
            {
                LogMessage($"添加平均值线失败: {ex.Message}");
            }
        }

        private void UpdateCorrectedConcentrationDisplay()
        {
            if (textBox1 == null) return;

            if (_timeStamps.Count == 0)
            {
                textBox1.Text = "-";
                return;
            }

            int lastIdx = _timeStamps.Count - 1;
            double raw = _concentrationData[lastIdx];
            double temp = _temperatureData[lastIdx];
            double corrected = ApplyTemperatureCorrection(raw, temp);

            textBox1.Text = corrected.ToString("F2");
            // 修正启用时文字变为紫色，未启用时恢复默认颜色
            textBox1.ForeColor = _enableTempCorrection ? Color.DarkViolet : SystemColors.ControlText;
        }

        private void btnClearAllAvgLines_Click(object sender, EventArgs e)
        {
            try
            {
                // 清除平均线 Series
                _rangeAvgSeries.Points.Clear();
                _rangeColors.Clear();
                _rangeColorIndex = 0;

                // 清除平均值文本标注
                foreach (var txt in _avgTextAnnotations)
                    chartConcentration.Annotations.Remove(txt);
                _avgTextAnnotations.Clear();

                // 清除峰峰值文本标注
                foreach (var txt in _peakToPeakAnnotations)
                    chartConcentration.Annotations.Remove(txt);
                _peakToPeakAnnotations.Clear();

                // 重置原始浓度数据点颜色
                Series concentrationSeries = chartConcentration.Series["原始浓度"];
                foreach (DataPoint pt in concentrationSeries.Points)
                {
                    pt.Color = Color.Black;
                    pt.MarkerColor = Color.Black;
                }

                // 清除临时标记线
                _verticalMarkerSeries.Points.Clear();
                _clickPoint1 = null;

                LogMessage("已清除所有平均值线、峰峰值标注和点颜色");
            }
            catch (Exception ex)
            {
                LogMessage($"清除失败: {ex.Message}");
            }
        }
        //
        // 清除平均值线
        /* private void btnClearAvgLine_Click(object sender, EventArgs e)
         {
             var avgLine = chartConcentration.Annotations["AvgLine"];
             var avgText = chartConcentration.Annotations["AvgText"];
             if (avgLine != null) avgLine.Visible = false;
             if (avgText != null) avgText.Visible = false;
             LogMessage("已清除平均值参考线");
         }*/

        // 显示/隐藏平均值线
        /* private void btnToggleAvgLine_Click(object sender, EventArgs e)
         {
             var avgLine = chartConcentration.Annotations["AvgLine"];
             var avgText = chartConcentration.Annotations["AvgText"];
             if (avgLine != null) avgLine.Visible = !avgLine.Visible;
             if (avgText != null) avgText.Visible = !avgText.Visible;
             LogMessage(avgLine.Visible ? "已显示平均值参考线" : "已隐藏平均值参考线");
         }*/

        private void InitializeFilterChart()
        {
            chartFilterResults.SuspendLayout();
            try
            {
                ChartArea filterArea = new ChartArea("FilterArea")
                {
                    AxisX = {
                        Title = "时间",
                        LabelStyle = { Format = "HH:mm:ss" },
                        IntervalType = DateTimeIntervalType.Seconds,
                        MajorGrid = { LineColor = Color.LightGray }
                    },
                    AxisY = {
                        Title = "浓度值",
                        IsStartedFromZero = false,
                        MajorGrid = { LineColor = Color.LightGray }
                    }
                };

                chartFilterResults.Series.Clear();
                chartFilterResults.ChartAreas.Clear();
                chartFilterResults.ChartAreas.Add(filterArea);

                // 原始数据系列
                Series rawSeries = new Series("原始数据")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = Color.Black,
                    BorderWidth = 1,
                    XValueType = ChartValueType.DateTime
                };
                chartFilterResults.Series.Add(rawSeries);

                // 滤波结果系列
                Series filter1Series = new Series("中值+一阶滞后")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = Color.Blue,
                    BorderWidth = 2,
                    XValueType = ChartValueType.DateTime,
                    Enabled = false
                };
                chartFilterResults.Series.Add(filter1Series);

                Series filter2Series = new Series("卡尔曼滤波")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = Color.Red,
                    BorderWidth = 2,
                    XValueType = ChartValueType.DateTime,
                    Enabled = false
                };
                chartFilterResults.Series.Add(filter2Series);

                Series filter3Series = new Series("中值+卡尔曼")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = Color.Green,
                    BorderWidth = 2,
                    XValueType = ChartValueType.DateTime,
                    Enabled = false
                };
                chartFilterResults.Series.Add(filter3Series);
            }
            finally
            {
                chartFilterResults.ResumeLayout();
            }
        }

        private void InitializeFilters()
        {
            // 初始化滤波器
            _medianExpFilter = new MedianExponentialFilter();
            _kalmanFilter = new KalmanFilter();
            _medianKalmanFilter = new MedianKalmanFilter();

            // 初始化参数
            numMedianWindow.Value = 3;
            numAlpha.Value = 0.2m;
            numKalmanQ.Value = 0.0001m;
            numKalmanR.Value = 0.06m;
            numMedianKalmanWindow.Value = 3;
            numMedianKalmanQ.Value = 0.0001m;
            numMedianKalmanR.Value = 0.06m;

            // 初始化显示
            lblMedianExpStats.Text = "中值+一阶滞后: 等待数据...";
            lblKalmanStats.Text = "卡尔曼滤波: 等待数据...";
            lblMedianKalmanStats.Text = "中值+卡尔曼: 等待数据...";
        }

        private void SyncFilterPipe()
        {
            if (_filterPipe == null)
            {
                return;
            }
            _filterPipe.Flt_Init(
                (int)numMedianWindow.Value,
                (double)numAlpha.Value,
                (double)numKalmanQ.Value,
                (double)numKalmanR.Value,
                (int)numMedianKalmanWindow.Value,
                (double)numMedianKalmanQ.Value,
                (double)numMedianKalmanR.Value);
        }

        private void InitializeDefaultValues()
        {
            cmbBaudRate.SelectedItem = "115200";
            cmbParity.SelectedItem = "None";
            cmbDataBits.SelectedItem = "8";
            cmbStopBits.SelectedItem = "One";
            numSlaveId.Value = 248;
            txtCustomMessage.Text = ":1103000A0001A9";
            numMonitorInterval.Value = 500;
            numGasConcentration.Value = 50;
        }

        private void LoadPorts()
        {
            try
            {
                cmbPort.Items.Clear();
                string[] ports = ModbusASCIIProtocol.GetAvailablePorts();

                if (ports.Length == 0)
                {
                    cmbPort.Items.Add("未检测到串口");
                    cmbPort.SelectedIndex = 0;
                    cmbPort.Enabled = btnConnect.Enabled = false;
                    LogMessage("未检测到可用的串口");
                }
                else
                {
                    cmbPort.Items.AddRange(ports);
                    cmbPort.SelectedIndex = 0;
                    cmbPort.Enabled = btnConnect.Enabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"获取串口列表失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"获取串口列表失败: {ex.Message}");
            }
        }
        #region 串口连接相关方法

        private void btnRefreshPorts_Click(object sender, EventArgs e) => LoadPorts();

        private void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (_modbusProtocol.IsConnected)
                {
                    _wantSingle = false;
                    LinkWatch.Lw_Reset(_singleWatch);
                    StopMonitoring();
                    _modbusProtocol.Disconnect();
                    if (_portGuard != null)
                    {
                        _portGuard.Release(_singleHeldPort, t_PortOwner.Single);
                    }
                    _singleHeldPort = string.Empty;
                    UpdateUIAfterDisconnect();
                    RefreshAppStatus();
                }
                else
                {
                    string portName = cmbPort.SelectedItem?.ToString();
                    if (string.IsNullOrEmpty(portName) || portName == "未检测到串口")
                    {
                        MessageBox.Show("请选择有效的串口", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (!int.TryParse(cmbBaudRate.Text, out int baudRate))
                    {
                        MessageBox.Show("波特率设置错误", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    // 防止与多传感器 / 718 同时打开同一端口
                    string reason;
                    if ((_portGuard != null) && !_portGuard.TryAcquire(portName, t_PortOwner.Single, out reason))
                    {
                        MessageBox.Show(reason, "串口占用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        LogMessage("连接被阻止: " + reason);
                        return;
                    }

                    Parity parity = GetParity(cmbParity.Text);
                    int dataBits = GetDataBits(cmbDataBits.Text);
                    StopBits stopBits = GetStopBits(cmbStopBits.Text);
                    int slaveId = (int)numSlaveId.Value;

                    LogMessage($"正在连接串口: {portName}, 波特率: {baudRate}, 从站地址: {slaveId}");

                    if (_modbusProtocol.Connect(portName, baudRate, parity, dataBits, stopBits, slaveId))
                    {
                        _singleHeldPort = portName;
                        _wantSingle = true;
                        _savedPort = portName;
                        _savedBaud = baudRate;
                        _savedParity = parity;
                        _savedDataBits = dataBits;
                        _savedStopBits = stopBits;
                        _savedSlaveId = slaveId;
                        LinkWatch.Lw_NoteOk(_singleWatch);
                        UpdateUIAfterConnect();
                        SaveAppConfig();
                        RefreshAppStatus();
                    }
                    else if (_portGuard != null)
                    {
                        _portGuard.Release(portName, t_PortOwner.Single);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"连接失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"连接失败: {ex.Message}");
            }
        }

        private bool TryReconnectSingle()
        {
            bool ok = false;
            switch (_wantSingle ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    switch (LinkWatch.Lw_CanRetry(_singleWatch) ? 1 : 0)
                    {
                        case 0:
                            break;
                        default:
                            LinkWatch.Lw_BeginRetry(_singleWatch);
                            _uiDirty = true;
                            try
                            {
                                string reason;
                                if ((_portGuard != null) &&
                                    !_portGuard.TryAcquire(_savedPort, t_PortOwner.Single, out reason))
                                {
                                    LinkWatch.Lw_NoteRetryFail(_singleWatch);
                                    _rateLog.LogThrottled("re_single", reason);
                                    break;
                                }
                                ok = _modbusProtocol.Connect(
                                    _savedPort, _savedBaud, _savedParity,
                                    _savedDataBits, _savedStopBits, _savedSlaveId);
                                switch (ok ? 1 : 0)
                                {
                                    case 1:
                                        _singleHeldPort = _savedPort;
                                        LinkWatch.Lw_NoteRetryOk(_singleWatch);
                                        _rateLog.Log("串口已重连 " + _savedPort);
                                        if (IsHandleCreated)
                                        {
                                            BeginInvoke(new Action(() =>
                                            {
                                                UpdateUIAfterConnect();
                                                RefreshAppStatus();
                                            }));
                                        }
                                        break;
                                    default:
                                        LinkWatch.Lw_NoteRetryFail(_singleWatch);
                                        _rateLog.LogThrottled("re_single",
                                            "重连失败 " + LinkWatch.Lw_Text(_singleWatch));
                                        if (IsHandleCreated)
                                        {
                                            BeginInvoke(new Action(RefreshAppStatus));
                                        }
                                        break;
                                }
                            }
                            catch (Exception ex)
                            {
                                LinkWatch.Lw_NoteRetryFail(_singleWatch);
                                _rateLog.LogThrottled("re_single", "重连异常: " + ex.Message);
                            }
                            break;
                    }
                    break;
            }
            return ok;
        }

        private Parity GetParity(string parityText)
        {
            try { return (Parity)Enum.Parse(typeof(Parity), parityText); }
            catch { return Parity.None; }
        }

        private int GetDataBits(string dataBitsText)
        {
            return int.TryParse(dataBitsText, out int result) ? result : 8;
        }

        private StopBits GetStopBits(string stopBitsText)
        {
            try { return (StopBits)Enum.Parse(typeof(StopBits), stopBitsText); }
            catch { return StopBits.One; }
        }

        private void UpdateUIAfterConnect()
        {
            RecOp("连接", "单传感器 " + (cmbPort.Text ?? "") + " @" + numSlaveId.Value);
            btnConnect.Text = "断开连接";
            btnConnect.BackColor = Color.FromArgb(178, 58, 52);
            btnConnect.ForeColor = Color.White;
            btnConnect.FlatStyle = FlatStyle.Flat;
            btnConnect.FlatAppearance.BorderSize = 0;
            UpdateConnectionStatus(true);
        }

        private void UpdateUIAfterDisconnect()
        {
            RecOp("断开", "单传感器");
            btnConnect.Text = "连接";
            btnConnect.BackColor = Color.FromArgb(31, 111, 139);
            btnConnect.ForeColor = Color.White;
            btnConnect.FlatStyle = FlatStyle.Flat;
            btnConnect.FlatAppearance.BorderSize = 0;
            UpdateConnectionStatus(false);
        }

        private void UpdateConnectionStatus(bool connected)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool>(UpdateConnectionStatus), connected);
                return;
            }

            if (connected)
            {
                lblStatus.Text = "● 已连接";
                lblStatus.ForeColor = Color.FromArgb(39, 128, 84);
            }
            else
            {
                lblStatus.Text = "○ 未连接";
                lblStatus.ForeColor = Color.FromArgb(178, 58, 52);
            }

            btnStartMonitor.Enabled = connected;
            btnStopMonitor.Enabled = connected && (_monitorSvc != null && _monitorSvc.Mon_IsRunning);
            btnReadConcentration.Enabled = connected;
            btnReadTemperature.Enabled = connected;
            btnReadZeroPoint.Enabled = connected;
            btnReadFullScale.Enabled = connected;
            btnCalibrateZero.Enabled = connected;
            btnCalibrateFullScale.Enabled = connected;
            btnSendCustom.Enabled = connected;

            if (!connected)
            {
                StopMonitoring();
                btnStartMonitor.Text = "开始监控";
                btnStopMonitor.Enabled = false;
            }
        }

        private void OnConnectionChanged(bool connected)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool>(OnConnectionChanged), connected);
                return;
            }
            UpdateConnectionStatus(connected);
        }

        #endregion

        #region 数据读取方法

        private void btnReadConcentration_Click(object sender, EventArgs e) => ReadConcentration();

        private void ReadConcentration()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                double concentration = _modbusProtocol.ReadConcentration();

                txtConcentration.Text = concentration.ToString("F2");
                txtConcentration1.Text = concentration.ToString("F2");
                AddDataPoint(concentration, 0);
                ProcessFilterData(concentration); // 处理滤波数据
                UpdateDataGridView();
                UpdateChart();
                UpdateFilterDataGridView();
                UpdateFilterChart();
                UpdateFilterStatistics();

                LogMessage($"读取浓度成功: {concentration:F2}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取浓度失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"读取浓度失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void btnReadTemperature_Click(object sender, EventArgs e) => ReadTemperature();

        private void ReadTemperature()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                double temperature = _modbusProtocol.ReadTemperature();

                txtTemperature.Text = temperature.ToString("F2");
                txtTemperature1.Text = temperature.ToString("F2");
                AddDataPoint(temperature, 1);
                UpdateDataGridView();
                UpdateChart();

                LogMessage($"读取温度成功: {temperature:F2}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取温度失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"读取温度失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void btnReadZeroPoint_Click(object sender, EventArgs e) => ReadZeroPoint();

        private void ReadZeroPoint()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var result = _modbusProtocol.ReadZeroPointIntensity();

                txtZeroPointHex.Text = result.hexValue;
                txtZeroPointDec.Text = result.rawValue.ToString();

                LogMessage($"读取零点强度成功 - 16进制: {result.hexValue}, 10进制: {result.rawValue}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取零点强度失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"读取零点强度失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void btnReadFullScale_Click(object sender, EventArgs e) => ReadFullScale();

        private void ReadFullScale()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var result = _modbusProtocol.ReadFullScaleIntensity();

                txtFullScaleHex.Text = result.hexValue;
                txtFullScaleDec.Text = result.rawValue.ToString();

                LogMessage($"读取满量程强度成功 - 16进制: {result.hexValue}, 10进制: {result.rawValue}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取满量程强度失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"读取满量程强度失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        #endregion

        #region 校准方法

        private void btnCalibrateZero_Click(object sender, EventArgs e) => CalibrateZeroPoint();

        private void CalibrateZeroPoint()
        {
            try
            {
                var result = MessageBox.Show("确认要进行零点校准吗？\n此操作将向设备发送校准指令。",
                    "零点校准确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes) return;

                Cursor = Cursors.WaitCursor;

                if (_modbusProtocol.CalibrateZeroPoint())
                {
                    MessageBox.Show("零点校准成功完成！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LogMessage("零点校准成功完成");
                    RecOp("校准", "零点成功");
                    ReadZeroPoint();
                }
                else
                {
                    MessageBox.Show("零点校准失败，请检查设备连接和状态。", "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    LogMessage("零点校准失败");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"零点校准失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"零点校准失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void btnCalibrateFullScale_Click(object sender, EventArgs e) => CalibrateFullScale();

        private void CalibrateFullScale()
        {
            try
            {
                double gasConcentration = (double)numGasConcentration.Value;

                var result = MessageBox.Show($"确认要进行满量程校准吗？\n标气浓度: {gasConcentration} ppm\n此操作将向设备发送校准指令。",
                    "满量程校准确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes) return;

                Cursor = Cursors.WaitCursor;

                if (_modbusProtocol.CalibrateFullScale(gasConcentration))
                {
                    MessageBox.Show("满量程校准成功完成！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LogMessage("满量程校准成功完成");
                    RecOp("校准", "满量程成功 ppm=" + gasConcentration.ToString("0.0"));
                    ReadFullScale();
                }
                else
                {
                    MessageBox.Show("满量程校准失败，请检查设备连接和状态。", "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    LogMessage("满量程校准失败");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"满量程校准失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"满量程校准失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        #endregion

        #region 手动调试方法

        private void btnSendCustom_Click(object sender, EventArgs e)
        {
            try
            {
                string message = txtCustomMessage.Text.Trim();
                if (string.IsNullOrEmpty(message))
                {
                    MessageBox.Show("请输入要发送的报文", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Cursor = Cursors.WaitCursor;
                string response = _modbusProtocol.SendCustomMessage(message);

                if (!string.IsNullOrEmpty(response))
                {
                    txtResponse.Text = response;
                    LogMessage($"收到响应: {response}");
                    RecOp("发报文", ClipTail(message, 60));
                }
                else
                {
                    txtResponse.Text = "无响应或响应超时";
                    LogMessage("无响应或响应超时");
                    RecOp("发报文", ClipTail(message, 60) + " 无响应");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"发送报文失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"发送报文失败: {ex.Message}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void btnTestLRC_Click(object sender, EventArgs e)
        {
            string testMessage = txtTestMessage.Text.Trim();
            if (string.IsNullOrEmpty(testMessage))
            {
                MessageBox.Show("请输入测试消息", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string lrc = LRCHelper.CalculateLRC(testMessage);
                txtLRCResult.Text = lrc;
                txtFullMessage.Text = ":" + testMessage + lrc + "\r\n";
                LogMessage($"LRC计算完成: {lrc}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"LRC计算失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"LRC计算失败: {ex.Message}");
            }
        }

        private void txtCustomMessage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnSendCustom_Click(sender, e);
                e.SuppressKeyPress = true;
            }
        }

        private void txtReadout_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
            }
        }

        #endregion

        #region 示例链接

        private void lnkExampleConcentration_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            txtCustomMessage.Text = ":1103000A0001A9";
            LogMessage("已填充浓度读取示例报文");
        }

        private void lnkExampleTemperature_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            txtCustomMessage.Text = ":1103000300013C";
            LogMessage("已填充温度读取示例报文");
        }

        private void lnkExampleZeroPoint_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            txtCustomMessage.Text = ":11030047000128";
            LogMessage("已填充零点强度读取示例报文");
        }

        private void lnkExampleFullScale_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            txtCustomMessage.Text = ":110300540001EB";
            LogMessage("已填充满量程强度读取示例报文");
        }

        private void lnkExampleCalibration_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            txtCustomMessage.Text = ":110600470001F4";
            LogMessage("已填充零点校准示例报文");
        }

        #endregion

        #region 自动监控方法

        private void btnStartMonitor_Click(object sender, EventArgs e)
        {
            if (!_modbusProtocol.IsConnected)
            {
                MessageBox.Show("请先连接串口", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_monitorSvc.Mon_IsRunning)
            {
                return;
            }

            _monitorSvc.Mon_Start((int)numMonitorInterval.Value);
            RecOp("监控", "开始 interval=" + numMonitorInterval.Value);
            btnStartMonitor.Enabled = false;
            btnStopMonitor.Enabled = true;
        }

        private void btnStopMonitor_Click(object sender, EventArgs e) => StopMonitoring();

        private void StopMonitoring()
        {
            _monitorSvc?.Mon_Stop();
            RecOp("监控", "停止");
            btnStartMonitor.Enabled = true;
            btnStopMonitor.Enabled = false;
        }

        #endregion

        #region 数据管理方法

        private void BtnSetTempRange_Click(object sender, EventArgs e)
        {
            try
            {
                double min = (double)numTempAxisMin.Value;
                double max = (double)numTempAxisMax.Value;
                if (min >= max)
                {
                    MessageBox.Show("最小值必须小于最大值", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var axis = chartConcentration.ChartAreas[0].AxisY2;
                axis.Minimum = min;
                axis.Maximum = max;
                LogMessage($"温度轴范围已设为 {min} ~ {max}");
            }
            catch (Exception ex)
            {
                LogMessage($"设置温度轴范围失败: {ex.Message}");
            }
        }

        private void AddDataPoint(double value, int type)
        {
            lock (_dataLock)
            {
                DateTime now = DateTime.Now;
                if (_timeStamps.Count == 0 || (now - _timeStamps[_timeStamps.Count - 1]).TotalMilliseconds > 10)
                {
                    _timeStamps.Add(now);
                    if (type == 0) // 浓度
                    {
                        _concentrationData.Add(value);
                        _temperatureData.Add(_lastTemperature);
                        _correctedConcentrationData.Add(ApplyTemperatureCorrection(value, _lastTemperature));
                    }
                    else // 温度
                    {
                        _concentrationData.Add(0);
                        _temperatureData.Add(value);
                        _correctedConcentrationData.Add(double.NaN);
                        _lastTemperature = value;
                    }
                }
                else
                {
                    int idx = _timeStamps.Count - 1;
                    if (type == 0)
                    {
                        _concentrationData[idx] = value;
                        _correctedConcentrationData[idx] = ApplyTemperatureCorrection(value, _temperatureData[idx]);
                    }
                    else
                    {
                        _temperatureData[idx] = value;
                        _lastTemperature = value;
                        if (_concentrationData[idx] != 0) // 已有浓度，立即修正
                            _correctedConcentrationData[idx] = ApplyTemperatureCorrection(_concentrationData[idx], value);
                        else
                            _correctedConcentrationData[idx] = double.NaN;
                    }
                }

                while (_timeStamps.Count > _maxDataPoints)
                {
                    _timeStamps.RemoveAt(0);
                    _concentrationData.RemoveAt(0);
                    _temperatureData.RemoveAt(0);
                    _correctedConcentrationData.RemoveAt(0);
                    if (_mainChartSynced > 0)
                    {
                        _mainChartSynced--;
                    }
                }
            }
        }
        private void UpdateDataGridView()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateDataGridView));
                return;
            }

            try
            {
                lock (_dataLock)
                {
                    t_MonitorBuf mon = _state.Monitor;
                    if ((mon.TimeStamps.Count == 0) && (_timeStamps.Count == 0))
                    {
                        return;
                    }
                    DateTime ts;
                    double conc;
                    double temp;
                    double medianExpValue;
                    double kalmanValue;
                    double medianKalmanValue;
                    if (mon.TimeStamps.Count > 0)
                    {
                        int lastIndex = mon.TimeStamps.Count - 1;
                        ts = mon.TimeStamps[lastIndex];
                        conc = mon.Concentration[lastIndex];
                        temp = mon.Temperature[lastIndex];
                        t_FilterBuf flt = _state.Filter;
                        medianExpValue = flt.MedianExp.Count > lastIndex ? flt.MedianExp[lastIndex] : double.NaN;
                        kalmanValue = flt.Kalman.Count > lastIndex ? flt.Kalman[lastIndex] : double.NaN;
                        medianKalmanValue = flt.MedianKalman.Count > lastIndex ? flt.MedianKalman[lastIndex] : double.NaN;
                    }
                    else
                    {
                        int lastIndex = _timeStamps.Count - 1;
                        ts = _timeStamps[lastIndex];
                        conc = _concentrationData[lastIndex];
                        temp = _temperatureData[lastIndex];
                        medianExpValue = _filteredData1.Count > lastIndex ? _filteredData1[lastIndex] : double.NaN;
                        kalmanValue = _filteredData2.Count > lastIndex ? _filteredData2[lastIndex] : double.NaN;
                        medianKalmanValue = _filteredData3.Count > lastIndex ? _filteredData3[lastIndex] : double.NaN;
                    }

                    dataGridView1.Rows.Add(
                        ts.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                        conc.ToString("F2"),
                        temp.ToString("F2"),
                        !double.IsNaN(medianExpValue) ? medianExpValue.ToString("F2") : "",
                        !double.IsNaN(kalmanValue) ? kalmanValue.ToString("F2") : "",
                        !double.IsNaN(medianKalmanValue) ? medianKalmanValue.ToString("F2") : ""
                    );

                    // 限制总行数
                    if (dataGridView1.Rows.Count > 100000)
                        dataGridView1.Rows.RemoveAt(0);

                    // ---- 自动滚动控制 ----
                    // 判断用户是否在查看历史：当前显示区域是否包含最后一行
                    bool isViewingLatest = false;
                    if (dataGridView1.Rows.Count > 0 && dataGridView1.DisplayedRowCount(false) > 0)
                    {
                        int firstDisplayed = dataGridView1.FirstDisplayedScrollingRowIndex;
                        int lastDisplayed = firstDisplayed + dataGridView1.DisplayedRowCount(false) - 1;
                        // 如果最后一行在可见区域内（或接近），则认为用户在跟踪最新数据
                        isViewingLatest = lastDisplayed >= dataGridView1.Rows.Count - 2;
                    }
                    else
                    {
                        isViewingLatest = true; // 无行或无法判断时默认滚动
                    }

                    if (isViewingLatest)
                    {
                        // 自动滚到最后一行
                        dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.Rows.Count - 1;
                    }
                    // 否则不滚动，保持当前查看位置
                }
            }
            catch (Exception ex)
            {
                LogMessage($"更新数据表格失败: {ex.Message}");
            }
        }
        private void ChkSimulateFilter_CheckedChanged(object sender, EventArgs e)
        {
            _simulateFilterEnabled = chkSimulateFilter.Checked;
            _simFilterSeries.Enabled = _simulateFilterEnabled;

            if (_simulateFilterEnabled)
            {
                // 创建新的滤波实例（参数从界面取）
                _simFilter = new MedianExponentialFilter(
                    (int)numFilterWindow.Value,
                    (double)numFilterCoeff.Value);
                LogMessage("已启用来宾模拟滤波");
            }
            else
            {
                _simFilterSeries.Points.Clear();
                LogMessage("已关闭来宾模拟滤波");
            }
        }


        private void dataGridView1_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dataGridView1.Rows.Count)
            {
                dataGridView1.Rows[e.RowIndex].DefaultCellStyle.BackColor =
                    e.RowIndex % 2 == 0 ? Color.White : Color.AliceBlue;
            }
        }

        private void UpdateChart()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateChart));
                return;
            }
            UpdateChartIncremental();
        }

        private void UpdateMainChartFilterSeries()
        {
            try
            {
                // 更新中值+一阶滞后滤波曲线
                _medianExpSeries.Points.Clear();
                if (chkEnableMedianExp.Checked)
                {
                    for (int i = 0; i < Math.Min(_timeStamps.Count, _filteredData1.Count); i++)
                    {
                        if (!double.IsNaN(_filteredData1[i]))
                            _medianExpSeries.Points.AddXY(_timeStamps[i], _filteredData1[i]);
                    }
                }

                // 更新卡尔曼滤波曲线
                _kalmanSeries.Points.Clear();
                if (chkEnableKalman.Checked)
                {
                    for (int i = 0; i < Math.Min(_timeStamps.Count, _filteredData2.Count); i++)
                    {
                        if (!double.IsNaN(_filteredData2[i]))
                            _kalmanSeries.Points.AddXY(_timeStamps[i], _filteredData2[i]);
                    }
                }

                // 更新中值+卡尔曼滤波曲线
                _medianKalmanSeries.Points.Clear();
                if (chkEnableMedianKalman.Checked)
                {
                    for (int i = 0; i < Math.Min(_timeStamps.Count, _filteredData3.Count); i++)
                    {
                        if (!double.IsNaN(_filteredData3[i]))
                            _medianKalmanSeries.Points.AddXY(_timeStamps[i], _filteredData3[i]);
                    }
                }

                // 设置系列可见性
                _medianExpSeries.Enabled = chkEnableMedianExp.Checked;
                _kalmanSeries.Enabled = chkEnableKalman.Checked;
                _medianKalmanSeries.Enabled = chkEnableMedianKalman.Checked;
            }
            catch (Exception ex)
            {
                LogMessage($"更新主图表滤波曲线失败: {ex.Message}");
            }
        }

        private void ExpandRange(IList<double> values, bool skipNan, ref double minV, ref double maxV)
        {
            int i;
            double v;
            for (i = 0; i < values.Count; i++)
            {
                v = values[i];
                switch (skipNan && double.IsNaN(v))
                {
                    case true:
                        break;
                    default:
                        if (v < minV) { minV = v; }
                        if (v > maxV) { maxV = v; }
                        break;
                }
            }
        }

        private void CalcCenteredAxis(double minV, double maxV, out double yMin, out double yMax)
        {
            double range;
            double margin;
            range = maxV - minV;
            margin = range * 0.2;
            switch (margin < 1e-6)
            {
                case true:
                    margin = Math.Max(1.0, Math.Abs(maxV) * 0.05);
                    break;
                default:
                    break;
            }
            yMin = minV - margin;
            yMax = maxV + margin;
            switch (yMin >= yMax)
            {
                case true:
                    yMin = minV - 1.0;
                    yMax = maxV + 1.0;
                    break;
                default:
                    break;
            }
        }

        private void SyncYAxisEditors(double yMin, double yMax)
        {
            decimal dMin;
            decimal dMax;
            dMin = (decimal)yMin;
            dMax = (decimal)yMax;
            if (dMin < numYAxisMin.Minimum) { dMin = numYAxisMin.Minimum; }
            if (dMin > numYAxisMin.Maximum) { dMin = numYAxisMin.Maximum; }
            if (dMax < numYAxisMax.Minimum) { dMax = numYAxisMax.Minimum; }
            if (dMax > numYAxisMax.Maximum) { dMax = numYAxisMax.Maximum; }
            numYAxisMin.Value = dMin;
            numYAxisMax.Value = dMax;
        }

        private void ApplyYAxisRange(Chart chart, double yMin, double yMax)
        {
            Axis axisY;
            switch (chart.ChartAreas.Count > 0)
            {
                case true:
                    axisY = chart.ChartAreas[0].AxisY;
                    axisY.IsStartedFromZero = false;
                    axisY.Minimum = yMin;
                    axisY.Maximum = yMax;
                    break;
                default:
                    break;
            }
        }

        private void AdjustChartAxes()
        {
            double minConc;
            double maxConc;
            double yMin;
            double yMax;
            try
            {
                lock (_dataLock)
                {
                    switch (_concentrationData.Count > 0)
                    {
                        case true:
                            minConc = double.MaxValue;
                            maxConc = double.MinValue;
                            ExpandRange(_concentrationData, false, ref minConc, ref maxConc);
                            switch (chkEnableMedianExp.Checked)
                            {
                                case true:
                                    ExpandRange(_filteredData1, true, ref minConc, ref maxConc);
                                    break;
                                default:
                                    break;
                            }
                            switch (chkEnableKalman.Checked)
                            {
                                case true:
                                    ExpandRange(_filteredData2, true, ref minConc, ref maxConc);
                                    break;
                                default:
                                    break;
                            }
                            switch (chkEnableMedianKalman.Checked)
                            {
                                case true:
                                    ExpandRange(_filteredData3, true, ref minConc, ref maxConc);
                                    break;
                                default:
                                    break;
                            }
                            CalcCenteredAxis(minConc, maxConc, out yMin, out yMax);
                            ApplyYAxisRange(chartConcentration, yMin, yMax);
                            ApplyYAxisRange(chartFilterResults, yMin, yMax);
                            SyncYAxisEditors(yMin, yMax);
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage($"调整图表坐标轴失败: {ex.Message}");
            }
        }

        private void btnAutoScale_Click(object sender, EventArgs e)
        {
            AdjustChartAxes();
            LogMessage("已自动调整图表坐标轴");
        }

        #endregion

        #region 图表增强功能
        /* private double ApplyTemperatureCorrection(double rawConc, double temperature)     温度补偿，除法公式
         {
             if (!_enableTempCorrection) return rawConc;
             double denom = 1.0 + _tempCoefficient * (temperature - _refTemperature);
             if (Math.Abs(denom) < 0.0001) return rawConc;
             return rawConc / denom;
         }*/

        private double ApplyTemperatureCorrection(double rawConc, double temperature)
        {
            if (!_enableTempCorrection) return rawConc;
            double corrected = rawConc + _tempCoefficient * (temperature - _refTemperature);
            LogMessage($"修正: 系数={_tempCoefficient:F3}, 温差={temperature - _refTemperature:F1}, 校正值={corrected:F2}");
            return corrected;
        }
        private void chartConcentration_MouseClick(object sender, MouseEventArgs e)
        {
            // 右键：重置缩放（保留原功能）
            if (e.Button == MouseButtons.Right)
            {
                var area = chartConcentration.ChartAreas[0];
                area.AxisX.ScaleView.ZoomReset();
                area.AxisY.ScaleView.ZoomReset();
                LogMessage("已重置缩放");
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            try
            {
                var hit = chartConcentration.HitTest(e.X, e.Y);
                if (hit.ChartArea == null) return;

                var area = hit.ChartArea;
                double xValue = area.AxisX.PixelPositionToValue(e.X);

                if (_clickPoint1 == null)
                {
                    // ========== 第一次点击：画红色起点标记 ==========
                    _clickPoint1 = xValue;
                    _verticalMarkerSeries.Points.Clear();

                    // 红色竖线：两个点，同X，Y覆盖整个可见范围
                    double yMin = area.AxisY.ScaleView.IsZoomed ? area.AxisY.ScaleView.ViewMinimum : area.AxisY.Minimum;
                    double yMax = area.AxisY.ScaleView.IsZoomed ? area.AxisY.ScaleView.ViewMaximum : area.AxisY.Maximum;
                    _verticalMarkerSeries.Points.AddXY(xValue, yMin);
                    _verticalMarkerSeries.Points.AddXY(xValue, yMax);
                    _verticalMarkerSeries.Color = Color.Red;

                    LogMessage($"起点已设定: {DateTime.FromOADate(xValue):HH:mm:ss}");
                }
                else
                {
                    // ========== 第二次点击：画绿色终点 + 平均线 + 数据点变色 ==========
                    double startX = Math.Min(_clickPoint1.Value, xValue);
                    double endX = Math.Max(_clickPoint1.Value, xValue);

                    // 清除临时标记线（起点红线），画上绿色终点线
                    _verticalMarkerSeries.Points.Clear();
                    double yMin = area.AxisY.ScaleView.IsZoomed ? area.AxisY.ScaleView.ViewMinimum : area.AxisY.Minimum;
                    double yMax = area.AxisY.ScaleView.IsZoomed ? area.AxisY.ScaleView.ViewMaximum : area.AxisY.Maximum;
                    _verticalMarkerSeries.Points.AddXY(xValue, yMin);
                    _verticalMarkerSeries.Points.AddXY(xValue, yMax);
                    _verticalMarkerSeries.Color = Color.Green;

                    DateTime t1 = DateTime.FromOADate(startX);
                    DateTime t2 = DateTime.FromOADate(endX);

                    lock (_dataLock)
                    {
                        // 筛选范围内数据点的索引
                        var indices = new List<int>();
                        for (int i = 0; i < _timeStamps.Count; i++)
                        {
                            if (_timeStamps[i] >= t1 && _timeStamps[i] <= t2)
                                indices.Add(i);
                        }

                        // ... 前面计算平均值的代码不变 ...

                        if (indices.Count == 0)
                        {
                            LogMessage("所选范围内无数据");
                        }
                        else
                        {
                            double avg = indices.Select(i => _concentrationData[i]).Average();
                            double pp = indices.Select(i => _concentrationData[i]).Max() -
                                        indices.Select(i => _concentrationData[i]).Min();
                            Color color = _avgLineColors[_rangeColorIndex % _avgLineColors.Length];
                            _rangeColorIndex++;
                            _rangeColors.Add(color);

                            // --- 平均值水平线段（Series） ---
                            int ptIdx1 = _rangeAvgSeries.Points.AddXY(startX, avg);
                            int ptIdx2 = _rangeAvgSeries.Points.AddXY(endX, avg);
                            _rangeAvgSeries.Points[ptIdx1].Color = color;
                            _rangeAvgSeries.Points[ptIdx2].Color = color;

                            // --- 数据点变色 ---
                            Series concentrationSeries = chartConcentration.Series["原始浓度"];
                            foreach (int i in indices)
                            {
                                concentrationSeries.Points[i].Color = color;
                                concentrationSeries.Points[i].MarkerColor = color;
                            }

                            // --- 平均值文本标注 ---
                            TextAnnotation avgText = new TextAnnotation
                            {
                                AxisX = area.AxisX,
                                AxisY = area.AxisY,
                                Text = $"均值: {avg:F3}",
                                ForeColor = color,
                                Font = new Font("Arial", 10, FontStyle.Bold),
                                X = endX,
                                Y = avg,
                                Visible = true,
                                ClipToChartArea = area.Name
                            };
                            chartConcentration.Annotations.Add(avgText);
                            _avgTextAnnotations.Add(avgText);

                            // --- 峰峰值文本标注（放在平均值下方） ---
                            // 偏移量可以设为 Y 轴范围的 2%（或者一个固定值，视情况调整）
                            double yOffset = (area.AxisY.Maximum - area.AxisY.Minimum) * 0.05;
                            if (double.IsNaN(yOffset) || yOffset <= 0) yOffset = 1;

                            TextAnnotation ppText = new TextAnnotation
                            {
                                AxisX = area.AxisX,
                                AxisY = area.AxisY,
                                Text = $"峰峰值: {pp:F3}",
                                ForeColor = color,
                                Font = new Font("Arial", 10, FontStyle.Bold),
                                X = endX,
                                Y = avg - yOffset,   // 往下放一点
                                Visible = true,
                                ClipToChartArea = area.Name
                            };
                            chartConcentration.Annotations.Add(ppText);
                            _peakToPeakAnnotations.Add(ppText);

                            LogMessage($"第{_rangeColorIndex}条平均线添加完成：均值={avg:F3}, 峰峰值={pp:F3}, 数据点={indices.Count}");
                        }
                    }

                    // 重置点击状态
                    _clickPoint1 = null;
                }

                chartConcentration.Invalidate();
            }
            catch (Exception ex)
            {
                LogMessage($"两点选择失败: {ex.Message}");
                _clickPoint1 = null;
                _verticalMarkerSeries.Points.Clear();
            }
        }

        private void ClearSelectionMarkers()
        {
            if (_markerLine1 != null)
            {
                chartConcentration.Annotations.Remove(_markerLine1);
                _markerLine1 = null;
            }
            if (_markerLine2 != null)
            {
                chartConcentration.Annotations.Remove(_markerLine2);
                _markerLine2 = null;
            }
        }

        private void CopyChartDataToClipboard(object sender, EventArgs e)
        {
            try
            {
                lock (_dataLock)
                {
                    if (_timeStamps.Count == 0)
                    {
                        MessageBox.Show("没有数据可复制", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("时间,原始浓度,温度,中值+一阶滞后,卡尔曼滤波,中值+卡尔曼");

                    for (int i = 0; i < _timeStamps.Count; i++)
                    {
                        double medianExpValue = i < _filteredData1.Count ? _filteredData1[i] : double.NaN;
                        double kalmanValue = i < _filteredData2.Count ? _filteredData2[i] : double.NaN;
                        double medianKalmanValue = i < _filteredData3.Count ? _filteredData3[i] : double.NaN;

                        sb.AppendLine($"{_timeStamps[i]:yyyy-MM-dd HH:mm:ss.fff}," +
                                     $"{_concentrationData[i]:F2}," +
                                     $"{_temperatureData[i]:F2}," +
                                     $"{(double.IsNaN(medianExpValue) ? "" : medianExpValue.ToString("F2"))}," +
                                     $"{(double.IsNaN(kalmanValue) ? "" : kalmanValue.ToString("F2"))}," +
                                     $"{(double.IsNaN(medianKalmanValue) ? "" : medianKalmanValue.ToString("F2"))}");
                    }

                    Clipboard.SetText(sb.ToString());
                    LogMessage("图表数据已复制到剪贴板");
                }
            }
            catch (Exception ex)
            {
                LogMessage($"复制数据失败: {ex.Message}");
            }
        }

        private void ToggleGridLines(object sender, EventArgs e)
        {
            try
            {
                var area = chartConcentration.ChartAreas[0];
                bool currentState = area.AxisX.MajorGrid.Enabled;

                area.AxisX.MajorGrid.Enabled = !currentState;
                area.AxisY.MajorGrid.Enabled = !currentState;

                LogMessage($"网格线已{(currentState ? "隐藏" : "显示")}");
            }
            catch (Exception ex)
            {
                LogMessage($"切换网格线失败: {ex.Message}");
            }
        }

        private void ToggleMarkers(object sender, EventArgs e)
        {
            try
            {
                foreach (Series series in chartConcentration.Series)
                {
                    if (series.MarkerStyle == MarkerStyle.None)
                    {
                        series.MarkerStyle = MarkerStyle.Circle;
                        series.MarkerSize = 5;
                    }
                    else
                    {
                        series.MarkerStyle = MarkerStyle.None;
                    }
                }

                LogMessage("标记点显示状态已切换");
            }
            catch (Exception ex)
            {
                LogMessage($"切换标记点失败: {ex.Message}");
            }
        }

        private void ChartConcentration_MouseMove(object sender, MouseEventArgs e)
        {
            try
            {
                var area = chartConcentration.ChartAreas[0];
                var result = chartConcentration.HitTest(e.X, e.Y);

                if (result.ChartArea != null && result.ChartElementType == ChartElementType.Annotation)
                {
                    double xValue = area.AxisX.PixelPositionToValue(e.X);
                    double yValue = area.AxisY.PixelPositionToValue(e.Y);

                    DateTime time = DateTime.FromOADate(xValue);

                    var crosshair = chartConcentration.Annotations["Crosshair"];
                    if (crosshair != null)
                    {
                        crosshair.ClipToChartArea = $"时间: {time:HH:mm:ss.fff}\n数值: {yValue:F2} ppm";
                        crosshair.X = e.X + 10;
                        crosshair.Y = e.Y - 10;
                        crosshair.Visible = true;
                    }
                }
                else
                {
                    var crosshair = chartConcentration.Annotations["Crosshair"];
                    if (crosshair != null) crosshair.Visible = false;
                }

                chartConcentration.Invalidate();
            }
            catch { }
        }

        private void btnToggleTemperature_Click(object sender, EventArgs e)
        {
            _showTemperature = !_showTemperature;
            _state.Chart.ShowTemperature = _showTemperature;
            _temperatureSeries.Enabled = _showTemperature;

            if (_showTemperature)
            {
                btnToggleTemperature.Text = "隐藏温度曲线";
                LogMessage("已显示温度曲线");
                UpdateTemperatureSeries();
            }
            else
            {
                btnToggleTemperature.Text = "显示温度曲线";
                LogMessage("已隐藏温度曲线");
            }
        }

        private void UpdateTemperatureSeries()
        {
            try
            {
                lock (_dataLock)
                {
                    _temperatureSeries.Points.Clear();
                    for (int i = 0; i < _timeStamps.Count; i++)
                        _temperatureSeries.Points.AddXY(_timeStamps[i], _temperatureData[i]);
                }
            }
            catch (Exception ex)
            {
                LogMessage($"更新温度曲线失败: {ex.Message}");
            }
        }

        private void btnShowStatistics_Click(object sender, EventArgs e)
        {
            _showStatistics = !_showStatistics;

            if (_showStatistics)
            {
                btnShowStatistics.Text = "隐藏统计";
                UpdateStatistics();
                _statisticsAnnotation.Visible = true;
                LogMessage("已显示统计信息");
            }
            else
            {
                btnShowStatistics.Text = "显示统计";
                _statisticsAnnotation.Visible = false;
                LogMessage("已隐藏统计信息");
            }
        }

        private void UpdateStatistics()
        {
            try
            {
                lock (_dataLock)
                {
                    if (_concentrationData.Count == 0) return;

                    double minConc = double.MaxValue;
                    double maxConc = double.MinValue;
                    double sumConc = 0;
                    int abnormalCount = 0;

                    foreach (double value in _concentrationData)
                    {
                        if (value < minConc) minConc = value;
                        if (value > maxConc) maxConc = value;
                        sumConc += value;

                        if (Math.Abs(value) > _abnormalThreshold) abnormalCount++;
                    }

                    double avgConc = sumConc / _concentrationData.Count;

                    StringBuilder stats = new StringBuilder();
                    stats.AppendLine($"数据点数: {_concentrationData.Count}");
                    stats.AppendLine($"浓度范围: {minConc:F2} ~ {maxConc:F2}");
                    stats.AppendLine($"平均浓度: {avgConc:F2}");
                    stats.AppendLine($"异常点数: {abnormalCount}");
                    stats.AppendLine($"起始时间: {_timeStamps[0]:HH:mm:ss}");
                    stats.AppendLine($"结束时间: {_timeStamps[_timeStamps.Count - 1]:HH:mm:ss}");

                    _statisticsAnnotation.ClipToChartArea = stats.ToString();
                }
            }
            catch (Exception ex)
            {
                LogMessage($"更新统计信息失败: {ex.Message}");
            }
        }

        private void btnSetRange_Click(object sender, EventArgs e)
        {
            try
            {
                double minValue = (double)numYAxisMin.Value;
                double maxValue = (double)numYAxisMax.Value;

                if (minValue >= maxValue)
                {
                    MessageBox.Show("最小值必须小于最大值", "输入错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var area = chartConcentration.ChartAreas[0];
                area.AxisY.Minimum = minValue;
                area.AxisY.Maximum = maxValue;

                LogMessage($"已设置Y轴范围: {minValue:F2} ~ {maxValue:F2}");
            }
            catch (Exception ex)
            {
                LogMessage($"设置Y轴范围失败: {ex.Message}");
            }
        }

        private void btnHighlightPoints_Click(object sender, EventArgs e)
        {
            _highlightAbnormalPoints = !_highlightAbnormalPoints;

            if (_highlightAbnormalPoints)
            {
                btnHighlightPoints.Text = "取消高亮";
                HighlightAbnormalPoints();
                LogMessage("已高亮异常数据点");
            }
            else
            {
                btnHighlightPoints.Text = "高亮异常点";
                ClearHighlighting();
                LogMessage("已取消高亮");
            }
        }

        private void HighlightAbnormalPoints()
        {
            try
            {
                lock (_dataLock)
                {
                    Series concentrationSeries = chartConcentration.Series["原始浓度"];

                    for (int i = 0; i < concentrationSeries.Points.Count; i++)
                    {
                        double value = _concentrationData[i];

                        if (Math.Abs(value) > _abnormalThreshold)
                        {
                            concentrationSeries.Points[i].MarkerStyle = MarkerStyle.Star4;
                            concentrationSeries.Points[i].MarkerSize = 8;
                            concentrationSeries.Points[i].MarkerColor = Color.Red;
                            concentrationSeries.Points[i].Label = "!";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage($"高亮异常点失败: {ex.Message}");
            }
        }

        private void ClearHighlighting()
        {
            try
            {
                Series concentrationSeries = chartConcentration.Series["原始浓度"];

                foreach (DataPoint point in concentrationSeries.Points)
                {
                    point.MarkerStyle = MarkerStyle.Circle;
                    point.MarkerSize = 5;
                    point.MarkerColor = Color.Black;
                    point.Label = "";
                }
            }
            catch (Exception ex)
            {
                LogMessage($"清除高亮失败: {ex.Message}");
            }
        }

        private void cmbChartType_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                SeriesChartType chartType = SeriesChartType.Spline;

                switch (cmbChartType.SelectedItem.ToString())
                {
                    case "曲线图":
                        chartType = SeriesChartType.Spline;
                        break;
                    case "折线图":
                        chartType = SeriesChartType.FastLine;
                        break;
                    // case "面积图":
                    //    chartType = SeriesChartType.Area;
                    //  break;
                    //case "柱状图":
                    //  chartType = SeriesChartType.Column;
                    //  break;
                    case "散点图":
                        chartType = SeriesChartType.Point;
                        break;
                }

                foreach (Series series in chartConcentration.Series)
                {
                    series.ChartType = chartType;
                }

                LogMessage($"已切换到{cmbChartType.SelectedItem}");
            }
            catch (Exception ex)
            {
                LogMessage($"切换图表类型失败: {ex.Message}");
            }
        }

        private void btnExportChart_Click(object sender, EventArgs e)
        {
            try
            {
                using (SaveFileDialog saveDialog = new SaveFileDialog())
                {
                    saveDialog.Filter = "PNG图片 (*.png)|*.png|JPEG图片 (*.jpg)|*.jpg|BMP图片 (*.bmp)|*.bmp";
                    saveDialog.FilterIndex = 1;
                    saveDialog.RestoreDirectory = true;
                    saveDialog.FileName = $"浓度趋势图_从站{numSlaveId.Value}_{DateTime.Now:yyyyMMdd_HHmmss}";

                    if (saveDialog.ShowDialog() == DialogResult.OK)
                    {
                        // 暂存要临时隐藏的元素状态
                        bool tempStatVisible = _statisticsAnnotation.Visible;
                        var crosshair = chartConcentration.Annotations["Crosshair"];
                        bool tempCrossVisible = crosshair?.Visible ?? false;

                        // 创建临时地址标注（导出后移除）
                        TextAnnotation addrAnno = new TextAnnotation
                        {
                            Text = $"从站地址: {numSlaveId.Value}",
                            ForeColor = Color.Black,
                            Font = new Font("Arial", 10, FontStyle.Bold),
                            X = 5,
                            Y = 15,
                            ClipToChartArea = "ConcentrationArea",
                            Visible = true
                        };
                        chartConcentration.Annotations.Add(addrAnno);

                        try
                        {
                            // 隐藏可能干扰的统计信息、十字线
                            if (_statisticsAnnotation != null) _statisticsAnnotation.Visible = false;
                            if (crosshair != null) crosshair.Visible = false;

                            // 保存图片
                            chartConcentration.SaveImage(saveDialog.FileName,
                                saveDialog.FilterIndex == 1 ? ChartImageFormat.Png :
                                saveDialog.FilterIndex == 2 ? ChartImageFormat.Jpeg : ChartImageFormat.Bmp);
                        }
                        finally
                        {
                            // 恢复统计信息、十字线
                            if (_statisticsAnnotation != null) _statisticsAnnotation.Visible = tempStatVisible;
                            if (crosshair != null) crosshair.Visible = tempCrossVisible;
                            // 移除临时地址标注
                            chartConcentration.Annotations.Remove(addrAnno);
                        }

                        MessageBox.Show($"图表已导出到: {saveDialog.FileName}", "导出成功",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LogMessage($"图表已导出到: {saveDialog.FileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出图表失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"导出图表失败: {ex.Message}");
            }
        }
        #endregion

        #region 滤波功能

        private void ProcessFilterData(double rawValue)
        {
            try
            {
                DateTime now = DateTime.Now;

                lock (_dataLock)
                {
                    // 添加原始数据
                    _rawData.Add(rawValue);
                    _filterTimeStamps.Add(now);

                    // 初始化滤波数据
                    _filteredData1.Add(double.NaN);
                    _filteredData2.Add(double.NaN);
                    _filteredData3.Add(double.NaN);

                    // 处理滤波
                    int lastIndex = _rawData.Count - 1;

                    if (chkEnableMedianExp.Checked)
                    {
                        double filtered = _medianExpFilter.Process(rawValue);
                        _filteredData1[lastIndex] = filtered;
                    }

                    if (chkEnableKalman.Checked)
                    {
                        double filtered = _kalmanFilter.Process(rawValue);
                        _filteredData2[lastIndex] = filtered;
                    }

                    if (_simulateFilterEnabled && _simFilter != null)
                    {
                        double simVal = _simFilter.Process(rawValue);
                        _simFilteredData.Add(simVal);
                        // 保持与原始数据同长度
                        while (_simFilteredData.Count > _timeStamps.Count)
                        {
                            _simFilteredData.RemoveAt(0);
                        }
                    }

                    if (chkEnableMedianKalman.Checked)
                    {
                        double filtered = _medianKalmanFilter.Process(rawValue);
                        _filteredData3[lastIndex] = filtered;
                    }

                    // 限制数据点数
                    if (_rawData.Count > MAX_FILTER_POINTS)
                    {
                        _rawData.RemoveAt(0);
                        _filteredData1.RemoveAt(0);
                        _filteredData2.RemoveAt(0);
                        _filteredData3.RemoveAt(0);
                        _filterTimeStamps.RemoveAt(0);
                        if (_filterChartSynced > 0)
                        {
                            _filterChartSynced--;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage($"处理滤波数据失败: {ex.Message}");
            }
        }

        private void UpdateFilterChart()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateFilterChart));
                return;
            }
            UpdateFilterChartIncremental();
        }

        private void UpdateFilterDataGridView()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateFilterDataGridView));
                return;
            }

            try
            {
                dgvFilterData.Rows.Clear();

                lock (_dataLock)
                {
                    for (int i = Math.Max(0, _rawData.Count - 50); i < _rawData.Count; i++)
                    {
                        DataGridViewRow row = new DataGridViewRow();
                        row.CreateCells(dgvFilterData);

                        row.Cells[0].Value = _filterTimeStamps[i].ToString("HH:mm:ss.fff");
                        row.Cells[1].Value = _rawData[i].ToString("F4");

                        row.Cells[2].Value = chkEnableMedianExp.Checked && !double.IsNaN(_filteredData1[i])
                            ? _filteredData1[i].ToString("F4") : "-";

                        row.Cells[3].Value = chkEnableKalman.Checked && !double.IsNaN(_filteredData2[i])
                            ? _filteredData2[i].ToString("F4") : "-";

                        row.Cells[4].Value = chkEnableMedianKalman.Checked && !double.IsNaN(_filteredData3[i])
                            ? _filteredData3[i].ToString("F4") : "-";

                        dgvFilterData.Rows.Add(row);
                    }
                }

                if (dgvFilterData.Rows.Count > 0)
                    dgvFilterData.FirstDisplayedScrollingRowIndex = dgvFilterData.Rows.Count - 1;
            }
            catch (Exception ex)
            {
                LogMessage($"更新滤波数据表格失败: {ex.Message}");
            }
        }

        private void UpdateFilterStatistics()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateFilterStatistics));
                return;
            }

            try
            {
                if (chkEnableMedianExp.Checked && _rawData.Count > 0)
                {
                    var perf = _medianExpFilter.GetPerformance();
                    lblMedianExpStats.Text = $"中值+一阶滞后: {perf}";
                }
                else
                {
                    lblMedianExpStats.Text = "中值+一阶滞后: 未启用";
                }

                if (chkEnableKalman.Checked && _rawData.Count > 0)
                {
                    var perf = _kalmanFilter.GetPerformance();
                    lblKalmanStats.Text = $"卡尔曼滤波: {perf}";
                }
                else
                {
                    lblKalmanStats.Text = "卡尔曼滤波: 未启用";
                }

                if (chkEnableMedianKalman.Checked && _rawData.Count > 0)
                {
                    var perf = _medianKalmanFilter.GetPerformance();
                    lblMedianKalmanStats.Text = $"中值+卡尔曼: {perf}";
                }
                else
                {
                    lblMedianKalmanStats.Text = "中值+卡尔曼: 未启用";
                }
            }
            catch (Exception ex)
            {
                LogMessage($"更新滤波统计信息失败: {ex.Message}");
            }
        }

        private void chkEnableMedianExp_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                // 更新滤波测试页面图表
                chartFilterResults.Series["中值+一阶滞后"].Enabled = chkEnableMedianExp.Checked;

                // 更新浓度趋势页面图表
                _medianExpSeries.Enabled = chkEnableMedianExp.Checked;

                if (!chkEnableMedianExp.Checked)
                {
                    // 重置滤波器
                    _medianExpFilter = new MedianExponentialFilter(
                        (int)numMedianWindow.Value,
                        (double)numAlpha.Value);

                    // 清空该滤波数据
                    for (int i = 0; i < _filteredData1.Count; i++)
                        _filteredData1[i] = double.NaN;
                }

                UpdateMainChartFilterSeries();
                UpdateChart(); // 更新主图表
                UpdateFilterChart();
                UpdateFilterStatistics();
            }
            catch (Exception ex)
            {
                LogMessage($"切换中值滤波状态失败: {ex.Message}");
            }
        }

        private void chkEnableKalman_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                chartFilterResults.Series["卡尔曼滤波"].Enabled = chkEnableKalman.Checked;
                _kalmanSeries.Enabled = chkEnableKalman.Checked;

                if (!chkEnableKalman.Checked)
                {
                    _kalmanFilter = new KalmanFilter(
                        (double)numKalmanQ.Value,
                        (double)numKalmanR.Value);

                    for (int i = 0; i < _filteredData2.Count; i++)
                        _filteredData2[i] = double.NaN;
                }

                UpdateMainChartFilterSeries();
                UpdateChart();
                UpdateFilterChart();
                UpdateFilterStatistics();
            }
            catch (Exception ex)
            {
                LogMessage($"切换卡尔曼滤波状态失败: {ex.Message}");
            }
        }

        private void chkEnableMedianKalman_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                chartFilterResults.Series["中值+卡尔曼"].Enabled = chkEnableMedianKalman.Checked;
                _medianKalmanSeries.Enabled = chkEnableMedianKalman.Checked;

                if (!chkEnableMedianKalman.Checked)
                {
                    _medianKalmanFilter = new MedianKalmanFilter(
                        (int)numMedianKalmanWindow.Value,
                        (double)numMedianKalmanQ.Value,
                        (double)numMedianKalmanR.Value);

                    for (int i = 0; i < _filteredData3.Count; i++)
                        _filteredData3[i] = double.NaN;
                }

                UpdateMainChartFilterSeries();
                UpdateChart();
                UpdateFilterChart();
                UpdateFilterStatistics();
            }
            catch (Exception ex)
            {
                LogMessage($"切换中值卡尔曼滤波状态失败: {ex.Message}");
            }
        }

        private void btnApplyFilterParams_Click(object sender, EventArgs e)
        {
            btnApplyFilterParams_Click_1(sender, e);
        }

        private void btnResetFilters_Click(object sender, EventArgs e)
        {
            btnResetFilters_Click_1(sender, e);
        }

        private void ClearFilterData()
        {
            _rawData.Clear();
            _filteredData1.Clear();
            _filteredData2.Clear();
            _filteredData3.Clear();
            _filterTimeStamps.Clear();
        }

        #endregion

        #region 日志和文件操作

        private void OnLogMessage(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(OnLogMessage), message);
                return;
            }

            try
            {
                // 1. 获取当前滚动条位置并判断是否在底部
                int scrollPos = GetScrollPos(txtLog.Handle, SB_VERT);

                SCROLLINFO si = new SCROLLINFO();
                si.cbSize = (uint)Marshal.SizeOf(si);
                si.fMask = SIF_ALL;
                bool atBottom = false;
                if (GetScrollInfo(txtLog.Handle, SB_VERT, ref si))
                {
                    atBottom = (si.nPos + si.nPage >= si.nMax - 1);
                }

                // 2. 暂停重绘，防止闪烁
                SendMessage(txtLog.Handle, WM_SETREDRAW, 0, 0);

                // 3. 追加文本
                txtLog.AppendText($"[{DateTime.Now:HH:mm:ss.fff}] {message}\r\n");

                // 4. 如果不处于底部，强制恢复原滚动位置（此时无视觉跳动）
                if (!atBottom)
                {
                    SetScrollPos(txtLog.Handle, SB_VERT, scrollPos, false);
                }

                // 5. 恢复重绘
                SendMessage(txtLog.Handle, WM_SETREDRAW, 1, 0);

                // 6. 如果原来在底部，现在执行自动滚动（绘制已恢复，能正常生效）
                if (atBottom)
                {
                    txtLog.ScrollToCaret();
                }
                else
                {
                    // 非底部时，仅刷新控件以确保恢复的滚动位置正确显示
                    txtLog.Invalidate();
                }
            }
            catch
            {
                // 异常时确保重绘恢复并滚到底
                SendMessage(txtLog.Handle, WM_SETREDRAW, 1, 0);
                txtLog.ScrollToCaret();
            }
        }
        private void LogMessage(string message) => OnLogMessage(message);

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
            LogMessage("日志已清空");
        }

        private void btnClearCharts_Click(object sender, EventArgs e)
        {
            btnClearCharts_Click_1(sender, e);
        }

        /*private void btnSaveData_Click(object sender, EventArgs e)
         {
             try
             {
                 using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                 {
                     saveFileDialog.Filter = "CSV文件 (*.csv)|*.csv|所有文件 (*.*)|*.*";
                     saveFileDialog.FilterIndex = 1;
                     saveFileDialog.RestoreDirectory = true;
                     saveFileDialog.FileName = $"浓度温度数据_从站{numSlaveId.Value}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                     if (saveFileDialog.ShowDialog() == DialogResult.OK)
                     {
                         lock (_dataLock)
                         {
                             using (StreamWriter writer = new StreamWriter(saveFileDialog.FileName, false, Encoding.UTF8))
                             {
                                 // 写入表头
                                 writer.WriteLine($"# 从站地址: {numSlaveId.Value}");
                                 writer.WriteLine("时间,原始浓度,温度,中值+一阶滞后滤波,卡尔曼滤波,中值+卡尔曼滤波");

                                 // 写入数据
                                 for (int i = 0; i < _timeStamps.Count; i++)
                                 {
                                     double medianExpValue = i < _filteredData1.Count ? _filteredData1[i] : double.NaN;
                                     double kalmanValue = i < _filteredData2.Count ? _filteredData2[i] : double.NaN;
                                     double medianKalmanValue = i < _filteredData3.Count ? _filteredData3[i] : double.NaN;

                                     writer.WriteLine($"{_timeStamps[i]:yyyy-MM-dd HH:mm:ss.fff}," +
                                                    $"{_concentrationData[i]:F2}," +
                                                    $"{_temperatureData[i]:F2}," +
                                                    $"{(double.IsNaN(medianExpValue) ? "" : medianExpValue.ToString("F2"))}," +
                                                    $"{(double.IsNaN(kalmanValue) ? "" : kalmanValue.ToString("F2"))}," +
                                                    $"{(double.IsNaN(medianKalmanValue) ? "" : medianKalmanValue.ToString("F2"))}");
                                 }
                             }
                         }

                         MessageBox.Show($"数据已保存到: {saveFileDialog.FileName}", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                         LogMessage($"浓度温度数据已保存到: {saveFileDialog.FileName}");
                     }
                 }
             }
             catch (Exception ex)
             {
                 MessageBox.Show($"保存数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                 LogMessage($"保存数据失败: {ex.Message}");
             }
         }*/

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            SaveFilterParameters();
            SaveSensorsConfiguration();
            SaveAppConfig();
            RecOp("退出", "程序关闭");
            switch (_sessLog != null ? 1 : 0)
            {
                case 1:
                    _sessLog.Log_Flush();
                    break;
                default:
                    break;
            }
            StopMonitoring();
            _sensorMgr?.Sns_DisconnectAll();
            _deviceHostPanel?.Host_Stop();
            if (_uiTimer != null)
            {
                _uiTimer.Stop();
                _uiTimer.Dispose();
            }

            if (_modbusProtocol != null)
            {
                _modbusProtocol.Disconnect();
                _modbusProtocol.Dispose();
            }
            if (_portGuard != null)
            {
                _portGuard.ReleaseOwner(t_PortOwner.Single);
            }

            LogMessage("程序已关闭");
        }

        #endregion

        private void btnApplyFilterParams_Click_1(object sender, EventArgs e)
        {

            try
            {
                // 重新创建滤波器实例
                _medianExpFilter = new MedianExponentialFilter(
                    (int)numMedianWindow.Value,
                    (double)numAlpha.Value);

                _kalmanFilter = new KalmanFilter(
                    (double)numKalmanQ.Value,
                    (double)numKalmanR.Value);

                _medianKalmanFilter = new MedianKalmanFilter(
                    (int)numMedianKalmanWindow.Value,
                    (double)numMedianKalmanQ.Value,
                    (double)numMedianKalmanR.Value);
                SyncFilterPipe();

                // 重新处理所有数据
                for (int i = 0; i < _rawData.Count; i++)
                {
                    double rawValue = _rawData[i];

                    if (chkEnableMedianExp.Checked)
                        _filteredData1[i] = _medianExpFilter.Process(rawValue);
                    else
                        _filteredData1[i] = double.NaN;

                    if (chkEnableKalman.Checked)
                        _filteredData2[i] = _kalmanFilter.Process(rawValue);
                    else
                        _filteredData2[i] = double.NaN;

                    if (chkEnableMedianKalman.Checked)
                        _filteredData3[i] = _medianKalmanFilter.Process(rawValue);
                    else
                        _filteredData3[i] = double.NaN;
                }

                // 更新显示：全量重建后走增量路径
                _mainChartSynced = 0;
                _filterChartSynced = 0;
                chartConcentration.Series["原始浓度"].Points.Clear();
                _medianExpSeries.Points.Clear();
                _kalmanSeries.Points.Clear();
                _medianKalmanSeries.Points.Clear();
                chartFilterResults.Series["原始数据"].Points.Clear();
                chartFilterResults.Series["中值+一阶滞后"].Points.Clear();
                chartFilterResults.Series["卡尔曼滤波"].Points.Clear();
                chartFilterResults.Series["中值+卡尔曼"].Points.Clear();
                UpdateChart();
                UpdateFilterChart();
                UpdateFilterDataGridView();
                UpdateFilterStatistics();

                LogMessage("滤波参数已应用并重新计算");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"应用滤波参数失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"应用滤波参数失败: {ex.Message}");
            }
        }

        private void btnResetFilters_Click_1(object sender, EventArgs e)
        {

            try
            {
                ClearFilterData();
                _filterChartSynced = 0;
                // 重新初始化滤波器
                _medianExpFilter = new MedianExponentialFilter(
                    (int)numMedianWindow.Value,
                    (double)numAlpha.Value);

                _kalmanFilter = new KalmanFilter(
                    (double)numKalmanQ.Value,
                    (double)numKalmanR.Value);

                _medianKalmanFilter = new MedianKalmanFilter(
                    (int)numMedianKalmanWindow.Value,
                    (double)numMedianKalmanQ.Value,
                    (double)numMedianKalmanR.Value);

                // 清空图表
                chartFilterResults.Series["原始数据"].Points.Clear();
                chartFilterResults.Series["中值+一阶滞后"].Points.Clear();
                chartFilterResults.Series["卡尔曼滤波"].Points.Clear();
                chartFilterResults.Series["中值+卡尔曼"].Points.Clear();

                // 清空主图表滤波曲线
                _medianExpSeries.Points.Clear();
                _kalmanSeries.Points.Clear();
                _medianKalmanSeries.Points.Clear();

                // 清空数据表格
                dgvFilterData.Rows.Clear();

                // 重置统计显示
                lblMedianExpStats.Text = "中值+一阶滞后: 等待数据...";
                lblKalmanStats.Text = "卡尔曼滤波: 等待数据...";
                lblMedianKalmanStats.Text = "中值+卡尔曼: 等待数据...";

                LogMessage("滤波器已重置");
            }
            catch (Exception ex)
            {
                LogMessage($"重置滤波器失败: {ex.Message}");
            }
        }

        private void btnClearCharts_Click_1(object sender, EventArgs e)
        {
            lock (_dataLock)
            {
                // 1. 清空单传感器数据列表
                _concentrationData.Clear();
                _temperatureData.Clear();
                _timeStamps.Clear();
                _rawData.Clear();
                _filteredData1.Clear();
                _filteredData2.Clear();
                _filteredData3.Clear();
                _filterTimeStamps.Clear();
                _correctedConcentrationData.Clear();
                _mainChartSynced = 0;
                _filterChartSynced = 0;
                _state.Monitor.Clear();
                _state.Filter.Clear();
                _chartPres.Ch_ResetSyncCounters();

                // 2. 清空图表上所有固定系列的点（避免逐个判断，直接遍历系列名清空）
                string[] seriesNames = { "原始浓度", "中值+一阶滞后", "卡尔曼滤波", "中值+卡尔曼",
                                  "温度", "温度修正浓度", "模拟滤波", "VerticalMarkers", "RangeAvgLines" };
                foreach (string name in seriesNames)
                {
                    if (chartConcentration.Series.IndexOf(name) >= 0)
                        chartConcentration.Series[name].Points.Clear();
                }

                // 3. 清空数据表格
                dataGridView1.Rows.Clear();
                dgvFilterData.Rows.Clear();

                // 4. 清空模拟滤波数据
                _simFilteredData.Clear();
                _simFilterSeries?.Points.Clear();

                // 5. 清空多传感器数据（传感器列表和数据）
                foreach (var sensor in _sensors)
                {
                    sensor.ClearRuntimeData();
                }
                _multiWs?.UpdateAggSeries(_sensors);

                // 6. 清空自定义寄存器通道数据及曲线
                foreach (var ch in _customRegChannels)
                {
                    ch.Data.Clear();
                    ch.TimeStamps.Clear();
                    if (ch.CurveSeries != null)
                    {
                        ch.CurveSeries.Points.Clear();
                        // 如果需要停止连续读取，可添加：
                        // ch.IsEnabled = false;
                        // 对应的按钮文本还原为“读取”
                    }
                }

                // 7. 清空平均值线和峰峰值标注
                foreach (var line in _avgLineAnnotations)
                    chartConcentration.Annotations.Remove(line);
                _avgLineAnnotations.Clear();
                foreach (var text in _avgTextAnnotations)
                    chartConcentration.Annotations.Remove(text);
                _avgTextAnnotations.Clear();
                foreach (var txt in _peakToPeakAnnotations)
                    chartConcentration.Annotations.Remove(txt);
                _peakToPeakAnnotations.Clear();
                _rangeAvgSeries.Points.Clear();
                _verticalMarkerSeries.Points.Clear();
                _clickPoint1 = null;

                // 8. 重置原始浓度数据点颜色（如果之前有变色）
                Series originalSeries = chartConcentration.Series["原始浓度"];
                foreach (DataPoint pt in originalSeries.Points)
                {
                    pt.Color = Color.Black;
                    pt.MarkerColor = Color.Black;
                }

                LogMessage("所有图表和数据已清空");
            }
        }

        private void btnSaveData_Click_1(object sender, EventArgs e)
        {
            if (_isMultiMode)
            {
                BtnExportMultiCsv_Click();
                return;
            }
            try
            {
                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "CSV文件 (*.csv)|*.csv|所有文件 (*.*)|*.*";
                    saveFileDialog.FilterIndex = 1;
                    saveFileDialog.RestoreDirectory = true;
                    saveFileDialog.FileName = $"浓度温度数据_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        lock (_dataLock)
                        {
                            using (StreamWriter writer = new StreamWriter(saveFileDialog.FileName, false, Encoding.UTF8))
                            {
                                // 写入表头
                                writer.WriteLine("时间,原始浓度,温度,中值+一阶滞后滤波,卡尔曼滤波,中值+卡尔曼滤波");

                                // 写入数据
                                for (int i = 0; i < _timeStamps.Count; i++)
                                {
                                    double medianExpValue = i < _filteredData1.Count ? _filteredData1[i] : double.NaN;
                                    double kalmanValue = i < _filteredData2.Count ? _filteredData2[i] : double.NaN;
                                    double medianKalmanValue = i < _filteredData3.Count ? _filteredData3[i] : double.NaN;

                                    writer.WriteLine($"{_timeStamps[i]:yyyy-MM-dd HH:mm:ss.fff}," +
                                                   $"{_concentrationData[i]:F2}," +
                                                   $"{_temperatureData[i]:F2}," +
                                                   $"{(double.IsNaN(medianExpValue) ? "" : medianExpValue.ToString("F2"))}," +
                                                   $"{(double.IsNaN(kalmanValue) ? "" : kalmanValue.ToString("F2"))}," +
                                                   $"{(double.IsNaN(medianKalmanValue) ? "" : medianKalmanValue.ToString("F2"))}");
                                }
                            }
                        }

                        MessageBox.Show($"数据已保存到: {saveFileDialog.FileName}", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LogMessage($"浓度温度数据已保存到: {saveFileDialog.FileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage($"保存数据失败: {ex.Message}");
            }


        }



        private void btnClearLog_Click_1(object sender, EventArgs e)
        {
            btnClearLog_Click(sender, e);
        }

        private void numYAxisMax_ValueChanged(object sender, EventArgs e)
        {

        }



        private void ToggleCustomChannel(int index)
        {
            var ch = _customRegChannels[index];
            if (string.IsNullOrEmpty(ch.AddressBox.Text.Trim()))
            {
                MessageBox.Show("请先输入寄存器地址（十六进制）");
                return;
            }

            if (!ch.IsEnabled)
            {
                try
                {
                    ch.CachedAddr = Convert.ToUInt16(ch.AddressBox.Text.Trim(), 16);
                    ch.HasCachedAddr = true;
                }
                catch
                {
                    MessageBox.Show("寄存器地址格式无效（请输入十六进制）");
                    return;
                }
            }

            ch.IsEnabled = !ch.IsEnabled;

            Button btn = null;
            switch (index)
            {
                case 0: btn = button1; break;
                case 1: btn = button2; break;
                case 2: btn = button3; break;
                case 3: btn = button4; break;
            }
            btn.Text = ch.IsEnabled ? "停止" : "读取";

            ch.ShowCurveCheckBox.Enabled = ch.IsEnabled;
            if (!ch.IsEnabled)
            {
                ch.ShowCurveCheckBox.Checked = false;
                ch.HasCachedAddr = false;
            }

            if (ch.IsEnabled)
            {
                var series = new Series($"自定义{index + 1}")
                {
                    ChartType = SeriesChartType.FastLine,
                    Color = ch.CurveColor,
                    BorderWidth = 2,
                    XValueType = ChartValueType.DateTime,
                    YAxisType = AxisType.Primary,
                    Enabled = ch.ShowCurveCheckBox.Checked,
                    LegendText = $"自定义{index + 1}"
                };
                chartConcentration.Series.Add(series);
                ch.CurveSeries = series;
                ch.Data.Clear();
                ch.TimeStamps.Clear();
                ch.ChartPointCount = 0;
                ch.LatestValue = double.NaN;
                LogMessage($"自定义通道{index + 1} 开始连续读取");
            }
            else
            {
                if (ch.CurveSeries != null)
                {
                    chartConcentration.Series.Remove(ch.CurveSeries);
                    ch.CurveSeries = null;
                }
                LogMessage($"自定义通道{index + 1} 停止连续读取");
            }
        }

        private void CustomCurveCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < _customRegChannels.Length; i++)
            {
                if (_customRegChannels[i].ShowCurveCheckBox == sender)
                {
                    if (_customRegChannels[i].CurveSeries != null)
                        _customRegChannels[i].CurveSeries.Enabled = _customRegChannels[i].ShowCurveCheckBox.Checked;
                    break;
                }
            }
        }
    }
}