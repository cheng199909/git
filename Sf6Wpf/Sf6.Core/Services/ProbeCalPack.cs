using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ModbusASCIIClient.Models;
using Newtonsoft.Json;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：探头标定寄存器备份包 ====================
    /* 刷固件会清拟合参数。导出 JSON，恢复或换板后一键写回。 */

    public sealed class t_ProbeCalReg
    {
        public ushort Addr;
        public string Name = "";
        public string Group = "";
        public ushort Val;
        public string Hex = "";
        /* 1=探头无此寄存器或读超时，导出时按 0 占位 */
        public int Def;
    }

    public sealed class t_ProbeCalPack
    {
        public string Kind = "ProbeCalPack";
        public int Ver = 1;
        public string At = "";
        public string Sn = "";
        public string ProbeVer = "";
        public int SlaveId;
        public string Note = "";
        public List<string> Miss = new List<string>();
        public List<t_ProbeCalReg> Regs = new List<t_ProbeCalReg>();
    }

    public sealed class t_ProbeCalIo
    {
        public int Ok;
        public int Fail;
        public int Mismatch;
        public int Skip;
        public string Msg = "";
    }

    public static class ProbeCalPack
    {
        public const string FileFilter = "探头标定包|*.probecal.json;*.json|JSON|*.json";

        private sealed class t_Item
        {
            public ushort Addr;
            public string Name;
            public string Group;
        }

        private static readonly t_Item[] Items = new t_Item[]
        {
            new t_Item { Addr = ModbusRegisterMap.FullAddr, Name = "物理增益", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.ConcFiltAddr, Name = "输出模式", Group = "杂项" },
            new t_Item { Addr = ModbusRegisterMap.LockinAddr, Name = "锁相周期", Group = "杂项" },
            new t_Item { Addr = ModbusRegisterMap.ConcModelAddr, Name = "浓度公式", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.ConcTrimAddr, Name = "物理α", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PolyAHAddr, Name = "拟合a高", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PolyALAddr, Name = "拟合a低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PolyBHAddr, Name = "拟合b高", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PolyBLAddr, Name = "拟合b低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PolyCHAddr, Name = "拟合c高", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PolyCLAddr, Name = "拟合c低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.FitAlphaAddr, Name = "拟合α", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.FitGainAddr, Name = "拟合增益", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.FitT0Addr, Name = "T0", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.ZeroBiasAddr, Name = "零偏d", Group = "零偏" },
            new t_Item { Addr = ModbusRegisterMap.KtyR25Addr, Name = "PTC R25", Group = "A-PTC" },
            new t_Item { Addr = ModbusRegisterMap.KtyAAddr, Name = "PTC α", Group = "A-PTC" },
            new t_Item { Addr = ModbusRegisterMap.KtyBhAddr, Name = "PTC β高", Group = "A-PTC" },
            new t_Item { Addr = ModbusRegisterMap.KtyBlAddr, Name = "PTC β低", Group = "A-PTC" },
            new t_Item { Addr = ModbusRegisterMap.RefTcAmpHAddr, Name = "参考Y25高", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.RefTcAmpLAddr, Name = "参考Y25低", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.RefTcAHAddr, Name = "参考m高", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.RefTcALAddr, Name = "参考m低", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.RefTcBHAddr, Name = "参考n高", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.RefTcBLAddr, Name = "参考n低", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.ActTcAmpHAddr, Name = "测量X25高", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.ActTcAmpLAddr, Name = "测量X25低", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.ActTcAHAddr, Name = "测量a高", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.ActTcALAddr, Name = "测量a低", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.ActTcBHAddr, Name = "测量b高", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.ActTcBLAddr, Name = "测量b低", Group = "C通道" }
        };

        public static t_ProbeCalPack Read(ModbusASCIIProtocol proto, int slaveId)
        {
            t_ProbeCalPack pack;
            t_ProbeCalReg row;
            int i;
            ushort raw;
            ushort ym;
            ushort day;
            ushort hi;
            ushort lo;
            pack = new t_ProbeCalPack();
            pack.At = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            pack.SlaveId = slaveId;
            pack.Note = "含 PTC、浓度公式/a/b/c/α/增益/T0、通道温补、零偏d、锁相与输出模式。不含 0047 光强零点与触发寄存器。旧固件无的寄存器（如 0075）读失败时记为 0。";
            pack.Regs = new List<t_ProbeCalReg>(Items.Length);
            pack.Miss = new List<string>();
            for (i = 0; i < Items.Length; i++)
            {
                row = new t_ProbeCalReg();
                row.Addr = Items[i].Addr;
                row.Name = Items[i].Name;
                row.Group = Items[i].Group;
                try
                {
                    raw = (ushort)proto.ReadHoldingRegister(Items[i].Addr);
                    row.Val = raw;
                    row.Def = 0;
                }
                catch
                {
                    /* 旧版探头可能没有 0075 等新寄存器，按 0 占位继续导出 */
                    raw = 0;
                    row.Val = 0;
                    row.Def = 1;
                    pack.Miss.Add("0x" + Items[i].Addr.ToString("X4", CultureInfo.InvariantCulture)
                        + " " + Items[i].Name);
                }
                row.Hex = "0x" + raw.ToString("X4", CultureInfo.InvariantCulture);
                pack.Regs.Add(row);
            }
            try
            {
                ym = (ushort)proto.ReadHoldingRegister(ModbusRegisterMap.SnYmAddr);
                day = (ushort)proto.ReadHoldingRegister(ModbusRegisterMap.SnDayAddr);
                hi = (ushort)proto.ReadHoldingRegister(ModbusRegisterMap.SnHiAddr);
                lo = (ushort)proto.ReadHoldingRegister(ModbusRegisterMap.SnLoAddr);
                pack.Sn = ProbeReg.Pr_Sn(ym, day, hi, lo);
            }
            catch
            {
                pack.Sn = "";
            }
            try
            {
                pack.ProbeVer = proto.ReadHoldingRegister(ModbusRegisterMap.VerAddr).ToString(CultureInfo.InvariantCulture)
                    + "." + proto.ReadHoldingRegister(ModbusRegisterMap.Ver2Addr).ToString(CultureInfo.InvariantCulture);
            }
            catch
            {
                pack.ProbeVer = "";
            }
            return pack;
        }

        public static t_ProbeCalIo Write(ModbusASCIIProtocol proto, t_ProbeCalPack pack, bool verify)
        {
            t_ProbeCalIo io;
            t_ProbeCalReg row;
            int i;
            ushort got;
            io = new t_ProbeCalIo();
            switch ((proto == null) || (pack == null) || (pack.Regs == null) || (pack.Regs.Count == 0) ? 1 : 0)
            {
                case 1:
                    io.Msg = "标定包无效";
                    return io;
                default:
                    break;
            }
            for (i = 0; i < pack.Regs.Count; i++)
            {
                row = pack.Regs[i];
                switch (row == null ? 1 : 0)
                {
                    case 1:
                        io.Fail++;
                        break;
                    default:
                        /* 导出时因旧固件缺省为 0 的项，写回旧固件再跳过，避免超时 */
                        switch ((row.Def != 0) && (row.Val == 0) ? 1 : 0)
                        {
                            case 1:
                                io.Skip++;
                                break;
                            default:
                                try
                                {
                                    proto.WriteSingleRegister(row.Addr, row.Val);
                                    switch (verify ? 1 : 0)
                                    {
                                        case 1:
                                            got = (ushort)proto.ReadHoldingRegister(row.Addr);
                                            switch (got == row.Val ? 1 : 0)
                                            {
                                                case 1:
                                                    io.Ok++;
                                                    break;
                                                default:
                                                    io.Mismatch++;
                                                    break;
                                            }
                                            break;
                                        default:
                                            io.Ok++;
                                            break;
                                    }
                                }
                                catch
                                {
                                    /* 目标板不支持该寄存器时跳过，不当作整包失败 */
                                    io.Skip++;
                                }
                                break;
                        }
                        break;
                }
            }
            io.Msg = "写入成功 " + io.Ok.ToString(CultureInfo.InvariantCulture)
                + "，跳过 " + io.Skip.ToString(CultureInfo.InvariantCulture)
                + "，失败 " + io.Fail.ToString(CultureInfo.InvariantCulture)
                + (verify
                    ? ("，回读不符 " + io.Mismatch.ToString(CultureInfo.InvariantCulture))
                    : "");
            return io;
        }

        public static string ToJson(t_ProbeCalPack pack)
        {
            return JsonConvert.SerializeObject(pack, Formatting.Indented);
        }

        public static t_ProbeCalPack FromJson(string json)
        {
            t_ProbeCalPack pack;
            pack = JsonConvert.DeserializeObject<t_ProbeCalPack>(json);
            switch ((pack == null) || (pack.Regs == null) ? 1 : 0)
            {
                case 1:
                    throw new InvalidOperationException("不是有效的探头标定包");
                default:
                    break;
            }
            switch (string.Equals(pack.Kind, "ProbeCalPack", StringComparison.Ordinal) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    throw new InvalidOperationException("标定包 Kind 不正确");
            }
            return pack;
        }

        public static string SuggestFileName(t_ProbeCalPack pack)
        {
            string sn;
            string at;
            StringBuilder sb;
            sn = (pack != null) ? (pack.Sn ?? "") : "";
            sn = sn.Trim();
            sn = (sn.Length == 0) ? "probe" : sn;
            sn = sn.Replace('\\', '_').Replace('/', '_').Replace(':', '_').Replace(' ', '_');
            at = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            sb = new StringBuilder();
            sb.Append("cal-");
            sb.Append(sn);
            sb.Append('-');
            sb.Append(at);
            sb.Append(".probecal.json");
            return sb.ToString();
        }

        public static string Summary(t_ProbeCalPack pack)
        {
            StringBuilder sb;
            sb = new StringBuilder();
            switch (pack == null ? 1 : 0)
            {
                case 1:
                    return "空";
                default:
                    sb.Append("SN=");
                    sb.Append(string.IsNullOrEmpty(pack.Sn) ? "?" : pack.Sn);
                    sb.Append("  Ver=");
                    sb.Append(string.IsNullOrEmpty(pack.ProbeVer) ? "?" : pack.ProbeVer);
                    sb.Append("  寄存器=");
                    sb.Append((pack.Regs == null) ? 0 : pack.Regs.Count);
                    switch ((pack.Miss != null) && (pack.Miss.Count > 0) ? 1 : 0)
                    {
                        case 1:
                            sb.Append("  缺省为0=");
                            sb.Append(pack.Miss.Count);
                            break;
                        default:
                            break;
                    }
                    sb.Append("  于 ");
                    sb.Append(string.IsNullOrEmpty(pack.At) ? "?" : pack.At);
                    return sb.ToString();
            }
        }
    }
}
