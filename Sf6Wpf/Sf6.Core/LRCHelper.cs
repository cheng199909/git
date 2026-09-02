using System;

namespace ModbusASCIIClient
{
    // ==================== 区域：Modbus ASCII LRC ====================
    /* LRC = 数据字节和取反加一后低 8 位；帧格式 :payloadLRC\r\n。 */
    public static class LRCHelper
    {
        #region 对外方法

        public static string CalculateLRC(string dataString)
        {
            string r = string.Empty;
            long lrc;
            int i;

            switch (string.IsNullOrEmpty(dataString) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    lrc = 0;
                    for (i = 0; i < dataString.Length; i++)
                    {
                        lrc += (byte)dataString[i];
                    }
                    lrc = lrc % 256;
                    lrc = (255 - lrc + 1) % 256;
                    r = lrc.ToString("X2");
                    break;
            }
            return r;
        }

        public static bool VerifyLRC(string messageWithLRC)
        {
            bool ok = false;
            string dataPart;
            string lrcPart;

            switch ((string.IsNullOrEmpty(messageWithLRC) || (messageWithLRC.Length < 3)) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    dataPart = messageWithLRC.Substring(0, messageWithLRC.Length - 2);
                    lrcPart = messageWithLRC.Substring(messageWithLRC.Length - 2);
                    ok = string.Equals(CalculateLRC(dataPart), lrcPart, StringComparison.OrdinalIgnoreCase);
                    break;
            }
            return ok;
        }

        public static string AddLRCToMessage(string message)
        {
            return message + CalculateLRC(message);
        }

        public static string BuildASCIIFrame(string message)
        {
            return ":" + AddLRCToMessage(message) + "\r\n";
        }

        #endregion
    }
}
