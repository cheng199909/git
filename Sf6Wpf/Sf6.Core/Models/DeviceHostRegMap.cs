using System;
using System.Collections.Generic;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：718 Host 通道定义 ====================
    /* 寄存器地址、缩放与快照下标；与固件 H1 上报帧对齐。 */
    public sealed class t_HostChannel
    {
        public string Id;
        public string Name;
        public ushort Address;
        public double Scale;
        public bool IsRaw;
        public bool MonitorDefault;
        public bool ChartDefault;
        /* 图表页是否可上图；状态类通道为 false */
        public bool CanChart;
        /* 全量快照下标；-1 表示不在全量中 */
        public int SnapIndex;
        /* 快读/上报下标：raw|disp|peak|temp|bat|warn；-1 表示无 */
        public int FastIndex;
    }

    public static class DeviceHostRegMap
    {
        public const int SlaveId = 0x71;

        public const ushort Conc = 0x000A;
        public const ushort Temp = 0x0003;
        public const ushort Peak = 0x000B;
        public const ushort MeasSta = 0x0100;
        public const ushort PeakSta = 0x0101;
        public const ushort Unit = 0x0102;
        public const ushort SelPpm = 0x0103;
        public const ushort WarnSta = 0x0104;
        public const ushort BatPct = 0x0105;
        public const ushort Cmd = 0x0200;

        public const ushort Ir1Conc = 0x100A;
        public const ushort Ir1Temp = 0x1003;
        public const ushort Ir1Zero = 0x1047;
        public const ushort Ir1Span = 0x1054;
        public const ushort Ir1Filt = 0x1065;
        public const ushort Ir1Lockin = 0x1066;

        public const ushort Ir2Conc = 0x200A;
        public const ushort Ir2Temp = 0x2003;
        public const ushort Ir2Zero = 0x2047;
        public const ushort Ir2Span = 0x2054;
        public const ushort SnapBase = 0x3000;
        public const int SnapCount = 17;
        /* H1_V4 快读: raw(未线性) disp(界面) peak temp bat warn */
        public const int FastCount = 6;
        public const int AmpFastIndex = 6;
        public const int SnapACount = 8;
        public const ushort SnapBBase = 0x3008;
        public const int SnapBCount = 9;

        public const ushort CmdZero = 0x0001;
        public const ushort CmdMeasOn = 0x0002;
        public const ushort CmdMeasOff = 0x0003;
        public const ushort CmdClrPeak = 0x0004;
        public const ushort CmdRange50 = 0x0005;
        public const ushort CmdRange1000 = 0x0006;

        public static List<t_HostChannel> BuildChannels()
        {
            return new List<t_HostChannel>
            {
                new t_HostChannel { Id = "raw", Name = "原始浓度", Address = Conc, Scale = 100.0, MonitorDefault = true, ChartDefault = true, CanChart = true, SnapIndex = -1, FastIndex = 0 },
                new t_HostChannel { Id = "conc", Name = "显示浓度", Address = Conc, Scale = 100.0, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = 0, FastIndex = 1 },
                new t_HostChannel { Id = "peak", Name = "峰值", Address = Peak, Scale = 100.0, MonitorDefault = true, ChartDefault = false, CanChart = false, SnapIndex = 1, FastIndex = 2 },
                new t_HostChannel { Id = "temp", Name = "TEC温度", Address = Temp, Scale = 100.0, MonitorDefault = true, ChartDefault = true, CanChart = true, SnapIndex = 2, FastIndex = 3 },
                new t_HostChannel { Id = "bat", Name = "电池%", Address = BatPct, Scale = 1.0, MonitorDefault = true, ChartDefault = false, CanChart = false, SnapIndex = 3, FastIndex = 4 },
                new t_HostChannel { Id = "warn", Name = "告警", Address = WarnSta, Scale = 1.0, MonitorDefault = true, ChartDefault = false, CanChart = false, SnapIndex = 4, FastIndex = 5 },
                new t_HostChannel { Id = "meas", Name = "测量状态", Address = MeasSta, Scale = 1.0, MonitorDefault = true, ChartDefault = false, CanChart = false, SnapIndex = 5, FastIndex = -1 },
                new t_HostChannel { Id = "ir1c", Name = "50ppm浓度", Address = Ir1Conc, Scale = 100.0, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = 9, FastIndex = -1 },
                new t_HostChannel { Id = "ir1t", Name = "50ppm红外温度", Address = Ir1Temp, Scale = 100.0, MonitorDefault = true, ChartDefault = true, CanChart = true, SnapIndex = 10, FastIndex = -1 },
                new t_HostChannel { Id = "ir1z", Name = "50ppm零点强度", Address = Ir1Zero, Scale = 1.0, IsRaw = true, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = 11, FastIndex = -1 },
                new t_HostChannel { Id = "ir1s", Name = "50ppm Span", Address = Ir1Span, Scale = 1.0, IsRaw = true, MonitorDefault = false, ChartDefault = false, CanChart = true, SnapIndex = 12, FastIndex = -1 },
                new t_HostChannel { Id = "ir2c", Name = "1000ppm浓度", Address = Ir2Conc, Scale = 100.0, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = 13, FastIndex = -1 },
                new t_HostChannel { Id = "ir2t", Name = "1000ppm红外温度", Address = Ir2Temp, Scale = 10.0, MonitorDefault = false, ChartDefault = false, CanChart = true, SnapIndex = 14, FastIndex = -1 },
                new t_HostChannel { Id = "ir2z", Name = "1000ppm零点强度", Address = Ir2Zero, Scale = 1.0, IsRaw = true, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = 15, FastIndex = -1 },
                new t_HostChannel { Id = "ir2s", Name = "1000ppm Span", Address = Ir2Span, Scale = 1.0, IsRaw = true, MonitorDefault = false, ChartDefault = false, CanChart = true, SnapIndex = 16, FastIndex = -1 },
                new t_HostChannel { Id = "ref", Name = "参考通道", Address = 0x0067, Scale = 1.0, IsRaw = true, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = -1, FastIndex = 6 },
                new t_HostChannel { Id = "act", Name = "测量通道", Address = 0x0068, Scale = 1.0, IsRaw = true, MonitorDefault = true, ChartDefault = false, CanChart = true, SnapIndex = -1, FastIndex = 7 },
            };
        }
    }
}
