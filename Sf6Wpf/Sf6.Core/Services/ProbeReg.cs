using System.Text;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：探头寄存器解码 ====================
    /* 对齐《寄存器的使用》：FLAGS 各位、序列号四字、输出模式 0/1、锁相周期 uint16。 */
    public static class ProbeReg
    {
        #region 对外 Pr_

        public static string Pr_Flag(ushort f)
        {
            StringBuilder sb;
            string[] names;
            int i;
            sb = new StringBuilder();
            names = new string[]
            {
                "TEST", "预热<10s", "计算异常", "", "",
                "启动<40s", "温补可用", "零点已设", "", "",
                "", "", "EEPROM损坏", "看门狗复位", "运行中", "超量程"
            };
            for (i = 0; i < 16; i++)
            {
                switch ((((f >> i) & 1) == 1) && (names[i].Length > 0) ? 1 : 0)
                {
                    case 1:
                        switch (sb.Length > 0 ? 1 : 0)
                        {
                            case 1:
                                sb.Append(" · ");
                                break;
                            default:
                                break;
                        }
                        sb.Append(names[i]);
                        break;
                    default:
                        break;
                }
            }
            return (sb.Length > 0) ? sb.ToString() : "无标志";
        }

        public static string Pr_Sn(ushort ym, ushort day, ushort hi, ushort lo)
        {
            return ym.ToString("D4") + "-" + day.ToString("D4")
                + "  " + hi.ToString("X4") + lo.ToString("X4");
        }

        public static int Pr_FiltMode(int raw)
        {
            int m;
            m = (raw != 0) ? 1 : 0;
            return m;
        }

        public static ushort Pr_ClampAdr(int v)
        {
            int n;
            n = v;
            n = (n < 1) ? 1 : n;
            n = (n > 250) ? 250 : n;
            return (ushort)n;
        }

        public static ushort Pr_ClampPwm(int v)
        {
            int n;
            n = v;
            n = (n < 12) ? 12 : n;
            n = (n > 100) ? 100 : n;
            return (ushort)n;
        }

        public static ushort Pr_ClampLock(int v)
        {
            int n;
            n = v;
            n = (n < 1) ? 1 : n;
            n = (n > ushort.MaxValue) ? ushort.MaxValue : n;
            return (ushort)n;
        }

        #endregion
    }
}
