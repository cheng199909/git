using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ModbusASCIIClient.Controls
{
    // ==================== 区域：718 测量页虚拟同屏 ====================
    public sealed class VirtualDeviceScreen : UserControl
    {
        #region 配色

        private static readonly Color ColPanel = Color.FromArgb(28, 32, 38);
        private static readonly Color ColPanelHi = Color.FromArgb(40, 46, 54);
        private static readonly Color ColText = Color.FromArgb(236, 240, 244);
        private static readonly Color ColMuted = Color.FromArgb(140, 150, 160);
        private static readonly Color ColAccent = Color.FromArgb(13, 160, 170);
        private static readonly Color ColWarn = Color.FromArgb(220, 80, 70);
        private static readonly Color ColOk = Color.FromArgb(70, 180, 120);
        private static readonly Color ColBtn = Color.FromArgb(52, 60, 70);
        private static readonly Color ColBtnHi = Color.FromArgb(70, 130, 140);

        #endregion

        #region 控件

        private readonly Label _lblTitle = new Label();
        private readonly Label _lblConc = new Label();
        private readonly Label _lblUnit = new Label();
        private readonly Label _lblPeak = new Label();
        private readonly Label _lblTemp = new Label();
        private readonly Label _lblBat = new Label();
        private readonly Label _lblWarn = new Label();
        private readonly Label _lblMeas = new Label();
        private readonly Label _lblRange = new Label();
        private readonly Label _lblStatus = new Label();
        private readonly CheckBox _chkLock = new CheckBox();
        private readonly Button _btnZero = new Button();
        private readonly Button _btnMeas = new Button();
        private readonly Button _btnPeak = new Button();
        private readonly Button _btnR50 = new Button();
        private readonly Button _btnR1000 = new Button();
        private readonly Button _btnGoto2 = new Button();

        #endregion

        #region 状态

        private double _conc;
        private double _peak;
        private double _temp;
        private double _bat;
        private bool _warn;
        private bool _measOn = true;
        private bool _range1000;
        private int _scr = 2;
        private bool _remoteLock;

        #endregion

        #region 事件

        public event Action ZeroClick;
        public event Action MeasToggleClick;
        public event Action ClearPeakClick;
        public event Action Range50Click;
        public event Action Range1000Click;
        public event Action GotoMeasClick;
        public event Action<bool> LockChanged;

        #endregion

        public VirtualDeviceScreen()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            UpdateStyles();
            DoubleBuffered = true;
            MinimumSize = new Size(220, 300);
            BackColor = ColPanel;
            Padding = new Padding(10);
            BuildUi();
        }

        #region 公开更新

        public void ApplySample(double conc, double peak, double temp, double bat, bool warn)
        {
            _conc = conc;
            _peak = peak;
            _temp = temp;
            _bat = bat;
            _warn = warn;
            RefreshLabels();
        }

        public void ApplyStatus(int scr, bool measOn, bool range1000, bool remoteLock)
        {
            _scr = scr;
            _measOn = measOn;
            _range1000 = range1000;
            _remoteLock = remoteLock;
            if (_chkLock.Checked != remoteLock)
            {
                _chkLock.CheckedChanged -= OnLockChanged;
                _chkLock.Checked = remoteLock;
                _chkLock.CheckedChanged += OnLockChanged;
            }
            RefreshLabels();
        }

        public bool IsLockChecked
        {
            get { return _chkLock.Checked; }
        }

        public void SetLockChecked(bool on)
        {
            if (_chkLock.Checked == on)
            {
                return;
            }
            _chkLock.CheckedChanged -= OnLockChanged;
            _chkLock.Checked = on;
            _chkLock.CheckedChanged += OnLockChanged;
            _remoteLock = on;
            RefreshLabels();
        }

        #endregion

        #region UI

        private void BuildUi()
        {
            _lblTitle.Text = "718 虚拟同屏";
            _lblTitle.ForeColor = ColMuted;
            _lblTitle.BackColor = Color.Transparent;
            _lblTitle.Font = new Font("Microsoft YaHei UI", 8.5f);
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(12, 10);
            Controls.Add(_lblTitle);

            _lblStatus.Text = "Screen2 · 待机";
            _lblStatus.ForeColor = ColAccent;
            _lblStatus.BackColor = Color.Transparent;
            _lblStatus.Font = new Font("Consolas", 8.5f);
            _lblStatus.AutoSize = true;
            _lblStatus.Location = new Point(12, 30);
            Controls.Add(_lblStatus);

            _lblConc.Text = "--.--";
            _lblConc.ForeColor = ColText;
            _lblConc.BackColor = Color.Transparent;
            _lblConc.Font = new Font("Consolas", 28f, FontStyle.Bold);
            _lblConc.AutoSize = true;
            _lblConc.Location = new Point(16, 58);
            Controls.Add(_lblConc);

            _lblUnit.Text = "ppm";
            _lblUnit.ForeColor = ColMuted;
            _lblUnit.BackColor = Color.Transparent;
            _lblUnit.Font = new Font("Microsoft YaHei UI", 11f);
            _lblUnit.AutoSize = true;
            _lblUnit.Location = new Point(16, 102);
            Controls.Add(_lblUnit);

            _lblPeak.Text = "峰值 --";
            _lblPeak.ForeColor = ColMuted;
            _lblPeak.BackColor = Color.Transparent;
            _lblPeak.Font = new Font("Microsoft YaHei UI", 9f);
            _lblPeak.AutoSize = true;
            _lblPeak.Location = new Point(16, 130);
            Controls.Add(_lblPeak);

            _lblTemp.Text = "温度 --";
            _lblTemp.ForeColor = ColMuted;
            _lblTemp.BackColor = Color.Transparent;
            _lblTemp.Font = new Font("Microsoft YaHei UI", 9f);
            _lblTemp.AutoSize = true;
            _lblTemp.Location = new Point(120, 130);
            Controls.Add(_lblTemp);

            _lblBat.Text = "电量 --";
            _lblBat.ForeColor = ColMuted;
            _lblBat.BackColor = Color.Transparent;
            _lblBat.Font = new Font("Microsoft YaHei UI", 9f);
            _lblBat.AutoSize = true;
            _lblBat.Location = new Point(16, 152);
            Controls.Add(_lblBat);

            _lblWarn.Text = "正常";
            _lblWarn.ForeColor = ColOk;
            _lblWarn.BackColor = Color.Transparent;
            _lblWarn.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            _lblWarn.AutoSize = true;
            _lblWarn.Location = new Point(120, 152);
            Controls.Add(_lblWarn);

            _lblMeas.Text = "测量: --";
            _lblMeas.ForeColor = ColText;
            _lblMeas.BackColor = Color.Transparent;
            _lblMeas.Font = new Font("Microsoft YaHei UI", 8.5f);
            _lblMeas.AutoSize = true;
            _lblMeas.Location = new Point(16, 176);
            Controls.Add(_lblMeas);

            _lblRange.Text = "量程: --";
            _lblRange.ForeColor = ColText;
            _lblRange.BackColor = Color.Transparent;
            _lblRange.Font = new Font("Microsoft YaHei UI", 8.5f);
            _lblRange.AutoSize = true;
            _lblRange.Location = new Point(120, 176);
            Controls.Add(_lblRange);

            _chkLock.Text = "远程锁触控";
            _chkLock.ForeColor = ColText;
            _chkLock.BackColor = Color.Transparent;
            _chkLock.Font = new Font("Microsoft YaHei UI", 8.5f);
            _chkLock.AutoSize = true;
            _chkLock.Location = new Point(16, 200);
            _chkLock.CheckedChanged += OnLockChanged;
            Controls.Add(_chkLock);

            MakeBtn(_btnZero, "校零", 12, 228, 64, () => Raise(ZeroClick));
            MakeBtn(_btnMeas, "测量", 84, 228, 64, () => Raise(MeasToggleClick));
            MakeBtn(_btnPeak, "清峰", 156, 228, 64, () => Raise(ClearPeakClick));
            MakeBtn(_btnR50, "50", 12, 264, 48, () => Raise(Range50Click));
            MakeBtn(_btnR1000, "1000", 68, 264, 56, () => Raise(Range1000Click));
            MakeBtn(_btnGoto2, "回测量页", 132, 264, 88, () => Raise(GotoMeasClick));

            Resize += (s, e) => LayoutFit();
            LayoutFit();
        }

        private void MakeBtn(Button b, string text, int x, int y, int w, Action click)
        {
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = ColBtn;
            b.ForeColor = ColText;
            b.Font = new Font("Microsoft YaHei UI", 8.5f);
            b.Size = new Size(w, 28);
            b.Location = new Point(x, y);
            b.Cursor = Cursors.Hand;
            b.Click += (s, e) => click();
            b.MouseEnter += (s, e) => b.BackColor = ColBtnHi;
            b.MouseLeave += (s, e) => b.BackColor = ColBtn;
            Controls.Add(b);
        }

        private void LayoutFit()
        {
            int w = Math.Max(ClientSize.Width, 220);
            _lblConc.Location = new Point(16, 58);
            _lblUnit.Location = new Point(Math.Min(w - 56, 170), 78);
        }

        private void RefreshLabels()
        {
            _lblConc.Text = _conc.ToString("0.00");
            _lblConc.ForeColor = _warn ? ColWarn : ColText;
            _lblPeak.Text = "峰值 " + _peak.ToString("0.00");
            _lblTemp.Text = "温度 " + _temp.ToString("0.0") + "℃";
            _lblBat.Text = "电量 " + _bat.ToString("0") + "%";
            _lblWarn.Text = _warn ? "告警" : "正常";
            _lblWarn.ForeColor = _warn ? ColWarn : ColOk;
            _lblMeas.Text = _measOn ? "测量: 开" : "测量: 关";
            _lblRange.Text = _range1000 ? "量程: 1000" : "量程: 50";
            _lblStatus.Text = "Screen" + _scr + (_remoteLock ? " · 远程锁" : " · 本地可触");
            _btnMeas.Text = _measOn ? "停止" : "开始";
            Invalidate();
        }

        private void OnLockChanged(object sender, EventArgs e)
        {
            Action<bool> h = LockChanged;
            if (h != null)
            {
                h(_chkLock.Checked);
            }
        }

        private static void Raise(Action h)
        {
            if (h != null)
            {
                h();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Color.FromArgb(70, 80, 90)))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                ClientRectangle, ColPanel, ColPanelHi, 90f))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                e.Graphics.DrawLine(pen, 10, 48, Width - 10, 48);
                e.Graphics.DrawLine(pen, 10, 220, Width - 10, 220);
            }
        }

        #endregion
    }
}
