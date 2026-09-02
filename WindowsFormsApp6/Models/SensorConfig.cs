using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms.DataVisualization.Charting;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：传感器配置 ====================
    public class SensorConfig
    {
        #region 配置属性

        public string PortName { get; set; } = "COM1";
        public int BaudRate { get; set; } = 115200;
        public Parity Parity { get; set; } = Parity.None;
        public int DataBits { get; set; } = 8;
        public StopBits StopBits { get; set; } = StopBits.One;
        public int SlaveId { get; set; } = 248;
        public string Name { get; set; } = "传感器";
        public Color CurveColor { get; set; } = Color.Beige;
        public bool Enabled { get; set; } = true;
        public int IntervalMs { get; set; } = 500;
        public bool ShowOnChart { get; set; } = true;

        #endregion

        #region 运行时

        [NonSerialized]
        public ModbusASCIIProtocol Protocol;

        [NonSerialized]
        public List<double> ConcentrationData = new List<double>();

        [NonSerialized]
        public List<double> TemperatureData = new List<double>();

        [NonSerialized]
        public List<DateTime> TimeStamps = new List<DateTime>();

        [NonSerialized]
        public Series ConcentrationSeries;

        [NonSerialized]
        public Series TemperatureSeries;

        [NonSerialized]
        public bool IsConnected;

        [NonSerialized]
        public int ChartPointCount;

        [NonSerialized]
        public double LastConc = double.NaN;

        [NonSerialized]
        public double LastTemp = double.NaN;

        [NonSerialized]
        public DateTime LastUpdate = DateTime.MinValue;

        [NonSerialized]
        public int FailCount;

        #endregion

        #region 方法

        public void ClearRuntimeData()
        {
            ConcentrationData.Clear();
            TemperatureData.Clear();
            TimeStamps.Clear();
            ChartPointCount = 0;
            LastConc = double.NaN;
            LastTemp = double.NaN;
            LastUpdate = DateTime.MinValue;
            FailCount = 0;
            if (ConcentrationSeries != null)
            {
                ConcentrationSeries.Points.Clear();
            }
            if (TemperatureSeries != null)
            {
                TemperatureSeries.Points.Clear();
            }
        }

        #endregion
    }
}
