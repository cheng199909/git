using System.Windows;
using System.Windows.Controls;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：DMT143 图表页 ====================
    /* 曲线单独一页。采集仍在通信页。 */

    public partial class Dmt143ChartView : UserControl
    {
        #region 字段

        private Dmt143View Host;

        #endregion

        public Dmt143ChartView()
        {
            InitializeComponent();
        }

        public void Dc_Hook(Dmt143View host)
        {
            Host = host;
        }

        private void BtnZoomReset_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.BtnZoomReset_Click(sender, e); }
        }

        private void BtnCropBefore_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.BtnCropBefore_Click(sender, e); }
        }

        private void BtnCropAfter_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.BtnCropAfter_Click(sender, e); }
        }

        private void CmbChartN_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (Host != null) { Host.CmbChartN_Changed(sender, e); }
        }

        private void ChartOpt_Changed(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.ChartOpt_Changed(sender, e); }
        }

        private void ChartSkin_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (Host != null) { Host.ChartSkin_Changed(sender, e); }
        }

        private void BtnCol_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.BtnCol_Click(sender, e); }
        }

        private void BtnCsv_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.BtnCsv_Click(sender, e); }
        }

        private void BtnClr_Click(object sender, RoutedEventArgs e)
        {
            if (Host != null) { Host.BtnClr_Click(sender, e); }
        }

        private void Plot_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (Host != null) { Host.Plot_MouseMove(sender, e); }
        }

        private void Plot_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (Host != null) { Host.Plot_MouseLeave(sender, e); }
        }

        private void Plot_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (Host != null) { Host.Plot_MouseDown(sender, e); }
        }

        private void Plot_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (Host != null) { Host.Plot_MouseUp(sender, e); }
        }
    }
}
