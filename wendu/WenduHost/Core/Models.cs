using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace WenduHost
{
    public sealed class PortVm : INotifyPropertyChanged
    {
        public readonly object Gate = new object();
        public bool HasSample;
        public double T;
        public double R;
        public double V;
        public int Adc;
        public bool HasR;
        public bool HasV;
        public bool HasAdc;
        public bool HasCoef;
        public double R0;
        public double A;
        public double B;
        public string LiveStatus = "未连接";
        public string LiveFeedback = "";
        public int Fail;
        public bool LinkUp;
        public int LiveAddr = -1;
        public readonly List<DateTime> Times = new List<DateTime>();
        public readonly List<double> Temps = new List<double>();

        public string ColorHex { get; set; } = "#00789C";

        string _portName = "";
        string _addr = "01";
        string _model = "PT100";
        int _baud = 9600;
        string _status = "未连接";
        string _tempText = "—";
        string _rText = "—";
        string _vText = "—";
        string _adcText = "—";
        string _r0Text = "—";
        string _aText = "—";
        string _bText = "—";
        string _feedback = "";
        bool _connected;

        public event PropertyChangedEventHandler PropertyChanged;

        public string PortName { get { return _portName; } set { Set(ref _portName, value); } }
        public string Addr { get { return _addr; } set { Set(ref _addr, value); } }
        public string Model { get { return _model; } set { Set(ref _model, value); } }
        public int Baud { get { return _baud; } set { Set(ref _baud, value); } }
        public string Status { get { return _status; } set { Set(ref _status, value); } }
        public string TempText { get { return _tempText; } set { Set(ref _tempText, value); } }
        public string RText { get { return _rText; } set { Set(ref _rText, value); } }
        public string VText { get { return _vText; } set { Set(ref _vText, value); } }
        public string AdcText { get { return _adcText; } set { Set(ref _adcText, value); } }
        public string R0Text { get { return _r0Text; } set { Set(ref _r0Text, value); } }
        public string AText { get { return _aText; } set { Set(ref _aText, value); } }
        public string BText { get { return _bText; } set { Set(ref _bText, value); } }
        public string Feedback { get { return _feedback; } set { Set(ref _feedback, value); } }
        public bool Connected { get { return _connected; } set { Set(ref _connected, value); } }

        public string ModelKey()
        {
            string s;
            s = (Model ?? "").Trim();
            if (s.Length == 0)
            {
                return "PT100";
            }
            return s;
        }

        void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public sealed class CorrRecord
    {
        public string Id { get; set; } = "";
        public string At { get; set; } = "";
        public string Model { get; set; } = "";
        public string Port { get; set; } = "";
        public string Addr { get; set; } = "";
        public bool HasTemp { get; set; }
        public double Temp { get; set; }
        public bool HasBefore { get; set; }
        public double BeforeR0 { get; set; }
        public double BeforeA { get; set; }
        public double BeforeB { get; set; }
        public double R0 { get; set; }
        public double A { get; set; }
        public double B { get; set; }
        public bool HasBack { get; set; }
        public double BackR0 { get; set; }
        public double BackA { get; set; }
        public double BackB { get; set; }
        public bool Ok { get; set; }
        public string Feedback { get; set; } = "";
        public string Note { get; set; } = "";
        public string Reply { get; set; } = "";
        public string RecipeId { get; set; } = "";

        [JsonIgnore]
        public string ResultText
        {
            get { return string.IsNullOrEmpty(Feedback) ? (Ok ? "回读一致" : "") : Feedback; }
        }

        [JsonIgnore]
        public string R0Text { get { return R0.ToString("0.0000", CultureInfo.InvariantCulture); } }
        [JsonIgnore]
        public string AText { get { return A.ToString("0.0000000", CultureInfo.InvariantCulture); } }
        [JsonIgnore]
        public string BText { get { return B.ToString("0.0000000000", CultureInfo.InvariantCulture); } }
        [JsonIgnore]
        public string BackR0Text { get { return HasBack ? BackR0.ToString("0.0000", CultureInfo.InvariantCulture) : "—"; } }
        [JsonIgnore]
        public string BackAText { get { return HasBack ? BackA.ToString("0.0000000", CultureInfo.InvariantCulture) : "—"; } }
        [JsonIgnore]
        public string BackBText { get { return HasBack ? BackB.ToString("0.0000000000", CultureInfo.InvariantCulture) : "—"; } }
    }

    public sealed class JobResult
    {
        public bool Done;
        public bool Ok;
        public string Feedback = "";
        public bool HasTemp;
        public double Temp;
        public bool HasBefore;
        public double BeforeR0;
        public double BeforeA;
        public double BeforeB;
        public double R0;
        public double A;
        public double B;
        public bool HasBack;
        public double BackR0;
        public double BackA;
        public double BackB;
        public string Reply = "";
        public bool Saved;
        public bool HasNewAddr;
        public int NewAddr;

        public static JobResult Fail(string feedback, string reply)
        {
            JobResult r;
            r = new JobResult();
            r.Done = true;
            r.Feedback = feedback;
            r.Reply = reply ?? "";
            return r;
        }
    }

    public sealed class BatchVm : INotifyPropertyChanged
    {
        bool _pick = true;
        string _status = "";
        public string PortName { get; set; } = "";
        public string Addr { get; set; } = "";
        public string Model { get; set; } = "";
        public bool Linked { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        public bool Pick
        {
            get { return _pick; }
            set
            {
                if (_pick == value)
                {
                    return;
                }
                _pick = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Pick)));
            }
        }

        public string Status
        {
            get { return _status; }
            set
            {
                if (_status == value)
                {
                    return;
                }
                _status = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
            }
        }
    }

    public sealed class FeedbackBrushConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string s;
            s = value as string ?? "";
            if (s.Contains("不一致") || s.Contains("超时") || s.Contains("未确认") || s.Contains("无应答") || s.Contains("失败") || s.Contains("占用") || s.Contains("未存"))
            {
                return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xC4, 0x3A, 0x34));
            }
            if (s.Contains("一致") || s.Contains("已读取") || s.Contains("地址已改") || s.Contains("已恢复"))
            {
                return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x2E, 0x7D, 0x57));
            }
            return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x20, 0x2B, 0x36));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return System.Windows.Data.Binding.DoNothing;
        }
    }
}
