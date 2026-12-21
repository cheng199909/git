using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Controls;
using ModbusASCIIClient.Models;

namespace Sf6.Wpf
{
    public partial class MainWindow
    {
        private struct t_Run
        {
            public int A;
            public int B;
            public int Flat;
        }

        private void WriteChartNote(StringBuilder sb, double chosen)
        {
            DateTime[] ts;
            double[] conc;
            double[] temp;
            double[] y;
            double[] x;
            double[] ys;
            double[] xs;
            double[] tec;
            int n;
            n = TakeChart(out ts, out conc, out temp, out y, out x, out ys, out xs, out tec);
            sb.Append("先看结论，再看各档。浓度百分比只写走平档。\r\n");
            if (n < 2)
            {
                sb.Append("点不足，未计算。\r\n");
                return;
            }
            sb.Append("窗口 ").Append(ts[0].ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            sb.Append(" ~ ").Append(ts[n - 1].ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            sb.Append("  点数 ").Append(n.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            WriteRuns(sb, chosen, ts, conc, temp, y, x, ys, xs, tec);
            if ((y != null) || (ys != null))
            {
                AppendChParams(sb, Hub.State.Monitor);
            }
        }

        public static void WriteRuns(StringBuilder sb, double chosen, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] ys, double[] xs)
        {
            WriteRuns(sb, chosen, ts, conc, temp, y, x, ys, xs, null);
        }

        public static void WriteRuns(StringBuilder sb, double chosen, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] ys, double[] xs, double[] tec)
        {
            List<t_Step> steps;
            int n;
            n = (ts == null) ? 0 : ts.Length;
            n = ((conc == null) || (conc.Length < n)) ? ((conc == null) ? 0 : conc.Length) : n;
            n = ((temp == null) || (temp.Length < n)) ? ((temp == null) ? 0 : temp.Length) : n;
            if (n < 2)
            {
                sb.Append("点不足，未计算。\r\n");
                return;
            }
            steps = LevelSteps(ts, temp, n);
            WriteLead(sb, ts, conc, temp, y, x, tec, steps);
            WriteStepTable(sb, ts, conc, temp, y, x, tec, steps);
            WriteStepDetail(sb, ts, conc, temp, y, x, ys, xs, tec, steps, chosen);
            WriteBack(sb, conc, y, x, steps);
        }

        private struct t_Step
        {
            public int A;
            public int B;
        }

        private static List<t_Step> LevelSteps(DateTime[] ts, double[] temp, int n)
        {
            List<t_Step> hold;
            List<t_Step> steps;
            t_Step s;
            t_Step last;
            int[] mark;
            int i;
            int j;
            int L;
            double lo;
            double hi;
            double med;
            double prev;
            mark = new int[n];
            L = 0;
            for (i = 0; i < n; i++)
            {
                while ((L < i) && ((ts[i] - ts[L]).TotalSeconds > 60.0))
                {
                    L++;
                }
                if (((ts[i] - ts[L]).TotalSeconds < 45.0) || double.IsNaN(temp[i]))
                {
                    mark[i] = 0;
                }
                else
                {
                    TempSpan(temp, L, i, out lo, out hi);
                    mark[i] = ((hi - lo) <= 0.25) ? 1 : 0;
                }
            }
            hold = new List<t_Step>();
            i = 0;
            while (i < n)
            {
                if (mark[i] == 0)
                {
                    i++;
                    continue;
                }
                j = i + 1;
                while ((j < n) && (mark[j] == 1))
                {
                    j++;
                }
                if ((ts[j - 1] - ts[i]).TotalSeconds >= 40.0)
                {
                    s = new t_Step();
                    s.A = i;
                    s.B = j;
                    hold.Add(s);
                }
                i = j;
            }
            steps = new List<t_Step>();
            for (i = 0; i < hold.Count; i++)
            {
                med = SliceMed(temp, hold[i].A, hold[i].B);
                if (steps.Count == 0)
                {
                    steps.Add(hold[i]);
                    continue;
                }
                last = steps[steps.Count - 1];
                prev = SliceMed(temp, last.A, last.B);
                if (Math.Abs(med - prev) < 0.8)
                {
                    last.B = hold[i].B;
                    steps[steps.Count - 1] = last;
                }
                else
                {
                    steps.Add(hold[i]);
                }
            }
            if (steps.Count == 0)
            {
                s = new t_Step();
                s.A = 0;
                s.B = n;
                steps.Add(s);
            }
            return steps;
        }

        private static void WriteLead(StringBuilder sb, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] tec, List<t_Step> steps)
        {
            int a;
            int z;
            int p;
            double t0;
            double t1;
            double tp;
            double c0;
            double c1;
            double cp;
            double gap;
            a = 0;
            z = steps.Count - 1;
            p = PeakStep(temp, steps);
            t0 = SliceMed(temp, steps[a].A, steps[a].B);
            t1 = SliceMed(temp, steps[z].A, steps[z].B);
            tp = SliceMed(temp, steps[p].A, steps[p].B);
            c0 = SliceMed(conc, steps[a].A, steps[a].B);
            c1 = SliceMed(conc, steps[z].A, steps[z].B);
            cp = SliceMed(conc, steps[p].A, steps[p].B);
            sb.Append("\r\n红外从 ").Append(FmtNum(t0, "0.0")).Append("℃");
            if (steps.Count > 1)
            {
                sb.Append(" 到最高 ").Append(FmtNum(tp, "0.0")).Append("℃，再回到 ").Append(FmtNum(t1, "0.0")).Append("℃。");
            }
            else
            {
                sb.Append(" 保持在附近，没有分出台阶。");
            }
            gap = TecGap(temp, tec, steps);
            if (double.IsNaN(gap))
            {
                sb.Append("\r\n");
            }
            else if (gap <= 1.0)
            {
                sb.Append(" TEC 跟着红外，各档最大差 ").Append(gap.ToString("0.00", CultureInfo.InvariantCulture)).Append("℃。\r\n");
            }
            else
            {
                sb.Append(" TEC 与红外各档最大差 ").Append(gap.ToString("0.00", CultureInfo.InvariantCulture)).Append("℃。\r\n");
            }
            sb.Append("浓度从 ").Append(FmtNum(c0, "0.00")).Append(" ppm");
            if (steps.Count > 1)
            {
                sb.Append(" 到最高档 ").Append(FmtNum(cp, "0.00")).Append("，结束 ").Append(FmtNum(c1, "0.00")).Append("。\r\n");
            }
            else
            {
                sb.Append("。\r\n");
            }
            if ((y != null) && (x != null) && (steps.Count > 1))
            {
                sb.Append("参考Δ ").Append(FmtNum(SliceMed(y, steps[a].A, steps[a].B), "0"));
                sb.Append(" → ").Append(FmtNum(SliceMed(y, steps[p].A, steps[p].B), "0"));
                sb.Append(" → ").Append(FmtNum(SliceMed(y, steps[z].A, steps[z].B), "0"));
                sb.Append("。测量Δ ").Append(FmtNum(SliceMed(x, steps[a].A, steps[a].B), "0"));
                sb.Append(" → ").Append(FmtNum(SliceMed(x, steps[p].A, steps[p].B), "0"));
                sb.Append(" → ").Append(FmtNum(SliceMed(x, steps[z].A, steps[z].B), "0")).Append("。\r\n");
            }
        }

