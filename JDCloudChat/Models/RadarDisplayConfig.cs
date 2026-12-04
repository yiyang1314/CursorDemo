using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace JDCloudChat.Models
{
    public enum TargetSymbolShape
    {
        Circle,
        Triangle,
        Diamond,
        Square,
        Cross
    }

    public class TargetVisualStyle
    {
        public TargetSymbolShape Shape { get; set; } = TargetSymbolShape.Circle;
        public Color StrokeColor { get; set; } = Colors.White;
        public double Size { get; set; } = 5.0;

        private Pen? _frozenPen;

        public Pen GetStrokePen()
        {
            if (_frozenPen == null)
            {
                var b = new SolidColorBrush(StrokeColor);
                if (b.CanFreeze) b.Freeze();
                _frozenPen = new Pen(b, 1.3);
                if (_frozenPen.CanFreeze) _frozenPen.Freeze();
            }
            return _frozenPen;
        }

        public void InvalidateCache() => _frozenPen = null;
    }

    public class TargetStateStyle
    {
        public Color TargetColor { get; set; }
        public Color HaloColor { get; set; }
        public Color TagBackgroundColor { get; set; }
        public Color TagBorderColor { get; set; }

        private SolidColorBrush? _frozenTargetBrush;
        private SolidColorBrush? _frozenHaloBrush;
        private SolidColorBrush? _frozenTagBgBrush;
        private Pen? _frozenHaloPen;
        private Pen? _frozenTagBorderPen;

        public SolidColorBrush GetTargetBrush() => _frozenTargetBrush ??= Freeze(new SolidColorBrush(TargetColor));
        public SolidColorBrush GetHaloBrush() => _frozenHaloBrush ??= Freeze(new SolidColorBrush(HaloColor));
        public SolidColorBrush GetTagBackgroundBrush() => _frozenTagBgBrush ??= Freeze(new SolidColorBrush(TagBackgroundColor));

        public Pen GetHaloPen()
        {
            if (_frozenHaloPen == null)
            {
                var b = Freeze(new SolidColorBrush(TargetColor));
                _frozenHaloPen = Freeze(new Pen(b, 1.8));
            }
            return _frozenHaloPen;
        }

        public Pen GetTagBorderPen()
        {
            if (_frozenTagBorderPen == null)
            {
                var b = Freeze(new SolidColorBrush(TagBorderColor));
                _frozenTagBorderPen = Freeze(new Pen(b, 1.2));
            }
            return _frozenTagBorderPen;
        }

        public void InvalidateCache()
        {
            _frozenTargetBrush = null;
            _frozenHaloBrush = null;
            _frozenTagBgBrush = null;
            _frozenHaloPen = null;
            _frozenTagBorderPen = null;
        }

        private static T Freeze<T>(T obj) where T : Freezable
        {
            if (obj.CanFreeze) obj.Freeze();
            return obj;
        }
    }

    public class RadarDisplayConfig : ViewModelBase
    {
        private double _xMin = -2000;
        private double _xMax = 2000;
        private double _xStep = 400;
        private double _yMin = -2000;
        private double _yMax = 2000;
        private double _yStep = 400;

        // 视口尺寸与自动计算的 X/Y 距离转像素比例系数 (px / unit)
        private double _viewportWidth = 800;
        private double _viewportHeight = 600;
        private double _pixelsPerUnitX = 0.18;
        private double _pixelsPerUnitY = 0.18;
        private bool _keepAspectRatio = false;

        private double _xTickValueCompensation = 0;
        private double _yTickValueCompensation = 0;
        private Vector _xTickLabelPixelOffset = new Vector(0, 6);
        private Vector _yTickLabelPixelOffset = new Vector(8, -7);

        private string _unit = "m";
        private string _tickFormat = "0.##";
        private bool _showRadarRings = true;

        private bool _showAxisArrowsAndTags = true;
        private string _positiveXTag = "+X";
        private string _negativeXTag = "-X";
        private string _positiveYTag = "+Y";
        private string _negativeYTag = "-Y";

        private bool _showTargetTag = true;
        private int _maxVisibleTags = 150;

        public RadarDisplayConfig()
        {
            RecalculateScale();
        }

        public double XMin
        {
            get => _xMin;
            set { if (SetProperty(ref _xMin, value)) RecalculateScale(); }
        }

        public double XMax
        {
            get => _xMax;
            set { if (SetProperty(ref _xMax, value)) RecalculateScale(); }
        }

        public double XStep
        {
            get => _xStep;
            set => SetProperty(ref _xStep, value);
        }

        public double YMin
        {
            get => _yMin;
            set { if (SetProperty(ref _yMin, value)) RecalculateScale(); }
        }

        public double YMax
        {
            get => _yMax;
            set { if (SetProperty(ref _yMax, value)) RecalculateScale(); }
        }

        public double YStep
        {
            get => _yStep;
            set => SetProperty(ref _yStep, value);
        }

        /// <summary>
        /// 是否保持 X/Y 等比例缩放（雷达鸟瞰图默认 true，保证圆形距离环不变形）
        /// </summary>
        public bool KeepAspectRatio
        {
            get => _keepAspectRatio;
            set { if (SetProperty(ref _keepAspectRatio, value)) RecalculateScale(); }
        }

        /// <summary>
        /// X 轴方向基础比例系数（像素 / 距离单位）
        /// </summary>
        public double PixelsPerUnitX
        {
            get => _pixelsPerUnitX;
            private set => SetProperty(ref _pixelsPerUnitX, value);
        }

        /// <summary>
        /// Y 轴方向基础比例系数（像素 / 距离单位）
        /// </summary>
        public double PixelsPerUnitY
        {
            get => _pixelsPerUnitY;
            private set => SetProperty(ref _pixelsPerUnitY, value);
        }

        public double WorldMidX => (XMin + XMax) * 0.5;
        public double WorldMidY => (YMin + YMax) * 0.5;

        /// <summary>
        /// 初始化或窗口尺寸变化时调用，自动计算 X-Y 距离转像素的比例系数
        /// </summary>
        public void UpdateViewportSize(double viewportWidth, double viewportHeight)
        {
            if (viewportWidth <= 20 || viewportHeight <= 20) return;
            _viewportWidth = viewportWidth;
            _viewportHeight = viewportHeight;
            RecalculateScale();
        }

        /// <summary>
        /// 根据当前配置的 X/Y 物理跨度与视口像素尺寸，自动计算距离->像素比例系数
        /// </summary>
        public void RecalculateScale()
        {
            const double padding = 70.0;
            double worldW = Math.Max(1e-6, XMax - XMin);
            double worldH = Math.Max(1e-6, YMax - YMin);

            double usableW = Math.Max(100.0, _viewportWidth - padding);
            double usableH = Math.Max(100.0, _viewportHeight - padding);

            double scaleX = Math.Max(1e-4, usableW / worldW);
            double scaleY = Math.Max(1e-4, usableH / worldH);

            if (KeepAspectRatio)
            {
                double uniform = Math.Min(scaleX, scaleY);
                PixelsPerUnitX = uniform;
                PixelsPerUnitY = uniform;
            }
            else
            {
                PixelsPerUnitX = scaleX;
                PixelsPerUnitY = scaleY;
            }
        }

        /// <summary>
        /// 输入雷达目标距离 (wx, wy) 与当前比例系数，直接转换为屏幕像素 Point
        /// </summary>
        public Point DistanceToPoint(double wx, double wy, double zoom, double centerX, double centerY)
        {
            double sx = PixelsPerUnitX * zoom;
            double sy = PixelsPerUnitY * zoom;
            return new Point(
                centerX + (wx - WorldMidX) * sx,
                centerY - (wy - WorldMidY) * sy);
        }

        /// <summary>
        /// 屏幕像素 Point 反向换算为雷达物理距离坐标
        /// </summary>
        public Point PointToDistance(Point screenPt, double zoom, double centerX, double centerY)
        {
            double sx = PixelsPerUnitX * zoom;
            double sy = PixelsPerUnitY * zoom;
            return new Point(
                WorldMidX + (screenPt.X - centerX) / sx,
                WorldMidY - (screenPt.Y - centerY) / sy);
        }

        public double XTickValueCompensation { get => _xTickValueCompensation; set => SetProperty(ref _xTickValueCompensation, value); }
        public double YTickValueCompensation { get => _yTickValueCompensation; set => SetProperty(ref _yTickValueCompensation, value); }
        public Vector XTickLabelPixelOffset { get => _xTickLabelPixelOffset; set => SetProperty(ref _xTickLabelPixelOffset, value); }
        public Vector YTickLabelPixelOffset { get => _yTickLabelPixelOffset; set => SetProperty(ref _yTickLabelPixelOffset, value); }

        public string Unit { get => _unit; set => SetProperty(ref _unit, value); }
        public string TickFormat { get => _tickFormat; set => SetProperty(ref _tickFormat, value); }
        public bool ShowRadarRings { get => _showRadarRings; set => SetProperty(ref _showRadarRings, value); }

        public bool ShowAxisArrowsAndTags { get => _showAxisArrowsAndTags; set => SetProperty(ref _showAxisArrowsAndTags, value); }
        public string PositiveXTag { get => _positiveXTag; set => SetProperty(ref _positiveXTag, value); }
        public string NegativeXTag { get => _negativeXTag; set => SetProperty(ref _negativeXTag, value); }
        public string PositiveYTag { get => _positiveYTag; set => SetProperty(ref _positiveYTag, value); }
        public string NegativeYTag { get => _negativeYTag; set => SetProperty(ref _negativeYTag, value); }

        public bool ShowTargetTag { get => _showTargetTag; set => SetProperty(ref _showTargetTag, value); }
        public int MaxVisibleTags { get => _maxVisibleTags; set => SetProperty(ref _maxVisibleTags, value); }

        public Dictionary<RadarTargetType, TargetVisualStyle> TypeStyles { get; } = new Dictionary<RadarTargetType, TargetVisualStyle>
        {
            [RadarTargetType.Aircraft] = new TargetVisualStyle { Shape = TargetSymbolShape.Triangle, StrokeColor = Colors.White, Size = 6.0 },
            [RadarTargetType.UAV] = new TargetVisualStyle { Shape = TargetSymbolShape.Diamond, StrokeColor = Colors.White, Size = 5.5 },
            [RadarTargetType.Vehicle] = new TargetVisualStyle { Shape = TargetSymbolShape.Square, StrokeColor = Colors.White, Size = 5.0 },
            [RadarTargetType.Vessel] = new TargetVisualStyle { Shape = TargetSymbolShape.Diamond, StrokeColor = Colors.White, Size = 6.0 },
            [RadarTargetType.Clutter] = new TargetVisualStyle { Shape = TargetSymbolShape.Cross, StrokeColor = Colors.Gray, Size = 4.5 },
            [RadarTargetType.Unknown] = new TargetVisualStyle { Shape = TargetSymbolShape.Circle, StrokeColor = Colors.White, Size = 5.0 }
        };

        public TargetStateStyle SelectedStateStyle { get; set; } = new TargetStateStyle
        {
            TargetColor = Color.FromRgb(250, 204, 21),
            HaloColor = Color.FromArgb(75, 250, 204, 21),
            TagBackgroundColor = Color.FromArgb(235, 113, 63, 18),
            TagBorderColor = Color.FromRgb(250, 204, 21)
        };

        public TargetStateStyle MovingStateStyle { get; set; } = new TargetStateStyle
        {
            TargetColor = Color.FromRgb(52, 211, 153),
            HaloColor = Color.FromArgb(40, 52, 211, 153),
            TagBackgroundColor = Color.FromArgb(215, 6, 78, 59),
            TagBorderColor = Color.FromRgb(52, 211, 153)
        };

        public TargetStateStyle DangerStateStyle { get; set; } = new TargetStateStyle
        {
            TargetColor = Color.FromRgb(244, 63, 94),
            HaloColor = Color.FromArgb(80, 244, 63, 94),
            TagBackgroundColor = Color.FromArgb(235, 136, 19, 55),
            TagBorderColor = Color.FromRgb(244, 63, 94)
        };

        private readonly TargetStateStyle _stoppedDefaultStyle = new TargetStateStyle
        {
            TargetColor = Color.FromRgb(148, 163, 184),
            HaloColor = Color.FromArgb(30, 148, 163, 184),
            TagBackgroundColor = Color.FromArgb(205, 30, 41, 59),
            TagBorderColor = Color.FromRgb(100, 116, 139)
        };

        private readonly TargetStateStyle _recedingDefaultStyle = new TargetStateStyle
        {
            TargetColor = Color.FromRgb(56, 189, 248),
            HaloColor = Color.FromArgb(35, 56, 189, 248),
            TagBackgroundColor = Color.FromArgb(210, 12, 74, 110),
            TagBorderColor = Color.FromRgb(56, 189, 248)
        };

        public TargetVisualStyle GetShapeStyle(RadarTargetType type)
            => TypeStyles.TryGetValue(type, out var style) ? style : TypeStyles[RadarTargetType.Unknown];

        public TargetStateStyle GetStateStyle(RadarTargetState state, bool isSelected)
        {
            if (isSelected || state == RadarTargetState.Selected)
                return SelectedStateStyle;

            return state switch
            {
                RadarTargetState.Moving => MovingStateStyle,
                RadarTargetState.Danger => DangerStateStyle,
                RadarTargetState.Stopped => _stoppedDefaultStyle,
                RadarTargetState.Receding => _recedingDefaultStyle,
                _ => MovingStateStyle
            };
        }
    }
}
