using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Media;
using System.Text;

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
    public sealed class AlarmLog
    {
        #region 字段

        private readonly List<t_AlarmEvt> Items = new List<t_AlarmEvt>();
        private readonly HashSet<string> OverSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly object Gate = new object();
        public const int MaxEvt = 200;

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
                    try { SystemSounds.Exclamation.Play(); }
                    catch { }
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
