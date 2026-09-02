using System;
using System.Text;

namespace ModbusASCIIClient
{
    public static class LRCHelper
    {
        public static string CalculateLRC(string dataString)
        {
            if (string.IsNullOrEmpty(dataString))
                return string.Empty;

            long lrc = 0;
            for (int i = 0; i < dataString.Length; i++)
                lrc += (byte)dataString[i];

            lrc = lrc % 256;
            lrc = (255 - lrc + 1) % 256;
            return lrc.ToString("X2");
        }

        public static bool VerifyLRC(string messageWithLRC)
        {
            if (string.IsNullOrEmpty(messageWithLRC) || messageWithLRC.Length < 3)
                return false;

            string dataPart = messageWithLRC.Substring(0, messageWithLRC.Length - 2);
            string lrcPart = messageWithLRC.Substring(messageWithLRC.Length - 2);
            string calculatedLRC = CalculateLRC(dataPart);
            return string.Equals(calculatedLRC, lrcPart, StringComparison.OrdinalIgnoreCase);
        }

        public static string AddLRCToMessage(string message)
        {
            return message + CalculateLRC(message);
        }

        public static string BuildASCIIFrame(string message)
        {
            return ":" + AddLRCToMessage(message) + "\r\n";
        }
    }
}