using System;
using System.Drawing;
using System.Windows.Forms;
using ModbusASCIIClient.Services;

namespace ModbusASCIIClient.Controls
{
    // ==================== 区域：AI诊断页 ====================
    public sealed class AiAskPanel : UserControl
    {
        #region 控件

        private readonly Button BtnAi = new Button();
        private readonly Button BtnDo = new Button();
        private readonly Button BtnKey = new Button();
        private readonly Button BtnMark = new Button();
        private readonly Button BtnCmp = new Button();
        private readonly Button BtnExp = new Button();
        private readonly Button BtnClr = new Button();
        private readonly TextBox TxtQ = new TextBox();
        private readonly TextBox TxtKey = new TextBox();
        private readonly TextBox TxtAns = new TextBox();
        private readonly Label Lbl = new Label();
        private readonly CheckBox ChkAll = new CheckBox();
        private readonly CheckBox ChkReason = new CheckBox();
        private readonly CheckBox ChkAlm = new CheckBox();
        private readonly FlowLayoutPanel FlowQuick = new FlowLayoutPanel();
        private readonly FlowLayoutPanel FlowTool = new FlowLayoutPanel();

        #endregion

        public event Action<string> AskWanted;
        public event Action<string> KeySave;
        public event Action DoWanted;
        public event Action MarkWanted;
        public event Action CmpWanted;
        public event Action ExpWanted;
        public event Action ClrWanted;
        public event Action HistWanted;
        public event Action OpenLogWanted;
        public event Action OptChanged;

        public AiAskPanel()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(236, 241, 245);
            Padding = new Padding(12, 10, 12, 10);
            BuildAskRow();
            BuildQuickRow();
            BuildToolRow();
            TxtQ.Multiline = true;
            TxtQ.ScrollBars = ScrollBars.Vertical;
            TxtAns.Multiline = true;
            TxtAns.ReadOnly = true;
            TxtAns.ScrollBars = ScrollBars.Vertical;
            TxtAns.BackColor = Color.White;
            TxtAns.Font = new Font("Microsoft YaHei UI", 10f);
            TxtAns.Text = "本页为 AI 诊断。数据来自其它页的最新采样。"
                + "快捷诊断 / 多轮追问 / 跨页 / 告警自动问 / 快照对比 / 导出 / 推理模型。"
                + "动手须点「执行建议」。";
            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.FromArgb(236, 241, 245)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Panel ask = new Panel { Dock = DockStyle.Fill };
            ask.Controls.Add(BtnAi);
            ask.Controls.Add(BtnDo);
            ask.Controls.Add(Lbl);
            ask.Controls.Add(TxtKey);
            ask.Controls.Add(BtnKey);
            root.Controls.Add(ask, 0, 0);
            root.Controls.Add(FlowQuick, 0, 1);
            root.Controls.Add(FlowTool, 0, 2);
            TxtQ.Dock = DockStyle.Fill;
            root.Controls.Add(TxtQ, 0, 3);
            TxtAns.Dock = DockStyle.Fill;
            root.Controls.Add(TxtAns, 0, 4);
            Controls.Add(root);
            ask.Resize += (s, e) => LayoutAsk(ask.Width);
            LayoutAsk(800);
        }

        public string Ai_Key()
        {
            return TxtKey.Text ?? "";
        }

        public void Ai_SetKey(string key)
        {
            TxtKey.Text = key ?? "";
        }

        public t_AiOpt Ai_Opt()
        {
            t_AiOpt o = new t_AiOpt();
            o.Reason = ChkReason.Checked;
            o.AllPage = ChkAll.Checked;
            o.AutoAlm = ChkAlm.Checked;
            return o;
        }

        public void Ai_SetOpt(t_AiOpt o)
        {
            switch (o != null ? 1 : 0)
            {
                case 1:
                    ChkReason.Checked = o.Reason;
                    ChkAll.Checked = o.AllPage;
                    ChkAlm.Checked = o.AutoAlm;
                    break;
                default:
                    break;
            }
        }

        public void Ai_Busy(bool on)
        {
            BtnAi.Enabled = !on;
            BtnDo.Enabled = false;
            FlowQuick.Enabled = !on;
            TxtAns.Text = on ? "正在分析（含机器预判；诊断题会走推理模型）…" : TxtAns.Text;
        }

        public void Ai_Ans(string text, int actN)
        {
            TxtAns.Text = string.IsNullOrEmpty(text) ? "(无回答)" : text;
            BtnAi.Enabled = true;
            FlowQuick.Enabled = true;
            BtnDo.Enabled = actN > 0;
        }

        public string Ai_Text()
        {
            return TxtAns.Text ?? "";
        }

        public void Ai_Did()
        {
            BtnDo.Enabled = false;
        }

        public void Ai_Q(string q)
        {
            TxtQ.Text = q ?? "";
        }

        #region 内部

