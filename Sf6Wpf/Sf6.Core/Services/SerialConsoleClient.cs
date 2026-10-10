using System;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：裸串口控制台 ====================
    /* 直连设备调试口（如 PJ718 uart1 / msh），收发原始文本，不做 Host 协议解析。 */
    public sealed class SerialConsoleClient : IDisposable
    {
        #region 字段

        private readonly object _lock = new object();
        private SerialPort _port;
        private readonly StringBuilder _line = new StringBuilder(256);
        private int _disposed;

        #endregion

        #region 事件

        public event Action<string> LineRx;
        public event Action<string> Log;
        public event Action Closed;

        #endregion

        #region 属性

        public bool IsConnected
        {
            get
            {
                bool ok;
                lock (_lock)
                {
                    ok = (_port != null) && _port.IsOpen;
                }
                return ok;
            }
        }

        public string PortName
        {
            get
            {
                string n;
                lock (_lock)
                {
                    n = (_port != null) ? _port.PortName : "";
                }
                return n;
            }
        }

        #endregion

        #region 对外方法

        public bool Connect(string portName, int baudRate)
        {
            bool ok;
            ok = false;
            lock (_lock)
            {
                try
                {
                    DisconnectLocked();
                    _port = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One);
                    _port.Encoding = Encoding.UTF8;
                    _port.ReadTimeout = 200;
                    _port.WriteTimeout = 500;
                    _port.Handshake = Handshake.None;
                    _port.DtrEnable = true;
                    _port.RtsEnable = true;
                    _port.DataReceived += OnData;
                    _port.ErrorReceived += OnErr;
                    _port.Open();
                    Thread.Sleep(40);
                    switch (_port.IsOpen ? 1 : 0)
                    {
                        case 1:
                            try
                            {
                                _port.DiscardInBuffer();
                                _port.DiscardOutBuffer();
                            }
                            catch
                            {
                            }
                            EmitLog("已连接调试串口 " + portName + " @ " + baudRate
                                + "（设备 console/msh，非 LoRa A39）");
                            ok = true;
                            break;
                        default:
                            EmitLog("串口打开后立即断开");
                            DisconnectLocked();
                            break;
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    EmitLog("连接失败: " + portName + " 被占用");
                    DisconnectLocked();
                }
                catch (Exception ex)
                {
                    EmitLog("连接失败: " + ex.Message);
                    DisconnectLocked();
                }
            }
            return ok;
        }

        public void Disconnect()
        {
            lock (_lock)
            {
                DisconnectLocked();
            }
        }

        /* 发送一行；appendCrLf=true 时补 \r\n，便于 msh */
        public bool SendLine(string text, bool appendCrLf)
        {
            bool ok;
            string payload;
            ok = false;
            payload = text ?? "";
            switch (appendCrLf ? 1 : 0)
            {
                case 1:
                    payload = payload + "\r\n";
                    break;
                default:
                    break;
            }
            lock (_lock)
            {
                try
                {
                    switch ((_port != null) && _port.IsOpen ? 1 : 0)
                    {
                        case 1:
                            _port.Write(payload);
                            ok = true;
                            break;
                        default:
                            EmitLog("未连接，无法发送");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    EmitLog("发送失败: " + ex.Message);
                }
            }
            return ok;
        }

        public bool SendRaw(byte[] data)
        {
            bool ok;
            ok = false;
            lock (_lock)
            {
                try
                {
                    switch ((_port != null) && _port.IsOpen && (data != null) && (data.Length > 0) ? 1 : 0)
                    {
                        case 1:
                            _port.Write(data, 0, data.Length);
                            ok = true;
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    EmitLog("发送失败: " + ex.Message);
                }
            }
            return ok;
        }

        public void Dispose()
        {
            switch (Interlocked.Exchange(ref _disposed, 1) == 0 ? 1 : 0)
            {
                case 1:
                    Disconnect();
                    break;
                default:
                    break;
            }
        }

        #endregion

        #region 内部

        private void DisconnectLocked()
        {
            SerialPort p;
            p = _port;
            _port = null;
            _line.Length = 0;
            switch (p != null ? 1 : 0)
            {
                case 1:
                    try
                    {
                        p.DataReceived -= OnData;
                        p.ErrorReceived -= OnErr;
                    }
                    catch
                    {
                    }
                    try
                    {
                        switch (p.IsOpen ? 1 : 0)
                        {
                            case 1:
                                p.Close();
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
                        p.Dispose();
                    }
                    catch
                    {
                    }
                    EmitLog("调试串口已断开");
                    try
                    {
                        Closed?.Invoke();
                    }
                    catch
                    {
                    }
                    break;
                default:
                    break;
            }
        }

        private void OnData(object sender, SerialDataReceivedEventArgs e)
        {
            string chunk;
            int i;
            char c;
            string flush;
            chunk = null;
            flush = null;
            lock (_lock)
            {
                try
                {
                    switch ((_port != null) && _port.IsOpen ? 1 : 0)
                    {
                        case 1:
                            chunk = _port.ReadExisting();
                            break;
                        default:
                            break;
                    }
                }
                catch (IOException)
                {
                    DisconnectLocked();
                    chunk = null;
                }
                catch (InvalidOperationException)
                {
                    DisconnectLocked();
                    chunk = null;
                }
                catch (Exception ex)
                {
                    EmitLog("接收异常: " + ex.Message);
                    chunk = null;
                }
                switch (string.IsNullOrEmpty(chunk) ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        for (i = 0; i < chunk.Length; i++)
                        {
                            c = chunk[i];
                            switch (c)
                            {
                                case '\r':
                                    break;
                                case '\n':
                                    flush = _line.ToString();
                                    _line.Length = 0;
                                    break;
                                default:
                                    _line.Append(c);
                                    switch (_line.Length >= 4000 ? 1 : 0)
                                    {
                                        case 1:
                                            flush = _line.ToString();
                                            _line.Length = 0;
                                            break;
                                        default:
                                            break;
                                    }
                                    break;
                            }
                            switch (flush != null ? 1 : 0)
                            {
                                case 1:
                                    try
                                    {
                                        LineRx?.Invoke(flush);
                                    }
                                    catch
                                    {
                                    }
                                    flush = null;
                                    break;
                                default:
                                    break;
                            }
                        }
                        break;
                }
            }
        }

        private void OnErr(object sender, SerialErrorReceivedEventArgs e)
        {
            EmitLog("串口错误: " + e.EventType);
        }

        private void EmitLog(string msg)
        {
            try
            {
                Log?.Invoke(msg);
            }
            catch
            {
            }
        }

        #endregion
    }
}
