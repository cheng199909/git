using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ModbusASCIIClient.Models;
using Newtonsoft.Json;

namespace ModbusASCIIClient.Services
{
    public sealed class t_AiQual
    {
        /* 0绿 1黄 2红 */
        public int Level;
        public string Title = "";
        public string Detail = "";
        public string Redo = "";
    }

    public sealed class t_ProbeMemItem
    {
        public string Sn = "";
        public string At = "";
        public string Note = "";
        public string Qual = "";
        public string Twin = "";
        public double FaA;
        public double FaB;
        public double FaC;
        public double FaRmse = double.NaN;
        public double R25 = double.NaN;
    }

    /* AI 最强辅助：合格灯、残差孪生、探头记忆、现场报告。 */
    public static class AiBoost
    {
        public static t_AiQual Qual_Eval(t_DiagIn d, t_MonitorBuf m, string calSnap, string tecSnap)
        {
            t_AiQual q;
            List<string> bad;
            List<string> warn;
            List<string> ok;
            int dual;
            int flagBad;
            double rmse;
            q = new t_AiQual();
            bad = new List<string>();
            warn = new List<string>();
            ok = new List<string>();
            d = d ?? new t_DiagIn();
            switch (m == null ? 1 : 0)
            {
                case 1:
                    bad.Add("无监控缓冲");
                    q.Level = 2;
                    q.Title = "红·需处理";
                    q.Detail = Join("【异常】", bad);
                    q.Redo = "先开始监控";
                    return q;
                default:
                    break;
            }
            switch (d.Conn)
            {
                case 0:
                    bad.Add("探头未连接");
                    break;
                default:
                    ok.Add("探头已连接");
                    break;
            }
            switch (d.MonOn)
            {
                case 0:
                    warn.Add("监控未开");
                    break;
                default:
                    ok.Add("监控中");
                    break;
            }
            flagBad = FlagBad(d.Flag);
            switch (flagBad)
            {
                case 2:
                    bad.Add("FLAGS 严重异常: " + (d.FlagText ?? ""));
                    break;
                case 1:
                    warn.Add("FLAGS 注意: " + (d.FlagText ?? ""));
                    break;
                default:
                    ok.Add("FLAGS 正常");
                    break;
            }
            dual = ((d.EnMed || d.EnKal || d.EnMk || d.EnStd) && (d.Filt0065 == 1)) ? 1 : 0;
            switch (dual)
            {
                case 1:
                    warn.Add("双滤波：探头0065=滤波 且 上位机滤波开");
                    break;
                default:
                    ok.Add("无双滤波叠压");
                    break;
            }
            rmse = Twin_FaRmse(m);
            switch (double.IsNaN(rmse) ? 1 : 0)
            {
                case 1:
                    warn.Add("浓度 a/b/c 残差：无采点可评");
                    break;
                default:
                    switch (rmse > 5.0 ? 1 : (rmse > 1.5 ? 1 : 0))
                    {
                        case 1:
                            switch (rmse > 5.0 ? 1 : 0)
                            {
                                case 1:
                                    bad.Add("a/b/c 残差 RMSE=" + F(rmse) + " ppm（偏大，建议重做B）");
                                    break;
                                default:
                                    warn.Add("a/b/c 残差 RMSE=" + F(rmse) + " ppm（偏高）");
                                    break;
                            }
                            break;
                        default:
                            ok.Add("a/b/c 残差 RMSE=" + F(rmse) + " ppm");
                            break;
                    }
                    break;
            }
            switch (HasPoly(m) ? 1 : 0)
            {
                case 0:
                    warn.Add("尚未填入浓度多项式 a/b/c");
                    break;
                default:
                    ok.Add("已有 a/b/c");
                    break;
            }
            switch (HasCh(m) ? 1 : 0)
            {
                case 0:
                    warn.Add("通道温补系数未齐");
                    break;
                default:
                    ok.Add("通道系数已填");
                    break;
            }
            switch ((m.FaRZero > 0) ? 1 : 0)
            {
                case 0:
                    warn.Add("R0 未抓或为0");
                    break;
                default:
                    ok.Add("R0=" + F(m.FaRZero));
                    break;
            }
            switch ((d.NoiseZeroOk == 0) || (d.NoiseSpanOk == 0) ? 1 : 0)
            {
                case 1:
                    warn.Add("未记满度幅值，%FS 未定");
                    break;
                default:
                    ok.Add("噪声零气/满度幅值已记");
                    break;
            }
            switch ((d.WorkMode == 4) && (d.CoefOk == 0) ? 1 : 0)
            {
                case 1:
                    warn.Add("新寄存器系数未导入");
                    break;
                default:
                    break;
            }
            switch (string.IsNullOrEmpty(d.FacText) ? 1 : 0)
            {
                case 0:
                    ok.Add(Clip(d.FacText, 80));
                    break;
                default:
                    break;
            }
            switch (string.IsNullOrEmpty(calSnap) ? 1 : 0)
            {
                case 0:
                    ok.Add("向导: " + Clip(calSnap, 80));
                    break;
                default:
                    break;
            }
            switch (string.IsNullOrEmpty(tecSnap) ? 1 : 0)
            {
                case 0:
                    ok.Add("TEC: " + Clip(tecSnap, 60));
                    break;
                default:
                    break;
            }
            q.Level = (bad.Count > 0) ? 2 : ((warn.Count > 0) ? 1 : 0);
            q.Title = (q.Level == 2) ? "红·需处理" : ((q.Level == 1) ? "黄·需关注" : "绿·基本正常");
            q.Detail = Join("【异常】", bad) + Join("【注意】", warn) + Join("【正常】", ok);
            q.Redo = Twin_Redo(m, dual, flagBad, rmse);
            return q;
        }

