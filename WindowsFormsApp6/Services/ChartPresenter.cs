using System;
using System.Windows.Forms.DataVisualization.Charting;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：图表增量更新 ====================
    public sealed class ChartPresenter
    {
        #region 字段

        private readonly t_AppState _state;

        #endregion

        #region 构造

        public ChartPresenter(t_AppState state)
        {
            _state = state;
        }

        #endregion

        #region 对外方法 Ch_

        public void Ch_AppendSeries(Series series, DateTime t, double y, ref int syncedCount, int dataCount)
        {
            if (series == null)
            {
                return;
            }
            while (syncedCount < dataCount)
            {
                series.Points.AddXY(t, y);
                syncedCount++;
                if (syncedCount > 1 && series.Points.Count > _state.Monitor.MaxPoints)
                {
                    series.Points.RemoveAt(0);
                }
            }
        }

        public void Ch_SyncMainSeries(Series concSeries, Series corrSeries, Series tempSeries,
            Series medianExp, Series kalman, Series medianKalman, Series simSeries,
            bool showMedianExp, bool showKalman, bool showMedianKalman)
        {
            t_MonitorBuf mon = _state.Monitor;
            int count = mon.TimeStamps.Count;
            int start = mon.ChartSyncedCount;
            int i;

            for (i = start; i < count; i++)
            {
                DateTime t = mon.TimeStamps[i];
                if (concSeries != null)
                {
                    concSeries.Points.AddXY(t, mon.Concentration[i]);
                }
                if ((corrSeries != null) && _state.Chart.EnableTempCorrection)
                {
                    corrSeries.Points.AddXY(t, mon.CorrectedConc[i]);
                    corrSeries.Enabled = true;
                }
                if ((tempSeries != null) && _state.Chart.ShowTemperature)
                {
                    tempSeries.Points.AddXY(t, mon.Temperature[i]);
                }
                TrimSeries(concSeries);
                TrimSeries(corrSeries);
                TrimSeries(tempSeries);
            }

            if ((corrSeries != null) && !_state.Chart.EnableTempCorrection)
            {
                corrSeries.Enabled = false;
            }

            SyncFilterOntoMain(medianExp, kalman, medianKalman, simSeries,
                showMedianExp, showKalman, showMedianKalman, start, count);

            mon.ChartSyncedCount = count;
            while (concSeries != null && concSeries.Points.Count > mon.MaxPoints)
            {
                concSeries.Points.RemoveAt(0);
            }
        }

        public void Ch_SyncFilterChart(Series raw, Series f1, Series f2, Series f3,
            bool en1, bool en2, bool en3)
        {
            t_FilterBuf flt = _state.Filter;
            int count = flt.Raw.Count;
            int i;
            for (i = flt.ChartSyncedCount; i < count; i++)
            {
                DateTime t = flt.TimeStamps[i];
                raw.Points.AddXY(t, flt.Raw[i]);
                if (en1 && !double.IsNaN(flt.MedianExp[i]))
                {
                    f1.Points.AddXY(t, flt.MedianExp[i]);
                }
                if (en2 && !double.IsNaN(flt.Kalman[i]))
                {
                    f2.Points.AddXY(t, flt.Kalman[i]);
                }
                if (en3 && !double.IsNaN(flt.MedianKalman[i]))
                {
                    f3.Points.AddXY(t, flt.MedianKalman[i]);
                }
                TrimSeries(raw);
                TrimSeries(f1);
                TrimSeries(f2);
                TrimSeries(f3);
            }
            flt.ChartSyncedCount = count;
        }

        public void Ch_AppendCustom(CustomRegChannel ch)
        {
            if ((ch == null) || (ch.CurveSeries == null))
            {
                return;
            }
            while (ch.ChartPointCount < ch.Data.Count)
            {
                int idx = ch.ChartPointCount;
                ch.CurveSeries.Points.AddXY(ch.TimeStamps[idx], ch.Data[idx]);
                ch.ChartPointCount++;
                if (ch.CurveSeries.Points.Count > _state.Monitor.MaxPoints)
                {
                    ch.CurveSeries.Points.RemoveAt(0);
                }
            }
        }

        public void Ch_AppendSensor(SensorConfig sensor, bool showTemp)
        {
            if (sensor == null)
            {
                return;
            }
            lock (sensor)
            {
                while (sensor.ChartPointCount < sensor.ConcentrationData.Count)
                {
                    int idx = sensor.ChartPointCount;
                    if (idx < 0 || idx >= sensor.TimeStamps.Count || idx >= sensor.ConcentrationData.Count)
                    {
                        break;
                    }
                    DateTime t = sensor.TimeStamps[idx];
                    if (sensor.ConcentrationSeries != null)
                    {
                        sensor.ConcentrationSeries.Points.AddXY(t, sensor.ConcentrationData[idx]);
                        if (sensor.ConcentrationSeries.Points.Count > _state.Monitor.MaxPoints)
                        {
                            sensor.ConcentrationSeries.Points.RemoveAt(0);
                        }
                    }
                    if (showTemp && (sensor.TemperatureSeries != null))
                    {
                        if (idx < sensor.TemperatureData.Count)
                        {
                            sensor.TemperatureSeries.Points.AddXY(t, sensor.TemperatureData[idx]);
                            if (sensor.TemperatureSeries.Points.Count > _state.Monitor.MaxPoints)
                            {
                                sensor.TemperatureSeries.Points.RemoveAt(0);
                            }
                        }
                    }
                    sensor.ChartPointCount++;
                }
            }
        }

        public void Ch_ResetSyncCounters()
        {
            _state.Monitor.ChartSyncedCount = 0;
            _state.Filter.ChartSyncedCount = 0;
            int i;
            if (_state.CustomChannels != null)
            {
                for (i = 0; i < _state.CustomChannels.Length; i++)
                {
                    if (_state.CustomChannels[i] != null)
                    {
                        _state.CustomChannels[i].ChartPointCount = 0;
                    }
                }
            }
            foreach (SensorConfig s in _state.Sensors)
            {
                s.ChartPointCount = 0;
            }
        }

        #endregion

        #region 内部方法

        private void SyncFilterOntoMain(Series medianExp, Series kalman, Series medianKalman, Series simSeries,
            bool showMedianExp, bool showKalman, bool showMedianKalman, int start, int monCount)
        {
            t_FilterBuf flt = _state.Filter;
            int i;
            int lim = Math.Min(monCount, flt.Raw.Count);
            for (i = start; i < lim; i++)
            {
                DateTime t = _state.Monitor.TimeStamps[i];
                if (showMedianExp && (medianExp != null) && (i < flt.MedianExp.Count) && !double.IsNaN(flt.MedianExp[i]))
                {
                    medianExp.Points.AddXY(t, flt.MedianExp[i]);
                    TrimSeries(medianExp);
                }
                if (showKalman && (kalman != null) && (i < flt.Kalman.Count) && !double.IsNaN(flt.Kalman[i]))
                {
                    kalman.Points.AddXY(t, flt.Kalman[i]);
                    TrimSeries(kalman);
                }
                if (showMedianKalman && (medianKalman != null) && (i < flt.MedianKalman.Count) && !double.IsNaN(flt.MedianKalman[i]))
                {
                    medianKalman.Points.AddXY(t, flt.MedianKalman[i]);
                    TrimSeries(medianKalman);
                }
                if (_state.Chart.SimulateFilter && (simSeries != null) && (i < flt.SimFiltered.Count) && !double.IsNaN(flt.SimFiltered[i]))
                {
                    simSeries.Points.AddXY(t, flt.SimFiltered[i]);
                    TrimSeries(simSeries);
                }
            }
        }

        private void TrimSeries(Series series)
        {
            if (series == null)
            {
                return;
            }
            while (series.Points.Count > _state.Monitor.MaxPoints)
            {
                series.Points.RemoveAt(0);
            }
        }

        #endregion
    }
}
