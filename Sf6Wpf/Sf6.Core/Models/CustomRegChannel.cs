using System;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：自定义寄存器通道 ====================
    /* 单机趋势页额外通道；采样走环形缓冲。 */
    public class CustomRegChannel
    {
        #region 配置

        public string AddressText = "";
        public int ColorArgb;
        public bool ShowCurve;

        #endregion

        #region 运行数据

        public bool IsEnabled;
        public bool HasCachedAddr;
        public ushort CachedAddr;
        public RingBuffer<double> Data = new RingBuffer<double>(ModbusRegisterMap.DefaultMaxPoints);
        public RingBuffer<DateTime> TimeStamps = new RingBuffer<DateTime>(ModbusRegisterMap.DefaultMaxPoints);
        public int ChartPointCount;
        public double LatestValue = double.NaN;

        public void Clear()
        {
            Data.Clear();
            TimeStamps.Clear();
            ChartPointCount = 0;
            LatestValue = double.NaN;
        }

        public void Crop(int start, int endExclusive)
        {
            Data.KeepRange(start, endExclusive);
            TimeStamps.KeepRange(start, endExclusive);
            ChartPointCount = 0;
        }

        public void DropAt(int index)
        {
            Data.DropAt(index);
            TimeStamps.DropAt(index);
            ChartPointCount = 0;
        }

        #endregion
    }
}
