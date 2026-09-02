using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================

    public sealed class t_AlarmEvt
    {
        public DateTime Time;
        public string Src = "";
        public string Kind = "";
        public double Value;
        public double Limit;
        public string Note = "";
    }

    // ==================== 区域：告警历史 ====================
    /* 内存最近 200 条，同时追加 logs/alarms.csv。 */
    public sealed class AlarmLog
    {
        #region 字段

        private readonly List<t_AlarmEvt> Items = new List<t_AlarmEvt>();
        private readonly HashSet<string> OverSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly object Gate = new object();
        private readonly string CsvPath;
        public const int MaxEvt = 200;

        #endregion

        #region 构造

        public AlarmLog(string logDir)
        {
            string dir = string.IsNullOrEmpty(logDir)
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs")
                : logDir;
            switch (Directory.Exists(dir) ? 1 : 0)
            {
                case 0:
                    Directory.CreateDirectory(dir);
                    break;
                default:
                    break;
            }
            CsvPath = Path.Combine(dir, "alarms.csv");
        }

        public AlarmLog() : this(null)
        {
        }

        #endregion

        #region 事件

        public event Action<t_AlarmEvt> Raised;

        #endregion

        #region 对外方法 Alm_

        public int Alm_Count
        {
            get
            {
                int n;
                lock (Gate)
                {
                    n = Items.Count;
                }
                return n;
            }
        }

        public void Alm_Feed(string src, double value, double limit, bool beep)
        {
            bool over;
            bool rise;
            bool fall;
            string key;

            key = string.IsNullOrEmpty(src) ? "通道" : src;
            over = value >= limit;
            rise = false;
            fall = false;
            lock (Gate)
            {
                rise = over && !OverSet.Contains(key);
                fall = !over && OverSet.Contains(key);
                switch (rise ? 1 : 0)
                {
                    case 1:
                        OverSet.Add(key);
                        break;
                    default:
                        break;
                }
                switch (fall ? 1 : 0)
                {
                    case 1:
                        OverSet.Remove(key);
                        break;
                    default:
                        break;
                }
            }
            switch (rise ? 1 : 0)
            {
                case 1:
                    Push(key, "超限", value, limit, beep);
                    break;
                default:
                    break;
            }
            switch (fall ? 1 : 0)
            {
                case 1:
                    Push(key, "恢复", value, limit, false);
                    break;
                default:
                    break;
            }
        }

        public List<t_AlarmEvt> Alm_Snapshot()
        {
            List<t_AlarmEvt> copy;
            lock (Gate)
            {
                copy = new List<t_AlarmEvt>(Items);
            }
            return copy;
        }

        public string Alm_Ctx(int n)
        {
            List<t_AlarmEvt> rows;
            StringBuilder sb;
            int i;
            int from;
            int cap;
            t_AlarmEvt e;

            rows = Alm_Snapshot();
            cap = (n < 1) ? 1 : n;
            from = (rows.Count > cap) ? (rows.Count - cap) : 0;
            sb = new StringBuilder();
            sb.Append("告警条数=" + rows.Count);
            switch (rows.Count > 0 ? 1 : 0)
            {
                case 0:
                    sb.AppendLine(" (无告警)");
                    break;
                default:
                    sb.AppendLine();
                    for (i = from; i < rows.Count; i++)
                    {
                        e = rows[i];
                        sb.AppendLine(e.Time.ToString("HH:mm:ss")
                            + " " + e.Src + " " + e.Kind
                            + " v=" + e.Value.ToString("0.00", CultureInfo.InvariantCulture)
                            + " 阈=" + e.Limit.ToString("0.00", CultureInfo.InvariantCulture)
                            + (string.IsNullOrEmpty(e.Note) ? "" : " " + e.Note));
                    }
                    break;
            }
            return sb.ToString();
        }

        public void Alm_Note(string text)
        {
            t_AlarmEvt evt = new t_AlarmEvt
            {
                Time = DateTime.Now,
                Src = "AI",
                Kind = "诊断",
                Note = ClipNote(text)
            };
            lock (Gate)
            {
                Items.Add(evt);
                switch (Items.Count > MaxEvt ? 1 : 0)
                {
                    case 1:
                        Items.RemoveRange(0, Items.Count - MaxEvt);
                        break;
                    default:
                        break;
                }
            }
            Action<t_AlarmEvt> h = Raised;
            switch (h != null ? 1 : 0)
            {
                case 1:
                    h(evt);
                    break;
                default:
                    break;
            }
            AppendCsv(evt);
        }

        public void Alm_Clear()
        {
            lock (Gate)
            {
                Items.Clear();
                OverSet.Clear();
            }
        }

        public void Alm_ExportCsv(string path)
        {
            List<t_AlarmEvt> rows = Alm_Snapshot();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("时间,来源,类型,数值,阈值");
            int i;
            for (i = 0; i < rows.Count; i++)
            {
                t_AlarmEvt e = rows[i];
                sb.Append(e.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(Escape(e.Src));
                sb.Append(',');
                sb.Append(Escape(e.Kind));
                sb.Append(',');
                sb.Append(e.Value.ToString("F3", CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(e.Limit.ToString("F3", CultureInfo.InvariantCulture));
                sb.AppendLine();
            }
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        #endregion

        #region 内部方法

        private void Push(string src, string kind, double value, double limit, bool beep)
        {
            t_AlarmEvt evt = new t_AlarmEvt
            {
                Time = DateTime.Now,
                Src = src,
                Kind = kind,
                Value = value,
                Limit = limit
            };
            lock (Gate)
            {
                Items.Add(evt);
                switch (Items.Count > MaxEvt ? 1 : 0)
                {
                    case 1:
                        Items.RemoveRange(0, Items.Count - MaxEvt);
                        break;
                    default:
                        break;
                }
            }
            switch (beep ? 1 : 0)
            {
                case 1:
                    Task.Run(() =>
                    {
                        try { Console.Beep(); }
                        catch { }
                    });
                    break;
                default:
                    break;
            }
            Action<t_AlarmEvt> h = Raised;
            switch (h != null ? 1 : 0)
            {
                case 1:
                    h(evt);
                    break;
                default:
                    break;
            }
            AppendCsv(evt);
        }

        private void AppendCsv(t_AlarmEvt e)
        {
            try
            {
                switch (File.Exists(CsvPath) ? 1 : 0)
                {
                    case 0:
                        File.WriteAllText(CsvPath, "时间,来源,类型,数值,阈值,备注\r\n", Encoding.UTF8);
                        break;
                    default:
                        break;
                }
                File.AppendAllText(CsvPath,
                    e.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                    + "," + Escape(e.Src) + "," + Escape(e.Kind)
                    + "," + e.Value.ToString("F3", CultureInfo.InvariantCulture)
                    + "," + e.Limit.ToString("F3", CultureInfo.InvariantCulture)
                    + "," + Escape(e.Note) + "\r\n",
                    Encoding.UTF8);
            }
            catch
            {
            }
        }

        private static string ClipNote(string t)
        {
            string s;
            s = (t ?? "").Replace("\r", " ").Replace("\n", " ");
            switch (s.Length > 240 ? 1 : 0)
            {
                case 1:
                    s = s.Substring(0, 240) + "...";
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string Escape(string s)
        {
            string t = s ?? "";
            switch (t.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? 1 : 0)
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
