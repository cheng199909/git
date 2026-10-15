using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WenduHost
{
    /* 指令表：地址 + 空格 + 命令。例 01 READ、01 SET_ALL 100.0 0.0039083 -0.0000005775、01 GET_COEF。 */

    public struct t_Sample
    {
        public double T;
        public double R;
        public double V;
        public int Adc;
        public bool HasR;
        public bool HasV;
        public bool HasAdc;
    }

    public struct t_Coef
    {
        public double R0;
        public double A;
        public double B;
    }

    public static class Proto
    {
        public const double TolR0 = 0.001;
        public const double TolA = 1e-7;
        public const double TolB = 1e-10;

        static readonly Regex NumRe = new Regex(
            @"[+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?",
            RegexOptions.Compiled);

        public static string NormAddr(string text)
        {
            string s;
            int n;
            s = (text ?? "").Trim();
            if (s.Length == 0)
            {
                return "01";
            }
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && (n >= 0) && (n <= 99))
            {
                return n.ToString("00", CultureInfo.InvariantCulture);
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

        public static string StripAddr(string line, string addr)
        {
            string s;
            string rest;
            s = (line ?? "").Trim();
            if ((addr != null) && (addr.Length > 0) && s.StartsWith(addr, StringComparison.OrdinalIgnoreCase))
            {
                rest = s.Substring(addr.Length);
                if ((rest.Length == 0) || char.IsWhiteSpace(rest[0]) || (rest[0] == ':') || (rest[0] == ','))
                {
                    s = rest.TrimStart(' ', '\t', ':', ',');
                }
            }
            return s;
        }

        public static bool TryParseSample(string line, string addr, out t_Sample sample)
        {
            string body;
            double t;
            double r;
            double v;
            double adc;
            MatchCollection nums;
            int skip;
            sample = new t_Sample();
            body = StripAddr(line, NormAddr(addr));
            if (IsCommandEcho(body))
            {
                return false;
            }
            if (TryKey(body, "T", out t))
            {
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
            nums = NumRe.Matches(body);
            skip = 0;
            if ((nums.Count >= 5) && SameNum(nums[0].Value, NormAddr(addr)))
            {
                skip = 1;
            }
            if ((nums.Count - skip) < 4)
            {
                return false;
            }
            sample.T = Parse(nums[skip].Value);
            sample.R = Parse(nums[skip + 1].Value);
            sample.V = Parse(nums[skip + 2].Value);
            sample.Adc = (int)Math.Round(Parse(nums[skip + 3].Value));
            sample.HasR = true;
            sample.HasV = true;
            sample.HasAdc = true;
            return true;
        }

        public static bool TryParseCoef(string line, string addr, out t_Coef coef)
        {
            string body;
            double r0;
            double a;
            double b;
            MatchCollection nums;
            int skip;
            coef = new t_Coef();
            body = StripAddr(line, NormAddr(addr));
            if (TryKey(body, "R0", out r0) && TryKey(body, "A", out a) && TryKey(body, "B", out b))
            {
                coef.R0 = r0;
                coef.A = a;
                coef.B = b;
                return true;
            }
            if (IsCommandEcho(body))
            {
                return false;
            }
            nums = NumRe.Matches(body);
            skip = 0;
            if ((nums.Count >= 4) && SameNum(nums[0].Value, NormAddr(addr)))
            {
                skip = 1;
            }
            if ((nums.Count - skip) != 3)
            {
                return false;
            }
            coef.R0 = Parse(nums[skip].Value);
            coef.A = Parse(nums[skip + 1].Value);
            coef.B = Parse(nums[skip + 2].Value);
            return true;
        }

        public static bool IsOk(string line, string addr)
        {
            string s;
            s = StripAddr(line, NormAddr(addr));
            if (!Regex.IsMatch(s, @"(^|[^A-Za-z])OK([^A-Za-z]|$)", RegexOptions.IgnoreCase))
            {
                return false;
            }
            if (TryParseSample(line, addr, out _))
            {
                return false;
            }
            if (TryParseCoef(line, addr, out _))
            {
                return false;
            }
            return true;
        }

        public static bool IsFail(string line)
        {
            return Regex.IsMatch(line ?? "", @"\b(ERR|ERROR|FAIL|NG)\b", RegexOptions.IgnoreCase);
        }

        public static bool Check(out string err)
        {
            t_Sample s;
            t_Coef c;
            err = "";
            if (!TryParseSample("T=25.12 R=109.73 V=1.234 ADC=2048", "01", out s) || (Math.Abs(s.T - 25.12) > 1e-9) || (s.Adc != 2048))
            {
                err = "带标签的 READ 没有解析出来";
                return false;
            }
            if (!TryParseSample("01 25.12 109.73 1.234 2048", "01", out s) || !s.HasR || (Math.Abs(s.R - 109.73) > 1e-9))
            {
                err = "四个数字的 READ 没有解析出来";
                return false;
            }
            if (TryParseSample("01 READ", "01", out _))
            {
                err = "命令回显被当成了温度";
                return false;
            }
            if (!TryParseCoef("R0=100.0 A=0.0039083 B=-0.0000005775", "01", out c) || (Math.Abs(c.A - 0.0039083) > 1e-12))
            {
                err = "带标签的系数没有解析出来";
                return false;
            }
            if (!TryParseCoef("B=-5.775e-7 A=0.0039083 R0=100", "01", out c) || (Math.Abs(c.B - (-5.775e-7)) > 1e-15))
            {
                err = "科学计数法的 B 没有解析出来";
                return false;
            }
            if (!TryParseCoef("01 100.0 0.0039083 -0.0000005775", "01", out c))
            {
                err = "三个数字的系数没有解析出来";
                return false;
            }
            if (TryParseCoef("01 SET_ALL 100.0 0.0039083 -0.0000005775", "01", out _))
            {
                err = "SET_ALL 回显被当成了回读";
                return false;
            }
            if (!IsOk("01 OK", "01") || !IsOk("OK", "01") || IsOk("T=1 R=1 V=1 ADC=1", "01"))
            {
                err = "OK 判断不对";
                return false;
            }
            if (!SameCoef(100.0, 0.0039083, -0.0000005775, c))
            {
                err = "系数比对不对";
                return false;
            }
            if (NormAddr("1") != "01")
            {
                err = "地址没有补成两位";
                return false;
            }
            return true;
        }

        static bool IsCommandEcho(string body)
        {
            return Regex.IsMatch(body ?? "", @"\b(SET_ALL|SET_R0|SET_A|SET_B|GET_COEF|READ|START|STOP)\b", RegexOptions.IgnoreCase);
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

        static bool SameNum(string text, string addr)
        {
            double v;
            int n;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                return false;
            }
            if (!int.TryParse(addr, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            {
                return false;
            }
            return Math.Abs(v - n) < 1e-9;
        }

        static double Parse(string text)
        {
            return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
