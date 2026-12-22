using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace ModbusASCIIClient.Services
{
    public sealed class t_FacDriftWin
    {
        public double Start = double.NaN;
        public double End = double.NaN;
        public double Max = double.NaN;
        public double Min = double.NaN;
        public double Temp = double.NaN;
    }

    public sealed class t_FacShot
    {
        public DateTime At;
        public double Gas = double.NaN;
        public double Conc = double.NaN;
        public double Temp = double.NaN;
        public double Sig = double.NaN;
        public double Ref = double.NaN;
        public double Fa = double.NaN;
        public double T90 = double.NaN;
        public string Note = "";
    }

    public sealed class t_FacBook
    {
        public string DocNo = "";
        public string Model = "";
        public string Pn = "";
        public string Sn = "";
        public string Addr = "";
        public string Ver = "";
        public string User = "";
        public DateTime Day = DateTime.Today;
        public double InspTemp = double.NaN;
        public bool DoDrift = true;
        public string Look1 = "合格";
        public string Look2 = "合格";
        public string Look3 = "合格";
        public string ZeroCal = "合格";
        public string SpanCal = "合格";
        public t_FacShot Fa0 = new t_FacShot();
        public t_FacShot FaSpan = new t_FacShot();
        public t_FacDriftWin Drift3 = new t_FacDriftWin();
        public t_FacDriftWin Drift30 = new t_FacDriftWin();
        public double[,] Ind = new double[8, 3];
        public double[] Rpt = new double[6];
        public double[] Stab0 = new double[3];
        public double[] StabFs = new double[3];
        public double[] T90 = new double[3];
        public double[,] DriftZero = new double[3, 3];
        public double[,] DriftSpan = new double[3, 3];
        public double[] DriftZeroT = new double[3];
        public double[] DriftSpanT = new double[3];
        public List<t_FacShot> Raw = new List<t_FacShot>();

        public t_FacBook()
        {
            FillNa(Ind);
            FillNa(Rpt);
            FillNa(Stab0);
            FillNa(StabFs);
            FillNa(T90);
            FillNa(DriftZero);
            FillNa(DriftSpan);
            FillNa(DriftZeroT);
            FillNa(DriftSpanT);
        }

        private static void FillNa(double[] a)
        {
            int i;
            for (i = 0; i < a.Length; i++)
            {
                a[i] = double.NaN;
            }
        }

        private static void FillNa(double[,] a)
        {
            int i;
            int j;
            for (i = 0; i < a.GetLength(0); i++)
            {
                for (j = 0; j < a.GetLength(1); j++)
                {
                    a[i, j] = double.NaN;
                }
            }
        }
    }

    /* 复制出厂模板，只改黄色填写格，公式留给 Excel 打开后重算。 */
    public static class FactoryReportXlsx
    {
        public static string FindTemplate()
        {
            string[] cands;
            int i;
            string dir;
            dir = AppDomain.CurrentDomain.BaseDirectory;
            cands = new string[]
            {
                Path.Combine(dir, "templates", "红外传感器出厂检验报告模板.xlsx"),
                Path.Combine(dir, "红外传感器出厂检验报告模板.xlsx"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "红外传感器出厂检验报告模板.xlsx"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "SF6 - APP-0720 - 副本", "Sf6Wpf", "templates", "红外传感器出厂检验报告模板.xlsx")
            };
            for (i = 0; i < cands.Length; i++)
            {
                if (File.Exists(cands[i]))
                {
                    return cands[i];
                }
            }
            return "";
        }

        public static void Write(string template, string dest, t_FacBook book)
        {
            string tmp;
            if ((book == null) || string.IsNullOrEmpty(template) || !File.Exists(template))
            {
                throw new InvalidOperationException("找不到出厂检验报告模板");
            }
            tmp = dest + ".tmp";
            File.Copy(template, tmp, true);
            using (ZipArchive zip = ZipFile.Open(tmp, ZipArchiveMode.Update))
            {
                PatchSheet(zip, "xl/worksheets/sheet1.xml", ReportCells(book));
                PatchSheet(zip, "xl/worksheets/sheet3.xml", RawCells(book));
                PatchSheet(zip, "xl/worksheets/sheet4.xml", DriftCells(book));
            }
            if (File.Exists(dest))
            {
                File.Delete(dest);
            }
            File.Move(tmp, dest);
        }

        private static Dictionary<string, t_Cell> ReportCells(t_FacBook b)
        {
            Dictionary<string, t_Cell> d = new Dictionary<string, t_Cell>();
            int i;
            int k;
            PutS(d, "C2", b.DocNo);
            PutS(d, "B3", b.Model);
            PutS(d, "F3", b.Pn);
            PutS(d, "H3", b.Sn);
            PutS(d, "H4", b.Addr);
            PutS(d, "B5", b.Ver);
            PutN(d, "F5", b.InspTemp);
            PutS(d, "B6", b.DoDrift ? "是" : "否");
            PutS(d, "F6", b.User);
            PutD(d, "H6", b.Day);
            PutS(d, "H9", b.Look1);
            PutS(d, "H10", b.Look2);
            PutS(d, "H11", b.Look3);
            PutN(d, "B15", b.Fa0.Sig);
            PutN(d, "D15", b.Fa0.Ref);
            PutN(d, "H15", b.Fa0.Fa);
            PutS(d, "J15", b.ZeroCal);
            PutN(d, "B16", b.FaSpan.Sig);
            PutN(d, "D16", b.FaSpan.Ref);
            PutN(d, "H16", b.FaSpan.Fa);
            PutS(d, "J16", b.SpanCal);
            PutDrift(d, 21, b.Drift3);
            PutDrift(d, 22, b.Drift30);
            for (i = 0; i < 8; i++)
            {
                for (k = 0; k < 3; k++)
                {
                    PutN(d, Col(3 + k) + (25 + i).ToString(CultureInfo.InvariantCulture), b.Ind[i, k]);
                }
            }
            for (k = 0; k < 6; k++)
            {
                PutN(d, Col(1 + k) + "37", b.Rpt[k]);
            }
            for (k = 0; k < 3; k++)
            {
                PutN(d, Col(3 + k) + "40", b.Stab0[k]);
                PutN(d, Col(3 + k) + "41", b.StabFs[k]);
                PutN(d, Col(5 + k) + "44", b.T90[k]);
            }
            return d;
        }

        private static Dictionary<string, t_Cell> DriftCells(t_FacBook b)
        {
            Dictionary<string, t_Cell> d = new Dictionary<string, t_Cell>();
            int i;
            int k;
            int[] zRows = new int[] { 7, 8, 9 };
            int[] sRows = new int[] { 14, 15, 16 };
            if (!b.DoDrift)
            {
                return d;
            }
            for (i = 0; i < 3; i++)
            {
                for (k = 0; k < 3; k++)
                {
                    PutN(d, Col(2 + k) + zRows[i].ToString(CultureInfo.InvariantCulture), b.DriftZero[i, k]);
                    PutN(d, Col(2 + k) + sRows[i].ToString(CultureInfo.InvariantCulture), b.DriftSpan[i, k]);
                }
                PutN(d, "J" + zRows[i].ToString(CultureInfo.InvariantCulture), b.DriftZeroT[i]);
                PutN(d, "J" + sRows[i].ToString(CultureInfo.InvariantCulture), b.DriftSpanT[i]);
            }
            return d;
        }

        private static Dictionary<string, t_Cell> RawCells(t_FacBook b)
        {
            Dictionary<string, t_Cell> d = new Dictionary<string, t_Cell>();
            int i;
            int r;
            t_FacShot s;
            r = 3;
            for (i = 0; i < b.Raw.Count && r <= 62; i++)
            {
                s = b.Raw[i];
                PutS(d, "E" + r.ToString(CultureInfo.InvariantCulture),
                    s.At.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                PutN(d, "F" + r.ToString(CultureInfo.InvariantCulture), s.Temp);
                PutN(d, "G" + r.ToString(CultureInfo.InvariantCulture), s.Conc);
                PutN(d, "H" + r.ToString(CultureInfo.InvariantCulture), s.Sig);
                PutN(d, "I" + r.ToString(CultureInfo.InvariantCulture), s.Ref);
                PutN(d, "J" + r.ToString(CultureInfo.InvariantCulture), s.Fa);
                PutN(d, "K" + r.ToString(CultureInfo.InvariantCulture), s.T90);
                if (!string.IsNullOrEmpty(s.Note))
                {
                    PutS(d, "L" + r.ToString(CultureInfo.InvariantCulture), s.Note);
                }
                if (!double.IsNaN(s.Gas))
                {
                    PutN(d, "C" + r.ToString(CultureInfo.InvariantCulture), s.Gas);
                }
                r++;
            }
            return d;
        }

        private static void PutDrift(Dictionary<string, t_Cell> d, int row, t_FacDriftWin w)
        {
            string r = row.ToString(CultureInfo.InvariantCulture);
            PutN(d, "B" + r, w.Start);
            PutN(d, "C" + r, w.End);
            PutN(d, "D" + r, w.Max);
            PutN(d, "E" + r, w.Min);
            PutN(d, "H" + r, w.Temp);
        }

        private static void PutN(Dictionary<string, t_Cell> d, string addr, double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v))
            {
                return;
            }
            d[addr] = new t_Cell { Kind = 1, Num = v };
        }

        private static void PutS(Dictionary<string, t_Cell> d, string addr, string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return;
            }
            d[addr] = new t_Cell { Kind = 2, Text = s };
        }

        private static void PutD(Dictionary<string, t_Cell> d, string addr, DateTime day)
        {
            d[addr] = new t_Cell { Kind = 1, Num = day.Date.ToOADate() };
        }

        private static string Col(int n)
        {
            return ((char)('A' + n - 1)).ToString();
        }

        private static void PatchSheet(ZipArchive zip, string name, Dictionary<string, t_Cell> cells)
        {
            ZipArchiveEntry ent;
            string xml;
            ent = zip.GetEntry(name);
            if (ent == null)
            {
                throw new InvalidOperationException("模板缺 " + name);
            }
            using (StreamReader rd = new StreamReader(ent.Open(), Encoding.UTF8))
            {
                xml = rd.ReadToEnd();
            }
            foreach (KeyValuePair<string, t_Cell> kv in cells)
            {
                xml = SetCell(xml, kv.Key, kv.Value);
            }
            ent.Delete();
            ent = zip.CreateEntry(name);
            using (StreamWriter wr = new StreamWriter(ent.Open(), new UTF8Encoding(false)))
            {
                wr.Write(xml);
            }
        }

        private static string SetCell(string xml, string addr, t_Cell cell)
        {
            string pat;
            Match m;
            string style;
            string neu;
            pat = "<c r=\"" + addr + "\"[^>]*(?:/>|>.*?</c>)";
            m = Regex.Match(xml, pat, RegexOptions.Singleline);
            if (!m.Success)
            {
                return xml;
            }
            style = "";
            Match sm = Regex.Match(m.Value, " s=\"[^\"]+\"");
            if (sm.Success)
            {
                style = sm.Value;
            }
            if (cell.Kind == 2)
            {
                neu = "<c r=\"" + addr + "\"" + style + " t=\"inlineStr\"><is><t>"
                    + XmlEsc(cell.Text) + "</t></is></c>";
            }
            else
            {
                neu = "<c r=\"" + addr + "\"" + style + " t=\"n\"><v>"
                    + cell.Num.ToString("G15", CultureInfo.InvariantCulture) + "</v></c>";
            }
            return xml.Substring(0, m.Index) + neu + xml.Substring(m.Index + m.Length);
        }

        private static string XmlEsc(string s)
        {
            if (s == null)
            {
                return "";
            }
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private sealed class t_Cell
        {
            public int Kind;
            public double Num;
            public string Text;
        }
    }
}
