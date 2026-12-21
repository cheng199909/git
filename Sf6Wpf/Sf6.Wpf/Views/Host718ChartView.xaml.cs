using System.Windows;
using System.Windows.Controls;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：718 图表页 ====================
    /* 全幅曲线；数据与 TEC/红外温补仍由通信页采集计算。 */
    public partial class Host718ChartView : UserControl
    {
        #region 字段

        private Host718View Host;

        #endregion

        public Host718ChartView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        #region 对外 Hc_

        public bool Hc_Hold
        {
            get { return ChkHold.IsChecked == true; }
        }

        public void Hc_Hook(Host718View host)
        {
            Host = host;
        }

        #endregion

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_Paint();
                    break;
            }
        }

        private void BtnClr_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_ClrChart();
                    break;
            }
        }

        private void TecOpt_Changed(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_TecChg();
                    break;
            }
        }

        private void BtnCatch_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_CatchT0();
                    break;
            }
        }

        private void BtnFit_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_FitTec();
                    break;
            }
        }

        private void BtnCatchIr_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_CatchIr();
                    break;
            }
        }

        private void BtnFitIr_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_FitIr();
                    break;
            }
        }

        private void BtnIrLlApply_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_IrLlApply();
                    break;
            }
        }

        private void BtnIrLlAuto_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_IrLlAuto();
                    break;
            }
        }

        private void BtnIrLlReset_Click(object sender, RoutedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_IrLlReset();
                    break;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null)
            {
                Host.Host_SaveChart();
            }
        }

        private void CmbCap_Changed(object sender, SelectionChangedEventArgs e)
        {
            switch (Host == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Host.Host_Cap();
                    break;
            }
        }
    }
}
