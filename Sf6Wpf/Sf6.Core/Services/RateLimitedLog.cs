using System;
using System.Collections.Generic;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：日志限流 ====================
    /* 同一 key 在窗口内只打一次，避免串口失败刷屏。 */
    public sealed class RateLimitedLog
    {
        #region 字段

        private readonly Action<string> _sink;
        private readonly Dictionary<string, DateTime> _lastHit = new Dictionary<string, DateTime>();
        private readonly object _lockObj = new object();
        private readonly int _windowMs;

        #endregion

        #region 构造

        public RateLimitedLog(Action<string> sink, int windowMs = 2000)
        {
            _sink = sink;
            _windowMs = windowMs;
        }

        #endregion

        #region 对外方法

        public void Log(string message)
        {
            _sink?.Invoke(message);
        }

        public void LogThrottled(string key, string message)
        {
            bool allow = false;
            DateTime now = DateTime.Now;
            lock (_lockObj)
            {
                DateTime last;
                if (!_lastHit.TryGetValue(key, out last) || (now - last).TotalMilliseconds >= _windowMs)
                {
                    _lastHit[key] = now;
                    allow = true;
                }
            }
            if (allow)
            {
                _sink?.Invoke(message);
            }
        }

        #endregion
    }
}
