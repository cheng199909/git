using System;
using System.IO.Ports;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：传感器配置 ====================
    /* 配置可序列化；运行时采样走环形缓冲，满员自动覆盖最旧点。 */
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
        public int ColorArgb { get; set; } = unchecked((int)0xFFF5F5DC);
        public bool Enabled { get; set; } = true;
        public int IntervalMs { get; set; } = 500;
        public bool ShowOnChart { get; set; } = true;

        #endregion

        #region 运行时

        [NonSerialized]
        public ModbusASCIIProtocol Protocol;

        [NonSerialized]
        public RingBuffer<double> ConcentrationData = new RingBuffer<double>(ModbusRegisterMap.DefaultMaxPoints);

        [NonSerialized]
        public RingBuffer<double> TemperatureData = new RingBuffer<double>(ModbusRegisterMap.DefaultMaxPoints);

        [NonSerialized]
        public RingBuffer<DateTime> TimeStamps = new RingBuffer<DateTime>(ModbusRegisterMap.DefaultMaxPoints);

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

        [NonSerialized]
        public int Lockin;

        [NonSerialized]
        public bool LockinNeed = true;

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
        }

        #endregion
    }
}
