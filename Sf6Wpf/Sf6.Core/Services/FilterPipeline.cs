using System;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型 ====================
    /* 上位机滤波开关与参数；Std* 对齐 718 标准模式。 */
    public sealed class t_FltPar
    {
        public bool EnMed;
        public bool EnKal;
        public bool EnMk;
        public bool EnStd;
        public int MedWin = 3;
        public double Alpha = 0.2;
        public double Kq = 1e-4;
        public double Kr = 0.06;
        public int MkWin = 3;
        public double MkQ = 1e-4;
        public double MkR = 0.1;
        public int StdWin = 7;
        public double StdA = 0.70;
        public double StdThr = 0.5;
        public int StdN = 3;
    }

    // ==================== 区域：滤波管线 ====================
    /* 采样写入环形缓冲；满员覆盖最旧点，禁止 List.RemoveAt(0)。 */
    public sealed class FilterPipeline
    {
        #region 字段

        private readonly t_AppState _state;
        private MedianExponentialFilter _medianExp;
        private KalmanFilter _kalman;
        private MedianKalmanFilter _medianKalman;
        private Std718Filter _std718;
        private MedianExponentialFilter _simFilter;
        private readonly Action<string> _log;

        #endregion

        #region 属性

        public MedianExponentialFilter MedianExp { get { return _medianExp; } }
        public KalmanFilter Kalman { get { return _kalman; } }
        public MedianKalmanFilter MedianKalman { get { return _medianKalman; } }
        public Std718Filter Std718 { get { return _std718; } }
        public MedianExponentialFilter SimFilter { get { return _simFilter; } }

        #endregion

        #region 构造

        public FilterPipeline(t_AppState state, Action<string> log)
        {
            _state = state;
            _log = log;
            Flt_Init(new t_FltPar());
        }

        #endregion

        #region 对外方法 Flt_

        public void Flt_Init(t_FltPar p)
        {
            t_FltPar x;
            x = (p != null) ? p : new t_FltPar();
            _medianExp = new MedianExponentialFilter(x.MedWin, x.Alpha);
            _kalman = new KalmanFilter(x.Kq, x.Kr);
            _medianKalman = new MedianKalmanFilter(x.MkWin, x.MkQ, x.MkR);
            _std718 = new Std718Filter(x.StdWin, x.StdA, x.StdThr, x.StdN);
            _simFilter = new MedianExponentialFilter(x.MedWin, x.Alpha);
        }

        public void Flt_Process(double rawValue, bool enMed, bool enKal, bool enMk, bool enStd)
        {
            Flt_Process(rawValue, enMed, enKal, enMk, enStd, DateTime.Now);
        }

        public void Flt_Process(double rawValue, bool enMed, bool enKal, bool enMk, bool enStd, DateTime when)
        {
            t_FilterBuf flt = _state.Filter;
            DateTime now = when;
            double v1 = double.NaN;
            double v2 = double.NaN;
            double v3 = double.NaN;
            double v4 = double.NaN;

            try
            {
                flt.Raw.Add(rawValue);
                flt.TimeStamps.Add(now);
                v1 = enMed ? _medianExp.Process(rawValue) : double.NaN;
                v2 = enKal ? _kalman.Process(rawValue) : double.NaN;
                v3 = enMk ? _medianKalman.Process(rawValue) : double.NaN;
                v4 = enStd ? _std718.Process(rawValue) : double.NaN;
                flt.MedianExp.Add(v1);
                flt.Kalman.Add(v2);
                flt.MedianKalman.Add(v3);
                flt.Std718.Add(v4);
                switch ((_state.Chart.SimulateFilter && (_simFilter != null)) ? 1 : 0)
                {
                    case 1:
                        flt.SimFiltered.Add(_simFilter.Process(rawValue));
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke($"处理滤波数据失败: {ex.Message}");
            }
        }

        public void Flt_Recompute(t_FltPar p)
        {
            t_FilterBuf flt = _state.Filter;
            t_FltPar x;
            int i;
            x = (p != null) ? p : new t_FltPar();
            Flt_Init(x);
            for (i = 0; i < flt.Raw.Count; i++)
            {
                double raw = flt.Raw[i];
                flt.MedianExp[i] = x.EnMed ? _medianExp.Process(raw) : double.NaN;
                flt.Kalman[i] = x.EnKal ? _kalman.Process(raw) : double.NaN;
                flt.MedianKalman[i] = x.EnMk ? _medianKalman.Process(raw) : double.NaN;
                flt.Std718[i] = x.EnStd ? _std718.Process(raw) : double.NaN;
            }
            flt.ChartSyncedCount = 0;
        }

        public void Flt_Reset(t_FltPar p)
        {
            _state.Filter.Clear();
            Flt_Init((p != null) ? p : new t_FltPar());
        }

        public void Flt_Replay(t_FltPar p, RingBuffer<double> conc, RingBuffer<DateTime> ts, int n)
        {
            t_FltPar x;
            int i;
            int m;
            x = (p != null) ? p : new t_FltPar();
            m = n;
            m = (conc == null) ? 0 : m;
            m = ((ts == null) || (conc == null)) ? 0 : m;
            m = ((conc != null) && (m > conc.Count)) ? conc.Count : m;
            m = ((ts != null) && (m > ts.Count)) ? ts.Count : m;
            Flt_Reset(x);
            for (i = 0; i < m; i++)
            {
                Flt_Process(conc[i], x.EnMed, x.EnKal, x.EnMk, x.EnStd, ts[i]);
            }
        }

        public void Flt_EnableSim(bool enable, int medWin, double alpha)
        {
            _state.Chart.SimulateFilter = enable;
            switch (enable ? 1 : 0)
            {
                case 1:
                    _simFilter = new MedianExponentialFilter(medWin, alpha);
                    break;
                default:
                    break;
            }
        }

        #endregion
    }
}
