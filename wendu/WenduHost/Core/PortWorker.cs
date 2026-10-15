using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace WenduHost
{
    /* 每个串口一条线程。平时 READ 或 START，修正时先停上报，SET_ALL 后再 GET_COEF。 */

    sealed class WorkItem
    {
        public int Kind;
        public double R0;
        public double A;
        public double B;
        public TaskCompletionSource<JobResult> Tcs;
    }

    public sealed class PortWorker
    {
        const int Cap = 1200;
        readonly PortVm _vm;
        readonly PortHub _hub;
        readonly ConcurrentQueue<WorkItem> _jobs = new ConcurrentQueue<WorkItem>();
        SerialPort _port;
        Thread _thread;
        volatile bool _stop;
        bool _streamOn;
        string _pending = "";

        public PortWorker(PortVm vm, PortHub hub)
        {
            _vm = vm;
            _hub = hub;
        }

        public bool Open(int baud, bool rts, out string err)
        {
            err = "";
            try
            {
                _port = new SerialPort(_vm.PortName, baud, Parity.None, 8, StopBits.One);
                _port.Encoding = Encoding.ASCII;
                _port.NewLine = "\n";
                _port.ReadTimeout = 200;
                _port.WriteTimeout = 800;
                _port.Handshake = Handshake.None;
                _port.DtrEnable = true;
                _port.RtsEnable = rts;
                _port.Open();
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Name = "wendu-" + _vm.PortName;
                _thread.Start();
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message;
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
                return false;
            }
        }

        public void Stop()
        {
            WorkItem left;
            _stop = true;
            if ((_thread != null) && _thread.IsAlive)
            {
                _thread.Join(2000);
            }
            ClosePort();
            while (_jobs.TryDequeue(out left))
            {
                left.Tcs.TrySetResult(JobResult.Fail("已断开", ""));
            }
        }

        public Task<JobResult> ReadCoefAsync()
        {
            return Enqueue(0, 0, 0, 0);
        }

        public Task<JobResult> WriteAsync(double r0, double a, double b)
        {
            return Enqueue(1, r0, a, b);
        }

        public Task<JobResult> ReadAddrAsync()
        {
            return Enqueue(2, 0, 0, 0);
        }

        public Task<JobResult> SetAddrAsync(int addr)
        {
            return Enqueue(3, addr, 0, 0);
        }

        public Task<JobResult> FactoryAsync()
        {
            return Enqueue(4, 0, 0, 0);
        }

        Task<JobResult> Enqueue(int kind, double r0, double a, double b)
        {
            WorkItem item;
            if (_stop || (_port == null) || !_port.IsOpen)
            {
                return Task.FromResult(JobResult.Fail("未连接", ""));
            }
            item = new WorkItem
            {
                Kind = kind,
                R0 = r0,
                A = a,
                B = b,
                Tcs = new TaskCompletionSource<JobResult>(TaskCreationOptions.RunContinuationsAsynchronously)
            };
            _jobs.Enqueue(item);
            return item.Tcs.Task;
        }

        void Loop()
        {
            WorkItem job;
            JobResult coef;
            try
            {
                SetLive("正在连接", true);
                SetAddrLive(ParseAddr(_vm.Addr));
                Silence();
                ReadAddrCore();
                coef = ReadCoefCore();
                ApplyRead(coef);
                while (!_stop)
                {
                    if (_jobs.TryDequeue(out job))
                    {
                        RunJob(job);
                        continue;
                    }
                    Poll();
                }
                try
                {
                    Send("STOP");
                }
                catch
                {
                }
            }
            catch (Exception ex)
            {
                SetLive(ex.Message, false);
                _hub.Log(_vm.PortName + "  " + ex.Message);
            }
            while (_jobs.TryDequeue(out job))
            {
                job.Tcs.TrySetResult(JobResult.Fail("已断开", ""));
            }
        }

        void RunJob(WorkItem job)
        {
            JobResult result;
            SetLive(JobStatus(job.Kind), true);
            try
            {
                if (_streamOn)
                {
                    Send("STOP");
                    _streamOn = false;
                    Drain(150);
                }
                if (job.Kind == 0)
                {
                    result = ReadCoefCore();
                    ApplyRead(result);
                }
                else if (job.Kind == 2)
                {
                    result = ReadAddrCore();
                }
                else if (job.Kind == 3)
                {
                    result = SetAddrCore((int)job.R0);
                }
                else if (job.Kind == 4)
                {
                    result = FactoryCore();
                }
                else
                {
                    result = WriteCore(job.R0, job.A, job.B);
                }
            }
            catch (Exception ex)
            {
                result = JobResult.Fail("未确认", ex.Message);
            }
            lock (_vm.Gate)
            {
                _vm.LiveFeedback = result.Feedback ?? "";
            }
            if (!_stop)
            {
                SetLive("测量中", true);
            }
            job.Tcs.TrySetResult(result);
        }

        void Poll()
        {
            Stopwatch sw;
            int hit;
            sw = Stopwatch.StartNew();
            if (_hub.UseStream)
            {
                if (!_streamOn)
                {
                    Send("START");
                    _streamOn = true;
                }
                hit = WaitSample(900);
            }
            else
            {
                if (_streamOn)
                {
                    Send("STOP");
                    _streamOn = false;
                    Drain(150);
                }
                Send("READ");
                hit = WaitSample(900);
                Pace(sw, 500);
            }
            if (hit > 0)
            {
                lock (_vm.Gate)
                {
                    _vm.Fail = 0;
                }
                SetLive("测量中", true);
            }
            else if (!_stop)
            {
                BumpFail();
            }
        }

        void Pace(Stopwatch sw, int periodMs)
        {
            int left;
            int step;
            left = periodMs - (int)sw.ElapsedMilliseconds;
            while ((left > 0) && !_stop)
            {
                step = (left > 50) ? 50 : left;
                Thread.Sleep(step);
                left = periodMs - (int)sw.ElapsedMilliseconds;
            }
        }

        static string JobStatus(int kind)
        {
            if (kind == 0)
            {
                return "读系数";
            }
            if (kind == 2)
            {
                return "读地址";
            }
            if (kind == 3)
            {
                return "改地址";
            }
            if (kind == 4)
            {
                return "恢复出厂";
            }
            return "写入中";
        }

        JobResult ReadAddrCore()
        {
            System.Collections.Generic.List<string> lines;
            int prefix;
            int addr;
            int i;
            JobResult result;
            Send("GET_ADDR");
            lines = Collect(1200, delegate (string line)
            {
                int p;
                int a;
                return Proto.TryParseAddrReply(line, out p, out a) || IsFailLine(line);
            });
            result = new JobResult();
            result.Done = true;
            result.Reply = string.Join(" | ", lines);
            for (i = 0; i < lines.Count; i++)
            {
                if (IsFailLine(lines[i]))
                {
                    result.Feedback = "未确认";
                    return result;
                }
                if (Proto.TryParseAddrReply(lines[i], out prefix, out addr))
                {
                    SetAddrLive(addr);
                    result.Ok = true;
                    result.Feedback = "已读取";
                    result.HasNewAddr = true;
                    result.NewAddr = addr;
                    return result;
                }
            }
            result.Feedback = (lines.Count == 0) ? "超时" : "未确认";
            return result;
        }

        JobResult SetAddrCore(int addr)
        {
            System.Collections.Generic.List<string> lines;
            bool applied;
            bool saved;
            bool fail;
            int neu;
            JobResult result;
            applied = false;
            saved = false;
            fail = false;
            neu = addr;
            if ((addr < 1) || (addr > 254))
            {
                return JobResult.Fail("未确认", "地址用 1 到 254");
            }
            Send("SET_ADDR " + addr.ToString(CultureInfo.InvariantCulture));
            lines = Collect(2000, delegate (string line)
            {
                t_Ack one;
                if (!Proto.TryAck(line, out one))
                {
                    return false;
                }
                if (one.Kind == t_AckKind.SetAddr)
                {
                    applied = true;
                    if (one.HasNewAddr)
                    {
                        neu = one.NewAddr;
                    }
                    else if (one.Prefix >= 0)
                    {
                        neu = one.Prefix;
                    }
                }
                if (one.Kind == t_AckKind.Save)
                {
                    saved = true;
                }
                if (one.Kind == t_AckKind.Fail)
                {
                    fail = true;
                }
                return fail || (applied && saved);
            });
            result = new JobResult();
            result.Done = true;
            result.Saved = saved;
            result.Reply = string.Join(" | ", lines);
            result.NewAddr = neu;
            result.HasNewAddr = applied;
            if (fail)
            {
                result.Feedback = "未确认";
            }
            else if (applied && saved)
            {
                SetAddrLive(neu);
                result.Ok = true;
                result.Feedback = "地址已改";
            }
            else if (applied)
            {
                result.Feedback = "未存Flash";
            }
            else if (lines.Count == 0)
            {
                result.Feedback = "超时";
            }
            else
            {
                result.Feedback = "未确认";
            }
            return result;
        }

        JobResult FactoryCore()
        {
            System.Collections.Generic.List<string> lines;
            JobResult coef;
            bool applied;
            bool saved;
            bool fail;
            int neu;
            JobResult result;
            applied = false;
            saved = false;
            fail = false;
            neu = 1;
            Send("DEFAULT");
            lines = Collect(2000, delegate (string line)
            {
                t_Ack one;
                if (!Proto.TryAck(line, out one))
                {
                    return false;
                }
                if (one.Kind == t_AckKind.Factory)
                {
                    applied = true;
                    if (one.HasNewAddr)
                    {
                        neu = one.NewAddr;
                    }
                }
                if (one.Kind == t_AckKind.Save)
                {
                    saved = true;
                }
                if (one.Kind == t_AckKind.Fail)
                {
                    fail = true;
                }
                return fail || (applied && saved);
            });
            result = new JobResult();
            result.Done = true;
            result.Saved = saved;
            result.Reply = string.Join(" | ", lines);
            if (applied && saved && !fail)
            {
                SetAddrLive(neu);
                coef = ReadCoefCore();
                result.HasBack = coef.HasBack;
                result.BackR0 = coef.BackR0;
                result.BackA = coef.BackA;
                result.BackB = coef.BackB;
                result.Ok = true;
                result.Feedback = "已恢复出厂";
                result.HasNewAddr = true;
                result.NewAddr = neu;
                if (coef.Reply.Length > 0)
                {
                    result.Reply = result.Reply + " | " + coef.Reply;
                }
                ApplyRead(coef);
            }
            else if (fail)
            {
                result.Feedback = "未确认";
            }
            else if (applied)
            {
                result.Feedback = "未存Flash";
            }
            else if (lines.Count == 0)
            {
                result.Feedback = "超时";
            }
            else
            {
                result.Feedback = "未确认";
            }
            return result;
        }

        static bool IsFailLine(string line)
        {
            t_Ack ack;
            return Proto.TryAck(line, out ack) && (ack.Kind == t_AckKind.Fail);
        }

        JobResult ReadCoefCore()
        {
            System.Collections.Generic.List<string> lines;
            t_Coef c;
            int i;
            JobResult result;
            Send("GET_COEF");
            lines = Collect(1500, delegate (string line)
            {
                return Proto.TryParseCoef(line, Addr(), out _);
            });
            result = new JobResult();
            result.Done = true;
            result.Reply = string.Join(" | ", lines);
            for (i = 0; i < lines.Count; i++)
            {
                if (Proto.TryParseCoef(lines[i], Addr(), out c))
                {
                    result.Ok = true;
                    result.Feedback = "已读取";
                    result.HasBack = true;
                    result.BackR0 = c.R0;
                    result.BackA = c.A;
                    result.BackB = c.B;
                    return result;
                }
            }
            result.Feedback = (lines.Count == 0) ? "超时" : "未确认";
            return result;
        }

        void ApplyRead(JobResult result)
        {
            if (!result.HasBack)
            {
                lock (_vm.Gate)
                {
                    _vm.LiveFeedback = result.Feedback ?? "";
                }
                return;
            }
            lock (_vm.Gate)
            {
                _vm.HasCoef = true;
                _vm.R0 = result.BackR0;
                _vm.A = result.BackA;
                _vm.B = result.BackB;
                _vm.LiveFeedback = result.Feedback ?? "";
            }
        }

        JobResult WriteCore(double r0, double a, double b)
        {
            JobResult result;
            System.Collections.Generic.List<string> beforeLines;
            System.Collections.Generic.List<string> ack;
            System.Collections.Generic.List<string> backLines;
            t_Coef before;
            t_Coef back;
            int i;
            bool gotOk;
            bool gotFail;
            bool parsedBefore;
            bool parsedBack;
            result = new JobResult();
            result.Done = true;
            result.R0 = r0;
            result.A = a;
            result.B = b;
            lock (_vm.Gate)
            {
                result.HasTemp = _vm.HasSample;
                result.Temp = _vm.T;
                result.HasBefore = _vm.HasCoef;
                result.BeforeR0 = _vm.R0;
                result.BeforeA = _vm.A;
                result.BeforeB = _vm.B;
            }
            Send("GET_COEF");
            beforeLines = Collect(1200, delegate (string line)
            {
                return Proto.TryParseCoef(line, Addr(), out _);
            });
            parsedBefore = false;
            before = new t_Coef();
            for (i = 0; i < beforeLines.Count; i++)
            {
                if (Proto.TryParseCoef(beforeLines[i], Addr(), out before))
                {
                    parsedBefore = true;
                    break;
                }
            }
            if (parsedBefore)
            {
                result.HasBefore = true;
                result.BeforeR0 = before.R0;
                result.BeforeA = before.A;
                result.BeforeB = before.B;
                lock (_vm.Gate)
                {
                    _vm.HasCoef = true;
                    _vm.R0 = before.R0;
                    _vm.A = before.A;
                    _vm.B = before.B;
                }
            }
            Send(Proto.SetAll(r0, a, b));
            gotOk = false;
            gotFail = false;
            ack = Collect(2000, delegate (string line)
            {
                t_Ack one;
                if (!Proto.TryAck(line, out one))
                {
                    return false;
                }
                if (one.Kind == t_AckKind.SetAll)
                {
                    gotOk = true;
                }
                if (one.Kind == t_AckKind.Save)
                {
                    result.Saved = true;
                }
                if (one.Kind == t_AckKind.Fail)
                {
                    gotFail = true;
                }
                return gotFail || (gotOk && result.Saved);
            });
            Send("GET_COEF");
            backLines = Collect(1500, delegate (string line)
            {
                return Proto.TryParseCoef(line, Addr(), out _);
            });
            parsedBack = false;
            back = new t_Coef();
            for (i = 0; i < backLines.Count; i++)
            {
                if (Proto.TryParseCoef(backLines[i], Addr(), out back))
                {
                    parsedBack = true;
                    break;
                }
            }
            result.Reply = Join(beforeLines, ack, backLines);
            if (parsedBack)
            {
                result.HasBack = true;
                result.BackR0 = back.R0;
                result.BackA = back.A;
                result.BackB = back.B;
                lock (_vm.Gate)
                {
                    _vm.HasCoef = true;
                    _vm.R0 = back.R0;
                    _vm.A = back.A;
                    _vm.B = back.B;
                }
                if (gotFail)
                {
                    result.Feedback = "未确认";
                }
                else if (!Proto.SameCoef(r0, a, b, back))
                {
                    result.Feedback = "回读不一致";
                }
                else if (!result.Saved)
                {
                    result.Feedback = "未存Flash";
                }
                else if (!gotOk)
                {
                    result.Feedback = "未确认";
                }
                else
                {
                    result.Ok = true;
                    result.Feedback = "回读一致";
                }
            }
            else if (gotFail)
            {
                result.Feedback = "未确认";
            }
            else if (!gotOk && (ack.Count == 0) && (backLines.Count == 0))
            {
                result.Feedback = "超时";
            }
            else
            {
                result.Feedback = gotOk ? "未确认" : "超时";
            }
            return result;
        }

        static string Join(System.Collections.Generic.List<string> a, System.Collections.Generic.List<string> b, System.Collections.Generic.List<string> c)
        {
            System.Collections.Generic.List<string> all;
            all = new System.Collections.Generic.List<string>();
            all.AddRange(a);
            all.AddRange(b);
            all.AddRange(c);
            return string.Join(" | ", all);
        }

        /* 0 超时，1 有效温度，2 只收到 ADC<0 的失败缓存。失败帧不进曲线，温度保持上一笔有效值。 */
        int WaitSample(int ms)
        {
            Stopwatch sw;
            string line;
            t_Sample sample;
            int stale;
            sw = Stopwatch.StartNew();
            stale = 0;
            while ((sw.ElapsedMilliseconds < ms) && !_stop)
            {
                if (!TryTakeLine(out line))
                {
                    Thread.Sleep(15);
                    continue;
                }
                if (line.Length == 0)
                {
                    continue;
                }
                LogRx(line);
                if (!Proto.TryParseSample(line, Addr(), out sample))
                {
                    continue;
                }
                if (sample.HasAdc && (sample.Adc < 0))
                {
                    stale = 2;
                    _hub.Log(_vm.PortName + "  丢弃无效帧 T="
                        + sample.T.ToString("0.00", CultureInfo.InvariantCulture)
                        + " ADC=" + sample.Adc.ToString(CultureInfo.InvariantCulture));
                    return stale;
                }
                lock (_vm.Gate)
                {
                    _vm.HasSample = true;
                    _vm.T = sample.T;
                    _vm.R = sample.R;
                    _vm.V = sample.V;
                    _vm.Adc = sample.Adc;
                    _vm.HasR = sample.HasR;
                    _vm.HasV = sample.HasV;
                    _vm.HasAdc = sample.HasAdc;
                    _vm.Times.Add(DateTime.Now);
                    _vm.Temps.Add(sample.T);
                    while (_vm.Times.Count > Cap)
                    {
                        _vm.Times.RemoveAt(0);
                        _vm.Temps.RemoveAt(0);
                    }
                }
                return 1;
            }
            return stale;
        }

        System.Collections.Generic.List<string> Collect(int ms, Func<string, bool> stop)
        {
            System.Collections.Generic.List<string> list;
            Stopwatch sw;
            string line;
            list = new System.Collections.Generic.List<string>();
            sw = Stopwatch.StartNew();
            while ((sw.ElapsedMilliseconds < ms) && !_stop)
            {
                if (!TryTakeLine(out line))
                {
                    Thread.Sleep(15);
                    continue;
                }
                if (line.Length == 0)
                {
                    continue;
                }
                LogRx(line);
                list.Add(line);
                if (stop(line))
                {
                    break;
                }
            }
            return list;
        }

        void Silence()
        {
            Send("STOP");
            Drain(200);
        }

        void Drain(int ms)
        {
            Stopwatch sw;
            string line;
            sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                if (!TryTakeLine(out line))
                {
                    Thread.Sleep(15);
                    continue;
                }
                if (line.Length > 0)
                {
                    LogRx(line);
                }
            }
        }

        void BumpFail()
        {
            int n;
            lock (_vm.Gate)
            {
                _vm.Fail = _vm.Fail + 1;
                n = _vm.Fail;
            }
            SetLive((n >= 3) ? "无应答" : "等待数据", true);
        }

        void Send(string body)
        {
            string line;
            line = Addr() + " " + body;
            _hub.Log(_vm.PortName + " >> " + line);
            _port.Write(line + "\r\n");
        }

        void LogRx(string line)
        {
            _hub.Log(_vm.PortName + " << " + line);
        }

        string Addr()
        {
            int n;
            lock (_vm.Gate)
            {
                n = _vm.LiveAddr;
            }
            if (n >= 0)
            {
                return Proto.NormAddr(n.ToString(CultureInfo.InvariantCulture));
            }
            return Proto.NormAddr(_vm.Addr);
        }

        void SetAddrLive(int n)
        {
            lock (_vm.Gate)
            {
                _vm.LiveAddr = n;
            }
        }

        static int ParseAddr(string text)
        {
            int n;
            if (int.TryParse(Proto.NormAddr(text), NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            {
                return n;
            }
            return 1;
        }

        void SetLive(string status, bool up)
        {
            lock (_vm.Gate)
            {
                _vm.LiveStatus = status;
                _vm.LinkUp = up;
            }
        }

        bool TryTakeLine(out string line)
        {
            int n;
            byte[] buf;
            line = "";
            if ((_port == null) || !_port.IsOpen)
            {
                return false;
            }
            try
            {
                n = _port.BytesToRead;
            }
            catch
            {
                return false;
            }
            if (n > 0)
            {
                buf = new byte[n];
                n = _port.Read(buf, 0, n);
                _pending = _pending + Encoding.ASCII.GetString(buf, 0, n);
                if (_pending.Length > 8192)
                {
                    _pending = "";
                    _hub.Log(_vm.PortName + "  收到的数据过长，已丢弃");
                }
            }
            return Proto.TryCut(ref _pending, out line);
        }

        void ClosePort()
        {
            try
            {
                if ((_port != null) && _port.IsOpen)
                {
                    _port.Close();
                }
            }
            catch
            {
            }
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
    }

    public sealed class PortHub
    {
        readonly object _lock = new object();
        readonly System.Collections.Generic.Dictionary<string, PortWorker> _map =
            new System.Collections.Generic.Dictionary<string, PortWorker>(StringComparer.OrdinalIgnoreCase);
        readonly Queue<string> _logs = new Queue<string>();
        readonly object _logLock = new object();

        public volatile bool UseStream;
        public volatile bool Rts;

        public void Log(string line)
        {
            string row;
            lock (_logLock)
            {
                row = DateTime.Now.ToString("HH:mm:ss.fff ", CultureInfo.InvariantCulture) + line;
                _logs.Enqueue(row);
                while (_logs.Count > 800)
                {
                    _logs.Dequeue();
                }
            }
        }

        public string[] TakeLogs()
        {
            lock (_logLock)
            {
                string[] rows;
                if (_logs.Count == 0)
                {
                    return Array.Empty<string>();
                }
                rows = _logs.ToArray();
                _logs.Clear();
                return rows;
            }
        }

        public bool Connect(PortVm vm, int baud, out string err)
        {
            PortWorker worker;
            Disconnect(vm);
            worker = new PortWorker(vm, this);
            if (!worker.Open(baud, Rts, out err))
            {
                Log(vm.PortName + "  打开失败 " + err);
                return false;
            }
            lock (_lock)
            {
                _map[vm.PortName] = worker;
            }
            Log(vm.PortName + "  已打开 " + baud.ToString(CultureInfo.InvariantCulture) + " 8N1");
            return true;
        }

        public void Disconnect(PortVm vm)
        {
            PortWorker worker;
            worker = null;
            lock (_lock)
            {
                if (_map.TryGetValue(vm.PortName, out worker))
                {
                    _map.Remove(vm.PortName);
                }
            }
            if (worker != null)
            {
                worker.Stop();
                Log(vm.PortName + "  已关闭");
            }
            lock (vm.Gate)
            {
                vm.LinkUp = false;
                vm.LiveStatus = "未连接";
                vm.Fail = 0;
            }
        }

        public void DisconnectAll(System.Collections.Generic.IEnumerable<PortVm> ports)
        {
            foreach (PortVm vm in ports)
            {
                Disconnect(vm);
            }
        }

        public Task<JobResult> ReadCoefAsync(PortVm vm)
        {
            PortWorker worker;
            worker = Find(vm.PortName);
            if (worker == null)
            {
                return Task.FromResult(JobResult.Fail("未连接", ""));
            }
            return worker.ReadCoefAsync();
        }

        public Task<JobResult> WriteAsync(PortVm vm, double r0, double a, double b)
        {
            PortWorker worker;
            worker = Find(vm.PortName);
            if (worker == null)
            {
                return Task.FromResult(JobResult.Fail("未连接", ""));
            }
            return worker.WriteAsync(r0, a, b);
        }

        public Task<JobResult> ReadAddrAsync(PortVm vm)
        {
            PortWorker worker;
            worker = Find(vm.PortName);
            if (worker == null)
            {
                return Task.FromResult(JobResult.Fail("未连接", ""));
            }
            return worker.ReadAddrAsync();
        }

        public Task<JobResult> SetAddrAsync(PortVm vm, int addr)
        {
            PortWorker worker;
            worker = Find(vm.PortName);
            if (worker == null)
            {
                return Task.FromResult(JobResult.Fail("未连接", ""));
            }
            return worker.SetAddrAsync(addr);
        }

        public Task<JobResult> FactoryAsync(PortVm vm)
        {
            PortWorker worker;
            worker = Find(vm.PortName);
            if (worker == null)
            {
                return Task.FromResult(JobResult.Fail("未连接", ""));
            }
            return worker.FactoryAsync();
        }

        PortWorker Find(string port)
        {
            PortWorker worker;
            lock (_lock)
            {
                if (_map.TryGetValue(port, out worker))
                {
                    return worker;
                }
            }
            return null;
        }
    }
}
