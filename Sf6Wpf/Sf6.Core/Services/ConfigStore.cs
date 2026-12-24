using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：配置持久化 ====================
    /* 原子写盘；DeepSeek Key 用当前用户 DPAPI 加密后带 dpapi: 前缀保存。 */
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
                    ColorArgb = s.ColorArgb,
                    s.Enabled,
                    s.IntervalMs,
                    s.ShowOnChart
                }).ToList();
                FileAtom.Write(SensorsPath, JsonConvert.SerializeObject(data, Formatting.Indented));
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
                        ColorArgb = item.ColorArgb != 0 ? item.ColorArgb : unchecked((int)0xFFF5F5DC),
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
                FileAtom.Write(FilterPath, JsonConvert.SerializeObject(filterParams, Formatting.Indented));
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
                    if ((cfg.Host != null) && !string.IsNullOrEmpty(cfg.Host.DeepSeekKey))
                    {
                        cfg.Host.DeepSeekKey = SecretBox.Unprotect(cfg.Host.DeepSeekKey);
                    }
                    if (cfg.WorkMode == 0)
                    {
                        cfg.WorkMode = cfg.MultiMode ? 2 : 0;
                    }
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
                if (cfg.Host == null)
                {
                    cfg.Host = new t_HostCfg();
                }
                string plain = cfg.Host.DeepSeekKey ?? "";
                cfg.Host.DeepSeekKey = SecretBox.Protect(plain);
                FileAtom.Write(AppPath, JsonConvert.SerializeObject(cfg, Formatting.Indented));
                cfg.Host.DeepSeekKey = plain;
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

    // ==================== 区域：原子写文件 ====================
    /* 先写 .tmp 再 Replace，避免断电留下半截 JSON，并保留上一版备份。 */
    public static class FileAtom
    {
        public static void Write(string path, string text)
        {
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            File.WriteAllText(tmp, text, Encoding.UTF8);
            switch (File.Exists(path) ? 1 : 0)
            {
                case 1:
                    try
                    {
                        File.Replace(tmp, path, bak, true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Move(tmp, path, true);
                    }
                    break;
                default:
                    File.Move(tmp, path);
                    break;
            }
        }
    }

    // ==================== 区域：密钥保护 ====================
    /* CurrentUser DPAPI；落盘串以 dpapi: 前缀标识密文。 */
    [SupportedOSPlatform("windows")]
    public static class SecretBox
    {
        private const string Prefix = "dpapi:";

        public static string Protect(string plain)
        {
            string outp = "";
            switch (string.IsNullOrEmpty(plain) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        byte[] raw = Encoding.UTF8.GetBytes(plain);
                        byte[] enc = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
                        outp = Prefix + Convert.ToBase64String(enc);
                    }
                    catch
                    {
                        outp = plain;
                    }
                    break;
            }
            return outp;
        }

        public static string Unprotect(string stored)
        {
            string outp = stored ?? "";
            switch ((outp.Length >= Prefix.Length) && outp.StartsWith(Prefix, StringComparison.Ordinal) ? 1 : 0)
            {
                case 1:
                    try
                    {
                        byte[] enc = Convert.FromBase64String(outp.Substring(Prefix.Length));
                        byte[] raw = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                        outp = Encoding.UTF8.GetString(raw);
                    }
                    catch
                    {
                        outp = "";
                    }
                    break;
                default:
                    break;
            }
            return outp;
        }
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
        public double ConcK = 0.01;
        public double TempK = 0.1;
        public string TecPort = "";
        public string TecBaud = "57600";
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
        public bool AiReason = true;
        public bool AiAllPage;
        public bool AiAutoAlm;
        public string AiUrl = "https://api.deepseek.com/chat/completions";
        public string AiModel = "deepseek-flash";
        public bool AiSeeChart;
        /* 0=未选 1=单机 2=多机 3=718 4=新寄存器 */
        public int WorkMode;
        /* 718 上位机 TEC 温补，与单传感器红外温补分开 */
        public bool TecCorrOn;
        public double TecK = -0.3;
        public double TecT0 = 25.0;
        /* 718 上位机红外温补，可与 TEC 同时开 */
        public bool IrCorrOn;
        public double IrK = -0.3;
        public double IrT0 = 25.0;
        /* 红外温度超前/滞后补偿通道 ir1t_ll；原 ir1t 不变 */
        public double IrLlTauZ = 5.0;
        public double IrLlTauP = 2.0;
        public bool IrLlCorrOn = true;
        /* 718 图表缓冲点数：400/800/2000/5000/10000 */
        public int ChartCap = 800;
        /* 通道 Id -> #RRGGBB */
        public Dictionary<string, string> ChartHex = new Dictionary<string, string>();
        /* 718 设备调试串口（console/msh，非 LoRa A39） */
        public string ConsolePort = "";
        public string ConsoleBaud = "115200";
    }

    public sealed class t_AppConfig
    {
        public t_CommCfg Comm = new t_CommCfg();
        public t_HostCfg Host = new t_HostCfg();
        public bool MultiMode;
        public int WorkMode;
        /* 温差关系、信号分析默认隐藏，需要时再打开。 */
        public bool ShowTabRel;
        public bool ShowTabSig;
        public int CorrMode;
        public int CorrSrc;
        public double CorrK1 = -0.3;
        public double CorrK2;
        public double[] CorrK1s;
        public double[] CorrK2s;
        public bool CorrOn;
        public bool CorrLlOn;
        public double CorrLlTauZ = 5.0;
        public double CorrLlTauP = 2.0;
        public List<t_CorrSnap> CorrHist = new List<t_CorrSnap>();
        public int ChartCap = 400;
        /* 勾选：每次刷新横纵轴都撑满。取消：纵轴保持。 */
        public bool ChartAutoY = true;
        /* 通信日志保留分钟。0=不按时间裁，最多仍留 8000 行。 */
        public int LogKeepMin = 10;
        public bool ShowTemp;
        public bool ShowTec;
        public bool ShowFa;
        public bool ShowFaC;
        public bool ChartVisSet;
        public bool ShowConc = true;
        public bool ShowCorr = true;
        public bool ShowMed = true;
        public bool ShowKal = true;
        public bool ShowMk = true;
        public bool ShowStd = true;
        public bool? ShowPa0d;
        public bool? ShowPa1d;
        public bool? ShowPa0s;
        public bool? ShowPa1s;
        public bool ReadVisSet;
        public bool ReadConc;
        public bool ReadCorr;
        public bool ReadSeg;
        public bool ReadPtc;
        public bool ReadTemp = true;
        public bool ReadFlt;
        public bool ReadY = true;
        public bool ReadX = true;
        public bool ReadFa = true;
        public bool ReadFa0 = true;
        public bool ReadC = true;
        public bool ReadFwFa0;
        public bool ReadFwFa;
        public double FaRZero;
        public double FaK0;
        public double FaGain;
        public double FaGainFit;
        public double FaGainPhys;
        public double FaCalGas = 50;
        public int FaCmode;
        public double FaAlpha = 0.001;
        public double FaAlphaPhys = 0.001;
        public double FaAlphaFit = 0.001;
        public double FaFitA;
        public double FaFitB;
        public double FaPhysSpan;
        public double FaPhysB;
        public double FaPhysC;
        public double SplitFa = 0.255;
        public double SplitFa0;
        public double SplitGas = 100.0;
        public int SplitLoRank = 3;
        /* 0=低端三次项 1=低端指数。旧配置缺这项时按指数读。 */
        public int SplitLoKind = 1;
        public double SplitLoPolyA;
        public double SplitLoPolyB;
        public double SplitLoPolyC;
        public double SplitLoA = 0.428676;
        public double SplitLoB = 0.00510573;
        public double SplitLoC = 1.03239;
        public double SplitHiSpan = 0.594914;
        public double SplitHiB = 0.00707348;
        public double SplitHiC = 0.864587;
        public bool SplitSpanFree;
        public bool FaDOn;
        public double FaD;
        public bool FaExpOn;
        public double FaExpT0 = 24.1;
        public double FaExpZ;
        public double FaExpAlpha;
        public double FaExpSpan = 10000.0;
        public bool FaQuadOn = true;
        public double FaQuadT0 = 25.0;
        public double FaQuadB = 8.26e-5;
        public double FaQuadP = -0.003208;
        public double FaQuadQ = 0.011781;
        public double FaQuadA0 = 9.8968838e-5;
        public double FaQuadA1 = -0.0017075873;
        public double FaQuadA2 = 0.014483347;
        public double FaQuadBt0 = -9.0628586e-7;
        public double FaQuadBt1 = -5.5565344e-6;
        public int DriftKb;
        public double DriftK;
        public double DriftB;
        public double DriftT0 = 28.0;
        public double[] FaExpPtGas;
        public double[] FaExpPtFa;
        public double[] FaExpPtT;
        public int[] FaExpPtN;
        public int[] FaExpPtUse;
        public double RegHiZero;
        public double[] FaFitGas;
        public double[] FaFitFaP;
        public double[] FaFitT;
        public double[] FaFitY;
        public double[] FaFitX;
        public int[] FaFitRole;
        public double FaFitAvgSec = 10;
        public double NoiseZeroRef;
        public double NoiseZeroSig;
        public double NoiseSpanSig;
        public double NoiseSpanGas;
        public List<t_FaFitSnap> FaFitHist = new List<t_FaFitSnap>();
        public List<t_ChFitSnap> ChFitHist = new List<t_ChFitSnap>();
        public List<t_FaZeroSnap> FaZeroHist = new List<t_FaZeroSnap>();
        public List<t_TecFitSnap> TecFitHist = new List<t_TecFitSnap>();
        public List<t_IrFixSnap> IrFixHist = new List<t_IrFixSnap>();
        public bool ChEn;
        public bool ChToFa = true;
        public int ChMode = TempCorr.ModeRat;
        public double ChT0 = 25.0;
        public double ChY0;
        public double ChYk1;
        public double ChYk2;
        public double ChX0;
        public double ChXk1;
        public double ChXk2;
        public int[] ChartKind;
        public string[] ChartHex;
        public string[] RegAddr;
        public bool[] RegShow;
        public int FltWin = 7;
        public double FltA = 0.20;
        public bool FltMed = true;
        public bool FltKal;
        public bool FltMk;
        public bool FltStd;
        public int FltMedWin = 3;
        public double FltAlpha = 0.2;
        public double FltQ = 1e-4;
        public double FltR = 0.06;
        public int FltMkWin = 3;
        public double FltMkQ = 1e-4;
        public double FltMkR = 0.1;
        public int FltStdWin = 7;
        public double FltStdA = 0.70;
        public double FltStdThr = 0.5;
        public int FltStdN = 3;
        /* 数据记录/保存 CSV 共用列：浓度,温度,修正,浓度原始,温度原始,滤波,PTC,PA0,PA1,R,FA,C,A1-A4,参考/测量拟合与补偿,R星/FA星/C星 */
        public bool[] RecCols;
    }
}
