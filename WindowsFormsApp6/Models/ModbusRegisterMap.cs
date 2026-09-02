namespace ModbusASCIIClient.Models
{
    // ==================== 区域：寄存器与缩放常量 ====================
    public static class ModbusRegisterMap
    {
        #region 寄存器地址

        public const ushort ConcAddr = 0x000A;
        public const ushort TempAddr = 0x0003;
        public const ushort ZeroAddr = 0x0047;
        public const ushort FullAddr = 0x0054;

        #endregion

        #region 缩放与默认

        public const double ConcScale = 100.0;
        public const double TempScale = 10.0;
        public const double CustomRegScale = 0.01;
        public const int DefaultMaxPoints = 5000;
        public const int UiRefreshMs = 250;
        public const int MaxRetry = 2;

        #endregion
    }
}
