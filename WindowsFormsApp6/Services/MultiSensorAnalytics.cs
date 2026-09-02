using System;
using System.Collections.Generic;
using System.Linq;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：多传感器对比分析 ====================
    public sealed class t_SensorStatRow
    {
        public string Name;
        public double Latest = double.NaN;
        public double Mean = double.NaN;
        public double Max = double.NaN;
        public double Min = double.NaN;
        public double Delta = double.NaN;
        public double StdDev = double.NaN;
        public double CV = double.NaN;
        public int Count;
    }

    public sealed class t_MultiAnalyticsResult
    {
        public List<t_SensorStatRow> Rows = new List<t_SensorStatRow>();
        public double Spread = double.NaN;
        public double StdDev = double.NaN;
        public string Summary = string.Empty;
    }

    public static class MultiSensorAnalytics
    {
        #region 对外方法

        public static t_MultiAnalyticsResult Anl_Compute(IList<SensorConfig> sensors, string baselineName, int windowPoints)
        {
            t_MultiAnalyticsResult result = new t_MultiAnalyticsResult();
            List<SensorConfig> active = sensors.Where(s => s != null && s.ConcentrationData.Count > 0).ToList();
            switch (active.Count > 0)
            {
                case true:
                    break;
                default:
                    result.Summary = "暂无数据";
                    return result;
            }

            SensorConfig baseline = active.FirstOrDefault(s => s.Name == baselineName) ?? active[0];
            double baseLatest = GetLatest(baseline);
            List<double> latestSet = new List<double>();

            foreach (SensorConfig s in active)
            {
                t_SensorStatRow row = BuildRow(s, windowPoints, baseLatest);
                result.Rows.Add(row);
                if (!double.IsNaN(row.Latest))
                {
                    latestSet.Add(row.Latest);
                }
            }

            switch (latestSet.Count >= 2)
            {
                case true:
                    result.Spread = latestSet.Max() - latestSet.Min();
                    result.StdDev = CalcStd(latestSet);
                    result.Summary = $"基准={baseline.Name}  极差={result.Spread:F2}  标准差={result.StdDev:F2}  传感器间偏差={result.Spread:F2}ppm";
                    break;
                default:
                    result.Summary = $"基准={baseline.Name}  站点数不足，无法计算离散度";
                    break;
            }
            return result;
        }

        #endregion

        #region 内部方法

        private static t_SensorStatRow BuildRow(SensorConfig s, int windowPoints, double baseLatest)
        {
            t_SensorStatRow row = new t_SensorStatRow { Name = s.Name };
            List<double> win = TakeWindow(s.ConcentrationData, windowPoints);
            switch (win.Count > 0)
            {
                case true:
                    row.Latest = win[win.Count - 1];
                    row.Mean = win.Average();
                    row.Max = win.Max();
                    row.Min = win.Min();
                    row.Count = win.Count;
                    row.StdDev = CalcStd(win);
                    row.CV = row.Mean != 0 ? (row.StdDev / row.Mean) * 100 : 0;
                    if (!double.IsNaN(baseLatest))
                    {
                        row.Delta = row.Latest - baseLatest;
                    }
                    break;
                default:
                    break;
            }
            return row;
        }

        private static List<double> TakeWindow(List<double> data, int windowPoints)
        {
            List<double> result = new List<double>();
            int n = data.Count;
            int take = windowPoints <= 0 ? n : Math.Min(windowPoints, n);
            int start = n - take;
            int i;
            for (i = start; i < n; i++)
            {
                result.Add(data[i]);
            }
            return result;
        }

        private static double GetLatest(SensorConfig s)
        {
            double result = double.NaN;
            if (!double.IsNaN(s.LastConc))
            {
                result = s.LastConc;
            }
            else if (s.ConcentrationData.Count > 0)
            {
                result = s.ConcentrationData[s.ConcentrationData.Count - 1];
            }
            return result;
        }

        private static double CalcStd(List<double> values)
        {
            double mean = values.Average();
            double sumSq = 0;
            int i;
            for (i = 0; i < values.Count; i++)
            {
                double d = values[i] - mean;
                sumSq += d * d;
            }
            return Math.Sqrt(sumSq / values.Count);
        }

        #endregion
    }
}
