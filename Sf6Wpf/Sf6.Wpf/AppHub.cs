using System;
using System.IO;
using ModbusASCIIClient;
using ModbusASCIIClient.Models;
using ModbusASCIIClient.Services;

namespace Sf6.Wpf
{
    // ==================== 区域：应用服务枢纽 ====================
    public sealed class AppHub
    {
        #region 字段

        public readonly t_AppState State = new t_AppState();
        public readonly ModbusASCIIProtocol Proto = new ModbusASCIIProtocol();
        public readonly PortGuard Ports = new PortGuard();
        public AlarmLog Alarms;
        public readonly t_LinkWatch SingleWatch = new t_LinkWatch();
        public ConfigStore Store;
        public SessionLog Sess;
        public RateLimitedLog Rate;
        public FilterPipeline Filter;
        public MonitorService Monitor;
        public SensorManager Sensors;
        public readonly TecRs232Client Tec = new TecRs232Client();
        public t_AppConfig Cfg = new t_AppConfig();
        public Action<string> Log = s => { };

        #endregion

        #region 对外 Hub_

        public void Hub_Init(Action<string> log, Func<bool> enMed, Func<bool> enKal, Func<bool> enMk,
            Func<bool> enStd, Func<double, double, double> tempCorrect, Action<double, double> onSample,
            Func<bool> tryReconnect)
        {
            Log = log ?? (s => { });
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            TrySeedCfg(dir);
            Rate = new RateLimitedLog(Log);
            Store = new ConfigStore(dir, Log);
            Sess = new SessionLog(dir);
            Alarms = new AlarmLog(Sess.Log_Dir);
            Filter = new FilterPipeline(State, Log);
            Tec.Log = Log;
            Monitor = new MonitorService(State, () => Proto, Filter, Rate, enMed, enKal, enMk, enStd,
                tempCorrect, onSample, tryReconnect, ReadTecTemp);
            Sensors = new SensorManager(State, Store, Rate, Log, Ports, Sess);
            Cfg = Store.App_Load() ?? new t_AppConfig();
            int i;
            for (i = 0; i < State.CustomChannels.Length; i++)
            {
                if (State.CustomChannels[i] == null)
                {
                    State.CustomChannels[i] = new CustomRegChannel();
                }
            }
        }

        /* 首次启动从旧 WinForms Debug 目录复制配置，便于对照。 */
        private static void TrySeedCfg(string dir)
        {
            string[] names = { "app_config.json", "sensors_config.json", "filter_params.json" };
            string old = Path.GetFullPath(Path.Combine(dir, "..", "..", "..", "..", "WindowsFormsApp6", "bin", "Debug"));
            int i;
            for (i = 0; i < names.Length; i++)
            {
                string dst = Path.Combine(dir, names[i]);
                string src = Path.Combine(old, names[i]);
                switch (File.Exists(dst) || !File.Exists(src) ? 1 : 0)
                {
                    case 0:
                        File.Copy(src, dst, false);
                        break;
                    default:
                        break;
                }
            }
        }

        private double? ReadTecTemp()
        {
            double t;
            t = double.NaN;
            switch (Tec.IsConnected && Tec.TryActTemp(out t) ? 1 : 0)
            {
                case 1:
                    return t;
                default:
                    return null;
            }
        }

        public void Hub_RecOp(string kind, string detail, string page)
        {
            switch (Sess == null ? 1 : 0)
            {
                case 0:
                    Sess.Log_Op(kind, detail, page);
                    break;
                default:
                    break;
            }
        }

        #endregion
    }
}
