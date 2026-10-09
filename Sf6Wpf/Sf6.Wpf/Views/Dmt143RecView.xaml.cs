using System.Windows.Controls;

namespace Sf6.Wpf.Views
{
    // ==================== 区域：DMT143 数据记录页 ====================

    public partial class Dmt143RecView : UserControl
    {
        public Dmt143RecView()
        {
            InitializeComponent();
        }
    }

    public sealed class t_DmtRecRow
    {
        public string Time { get; set; }
        public string Tdf { get; set; }
        public string Tdfa { get; set; }
        public string H2o { get; set; }
        public string Rh { get; set; }
        public string Stat { get; set; }
        public string Err { get; set; }
    }
}