        private static void WriteStepTable(StringBuilder sb, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] tec, List<t_Step> steps)
        {
            t_Step s;
            int i;
            sb.Append("\r\n档  时间            红外    TEC     浓度    参考Δ  测量Δ\r\n");
            for (i = 0; i < steps.Count; i++)
            {
                s = steps[i];
                sb.Append((i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(2));
                sb.Append("  ").Append(ts[s.A].ToString("HH:mm", CultureInfo.InvariantCulture));
                sb.Append("~").Append(ts[s.B - 1].ToString("HH:mm", CultureInfo.InvariantCulture));
                sb.Append("  ").Append(FmtNum(SliceMed(temp, s.A, s.B), "0.0").PadLeft(6));
                sb.Append("  ").Append(FmtNum(SliceMed(tec, s.A, s.B), "0.0").PadLeft(6));
                sb.Append("  ").Append(FmtNum(SliceMed(conc, s.A, s.B), "0.00").PadLeft(6));
                sb.Append("  ").Append(FmtNum(SliceMed(y, s.A, s.B), "0").PadLeft(6));
                sb.Append("  ").Append(FmtNum(SliceMed(x, s.A, s.B), "0").PadLeft(6));
                sb.Append("\r\n");
            }
        }

        private static void WriteStepDetail(StringBuilder sb, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] ys, double[] xs, double[] tec, List<t_Step> steps, double chosen)
        {
            t_Step s;
            t_Step prev;
            int i;
            double t0;
            double t1;
            double dt;
            double rate;
            for (i = 0; i < steps.Count; i++)
            {
                s = steps[i];
                if (i > 0)
                {
                    prev = steps[i - 1];
                    t0 = SliceMed(temp, prev.A, prev.B);
                    t1 = SliceMed(temp, s.A, s.B);
                    dt = (ts[s.A] - ts[prev.B - 1]).TotalSeconds;
                    if (dt < 1.0)
                    {
                        dt = 1.0;
                    }
                    rate = (t1 - t0) / (dt / 60.0);
                    sb.Append("\r\n").Append((t1 >= t0) ? "升温" : "降温");
                    sb.Append("  ").Append(FmtNum(t0, "0.0")).Append(" → ").Append(FmtNum(t1, "0.0")).Append(" ℃");
                    sb.Append("  幅度 ").Append(FmtSigned(t1 - t0, "0.0")).Append(" ℃");
                    sb.Append("  用时 ").Append((dt / 60.0).ToString("0.0", CultureInfo.InvariantCulture)).Append(" min");
                    sb.Append("  ").Append(FmtSigned(rate, "0.00")).Append(" ℃/min\r\n");
                }
                sb.Append("\r\n走平 ").Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append("  ");
                sb.Append(ts[s.A].ToString("HH:mm", CultureInfo.InvariantCulture)).Append("~");
                sb.Append(ts[s.B - 1].ToString("HH:mm", CultureInfo.InvariantCulture));
                sb.Append("  红外 ").Append(FmtNum(SliceMed(temp, s.A, s.B), "0.00")).Append(" ℃");
                if (tec != null)
                {
                    sb.Append("  TEC ").Append(FmtNum(SliceMed(tec, s.A, s.B), "0.00")).Append(" ℃");
                }
                sb.Append("\r\n浓度中值 ").Append(FmtNum(SliceMed(conc, s.A, s.B), "0.00")).Append("\r\n");
                AppendSliceBands(sb, conc, s.A, s.B, "0.00", chosen);
                NoteWide(sb, conc, s.A, s.B);
                OneMed(sb, "参考Δ", y, s.A, s.B, "0");
                OneMed(sb, "测量Δ", x, s.A, s.B, "0");
                OneMed(sb, "参考补偿Δ", ys, s.A, s.B, "0.0");
                OneMed(sb, "测量补偿Δ", xs, s.A, s.B, "0.0");
            }
        }

