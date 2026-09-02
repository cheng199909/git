using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：自定义寄存器通道 ====================
    public class CustomRegChannel
    {
        #region UI 绑定

        public TextBox AddressBox;
        public TextBox ValueBox;
        public CheckBox ShowCurveCheckBox;
        public Color CurveColor;
        public Series CurveSeries;

        #endregion

        #region 运行数据

        public bool IsEnabled;
        public bool HasCachedAddr;
        public ushort CachedAddr;
        public List<double> Data = new List<double>();
        public List<DateTime> TimeStamps = new List<DateTime>();
        public int ChartPointCount;
        public double LatestValue = double.NaN;

        #endregion
    }
}
