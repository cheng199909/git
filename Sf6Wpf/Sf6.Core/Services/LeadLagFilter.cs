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
    }
}
