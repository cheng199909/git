using System;
using System.Collections.Generic;
using System.Linq;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：多传感器对比分析 ====================
    /* 窗口统计末值/σ/峰峰/跳变，相对基准互相关估滞后，供快慢对照。 */
    public sealed class t_SensorStatRow
    {
        public string Name { get; set; }
        public string Lockin { get; set; }
        public string Latest { get; set; }
        public string Mean { get; set; }
        public string Sigma { get; set; }
        public string P2p { get; set; }
        public string Jump { get; set; }
        public string LagS { get; set; }
        public string Delta { get; set; }
        public string Note { get; set; }
        public double NLast = double.NaN;
        public double NSigma = double.NaN;
        public double NLag = double.NaN;
        public int NCnt;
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
            List<SensorConfig> active;
            SensorConfig baseline;
            double baseLatest;
            List<double> latestSet;
            t_SensorStatRow row;
            int phase;

            phase = 0;
            active = sensors.Where(s => s != null && s.ConcentrationData.Count > 0).ToList();
            switch (active.Count > 0 ? 1 : 0)
            {
                case 0:
                    result.Summary = "暂无数据";
                    phase = 1;
                    break;
                default:
                    break;
            }

            switch (phase)
            {
                case 0:
                    baseline = active.FirstOrDefault(s => s.Name == baselineName) ?? active[0];
                    baseLatest = Anl_Last(baseline);
                    latestSet = new List<double>();
                    foreach (SensorConfig s in active)
                    {
                        row = Anl_Row(s, baseline, windowPoints, baseLatest);
                        result.Rows.Add(row);
                        switch (double.IsNaN(row.NLast) ? 1 : 0)
                        {
                            case 0:
                                latestSet.Add(row.NLast);
                                break;
                            default:
                                break;
                        }
                    }
                    switch (latestSet.Count >= 2 ? 1 : 0)
                    {
                        case 1:
                            result.Spread = latestSet.Max() - latestSet.Min();
                            result.StdDev = Anl_Std(latestSet);
                            break;
                        default:
                            break;
                    }
                    Anl_Rank(result, baseline.Name);
                    break;
                default:
                    break;
            }
            return result;
        }

        #endregion

        #region 内部方法

        private static t_SensorStatRow Anl_Row(SensorConfig s, SensorConfig b, int windowPoints, double baseLatest)
        {
            t_SensorStatRow row = new t_SensorStatRow { Name = s.Name, Lockin = "--" };
            List<double> win;
            List<double> winB;
            List<DateTime> ts;
            double dtFb;
            int same;

            win = Anl_WinD(s.ConcentrationData, windowPoints);
            ts = Anl_WinT(s.TimeStamps, win.Count);
            row.Lockin = Anl_LockTxt(s.Lockin);
            switch (win.Count > 0 ? 1 : 0)
            {
                case 1:
                    row.NLast = win[win.Count - 1];
                    row.NCnt = win.Count;
                    row.NSigma = Anl_Std(win);
                    row.Latest = Anl_F2(row.NLast);
                    row.Mean = Anl_F2(win.Average());
                    row.Sigma = Anl_F2(row.NSigma);
                    row.P2p = Anl_F2(win.Max() - win.Min());
                    row.Jump = Anl_Jump(win).ToString();
                    switch (double.IsNaN(baseLatest) ? 1 : 0)
                    {
                        case 0:
                            row.Delta = Anl_F2(row.NLast - baseLatest);
                            break;
                        default:
                            row.Delta = "--";
                            break;
                    }
                    same = string.Equals(s.Name, b.Name, StringComparison.Ordinal) ? 1 : 0;
                    switch (same)
                    {
                        case 1:
                            row.NLag = 0;
                            row.LagS = "0.00";
                            break;
                        default:
                            winB = Anl_WinD(b.ConcentrationData, windowPoints);
                            dtFb = s.IntervalMs / 1000.0;
                            dtFb = (dtFb > 0.001) ? dtFb : 0.5;
                            row.NLag = Anl_Lag(win, ts, winB, dtFb);
                            row.LagS = Anl_F2(row.NLag);
                            break;
                    }
                    break;
                default:
                    row.Latest = "--";
                    row.Mean = "--";
                    row.Sigma = "--";
                    row.P2p = "--";
                    row.Jump = "--";
                    row.LagS = "--";
                    row.Delta = "--";
                    break;
            }
            return row;
        }

        private static void Anl_Rank(t_MultiAnalyticsResult r, string baseName)
        {
            int iStab;
            int iFast;
            int iSlow;
            int i;
            t_SensorStatRow row;
            string note;

            iStab = Anl_IMinS(r.Rows);
            iFast = Anl_IMinL(r.Rows, baseName);
            iSlow = Anl_IMaxL(r.Rows, baseName);
            for (i = 0; i < r.Rows.Count; i++)
            {
                row = r.Rows[i];
                note = "";
                note = Anl_Join(note, string.Equals(row.Name, baseName, StringComparison.Ordinal) ? "基准" : "");
                note = Anl_Join(note, (i == iStab) ? "最稳" : "");
                note = Anl_Join(note, (i == iFast) ? "最快" : "");
                note = Anl_Join(note, ((i == iSlow) && (iSlow != iFast)) ? "最慢" : "");
                row.Note = note;
            }
            r.Summary = Anl_Head(r, baseName)
                + Anl_StabTxt(r, iStab)
                + Anl_FastTxt(r, iFast, r.Rows.Count)
                + Anl_SlowTxt(r, iSlow, iFast)
                + "。正滞后=比基准慢。";
        }

        private static int Anl_IMinS(List<t_SensorStatRow> rows)
        {
            int result = -1;
            int i;
            double minS = 1.0e99;
            t_SensorStatRow row;
            for (i = 0; i < rows.Count; i++)
            {
                row = rows[i];
                switch ((row.NCnt >= 8) && !double.IsNaN(row.NSigma) && (row.NSigma < minS) ? 1 : 0)
                {
                    case 1:
                        minS = row.NSigma;
                        result = i;
                        break;
                    default:
                        break;
                }
            }
            return result;
        }

        private static int Anl_IMinL(List<t_SensorStatRow> rows, string baseName)
        {
            int result = -1;
            int i;
            double minL = 1.0e99;
            t_SensorStatRow row;
            for (i = 0; i < rows.Count; i++)
            {
                row = rows[i];
                switch ((!string.Equals(row.Name, baseName, StringComparison.Ordinal))
                    && !double.IsNaN(row.NLag) && (row.NLag < minL) ? 1 : 0)
                {
                    case 1:
                        minL = row.NLag;
                        result = i;
                        break;
                    default:
                        break;
                }
            }
            return result;
        }

        private static int Anl_IMaxL(List<t_SensorStatRow> rows, string baseName)
        {
            int result = -1;
            int i;
            double maxL = -1.0e99;
            t_SensorStatRow row;
            for (i = 0; i < rows.Count; i++)
            {
                row = rows[i];
                switch ((!string.Equals(row.Name, baseName, StringComparison.Ordinal))
                    && !double.IsNaN(row.NLag) && (row.NLag > maxL) ? 1 : 0)
                {
                    case 1:
                        maxL = row.NLag;
                        result = i;
                        break;
                    default:
                        break;
                }
            }
            return result;
        }

        private static string Anl_Head(t_MultiAnalyticsResult r, string baseName)
        {
            string result;
            result = "基准=" + baseName + "  路数=" + r.Rows.Count.ToString();
            switch (double.IsNaN(r.Spread) ? 1 : 0)
            {
                case 0:
                    result += "  极差=" + Anl_F2(r.Spread);
                    break;
                default:
                    break;
            }
            return result;
        }

        private static string Anl_StabTxt(t_MultiAnalyticsResult r, int iStab)
        {
            string result = "";
            switch (iStab >= 0 ? 1 : 0)
            {
                case 1:
                    result = "  最稳=" + r.Rows[iStab].Name + "(σ=" + r.Rows[iStab].Sigma + ")";
                    break;
                default:
                    break;
            }
            return result;
        }

        private static string Anl_FastTxt(t_MultiAnalyticsResult r, int iFast, int nRow)
        {
            string result = "";
            int kind;
            kind = (iFast >= 0) ? 1 : 0;
            kind = ((kind == 0) && (nRow >= 2)) ? 2 : kind;
            switch (kind)
            {
                case 1:
                    result = "  最快跟随=" + r.Rows[iFast].Name + "(滞后" + r.Rows[iFast].LagS + "s)";
                    break;
                case 2:
                    result = "  滞后需两路同时遇到浓度变化才能估";
                    break;
                default:
                    break;
            }
            return result;
        }

        private static string Anl_SlowTxt(t_MultiAnalyticsResult r, int iSlow, int iFast)
        {
            string result = "";
            switch ((iSlow >= 0) && (iSlow != iFast) ? 1 : 0)
            {
                case 1:
                    result = "  最慢=" + r.Rows[iSlow].Name + "(滞后" + r.Rows[iSlow].LagS + "s)";
                    break;
                default:
                    break;
            }
            return result;
        }

        private static string Anl_Join(string a, string b)
        {
            string result = a;
            switch (string.IsNullOrEmpty(b) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    result = string.IsNullOrEmpty(a) ? b : (a + " " + b);
                    break;
            }
            return result;
        }

        private static string Anl_LockTxt(int v)
        {
            string result = "--";
            switch ((v >= 2) && (v <= 6) ? 1 : 0)
            {
                case 1:
                    result = v.ToString();
                    break;
                default:
                    break;
            }
            return result;
        }

        private static string Anl_F2(double v)
        {
            string result = "--";
            switch (double.IsNaN(v) ? 1 : 0)
            {
                case 0:
                    result = v.ToString("0.00");
                    break;
                default:
                    break;
            }
            return result;
        }

        private static int Anl_Jump(List<double> w)
        {
            int result = 0;
            int i;
            int k;
            double md;
            double prev;
            double thr;

            k = 0;
            md = 0;
            switch (w.Count >= 3 ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    for (i = 1; i < w.Count; i++)
                    {
                        md += Math.Abs(w[i] - w[i - 1]);
                        k++;
                    }
                    md = (k > 0) ? (md / k) : 0;
                    thr = Math.Max(0.20, 2.5 * md);
                    prev = w[0];
                    for (i = 1; i < w.Count; i++)
                    {
                        switch (Math.Abs(w[i] - prev) > thr ? 1 : 0)
                        {
                            case 1:
                                result++;
                                break;
                            default:
                                break;
                        }
                        prev = w[i];
                    }
                    break;
            }
            return result;
        }

        private static double Anl_Lag(List<double> a, List<DateTime> ta, List<double> b, double dtFb)
        {
            double result = double.NaN;
            int n;
            int maxLag;
            int lag;
            int bestLag;
            double bestR;
            double r;
            double dt;
            List<double> aa;
            List<double> bb;

            n = Math.Min(a.Count, b.Count);
            switch (n >= 16 ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    aa = Anl_Tail(a, n);
                    bb = Anl_Tail(b, n);
                    dt = Anl_Dt(ta, n);
                    dt = (dt > 0.001) ? dt : dtFb;
                    maxLag = Math.Min(40, n / 4);
                    bestR = -2;
                    bestLag = 0;
                    for (lag = -maxLag; lag <= maxLag; lag++)
                    {
                        r = Anl_Corr(aa, bb, lag);
                        switch (r > bestR ? 1 : 0)
                        {
                            case 1:
                                bestR = r;
                                bestLag = lag;
                                break;
                            default:
                                break;
                        }
                    }
                    switch (bestR >= 0.30 ? 1 : 0)
                    {
                        case 1:
                            result = bestLag * dt;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return result;
        }

        private static double Anl_Corr(List<double> a, List<double> b, int lag)
        {
            double result = -2;
            int i0;
            int i1;
            int nOv;
            int i;
            double ma;
            double mb;
            double sa;
            double sb;
            double num;
            double va;
            double vb;

            nOv = a.Count - Math.Abs(lag);
            i0 = (lag >= 0) ? lag : 0;
            i1 = (lag >= 0) ? 0 : (-lag);
            switch (nOv >= 8 ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    ma = 0;
                    mb = 0;
                    for (i = 0; i < nOv; i++)
                    {
                        ma += a[i0 + i];
                        mb += b[i1 + i];
                    }
                    ma /= nOv;
                    mb /= nOv;
                    sa = 0;
                    sb = 0;
                    num = 0;
                    for (i = 0; i < nOv; i++)
                    {
                        va = a[i0 + i] - ma;
                        vb = b[i1 + i] - mb;
                        num += va * vb;
                        sa += va * va;
                        sb += vb * vb;
                    }
                    result = ((sa > 1.0e-18) && (sb > 1.0e-18)) ? (num / Math.Sqrt(sa * sb)) : -2;
                    break;
            }
            return result;
        }

        private static List<double> Anl_Tail(List<double> x, int n)
        {
            List<double> result = new List<double>();
            int i;
            int start;
            start = x.Count - n;
            start = (start < 0) ? 0 : start;
            for (i = start; i < x.Count; i++)
            {
                result.Add(x[i]);
            }
            return result;
        }

        private static double Anl_Dt(List<DateTime> t, int n)
        {
            double result = 0;
            int take;
            int i0;
            TimeSpan span;
            take = Math.Min(n, t.Count);
            switch (take >= 2 ? 1 : 0)
            {
                case 1:
                    i0 = t.Count - take;
                    span = t[t.Count - 1] - t[i0];
                    result = span.TotalSeconds / (take - 1);
                    break;
                default:
                    break;
            }
            return result;
        }

        private static List<double> Anl_WinD(RingBuffer<double> data, int windowPoints)
        {
            List<double> result = new List<double>();
            int n = (data == null) ? 0 : data.Count;
            int take = windowPoints <= 0 ? n : Math.Min(windowPoints, n);
            int start = n - take;
            int i;
            for (i = start; i < n; i++)
            {
                result.Add(data[i]);
            }
            return result;
        }

        private static List<DateTime> Anl_WinT(RingBuffer<DateTime> data, int takeWant)
        {
            List<DateTime> result = new List<DateTime>();
            int n = (data == null) ? 0 : data.Count;
            int take = Math.Min(takeWant, n);
            int start = n - take;
            int i;
            for (i = start; i < n; i++)
            {
                result.Add(data[i]);
            }
            return result;
        }

        private static double Anl_Last(SensorConfig s)
        {
            double result = double.NaN;
            switch (!double.IsNaN(s.LastConc) ? 1 : 0)
            {
                case 1:
                    result = s.LastConc;
                    break;
                default:
                    switch (s.ConcentrationData.Count > 0 ? 1 : 0)
                    {
                        case 1:
                            result = s.ConcentrationData[s.ConcentrationData.Count - 1];
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return result;
        }

        private static double Anl_Std(List<double> values)
        {
            double mean = values.Average();
            double sumSq = 0;
            int i;
            double d;
            for (i = 0; i < values.Count; i++)
            {
                d = values[i] - mean;
                sumSq += d * d;
            }
            return Math.Sqrt(sumSq / values.Count);
        }

        #endregion
    }
}
