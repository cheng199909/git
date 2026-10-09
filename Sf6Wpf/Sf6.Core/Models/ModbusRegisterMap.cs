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
        public const ushort RefAmpAddr = 0x0067;
        public const ushort ActAmpAddr = 0x0068;
        public const ushort ZeroTcAddr = 0x0069;
        public const ushort ConcModelAddr = 0x006A;
        public const ushort ConcTrimAddr = 0x006B;
        public const ushort PolyAHAddr = 0x006C;
        public const ushort PolyALAddr = 0x006D;
        public const ushort PolyBHAddr = 0x006E;
        public const ushort PolyBLAddr = 0x006F;
        public const ushort PolyCHAddr = 0x0070;
        public const ushort PolyCLAddr = 0x0071;
        public const ushort FitAlphaAddr = 0x0072;
        public const ushort FitGainAddr = 0x0073;
        /* T25 / 归一 T0：寄存器值 = ℃ × 100，默认 25℃→2500 */
        public const ushort FitT0Addr = 0x0074;
        /* 零偏 d：寄存器值 = ppm × 100（有符号）；读 0076 触发零偏校准；写 0077=1 恢复出厂 */
        public const ushort ZeroBiasAddr = 0x0075;
        public const ushort ZeroBiasCalAddr = 0x0076;
        public const ushort FacResetAddr = 0x0077;
        public const double ConcTrimScale = 100000.0;
        public const double FitT0Scale = 100.0;
        public const double ZeroBiasScale = 100.0;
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
        public const ushort RefTcAmpHAddr = 0x00E4;
        public const ushort RefTcAmpLAddr = 0x00E5;
        public const ushort RefTcAHAddr = 0x00E6;
        public const ushort RefTcALAddr = 0x00E7;
        public const ushort RefTcBHAddr = 0x00E8;
        public const ushort RefTcBLAddr = 0x00E9;
        public const ushort ActTcAmpHAddr = 0x00EA;
        public const ushort ActTcAmpLAddr = 0x00EB;
        public const ushort ActTcAHAddr = 0x00EC;
        public const ushort ActTcALAddr = 0x00ED;
        public const ushort ActTcBHAddr = 0x00EE;
        public const ushort ActTcBLAddr = 0x00EF;
        public const double PtcT0 = 25.0;
        /* 探头：R = R25*(1 + (α寄存/1e6)*ΔT + (β32)*ΔT²/1e9)。β32 原样拆成 00E2 高16 + 00E3 低16（十六进制）。例 297073 → 00048871 → 0004/8871 */
        public const double PtcAlphaScale = 1000000.0;
        public const double PtcBetaScale = 1000000000.0;

        #endregion

        #region 缩放与默认

        public const double ConcScale = 100.0;
        public const double TempScale = 10.0;
        public const double ConcUnit = 0.01;
        public const double TempUnit = 0.1;
        public const double ZeroScale = 10000.0;
        public const double FaSpanScale = 10000.0;
        public const double OptAmpScale = 100000.0;
        public const double OptAScale = 1000000000.0;
        public const double OptBScale = 10000000000.0;
        public const double CustomRegScale = 0.01;
        public const int DefaultMaxPoints = 10000;
        public const int UiRefreshMs = 250;
        public const int FlagMs = 2000;
        public const int MaxRetry = 2;

        #endregion
    }
}
