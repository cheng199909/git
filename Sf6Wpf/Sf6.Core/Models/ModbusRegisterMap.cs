namespace ModbusASCIIClient.Models
{
    // ==================== 区域：寄存器与缩放常量 ====================
    /* 单机 Modbus 地址与 UI 刷新周期；浓度/温度寄存器值需除以 Scale。 */
    public static class ModbusRegisterMap
    {
        #region 寄存器地址

        public const ushort ConcAddr = 0x000A;
        public const ushort TempAddr = 0x0003;
        public const ushort FlagAddr = 0x0009;
        public const ushort UnitAddr = 0x004F;
        public const ushort ZeroAddr = 0x0047;
        public const ushort FullAddr = 0x0054;
        public const ushort FacZeroAddr = 0x0059;
        public const ushort FacSpanAddr = 0x005A;
        public const ushort PwmAddr = 0x0064;
        public const ushort ConcFiltAddr = 0x0065;
        public const ushort LockinAddr = 0x0066;
        public const ushort VerAddr = 0x0084;
        public const ushort Ver2Addr = 0x0085;
        public const ushort SnYmAddr = 0x0086;
        public const ushort SnDayAddr = 0x0087;
        public const ushort SnHiAddr = 0x0088;
        public const ushort SnLoAddr = 0x0089;
        public const ushort AdrAddr = 0x00C0;
        public const ushort PtcAddr = 0x00D0;
        public const ushort KtyR25Addr = 0x00E0;
        public const ushort KtyAAddr = 0x00E1;
        public const ushort KtyBhAddr = 0x00E2;
        public const ushort KtyBlAddr = 0x00E3;
        public const double PtcT0 = 25.0;
        /* α：寄存 = α*1e6。β：IEEE754 float32，高16位 00E2、低16位 00E3。例 29951 → 46E9 FE00 */
        public const double PtcAlphaScale = 1000000.0;
        public const double PtcBetaScale = 1000000000.0;

        #endregion

        #region 缩放与默认

        public const double ConcScale = 100.0;
        public const double TempScale = 10.0;
        public const double ConcUnit = 0.01;
        public const double TempUnit = 0.1;
        public const double CustomRegScale = 0.01;
        public const int DefaultMaxPoints = 5000;
        public const int UiRefreshMs = 250;
        public const int FlagMs = 2000;
        public const int MaxRetry = 2;

        #endregion
    }
}
