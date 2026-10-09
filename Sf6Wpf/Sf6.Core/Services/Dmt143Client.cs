using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：DMT143 测量 ====================
    /* Vaisala DRYCAP 露点变送器。串口 ASCII，命令以 CR 结束。默认 19200 8N1。 */

    public sealed class t_DmtSample
    {
        public DateTime At = DateTime.Now;
        public double Tdf = double.NaN;
        public double Tdfa = double.NaN;
        public double H2o = double.NaN;
        public double Rh = double.NaN;
        public string UnitT = "";
        public string UnitH = "";
        public string Stat = "";
        public string ErrBits = "";
        public bool Stars;
        public string Raw = "";
    }

    public sealed class t_DmtInfo
    {
        public string Model = "";
        public string Serial = "";
        public string Batch = "";
        public string SensorNo = "";
        public string SensorModel = "";
        public string CalDate = "";
        public string CalInfo = "";
        public string Time = "";
        public string SerialMode = "";
        public string Sci = "";
        public string Interval = "";
        public string Delay = "";
        public string Address = "";
        public string Pressure = "";
        public string Filter = "";
        public string Raw = "";
    }

    // ==================== 区域：DMT143 文本解析 ====================

    public static class Dmt143Parse
    {
        public static bool LooksLikeInfo(string text)
        {
            string u;
            switch (string.IsNullOrEmpty(text) ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    u = text.ToUpperInvariant();
                    return (u.IndexOf("DMT143", StringComparison.Ordinal) >= 0)
                        || (u.IndexOf("SERIAL NUMBER", StringComparison.Ordinal) >= 0)
                        || (u.IndexOf("SERIAL MODE", StringComparison.Ordinal) >= 0);
            }
        }

        public static t_DmtInfo ParseInfo(string text)
        {
            t_DmtInfo info;
            string[] lines;
            int i;
            info = new t_DmtInfo();
            info.Raw = text ?? "";
            switch (string.IsNullOrEmpty(text) ? 1 : 0)
            {
                case 1:
                    return info;
                default:
                    break;
            }
            lines = SplitLines(text);
            for (i = 0; i < lines.Length; i++)
            {
                TakeInfo(info, lines[i]);
            }
            return info;
        }

        public static List<t_DmtSample> ParseSamples(string text)
        {
            List<t_DmtSample> list;
            string[] lines;
            int i;
            t_DmtSample one;
            list = new List<t_DmtSample>();
            lines = SplitLines(text);
            for (i = 0; i < lines.Length; i++)
            {
                switch (LooksLikeSample(lines[i]) ? 1 : 0)
                {
                    case 1:
                        one = ParseSampleLine(lines[i]);
                        list.Add(one);
                        break;
                    default:
                        break;
                }
            }
            return list;
        }

        public static string StatText(string stat)
        {
            string s;
            switch ((stat ?? "").Trim())
            {
                case "h":
                    s = "传感器加热";
                    break;
                case "H":
                    s = "化学清除";
                    break;
                case "A":
                    s = "自动校准";
                    break;
                case "":
                    s = "测量";
                    break;
                default:
                    s = stat;
                    break;
            }
            return s;
        }

        public static string ErrText(string bits)
        {
            int v;
            string s;
            s = "";
            switch (string.IsNullOrEmpty(bits) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    break;
            }
            v = 0;
            switch (int.TryParse(bits.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? 1 : 0)
            {
                case 0:
                    return bits;
                default:
                    break;
            }
            switch ((v & 1) != 0 ? 1 : 0)
            {
                case 1:
                    s = JoinErr(s, "T MEAS");
                    break;
                default:
                    break;
            }
            switch ((v & 4) != 0 ? 1 : 0)
            {
                case 1:
                    s = JoinErr(s, "F MEAS");
                    break;
                default:
                    break;
            }
            switch ((v & 8) != 0 ? 1 : 0)
            {
                case 1:
                    s = JoinErr(s, "Flash");
                    break;
                default:
                    break;
            }
            switch (s.Length == 0 ? 1 : 0)
            {
                case 1:
                    s = "无";
                    break;
                default:
                    break;
            }
            return s;
        }

        public static string ErrHint(string errs)
        {
            string u;
            string s;
            switch (string.IsNullOrEmpty(errs) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    u = errs.ToUpperInvariant();
                    break;
            }
            switch (u.IndexOf("NO ERROR", StringComparison.Ordinal) >= 0 ? 1 : 0)
            {
                case 1:
                    s = "无活动错误";
                    break;
                default:
                    s = "";
                    switch (u.IndexOf("T MEAS", StringComparison.Ordinal) >= 0 ? 1 : 0)
                    {
                        case 1:
                            s = JoinErr(s, "温度测量异常，传感器可能损坏或缺失");
                            break;
                        default:
                            break;
                    }
                    switch (u.IndexOf("F MEAS", StringComparison.Ordinal) >= 0 ? 1 : 0)
                    {
                        case 1:
                            s = JoinErr(s, "湿度测量异常，传感器可能损坏或缺失");
                            break;
                        default:
                            break;
                    }
                    switch (u.IndexOf("VOLTAGE", StringComparison.Ordinal) >= 0 ? 1 : 0)
                    {
                        case 1:
                            s = JoinErr(s, "电源电压超限");
                            break;
                        default:
                            break;
                    }
                    switch (u.IndexOf("CHECK SUM", StringComparison.Ordinal) >= 0
                        || u.IndexOf("CHECKSUM", StringComparison.Ordinal) >= 0 ? 1 : 0)
                    {
                        case 1:
                            s = JoinErr(s, "内部校验错误");
                            break;
                        default:
                            break;
                    }
                    switch (s.Length == 0 ? 1 : 0)
                    {
                        case 1:
                            s = errs.Trim();
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return s;
        }

        private static void TakeInfo(t_DmtInfo info, string line)
        {
            string t;
            int p;
            string key;
            string val;
            t = (line ?? "").Trim();
            switch (t.Length == 0 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch ((info.Model.Length == 0) && t.StartsWith("DMT143", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            {
                case 1:
                    info.Model = t;
                    break;
                default:
                    break;
            }
            p = t.IndexOf(':');
            switch (p <= 0 ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    key = t.Substring(0, p).Trim().ToUpperInvariant();
                    val = t.Substring(p + 1).Trim();
                    break;
            }
            switch (key)
            {
                case "SERIAL NUMBER":
                    info.Serial = val;
                    break;
                case "BATCH NUMBER":
                    info.Batch = val;
                    break;
                case "SENSOR NUMBER":
                    info.SensorNo = val;
                    break;
                case "SENSOR MODEL":
                    info.SensorModel = val;
                    break;
                case "CAL. DATE":
                    info.CalDate = val;
                    break;
                case "CAL. INFO":
                    info.CalInfo = val;
                    break;
                case "TIME":
                    info.Time = val;
                    break;
                case "SERIAL MODE":
                    info.SerialMode = val;
                    break;
                case "SCI  BAUD P D S":
                case "SCI BAUD P D S":
                    info.Sci = val;
                    break;
                case "OUTPUT INTERVAL":
                    info.Interval = val;
                    break;
                case "SERIAL DELAY":
                    info.Delay = val;
                    break;
                case "ADDRESS":
                    info.Address = val;
                    break;
                case "PRESSURE":
                    info.Pressure = val;
                    break;
                case "FILTER":
                    info.Filter = val;
                    break;
                default:
                    switch (key.StartsWith("SCI", StringComparison.Ordinal) ? 1 : 0)
                    {
                        case 1:
                            info.Sci = val;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private static bool LooksLikeSample(string line)
        {
            string u;
            switch (string.IsNullOrEmpty(line) ? 1 : 0)
            {
                case 1:
                    return false;
                default:
                    u = line.ToUpperInvariant();
                    return (u.IndexOf("TDF", StringComparison.Ordinal) >= 0)
                        || (u.IndexOf("H2O", StringComparison.Ordinal) >= 0)
                        || (u.IndexOf("****", StringComparison.Ordinal) >= 0);
            }
        }

        private static t_DmtSample ParseSampleLine(string line)
        {
            t_DmtSample s;
            string unit;
            s = new t_DmtSample();
            s.Raw = line.Trim();
            s.Tdf = TakeNum(line, "Tdf", out unit);
            s.UnitT = unit;
            s.Tdfa = TakeNum(line, "Tdfatm", out unit);
            switch (double.IsNaN(s.Tdfa) ? 1 : 0)
            {
                case 1:
                    s.Tdfa = TakeNum(line, "Tdfa", out unit);
                    break;
                default:
                    break;
            }
            switch ((s.UnitT.Length == 0) && (unit.Length > 0) ? 1 : 0)
            {
                case 1:
                    s.UnitT = unit;
                    break;
                default:
                    break;
            }
            s.H2o = TakeNum(line, "H2O", out unit);
            s.UnitH = (unit.Length > 0) ? unit : "ppm";
            s.Rh = TakeNum(line, "RH", out unit);
            s.Stars = s.Raw.IndexOf("****", StringComparison.Ordinal) >= 0;
            s.Stat = TakeStat(line);
            s.ErrBits = TakeBits(line);
            return s;
        }

        /* 名称后紧跟 =。Tdf= 不会吃掉 Tdfatm=。 */
        private static double TakeNum(string line, string name, out string unit)
        {
            Match m;
            string token;
            double v;
            unit = "";
            m = Regex.Match(line, "(?i)(?:^|[^A-Za-z])" + Regex.Escape(name) + @"\s*=\s*(\*+|[+\-]?\d+(?:\.\d+)?)");
            switch (m.Success ? 1 : 0)
            {
                case 0:
                    return double.NaN;
                default:
                    token = m.Groups[1].Value;
                    break;
            }
            switch (token.IndexOf('*') >= 0 ? 1 : 0)
            {
                case 1:
                    return double.NaN;
                default:
                    break;
            }
            unit = UnitAfter(line, m.Index + m.Length);
            switch (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? 1 : 0)
            {
                case 1:
                    return v;
                default:
                    return double.NaN;
            }
        }

        private static string UnitAfter(string line, int from)
        {
            string tail;
            switch ((from < 0) || (from >= line.Length) ? 1 : 0)
            {
                case 1:
                    return "";
                default:
                    tail = line.Substring(from, Math.Min(8, line.Length - from)).ToUpperInvariant();
                    break;
            }
            switch (tail.IndexOf("'C", StringComparison.Ordinal) >= 0
                || tail.IndexOf("°C", StringComparison.Ordinal) >= 0
                || tail.IndexOf("℃", StringComparison.Ordinal) >= 0 ? 1 : 0)
            {
                case 1:
                    return "°C";
                default:
                    break;
            }
            switch (tail.IndexOf("'F", StringComparison.Ordinal) >= 0
                || tail.IndexOf("°F", StringComparison.Ordinal) >= 0 ? 1 : 0)
            {
                case 1:
                    return "°F";
                default:
                    break;
            }
            switch (tail.IndexOf("PPM", StringComparison.Ordinal) >= 0 ? 1 : 0)
            {
                case 1:
                    return "ppm";
                default:
                    break;
            }
            switch (tail.IndexOf('%') >= 0 ? 1 : 0)
            {
                case 1:
                    return "%";
                default:
                    return "";
            }
        }

        private static string TakeStat(string line)
        {
            Match m;
            m = Regex.Match(line, @"(?:^|\s)([hHA])(?:\s|$)");
            switch (m.Success ? 1 : 0)
            {
                case 1:
                    return m.Groups[1].Value;
                default:
                    return "";
            }
        }

        private static string TakeBits(string line)
        {
            Match m;
            m = Regex.Match(line, @"(?:^|\s)([01]{4,5})(?:\s|$)");
            switch (m.Success ? 1 : 0)
            {
                case 1:
                    return m.Groups[1].Value;
                default:
                    return "";
            }
        }

        private static string[] SplitLines(string text)
        {
            switch (string.IsNullOrEmpty(text) ? 1 : 0)
            {
                case 1:
                    return new string[0];
                default:
                    return text.Replace("\r", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }

        private static string JoinErr(string a, string b)
        {
            switch (string.IsNullOrEmpty(a) ? 1 : 0)
            {
                case 1:
                    return b;
                default:
                    return a + "；" + b;
            }
        }
    }

    // ==================== 区域：DMT143 串口 ====================

    public sealed class Dmt143Client
    {
        #region 字段

        private readonly object _lock = new object();
        private SerialPort _port;
        private const int QuietMs = 220;
        private const int OverallMs = 2500;

        #endregion

        #region 属性

        public Action<string> Log;
        public string PortName { get; private set; } = "";
        public bool RtsToggle { get; set; }

        public bool IsConnected
        {
            get
            {
                bool on;
                lock (_lock)
                {
                    on = (_port != null) && _port.IsOpen;
                }
                return on;
            }
        }

        #endregion

        #region 对外

        public bool Connect(string port, int baud, Parity parity, int dataBits, StopBits stop, out string err)
        {
            bool ok;
            err = "";
            ok = false;
            lock (_lock)
            {
                CloseUnlocked();
                try
                {
                    _port = new SerialPort(port, baud, parity, dataBits, stop);
                    _port.Encoding = Encoding.ASCII;
                    _port.ReadTimeout = 200;
                    _port.WriteTimeout = 800;
                    _port.NewLine = "\r";
                    _port.Handshake = Handshake.None;
                    _port.DtrEnable = true;
                    _port.RtsEnable = false;
                    _port.Open();
                    PortName = port;
                    DrainUnlocked();
                    ok = true;
                    Note("DMT143 已打开 " + port + " @" + baud.ToString(CultureInfo.InvariantCulture));
                }
                catch (Exception ex)
                {
                    err = ex.Message;
                    CloseUnlocked();
                }
            }
            return ok;
        }

        public void Disconnect()
        {
            lock (_lock)
            {
                CloseUnlocked();
            }
        }

        public bool TryStopOutput(out string err)
        {
            bool ok;
            err = "";
            ok = false;
            lock (_lock)
            {
                switch (Open() ? 1 : 0)
                {
                    case 0:
                        err = "未连接";
                        break;
                    default:
                        try
                        {
                            TxUnlocked(new byte[] { 0x1B });
                            Thread.Sleep(40);
                            TxUnlocked(Encoding.ASCII.GetBytes("S\r"));
                            Thread.Sleep(80);
                            DrainUnlocked();
                            ok = true;
                        }
                        catch (Exception ex)
                        {
                            err = ex.Message;
                        }
                        break;
                }
            }
            return ok;
        }

        public bool TryCommand(string cmd, out string resp, out string err)
        {
            return Transact(cmd, OverallMs, QuietMs, out resp, out err);
        }

        public bool TryWrite(string cmd, out string err)
        {
            return WriteOnly(cmd, out err);
        }

        public bool TryRead(int waitMs, out string resp, out string err)
        {
            bool ok;
            resp = "";
            err = "";
            ok = false;
            lock (_lock)
            {
                switch (Open() ? 1 : 0)
                {
                    case 0:
                        err = "未连接";
                        break;
                    default:
                        try
                        {
                            resp = ReadQuiet(waitMs, QuietMs);
                            ok = true;
                        }
                        catch (Exception ex)
                        {
                            err = ex.Message;
                        }
                        break;
                }
            }
            return ok;
        }

        /* LI 逐行提示。只改 Tdf offset，其余回车保留。偏移限 ±5 °C。 */
        public bool TryTdfOffset(double offset, out string all, out string err)
        {
            StringBuilder sb;
            string chunk;
            int i;
            bool saw;
            bool done;
            all = "";
            err = "";
            sb = new StringBuilder();
            saw = false;
            done = false;
            switch ((offset < -5.0) || (offset > 5.0) ? 1 : 0)
            {
                case 1:
                    err = "露点偏移限 ±5 °C";
                    return false;
                default:
                    break;
            }
            switch (WriteOnly("LI", out err) ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    break;
            }
            for (i = 0; (i < 8) && !done; i++)
            {
                switch (TryRead(1800, out chunk, out err) ? 1 : 0)
                {
                    case 0:
                        all = sb.ToString();
                        return false;
                    default:
                        sb.Append(chunk);
                        break;
                }
                switch (chunk.IndexOf("Tdf offset", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
                {
                    case 1:
                        saw = true;
                        switch (WriteOnly(offset.ToString("0.####", CultureInfo.InvariantCulture), out err) ? 1 : 0)
                        {
                            case 0:
                                all = sb.ToString();
                                return false;
                            default:
                                break;
                        }
                        break;
                    default:
                        switch (saw && (chunk.IndexOf("Tdf gain", StringComparison.OrdinalIgnoreCase) >= 0) ? 1 : 0)
                        {
                            case 1:
                                switch (WriteOnly("", out err) ? 1 : 0)
                                {
                                    case 0:
                                        all = sb.ToString();
                                        return false;
                                    default:
                                        break;
                                }
                                switch (TryRead(1200, out chunk, out err) ? 1 : 0)
                                {
                                    case 1:
                                        sb.Append(chunk);
                                        break;
                                    default:
                                        break;
                                }
                                done = true;
                                break;
                            default:
                                switch (chunk.IndexOf('?') >= 0 ? 1 : 0)
                                {
                                    case 1:
                                        switch (WriteOnly("", out err) ? 1 : 0)
                                        {
                                            case 0:
                                                all = sb.ToString();
                                                return false;
                                            default:
                                                break;
                                        }
                                        break;
                                    default:
                                        err = "调校没有出现提示";
                                        all = sb.ToString();
                                        return false;
                                }
                                break;
                        }
                        break;
                }
            }
            all = sb.ToString();
            switch (saw ? 1 : 0)
            {
                case 0:
                    err = "没有找到 Tdf offset 提示";
                    return false;
                default:
                    err = "";
                    return true;
            }
        }

        public void WriteHash()
        {
            lock (_lock)
            {
                switch (Open() ? 1 : 0)
                {
                    case 1:
                        TxUnlocked(new byte[] { (byte)'#' });
                        Note("已发送 #");
                        break;
                    default:
                        break;
                }
            }
        }

        #endregion

        #region 内部

        private bool Transact(string cmd, int overallMs, int quietMs, out string resp, out string err)
        {
            bool ok;
            resp = "";
            err = "未连接";
            ok = false;
            lock (_lock)
            {
                switch (Open() ? 1 : 0)
                {
                    case 0:
                        break;
                    default:
                        try
                        {
                            DrainUnlocked();
                            TxUnlocked(Encoding.ASCII.GetBytes((cmd ?? "") + "\r"));
                            resp = ReadQuiet(overallMs, quietMs);
                            switch (string.IsNullOrEmpty(resp) ? 1 : 0)
                            {
                                case 1:
                                    err = "无应答";
                                    break;
                                default:
                                    err = "";
                                    ok = true;
                                    break;
                            }
                        }
                        catch (TimeoutException)
                        {
                            err = "超时";
                        }
                        catch (Exception ex)
                        {
                            err = ex.Message;
                        }
                        break;
                }
            }
            return ok;
        }

        private bool WriteOnly(string cmd, out string err)
        {
            bool ok;
            err = "未连接";
            ok = false;
            lock (_lock)
            {
                switch (Open() ? 1 : 0)
                {
                    case 0:
                        break;
                    default:
                        try
                        {
                            TxUnlocked(Encoding.ASCII.GetBytes((cmd ?? "") + "\r"));
                            err = "";
                            ok = true;
                        }
                        catch (Exception ex)
                        {
                            err = ex.Message;
                        }
                        break;
                }
            }
            return ok;
        }

        private bool Open()
        {
            return (_port != null) && _port.IsOpen;
        }

        private void TxUnlocked(byte[] data)
        {
            switch (RtsToggle ? 1 : 0)
            {
                case 1:
                    _port.RtsEnable = true;
                    break;
                default:
                    break;
            }
            _port.Write(data, 0, data.Length);
            WaitTx();
            switch (RtsToggle ? 1 : 0)
            {
                case 1:
                    Thread.Sleep(2);
                    _port.RtsEnable = false;
                    break;
                default:
                    break;
            }
        }

        private void WaitTx()
        {
            DateTime end;
            end = DateTime.UtcNow.AddMilliseconds(400);
            while ((_port.BytesToWrite > 0) && (DateTime.UtcNow < end))
            {
                Thread.Sleep(5);
            }
        }

        private string ReadQuiet(int overallMs, int quietMs)
        {
            StringBuilder sb;
            DateTime deadline;
            DateTime quietAt;
            bool got;
            int n;
            byte[] buf;
            int r;
            sb = new StringBuilder();
            deadline = DateTime.UtcNow.AddMilliseconds(overallMs);
            quietAt = DateTime.UtcNow.AddMilliseconds(quietMs);
            got = false;
            while (DateTime.UtcNow < deadline)
            {
                n = _port.BytesToRead;
                switch (n > 0 ? 1 : 0)
                {
                    case 1:
                        switch (n > 512 ? 1 : 0)
                        {
                            case 1:
                                n = 512;
                                break;
                            default:
                                break;
                        }
                        buf = new byte[n];
                        r = _port.Read(buf, 0, n);
                        switch (r > 0 ? 1 : 0)
                        {
                            case 1:
                                sb.Append(Encoding.ASCII.GetString(buf, 0, r));
                                got = true;
                                quietAt = DateTime.UtcNow.AddMilliseconds(quietMs);
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        switch (got && (DateTime.UtcNow >= quietAt) ? 1 : 0)
                        {
                            case 1:
                                return sb.ToString();
                            default:
                                Thread.Sleep(15);
                                break;
                        }
                        break;
                }
                switch (sb.Length > 12000 ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        continue;
                }
                break;
            }
            return sb.ToString();
        }

        private void DrainUnlocked()
        {
            int n;
            byte[] buf;
            try
            {
                n = _port.BytesToRead;
                switch (n > 0 ? 1 : 0)
                {
                    case 1:
                        buf = new byte[n];
                        _port.Read(buf, 0, n);
                        break;
                    default:
                        break;
                }
            }
            catch
            {
            }
        }

        private void CloseUnlocked()
        {
            try
            {
                switch ((_port != null) && _port.IsOpen ? 1 : 0)
                {
                    case 1:
                        _port.Close();
                        break;
                    default:
                        break;
                }
            }
            catch
            {
            }
            try
            {
                switch (_port != null ? 1 : 0)
                {
                    case 1:
                        _port.Dispose();
                        break;
                    default:
                        break;
                }
            }
            catch
            {
            }
            _port = null;
            PortName = "";
        }

        private void Note(string msg)
        {
            switch (Log != null ? 1 : 0)
            {
                case 1:
                    Log(msg);
                    break;
                default:
                    break;
            }
        }

        #endregion
    }
}
