using AyuUI.Controll.Commands;
using AyuUI.Controll.ViewModels;
using JDCloudChat.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace JDCloudChat.ViewModels
{
    public class RadarViewModel : ViewModelBase
    {
        private readonly DispatcherTimer _timer50Ms;
        private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private long _lastTickMs;
        private readonly Random _rand = new Random();

        private int _targetCount = 20;
        private string? _selectedTargetId;

        public RadarDisplayConfig DisplayConfig { get; } = new RadarDisplayConfig
        {
            XMin = -20,
            XMax = 20,
            XStep = 5,
            YMin = -40,
            YMax = 40,
            YStep = 10,
            XTickValueCompensation = 0,
            YTickValueCompensation = 0,
            ShowAxisArrowsAndTags = true,
            PositiveXTag = "+X",
            NegativeXTag = "-X",
            PositiveYTag = "+Y",
            NegativeYTag = "-Y",
            ShowTargetTag = true,
            MaxVisibleTags = 150
        };

        public int TargetCount
        {
            get => _targetCount;
            set
            {
                if (SetProperty(ref _targetCount, value))
                    RebuildTargets(value);
            }
        }

        public string? SelectedTargetId
        {
            get => _selectedTargetId;
            set => SetProperty(ref _selectedTargetId, value);
        }

        private bool? mIsPauseed;

        public bool? IsPaused
        {
            get { return mIsPauseed??false; }
            set { SetProperty(ref mIsPauseed , value); }
        }


        public List<RadarTarget> Targets { get; } = new List<RadarTarget>();

        public event Action? BatchUpdated;

        public RelayCommand<string> RebuildCommand { get; }
        public ICommand ToggleDangerThemeCommand { get; }

        public RadarViewModel()
        {
            RebuildCommand = new RelayCommand<string>((p) =>
            {
                if (p != null && int.TryParse(p.ToString(), out int cnt))
                    TargetCount = cnt;
            });

            ToggleDangerThemeCommand = new RelayCommand(() =>
            {
                var danger = DisplayConfig.DangerStateStyle;
                bool isRed = danger.TargetColor == Color.FromRgb(244, 63, 94);
                danger.TargetColor = isRed ? Color.FromRgb(255, 115, 0) : Color.FromRgb(244, 63, 94);
                danger.TagBackgroundColor = isRed ? Color.FromArgb(235, 154, 52, 18) : Color.FromArgb(235, 136, 19, 55);
                danger.TagBorderColor = danger.TargetColor;
                danger.InvalidateCache();
                BatchUpdated?.Invoke();
            });

            RebuildTargets(_targetCount);

            _lastTickMs = _stopwatch.ElapsedMilliseconds;
            _timer50Ms = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timer50Ms.Tick += OnTimer50MsTick;
            _timer50Ms.Start();
        }

        private void RebuildTargets(int count)
        {
            Targets.Clear();
            var types = new[]
            {
                RadarTargetType.Aircraft,
                RadarTargetType.UAV,
                RadarTargetType.Vehicle,
                RadarTargetType.Vessel,
                RadarTargetType.Unknown
            };
            var trackStatuses = new[] { TrackStatus.Confirmed, TrackStatus.Confirmed, TrackStatus.Tentative, TrackStatus.Coasting };

            for (int i = 0; i < count; i++)
            {
                double x = (_rand.NextDouble() * 2 - 1) * (DisplayConfig.XMax * 0.9);
                double y = (_rand.NextDouble() * 2 - 1) * (DisplayConfig.YMax * 0.9);
                bool isStopped = i % 15 == 0;
                double speed = isStopped ? 0.0 : (6.0 + _rand.NextDouble() * 42.0);
                double heading = _rand.NextDouble() * 360.0;

                var target = new RadarTarget
                {
                    Id = $"T-{i + 1:D4}",
                    TargetType = types[i % types.Length],
                    TrackStatus = trackStatuses[_rand.Next(trackStatuses.Length)],
                    X = x,
                    Y = y,
                    Speed = speed,
                    Acceleration = isStopped ? 0.0 : ((_rand.NextDouble() * 2 - 1) * 2.0),
                    Heading = heading,
                    Snr = 12.0 + _rand.NextDouble() * 28.0,
                    Rcs = 0.1 + _rand.NextDouble() * 14.0,
                    ExistenceProbability = 0.75 + _rand.NextDouble() * 0.24,
                    Timestamp = DateTime.Now
                };

                SyncRadarTelemetry(target);
                Targets.Add(target);
            }

            if (Targets.Count > 0 && string.IsNullOrEmpty(SelectedTargetId))
                SelectedTargetId = Targets[0].Id;

            BatchUpdated?.Invoke();
        }

        private void OnTimer50MsTick(object? sender, EventArgs e)
        {

            if (IsPaused ==true) return;
            long nowMs = _stopwatch.ElapsedMilliseconds;
            double dt = Clamp((nowMs - _lastTickMs) / 1000.0, 0.01, 0.2);
            _lastTickMs = nowMs;
            DateTime frameTime = DateTime.Now;

            double xMin = DisplayConfig.XMin, xMax = DisplayConfig.XMax;
            double yMin = DisplayConfig.YMin, yMax = DisplayConfig.YMax;

            for (int i = 0; i < Targets.Count; i++)
            {
                var t = Targets[i];

                if (t.Speed > 0.5)
                {
                    t.Speed = Clamp(t.Speed + t.Acceleration * dt, 2.0, 75.0);
                    if (_rand.NextDouble() < 0.02)
                        t.Acceleration = (_rand.NextDouble() * 2 - 1) * 2.5;

                    double rad = (90.0 - t.Heading) * Math.PI / 180.0;
                    t.X += Math.Cos(rad) * t.Speed * dt;
                    t.Y += Math.Sin(rad) * t.Speed * dt;

                    if (t.X < xMin || t.X > xMax)
                    {
                        t.Heading = (360.0 - t.Heading) % 360.0;
                        t.X = Clamp(t.X, xMin, xMax);
                    }
                    if (t.Y < yMin || t.Y > yMax)
                    {
                        t.Heading = (180.0 - t.Heading + 360.0) % 360.0;
                        t.Y = Clamp(t.Y, yMin, yMax);
                    }
                }

                SyncRadarTelemetry(t);
                t.Snr = Clamp(t.Snr + (_rand.NextDouble() - 0.5) * 0.6, 5.0, 45.0);
                t.Timestamp = frameTime;
            }

            BatchUpdated?.Invoke();
        }

        /// <summary>
        /// 模拟雷达前端解算出的距离、方位与目标状态字段（Model 本身保持纯粹数据属性）
        /// </summary>
        private static void SyncRadarTelemetry(RadarTarget t)
        {
            t.Range = Math.Sqrt(t.X * t.X + t.Y * t.Y);
            t.Azimuth = (Math.Atan2(t.X, t.Y) * 180.0 / Math.PI + 360.0) % 360.0;

            if (t.Speed <= 0.5)
            {
                t.TargetState = RadarTargetState.Stopped;
                return;
            }

            double rad = (90.0 - t.Heading) * Math.PI / 180.0;
            double radialDot = t.X * Math.Cos(rad) * t.Speed + t.Y * Math.Sin(rad) * t.Speed;

            if (t.Range <= 550.0 && radialDot < 0)
                t.TargetState = RadarTargetState.Danger;
            else if (radialDot > 0)
                t.TargetState = RadarTargetState.Receding;
            else
                t.TargetState = RadarTargetState.Moving;
        }

        private static double Clamp(double val, double min, double max)
            => val < min ? min : (val > max ? max : val);
    }
}