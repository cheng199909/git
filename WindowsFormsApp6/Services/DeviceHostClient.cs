using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：718 设备 Host — H1_V4 客户端 ====================
    public sealed class t_A39Cfg
    {
        public byte LocalGroup = 16;
        public byte LocalAddr = 16;
        public byte TargetGroup = 16;
        public byte TargetAddr = 16;
        public byte Channel = 0;
        public byte Power = 3;
        public byte AirSpeed = 7;
        public bool SetUart115200;
    }

    public sealed class t_HostLinkStat
    {
        public int OkCount;
        public int FailCount;
        public DateTime LastOk = DateTime.MinValue;
        public string LastErr = string.Empty;
    }

    /* H1|ST 状态快照（固件 H1_V5） */
    public sealed class t_HostUiStatus
    {
        public int Scr = 2;
        public int Tab;
        public bool MeasOn = true;
        public bool Range1000;
        public bool Warn;
        public int Bat;
        public bool Lock;
        public int Bright = 100;
        public bool PeakEn = true;
        public int Mode;
        public bool Supported;
    }

    /* H1|RD|P 数据链路快照 */
    public sealed class t_PipeSnap
    {
        public bool Ok;
        public string Hex = "0000";
        public int Dec;
        public double Fu = 0.01;
        public double Phys;
        public double Lin;
        public double Med;
        public double Iir;
        public double Kal;
        public double Disp;
        public int Mode;
        public double Alpha = 0.7;
        public int Win = 7;
        public int Stab = 1;
        public double[] Arr = new double[0];
        public double[] ArrLin = new double[0];
        public double[] ArrMed = new double[0];
        public double[] ArrSort = new double[0];
        public string Raw = "";
    }

    public sealed class DeviceHostClient : IDisposable
    {
        #region 字段

        private SerialPort _port;
        private readonly object _lock = new object();
        private bool _disposed;
        private int _timeoutMs = 5000;
        private int _seq;
        public bool QuietLog { get; set; }
        public t_HostLinkStat Stat { get; private set; }

        #endregion

        #region 事件与属性

        public event Action<string> LogMessage;
        public event Action<string> RawFrame;
        public event Action<Dictionary<string, double>> UplinkSample;
        public bool IsConnected
        {
            get { return (_port != null) && _port.IsOpen; }
        }

        #endregion

        public DeviceHostClient()
        {
            Stat = new t_HostLinkStat();
        }

        #region 连接

        public bool Connect(string portName, int baudRate)
        {
            bool ok = false;
            lock (_lock)
            {
                try
                {
                    DisconnectUnlocked();
                    _port = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One);
                    _port.ReadTimeout = _timeoutMs;
                    _port.WriteTimeout = _timeoutMs;
                    _port.Encoding = Encoding.ASCII;
                    _port.NewLine = "\r\n";
                    _port.DtrEnable = false;
                    _port.RtsEnable = false;
                    _port.Open();
                    Thread.Sleep(80);
                    if (!_port.IsOpen)
                    {
                        throw new IOException("串口打开后立即断开(常见于CH340供电/线材问题)");
                    }
                    ClearRx();
                    Stat = new t_HostLinkStat();
                    _seq = 0;
                    Log("已连接 " + portName + " @ " + baudRate);
                    Log("=== HostClient H1_V4 ===");
                    Log("注意: 这里必须是 PC侧A39 的USB-TTL口，不是设备调试串口(msh)");
                    Log("快读 H1|RD|C | 全量 H1|RD|F | 主动上报 H1|UP|ON|<ms>");
                    Log("地址对称 16/16；配置A39时 M0=M1=GND@9600");
                    ok = true;
                }
                catch (UnauthorizedAccessException)
                {
                    Log("连接失败: " + portName + " 被占用。请关闭 Serial Port Utility/其它串口助手后再连");
                }
                catch (Exception ex)
                {
                    Log("连接失败: " + ex.Message);
                }
            }
            return ok;
        }

        public void Disconnect()
        {
            lock (_lock)
            {
                try
                {
                    if (IsConnected)
                    {
                        try { SetUplinkUnlocked(false, 0); }
                        catch { /* ignore */ }
                    }
                }
                finally
                {
                    DisconnectUnlocked();
                }
            }
        }

        public bool ChangeBaud(int baudRate)
        {
            bool ok = false;
            lock (_lock)
            {
                try
                {
                    if ((_port != null) && _port.IsOpen)
                    {
                        _port.BaudRate = baudRate;
                        ClearRx();
                        Log("波特率=" + baudRate);
                        ok = true;
                    }
                }
                catch (Exception ex)
                {
                    Log("切换波特率失败: " + ex.Message);
                }
            }
            return ok;
        }

        public bool ConfigPcA39(t_A39Cfg cfg)
        {
            bool ok = false;
            lock (_lock)
            {
                try
                {
                    if (!IsConnected)
                    {
                        throw new InvalidOperationException("串口未连接");
                    }
                    Log("配置PC A39(须 M0=M1=GND, COM=9600)");
                    int okCnt = 0;
                    okCnt += WriteReg(0x07, new byte[] { 0x00, 0x01 }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x0E, new byte[] { 230 }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x18, new byte[] { cfg.LocalGroup }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x19, new byte[] { cfg.LocalAddr }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x1A, new byte[] { cfg.TargetGroup }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x1B, new byte[] { cfg.TargetAddr }) ? 1 : 0;
                    Thread.Sleep(50);
                    int packed = (cfg.Channel << 5) | (cfg.Power << 3) | cfg.AirSpeed;
                    okCnt += WriteReg(0x06, new byte[] { (byte)((packed >> 8) & 0xFF), (byte)(packed & 0xFF) }) ? 1 : 0;
                    Log(okCnt >= 3
                        ? ("A39配置OK 本地" + cfg.LocalGroup + "/" + cfg.LocalAddr +
                           " 目标" + cfg.TargetGroup + "/" + cfg.TargetAddr)
                        : "A39配置失败(仍在透传? 把M0M1接地)");
                    ok = okCnt >= 3;
                }
                catch (Exception ex)
                {
                    Log("配置失败: " + ex.Message);
                }
            }
            return ok;
        }

        #endregion

        #region H1 API

        public Dictionary<string, double> PollChannels(IEnumerable<t_HostChannel> channels, bool fast)
        {
            Dictionary<string, double> map = new Dictionary<string, double>();
            List<t_HostChannel> list = new List<t_HostChannel>(channels);
            lock (_lock)
            {
                try
                {
                    int[] vals = fast ? ReadFastUnlocked() : ReadSnapUnlocked();
                    MarkOk();
                    if (!QuietLog)
                    {
                        Log(fast ? "[H1] Fast OK(raw+disp)" : "[H1] Full OK");
                    }
                    foreach (t_HostChannel ch in list)
                    {
                        int idx = fast ? ch.FastIndex : ch.SnapIndex;
                        if ((idx < 0) || (idx >= vals.Length))
                        {
                            continue;
                        }
                        int s = vals[idx];
                        double val = (ch.Scale <= 1.0) ? s : (s / ch.Scale);
                        map[ch.Id] = val;
                    }
                }
                catch (Exception ex)
                {
                    MarkFail(ex.Message);
                    Log("H1读取失败: " + ex.Message);
                }
            }
            return map;
        }

        public Dictionary<string, double> PollChannels(IEnumerable<t_HostChannel> channels)
        {
            return PollChannels(channels, false);
        }

        public Dictionary<string, double> PollChannelsMerged(IEnumerable<t_HostChannel> channels)
        {
            Dictionary<string, double> map;
            Dictionary<string, double> fast;
            map = PollChannels(channels, false);
            if (!map.ContainsKey("ir1t"))
            {
                Thread.Sleep(250);
                Dictionary<string, double> retry = PollChannels(channels, false);
                foreach (KeyValuePair<string, double> kv in retry)
                {
                    map[kv.Key] = kv.Value;
                }
            }
            Thread.Sleep(180);
            fast = PollChannels(channels, true);
            string[] overlay = { "raw", "conc", "peak", "temp", "bat", "warn" };
            foreach (string id in overlay)
            {
                double v;
                if (fast.TryGetValue(id, out v))
                {
                    map[id] = v;
                }
            }
            return map;
        }

        public bool SetUplink(bool on, int periodMs)
        {
            bool ok = false;
            lock (_lock)
            {
                ok = SetUplinkUnlocked(on, periodMs);
            }
            return ok;
        }

        private bool SetUplinkUnlocked(bool on, int periodMs)
        {
            bool ok = false;
            try
            {
                string frame = on
                    ? ("H1|UP|ON|" + periodMs + "\r\n")
                    : "H1|UP|OFF\r\n";
                ClearRx();
                _port.Write(frame);
                Log("[Tx] " + frame.Trim());
                LogRaw(ToHex(frame.Trim()));
                Thread.Sleep(350);
                string resp = ReadFrameUnlocked(_timeoutMs);
                LogRx(resp);
                LogRaw(ToHex(resp));
                VerifyCrcInFrame(resp);
                ok = on
                    ? (resp.IndexOf("H1|ACK|UPON|", StringComparison.OrdinalIgnoreCase) >= 0)
                    : (resp.IndexOf("H1|ACK|UPOFF|", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch (Exception ex)
            {
                Log("UP配置失败: " + ex.Message);
            }
            return ok;
        }

        /* 非阻塞：收主动上报 / 残留帧。回调在锁外触发，避免卡住界面。 */
        public int DrainUplink()
        {
            int n = 0;
            List<Dictionary<string, double>> batch = new List<Dictionary<string, double>>();
            lock (_lock)
            {
                try
                {
                    switch (IsConnected ? 1 : 0)
                    {
                        case 0:
                            break;
                        default:
                            while (_port.BytesToRead > 0)
                            {
                                string resp = ReadFrameUnlocked(400);
                                if (string.IsNullOrEmpty(resp))
                                {
                                    break;
                                }
                                if (resp.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    batch.Add(ParseFastLike(resp, "H1|UP|"));
                                    MarkOk();
                                    n++;
                                }
                            }
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MarkFail(ex.Message);
                    if (!QuietLog)
                    {
                        Log("UP收包: " + ex.Message);
                    }
                }
            }
            Action<Dictionary<string, double>> h = UplinkSample;
            int i;
            for (i = 0; i < batch.Count; i++)
            {
                switch (h != null ? 1 : 0)
                {
                    case 1:
                        h(batch[i]);
                        break;
                    default:
                        break;
                }
            }
            return n;
        }

        private bool SendCmdUnlocked(string cmd)
        {
            bool ok = false;
            try
            {
                string frame = "H1|CMD|" + cmd + "\r\n";
                ClearRx();
                _port.Write(frame);
                Log("[Tx] " + frame.Trim());
                LogRaw(ToHex(frame.Trim()));
                Thread.Sleep(350);
                string resp = ReadFrameUnlocked(_timeoutMs);
                LogRx(resp);
                LogRaw(ToHex(resp));
                VerifyCrcInFrame(resp);
                ok = resp.IndexOf("H1|ACK|", StringComparison.OrdinalIgnoreCase) >= 0
                     && resp.IndexOf("|ERR|", StringComparison.OrdinalIgnoreCase) < 0;
            }
            catch (Exception ex)
            {
                Log("命令失败: " + ex.Message);
            }
            return ok;
        }

        public bool CmdZero()
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked("ZERO"); }
            return ok;
        }

        public bool CmdMeas(bool on)
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked(on ? "M1" : "M0"); }
            return ok;
        }

        public bool CmdClearPeak()
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked("CLRP"); }
            return ok;
        }

        public bool CmdRange(bool is1000)
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked(is1000 ? "R1000" : "R50"); }
            return ok;
        }

        public bool CmdLock(bool on)
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked(on ? "LOCK|1" : "LOCK|0"); }
            return ok;
        }

        public bool CmdGoto(int scr)
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked("GOTO|" + scr); }
            return ok;
        }

        public bool CmdPeak(bool on)
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked(on ? "PEAK|1" : "PEAK|0"); }
            return ok;
        }

        public bool CmdMode(int mode)
        {
            bool ok = false;
            lock (_lock) { ok = SendCmdUnlocked("MODE|" + mode); }
            return ok;
        }

        public bool CmdBright(int bright)
        {
            bool ok = false;
            int v = bright;
            if (v < 0) { v = 0; }
            if (v > 100) { v = 100; }
            lock (_lock) { ok = SendCmdUnlocked("BRIGHT|" + v); }
            return ok;
        }

        public t_HostUiStatus ReadStatus()
        {
            t_HostUiStatus st = new t_HostUiStatus();
            lock (_lock)
            {
                try
                {
                    if (!IsConnected)
                    {
                        return st;
                    }
                    ClearRx();
                    _port.Write("H1|ST\r\n");
                    Log("[Tx] H1|ST");
                    LogRaw(ToHex("H1|ST"));
                    Thread.Sleep(350);
                    string resp = ReadFrameUnlocked(_timeoutMs);
                    LogRx(resp);
                    LogRaw(ToHex(resp));
                    VerifyCrcInFrame(resp);
                    st = ParseStatus(resp);
                    if (st.Supported)
                    {
                        MarkOk();
                    }
                }
                catch (Exception ex)
                {
                    MarkFail(ex.Message);
                    Log("ST读取失败: " + ex.Message);
                }
            }
            return st;
        }

        public t_PipeSnap ReadPipe()
        {
            t_PipeSnap snap = new t_PipeSnap();
            lock (_lock)
            {
                try
                {
                    switch (IsConnected ? 1 : 0)
                    {
                        case 0:
                            break;
                        default:
                            int seq = NextSeq();
                            string req = "H1|RD|P|" + seq + "\r\n";
                            ClearRx();
                            _port.Write(req);
                            LogRaw(ToHex(req.Trim()));
                            if (!QuietLog)
                            {
                                Log("[Tx] " + req.Trim());
                            }
                            Thread.Sleep(80);
                            string resp = WaitPipeFrame(FastWait(QuietLog));
                            LogRaw(ToHex(resp));
                            if (!QuietLog)
                            {
                                LogRx(resp);
                            }
                            snap = ParsePipe(resp);
                            snap.Raw = ClipRaw(resp);
                            switch (snap.Ok ? 1 : 0)
                            {
                                case 1:
                                    try
                                    {
                                        VerifyCrcInFrame(resp);
                                    }
                                    catch (Exception exCrc)
                                    {
                                        Log("链路P CRC: " + exCrc.Message);
                                    }
                                    MarkOk();
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MarkFail(ex.Message);
                    Log("链路P读取失败: " + ex.Message);
                }
            }
            return snap;
        }

        private static t_HostUiStatus ParseStatus(string resp)
        {
            t_HostUiStatus st = new t_HostUiStatus();
            int idx = resp.IndexOf("H1|OK|ST|", StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
            {
                return st;
            }
            string body = resp.Substring(idx + "H1|OK|ST|".Length);
            string[] parts = body.Split('|');
            if (parts.Length < 9)
            {
                return st;
            }
            st.Supported = true;
            st.Scr = ParseInt(parts[0], 2);
            st.Tab = ParseInt(parts[1], 0);
            st.MeasOn = ParseInt(parts[2], 1) != 0;
            st.Range1000 = ParseInt(parts[3], 0) != 0;
            st.Warn = ParseInt(parts[4], 0) != 0;
            st.Bat = ParseInt(parts[5], 0);
            st.Lock = ParseInt(parts[6], 0) != 0;
            st.Bright = ParseInt(parts[7], 100);
            st.PeakEn = ParseInt(parts[8], 1) != 0;
            if (parts.Length > 9)
            {
                st.Mode = ParseInt(parts[9], 0);
            }
            return st;
        }

        private static int ParseInt(string s, int def)
        {
            int v = def;
            int n;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            {
                v = n;
            }
            return v;
        }

        private static t_PipeSnap ParsePipe(string resp)
        {
            t_PipeSnap snap = new t_PipeSnap();
            int idx = resp.IndexOf("H1|OK|P|", StringComparison.OrdinalIgnoreCase);
            switch (idx < 0 ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    {
                        string body = ExtractH1Body(resp, "H1|OK|P|");
                        string[] p = body.Split('|');
                        /* H1 OK P seq hex dec fu phys lin med iir kal disp mode alpha win stab n ... crc */
                        switch (p.Length >= 18 ? 1 : 0)
                        {
                            case 0:
                                break;
                            default:
                                snap.Hex = string.IsNullOrEmpty(p[4]) ? "0000" : p[4].Trim().ToUpperInvariant();
                                snap.Dec = ParseInt(p[5], 0);
                                snap.Fu = ParseInt(p[6], 100) / 10000.0;
                                snap.Phys = ParseInt(p[7], 0) / 100.0;
                                snap.Lin = ParseInt(p[8], 0) / 100.0;
                                snap.Med = ParseInt(p[9], 0) / 100.0;
                                snap.Iir = ParseInt(p[10], 0) / 100.0;
                                snap.Kal = ParseInt(p[11], 0) / 100.0;
                                snap.Disp = ParseInt(p[12], 0) / 100.0;
                                snap.Mode = ParseInt(p[13], 0);
                                snap.Alpha = ParseInt(p[14], 70) / 100.0;
                                snap.Win = ParseInt(p[15], 7);
                                snap.Stab = ParseInt(p[16], 1);
                                int n = ParseInt(p[17], 0);
                                if (n < 0) { n = 0; }
                                if (n > 15) { n = 15; }
                                int left = p.Length - 19;
                                snap.ArrLin = TakeArr(p, 18, n);
                                switch ((n == 0) || (left >= (n * 3)) ? 1 : 0)
                                {
                                    case 1:
                                        switch (n == 0 ? 1 : 0)
                                        {
                                            case 0:
                                                snap.ArrMed = TakeArr(p, 18 + n, n);
                                                snap.ArrSort = TakeArr(p, 18 + n * 2, n);
                                                break;
                                            default:
                                                snap.ArrMed = new double[0];
                                                snap.ArrSort = new double[0];
                                                break;
                                        }
                                        snap.Arr = snap.ArrLin;
                                        snap.Ok = true;
                                        break;
                                    default:
                                        snap.ArrMed = new double[0];
                                        snap.ArrSort = new double[0];
                                        break;
                                }
                                break;
                        }
                    }
                    break;
            }
            return snap;
        }

        private static double[] TakeArr(string[] p, int start, int n)
        {
            double[] a = new double[n];
            int i;
            for (i = 0; i < n; i++)
            {
                int pi = start + i;
                a[i] = (pi < p.Length) ? (ParseInt(p[pi], 0) / 100.0) : 0;
            }
            return a;
        }

        public string TestCiep()
        {
            string result = string.Empty;
            lock (_lock)
            {
                try
                {
                    ClearRx();
                    _port.Write(":CIEP\r\n");
                    Log("[Tx] :CIEP (STX链路测连)");
                    LogRaw(ToHex(":CIEP"));
                    Thread.Sleep(400);
                    string resp = ReadFrameUnlocked(_timeoutMs);
                    LogRx(resp);
                LogRaw(ToHex(resp));
                    if (resp.IndexOf("msh", StringComparison.OrdinalIgnoreCase) >= 0
                        || resp.IndexOf("command not found", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        MarkFail("连到设备调试口");
                        Log("错误: 当前串口是设备控制台(msh)，不是A39空口！请换接PC侧A39的USB-TTL口(通常另一CH340)");
                    }
                    else if (resp.IndexOf("ETX", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Log("STX链路OK — 再点读取测 H1");
                        MarkOk();
                        result = resp;
                    }
                    else
                    {
                        MarkFail("STX空");
                        Log("STX链路失败: 检查Host开关/地址16对称/透传；并确认不是设备msh口");
                    }
                }
                catch (Exception ex)
                {
                    MarkFail(ex.Message);
                    Log("测连失败: " + ex.Message);
                }
            }
            return result;
        }

        private int NextSeq()
        {
            _seq = (_seq + 1) & 0xFFFF;
            if (_seq == 0)
            {
                _seq = 1;
            }
            return _seq;
        }

        private int[] ReadSnapUnlocked()
        {
            return ReadModeUnlocked(false);
        }

        private int[] ReadFastUnlocked()
        {
            return ReadModeUnlocked(true);
        }

        private int[] ReadModeUnlocked(bool fast)
        {
            int[] values = null;
            int retry = 0;
            int maxRetry = QuietLog ? 1 : 3;
            int waitMs = FastWait(QuietLog);
            Exception last = null;
            while (retry < maxRetry)
            {
                try
                {
                    int seq = NextSeq();
                    string req = fast
                        ? ("H1|RD|C|" + seq + "\r\n")
                        : ("H1|RD|F|" + seq + "\r\n");
                    ClearRx();
                    _port.Write(req);
                    LogRaw(ToHex(req.Trim()));
                    if (!QuietLog)
                    {
                        Log("[Tx] " + req.Trim());
                    }
                    Thread.Sleep(fast ? 220 : 320);
                    string resp = ReadFrameUnlocked(waitMs);
                    LogRaw(ToHex(resp));
                    if (!QuietLog)
                    {
                        LogRx(resp);
                    }
                    values = fast ? ParseFastOk(resp, seq) : ParseFullOk(resp, seq);
                    last = null;
                    break;
                }
                catch (Exception ex)
                {
                    last = ex;
                    retry++;
                    if (!QuietLog || (retry >= maxRetry))
                    {
                        Log("H1重试 " + retry + "/" + maxRetry + ": " + ex.Message);
                    }
                    Thread.Sleep(200);
                }
            }
            if (last != null)
            {
                throw last;
            }
            if (values == null)
            {
                throw new TimeoutException("H1无响应");
            }
            return values;
        }

        private static int FastWait(bool quiet)
        {
            return quiet ? 2800 : 4000;
        }

        /* STX|size|pkts|no|type|len|payload|crc|ETX ，多包时拼载荷 */
        private static string StxPay(string one)
        {
            string pay = "";
            int i;
            string rest;
            int a;
            int b;
            int ln;
            int pos;
            i = string.IsNullOrEmpty(one) ? -1 : one.IndexOf("STX|", StringComparison.OrdinalIgnoreCase);
            switch (i < 0 ? 1 : 0)
            {
                case 1:
                    pay = one ?? "";
                    break;
                default:
                    rest = one.Substring(i + 4);
                    a = 0;
                    b = 0;
                    pos = 0;
                    while ((b < 5) && (a >= 0))
                    {
                        a = rest.IndexOf('|', pos);
                        switch (a < 0 ? 1 : 0)
                        {
                            case 1:
                                b = 5;
                                break;
                            default:
                                b++;
                                pos = a + 1;
                                break;
                        }
                    }
                    ln = 0;
                    switch ((b >= 5) && (pos > 4) ? 1 : 0)
                    {
                        case 1:
                            ln = ParseInt(rest.Substring(pos - 4, 3), 0);
                            switch ((ln > 0) && ((pos + ln) <= rest.Length) ? 1 : 0)
                            {
                                case 1:
                                    pay = rest.Substring(pos, ln);
                                    break;
                                default:
                                    pay = rest.Substring(pos);
                                    break;
                            }
                            break;
                        default:
                            pay = rest;
                            break;
                    }
                    break;
            }
            return pay;
        }

        /* 主动上报时先到 H1|UP；P 可能拆成多包 STX */
        private string WaitPipeFrame(int timeoutMs)
        {
            string found = "";
            StringBuilder acc = new StringBuilder();
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            int left;
            string one;
            string pay;
            int up;
            t_PipeSnap chk;
            while (DateTime.UtcNow < deadline)
            {
                left = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                switch (left < 30 ? 1 : 0)
                {
                    case 1:
                        deadline = DateTime.UtcNow.AddMilliseconds(-1);
                        break;
                    default:
                        one = ReadFrameUnlocked(left);
                        switch (string.IsNullOrEmpty(one) ? 1 : 0)
                        {
                            case 1:
                                break;
                            default:
                                pay = StxPay(one);
                                up = pay.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
                                switch (up)
                                {
                                    case 1:
                                        break;
                                    default:
                                        acc.Append(pay);
                                        chk = ParsePipe(acc.ToString());
                                        switch (chk.Ok ? 1 : 0)
                                        {
                                            case 1:
                                                found = acc.ToString();
                                                deadline = DateTime.UtcNow.AddMilliseconds(-1);
                                                break;
                                            default:
                                                break;
                                        }
                                        break;
                                }
                                break;
                        }
                        break;
                }
            }
            switch (found.Length > 0 ? 1 : 0)
            {
                case 0:
                    found = acc.ToString();
                    break;
                default:
                    break;
            }
            return found;
        }

        private static string ClipRaw(string resp)
        {
            string s = resp ?? "";
            s = s.Replace("\r", "").Replace("\n", " ");
            switch (s.Length > 120 ? 1 : 0)
            {
                case 1:
                    s = s.Substring(0, 120) + "...";
                    break;
                default:
                    break;
            }
            return s;
        }

        private static string ExtractH1Body(string resp, string marker)
        {
            if (string.IsNullOrEmpty(resp) || resp.IndexOf(marker, StringComparison.OrdinalIgnoreCase) < 0)
            {
                throw new TimeoutException("无" + marker);
            }
            int start = resp.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            string body = resp.Substring(start);
            int etx = body.IndexOf("|ETX", StringComparison.OrdinalIgnoreCase);
            if (etx > 0)
            {
                body = body.Substring(0, etx);
            }
            return body.Replace("\r", "").Replace("\n", "");
        }

        private static void VerifyCrcInFrame(string resp)
        {
            string body;
            if (resp.IndexOf("H1|OK|", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                body = ExtractH1Body(resp, "H1|OK|");
            }
            else if (resp.IndexOf("H1|ACK|", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                body = ExtractH1Body(resp, "H1|ACK|");
            }
            else if (resp.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                body = ExtractH1Body(resp, "H1|UP|");
            }
            else
            {
                return;
            }
            VerifyBodyCrc(body);
        }

        private static void VerifyBodyCrc(string body)
        {
            string[] parts = body.Split('|');
            bool pass = false;
            string detail = "CRC字段不足";
            /* STX 外壳可能在 H1 CRC 后再跟一段校验，从末尾试 1~2 段 */
            for (int k = 1; k <= 2; k++)
            {
                if (parts.Length <= (k + 2))
                {
                    continue;
                }
                string crcHex = parts[parts.Length - k].Trim();
                if (crcHex.Length != 4)
                {
                    continue;
                }
                ushort expect;
                if (!ushort.TryParse(crcHex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out expect))
                {
                    continue;
                }
                StringBuilder pref = new StringBuilder();
                for (int i = 0; i < parts.Length - k; i++)
                {
                    if (i > 0)
                    {
                        pref.Append('|');
                    }
                    pref.Append(parts[i]);
                }
                pref.Append('|');
                ushort sum = 0;
                string prefix = pref.ToString();
                for (int i = 0; i < prefix.Length; i++)
                {
                    sum += (byte)prefix[i];
                }
                if (sum == expect)
                {
                    pass = true;
                    break;
                }
                detail = "CRC不符 expect=" + crcHex + " calc=" + sum.ToString("X4");
            }
            if (!pass)
            {
                throw new InvalidOperationException(detail);
            }
        }

        private static int[] ParseFullOk(string resp, int seq)
        {
            string body = ExtractH1Body(resp, "H1|OK|");
            VerifyBodyCrc(body);
            string[] parts = body.Split('|');
            /* H1 OK F seq v0..v16 CRC [stxcrc?] */
            if (parts.Length < 22)
            {
                throw new InvalidOperationException("全量字段不足 parts=" + parts.Length);
            }
            if (!parts[2].Equals("F", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("非全量应答");
            }
            int gotSeq = int.Parse(parts[3], CultureInfo.InvariantCulture);
            if (seq != 0 && gotSeq != seq)
            {
                throw new InvalidOperationException("序号不符 expect=" + seq + " got=" + gotSeq);
            }
            int[] vals = new int[DeviceHostRegMap.SnapCount];
            for (int i = 0; i < DeviceHostRegMap.SnapCount; i++)
            {
                vals[i] = int.Parse(parts[4 + i].Trim(), CultureInfo.InvariantCulture);
            }
            return vals;
        }

        private static int[] ParseFastOk(string resp, int seq)
        {
            string body = ExtractH1Body(resp, "H1|OK|");
            VerifyBodyCrc(body);
            string[] parts = body.Split('|');
            /* H1 OK C seq 6vals CRC */
            if (parts.Length < 11)
            {
                throw new InvalidOperationException("快读字段不足 parts=" + parts.Length);
            }
            if (!parts[2].Equals("C", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("非快读应答");
            }
            int gotSeq = int.Parse(parts[3], CultureInfo.InvariantCulture);
            if (seq != 0 && gotSeq != seq)
            {
                throw new InvalidOperationException("序号不符 expect=" + seq + " got=" + gotSeq);
            }
            int[] vals = new int[DeviceHostRegMap.SnapCount];
            for (int i = 0; i < DeviceHostRegMap.FastCount; i++)
            {
                vals[i] = int.Parse(parts[4 + i].Trim(), CultureInfo.InvariantCulture);
            }
            return vals;
        }

        private Dictionary<string, double> ParseFastLike(string resp, string marker)
        {
            string body = ExtractH1Body(resp, marker);
            VerifyBodyCrc(body);
            string[] parts = body.Split('|');
            /* H1 UP 0 raw disp peak temp bat warn CRC */
            if (parts.Length < 10)
            {
                throw new InvalidOperationException("UP字段不足");
            }
            int baseIdx = 3;
            int[] vals = new int[DeviceHostRegMap.FastCount];
            for (int i = 0; i < DeviceHostRegMap.FastCount; i++)
            {
                vals[i] = int.Parse(parts[baseIdx + i].Trim(), CultureInfo.InvariantCulture);
            }
            Dictionary<string, double> map = new Dictionary<string, double>();
            foreach (t_HostChannel ch in DeviceHostRegMap.BuildChannels())
            {
                if (ch.FastIndex < 0 || ch.FastIndex >= vals.Length)
                {
                    continue;
                }
                int s = vals[ch.FastIndex];
                map[ch.Id] = (ch.Scale <= 1.0) ? s : (s / ch.Scale);
            }
            return map;
        }

        private bool WriteReg(byte reg, byte[] data)
        {
            byte[] pkt = new byte[3 + data.Length];
            pkt[0] = 0x80;
            pkt[1] = reg;
            pkt[2] = (byte)data.Length;
            Buffer.BlockCopy(data, 0, pkt, 3, data.Length);
            ClearRx();
            _port.Write(pkt, 0, pkt.Length);
            Thread.Sleep(120);
            string resp = _port.ReadExisting();
            return !string.IsNullOrEmpty(resp);
        }

        private string ReadFrameUnlocked(int timeoutMs)
        {
            StringBuilder sb = new StringBuilder();
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            DateTime idleDeadline = DateTime.MaxValue;
            while (DateTime.UtcNow < deadline)
            {
                if (_port.BytesToRead > 0)
                {
                    string chunk = _port.ReadExisting();
                    sb.Append(chunk);
                    idleDeadline = DateTime.UtcNow.AddMilliseconds(400);
                    if (!QuietLog)
                    {
                        Log("[Rx..] +" + chunk.Length + " total=" + sb.Length);
                    }
                    string all = sb.ToString();
                    if (all.IndexOf("ETX", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        break;
                    }
                    if ((all.IndexOf("H1|OK|", StringComparison.OrdinalIgnoreCase) >= 0
                         || all.IndexOf("H1|ACK|", StringComparison.OrdinalIgnoreCase) >= 0
                         || all.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
                        && all.IndexOf('\n') >= 0)
                    {
                        break;
                    }
                }
                else if (sb.Length > 0 && DateTime.UtcNow >= idleDeadline)
                {
                    break;
                }
                Thread.Sleep(12);
            }
            return sb.ToString().Trim();
        }

        private void LogRx(string resp)
        {
            if (string.IsNullOrEmpty(resp))
            {
                Log("[Rx] (空)");
            }
            else
            {
                Log("[Rx] " + resp);
            }
        }

        private void ClearRx()
        {
            if ((_port != null) && _port.IsOpen)
            {
                _port.DiscardInBuffer();
                _port.DiscardOutBuffer();
            }
        }

        private void DisconnectUnlocked()
        {
            if ((_port != null) && _port.IsOpen)
            {
                _port.Close();
                Log("已断开");
            }
            _port = null;
        }

        private void MarkOk()
        {
            Stat.OkCount++;
            Stat.LastOk = DateTime.Now;
            Stat.LastErr = string.Empty;
        }

        private void MarkFail(string err)
        {
            Stat.FailCount++;
            Stat.LastErr = err ?? string.Empty;
        }

        private void Log(string msg)
        {
            Action<string> h = LogMessage;
            if (h != null)
            {
                h(msg);
            }
        }

        private void LogRaw(string rawHex)
        {
            Action<string> h = RawFrame;
            if (h != null)
            {
                h(rawHex);
            }
        }

        private static string ToHex(string frame)
        {
            if (string.IsNullOrEmpty(frame))
            {
                return string.Empty;
            }
            byte[] bytes = Encoding.ASCII.GetBytes(frame);
            StringBuilder sb = new StringBuilder(bytes.Length * 3);
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("X2")).Append(' ');
            }
            return sb.ToString().TrimEnd();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Disconnect();
                _disposed = true;
            }
        }

        #endregion
    }
}
