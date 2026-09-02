using System;
using System.Collections.Generic;
using System.Linq;

namespace ModbusASCIIClient
{
    /// <summary>
    /// 滤波算法接口
    /// </summary>
    public interface IFilter               //定义滤波算法的通用接口
    {
        string Name { get; }               //返回滤波器的名称和参数信息
        double Process(double newValue);    //输入原始值，返回滤波后的值
        void Reset();                      //清空历史数据
        FilterPerformance GetPerformance(); //获取性能统计数据
    }

    /// <summary>
    /// 滤波性能统计
    /// </summary>
    public class FilterPerformance
    {
        public int DataCount { get; set; }    //数据数量
        public double Mean { get; set; }     //平均值
        public double Variance { get; set; }  //方差
        public double StdDev { get; set; }    //标准差
        public double MaxDeviation { get; set; }  //最大偏差，滤波值与原始值的最大差异
        public double ResponseTimeMs { get; set; } //响应时间，两次处理的时间间隔
        public double ProcessingTimeMs { get; set; } //单次处理时间

        public override string ToString()    //输出性能统计信息
        {
            return $"均值: {Mean:F4}, 方差: {Variance:F6}, 标准差: {StdDev:F4}, " +
                   $"最大偏差: {MaxDeviation:F4}, 响应时间: {ResponseTimeMs:F2}ms";
        }
    }

    /// <summary>
    /// 移动中值滤波 + 一阶滞后滤波    （ 中值滤波去除脉冲噪声，再进行一阶滞后滤波平滑处理）
    /// </summary>
    public class MedianExponentialFilter : IFilter
    {
        private readonly int _windowSize;            // 中值滤波的窗口大小（只读）
        private readonly double _alpha;             //一阶滞后滤波的权重系数α（只读）
        private readonly Queue<double> _window;     //用于存储窗口数据的队列
        private double _filteredValue;             //当前的滤波结果
        private FilterPerformance _performance;    //性能统计对象
        private DateTime _lastProcessTime;        //上次处理时间，用于计算响应时间
        private double _sum;                     //累加和，用于计算均值  
        private double _sumSquares;              //平方和，用于计算方差
        private double _maxDeviation;            //最大偏差记录

        public string Name => $"移动中值+一阶滞后(窗口:{_windowSize}, α:{_alpha:F2})";  //实现接口的Name属性，显示滤波器类型和参数

        public MedianExponentialFilter(int windowSize = 3, double alpha = 0.2)   //构造函数，设置默认参数：窗口大小3，α=0.2
        {
            _windowSize = windowSize;                                 
            _alpha = Math.Max(0.01, Math.Min(1.0, alpha));             //限制α在0.01-1.0之间，防止溢出
            _window = new Queue<double>(windowSize);
            _filteredValue = 0;
            _performance = new FilterPerformance();
            _lastProcessTime = DateTime.Now;
        }

        public double Process(double newValue)                   //记录处理开始时间
        {
            DateTime startTime = DateTime.Now;

            // 1. 中值滤波
            _window.Enqueue(newValue);                        //将新值加入队列
            if (_window.Count > _windowSize)                  //如果队列超过窗口大小，移除最早的数据
                _window.Dequeue();

            double medianValue;                           
            
            if (_window.Count > 0)          //对窗口内数据排序取中值
            {
                var sortedValues = _window.OrderBy(x => x).ToList();
                medianValue = sortedValues[sortedValues.Count / 2];
            }
            else
            {
                medianValue = newValue;
            }

            // 2. 一阶滞后滤波
            if (Math.Abs(_filteredValue) < 1e-10)        //如果滤波值接近0（初始状态），直接用中值
                _filteredValue = medianValue; 
            else                                    //否则应用一阶滞后滤波公式：y(k) = α*x(k) + (1-α)*y(k-1)
                _filteredValue = _alpha * medianValue + (1 - _alpha) * _filteredValue;  

            // 3. 更新性能统计
            UpdatePerformance(newValue, _filteredValue, startTime);    //更新统计信息并返回滤波结果

            return _filteredValue;
        }