        private static void WriteBack(StringBuilder sb, double[] conc, double[] y, double[] x, List<t_Step> steps)
        {
            t_Step a;
            t_Step z;
            double c0;
            double c1;
            double y0;
            double y1;
            double x0;
            double x1;
            int back;
            a = steps[0];
            z = steps[steps.Count - 1];
            c0 = SliceMed(conc, a.A, a.B);
            c1 = SliceMed(conc, z.A, z.B);
            y0 = SliceMed(y, a.A, a.B);
            y1 = SliceMed(y, z.A, z.B);
            x0 = SliceMed(x, a.A, a.B);
            x1 = SliceMed(x, z.A, z.B);
            back = 1;
            if (Math.Abs(c1 - c0) > 0.30)
            {
                back = 0;
            }
            if (!double.IsNaN(y0) && !double.IsNaN(y1) && (Math.Abs(y1 - y0) > 8.0))
            {
                back = 0;
            }
            if (!double.IsNaN(x0) && !double.IsNaN(x1) && (Math.Abs(x1 - x0) > 8.0))
            {
                back = 0;
            }
            sb.Append("\r\n");
            if (back == 1)
            {
                sb.Append("浓度和通道已回到起点附近。\r\n");
                return;
            }
            sb.Append("结束比起点：浓度 ").Append(FmtSigned(c1 - c0, "0.00")).Append(" ppm");
            if (!double.IsNaN(y0) && !double.IsNaN(y1))
            {
                sb.Append("，参考Δ ").Append(FmtSigned(y1 - y0, "0"));
            }
            if (!double.IsNaN(x0) && !double.IsNaN(x1))
            {
                sb.Append("，测量Δ ").Append(FmtSigned(x1 - x0, "0"));
            }
            sb.Append("。\r\n");
        }

        private static void OneMed(StringBuilder sb, string name, double[] v, int a, int b, string fmt)
        {
            double m;
            if (v == null)
            {
                return;
            }
            m = SliceMed(v, a, b);
            if (double.IsNaN(m))
            {
                return;
            }
            sb.Append(name).Append(" 中值 ").Append(m.ToString(fmt, CultureInfo.InvariantCulture)).Append("\r\n");
        }

        private static void NoteWide(StringBuilder sb, double[] v, int a, int b)
        {
            double[] s;
            double w100;
            double w90;
            double lo;
            double hi;
            s = SliceSort(v, a, b);
            if ((s == null) || (s.Length < 4))
            {
                return;
            }
            lo = NoiseAt(s, 0.0);
            hi = NoiseAt(s, 1.0);
            w100 = hi - lo;
            lo = NoiseAt(s, 0.05);
            hi = NoiseAt(s, 0.95);
            w90 = hi - lo;
            if ((w100 > (w90 * 3.0)) && (w100 > (w90 + 0.30)))
            {
                sb.Append("100% 被少数点撑开，抖动看 90%。\r\n");
            }
        }

        private static int PeakStep(double[] temp, List<t_Step> steps)
        {
            int i;
            int p;
            double m;
            double best;
            p = 0;
            best = SliceMed(temp, steps[0].A, steps[0].B);
            for (i = 1; i < steps.Count; i++)
            {
                m = SliceMed(temp, steps[i].A, steps[i].B);
                if (m > best)
                {
                    best = m;
                    p = i;
                }
            }
            return p;
        }

        private static double TecGap(double[] temp, double[] tec, List<t_Step> steps)
        {
            int i;
            double g;
            double d;
            if (tec == null)
            {
                return double.NaN;
            }
            g = 0;
            for (i = 0; i < steps.Count; i++)
            {
                d = Math.Abs(SliceMed(temp, steps[i].A, steps[i].B) - SliceMed(tec, steps[i].A, steps[i].B));
                if (!double.IsNaN(d) && (d > g))
                {
                    g = d;
                }
            }
            return g;
        }

