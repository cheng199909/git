using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json.Linq;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================

    public sealed class t_AiAct
    {
        public string Op = "";
        public double V;
        public int N;
        public string S = "";
        public string Title = "";
    }

    // ==================== 区域：AI 动作解析 ====================
    /* 仅解析白名单 op 的 ```act``` JSON，禁止执行未登记命令。 */
    public static class AiAct
    {
        #region 白名单

        private static readonly HashSet<string> Allow = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "read_conc", "read_temp", "read_zero", "read_full", "read_filter",
            "read_flag", "read_regs", "read_alarm", "read_sess", "read_frame",
            "read_cal", "read_tec", "read_fit",
            "read_noise", "read_fa", "read_calcoef", "read_fac",
            "write_filter", "write_0065", "start_mon", "stop_mon", "set_alarm",
            "set_conck", "set_corr", "set_host_filter",
            "cal_zero", "cal_full", "send_ascii",
            "cal_start", "cal_start_a", "cal_start_b", "cal_start_c", "cal_start_abc",
            "cal_gas", "cal_abort", "cal_pause",
            "h718_goto", "h718_lock", "h718_meas", "h718_zero",
            "h718_peak", "h718_clrpeak", "h718_range", "h718_pipe",
            "h718_alarm", "h718_mode", "h718_bright", "h718_set"
        };

        #endregion

        #region 对外 Act_

        public static List<t_AiAct> Act_Parse(string ans)
        {
            List<t_AiAct> list = new List<t_AiAct>();
            string block;
            JToken tok;

            block = TakeBlock(ans ?? "");
            switch (string.IsNullOrWhiteSpace(block) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        tok = JToken.Parse(block);
                        FillList(list, tok);
                    }
                    catch
                    {
                        /* 无合法动作块 */
                    }
                    break;
            }
            return list;
        }

        public static string Act_Hint()
        {
            return "可执行动作需用户点「执行建议」确认后才下发（读类可由AI先自动读）。"
                + "白名单: read_conc/read_temp/read_zero/read_full/read_filter/read_flag/read_regs/"
                + "read_alarm/read_sess/read_frame/read_cal/read_tec/read_fit/"
                + "read_noise/read_fa/read_calcoef/read_fac/"
                + "write_filter/write_0065/start_mon/stop_mon/set_alarm/set_conck/set_corr/set_host_filter/"
                + "cal_zero/cal_full/send_ascii/"
                + "cal_start/cal_start_a/cal_start_b/cal_start_c/cal_gas/cal_abort/cal_pause/"
                + "h718_goto/h718_lock/h718_meas/h718_zero/h718_peak/h718_clrpeak/"
                + "h718_range/h718_pipe/h718_alarm/h718_mode/h718_bright/h718_set";
        }

        public static bool Act_IsRead(string op)
        {
            bool ok;
            ok = false;
            switch (op ?? "")
            {
                case "read_conc":
                case "read_temp":
                case "read_zero":
                case "read_full":
                case "read_filter":
                case "read_flag":
                case "read_regs":
                case "read_alarm":
                case "read_sess":
                case "read_frame":
                case "read_cal":
                case "read_tec":
                case "read_fit":
                case "read_noise":
                case "read_fa":
                case "read_calcoef":
                case "read_fac":
                    ok = true;
                    break;
                default:
                    break;
            }
            return ok;
        }

        public static t_AiAct Act_FromTool(string name, string args)
        {
            JObject o;
            List<t_AiAct> list;
            t_AiAct a;
            o = null;
            try
            {
                o = string.IsNullOrWhiteSpace(args) ? new JObject() : JObject.Parse(args);
            }
            catch
            {
                o = new JObject();
            }
            o["op"] = name ?? "";
            list = new List<t_AiAct>();
            AddOne(list, o);
            a = (list.Count > 0) ? list[0] : new t_AiAct { Op = (name ?? "").ToLowerInvariant() };
            return a;
        }

        public static string Act_Stat(string name, IList<double> xs)
        {
            StringBuilder sb = new StringBuilder();
            int n;
            int i;
            int from;
            double v;
            double min;
            double max;
            double sum;
            double mean;
            double var;
            int used;

            n = (xs != null) ? xs.Count : 0;
            used = 0;
            min = 0;
            max = 0;
            sum = 0;
            mean = 0;
            var = 0;
            from = (n > 200) ? (n - 200) : 0;
            for (i = from; i < n; i++)
            {
                v = xs[i];
                if (double.IsNaN(v)) { continue; }
                switch (used)
                {
                    case 0:
                        min = v;
                        max = v;
                        break;
                    default:
                        if (v < min) { min = v; }
                        if (v > max) { max = v; }
                        break;
                }
                sum += v;
                used++;
            }
            switch (used > 0 ? 1 : 0)
            {
                case 0:
                    sb.Append(name + " 统计=无有效点");
                    break;
                default:
                    mean = sum / used;
                    for (i = from; i < n; i++)
                    {
                        v = xs[i];
                        if (double.IsNaN(v)) { continue; }
                        var += (v - mean) * (v - mean);
                    }
                    var = var / used;
                    sb.Append(name + " n=" + used
                        + " 末=" + xs[n - 1].ToString("0.00")
                        + " min=" + min.ToString("0.00")
                        + " max=" + max.ToString("0.00")
                        + " 均=" + mean.ToString("0.00")
                        + " σ=" + Math.Sqrt(var).ToString("0.00"));
                    break;
            }
            return sb.ToString();
        }

        public static string Act_Sum(List<t_AiAct> list)
        {
            StringBuilder sb = new StringBuilder();
            int i;
            switch ((list != null) && (list.Count > 0) ? 1 : 0)
            {
                case 0:
                    sb.Append("无待执行动作。");
                    break;
                default:
                    for (i = 0; i < list.Count; i++)
                    {
                        sb.AppendLine((i + 1) + ". " + list[i].Title);
                    }
                    break;
            }
            return sb.ToString();
        }

        #endregion

        #region 内部

        private static string TakeBlock(string ans)
        {
            string s;
            int a;
            int b;
            int mark;

            s = "";
            a = ans.IndexOf("```act", StringComparison.OrdinalIgnoreCase);
            mark = 6;
            switch (a >= 0 ? 1 : 0)
            {
                case 0:
                    a = ans.IndexOf("```json", StringComparison.OrdinalIgnoreCase);
                    mark = 7;
                    break;
                default:
                    break;
            }
            switch (a >= 0 ? 1 : 0)
            {
                case 1:
                    a = ans.IndexOf('\n', a);
                    switch (a >= 0 ? 1 : 0)
                    {
                        case 1:
                            b = ans.IndexOf("```", a + 1, StringComparison.Ordinal);
                            switch (b > a ? 1 : 0)
                            {
                                case 1:
                                    s = ans.Substring(a + 1, b - a - 1).Trim();
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            s = ans.Substring(a + mark).Trim();
                            break;
                    }
                    break;
                default:
                    break;
            }
            return s;
        }

        private static void FillList(List<t_AiAct> list, JToken tok)
        {
            switch (tok.Type)
            {
                case JTokenType.Array:
                    foreach (JToken one in tok)
                    {
                        AddOne(list, one as JObject);
                    }
                    break;
                default:
                    AddOne(list, tok as JObject);
                    break;
            }
        }

        private static void AddOne(List<t_AiAct> list, JObject o)
        {
            t_AiAct a;
            int ok;

            ok = 0;
            a = new t_AiAct();
            switch (o != null ? 1 : 0)
            {
                case 1:
                    a.Op = ((string)(o["op"] ?? "")).Trim().ToLowerInvariant();
                    a.V = ToD(o);
                    a.N = ToI(o);
                    a.S = ((string)(o["s"] ?? o["name"] ?? o["hex"] ?? o["frame"] ?? "")).Trim();
                    a.Title = MakeTitle(a);
                    ok = Allow.Contains(a.Op) && Valid(a) ? 1 : 0;
                    break;
                default:
                    break;
            }
            switch (ok)
            {
                case 1:
                    list.Add(a);
                    break;
                default:
                    break;
            }
        }

        private static double ToD(JObject o)
        {
            double v;
            string[] keys;
            int i;
            JToken t;

            v = 0;
            keys = new[] { "v", "alpha", "ppm", "alarm", "k", "conck", "tempk" };
            for (i = 0; i < keys.Length; i++)
            {
                t = o[keys[i]];
                if (t == null) { continue; }
                v = t.Value<double>();
                break;
            }
            return v;
        }

        private static int ToI(JObject o)
        {
            int n;
            string[] keys;
            int i;
            JToken t;

            n = 0;
            keys = new[] { "n", "win", "scr", "on", "mode", "bright", "arg" };
            for (i = 0; i < keys.Length; i++)
            {
                t = o[keys[i]];
                if (t == null) { continue; }
                switch (t.Type)
                {
                    case JTokenType.Boolean:
                        n = t.Value<bool>() ? 1 : 0;
                        break;
                    default:
                        n = t.Value<int>();
                        break;
                }
                break;
            }
            return n;
        }

        private static bool Valid(t_AiAct a)
        {
            bool ok;
            ok = true;
            switch (a.Op)
            {
                case "write_filter":
                case "write_0065":
                    ok = (a.N == 0) || (a.N == 1);
                    break;
                case "set_conck":
                    ok = (a.V > 0) && (a.V < 10);
                    break;
                case "set_corr":
                    ok = (a.N >= 0) && (a.N <= 2) && (a.V >= -20) && (a.V <= 20);
                    break;
                case "set_host_filter":
                    ok = SetHostOk(a);
                    break;
                case "cal_full":
                    ok = (a.V >= 0.1) && (a.V <= 10000);
                    break;
                case "set_alarm":
                case "h718_alarm":
                    ok = (a.V >= 0) && (a.V <= 10000);
                    break;
                case "send_ascii":
                    ok = AsciiOk(a.S);
                    break;
                case "h718_goto":
                    ok = (a.N >= 2) && (a.N <= 6);
                    break;
                case "h718_mode":
                    ok = (a.N >= 0) && (a.N <= 10);
                    break;
                case "h718_bright":
                    ok = (a.N >= 0) && (a.N <= 100);
                    break;
                case "h718_set":
                    ok = SetOk(a);
                    break;
                case "h718_range":
                    ok = (a.N == 50) || (a.N == 1000) || (a.N == 0) || (a.N == 1);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool SetHostOk(t_AiAct a)
        {
            bool ok;
            string n;
            n = ((a != null) && (a.S != null)) ? a.S.Trim().ToLowerInvariant() : "";
            ok = false;
            switch (n)
            {
                case "med":
                case "kal":
                case "mk":
                case "std":
                    ok = (a.N == 0) || (a.N == 1);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool SetOk(t_AiAct a)
        {
            bool ok;
            string n;
            n = ((a != null) && (a.S != null)) ? a.S.Trim().ToUpperInvariant() : "";
            ok = false;
            switch (n)
            {
                case "WARN":
                    ok = (a.N >= 1) && (a.N <= 1000);
                    break;
                case "ALPHA":
                    ok = ((a.N >= 0) && (a.N <= 100)) || ((a.V >= 0) && (a.V <= 1.0));
                    break;
                case "WIN":
                    ok = (a.N >= 3) && (a.N <= 15);
                    break;
                case "KQ":
                case "KR":
                    ok = (a.N >= 1) && (a.N <= 1000);
                    break;
                case "THR":
                    ok = (a.N >= 1) && (a.N <= 100);
                    break;
                case "STABN":
                    ok = (a.N >= 1) && (a.N <= 20);
                    break;
                case "SAVE":
                case "SAVELIN":
                case "SAVEOTH":
                    ok = true;
                    break;
                case "X0":
                case "Y0":
                case "X1":
                case "Y1":
                case "TCO":
                    ok = (a.N >= -10000000) && (a.N <= 10000000);
                    break;
                case "GAS50":
                    ok = (a.N >= 0) && (a.N <= 1200);
                    break;
                case "GAS1000":
                    ok = (a.N >= 0) && (a.N <= 5000);
                    break;
                case "PWM":
                    ok = (a.N >= 0) && (a.N <= 100);
                    break;
                case "SETT":
                    ok = (a.N >= 0) && (a.N <= 800);
                    break;
                case "TOV":
                case "TUN":
                    ok = (a.N >= 10) && (a.N <= 500);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool AsciiOk(string s)
        {
            bool ok;
            int i;
            char c;

            ok = false;
            switch ((s != null) && (s.Length >= 3) && (s.Length <= 96) && (s[0] == ':') ? 1 : 0)
            {
                case 1:
                    ok = true;
                    for (i = 1; i < s.Length; i++)
                    {
                        c = s[i];
                        if (Uri.IsHexDigit(c)) { continue; }
                        ok = false;
                        break;
                    }
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static string MakeTitle(t_AiAct a)
        {
            string t;
            t = a.Op;
            switch (a.Op)
            {
                case "read_conc": t = "读取浓度"; break;
                case "read_temp": t = "读取温度"; break;
                case "read_zero": t = "读取零点"; break;
                case "read_full": t = "读取满量程"; break;
                case "read_filter": t = "读取探头输出模式"; break;
                case "read_flag": t = "读取 FLAGS 0x0009"; break;
                case "read_regs": t = "读取探头寄存器"; break;
                case "read_alarm": t = "读取告警历史"; break;
                case "read_sess": t = "读取会话记录"; break;
                case "read_frame": t = "读取末次收发报文"; break;
                case "read_cal": t = "读取标定向导状态"; break;
                case "read_tec": t = "读取 TEC/PTC 状态"; break;
                case "read_fit": t = "读取拟合与残差"; break;
                case "read_noise": t = "读取噪声"; break;
                case "read_fa": t = "读取 FA/C"; break;
                case "read_calcoef": t = "读取浓度系数"; break;
                case "read_fac": t = "读取出厂检验进度"; break;
                case "write_filter":
                    t = "探头输出模式=" + ((a.N == 1) ? "滤波" : "原始");
                    break;
                case "write_0065":
                    t = "写 0x0065=" + ((a.N == 1) ? "滤波" : "原始");
                    break;
                case "set_conck":
                    t = ((a.S == "temp") ? "温度系数=" : "浓度系数=") + a.V.ToString("G5");
                    break;
                case "set_corr":
                    t = "温补模式=" + a.N + " k1=" + a.V.ToString("G4");
                    break;
                case "set_host_filter":
                    t = "上位机滤波 " + a.S + "=" + ((a.N == 1) ? "开" : "关");
                    break;
                case "start_mon": t = "开始监控"; break;
                case "stop_mon": t = "停止监控"; break;
                case "set_alarm":
                    t = "单传感器告警阈=" + a.V.ToString("0.0");
                    break;
                case "cal_zero": t = "零点校准"; break;
                case "cal_full":
                    t = "满量程校准 标气=" + a.V.ToString("0.0") + " ppm";
                    break;
                case "cal_start":
                case "cal_start_abc": t = "启动向导 A+B+C"; break;
                case "cal_start_a": t = "启动向导仅A(PTC)"; break;
                case "cal_start_b": t = "启动向导仅B(a/b/c)"; break;
                case "cal_start_c": t = "启动向导仅C(通道)"; break;
                case "cal_gas": t = "向导确认已通气"; break;
                case "cal_abort": t = "中止标定向导"; break;
                case "cal_pause": t = "暂停/继续向导"; break;
                case "send_ascii": t = "发送报文 " + a.S; break;
                case "h718_goto": t = "718切页 scr=" + a.N; break;
                case "h718_lock": t = "718锁触控 " + (a.N != 0 ? "开" : "关"); break;
                case "h718_meas": t = "718测量 " + (a.N != 0 ? "开" : "关"); break;
                case "h718_zero": t = "718设备清零"; break;
                case "h718_peak": t = "718峰值保持 " + (a.N != 0 ? "开" : "关"); break;
                case "h718_clrpeak": t = "718清峰值"; break;
                case "h718_range": t = "718量程 " + ((a.N == 1000) || (a.N == 1) ? "1000" : "50"); break;
                case "h718_pipe": t = "718链路分析 " + (a.N != 0 ? "开" : "关"); break;
                case "h718_alarm": t = "718告警阈=" + a.V.ToString("0.0"); break;
                case "h718_mode": t = "718模式=" + a.N; break;
                case "h718_bright": t = "718背光=" + a.N; break;
                case "h718_set": t = "718改参 " + (a.S ?? "") + "=" + a.N; break;
                default: break;
            }
            return t;
        }

        #endregion
    }
}