        private void UpdatePerformance(double rawValue, double filteredValue, DateTime startTime)
        {
            double deviation = Math.Abs(filteredValue - rawValue);   //滤波值减原始值的绝对值
            _maxDeviation = Math.Max(_maxDeviation, deviation);      //计算当前偏差，更新最大偏差

            _sum += filteredValue;                                 //滤波值累计和
            _sumSquares += filteredValue * filteredValue;           //滤波值平方和
            _performance.DataCount++;                              //更新数据计数

            double mean = _sum / _performance.DataCount;            //滤波值平均数
            double variance = (_sumSquares / _performance.DataCount) - (mean * mean);   //方差

            _performance.Mean = mean;
            _performance.Variance = Math.Max(0, variance);
            _performance.StdDev = Math.Sqrt(_performance.Variance);
            _performance.MaxDeviation = _maxDeviation;
            _performance.ProcessingTimeMs = (DateTime.Now - startTime).TotalMilliseconds;
            _performance.ResponseTimeMs = (DateTime.Now - _lastProcessTime).TotalMilliseconds;
            _lastProcessTime = DateTime.Now;
        }

        //重置方法清空所有状态，性能获取方法返回统计对象
        public void Reset()
        {
            _window.Clear();
            _filteredValue = 0;
            _performance = new FilterPerformance();
            _sum = 0;
            _sumSquares = 0;
            _maxDeviation = 0;
            _lastProcessTime = DateTime.Now;
        }

        public FilterPerformance GetPerformance() => _performance;
    }

    /// <summary>
    /// 卡尔曼滤波
    /// </summary>
    public class KalmanFilter : IFilter
    {
        private double _q; // 过程噪声协方差
        private double _r; // 测量噪声协方差
        private double _x; // 估计值
        private double _p; // 估计误差协方差
        private double _k; // 卡尔曼增益
        private FilterPerformance _performance;
        private DateTime _lastProcessTime;
        private double _sum;
        private double _sumSquares;
        private double _maxDeviation;  ////最大偏差记录

        public string Name => $"卡尔曼滤波(Q:{_q:E1}, R:{_r:E1})";  //使用科学计数法显示噪声参数
       
        //
        //默认q=0.0001（过程噪声小），r=0.1（测量噪声相对较大），初始不确定性设为1。
        public KalmanFilter(double q = 1e-4, double r = 1e-1)
        {
            _q = q;
            _r = r;
            _x = 0;
            _p = 1; // 初始估计误差协方差
            _performance = new FilterPerformance();
            _lastProcessTime = DateTime.Now;
        }

        public double Process(double newValue)
        {
            DateTime startTime = DateTime.Now;

            // 预测
            double xTemp = _x;                        // 状态预测 （假设系统不变），_x为预测估计值
            double pTemp = _p + _q;                   // 协方差预测（增加过程噪声）

            // 更新
            _k = pTemp / (pTemp + _r);                // 计算卡尔曼增益
            _x = xTemp + _k * (newValue - xTemp);     // 更新状态估计
            _p = (1 - _k) * pTemp;                   //更新协方差估计

            // 更新性能统计
            UpdatePerformance(newValue, _x, startTime);

            return _x;
        }

        private void UpdatePerformance(double rawValue, double filteredValue, DateTime startTime)
        {
            double deviation = Math.Abs(filteredValue - rawValue);
            _maxDeviation = Math.Max(_maxDeviation, deviation);

            _sum += filteredValue;
            _sumSquares += filteredValue * filteredValue;
            _performance.DataCount++;

            double mean = _sum / _performance.DataCount;
            double variance = (_sumSquares / _performance.DataCount) - (mean * mean);

            _performance.Mean = mean;
            _performance.Variance = Math.Max(0, variance);
            _performance.StdDev = Math.Sqrt(_performance.Variance);
            _performance.MaxDeviation = _maxDeviation;
            _performance.ProcessingTimeMs = (DateTime.Now - startTime).TotalMilliseconds;
            _performance.ResponseTimeMs = (DateTime.Now - _lastProcessTime).TotalMilliseconds;
            _lastProcessTime = DateTime.Now;
        }

