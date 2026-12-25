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
        /* 参考、测量。采点窗口内的均值。温度不平均，只留结束时的探头温度。 */
        public double Y = double.NaN;
        public double X = double.NaN;
        public int N;
        /* -1 自动，0 不参加，1 低段，2 高段，3 两边 */
        public int Role = -1;
    }

    /* 膨胀校正的温度阶梯。同一浓度、不同温度各留一档。 */
    public sealed class t_FaExpPt
    {
        public double Gas;
        public double Temp = 25.0;
        public double FaP;
        public int N;
        public int Use = 1;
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

    /* 标定页红外对 TEC 的温度修正。没有对应寄存器，只和历史比。 */
    public sealed class t_IrFixSnap
    {
        public string At = "";
        public double K;
        public double B;
        public double Worst;
        public int N;

        public string Line()
        {
            return At + "  k=" + K.ToString("0.0000", CultureInfo.InvariantCulture)
                + "  b=" + B.ToString("0.00", CultureInfo.InvariantCulture)
                + "  偏差=" + Worst.ToString("0.00", CultureInfo.InvariantCulture);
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
        public RingBuffer<double> FwFa;
        public RingBuffer<double> FwFa0;
        public RingBuffer<double> SegSide;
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
        public int PendingSegSide = -1;
        public double PendingFwFa0 = double.NaN;
        public double PendingFwFa = double.NaN;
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
        public double SplitFa = 0.255;
        public double SplitFa0;
        public double SplitGas = 100.0;
        public int SplitLoRank = 3;
        /* 0=低端三次项 1=低端指数 */
        public int SplitLoKind = 1;
        public double SplitLoPolyA;
        public double SplitLoPolyB;
        public double SplitLoPolyC;
        public double SplitLoA = 0.428676;
        public double SplitLoB = 0.00510573;
        public double SplitLoC = 1.03239;
        public double SplitHiSpan = 0.594914;
        public double SplitHiB = 0.00707348;
        public double SplitHiC = 0.864587;
        public bool SplitSpanFree;
        public int ProbeModel;
        public double RegInvBLo;
        public double RegInvCLo;
        public double RegInvSpanLo;
        public double RegInvBHi;
        public double RegInvCHi;
        public double RegInvSpanHi;
        public double RegPolyALo;
        public double RegPolyBLo;
        public double RegPolyCLo;
        public double RegSegPpm = 100.0;
        public double RegGainLo = 10000.0;
        public double RegGainHi = 10000.0;
        public double RegHiZero;
        public bool FaDOn;
        public double FaD;
        /* 新温度校正，默认关。不改原 1+αΔT 与 TempCorr。 */
        public bool FaExpOn;
        public double FaExpT0 = 24.1;
        public double FaExpZ;
        public double FaExpAlpha;
        public double FaExpSpan = 10000.0;
        /* 浓度温漂：由归一后的 FA 反解 FA0，再进两段反演。 */
        public bool FaQuadOn = true;
        public double FaQuadT0 = 25.0;
        public double FaQuadB = 8.26e-5;
        public double FaQuadP = -0.003208;
        public double FaQuadQ = 0.011781;
        /* 正向拟合：FA = FA0 + (α0+α1 FA0+α2 FA0²)ΔT + (β0+β1 FA0)ΔT²。运行时反解 FA0。 */
        public double FaQuadA0 = 9.8968838e-5;
        public double FaQuadA1 = -0.0017075873;
        public double FaQuadA2 = 0.014483347;
        public double FaQuadBt0 = -9.0628586e-7;
        public double FaQuadBt1 = -5.5565344e-6;
        /* 温漂试验：z = b + K·FA0，FA′ = (FA − bΔT)/(1+KΔT)。b 为零气斜率。只显示，不改浓度。 */
        public int DriftKb;
        public double DriftK;
        public double DriftB;
        public double DriftT0 = 28.0;
        public List<t_FaExpPt> FaExpPts = new List<t_FaExpPt>();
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
        public double PendingFa0 = double.NaN;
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
            FwFa = new RingBuffer<double>(maxPoints);
            FwFa0 = new RingBuffer<double>(maxPoints);
            SegSide = new RingBuffer<double>(maxPoints);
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
            FwFa.Clear();
            FwFa0.Clear();
            SegSide.Clear();
            TimeStamps.Clear();
            ChartSyncedCount = 0;
            HasPendingSample = false;
            HasPendingPtc = false;
            HasPendingTec = false;
            PendingSegSide = -1;
            PendingFwFa0 = double.NaN;
            PendingFwFa = double.NaN;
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
            PendingFa0 = double.NaN;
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
            FwFa.KeepRange(start, endExclusive);
            FwFa0.KeepRange(start, endExclusive);
            SegSide.KeepRange(start, endExclusive);
            TimeStamps.KeepRange(start, endExclusive);
            ChartSyncedCount = 0;
            ChNeedRebuild = true;
        }

        /* 只删一个时刻。各通道按同一下标对齐，不重算后面的点。 */
        public void DropAt(int index)
        {
            int n;
            n = TimeStamps.Count;
            DropBuf(Concentration, index, n);
            DropBuf(Temperature, index, n);
            DropBuf(CorrectedConc, index, n);
            DropBuf(ConcRaw, index, n);
            DropBuf(TempRaw, index, n);
            DropBuf(Pa0, index, n);
            DropBuf(Pa1, index, n);
            DropBuf(Ratio, index, n);
            DropBuf(Fa, index, n);
            DropBuf(FaC, index, n);
            DropBuf(Pa0Hat, index, n);
            DropBuf(Pa1Hat, index, n);
            DropBuf(Pa0Star, index, n);
            DropBuf(Pa1Star, index, n);
            DropBuf(RatioStar, index, n);
            DropBuf(FaStar, index, n);
            DropBuf(CStar, index, n);
            DropBuf(FwFa, index, n);
            DropBuf(FwFa0, index, n);
            DropBuf(SegSide, index, n);
            DropBuf(TimeStamps, index, n);
            ChartSyncedCount = 0;
            ChNeedRebuild = true;
        }

        private static void DropBuf<T>(RingBuffer<T> xs, int index, int nMon)
        {
            int j;
            switch ((xs == null) || (nMon < 1) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            j = index - (nMon - xs.Count);
            switch ((j >= 0) && (j < xs.Count) ? 1 : 0)
            {
                case 1:
                    xs.DropAt(j);
                    break;
                default:
                    break;
            }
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

        public void DropAt(int index)
        {
            Raw.DropAt(index);
            MedianExp.DropAt(index);
            Kalman.DropAt(index);
            MedianKalman.DropAt(index);
            Std718.DropAt(index);
            TimeStamps.DropAt(index);
            SimFiltered.DropAt(index);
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

    /* 可选寄存器连续超时。浓度和温度不进入这里。满 3 次标为无，本连接不再读。 */
    public sealed class t_RegMiss
    {
        public const int StopAfter = 2;
        private readonly object _gate = new object();
        private readonly Dictionary<int, int> _n = new Dictionary<int, int>();
        private readonly HashSet<int> _dead = new HashSet<int>();

        public static int Keep(ushort addr)
        {
            int keep;
            keep = 0;
            switch (addr)
            {
                case ModbusRegisterMap.ConcAddr:
                case ModbusRegisterMap.TempAddr:
                    keep = 1;
                    break;
                default:
                    break;
            }
            return keep;
        }

        public void Clear()
        {
            lock (_gate)
            {
                _n.Clear();
                _dead.Clear();
            }
        }

        public int Dead(ushort addr)
        {
            int on;
            lock (_gate)
            {
                on = _dead.Contains(addr) ? 1 : 0;
            }
            return on;
        }

        /* 返回累计次数。已停或浓度/温度返回 0。刚满 3 次时次数为 StopAfter。 */
        public int Fail(ushort addr)
        {
            int n;
            n = 0;
            switch (Keep(addr))
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            lock (_gate)
            {
                switch (_dead.Contains(addr) ? 1 : 0)
                {
                    case 1:
                        return 0;
                    default:
                        break;
                }
                switch (_n.TryGetValue(addr, out n) ? 1 : 0)
                {
                    case 0:
                        n = 0;
                        break;
                    default:
                        break;
                }
                n = n + 1;
                _n[addr] = n;
                switch (n >= StopAfter ? 1 : 0)
                {
                    case 1:
                        _dead.Add(addr);
                        break;
                    default:
                        break;
                }
            }
            return n;
        }

        public void Ok(ushort addr)
        {
            lock (_gate)
            {
                _n.Remove(addr);
                _dead.Remove(addr);
            }
        }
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
        public t_RegMiss RegMiss;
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
            RegMiss = new t_RegMiss();
        }
    }
}
