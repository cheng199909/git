using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================

    public sealed class t_AiTurn
    {
        public string Role = "user";
        public string Text = "";
        public string ToolId = "";
        public List<t_AiCall> Calls;
    }

    public sealed class t_AiCall
    {
        public string Id = "";
        public string Name = "";
        public string Args = "";
    }

    public sealed class t_AiAsk
    {
        public string Key = "";
        public string Ctx = "";
        public string Q = "";
        public bool Reason;
        public int Mode;
        public List<t_AiTurn> Hist;
    }

    public sealed class t_AiRsp
    {
        public int Ok;
        public string Text = "";
        public string Err = "";
        public List<t_AiCall> Calls = new List<t_AiCall>();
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
        private const int HistMax = 16;
        private const int ClipN = 4000;
        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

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
            t_AiRsp r;
            r = Ds_Round(ask, null, 0);
            return (r.Ok == 1) ? r.Text : r.Err;
        }

        public static string Ds_Snap(t_PipeSnap snap)
        {
            return SnapText(snap);
        }

        /* tools=1 时用 chat+工具（reasoner 不支持工具）。 */
        public static t_AiRsp Ds_Round(t_AiAsk ask, List<t_AiTurn> extra, int tools)
        {
            return Send(ask, extra, tools, null);
        }

        public static t_AiRsp Ds_Stream(t_AiAsk ask, List<t_AiTurn> extra, Action<string> onTok)
        {
            return Send(ask, extra, 0, onTok);
        }

        #region 内部发送

        private static t_AiRsp Send(t_AiAsk ask, List<t_AiTurn> extra, int tools, Action<string> onTok)
        {
            t_AiRsp r;
            HttpRequestMessage req;
            HttpResponseMessage rsp;
            CancellationTokenSource cts;
            int wait;
            string key;
            int stream;

            r = new t_AiRsp();
            stream = (onTok != null) ? 1 : 0;
            key = (ask != null) ? ask.Key : "";
            wait = ((ask != null) && ask.Reason && (tools == 0)) ? 180000 : 90000;
            switch (string.IsNullOrWhiteSpace(key) ? 1 : 0)
            {
                case 1:
                    r.Err = "请先填写 DeepSeek API Key（platform.deepseek.com 创建）。";
                    break;
                default:
                    try
                    {
                        using (cts = new CancellationTokenSource(wait))
                        using (req = new HttpRequestMessage(HttpMethod.Post, Url))
                        {
                            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key.Trim());
                            req.Content = new StringContent(BuildBody(ask, extra, tools, stream),
                                Encoding.UTF8, "application/json");
                            using (rsp = Http.Send(req, (stream == 1)
                                ? HttpCompletionOption.ResponseHeadersRead
                                : HttpCompletionOption.ResponseContentRead, cts.Token))
                            {
                                switch (((int)rsp.StatusCode >= 200) && ((int)rsp.StatusCode < 300) ? 1 : 0)
                                {
                                    case 0:
                                        r.Err = "DeepSeek: HTTP " + (int)rsp.StatusCode + " "
                                            + Clip(rsp.Content.ReadAsStringAsync().GetAwaiter().GetResult(), 240);
                                        break;
                                    default:
                                        switch (stream)
                                        {
                                            case 1:
                                                FillStream(r, rsp, onTok);
                                                break;
                                            default:
                                                FillJson(r, rsp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                                                break;
                                        }
                                        break;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        r.Err = "问AI失败: " + ex.Message;
                    }
                    break;
            }
            switch ((r.Ok == 0) && string.IsNullOrEmpty(r.Err) ? 1 : 0)
            {
                case 1:
                    r.Err = "接口无回答";
                    break;
                default:
                    break;
            }
            return r;
        }

        private static void FillJson(t_AiRsp r, string json)
        {
            JObject jo;
            JToken tok;
            JToken think;
            JToken calls;
            jo = JObject.Parse(json ?? "{}");
            tok = jo.SelectToken("choices[0].message.content");
            think = jo.SelectToken("choices[0].message.reasoning_content");
            calls = jo.SelectToken("choices[0].message.tool_calls");
            r.Text = (tok != null) ? tok.ToString() : "";
            switch (string.IsNullOrWhiteSpace(r.Text) && (think != null) ? 1 : 0)
            {
                case 1:
                    r.Text = think.ToString();
                    break;
                default:
                    break;
            }
            TakeCalls(r, calls);
            r.Ok = (!string.IsNullOrWhiteSpace(r.Text) || (r.Calls.Count > 0)) ? 1 : 0;
        }

        private static void FillStream(t_AiRsp r, HttpResponseMessage rsp, Action<string> onTok)
        {
            Stream raw;
            StreamReader rd;
            string line;
            string payload;
            JObject jo;
            JToken d;
            string piece;
            StringBuilder sb;
            StringBuilder think;

            sb = new StringBuilder();
            think = new StringBuilder();
            raw = rsp.Content.ReadAsStream();
            rd = new StreamReader(raw, Encoding.UTF8);
            line = rd.ReadLine();
            while (line != null)
            {
                switch (line.StartsWith("data:", StringComparison.Ordinal) ? 1 : 0)
                {
                    case 1:
                        payload = line.Substring(5).Trim();
                        switch ((payload == "[DONE]") || (payload.Length < 2) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                try
                                {
                                    jo = JObject.Parse(payload);
                                    d = jo.SelectToken("choices[0].delta.content");
                                    piece = (d != null) ? d.ToString() : "";
                                    switch (piece.Length > 0 ? 1 : 0)
                                    {
                                        case 1:
                                            sb.Append(piece);
                                            switch (onTok != null ? 1 : 0)
                                            {
                                                case 1:
                                                    onTok(piece);
                                                    break;
                                                default:
                                                    break;
                                            }
                                            break;
                                        default:
                                            d = jo.SelectToken("choices[0].delta.reasoning_content");
                                            piece = (d != null) ? d.ToString() : "";
                                            switch ((piece.Length > 0) && (sb.Length == 0) ? 1 : 0)
                                            {
                                                case 1:
                                                    think.Append(piece);
                                                    break;
                                                default:
                                                    break;
                                            }
                                            break;
                                    }
                                }
                                catch
                                {
                                }
                                break;
                        }
                        break;
                    default:
                        break;
                }
                line = rd.ReadLine();
            }
            rd.Dispose();
            r.Text = (sb.Length > 0) ? sb.ToString() : think.ToString();
            switch ((sb.Length == 0) && (think.Length > 0) && (onTok != null) ? 1 : 0)
            {
                case 1:
                    onTok(r.Text);
                    break;
                default:
                    break;
            }
            r.Ok = (r.Text.Length > 0) ? 1 : 0;
        }

        private static void TakeCalls(t_AiRsp r, JToken calls)
        {
            JArray arr;
            JObject o;
            t_AiCall c;
            switch ((calls != null) && (calls.Type == JTokenType.Array) ? 1 : 0)
            {
                case 1:
                    arr = (JArray)calls;
                    foreach (JToken one in arr)
                    {
                        o = one as JObject;
                        switch (o != null ? 1 : 0)
                        {
                            case 1:
                                c = new t_AiCall();
                                c.Id = (string)(o["id"] ?? "");
                                c.Name = (string)(o.SelectToken("function.name") ?? "");
                                c.Args = (string)(o.SelectToken("function.arguments") ?? "{}");
                                r.Calls.Add(c);
                                break;
                            default:
                                break;
                        }
                    }
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region 组包

        private static string BuildBody(t_AiAsk ask, List<t_AiTurn> extra, int tools, int stream)
        {
            JObject o;
            JArray msgs;
            int reason;
            string q;

            q = ((ask != null) && !string.IsNullOrWhiteSpace(ask.Q))
                ? ask.Q.Trim() : "请根据当前页数据做简要分析。";
            msgs = new JArray(new JObject { ["role"] = "system", ["content"] = SysOf(ask) });
            AddHist(msgs, (ask != null) ? ask.Hist : null);
            AddExtra(msgs, extra, ask, q);
            reason = ((ask != null) && ask.Reason && (tools == 0)) ? 1 : 0;
            o = new JObject();
            o["model"] = (reason == 1) ? ModelReason : ModelChat;
            o["stream"] = (stream == 1);
            o["messages"] = msgs;
            switch (tools)
            {
                case 1:
                    o["tools"] = ToolList();
                    o["tool_choice"] = "auto";
                    break;
                default:
                    break;
            }
            return o.ToString(Formatting.None);
        }

        private static void AddHist(JArray msgs, List<t_AiTurn> hist)
        {
            int i;
            int from;
            switch ((hist != null) && (hist.Count > 0) ? 1 : 0)
            {
                case 1:
                    from = (hist.Count > HistMax) ? (hist.Count - HistMax) : 0;
                    for (i = from; i < hist.Count; i++)
                    {
                        PutTurn(msgs, hist[i], 1);
                    }
                    break;
                default:
                    break;
            }
        }

        private static void AddExtra(JArray msgs, List<t_AiTurn> extra, t_AiAsk ask, string q)
        {
            int i;
            switch ((extra != null) && (extra.Count > 0) ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < extra.Count; i++)
                    {
                        PutTurn(msgs, extra[i], 0);
                    }
                    break;
                default:
                    msgs.Add(new JObject
                    {
                        ["role"] = "user",
                        ["content"] = (((ask != null) ? ask.Ctx : "") + "\n用户问题：" + q)
                    });
                    break;
            }
        }

        private static void PutTurn(JArray msgs, t_AiTurn t, int clip)
        {
            JObject o;
            JArray calls;
            int i;
            t_AiCall c;
            switch (t == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (t.Role)
                    {
                        case "tool":
                            msgs.Add(new JObject
                            {
                                ["role"] = "tool",
                                ["tool_call_id"] = t.ToolId ?? "",
                                ["content"] = t.Text ?? ""
                            });
                            break;
                        default:
                            o = new JObject();
                            o["role"] = (t.Role == "assistant") ? "assistant" : "user";
                            o["content"] = (clip == 1) ? Clip(t.Text, ClipN) : (t.Text ?? "");
                            switch ((t.Calls != null) && (t.Calls.Count > 0) ? 1 : 0)
                            {
                                case 1:
                                    calls = new JArray();
                                    for (i = 0; i < t.Calls.Count; i++)
                                    {
                                        c = t.Calls[i];
                                        calls.Add(new JObject
                                        {
                                            ["id"] = c.Id,
                                            ["type"] = "function",
                                            ["function"] = new JObject
                                            {
                                                ["name"] = c.Name,
                                                ["arguments"] = string.IsNullOrEmpty(c.Args) ? "{}" : c.Args
                                            }
                                        });
                                    }
                                    o["tool_calls"] = calls;
                                    break;
                                default:
                                    break;
                            }
                            msgs.Add(o);
                            break;
                    }
                    break;
            }
        }

        private static string SysOf(t_AiAsk ask)
        {
            int m;
            string s;
            m = (ask != null) ? ask.Mode : 1;
            s = "你是 SF6 红外气体检测上位机的现场诊断助手。"
                + "必须优先引用【机器预判】【合格灯】【残差孪生】【向导】【TEC】里的数字与条目，禁止编造。"
                + "先对【机器结论】逐条写：同意 / 反驳 / 数据不足，再展开。"
                + "用中文。禁止使用 Markdown（不要用 **加粗**、# 标题、``` 代码块以外的格式）；"
                + "用「一、二、三」或「1. 2. 3.」分段。act 动作块例外，仍用 ```act 包裹 JSON。"
                + "建议结构：判断、依据、可能原因、建议下一步；"
                + "标定问题要明确建议重做 A(PTC)/B(a/b/c)/C(通道) 哪一步。"
                + "【会话记录】分析操作题时要引用时间与动作。"
                + "读数可先调函数工具；改探头/校准/写寄存器/启动向导必须等用户点「执行建议」，"
                + "此时在文末另附：\n```act\n[{\"op\":\"cal_start_b\"}]\n```\n"
                + AiAct.Act_Hint();
            switch (m)
            {
                case 2:
                    s += " 当前是多传感器模式，对比各通道浓度/温度与串口占用，不要用 718 链路框架。";
                    break;
                case 3:
                    s += " 当前是 718 设备模式。链路为 HEX→DEC→×系数→线性→中值窗→一阶滞后→精密(一阶或快跟，不是卡尔曼)→屏显。"
                        + "分析链路落差时引用【机器预判】中的最大落差级。";
                    break;
                default:
                    s += " 当前是单传感器直连探头。关注 ConcK/TempK、T0 温补、FLAGS、0x0065 与上位机滤波是否叠滤、"
                        + "ΔC/ΔT 斜率、信号分析的低频/中频/高频能量。不要用 718 数据链路框架解释单机读数。";
                    break;
            }
            return s;
        }

        private static JArray ToolList()
        {
            return new JArray(
                OneTool("read_flag", "读取探头 FLAGS(0x0009) 并解码"),
                OneTool("read_regs", "读取探头说明书寄存器（FLAGS/浓度/温度/0065/序列号等）"),
                OneTool("read_conc", "读取当前浓度（十进制/HEX/物理值）"),
                OneTool("read_temp", "读取当前温度（十进制/HEX/物理值）"),
                OneTool("read_zero", "读取零点强度"),
                OneTool("read_full", "读取满量程强度"),
                OneTool("read_filter", "读取探头输出模式 0x0065（原始/滤波）"),
                OneTool("read_alarm", "读取上位机告警历史"),
                OneTool("read_sess", "读取本次会话采样与操作记录"),
                OneTool("read_frame", "读取通信页末次发送/接收 ASCII 帧"),
                OneTool("read_cal", "读取标定向导当前阶段与勾选步骤"),
                OneTool("read_tec", "读取 TEC 连接/实际温度/PTC 拟合"),
                OneTool("read_fit", "读取浓度 a/b/c、R0、采点与残差孪生摘要"));
        }

        private static JObject OneTool(string name, string desc)
        {
            return new JObject
            {
                ["type"] = "function",
                ["function"] = new JObject
                {
                    ["name"] = name,
                    ["description"] = desc,
                    ["parameters"] = new JObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JObject()
                    }
                }
            };
        }

        #endregion

        #region 718 快照 / 裁剪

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
                        + " 精密=" + x.Kal.ToString("0.00") + " 显示=" + x.Disp.ToString("0.00"));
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

        #endregion
    }
}