        public void Reset()
        {
            _x = 0;
            _p = 1;
            _performance = new FilterPerformance();
            _sum = 0;
            _sumSquares = 0;
            _maxDeviation = 0;
            _lastProcessTime = DateTime.Now;
        }

        public FilterPerformance GetPerformance() => _performance;

        // 参数设置方法
        public void SetParameters(double q, double r)
        {
            _q = Math.Max(1e-10, q);
            _r = Math.Max(1e-10, r);
        }
    }


    /// <summary>
    /// 中值滤波预处理 + 卡尔曼滤波
    /// 两级滤波，先用中值滤波去除脉冲噪声，再用卡尔曼滤波进行最优估
    /// </summary>
    public class MedianKalmanFilter : IFilter
    {
        private int _windowSize;          
        private double _q;    // 过程噪声协方差            
        private double _r;    // 测量噪声协方差            
        private readonly Queue<double> _medianWindow;
        private double _x; // 卡尔曼估计值
        private double _p; // 卡尔曼估计误差协方差
        private double _k; // 卡尔曼增益
        private FilterPerformance _performance;
        private DateTime _lastProcessTime;
        private double _sum;
        private double _sumSquares;
        private double _maxDeviation;

        public string Name => $"中值+卡尔曼(窗口:{_windowSize}, Q:{_q:E1}, R:{_r:E1})";

        public MedianKalmanFilter(int windowSize = 3, double q = 1e-4, double r = 1e-1)
        {
            _windowSize = windowSize;
            _q = q;
            _r = r;
            _medianWindow = new Queue<double>(windowSize);
            _x = 0;
            _p = 1;
            _performance = new FilterPerformance();
            _lastProcessTime = DateTime.Now;
        }

        public double Process(double newValue)
        {
            DateTime startTime = DateTime.Now;

            // 1. 中值滤波预处理
            _medianWindow.Enqueue(newValue);
            if (_medianWindow.Count > _windowSize)
                _medianWindow.Dequeue();

            double medianValue;
            if (_medianWindow.Count > 0)
            {
                var sortedValues = _medianWindow.OrderBy(x => x).ToList();
                medianValue = sortedValues[sortedValues.Count / 2];
            }
            else
            {
                medianValue = newValue;
            }

            // 2. 卡尔曼滤波
            double xTemp = _x; // 状态预测
            double pTemp = _p + _q; // 协方差预测

            _k = pTemp / (pTemp + _r); // 卡尔曼增益
            _x = xTemp + _k * (medianValue - xTemp);
            _p = (1 - _k) * pTemp;

            // 3. 更新性能统计
            UpdatePerformance(newValue, _x, startTime);

            return _x;
        }

        private void UpdatePerformance(double rawValue, double filteredValue, DateTime startTime)
        {
            double deviation = Math.Abs(filteredValue - rawValue);
            _maxDeviation = Math.Max(_maxDeviation, deviation);

            _sum += filteredValue;
            _sumSquares += filteredValue * filteredValue;
            _performance.DataCount++;

            double mean = _sum / _performance.DataCount;
            double variance = (_sumSquares / _performance.DataCount) - (mean * mean);

            _performance.Mean = mean;
            _performance.Variance = Math.Max(0, variance);
            _performance.StdDev = Math.Sqrt(_performance.Variance);
            _performance.MaxDeviation = _maxDeviation;
            _performance.ProcessingTimeMs = (DateTime.Now - startTime).TotalMilliseconds;
            _performance.ResponseTimeMs = (DateTime.Now - _lastProcessTime).TotalMilliseconds;
            _lastProcessTime = DateTime.Now;
        }

        public void Reset()
        {
            _medianWindow.Clear();
            _x = 0;
            _p = 1;
            _performance = new FilterPerformance();
            _sum = 0;
            _sumSquares = 0;
            _maxDeviation = 0;
            _lastProcessTime = DateTime.Now;
        }

        public FilterPerformance GetPerformance() => _performance;

        // 参数设置方法
        public void SetParameters(int windowSize, double q, double r)
        {
            _windowSize = windowSize; 
            _medianWindow.Clear();
            _q = Math.Max(1e-10, q);   
            _r = Math.Max(1e-10, r);   
        }
    }
}