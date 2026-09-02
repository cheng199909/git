using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：多传感器管理 ====================
    /* 每路独立会话；PortGuard 互斥串口，采样写入各 SensorConfig 环形缓冲。 */
    public sealed class SensorManager
    {
        #region 类型

        private sealed class t_PortSession
        {
            public string PortName;
            public ModbusASCIIProtocol Protocol;
            public CancellationTokenSource Cts;
            public Task PollTask;
            public t_LinkWatch Watch = new t_LinkWatch();
        }

        #endregion

        #region 字段

        private readonly t_AppState _state;
        private readonly ConfigStore _store;
        private readonly RateLimitedLog _log;
        private readonly Action<string> _uiLog;
        private readonly PortGuard _ports;
        private readonly SessionLog _sess;
        private readonly Dictionary<string, t_PortSession> _sessions =
            new Dictionary<string, t_PortSession>(StringComparer.OrdinalIgnoreCase);
        private readonly object _sessLock = new object();
        private readonly object _ioLock = new object();

        #endregion

        #region 事件

        public event Action UiRefreshNeeded;
        public event Action<string> ConflictDetected;

        #endregion

        #region 构造

        public SensorManager(t_AppState state, ConfigStore store, RateLimitedLog log, Action<string> uiLog, PortGuard ports, SessionLog sess)
        {
            _state = state;
            _store = store;
            _log = log;
            _uiLog = uiLog;
            _ports = ports;
            _sess = sess;
        }

        #endregion

        #region 对外方法 Sns_

        public bool Sns_IsPortInUse(string portName)
        {
            bool result = false;
            if (!string.IsNullOrEmpty(portName))
            {
                lock (_sessLock)
                {
                    result = _sessions.ContainsKey(portName);
                }
            }
            return result;
        }

        public void Sns_LoadConfig()
        {
            List<SensorConfig> loaded = _store.Sns_Load();
            _state.Sensors.Clear();
            _state.Sensors.AddRange(loaded);
        }

        public void Sns_SaveConfig()
        {
            _store.Sns_Save(_state.Sensors);
        }

        public SensorConfig Sns_AddDefault()
        {
            SensorConfig sensor;
            sensor = Sns_AddPort(Sns_NextFree());
            return sensor;
        }

        public SensorConfig Sns_AddPort(string port)
        {
            SensorConfig sensor = null;
            string p;
            int baud;
            p = (port == null) ? "" : port.Trim();
            baud = 115200;
            switch (p.Length > 0 ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    switch (_state.Sensors.Count > 0 ? 1 : 0)
                    {
                        case 1:
                            baud = _state.Sensors[_state.Sensors.Count - 1].BaudRate;
                            baud = (baud > 0) ? baud : 115200;
                            break;
                        default:
                            break;
                    }
                    sensor = new SensorConfig
                    {
                        Name = Sns_MakeName(p),
                        PortName = p,
                        BaudRate = baud,
                        SlaveId = 248,
                        Enabled = true,
                        IntervalMs = 500,
                        ShowOnChart = true,
                        ColorArgb = MakeArgb(
                            50 + ((_state.Sensors.Count * 40) % 200),
                            100 + ((_state.Sensors.Count * 60) % 150),
                            150)
                    };
                    _state.Sensors.Add(sensor);
                    Sns_SaveConfig();
                    break;
            }
            return sensor;
        }

        public int Sns_AddFree()
        {
            int n = 0;
            string[] live;
            int i;
            live = ModbusASCIIProtocol.GetAvailablePorts();
            Array.Sort(live);
            for (i = 0; i < live.Length; i++)
            {
                switch (Sns_Used(live[i]) ? 1 : 0)
                {
                    case 0:
                        Sns_AddPort(live[i]);
                        n++;
                        break;
                    default:
                        break;
                }
            }
            return n;
        }

        public string Sns_NextFree()
        {
            string result = "";
            string[] live;
            int i;
            live = ModbusASCIIProtocol.GetAvailablePorts();
            Array.Sort(live);
            for (i = 0; i < live.Length; i++)
            {
                switch (Sns_Used(live[i]) ? 1 : 0)
                {
                    case 0:
                        result = live[i];
                        i = live.Length;
                        break;
                    default:
                        break;
                }
            }
            switch ((result.Length == 0) && (live.Length > 0) ? 1 : 0)
            {
                case 1:
                    result = live[0];
                    break;
                default:
                    break;
            }
            return result;
        }

        public List<string> Sns_ListPorts()
        {
            List<string> result = new List<string>();
            string[] live;
            int i;
            live = ModbusASCIIProtocol.GetAvailablePorts();
            Array.Sort(live);
            for (i = 0; i < live.Length; i++)
            {
                Sns_AddUniq(result, live[i]);
            }
            for (i = 0; i < _state.Sensors.Count; i++)
            {
                Sns_AddUniq(result, _state.Sensors[i].PortName);
            }
            return result;
        }

        public int Sns_LiveN()
        {
            int n;
            n = ModbusASCIIProtocol.GetAvailablePorts().Length;
            return n;
        }

        private static void Sns_AddUniq(List<string> xs, string p)
        {
            switch (string.IsNullOrWhiteSpace(p) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (xs.Exists(x => string.Equals(x, p, StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                    {
                        case 0:
                            xs.Add(p.Trim());
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        private bool Sns_Used(string p)
        {
            bool result = false;
            int i;
            for (i = 0; i < _state.Sensors.Count; i++)
            {
                switch (string.Equals(_state.Sensors[i].PortName, p, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                {
                    case 1:
                        result = true;
                        break;
                    default:
                        break;
                }
            }
            return result;
        }

        private bool Sns_NameHit(string name)
        {
            bool result = false;
            int i;
            for (i = 0; i < _state.Sensors.Count; i++)
            {
                switch (string.Equals(_state.Sensors[i].Name, name, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                {
                    case 1:
                        result = true;
                        break;
                    default:
                        break;
                }
            }
            return result;
        }

        private string Sns_MakeName(string port)
        {
            string result = port;
            int i;
            switch (Sns_NameHit(port) ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    for (i = 2; i < 100; i++)
                    {
                        result = port + "#" + i.ToString();
                        switch (Sns_NameHit(result) ? 1 : 0)
                        {
                            case 0:
                                i = 100;
                                break;
                            default:
                                break;
                        }
                    }
                    break;
            }
            return result;
        }

        private static int MakeArgb(int r, int g, int b)
        {
            uint u = 0xFF000000u
                | ((uint)(r & 0xFF) << 16)
                | ((uint)(g & 0xFF) << 8)
                | (uint)(b & 0xFF);
            return unchecked((int)u);
        }

        public string Sns_ValidateConflicts(IEnumerable<SensorConfig> targets)
        {
            string result = string.Empty;
            var groups = targets
                .Where(s => s.Enabled)
                .GroupBy(s => s.PortName, StringComparer.OrdinalIgnoreCase);
            foreach (var g in groups)
            {
                var dup = g.GroupBy(s => s.SlaveId).FirstOrDefault(x => x.Count() > 1);
                switch (dup != null)
                {
                    case true:
                        result = $"端口 {g.Key} 存在重复从站地址 {dup.Key}";
                        break;
                    default:
                        break;
                }
                if (!string.IsNullOrEmpty(result))
                {
                    break;
                }
            }
            return result;
        }

        public async Task Sns_ConnectAllAsync()
        {
            string conflict = Sns_ValidateConflicts(_state.Sensors);
            switch (string.IsNullOrEmpty(conflict))
            {
                case false:
                    ConflictDetected?.Invoke(conflict);
                    return;
                default:
                    break;
            }

            List<SensorConfig> enabled = _state.Sensors.Where(s => s.Enabled).ToList();
            switch (enabled.Count > 0)
            {
                case true:
                    break;
                default:
                    ConflictDetected?.Invoke("没有启用的传感器可连接");
                    return;
            }
            foreach (IGrouping<string, SensorConfig> group in enabled.GroupBy(s => s.PortName, StringComparer.OrdinalIgnoreCase))
            {
                await EnsurePortSessionAsync(group.Key, group.ToList()).ConfigureAwait(true);
            }
            UiRefreshNeeded?.Invoke();
        }

        public void Sns_DisconnectAll()
        {
            lock (_sessLock)
            {
                foreach (t_PortSession sess in _sessions.Values.ToList())
                {
                    StopSession(sess);
                }
                _sessions.Clear();
            }
            foreach (SensorConfig sensor in _state.Sensors)
            {
                sensor.IsConnected = false;
                sensor.Protocol = null;
                sensor.LockinNeed = true;
            }
            UiRefreshNeeded?.Invoke();
        }

        public async Task Sns_ConnectOneAsync(SensorConfig sensor)
        {
            switch (sensor == null)
            {
                case true:
                    return;
                default:
                    break;
            }
            sensor.Enabled = true;
            string conflict = Sns_ValidateConflicts(_state.Sensors);
            switch (string.IsNullOrEmpty(conflict))
            {
                case false:
                    ConflictDetected?.Invoke(conflict);
                    return;
                default:
                    break;
            }
            List<SensorConfig> group = _state.Sensors
                .Where(s => s.Enabled && string.Equals(s.PortName, sensor.PortName, StringComparison.OrdinalIgnoreCase))
                .ToList();
            await EnsurePortSessionAsync(sensor.PortName, group).ConfigureAwait(true);
            UiRefreshNeeded?.Invoke();
        }

        public void Sns_DisconnectOne(SensorConfig sensor)
        {
            switch (sensor == null)
            {
                case true:
                    return;
                default:
                    break;
            }
            sensor.IsConnected = false;
            sensor.Protocol = null;
            sensor.LockinNeed = true;

            bool othersLive = _state.Sensors.Any(s =>
                s != sensor
                && s.Enabled
                && s.IsConnected
                && string.Equals(s.PortName, sensor.PortName, StringComparison.OrdinalIgnoreCase));

            switch (othersLive)
            {
                case true:
                    break;
                default:
                    lock (_sessLock)
                    {
                        t_PortSession sess;
                        if (_sessions.TryGetValue(sensor.PortName, out sess))
                        {
                            StopSession(sess);
                            _sessions.Remove(sensor.PortName);
                        }
                    }
                    break;
            }
            UiRefreshNeeded?.Invoke();
        }

        public void Sns_StartMonitor()
        {
            // 端口会话内已启动轮询；保留兼容调用
        }

        public void Sns_StopMonitor()
        {
            Sns_DisconnectAll();
        }

        public string Sns_ReadLock(SensorConfig s)
        {
            string result = "未连接";
            int raw;
            raw = 0;
            switch ((s != null) && (s.Protocol != null) && s.Protocol.IsConnected ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    try
                    {
                        lock (_ioLock)
                        {
                            s.Protocol.SetSlaveId(s.SlaveId);
                            raw = s.Protocol.ReadRawAt(ModbusRegisterMap.LockinAddr);
                        }
                        s.Lockin = raw;
                        s.LockinNeed = false;
                        result = string.Empty;
                    }
                    catch (Exception ex)
                    {
                        result = ex.Message;
                    }
                    break;
            }
            return result;
        }

        public string Sns_ReadLockAll()
        {
            string result = "没有已连接的传感器";
            int n;
            int ok;
            string err;
            n = 0;
            ok = 0;
            err = string.Empty;
            foreach (SensorConfig s in _state.Sensors)
            {
                switch ((s != null) && s.IsConnected && (s.Protocol != null) ? 1 : 0)
                {
                    case 1:
                        n++;
                        err = Sns_ReadLock(s);
                        switch (string.IsNullOrEmpty(err) ? 1 : 0)
                        {
                            case 1:
                                ok++;
                                break;
                            default:
                                break;
                        }
                        break;
                    default:
                        break;
                }
            }
            switch ((n > 0) && (ok == n) ? 1 : ((n > 0) ? 2 : 0))
            {
                case 1:
                    result = string.Empty;
                    break;
                case 2:
                    result = string.IsNullOrEmpty(err) ? "部分锁相读取失败" : err;
                    break;
                default:
                    break;
            }
            return result;
        }

        public string Sns_WriteLock(SensorConfig s, int n)
        {
            string result = "未连接";
            ushort v;
            v = ProbeReg.Pr_ClampLock(n);
            switch ((s != null) && (s.Protocol != null) && s.Protocol.IsConnected ? 1 : 0)
            {
                case 0:
                    break;
                default:
                    try
                    {
                        lock (_ioLock)
                        {
                            s.Protocol.SetSlaveId(s.SlaveId);
                            s.Protocol.WriteSingleRegister(ModbusRegisterMap.LockinAddr, v);
                        }
                        s.Lockin = v;
                        s.LockinNeed = false;
                        result = string.Empty;
                    }
                    catch (Exception ex)
                    {
                        result = ex.Message;
                    }
                    break;
            }
            return result;
        }

        #endregion

        #region 内部方法

        private async Task EnsurePortSessionAsync(string portName, List<SensorConfig> group)
        {
            SensorConfig seed = group[0];

            string reason;
            if ((_ports != null) && !_ports.TryAcquire(portName, t_PortOwner.Multi, out reason))
            {
                ConflictDetected?.Invoke(reason);
                return;
            }

            t_PortSession sess;
            lock (_sessLock)
            {
                if (!_sessions.TryGetValue(portName, out sess))
                {
                    sess = new t_PortSession { PortName = portName };
                    _sessions[portName] = sess;
                }
            }

            switch (sess.Protocol != null && sess.Protocol.IsConnected)
            {
                case true:
                    break;
                default:
                    if (sess.Protocol != null)
                    {
                        sess.Protocol.Dispose();
                    }
                    sess.Protocol = new ModbusASCIIProtocol();
                    sess.Protocol.LogMessage += msg => _uiLog?.Invoke($"[{portName}] {msg}");
                    bool ok = sess.Protocol.Connect(
                        seed.PortName, seed.BaudRate, seed.Parity,
                        seed.DataBits, seed.StopBits, seed.SlaveId);
                    switch (ok)
                    {
                        case true:
                            LinkWatch.Lw_NoteOk(sess.Watch);
                            break;
                        default:
                            foreach (SensorConfig s in group)
                            {
                                s.IsConnected = false;
                                s.Protocol = null;
                            }
                            _log.LogThrottled(portName, $"{portName} 连接失败");
                            if (_ports != null)
                            {
                                _ports.Release(portName, t_PortOwner.Multi);
                            }
                            return;
                    }
                    break;
            }

            foreach (SensorConfig s in group)
            {
                s.Protocol = sess.Protocol;
                s.IsConnected = true;
                s.LockinNeed = true;
            }

            switch (sess.PollTask != null && !sess.PollTask.IsCompleted)
            {
                case true:
                    break;
                default:
                    sess.Cts = new CancellationTokenSource();
                    CancellationToken token = sess.Cts.Token;
                    string portKey = portName;
                    sess.PollTask = Task.Run(async () => await PollPortAsync(portKey, token), token);
                    break;
            }

            await Task.Yield();
        }

        private void StopSession(t_PortSession sess)
        {
            try
            {
                if (sess.Cts != null)
                {
                    sess.Cts.Cancel();
                }
            }
            catch
            {
            }

            // 等轮询任务结束（最多 2 秒），避免后台线程还在用已释放的串口
            try
            {
                Task poll = sess.PollTask;
                if (poll != null && !poll.IsCompleted)
                {
                    poll.Wait(TimeSpan.FromMilliseconds(2000));
                }
            }
            catch
            {
            }

            try
            {
                if (sess.Cts != null)
                {
                    sess.Cts.Dispose();
                    sess.Cts = null;
                }
            }
            catch
            {
            }

            try
            {
                if (sess.Protocol != null)
                {
                    sess.Protocol.Disconnect();
                    sess.Protocol.Dispose();
                    sess.Protocol = null;
                }
            }
            catch
            {
            }
            sess.PollTask = null;
            if ((_ports != null) && !string.IsNullOrEmpty(sess.PortName))
            {
                _ports.Release(sess.PortName, t_PortOwner.Multi);
            }
        }

        private async Task PollPortAsync(string portName, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                List<SensorConfig> group;
                ModbusASCIIProtocol protocol;
                int intervalMs;
                lock (_sessLock)
                {
                    t_PortSession sess;
                    if (!_sessions.TryGetValue(portName, out sess))
                    {
                        break;
                    }
                    protocol = sess.Protocol;
                    switch ((protocol != null) && protocol.IsConnected ? 1 : 0)
                    {
                        case 1:
                            LinkWatch.Lw_NoteOk(sess.Watch);
                            break;
                        default:
                            LinkWatch.Lw_MarkDropped(sess.Watch);
                            protocol = null;
                            break;
                    }
                }

                switch (protocol == null ? 1 : 0)
                {
                    case 1:
                        await Rec_PortAsync(portName, ct).ConfigureAwait(false);
                        try
                        {
                            await Task.Delay(t_LinkWatch.RetryMs, ct).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                        continue;
                    default:
                        break;
                }

                group = _state.Sensors
                    .Where(s => s.Enabled
                        && s.IsConnected
                        && string.Equals(s.PortName, portName, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                switch (group.Count > 0)
                {
                    case true:
                        break;
                    default:
                        group = _state.Sensors
                            .Where(s => s.Enabled
                                && string.Equals(s.PortName, portName, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        foreach (SensorConfig s in group)
                        {
                            s.IsConnected = true;
                            s.FailCount = 0;
                        }
                        continue;
                }

                intervalMs = Math.Max(50, group.Min(s => Math.Max(50, s.IntervalMs)));
                foreach (SensorConfig sensor in group)
                {
                    if (ct.IsCancellationRequested)
                    {
                        break;
                    }
                    await PollOneSensor(protocol, sensor, ct).ConfigureAwait(false);
                }
                try
                {
                    await Task.Delay(intervalMs, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task PollOneSensor(ModbusASCIIProtocol protocol, SensorConfig sensor, CancellationToken ct)
        {
            double conc;
            double temp;
            DateTime now;
            int lockRaw;
            conc = 0;
            temp = 0;
            now = DateTime.MinValue;
            lockRaw = 0;
            try
            {
                lock (_ioLock)
                {
                    protocol.SetSlaveId(sensor.SlaveId);
                    conc = protocol.ReadConcentration();
                    temp = protocol.ReadTemperature();
                    switch (sensor.LockinNeed ? 1 : 0)
                    {
                        case 1:
                            try
                            {
                                lockRaw = protocol.ReadRawAt(ModbusRegisterMap.LockinAddr);
                                sensor.Lockin = lockRaw;
                                sensor.LockinNeed = false;
                            }
                            catch
                            {
                                sensor.LockinNeed = false;
                            }
                            break;
                        default:
                            break;
                    }
                }
                now = DateTime.Now;
                lock (sensor)
                {
                    sensor.ConcentrationData.Add(conc);
                    sensor.TemperatureData.Add(temp);
                    sensor.TimeStamps.Add(now);
                    sensor.LastConc = conc;
                    sensor.LastTemp = temp;
                    sensor.LastUpdate = now;
                    sensor.FailCount = 0;
                }
                switch (_sess != null ? 1 : 0)
                {
                    case 1:
                        _sess.Log_Samp("多传感器", sensor.Name, conc, temp, sensor.PortName);
                        break;
                    default:
                        break;
                }
                UiRefreshNeeded?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                sensor.FailCount++;
                _log.LogThrottled(sensor.Name + "_poll", $"{sensor.Name} 读取失败: {ex.Message}");
            }
            await Task.Yield();
        }

        private async Task Rec_PortAsync(string portName, CancellationToken ct)
        {
            t_PortSession sess;
            List<SensorConfig> group;
            lock (_sessLock)
            {
                if (!_sessions.TryGetValue(portName, out sess))
                {
                    return;
                }
            }
            switch (LinkWatch.Lw_CanRetry(sess.Watch) ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            group = _state.Sensors
                .Where(s => s.Enabled
                    && string.Equals(s.PortName, portName, StringComparison.OrdinalIgnoreCase))
                .ToList();
            switch (group.Count > 0 ? 1 : 0)
            {
                case 0:
                    return;
                default:
                    break;
            }
            LinkWatch.Lw_BeginRetry(sess.Watch);
            _log.LogThrottled(portName + "_re", portName + " " + LinkWatch.Lw_Text(sess.Watch));
            SensorConfig seed = group[0];
            try
            {
                if (sess.Protocol != null)
                {
                    try { sess.Protocol.Disconnect(); }
                    catch { }
                    try { sess.Protocol.Dispose(); }
                    catch { }
                    sess.Protocol = null;
                }
                sess.Protocol = new ModbusASCIIProtocol();
                sess.Protocol.LogMessage += msg => _uiLog?.Invoke($"[{portName}] {msg}");
                bool ok = sess.Protocol.Connect(
                    seed.PortName, seed.BaudRate, seed.Parity,
                    seed.DataBits, seed.StopBits, seed.SlaveId);
                switch (ok ? 1 : 0)
                {
                    case 1:
                        foreach (SensorConfig s in group)
                        {
                            s.Protocol = sess.Protocol;
                            s.IsConnected = true;
                            s.FailCount = 0;
                            s.LockinNeed = true;
                        }
                        LinkWatch.Lw_NoteRetryOk(sess.Watch);
                        _uiLog?.Invoke("[" + portName + "] 已重连");
                        break;
                    default:
                        foreach (SensorConfig s in group)
                        {
                            s.IsConnected = false;
                        }
                        LinkWatch.Lw_NoteRetryFail(sess.Watch);
                        break;
                }
            }
            catch (Exception ex)
            {
                LinkWatch.Lw_NoteRetryFail(sess.Watch);
                _log.LogThrottled(portName + "_re", portName + " 重连异常: " + ex.Message);
            }
            await Task.Yield();
        }

        #endregion
    }
}
