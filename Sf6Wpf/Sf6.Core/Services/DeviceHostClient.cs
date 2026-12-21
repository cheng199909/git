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
    // ==================== 区域：718 设备 Host — H1 客户端 ====================
    /* 串口 ASCII + 上报 Drain；PollChannels 按快读/全量填 map。 */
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
        public int WarnVal;
        public int Alpha;
        public int Win = 7;
        public bool Supported;
    }

    /* H1|PR 参数快照（H1_V6+） */
    public sealed class t_HostParm
    {
        public bool Ok;
        public double Alpha = 0.7;
        public int Win = 7;
        public double Kq = 0.01;
        public double Kr = 0.02;
        public double Thr = 0.5;
        public int Stabn = 3;
        public double Tco;
        public int Gas50 = 50;
        public int Gas1000 = 1000;
        public int Pwm;
        public double Sett = 40;
        public double X0;
        public double Y0;
        public double X1;
        public double Y1;
        public int LinEn;
        public double TecO = 1;
        public double TecU = 1;
        public double[] Std = new double[7];
        public double[] Real = new double[7];
    }

    /* H1|PRB 探头参数：V7=0065/0066；V8+ 另含 Conc_model(006A)。 */
    public sealed class t_HostProbeParm
    {
        public bool Ok;
        public string Error = "";
        public int Filt50;
        public int Lock50 = 3;
        /* -1=旧固件未回传；0 Invert；1 Poly */
        public int ConcModel = -1;
    }

    /* H1|BIAS 零偏 d：寄存器 = ppm×100（有符号） */
    public sealed class t_HostBiasParm
    {
        public bool Ok;
        public string Error = "";
        public int Dx100;
        public double Dppm { get { return Dx100 / 100.0; } }
    }

    /* H1|FLOOR 显示门限：ppm×100；低于此值显示/峰值/报警/上报按 0 */
    public sealed class t_HostFloorParm
    {
        public bool Ok;
        public string Error = "";
        public int FloorX100 = 20;
        public double FloorPpm { get { return FloorX100 / 100.0; } }
    }

    /* H1|UC 标定采样 */
    public sealed class t_CalUc
    {
        public string Kind = "T";
        public int Seq;
        public double SetC;
        public double ActC;
        public int A;
        public int B;
        public bool MissA;
        public bool MissB;
        public double RawPpm;
        public double TmodC;
        public bool HasPtc;
        public int Ptc;
    }

    public sealed class t_CalRegRead
    {
        public ushort Addr;
        public ushort Val;
        public bool Miss;
    }

    /* H1|T0 基准校准温度：0074，℃×100，默认 2500=25℃ */
    public sealed class t_HostT0Parm
    {
        public bool Ok;
        public string Error = "";
        public int T0x100 = 2500;
        public double T0C { get { return T0x100 / 100.0; } }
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

    /* ASCII 帧收发；QuietLog 抑制轮询刷屏。 */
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
        public event Action<t_CalUc> CalSample;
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
                    Log("=== HostClient H1_V7 compatible ===");
                    Log("注意: 这里必须是 PC侧A39 的USB-TTL口，不是设备调试串口(msh)");
                    Log("快读 H1|RD|C | 全量 H1|RD|F | 主动上报 H1|UP|ON|<ms>");
                    Log("配置A39：MD0与MD1都接地，串口 9600。透传时 MD0接VCC、MD1接地，串口 115200。");
                    ok = true;
                }
                catch (UnauthorizedAccessException)
                {
                    Log("连接失败: " + portName + " 被占用。请关闭 Serial Port Utility/其它串口助手后再连");
                    DropFailedPort();
                }
                catch (Exception ex)
                {
                    Log("连接失败: " + ex.Message);
                    DropFailedPort();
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
                    switch (IsConnected ? 1 : 0)
                    {
                        case 1:
                            try
                            {
                                _port.Write("H1|UP|OFF\r\n");
                            }
                            catch
                            {
                            }
                            break;
                        default:
                            break;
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
                    Log("配置PC A39：模式脚都接地，串口必须是 9600");
                    if (_port.BaudRate != 9600)
                    {
                        Log("当前波特率是 " + _port.BaudRate.ToString(CultureInfo.InvariantCulture)
                            + "，配置口只认 9600。请断开后改成 9600 再配。");
                        return false;
                    }
                    int okCnt = 0;
                    int addrOk = 0;
                    bool baudOk;
                    okCnt += WriteReg(0x07, new byte[] { 0x00, 0x01 }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x0E, new byte[] { 230 }) ? 1 : 0;
                    Thread.Sleep(50);
                    /* 与设备固件相同：0x04 写 115200，第三字节按固件固定为 0x01 */
                    baudOk = WriteRegRaw(new byte[] { 0x80, 0x04, 0x01, 0x00, 0x01, 0xC2, 0x00 });
                    Thread.Sleep(80);
                    addrOk += WriteReg(0x18, new byte[] { cfg.LocalGroup }) ? 1 : 0;
                    Thread.Sleep(50);
                    addrOk += WriteReg(0x19, new byte[] { cfg.LocalAddr }) ? 1 : 0;
                    Thread.Sleep(50);
                    addrOk += WriteReg(0x1A, new byte[] { cfg.TargetGroup }) ? 1 : 0;
                    Thread.Sleep(50);
                    addrOk += WriteReg(0x1B, new byte[] { cfg.TargetAddr }) ? 1 : 0;
                    Thread.Sleep(50);
                    int packed = (cfg.Channel << 5) | (cfg.Power << 3) | cfg.AirSpeed;
                    okCnt += WriteReg(0x06, new byte[] { (byte)((packed >> 8) & 0xFF), (byte)(packed & 0xFF) }) ? 1 : 0;
                    Thread.Sleep(50);
                    okCnt += WriteReg(0x20, new byte[] { 0x01 }) ? 1 : 0;
                    Thread.Sleep(400);
                    ok = baudOk && (addrOk == 4);
                    if (ok)
                    {
                        Log("A39配置OK 本地" + cfg.LocalGroup + "/" + cfg.LocalAddr
                            + " 目标" + cfg.TargetGroup + "/" + cfg.TargetAddr
                            + " 信道" + cfg.Channel.ToString(CultureInfo.InvariantCulture)
                            + " 空速码" + cfg.AirSpeed.ToString(CultureInfo.InvariantCulture)
                            + " 串口已写 115200");
                        Log("透传接线：MD0接VCC(高)，MD1接地(低)。AUX空闲后再断线，改 115200 重连。");
                        Log("A39-T400 30dBm 发射电流大，模块 VCC 请用 5V 且地线够粗，勿只靠 USB-TTL 的 3.3V。");
                    }
                    else
                    {
                        Log("A39配置失败 波特率"
                            + (baudOk ? "OK" : "无应答")
                            + " 地址 " + addrOk.ToString(CultureInfo.InvariantCulture) + "/4"
                            + " 其它 " + okCnt.ToString(CultureInfo.InvariantCulture)
                            + "。确认两个模式脚接地，串口是 9600。");
                    }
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
                    if (!IsConnected)
                    {
                        return map;
                    }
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

        /* Full snap for IR extras; fast read overlays raw/conc/peak/temp/bat/warn. */
        private static readonly string[] FastOverlayIds = { "raw", "conc", "peak", "temp", "bat", "warn" };

        public Dictionary<string, double> PollChannelsMerged(IEnumerable<t_HostChannel> channels)
        {
            Dictionary<string, double> map;
            Dictionary<string, double> fast;
            map = PollChannels(channels, false);
            /* Quiet auto-poll often drops full read; retry once so ir1t (snap v10) is present. */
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
            foreach (string id in FastOverlayIds)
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
            int take = 0;
            List<Dictionary<string, double>> batch = new List<Dictionary<string, double>>();
            List<t_CalUc> cal = new List<t_CalUc>();
            lock (_lock)
            {
                try
                {
                    switch (IsConnected ? 1 : 0)
                    {
                        case 0:
                            break;
                        default:
                            take = 0;
                            while ((_port.BytesToRead > 0) && (take < 8))
                            {
                                string resp = ReadFrameUnlocked(80);
                                string[] lines;
                                int li;
                                if (string.IsNullOrEmpty(resp))
                                {
                                    break;
                                }
                                lines = resp.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                for (li = 0; li < lines.Length; li++)
                                {
                                    if (lines[li].IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        cal.Add(ParseCalUc(lines[li]));
                                        MarkOk();
                                        n++;
                                    }
                                    else if (lines[li].IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        batch.Add(ParseFastLike(lines[li], "H1|UP|"));
                                        MarkOk();
                                        n++;
                                    }
                                }
                                take++;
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
            Action<t_CalUc> hc = CalSample;
            int i;
            for (i = 0; i < cal.Count; i++)
            {
                switch (hc != null ? 1 : 0)
                {
                    case 1:
                        hc(cal[i]);
                        break;
                    default:
                        break;
                }
            }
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
                string resp = ReadAckUnlocked(_timeoutMs);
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

        /* 单键 SET|WARN|…；打包 SET|FLT|LIN|CAL|OTH 用 CmdSetPack。 */
        public bool CmdSet(string name, int arg)
        {
            bool ok = false;
            lock (_lock) { ok = SendSetBodyUnlocked(name + "|" + arg.ToString(CultureInfo.InvariantCulture)); }
            return ok;
        }

        public bool CmdSetPack(string name, int[] args)
        {
            bool ok = false;
            StringBuilder sb = new StringBuilder();
            int i;
            sb.Append(name ?? "");
            switch (args != null ? 1 : 0)
            {
                case 1:
                    for (i = 0; i < args.Length; i++)
                    {
                        sb.Append('|');
                        sb.Append(args[i].ToString(CultureInfo.InvariantCulture));
                    }
                    break;
                default:
                    break;
            }
            lock (_lock)
            {
                ok = SendSetBodyUnlocked(sb.ToString());
                switch (ok ? 1 : 0)
                {
                    case 0:
                        ok = ConfirmPackUnlocked(name, args);
                        break;
                    default:
                        break;
                }
            }
            return ok;
        }

        /* 写探头零偏 d：dX100 = ppm×100（有符号） */
        public bool CmdSetBias(int dX100)
        {
            bool ok = false;
            if ((dX100 < short.MinValue) || (dX100 > short.MaxValue))
            {
                Log("BIAS参数非法 d=" + dX100);
                return false;
            }
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = SendSetBodyUnlocked("BIAS|" + dX100.ToString(CultureInfo.InvariantCulture));
            }
            return ok;
        }

        /* 写显示门限：floorX100 = ppm×100，默认 20=0.2ppm */
        public bool CmdSetFloor(int floorX100)
        {
            bool ok = false;
            if ((floorX100 < 0) || (floorX100 > 10000))
            {
                Log("FLOOR参数非法 x100=" + floorX100);
                return false;
            }
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = SendSetBodyUnlocked("FLOOR|" + floorX100.ToString(CultureInfo.InvariantCulture));
            }
            return ok;
        }

        /* 写基准温度 T0：t0X100 = ℃×100，默认 2500=25℃ */
        public bool CmdSetT0(int t0X100)
        {
            bool ok = false;
            if ((t0X100 < -4000) || (t0X100 > 12000))
            {
                Log("T0参数非法 x100=" + t0X100);
                return false;
            }
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = SendSetBodyUnlocked("T0|" + t0X100.ToString(CultureInfo.InvariantCulture));
            }
            return ok;
        }

        /* 标定采样：kind = T / A / C，周期毫秒 */
        public bool CmdCal(string kind, int periodMs)
        {
            bool ok = false;
            string k;
            k = (kind ?? "").Trim().ToUpperInvariant();
            if ((k != "T") && (k != "A") && (k != "C"))
            {
                Log("CAL类型非法 " + kind);
                return false;
            }
            if (periodMs < 500)
            {
                periodMs = 1000;
            }
            if (periodMs > 2000)
            {
                periodMs = 2000;
            }
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = SendCalUnlocked(k, periodMs);
            }
            return ok;
        }

        public bool CmdCalOff()
        {
            bool ok = false;
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = SendCalOffUnlocked();
            }
            return ok;
        }

        public bool CmdSetTecSw(bool on)
        {
            bool ok = false;
            string body;
            body = on ? "TEC|ON" : "TEC|OFF";
            lock (_lock)
            {
                int tryN;
                if (!IsConnected) { return false; }
                tryN = 0;
                while ((tryN < 3) && !ok)
                {
                    ok = SendSetBodyUnlocked(body);
                    tryN++;
                }
            }
            return ok;
        }

        /* 机内 TEC 设温，x10 = ℃×10，0..600 */
        public bool CmdSetTecX10(int x10)
        {
            bool ok = false;
            if ((x10 < 0) || (x10 > 600))
            {
                Log("TEC温度非法 x10=" + x10);
                return false;
            }
            lock (_lock)
            {
                int tryN;
                if (!IsConnected) { return false; }
                tryN = 0;
                while ((tryN < 3) && !ok)
                {
                    ok = SendSetBodyUnlocked("TEC|" + x10.ToString(CultureInfo.InvariantCulture));
                    tryN++;
                    if (!ok && (tryN < 3))
                    {
                        Log("设温未确认，重试 " + tryN.ToString(CultureInfo.InvariantCulture));
                    }
                }
            }
            return ok;
        }

        public bool CmdSetAir(int index)
        {
            bool ok = false;
            if ((index < 0) || (index > 3))
            {
                return false;
            }
            lock (_lock)
            {
                int tryN;
                if (!IsConnected) { return false; }
                tryN = 0;
                while ((tryN < 2) && !ok)
                {
                    ok = SendSetBodyUnlocked("AIR|" + index.ToString(CultureInfo.InvariantCulture));
                    tryN++;
                }
            }
            return ok;
        }

        public bool WriteCalRegs(IList<KeyValuePair<ushort, ushort>> regs)
        {
            bool ok = false;
            int i;
            int n;
            List<KeyValuePair<ushort, ushort>> pack;
            if ((regs == null) || (regs.Count == 0))
            {
                return false;
            }
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = true;
                i = 0;
                while ((i < regs.Count) && ok)
                {
                    pack = new List<KeyValuePair<ushort, ushort>>();
                    pack.Add(regs[i]);
                    i++;
                    while ((i < regs.Count) && (pack.Count < 4)
                        && (regs[i].Key == (ushort)(pack[pack.Count - 1].Key + 1)))
                    {
                        pack.Add(regs[i]);
                        i++;
                    }
                    n = pack.Count;
                    ok = SendRgWriteUnlocked(pack);
                    if (!ok)
                    {
                        Log("写标定寄存器未确认，重试本包 " + n.ToString(CultureInfo.InvariantCulture) + " 个");
                        ok = SendRgWriteUnlocked(pack);
                    }
                    if (!ok)
                    {
                        Log("写标定寄存器失败，本包 " + n.ToString(CultureInfo.InvariantCulture) + " 个未确认");
                    }
                }
            }
            return ok;
        }

        public List<t_CalRegRead> ReadCalAll()
        {
            List<t_CalRegRead> rows;
            rows = new List<t_CalRegRead>();
            lock (_lock)
            {
                if (!IsConnected) { return rows; }
                rows = ReadCalAllUnlocked();
            }
            return rows;
        }

        private bool SendCalUnlocked(string kind, int periodMs)
        {
            bool ok = false;
            string frame;
            string resp;
            try
            {
                frame = "H1|UP|CAL|" + kind + "|" + periodMs.ToString(CultureInfo.InvariantCulture) + "\r\n";
                ClearRx();
                _port.Write(frame);
                Log("[Tx] " + frame.Trim());
                resp = ReadAckUnlocked(_timeoutMs);
                LogRx(resp);
                VerifyCrcInFrame(resp);
                ok = (resp.IndexOf("H1|ACK|CAL|" + kind + "|", StringComparison.OrdinalIgnoreCase) >= 0)
                    && (resp.IndexOf("|ERR|", StringComparison.OrdinalIgnoreCase) < 0);
            }
            catch (Exception ex)
            {
                Log("CAL配置失败: " + ex.Message);
            }
            return ok;
        }

        private bool SendCalOffUnlocked()
        {
            bool ok = false;
            string frame;
            string resp;
            try
            {
                frame = "H1|UP|CAL|OFF\r\n";
                ClearRx();
                _port.Write(frame);
                Log("[Tx] " + frame.Trim());
                resp = ReadAckUnlocked(_timeoutMs);
                LogRx(resp);
                VerifyCrcInFrame(resp);
                ok = (resp.IndexOf("H1|ACK|CAL|OFF|", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch (Exception ex)
            {
                Log("CAL关闭失败: " + ex.Message);
            }
            return ok;
        }

        private bool SendRgWriteUnlocked(List<KeyValuePair<ushort, ushort>> pack)
        {
            bool ok = false;
            StringBuilder body;
            string frame;
            string resp;
            int i;
            body = new StringBuilder();
            body.Append("RG|");
            body.Append(pack.Count.ToString(CultureInfo.InvariantCulture));
            body.Append('|');
            for (i = 0; i < pack.Count; i++)
            {
                body.Append(pack[i].Key.ToString("X4", CultureInfo.InvariantCulture));
                body.Append(',');
                body.Append(((int)pack[i].Value).ToString(CultureInfo.InvariantCulture));
                body.Append('|');
            }
            try
            {
                frame = "H1|SET|" + body.ToString() + "\r\n";
                ClearRx();
                _port.Write(frame);
                Log("[Tx] " + frame.Trim());
                Thread.Sleep(80);
                resp = ReadAckUnlocked(20000);
                LogRx(resp);
                if (string.IsNullOrEmpty(resp))
                {
                    MarkFail("写寄存器无应答");
                }
                else
                {
                    VerifyCrcInFrame(resp);
                    ok = (resp.IndexOf("H1|ACK|RG|" + pack.Count.ToString(CultureInfo.InvariantCulture) + "|", StringComparison.OrdinalIgnoreCase) >= 0)
                        && (resp.IndexOf("|ERR|", StringComparison.OrdinalIgnoreCase) < 0);
                    if (!ok)
                    {
                        MarkFail(resp);
                    }
                }
            }
            catch (Exception ex)
            {
                MarkFail(ex.Message);
                Log("RG写失败: " + ex.Message);
            }
            return ok;
        }

        private List<t_CalRegRead> ReadCalAllUnlocked()
        {
            List<t_CalRegRead> rows;
            string frame;
            rows = new List<t_CalRegRead>();
            frame = "H1|RG|ALL\r\n";
            SendCalOffUnlocked();
            Thread.Sleep(250);
            rows = ReadRgAllOnce(frame);
            if (CountRgMiss(rows) > 0)
            {
                Thread.Sleep(200);
                MergeRgPrefer(rows, ReadRgAllOnce(frame));
            }
            Log("RG|ALL 解析 " + rows.Count.ToString(CultureInfo.InvariantCulture)
                + " 个，仍缺测 " + CountRgMiss(rows).ToString(CultureInfo.InvariantCulture));
            return rows;
        }

        private List<t_CalRegRead> ReadRgAllOnce(string frame)
        {
            List<t_CalRegRead> rows;
            StringBuilder acc;
            string resp;
            string one;
            string pay;
            DateTime deadline;
            int done;
            int endMiss;
            rows = new List<t_CalRegRead>();
            acc = new StringBuilder();
            ClearRx();
            _port.Write(frame);
            Log("[Tx] " + frame.Trim());
            deadline = DateTime.UtcNow.AddMilliseconds(45000);
            done = 0;
            endMiss = -1;
            while ((done == 0) && (DateTime.UtcNow < deadline))
            {
                resp = ReadFrameUnlocked((int)Math.Max(1, (deadline - DateTime.UtcNow).TotalMilliseconds));
                if (string.IsNullOrEmpty(resp))
                {
                    continue;
                }
                acc.Append(resp);
                while (done == 0)
                {
                    one = TakeOneHostFrame(acc);
                    if (one == null)
                    {
                        break;
                    }
                    pay = StxPay(one);
                    if (pay.IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        OfferUc(pay);
                    }
                    if (pay.IndexOf("H1|OK|RG|END|", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        LogRx(pay);
                        endMiss = TakeRgEndMiss(pay);
                        done = 1;
                        break;
                    }
                    if (pay.IndexOf("H1|OK|RG|", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        LogRx(pay);
                        TakeRgPairs(pay, rows);
                    }
                }
            }
            if (endMiss > 0)
            {
                Log("RG|ALL 设备报缺测 " + endMiss.ToString(CultureInfo.InvariantCulture));
            }
            return rows;
        }

        private static int CountRgMiss(List<t_CalRegRead> rows)
        {
            int i;
            int n;
            n = 0;
            if (rows == null)
            {
                return 0;
            }
            for (i = 0; i < rows.Count; i++)
            {
                if ((rows[i] != null) && rows[i].Miss)
                {
                    n++;
                }
            }
            return n;
        }

        private static void MergeRgPrefer(List<t_CalRegRead> dst, List<t_CalRegRead> src)
        {
            int i;
            int j;
            t_CalRegRead hit;
            if ((dst == null) || (src == null))
            {
                return;
            }
            for (i = 0; i < src.Count; i++)
            {
                if (src[i] == null)
                {
                    continue;
                }
                hit = null;
                for (j = 0; j < dst.Count; j++)
                {
                    if ((dst[j] != null) && (dst[j].Addr == src[i].Addr))
                    {
                        hit = dst[j];
                        break;
                    }
                }
                if (hit == null)
                {
                    dst.Add(src[i]);
                }
                else if (!src[i].Miss)
                {
                    hit.Val = src[i].Val;
                    hit.Miss = false;
                }
            }
        }

        /* ReadFrameUnlocked 在第一个 ETX 就返回，尾部可能还粘着下一包的开头。只取出完整包，剩下的留给下一次。 */
        private static string TakeOneHostFrame(StringBuilder acc)
        {
            string all;
            int etx;
            int nl;
            int cut;
            string one;
            if ((acc == null) || (acc.Length == 0))
            {
                return null;
            }
            all = acc.ToString();
            etx = all.IndexOf("ETX", StringComparison.OrdinalIgnoreCase);
            nl = all.IndexOf('\n');
            cut = -1;
            if (etx >= 0)
            {
                cut = etx + 3;
            }
            if ((nl >= 0) && ((cut < 0) || (nl + 1 < cut)))
            {
                cut = nl + 1;
            }
            if (cut < 0)
            {
                return null;
            }
            one = all.Substring(0, cut);
            acc.Remove(0, cut);
            return one.Trim();
        }

        private static int TakeRgEndMiss(string resp)
        {
            string body;
            string[] parts;
            int miss;
            body = ExtractH1Body(resp, "H1|OK|RG|END|");
            parts = body.Split('|');
            miss = -1;
            /* H1|OK|RG|END|sum|miss|crc */
            if ((parts.Length >= 6) && int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out miss))
            {
                return miss;
            }
            return -1;
        }

        private static void TakeRgPairs(string resp, List<t_CalRegRead> rows)
        {
            string body;
            string[] parts;
            int i;
            int n;
            string[] pair;
            t_CalRegRead row;
            ushort addr;
            ushort val;
            body = ExtractH1Body(resp, "H1|OK|RG|");
            parts = body.Split('|');
            if (parts.Length < 4)
            {
                return;
            }
            if (!int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            {
                return;
            }
            for (i = 0; (i < n) && ((4 + i) < parts.Length); i++)
            {
                pair = parts[4 + i].Split(',');
                if (pair.Length < 2)
                {
                    continue;
                }
                if (!ushort.TryParse(pair[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out addr))
                {
                    continue;
                }
                row = new t_CalRegRead();
                row.Addr = addr;
                if (pair[1].Equals("MISS", StringComparison.OrdinalIgnoreCase))
                {
                    row.Miss = true;
                    row.Val = 0;
                }
                else if (ushort.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
                {
                    row.Val = val;
                }
                rows.Add(row);
            }
        }

        private static t_CalUc ParseCalUc(string resp)
        {
            string body;
            string[] parts;
            t_CalUc s;
            int a;
            int b;
            int raw;
            int setx;
            int actx;
            int tmod;
            body = ExtractH1Body(resp, "H1|UC|");
            VerifyBodyCrc(body);
            parts = body.Split('|');
            if (parts.Length < 10)
            {
                throw new InvalidOperationException("UC字段不足");
            }
            s = new t_CalUc();
            s.Kind = parts[2];
            int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Seq);
            int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out setx);
            int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out actx);
            int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out a);
            int.TryParse(parts[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
            int.TryParse(parts[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out raw);
            int.TryParse(parts[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out tmod);
            s.SetC = setx / 10.0;
            s.ActC = actx / 10.0;
            s.A = a;
            s.B = b;
            s.MissA = (a < 0);
            s.MissB = (b < 0);
            s.RawPpm = raw / 100.0;
            s.TmodC = tmod / 100.0;
            s.HasPtc = false;
            s.Ptc = -1;
            if (parts.Length >= 12)
            {
                int ptc;
                if (int.TryParse(parts[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out ptc))
                {
                    s.HasPtc = true;
                    s.Ptc = ptc;
                }
            }
            return s;
        }

        public bool CmdSetProbeParm(int filtMode, int lockin)
        {
            return CmdSetProbeParm(filtMode, lockin, -1);
        }

        /* concModel：0～3 写 006A；-1 表示不改模型（兼容旧固件两参数） */
        public bool CmdSetProbeParm(int filtMode, int lockin, int concModel)
        {
            bool ok = false;
            string body;
            if (((filtMode != 0) && (filtMode != 1))
                || (lockin < 1) || (lockin > ushort.MaxValue))
            {
                Log("PRB参数非法 filt=" + filtMode + " lock=" + lockin);
                return false;
            }
            if ((concModel != -1) && ((concModel < 0) || (concModel > 3)))
            {
                Log("PRB参数非法 model=" + concModel);
                return false;
            }
            body = "PRB|" + filtMode.ToString(CultureInfo.InvariantCulture)
                + "|" + lockin.ToString(CultureInfo.InvariantCulture);
            if (concModel >= 0)
            {
                body += "|" + concModel.ToString(CultureInfo.InvariantCulture);
            }
            lock (_lock)
            {
                if (!IsConnected) { return false; }
                ok = SendSetBodyUnlocked(body);
            }
            return ok;
        }

        private bool SendSetBodyUnlocked(string body)
        {
            bool ok = false;
            string frame;
            string resp;
            string ack;
            int cut;
            ack = "";
            cut = 0;
            switch (string.IsNullOrWhiteSpace(body) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    try
                    {
                        cut = body.IndexOf('|');
                        ack = (cut > 0) ? body.Substring(0, cut) : body;
                        frame = "H1|SET|" + body + "\r\n";
                        ClearRx();
                        _port.Write(frame);
                        Log("[Tx] " + frame.Trim());
                        LogRaw(ToHex(frame.Trim()));
                        switch (frame.Length > 64 ? 1 : 0)
                        {
                            case 1:
                                Thread.Sleep(120);
                                break;
                            default:
                                Thread.Sleep(30);
                                break;
                        }
                        resp = ReadAckUnlocked(_timeoutMs);
                        LogRx(resp);
                        LogRaw(ToHex(resp));
                        VerifyCrcInFrame(resp);
                        ok = resp.IndexOf("H1|ACK|" + ack + "|", StringComparison.OrdinalIgnoreCase) >= 0
                             && resp.IndexOf("|ERR|", StringComparison.OrdinalIgnoreCase) < 0;
                    }
                    catch (Exception ex)
                    {
                        Log("SET失败: " + ex.Message);
                    }
                    break;
            }
            return ok;
        }

        private bool ConfirmPackUnlocked(string name, int[] args)
        {
            bool ok = false;
            t_HostParm p;
            string nm;
            nm = name ?? "";
            p = ReadParmUnlocked();
            switch ((p.Ok) && (args != null) ? 1 : 0)
            {
                case 1:
                    switch (nm)
                    {
                        case "CAL":
                            ok = SameCal(p, args);
                            break;
                        case "PT":
                            ok = SamePt(p, args);
                            break;
                        case "LIN":
                            ok = SameLin(p, args);
                            break;
                        case "FLT":
                            ok = SameFlt(p, args);
                            break;
                        case "OTH":
                            ok = SameOth(p, args);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (ok ? 1 : 0)
            {
                case 1:
                    Log("未收到ACK，PR已确认 " + nm);
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static int NearMilli(double v, int m)
        {
            int n;
            int d;
            n = (int)Math.Round(v * 1000.0);
            d = n - m;
            switch (d < 0 ? 1 : 0)
            {
                case 1:
                    d = -d;
                    break;
                default:
                    break;
            }
            return (d <= 2) ? 1 : 0;
        }

        private static int NearInt(int v, int m)
        {
            int d;
            d = v - m;
            switch (d < 0 ? 1 : 0)
            {
                case 1:
                    d = -d;
                    break;
                default:
                    break;
            }
            return (d <= 1) ? 1 : 0;
        }

        private static bool SamePt(t_HostParm p, int[] a)
        {
            bool ok = false;
            int i;
            i = 0;
            switch ((a.Length >= 3) && (p.Std != null) && (p.Real != null) ? 1 : 0)
            {
                case 1:
                    i = a[0];
                    switch ((i >= 0) && (i <= 6)
                            && (NearMilli(p.Std[i], a[1]) == 1)
                            && (NearMilli(p.Real[i], a[2]) == 1) ? 1 : 0)
                    {
                        case 1:
                            ok = true;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool SameCal(t_HostParm p, int[] a)
        {
            bool ok = false;
            int i;
            int hit;
            hit = 0;
            switch ((a.Length >= 18) && (p.Std != null) && (p.Real != null) ? 1 : 0)
            {
                case 1:
                    hit = 1;
                    for (i = 0; i < 7; i++)
                    {
                        switch ((NearMilli(p.Std[i], a[i]) * NearMilli(p.Real[i], a[7 + i])) == 1 ? 1 : 0)
                        {
                            case 0:
                                hit = 0;
                                break;
                            default:
                                break;
                        }
                    }
                    switch ((hit == 1)
                            && (NearMilli(p.X0, a[14]) == 1)
                            && (NearMilli(p.Y0, a[15]) == 1)
                            && (NearMilli(p.X1, a[16]) == 1)
                            && (NearMilli(p.Y1, a[17]) == 1) ? 1 : 0)
                    {
                        case 1:
                            ok = true;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool SameLin(t_HostParm p, int[] a)
        {
            bool ok = false;
            switch ((a.Length >= 4)
                    && (NearMilli(p.X0, a[0]) == 1)
                    && (NearMilli(p.Y0, a[1]) == 1)
                    && (NearMilli(p.X1, a[2]) == 1)
                    && (NearMilli(p.Y1, a[3]) == 1) ? 1 : 0)
            {
                case 1:
                    ok = true;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool SameFlt(t_HostParm p, int[] a)
        {
            bool ok = false;
            switch ((a.Length >= 6)
                    && (NearInt((int)Math.Round(p.Alpha * 100.0), a[0]) == 1)
                    && (NearInt(p.Win, a[1]) == 1)
                    && (NearMilli(p.Kq, a[2]) == 1)
                    && (NearMilli(p.Kr, a[3]) == 1)
                    && (NearInt((int)Math.Round(p.Thr * 10.0), a[4]) == 1)
                    && (NearInt(p.Stabn, a[5]) == 1) ? 1 : 0)
            {
                case 1:
                    ok = true;
                    break;
                default:
                    break;
            }
            return ok;
        }

        private static bool SameOth(t_HostParm p, int[] a)
        {
            bool ok = false;
            switch ((a.Length >= 7)
                    && (NearMilli(p.Tco, a[0]) == 1)
                    && (NearInt(p.Gas50, a[1]) == 1)
                    && (NearInt(p.Gas1000, a[2]) == 1)
                    && (NearInt(p.Pwm, a[3]) == 1)
                    && (NearInt((int)Math.Round(p.Sett * 10.0), a[4]) == 1)
                    && (NearInt((int)Math.Round(p.TecO * 100.0), a[5]) == 1)
                    && (NearInt((int)Math.Round(p.TecU * 100.0), a[6]) == 1) ? 1 : 0)
            {
                case 1:
                    ok = true;
                    break;
                default:
                    break;
            }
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
                    string resp = ReadExpectedFrameUnlocked("H1|OK|ST|", _timeoutMs);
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

        public t_HostParm ReadParm()
        {
            t_HostParm p = new t_HostParm();
            lock (_lock) { p = ReadParmUnlocked(); }
            return p;
        }

        private t_HostParm ReadParmUnlocked()
        {
            t_HostParm p = new t_HostParm();
            string resp;
            try
            {
                switch (IsConnected ? 1 : 0)
                {
                    case 0:
                        break;
                    default:
                        ClearRx();
                        _port.Write("H1|PR\r\n");
                        Log("[Tx] H1|PR");
                        LogRaw(ToHex("H1|PR"));
                        resp = ReadFrameUnlocked(_timeoutMs);
                        LogRx(resp);
                        LogRaw(ToHex(resp));
                        VerifyCrcInFrame(resp);
                        p = ParseParm(resp);
                        switch (p.Ok ? 1 : 0)
                        {
                            case 1:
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
                Log("PR读取失败: " + ex.Message);
            }
            return p;
        }

        public t_HostProbeParm ReadProbeParm()
        {
            t_HostProbeParm p;
            lock (_lock) { p = ReadProbeParmUnlocked(); }
            return p;
        }

        private t_HostProbeParm ReadProbeParmUnlocked()
        {
            t_HostProbeParm p = new t_HostProbeParm();
            try
            {
                if (!IsConnected) { return p; }
                ClearRx();
                _port.Write("H1|PRB\r\n");
                Log("[Tx] H1|PRB");
                LogRaw(ToHex("H1|PRB"));
                string resp = ReadFrameUnlocked(_timeoutMs);
                LogRx(resp);
                LogRaw(ToHex(resp));
                VerifyCrcInFrame(resp);
                p = ParseProbeParm(resp);
                if (p.Ok) { MarkOk(); }
            }
            catch (Exception ex)
            {
                p.Error = ex.Message;
                MarkFail(ex.Message);
                Log("PRB读取失败: " + ex.Message);
            }
            return p;
        }

        public t_HostBiasParm ReadBias()
        {
            t_HostBiasParm p;
            lock (_lock) { p = ReadBiasUnlocked(); }
            return p;
        }

        private t_HostBiasParm ReadBiasUnlocked()
        {
            t_HostBiasParm p = new t_HostBiasParm();
            try
            {
                if (!IsConnected) { return p; }
                ClearRx();
                _port.Write("H1|BIAS\r\n");
                Log("[Tx] H1|BIAS");
                LogRaw(ToHex("H1|BIAS"));
                string resp = ReadFrameUnlocked(_timeoutMs);
                LogRx(resp);
                LogRaw(ToHex(resp));
                VerifyCrcInFrame(resp);
                p = ParseBias(resp);
                if (p.Ok) { MarkOk(); }
            }
            catch (Exception ex)
            {
                p.Error = ex.Message;
                MarkFail(ex.Message);
                Log("BIAS读取失败: " + ex.Message);
            }
            return p;
        }

        public t_HostFloorParm ReadFloor()
        {
            t_HostFloorParm p;
            lock (_lock) { p = ReadFloorUnlocked(); }
            return p;
        }

        private t_HostFloorParm ReadFloorUnlocked()
        {
            t_HostFloorParm p = new t_HostFloorParm();
            try
            {
                if (!IsConnected) { return p; }
                ClearRx();
                _port.Write("H1|FLOOR\r\n");
                Log("[Tx] H1|FLOOR");
                LogRaw(ToHex("H1|FLOOR"));
                string resp = ReadFrameUnlocked(_timeoutMs);
                LogRx(resp);
                LogRaw(ToHex(resp));
                VerifyCrcInFrame(resp);
                p = ParseFloor(resp);
                if (p.Ok) { MarkOk(); }
            }
            catch (Exception ex)
            {
                p.Error = ex.Message;
                MarkFail(ex.Message);
                Log("FLOOR读取失败: " + ex.Message);
            }
            return p;
        }

        public t_HostT0Parm ReadT0()
        {
            t_HostT0Parm p;
            lock (_lock) { p = ReadT0Unlocked(); }
            return p;
        }

        private t_HostT0Parm ReadT0Unlocked()
        {
            t_HostT0Parm p = new t_HostT0Parm();
            try
            {
                if (!IsConnected) { return p; }
                ClearRx();
                _port.Write("H1|T0\r\n");
                Log("[Tx] H1|T0");
                LogRaw(ToHex("H1|T0"));
                string resp = ReadFrameUnlocked(_timeoutMs);
                LogRx(resp);
                LogRaw(ToHex(resp));
                VerifyCrcInFrame(resp);
                p = ParseT0(resp);
                if (p.Ok) { MarkOk(); }
            }
            catch (Exception ex)
            {
                p.Error = ex.Message;
                MarkFail(ex.Message);
                Log("T0读取失败: " + ex.Message);
            }
            return p;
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
            if (parts.Length > 10)
            {
                st.WarnVal = ParseInt(parts[10], 0);
            }
            if (parts.Length > 11)
            {
                st.Alpha = ParseInt(parts[11], 0);
            }
            if (parts.Length > 12)
            {
                st.Win = ParseInt(parts[12], 7);
            }
            return st;
        }

        private static t_HostParm ParseParm(string resp)
        {
            t_HostParm p = new t_HostParm();
            int idx;
            int i;
            string body;
            string[] parts;
            idx = (resp != null) ? resp.IndexOf("H1|OK|PR|", StringComparison.OrdinalIgnoreCase) : -1;
            switch ((idx >= 0) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    body = resp.Substring(idx + "H1|OK|PR|".Length);
                    parts = body.Split('|');
                    switch (parts.Length >= 18 ? 1 : 0)
                    {
                        case 0:
                            break;
                        default:
                            p.Ok = true;
                            p.Alpha = ParseInt(parts[0], 70) / 100.0;
                            p.Win = ParseInt(parts[1], 7);
                            p.Kq = ParseInt(parts[2], 10) / 1000.0;
                            p.Kr = ParseInt(parts[3], 20) / 1000.0;
                            p.Thr = ParseInt(parts[4], 5) / 10.0;
                            p.Stabn = ParseInt(parts[5], 3);
                            p.Tco = ParseInt(parts[6], 0) / 1000.0;
                            p.Gas50 = ParseInt(parts[7], 50);
                            p.Gas1000 = ParseInt(parts[8], 1000);
                            p.Pwm = ParseInt(parts[9], 0);
                            p.Sett = ParseInt(parts[10], 400) / 10.0;
                            p.X0 = ParseInt(parts[11], 0) / 1000.0;
                            p.Y0 = ParseInt(parts[12], 0) / 1000.0;
                            p.X1 = ParseInt(parts[13], 0) / 1000.0;
                            p.Y1 = ParseInt(parts[14], 0) / 1000.0;
                            p.LinEn = ParseInt(parts[15], 0);
                            p.TecO = ParseInt(parts[16], 100) / 100.0;
                            p.TecU = ParseInt(parts[17], 100) / 100.0;
                            switch (parts.Length >= 32 ? 1 : 0)
                            {
                                case 1:
                                    for (i = 0; i < 7; i++)
                                    {
                                        p.Std[i] = ParseInt(parts[18 + i], 0) / 1000.0;
                                        p.Real[i] = ParseInt(parts[25 + i], 0) / 1000.0;
                                    }
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                    break;
            }
            return p;
        }

        private static t_HostProbeParm ParseProbeParm(string resp)
        {
            t_HostProbeParm p = new t_HostProbeParm();
            const string marker = "H1|OK|PRB|";
            int idx = (resp != null) ? resp.IndexOf(marker, StringComparison.OrdinalIgnoreCase) : -1;
            if (idx < 0) { return p; }
            string[] parts = resp.Substring(idx + marker.Length).Split('|');
            if ((parts.Length >= 2) && string.Equals(parts[0], "ERR", StringComparison.OrdinalIgnoreCase))
            {
                p.Error = parts[1].Trim();
                return p;
            }
            if (parts.Length < 3) { return p; }

            p.Filt50 = ParseInt(parts[0], -1);
            p.Lock50 = ParseInt(parts[1], -1);
            p.ConcModel = -1;
            if (parts.Length >= 4)
            {
                /* V8：filt|lock|model|crc */
                p.ConcModel = ParseInt(parts[2], -1);
            }
            p.Ok = (p.Filt50 >= 0) && (p.Filt50 <= 1)
                && (p.Lock50 >= 1) && (p.Lock50 <= ushort.MaxValue);
            if (p.Ok && (p.ConcModel >= 0) && (p.ConcModel > 3))
            {
                p.Ok = false;
                p.Error = "VERIFY";
            }
            return p;
        }

        private static t_HostBiasParm ParseBias(string resp)
        {
            t_HostBiasParm p = new t_HostBiasParm();
            const string marker = "H1|OK|BIAS|";
            int idx = (resp != null) ? resp.IndexOf(marker, StringComparison.OrdinalIgnoreCase) : -1;
            if (idx < 0) { return p; }
            string[] parts = resp.Substring(idx + marker.Length).Split('|');
            if ((parts.Length >= 2) && string.Equals(parts[0], "ERR", StringComparison.OrdinalIgnoreCase))
            {
                p.Error = parts[1].Trim();
                return p;
            }
            if (parts.Length < 1) { return p; }
            p.Dx100 = ParseInt(parts[0], int.MinValue);
            p.Ok = (p.Dx100 != int.MinValue)
                && (p.Dx100 >= short.MinValue) && (p.Dx100 <= short.MaxValue);
            if (!p.Ok) { p.Error = "VERIFY"; }
            return p;
        }

        private static t_HostFloorParm ParseFloor(string resp)
        {
            t_HostFloorParm p = new t_HostFloorParm();
            const string marker = "H1|OK|FLOOR|";
            int idx = (resp != null) ? resp.IndexOf(marker, StringComparison.OrdinalIgnoreCase) : -1;
            if (idx < 0) { return p; }
            string[] parts = resp.Substring(idx + marker.Length).Split('|');
            if ((parts.Length >= 2) && string.Equals(parts[0], "ERR", StringComparison.OrdinalIgnoreCase))
            {
                p.Error = parts[1].Trim();
                return p;
            }
            if (parts.Length < 1) { return p; }
            p.FloorX100 = ParseInt(parts[0], -1);
            p.Ok = (p.FloorX100 >= 0) && (p.FloorX100 <= 10000);
            if (!p.Ok) { p.Error = "VERIFY"; }
            return p;
        }

        private static t_HostT0Parm ParseT0(string resp)
        {
            t_HostT0Parm p = new t_HostT0Parm();
            const string marker = "H1|OK|T0|";
            int idx = (resp != null) ? resp.IndexOf(marker, StringComparison.OrdinalIgnoreCase) : -1;
            if (idx < 0) { return p; }
            string[] parts = resp.Substring(idx + marker.Length).Split('|');
            if ((parts.Length >= 2) && string.Equals(parts[0], "ERR", StringComparison.OrdinalIgnoreCase))
            {
                p.Error = parts[1].Trim();
                return p;
            }
            if (parts.Length < 1) { return p; }
            p.T0x100 = ParseInt(parts[0], int.MinValue);
            p.Ok = (p.T0x100 != int.MinValue)
                && (p.T0x100 >= -4000) && (p.T0x100 <= 12000);
            if (!p.Ok) { p.Error = "VERIFY"; }
            return p;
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
            if ((_port == null) || !_port.IsOpen)
            {
                throw new InvalidOperationException("串口未连接");
            }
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
                    string resp = ReadExpectedFrameUnlocked(fast ? "H1|OK|C|" : "H1|OK|F|", waitMs);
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
            else if (resp.IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                body = ExtractH1Body(resp, "H1|UC|");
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
            int nfast = DeviceHostRegMap.FastCount;
            int[] vals;
            if (parts.Length >= 13)
            {
                nfast = DeviceHostRegMap.FastCount + 2;
            }
            vals = new int[nfast];
            for (int i = 0; i < nfast; i++)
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
            int nfast = DeviceHostRegMap.FastCount;
            int[] vals;
            if (parts.Length >= 12)
            {
                nfast = DeviceHostRegMap.FastCount + 2;
            }
            vals = new int[nfast];
            for (int i = 0; i < nfast; i++)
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
            Log("[A39] " + BitHex(pkt));
            Thread.Sleep(120);
            string resp = _port.ReadExisting();
            if (!string.IsNullOrEmpty(resp))
            {
                Log("[A39应答] " + BitHex(Encoding.ASCII.GetBytes(resp)));
            }
            return !string.IsNullOrEmpty(resp);
        }

        private bool WriteRegRaw(byte[] pkt)
        {
            if ((pkt == null) || (pkt.Length < 4))
            {
                return false;
            }
            ClearRx();
            _port.Write(pkt, 0, pkt.Length);
            Log("[A39] " + BitHex(pkt));
            Thread.Sleep(160);
            string resp = _port.ReadExisting();
            if (!string.IsNullOrEmpty(resp))
            {
                Log("[A39应答] " + BitHex(Encoding.ASCII.GetBytes(resp)));
            }
            return !string.IsNullOrEmpty(resp);
        }

        private static string BitHex(byte[] buf)
        {
            StringBuilder sb;
            int i;
            sb = new StringBuilder();
            if (buf == null)
            {
                return "";
            }
            for (i = 0; i < buf.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(' ');
                }
                sb.Append(buf[i].ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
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
                         || all.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0
                         || all.IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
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

        /* H1 active reports can arrive between a request and its response.
         * Do not parse an UP frame as the response to ST/C/F, otherwise the
         * caller reports a false protocol error and the displayed raw jumps. */
        private string ReadExpectedFrameUnlocked(string expected, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            string frame;
            int remain;

            while (DateTime.UtcNow < deadline)
            {
                remain = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                if (remain < 1)
                {
                    break;
                }
                frame = ReadFrameUnlocked(remain);
                if (string.IsNullOrEmpty(frame))
                {
                    continue;
                }
                if (KeepReport(frame, expected, out string hit))
                {
                    if (hit != null)
                    {
                        return hit;
                    }
                    continue;
                }
                if (frame.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return frame;
                }
            }
            throw new TimeoutException("等待 " + expected + " 超时");
        }

        private string ReadAckUnlocked(int timeoutMs)
        {
            StringBuilder acc;
            DateTime deadline;
            string chunk;
            string one;
            string pay;
            string ack;
            acc = new StringBuilder();
            deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            ack = "";
            while ((ack.Length == 0) && (DateTime.UtcNow < deadline))
            {
                chunk = ReadFrameUnlocked((int)Math.Max(1, (deadline - DateTime.UtcNow).TotalMilliseconds));
                if (!string.IsNullOrEmpty(chunk))
                {
                    acc.Append(chunk);
                }
                while (ack.Length == 0)
                {
                    one = TakeOneHostFrame(acc);
                    if (one == null)
                    {
                        break;
                    }
                    pay = StxPay(one);
                    if (pay.IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        OfferUc(pay);
                        continue;
                    }
                    if (pay.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }
                    if (pay.IndexOf("H1|ACK|", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ack = pay;
                    }
                }
            }
            return ack;
        }

        /* 状态轮询会先读到标定采样帧。解析后交给向导，不能当成 ST/ACK 的结尾。返回 true 表示这包已处理。 */
        private bool KeepReport(string frame, string expected, out string hit)
        {
            StringBuilder acc;
            string one;
            string pay;
            hit = null;
            acc = new StringBuilder();
            acc.Append(frame ?? "");
            while (true)
            {
                one = TakeOneHostFrame(acc);
                if (one == null)
                {
                    break;
                }
                pay = StxPay(one);
                if (pay.IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    OfferUc(pay);
                    continue;
                }
                if (pay.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!QuietLog)
                    {
                        Log("[H1] skip interleaved report frame");
                    }
                    continue;
                }
                if ((expected != null) && (pay.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    hit = pay;
                    return true;
                }
            }
            return (frame != null)
                && ((frame.IndexOf("H1|UC|", StringComparison.OrdinalIgnoreCase) >= 0)
                    || (frame.IndexOf("H1|UP|", StringComparison.OrdinalIgnoreCase) >= 0));
        }

        private void OfferUc(string pay)
        {
            t_CalUc s;
            Action<t_CalUc> h;
            try
            {
                s = ParseCalUc(pay);
            }
            catch (Exception ex)
            {
                Log("UC解析失败: " + ex.Message);
                return;
            }
            h = CalSample;
            if (h != null)
            {
                h(s);
            }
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

        private void DropFailedPort()
        {
            try
            {
                if (_port != null)
                {
                    _port.Dispose();
                }
            }
            catch
            {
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
            switch (QuietLog ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    Action<string> h = RawFrame;
                    if (h != null)
                    {
                        h(rawHex);
                    }
                    break;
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
