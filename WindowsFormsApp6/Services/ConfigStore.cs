using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using Newtonsoft.Json;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：配置持久化 ====================
    public sealed class ConfigStore
    {
        #region 字段

        private readonly string _baseDir;
        private readonly Action<string> _log;

        #endregion

        #region 构造

        public ConfigStore(string baseDir, Action<string> log)
        {
            _baseDir = baseDir;
            _log = log;
        }

        #endregion

        #region 路径

        private string SensorsPath
        {
            get { return Path.Combine(_baseDir, "sensors_config.json"); }
        }

        private string FilterPath
        {
            get { return Path.Combine(_baseDir, "filter_params.json"); }
        }

        private string AppPath
        {
            get { return Path.Combine(_baseDir, "app_config.json"); }
        }

        #endregion

        #region 对外方法 Sns_/Flt_

        public void Sns_Save(IList<SensorConfig> sensors)
        {
            try
            {
                var data = sensors.Select(s => new
                {
                    s.Name,
                    s.PortName,
                    s.BaudRate,
                    s.Parity,
                    s.DataBits,
                    s.StopBits,
                    s.SlaveId,
                    ColorArgb = s.CurveColor.ToArgb(),
                    s.Enabled,
                    s.IntervalMs,
                    s.ShowOnChart
                }).ToList();
                File.WriteAllText(SensorsPath, JsonConvert.SerializeObject(data, Formatting.Indented));
                _log?.Invoke("多传感器配置已保存");
            }
            catch (Exception ex)
            {
                _log?.Invoke($"保存多传感器配置失败: {ex.Message}");
            }
        }

        public List<SensorConfig> Sns_Load()
        {
            List<SensorConfig> result = new List<SensorConfig>();
            try
            {
                if (!File.Exists(SensorsPath))
                {
                    return result;
                }
                string json = File.ReadAllText(SensorsPath);
                List<t_SensorDto> data = JsonConvert.DeserializeObject<List<t_SensorDto>>(json);
                if (data == null)
                {
                    return result;
                }
                foreach (t_SensorDto item in data)
                {
                    SensorConfig sensor = new SensorConfig
                    {
                        Name = string.IsNullOrEmpty(item.Name) ? "传感器" : item.Name,
                        PortName = string.IsNullOrEmpty(item.PortName) ? "COM1" : item.PortName,
                        BaudRate = item.BaudRate > 0 ? item.BaudRate : 115200,
                        Parity = item.Parity,
                        DataBits = item.DataBits > 0 ? item.DataBits : 8,
                        StopBits = item.StopBits,
                        SlaveId = item.SlaveId > 0 ? item.SlaveId : 248,
                        CurveColor = Color.FromArgb(item.ColorArgb != 0 ? item.ColorArgb : Color.Beige.ToArgb()),
                        Enabled = item.Enabled,
                        IntervalMs = item.IntervalMs > 0 ? item.IntervalMs : 500,
                        ShowOnChart = item.ShowOnChart
                    };
                    result.Add(sensor);
                }
                _log?.Invoke($"已加载 {result.Count} 个传感器配置");
            }
            catch (Exception ex)
            {
                _log?.Invoke($"加载多传感器配置失败: {ex.Message}");
            }
            return result;
        }

        public void Flt_Save(object filterParams)
        {
            try
            {
                File.WriteAllText(FilterPath, JsonConvert.SerializeObject(filterParams, Formatting.Indented));
                _log?.Invoke("滤波参数已保存");
            }
            catch (Exception ex)
            {
                _log?.Invoke($"保存滤波参数失败: {ex.Message}");
            }
        }

        public T Flt_Load<T>() where T : class
        {
            T result = null;
            try
            {
                if (!File.Exists(FilterPath))
                {
                    return result;
                }
                result = JsonConvert.DeserializeObject<T>(File.ReadAllText(FilterPath));
                _log?.Invoke("滤波参数已加载");
            }
            catch (Exception ex)
            {
                _log?.Invoke($"加载滤波参数失败: {ex.Message}");
            }
            return result;
        }

        public t_AppConfig App_Load()
        {
            t_AppConfig cfg = new t_AppConfig();
            try
            {
                if (!File.Exists(AppPath))
                {
                    return cfg;
                }
                t_AppConfig loaded = JsonConvert.DeserializeObject<t_AppConfig>(File.ReadAllText(AppPath));
                if (loaded != null)
                {
                    cfg = loaded;
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke("加载应用配置失败: " + ex.Message);
            }
            return cfg;
        }

        public void App_Save(t_AppConfig cfg)
        {
            try
            {
                if (cfg == null)
                {
                    return;
                }
                File.WriteAllText(AppPath, JsonConvert.SerializeObject(cfg, Formatting.Indented));
            }
            catch (Exception ex)
            {
                _log?.Invoke("保存应用配置失败: " + ex.Message);
            }
        }

        #endregion

        #region 内部类型

        private sealed class t_SensorDto
        {
            public string Name { get; set; }
            public string PortName { get; set; }
            public int BaudRate { get; set; } = 115200;
            public Parity Parity { get; set; } = Parity.None;
            public int DataBits { get; set; } = 8;
            public StopBits StopBits { get; set; } = StopBits.One;
            public int SlaveId { get; set; } = 248;
            public int ColorArgb { get; set; }
            public bool Enabled { get; set; } = true;
            public int IntervalMs { get; set; } = 500;
            public bool ShowOnChart { get; set; } = true;
        }

        #endregion
    }

    public sealed class t_CommCfg
    {
        public string Port = "";
        public string Baud = "115200";
        public string Parity = "None";
        public string DataBits = "8";
        public string StopBits = "One";
        public int SlaveId = 248;
        public int IntervalMs = 500;
    }

    public sealed class t_HostCfg
    {
        public string Baud = "115200";
        public int IntervalIndex = 2;
        public bool Fast = true;
        public int UpMsIndex = 1;
        public decimal Alarm = 10;
        public decimal LocalG = 16;
        public decimal LocalA = 16;
        public decimal TargetG = 16;
        public decimal TargetA = 16;
        public decimal Channel = 0;
        public int AirIndex = 0;
        public string DeepSeekKey = "";
        public bool AiReason;
        public bool AiAllPage;
        public bool AiAutoAlm;
    }

    public sealed class t_AppConfig
    {
        public t_CommCfg Comm = new t_CommCfg();
        public t_HostCfg Host = new t_HostCfg();
        public bool MultiMode;
    }
}
