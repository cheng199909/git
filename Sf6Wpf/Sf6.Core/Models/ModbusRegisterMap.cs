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
        /* 低段满量程校准，无符号，与旧 0104 同一量级 */
        public const ushort SegLoFsAddr = 0x007A;
        /* 0 低段反演，1 高段反演 */
        public const ushort SegSideAddr = 0x007B;
        /* 固件温度归一化 FA。有符号，显示值 = 寄存器 / FwFaScale */
        public const ushort FwFaAddr = 0x007C;
        /* 固件 FA₀。有符号，显示值 = 寄存器 / FwFaScale */
        public const ushort FwFa0Addr = 0x007D;
        public const double FwFaScale = 10000.0;
        /* 00F0–00F9：浓度温漂 α0 α1 α2 β0 β1。有符号 32 位，物理量×1e10，高字在前。 */
        public const ushort DriftA0HAddr = 0x00F0;
        public const ushort DriftA0LAddr = 0x00F1;
        public const ushort DriftA1HAddr = 0x00F2;
        public const ushort DriftA1LAddr = 0x00F3;
        public const ushort DriftA2HAddr = 0x00F4;
        public const ushort DriftA2LAddr = 0x00F5;
        public const ushort DriftB0HAddr = 0x00F6;
        public const ushort DriftB0LAddr = 0x00F7;
        public const ushort DriftB1HAddr = 0x00F8;
        public const ushort DriftB1LAddr = 0x00F9;
        public const double DriftScale = 10000000000.0;
        /* 旧名仍指向同一地址。探头这一段已是温漂系数，不再当反演 b/c/Span。 */
        public const ushort InvBLoHAddr = 0x00F0;
        public const ushort InvBLoLAddr = 0x00F1;
        public const ushort InvCLoHAddr = 0x00F2;
        public const ushort InvCLoLAddr = 0x00F3;
        public const ushort InvSpanLoHAddr = 0x00F4;
        public const ushort InvSpanLoLAddr = 0x00F5;
        public const ushort InvBHiHAddr = 0x00F6;
        public const ushort InvBHiLAddr = 0x00F7;
        public const ushort InvCHiHAddr = 0x00F8;
        public const ushort InvCHiLAddr = 0x00F9;
        public const ushort InvSpanHiHAddr = 0x00FA;
        public const ushort InvSpanHiLAddr = 0x00FB;
        public const ushort PolyALoHAddr = 0x00FC;
        public const ushort PolyALoLAddr = 0x00FD;
        public const ushort PolyBLoHAddr = 0x00FE;
        public const ushort PolyBLoLAddr = 0x00FF;
        public const ushort PolyCLoHAddr = 0x0100;
        public const ushort PolyCLoLAddr = 0x0101;
        /* 分段临界浓度：ppm×100，默认 10000=100 ppm */
        public const ushort SegThAddr = 0x0102;
        /* 只读：0 低段，1 高段 */
        public const ushort SegActiveAddr = 0x0103;
        public const ushort SegGainLoAddr = 0x0104;
        public const ushort SegGainHiAddr = 0x0105;
        public const double ConcTrimScale = 100000.0;
        public const double FitT0Scale = 100.0;
        public const double ZeroBiasScale = 100.0;
        /* 2026-12-23-A4U：浓度系数改为 float32，高 16 位在前。0090–00B1 共 17 组。 */
        public const ushort CalInvSpanHAddr = 0x0090;
        public const ushort CalInvBHAddr = 0x0092;
        public const ushort CalInvCHAddr = 0x0094;
        public const ushort CalPolyAHAddr = 0x0096;
        public const ushort CalPolyBHAddr = 0x0098;
        public const ushort CalPolyCHAddr = 0x009A;
        public const ushort CalHiSpanHAddr = 0x009C;
        public const ushort CalHiBHAddr = 0x009E;
        public const ushort CalHiCHAddr = 0x00A0;
        public const ushort CalLoSpanHAddr = 0x00A2;
        public const ushort CalLoBHAddr = 0x00A4;
        public const ushort CalLoCHAddr = 0x00A6;
        public const ushort Fa2tA0HAddr = 0x00A8;
        public const ushort Fa2tA1HAddr = 0x00AA;
        public const ushort Fa2tA2HAddr = 0x00AC;
        public const ushort Fa2tB0HAddr = 0x00AE;
        public const ushort Fa2tB1HAddr = 0x00B0;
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
        public const int SlowMs = 2000;
        public const int MaxRetry = 2;
        public const int OptTimeoutMs = 400;
        public const int MainTimeoutMs = 800;
        public const int WriteTimeoutMs = 800;

        #endregion
    }
}
