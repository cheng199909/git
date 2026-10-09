using System;
using System.Collections.Generic;
using System.Globalization;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：类型定义 ====================

    public sealed class t_FaFitPt
    {
        public double Gas;
        public double FaP;
        public double Temp = 25.0;
        public int N;
    }

    /* 浓度拟合快照：温度 + a/b/c + 映射采点，供历史回填/删除。 */
    public sealed class t_FaFitSnap
    {
        public string At = "";
        public string Why = "";
        public double Temp = 25.0;
        public double A;
        public double B;
        public double C;
        public double Gain;
        public double Alpha = 0.001;
        public double[] Gas;
        public double[] FaP;
        public double[] T;
        public int[] N;

        public string Line()
        {
            int n;
            n = (Gas != null) ? Gas.Length : 0;
            return At + "  " + Why
                + "  T=" + Temp.ToString("F1", CultureInfo.InvariantCulture)
                + "  a=" + A.ToString("G4", CultureInfo.InvariantCulture)
                + "  b=" + B.ToString("G4", CultureInfo.InvariantCulture)
                + "  c=" + C.ToString("G4", CultureInfo.InvariantCulture)
                + "  点=" + n.ToString(CultureInfo.InvariantCulture);
        }
    }

    /* 通道温补自动拟合快照：T0 + 参考/测量系数。 */
    public sealed class t_ChFitSnap
    {
        public string At = "";
        public string Why = "";
        public int Mode = 2;
        public double T0 = 25.0;
        public double Y0;
        public double Yk1;
        public double Yk2;
        public double X0;
        public double Xk1;
        public double Xk2;
        public bool En = true;
        public bool ToFa = true;

        public string Line()
        {
            string m;
            m = (Mode == 1) ? "二阶" : ((Mode == 2) ? "比例" : "一阶");
            return At + "  " + Why + "  " + m
                + "  T0=" + T0.ToString("F1", CultureInfo.InvariantCulture)
                + "  Y0=" + Y0.ToString("G5", CultureInfo.InvariantCulture)
                + "  X0=" + X0.ToString("G5", CultureInfo.InvariantCulture);
        }
    }

    /* 抓零点 R0 快照，供多温度验证与快速回填。 */
    public sealed class t_FaZeroSnap
    {
        public string At = "";
        public string Why = "";
        public double R0;
        public double Temp = 25.0;
        public double ChT0 = 25.0;
        public string How = "R25";
        public double X;
        public double Y;

        public string Line()
        {
            return At + "  " + Why
                + "  T=" + Temp.ToString("F1", CultureInfo.InvariantCulture)
                + "  T0=" + ChT0.ToString("F1", CultureInfo.InvariantCulture)
                + "  " + How + "=" + R0.ToString("G6", CultureInfo.InvariantCulture);
        }
    }

    /* TEC 页 PTC 电阻-温度拟合快照。 */
    public sealed class t_TecFitSnap
    {
        public string At = "";
        public string Why = "";
        public double R25;
        public double Alpha;
        public double Beta;
        public double Rmse;
        public int N;
        public double TMin;
        public double TMax;

        public string Line()
        {
            return At + "  " + Why
                + "  R25=" + R25.ToString("F1", CultureInfo.InvariantCulture)
                + "  α=" + Alpha.ToString("G5", CultureInfo.InvariantCulture)
                + "  β=" + Beta.ToString("G5", CultureInfo.InvariantCulture)
                + "  段=" + N.ToString(CultureInfo.InvariantCulture)
                + ((TMax > TMin)
                    ? ("  " + TMin.ToString("F1", CultureInfo.InvariantCulture)
                        + "~" + TMax.ToString("F1", CultureInfo.InvariantCulture) + "℃")
                    : "");
        }
    }

    public class t_MonitorBuf
    {
        public RingBuffer<double> Concentration;
        public RingBuffer<double> Temperature;
        public RingBuffer<double> CorrectedConc;
        public RingBuffer<short> ConcRaw;
        public RingBuffer<short> TempRaw;
        public RingBuffer<double> PtcRaw;
        public RingBuffer<double> TecTemp;
        public RingBuffer<double> Pa0;
        public RingBuffer<double> Pa1;
        public RingBuffer<double> Ratio;
        public RingBuffer<double> Fa;
        public RingBuffer<double> FaC;
        public RingBuffer<double> Pa0Hat;
        public RingBuffer<double> Pa1Hat;
        public RingBuffer<double> Pa0Star;
        public RingBuffer<double> Pa1Star;
        public RingBuffer<double> RatioStar;
        public RingBuffer<double> FaStar;
        public RingBuffer<double> CStar;
        public RingBuffer<DateTime> TimeStamps;
        public double LastTemperature = 25.0;
        public double PendingConc = double.NaN;
        public double PendingTemp = double.NaN;
        public short PendingConcRaw;
        public short PendingTempRaw;
        public short PendingPtcRaw;
        public bool HasPendingPtc;
        public double PendingPa0 = double.NaN;
        public double PendingPa1 = double.NaN;
        public double PendingRatio = double.NaN;
        public double PendingFa = double.NaN;
        public double PendingFaC = double.NaN;
        public double FaRZero;
        public double FaK0;
        public double FaGain;
        public double FaGainFit;
        public double FaGainPhys;
        public int FaCmode;
        public double FaAlpha = 0.001;
        public double FaAlphaPhys = 0.001;
        public double FaAlphaFit = 0.001;
        public double FaFitA;
        public double FaFitB;
        public double FaPhysSpan;
        public double FaPhysB;
        public double FaPhysC;
        public bool FaDOn;
        public double FaD;
        public List<t_FaFitPt> FaFitPts = new List<t_FaFitPt>();
        public bool ChEn;
        public bool ChToFa = true;
        public bool ChNeedRebuild;
        public int ChMode = 2;
        public double ChT0 = 25.0;
        public double Pa0Y0;
        public double Pa0K1;
        public double Pa0K2;
        public double Pa1X0;
        public double Pa1K1;
        public double Pa1K2;
        public double PendingPa0Hat = double.NaN;
        public double PendingPa1Hat = double.NaN;
        public double PendingPa0Star = double.NaN;
        public double PendingPa1Star = double.NaN;
        public double PendingRatioStar = double.NaN;
        public double PendingFaStar = double.NaN;
        public double PendingCStar = double.NaN;
        public double PendingTecTemp = double.NaN;
        public bool HasPendingTec;
        public volatile bool HasPendingSample;
        public int ChartSyncedCount;
        public int MaxPoints = ModbusRegisterMap.DefaultMaxPoints;

        public t_MonitorBuf(int maxPoints)
        {
            MaxPoints = maxPoints;
            Concentration = new RingBuffer<double>(maxPoints);
            Temperature = new RingBuffer<double>(maxPoints);
            CorrectedConc = new RingBuffer<double>(maxPoints);
            ConcRaw = new RingBuffer<short>(maxPoints);
            TempRaw = new RingBuffer<short>(maxPoints);
            PtcRaw = new RingBuffer<double>(maxPoints);
            TecTemp = new RingBuffer<double>(maxPoints);
            Pa0 = new RingBuffer<double>(maxPoints);
            Pa1 = new RingBuffer<double>(maxPoints);
            Ratio = new RingBuffer<double>(maxPoints);
            Fa = new RingBuffer<double>(maxPoints);
            FaC = new RingBuffer<double>(maxPoints);
            Pa0Hat = new RingBuffer<double>(maxPoints);
            Pa1Hat = new RingBuffer<double>(maxPoints);
            Pa0Star = new RingBuffer<double>(maxPoints);
            Pa1Star = new RingBuffer<double>(maxPoints);
            RatioStar = new RingBuffer<double>(maxPoints);
            FaStar = new RingBuffer<double>(maxPoints);
            CStar = new RingBuffer<double>(maxPoints);
            TimeStamps = new RingBuffer<DateTime>(maxPoints);
            ChartSyncedCount = 0;
            HasPendingSample = false;
        }

        public void Clear()
        {
            Concentration.Clear();
            Temperature.Clear();
            CorrectedConc.Clear();
            ConcRaw.Clear();
            TempRaw.Clear();
            PtcRaw.Clear();
            TecTemp.Clear();
            Pa0.Clear();
            Pa1.Clear();
            Ratio.Clear();
            Fa.Clear();
            FaC.Clear();
            Pa0Hat.Clear();
            Pa1Hat.Clear();
            Pa0Star.Clear();
            Pa1Star.Clear();
            RatioStar.Clear();
            FaStar.Clear();
            CStar.Clear();
            TimeStamps.Clear();
            ChartSyncedCount = 0;
            HasPendingSample = false;
            HasPendingPtc = false;
            HasPendingTec = false;
            PendingConc = double.NaN;
            PendingTemp = double.NaN;
            PendingTecTemp = double.NaN;
            PendingPtcRaw = 0;
            PendingPa0 = double.NaN;
            PendingPa1 = double.NaN;
            PendingRatio = double.NaN;
            PendingFa = double.NaN;
            PendingFaC = double.NaN;
            PendingPa0Hat = double.NaN;
            PendingPa1Hat = double.NaN;
            PendingPa0Star = double.NaN;
            PendingPa1Star = double.NaN;
            PendingRatioStar = double.NaN;
            PendingFaStar = double.NaN;
            PendingCStar = double.NaN;
            ChNeedRebuild = false;
        }

        public void Crop(int start, int endExclusive)
        {
            Concentration.KeepRange(start, endExclusive);
            Temperature.KeepRange(start, endExclusive);
            CorrectedConc.KeepRange(start, endExclusive);
            ConcRaw.KeepRange(start, endExclusive);
            TempRaw.KeepRange(start, endExclusive);
            Pa0.KeepRange(start, endExclusive);
            Pa1.KeepRange(start, endExclusive);
            Ratio.KeepRange(start, endExclusive);
            Fa.KeepRange(start, endExclusive);
            FaC.KeepRange(start, endExclusive);
            Pa0Hat.KeepRange(start, endExclusive);
            Pa1Hat.KeepRange(start, endExclusive);
            Pa0Star.KeepRange(start, endExclusive);
            Pa1Star.KeepRange(start, endExclusive);
            RatioStar.KeepRange(start, endExclusive);
            FaStar.KeepRange(start, endExclusive);
            CStar.KeepRange(start, endExclusive);
            TimeStamps.KeepRange(start, endExclusive);
            ChartSyncedCount = 0;
            ChNeedRebuild = true;
        }

        public void ClrTecTrail()
        {
            PtcRaw.Clear();
            TecTemp.Clear();
        }
    }

    /* 滤波曲线缓冲：满员后环形覆盖，避免 List.RemoveAt(0)。 */
    public class t_FilterBuf
    {
        public RingBuffer<double> Raw;
        public RingBuffer<double> MedianExp;
        public RingBuffer<double> Kalman;
        public RingBuffer<double> MedianKalman;
        public RingBuffer<double> Std718;
        public RingBuffer<DateTime> TimeStamps;
        public RingBuffer<double> SimFiltered;
        public int ChartSyncedCount;
        public const int MaxPoints = ModbusRegisterMap.DefaultMaxPoints;

        public t_FilterBuf()
        {
            Raw = new RingBuffer<double>(MaxPoints);
            MedianExp = new RingBuffer<double>(MaxPoints);
            Kalman = new RingBuffer<double>(MaxPoints);
            MedianKalman = new RingBuffer<double>(MaxPoints);
            Std718 = new RingBuffer<double>(MaxPoints);
            TimeStamps = new RingBuffer<DateTime>(MaxPoints);
            SimFiltered = new RingBuffer<double>(MaxPoints);
        }

        public void Clear()
        {
            Raw.Clear();
            MedianExp.Clear();
            Kalman.Clear();
            MedianKalman.Clear();
            Std718.Clear();
            TimeStamps.Clear();
            SimFiltered.Clear();
            ChartSyncedCount = 0;
        }

        public void Crop(int start, int endExclusive)
        {
            Raw.KeepRange(start, endExclusive);
            MedianExp.KeepRange(start, endExclusive);
            Kalman.KeepRange(start, endExclusive);
            MedianKalman.KeepRange(start, endExclusive);
            Std718.KeepRange(start, endExclusive);
            TimeStamps.KeepRange(start, endExclusive);
            SimFiltered.KeepRange(start, endExclusive);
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
        public double TempCoefficient2;
        public int TempCorrMode;
        public int TempCorrSrc;
        public bool SimulateFilter;
    }

    public class t_MonitorFlags
    {
        public bool IsMonitoring;
        public int IntervalMs = 500;
        public int ErrorCount;
        public const int MaxErrorCount = 3;
    }

    public class t_ProbeLive
    {
        public ushort Flag;
        public int FiltMode;
        public DateTime At = DateTime.MinValue;
        public string Text = "";
    }

    // ==================== 区域：全局应用状态 ====================
    /* 单机监控/滤波/图表/自定义通道/多传感器列表收纳于此。 */
    public class t_AppState
    {
        public t_MonitorBuf Monitor;
        public t_FilterBuf Filter;
        public t_ChartFlags Chart;
        public t_MonitorFlags Run;
        public t_ProbeLive Probe;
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
            Probe = new t_ProbeLive();
        }
    }
}
