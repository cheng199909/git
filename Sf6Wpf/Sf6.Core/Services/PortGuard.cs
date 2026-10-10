using System;
using System.Collections.Generic;
using System.Text;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：串口占用方 ====================
    public enum t_PortOwner
    {
        None = 0,
        Single = 1,
        Multi = 2,
        Host718 = 3,
        Tec = 4,
        Dmt143 = 5,
        HostConsole = 6
    }

    // ==================== 区域：全局串口互斥 ====================
    /* 单机/多传感器/718 互斥占口，禁止同一 COM 被两路同时打开。 */
    public sealed class PortGuard
    {
        #region 字段

        private readonly object _lock = new object();
        private readonly Dictionary<string, t_PortOwner> _map =
            new Dictionary<string, t_PortOwner>(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region 对外方法

        public bool TryAcquire(string port, t_PortOwner owner, out string reason)
        {
            bool ok = false;
            reason = string.Empty;
            switch (string.IsNullOrEmpty(port) || (owner == t_PortOwner.None) ? 1 : 0)
            {
                case 1:
                    reason = "串口无效";
                    break;
                default:
                    lock (_lock)
                    {
                        t_PortOwner cur;
                        switch (_map.TryGetValue(port, out cur) ? 1 : 0)
                        {
                            case 1:
                                switch (cur == owner ? 1 : 0)
                                {
                                    case 1:
                                        ok = true;
                                        break;
                                    default:
                                        reason = port + " 已被" + OwnerName(cur) + "占用";
                                        break;
                                }
                                break;
                            default:
                                _map[port] = owner;
                                ok = true;
                                break;
                        }
                    }
                    break;
            }
            return ok;
        }

        public void Release(string port, t_PortOwner owner)
        {
            switch (string.IsNullOrEmpty(port) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    lock (_lock)
                    {
                        t_PortOwner cur;
                        switch (_map.TryGetValue(port, out cur) && (cur == owner) ? 1 : 0)
                        {
                            case 1:
                                _map.Remove(port);
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
        }

        public void ReleaseOwner(t_PortOwner owner)
        {
            lock (_lock)
            {
                List<string> drop = new List<string>();
                foreach (KeyValuePair<string, t_PortOwner> kv in _map)
                {
                    switch (kv.Value == owner ? 1 : 0)
                    {
                        case 1:
                            drop.Add(kv.Key);
                            break;
                        default:
                            break;
                    }
                }
                int i;
                for (i = 0; i < drop.Count; i++)
                {
                    _map.Remove(drop[i]);
                }
            }
        }

        public string Describe()
        {
            string text;
            lock (_lock)
            {
                switch (_map.Count)
                {
                    case 0:
                        text = "未连接";
                        break;
                    default:
                        StringBuilder sb = new StringBuilder();
                        foreach (KeyValuePair<string, t_PortOwner> kv in _map)
                        {
                            if (sb.Length > 0)
                            {
                                sb.Append("  |  ");
                            }
                            sb.Append(OwnerName(kv.Value));
                            sb.Append(' ');
                            sb.Append(kv.Key);
                        }
                        text = sb.ToString();
                        break;
                }
            }
            return text;
        }

        #endregion

        #region 内部方法

        private static string OwnerName(t_PortOwner owner)
        {
            string name;
            switch (owner)
            {
                case t_PortOwner.Single:
                    name = "单传感器";
                    break;
                case t_PortOwner.Multi:
                    name = "多传感器";
                    break;
                case t_PortOwner.Host718:
                    name = "718设备";
                    break;
                case t_PortOwner.Tec:
                    name = "TEC温控";
                    break;
                case t_PortOwner.Dmt143:
                    name = "DMT143";
                    break;
                case t_PortOwner.HostConsole:
                    name = "718串口调试";
                    break;
                default:
                    name = "未知";
                    break;
            }
            return name;
        }

        #endregion
    }
}
