using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModbusASCIIClient.Controls
{
    // ==================== 区域：通信页多传感器入口 ====================
    public sealed class MultiSensorPanel : UserControl
    {
        #region 字段

        private readonly GroupBox _group;
        private readonly CheckBox _chkMulti;
        private readonly Button _btnOpen;

        #endregion

        #region 属性

        public CheckBox ChkMultiMode { get { return _chkMulti; } }

        #endregion

        #region 事件

        public event EventHandler MultiModeChanged;
        public event EventHandler OpenWorkspaceClick;

        #endregion

        #region 构造

        public MultiSensorPanel()
        {
            Size = new Size(420, 120);
            BackColor = UiTheme.BgApp;
            Font = UiTheme.FontUi;

            _group = new GroupBox
            {
                Text = "多传感器",
                Dock = DockStyle.Fill,
                Font = UiTheme.FontTitle,
                ForeColor = UiTheme.Accent,
                BackColor = UiTheme.BgCard,
                Padding = new Padding(12, 10, 12, 12)
            };

            _chkMulti = new CheckBox
            {
                Text = "启用多传感器模式",
                Location = new Point(20, 36),
                AutoSize = true,
                ForeColor = UiTheme.TextPrimary
            };
            _chkMulti.CheckedChanged += (s, e) => MultiModeChanged?.Invoke(s, e);

            _btnOpen = new Button
            {
                Text = "打开多传感器工作台",
                Location = new Point(20, 70),
                Size = new Size(200, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = UiTheme.Accent,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnOpen.FlatAppearance.BorderSize = 0;
            _btnOpen.Click += (s, e) => OpenWorkspaceClick?.Invoke(s, e);

            Label tip = new Label
            {
                Text = "设备管理、对比曲线、分析与导出请在「多传感器」页操作",
                Location = new Point(230, 76),
                AutoSize = true,
                ForeColor = UiTheme.TextMuted
            };

            _group.Controls.Add(_chkMulti);
            _group.Controls.Add(_btnOpen);
            _group.Controls.Add(tip);
            Controls.Add(_group);
        }

        #endregion
    }
}
