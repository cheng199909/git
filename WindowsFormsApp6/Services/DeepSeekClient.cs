using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================

    public sealed class t_AiTurn
    {
        public string Role = "user";
        public string Text = "";
    }

    public sealed class t_AiAsk
    {
        public string Key = "";
        public string Ctx = "";
        public string Q = "";
        public bool Reason;
        public List<t_AiTurn> Hist;
    }

    public sealed class t_AiOpt
    {
        public bool Reason;
        public bool AllPage;
        public bool AutoAlm;
    }

    // ==================== 区域：DeepSeek 对话 ====================
    public static class DeepSeekClient
    {
        private const string Url = "https://api.deepseek.com/chat/completions";
        private const string ModelChat = "deepseek-chat";
        private const string ModelReason = "deepseek-reasoner";
        private const int HistMax = 8;
        private const string Sys =
            "你是 SF6 红外气体检测上位机的现场诊断助手，不是闲聊机器人。"
            + "718 数据链路固定为：HEX→DEC→×系数得物理值→线性修正→中值窗→一阶滞后(α)→卡尔曼(备用)→屏显。"
            + "【会话记录】含落盘采样与用户操作时间线，分析操作题必须引用其中时间与动作。"
            + "必须优先使用【机器预判】里的斜率/跳变/离群/均差/最大落差，禁止编造未出现的数字。"
            + "回答用中文，按四段，每段一两句：\n"
            + "1) 判断：一句话说清是尖峰、漂移、滤波滞后、链路落差、真超限还是数据不足。\n"
            + "2) 依据：引用预判中的具体数字（斜率、跳变次数、某一级落差、距阈）。\n"
            + "3) 可能原因：结合 SF6 传感器常识（气流扰动、温度、零点/满量程、窗太大、α太小、未分析链路）。\n"
            + "4) 下一步：只给上位机已有操作（读数、开分析链路、改窗/α需确认、校准需确认）。没有依据就写「数据不足」。\n"
            + "用户要求动手时，在文末另附：\n```act\n[{\"op\":\"write_filter\",\"win\":13,\"alpha\":0.20}]\n```\n"
            + "允许 op: read_conc,read_temp,read_zero,read_full,read_filter,write_filter,"
            + "start_mon,stop_mon,set_alarm,cal_zero,cal_full,send_ascii,"
            + "h718_goto,h718_lock,h718_meas,h718_zero,h718_peak,h718_clrpeak,"
            + "h718_range,h718_pipe,h718_alarm,h718_mode,h718_bright。"
            + "不要输出白名单以外的 op，不要编造寄存器地址。";

        public static string Ds_Ask(string key, t_PipeSnap snap, string q)
        {
            return Ds_Ask(key, SnapText(snap), q);
        }

        public static string Ds_Ask(string key, string ctx, string q)
        {
            t_AiAsk a = new t_AiAsk { Key = key, Ctx = ctx, Q = q };
            return Ds_Ask(a);
        }

        public static string Ds_Ask(t_AiAsk ask)
        {
            string ans = "";
            string err = "";
            HttpWebRequest req;
            HttpWebResponse rsp;
            string body;
            string json;
            JObject jo;
            JToken tok;
            JToken think;
            int ok;
            int wait;
            string key;

            ok = 0;
            key = (ask != null) ? ask.Key : "";
            wait = ((ask != null) && ask.Reason) ? 120000 : 60000;
            switch (string.IsNullOrWhiteSpace(key) ? 1 : 0)
            {
                case 1:
                    err = "请先填写 DeepSeek API Key（platform.deepseek.com 创建）。";
                    break;
                default:
                    try
                    {
                        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                        body = BuildBody(ask);
                        req = (HttpWebRequest)WebRequest.Create(Url);
                        req.Method = "POST";
                        req.ContentType = "application/json";
                        req.Headers["Authorization"] = "Bearer " + key.Trim();
                        req.Timeout = wait;
                        req.ReadWriteTimeout = wait;
                        byte[] raw = Encoding.UTF8.GetBytes(body);
                        req.ContentLength = raw.Length;
                        using (Stream os = req.GetRequestStream())
                        {
                            os.Write(raw, 0, raw.Length);
                        }
                        rsp = (HttpWebResponse)req.GetResponse();
                        using (StreamReader sr = new StreamReader(rsp.GetResponseStream(), Encoding.UTF8))
                        {
                            json = sr.ReadToEnd();
                        }
                        rsp.Close();
                        jo = JObject.Parse(json);
                        tok = jo.SelectToken("choices[0].message.content");
                        think = jo.SelectToken("choices[0].message.reasoning_content");
                        switch ((tok != null) && !string.IsNullOrWhiteSpace(tok.ToString()) ? 1 : 0)
                        {
                            case 1:
                                ans = tok.ToString();
                                ok = 1;
                                break;
                            default:
                                switch ((think != null) && !string.IsNullOrWhiteSpace(think.ToString()) ? 1 : 0)
                                {
                                    case 1:
                                        ans = think.ToString();
                                        ok = 1;
                                        break;
                                    default:
                                        err = "接口无回答: " + Clip(json, 180);
                                        break;
                                }
                                break;
                        }
                    }
                    catch (WebException wx)
                    {
                        err = ReadWebErr(wx);
                    }
                    catch (Exception ex)
                    {
                        err = "问AI失败: " + ex.Message;
                    }
                    break;
            }
            switch (ok)
            {
                case 1:
                    break;
                default:
                    ans = err;
                    break;
            }
            return ans;
        }

        public static string Ds_Snap(t_PipeSnap snap)
        {
            return SnapText(snap);
        }

        private static string BuildBody(t_AiAsk ask)
        {
            string user;
            string q;
            JObject o;
            JArray msgs;
            int i;
            int from;
            List<t_AiTurn> hist;
            t_AiTurn t;

            q = ((ask != null) && !string.IsNullOrWhiteSpace(ask.Q))
                ? ask.Q.Trim()
                : "请根据当前页数据做简要分析。";
            user = ((ask != null) ? ask.Ctx : "") + "\n用户问题：" + q;
            msgs = new JArray(new JObject { ["role"] = "system", ["content"] = Sys });
            hist = (ask != null) ? ask.Hist : null;
            switch ((hist != null) && (hist.Count > 0) ? 1 : 0)
            {
                case 1:
                    from = (hist.Count > HistMax) ? (hist.Count - HistMax) : 0;
                    for (i = from; i < hist.Count; i++)
                    {
                        t = hist[i];
                        if ((t == null) || string.IsNullOrWhiteSpace(t.Text)) { continue; }
                        msgs.Add(new JObject
                        {
                            ["role"] = (t.Role == "assistant") ? "assistant" : "user",
                            ["content"] = Clip(t.Text, 2000)
                        });
                    }
                    break;
                default:
                    break;
            }
            msgs.Add(new JObject { ["role"] = "user", ["content"] = user });
            o = new JObject();
            o["model"] = ((ask != null) && ask.Reason) ? ModelReason : ModelChat;
            o["stream"] = false;
            o["messages"] = msgs;
            return o.ToString(Formatting.None);
        }

        private static string SnapText(t_PipeSnap s)
        {
            t_PipeSnap x;
            StringBuilder sb;

            x = s ?? new t_PipeSnap();
            sb = new StringBuilder();
            sb.AppendLine("718数据链路快照：");
            switch (x.Ok ? 1 : 0)
            {
                case 0:
                    sb.AppendLine("尚无有效快照（请先点「分析数据链路」）。");
                    break;
                default:
                    sb.AppendLine("HEX=0x" + x.Hex + " DEC=" + x.Dec + " 系数=" + x.Fu.ToString("0.####"));
                    sb.AppendLine("物理=" + x.Phys.ToString("0.00") + " 线性=" + x.Lin.ToString("0.00")
                        + " 中值=" + x.Med.ToString("0.00") + " 一阶=" + x.Iir.ToString("0.00")
                        + " 卡尔曼=" + x.Kal.ToString("0.00") + " 显示=" + x.Disp.ToString("0.00"));
                    sb.AppendLine("模式=" + x.Mode + " 窗=" + x.Win + " α=" + x.Alpha.ToString("0.00")
                        + " 稳定=" + x.Stab);
                    sb.AppendLine("线性灌窗: " + JoinArr(x.ArrLin));
                    sb.AppendLine("中值历史: " + JoinArr(x.ArrMed));
                    sb.AppendLine("本拍排序窗: " + JoinArr(x.ArrSort));
                    break;
            }
            return sb.ToString();
        }

        private static string JoinArr(double[] a)
        {
            string s;
            int i;

            s = "";
            switch ((a == null) || (a.Length == 0) ? 1 : 0)
            {
                case 1:
                    s = "(空)";
                    break;
                default:
                    for (i = 0; i < a.Length; i++)
                    {
                        if (i > 0) { s += ", "; }
                        s += a[i].ToString("0.000");
                    }
                    break;
            }
            return s;
        }

        private static string ReadWebErr(WebException wx)
        {
            string s;
            string body;

            s = "网络错误: " + wx.Message;
            try
            {
                switch (wx.Response != null ? 1 : 0)
                {
                    case 1:
                        using (StreamReader sr = new StreamReader(wx.Response.GetResponseStream(), Encoding.UTF8))
                        {
                            body = sr.ReadToEnd();
                        }
                        s = "DeepSeek: " + Clip(body, 240);
                        break;
                    default:
                        break;
                }
            }
            catch
            {
                /* 保持 s */
            }
            return s;
        }

        private static string Clip(string t, int n)
        {
            string s;

            s = t ?? "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            switch (s.Length > n ? 1 : 0)
            {
                case 1:
                    s = s.Substring(0, n) + "...";
                    break;
                default:
                    break;
            }
            return s;
        }
    }
}
