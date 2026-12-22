using System;

namespace ModbusASCIIClient.Services
{
    /* 出厂检验四款型号：量程、浓度档、重复性用气、T90 限值。 */
    public sealed class t_FacModel
    {
        public string Code;
        public string Name;
        public int CavityMm;
        public double FsPpm;
        public double LodPpm;
        public double T90Lim;
        public double Drift10;
        public double RptGas;
        public double T90Gas;
        public double SpanGas;
        public double[] Gases;
    }

    public static class FactoryReportSpec
    {
        public static readonly t_FacModel[] Models = new t_FacModel[]
        {
            Make("S46", "短/双量程 46mm", 46, 1000, 1.0, 2.0, 3.0, 500, 500, 1000,
                new double[] { 0, 20, 50, 100, 200, 500, 750, 1000 }),
            Make("M126", "中/双量程 126mm", 126, 1000, 0.5, 1.0, 3.0, 500, 500, 1000,
                new double[] { 0, 20, 50, 100, 200, 500, 750, 1000 }),
            Make("L50", "长/单量程 50ppm", 182, 50, 0.3, 2.0, 1.0, 25, 25, 50,
                new double[] { 0, 0.5, 1, 10, 20, 30, 40, 50 }),
            Make("L1000", "长/双量程 182mm", 182, 1000, 0.3, 2.0, 3.0, 500, 500, 1000,
                new double[] { 0, 20, 50, 100, 200, 500, 750, 1000 })
        };

        public static t_FacModel Find(string name)
        {
            int i;
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            for (i = 0; i < Models.Length; i++)
            {
                if (Models[i].Name == name)
                {
                    return Models[i];
                }
            }
            return null;
        }

        public static double AccLim(t_FacModel m, double gas)
        {
            if (m == null)
            {
                return double.NaN;
            }
            if (m.Code == "L50" || m.Code == "L1000")
            {
                return 1.0;
            }
            if (m.Code == "M126")
            {
                return (gas <= 100.0) ? 1.0 : 10.0;
            }
            return (gas <= 100.0) ? 1.5 : 10.0;
        }

        public static double PrecLim(t_FacModel m, double gas)
        {
            if (m == null)
            {
                return double.NaN;
            }
            if (m.Code == "L50")
            {
                return 0.3;
            }
            if (m.Code == "L1000")
            {
                if (gas <= 100.0) { return 0.3; }
                if (gas <= 500.0) { return 2.0; }
                return 1.5;
            }
            if (m.Code == "M126")
            {
                if (gas <= 100.0) { return 0.4; }
                if (gas <= 500.0) { return 1.5; }
                return 5.0;
            }
            if (gas <= 100.0) { return 1.0; }
            if (gas <= 500.0) { return 1.5; }
            return 3.0;
        }

        private static t_FacModel Make(string code, string name, int cav, double fs, double lod,
            double t90, double drift, double rpt, double t90g, double span, double[] gases)
        {
            t_FacModel m = new t_FacModel();
            m.Code = code;
            m.Name = name;
            m.CavityMm = cav;
            m.FsPpm = fs;
            m.LodPpm = lod;
            m.T90Lim = t90;
            m.Drift10 = drift;
            m.RptGas = rpt;
            m.T90Gas = t90g;
            m.SpanGas = span;
            m.Gases = gases;
            return m;
        }
    }
}
