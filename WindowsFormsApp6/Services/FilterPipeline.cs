using System;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：滤波管线 ====================
    public sealed class FilterPipeline
    {
        #region 字段

        private readonly t_AppState _state;
        private MedianExponentialFilter _medianExp;
        private KalmanFilter _kalman;
        private MedianKalmanFilter _medianKalman;
        private MedianExponentialFilter _simFilter;
        private readonly Action<string> _log;

        #endregion

        #region 属性

        public MedianExponentialFilter MedianExp { get { return _medianExp; } }
        public KalmanFilter Kalman { get { return _kalman; } }
        public MedianKalmanFilter MedianKalman { get { return _medianKalman; } }
        public MedianExponentialFilter SimFilter { get { return _simFilter; } }

        #endregion

        #region 构造

        public FilterPipeline(t_AppState state, Action<string> log)
        {
            _state = state;
            _log = log;
            Flt_Init(3, 0.2, 1e-4, 0.06, 3, 1e-4, 0.1);
        }

        #endregion

        #region 对外方法 Flt_

        public void Flt_Init(int medWin, double alpha, double kQ, double kR,
            int mkWin, double mkQ, double mkR)
        {
            _medianExp = new MedianExponentialFilter(medWin, alpha);
            _kalman = new KalmanFilter(kQ, kR);
            _medianKalman = new MedianKalmanFilter(mkWin, mkQ, mkR);
            _simFilter = new MedianExponentialFilter(medWin, alpha);
        }

        public void Flt_Process(double rawValue, bool enMed, bool enKal, bool enMk)
        {
            t_FilterBuf flt = _state.Filter;
            DateTime now = DateTime.Now;
            double v1 = double.NaN;
            double v2 = double.NaN;
            double v3 = double.NaN;

            try
            {
                flt.Raw.Add(rawValue);
                flt.TimeStamps.Add(now);

                if (enMed)
                {
                    v1 = _medianExp.Process(rawValue);
                }
                if (enKal)
                {
                    v2 = _kalman.Process(rawValue);
                }
                if (enMk)
                {
                    v3 = _medianKalman.Process(rawValue);
                }

                flt.MedianExp.Add(v1);
                flt.Kalman.Add(v2);
                flt.MedianKalman.Add(v3);

                if (_state.Chart.SimulateFilter && (_simFilter != null))
                {
                    flt.SimFiltered.Add(_simFilter.Process(rawValue));
                }

                while (flt.Raw.Count > t_FilterBuf.MaxPoints)
                {
                    flt.Raw.RemoveAt(0);
                    flt.MedianExp.RemoveAt(0);
                    flt.Kalman.RemoveAt(0);
                    flt.MedianKalman.RemoveAt(0);
                    flt.TimeStamps.RemoveAt(0);
                    if (flt.ChartSyncedCount > 0)
                    {
                        flt.ChartSyncedCount--;
                    }
                }
                while (flt.SimFiltered.Count > flt.Raw.Count)
                {
                    flt.SimFiltered.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke($"处理滤波数据失败: {ex.Message}");
            }
        }

        public void Flt_Recompute(bool enMed, bool enKal, bool enMk,
            int medWin, double alpha, double kQ, double kR,
            int mkWin, double mkQ, double mkR)
        {
            t_FilterBuf flt = _state.Filter;
            int i;
            Flt_Init(medWin, alpha, kQ, kR, mkWin, mkQ, mkR);
            for (i = 0; i < flt.Raw.Count; i++)
            {
                double raw = flt.Raw[i];
                flt.MedianExp[i] = enMed ? _medianExp.Process(raw) : double.NaN;
                flt.Kalman[i] = enKal ? _kalman.Process(raw) : double.NaN;
                flt.MedianKalman[i] = enMk ? _medianKalman.Process(raw) : double.NaN;
            }
            flt.ChartSyncedCount = 0;
        }

        public void Flt_Reset(int medWin, double alpha, double kQ, double kR,
            int mkWin, double mkQ, double mkR)
        {
            _state.Filter.Clear();
            Flt_Init(medWin, alpha, kQ, kR, mkWin, mkQ, mkR);
        }

        public void Flt_EnableSim(bool enable, int medWin, double alpha)
        {
            _state.Chart.SimulateFilter = enable;
            if (enable)
            {
                _simFilter = new MedianExponentialFilter(medWin, alpha);
            }
        }

        #endregion
    }
}
