using System;
using System.Drawing;

namespace ModbusASCIIClient
{
    public partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.Windows.Forms.DataVisualization.Charting.ChartArea chartArea3 = new System.Windows.Forms.DataVisualization.Charting.ChartArea();
            System.Windows.Forms.DataVisualization.Charting.Legend legend3 = new System.Windows.Forms.DataVisualization.Charting.Legend();
            System.Windows.Forms.DataVisualization.Charting.Series series6 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataVisualization.Charting.ChartArea chartArea4 = new System.Windows.Forms.DataVisualization.Charting.ChartArea();
            System.Windows.Forms.DataVisualization.Charting.Legend legend4 = new System.Windows.Forms.DataVisualization.Charting.Legend();
            System.Windows.Forms.DataVisualization.Charting.Series series7 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.Windows.Forms.DataVisualization.Charting.Series series8 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.Windows.Forms.DataVisualization.Charting.Series series9 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.Windows.Forms.DataVisualization.Charting.Series series10 = new System.Windows.Forms.DataVisualization.Charting.Series();
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabPage1 = new System.Windows.Forms.TabPage();
            this.groupBox8 = new System.Windows.Forms.GroupBox();
            this.label17 = new System.Windows.Forms.Label();
            this.numGasConcentration = new System.Windows.Forms.NumericUpDown();
            this.btnCalibrateFullScale = new System.Windows.Forms.Button();
            this.txtFullScaleDec = new System.Windows.Forms.TextBox();
            this.label18 = new System.Windows.Forms.Label();
            this.txtFullScaleHex = new System.Windows.Forms.TextBox();
            this.label19 = new System.Windows.Forms.Label();
            this.btnReadFullScale = new System.Windows.Forms.Button();
            this.groupBox7 = new System.Windows.Forms.GroupBox();
            this.btnCalibrateZero = new System.Windows.Forms.Button();
            this.txtZeroPointDec = new System.Windows.Forms.TextBox();
            this.label11 = new System.Windows.Forms.Label();
            this.txtZeroPointHex = new System.Windows.Forms.TextBox();
            this.label10 = new System.Windows.Forms.Label();
            this.btnReadZeroPoint = new System.Windows.Forms.Button();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.numMonitorInterval = new System.Windows.Forms.NumericUpDown();
            this.label12 = new System.Windows.Forms.Label();
            this.btnStopMonitor = new System.Windows.Forms.Button();
            this.btnStartMonitor = new System.Windows.Forms.Button();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.txtTemperature = new System.Windows.Forms.TextBox();
            this.label9 = new System.Windows.Forms.Label();
            this.btnReadTemperature = new System.Windows.Forms.Button();
            this.txtConcentration = new System.Windows.Forms.TextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.btnReadConcentration = new System.Windows.Forms.Button();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnRefreshPorts = new System.Windows.Forms.Button();
            this.numSlaveId = new System.Windows.Forms.NumericUpDown();
            this.label6 = new System.Windows.Forms.Label();
            this.cmbStopBits = new System.Windows.Forms.ComboBox();
            this.label5 = new System.Windows.Forms.Label();
            this.cmbDataBits = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.cmbParity = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.cmbBaudRate = new System.Windows.Forms.ComboBox();
            this.label2 = new System.Windows.Forms.Label();
            this.cmbPort = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.tabPage2 = new System.Windows.Forms.TabPage();
            this.groupBox13 = new System.Windows.Forms.GroupBox();
            this.checkBoxCurve4 = new System.Windows.Forms.CheckBox();
            this.checkBoxCurve3 = new System.Windows.Forms.CheckBox();
            this.checkBoxCurve2 = new System.Windows.Forms.CheckBox();
            this.checkBoxCurve1 = new System.Windows.Forms.CheckBox();
            this.button4 = new System.Windows.Forms.Button();
            this.button3 = new System.Windows.Forms.Button();
            this.textBoxB4 = new System.Windows.Forms.TextBox();
            this.textBoxA4 = new System.Windows.Forms.TextBox();
            this.textBoxB3 = new System.Windows.Forms.TextBox();
            this.button2 = new System.Windows.Forms.Button();
            this.label34 = new System.Windows.Forms.Label();
            this.textBoxA1 = new System.Windows.Forms.TextBox();
            this.button1 = new System.Windows.Forms.Button();
            this.textBoxB2 = new System.Windows.Forms.TextBox();
            this.label35 = new System.Windows.Forms.Label();
            this.label36 = new System.Windows.Forms.Label();
            this.label37 = new System.Windows.Forms.Label();
            this.textBoxA2 = new System.Windows.Forms.TextBox();
            this.textBoxB1 = new System.Windows.Forms.TextBox();
            this.textBoxA3 = new System.Windows.Forms.TextBox();
            this.groupBox12 = new System.Windows.Forms.GroupBox();
            this.btnWriteFilterParams = new System.Windows.Forms.Button();
            this.btnReadFilterParams = new System.Windows.Forms.Button();
            this.numFilterCoeff = new System.Windows.Forms.NumericUpDown();
            this.numFilterWindow = new System.Windows.Forms.NumericUpDown();
            this.lblFilterWindow = new System.Windows.Forms.Label();
            this.lblFilterCoeff = new System.Windows.Forms.Label();
            this.chkSimulateFilter = new System.Windows.Forms.CheckBox();
            this.textBox1 = new System.Windows.Forms.TextBox();
            this.label33 = new System.Windows.Forms.Label();
            this.txtTemperature1 = new System.Windows.Forms.TextBox();
            this.label31 = new System.Windows.Forms.Label();
            this.txtConcentration1 = new System.Windows.Forms.TextBox();
            this.label32 = new System.Windows.Forms.Label();
            this.panel2 = new System.Windows.Forms.Panel();
            this.label22 = new System.Windows.Forms.Label();
            this.cmbChartType = new System.Windows.Forms.ComboBox();
            this.label21 = new System.Windows.Forms.Label();
            this.numYAxisMax = new System.Windows.Forms.NumericUpDown();
            this.label20 = new System.Windows.Forms.Label();
            this.numYAxisMin = new System.Windows.Forms.NumericUpDown();
            this.btnHighlightPoints = new System.Windows.Forms.Button();
            this.btnShowStatistics = new System.Windows.Forms.Button();
            this.btnSetRange = new System.Windows.Forms.Button();
            this.btnToggleTemperature = new System.Windows.Forms.Button();
            this.btnZoomIn = new System.Windows.Forms.Button();
            this.btnAutoScale = new System.Windows.Forms.Button();
            this.chartConcentration = new System.Windows.Forms.DataVisualization.Charting.Chart();
            this.tabPage3 = new System.Windows.Forms.TabPage();
            this.dataGridView1 = new System.Windows.Forms.DataGridView();
            this.TimeColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.ConcentrationColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.TemperatureColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.MedianExpColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.KalmanColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.MedianKalmanColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabPage4 = new System.Windows.Forms.TabPage();
            this.groupBox6 = new System.Windows.Forms.GroupBox();
            this.txtFullMessage = new System.Windows.Forms.TextBox();
            this.label16 = new System.Windows.Forms.Label();
            this.txtLRCResult = new System.Windows.Forms.TextBox();
            this.label15 = new System.Windows.Forms.Label();
            this.btnTestLRC = new System.Windows.Forms.Button();
            this.txtTestMessage = new System.Windows.Forms.TextBox();
            this.label14 = new System.Windows.Forms.Label();
            this.groupBox5 = new System.Windows.Forms.GroupBox();
            this.lnkExampleFullScale = new System.Windows.Forms.LinkLabel();
            this.lnkExampleCalibration = new System.Windows.Forms.LinkLabel();
            this.lnkExampleZeroPoint = new System.Windows.Forms.LinkLabel();
            this.lnkExampleTemperature = new System.Windows.Forms.LinkLabel();
            this.lnkExampleConcentration = new System.Windows.Forms.LinkLabel();
            this.txtResponse = new System.Windows.Forms.TextBox();
            this.label13 = new System.Windows.Forms.Label();
            this.btnSendCustom = new System.Windows.Forms.Button();
            this.txtCustomMessage = new System.Windows.Forms.TextBox();
            this.tabPage5 = new System.Windows.Forms.TabPage();
            this.txtLog = new System.Windows.Forms.TextBox();
            this.tabPage6 = new System.Windows.Forms.TabPage();
            this.groupBox11 = new System.Windows.Forms.GroupBox();
            this.lblMedianKalmanStats = new System.Windows.Forms.Label();
            this.lblKalmanStats = new System.Windows.Forms.Label();
            this.lblMedianExpStats = new System.Windows.Forms.Label();
            this.label30 = new System.Windows.Forms.Label();
            this.dgvFilterData = new System.Windows.Forms.DataGridView();
            this.colTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRawValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMedianExp = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colKalman = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMedianKalman = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.chartFilterResults = new System.Windows.Forms.DataVisualization.Charting.Chart();
            this.groupBox10 = new System.Windows.Forms.GroupBox();
            this.btnApplyFilterParams = new System.Windows.Forms.Button();
            this.btnResetFilters = new System.Windows.Forms.Button();
            this.groupBox9 = new System.Windows.Forms.GroupBox();
            this.chkEnableMedianKalman = new System.Windows.Forms.CheckBox();
            this.numMedianKalmanR = new System.Windows.Forms.NumericUpDown();
            this.label29 = new System.Windows.Forms.Label();
            this.numMedianKalmanQ = new System.Windows.Forms.NumericUpDown();
            this.label28 = new System.Windows.Forms.Label();
            this.numMedianKalmanWindow = new System.Windows.Forms.NumericUpDown();
            this.label27 = new System.Windows.Forms.Label();
            this.chkEnableKalman = new System.Windows.Forms.CheckBox();
            this.numKalmanR = new System.Windows.Forms.NumericUpDown();
            this.label26 = new System.Windows.Forms.Label();
            this.numKalmanQ = new System.Windows.Forms.NumericUpDown();
            this.label25 = new System.Windows.Forms.Label();
            this.chkEnableMedianExp = new System.Windows.Forms.CheckBox();
            this.numAlpha = new System.Windows.Forms.NumericUpDown();
            this.label24 = new System.Windows.Forms.Label();
            this.numMedianWindow = new System.Windows.Forms.NumericUpDown();
            this.label23 = new System.Windows.Forms.Label();
            this.btnExportChart = new System.Windows.Forms.Button();
            this.panel1 = new System.Windows.Forms.Panel();
            this.btnClearLog = new System.Windows.Forms.Button();
            this.btnSaveData = new System.Windows.Forms.Button();
            this.btnClearCharts = new System.Windows.Forms.Button();
            this.tabControl1.SuspendLayout();
            this.tabPage1.SuspendLayout();
            this.groupBox8.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numGasConcentration)).BeginInit();
            this.groupBox7.SuspendLayout();
            this.groupBox4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numMonitorInterval)).BeginInit();
            this.groupBox3.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numSlaveId)).BeginInit();
            this.tabPage2.SuspendLayout();
            this.groupBox13.SuspendLayout();
            this.groupBox12.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numFilterCoeff)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numFilterWindow)).BeginInit();
            this.panel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numYAxisMax)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numYAxisMin)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.chartConcentration)).BeginInit();
            this.tabPage3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            this.tabPage4.SuspendLayout();
            this.groupBox6.SuspendLayout();
            this.groupBox5.SuspendLayout();
            this.tabPage5.SuspendLayout();
            this.tabPage6.SuspendLayout();
            this.groupBox11.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFilterData)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.chartFilterResults)).BeginInit();
            this.groupBox10.SuspendLayout();
            this.groupBox9.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianKalmanR)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianKalmanQ)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianKalmanWindow)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numKalmanR)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numKalmanQ)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numAlpha)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianWindow)).BeginInit();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabPage1);
            this.tabControl1.Controls.Add(this.tabPage2);
            this.tabControl1.Controls.Add(this.tabPage3);
            this.tabControl1.Controls.Add(this.tabPage4);
            this.tabControl1.Controls.Add(this.tabPage5);
            this.tabControl1.Controls.Add(this.tabPage6);
            this.tabControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl1.Location = new System.Drawing.Point(0, 0);
            this.tabControl1.Margin = new System.Windows.Forms.Padding(4);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(2479, 1245);
            this.tabControl1.TabIndex = 0;
            // 
            // tabPage1
            // 
            this.tabPage1.Controls.Add(this.groupBox8);
            this.tabPage1.Controls.Add(this.groupBox7);
            this.tabPage1.Controls.Add(this.groupBox4);
            this.tabPage1.Controls.Add(this.groupBox3);
            this.tabPage1.Controls.Add(this.groupBox2);
            this.tabPage1.Controls.Add(this.groupBox1);
            this.tabPage1.Location = new System.Drawing.Point(4, 28);
            this.tabPage1.Margin = new System.Windows.Forms.Padding(4);
            this.tabPage1.Name = "tabPage1";
            this.tabPage1.Padding = new System.Windows.Forms.Padding(4);
            this.tabPage1.Size = new System.Drawing.Size(2471, 1213);
            this.tabPage1.TabIndex = 0;
            this.tabPage1.Text = "通信设置";
            this.tabPage1.UseVisualStyleBackColor = true;
            // 
            // groupBox8
            // 
            this.groupBox8.Controls.Add(this.label17);
            this.groupBox8.Controls.Add(this.numGasConcentration);
            this.groupBox8.Controls.Add(this.btnCalibrateFullScale);
            this.groupBox8.Controls.Add(this.txtFullScaleDec);
            this.groupBox8.Controls.Add(this.label18);
            this.groupBox8.Controls.Add(this.txtFullScaleHex);
            this.groupBox8.Controls.Add(this.label19);
            this.groupBox8.Controls.Add(this.btnReadFullScale);
            this.groupBox8.Location = new System.Drawing.Point(12, 636);
            this.groupBox8.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox8.Name = "groupBox8";
            this.groupBox8.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox8.Size = new System.Drawing.Size(600, 225);
            this.groupBox8.TabIndex = 5;
            this.groupBox8.TabStop = false;
            this.groupBox8.Text = "满量程强度监控";
            // 
            // label17
            // 
            this.label17.AutoSize = true;
            this.label17.Font = new System.Drawing.Font("宋体", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label17.Location = new System.Drawing.Point(10, 169);
            this.label17.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label17.Name = "label17";
            this.label17.Size = new System.Drawing.Size(149, 20);
            this.label17.TabIndex = 11;
            this.label17.Text = "标气浓度(ppm):";
            // 
            // numGasConcentration
            // 
            this.numGasConcentration.DecimalPlaces = 2;
            this.numGasConcentration.Location = new System.Drawing.Point(167, 169);
            this.numGasConcentration.Margin = new System.Windows.Forms.Padding(4);
            this.numGasConcentration.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.numGasConcentration.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numGasConcentration.Name = "numGasConcentration";
            this.numGasConcentration.Size = new System.Drawing.Size(77, 28);
            this.numGasConcentration.TabIndex = 10;
            this.numGasConcentration.Value = new decimal(new int[] {
            50,
            0,
            0,
            0});
            // 
            // btnCalibrateFullScale
            // 
            this.btnCalibrateFullScale.Enabled = false;
            this.btnCalibrateFullScale.Location = new System.Drawing.Point(433, 158);
            this.btnCalibrateFullScale.Margin = new System.Windows.Forms.Padding(4);
            this.btnCalibrateFullScale.Name = "btnCalibrateFullScale";
            this.btnCalibrateFullScale.Size = new System.Drawing.Size(150, 45);
            this.btnCalibrateFullScale.TabIndex = 9;
            this.btnCalibrateFullScale.Text = "满量程校准";
            this.btnCalibrateFullScale.UseVisualStyleBackColor = true;
            this.btnCalibrateFullScale.Click += new System.EventHandler(this.btnCalibrateFullScale_Click);
            // 
            // txtFullScaleDec
            // 
            this.txtFullScaleDec.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtFullScaleDec.Location = new System.Drawing.Point(300, 90);
            this.txtFullScaleDec.Margin = new System.Windows.Forms.Padding(4);
            this.txtFullScaleDec.Name = "txtFullScaleDec";
            this.txtFullScaleDec.ReadOnly = true;
            this.txtFullScaleDec.Size = new System.Drawing.Size(253, 35);
            this.txtFullScaleDec.TabIndex = 8;
            this.txtFullScaleDec.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label18
            // 
            this.label18.AutoSize = true;
            this.label18.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label18.Location = new System.Drawing.Point(389, 62);
            this.label18.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label18.Name = "label18";
            this.label18.Size = new System.Drawing.Size(94, 24);
            this.label18.TabIndex = 7;
            this.label18.Text = "10进制:";
            // 
            // txtFullScaleHex
            // 
            this.txtFullScaleHex.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtFullScaleHex.Location = new System.Drawing.Point(30, 90);
            this.txtFullScaleHex.Margin = new System.Windows.Forms.Padding(4);
            this.txtFullScaleHex.Name = "txtFullScaleHex";
            this.txtFullScaleHex.ReadOnly = true;
            this.txtFullScaleHex.Size = new System.Drawing.Size(178, 35);
            this.txtFullScaleHex.TabIndex = 6;
            this.txtFullScaleHex.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label19
            // 
            this.label19.AutoSize = true;
            this.label19.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label19.Location = new System.Drawing.Point(65, 62);
            this.label19.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label19.Name = "label19";
            this.label19.Size = new System.Drawing.Size(94, 24);
            this.label19.TabIndex = 5;
            this.label19.Text = "16进制:";
            // 
            // btnReadFullScale
            // 
            this.btnReadFullScale.Enabled = false;
            this.btnReadFullScale.Location = new System.Drawing.Point(275, 158);
            this.btnReadFullScale.Margin = new System.Windows.Forms.Padding(4);
            this.btnReadFullScale.Name = "btnReadFullScale";
            this.btnReadFullScale.Size = new System.Drawing.Size(150, 45);
            this.btnReadFullScale.TabIndex = 4;
            this.btnReadFullScale.Text = "读取满量程";
            this.btnReadFullScale.UseVisualStyleBackColor = true;
            this.btnReadFullScale.Click += new System.EventHandler(this.btnReadFullScale_Click);
            // 
            // groupBox7
            // 
            this.groupBox7.Controls.Add(this.btnCalibrateZero);
            this.groupBox7.Controls.Add(this.txtZeroPointDec);
            this.groupBox7.Controls.Add(this.label11);
            this.groupBox7.Controls.Add(this.txtZeroPointHex);
            this.groupBox7.Controls.Add(this.label10);
            this.groupBox7.Controls.Add(this.btnReadZeroPoint);
            this.groupBox7.Location = new System.Drawing.Point(621, 636);
            this.groupBox7.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox7.Name = "groupBox7";
            this.groupBox7.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox7.Size = new System.Drawing.Size(600, 225);
            this.groupBox7.TabIndex = 4;
            this.groupBox7.TabStop = false;
            this.groupBox7.Text = "零点强度监控";
            // 
            // btnCalibrateZero
            // 
            this.btnCalibrateZero.Enabled = false;
            this.btnCalibrateZero.Location = new System.Drawing.Point(394, 152);
            this.btnCalibrateZero.Margin = new System.Windows.Forms.Padding(4);
            this.btnCalibrateZero.Name = "btnCalibrateZero";
            this.btnCalibrateZero.Size = new System.Drawing.Size(150, 45);
            this.btnCalibrateZero.TabIndex = 5;
            this.btnCalibrateZero.Text = "零点校准";
            this.btnCalibrateZero.UseVisualStyleBackColor = true;
            this.btnCalibrateZero.Click += new System.EventHandler(this.btnCalibrateZero_Click);
            // 
            // txtZeroPointDec
            // 
            this.txtZeroPointDec.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtZeroPointDec.Location = new System.Drawing.Point(300, 90);
            this.txtZeroPointDec.Margin = new System.Windows.Forms.Padding(4);
            this.txtZeroPointDec.Name = "txtZeroPointDec";
            this.txtZeroPointDec.ReadOnly = true;
            this.txtZeroPointDec.Size = new System.Drawing.Size(253, 35);
            this.txtZeroPointDec.TabIndex = 4;
            this.txtZeroPointDec.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label11
            // 
            this.label11.AutoSize = true;
            this.label11.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label11.Location = new System.Drawing.Point(371, 52);
            this.label11.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(94, 24);
            this.label11.TabIndex = 3;
            this.label11.Text = "10进制:";
            // 
            // txtZeroPointHex
            // 
            this.txtZeroPointHex.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtZeroPointHex.Location = new System.Drawing.Point(30, 90);
            this.txtZeroPointHex.Margin = new System.Windows.Forms.Padding(4);
            this.txtZeroPointHex.Name = "txtZeroPointHex";
            this.txtZeroPointHex.ReadOnly = true;
            this.txtZeroPointHex.Size = new System.Drawing.Size(178, 35);
            this.txtZeroPointHex.TabIndex = 2;
            this.txtZeroPointHex.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label10
            // 
            this.label10.AutoSize = true;
            this.label10.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label10.Location = new System.Drawing.Point(30, 52);
            this.label10.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(94, 24);
            this.label10.TabIndex = 1;
            this.label10.Text = "16进制:";
            // 
            // btnReadZeroPoint
            // 
            this.btnReadZeroPoint.Enabled = false;
            this.btnReadZeroPoint.Location = new System.Drawing.Point(209, 152);
            this.btnReadZeroPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnReadZeroPoint.Name = "btnReadZeroPoint";
            this.btnReadZeroPoint.Size = new System.Drawing.Size(150, 45);
            this.btnReadZeroPoint.TabIndex = 0;
            this.btnReadZeroPoint.Text = "读取零点强度";
            this.btnReadZeroPoint.UseVisualStyleBackColor = true;
            this.btnReadZeroPoint.Click += new System.EventHandler(this.btnReadZeroPoint_Click);
            // 
            // groupBox4
            // 
            this.groupBox4.Controls.Add(this.numMonitorInterval);
            this.groupBox4.Controls.Add(this.label12);
            this.groupBox4.Controls.Add(this.btnStopMonitor);
            this.groupBox4.Controls.Add(this.btnStartMonitor);
            this.groupBox4.Location = new System.Drawing.Point(621, 477);
            this.groupBox4.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox4.Size = new System.Drawing.Size(600, 150);
            this.groupBox4.TabIndex = 3;
            this.groupBox4.TabStop = false;
            this.groupBox4.Text = "自动监控";
            // 
            // numMonitorInterval
            // 
            this.numMonitorInterval.Increment = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numMonitorInterval.Location = new System.Drawing.Point(133, 64);
            this.numMonitorInterval.Margin = new System.Windows.Forms.Padding(4);
            this.numMonitorInterval.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.numMonitorInterval.Minimum = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numMonitorInterval.Name = "numMonitorInterval";
            this.numMonitorInterval.Size = new System.Drawing.Size(87, 28);
            this.numMonitorInterval.TabIndex = 3;
            this.numMonitorInterval.Value = new decimal(new int[] {
            1000,
            0,
            0,
            0});
            // 
            // label12
            // 
            this.label12.AutoSize = true;
            this.label12.Location = new System.Drawing.Point(45, 68);
            this.label12.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(98, 18);
            this.label12.TabIndex = 2;
            this.label12.Text = "间隔(ms)：";
            // 
            // btnStopMonitor
            // 
            this.btnStopMonitor.Enabled = false;
            this.btnStopMonitor.Location = new System.Drawing.Point(442, 55);
            this.btnStopMonitor.Margin = new System.Windows.Forms.Padding(4);
            this.btnStopMonitor.Name = "btnStopMonitor";
            this.btnStopMonitor.Size = new System.Drawing.Size(150, 45);
            this.btnStopMonitor.TabIndex = 1;
            this.btnStopMonitor.Text = "停止监控";
            this.btnStopMonitor.UseVisualStyleBackColor = true;
            this.btnStopMonitor.Click += new System.EventHandler(this.btnStopMonitor_Click);
            // 
            // btnStartMonitor
            // 
            this.btnStartMonitor.Enabled = false;
            this.btnStartMonitor.Location = new System.Drawing.Point(278, 55);
            this.btnStartMonitor.Margin = new System.Windows.Forms.Padding(4);
            this.btnStartMonitor.Name = "btnStartMonitor";
            this.btnStartMonitor.Size = new System.Drawing.Size(150, 45);
            this.btnStartMonitor.TabIndex = 0;
            this.btnStartMonitor.Text = "开始监控";
            this.btnStartMonitor.UseVisualStyleBackColor = true;
            this.btnStartMonitor.Click += new System.EventHandler(this.btnStartMonitor_Click);
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.txtTemperature);
            this.groupBox3.Controls.Add(this.label9);
            this.groupBox3.Controls.Add(this.btnReadTemperature);
            this.groupBox3.Controls.Add(this.txtConcentration);
            this.groupBox3.Controls.Add(this.label8);
            this.groupBox3.Controls.Add(this.btnReadConcentration);
            this.groupBox3.Location = new System.Drawing.Point(621, 9);
            this.groupBox3.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox3.Size = new System.Drawing.Size(600, 300);
            this.groupBox3.TabIndex = 2;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "数据读取";
            // 
            // txtTemperature
            // 
            this.txtTemperature.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtTemperature.Location = new System.Drawing.Point(150, 150);
            this.txtTemperature.Margin = new System.Windows.Forms.Padding(4);
            this.txtTemperature.Name = "txtTemperature";
            this.txtTemperature.ReadOnly = true;
            this.txtTemperature.Size = new System.Drawing.Size(298, 35);
            this.txtTemperature.TabIndex = 7;
            this.txtTemperature.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label9.Location = new System.Drawing.Point(45, 158);
            this.label9.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(82, 24);
            this.label9.TabIndex = 6;
            this.label9.Text = "温度：";
            // 
            // btnReadTemperature
            // 
            this.btnReadTemperature.Enabled = false;
            this.btnReadTemperature.Location = new System.Drawing.Point(480, 142);
            this.btnReadTemperature.Margin = new System.Windows.Forms.Padding(4);
            this.btnReadTemperature.Name = "btnReadTemperature";
            this.btnReadTemperature.Size = new System.Drawing.Size(90, 45);
            this.btnReadTemperature.TabIndex = 5;
            this.btnReadTemperature.Text = "读取";
            this.btnReadTemperature.UseVisualStyleBackColor = true;
            // 
            // txtConcentration
            // 
            this.txtConcentration.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtConcentration.Location = new System.Drawing.Point(150, 60);
            this.txtConcentration.Margin = new System.Windows.Forms.Padding(4);
            this.txtConcentration.Name = "txtConcentration";
            this.txtConcentration.ReadOnly = true;
            this.txtConcentration.Size = new System.Drawing.Size(298, 35);
            this.txtConcentration.TabIndex = 4;
            this.txtConcentration.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label8.Location = new System.Drawing.Point(45, 68);
            this.label8.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(82, 24);
            this.label8.TabIndex = 3;
            this.label8.Text = "浓度：";
            // 
            // btnReadConcentration
            // 
            this.btnReadConcentration.Enabled = false;
            this.btnReadConcentration.Location = new System.Drawing.Point(480, 52);
            this.btnReadConcentration.Margin = new System.Windows.Forms.Padding(4);
            this.btnReadConcentration.Name = "btnReadConcentration";
            this.btnReadConcentration.Size = new System.Drawing.Size(90, 45);
            this.btnReadConcentration.TabIndex = 0;
            this.btnReadConcentration.Text = "读取";
            this.btnReadConcentration.UseVisualStyleBackColor = true;
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.lblStatus);
            this.groupBox2.Controls.Add(this.label7);
            this.groupBox2.Location = new System.Drawing.Point(12, 477);
            this.groupBox2.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox2.Size = new System.Drawing.Size(600, 150);
            this.groupBox2.TabIndex = 1;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "连接状态";
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("宋体", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblStatus.ForeColor = System.Drawing.Color.Red;
            this.lblStatus.Location = new System.Drawing.Point(180, 68);
            this.lblStatus.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(103, 29);
            this.lblStatus.TabIndex = 1;
            this.lblStatus.Text = "未连接";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label7.Location = new System.Drawing.Point(45, 68);
            this.label7.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(130, 24);
            this.label7.TabIndex = 0;
            this.label7.Text = "连接状态：";
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.btnConnect);
            this.groupBox1.Controls.Add(this.btnRefreshPorts);
            this.groupBox1.Controls.Add(this.numSlaveId);
            this.groupBox1.Controls.Add(this.label6);
            this.groupBox1.Controls.Add(this.cmbStopBits);
            this.groupBox1.Controls.Add(this.label5);
            this.groupBox1.Controls.Add(this.cmbDataBits);
            this.groupBox1.Controls.Add(this.label4);
            this.groupBox1.Controls.Add(this.cmbParity);
            this.groupBox1.Controls.Add(this.label3);
            this.groupBox1.Controls.Add(this.cmbBaudRate);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.cmbPort);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Location = new System.Drawing.Point(12, 9);
            this.groupBox1.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox1.Size = new System.Drawing.Size(600, 375);
            this.groupBox1.TabIndex = 0;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "串口设置";
            // 
            // btnConnect
            // 
            this.btnConnect.Location = new System.Drawing.Point(303, 150);
            this.btnConnect.Margin = new System.Windows.Forms.Padding(4);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(135, 45);
            this.btnConnect.TabIndex = 13;
            this.btnConnect.Text = "连接";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // btnRefreshPorts
            // 
            this.btnRefreshPorts.Location = new System.Drawing.Point(303, 90);
            this.btnRefreshPorts.Margin = new System.Windows.Forms.Padding(4);
            this.btnRefreshPorts.Name = "btnRefreshPorts";
            this.btnRefreshPorts.Size = new System.Drawing.Size(135, 45);
            this.btnRefreshPorts.TabIndex = 12;
            this.btnRefreshPorts.Text = "刷新串口";
            this.btnRefreshPorts.UseVisualStyleBackColor = true;
            this.btnRefreshPorts.Click += new System.EventHandler(this.btnRefreshPorts_Click);
            // 
            // numSlaveId
            // 
            this.numSlaveId.Location = new System.Drawing.Point(406, 42);
            this.numSlaveId.Margin = new System.Windows.Forms.Padding(4);
            this.numSlaveId.Maximum = new decimal(new int[] {
            250,
            0,
            0,
            0});
            this.numSlaveId.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numSlaveId.Name = "numSlaveId";
            this.numSlaveId.Size = new System.Drawing.Size(150, 28);
            this.numSlaveId.TabIndex = 11;
            this.numSlaveId.Value = new decimal(new int[] {
            17,
            0,
            0,
            0});
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(300, 45);
            this.label6.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(98, 18);
            this.label6.TabIndex = 10;
            this.label6.Text = "从站地址：";
            // 
            // cmbStopBits
            // 
            this.cmbStopBits.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbStopBits.FormattingEnabled = true;
            this.cmbStopBits.Items.AddRange(new object[] {
            "None",
            "One",
            "Two",
            "OnePointFive"});
            this.cmbStopBits.Location = new System.Drawing.Point(128, 250);
            this.cmbStopBits.Margin = new System.Windows.Forms.Padding(4);
            this.cmbStopBits.Name = "cmbStopBits";
            this.cmbStopBits.Size = new System.Drawing.Size(148, 26);
            this.cmbStopBits.TabIndex = 9;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(30, 255);
            this.label5.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(80, 18);
            this.label5.TabIndex = 8;
            this.label5.Text = "停止位：";
            // 
            // cmbDataBits
            // 
            this.cmbDataBits.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbDataBits.FormattingEnabled = true;
            this.cmbDataBits.Items.AddRange(new object[] {
            "5",
            "6",
            "7",
            "8"});
            this.cmbDataBits.Location = new System.Drawing.Point(128, 198);
            this.cmbDataBits.Margin = new System.Windows.Forms.Padding(4);
            this.cmbDataBits.Name = "cmbDataBits";
            this.cmbDataBits.Size = new System.Drawing.Size(148, 26);
            this.cmbDataBits.TabIndex = 7;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(30, 202);
            this.label4.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(80, 18);
            this.label4.TabIndex = 6;
            this.label4.Text = "数据位：";
            // 
            // cmbParity
            // 
            this.cmbParity.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbParity.FormattingEnabled = true;
            this.cmbParity.Items.AddRange(new object[] {
            "None",
            "Odd",
            "Even",
            "Mark",
            "Space"});
            this.cmbParity.Location = new System.Drawing.Point(128, 146);
            this.cmbParity.Margin = new System.Windows.Forms.Padding(4);
            this.cmbParity.Name = "cmbParity";
            this.cmbParity.Size = new System.Drawing.Size(148, 26);
            this.cmbParity.TabIndex = 5;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(30, 150);
            this.label3.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(80, 18);
            this.label3.TabIndex = 4;
            this.label3.Text = "校验位：";
            // 
            // cmbBaudRate
            // 
            this.cmbBaudRate.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbBaudRate.FormattingEnabled = true;
            this.cmbBaudRate.Items.AddRange(new object[] {
            "9600",
            "19200",
            "38400",
            "57600",
            "115200"});
            this.cmbBaudRate.Location = new System.Drawing.Point(128, 93);
            this.cmbBaudRate.Margin = new System.Windows.Forms.Padding(4);
            this.cmbBaudRate.Name = "cmbBaudRate";
            this.cmbBaudRate.Size = new System.Drawing.Size(148, 26);
            this.cmbBaudRate.TabIndex = 3;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(30, 98);
            this.label2.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(80, 18);
            this.label2.TabIndex = 2;
            this.label2.Text = "波特率：";
            // 
            // cmbPort
            // 
            this.cmbPort.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbPort.FormattingEnabled = true;
            this.cmbPort.Location = new System.Drawing.Point(128, 40);
            this.cmbPort.Margin = new System.Windows.Forms.Padding(4);
            this.cmbPort.Name = "cmbPort";
            this.cmbPort.Size = new System.Drawing.Size(148, 26);
            this.cmbPort.TabIndex = 1;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(30, 45);
            this.label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(80, 18);
            this.label1.TabIndex = 0;
            this.label1.Text = "串口号：";
            // 
            // tabPage2
            // 
            this.tabPage2.Controls.Add(this.groupBox13);
            this.tabPage2.Controls.Add(this.groupBox12);
            this.tabPage2.Controls.Add(this.textBox1);
            this.tabPage2.Controls.Add(this.label33);
            this.tabPage2.Controls.Add(this.txtTemperature1);
            this.tabPage2.Controls.Add(this.label31);
            this.tabPage2.Controls.Add(this.txtConcentration1);
            this.tabPage2.Controls.Add(this.label32);
            this.tabPage2.Controls.Add(this.panel2);
            this.tabPage2.Controls.Add(this.chartConcentration);
            this.tabPage2.Location = new System.Drawing.Point(4, 28);
            this.tabPage2.Margin = new System.Windows.Forms.Padding(4);
            this.tabPage2.Name = "tabPage2";
            this.tabPage2.Padding = new System.Windows.Forms.Padding(4);
            this.tabPage2.Size = new System.Drawing.Size(2471, 1213);
            this.tabPage2.TabIndex = 1;
            this.tabPage2.Text = "数据趋势";
            this.tabPage2.UseVisualStyleBackColor = true;
            // 
            // groupBox13
            // 
            this.groupBox13.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            this.groupBox13.AutoSize = false;
            this.groupBox13.Controls.Add(this.checkBoxCurve4);
            this.groupBox13.Controls.Add(this.checkBoxCurve3);
            this.groupBox13.Controls.Add(this.checkBoxCurve2);
            this.groupBox13.Controls.Add(this.checkBoxCurve1);
            this.groupBox13.Controls.Add(this.button4);
            this.groupBox13.Controls.Add(this.button3);
            this.groupBox13.Controls.Add(this.textBoxB4);
            this.groupBox13.Controls.Add(this.textBoxA4);
            this.groupBox13.Controls.Add(this.textBoxB3);
            this.groupBox13.Controls.Add(this.button2);
            this.groupBox13.Controls.Add(this.label34);
            this.groupBox13.Controls.Add(this.textBoxA1);
            this.groupBox13.Controls.Add(this.button1);
            this.groupBox13.Controls.Add(this.textBoxB2);
            this.groupBox13.Controls.Add(this.label35);
            this.groupBox13.Controls.Add(this.label36);
            this.groupBox13.Controls.Add(this.label37);
            this.groupBox13.Controls.Add(this.textBoxA2);
            this.groupBox13.Controls.Add(this.textBoxB1);
            this.groupBox13.Controls.Add(this.textBoxA3);
            this.groupBox13.Location = new System.Drawing.Point(2176, 727);
            this.groupBox13.Name = "groupBox13";
            this.groupBox13.Size = new System.Drawing.Size(312, 374);
            this.groupBox13.TabIndex = 118;
            this.groupBox13.TabStop = false;
            this.groupBox13.Text = "自定义寄存器";
            // 
            // checkBoxCurve4
            // 
            this.checkBoxCurve4.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.checkBoxCurve4.AutoSize = true;
            this.checkBoxCurve4.Enabled = false;
            this.checkBoxCurve4.Location = new System.Drawing.Point(226, 311);
            this.checkBoxCurve4.Name = "checkBoxCurve4";
            this.checkBoxCurve4.Size = new System.Drawing.Size(70, 22);
            this.checkBoxCurve4.TabIndex = 126;
            this.checkBoxCurve4.Text = "曲线";
            this.checkBoxCurve4.UseVisualStyleBackColor = true;
            // 
            // checkBoxCurve3
            // 
            this.checkBoxCurve3.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.checkBoxCurve3.AutoSize = true;
            this.checkBoxCurve3.Enabled = false;
            this.checkBoxCurve3.Location = new System.Drawing.Point(226, 236);
            this.checkBoxCurve3.Name = "checkBoxCurve3";
            this.checkBoxCurve3.Size = new System.Drawing.Size(70, 22);
            this.checkBoxCurve3.TabIndex = 125;
            this.checkBoxCurve3.Text = "曲线";
            this.checkBoxCurve3.UseVisualStyleBackColor = true;
            // 
            // checkBoxCurve2
            // 
            this.checkBoxCurve2.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.checkBoxCurve2.AutoSize = true;
            this.checkBoxCurve2.Enabled = false;
            this.checkBoxCurve2.Location = new System.Drawing.Point(226, 161);
            this.checkBoxCurve2.Name = "checkBoxCurve2";
            this.checkBoxCurve2.Size = new System.Drawing.Size(70, 22);
            this.checkBoxCurve2.TabIndex = 124;
            this.checkBoxCurve2.Text = "曲线";
            this.checkBoxCurve2.UseVisualStyleBackColor = true;
            // 
            // checkBoxCurve1
            // 
            this.checkBoxCurve1.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.checkBoxCurve1.AutoSize = true;
            this.checkBoxCurve1.Enabled = false;
            this.checkBoxCurve1.Location = new System.Drawing.Point(226, 84);
            this.checkBoxCurve1.Name = "checkBoxCurve1";
            this.checkBoxCurve1.Size = new System.Drawing.Size(70, 22);
            this.checkBoxCurve1.TabIndex = 123;
            this.checkBoxCurve1.Text = "曲线";
            this.checkBoxCurve1.UseVisualStyleBackColor = true;
            // 
            // button4
            // 
            this.button4.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button4.Location = new System.Drawing.Point(143, 281);
            this.button4.Name = "button4";
            this.button4.Size = new System.Drawing.Size(70, 36);
            this.button4.TabIndex = 122;
            this.button4.Text = "开始";
            this.button4.UseVisualStyleBackColor = true;
            this.button4.Click += new System.EventHandler(this.button4_Click);
            // 
            // button3
            // 
            this.button3.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button3.Location = new System.Drawing.Point(137, 193);
            this.button3.Name = "button3";
            this.button3.Size = new System.Drawing.Size(76, 32);
            this.button3.TabIndex = 121;
            this.button3.Text = "开始";
            this.button3.UseVisualStyleBackColor = true;
            this.button3.Click += new System.EventHandler(this.button3_Click);
            // 
            // textBoxB4
            // 
            this.textBoxB4.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxB4.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxB4.Location = new System.Drawing.Point(143, 311);
            this.textBoxB4.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxB4.Name = "textBoxB4";
            this.textBoxB4.ReadOnly = true;
            this.textBoxB4.Size = new System.Drawing.Size(70, 35);
            this.textBoxB4.TabIndex = 120;
            this.textBoxB4.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // textBoxA4
            // 
            this.textBoxA4.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxA4.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxA4.Location = new System.Drawing.Point(40, 311);
            this.textBoxA4.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxA4.Name = "textBoxA4";
            this.textBoxA4.Size = new System.Drawing.Size(70, 35);
            this.textBoxA4.TabIndex = 119;
            this.textBoxA4.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // textBoxB3
            // 
            this.textBoxB3.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxB3.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxB3.Location = new System.Drawing.Point(138, 226);
            this.textBoxB3.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxB3.Name = "textBoxB3";
            this.textBoxB3.ReadOnly = true;
            this.textBoxB3.Size = new System.Drawing.Size(70, 35);
            this.textBoxB3.TabIndex = 118;
            this.textBoxB3.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // button2
            // 
            this.button2.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button2.Location = new System.Drawing.Point(138, 121);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(75, 34);
            this.button2.TabIndex = 117;
            this.button2.Text = "开始";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // label34
            // 
            this.label34.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.label34.AutoSize = true;
            this.label34.Location = new System.Drawing.Point(37, 50);
            this.label34.Name = "label34";
            this.label34.Size = new System.Drawing.Size(71, 18);
            this.label34.TabIndex = 107;
            this.label34.Text = "寄存器1";
            // 
            // textBoxA1
            // 
            this.textBoxA1.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxA1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxA1.Location = new System.Drawing.Point(40, 72);
            this.textBoxA1.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxA1.Name = "textBoxA1";
            this.textBoxA1.Size = new System.Drawing.Size(70, 35);
            this.textBoxA1.TabIndex = 109;
            this.textBoxA1.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // button1
            // 
            this.button1.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button1.Location = new System.Drawing.Point(138, 48);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(75, 33);
            this.button1.TabIndex = 115;
            this.button1.Text = "开始";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // textBoxB2
            // 
            this.textBoxB2.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxB2.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxB2.Location = new System.Drawing.Point(143, 151);
            this.textBoxB2.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxB2.Name = "textBoxB2";
            this.textBoxB2.ReadOnly = true;
            this.textBoxB2.Size = new System.Drawing.Size(70, 35);
            this.textBoxB2.TabIndex = 116;
            this.textBoxB2.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label35
            // 
            this.label35.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.label35.AutoSize = true;
            this.label35.Location = new System.Drawing.Point(37, 281);
            this.label35.Name = "label35";
            this.label35.Size = new System.Drawing.Size(71, 18);
            this.label35.TabIndex = 112;
            this.label35.Text = "寄存器4";
            // 
            // label36
            // 
            this.label36.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.label36.AutoSize = true;
            this.label36.Location = new System.Drawing.Point(39, 196);
            this.label36.Name = "label36";
            this.label36.Size = new System.Drawing.Size(71, 18);
            this.label36.TabIndex = 113;
            this.label36.Text = "寄存器3";
            // 
            // label37
            // 
            this.label37.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.label37.AutoSize = true;
            this.label37.Location = new System.Drawing.Point(37, 111);
            this.label37.Name = "label37";
            this.label37.Size = new System.Drawing.Size(71, 18);
            this.label37.TabIndex = 114;
            this.label37.Text = "寄存器2";
            // 
            // textBoxA2
            // 
            this.textBoxA2.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxA2.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxA2.Location = new System.Drawing.Point(40, 140);
            this.textBoxA2.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxA2.Name = "textBoxA2";
            this.textBoxA2.Size = new System.Drawing.Size(70, 35);
            this.textBoxA2.TabIndex = 108;
            this.textBoxA2.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // textBoxB1
            // 
            this.textBoxB1.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxB1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxB1.Location = new System.Drawing.Point(138, 79);
            this.textBoxB1.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxB1.Name = "textBoxB1";
            this.textBoxB1.ReadOnly = true;
            this.textBoxB1.Size = new System.Drawing.Size(70, 35);
            this.textBoxB1.TabIndex = 110;
            this.textBoxB1.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // textBoxA3
            // 
            this.textBoxA3.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.textBoxA3.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxA3.Location = new System.Drawing.Point(40, 229);
            this.textBoxA3.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxA3.Name = "textBoxA3";
            this.textBoxA3.Size = new System.Drawing.Size(70, 35);
            this.textBoxA3.TabIndex = 111;
            this.textBoxA3.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // groupBox12
            // 
            this.groupBox12.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.groupBox12.Controls.Add(this.btnWriteFilterParams);
            this.groupBox12.Controls.Add(this.btnReadFilterParams);
            this.groupBox12.Controls.Add(this.numFilterCoeff);
            this.groupBox12.Controls.Add(this.numFilterWindow);
            this.groupBox12.Controls.Add(this.lblFilterWindow);
            this.groupBox12.Controls.Add(this.lblFilterCoeff);
            this.groupBox12.Controls.Add(this.chkSimulateFilter);
            this.groupBox12.Location = new System.Drawing.Point(2170, 781);
            this.groupBox12.Name = "groupBox12";
            this.groupBox12.Size = new System.Drawing.Size(187, 310);
            this.groupBox12.TabIndex = 117;
            this.groupBox12.TabStop = false;
            this.groupBox12.Text = "中值+ 一阶";
            // 
            // btnWriteFilterParams
            // 
            this.btnWriteFilterParams.Location = new System.Drawing.Point(26, 184);
            this.btnWriteFilterParams.Name = "btnWriteFilterParams";
            this.btnWriteFilterParams.Size = new System.Drawing.Size(131, 30);
            this.btnWriteFilterParams.TabIndex = 105;
            this.btnWriteFilterParams.Text = "写入参数";
            this.btnWriteFilterParams.UseVisualStyleBackColor = true;
            this.btnWriteFilterParams.Click += new System.EventHandler(this.BtnWriteFilterParams_Click);
            // 
            // btnReadFilterParams
            // 
            this.btnReadFilterParams.Location = new System.Drawing.Point(26, 148);
            this.btnReadFilterParams.Name = "btnReadFilterParams";
            this.btnReadFilterParams.Size = new System.Drawing.Size(131, 30);
            this.btnReadFilterParams.TabIndex = 104;
            this.btnReadFilterParams.Text = "读取参数";
            this.btnReadFilterParams.UseVisualStyleBackColor = true;
            this.btnReadFilterParams.Click += new System.EventHandler(this.BtnReadFilterParams_Click);
            // 
            // numFilterCoeff
            // 
            this.numFilterCoeff.DecimalPlaces = 2;
            this.numFilterCoeff.Increment = new decimal(new int[] {
            5,
            0,
            0,
            131072});
            this.numFilterCoeff.Location = new System.Drawing.Point(62, 114);
            this.numFilterCoeff.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numFilterCoeff.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numFilterCoeff.Name = "numFilterCoeff";
            this.numFilterCoeff.Size = new System.Drawing.Size(70, 28);
            this.numFilterCoeff.TabIndex = 103;
            this.numFilterCoeff.Value = new decimal(new int[] {
            2,
            0,
            0,
            65536});
            // 
            // numFilterWindow
            // 
            this.numFilterWindow.Location = new System.Drawing.Point(62, 39);
            this.numFilterWindow.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numFilterWindow.Name = "numFilterWindow";
            this.numFilterWindow.Size = new System.Drawing.Size(70, 28);
            this.numFilterWindow.TabIndex = 101;
            this.numFilterWindow.Value = new decimal(new int[] {
            3,
            0,
            0,
            0});
            // 
            // lblFilterWindow
            // 
            this.lblFilterWindow.AutoSize = true;
            this.lblFilterWindow.Location = new System.Drawing.Point(23, 18);
            this.lblFilterWindow.Name = "lblFilterWindow";
            this.lblFilterWindow.Size = new System.Drawing.Size(134, 18);
            this.lblFilterWindow.TabIndex = 100;
            this.lblFilterWindow.Text = "滤波窗口(0001)";
            // 
            // lblFilterCoeff
            // 
            this.lblFilterCoeff.AutoSize = true;
            this.lblFilterCoeff.Location = new System.Drawing.Point(32, 70);
            this.lblFilterCoeff.Name = "lblFilterCoeff";
            this.lblFilterCoeff.Size = new System.Drawing.Size(134, 18);
            this.lblFilterCoeff.TabIndex = 102;
            this.lblFilterCoeff.Text = "滤波系数(0002)";
            // 
            // chkSimulateFilter
            // 
            this.chkSimulateFilter.AutoSize = true;
            this.chkSimulateFilter.Location = new System.Drawing.Point(17, 236);
            this.chkSimulateFilter.Name = "chkSimulateFilter";
            this.chkSimulateFilter.Size = new System.Drawing.Size(160, 22);
            this.chkSimulateFilter.TabIndex = 106;
            this.chkSimulateFilter.Text = "模拟单片机滤波";
            this.chkSimulateFilter.UseVisualStyleBackColor = true;
            this.chkSimulateFilter.CheckedChanged += new System.EventHandler(this.ChkSimulateFilter_CheckedChanged);
            // 
            // textBox1
            // 
            this.textBox1.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.textBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBox1.Location = new System.Drawing.Point(2389, 259);
            this.textBox1.Margin = new System.Windows.Forms.Padding(4);
            this.textBox1.Name = "textBox1";
            this.textBox1.ReadOnly = true;
            this.textBox1.Size = new System.Drawing.Size(70, 35);
            this.textBox1.TabIndex = 13;
            this.textBox1.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label33
            // 
            this.label33.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.label33.AutoSize = true;
            this.label33.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label33.Location = new System.Drawing.Point(2365, 231);
            this.label33.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label33.Name = "label33";
            this.label33.Size = new System.Drawing.Size(106, 24);
            this.label33.TabIndex = 12;
            this.label33.Text = "修正浓度";
            // 
            // txtTemperature1
            // 
            this.txtTemperature1.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.txtTemperature1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtTemperature1.Location = new System.Drawing.Point(2389, 356);
            this.txtTemperature1.Margin = new System.Windows.Forms.Padding(4);
            this.txtTemperature1.Name = "txtTemperature1";
            this.txtTemperature1.ReadOnly = true;
            this.txtTemperature1.Size = new System.Drawing.Size(70, 35);
            this.txtTemperature1.TabIndex = 11;
            this.txtTemperature1.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            this.txtTemperature1.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtReadout_KeyDown);
            // 
            // label31
            // 
            this.label31.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.label31.AutoSize = true;
            this.label31.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label31.Location = new System.Drawing.Point(2401, 317);
            this.label31.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label31.Name = "label31";
            this.label31.Size = new System.Drawing.Size(58, 24);
            this.label31.TabIndex = 10;
            this.label31.Text = "温度";
            // 
            // txtConcentration1
            // 
            this.txtConcentration1.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.txtConcentration1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.txtConcentration1.Location = new System.Drawing.Point(2389, 181);
            this.txtConcentration1.Margin = new System.Windows.Forms.Padding(4);
            this.txtConcentration1.Name = "txtConcentration1";
            this.txtConcentration1.ReadOnly = true;
            this.txtConcentration1.Size = new System.Drawing.Size(70, 35);
            this.txtConcentration1.TabIndex = 9;
            this.txtConcentration1.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // label32
            // 
            this.label32.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.label32.AutoSize = true;
            this.label32.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label32.Location = new System.Drawing.Point(2401, 140);
            this.label32.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label32.Name = "label32";
            this.label32.Size = new System.Drawing.Size(58, 24);
            this.label32.TabIndex = 8;
            this.label32.Text = "浓度";
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.label22);
            this.panel2.Controls.Add(this.cmbChartType);
            this.panel2.Controls.Add(this.label21);
            this.panel2.Controls.Add(this.numYAxisMax);
            this.panel2.Controls.Add(this.label20);
            this.panel2.Controls.Add(this.numYAxisMin);
            this.panel2.Controls.Add(this.btnHighlightPoints);
            this.panel2.Controls.Add(this.btnShowStatistics);
            this.panel2.Controls.Add(this.btnSetRange);
            this.panel2.Controls.Add(this.btnToggleTemperature);
            this.panel2.Controls.Add(this.btnZoomIn);
            this.panel2.Controls.Add(this.btnAutoScale);
            this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel2.Location = new System.Drawing.Point(4, 1098);
            this.panel2.Margin = new System.Windows.Forms.Padding(4);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(2463, 111);
            this.panel2.TabIndex = 1;
            // 
            // label22
            // 
            this.label22.AutoSize = true;
            this.label22.Location = new System.Drawing.Point(1203, 25);
            this.label22.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label22.Name = "label22";
            this.label22.Size = new System.Drawing.Size(80, 18);
            this.label22.TabIndex = 11;
            this.label22.Text = "图表类型";
            // 
            // cmbChartType
            // 
            this.cmbChartType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbChartType.FormattingEnabled = true;
            this.cmbChartType.Items.AddRange(new object[] {
            "曲线图",
            "折线图",
            "散点图"});
            this.cmbChartType.Location = new System.Drawing.Point(1181, 51);
            this.cmbChartType.Margin = new System.Windows.Forms.Padding(4);
            this.cmbChartType.Name = "cmbChartType";
            this.cmbChartType.Size = new System.Drawing.Size(118, 26);
            this.cmbChartType.TabIndex = 10;
            this.cmbChartType.SelectedIndexChanged += new System.EventHandler(this.cmbChartType_SelectedIndexChanged);
            // 
            // label21
            // 
            this.label21.AutoSize = true;
            this.label21.Location = new System.Drawing.Point(852, 15);
            this.label21.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label21.Name = "label21";
            this.label21.Size = new System.Drawing.Size(62, 18);
            this.label21.TabIndex = 9;
            this.label21.Text = "最大值";
            // 
            // numYAxisMax
            // 
            this.numYAxisMax.DecimalPlaces = 2;
            this.numYAxisMax.Location = new System.Drawing.Point(846, 49);
            this.numYAxisMax.Margin = new System.Windows.Forms.Padding(4);
            this.numYAxisMax.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.numYAxisMax.Minimum = new decimal(new int[] {
            10000,
            0,
            0,
            -2147483648});
            this.numYAxisMax.Name = "numYAxisMax";
            this.numYAxisMax.Size = new System.Drawing.Size(90, 28);
            this.numYAxisMax.TabIndex = 8;
            this.numYAxisMax.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numYAxisMax.ValueChanged += new System.EventHandler(this.numYAxisMax_ValueChanged);
            // 
            // label20
            // 
            this.label20.AutoSize = true;
            this.label20.Location = new System.Drawing.Point(757, 15);
            this.label20.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label20.Name = "label20";
            this.label20.Size = new System.Drawing.Size(62, 18);
            this.label20.TabIndex = 7;
            this.label20.Text = "最小值";
            // 
            // numYAxisMin
            // 
            this.numYAxisMin.DecimalPlaces = 2;
            this.numYAxisMin.Location = new System.Drawing.Point(748, 49);
            this.numYAxisMin.Margin = new System.Windows.Forms.Padding(4);
            this.numYAxisMin.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.numYAxisMin.Minimum = new decimal(new int[] {
            10000,
            0,
            0,
            -2147483648});
            this.numYAxisMin.Name = "numYAxisMin";
            this.numYAxisMin.Size = new System.Drawing.Size(90, 28);
            this.numYAxisMin.TabIndex = 6;
            // 
            // btnHighlightPoints
            // 
            this.btnHighlightPoints.Location = new System.Drawing.Point(540, 38);
            this.btnHighlightPoints.Margin = new System.Windows.Forms.Padding(4);
            this.btnHighlightPoints.Name = "btnHighlightPoints";
            this.btnHighlightPoints.Size = new System.Drawing.Size(150, 45);
            this.btnHighlightPoints.TabIndex = 5;
            this.btnHighlightPoints.Text = "高亮异常点";
            this.btnHighlightPoints.UseVisualStyleBackColor = true;
            this.btnHighlightPoints.Click += new System.EventHandler(this.btnHighlightPoints_Click);
            // 
            // btnShowStatistics
            // 
            this.btnShowStatistics.Location = new System.Drawing.Point(382, 38);
            this.btnShowStatistics.Margin = new System.Windows.Forms.Padding(4);
            this.btnShowStatistics.Name = "btnShowStatistics";
            this.btnShowStatistics.Size = new System.Drawing.Size(150, 45);
            this.btnShowStatistics.TabIndex = 4;
            this.btnShowStatistics.Text = "显示统计";
            this.btnShowStatistics.UseVisualStyleBackColor = true;
            this.btnShowStatistics.Click += new System.EventHandler(this.btnShowStatistics_Click);
            // 
            // btnSetRange
            // 
            this.btnSetRange.Location = new System.Drawing.Point(966, 47);
            this.btnSetRange.Margin = new System.Windows.Forms.Padding(4);
            this.btnSetRange.Name = "btnSetRange";
            this.btnSetRange.Size = new System.Drawing.Size(108, 34);
            this.btnSetRange.TabIndex = 3;
            this.btnSetRange.Text = "设置范围";
            this.btnSetRange.UseVisualStyleBackColor = true;
            this.btnSetRange.Click += new System.EventHandler(this.btnSetRange_Click);
            // 
            // btnToggleTemperature
            // 
            this.btnToggleTemperature.Location = new System.Drawing.Point(213, 38);
            this.btnToggleTemperature.Margin = new System.Windows.Forms.Padding(4);
            this.btnToggleTemperature.Name = "btnToggleTemperature";
            this.btnToggleTemperature.Size = new System.Drawing.Size(150, 45);
            this.btnToggleTemperature.TabIndex = 2;
            this.btnToggleTemperature.Text = "显示温度曲线";
            this.btnToggleTemperature.UseVisualStyleBackColor = true;
            this.btnToggleTemperature.Click += new System.EventHandler(this.btnToggleTemperature_Click);
            // 
            // btnZoomIn
            // 
            this.btnZoomIn.Location = new System.Drawing.Point(5, 47);
            this.btnZoomIn.Margin = new System.Windows.Forms.Padding(4);
            this.btnZoomIn.Name = "btnZoomIn";
            this.btnZoomIn.Size = new System.Drawing.Size(150, 45);
            this.btnZoomIn.TabIndex = 1;
            this.btnZoomIn.Text = "重置缩放";
            this.btnZoomIn.UseVisualStyleBackColor = true;
            // 
            // btnAutoScale
            // 
            this.btnAutoScale.Location = new System.Drawing.Point(5, 2);
            this.btnAutoScale.Margin = new System.Windows.Forms.Padding(4);
            this.btnAutoScale.Name = "btnAutoScale";
            this.btnAutoScale.Size = new System.Drawing.Size(150, 45);
            this.btnAutoScale.TabIndex = 0;
            this.btnAutoScale.Text = "自动调整";
            this.btnAutoScale.UseVisualStyleBackColor = true;
            this.btnAutoScale.Click += new System.EventHandler(this.btnAutoScale_Click);
            // 
            // chartConcentration
            // 
            this.chartConcentration.Dock = System.Windows.Forms.DockStyle.None;
            chartArea3.Name = "ConcentrationArea";
            this.chartConcentration.ChartAreas.Add(chartArea3);
            legend3.Name = "Legend1";
            this.chartConcentration.Legends.Add(legend3);
            this.chartConcentration.Location = new System.Drawing.Point(8, 8);
            this.chartConcentration.Margin = new System.Windows.Forms.Padding(2);
            this.chartConcentration.Name = "chartConcentration";
            series6.ChartArea = "ConcentrationArea";
            series6.Legend = "Legend1";
            series6.Name = "浓度";
            this.chartConcentration.Series.Add(series6);
            this.chartConcentration.Size = new System.Drawing.Size(800, 400);
            this.chartConcentration.TabIndex = 0;
            this.chartConcentration.Text = "chart1";
            this.chartConcentration.MouseClick += new System.Windows.Forms.MouseEventHandler(this.chartConcentration_MouseClick);
            // 
            // tabPage3
            // 
            this.tabPage3.Controls.Add(this.dataGridView1);
            this.tabPage3.Location = new System.Drawing.Point(4, 28);
            this.tabPage3.Margin = new System.Windows.Forms.Padding(4);
            this.tabPage3.Name = "tabPage3";
            this.tabPage3.Padding = new System.Windows.Forms.Padding(4);
            this.tabPage3.Size = new System.Drawing.Size(2471, 1213);
            this.tabPage3.TabIndex = 2;
            this.tabPage3.Text = "数据记录";
            this.tabPage3.UseVisualStyleBackColor = true;
            // 
            // dataGridView1
            // 
            this.dataGridView1.AllowUserToAddRows = false;
            this.dataGridView1.AllowUserToDeleteRows = false;
            dataGridViewCellStyle4.BackColor = System.Drawing.Color.AliceBlue;
            this.dataGridView1.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle4;
            this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.TimeColumn,
            this.ConcentrationColumn,
            this.TemperatureColumn,
            this.MedianExpColumn,
            this.KalmanColumn,
            this.MedianKalmanColumn});
            this.dataGridView1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridView1.Location = new System.Drawing.Point(4, 4);
            this.dataGridView1.Margin = new System.Windows.Forms.Padding(4);
            this.dataGridView1.Name = "dataGridView1";
            this.dataGridView1.ReadOnly = true;
            dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle5.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle5.Font = new System.Drawing.Font("宋体", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            dataGridViewCellStyle5.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle5.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle5.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle5.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dataGridView1.RowHeadersDefaultCellStyle = dataGridViewCellStyle5;
            this.dataGridView1.RowHeadersVisible = false;
            this.dataGridView1.RowHeadersWidth = 62;
            dataGridViewCellStyle6.BackColor = System.Drawing.Color.White;
            this.dataGridView1.RowsDefaultCellStyle = dataGridViewCellStyle6;
            this.dataGridView1.RowTemplate.Height = 23;
            this.dataGridView1.Size = new System.Drawing.Size(2463, 1205);
            this.dataGridView1.TabIndex = 0;
            this.dataGridView1.RowPrePaint += new System.Windows.Forms.DataGridViewRowPrePaintEventHandler(this.dataGridView1_RowPrePaint);
            // 
            // TimeColumn
            // 
            this.TimeColumn.HeaderText = "时间";
            this.TimeColumn.MinimumWidth = 8;
            this.TimeColumn.Name = "TimeColumn";
            this.TimeColumn.ReadOnly = true;
            this.TimeColumn.Width = 200;
            // 
            // ConcentrationColumn
            // 
            this.ConcentrationColumn.HeaderText = "浓度值";
            this.ConcentrationColumn.MinimumWidth = 8;
            this.ConcentrationColumn.Name = "ConcentrationColumn";
            this.ConcentrationColumn.ReadOnly = true;
            this.ConcentrationColumn.Width = 150;
            // 
            // TemperatureColumn
            // 
            this.TemperatureColumn.HeaderText = "温度值";
            this.TemperatureColumn.MinimumWidth = 8;
            this.TemperatureColumn.Name = "TemperatureColumn";
            this.TemperatureColumn.ReadOnly = true;
            this.TemperatureColumn.Width = 150;
            // 
            // MedianExpColumn
            // 
            this.MedianExpColumn.HeaderText = "中值滤波";
            this.MedianExpColumn.MinimumWidth = 8;
            this.MedianExpColumn.Name = "MedianExpColumn";
            this.MedianExpColumn.ReadOnly = true;
            this.MedianExpColumn.Width = 90;
            // 
            // KalmanColumn
            // 
            this.KalmanColumn.HeaderText = "卡尔曼";
            this.KalmanColumn.MinimumWidth = 8;
            this.KalmanColumn.Name = "KalmanColumn";
            this.KalmanColumn.ReadOnly = true;
            this.KalmanColumn.Width = 90;
            // 
            // MedianKalmanColumn
            // 
            this.MedianKalmanColumn.HeaderText = "中值+卡尔曼";
            this.MedianKalmanColumn.MinimumWidth = 8;
            this.MedianKalmanColumn.Name = "MedianKalmanColumn";
            this.MedianKalmanColumn.ReadOnly = true;
            this.MedianKalmanColumn.Width = 150;
            // 
            // tabPage4
            // 
            this.tabPage4.Controls.Add(this.groupBox6);
            this.tabPage4.Controls.Add(this.groupBox5);
            this.tabPage4.Location = new System.Drawing.Point(4, 28);
            this.tabPage4.Margin = new System.Windows.Forms.Padding(4);
            this.tabPage4.Name = "tabPage4";
            this.tabPage4.Padding = new System.Windows.Forms.Padding(4);
            this.tabPage4.Size = new System.Drawing.Size(2471, 1213);
            this.tabPage4.TabIndex = 3;
            this.tabPage4.Text = "手动调试";
            this.tabPage4.UseVisualStyleBackColor = true;
            // 
            // groupBox6
            // 
            this.groupBox6.Controls.Add(this.txtFullMessage);
            this.groupBox6.Controls.Add(this.label16);
            this.groupBox6.Controls.Add(this.txtLRCResult);
            this.groupBox6.Controls.Add(this.label15);
            this.groupBox6.Controls.Add(this.btnTestLRC);
            this.groupBox6.Controls.Add(this.txtTestMessage);
            this.groupBox6.Controls.Add(this.label14);
            this.groupBox6.Location = new System.Drawing.Point(12, 468);
            this.groupBox6.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox6.Name = "groupBox6";
            this.groupBox6.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox6.Size = new System.Drawing.Size(900, 450);
            this.groupBox6.TabIndex = 1;
            this.groupBox6.TabStop = false;
            this.groupBox6.Text = "LRC校验测试";
            // 
            // txtFullMessage
            // 
            this.txtFullMessage.Location = new System.Drawing.Point(30, 240);
            this.txtFullMessage.Margin = new System.Windows.Forms.Padding(4);
            this.txtFullMessage.Multiline = true;
            this.txtFullMessage.Name = "txtFullMessage";
            this.txtFullMessage.ReadOnly = true;
            this.txtFullMessage.Size = new System.Drawing.Size(778, 148);
            this.txtFullMessage.TabIndex = 6;
            // 
            // label16
            // 
            this.label16.AutoSize = true;
            this.label16.Location = new System.Drawing.Point(30, 210);
            this.label16.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label16.Name = "label16";
            this.label16.Size = new System.Drawing.Size(125, 18);
            this.label16.TabIndex = 5;
            this.label16.Text = "完整ASCII帧：";
            // 
            // txtLRCResult
            // 
            this.txtLRCResult.Location = new System.Drawing.Point(150, 146);
            this.txtLRCResult.Margin = new System.Windows.Forms.Padding(4);
            this.txtLRCResult.Name = "txtLRCResult";
            this.txtLRCResult.ReadOnly = true;
            this.txtLRCResult.Size = new System.Drawing.Size(148, 28);
            this.txtLRCResult.TabIndex = 4;
            // 
            // label15
            // 
            this.label15.AutoSize = true;
            this.label15.Location = new System.Drawing.Point(30, 150);
            this.label15.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label15.Name = "label15";
            this.label15.Size = new System.Drawing.Size(89, 18);
            this.label15.TabIndex = 3;
            this.label15.Text = "LRC结果：";
            // 
            // btnTestLRC
            // 
            this.btnTestLRC.Location = new System.Drawing.Point(660, 82);
            this.btnTestLRC.Margin = new System.Windows.Forms.Padding(4);
            this.btnTestLRC.Name = "btnTestLRC";
            this.btnTestLRC.Size = new System.Drawing.Size(150, 45);
            this.btnTestLRC.TabIndex = 2;
            this.btnTestLRC.Text = "计算LRC";
            this.btnTestLRC.UseVisualStyleBackColor = true;
            this.btnTestLRC.Click += new System.EventHandler(this.btnTestLRC_Click);
            // 
            // txtTestMessage
            // 
            this.txtTestMessage.Location = new System.Drawing.Point(30, 90);
            this.txtTestMessage.Margin = new System.Windows.Forms.Padding(4);
            this.txtTestMessage.Name = "txtTestMessage";
            this.txtTestMessage.Size = new System.Drawing.Size(598, 28);
            this.txtTestMessage.TabIndex = 1;
            // 
            // label14
            // 
            this.label14.AutoSize = true;
            this.label14.Location = new System.Drawing.Point(30, 60);
            this.label14.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label14.Name = "label14";
            this.label14.Size = new System.Drawing.Size(170, 18);
            this.label14.TabIndex = 0;
            this.label14.Text = "输入测试消息数据：";
            // 
            // groupBox5
            // 
            this.groupBox5.Controls.Add(this.lnkExampleFullScale);
            this.groupBox5.Controls.Add(this.lnkExampleCalibration);
            this.groupBox5.Controls.Add(this.lnkExampleZeroPoint);
            this.groupBox5.Controls.Add(this.lnkExampleTemperature);
            this.groupBox5.Controls.Add(this.lnkExampleConcentration);
            this.groupBox5.Controls.Add(this.txtResponse);
            this.groupBox5.Controls.Add(this.label13);
            this.groupBox5.Controls.Add(this.btnSendCustom);
            this.groupBox5.Controls.Add(this.txtCustomMessage);
            this.groupBox5.Location = new System.Drawing.Point(12, 9);
            this.groupBox5.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox5.Name = "groupBox5";
            this.groupBox5.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox5.Size = new System.Drawing.Size(900, 450);
            this.groupBox5.TabIndex = 0;
            this.groupBox5.TabStop = false;
            this.groupBox5.Text = "报文发送";
            // 
            // lnkExampleFullScale
            // 
            this.lnkExampleFullScale.AutoSize = true;
            this.lnkExampleFullScale.Location = new System.Drawing.Point(30, 142);
            this.lnkExampleFullScale.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lnkExampleFullScale.Name = "lnkExampleFullScale";
            this.lnkExampleFullScale.Size = new System.Drawing.Size(188, 18);
            this.lnkExampleFullScale.TabIndex = 9;
            this.lnkExampleFullScale.TabStop = true;
            this.lnkExampleFullScale.Text = "示例：读取满量程强度";
            this.lnkExampleFullScale.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkExampleFullScale_LinkClicked);
            // 
            // lnkExampleCalibration
            // 
            this.lnkExampleCalibration.AutoSize = true;
            this.lnkExampleCalibration.Location = new System.Drawing.Point(30, 112);
            this.lnkExampleCalibration.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lnkExampleCalibration.Name = "lnkExampleCalibration";
            this.lnkExampleCalibration.Size = new System.Drawing.Size(170, 18);
            this.lnkExampleCalibration.TabIndex = 8;
            this.lnkExampleCalibration.TabStop = true;
            this.lnkExampleCalibration.Text = "示例：零点校准指令";
            this.lnkExampleCalibration.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkExampleCalibration_LinkClicked);
            // 
            // lnkExampleZeroPoint
            // 
            this.lnkExampleZeroPoint.AutoSize = true;
            this.lnkExampleZeroPoint.Location = new System.Drawing.Point(30, 82);
            this.lnkExampleZeroPoint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lnkExampleZeroPoint.Name = "lnkExampleZeroPoint";
            this.lnkExampleZeroPoint.Size = new System.Drawing.Size(188, 18);
            this.lnkExampleZeroPoint.TabIndex = 7;
            this.lnkExampleZeroPoint.TabStop = true;
            this.lnkExampleZeroPoint.Text = "示例：读取零点强度值";
            this.lnkExampleZeroPoint.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkExampleZeroPoint_LinkClicked);
            // 
            // lnkExampleTemperature
            // 
            this.lnkExampleTemperature.AutoSize = true;
            this.lnkExampleTemperature.Location = new System.Drawing.Point(30, 52);
            this.lnkExampleTemperature.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lnkExampleTemperature.Name = "lnkExampleTemperature";
            this.lnkExampleTemperature.Size = new System.Drawing.Size(188, 18);
            this.lnkExampleTemperature.TabIndex = 6;
            this.lnkExampleTemperature.TabStop = true;
            this.lnkExampleTemperature.Text = "示例：读取温度寄存器";
            this.lnkExampleTemperature.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkExampleTemperature_LinkClicked);
            // 
            // lnkExampleConcentration
            // 
            this.lnkExampleConcentration.AutoSize = true;
            this.lnkExampleConcentration.Location = new System.Drawing.Point(30, 22);
            this.lnkExampleConcentration.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lnkExampleConcentration.Name = "lnkExampleConcentration";
            this.lnkExampleConcentration.Size = new System.Drawing.Size(188, 18);
            this.lnkExampleConcentration.TabIndex = 5;
            this.lnkExampleConcentration.TabStop = true;
            this.lnkExampleConcentration.Text = "示例：读取浓度寄存器";
            this.lnkExampleConcentration.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkExampleConcentration_LinkClicked);
            // 
            // txtResponse
            // 
            this.txtResponse.Location = new System.Drawing.Point(30, 210);
            this.txtResponse.Margin = new System.Windows.Forms.Padding(4);
            this.txtResponse.Multiline = true;
            this.txtResponse.Name = "txtResponse";
            this.txtResponse.ReadOnly = true;
            this.txtResponse.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtResponse.Size = new System.Drawing.Size(778, 223);
            this.txtResponse.TabIndex = 3;
            // 
            // label13
            // 
            this.label13.AutoSize = true;
            this.label13.Location = new System.Drawing.Point(30, 180);
            this.label13.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label13.Name = "label13";
            this.label13.Size = new System.Drawing.Size(98, 18);
            this.label13.TabIndex = 2;
            this.label13.Text = "响应报文：";
            // 
            // btnSendCustom
            // 
            this.btnSendCustom.Enabled = false;
            this.btnSendCustom.Location = new System.Drawing.Point(742, 157);
            this.btnSendCustom.Margin = new System.Windows.Forms.Padding(4);
            this.btnSendCustom.Name = "btnSendCustom";
            this.btnSendCustom.Size = new System.Drawing.Size(150, 45);
            this.btnSendCustom.TabIndex = 1;
            this.btnSendCustom.Text = "发送";
            this.btnSendCustom.UseVisualStyleBackColor = true;
            this.btnSendCustom.Click += new System.EventHandler(this.btnSendCustom_Click);
            // 
            // txtCustomMessage
            // 
            this.txtCustomMessage.Location = new System.Drawing.Point(123, 174);
            this.txtCustomMessage.Margin = new System.Windows.Forms.Padding(4);
            this.txtCustomMessage.Name = "txtCustomMessage";
            this.txtCustomMessage.Size = new System.Drawing.Size(598, 28);
            this.txtCustomMessage.TabIndex = 0;
            this.txtCustomMessage.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtCustomMessage_KeyDown);
            // 
            // tabPage5
            // 
            this.tabPage5.Controls.Add(this.txtLog);
            this.tabPage5.Location = new System.Drawing.Point(4, 28);
            this.tabPage5.Margin = new System.Windows.Forms.Padding(4);
            this.tabPage5.Name = "tabPage5";
            this.tabPage5.Padding = new System.Windows.Forms.Padding(4);
            this.tabPage5.Size = new System.Drawing.Size(2471, 1213);
            this.tabPage5.TabIndex = 4;
            this.tabPage5.Text = "通信日志";
            this.tabPage5.UseVisualStyleBackColor = true;
            // 
            // txtLog
            // 
            this.txtLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtLog.Location = new System.Drawing.Point(4, 4);
            this.txtLog.Margin = new System.Windows.Forms.Padding(4);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLog.Size = new System.Drawing.Size(2463, 1205);
            this.txtLog.TabIndex = 0;
            // 
            // tabPage6
            // 
            this.tabPage6.Controls.Add(this.groupBox11);
            this.tabPage6.Controls.Add(this.groupBox10);
            this.tabPage6.Controls.Add(this.groupBox9);
            this.tabPage6.Location = new System.Drawing.Point(4, 28);
            this.tabPage6.Margin = new System.Windows.Forms.Padding(4);
            this.tabPage6.Name = "tabPage6";
            this.tabPage6.Padding = new System.Windows.Forms.Padding(4);
            this.tabPage6.Size = new System.Drawing.Size(2471, 1213);
            this.tabPage6.TabIndex = 5;
            this.tabPage6.Text = "滤波分析";
            this.tabPage6.UseVisualStyleBackColor = true;
            // 
            // groupBox11
            // 
            this.groupBox11.Controls.Add(this.lblMedianKalmanStats);
            this.groupBox11.Controls.Add(this.lblKalmanStats);
            this.groupBox11.Controls.Add(this.lblMedianExpStats);
            this.groupBox11.Controls.Add(this.label30);
            this.groupBox11.Controls.Add(this.dgvFilterData);
            this.groupBox11.Controls.Add(this.chartFilterResults);
            this.groupBox11.Dock = System.Windows.Forms.DockStyle.Fill;
            this.groupBox11.Location = new System.Drawing.Point(679, 4);
            this.groupBox11.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox11.Name = "groupBox11";
            this.groupBox11.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox11.Size = new System.Drawing.Size(1788, 1205);
            this.groupBox11.TabIndex = 2;
            this.groupBox11.TabStop = false;
            this.groupBox11.Text = "滤波结果";
            // 
            // lblMedianKalmanStats
            // 
            this.lblMedianKalmanStats.AutoSize = true;
            this.lblMedianKalmanStats.Location = new System.Drawing.Point(15, 825);
            this.lblMedianKalmanStats.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblMedianKalmanStats.Name = "lblMedianKalmanStats";
            this.lblMedianKalmanStats.Size = new System.Drawing.Size(224, 18);
            this.lblMedianKalmanStats.TabIndex = 5;
            this.lblMedianKalmanStats.Text = "中值+卡尔曼: 等待数据...";
            // 
            // lblKalmanStats
            // 
            this.lblKalmanStats.AutoSize = true;
            this.lblKalmanStats.Location = new System.Drawing.Point(15, 795);
            this.lblKalmanStats.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblKalmanStats.Name = "lblKalmanStats";
            this.lblKalmanStats.Size = new System.Drawing.Size(215, 18);
            this.lblKalmanStats.TabIndex = 4;
            this.lblKalmanStats.Text = "卡尔曼滤波: 等待数据...";
            // 
            // lblMedianExpStats
            // 
            this.lblMedianExpStats.AutoSize = true;
            this.lblMedianExpStats.Location = new System.Drawing.Point(15, 765);
            this.lblMedianExpStats.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblMedianExpStats.Name = "lblMedianExpStats";
            this.lblMedianExpStats.Size = new System.Drawing.Size(242, 18);
            this.lblMedianExpStats.TabIndex = 3;
            this.lblMedianExpStats.Text = "中值+一阶滞后: 等待数据...";
            // 
            // label30
            // 
            this.label30.AutoSize = true;
            this.label30.Font = new System.Drawing.Font("宋体", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label30.Location = new System.Drawing.Point(15, 450);
            this.label30.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label30.Name = "label30";
            this.label30.Size = new System.Drawing.Size(132, 18);
            this.label30.TabIndex = 2;
            this.label30.Text = "滤波数据记录:";
            // 
            // dgvFilterData
            // 
            this.dgvFilterData.AllowUserToAddRows = false;
            this.dgvFilterData.AllowUserToDeleteRows = false;
            this.dgvFilterData.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvFilterData.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvFilterData.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colTime,
            this.colRawValue,
            this.colMedianExp,
            this.colKalman,
            this.colMedianKalman});
            this.dgvFilterData.Location = new System.Drawing.Point(8, 472);
            this.dgvFilterData.Margin = new System.Windows.Forms.Padding(4);
            this.dgvFilterData.Name = "dgvFilterData";
            this.dgvFilterData.ReadOnly = true;
            this.dgvFilterData.RowHeadersVisible = false;
            this.dgvFilterData.RowHeadersWidth = 62;
            this.dgvFilterData.RowTemplate.Height = 23;
            this.dgvFilterData.Size = new System.Drawing.Size(1764, 270);
            this.dgvFilterData.TabIndex = 1;
            // 
            // colTime
            // 
            this.colTime.HeaderText = "时间";
            this.colTime.MinimumWidth = 8;
            this.colTime.Name = "colTime";
            this.colTime.ReadOnly = true;
            this.colTime.Width = 120;
            // 
            // colRawValue
            // 
            this.colRawValue.HeaderText = "原始值";
            this.colRawValue.MinimumWidth = 8;
            this.colRawValue.Name = "colRawValue";
            this.colRawValue.ReadOnly = true;
            this.colRawValue.Width = 80;
            // 
            // colMedianExp
            // 
            this.colMedianExp.HeaderText = "中值+一阶滞后";
            this.colMedianExp.MinimumWidth = 8;
            this.colMedianExp.Name = "colMedianExp";
            this.colMedianExp.ReadOnly = true;
            this.colMedianExp.Width = 150;
            // 
            // colKalman
            // 
            this.colKalman.HeaderText = "卡尔曼滤波";
            this.colKalman.MinimumWidth = 8;
            this.colKalman.Name = "colKalman";
            this.colKalman.ReadOnly = true;
            this.colKalman.Width = 150;
            // 
            // colMedianKalman
            // 
            this.colMedianKalman.HeaderText = "中值+卡尔曼";
            this.colMedianKalman.MinimumWidth = 8;
            this.colMedianKalman.Name = "colMedianKalman";
            this.colMedianKalman.ReadOnly = true;
            this.colMedianKalman.Width = 150;
            // 
            // chartFilterResults
            // 
            chartArea4.Name = "FilterArea";
            this.chartFilterResults.ChartAreas.Add(chartArea4);
            this.chartFilterResults.Dock = System.Windows.Forms.DockStyle.Top;
            legend4.Name = "Legend1";
            this.chartFilterResults.Legends.Add(legend4);
            this.chartFilterResults.Location = new System.Drawing.Point(4, 25);
            this.chartFilterResults.Margin = new System.Windows.Forms.Padding(4);
            this.chartFilterResults.Name = "chartFilterResults";
            series7.ChartArea = "FilterArea";
            series7.Legend = "Legend1";
            series7.Name = "原始数据";
            series8.ChartArea = "FilterArea";
            series8.Legend = "Legend1";
            series8.Name = "中值+一阶滞后";
            series9.ChartArea = "FilterArea";
            series9.Legend = "Legend1";
            series9.Name = "卡尔曼滤波";
            series10.ChartArea = "FilterArea";
            series10.Legend = "Legend1";
            series10.Name = "中值+卡尔曼";
            this.chartFilterResults.Series.Add(series7);
            this.chartFilterResults.Series.Add(series8);
            this.chartFilterResults.Series.Add(series9);
            this.chartFilterResults.Series.Add(series10);
            this.chartFilterResults.Size = new System.Drawing.Size(1780, 420);
            this.chartFilterResults.TabIndex = 0;
            this.chartFilterResults.Text = "chart1";
            // 
            // groupBox10
            // 
            this.groupBox10.Controls.Add(this.btnApplyFilterParams);
            this.groupBox10.Controls.Add(this.btnResetFilters);
            this.groupBox10.Dock = System.Windows.Forms.DockStyle.Left;
            this.groupBox10.Location = new System.Drawing.Point(379, 4);
            this.groupBox10.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox10.Name = "groupBox10";
            this.groupBox10.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox10.Size = new System.Drawing.Size(300, 1205);
            this.groupBox10.TabIndex = 1;
            this.groupBox10.TabStop = false;
            this.groupBox10.Text = "滤波控制";
            // 
            // btnApplyFilterParams
            // 
            this.btnApplyFilterParams.Location = new System.Drawing.Point(45, 60);
            this.btnApplyFilterParams.Margin = new System.Windows.Forms.Padding(4);
            this.btnApplyFilterParams.Name = "btnApplyFilterParams";
            this.btnApplyFilterParams.Size = new System.Drawing.Size(210, 52);
            this.btnApplyFilterParams.TabIndex = 0;
            this.btnApplyFilterParams.Text = "应用参数";
            this.btnApplyFilterParams.UseVisualStyleBackColor = true;
            this.btnApplyFilterParams.Click += new System.EventHandler(this.btnApplyFilterParams_Click_1);
            // 
            // btnResetFilters
            // 
            this.btnResetFilters.Location = new System.Drawing.Point(45, 150);
            this.btnResetFilters.Margin = new System.Windows.Forms.Padding(4);
            this.btnResetFilters.Name = "btnResetFilters";
            this.btnResetFilters.Size = new System.Drawing.Size(210, 52);
            this.btnResetFilters.TabIndex = 1;
            this.btnResetFilters.Text = "重置滤波器";
            this.btnResetFilters.UseVisualStyleBackColor = true;
            this.btnResetFilters.Click += new System.EventHandler(this.btnResetFilters_Click_1);
            // 
            // groupBox9
            // 
            this.groupBox9.Controls.Add(this.chkEnableMedianKalman);
            this.groupBox9.Controls.Add(this.numMedianKalmanR);
            this.groupBox9.Controls.Add(this.label29);
            this.groupBox9.Controls.Add(this.numMedianKalmanQ);
            this.groupBox9.Controls.Add(this.label28);
            this.groupBox9.Controls.Add(this.numMedianKalmanWindow);
            this.groupBox9.Controls.Add(this.label27);
            this.groupBox9.Controls.Add(this.chkEnableKalman);
            this.groupBox9.Controls.Add(this.numKalmanR);
            this.groupBox9.Controls.Add(this.label26);
            this.groupBox9.Controls.Add(this.numKalmanQ);
            this.groupBox9.Controls.Add(this.label25);
            this.groupBox9.Controls.Add(this.chkEnableMedianExp);
            this.groupBox9.Controls.Add(this.numAlpha);
            this.groupBox9.Controls.Add(this.label24);
            this.groupBox9.Controls.Add(this.numMedianWindow);
            this.groupBox9.Controls.Add(this.label23);
            this.groupBox9.Dock = System.Windows.Forms.DockStyle.Left;
            this.groupBox9.Location = new System.Drawing.Point(4, 4);
            this.groupBox9.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox9.Name = "groupBox9";
            this.groupBox9.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox9.Size = new System.Drawing.Size(375, 1205);
            this.groupBox9.TabIndex = 0;
            this.groupBox9.TabStop = false;
            this.groupBox9.Text = "滤波参数设置";
            // 
            // chkEnableMedianKalman
            // 
            this.chkEnableMedianKalman.AutoSize = true;
            this.chkEnableMedianKalman.Location = new System.Drawing.Point(30, 375);
            this.chkEnableMedianKalman.Margin = new System.Windows.Forms.Padding(4);
            this.chkEnableMedianKalman.Name = "chkEnableMedianKalman";
            this.chkEnableMedianKalman.Size = new System.Drawing.Size(169, 22);
            this.chkEnableMedianKalman.TabIndex = 11;
            this.chkEnableMedianKalman.Text = "中值+卡尔曼滤波";
            this.chkEnableMedianKalman.UseVisualStyleBackColor = true;
            this.chkEnableMedianKalman.CheckedChanged += new System.EventHandler(this.chkEnableMedianKalman_CheckedChanged);
            // 
            // numMedianKalmanR
            // 
            this.numMedianKalmanR.DecimalPlaces = 2;
            this.numMedianKalmanR.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numMedianKalmanR.Location = new System.Drawing.Point(180, 510);
            this.numMedianKalmanR.Margin = new System.Windows.Forms.Padding(4);
            this.numMedianKalmanR.Maximum = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.numMedianKalmanR.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numMedianKalmanR.Name = "numMedianKalmanR";
            this.numMedianKalmanR.Size = new System.Drawing.Size(150, 28);
            this.numMedianKalmanR.TabIndex = 17;
            this.numMedianKalmanR.Value = new decimal(new int[] {
            10,
            0,
            0,
            131072});
            // 
            // label29
            // 
            this.label29.AutoSize = true;
            this.label29.Location = new System.Drawing.Point(30, 518);
            this.label29.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label29.Name = "label29";
            this.label29.Size = new System.Drawing.Size(71, 18);
            this.label29.TabIndex = 16;
            this.label29.Text = "R参数：";
            // 
            // numMedianKalmanQ
            // 
            this.numMedianKalmanQ.DecimalPlaces = 5;
            this.numMedianKalmanQ.Increment = new decimal(new int[] {
            1,
            0,
            0,
            196608});
            this.numMedianKalmanQ.Location = new System.Drawing.Point(180, 465);
            this.numMedianKalmanQ.Margin = new System.Windows.Forms.Padding(4);
            this.numMedianKalmanQ.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numMedianKalmanQ.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            327680});
            this.numMedianKalmanQ.Name = "numMedianKalmanQ";
            this.numMedianKalmanQ.Size = new System.Drawing.Size(150, 28);
            this.numMedianKalmanQ.TabIndex = 15;
            this.numMedianKalmanQ.Value = new decimal(new int[] {
            1,
            0,
            0,
            262144});
            // 
            // label28
            // 
            this.label28.AutoSize = true;
            this.label28.Location = new System.Drawing.Point(30, 472);
            this.label28.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label28.Name = "label28";
            this.label28.Size = new System.Drawing.Size(71, 18);
            this.label28.TabIndex = 14;
            this.label28.Text = "Q参数：";
            // 
            // numMedianKalmanWindow
            // 
            this.numMedianKalmanWindow.Location = new System.Drawing.Point(180, 420);
            this.numMedianKalmanWindow.Margin = new System.Windows.Forms.Padding(4);
            this.numMedianKalmanWindow.Minimum = new decimal(new int[] {
            3,
            0,
            0,
            0});
            this.numMedianKalmanWindow.Name = "numMedianKalmanWindow";
            this.numMedianKalmanWindow.Size = new System.Drawing.Size(150, 28);
            this.numMedianKalmanWindow.TabIndex = 13;
            this.numMedianKalmanWindow.Value = new decimal(new int[] {
            3,
            0,
            0,
            0});
            // 
            // label27
            // 
            this.label27.AutoSize = true;
            this.label27.Location = new System.Drawing.Point(30, 428);
            this.label27.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label27.Name = "label27";
            this.label27.Size = new System.Drawing.Size(98, 18);
            this.label27.TabIndex = 12;
            this.label27.Text = "窗口大小：";
            // 
            // chkEnableKalman
            // 
            this.chkEnableKalman.AutoSize = true;
            this.chkEnableKalman.Location = new System.Drawing.Point(30, 195);
            this.chkEnableKalman.Margin = new System.Windows.Forms.Padding(4);
            this.chkEnableKalman.Name = "chkEnableKalman";
            this.chkEnableKalman.Size = new System.Drawing.Size(124, 22);
            this.chkEnableKalman.TabIndex = 5;
            this.chkEnableKalman.Text = "卡尔曼滤波";
            this.chkEnableKalman.UseVisualStyleBackColor = true;
            this.chkEnableKalman.CheckedChanged += new System.EventHandler(this.chkEnableKalman_CheckedChanged);
            // 
            // numKalmanR
            // 
            this.numKalmanR.DecimalPlaces = 2;
            this.numKalmanR.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numKalmanR.Location = new System.Drawing.Point(180, 285);
            this.numKalmanR.Margin = new System.Windows.Forms.Padding(4);
            this.numKalmanR.Maximum = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.numKalmanR.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numKalmanR.Name = "numKalmanR";
            this.numKalmanR.Size = new System.Drawing.Size(150, 28);
            this.numKalmanR.TabIndex = 9;
            this.numKalmanR.Value = new decimal(new int[] {
            10,
            0,
            0,
            131072});
            // 
            // label26
            // 
            this.label26.AutoSize = true;
            this.label26.Location = new System.Drawing.Point(30, 292);
            this.label26.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label26.Name = "label26";
            this.label26.Size = new System.Drawing.Size(71, 18);
            this.label26.TabIndex = 8;
            this.label26.Text = "R参数：";
            // 
            // numKalmanQ
            // 
            this.numKalmanQ.DecimalPlaces = 5;
            this.numKalmanQ.Increment = new decimal(new int[] {
            1,
            0,
            0,
            196608});
            this.numKalmanQ.Location = new System.Drawing.Point(180, 240);
            this.numKalmanQ.Margin = new System.Windows.Forms.Padding(4);
            this.numKalmanQ.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numKalmanQ.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            327680});
            this.numKalmanQ.Name = "numKalmanQ";
            this.numKalmanQ.Size = new System.Drawing.Size(150, 28);
            this.numKalmanQ.TabIndex = 7;
            this.numKalmanQ.Value = new decimal(new int[] {
            1,
            0,
            0,
            262144});
            // 
            // label25
            // 
            this.label25.AutoSize = true;
            this.label25.Location = new System.Drawing.Point(30, 248);
            this.label25.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label25.Name = "label25";
            this.label25.Size = new System.Drawing.Size(71, 18);
            this.label25.TabIndex = 6;
            this.label25.Text = "Q参数：";
            // 
            // chkEnableMedianExp
            // 
            this.chkEnableMedianExp.AutoSize = true;
            this.chkEnableMedianExp.Location = new System.Drawing.Point(30, 45);
            this.chkEnableMedianExp.Margin = new System.Windows.Forms.Padding(4);
            this.chkEnableMedianExp.Name = "chkEnableMedianExp";
            this.chkEnableMedianExp.Size = new System.Drawing.Size(223, 22);
            this.chkEnableMedianExp.TabIndex = 0;
            this.chkEnableMedianExp.Text = "移动中值+一阶滞后滤波";
            this.chkEnableMedianExp.UseVisualStyleBackColor = true;
            this.chkEnableMedianExp.CheckedChanged += new System.EventHandler(this.chkEnableMedianExp_CheckedChanged);
            // 
            // numAlpha
            // 
            this.numAlpha.DecimalPlaces = 2;
            this.numAlpha.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numAlpha.Location = new System.Drawing.Point(180, 135);
            this.numAlpha.Margin = new System.Windows.Forms.Padding(4);
            this.numAlpha.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numAlpha.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numAlpha.Name = "numAlpha";
            this.numAlpha.Size = new System.Drawing.Size(150, 28);
            this.numAlpha.TabIndex = 4;
            this.numAlpha.Value = new decimal(new int[] {
            20,
            0,
            0,
            131072});
            // 
            // label24
            // 
            this.label24.AutoSize = true;
            this.label24.Location = new System.Drawing.Point(30, 142);
            this.label24.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label24.Name = "label24";
            this.label24.Size = new System.Drawing.Size(80, 18);
            this.label24.TabIndex = 3;
            this.label24.Text = "α参数：";
            // 
            // numMedianWindow
            // 
            this.numMedianWindow.Location = new System.Drawing.Point(180, 90);
            this.numMedianWindow.Margin = new System.Windows.Forms.Padding(4);
            this.numMedianWindow.Minimum = new decimal(new int[] {
            3,
            0,
            0,
            0});
            this.numMedianWindow.Name = "numMedianWindow";
            this.numMedianWindow.Size = new System.Drawing.Size(150, 28);
            this.numMedianWindow.TabIndex = 2;
            this.numMedianWindow.Value = new decimal(new int[] {
            3,
            0,
            0,
            0});
            // 
            // label23
            // 
            this.label23.AutoSize = true;
            this.label23.Location = new System.Drawing.Point(30, 98);
            this.label23.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label23.Name = "label23";
            this.label23.Size = new System.Drawing.Size(98, 18);
            this.label23.TabIndex = 1;
            this.label23.Text = "窗口大小：";
            // 
            // btnExportChart
            // 
            this.btnExportChart.Location = new System.Drawing.Point(1279, 8);
            this.btnExportChart.Margin = new System.Windows.Forms.Padding(4);
            this.btnExportChart.Name = "btnExportChart";
            this.btnExportChart.Size = new System.Drawing.Size(150, 45);
            this.btnExportChart.TabIndex = 12;
            this.btnExportChart.Text = "导出图表";
            this.btnExportChart.UseVisualStyleBackColor = true;
            this.btnExportChart.Click += new System.EventHandler(this.btnExportChart_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.btnExportChart);
            this.panel1.Controls.Add(this.btnClearLog);
            this.panel1.Controls.Add(this.btnSaveData);
            this.panel1.Controls.Add(this.btnClearCharts);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel1.Location = new System.Drawing.Point(0, 1245);
            this.panel1.Margin = new System.Windows.Forms.Padding(4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(2479, 75);
            this.panel1.TabIndex = 1;
            this.panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(49)))), ((int)(((byte)(68)))));
            this.panel1.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            // 
            // btnClearLog
            // 
            this.btnClearLog.Location = new System.Drawing.Point(390, 15);
            this.btnClearLog.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearLog.Name = "btnClearLog";
            this.btnClearLog.Size = new System.Drawing.Size(150, 45);
            this.btnClearLog.TabIndex = 3;
            this.btnClearLog.Text = "清空日志";
            this.btnClearLog.UseVisualStyleBackColor = true;
            this.btnClearLog.Click += new System.EventHandler(this.btnClearLog_Click);
            // 
            // btnSaveData
            // 
            this.btnSaveData.Location = new System.Drawing.Point(210, 15);
            this.btnSaveData.Margin = new System.Windows.Forms.Padding(4);
            this.btnSaveData.Name = "btnSaveData";
            this.btnSaveData.Size = new System.Drawing.Size(150, 45);
            this.btnSaveData.TabIndex = 2;
            this.btnSaveData.Text = "保存数据";
            this.btnSaveData.UseVisualStyleBackColor = true;
            this.btnSaveData.Click += new System.EventHandler(this.btnSaveData_Click_1);
            // 
            // btnClearCharts
            // 
            this.btnClearCharts.Location = new System.Drawing.Point(30, 15);
            this.btnClearCharts.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearCharts.Name = "btnClearCharts";
            this.btnClearCharts.Size = new System.Drawing.Size(150, 45);
            this.btnClearCharts.TabIndex = 0;
            this.btnClearCharts.Text = "清空图表";
            this.btnClearCharts.UseVisualStyleBackColor = true;
            this.btnClearCharts.Click += new System.EventHandler(this.btnClearCharts_Click_1);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 18F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(2479, 1320);
            this.Controls.Add(this.tabControl1);
            this.Controls.Add(this.panel1);
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "MainForm";
            this.Text = "SF6 气体监测上位机";
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(236)))), ((int)(((byte)(241)))), ((int)(((byte)(245)))));
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.MinimumSize = new System.Drawing.Size(1024, 640);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.tabControl1.ResumeLayout(false);
            this.tabPage1.ResumeLayout(false);
            this.groupBox8.ResumeLayout(false);
            this.groupBox8.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numGasConcentration)).EndInit();
            this.groupBox7.ResumeLayout(false);
            this.groupBox7.PerformLayout();
            this.groupBox4.ResumeLayout(false);
            this.groupBox4.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numMonitorInterval)).EndInit();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numSlaveId)).EndInit();
            this.tabPage2.ResumeLayout(false);
            this.tabPage2.PerformLayout();
            this.groupBox13.ResumeLayout(false);
            this.groupBox13.PerformLayout();
            this.groupBox12.ResumeLayout(false);
            this.groupBox12.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numFilterCoeff)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numFilterWindow)).EndInit();
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numYAxisMax)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numYAxisMin)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.chartConcentration)).EndInit();
            this.tabPage3.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            this.tabPage4.ResumeLayout(false);
            this.groupBox6.ResumeLayout(false);
            this.groupBox6.PerformLayout();
            this.groupBox5.ResumeLayout(false);
            this.groupBox5.PerformLayout();
            this.tabPage5.ResumeLayout(false);
            this.tabPage5.PerformLayout();
            this.tabPage6.ResumeLayout(false);
            this.groupBox11.ResumeLayout(false);
            this.groupBox11.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFilterData)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.chartFilterResults)).EndInit();
            this.groupBox10.ResumeLayout(false);
            this.groupBox9.ResumeLayout(false);
            this.groupBox9.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianKalmanR)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianKalmanQ)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianKalmanWindow)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numKalmanR)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numKalmanQ)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numAlpha)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMedianWindow)).EndInit();
            this.panel1.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        

        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPage1;
        private System.Windows.Forms.GroupBox groupBox8;
        private System.Windows.Forms.Label label17;
        private System.Windows.Forms.NumericUpDown numGasConcentration;
        private System.Windows.Forms.Button btnCalibrateFullScale;
        private System.Windows.Forms.TextBox txtFullScaleDec;
        private System.Windows.Forms.Label label18;
        private System.Windows.Forms.TextBox txtFullScaleHex;
        private System.Windows.Forms.Label label19;
        private System.Windows.Forms.Button btnReadFullScale;
        private System.Windows.Forms.GroupBox groupBox7;
        private System.Windows.Forms.Button btnCalibrateZero;
        private System.Windows.Forms.TextBox txtZeroPointDec;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.TextBox txtZeroPointHex;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.Button btnReadZeroPoint;
        private System.Windows.Forms.GroupBox groupBox4;
        private System.Windows.Forms.NumericUpDown numMonitorInterval;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.Button btnStopMonitor;
        private System.Windows.Forms.Button btnStartMonitor;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.TextBox txtTemperature;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Button btnReadTemperature;
        private System.Windows.Forms.TextBox txtConcentration;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Button btnReadConcentration;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnRefreshPorts;
        private System.Windows.Forms.NumericUpDown numSlaveId;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.ComboBox cmbStopBits;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.ComboBox cmbDataBits;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cmbParity;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox cmbBaudRate;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.ComboBox cmbPort;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TabPage tabPage2;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Panel pnlChartSide;
        private System.Windows.Forms.SplitContainer splitChart;
        private System.Windows.Forms.Button btnExportChart;
        private System.Windows.Forms.Label label22;
        private System.Windows.Forms.ComboBox cmbChartType;
        private System.Windows.Forms.Label label21;
        private System.Windows.Forms.NumericUpDown numYAxisMax;
        private System.Windows.Forms.Label label20;
        private System.Windows.Forms.NumericUpDown numYAxisMin;
        private System.Windows.Forms.Button btnHighlightPoints;
        private System.Windows.Forms.Button btnShowStatistics;
        private System.Windows.Forms.Button btnSetRange;
        private System.Windows.Forms.Button btnToggleTemperature;
        private System.Windows.Forms.Button btnZoomIn;
        private System.Windows.Forms.Button btnAutoScale;
        private System.Windows.Forms.DataVisualization.Charting.Chart chartConcentration;
        private System.Windows.Forms.TabPage tabPage3;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.DataGridViewTextBoxColumn TimeColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn ConcentrationColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn TemperatureColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn MedianExpColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn KalmanColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn MedianKalmanColumn;
      
        



        private System.Windows.Forms.TabPage tabPage4;
        private System.Windows.Forms.GroupBox groupBox6;
        private System.Windows.Forms.TextBox txtFullMessage;
        private System.Windows.Forms.Label label16;
        private System.Windows.Forms.TextBox txtLRCResult;
        private System.Windows.Forms.Label label15;
        private System.Windows.Forms.Button btnTestLRC;
        private System.Windows.Forms.TextBox txtTestMessage;
        private System.Windows.Forms.Label label14;
        private System.Windows.Forms.GroupBox groupBox5;
        private System.Windows.Forms.LinkLabel lnkExampleFullScale;
        private System.Windows.Forms.LinkLabel lnkExampleCalibration;
        private System.Windows.Forms.LinkLabel lnkExampleZeroPoint;
        private System.Windows.Forms.LinkLabel lnkExampleTemperature;
        private System.Windows.Forms.LinkLabel lnkExampleConcentration;
        private System.Windows.Forms.TextBox txtResponse;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.Button btnSendCustom;
        private System.Windows.Forms.TextBox txtCustomMessage;
        private System.Windows.Forms.TabPage tabPage5;
        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.TabPage tabPage6;
        private System.Windows.Forms.GroupBox groupBox11;
        private System.Windows.Forms.Label lblMedianKalmanStats;
        private System.Windows.Forms.Label lblKalmanStats;
        private System.Windows.Forms.Label lblMedianExpStats;
        private System.Windows.Forms.Label label30;
        private System.Windows.Forms.DataGridView dgvFilterData;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRawValue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMedianExp;
        private System.Windows.Forms.DataGridViewTextBoxColumn colKalman;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMedianKalman;
        private System.Windows.Forms.DataVisualization.Charting.Chart chartFilterResults;
        private System.Windows.Forms.GroupBox groupBox10;
        private System.Windows.Forms.Button btnApplyFilterParams;
        private System.Windows.Forms.Button btnResetFilters;
        private System.Windows.Forms.GroupBox groupBox9;
        private System.Windows.Forms.CheckBox chkEnableMedianKalman;
        private System.Windows.Forms.NumericUpDown numMedianKalmanR;
        private System.Windows.Forms.Label label29;
        private System.Windows.Forms.NumericUpDown numMedianKalmanQ;
        private System.Windows.Forms.Label label28;
        private System.Windows.Forms.NumericUpDown numMedianKalmanWindow;
        private System.Windows.Forms.Label label27;
        private System.Windows.Forms.CheckBox chkEnableKalman;
        private System.Windows.Forms.NumericUpDown numKalmanR;
        private System.Windows.Forms.Label label26;
        private System.Windows.Forms.NumericUpDown numKalmanQ;
        private System.Windows.Forms.Label label25;
        private System.Windows.Forms.CheckBox chkEnableMedianExp;
        private System.Windows.Forms.NumericUpDown numAlpha;
        private System.Windows.Forms.Label label24;
        private System.Windows.Forms.NumericUpDown numMedianWindow;
        private System.Windows.Forms.Label label23;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button btnClearLog;
        private System.Windows.Forms.Button btnSaveData;
        private System.Windows.Forms.Button btnClearCharts;
        private System.Windows.Forms.TextBox txtTemperature1;
        private System.Windows.Forms.Label label31;
        private System.Windows.Forms.TextBox txtConcentration1;
        private System.Windows.Forms.Label label32;
        private System.Windows.Forms.Label label33;
        private System.Windows.Forms.TextBox textBox1;

        //
        private System.Windows.Forms.NumericUpDown numFilterWindow;
        private System.Windows.Forms.NumericUpDown numFilterCoeff;
        private System.Windows.Forms.Button btnReadFilterParams;
        private System.Windows.Forms.Button btnWriteFilterParams;
        private System.Windows.Forms.CheckBox chkSimulateFilter;
        private System.Windows.Forms.Label lblFilterWindow;
        private System.Windows.Forms.Label lblFilterCoeff;
        private System.Windows.Forms.TextBox textBoxB1;
        private System.Windows.Forms.TextBox textBoxA1;
        private System.Windows.Forms.TextBox textBoxA2;
        private System.Windows.Forms.Label label34;
        private System.Windows.Forms.Label label35;
        private System.Windows.Forms.TextBox textBoxA3;
        private System.Windows.Forms.Label label37;
        private System.Windows.Forms.Label label36;
        private System.Windows.Forms.GroupBox groupBox12;
        private System.Windows.Forms.TextBox textBoxB2;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.GroupBox groupBox13;
        private System.Windows.Forms.Button button4;
        private System.Windows.Forms.Button button3;
        private System.Windows.Forms.TextBox textBoxB4;
        private System.Windows.Forms.TextBox textBoxA4;
        private System.Windows.Forms.TextBox textBoxB3;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.CheckBox checkBoxCurve4;
        private System.Windows.Forms.CheckBox checkBoxCurve3;
        private System.Windows.Forms.CheckBox checkBoxCurve2;
        private System.Windows.Forms.CheckBox checkBoxCurve1;

        // ---- 原动态控件（设计文件创建，便于排布） ----
        private System.Windows.Forms.Button btnScanDevice;
        private System.Windows.Forms.Button btnClearAvgLines;
        private System.Windows.Forms.Button btnToggleAllAvgLines;
        private System.Windows.Forms.Label lblTempAxisMin;
        private System.Windows.Forms.NumericUpDown numTempAxisMin;
        private System.Windows.Forms.Label lblTempAxisMax;
        private System.Windows.Forms.NumericUpDown numTempAxisMax;
        private System.Windows.Forms.Button btnSetTempRange;
        private System.Windows.Forms.CheckBox chkEnableTempCorrection;
        private System.Windows.Forms.Label lblRefTemp;
        private System.Windows.Forms.NumericUpDown numRefTemp;
        private System.Windows.Forms.Label lblTempCoeff;
        private System.Windows.Forms.NumericUpDown numTempCoeff;
        private ModbusASCIIClient.Controls.MultiSensorPanel multiSensorPanel;
        private System.Windows.Forms.TabPage tabPageMulti;
        private ModbusASCIIClient.Controls.MultiSensorWorkspace multiWorkspace;

        #region ==================== 界面样式（设计文件内维护，方便后期改） ====================

        /// <summary>
        /// 界面统一样式。改颜色/字体/按钮风格请优先改这里。
        /// </summary>
        private void ApplySharedControlStyles()
        {
            System.Drawing.Color accent = UiTheme.Accent;
            System.Drawing.Color success = UiTheme.Success;
            System.Drawing.Color danger = UiTheme.Danger;
            System.Drawing.Color bgCard = UiTheme.BgCard;
            System.Drawing.Color bgPage = UiTheme.BgApp;
            System.Drawing.Color bgPanel = UiTheme.BgPanel;
            System.Drawing.Color border = UiTheme.Border;
            System.Drawing.Font fontUi = UiTheme.FontUi;
            System.Drawing.Font fontTitle = UiTheme.FontTitle;
            System.Drawing.Font fontMono = UiTheme.FontMono;
            System.Drawing.Font fontReadout = new System.Drawing.Font("Consolas", 12F, System.Drawing.FontStyle.Bold);

            // 全局视觉微调：减少边框厚重感，统一内边距
            this.tabControl1.Padding = new System.Drawing.Point(14, 6);
            this.tabControl1.ItemSize = new System.Drawing.Size(96, 28);
            this.tabControl1.SizeMode = System.Windows.Forms.TabSizeMode.Fixed;
            this.tabControl1.DrawMode = System.Windows.Forms.TabDrawMode.OwnerDrawFixed;
            this.tabControl1.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.TabControl1_DrawItem);

            this.tabControl1.Font = fontTitle;
            this.tabPage1.BackColor = bgPage;
            this.tabPage2.BackColor = bgPage;
            this.tabPage3.BackColor = bgPage;
            this.tabPage4.BackColor = bgPage;
            this.tabPage5.BackColor = bgPage;
            this.tabPage6.BackColor = bgPage;
            if (this.tabPageMulti != null)
            {
                this.tabPageMulti.BackColor = bgPage;
            }

            this.panel2.BackColor = bgPanel;

            StyleGroupBox(this.groupBox1, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox2, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox3, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox4, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox5, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox6, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox7, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox8, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox9, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox10, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox11, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox12, accent, fontTitle, bgCard);
            StyleGroupBox(this.groupBox13, accent, fontTitle, bgCard);

            StyleFlatButton(this.btnConnect, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnRefreshPorts, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.btnStartMonitor, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnStopMonitor, danger, System.Drawing.Color.White);
            StyleFlatButton(this.btnReadConcentration, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnReadTemperature, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnReadZeroPoint, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnReadFullScale, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnCalibrateZero, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnCalibrateFullScale, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnSendCustom, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnTestLRC, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnApplyFilterParams, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnResetFilters, danger, System.Drawing.Color.White);
            StyleFlatButton(this.btnReadFilterParams, success, System.Drawing.Color.White);
            StyleFlatButton(this.btnWriteFilterParams, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnAutoScale, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.btnZoomIn, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.btnToggleTemperature, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.btnSetRange, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.btnShowStatistics, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.btnHighlightPoints, bgCard, System.Drawing.Color.FromArgb(28, 40, 51), border);
            StyleFlatButton(this.button1, success, System.Drawing.Color.White);
            StyleFlatButton(this.button2, success, System.Drawing.Color.White);
            StyleFlatButton(this.button3, success, System.Drawing.Color.White);
            StyleFlatButton(this.button4, success, System.Drawing.Color.White);

            StyleFlatButton(this.btnScanDevice, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnClearAvgLines, System.Drawing.Color.FromArgb(160, 70, 65), System.Drawing.Color.White);
            StyleFlatButton(this.btnToggleAllAvgLines, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnSetTempRange, accent, System.Drawing.Color.White);

            StyleFlatButton(this.btnClearCharts, System.Drawing.Color.FromArgb(160, 70, 65), System.Drawing.Color.White);
            StyleFlatButton(this.btnClearLog, System.Drawing.Color.FromArgb(160, 70, 65), System.Drawing.Color.White);
            StyleFlatButton(this.btnSaveData, accent, System.Drawing.Color.White);
            StyleFlatButton(this.btnExportChart, accent, System.Drawing.Color.White);

            this.lblStatus.Font = new System.Drawing.Font("Microsoft YaHei UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.lblStatus.ForeColor = danger;
            this.lblStatus.Text = "○ 未连接";
            StyleReadout(this.txtConcentration, fontReadout, accent);
            StyleReadout(this.txtTemperature, fontReadout, accent);
            StyleReadout(this.txtConcentration1, fontReadout, accent);
            StyleReadout(this.txtTemperature1, fontReadout, accent);

            this.txtLog.Font = fontMono;
            this.txtLog.BackColor = System.Drawing.Color.FromArgb(250, 251, 252);
            this.txtCustomMessage.Font = fontMono;
            this.txtResponse.Font = fontMono;
            this.txtTestMessage.Font = fontMono;
            this.txtFullMessage.Font = fontMono;
            this.txtLRCResult.Font = fontMono;

            StyleDataGrid(this.dataGridView1, accent, fontUi, fontTitle);
            StyleDataGrid(this.dgvFilterData, accent, fontUi, fontTitle);

            this.chartConcentration.BackColor = System.Drawing.Color.FromArgb(252, 253, 254);
            this.chartConcentration.BorderlineColor = border;
            this.chartConcentration.BorderlineDashStyle = System.Windows.Forms.DataVisualization.Charting.ChartDashStyle.Solid;
            this.chartConcentration.BorderlineWidth = 1;
            this.chartFilterResults.BackColor = System.Drawing.Color.FromArgb(252, 253, 254);
            this.chartFilterResults.BorderlineColor = border;
            this.chartFilterResults.BorderlineDashStyle = System.Windows.Forms.DataVisualization.Charting.ChartDashStyle.Solid;
            this.chartFilterResults.BorderlineWidth = 1;

            UiTheme.StyleChart(this.chartConcentration);
            UiTheme.StyleChart(this.chartFilterResults);
            if (this.multiWorkspace != null)
            {
                UiTheme.StyleChart(this.multiWorkspace.CompareChart);
            }
        }

        private static void StyleGroupBox(System.Windows.Forms.GroupBox box, System.Drawing.Color accent, System.Drawing.Font fontTitle, System.Drawing.Color bg)
        {
            box.ForeColor = accent;
            box.Font = fontTitle;
            box.BackColor = bg;
            // 保持较小内边距，避免子控件被裁切
            box.Padding = new System.Windows.Forms.Padding(6, 4, 6, 6);
        }

        private static void StyleFlatButton(System.Windows.Forms.Button btn, System.Drawing.Color back, System.Drawing.Color fore)
        {
            StyleFlatButton(btn, back, fore, System.Drawing.Color.Transparent);
        }

        private static void StyleFlatButton(System.Windows.Forms.Button btn, System.Drawing.Color back, System.Drawing.Color fore, System.Drawing.Color border)
        {
            btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btn.BackColor = back;
            btn.ForeColor = fore;
            btn.Cursor = System.Windows.Forms.Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            if (border.A == 0)
            {
                btn.FlatAppearance.BorderSize = 0;
            }
            else
            {
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = border;
            }
        }

        private static void StyleReadout(System.Windows.Forms.TextBox tb, System.Drawing.Font font, System.Drawing.Color fore)
        {
            tb.Font = font;
            tb.ForeColor = fore;
            tb.BackColor = System.Drawing.Color.FromArgb(245, 250, 252);
            tb.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            tb.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        }

        private void StyleDataGrid(System.Windows.Forms.DataGridView grid, System.Drawing.Color accent, System.Drawing.Font fontUi, System.Drawing.Font fontTitle)
        {
            grid.BackgroundColor = System.Drawing.Color.White;
            grid.BorderStyle = System.Windows.Forms.BorderStyle.None;
            grid.GridColor = UiTheme.GridLine;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.BgPanel;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.TextMuted;
            grid.ColumnHeadersDefaultCellStyle.Font = UiTheme.FontUi;
            grid.ColumnHeadersDefaultCellStyle.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersHeight = 32;
            grid.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            grid.DefaultCellStyle.Font = fontUi;
            grid.DefaultCellStyle.ForeColor = UiTheme.TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor = System.Drawing.Color.FromArgb(225, 242, 248);
            grid.DefaultCellStyle.SelectionForeColor = UiTheme.TextPrimary;
            grid.AlternatingRowsDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(248, 251, 253);
            grid.RowTemplate.Height = 30;
        }

        private void TabControl1_DrawItem(object sender, System.Windows.Forms.DrawItemEventArgs e)
        {
            System.Windows.Forms.TabControl tab = (System.Windows.Forms.TabControl)sender;
            System.Drawing.Graphics g = e.Graphics;
            System.Drawing.Rectangle rect = tab.GetTabRect(e.Index);
            bool selected = (e.State & System.Windows.Forms.DrawItemState.Selected) == System.Windows.Forms.DrawItemState.Selected;

            using (System.Drawing.SolidBrush bg = new System.Drawing.SolidBrush(selected ? UiTheme.BgCard : UiTheme.BgApp))
            {
                g.FillRectangle(bg, rect);
            }
            if (selected)
            {
                using (System.Drawing.Pen pen = new System.Drawing.Pen(UiTheme.Accent, 2))
                {
                    g.DrawLine(pen, rect.Left, rect.Bottom - 2, rect.Right, rect.Bottom - 2);
                }
            }
            System.Drawing.Color textColor = selected ? UiTheme.Accent : UiTheme.TextMuted;
            System.Windows.Forms.TextRenderer.DrawText(g, tab.TabPages[e.Index].Text, UiTheme.FontUi, rect, textColor,
                System.Windows.Forms.TextFormatFlags.HorizontalCenter | System.Windows.Forms.TextFormatFlags.VerticalCenter);
        }

        #endregion

        #region ==================== 界面布局（自适应屏幕） ====================

        private bool _layoutBusy;
        private bool _adaptiveResizeWired;
        private bool _windowSizedToScreen;
        private bool _chartSplitUserMoved;

        /// <summary>
        /// 按当前屏幕与客户区重排。改布局比例优先改这里。
        /// </summary>
        private void ApplyControlLayout()
        {
            EnsureExtraControls();
            ApplyWindowToScreen();
            this.MinimumSize = new System.Drawing.Size(1024, 640);
            RelayoutAllPages();
            WireAdaptiveResize();
        }

        private void WireAdaptiveResize()
        {
            if (this._adaptiveResizeWired)
            {
                return;
            }

            this._adaptiveResizeWired = true;
            this.Resize += new System.EventHandler(this.MainForm_AdaptiveResize);
            this.tabPage1.SizeChanged += new System.EventHandler(this.MainForm_AdaptiveResize);
            this.tabPage2.SizeChanged += new System.EventHandler(this.MainForm_AdaptiveResize);
            this.tabPage4.SizeChanged += new System.EventHandler(this.MainForm_AdaptiveResize);
            this.tabPage6.SizeChanged += new System.EventHandler(this.MainForm_AdaptiveResize);
            this.Shown += new System.EventHandler(this.MainForm_ShownEnsureMultiTab);
        }

        private void MainForm_ShownEnsureMultiTab(object sender, System.EventArgs e)
        {
            EnsureMultiSensorTab();
            LayoutMultiPage();
        }

        private void MainForm_AdaptiveResize(object sender, System.EventArgs e)
        {
            if (this._layoutBusy)
            {
                return;
            }

            if (this.WindowState == System.Windows.Forms.FormWindowState.Minimized)
            {
                return;
            }

            this._layoutBusy = true;
            try
            {
                RelayoutAllPages();
            }
            finally
            {
                this._layoutBusy = false;
            }
        }

        private void RelayoutAllPages()
        {
            LayoutCommPage();
            LayoutMultiPage();
            LayoutChartPage();
            LayoutDebugPage();
            LayoutFilterPage();
            LayoutToolbar();
        }

        /// <summary>
        /// 按显示器工作区初始化窗口大小并居中。
        /// </summary>
        private void ApplyWindowToScreen()
        {
            if (this._windowSizedToScreen)
            {
                return;
            }

            this._windowSizedToScreen = true;
            System.Drawing.Rectangle wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
            try
            {
                wa = System.Windows.Forms.Screen.FromControl(this).WorkingArea;
            }
            catch
            {
                // 设计期/未句柄时退回主屏
            }

            int frameW = this.Width - this.ClientSize.Width;
            int frameH = this.Height - this.ClientSize.Height;
            int targetOuterW = (int)(wa.Width * 0.92);
            int targetOuterH = (int)(wa.Height * 0.90);
            targetOuterW = ClampInt(targetOuterW, 1024 + frameW, wa.Width);
            targetOuterH = ClampInt(targetOuterH, 640 + frameH, wa.Height);

            // 小屏/笔记本直接最大化，大屏按比例窗口居中
            if (wa.Width <= 1440 || wa.Height <= 900)
            {
                this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            }
            else
            {
                this.WindowState = System.Windows.Forms.FormWindowState.Normal;
                this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
                int left = wa.Left + (wa.Width - targetOuterW) / 2;
                int top = wa.Top + (wa.Height - targetOuterH) / 2;
                this.Bounds = new System.Drawing.Rectangle(left, top, targetOuterW, targetOuterH);
            }
        }

        /// <summary>
        /// 原动态控件：在设计文件中创建，方便排布与预览。
        /// </summary>
        private void EnsureExtraControls()
        {
            if (this.btnScanDevice == null)
            {
            this.btnScanDevice = new System.Windows.Forms.Button();
            this.btnScanDevice.Name = "btnScanDevice";
            this.btnScanDevice.Text = "扫描地址";
            this.btnScanDevice.Size = new System.Drawing.Size(120, 34);
            this.btnScanDevice.Click += new System.EventHandler(this.btnScanDevice_Click);
            this.groupBox1.Controls.Add(this.btnScanDevice);

            this.btnClearAvgLines = new System.Windows.Forms.Button();
            this.btnClearAvgLines.Name = "btnClearAvgLines";
            this.btnClearAvgLines.Text = "清除均值线";
            this.btnClearAvgLines.Size = new System.Drawing.Size(100, 34);
            this.btnClearAvgLines.Click += new System.EventHandler(this.btnClearAllAvgLines_Click);
            this.panel1.Controls.Add(this.btnClearAvgLines);

            this.btnToggleAllAvgLines = new System.Windows.Forms.Button();
            this.btnToggleAllAvgLines.Name = "btnToggleAllAvgLines";
            this.btnToggleAllAvgLines.Text = "隐藏均值线";
            this.btnToggleAllAvgLines.Size = new System.Drawing.Size(100, 34);
            this.btnToggleAllAvgLines.Click += new System.EventHandler(this.BtnToggleAllAvgLines_Click);
            this.panel1.Controls.Add(this.btnToggleAllAvgLines);

            this.lblTempAxisMin = new System.Windows.Forms.Label();
            this.lblTempAxisMin.Name = "lblTempAxisMin";
            this.lblTempAxisMin.Text = "温轴最小";
            this.lblTempAxisMin.AutoSize = true;
            this.lblTempAxisMin.ForeColor = System.Drawing.Color.White;
            this.panel1.Controls.Add(this.lblTempAxisMin);

            this.numTempAxisMin = new System.Windows.Forms.NumericUpDown();
            this.numTempAxisMin.Name = "numTempAxisMin";
            this.numTempAxisMin.DecimalPlaces = 1;
            this.numTempAxisMin.Minimum = new decimal(new int[] { 50, 0, 0, -2147483648 });
            this.numTempAxisMin.Maximum = new decimal(new int[] { 200, 0, 0, 0 });
            this.numTempAxisMin.Value = new decimal(new int[] { 20, 0, 0, 0 });
            this.numTempAxisMin.Size = new System.Drawing.Size(72, 26);
            this.panel1.Controls.Add(this.numTempAxisMin);

            this.lblTempAxisMax = new System.Windows.Forms.Label();
            this.lblTempAxisMax.Name = "lblTempAxisMax";
            this.lblTempAxisMax.Text = "温轴最大";
            this.lblTempAxisMax.AutoSize = true;
            this.lblTempAxisMax.ForeColor = System.Drawing.Color.White;
            this.panel1.Controls.Add(this.lblTempAxisMax);

            this.numTempAxisMax = new System.Windows.Forms.NumericUpDown();
            this.numTempAxisMax.Name = "numTempAxisMax";
            this.numTempAxisMax.DecimalPlaces = 1;
            this.numTempAxisMax.Minimum = new decimal(new int[] { 50, 0, 0, -2147483648 });
            this.numTempAxisMax.Maximum = new decimal(new int[] { 200, 0, 0, 0 });
            this.numTempAxisMax.Value = new decimal(new int[] { 40, 0, 0, 0 });
            this.numTempAxisMax.Size = new System.Drawing.Size(72, 26);
            this.panel1.Controls.Add(this.numTempAxisMax);

            this.btnSetTempRange = new System.Windows.Forms.Button();
            this.btnSetTempRange.Name = "btnSetTempRange";
            this.btnSetTempRange.Text = "设温轴";
            this.btnSetTempRange.Size = new System.Drawing.Size(72, 34);
            this.btnSetTempRange.Click += new System.EventHandler(this.BtnSetTempRange_Click);
            this.panel1.Controls.Add(this.btnSetTempRange);

            this.chkEnableTempCorrection = new System.Windows.Forms.CheckBox();
            this.chkEnableTempCorrection.Name = "chkEnableTempCorrection";
            this.chkEnableTempCorrection.Text = "启用温度修正";
            this.chkEnableTempCorrection.AutoSize = true;
            this.chkEnableTempCorrection.CheckedChanged += new System.EventHandler(this.chkEnableTempCorrection_CheckedChanged);

            this.lblRefTemp = new System.Windows.Forms.Label();
            this.lblRefTemp.Name = "lblRefTemp";
            this.lblRefTemp.Text = "参考温度(°C)";
            this.lblRefTemp.AutoSize = true;

            this.numRefTemp = new System.Windows.Forms.NumericUpDown();
            this.numRefTemp.Name = "numRefTemp";
            this.numRefTemp.DecimalPlaces = 1;
            this.numRefTemp.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this.numRefTemp.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
            this.numRefTemp.Value = new decimal(new int[] { 25, 0, 0, 0 });
            this.numRefTemp.Size = new System.Drawing.Size(90, 26);
            this.numRefTemp.ValueChanged += new System.EventHandler(this.numRefTemp_ValueChanged);

            this.lblTempCoeff = new System.Windows.Forms.Label();
            this.lblTempCoeff.Name = "lblTempCoeff";
            this.lblTempCoeff.Text = "系数(PPM/°C)";
            this.lblTempCoeff.AutoSize = true;

            this.numTempCoeff = new System.Windows.Forms.NumericUpDown();
            this.numTempCoeff.Name = "numTempCoeff";
            this.numTempCoeff.DecimalPlaces = 2;
            this.numTempCoeff.Minimum = new decimal(new int[] { 10, 0, 0, -2147483648 });
            this.numTempCoeff.Maximum = new decimal(new int[] { 10, 0, 0, 0 });
            this.numTempCoeff.Increment = new decimal(new int[] { 1, 0, 0, 131072 });
            this.numTempCoeff.Value = new decimal(new int[] { 30, 0, 0, -2147418112 });
            this.numTempCoeff.Size = new System.Drawing.Size(90, 26);
            this.numTempCoeff.ValueChanged += new System.EventHandler(this.numTempCoeff_ValueChanged);

            this.multiSensorPanel = new ModbusASCIIClient.Controls.MultiSensorPanel();
            this.multiSensorPanel.Name = "multiSensorPanel";
            this.tabPage1.Controls.Add(this.multiSensorPanel);
            } // end btnScanDevice == null

            EnsureMultiSensorTab();
        }

        private void EnsureMultiSensorTab()
        {
            if (this.tabPageMulti == null)
            {
                this.tabPageMulti = new System.Windows.Forms.TabPage();
                this.tabPageMulti.Name = "tabPageMulti";
                this.tabPageMulti.Text = "多传感器";
                this.tabPageMulti.UseVisualStyleBackColor = true;
                this.tabPageMulti.BackColor = System.Drawing.Color.FromArgb(236, 241, 245);
            }

            if (this.multiWorkspace == null)
            {
                this.multiWorkspace = new ModbusASCIIClient.Controls.MultiSensorWorkspace();
                this.multiWorkspace.Name = "multiWorkspace";
                this.multiWorkspace.Dock = System.Windows.Forms.DockStyle.Fill;
            }

            if (!this.tabPageMulti.Controls.Contains(this.multiWorkspace))
            {
                this.tabPageMulti.SuspendLayout();
                this.multiWorkspace.Dock = System.Windows.Forms.DockStyle.None;
                this.tabPageMulti.Controls.Add(this.multiWorkspace);
                this.multiWorkspace.Dock = System.Windows.Forms.DockStyle.Fill;
                this.tabPageMulti.ResumeLayout(false);
            }

            // Parent 在 TabControl 上但不在 TabPages → 页签空白（Visible=false）
            if (!this.tabControl1.TabPages.Contains(this.tabPageMulti))
            {
                if (this.tabPageMulti.Parent != null)
                {
                    this.tabPageMulti.Parent.Controls.Remove(this.tabPageMulti);
                }
                try
                {
                    this.tabControl1.TabPages.Add(this.tabPageMulti);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Add tabPageMulti failed: " + ex.Message);
                }
            }

            // 二次校验
            if (!this.tabControl1.TabPages.Contains(this.tabPageMulti))
            {
                if (this.tabPageMulti.Parent != null)
                {
                    this.tabPageMulti.Parent.Controls.Remove(this.tabPageMulti);
                }
                try
                {
                    this.tabControl1.TabPages.Add(this.tabPageMulti);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Add tabPageMulti (retry) failed: " + ex.Message);
                }
            }

            // 固定放在「通信设置」之后
            if (this.tabControl1.TabPages.Contains(this.tabPageMulti))
            {
                int desired = this.tabControl1.TabPages.IndexOf(this.tabPage1) + 1;
                if (desired < 0)
                {
                    desired = 0;
                }
                if (desired >= this.tabControl1.TabPages.Count)
                {
                    desired = this.tabControl1.TabPages.Count - 1;
                }
                try
                {
                    this.tabControl1.Controls.SetChildIndex(this.tabPageMulti, desired);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("SetChildIndex failed: " + ex.Message);
                }
            }
        }

        private void LayoutMultiPage()
        {
            EnsureMultiSensorTab();
            if (this.tabPageMulti == null || this.multiWorkspace == null)
            {
                return;
            }
            this.tabPageMulti.SuspendLayout();
            this.tabPageMulti.Padding = new System.Windows.Forms.Padding(4);
            int w = Math.Max(200, this.tabPageMulti.ClientSize.Width - 8);
            int h = Math.Max(200, this.tabPageMulti.ClientSize.Height - 8);
            this.multiWorkspace.Dock = System.Windows.Forms.DockStyle.None;
            this.multiWorkspace.SetBounds(4, 4, w, h);
            this.multiWorkspace.Dock = System.Windows.Forms.DockStyle.Fill;
            this.multiWorkspace.Visible = true;
            this.tabPageMulti.ResumeLayout(true);
        }

        private void LayoutCommPage()
        {
            this.tabPage1.AutoScroll = true;
            this.tabPage1.Padding = new System.Windows.Forms.Padding(8);

            int pad = 8;
            int gap = 10;
            int pageW = Math.Max(this.tabPage1.ClientSize.Width, 640);
            int pageH = Math.Max(this.tabPage1.ClientSize.Height, 480);
            bool narrow = pageW < 1080;

            int leftW = narrow ? (pageW - pad * 2) : ClampInt((int)(pageW * 0.32), 340, 460);
            int rightW = narrow ? (pageW - pad * 2) : Math.Max(360, pageW - leftW - gap - pad * 2);
            int leftX = pad;
            int rightX = narrow ? pad : (leftX + leftW + gap);

            int serialH = 220;
            int statusH = 72;
            int monH = 80;
            int calibH = 138;
            int readoutH = narrow ? 150 : 110;
            int entryH = 130;

            int y = pad;
            PlaceBox(this.groupBox1, leftX, y, leftW, serialH);
            y += serialH + gap;
            PlaceBox(this.groupBox2, leftX, y, leftW, statusH);
            y += statusH + gap;
            PlaceBox(this.groupBox4, leftX, y, leftW, monH);
            y += monH + gap;
            PlaceBox(this.groupBox7, leftX, y, leftW, calibH);
            y += calibH + gap;
            PlaceBox(this.groupBox8, leftX, y, leftW, calibH);
            int leftBottom = y + calibH;

            if (narrow)
            {
                y = leftBottom + gap;
                PlaceBox(this.groupBox3, rightX, y, rightW, readoutH);
                y += readoutH + gap;
                PlaceBox(this.multiSensorPanel, rightX, y, rightW, entryH);
                this.tabPage1.AutoScrollMinSize = new System.Drawing.Size(pageW, y + entryH + pad);
            }
            else
            {
                PlaceBox(this.groupBox3, rightX, pad, rightW, readoutH);
                int entryY = pad + readoutH + gap;
                PlaceBox(this.multiSensorPanel, rightX, entryY, rightW, entryH);
                this.tabPage1.AutoScrollMinSize = new System.Drawing.Size(leftW + rightW + pad * 2 + gap, Math.Max(leftBottom, entryY + entryH) + pad);
            }

            this.multiSensorPanel.Anchor = System.Windows.Forms.AnchorStyles.Top
                | System.Windows.Forms.AnchorStyles.Left
                | System.Windows.Forms.AnchorStyles.Right;

            LayoutSerialBox(leftW);
            LayoutReadoutBox(rightW);
            LayoutStatusMonitorBoxes(leftW);
            LayoutCalibBoxes(leftW);
        }

        private void LayoutSerialBox(int boxW)
        {
            int rightCol = Math.Max(230, boxW - 150);
            int comboW = Math.Min(140, rightCol - 110);

            this.label1.Location = new System.Drawing.Point(16, 28);
            this.cmbPort.Location = new System.Drawing.Point(100, 24);
            this.cmbPort.Size = new System.Drawing.Size(comboW, 26);

            this.label2.Location = new System.Drawing.Point(16, 62);
            this.cmbBaudRate.Location = new System.Drawing.Point(100, 58);
            this.cmbBaudRate.Size = new System.Drawing.Size(comboW, 26);

            this.label3.Location = new System.Drawing.Point(16, 96);
            this.cmbParity.Location = new System.Drawing.Point(100, 92);
            this.cmbParity.Size = new System.Drawing.Size(comboW, 26);

            this.label4.Location = new System.Drawing.Point(16, 130);
            this.cmbDataBits.Location = new System.Drawing.Point(100, 126);
            this.cmbDataBits.Size = new System.Drawing.Size(comboW, 26);

            this.label5.Location = new System.Drawing.Point(16, 164);
            this.cmbStopBits.Location = new System.Drawing.Point(100, 160);
            this.cmbStopBits.Size = new System.Drawing.Size(comboW, 26);

            this.label6.Location = new System.Drawing.Point(rightCol, 28);
            this.numSlaveId.Location = new System.Drawing.Point(rightCol, 50);
            this.numSlaveId.Size = new System.Drawing.Size(120, 26);

            this.btnRefreshPorts.Location = new System.Drawing.Point(rightCol, 88);
            this.btnRefreshPorts.Size = new System.Drawing.Size(120, 34);
            this.btnRefreshPorts.Text = "刷新串口";

            this.btnConnect.Location = new System.Drawing.Point(rightCol, 128);
            this.btnConnect.Size = new System.Drawing.Size(120, 34);

            this.btnScanDevice.Location = new System.Drawing.Point(rightCol, 168);
            this.btnScanDevice.Size = new System.Drawing.Size(120, 34);
        }

        private void LayoutReadoutBox(int boxW)
        {
            this.label8.Text = "浓度";
            this.label9.Text = "温度";
            this.btnReadConcentration.Text = "读取";
            this.btnReadTemperature.Text = "读取";

            if (boxW >= 560)
            {
                int half = boxW / 2;
                this.label8.Location = new System.Drawing.Point(20, 40);
                this.txtConcentration.Location = new System.Drawing.Point(70, 32);
                this.txtConcentration.Size = new System.Drawing.Size(Math.Min(220, half - 180), 36);
                this.btnReadConcentration.Location = new System.Drawing.Point(70 + this.txtConcentration.Width + 10, 32);
                this.btnReadConcentration.Size = new System.Drawing.Size(72, 36);

                this.label9.Location = new System.Drawing.Point(half + 10, 40);
                this.txtTemperature.Location = new System.Drawing.Point(half + 60, 32);
                this.txtTemperature.Size = new System.Drawing.Size(Math.Min(220, half - 180), 36);
                this.btnReadTemperature.Location = new System.Drawing.Point(half + 60 + this.txtTemperature.Width + 10, 32);
                this.btnReadTemperature.Size = new System.Drawing.Size(72, 36);
            }
            else
            {
                this.label8.Location = new System.Drawing.Point(16, 32);
                this.txtConcentration.Location = new System.Drawing.Point(70, 26);
                this.txtConcentration.Size = new System.Drawing.Size(Math.Max(140, boxW - 180), 32);
                this.btnReadConcentration.Location = new System.Drawing.Point(boxW - 90, 26);
                this.btnReadConcentration.Size = new System.Drawing.Size(72, 32);

                this.label9.Location = new System.Drawing.Point(16, 84);
                this.txtTemperature.Location = new System.Drawing.Point(70, 78);
                this.txtTemperature.Size = new System.Drawing.Size(Math.Max(140, boxW - 180), 32);
                this.btnReadTemperature.Location = new System.Drawing.Point(boxW - 90, 78);
                this.btnReadTemperature.Size = new System.Drawing.Size(72, 32);
            }
        }

        private void LayoutStatusMonitorBoxes(int boxW)
        {
            this.label7.Location = new System.Drawing.Point(16, 30);
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(110, 28);

            this.label12.Location = new System.Drawing.Point(12, 32);
            this.numMonitorInterval.Location = new System.Drawing.Point(100, 28);
            this.numMonitorInterval.Size = new System.Drawing.Size(64, 26);
            int btnW = Math.Min(96, Math.Max(72, (boxW - 200) / 2));
            this.btnStartMonitor.Location = new System.Drawing.Point(180, 24);
            this.btnStartMonitor.Size = new System.Drawing.Size(btnW, 34);
            this.btnStartMonitor.Text = "开始";
            this.btnStopMonitor.Location = new System.Drawing.Point(180 + btnW + 8, 24);
            this.btnStopMonitor.Size = new System.Drawing.Size(btnW, 34);
            this.btnStopMonitor.Text = "停止";
        }

        private void LayoutCalibBoxes(int boxW)
        {
            int fieldW = Math.Max(120, (boxW - 48) / 2);
            int btnW = Math.Max(100, (boxW - 40) / 2);

            this.label10.Location = new System.Drawing.Point(12, 24);
            this.txtZeroPointHex.Location = new System.Drawing.Point(12, 46);
            this.txtZeroPointHex.Size = new System.Drawing.Size(fieldW, 28);
            this.label11.Location = new System.Drawing.Point(20 + fieldW, 24);
            this.txtZeroPointDec.Location = new System.Drawing.Point(20 + fieldW, 46);
            this.txtZeroPointDec.Size = new System.Drawing.Size(fieldW, 28);
            this.btnReadZeroPoint.Location = new System.Drawing.Point(12, 88);
            this.btnReadZeroPoint.Size = new System.Drawing.Size(btnW, 34);
            this.btnCalibrateZero.Location = new System.Drawing.Point(20 + btnW, 88);
            this.btnCalibrateZero.Size = new System.Drawing.Size(btnW, 34);

            this.label19.Location = new System.Drawing.Point(12, 24);
            this.txtFullScaleHex.Location = new System.Drawing.Point(12, 46);
            this.txtFullScaleHex.Size = new System.Drawing.Size(fieldW, 28);
            this.label18.Location = new System.Drawing.Point(20 + fieldW, 24);
            this.txtFullScaleDec.Location = new System.Drawing.Point(20 + fieldW, 46);
            this.txtFullScaleDec.Size = new System.Drawing.Size(fieldW, 28);
            this.label17.Location = new System.Drawing.Point(12, 84);
            this.label17.Text = "气体浓度";
            this.numGasConcentration.Location = new System.Drawing.Point(90, 80);
            this.numGasConcentration.Size = new System.Drawing.Size(64, 26);
            int fsBtnW = Math.Max(90, (boxW - 180) / 2);
            this.btnReadFullScale.Location = new System.Drawing.Point(170, 88);
            this.btnReadFullScale.Size = new System.Drawing.Size(fsBtnW, 34);
            this.btnCalibrateFullScale.Location = new System.Drawing.Point(178 + fsBtnW, 88);
            this.btnCalibrateFullScale.Size = new System.Drawing.Size(fsBtnW, 34);
        }

        private void LayoutChartPage()
        {
            EnsureChartSplitHost();

            this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel2.Height = this.ClientSize.Width < 1200 ? 96 : 78;
            this.panel2.AutoScroll = true;
            this.panel2.BringToFront();

            // 分割条：左图右栏，可拖动调节图表宽度；默认图表占最大（侧栏最小）
            int pageW = Math.Max(this.tabPage2.ClientSize.Width, 400);
            int sidePrefer = ClampInt((int)(pageW * 0.22), 180, 280);
            if (!this._chartSplitUserMoved)
            {
                sidePrefer = 25;
            }
            ApplyChartSplitterDistance(sidePrefer);

            int sideW = 0;
            if (this.splitChart != null && this.splitChart.Panel2.ClientSize.Width > 40)
            {
                sideW = this.splitChart.Panel2.ClientSize.Width;
            }
            if (sideW < 40)
            {
                sideW = sidePrefer;
            }

            int inner = Math.Max(160, sideW - 24);
            HostInSide(this.label32, 8, 8, 80, 20);
            HostInSide(this.txtConcentration1, 8, 28, inner, 30);
            HostInSide(this.label33, 8, 64, 100, 20);
            HostInSide(this.textBox1, 8, 84, inner, 30);
            HostInSide(this.label31, 8, 120, 80, 20);
            HostInSide(this.txtTemperature1, 8, 140, inner, 30);

            HostInSide(this.chkEnableTempCorrection, 8, 182, Math.Min(180, inner), 22);
            HostInSide(this.lblRefTemp, 8, 208, 110, 18);
            HostInSide(this.numRefTemp, 8, 228, 90, 26);
            HostInSide(this.lblTempCoeff, 120, 208, 120, 18);
            HostInSide(this.numTempCoeff, 120, 228, 90, 26);

            int boxInner = Math.Max(180, sideW - 16);
            this.groupBox13.AutoSize = false;
            this.groupBox12.AutoSize = false;
            HostInSide(this.groupBox13, 4, 268, boxInner, 300);
            HostInSide(this.groupBox12, 4, 576, boxInner, 200);

            LayoutCustomRegBox(boxInner);
            LayoutSideFilterBox(boxInner);
            LayoutChartToolbar();
        }

        /// <summary>
        /// 图表页：底部工具条 + 可拖动分割（左图表 / 右侧栏）。
        /// </summary>
        private void EnsureChartSplitHost()
        {
            if (this.pnlChartSide == null)
            {
                this.pnlChartSide = new System.Windows.Forms.Panel();
                this.pnlChartSide.Name = "pnlChartSide";
            }

            this.pnlChartSide.AutoScroll = true;
            this.pnlChartSide.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.pnlChartSide.Padding = new System.Windows.Forms.Padding(6);

            if (this.splitChart == null)
            {
                this.splitChart = new System.Windows.Forms.SplitContainer();
                this.splitChart.Name = "splitChart";
                this.splitChart.Orientation = System.Windows.Forms.Orientation.Vertical;
                this.splitChart.Dock = System.Windows.Forms.DockStyle.None;
                this.splitChart.SplitterWidth = 6;
                this.splitChart.Panel1MinSize = 25;
                this.splitChart.Panel2MinSize = 25;
                this.splitChart.BackColor = System.Drawing.Color.FromArgb(210, 220, 228);
                this.splitChart.SplitterMoved += new System.Windows.Forms.SplitterEventHandler(this.splitChart_SplitterMoved);
            }

            this.tabPage2.SuspendLayout();
            this.splitChart.SuspendLayout();
            try
            {
                // 先全部取消 Dock，避免 TabPage 在 Add 时走 LayoutDockedControls 崩溃
                this.chartConcentration.Dock = System.Windows.Forms.DockStyle.None;
                this.panel2.Dock = System.Windows.Forms.DockStyle.None;
                this.splitChart.Dock = System.Windows.Forms.DockStyle.None;
                this.pnlChartSide.Dock = System.Windows.Forms.DockStyle.None;

                if (this.chartConcentration.Parent != this.splitChart.Panel1)
                {
                    if (this.chartConcentration.Parent != null)
                    {
                        this.chartConcentration.Parent.Controls.Remove(this.chartConcentration);
                    }
                    this.splitChart.Panel1.Controls.Add(this.chartConcentration);
                }

                if (this.pnlChartSide.Parent != this.splitChart.Panel2)
                {
                    if (this.pnlChartSide.Parent != null)
                    {
                        this.pnlChartSide.Parent.Controls.Remove(this.pnlChartSide);
                    }
                    this.splitChart.Panel2.Controls.Add(this.pnlChartSide);
                }

                this.chartConcentration.Dock = System.Windows.Forms.DockStyle.Fill;
                this.pnlChartSide.Dock = System.Windows.Forms.DockStyle.Fill;

                // 清理仍挂在 TabPage 上的侧栏控件
                System.Windows.Forms.Control[] stray = new System.Windows.Forms.Control[]
                {
                    this.groupBox12, this.groupBox13,
                    this.label31, this.label32, this.label33,
                    this.txtConcentration1, this.txtTemperature1, this.textBox1,
                    this.chkEnableTempCorrection, this.lblRefTemp, this.numRefTemp,
                    this.lblTempCoeff, this.numTempCoeff
                };
                for (int i = 0; i < stray.Length; i++)
                {
                    if (stray[i] != null && stray[i].Parent == this.tabPage2)
                    {
                        this.tabPage2.Controls.Remove(stray[i]);
                    }
                }

                if (this.splitChart.Parent != this.tabPage2)
                {
                    if (this.splitChart.Parent != null)
                    {
                        this.splitChart.Parent.Controls.Remove(this.splitChart);
                    }
                    this.tabPage2.Controls.Add(this.splitChart);
                }

                if (this.panel2.Parent != this.tabPage2)
                {
                    if (this.panel2.Parent != null)
                    {
                        this.panel2.Parent.Controls.Remove(this.panel2);
                    }
                    this.tabPage2.Controls.Add(this.panel2);
                }

                // 先挂载完成，再设置 Dock（Bottom 后 Fill）
                this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
                this.splitChart.Dock = System.Windows.Forms.DockStyle.Fill;
                SafeSetChildIndex(this.tabPage2, this.splitChart, 0);
                SafeSetChildIndex(this.tabPage2, this.panel2, this.tabPage2.Controls.Count - 1);
            }
            finally
            {
                this.splitChart.ResumeLayout(false);
                this.tabPage2.ResumeLayout(true);
            }
        }

        private static void SafeSetChildIndex(System.Windows.Forms.Control parent, System.Windows.Forms.Control child, int index)
        {
            if (parent == null || child == null)
            {
                return;
            }
            if (!parent.Controls.Contains(child))
            {
                return;
            }
            int max = parent.Controls.Count - 1;
            if (max < 0)
            {
                return;
            }
            if (index < 0)
            {
                index = 0;
            }
            if (index > max)
            {
                index = max;
            }
            parent.Controls.SetChildIndex(child, index);
        }

        private void splitChart_SplitterMoved(object sender, System.Windows.Forms.SplitterEventArgs e)
        {
            this._chartSplitUserMoved = true;
            if (this._layoutBusy)
            {
                return;
            }

            int sideW = Math.Max(200, this.splitChart.Panel2.ClientSize.Width);
            int boxInner = Math.Max(180, sideW - 16);
            int inner = Math.Max(160, sideW - 24);
            HostInSide(this.txtConcentration1, 8, 28, inner, 30);
            HostInSide(this.textBox1, 8, 84, inner, 30);
            HostInSide(this.txtTemperature1, 8, 140, inner, 30);
            HostInSide(this.groupBox13, 4, 268, boxInner, 300);
            HostInSide(this.groupBox12, 4, 576, boxInner, 200);
            LayoutCustomRegBox(boxInner);
            LayoutSideFilterBox(boxInner);
        }

        /// <summary>
        /// 安全设置分割距离，避免 Panel 尚未布局完成时越界抛异常。
        /// </summary>
        private void ApplyChartSplitterDistance(int sidePrefer)
        {
            if (this.splitChart == null || this._chartSplitUserMoved)
            {
                return;
            }

            int width = this.splitChart.Width;
            if (width < 80)
            {
                return;
            }

            int splitter = Math.Max(1, this.splitChart.SplitterWidth);
            int min1 = 25;
            int min2 = 25;

            try
            {
                this.splitChart.Panel1MinSize = min1;
                this.splitChart.Panel2MinSize = min2;
            }
            catch (System.InvalidOperationException)
            {
                return;
            }

            int side = ClampInt(sidePrefer, 160, Math.Max(160, width / 2));
            int dist = width - side - splitter;
            int maxDist = width - min2 - splitter;
            int minDist = min1;
            if (maxDist < minDist)
            {
                return;
            }

            if (dist < minDist)
            {
                dist = minDist;
            }
            if (dist > maxDist)
            {
                dist = maxDist;
            }

            try
            {
                if (this.splitChart.SplitterDistance != dist)
                {
                    this.splitChart.SplitterDistance = dist;
                }

                // 尺寸稳定后再提高最小面板限制
                int want1 = Math.Min(160, Math.Max(min1, width / 5));
                int want2 = Math.Min(200, Math.Max(min2, width / 5));
                if (want1 + want2 + splitter < width)
                {
                    this.splitChart.Panel1MinSize = want1;
                    this.splitChart.Panel2MinSize = want2;
                }
            }
            catch (System.InvalidOperationException)
            {
                // 下一帧/下次 Resize 再试
            }
        }

        private void LayoutCustomRegBox(int boxW)
        {
            int[] rowY = new int[] { 42, 108, 174, 240 };
            System.Windows.Forms.TextBox[] addr = new System.Windows.Forms.TextBox[] { this.textBoxA1, this.textBoxA2, this.textBoxA3, this.textBoxA4 };
            System.Windows.Forms.TextBox[] vals = new System.Windows.Forms.TextBox[] { this.textBoxB1, this.textBoxB2, this.textBoxB3, this.textBoxB4 };
            System.Windows.Forms.Button[] btns = new System.Windows.Forms.Button[] { this.button1, this.button2, this.button3, this.button4 };
            System.Windows.Forms.CheckBox[] chks = new System.Windows.Forms.CheckBox[] { this.checkBoxCurve1, this.checkBoxCurve2, this.checkBoxCurve3, this.checkBoxCurve4 };
            System.Windows.Forms.Label[] labs = new System.Windows.Forms.Label[] { this.label34, this.label37, this.label36, this.label35 };

            int cell = Math.Max(54, (boxW - 40) / 4);
            for (int i = 0; i < 4; i++)
            {
                int y = rowY[i];
                labs[i].Location = new System.Drawing.Point(8, y - 18);
                labs[i].Size = new System.Drawing.Size(70, 18);
                addr[i].Location = new System.Drawing.Point(8, y);
                addr[i].Size = new System.Drawing.Size(cell, 28);
                vals[i].Location = new System.Drawing.Point(12 + cell, y);
                vals[i].Size = new System.Drawing.Size(cell, 28);
                btns[i].Location = new System.Drawing.Point(16 + cell * 2, y);
                btns[i].Size = new System.Drawing.Size(Math.Max(44, cell - 8), 28);
                btns[i].Text = "读";
                chks[i].Location = new System.Drawing.Point(20 + cell * 3, y + 4);
                chks[i].Size = new System.Drawing.Size(Math.Max(42, cell), 22);
                chks[i].Text = "曲线";
            }
        }

        private void LayoutSideFilterBox(int boxW)
        {
            int half = Math.Max(80, (boxW - 36) / 2);
            this.lblFilterWindow.Location = new System.Drawing.Point(12, 24);
            this.numFilterWindow.Location = new System.Drawing.Point(12, 46);
            this.numFilterWindow.Size = new System.Drawing.Size(half, 26);
            this.lblFilterCoeff.Location = new System.Drawing.Point(20 + half, 24);
            this.numFilterCoeff.Location = new System.Drawing.Point(20 + half, 46);
            this.numFilterCoeff.Size = new System.Drawing.Size(half, 26);
            int btnW = Math.Max(90, (boxW - 36) / 2);
            this.btnReadFilterParams.Location = new System.Drawing.Point(12, 88);
            this.btnReadFilterParams.Size = new System.Drawing.Size(btnW, 32);
            this.btnWriteFilterParams.Location = new System.Drawing.Point(20 + btnW, 88);
            this.btnWriteFilterParams.Size = new System.Drawing.Size(btnW, 32);
            this.chkSimulateFilter.Location = new System.Drawing.Point(12, 132);
            this.chkSimulateFilter.Size = new System.Drawing.Size(Math.Min(200, boxW - 20), 22);
        }

        private void LayoutChartToolbar()
        {
            int y = 16;
            int h = 32;
            int x = 8;
            int bw = this.panel2.ClientSize.Width < 1000 ? 76 : 88;

            PlaceTool(this.btnAutoScale, ref x, y, bw, h, "自动刻度");
            PlaceTool(this.btnZoomIn, ref x, y, bw, h, "重置缩放");
            PlaceTool(this.btnToggleTemperature, ref x, y, bw + 8, h, "温度曲线");
            PlaceTool(this.btnShowStatistics, ref x, y, 72, h, "统计");
            PlaceTool(this.btnHighlightPoints, ref x, y, bw, h, "高亮异常");

            x += 4;
            this.label20.Location = new System.Drawing.Point(x, 4);
            this.label20.Text = "Y最小";
            this.numYAxisMin.Location = new System.Drawing.Point(x, 24);
            this.numYAxisMin.Size = new System.Drawing.Size(64, 26);
            x += 72;
            this.label21.Location = new System.Drawing.Point(x, 4);
            this.label21.Text = "Y最大";
            this.numYAxisMax.Location = new System.Drawing.Point(x, 24);
            this.numYAxisMax.Size = new System.Drawing.Size(64, 26);
            x += 72;
            PlaceTool(this.btnSetRange, ref x, y, 70, h, "设范围");
            this.label22.Location = new System.Drawing.Point(x, 4);
            this.label22.Text = "类型";
            this.cmbChartType.Location = new System.Drawing.Point(x, 24);
            this.cmbChartType.Size = new System.Drawing.Size(96, 26);
        }

        private void LayoutDebugPage()
        {
            this.tabPage4.AutoScroll = true;
            int pad = 12;
            int pageW = Math.Max(this.tabPage4.ClientSize.Width, 640);
            int pageH = Math.Max(this.tabPage4.ClientSize.Height, 480);
            int boxW = Math.Max(560, pageW - pad * 2);
            int topH = Math.Max(300, (pageH - pad * 3) / 2);
            int botH = Math.Max(260, pageH - topH - pad * 3);

            PlaceBox(this.groupBox5, pad, pad, boxW, topH);
            PlaceBox(this.groupBox6, pad, pad + topH + pad, boxW, botH);
            this.tabPage4.AutoScrollMinSize = new System.Drawing.Size(boxW + pad * 2, pad * 3 + topH + botH);

            // 报文发送页：示例链接放右侧，文本框占左侧，避免重叠
            int innerW = boxW - 40;
            int linkW = 190;
            int inputW = Math.Max(180, innerW - linkW - 24);

            this.txtCustomMessage.Location = new System.Drawing.Point(16, 28);
            this.txtCustomMessage.Size = new System.Drawing.Size(inputW, Math.Max(84, topH / 3));

            int linkX = 16 + inputW + 12;
            int linkY = 30;
            System.Windows.Forms.LinkLabel[] links = new System.Windows.Forms.LinkLabel[]
            {
                this.lnkExampleConcentration, this.lnkExampleTemperature,
                this.lnkExampleZeroPoint, this.lnkExampleCalibration, this.lnkExampleFullScale
            };
            int i;
            for (i = 0; i < links.Length; i++)
            {
                if (links[i] != null)
                {
                    links[i].Location = new System.Drawing.Point(linkX, linkY);
                    links[i].AutoSize = true;
                    linkY += 30;
                }
            }

            this.btnSendCustom.Location = new System.Drawing.Point(16, 28 + this.txtCustomMessage.Height + 10);
            this.btnSendCustom.Size = new System.Drawing.Size(120, 34);
            this.label13.Location = new System.Drawing.Point(16, this.btnSendCustom.Bottom + 10);
            this.txtResponse.Location = new System.Drawing.Point(16, this.label13.Bottom + 6);
            this.txtResponse.Size = new System.Drawing.Size(innerW, Math.Max(70, topH - this.txtResponse.Top - 20));

            // LRC 测试页
            this.label14.Location = new System.Drawing.Point(16, 28);
            this.txtTestMessage.Location = new System.Drawing.Point(16, 52);
            this.txtTestMessage.Size = new System.Drawing.Size(Math.Max(200, innerW - 180), 28);
            this.btnTestLRC.Location = new System.Drawing.Point(24 + this.txtTestMessage.Width, 48);
            this.btnTestLRC.Size = new System.Drawing.Size(150, 34);
            this.label15.Location = new System.Drawing.Point(16, 96);
            this.txtLRCResult.Location = new System.Drawing.Point(16, 120);
            this.txtLRCResult.Size = new System.Drawing.Size(innerW, 28);
            this.label16.Location = new System.Drawing.Point(16, 160);
            this.txtFullMessage.Location = new System.Drawing.Point(16, 184);
            this.txtFullMessage.Size = new System.Drawing.Size(innerW, Math.Max(80, botH - 210));
        }

        private void LayoutToolbar()
        {
            this.panel1.Height = 56;
            this.panel1.AutoScroll = true;

            int y = 10;
            int h = 34;
            int x = 12;
            PlaceTool(this.btnClearCharts, ref x, y, 96, h, "清空图表");
            PlaceTool(this.btnSaveData, ref x, y, 96, h, "保存数据");
            PlaceTool(this.btnClearLog, ref x, y, 96, h, "清空日志");
            PlaceTool(this.btnExportChart, ref x, y, 96, h, "导出图表");

            x += 8;
            this.lblTempAxisMin.Location = new System.Drawing.Point(x, 6);
            this.numTempAxisMin.Location = new System.Drawing.Point(x, 24);
            x += 78;
            this.lblTempAxisMax.Location = new System.Drawing.Point(x, 6);
            this.numTempAxisMax.Location = new System.Drawing.Point(x, 24);
            x += 78;
            PlaceTool(this.btnSetTempRange, ref x, y, 72, h, "设温轴");
            x += 6;
            PlaceTool(this.btnClearAvgLines, ref x, y, 96, h, "清除均值线");
            PlaceTool(this.btnToggleAllAvgLines, ref x, y, 96, h, "隐藏均值线");
        }

        private void LayoutFilterPage()
        {
            // 滤波分析页 groupBox11 内部：chart 在上方 Dock Top，
            // 统计标签固定在底部，数据网格填满中间剩余空间
            if (this.groupBox11 == null)
            {
                return;
            }

            int innerW = Math.Max(320, this.groupBox11.ClientSize.Width - 16);
            int innerH = Math.Max(240, this.groupBox11.ClientSize.Height - 24);

            this.chartFilterResults.Dock = System.Windows.Forms.DockStyle.Top;
            this.chartFilterResults.Height = Math.Max(280, (int)(innerH * 0.52));

            int statsY = innerH - 90;
            this.label30.Location = new System.Drawing.Point(12, statsY);
            this.label30.AutoSize = true;

            this.lblMedianExpStats.Location = new System.Drawing.Point(12, statsY + 24);
            this.lblKalmanStats.Location = new System.Drawing.Point(12, statsY + 48);
            this.lblMedianKalmanStats.Location = new System.Drawing.Point(12, statsY + 72);

            this.dgvFilterData.Location = new System.Drawing.Point(12, this.chartFilterResults.Bottom + 6);
            this.dgvFilterData.Size = new System.Drawing.Size(innerW, Math.Max(120, statsY - this.dgvFilterData.Top - 8));
        }

        private static void PlaceTool(System.Windows.Forms.Button btn, ref int x, int y, int w, int h, string text)
        {
            btn.Text = text;
            btn.Location = new System.Drawing.Point(x, y);
            btn.Size = new System.Drawing.Size(w, h);
            x += w + 8;
        }

        private static void PlaceBox(System.Windows.Forms.Control box, int x, int y, int w, int h)
        {
            box.Location = new System.Drawing.Point(x, y);
            box.Size = new System.Drawing.Size(Math.Max(100, w), Math.Max(40, h));
        }

        private void HostInSide(System.Windows.Forms.Control ctrl, int x, int y, int w, int h)
        {
            if (ctrl.Parent != this.pnlChartSide)
            {
                if (ctrl.Parent != null)
                {
                    ctrl.Parent.Controls.Remove(ctrl);
                }
                this.pnlChartSide.Controls.Add(ctrl);
            }
            ctrl.Location = new System.Drawing.Point(x, y);
            ctrl.Size = new System.Drawing.Size(Math.Max(20, w), Math.Max(16, h));
        }

        private static int ClampInt(int value, int min, int max)
        {
            int result = value;
            if (result < min)
            {
                result = min;
            }
            if (result > max)
            {
                result = max;
            }
            return result;
        }

        #endregion

    }
}