        private static void WriteStable(StringBuilder sb, int idx, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] ys, double[] xs, int a, int b, double chosen)
        {
            sb.Append("\r\n走平 ").Append(idx.ToString(CultureInfo.InvariantCulture)).Append("  ");
            sb.Append(ts[a].ToString("HH:mm:ss", CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(ts[b - 1].ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            sb.Append("  温度中值 ").Append(FmtNum(SliceMed(temp, a, b), "0.00")).Append(" ℃\r\n");
            sb.Append("浓度噪声（减去20秒中值）\r\n");
            AppendHf(sb, ts, conc, a, b, "0.00", chosen);
            sb.Append("浓度水平\r\n");
            AppendSliceBands(sb, conc, a, b, "0.00", chosen);
            WriteStablePair(sb, "参考Δ", "测量Δ", ts, conc, y, x, a, b, "0", chosen);
            WriteStablePair(sb, "参考补偿Δ", "测量补偿Δ", ts, conc, ys, xs, a, b, "0.0", chosen);
        }

        private static void WriteStablePair(StringBuilder sb, string yn, string xn, DateTime[] ts, double[] conc,
            double[] y, double[] x, int a, int b, string fmt, double chosen)
        {
            if ((y == null) || (x == null))
            {
                return;
            }
            sb.Append(yn).Append("噪声（减去20秒中值）\r\n");
            AppendHf(sb, ts, y, a, b, fmt, chosen);
            sb.Append(yn).Append("水平\r\n");
            AppendSliceBands(sb, y, a, b, fmt, chosen);
            sb.Append(xn).Append("噪声（减去20秒中值）\r\n");
            AppendHf(sb, ts, x, a, b, fmt, chosen);
            sb.Append(xn).Append("水平\r\n");
            AppendSliceBands(sb, x, a, b, fmt, chosen);
            sb.Append(yn).Append("对应浓度\r\n");
            AppendSliceMatch(sb, y, conc, a, b, fmt, chosen);
            sb.Append(xn).Append("对应浓度\r\n");
            AppendSliceMatch(sb, x, conc, a, b, fmt, chosen);
        }

        private static void WriteLag(StringBuilder sb, int idx, DateTime[] ts, double[] conc, double[] temp,
            double[] y, double[] x, double[] ys, double[] xs,
            t_Run ramp, t_Run prev, int hasPrev, t_Run next, int hasNext)
        {
            double t0;
            double t1;
            double dt;
            double rate;
            DateTime leave;
            DateTime arrive;
            string dir;
            t0 = (hasPrev == 1) ? SliceMed(temp, prev.A, prev.B) : EndMed(ts, temp, ramp.A, ramp.B, 0);
            t1 = (hasNext == 1) ? SliceMed(temp, next.A, next.B) : EndMed(ts, temp, ramp.A, ramp.B, 1);
            leave = ts[ramp.A];
            arrive = (hasNext == 1) ? ts[next.A].AddSeconds(-20.0) : ts[ramp.B - 1];
            if (arrive < leave)
            {
                arrive = ts[ramp.B - 1];
            }
            dt = (arrive - leave).TotalSeconds;
            if (dt < 1.0)
            {
                dt = (ts[ramp.B - 1] - ts[ramp.A]).TotalSeconds;
            }
            if (dt < 1.0)
            {
                dt = 1.0;
            }
            rate = (t1 - t0) / (dt / 60.0);
            dir = (t1 >= t0) ? "升温" : "降温";
            sb.Append("\r\n滞后 ").Append(idx.ToString(CultureInfo.InvariantCulture)).Append("  ").Append(dir).Append("  ");
            sb.Append(leave.ToString("HH:mm:ss", CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(arrive.ToString("HH:mm:ss", CultureInfo.InvariantCulture)).Append("\r\n");
            if (Math.Abs(t1 - t0) < 0.10)
            {
                sb.Append("温度抖动 ").Append(FmtNum(t0, "0.00")).Append(" → ").Append(FmtNum(t1, "0.00"));
                sb.Append(" ℃，幅度不到 0.1℃，未按滞后计算。\r\n");
                return;
            }
            sb.Append("温度 ").Append(FmtNum(t0, "0.00")).Append(" → ").Append(FmtNum(t1, "0.00")).Append(" ℃");
            sb.Append("  幅度 ").Append(FmtSigned(t1 - t0, "0.00")).Append(" ℃");
            sb.Append("  用时 ").Append(dt.ToString("0", CultureInfo.InvariantCulture)).Append(" s");
            sb.Append("  速度 ").Append(FmtSigned(rate, "0.00")).Append(" ℃/min\r\n");
            WriteLagSeries(sb, "浓度", ts, conc, prev, hasPrev, next, hasNext, ramp, leave, arrive, rate, "0.00", 0.05, "ppm每℃/min");
            WriteLagPair(sb, "参考Δ", "测量Δ", ts, y, x, prev, hasPrev, next, hasNext, ramp, leave, arrive, rate, "0");
            WriteLagPair(sb, "参考补偿Δ", "测量补偿Δ", ts, ys, xs, prev, hasPrev, next, hasNext, ramp, leave, arrive, rate, "0.0");
        }

        private static void WriteLagPair(StringBuilder sb, string yn, string xn, DateTime[] ts, double[] y, double[] x,
            t_Run prev, int hasPrev, t_Run next, int hasNext, t_Run ramp, DateTime leave, DateTime arrive, double rate, string fmt)
        {
            if ((y == null) || (x == null))
            {
                return;
            }
            WriteLagSeries(sb, yn, ts, y, prev, hasPrev, next, hasNext, ramp, leave, arrive, rate, fmt, 1.0, "count每℃/min");
            WriteLagSeries(sb, xn, ts, x, prev, hasPrev, next, hasNext, ramp, leave, arrive, rate, fmt, 1.0, "count每℃/min");
        }

        private static void WriteLagSeries(StringBuilder sb, string name, DateTime[] ts, double[] v,
            t_Run prev, int hasPrev, t_Run next, int hasNext, t_Run ramp,
            DateTime leave, DateTime arrive, double rate, string fmt, double minBand, string unit)
        {
            double[] sorted;
            double baseline;
            double band;
            double peak;
            double nextMed;
            int peakAt;
            int back;
            int from;
            int to;
            baseline = (hasPrev == 1) ? SliceMed(v, prev.A, prev.B) : EndMed(ts, v, ramp.A, ramp.B, 0);
            sorted = (hasPrev == 1) ? SliceSort(v, prev.A, prev.B) : null;
            band = BandHalf(sorted, minBand);
            from = ramp.A;
            to = (hasNext == 1) ? next.B : ramp.B;
            peakAt = PeakIdx(v, from, to, baseline);
            if (peakAt < 0)
            {
                sb.Append(name).Append("  没有有效点\r\n");
                return;
            }
            peak = v[peakAt];
            sb.Append(name).Append("  基线 ").Append(FmtNum(baseline, fmt));
            sb.Append("  峰值 ").Append(FmtNum(peak, fmt));
            sb.Append("  冲高 ").Append(FmtSigned(peak - baseline, fmt));
            sb.Append("  晚于开始 ").Append((ts[peakAt] - leave).TotalSeconds.ToString("0", CultureInfo.InvariantCulture)).Append(" s");
            sb.Append("  晚于到位 ").Append((ts[peakAt] - arrive).TotalSeconds.ToString("0", CultureInfo.InvariantCulture)).Append(" s\r\n");
            if (Math.Abs(rate) < 0.05)
            {
                sb.Append("  速度太小，不除\r\n");
            }
            else
            {
                sb.Append("  冲高/速度 ").Append(FmtSigned((peak - baseline) / rate, "0.00")).Append(" ").Append(unit).Append("\r\n");
            }
            if (hasNext != 1)
            {
                sb.Append("  温度尚未重新走平\r\n");
                return;
            }
            nextMed = SliceMed(v, next.A, next.B);
            if (Math.Abs(nextMed - baseline) <= band)
            {
                back = BackIdx(ts, v, next.A, next.B, baseline, band);
                if (back < 0)
                {
                    sb.Append("  走平后回到基线\r\n");
                }
                else
                {
                    sb.Append("  走平后 ").Append((ts[back] - arrive).TotalSeconds.ToString("0", CultureInfo.InvariantCulture)).Append(" s 回到基线\r\n");
                }
            }
            else
            {
                sb.Append("  残留 ").Append(FmtSigned(nextMed - baseline, fmt)).Append("  未回到基线\r\n");
            }
        }

        private static void AppendHf(StringBuilder sb, DateTime[] ts, double[] v, int a, int b, string fmt, double chosen)
        {
            double[] res;
            double med;
            int i;
            int k;
            if ((ts[b - 1] - ts[a]).TotalSeconds < 20.0)
            {
                sb.Append("不足20秒，不减中值\r\n");
                return;
            }
            res = new double[b - a];
            k = 0;
            for (i = a; i < b; i++)
            {
                if (double.IsNaN(v[i]))
                {
                    continue;
                }
                med = WinMed(ts, v, i, a, b, 20.0);
                if (double.IsNaN(med))
                {
                    continue;
                }
                res[k] = v[i] - med;
                k++;
            }
            if (k < 2)
            {
                sb.Append("点不足\r\n");
                return;
            }
            Array.Resize(ref res, k);
            Array.Sort(res);
            sb.Append("中值 ").Append(res[k / 2].ToString(fmt, CultureInfo.InvariantCulture)).Append("\r\n");
            AppendListed(sb, res, fmt, chosen);
        }

        private static void AppendSliceBands(StringBuilder sb, double[] v, int a, int b, string fmt, double chosen)
        {
            double[] s;
            s = SliceSort(v, a, b);
            if ((s == null) || (s.Length < 2))
            {
                sb.Append("点不足\r\n");
                return;
            }
            sb.Append("中值 ").Append(s[s.Length / 2].ToString(fmt, CultureInfo.InvariantCulture)).Append("\r\n");
            AppendListed(sb, s, fmt, chosen);
        }

        private static void AppendSliceMatch(StringBuilder sb, double[] ch, double[] conc, int a, int b, string fmt, double chosen)
        {
            double[] c;
            double[] k;
            int i;
            int n;
            n = 0;
            for (i = a; i < b; i++)
            {
                if (!double.IsNaN(ch[i]) && !double.IsNaN(conc[i]))
                {
                    n++;
                }
            }
            if (n < 2)
            {
                sb.Append("点不足\r\n");
                return;
            }
            c = new double[n];
            k = new double[n];
            n = 0;
            for (i = a; i < b; i++)
            {
                if (double.IsNaN(ch[i]) || double.IsNaN(conc[i]))
                {
                    continue;
                }
                c[n] = ch[i];
                k[n] = conc[i];
                n++;
            }
            AppendMatch(sb, c, k, fmt, chosen);
        }

        private static void AppendListed(StringBuilder sb, double[] sorted, string fmt, double chosen)
        {
            AppendNoiseFmt(sb, sorted, 100, fmt);
            AppendNoiseFmt(sb, sorted, 99, fmt);
            AppendNoiseFmt(sb, sorted, 98, fmt);
            AppendNoiseFmt(sb, sorted, 97, fmt);
            AppendNoiseFmt(sb, sorted, 95, fmt);
            AppendNoiseFmt(sb, sorted, 90, fmt);
            if (IsListedNoise(chosen.ToString("0.##", CultureInfo.InvariantCulture)) != 1)
            {
                sb.Append("选用 ");
                AppendNoiseFmt(sb, sorted, chosen, fmt);
            }
        }

        private static void AppendNoiseFmt(StringBuilder sb, double[] b, double pct, string fmt)
        {
            double tail;
            double lo;
            double hi;
            tail = (100.0 - pct) / 200.0;
            lo = NoiseAt(b, tail);
            hi = NoiseAt(b, 1.0 - tail);
            sb.Append(pct.ToString("0.##", CultureInfo.InvariantCulture)).Append("%  ");
            sb.Append(lo.ToString(fmt, CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(hi.ToString(fmt, CultureInfo.InvariantCulture)).Append("  宽 ");
            sb.Append((hi - lo).ToString(fmt, CultureInfo.InvariantCulture)).Append("\r\n");
        }

        private static void AppendMatch(StringBuilder sb, double[] ch, double[] conc, string fmt, double chosen)
        {
            AppendOneMatch(sb, ch, conc, 100, fmt);
            AppendOneMatch(sb, ch, conc, 99, fmt);
            AppendOneMatch(sb, ch, conc, 98, fmt);
            AppendOneMatch(sb, ch, conc, 97, fmt);
            AppendOneMatch(sb, ch, conc, 95, fmt);
            AppendOneMatch(sb, ch, conc, 90, fmt);
            if (IsListedNoise(chosen.ToString("0.##", CultureInfo.InvariantCulture)) != 1)
            {
                sb.Append("选用 ");
                AppendOneMatch(sb, ch, conc, chosen, fmt);
            }
        }

        private static void AppendOneMatch(StringBuilder sb, double[] ch, double[] conc, double pct, string fmt)
        {
            double[] sorted;
            double[] hit;
            double tail;
            double lo;
            double hi;
            int i;
            int k;
            sorted = (double[])ch.Clone();
            Array.Sort(sorted);
            tail = (100.0 - pct) / 200.0;
            lo = NoiseAt(sorted, tail);
            hi = NoiseAt(sorted, 1.0 - tail);
            hit = new double[ch.Length];
            k = 0;
            for (i = 0; i < ch.Length; i++)
            {
                if ((ch[i] >= lo) && (ch[i] <= hi) && !double.IsNaN(conc[i]))
                {
                    hit[k] = conc[i];
                    k++;
                }
            }
            if (k < 1)
            {
                return;
            }
            Array.Resize(ref hit, k);
            Array.Sort(hit);
            sb.Append(pct.ToString("0.##", CultureInfo.InvariantCulture)).Append("%  通道 ");
            sb.Append(lo.ToString(fmt, CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(hi.ToString(fmt, CultureInfo.InvariantCulture));
            sb.Append("  浓度中值 ").Append(hit[k / 2].ToString("0.00", CultureInfo.InvariantCulture));
            sb.Append("  ").Append(hit[0].ToString("0.00", CultureInfo.InvariantCulture)).Append(" ~ ");
            sb.Append(hit[k - 1].ToString("0.00", CultureInfo.InvariantCulture));
            sb.Append("  宽 ").Append((hit[k - 1] - hit[0]).ToString("0.00", CultureInfo.InvariantCulture)).Append("\r\n");
        }

        private int TakeChart(out DateTime[] ts, out double[] conc, out double[] temp,
            out double[] y, out double[] x, out double[] ys, out double[] xs, out double[] tec)
        {
            t_MonitorBuf m;
            int n;
            int raw;
            int star;
            int nAll;
            ts = null;
            conc = null;
            temp = null;
            y = null;
            x = null;
            ys = null;
            xs = null;
            tec = null;
            m = Hub.State.Monitor;
            raw = (ChartOn(ChkShowPa0d) && ChartOn(ChkShowPa1d) && (m.Pa0 != null) && (m.Pa1 != null)) ? 1 : 0;
            star = (ChartOn(ChkShowPa0s) && ChartOn(ChkShowPa1s) && (m.Pa0Star != null) && (m.Pa1Star != null)) ? 1 : 0;
            lock (Hub.State.DataLock)
            {
                nAll = (m.TimeStamps == null) ? 0 : m.TimeStamps.Count;
                n = nAll;
                n = ((m.Concentration == null) || (m.Concentration.Count < n)) ? ((m.Concentration == null) ? 0 : m.Concentration.Count) : n;
                n = ((m.Temperature == null) || (m.Temperature.Count < n)) ? ((m.Temperature == null) ? 0 : m.Temperature.Count) : n;
                if ((raw == 1) && (m.Pa0.Count < n))
                {
                    n = m.Pa0.Count;
                }
                if ((raw == 1) && (m.Pa1.Count < n))
                {
                    n = m.Pa1.Count;
                }
                if ((star == 1) && (m.Pa0Star.Count < n))
                {
                    n = m.Pa0Star.Count;
                }
                if ((star == 1) && (m.Pa1Star.Count < n))
                {
                    n = m.Pa1Star.Count;
                }
                if ((TrendLive != null) && (n > TrendLive.Cap))
                {
                    n = TrendLive.Cap;
                }
                if (n < 2)
                {
                    return 0;
                }
                ts = CopyTime(m.TimeStamps, n);
                conc = CopyTail(m.Concentration, n);
                temp = CopyTail(m.Temperature, n);
                if (raw == 1)
                {
                    y = CopyDelta(m.Pa0, n);
                    x = CopyDelta(m.Pa1, n);
                }
                if (star == 1)
                {
                    ys = CopyDelta(m.Pa0Star, n);
                    xs = CopyDelta(m.Pa1Star, n);
                }
                if ((m.TecTemp != null) && (m.TecTemp.Count >= nAll) && (nAll >= n))
                {
                    tec = CopyTail(m.TecTemp, n);
                }
            }
            return n;
        }

        private static DateTime[] CopyTime(RingBuffer<DateTime> src, int n)
        {
            DateTime[] d;
            int i;
            int a;
            d = new DateTime[n];
            a = src.Count - n;
            for (i = 0; i < n; i++)
            {
                d[i] = src[a + i];
            }
            return d;
        }

        private static double[] CopyTail(RingBuffer<double> src, int n)
        {
            double[] d;
            int i;
            int a;
            d = new double[n];
            a = src.Count - n;
            for (i = 0; i < n; i++)
            {
                d[i] = src[a + i];
            }
            return d;
        }

        private static double[] CopyDelta(RingBuffer<double> src, int n)
        {
            double[] d;
            double b0;
            int i;
            int a;
            d = new double[n];
            a = src.Count - n;
            b0 = double.NaN;
            for (i = 0; i < n; i++)
            {
                d[i] = src[a + i];
                if (double.IsNaN(b0) && !double.IsNaN(d[i]))
                {
                    b0 = d[i];
                }
                d[i] = (double.IsNaN(d[i]) || double.IsNaN(b0)) ? double.NaN : (d[i] - b0);
            }
            return d;
        }

        private static int[] FlatMarks(DateTime[] ts, double[] temp, int n)
        {
            int[] f;
            int i;
            int L;
            int known;
            double sec;
            double lo;
            double hi;
            f = new int[n];
            L = 0;
            known = -1;
            for (i = 0; i < n; i++)
            {
                while ((L < i) && ((ts[i] - ts[L]).TotalSeconds > 20.0))
                {
                    L++;
                }
                sec = (ts[i] - ts[L]).TotalSeconds;
                if ((sec < 20.0) || double.IsNaN(temp[i]))
                {
                    f[i] = -1;
                }
                else
                {
                    TempSpan(temp, L, i, out lo, out hi);
                    f[i] = ((hi - lo) <= 0.05) ? 1 : 0;
                    if (known < 0)
                    {
                        known = i;
                    }
                }
            }
            if (known >= 0)
            {
                for (i = 0; i < known; i++)
                {
                    f[i] = f[known];
                }
            }
            for (i = n - 1; i >= 0; i--)
            {
                if (f[i] < 0)
                {
                    f[i] = (i + 1 < n) ? f[i + 1] : 1;
                }
            }
            AbsorbFlat(ts, temp, f, n);
            return f;
        }

        private static void AbsorbFlat(DateTime[] ts, double[] temp, int[] f, int n)
        {
            int i;
            int j;
            double a;
            double b;
            i = 0;
            while (i < n)
            {
                j = i + 1;
                while ((j < n) && (f[j] == f[i]))
                {
                    j++;
                }
                if (f[i] == 0)
                {
                    double lo;
                    double hi;
                    a = PrevLevel(ts, temp, i);
                    b = EndMed(ts, temp, i, j, 1);
                    TempSpan(temp, i, j - 1, out lo, out hi);
                    if ((Math.Abs(b - a) <= 0.30) && ((hi - lo) <= 0.30))
                    {
                        Fill(f, i, j, 1);
                    }
                }
                i = j;
            }
            i = 0;
            while (i < n)
            {
                j = i + 1;
                while ((j < n) && (f[j] == f[i]))
                {
                    j++;
                }
                if ((f[i] == 1) && (i > 0) && (j < n) && ((ts[j - 1] - ts[i]).TotalSeconds < 20.0))
                {
                    Fill(f, i, j, 0);
                }
                i = j;
            }
        }

        private static void Fill(int[] f, int a, int b, int v)
        {
            int i;
            for (i = a; i < b; i++)
            {
                f[i] = v;
            }
        }

        private static List<t_Run> MakeRuns(int[] f, int n)
        {
            List<t_Run> xs;
            t_Run r;
            int i;
            int j;
            xs = new List<t_Run>();
            i = 0;
            while (i < n)
            {
                j = i + 1;
                while ((j < n) && (f[j] == f[i]))
                {
                    j++;
                }
                r = new t_Run();
                r.A = i;
                r.B = j;
                r.Flat = f[i];
                xs.Add(r);
                i = j;
            }
            return xs;
        }

        private static void TempSpan(double[] t, int a, int b, out double lo, out double hi)
        {
            int i;
            lo = double.NaN;
            hi = double.NaN;
            for (i = a; i <= b; i++)
            {
                if (double.IsNaN(t[i]))
                {
                    continue;
                }
                if (double.IsNaN(lo) || (t[i] < lo))
                {
                    lo = t[i];
                }
                if (double.IsNaN(hi) || (t[i] > hi))
                {
                    hi = t[i];
                }
            }
            if (double.IsNaN(lo))
            {
                lo = 0.0;
                hi = 0.0;
            }
        }

        private static double SliceMed(double[] v, int a, int b)
        {
            double[] s;
            if (v == null)
            {
                return double.NaN;
            }
            s = SliceSort(v, a, b);
            if ((s == null) || (s.Length < 1))
            {
                return double.NaN;
            }
            return s[s.Length / 2];
        }

        private static double[] SliceSort(double[] v, int a, int b)
        {
            double[] s;
            int i;
            int k;
            if ((v == null) || (b <= a) || (a < 0) || (b > v.Length))
            {
                return null;
            }
            s = new double[b - a];
            k = 0;
            for (i = a; i < b; i++)
            {
                if (!double.IsNaN(v[i]))
                {
                    s[k] = v[i];
                    k++;
                }
            }
            if (k < 1)
            {
                return null;
            }
            Array.Resize(ref s, k);
            Array.Sort(s);
            return s;
        }

        /* 台阶前一档的温度。快台阶在段内已经是新温度，不能只比段内两头。 */
        private static double PrevLevel(DateTime[] ts, double[] temp, int i)
        {
            int k;
            if (i <= 0)
            {
                return double.NaN;
            }
            k = i - 1;
            while ((k > 0) && ((ts[i - 1] - ts[k]).TotalSeconds < 20.0))
            {
                k--;
            }
            return SliceMed(temp, k, i);
        }

        private static double EndMed(DateTime[] ts, double[] v, int a, int b, int tail)
        {
            int i;
            int j;
            if (b <= a)
            {
                return double.NaN;
            }
            if (tail == 1)
            {
                i = b - 1;
                while ((i > a) && ((ts[b - 1] - ts[i]).TotalSeconds < 5.0))
                {
                    i--;
                }
                return SliceMed(v, i, b);
            }
            j = a;
            while ((j < b) && ((ts[j] - ts[a]).TotalSeconds < 5.0))
            {
                j++;
            }
            if (j < b)
            {
                j++;
            }
            return SliceMed(v, a, j);
        }

        private static double WinMed(DateTime[] ts, double[] v, int i, int a, int b, double sec)
        {
            double[] s;
            int k;
            int n;
            int p;
            n = 0;
            for (k = a; k <= i; k++)
            {
                if (((ts[i] - ts[k]).TotalSeconds <= sec) && !double.IsNaN(v[k]))
                {
                    n++;
                }
            }
            if (n < 1)
            {
                return double.NaN;
            }
            s = new double[n];
            p = 0;
            for (k = a; k <= i; k++)
            {
                if (((ts[i] - ts[k]).TotalSeconds <= sec) && !double.IsNaN(v[k]))
                {
                    s[p] = v[k];
                    p++;
                }
            }
            Array.Sort(s);
            return s[p / 2];
        }

        private static double BandHalf(double[] sorted, double minBand)
        {
            double w;
            if ((sorted == null) || (sorted.Length < 2))
            {
                return minBand;
            }
            w = (NoiseAt(sorted, 0.975) - NoiseAt(sorted, 0.025)) / 2.0;
            return (w < minBand) ? minBand : w;
        }

        private static int PeakIdx(double[] v, int a, int b, double baseline)
        {
            int i;
            int best;
            double d;
            double bd;
            best = -1;
            bd = -1.0;
            if (double.IsNaN(baseline))
            {
                return -1;
            }
            for (i = a; i < b; i++)
            {
                if (double.IsNaN(v[i]))
                {
                    continue;
                }
                d = Math.Abs(v[i] - baseline);
                if (d > bd)
                {
                    bd = d;
                    best = i;
                }
            }
            return best;
        }

        private static int BackIdx(DateTime[] ts, double[] v, int a, int b, double baseline, double band)
        {
            int i;
            int k;
            int ok;
            int last;
            for (i = a; i < b; i++)
            {
                ok = 1;
                last = i;
                k = i;
                while ((k < b) && ((ts[k] - ts[i]).TotalSeconds <= 20.0))
                {
                    last = k;
                    if (double.IsNaN(v[k]) || (Math.Abs(v[k] - baseline) > band))
                    {
                        ok = 0;
                        break;
                    }
                    k++;
                }
                if ((ok == 1) && ((ts[last] - ts[i]).TotalSeconds >= 20.0))
                {
                    return i;
                }
            }
            return -1;
        }

        private static string FmtSigned(double v, string fmt)
        {
            if (double.IsNaN(v))
            {
                return "—";
            }
            return v.ToString("+" + fmt + ";-" + fmt + ";0", CultureInfo.InvariantCulture);
        }

        private static string FmtNum(double v, string fmt)
        {
            if (double.IsNaN(v))
            {
                return "—";
            }
            return v.ToString(fmt, CultureInfo.InvariantCulture);
        }

        private void AppendChParams(StringBuilder sb, t_MonitorBuf m)
        {
            sb.Append("\r\n相关参数\r\n");
            sb.Append("T0 ").Append(m.ChT0.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ℃\r\n");
            sb.Append("参考 Y25 ").Append(m.Pa0Y0.ToString("0.0", CultureInfo.InvariantCulture));
            sb.Append("  m ").Append(m.Pa0K1.ToString("G6", CultureInfo.InvariantCulture));
            sb.Append("  n ").Append(m.Pa0K2.ToString("G6", CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("测量 X25 ").Append(m.Pa1X0.ToString("0.0", CultureInfo.InvariantCulture));
            sb.Append("  a ").Append(m.Pa1K1.ToString("G6", CultureInfo.InvariantCulture));
            sb.Append("  b ").Append(m.Pa1K2.ToString("G6", CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("ZERO ").Append(m.FaRZero.ToString("0.0000", CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("浓度 a ").Append(m.FaFitA.ToString("G6", CultureInfo.InvariantCulture));
            sb.Append("  b ").Append(m.FaFitB.ToString("G6", CultureInfo.InvariantCulture));
            sb.Append("  c ").Append(m.FaK0.ToString("G6", CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("当前 浓度 ").Append(FmtNum(m.PendingConc, "0.00"));
            sb.Append("  比值 ").Append(FmtNum(m.PendingRatio, "0.0000"));
            sb.Append("  FA ").Append(FmtNum(m.PendingFa, "0.0000"));
            sb.Append("  温度 ").Append(FmtNum(m.PendingTemp, "0.00")).Append("\r\n");
        }
    }
}
