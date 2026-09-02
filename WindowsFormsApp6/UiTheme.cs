using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace ModbusASCIIClient
{
    // ==================== 区域：界面主题 ====================
    public static class UiTheme
    {
        #region 配色

        public static readonly Color BgApp = Color.FromArgb(243, 246, 249);
        public static readonly Color BgPanel = Color.FromArgb(250, 252, 254);
        public static readonly Color BgCard = Color.White;
        public static readonly Color BgToolbar = Color.FromArgb(34, 45, 58);
        public static readonly Color Accent = Color.FromArgb(0, 120, 156);
        public static readonly Color AccentHover = Color.FromArgb(0, 148, 190);
        public static readonly Color Success = Color.FromArgb(46, 125, 87);
        public static readonly Color Danger = Color.FromArgb(196, 58, 52);
        public static readonly Color Warning = Color.FromArgb(210, 142, 44);
        public static readonly Color TextPrimary = Color.FromArgb(32, 43, 54);
        public static readonly Color TextMuted = Color.FromArgb(110, 124, 140);
        public static readonly Color Border = Color.FromArgb(218, 226, 233);
        public static readonly Color GridLine = Color.FromArgb(232, 238, 243);
        public static readonly Color ChartBack = Color.FromArgb(253, 254, 255);

        #endregion

        #region 字体

        private static Font _fontUi;
        private static Font _fontTitle;
        private static Font _fontMono;
        private static Font _fontStatus;

        public static Font FontUi
        {
            get
            {
                if (_fontUi == null)
                {
                    _fontUi = CreateFont("Microsoft YaHei UI", 9F, FontStyle.Regular);
                }
                return _fontUi;
            }
        }

        public static Font FontTitle
        {
            get
            {
                if (_fontTitle == null)
                {
                    _fontTitle = CreateFont("Microsoft YaHei UI", 10F, FontStyle.Bold);
                }
                return _fontTitle;
            }
        }

        public static Font FontMono
        {
            get
            {
                if (_fontMono == null)
                {
                    _fontMono = CreateFont("Consolas", 9.5F, FontStyle.Regular);
                }
                return _fontMono;
            }
        }

        public static Font FontStatus
        {
            get
            {
                if (_fontStatus == null)
                {
                    _fontStatus = CreateFont("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
                }
                return _fontStatus;
            }
        }

        private static Font CreateFont(string name, float size, FontStyle style)
        {
            Font result;
            try
            {
                result = new Font(name, size, style);
            }
            catch
            {
                result = new Font(FontFamily.GenericSansSerif, size, style);
            }
            return result;
        }

        #endregion

        #region 对外方法

        public static void Apply(Form form)
        {
            form.Font = FontUi;
            form.BackColor = BgApp;
            form.ForeColor = TextPrimary;
            form.Text = "SF6 气体监测上位机";
            form.StartPosition = FormStartPosition.CenterScreen;
            if (form.MinimumSize.Width < 1024)
            {
                form.MinimumSize = new Size(1024, 640);
            }

            StyleTree(form);
        }

        public static void StyleToolbar(Panel toolbar)
        {
            if (toolbar == null)
            {
                return;
            }
            toolbar.BackColor = BgToolbar;
            toolbar.Padding = new Padding(12, 10, 12, 10);
            foreach (Control c in toolbar.Controls)
            {
                Button btn = c as Button;
                if (btn != null)
                {
                    StyleToolbarButton(btn);
                }
            }
        }

        public static void StylePrimaryButton(Button btn)
        {
            if (btn == null)
            {
                return;
            }
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Accent;
            btn.ForeColor = Color.White;
            btn.Font = FontUi;
            btn.Cursor = Cursors.Hand;
            btn.Height = Math.Max(btn.Height, 34);
        }

        public static void StyleSuccessButton(Button btn)
        {
            if (btn == null)
            {
                return;
            }
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Success;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
        }

        public static void StyleDangerButton(Button btn)
        {
            if (btn == null)
            {
                return;
            }
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Danger;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
        }

        public static void StyleNeutralButton(Button btn)
        {
            if (btn == null)
            {
                return;
            }
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Border;
            btn.FlatAppearance.BorderSize = 1;
            btn.BackColor = BgCard;
            btn.ForeColor = TextPrimary;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
        }

        public static void StyleStatusLabel(Label lbl, bool connected)
        {
            if (lbl == null)
            {
                return;
            }
            lbl.Font = FontStatus;
            lbl.AutoSize = true;
            if (connected)
            {
                lbl.Text = "● 已连接";
                lbl.ForeColor = Success;
            }
            else
            {
                lbl.Text = "○ 未连接";
                lbl.ForeColor = Danger;
            }
        }

        public static void StyleChart(Chart chart)
        {
            if (chart == null)
            {
                return;
            }
            chart.BackColor = ChartBack;
            chart.BorderlineColor = Border;
            chart.BorderlineDashStyle = ChartDashStyle.Solid;
            chart.BorderlineWidth = 1;
            chart.Font = FontUi;
            foreach (ChartArea area in chart.ChartAreas)
            {
                area.BackColor = Color.White;
                area.BorderColor = Border;
                area.AxisX.MajorGrid.LineColor = GridLine;
                area.AxisY.MajorGrid.LineColor = GridLine;
                area.AxisX.LineColor = Border;
                area.AxisY.LineColor = Border;
                area.AxisX.TitleFont = FontUi;
                area.AxisY.TitleFont = FontUi;
                area.AxisX.LabelStyle.Font = FontUi;
                area.AxisY.LabelStyle.Font = FontUi;
                area.AxisX.TitleForeColor = TextMuted;
                area.AxisY.TitleForeColor = TextMuted;
            }
            foreach (Legend legend in chart.Legends)
            {
                legend.BackColor = Color.FromArgb(245, 248, 250);
                legend.ForeColor = TextPrimary;
                legend.Font = FontUi;
                legend.BorderColor = Border;
            }
        }

        public static void StyleDataGrid(DataGridView grid)
        {
            if (grid == null)
            {
                return;
            }
            grid.BackgroundColor = BgCard;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.GridColor = GridLine;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(31, 111, 139);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = FontTitle;
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersHeight = 34;
            grid.DefaultCellStyle.Font = FontUi;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(210, 232, 240);
            grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 249, 251);
            grid.RowTemplate.Height = 28;
        }

        #endregion

        #region 内部方法

        private static void StyleTree(Control root)
        {
            foreach (Control c in root.Controls)
            {
                StyleControl(c);
                if (c.HasChildren)
                {
                    StyleTree(c);
                }
            }
        }

        private static void StyleControl(Control c)
        {
            TabControl tabs = c as TabControl;
            if (tabs != null)
            {
                tabs.Font = FontTitle;
                tabs.Padding = new Point(14, 8);
                return;
            }

            TabPage page = c as TabPage;
            if (page != null)
            {
                page.BackColor = BgApp;
                page.ForeColor = TextPrimary;
                page.Padding = new Padding(8);
                return;
            }

            GroupBox box = c as GroupBox;
            if (box != null)
            {
                box.ForeColor = Accent;
                box.Font = FontTitle;
                box.BackColor = BgCard;
                box.Padding = new Padding(10, 8, 10, 10);
                return;
            }

            Panel panel = c as Panel;
            if (panel != null)
            {
                if (string.Equals(panel.Name, "panel1", StringComparison.Ordinal))
                {
                    StyleToolbar(panel);
                }
                else if (string.Equals(panel.Name, "panel2", StringComparison.Ordinal))
                {
                    panel.BackColor = BgPanel;
                }
                return;
            }

            Label label = c as Label;
            if (label != null)
            {
                if (!string.Equals(label.Name, "lblStatus", StringComparison.Ordinal))
                {
                    label.ForeColor = TextMuted;
                    label.Font = FontUi;
                }
                return;
            }

            TextBox tb = c as TextBox;
            if (tb != null)
            {
                tb.BorderStyle = BorderStyle.FixedSingle;
                tb.BackColor = Color.White;
                tb.ForeColor = TextPrimary;
                if (tb.Multiline || string.Equals(tb.Name, "txtLog", StringComparison.Ordinal) ||
                    string.Equals(tb.Name, "txtResponse", StringComparison.Ordinal) ||
                    string.Equals(tb.Name, "txtCustomMessage", StringComparison.Ordinal))
                {
                    tb.Font = FontMono;
                    tb.BackColor = Color.FromArgb(250, 251, 252);
                }
                return;
            }

            ComboBox cmb = c as ComboBox;
            if (cmb != null)
            {
                cmb.FlatStyle = FlatStyle.Flat;
                cmb.BackColor = Color.White;
                cmb.ForeColor = TextPrimary;
                return;
            }

            NumericUpDown num = c as NumericUpDown;
            if (num != null)
            {
                num.BorderStyle = BorderStyle.FixedSingle;
                num.BackColor = Color.White;
                return;
            }

            CheckBox chk = c as CheckBox;
            if (chk != null)
            {
                chk.ForeColor = TextPrimary;
                chk.Font = FontUi;
                return;
            }

            Button btn = c as Button;
            if (btn != null)
            {
                StyleButtonByRole(btn);
                return;
            }

            DataGridView grid = c as DataGridView;
            if (grid != null)
            {
                StyleDataGrid(grid);
                return;
            }

            Chart chart = c as Chart;
            if (chart != null)
            {
                StyleChart(chart);
            }
        }

        private static void StyleButtonByRole(Button btn)
        {
            string name = btn.Name ?? string.Empty;
            string text = btn.Text ?? string.Empty;

            if (name.IndexOf("Connect", StringComparison.OrdinalIgnoreCase) >= 0 &&
                text.IndexOf("断开", StringComparison.Ordinal) < 0)
            {
                StylePrimaryButton(btn);
                return;
            }
            if (name.IndexOf("Start", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("开始", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("应用", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("保存", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("导出", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("连接所有", StringComparison.Ordinal) >= 0)
            {
                StylePrimaryButton(btn);
                return;
            }
            if (name.IndexOf("Stop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("停止", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("断开", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("清空", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("重置", StringComparison.Ordinal) >= 0)
            {
                StyleDangerButton(btn);
                return;
            }
            if (text.IndexOf("校准", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("读取", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("发送", StringComparison.Ordinal) >= 0)
            {
                StyleSuccessButton(btn);
                return;
            }
            StyleNeutralButton(btn);
        }

        private static void StyleToolbarButton(Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
            btn.Font = FontUi;
            btn.Height = 42;
            string text = btn.Text ?? string.Empty;
            if (text.IndexOf("清空", StringComparison.Ordinal) >= 0)
            {
                btn.BackColor = Color.FromArgb(160, 70, 65);
                btn.ForeColor = Color.White;
            }
            else if (text.IndexOf("保存", StringComparison.Ordinal) >= 0 ||
                     text.IndexOf("导出", StringComparison.Ordinal) >= 0)
            {
                btn.BackColor = Accent;
                btn.ForeColor = Color.White;
            }
            else
            {
                btn.BackColor = Color.FromArgb(52, 73, 94);
                btn.ForeColor = Color.White;
            }
        }

        #endregion
    }
}
