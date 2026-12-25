using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
        /* 写成功的新探头地址；0 表示这次没改地址 */
        public int NewAdr;
        public string Msg = "";
    }

    public static class ProbeCalPack
    {
        public const string FileFilter = "标定包|*.json;*.probecal.json|JSON|*.json";

        private sealed class t_Item
        {
            public ushort Addr;
            public string Name;
            public string Group;
        }

        private static readonly t_Item[] Items = new t_Item[]
        {
            new t_Item { Addr = ModbusRegisterMap.FullAddr, Name = "物理增益", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.PwmAddr, Name = "PWM", Group = "杂项" },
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
            new t_Item { Addr = ModbusRegisterMap.SegLoFsAddr, Name = "低段满量程", Group = "分段" },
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
            new t_Item { Addr = ModbusRegisterMap.ActTcBLAddr, Name = "测量b低", Group = "C通道" },
            new t_Item { Addr = ModbusRegisterMap.CalInvSpanHAddr, Name = "纯反演Span高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalInvSpanHAddr + 1), Name = "纯反演Span低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalInvBHAddr, Name = "纯反演b高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalInvBHAddr + 1), Name = "纯反演b低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalInvCHAddr, Name = "纯反演c高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalInvCHAddr + 1), Name = "纯反演c低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalPolyAHAddr, Name = "新拟合a高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalPolyAHAddr + 1), Name = "新拟合a低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalPolyBHAddr, Name = "新拟合b高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalPolyBHAddr + 1), Name = "新拟合b低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalPolyCHAddr, Name = "新拟合c高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalPolyCHAddr + 1), Name = "新拟合c低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalHiSpanHAddr, Name = "高段Span高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalHiSpanHAddr + 1), Name = "高段Span低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalHiBHAddr, Name = "高段b高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalHiBHAddr + 1), Name = "高段b低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalHiCHAddr, Name = "高段c高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalHiCHAddr + 1), Name = "高段c低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalLoSpanHAddr, Name = "低段Span高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalLoSpanHAddr + 1), Name = "低段Span低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalLoBHAddr, Name = "低段b高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalLoBHAddr + 1), Name = "低段b低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.CalLoCHAddr, Name = "低段c高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.CalLoCHAddr + 1), Name = "低段c低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.Fa2tA0HAddr, Name = "温漂α0高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.Fa2tA0HAddr + 1), Name = "温漂α0低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.Fa2tA1HAddr, Name = "温漂α1高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.Fa2tA1HAddr + 1), Name = "温漂α1低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.Fa2tA2HAddr, Name = "温漂α2高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.Fa2tA2HAddr + 1), Name = "温漂α2低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.Fa2tB0HAddr, Name = "温漂β0高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.Fa2tB0HAddr + 1), Name = "温漂β0低", Group = "B浓度" },
            new t_Item { Addr = ModbusRegisterMap.Fa2tB1HAddr, Name = "温漂β1高", Group = "B浓度" },
            new t_Item { Addr = (ushort)(ModbusRegisterMap.Fa2tB1HAddr + 1), Name = "温漂β1低", Group = "B浓度" },
            /* 地址必须最后写：写完后从机号变了，后面的命令要用新地址 */
            new t_Item { Addr = ModbusRegisterMap.AdrAddr, Name = "地址", Group = "地址" }
        };

        public static t_ProbeCalPack Read(ModbusASCIIProtocol proto, int slaveId)
        {
            return Read(proto, slaveId, null, 0);
        }

        public static t_ProbeCalPack Read(ModbusASCIIProtocol proto, int slaveId, t_RegMiss miss, int newReg)
        {
            t_ProbeCalPack pack;
            t_ProbeCalReg row;
            int i;
            int skipNew;
            int skipPoly;
            int skipCh;
            int skipPtc;
            ushort raw;
            ushort ym;
            ushort day;
            ushort hi;
            ushort lo;
            ushort ver;
            ushort ver2;
            pack = new t_ProbeCalPack();
            pack.At = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            pack.SlaveId = slaveId;
            pack.Note = "含 PTC、浓度公式/a/b/c/α/增益/T0、0090–00B1 新系数、通道温补、零偏d、锁相、输出模式、PWM、地址。不含 0047 光强零点与触发寄存器。旧固件无的寄存器读失败时记为 0。";
            pack.Regs = new List<t_ProbeCalReg>(Items.Length);
            pack.Miss = new List<string>();
            skipNew = 0;
            skipPoly = 0;
            skipCh = 0;
            skipPtc = 0;
            for (i = 0; i < Items.Length; i++)
            {
                row = new t_ProbeCalReg();
                row.Addr = Items[i].Addr;
                row.Name = Items[i].Name;
                row.Group = Items[i].Group;
                raw = 0;
                switch (SkipRead(Items[i].Addr, newReg, skipNew, skipPoly, skipCh, skipPtc) ? 1 : 0)
                {
                    case 1:
                        row.Val = 0;
                        row.Def = 1;
                        pack.Miss.Add("0x" + Items[i].Addr.ToString("X4", CultureInfo.InvariantCulture)
                            + " " + Items[i].Name);
                        break;
                    default:
                        switch (TryReadU16(proto, Items[i].Addr, miss, out raw))
                        {
                            case 1:
                                row.Val = raw;
                                row.Def = 0;
                                break;
                            default:
                                raw = 0;
                                row.Val = 0;
                                row.Def = 1;
                                pack.Miss.Add("0x" + Items[i].Addr.ToString("X4", CultureInfo.InvariantCulture)
                                    + " " + Items[i].Name);
                                switch (InNewCal(Items[i].Addr) ? 1 : 0)
                                {
                                    case 1:
                                        skipNew = 1;
                                        break;
                                    default:
                                        break;
                                }
                                switch (InOldPoly(Items[i].Addr) ? 1 : 0)
                                {
                                    case 1:
                                        skipPoly = 1;
                                        break;
                                    default:
                                        break;
                                }
                                switch (InCh(Items[i].Addr) ? 1 : 0)
                                {
                                    case 1:
                                        skipCh = 1;
                                        break;
                                    default:
                                        break;
                                }
                                switch (InPtc(Items[i].Addr) ? 1 : 0)
                                {
                                    case 1:
                                        skipPtc = 1;
                                        break;
                                    default:
                                        break;
                                }
                                break;
                        }
                        break;
                }
                row.Hex = "0x" + raw.ToString("X4", CultureInfo.InvariantCulture);
                pack.Regs.Add(row);
            }
            ym = 0;
            day = 0;
            hi = 0;
            lo = 0;
            switch (TryReadU16(proto, ModbusRegisterMap.SnYmAddr, miss, out ym))
            {
                case 1:
                    switch ((TryReadU16(proto, ModbusRegisterMap.SnDayAddr, miss, out day) == 1)
                        && (TryReadU16(proto, ModbusRegisterMap.SnHiAddr, miss, out hi) == 1)
                        && (TryReadU16(proto, ModbusRegisterMap.SnLoAddr, miss, out lo) == 1) ? 1 : 0)
                    {
                        case 1:
                            pack.Sn = ProbeReg.Pr_Sn(ym, day, hi, lo);
                            break;
                        default:
                            pack.Sn = "";
                            break;
                    }
                    break;
                default:
                    pack.Sn = "";
                    break;
            }
            ver = 0;
            ver2 = 0;
            switch ((TryReadU16(proto, ModbusRegisterMap.VerAddr, miss, out ver) == 1)
                && (TryReadU16(proto, ModbusRegisterMap.Ver2Addr, miss, out ver2) == 1) ? 1 : 0)
            {
                case 1:
                    pack.ProbeVer = ver.ToString(CultureInfo.InvariantCulture)
                        + "." + ver2.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    pack.ProbeVer = "";
                    break;
            }
            return pack;
        }

        private static int TryReadU16(ModbusASCIIProtocol proto, ushort addr, t_RegMiss miss, out ushort val)
        {
            short raw;
            int ok;
            val = 0;
            raw = 0;
            ok = 0;
            switch ((proto == null) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            switch ((miss != null) && (miss.Dead(addr) != 0) ? 1 : 0)
            {
                case 1:
                    return 0;
                default:
                    break;
            }
            switch (proto.TryReadOnce(addr, out raw))
            {
                case 1:
                    val = (ushort)raw;
                    switch (miss != null ? 1 : 0)
                    {
                        case 1:
                            miss.Ok(addr);
                            break;
                        default:
                            break;
                    }
                    ok = 1;
                    break;
                default:
                    switch (miss != null ? 1 : 0)
                    {
                        case 1:
                            miss.Fail(addr);
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return ok;
        }

        private static bool InNewCal(ushort addr)
        {
            return (addr >= ModbusRegisterMap.CalInvSpanHAddr) && (addr <= ModbusRegisterMap.Fa2tB1HAddr + 1);
        }

        private static bool InOldPoly(ushort addr)
        {
            return (addr >= ModbusRegisterMap.PolyAHAddr) && (addr <= ModbusRegisterMap.PolyCLAddr);
        }

        private static bool InCh(ushort addr)
        {
            return (addr >= ModbusRegisterMap.RefTcAmpHAddr) && (addr <= ModbusRegisterMap.ActTcBLAddr);
        }

        private static bool InPtc(ushort addr)
        {
            return (addr >= ModbusRegisterMap.KtyR25Addr) && (addr <= ModbusRegisterMap.KtyBlAddr);
        }

        private static bool SkipRead(ushort addr, int newReg, int skipNew, int skipPoly, int skipCh, int skipPtc)
        {
            int skip;
            skip = 0;
            switch ((skipNew != 0) && InNewCal(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch ((skipPoly != 0) && InOldPoly(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch ((skipCh != 0) && InCh(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch ((skipPtc != 0) && InPtc(addr) ? 1 : 0)
            {
                case 1:
                    return true;
                default:
                    break;
            }
            switch (newReg)
            {
                case 1:
                    switch (addr)
                    {
                        case ModbusRegisterMap.ConcTrimAddr:
                        case ModbusRegisterMap.PolyAHAddr:
                        case ModbusRegisterMap.PolyALAddr:
                        case ModbusRegisterMap.PolyBHAddr:
                        case ModbusRegisterMap.PolyBLAddr:
                        case ModbusRegisterMap.PolyCHAddr:
                        case ModbusRegisterMap.PolyCLAddr:
                        case ModbusRegisterMap.FitAlphaAddr:
                        case ModbusRegisterMap.FitGainAddr:
                            skip = 1;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    switch (InNewCal(addr) ? 1 : 0)
                    {
                        case 1:
                            skip = 1;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return skip == 1;
        }

        public static t_ProbeCalIo Write(ModbusASCIIProtocol proto, t_ProbeCalPack pack, bool verify)
        {
            t_ProbeCalIo io;
            t_ProbeCalReg row;
            t_ProbeCalReg adr;
            int i;
            io = new t_ProbeCalIo();
            adr = null;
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
                switch ((row != null) && (row.Addr == ModbusRegisterMap.AdrAddr) ? 1 : 0)
                {
                    case 1:
                        adr = row;
                        break;
                    default:
                        WriteOne(proto, row, verify, io, false);
                        break;
                }
            }
            WriteOne(proto, adr, verify, io, true);
            io.Msg = "写入成功 " + io.Ok.ToString(CultureInfo.InvariantCulture)
                + "，跳过 " + io.Skip.ToString(CultureInfo.InvariantCulture)
                + "，失败 " + io.Fail.ToString(CultureInfo.InvariantCulture)
                + (verify
                    ? ("，回读不符 " + io.Mismatch.ToString(CultureInfo.InvariantCulture))
                    : "");
            switch (io.NewAdr > 0 ? 1 : 0)
            {
                case 1:
                    io.Msg = io.Msg + "，地址 " + io.NewAdr.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    break;
            }
            return io;
        }

        private static void WriteOne(ModbusASCIIProtocol proto, t_ProbeCalReg row, bool verify, t_ProbeCalIo io, bool isAdr)
        {
            ushort got;
            switch (row == null ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            /* 缺省占位 0 不写。地址为 0 也不写，避免探头失联 */
            switch (((row.Def != 0) && (row.Val == 0)) || (isAdr && (row.Val == 0)) ? 1 : 0)
            {
                case 1:
                    io.Skip++;
                    return;
                default:
                    break;
            }
            try
            {
                int oldId;
                oldId = proto.SlaveId;
                proto.WriteSingleRegister(row.Addr, row.Val);
                switch (isAdr ? 1 : 0)
                {
                    case 1:
                        proto.SetSlaveId(row.Val);
                        break;
                    default:
                        break;
                }
                switch (verify ? 1 : 0)
                {
                    case 1:
                        {
                            short rawGot;
                            rawGot = 0;
                            switch (proto.TryReadOnce(row.Addr, out rawGot))
                            {
                                case 1:
                                    got = (ushort)rawGot;
                                    break;
                                default:
                                    got = (ushort)(row.Val + 1);
                                    break;
                            }
                        }
                        switch (got == row.Val ? 1 : 0)
                        {
                            case 1:
                                io.Ok++;
                                switch (isAdr ? 1 : 0)
                                {
                                    case 1:
                                        io.NewAdr = row.Val;
                                        break;
                                    default:
                                        break;
                                }
                                break;
                            default:
                                io.Mismatch++;
                                switch (isAdr ? 1 : 0)
                                {
                                    case 1:
                                        proto.SetSlaveId(oldId);
                                        break;
                                    default:
                                        break;
                                }
                                break;
                        }
                        break;
                    default:
                        io.Ok++;
                        switch (isAdr ? 1 : 0)
                        {
                            case 1:
                                io.NewAdr = row.Val;
                                break;
                            default:
                                break;
                        }
                        break;
                }
            }
            catch
            {
                io.Skip++;
            }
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

        public static t_ProbeCalPack FromReads(IList<t_CalRegRead> rows)
        {
            t_ProbeCalPack pack;
            t_ProbeCalReg reg;
            t_CalRegRead hit;
            int i;
            int j;
            pack = new t_ProbeCalPack();
            pack.At = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            pack.Note = "经 718 无线 H1|RG|ALL 读出。";
            pack.Regs = new List<t_ProbeCalReg>(Items.Length);
            pack.Miss = new List<string>();
            for (i = 0; i < Items.Length; i++)
            {
                reg = new t_ProbeCalReg();
                reg.Addr = Items[i].Addr;
                reg.Name = Items[i].Name;
                reg.Group = Items[i].Group;
                hit = null;
                if (rows != null)
                {
                    for (j = 0; j < rows.Count; j++)
                    {
                        if (rows[j].Addr == Items[i].Addr)
                        {
                            hit = rows[j];
                            break;
                        }
                    }
                }
                switch ((hit == null) || hit.Miss ? 1 : 0)
                {
                    case 1:
                        reg.Val = 0;
                        reg.Def = 1;
                        pack.Miss.Add("0x" + Items[i].Addr.ToString("X4", CultureInfo.InvariantCulture)
                            + " " + Items[i].Name);
                        break;
                    default:
                        reg.Val = hit.Val;
                        reg.Def = 0;
                        break;
                }
                reg.Hex = "0x" + reg.Val.ToString("X4", CultureInfo.InvariantCulture);
                pack.Regs.Add(reg);
            }
            FillHead(pack, rows);
            return pack;
        }

        private static void FillHead(t_ProbeCalPack pack, IList<t_CalRegRead> rows)
        {
            t_CalRegRead ym;
            t_CalRegRead day;
            t_CalRegRead hi;
            t_CalRegRead lo;
            t_CalRegRead adr;
            ym = FindRead(rows, ModbusRegisterMap.SnYmAddr);
            day = FindRead(rows, ModbusRegisterMap.SnDayAddr);
            hi = FindRead(rows, ModbusRegisterMap.SnHiAddr);
            lo = FindRead(rows, ModbusRegisterMap.SnLoAddr);
            switch ((ym != null) && (day != null) && (hi != null) && (lo != null) ? 1 : 0)
            {
                case 1:
                    pack.Sn = ProbeReg.Pr_Sn(ym.Val, day.Val, hi.Val, lo.Val);
                    break;
                default:
                    break;
            }
            adr = FindRead(rows, ModbusRegisterMap.AdrAddr);
            switch ((adr != null) && (adr.Val > 0) ? 1 : 0)
            {
                case 1:
                    pack.SlaveId = adr.Val;
                    break;
                default:
                    break;
            }
        }

        private static t_CalRegRead FindRead(IList<t_CalRegRead> rows, ushort addr)
        {
            int i;
            switch (rows == null ? 1 : 0)
            {
                case 1:
                    return null;
                default:
                    break;
            }
            for (i = 0; i < rows.Count; i++)
            {
                switch ((rows[i] != null) && (rows[i].Addr == addr) && !rows[i].Miss ? 1 : 0)
                {
                    case 1:
                        return rows[i];
                    default:
                        break;
                }
            }
            return null;
        }

        public static string SuggestFileName(t_ProbeCalPack pack)
        {
            return SuggestFileName(pack, null);
        }

        /* 地址-日期-小时.json。同一目录同一小时已有文件时末尾加 -2 */
        public static string SuggestFileName(t_ProbeCalPack pack, string folder)
        {
            string name;
            string path;
            int adr;
            int n;
            adr = AddrOf(pack);
            name = adr.ToString(CultureInfo.InvariantCulture)
                + "-"
                + DateTime.Now.ToString("yyyyMMdd-HH", CultureInfo.InvariantCulture);
            switch (string.IsNullOrEmpty(folder) || !Directory.Exists(folder) ? 1 : 0)
            {
                case 1:
                    return name + ".json";
                default:
                    break;
            }
            n = 2;
            path = Path.Combine(folder, name + ".json");
            while (File.Exists(path))
            {
                path = Path.Combine(folder, name + "-" + n.ToString(CultureInfo.InvariantCulture) + ".json");
                n++;
            }
            return Path.GetFileName(path);
        }

        private static int AddrOf(t_ProbeCalPack pack)
        {
            int i;
            int adr;
            adr = (pack != null) ? pack.SlaveId : 0;
            switch ((pack == null) || (pack.Regs == null) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    for (i = 0; i < pack.Regs.Count; i++)
                    {
                        switch ((pack.Regs[i] != null)
                            && (pack.Regs[i].Addr == ModbusRegisterMap.AdrAddr)
                            && (pack.Regs[i].Def == 0)
                            && (pack.Regs[i].Val > 0) ? 1 : 0)
                        {
                            case 1:
                                adr = pack.Regs[i].Val;
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
            switch (adr > 0 ? 1 : 0)
            {
                case 0:
                    adr = 248;
                    break;
                default:
                    break;
            }
            return adr;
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
