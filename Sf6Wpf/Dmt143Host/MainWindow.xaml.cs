using System;
using System.Windows;
using System.Windows.Threading;
using ModbusASCIIClient.Services;
using Sf6.Wpf.Views;

namespace Dmt143Host
{
    public partial class MainWindow : Window
    {
        #region 字段

        private readonly PortGuard Ports = new PortGuard();
        private readonly AlarmLog Alarms = new AlarmLog();
        private readonly SessionLog Sess;
        private readonly DispatcherTimer Tick = new DispatcherTimer();
        private Dmt143View Page;

        #endregion

        public MainWindow()
        {
            Dmt143ChartView chart;
            Dmt143RecView rec;
            InitializeComponent();
            Sess = new SessionLog(AppDomain.CurrentDomain.BaseDirectory);
            Page = new Dmt143View(OnLog, Ports, Alarms, Sess);
            chart = new Dmt143ChartView();
            rec = new Dmt143RecView();
            Page.Dmt_BindChart(chart);
            Page.Dmt_BindRec(rec);
            TabComm.Content = Page;
            TabChart.Content = chart;
            TabRec.Content = rec;
            Tick.Interval = TimeSpan.FromSeconds(1);
            Tick.Tick += Tick_Status;
            Tick.Start();
        }

        private void Tick_Status(object sender, EventArgs e)
        {
            switch ((Page != null) && Page.Dmt_IsConnected ? 1 : 0)
            {
                case 1:
                    LblStatus.Text = "已连接";
                    break;
                default:
                    LblStatus.Text = "未连接";
                    break;
            }
        }

        private void OnLog(string msg)
        {
            switch (string.IsNullOrEmpty(msg) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            Dispatcher.BeginInvoke(new Action(delegate
            {
                TxtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg.Trim() + "\r\n");
                switch (TxtLog.LineCount > 800 ? 1 : 0)
                {
                    case 1:
                        TxtLog.Text = "";
                        break;
                    default:
                        break;
                }
                TxtLog.ScrollToEnd();
            }));
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            switch (Page == null ? 1 : 0)
            {
                case 0:
                    Page.Dmt_Save();
                    break;
                default:
                    break;
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            switch (Page == null ? 1 : 0)
            {
                case 0:
                    Page.Dmt_ClrChart();
                    break;
                default:
                    break;
            }
        }

        private void BtnClrLog_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Clear();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Tick.Stop();
            switch (Page == null ? 1 : 0)
            {
                case 0:
                    Page.Dmt_Stop();
                    break;
                default:
                    break;
            }
        }
    }
}
