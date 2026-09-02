using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：多传感器统一导出 ====================
    /* 宽表 CSV：时间为行、各传感器浓度为列。 */
    public static class MultiSensorExport
    {
        #region 对外方法

        public static void Exp_WriteWideCsv(string filePath, IList<SensorConfig> sensors)
        {
            List<SensorConfig> list = sensors.Where(s => s != null && s.TimeStamps.Count > 0).ToList();
            if (list.Count == 0)
            {
                throw new InvalidOperationException("没有可导出的多传感器数据");
            }

            // 重名保护：同名传感器在导出时追加序号，避免字典冲突
            Dictionary<string, int> nameCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            List<string> safeNames = new List<string>();
            foreach (SensorConfig s in list)
            {
                string baseName = string.IsNullOrEmpty(s.Name) ? "传感器" : s.Name;
                int n;
                if (nameCount.TryGetValue(baseName, out n))
                {
                    nameCount[baseName] = n + 1;
                    safeNames.Add($"{baseName}_{n + 1}");
                }
                else
                {
                    nameCount[baseName] = 1;
                    safeNames.Add(baseName);
                }
            }

            SortedSet<DateTime> seconds = new SortedSet<DateTime>();
            List<Dictionary<DateTime, t_Sample>> maps = new List<Dictionary<DateTime, t_Sample>>();
            foreach (SensorConfig s in list)
            {
                Dictionary<DateTime, t_Sample> map = BuildSecondMap(s);
                maps.Add(map);
                foreach (DateTime k in map.Keys)
                {
                    seconds.Add(k);
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("时间");
            int i;
            for (i = 0; i < list.Count; i++)
            {
                sb.Append(',').Append(Escape(safeNames[i])).Append("浓度");
                sb.Append(',').Append(Escape(safeNames[i])).Append("温度");
            }
            sb.AppendLine();

            foreach (DateTime sec in seconds)
            {
                sb.Append(sec.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                for (i = 0; i < list.Count; i++)
                {
                    t_Sample sample;
                    switch (maps[i].TryGetValue(sec, out sample))
                    {
                        case true:
                            sb.Append(',').Append(sample.Conc.ToString("F3", CultureInfo.InvariantCulture));
                            sb.Append(',').Append(sample.Temp.ToString("F2", CultureInfo.InvariantCulture));
                            break;
                        default:
                            sb.Append(",,");
                            break;
                    }
                }
                sb.AppendLine();
            }

            // 原子写入：先写临时文件再替换，避免崩溃导致半截文件
            string dir = Path.GetDirectoryName(filePath);
            string tmp = Path.Combine(dir ?? ".", Path.GetFileName(filePath) + ".tmp");
            File.WriteAllText(tmp, sb.ToString(), Encoding.UTF8);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            File.Move(tmp, filePath);
        }

        #endregion

        #region 内部类型与方法

        private struct t_Sample
        {
            public double Conc;
            public double Temp;
        }

        private static DateTime FloorSecond(DateTime t)
        {
            return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second);
        }

        private static Dictionary<DateTime, t_Sample> BuildSecondMap(SensorConfig s)
        {
            Dictionary<DateTime, t_Sample> map = new Dictionary<DateTime, t_Sample>();
            lock (s)
            {
                int n = Math.Min(s.TimeStamps.Count, Math.Min(s.ConcentrationData.Count, s.TemperatureData.Count));
                int i;
                for (i = 0; i < n; i++)
                {
                    DateTime key = FloorSecond(s.TimeStamps[i]);
                    map[key] = new t_Sample
                    {
                        Conc = s.ConcentrationData[i],
                        Temp = s.TemperatureData[i]
                    };
                }
            }
            return map;
        }

        private static string Escape(string name)
        {
            string result = name ?? string.Empty;
            if (result.IndexOf(',') >= 0 || result.IndexOf('"') >= 0)
            {
                result = "\"" + result.Replace("\"", "\"\"") + "\"";
            }
            return result;
        }

        #endregion
    }
}
