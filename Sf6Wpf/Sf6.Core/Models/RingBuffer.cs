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
            set
            {
                if ((index < 0) || (index >= _count))
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }
                _buf[(_head + index) % _cap] = value;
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

        /* 满员覆盖最旧元素，O(1) 追加。 */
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

        /* 保留 [start, endExclusive)，用于图表按段删除。 */
        public void KeepRange(int start, int endExclusive)
        {
            int n;
            int i;
            int keep;
            T[] tmp;
            n = _count;
            start = (start < 0) ? 0 : start;
            endExclusive = (endExclusive > n) ? n : endExclusive;
            switch ((start >= endExclusive) ? 1 : 0)
            {
                case 1:
                    Clear();
                    return;
                default:
                    break;
            }
            switch (((start == 0) && (endExclusive == n)) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            keep = endExclusive - start;
            tmp = new T[keep];
            for (i = 0; i < keep; i++)
            {
                tmp[i] = this[start + i];
            }
            _head = 0;
            _count = keep;
            Array.Clear(_buf, 0, _cap);
            for (i = 0; i < keep; i++)
            {
                _buf[i] = tmp[i];
            }
        }

        /* 删掉一个下标，其余点的数值和顺序不变。 */
        public void DropAt(int index)
        {
            int n;
            int i;
            int k;
            T[] tmp;
            n = _count;
            switch ((index < 0) || (index >= n) ? 1 : 0)
            {
                case 1:
                    return;
                default:
                    break;
            }
            switch (n == 1 ? 1 : 0)
            {
                case 1:
                    Clear();
                    return;
                default:
                    break;
            }
            tmp = new T[n - 1];
            k = 0;
            for (i = 0; i < n; i++)
            {
                switch (i == index ? 1 : 0)
                {
                    case 1:
                        break;
                    default:
                        tmp[k] = this[i];
                        k++;
                        break;
                }
            }
            _head = 0;
            _count = k;
            Array.Clear(_buf, 0, _cap);
            for (i = 0; i < k; i++)
            {
                _buf[i] = tmp[i];
            }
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

        /* 拷贝到已有数组，返回实际点数，供图表复用缓冲。 */
        public int CopyTo(T[] dst)
        {
            int n;
            int i;
            n = 0;
            switch (dst == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    n = (_count < dst.Length) ? _count : dst.Length;
                    for (i = 0; i < n; i++)
                    {
                        dst[i] = this[i];
                    }
                    break;
            }
            return n;
        }

        /* 只拷贝尾部 last 点，用于限长绘图。 */
        public int CopyTail(T[] dst, int last)
        {
            int n;
            int start;
            int i;
            n = 0;
            switch ((dst == null) || (last <= 0) ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    n = (_count < last) ? _count : last;
                    if (n > dst.Length)
                    {
                        n = dst.Length;
                    }
                    start = _count - n;
                    for (i = 0; i < n; i++)
                    {
                        dst[i] = this[start + i];
                    }
                    break;
            }
            return n;
        }

        #endregion
    }
}
