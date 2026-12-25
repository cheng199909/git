using System;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;
using ModbusASCIIClient.Models;

namespace ModbusASCIIClient
{
    // ==================== 区域：Modbus ASCII 协议 ====================
    public class ModbusASCIIProtocol : IDisposable
    {
        #region 字段

        private SerialPort _serialPort;
        private int _slaveId = 17;
        private int _timeout = 1500;
        private readonly object _lockObject = new object();
        private bool _disposed;
        public double ConcK = ModbusRegisterMap.ConcUnit;
        public double TempK = ModbusRegisterMap.TempUnit;

        #endregion

        #region 事件与属性

        public event Action<string> LogMessage;
        public event Action<bool> ConnectionChanged;
        public bool IsConnected
        {
            get { return (_serialPort != null) && _serialPort.IsOpen; }
        }

        public string PortName
        {
            get { return _serialPort != null ? _serialPort.PortName : string.Empty; }
        }

        #endregion

        #region 构造

        public ModbusASCIIProtocol()
        {
            _serialPort = new SerialPort();
        }

        #endregion

        #region 连接

        public bool Connect(string portName, int baudRate, Parity parity, int dataBits, StopBits stopBits, int slaveId)
        {
            bool result = false;
            lock (_lockObject)
            {
                try
                {
                    if (IsConnected)
                    {
                        Disconnect();
                    }
                    LogMessage?.Invoke($"正在连接串口 {portName}...");
                    _serialPort.PortName = portName;
                    _serialPort.BaudRate = baudRate;
                    _serialPort.Parity = parity;
                    _serialPort.DataBits = dataBits;
                    _serialPort.StopBits = stopBits;
                    _serialPort.ReadTimeout = _timeout;
                    _serialPort.WriteTimeout = _timeout;
                    _serialPort.Encoding = Encoding.ASCII;
                    _serialPort.NewLine = "\r\n";
                    _serialPort.RtsEnable = true;
                    _serialPort.DtrEnable = true;
                    _slaveId = slaveId;
                    _serialPort.Open();
                    ClearSerialBuffer();
                    LogMessage?.Invoke($"已成功连接到串口 {portName}");
                    ConnectionChanged?.Invoke(true);
                    result = true;
                }
                catch (Exception ex)
                {
                    LogMessage?.Invoke($"连接失败: {ex.Message}");
                    ConnectionChanged?.Invoke(false);
                }
            }
            return result;
        }

        public void Disconnect()
        {
            lock (_lockObject)
            {
                try
                {
                    if ((_serialPort != null) && _serialPort.IsOpen)
                    {
                        _serialPort.Close();
                        LogMessage?.Invoke("已断开串口连接");
                        ConnectionChanged?.Invoke(false);
                    }
                }
                catch (Exception ex)
                {
                    LogMessage?.Invoke($"断开连接时出错: {ex.Message}");
                }
            }
        }

        public int SlaveId
        {
            get
            {
                lock (_lockObject)
                {
                    return _slaveId;
                }
            }
        }

        public void SetSlaveId(int slaveId)
        {
            lock (_lockObject)
            {
                _slaveId = slaveId;
            }
        }

        #endregion

        #region 对外读写 API

        public double ReadConcentration()
        {
            return ReadHoldingUnit(ModbusRegisterMap.ConcAddr, ConcK, ModbusRegisterMap.ConcUnit);
        }

        public double ReadTemperature()
        {
            return ReadHoldingUnit(ModbusRegisterMap.TempAddr, TempK, ModbusRegisterMap.TempUnit);
        }

        public void SetUnit(double concK, double tempK)
        {
            ConcK = (concK > 0) ? concK : ModbusRegisterMap.ConcUnit;
            TempK = (tempK > 0) ? tempK : ModbusRegisterMap.TempUnit;
        }

        public short ReadRawAt(ushort address)
        {
            return ReadHoldingRaw(address);
        }

