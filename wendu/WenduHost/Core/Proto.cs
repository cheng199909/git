using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WenduHost
{
    /* 指令.xlsx：命令为「地址 命令\r\n」。回复为 [地址] 开头。
       例：[1] T=25.30 C R=109.96 ohm V=0.1234 ADC=123456
           [1] COEF R0=100.000000 A=3.908300e-03 B=-5.775000e-07
           [1] OK SET_ALL 随后 [1] OK SAVE
           以 ERR 开头为失败。 */

    public struct t_Sample
    {
        public double T;
        public double R;
        public double V;
        public int Adc;
        public bool HasR;
        public bool HasV;
        public bool HasAdc;
        public int Prefix;
    }

    public struct t_Coef
    {
        public double R0;
        public double A;
        public double B;
        public int Prefix;
    }

    public enum t_AckKind
    {
        None = 0,
        Start = 1,
        Stop = 2,
        SetR0 = 3,
        SetA = 4,
        SetB = 5,
        SetAll = 6,
        Save = 7,
        SetAddr = 8,
        Factory = 9,
        Fail = 10
    }

    public struct t_Ack
    {
        public t_AckKind Kind;
        public int Prefix;
        public int Was;
        public int NewAddr;
        public bool HasWas;
        public bool HasNewAddr;
    }

    public static class Proto
    {
        public const double TolR0 = 0.001;
        public const double TolA = 1e-7;
        public const double TolB = 1e-10;

        public static string NormAddr(string text)
        {
            string s;
            int n;
            s = (text ?? "").Trim();
            if (s.Length == 0)
            {
                return "01";
            }
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && (n >= 0) && (n <= 255))
            {
                if (n <= 99)
                {
                    return n.ToString("00", CultureInfo.InvariantCulture);
                }
                return n.ToString(CultureInfo.InvariantCulture);
            }
            return s;
        }

        public static string FmtR0(double v)
        {
            return v.ToString("0.0###", CultureInfo.InvariantCulture);
        }

        public static string FmtA(double v)
        {
            return v.ToString("0.0000000", CultureInfo.InvariantCulture);
        }

        public static string FmtB(double v)
        {
            return v.ToString("0.0000000000", CultureInfo.InvariantCulture);
        }

        public static string SetAll(double r0, double a, double b)
        {
            return "SET_ALL " + FmtR0(r0) + " " + FmtA(a) + " " + FmtB(b);
        }

        public static bool SameCoef(double r0, double a, double b, t_Coef back)
        {
            return (Math.Abs(r0 - back.R0) <= TolR0)
                && (Math.Abs(a - back.A) <= TolA)
                && (Math.Abs(b - back.B) <= TolB);
        }

        public static bool TryFrame(string line, out int prefix, out string body)
        {
            Match m;
            prefix = -1;
            body = "";
            m = Regex.Match((line ?? "").Trim(), @"^\[(\d+)\]\s*(.*)$");
            if (!m.Success)
            {
                return false;
            }
            prefix = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            body = (m.Groups[2].Value ?? "").Trim();
            return true;
        }

        public static bool TryParseSample(string line, string addr, out t_Sample sample)
        {
            int prefix;
            string body;
            double t;
            double r;
            double v;
            double adc;
            sample = new t_Sample();
            if (!TryFrame(line, out prefix, out body))
            {
                return false;
            }
            if (!Regex.IsMatch(body, @"^T\s*=", RegexOptions.IgnoreCase))
            {
                return false;
            }
            if (!TryKey(body, "T", out t))
            {
                return false;
            }
            sample.Prefix = prefix;
            sample.T = t;
            if (TryKey(body, "R", out r))
            {
                sample.R = r;
                sample.HasR = true;
            }
            if (TryKey(body, "V", out v))
            {
                sample.V = v;
                sample.HasV = true;
            }
            if (TryKey(body, "ADC", out adc))
            {
                sample.Adc = (int)Math.Round(adc);
                sample.HasAdc = true;
            }
            return true;
        }

        public static bool TryParseCoef(string line, string addr, out t_Coef coef)
        {
            int prefix;
            string body;
            coef = new t_Coef();
            if (!TryFrame(line, out prefix, out body))
            {
                return false;
            }
            if (!Regex.IsMatch(body, @"^COEF\b", RegexOptions.IgnoreCase))
            {
                return false;
            }
            if (!TryKey(body, "R0", out coef.R0) || !TryKey(body, "A", out coef.A) || !TryKey(body, "B", out coef.B))
            {
                return false;
            }
            coef.Prefix = prefix;
            return true;
        }

        public static bool TryParseAddrReply(string line, out int prefix, out int addr)
        {
            string body;
            Match m;
            prefix = -1;
            addr = -1;
            if (!TryFrame(line, out prefix, out body))
            {
                return false;
            }
            m = Regex.Match(body, @"^ADDR\s+(\d+)\s*$", RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return false;
            }
            addr = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            return true;
        }

        public static bool TryAck(string line, out t_Ack ack)
        {
            int prefix;
            string body;
            string raw;
            Match was;
            Match neu;
            ack = new t_Ack();
            ack.Prefix = -1;
            ack.Was = -1;
            ack.NewAddr = -1;
            raw = (line ?? "").Trim();
            if (Regex.IsMatch(raw, @"^ERR\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.Fail;
                return true;
            }
            if (!TryFrame(raw, out prefix, out body))
            {
                return false;
            }
            ack.Prefix = prefix;
            if (Regex.IsMatch(body, @"^ERR\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.Fail;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+SAVE\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.Save;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+START\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.Start;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+STOP\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.Stop;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+SET_ALL\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.SetAll;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+SET_ADDR\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.SetAddr;
                ack.NewAddr = prefix;
                ack.HasNewAddr = true;
                was = Regex.Match(body, @"\(\s*was\s+(\d+)\s*\)", RegexOptions.IgnoreCase);
                if (was.Success)
                {
                    ack.Was = int.Parse(was.Groups[1].Value, CultureInfo.InvariantCulture);
                    ack.HasWas = true;
                }
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+SET_R0\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.SetR0;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+SET_A\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.SetA;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+SET_B\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.SetB;
                return true;
            }
            if (Regex.IsMatch(body, @"^OK\s+DEFAULT\b", RegexOptions.IgnoreCase))
            {
                ack.Kind = t_AckKind.Factory;
                neu = Regex.Match(body, @"addr\s*=\s*(\d+)", RegexOptions.IgnoreCase);
                if (neu.Success)
                {
                    ack.NewAddr = int.Parse(neu.Groups[1].Value, CultureInfo.InvariantCulture);
                    ack.HasNewAddr = true;
                }
                return true;
            }
            return false;
        }

        public static bool TryCut(ref string pending, out string line)
        {
            string s;
            int nl;
            int second;
            int j;
            line = "";
            s = pending ?? "";
            if (s.Length == 0)
            {
                return false;
            }
            nl = s.IndexOfAny(new char[] { '\r', '\n' });
            second = SecondBracket(s);
            if ((second > 0) && ((nl < 0) || (second < nl)))
            {
                line = s.Substring(0, second).Trim();
                pending = s.Substring(second);
                return true;
            }
            if (nl < 0)
            {
                return false;
            }
            line = s.Substring(0, nl).Trim();
            j = nl;
            while ((j < s.Length) && ((s[j] == '\r') || (s[j] == '\n')))
            {
                j = j + 1;
            }
            pending = s.Substring(j);
            return true;
        }

        public static bool Check(out string err)
        {
            t_Sample s;
            t_Coef c;
            t_Ack ack;
            int prefix;
            int addr;
            string buf;
            string one;
            string two;
            err = "";
            if (!TryParseSample("[1] T=25.30 C R=109.96 ohm V=0.1234 ADC=123456", "01", out s)
                || (Math.Abs(s.T - 25.30) > 1e-9)
                || (Math.Abs(s.R - 109.96) > 1e-9)
                || (Math.Abs(s.V - 0.1234) > 1e-9)
                || (s.Adc != 123456)
                || (s.Prefix != 1))
            {
                err = "READ 回复没有解析出来";
                return false;
            }
            if (TryParseSample("[1] OK START", "01", out _))
            {
                err = "OK START 被当成了温度";
                return false;
            }
            if (!TryParseCoef("[1] COEF R0=100.000000 A=3.908300e-03 B=-5.775000e-07", "01", out c)
                || (Math.Abs(c.A - 3.908300e-03) > 1e-12)
                || (Math.Abs(c.B - (-5.775e-7)) > 1e-15))
            {
                err = "COEF 回复没有解析出来";
                return false;
            }
            if (TryParseCoef("[1] OK SET_ALL", "01", out _) || TryParseCoef("[1] T=25.30 C R=109.96 ohm V=0.1234 ADC=123456", "01", out _))
            {
                err = "非 COEF 帧被当成了系数";
                return false;
            }
            if (!TryAck("[1] OK SET_ALL", out ack) || (ack.Kind != t_AckKind.SetAll) || (ack.Prefix != 1))
            {
                err = "OK SET_ALL 没有识别";
                return false;
            }
            if (!TryAck("[1] OK SAVE", out ack) || (ack.Kind != t_AckKind.Save))
            {
                err = "OK SAVE 没有识别";
                return false;
            }
            if (!TryAck("[1] OK START", out ack) || (ack.Kind != t_AckKind.Start))
            {
                err = "OK START 没有识别";
                return false;
            }
            if (!TryAck("[5] OK SET_ADDR (was 1)", out ack) || (ack.Kind != t_AckKind.SetAddr) || (ack.Prefix != 5) || !ack.HasWas || (ack.Was != 1))
            {
                err = "SET_ADDR 回复没有识别";
                return false;
            }
            if (!TryAck("[1] OK DEFAULT addr=1", out ack) || (ack.Kind != t_AckKind.Factory) || !ack.HasNewAddr || (ack.NewAddr != 1))
            {
                err = "DEFAULT 回复没有识别";
                return false;
            }
            if (!TryAck("ERR bad", out ack) || (ack.Kind != t_AckKind.Fail) || !TryAck("[1] ERR x", out ack) || (ack.Kind != t_AckKind.Fail))
            {
                err = "ERR 没有当成失败";
                return false;
            }
            if (!TryParseAddrReply("[1] ADDR 1", out prefix, out addr) || (prefix != 1) || (addr != 1))
            {
                err = "ADDR 回复没有解析出来";
                return false;
            }
            if (!SameCoef(100.0, 0.0039083, -0.0000005775, c))
            {
                err = "系数比对不对";
                return false;
            }
            buf = "[1] OK SET_A[1] OK SAVE\r\n";
            if (!TryCut(ref buf, out one) || (one != "[1] OK SET_A") || !TryCut(ref buf, out two) || (two != "[1] OK SAVE"))
            {
                err = "连在一起的两帧没有切开";
                return false;
            }
            if (NormAddr("1") != "01")
            {
                err = "地址没有补成两位";
                return false;
            }
            return true;
        }

        static int SecondBracket(string s)
        {
            int first;
            first = s.IndexOf('[');
            if (first < 0)
            {
                return -1;
            }
            return s.IndexOf('[', first + 1);
        }

        static bool TryKey(string text, string key, out double val)
        {
            Match m;
            val = 0;
            m = Regex.Match(
                text ?? "",
                @"(?:^|[^A-Za-z0-9])" + Regex.Escape(key) + @"(?![A-Za-z0-9])\s*[=:]?\s*([+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?)",
                RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return false;
            }
            return double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out val);
        }
    }
}
