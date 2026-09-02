using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================

    public sealed class t_SampEvt
    {
        public DateTime Time;
        public string Src = "";
        public string Chan = "";
        public double Conc;
        public double Temp = double.NaN;
        public string Extra = "";
    }

    public sealed class t_OpEvt
    {
        public DateTime Time;
        public string Kind = "";
        public string Detail = "";
        public string Page = "";
    }

    // ==================== 区域：会话记录（采样+操作落盘） ====================
    /* 采样与操作分文件缓冲写盘；AI 上下文从此拼时间线。 */
    public sealed class SessionLog
    {
        #region 字段

        private readonly object Gate = new object();
        private readonly List<t_SampEvt> SampMem = new List<t_SampEvt>();
        private readonly List<t_OpEvt> OpMem = new List<t_OpEvt>();
        private readonly string Dir;
        private DateTime LastSampFlush = DateTime.MinValue;
        private DateTime LastOpFlush = DateTime.MinValue;
        private readonly List<string> SampBuf = new List<string>();
        private readonly List<string> OpBuf = new List<string>();
        private readonly Dictionary<string, DateTime> SampGate =
            new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        public const int MemSamp = 800;
        public const int MemOp = 300;
        private const int FlushN = 20;
        private const int SampMinMs = 400;

        #endregion

        #region 构造

        public SessionLog(string baseDir)
        {
            Dir = Path.Combine(string.IsNullOrEmpty(baseDir)
                ? AppDomain.CurrentDomain.BaseDirectory
                : baseDir, "logs");
            switch (Directory.Exists(Dir) ? 1 : 0)
            {
                case 0:
                    Directory.CreateDirectory(Dir);
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region 对外 Log_

        public string Log_Dir
        {
            get { return Dir; }
        }

        public int Log_SampCount
        {
            get
            {
                int n;
                lock (Gate) { n = SampMem.Count; }
                return n;
            }
        }

        public int Log_OpCount
        {
            get
            {
                int n;
                lock (Gate) { n = OpMem.Count; }
                return n;
            }
        }

        public void Log_Samp(string src, string chan, double conc, double temp, string extra)
        {
            t_SampEvt e;
            string line;
            string key;
            DateTime last;
            int skip;

            key = (src ?? "") + "|" + (chan ?? "");
            skip = 0;
            lock (Gate)
            {
                switch (SampGate.TryGetValue(key, out last) ? 1 : 0)
                {
                    case 1:
                        skip = ((DateTime.Now - last).TotalMilliseconds < SampMinMs) ? 1 : 0;
                        break;
                    default:
                        break;
                }
                switch (skip)
                {
                    case 0:
                        SampGate[key] = DateTime.Now;
                        break;
                    default:
                        break;
                }
            }
            switch (skip)
            {
                case 0:
                    e = new t_SampEvt
                    {
                        Time = DateTime.Now,
                        Src = src ?? "",
                        Chan = chan ?? "",
                        Conc = conc,
                        Temp = temp,
                        Extra = extra ?? ""
                    };
                    line = CsvSamp(e);
                    lock (Gate)
                    {
                        SampMem.Add(e);
                        switch (SampMem.Count > MemSamp ? 1 : 0)
                        {
                            case 1:
                                SampMem.RemoveRange(0, SampMem.Count - MemSamp);
                                break;
                            default:
                                break;
                        }
                        SampBuf.Add(line);
                        switch ((SampBuf.Count >= FlushN)
                            || ((DateTime.Now - LastSampFlush).TotalSeconds >= 5) ? 1 : 0)
                        {
                            case 1:
                                FlushBuf(SampBuf, SampPath(), "时间,来源,通道,浓度,温度,附加");
                                LastSampFlush = DateTime.Now;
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

        public void Log_Op(string kind, string detail, string page)
        {
            t_OpEvt e;
            string line;
            e = new t_OpEvt
            {
                Time = DateTime.Now,
                Kind = kind ?? "",
                Detail = detail ?? "",
                Page = page ?? ""
            };
            line = CsvOp(e);
            lock (Gate)
            {
                OpMem.Add(e);
                switch (OpMem.Count > MemOp ? 1 : 0)
                {
                    case 1:
                        OpMem.RemoveRange(0, OpMem.Count - MemOp);
                        break;
                    default:
                        break;
                }
                OpBuf.Add(line);
                switch ((OpBuf.Count >= 5)
                    || ((DateTime.Now - LastOpFlush).TotalSeconds >= 2) ? 1 : 0)
                {
                    case 1:
                        FlushBuf(OpBuf, OpPath(), "时间,类型,页面,详情");
                        LastOpFlush = DateTime.Now;
                        break;
                    default:
                        break;
                }
            }
        }

        public void Log_Flush()
        {
            lock (Gate)
            {
                FlushBuf(SampBuf, SampPath(), "时间,来源,通道,浓度,温度,附加");
                FlushBuf(OpBuf, OpPath(), "时间,类型,页面,详情");
                LastSampFlush = DateTime.Now;
                LastOpFlush = DateTime.Now;
            }
        }

        public string Log_Ctx(int sampN, int opN)
        {
            StringBuilder sb;
            List<t_SampEvt> samp;
            List<t_OpEvt> ops;
            int i;
            int from;
            t_SampEvt s;
            t_OpEvt o;

            sb = new StringBuilder();
            lock (Gate)
            {
                samp = new List<t_SampEvt>(SampMem);
                ops = new List<t_OpEvt>(OpMem);
            }
            sb.AppendLine("【会话记录】采样内存=" + samp.Count
                + " 操作内存=" + ops.Count
                + " 目录=" + Dir);
            from = (samp.Count > sampN) ? (samp.Count - sampN) : 0;
            sb.AppendLine("最近采样:");
            switch (samp.Count > 0 ? 1 : 0)
            {
                case 0:
                    sb.AppendLine("(尚无采样落盘记录)");
                    break;
                default:
                    for (i = from; i < samp.Count; i++)
                    {
                        s = samp[i];
                        sb.AppendLine(s.Time.ToString("HH:mm:ss.fff")
                            + " " + s.Src + "/" + s.Chan
                            + " c=" + F(s.Conc)
                            + " t=" + (double.IsNaN(s.Temp) ? "-" : F(s.Temp))
                            + (string.IsNullOrEmpty(s.Extra) ? "" : " " + s.Extra));
                    }
                    break;
            }
            from = (ops.Count > opN) ? (ops.Count - opN) : 0;
            sb.AppendLine("最近操作:");
            switch (ops.Count > 0 ? 1 : 0)
            {
                case 0:
                    sb.AppendLine("(尚无操作记录)");
                    break;
                default:
                    for (i = from; i < ops.Count; i++)
                    {
                        o = ops[i];
                        sb.AppendLine(o.Time.ToString("HH:mm:ss")
                            + " [" + o.Kind + "]"
                            + (string.IsNullOrEmpty(o.Page) ? "" : " @" + o.Page)
                            + " " + o.Detail);
                    }
                    break;
            }
            sb.Append(StatTail(samp));
            return sb.ToString();
        }

        public List<t_OpEvt> Log_Ops()
        {
            List<t_OpEvt> copy;
            lock (Gate)
            {
                copy = new List<t_OpEvt>(OpMem);
            }
            return copy;
        }

        #endregion

        #region 内部

        private string SampPath()
        {
            return Path.Combine(Dir, "samples_" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
        }

        private string OpPath()
        {
            return Path.Combine(Dir, "ops_" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
        }

        private static void FlushBuf(List<string> buf, string path, string header)
        {
            switch (buf.Count > 0 ? 1 : 0)
            {
                case 1:
                    switch (File.Exists(path) ? 1 : 0)
                    {
                        case 0:
                            File.WriteAllText(path, header + "\r\n", Encoding.UTF8);
                            break;
                        default:
                            break;
                    }
                    File.AppendAllLines(path, buf, Encoding.UTF8);
                    buf.Clear();
                    break;
                default:
                    break;
            }
        }

        private static string CsvSamp(t_SampEvt e)
        {
            return e.Time.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                + "," + Esc(e.Src) + "," + Esc(e.Chan)
                + "," + F(e.Conc)
                + "," + (double.IsNaN(e.Temp) ? "" : F(e.Temp))
                + "," + Esc(e.Extra);
        }

        private static string CsvOp(t_OpEvt e)
        {
            return e.Time.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                + "," + Esc(e.Kind) + "," + Esc(e.Page) + "," + Esc(e.Detail);
        }

        private static string StatTail(List<t_SampEvt> samp)
        {
            StringBuilder sb;
            int i;
            int from;
            int n;
            double min;
            double max;
            double sum;
            double v;

            sb = new StringBuilder();
            n = 0;
            min = 0;
            max = 0;
            sum = 0;
            from = (samp.Count > 100) ? (samp.Count - 100) : 0;
            for (i = from; i < samp.Count; i++)
            {
                v = samp[i].Conc;
                if (double.IsNaN(v)) { continue; }
                switch (n)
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
                n++;
            }
            switch (n > 0 ? 1 : 0)
            {
                case 1:
                    sb.AppendLine("落盘采样近段 n=" + n
                        + " min=" + F(min) + " max=" + F(max)
                        + " 均=" + F(sum / n));
                    break;
                default:
                    break;
            }
            return sb.ToString();
        }

        private static string F(double v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Esc(string s)
        {
            string t;
            t = (s ?? "").Replace("\r", " ").Replace("\n", " ");
            switch (t.IndexOfAny(new[] { ',', '"' }) >= 0 ? 1 : 0)
            {
                case 1:
                    t = "\"" + t.Replace("\"", "\"\"") + "\"";
                    break;
                default:
                    break;
            }
            return t;
        }

        #endregion
    }
}
