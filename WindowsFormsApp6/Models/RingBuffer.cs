using System;
using System.Collections.Generic;

namespace ModbusASCIIClient.Models
{
    // ==================== 区域：定长环形缓冲 ====================
    public sealed class RingBuffer<T>
    {
        #region 常量与字段

        private readonly T[] _buf;
        private readonly int _cap;
        private int _head;
        private int _count;

        #endregion

        #region 属性

        public int Count
        {
            get { return _count; }
        }

        public int Capacity
        {
            get { return _cap; }
        }

        public T this[int index]
        {
            get
            {
                if ((index < 0) || (index >= _count))
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }
                return _buf[(_head + index) % _cap];
            }
        }

        #endregion

        #region 构造

        public RingBuffer(int capacity)
        {
            if (capacity < 1)
            {
                capacity = 1;
            }
            _cap = capacity;
            _buf = new T[capacity];
            _head = 0;
            _count = 0;
        }

        #endregion

        #region 对外方法

        public void Add(T item)
        {
            if (_count < _cap)
            {
                _buf[(_head + _count) % _cap] = item;
                _count++;
            }
            else
            {
                _buf[_head] = item;
                _head = (_head + 1) % _cap;
            }
        }

        public T Last()
        {
            T result = default(T);
            if (_count > 0)
            {
                result = this[_count - 1];
            }
            return result;
        }

        public void SetLast(T item)
        {
            if (_count > 0)
            {
                int idx = (_head + _count - 1) % _cap;
                _buf[idx] = item;
            }
        }

        public void Clear()
        {
            _head = 0;
            _count = 0;
            Array.Clear(_buf, 0, _cap);
        }

        public List<T> ToList()
        {
            List<T> list = new List<T>(_count);
            int i;
            for (i = 0; i < _count; i++)
            {
                list.Add(this[i]);
            }
            return list;
        }

        #endregion
    }
}