        public static string Qual_Line(t_AiQual q)
        {
            q = q ?? new t_AiQual();
            return "【合格灯】" + q.Title + "\r\n" + q.Detail
                + (string.IsNullOrEmpty(q.Redo) ? "" : ("\r\n【建议重做】" + q.Redo));
        }

        public static string Twin_Pack(t_MonitorBuf m)
        {
            StringBuilder sb;
            double rmse;
            int i;
            double pred;
            double den;
            double err;
            t_FaFitPt pt;
            sb = new StringBuilder();
            sb.AppendLine("【残差孪生】用当前 a/b/c 反算标气点，对照实测。");
            switch (m == null ? 1 : 0)
            {
                case 1:
                    sb.AppendLine("无监控缓冲。");
                    return sb.ToString();
                default:
                    break;
            }
            switch (((m.FaFitPts == null) || (m.FaFitPts.Count < 1) || !HasPoly(m)) ? 1 : 0)
            {
                case 1:
                    sb.AppendLine("无采点或无 a/b/c，无法孪生。");
                    sb.AppendLine(Twin_Redo(m, 0, 0, double.NaN));
                    return sb.ToString();
                default:
                    break;
            }
            rmse = 0;
            for (i = 0; i < m.FaFitPts.Count; i++)
            {
                pt = m.FaFitPts[i];
                den = MonitorService.FaDens(m, pt.Temp);
                pred = ((((m.FaFitA * pt.FaP) + m.FaFitB) * pt.FaP) + m.FaK0) * pt.FaP;
                switch (double.IsNaN(den) ? 1 : 0)
                {
                    case 0:
                        pred = pred * den;
                        break;
                    default:
                        break;
                }
                err = pred - pt.Gas;
                rmse += err * err;
                sb.AppendLine("  " + F(pt.Gas) + " ppm → 反算 " + F(pred)
                    + "  残差 " + F(err) + " ppm");
            }
            rmse = Math.Sqrt(rmse / m.FaFitPts.Count);
            sb.AppendLine("RMSE=" + F(rmse) + " ppm");
            sb.AppendLine("【建议】" + Twin_Redo(m, 0, 0, rmse));
            return sb.ToString();
        }

