using System;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：业贤 TEC RS232 客户端 ====================
    /* 第二串口直连温控器。ASCII，命令以 \\r 结束，间隔 ≥50ms。默认 57600 8N1。 */
    public sealed class TecRs232Client
    {
        #region 字段

        private readonly object _lock = new object();
        private SerialPort _port;
        private DateTime _nextCmd = DateTime.MinValue;
        private const int GapMs = 60;
        private const int TimeoutMs = 500;

        #endregion

        #region 属性

        public Action<string> Log;
        public string PortName { get; private set; } = "";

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

        public bool Connect(string port, int baud, out string err)
        {
            bool ok;
            err = "";
            ok = false;
            lock (_lock)
            {
                CloseUnlocked();
                try
                {
                    _port = new SerialPort(port, baud, Parity.None, 8, StopBits.One);
                    _port.Encoding = Encoding.ASCII;
                    _port.ReadTimeout = TimeoutMs;
                    _port.WriteTimeout = TimeoutMs;
                    _port.NewLine = "\r";
                    _port.DtrEnable = true;
                    _port.RtsEnable = true;
                    _port.Open();
                    PortName = port;
                    DrainUnlocked();
                    ok = true;
                    Note("TEC 已连接 " + port + " @" + baud.ToString(CultureInfo.InvariantCulture));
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

        public bool TryActTemp(out double t)
        {
            string v;
            string e;
            t = double.NaN;
            switch (TryQuery("TC1", "TCACTTEMP", out v, out e) ? 1 : 0)
            {
                case 1:
                    return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out t);
                default:
                    return false;
            }
        }

        public bool TrySetpoint(out double t)
        {
            string v;
            string e;
            t = double.NaN;
            switch (TryQuery("TC1", "TCADJUSTTEMP", out v, out e) ? 1 : 0)
            {
                case 1:
                    return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out t);
                default:
                    return false;
            }
        }

        public bool TrySetTemp(double t, out string err)
        {
            return TrySet("TC1", "TCADJUSTTEMP",
                t.ToString("0.##", CultureInfo.InvariantCulture), out err);
        }

        public bool TrySwitch(bool on, out string err)
        {
            return TrySet("TC1", "TCSW", on ? "1" : "0", out err);
        }

        public bool TryQuery(string module, string param, out string value, out string err)
        {
            string resp;
            value = "";
            err = "";
            switch (Transact(module + ":" + param + "?", out resp, out err) ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    return ParseQuery(module, param, resp, out value, out err);
            }
        }

        public bool TrySet(string module, string param, string val, out string err)
        {
            string resp;
            int code;
            err = "";
            switch (Transact(module + ":" + param + "=" + val, out resp, out err) ? 1 : 0)
            {
                case 0:
                    return false;
                default:
                    code = ParseReply(resp);
                    switch (code == 1 ? 1 : 0)
                    {
                        case 1:
                            return true;
                        default:
                            err = "CMD:REPLY=" + code.ToString(CultureInfo.InvariantCulture);
                            return false;
                    }
            }
        }

        #endregion

        #region 内部

        private bool Transact(string cmd, out string resp, out string err)
        {
            bool ok;
            resp = "";
            err = "未连接";
            ok = false;
            lock (_lock)
            {
                switch ((_port != null) && _port.IsOpen ? 1 : 0)
                {
                    case 0:
                        break;
                    default:
                        try
                        {
                            WaitGap();
                            DrainUnlocked();
                            _port.Write(cmd + "\r");
                            resp = ReadLineUnlocked();
                            _nextCmd = DateTime.Now.AddMilliseconds(GapMs);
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

        private string ReadLineUnlocked()
        {
            StringBuilder sb;
            DateTime dead;
            int b;
            sb = new StringBuilder(64);
            dead = DateTime.Now.AddMilliseconds(TimeoutMs);
            while (DateTime.Now < dead)
            {
                switch (_port.BytesToRead > 0 ? 1 : 0)
                {
                    case 1:
                        b = _port.ReadByte();
                        switch (b)
                        {
                            case 0x0D:
                                return sb.ToString();
                            case 0x0A:
                                break;
                            default:
                                sb.Append((char)b);
                                break;
                        }
                        break;
                    default:
                        Thread.Sleep(8);
                        break;
                }
            }
            throw new TimeoutException();
        }

        private void WaitGap()
        {
            int ms;
            ms = (int)(_nextCmd - DateTime.Now).TotalMilliseconds;
            switch (ms > 0 ? 1 : 0)
            {
                case 1:
                    Thread.Sleep(ms);
                    break;
                default:
                    break;
            }
        }

        private void DrainUnlocked()
        {
            try
            {
                switch ((_port != null) && _port.IsOpen ? 1 : 0)
                {
                    case 1:
                        _port.DiscardInBuffer();
                        _port.DiscardOutBuffer();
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
            switch (_port != null ? 1 : 0)
            {
                case 1:
                    try
                    {
                        if (_port.IsOpen)
                        {
                            _port.Close();
                        }
                    }
                    catch
                    {
                    }
                    try
                    {
                        _port.Dispose();
                    }
                    catch
                    {
                    }
                    _port = null;
                    PortName = "";
                    break;
                default:
                    break;
            }
        }

        private static bool ParseQuery(string module, string param, string resp, out string value, out string err)
        {
            string head;
            int p;
            int code;
            value = "";
            err = "";
            head = module + ":" + param + "=";
            switch ((resp ?? "").StartsWith(head, StringComparison.Ordinal) ? 1 : 0)
            {
                case 1:
                    value = resp.Substring(head.Length).Trim();
                    p = value.IndexOf('@');
                    switch (p >= 0 ? 1 : 0)
                    {
                        case 1:
                            value = value.Substring(0, p);
                            break;
                        default:
                            break;
                    }
                    return true;
                default:
                    code = ParseReply(resp);
                    err = (code >= 0) ? ("CMD:REPLY=" + code.ToString(CultureInfo.InvariantCulture)) : ("应答 " + resp);
                    return false;
            }
        }

        private static int ParseReply(string resp)
        {
            string s;
            int p;
            int n;
            s = resp ?? "";
            switch (s.StartsWith("CMD:REPLY=", StringComparison.Ordinal) ? 1 : 0)
            {
                case 1:
                    s = s.Substring(10);
                    p = s.IndexOf('@');
                    switch (p >= 0 ? 1 : 0)
                    {
                        case 1:
                            s = s.Substring(0, p);
                            break;
                        default:
                            break;
                    }
                    switch (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? 1 : 0)
                    {
                        case 1:
                            return n;
                        default:
                            return -1;
                    }
                default:
                    return -1;
            }
        }

        private void Note(string msg)
        {
            switch (Log != null ? 1 : 0)
            {
                case 1:
                    try
                    {
                        Log(msg);
                    }
                    catch
                    {
                    }
                    break;
                default:
                    break;
            }
        }

        #endregion
    }
}
