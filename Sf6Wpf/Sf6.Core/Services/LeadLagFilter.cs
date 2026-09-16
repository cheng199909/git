using System;

namespace ModbusASCIIClient.Services
{
    /* 一阶超前/滞后：G(s)=(τz·s+1)/(τp·s+1)
     * τz>τp 超前（补偿传感器滞后）；τz<τp 滞后（平滑）；τz=τp 近似直通。 */
    public sealed class LeadLagFilter
    {
        private double PrevY;
        private double PrevX;
        private int Ready;

        public double TauZSec;
        public double TauPSec;

        public void Reset()
        {
            Ready = 0;
            PrevY = 0.0;
            PrevX = 0.0;
        }

        public double Step(double x, double dtSec)
        {
            double tz;
            double tp;
            double den;
            double y;
            double dt;

            dt = dtSec;
            switch (dt < 1.0e-4 ? 1 : 0)
            {
                case 1:
                    dt = 1.0e-4;
                    break;
                default:
                    break;
            }
            switch (Ready)
            {
                case 0:
                    Ready = 1;
                    PrevX = x;
                    PrevY = x;
                    y = x;
                    break;
                default:
                    tz = (TauZSec < 0.0) ? 0.0 : TauZSec;
                    tp = (TauPSec < 0.0) ? 0.0 : TauPSec;
                    den = tp + dt;
                    y = (tp * PrevY + (tz + dt) * x - tz * PrevX) / den;
                    PrevX = x;
                    PrevY = y;
                    break;
            }
            return y;
        }

        /* 对缓冲序列跑一遍；dtSec[i] 为点 i 相对 i-1 的间隔，i=0 忽略。 */
        public static void RunSeries(double tauZ, double tauP, double[] x, double[] dtSec, int n, double[] yOut)
        {
            LeadLagFilter f;
            int i;
            double dt;

            f = new LeadLagFilter();
            f.TauZSec = tauZ;
            f.TauPSec = tauP;
            f.Reset();
            for (i = 0; i < n; i++)
            {
                dt = (i == 0) ? 0.2 : dtSec[i];
                if (dt < 0.02) { dt = 0.02; }
                if (dt > 5.0) { dt = 5.0; }
                yOut[i] = f.Step(x[i], dt);
            }
        }
    }

    public sealed class t_LlFitAns
    {
        public int Ok;
        public double TauZ;
        public double TauP;
        public double PeakPp;
        public double Rmse;
        public int N;
        public string Msg = "";
    }

        /* 搜 τ：使 Apply(raw, Tll) 峰峰值最小（变温段温补最平）。 */
    public static class LeadLagFit
    {
        public static t_LlFitAns FitFlatConc(double[] raw, double[] irT, double[] dtSec, int n,
            double k, double t0)
        {
            return FitFlatConc(raw, irT, dtSec, n, TempCorr.ModeLin, k, 0.0, t0);
        }

        public static t_LlFitAns FitFlatConc(double[] raw, double[] irT, double[] dtSec, int n,
            int mode, double k1, double k2, double t0)
        {
            t_LlFitAns a;
            double[] tll;
            double[] tzList;
            double[] ratio;
            int iz;
            int ir;
            double tz;
            double tp;
            double pp;
            double bestPp;
            double bestTz;
            double bestTp;
            double mean;
            double sse;
            double v;
            int i;
            int hit;
            double mn;
            double mx;
            double c;

            a = new t_LlFitAns();
            a.N = n;
            switch (n < 20 ? 1 : 0)
            {
                case 1:
                    a.Msg = "点数不足，请先采集温度与浓度";
                    return a;
                default:
                    break;
            }
            tll = new double[n];
            tzList = new[] { 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 8.0, 10.0, 12.0, 15.0, 20.0 };
            ratio = new[] { 0.2, 0.3, 0.4, 0.5, 0.6, 0.75 };
            bestPp = 1.0e30;
            bestTz = 5.0;
            bestTp = 2.0;
            hit = 0;
            for (iz = 0; iz < tzList.Length; iz++)
            {
                tz = tzList[iz];
                for (ir = 0; ir < ratio.Length; ir++)
                {
                    tp = tz * ratio[ir];
                    if (tp < 0.05) { tp = 0.05; }
                    LeadLagFilter.RunSeries(tz, tp, irT, dtSec, n, tll);
                    mean = 0.0;
                    for (i = 0; i < n; i++)
                    {
                        mean += TempCorr.Apply(mode, raw[i], tll[i], t0, k1, k2);
                    }
                    mean /= n;
                    sse = 0.0;
                    mn = 1.0e30;
                    mx = -1.0e30;
                    for (i = 0; i < n; i++)
                    {
                        c = TempCorr.Apply(mode, raw[i], tll[i], t0, k1, k2);
                        v = c - mean;
                        sse += v * v;
                        if (c < mn) { mn = c; }
                        if (c > mx) { mx = c; }
                    }
                    pp = mx - mn;
                    switch (pp < bestPp ? 1 : 0)
                    {
                        case 1:
                            bestPp = pp;
                            bestTz = tz;
                            bestTp = tp;
                            a.Rmse = Math.Sqrt(sse / n);
                            hit = 1;
                            break;
                        default:
                            break;
                    }
                }
            }
            switch (hit)
            {
                case 1:
                    a.Ok = 1;
                    a.TauZ = bestTz;
                    a.TauP = bestTp;
                    a.PeakPp = bestPp;
                    a.Msg = "自动τ τz=" + bestTz.ToString("0.##") + "s τp=" + bestTp.ToString("0.##")
                        + "s 峰峰=" + bestPp.ToString("0.###") + " RMSE=" + a.Rmse.ToString("0.###")
                        + " n=" + n;
                    break;
                default:
                    a.Msg = "自动τ失败";
                    break;
            }
            return a;
        }
    }
}