        private void BuildAskRow()
        {
            StyleBtn(BtnAi, "问AI", Color.FromArgb(46, 125, 87));
            BtnAi.Click += (s, e) => FireAsk(TxtQ.Text ?? "");
            StyleBtn(BtnDo, "执行建议", Color.FromArgb(180, 120, 40));
            BtnDo.Enabled = false;
            BtnDo.Click += (s, e) => Fire(DoWanted);
            TxtQ.Font = new Font("Microsoft YaHei UI", 9f);
            TxtQ.Text = "请根据当前数据简要分析；要动手请写明读写/校准/718命令。";
            Lbl.Text = "Key";
            Lbl.AutoSize = true;
            Lbl.ForeColor = Color.FromArgb(110, 124, 140);
            TxtKey.UseSystemPasswordChar = true;
            TxtKey.Font = new Font("Consolas", 9f);
            StyleBtn(BtnKey, "保存Key", Color.FromArgb(90, 110, 128));
            BtnKey.Click += (s, e) =>
            {
                switch (KeySave != null ? 1 : 0)
                {
                    case 1:
                        KeySave(TxtKey.Text ?? "");
                        break;
                    default:
                        break;
                }
            };
        }

        private void BuildQuickRow()
        {
            FlowQuick.Dock = DockStyle.Fill;
            FlowQuick.WrapContents = false;
            FlowQuick.AutoSize = false;
            AddQuick("尖峰", "看浓度曲线有没有尖峰或毛刺，说明可能原因。");
            AddQuick("漂移", "判断是缓慢漂移还是阶跃突变，并指出依据。");
            AddQuick("滤波拖尾", "看中值/一阶/卡尔曼有没有滞后或拖尾。");
            AddQuick("卡哪一级", "718链路从HEX到显示，指出卡在哪一级。");
            AddQuick("分析操作", "请根据【会话记录】里的最近采样和操作，总结：我做了什么、数据如何变化、有无异常，并给出下一步建议。");
            ChkAll.Text = "跨页";
            ChkAll.AutoSize = true;
            ChkAll.CheckedChanged += (s, e) => Fire(OptChanged);
            ChkReason.Text = "推理模型";
            ChkReason.AutoSize = true;
            ChkReason.CheckedChanged += (s, e) => Fire(OptChanged);
            ChkAlm.Text = "告警自动问";
            ChkAlm.AutoSize = true;
            ChkAlm.CheckedChanged += (s, e) => Fire(OptChanged);
            FlowQuick.Controls.Add(ChkAll);
            FlowQuick.Controls.Add(ChkReason);
            FlowQuick.Controls.Add(ChkAlm);
        }

        private void BuildToolRow()
        {
            FlowTool.Dock = DockStyle.Fill;
            FlowTool.WrapContents = false;
            StyleBtn(BtnMark, "记下此刻", Color.FromArgb(70, 110, 150));
            StyleBtn(BtnCmp, "对比刚才", Color.FromArgb(70, 110, 150));
            StyleBtn(BtnExp, "导出诊断", Color.FromArgb(70, 110, 150));
            StyleBtn(BtnClr, "清空对话", Color.FromArgb(120, 90, 90));
            Button btnHist = new Button();
            Button btnOpen = new Button();
            StyleBtn(btnHist, "分析记录", Color.FromArgb(70, 110, 150));
            StyleBtn(btnOpen, "打开记录夹", Color.FromArgb(90, 110, 128));
            BtnMark.Click += (s, e) => Fire(MarkWanted);
            BtnCmp.Click += (s, e) => Fire(CmpWanted);
            BtnExp.Click += (s, e) => Fire(ExpWanted);
            BtnClr.Click += (s, e) => Fire(ClrWanted);
            btnHist.Click += (s, e) => Fire(HistWanted);
            btnOpen.Click += (s, e) => Fire(OpenLogWanted);
            btnOpen.Width = 96;
            FlowTool.Controls.Add(BtnMark);
            FlowTool.Controls.Add(BtnCmp);
            FlowTool.Controls.Add(btnHist);
            FlowTool.Controls.Add(btnOpen);
            FlowTool.Controls.Add(BtnExp);
            FlowTool.Controls.Add(BtnClr);
        }

        private void AddQuick(string title, string q)
        {
            Button b = new Button();
            StyleBtn(b, title, Color.FromArgb(50, 90, 130));
            b.Click += (s, e) =>
            {
                TxtQ.Text = q;
                FireAsk(q);
            };
            FlowQuick.Controls.Add(b);
        }

        private void LayoutAsk(int w)
        {
            int x;
            x = Math.Max(400, w);
            BtnAi.SetBounds(0, 4, 72, 26);
            BtnDo.SetBounds(80, 4, 84, 26);
            Lbl.Location = new Point(x - 290, 8);
            TxtKey.SetBounds(x - 258, 4, 180, 26);
            BtnKey.SetBounds(x - 72, 4, 72, 26);
        }

        private static void StyleBtn(Button b, string text, Color back)
        {
            b.Text = text;
            b.Width = 84;
            b.Height = 26;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = back;
            b.ForeColor = Color.White;
            b.Margin = new Padding(0, 2, 6, 0);
        }

        private void FireAsk(string q)
        {
            switch (AskWanted != null ? 1 : 0)
            {
                case 1:
                    AskWanted(q);
                    break;
                default:
                    break;
            }
        }

        private static void Fire(Action h)
        {
            switch (h != null ? 1 : 0)
            {
                case 1:
                    h();
                    break;
                default:
                    break;
            }
        }

        #endregion
    }
}