        public static double Twin_FaRmse(t_MonitorBuf m)
        {
            int i;
            double pred;
            double den;
            double err;
            double s;
            t_FaFitPt pt;
            switch (m == null ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            switch (((m.FaFitPts == null) || (m.FaFitPts.Count < 1) || !HasPoly(m)) ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            s = 0;
            for (i = 0; i < m.FaFitPts.Count; i++)
            {
                pt = m.FaFitPts[i];
                den = MonitorService.FaDens(m, pt.Temp);
                pred = ((((m.FaFitA * pt.FaP) + m.FaFitB) * pt.FaP) + m.FaK0) * pt.FaP;
                switch (double.IsNaN(den) ? 1 : 0)
                {
                    case 0:
                        pred *= den;
                        break;
                    default:
                        break;
                }
                err = pred - pt.Gas;
                s += err * err;
            }
            return Math.Sqrt(s / m.FaFitPts.Count);
        }

        public static string Twin_Redo(t_MonitorBuf m, int dual, int flagBad, double rmse)
        {
            List<string> xs;
            xs = new List<string>();
            switch (flagBad >= 2 ? 1 : 0)
            {
                case 1:
                    xs.Add("先处理 FLAGS，勿标定");
                    break;
                default:
                    break;
            }
            switch (dual)
            {
                case 1:
                    xs.Add("先关双滤波（0065或上位机滤波二选一）");
                    break;
                default:
                    break;
            }
            switch ((m != null) && (m.FaRZero <= 0) ? 1 : 0)
            {
                case 1:
                    xs.Add("重做B：N2抓零R0");
                    break;
                default:
                    break;
            }
            switch ((!double.IsNaN(rmse)) && (rmse > 1.5) ? 1 : 0)
            {
                case 1:
                    xs.Add("只重做B（标气a/b/c）");
                    break;
                default:
                    break;
            }
            switch ((m != null) && !HasCh(m) ? 1 : 0)
            {
                case 1:
                    xs.Add("可只跑C（N2扫温通道）");
                    break;
                default:
                    break;
            }
            switch ((m != null) && !HasPoly(m) ? 1 : 0)
            {
                case 1:
                    xs.Add("缺a/b/c：跑B或手动拟合");
                    break;
                default:
                    break;
            }
            switch (xs.Count > 0 ? 1 : 0)
            {
                case 0:
                    return "暂无明显重做项；可本机结论复核。";
                default:
                    return string.Join("；", xs);
            }
        }

        public static string Rep_Build(string sn, t_AiQual q, string twin, string cal, string tec, string verdict, string alm, string sess)
        {
            StringBuilder sb;
            sb = new StringBuilder();
            sb.AppendLine("SF6 现场诊断报告");
            sb.AppendLine("时间=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("探头SN=" + (string.IsNullOrEmpty(sn) ? "(未知)" : sn));
            sb.AppendLine();
            sb.AppendLine(Qual_Line(q));
            sb.AppendLine();
            sb.AppendLine(twin ?? "");
            sb.AppendLine();
            sb.AppendLine("【向导】" + (cal ?? ""));
            sb.AppendLine("【TEC】" + (tec ?? ""));
            sb.AppendLine();
            sb.AppendLine(verdict ?? "");
            sb.AppendLine();
            sb.AppendLine("【告警】");
            sb.AppendLine(string.IsNullOrEmpty(alm) ? "(无)" : alm);
            sb.AppendLine();
            sb.AppendLine("【会话】");
            sb.AppendLine(string.IsNullOrEmpty(sess) ? "(无)" : sess);
            return sb.ToString();
        }

        public static string Mem_Path(string baseDir)
        {
            return Path.Combine(baseDir ?? ".", "probe_ai_mem.json");
        }

        public static List<t_ProbeMemItem> Mem_Load(string baseDir)
        {
            string path;
            List<t_ProbeMemItem> list;
            path = Mem_Path(baseDir);
            list = new List<t_ProbeMemItem>();
            switch (File.Exists(path) ? 1 : 0)
            {
                case 1:
                    try
                    {
                        list = JsonConvert.DeserializeObject<List<t_ProbeMemItem>>(File.ReadAllText(path, Encoding.UTF8))
                            ?? new List<t_ProbeMemItem>();
                    }
                    catch
                    {
                        list = new List<t_ProbeMemItem>();
                    }
                    break;
                default:
                    break;
            }
            return list;
        }

        public static void Mem_Save(string baseDir, List<t_ProbeMemItem> list)
        {
            string path;
            path = Mem_Path(baseDir);
            list = list ?? new List<t_ProbeMemItem>();
            switch (list.Count > 50 ? 1 : 0)
            {
                case 1:
                    list = list.GetRange(0, 50);
                    break;
                default:
                    break;
            }
            File.WriteAllText(path, JsonConvert.SerializeObject(list, Formatting.Indented), Encoding.UTF8);
        }

        public static void Mem_Push(string baseDir, t_ProbeMemItem item)
        {
            List<t_ProbeMemItem> list;
            list = Mem_Load(baseDir);
            item = item ?? new t_ProbeMemItem();
            item.At = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            list.Insert(0, item);
            Mem_Save(baseDir, list);
        }

        public static string Mem_Ctx(string baseDir, string sn, int max)
        {
            List<t_ProbeMemItem> list;
            StringBuilder sb;
            int i;
            int n;
            list = Mem_Load(baseDir);
            sb = new StringBuilder();
            sb.AppendLine("【探头记忆】SN=" + (string.IsNullOrEmpty(sn) ? "(当前未知)" : sn));
            n = 0;
            for (i = 0; i < list.Count; i++)
            {
                switch ((string.IsNullOrEmpty(sn) || string.Equals(list[i].Sn, sn, StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                {
                    case 1:
                        sb.AppendLine(list[i].At + " " + list[i].Qual + " | " + list[i].Note);
                        n++;
                        switch (n >= max ? 1 : 0)
                        {
                            case 1:
                                return sb.ToString();
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            switch (n)
            {
                case 0:
                    sb.AppendLine("(无历史)");
                    break;
                default:
                    break;
            }
            return sb.ToString();
        }

        public static string[] Task_Tips()
        {
            return new[]
            {
                "现场自检：先表态机器结论，再给处理步骤。",
                "请判断是温漂还是真浓度，引用ΔC/ΔT与温补。",
                "请检查是否双滤波，并给出关哪一路的建议。",
                "根据残差孪生与合格灯，说明该重做标定哪一步（A/B/C）。",
                "请只规划「重做B」：T0抓零+标气采点+拟合a/b/c，文末给act。",
                "请只规划「重做C」：N2扫温通道温补，文末给act。",
                "请根据向导与TEC状态，给出下一步操作（换气/等待/拟合）。",
                "告警复盘：结合会话与告警历史判断真泄漏还是干扰。",
                "噪声是否合格：引用宽度、相对、%FS，以及零气/满度幅值是否已记。",
                "浓度系数是否齐：对照当前模型和寄存器系数，指出缺哪一项。",
                "出厂检验还缺哪项：按当前步骤和已采点数说明。"
            };
        }

        private static int FlagBad(ushort f)
        {
            /* 粗分：非零常警告；高位严重视文本含关键词 */
            switch (f)
            {
                case 0:
                    return 0;
                default:
                    return 1;
            }
        }

        private static bool HasPoly(t_MonitorBuf m)
        {
            return (m != null) && ((Math.Abs(m.FaFitA) > 1.0e-18) || (Math.Abs(m.FaFitB) > 1.0e-18)
                || (Math.Abs(m.FaK0) > 1.0e-18));
        }

        private static bool HasCh(t_MonitorBuf m)
        {
            return (m != null) && (Math.Abs(m.Pa0Y0) > 1.0e-12) && (Math.Abs(m.Pa1X0) > 1.0e-12);
        }

        private static string Join(string h, List<string> xs)
        {
            switch ((xs == null) || (xs.Count < 1) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    return h + "\r\n- " + string.Join("\r\n- ", xs) + "\r\n";
            }
        }

        private static string F(double v)
        {
            return double.IsNaN(v) ? "NaN" : v.ToString("G5", CultureInfo.InvariantCulture);
        }

        private static string Clip(string s, int n)
        {
            s = (s ?? "").Replace("\r", " ").Replace("\n", " ");
            return (s.Length <= n) ? s : (s.Substring(0, n) + "…");
        }
    }
}