        /* 可选寄存器只发一帧。失败由调用方计数，满 3 次后不再读。 */
        public int TryReadOnce(ushort address, out short raw)
        {
            int ok;
            raw = 0;
            ok = 0;
            switch (IsConnected ? 1 : 0)
            {
                case 0:
                    return 0;
                default:
                    break;
            }
            lock (_lockObject)
            {
                try
                {
                    string pdu = $"{_slaveId:X2}03{address:X4}0001";
                    string response = SendFrame(pdu, ModbusRegisterMap.OptTimeoutMs);
                    switch (string.IsNullOrEmpty(response) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            raw = ParseSignedRegisterResponse(response);
                            ok = 1;
                            break;
                    }
                }
                catch
                {
                    ok = 0;
                }
            }
            return ok;
        }

        /* 可写寄存器导入：只发一帧。调用方最多试 3 次，失败则跳过。 */
        public int TryWriteOnce(ushort address, ushort value)
        {
            int ok;
            ok = 0;
            switch (IsConnected ? 1 : 0)
            {
                case 0:
                    return 0;
                default:
                    break;
            }
            lock (_lockObject)
            {
                try
                {
                    string pdu = $"{_slaveId:X2}06{address:X4}{value:X4}";
                    string asciiFrame = LRCHelper.BuildASCIIFrame(pdu);
                    string sentFrame = asciiFrame.Trim();
                    LogMessage?.Invoke($"[Tx] {sentFrame}");
                    ClearSerialBuffer();
                    _serialPort.Write(asciiFrame);
                    Thread.Sleep(10);
                    string response = ReadResponse(sentFrame, ModbusRegisterMap.WriteTimeoutMs);
                    switch (string.IsNullOrEmpty(response) ? 1 : 0)
                    {
                        case 1:
                            break;
                        default:
                            switch (sentFrame.Equals(response.Trim(), StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                            {
                                case 1:
                                    ok = 1;
                                    break;
                                default:
                                    break;
                            }
                            break;
                    }
                }
                catch
                {
                    ok = 0;
                }
            }
            return ok;
        }

        public (short rawValue, string hexValue) ReadZeroPointIntensity()
        {
            short raw = ReadHoldingRaw(ModbusRegisterMap.ZeroAddr);
            return (raw, raw.ToString("X4"));
        }

        public (int rawValue, string hexValue) ReadFullScaleIntensity()
        {
            int raw = (ushort)ReadHoldingRaw(ModbusRegisterMap.FullAddr);
            return (raw, raw.ToString("X4"));
        }

        public bool CalibrateZeroPoint()
        {
            return CalibrateZeroPoint(_slaveId);
        }

        public bool CalibrateZeroPoint(int slaveId)
        {
            bool result = false;
            lock (_lockObject)
            {
                _slaveId = slaveId;
                result = WriteSingleEchoUnlocked(ModbusRegisterMap.ZeroAddr, 0x0001, "零点校准成功");
            }
            return result;
        }

        public bool CalibrateFullScale(double gasConcentrationPPM)
        {
            return CalibrateFullScale(gasConcentrationPPM, _slaveId);
        }

        public bool CalibrateFullScale(double gasConcentrationPPM, int slaveId)
        {
            bool result = false;
            if (!IsConnected)
            {
                throw new InvalidOperationException("串口未连接");
            }
            lock (_lockObject)
            {
                _slaveId = slaveId;
                int retry = 0;
                while (retry < ModbusRegisterMap.MaxRetry)
                {
                    try
                    {
                        double current = ReadConcentrationUnlocked();
                        /* 通信设置满量程校准固定写 0054，不随 006A 改到 0073 或 0104/0105 */
                        ushort spanAddr = ModbusRegisterMap.FullAddr;
                        int fullScale = (ushort)ReadHoldingRawUnlocked(spanAddr);
                        if (Math.Abs(current) < 0.001)
                        {
                            throw new Exception("当前浓度值为0，无法进行满量程校准");
                        }
                        double spannew = (gasConcentrationPPM / current) * fullScale;
                        if ((spannew < 0.0) || (spannew > 65535.0))
                        {
                            throw new Exception("计算增益超出 0～65535");
                        }
                        int spannewInt = (int)Math.Round(spannew);
                        string spanHex = spannewInt.ToString("X4");
                        LogMessage?.Invoke($"满量程校准计算参数:");
                        LogMessage?.Invoke($"  从站: {slaveId}");
                        LogMessage?.Invoke($"  Span@0054");
                        LogMessage?.Invoke($"  标气浓度: {gasConcentrationPPM} ppm");
                        LogMessage?.Invoke($"  当前浓度: {current:F2}");
                        LogMessage?.Invoke($"  满量程强度: {fullScale} (0x{fullScale:X4})");
                        LogMessage?.Invoke($"  计算值spannew: {spannewInt} (0x{spanHex})");
                        result = WriteSingleEchoUnlocked(spanAddr, (ushort)spannewInt, "满量程校准成功");
                        break;
                    }
                    catch (Exception ex)
                    {
                        retry++;
                        LogMessage?.Invoke($"校准失败，重试 {retry}/{ModbusRegisterMap.MaxRetry}: {ex.Message}");
                        if (retry >= ModbusRegisterMap.MaxRetry)
                        {
                            result = false;
                            break;
                        }
                        Thread.Sleep(100);
                    }
                }
            }
            return result;
        }

        public string SendCustomMessage(string message)
        {
            string response = null;
            if (!IsConnected)
            {
                throw new InvalidOperationException("串口未连接");
            }
            lock (_lockObject)
            {
                try
                {
                    if (!message.StartsWith(":"))
                    {
                        message = ":" + message;
                    }
                    if (!message.EndsWith("\r\n"))
                    {
                        message += "\r\n";
                    }
                    LogMessage?.Invoke($"[Tx] {message.Trim()}");
                    ClearSerialBuffer();
                    _serialPort.Write(message);
                    response = ReadResponse(message.Trim());
                    if (!string.IsNullOrEmpty(response))
                    {
                        LogMessage?.Invoke($"[Rx] {response.Trim()}");
                    }
                }
                catch (Exception ex)
                {
                    LogMessage?.Invoke($"发送报文失败: {ex.Message}");
                    throw;
                }
            }
            return response;
        }

        public int ReadHoldingRegister(ushort address)
        {
            return ReadHoldingRaw(address);
        }

        public void WriteSingleRegister(ushort address, ushort value)
        {
            if (!WriteSingleEcho(address, value, $"写入寄存器 0x{address:X4} 成功"))
            {
                throw new TimeoutException($"写入寄存器 0x{address:X4} 失败");
            }
        }

        public int? ScanDeviceAddress(int startAddr = 1, int endAddr = 247)
        {
            int? found = null;
            if (!IsConnected)
            {
                throw new InvalidOperationException("串口未连接");
            }
            lock (_lockObject)
            {
                int addr;
                for (addr = startAddr; addr <= endAddr; addr++)
                {
                    try
                    {
                        string message = $"{addr:X2}03{ModbusRegisterMap.ConcAddr:X4}0001";
                        string asciiFrame = LRCHelper.BuildASCIIFrame(message);
                        LogMessage?.Invoke($"[扫描] 尝试地址 {addr} ...");
                        ClearSerialBuffer();
                        _serialPort.Write(asciiFrame);
                        Thread.Sleep(50);
                        string response = ReadResponse(asciiFrame.Trim());
                        if (string.IsNullOrEmpty(response))
                        {
                            continue;
                        }
                        string expectedStart = $":{addr:X2}03";
                        if (!response.Trim().StartsWith(expectedStart, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        try
                        {
                            short raw = ParseSignedRegisterResponse(response);
                            LogMessage?.Invoke($"[扫描] 成功! 地址 {addr} 返回数据: {raw}");
                            found = addr;
                            break;
                        }
                        catch
                        {
                            LogMessage?.Invoke($"[扫描] 地址 {addr} 响应格式无效，继续...");
                        }
                    }
                    catch (Exception ex)
                    {
                        LogMessage?.Invoke($"[扫描] 地址 {addr} 异常: {ex.Message}");
                    }
                }
            }
            return found;
        }

        public void SetTimeout(int timeout)
        {
            _timeout = timeout;
            if (_serialPort != null)
            {
                _serialPort.ReadTimeout = timeout;
                _serialPort.WriteTimeout = timeout;
            }
        }

        public static string[] GetAvailablePorts()
        {
            string[] r = new string[0];
            try
            {
                r = SerialPort.GetPortNames();
            }
            catch
            {
                r = new string[0];
            }
            return r;
        }

        #endregion

        #region 内部模板方法

        private double ReadHoldingUnit(ushort address, double k, double def)
        {
            short raw;
            double u;
            raw = ReadHoldingRaw(address);
            u = (k > 0) ? k : def;
            return raw * u;
        }

        private short ReadHoldingRaw(ushort address)
        {
            short result = 0;
            if (!IsConnected)
            {
                throw new InvalidOperationException("串口未连接");
            }
            lock (_lockObject)
            {
                result = ReadHoldingRawUnlocked(address);
            }
            return result;
        }

        private short ReadHoldingRawUnlocked(ushort address)
        {
            short result = 0;
            int retry = 0;
            Exception last = null;
            while (retry < ModbusRegisterMap.MaxRetry)
            {
                try
                {
                    string pdu = $"{_slaveId:X2}03{address:X4}0001";
                    string response = SendFrame(pdu, ModbusRegisterMap.MainTimeoutMs);
                    if (string.IsNullOrEmpty(response))
                    {
                        retry++;
                        LogMessage?.Invoke($"无响应，重试 {retry}/{ModbusRegisterMap.MaxRetry}");
                        Thread.Sleep(100);
                        continue;
                    }
                    result = ParseSignedRegisterResponse(response);
                    last = null;
                    break;
                }
                catch (Exception ex)
                {
                    last = ex;
                    retry++;
                    LogMessage?.Invoke($"读取失败，重试 {retry}/{ModbusRegisterMap.MaxRetry}: {ex.Message}");
                    if (retry >= ModbusRegisterMap.MaxRetry)
                    {
                        break;
                    }
                    Thread.Sleep(100);
                }
            }
            if (last != null)
            {
                throw last;
            }
            if (retry >= ModbusRegisterMap.MaxRetry && result == 0 && last == null)
            {
                // 重试耗尽且一直无响应，视为通信失败，不返回假数据
                throw new TimeoutException($"寄存器 0x{address:X4} 读取超时，重试 {ModbusRegisterMap.MaxRetry} 次均无响应");
            }
            return result;
        }

        private double ReadConcentrationUnlocked()
        {
            short raw;
            double u;
            raw = ReadHoldingRawUnlocked(ModbusRegisterMap.ConcAddr);
            u = (ConcK > 0) ? ConcK : ModbusRegisterMap.ConcUnit;
            return raw * u;
        }

        private bool WriteSingleEcho(ushort address, ushort value, string okMsg)
        {
            bool result = false;
            if (!IsConnected)
            {
                throw new InvalidOperationException("串口未连接");
            }
            lock (_lockObject)
            {
                result = WriteSingleEchoUnlocked(address, value, okMsg);
            }
            return result;
        }

        private bool WriteSingleEchoUnlocked(ushort address, ushort value, string okMsg)
        {
            bool result = false;
            int retry = 0;
            while (retry < ModbusRegisterMap.MaxRetry)
            {
                try
                {
                    string pdu = $"{_slaveId:X2}06{address:X4}{value:X4}";
                    string asciiFrame = LRCHelper.BuildASCIIFrame(pdu);
                    string sentFrame = asciiFrame.Trim();
                    LogMessage?.Invoke($"[Tx] {sentFrame}");
                    ClearSerialBuffer();
                    _serialPort.Write(asciiFrame);
                    Thread.Sleep(10);
                    string response = ReadResponse(sentFrame, ModbusRegisterMap.WriteTimeoutMs);
                    if (string.IsNullOrEmpty(response))
                    {
                        retry++;
                        LogMessage?.Invoke($"无响应，重试 {retry}/{ModbusRegisterMap.MaxRetry}");
                        Thread.Sleep(100);
                        continue;
                    }
                    string received = response.Trim();
                    LogMessage?.Invoke($"[Rx] {received}");
                    if (sentFrame.Equals(received, StringComparison.OrdinalIgnoreCase))
                    {
                        LogMessage?.Invoke(okMsg);
                        result = true;
                        break;
                    }
                    throw new Exception($"响应与发送指令不一致\n发送: {sentFrame}\n接收: {received}");
                }
                catch (Exception ex)
                {
                    retry++;
                    LogMessage?.Invoke($"写入失败，重试 {retry}/{ModbusRegisterMap.MaxRetry}: {ex.Message}");
                    if (retry >= ModbusRegisterMap.MaxRetry)
                    {
                        result = false;
                        break;
                    }
                    Thread.Sleep(100);
                }
            }
            return result;
        }

        private string SendFrame(string pdu)
        {
            return SendFrame(pdu, 1500);
        }

        private string SendFrame(string pdu, int timeoutMs)
        {
            string asciiFrame = LRCHelper.BuildASCIIFrame(pdu);
            LogMessage?.Invoke($"[Tx] {asciiFrame.Trim()}");
            ClearSerialBuffer();
            _serialPort.Write(asciiFrame);
            Thread.Sleep(10);
            string response = ReadResponse(asciiFrame.Trim(), timeoutMs);
            if (!string.IsNullOrEmpty(response))
            {
                LogMessage?.Invoke($"[Rx] {response.Trim()}");
            }
            return response;
        }

        private string ReadResponse(string sentFrame = null)
        {
            return ReadResponse(sentFrame, 1500);
        }

        private string ReadResponse(string sentFrame, int timeoutMs)
        {
            DateTime startTime = DateTime.Now;
            StringBuilder responseBuilder = new StringBuilder();
            int readTimeout = (timeoutMs > 0) ? timeoutMs : 1500;
            const int interByteTimeout = 100;
            bool isEchoDetected = false;
            string result = null;

            try
            {
                bool frameStarted = false;
                DateTime lastByteTime = DateTime.Now;
                int frameCount = 0;

                while ((DateTime.Now - startTime).TotalMilliseconds < readTimeout)
                {
                    if (_serialPort.BytesToRead > 0)
                    {
                        int byteData = _serialPort.ReadByte();
                        if (byteData == -1)
                        {
                            continue;
                        }
                        char c = (char)byteData;
                        lastByteTime = DateTime.Now;
                        if (!frameStarted)
                        {
                            if (c == ':')
                            {
                                frameStarted = true;
                                responseBuilder.Clear();
                                responseBuilder.Append(c);
                            }
                        }
                        else
                        {
                            responseBuilder.Append(c);
                            if ((c == '\n') || responseBuilder.ToString().Contains("\n"))
                            {
                                string completeFrame = NormalizeFrame(responseBuilder.ToString());
                                frameCount++;
                                if (IsEcho(frameCount, sentFrame, completeFrame))
                                {
                                    LogMessage?.Invoke($"[Echo] {completeFrame.Trim()}");
                                    isEchoDetected = true;
                                    frameStarted = false;
                                    responseBuilder.Clear();
                                    continue;
                                }
                                result = completeFrame;
                                break;
                            }
                            if ((responseBuilder.Length > 20) && (responseBuilder.Length >= 11))
                            {
                                string possible = responseBuilder.ToString();
                                if (possible.EndsWith("."))
                                {
                                    possible = possible.TrimEnd('.');
                                }
                                string completeFrame = possible + "\r\n";
                                frameCount++;
                                if (IsEcho(frameCount, sentFrame, completeFrame))
                                {
                                    LogMessage?.Invoke($"[Echo] {completeFrame.Trim()}");
                                    isEchoDetected = true;
                                    frameStarted = false;
                                    responseBuilder.Clear();
                                    continue;
                                }
                                result = completeFrame;
                                break;
                            }
                        }
                    }
                    else
                    {
                        if (frameStarted && ((DateTime.Now - lastByteTime).TotalMilliseconds > interByteTimeout))
                        {
                            string incomplete = responseBuilder.ToString().TrimEnd('.', ' ', '\r', '\n');
                            if (incomplete.StartsWith(":") && (incomplete.Length >= 11))
                            {
                                string completeFrame = incomplete + "\r\n";
                                frameCount++;
                                if (IsEcho(frameCount, sentFrame, completeFrame))
                                {
                                    LogMessage?.Invoke($"[Echo] {completeFrame.Trim()}");
                                    isEchoDetected = true;
                                    frameStarted = false;
                                    responseBuilder.Clear();
                                    continue;
                                }
                                result = completeFrame;
                            }
                            break;
                        }
                        Thread.Sleep(5);
                    }
                }

                if ((result == null) && frameStarted && (responseBuilder.Length >= 11))
                {
                    string incomplete = responseBuilder.ToString().TrimEnd('.', ' ', '\r', '\n');
                    if (incomplete.StartsWith(":"))
                    {
                        string completeFrame = incomplete + "\r\n";
                        frameCount++;
                        if (IsEcho(frameCount, sentFrame, completeFrame))
                        {
                            LogMessage?.Invoke($"[Echo] {completeFrame.Trim()}");
                        }
                        else if (!isEchoDetected || (frameCount > 1))
                        {
                            result = completeFrame;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"读取响应时异常: {ex.Message}");
            }
            return result;
        }

        private static string NormalizeFrame(string currentFrame)
        {
            currentFrame = currentFrame.TrimEnd('\r', '\n', '.', ' ');
            if (!currentFrame.StartsWith(":"))
            {
                currentFrame = ":" + currentFrame;
            }
            return currentFrame + "\r\n";
        }

        private static bool IsEcho(int frameCount, string sentFrame, string completeFrame)
        {
            bool echo = false;
            if ((frameCount == 1) && (sentFrame != null) &&
                completeFrame.Trim().Equals(sentFrame, StringComparison.OrdinalIgnoreCase))
            {
                echo = true;
            }
            return echo;
        }

        private short ParseSignedRegisterResponse(string response)
        {
            if (string.IsNullOrEmpty(response) || !response.StartsWith(":"))
            {
                throw new FormatException("响应格式错误");
            }
            string cleanResponse = response.Trim();
            if (cleanResponse.Length < 5)
            {
                throw new FormatException("响应长度不足");
            }
            string dataWithLRC = cleanResponse.Substring(1);
            if (!LRCHelper.VerifyLRC(dataWithLRC))
            {
                throw new FormatException("LRC校验失败");
            }
            string data = dataWithLRC.Substring(0, dataWithLRC.Length - 2);
            if (data.Length < 8)
            {
                throw new FormatException("响应数据长度不足");
            }
            byte functionCode = byte.Parse(data.Substring(2, 2), NumberStyles.HexNumber);
            if (functionCode != 0x03)
            {
                throw new FormatException($"错误的功能码: {functionCode:X2}，期望: 03");
            }
            string valueHex = data.Substring(6, 4);
            return short.Parse(valueHex, NumberStyles.HexNumber);
        }

        private void ClearSerialBuffer()
        {
            try
            {
                int i;
                for (i = 0; i < 3; i++)
                {
                    if (_serialPort.BytesToRead > 0)
                    {
                        _serialPort.ReadExisting();
                    }
                    Thread.Sleep(10);
                }
                _serialPort.DiscardInBuffer();
                _serialPort.DiscardOutBuffer();
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"清空缓冲区时出错: {ex.Message}");
            }
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing && (_serialPort != null))
                {
                    try
                    {
                        if (_serialPort.IsOpen)
                        {
                            _serialPort.Close();
                        }
                    }
                    catch
                    {
                    }
                    _serialPort.Dispose();
                    _serialPort = null;
                }
                _disposed = true;
            }
        }

        ~ModbusASCIIProtocol()
        {
            Dispose(false);
        }

        #endregion
    }
}
