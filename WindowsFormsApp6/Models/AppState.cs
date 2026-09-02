using System;
using System.Collections.Generic;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：类型定义 ====================

    public class t_MonitorBuf
    {
        public RingBuffer<double> Concentration;
        public RingBuffer<double> Temperature;
        public RingBuffer<double> CorrectedConc;
        public RingBuffer<DateTime> TimeStamps;
        public double LastTemperature = 25.0;
        public double PendingConc = double.NaN;
        public double PendingTemp = double.NaN;
        public bool HasPendingSample;
        public int ChartSyncedCount;
        public int MaxPoints = ModbusRegisterMap.DefaultMaxPoints;

        public t_MonitorBuf(int maxPoints)
        {
            MaxPoints = maxPoints;
            Concentration = new RingBuffer<double>(maxPoints);
            Temperature = new RingBuffer<double>(maxPoints);
            CorrectedConc = new RingBuffer<double>(maxPoints);
            TimeStamps = new RingBuffer<DateTime>(maxPoints);
            ChartSyncedCount = 0;
            HasPendingSample = false;
        }

        public void Clear()
        {
            Concentration.Clear();
            Temperature.Clear();
            CorrectedConc.Clear();
            TimeStamps.Clear();
            ChartSyncedCount = 0;
            HasPendingSample = false;
            PendingConc = double.NaN;
            PendingTemp = double.NaN;
        }
    }

    public class t_FilterBuf
    {
        public List<double> Raw = new List<double>();
        public List<double> MedianExp = new List<double>();
        public List<double> Kalman = new List<double>();
        public List<double> MedianKalman = new List<double>();
        public List<DateTime> TimeStamps = new List<DateTime>();
        public List<double> SimFiltered = new List<double>();
        public int ChartSyncedCount;
        public const int MaxPoints = ModbusRegisterMap.DefaultMaxPoints;

        public void Clear()
        {
            Raw.Clear();
            MedianExp.Clear();
            Kalman.Clear();
            MedianKalman.Clear();
            TimeStamps.Clear();
            SimFiltered.Clear();
            ChartSyncedCount = 0;
        }
    }

    public class t_ChartFlags
    {
        public bool ShowTemperature;
        public bool ShowStatistics;
        public bool HighlightAbnormal;
        public double AbnormalThreshold = 50.0;
        public bool EnableTempCorrection;
        public double RefTemperature = 25.0;
        public double TempCoefficient = -0.3;
        public bool SimulateFilter;
    }

    public class t_MonitorFlags
    {
        public bool IsMonitoring;
        public int IntervalMs = 500;
        public int ErrorCount;
        public const int MaxErrorCount = 3;
    }

    // ==================== 区域：全局应用状态 ====================
    public class t_AppState
    {
        public t_MonitorBuf Monitor;
        public t_FilterBuf Filter;
        public t_ChartFlags Chart;
        public t_MonitorFlags Run;
        public readonly object DataLock = new object();
        public List<SensorConfig> Sensors = new List<SensorConfig>();
        public bool IsMultiMode;
        public CustomRegChannel[] CustomChannels = new CustomRegChannel[4];

        public t_AppState()
        {
            Monitor = new t_MonitorBuf(ModbusRegisterMap.DefaultMaxPoints);
            Filter = new t_FilterBuf();
            Chart = new t_ChartFlags();
            Run = new t_MonitorFlags();
        }
    }
}
