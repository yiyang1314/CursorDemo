using AyuUI.Controll.Commands;
using AyuUI.Controll.Controls;
using AyuUI.Controll.IOC.Attributes;
using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace JDCloudChat.ViewModels
{
    [Service(ServiceLifetime.Singleton)]
    public class ChartConfigViewModel : ViewModelBase
    {
        private string _title = string.Empty;
        private string _xAxisTitle = string.Empty;
        private string _yAxisTitle = string.Empty;
        private string _xUnit = string.Empty;
        private string _yUnit = string.Empty;
        private double _xMin;
        private double _xMax = 10;
        private double _xStep = 1;
        private double _yMin;
        private double _yMax = 100;
        private double _yStep = 20;
        private ChartSeriesType _seriesType;
        private Brush _seriesBrush = Brushes.DodgerBlue;
        private ChartDataPoint? _selectedItem;
        private string _statusMessage = "点击图表数据点或条形查看详情";

        public string Title { get => _title; set => SetProperty(ref _title, value); }
        public string XAxisTitle { get => _xAxisTitle; set => SetProperty(ref _xAxisTitle, value); }
        public string YAxisTitle { get => _yAxisTitle; set => SetProperty(ref _yAxisTitle, value); }
        public string XUnit { get => _xUnit; set => SetProperty(ref _xUnit, value); }
        public string YUnit { get => _yUnit; set => SetProperty(ref _yUnit, value); }

        public double XMin { get => _xMin; set => SetProperty(ref _xMin, value); }
        public double XMax { get => _xMax; set => SetProperty(ref _xMax, value); }
        public double XStep { get => _xStep; set => SetProperty(ref _xStep, value); }
        public double YMin { get => _yMin; set => SetProperty(ref _yMin, value); }
        public double YMax { get => _yMax; set => SetProperty(ref _yMax, value); }
        public double YStep { get => _yStep; set => SetProperty(ref _yStep, value); }

        public ChartSeriesType SeriesType { get => _seriesType; set => SetProperty(ref _seriesType, value); }
        public Brush SeriesBrush { get => _seriesBrush; set => SetProperty(ref _seriesBrush, value); }

        public ObservableCollection<ChartDataPoint> DataPoints { get; } = new ObservableCollection<ChartDataPoint>();

        public ChartDataPoint? SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (SetProperty(ref _selectedItem, value))
                {
                    StatusMessage = value == null
                        ? "未选中任何数据"
                        : $"已选中 [{value.Label ?? $"X={value.X}"}] -> X: {value.X}{XUnit}, Y: {value.Y}{YUnit}";
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }
    }

    public class ChartViewModel : ViewModelBase
    {
        private readonly Random _random = new Random();
        private double _timeCounter = 8;

        public ChartConfigViewModel LineChart { get; }
        public ChartConfigViewModel CurveChart { get; }
        public ChartConfigViewModel BarChart { get; }

        public RelayCommand AppendRealtimeDataCommand { get; }
        public RelayCommand RefreshAllDataCommand { get; }
        public RelayCommand ClearSelectionCommand { get; }

        public ChartViewModel()
        {
            // 1. 折线图配置：CPU 占用率监控
            LineChart = new ChartConfigViewModel
            {
                Title = "CPU 实时负载（折线图）",
                XAxisTitle = "时间",
                YAxisTitle = "占用率",
                XUnit = "s",
                YUnit = "%",
                XMin = 0,
                XMax = 10,
                XStep = 2,
                YMin = 0,
                YMax = 100,
                YStep = 20,
                SeriesType = ChartSeriesType.Line,
                SeriesBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235)) // 蓝色
            };

            // 2. 平滑曲线图配置：环境温度趋势
            CurveChart = new ChartConfigViewModel
            {
                Title = "温控箱温度趋势（平滑曲线图）",
                XAxisTitle = "采样点",
                YAxisTitle = "温度",
                XUnit = "h",
                YUnit = "℃",
                XMin = 0,
                XMax = 12,
                XStep = 2,
                YMin = 15,
                YMax = 45,
                YStep = 5,
                SeriesType = ChartSeriesType.Curve,
                SeriesBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129)) // 翠绿色
            };

            // 3. 条形图配置：各产线日产量统计
            BarChart = new ChartConfigViewModel
            {
                Title = "产线日产能对比（条形图）",
                XAxisTitle = "产线编号",
                YAxisTitle = "产量",
                XUnit = "号线",
                YUnit = "件",
                XMin = 0,
                XMax = 7,
                XStep = 1,
                YMin = 0,
                YMax = 500,
                YStep = 100,
                SeriesType = ChartSeriesType.Bar,
                SeriesBrush = new SolidColorBrush(Color.FromRgb(139, 92, 246)) // 紫色
            };

            AppendRealtimeDataCommand = new RelayCommand(()=> AppendRealtimePoint());
            RefreshAllDataCommand = new RelayCommand(() => InitializeData());
            ClearSelectionCommand = new RelayCommand(() => { 
                LineChart.SelectedItem = null;
                CurveChart.SelectedItem = null;
                BarChart.SelectedItem = null;
            });

            InitializeData();
        }

        private void InitializeData()
        {
            // 初始化折线图数据
            LineChart.DataPoints.Clear();
            _timeCounter = 0;
            double[] cpuValues = { 18, 32, 28, 64, 52, 79, 45, 60 };
            for (int i = 0; i < cpuValues.Length; i++)
            {
                LineChart.DataPoints.Add(new ChartDataPoint
                {
                    X = i,
                    Y = cpuValues[i],
                    Label = $"采样 #{i + 1}"
                });
                _timeCounter = i + 1;
            }
            LineChart.XMin = 0;
            LineChart.XMax = 10;

            // 初始化平滑曲线图数据
            CurveChart.DataPoints.Clear();
            double[] tempValues = { 21.5, 23.0, 26.8, 31.2, 35.6, 33.4, 28.9 };
            for (int i = 0; i < tempValues.Length; i++)
            {
                CurveChart.DataPoints.Add(new ChartDataPoint
                {
                    X = i * 2,
                    Y = tempValues[i],
                    Label = $"{i * 2}:00 测温"
                });
            }

            // 初始化条形图数据
            BarChart.DataPoints.Clear();
            double[] outputValues = { 320, 410, 285, 465, 390, 440 };
            for (int i = 0; i < outputValues.Length; i++)
            {
                BarChart.DataPoints.Add(new ChartDataPoint
                {
                    X = i + 1,
                    Y = outputValues[i],
                    Label = $"第 {i + 1} 产线"
                });
            }
        }

        private void AppendRealtimePoint()
        {
            // 给折线图追加实时数据点，触发 DataUpdated 与自动滚动窗口
            double nextY = _random.Next(15, 95);
            LineChart.DataPoints.Add(new ChartDataPoint
            {
                X = _timeCounter,
                Y = nextY,
                Label = $"采样 #{_timeCounter + 1}"
            });

            if (_timeCounter > LineChart.XMax)
            {
                LineChart.XMax = _timeCounter;
                LineChart.XMin = Math.Max(0, LineChart.XMax - 10);
            }
            _timeCounter += 1;

            // 随机刷新一条产线产量
            int idx = _random.Next(0, BarChart.DataPoints.Count);
            var old = BarChart.DataPoints[idx];
            BarChart.DataPoints[idx] = new ChartDataPoint
            {
                X = old.X,
                Y = _random.Next(200, 490),
                Label = old.Label
            };
        }
    }
}
