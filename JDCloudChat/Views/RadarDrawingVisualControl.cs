using JDCloudChat.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace JDCloudChat.Views
{
    public class RadarDrawingVisualControl : FrameworkElement
    {
        private enum AxisDirection { PositiveX, NegativeX, PositiveY, NegativeY }

        private readonly VisualCollection _visuals;
        private readonly DrawingVisual _backgroundVisual = new DrawingVisual();
        private readonly DrawingVisual _targetsVisual = new DrawingVisual();
        private readonly DrawingVisual _hudVisual = new DrawingVisual();

        private bool _isBackgroundDirty = true;
        private double _zoom = 1.0;
        private Vector _panOffset = new Vector(0, 0);
        private bool _isDragging;
        private Point _lastMousePos;
        private Point _mouseDownPos;

        private const int CellSize = 32;
        private readonly Dictionary<long, List<RadarTarget>> _spatialGrid = new Dictionary<long, List<RadarTarget>>(512);
        private readonly Stack<List<RadarTarget>> _cellPool = new Stack<List<RadarTarget>>(512);

        private double _pixelsPerDip = 1.0;
        private readonly Typeface _normalTypeface;
        private readonly Typeface _boldTypeface;

        private static readonly Brush BgBrush = Freeze(new SolidColorBrush(Color.FromRgb(10, 16, 28)));
        private static readonly Brush GridTextBrush = Freeze(new SolidColorBrush(Color.FromRgb(148, 163, 184)));
        private static readonly Brush HudBgBrush = Freeze(new SolidColorBrush(Color.FromArgb(80, 15, 23, 42)));
        private static readonly Brush AxisArrowBrush = Freeze(new SolidColorBrush(Color.FromRgb(56, 189, 248)));
        private static readonly Brush AxisTagBgBrush = Freeze(new SolidColorBrush(Color.FromArgb(225, 12, 24, 44)));

        private static readonly Pen MinorGridPen = Freeze(new Pen(new SolidColorBrush(Color.FromRgb(24, 38, 62)), 1.0));
        private static readonly Pen AxisPen = Freeze(new Pen(new SolidColorBrush(Color.FromRgb(56, 189, 248)), 1.4));
        private static readonly Pen AxisTagBorderPen = Freeze(new Pen(new SolidColorBrush(Color.FromRgb(56, 189, 248)), 1.0));
        private static readonly Pen RingPen = Freeze(new Pen(new SolidColorBrush(Color.FromArgb(65, 34, 211, 238)), 1.0));
        private static readonly Pen BorderPen = Freeze(new Pen(new SolidColorBrush(Color.FromRgb(51, 65, 85)), 1.4) { DashStyle = DashStyles.Dash });
        private static readonly Pen SelectedPen = Freeze(new Pen(Brushes.Gold, 2.0));
        private static readonly Pen HudNormalBorderPen = Freeze(new Pen(new SolidColorBrush(Color.FromRgb(71, 85, 105)), 1.2));

        private static T Freeze<T>(T freezable) where T : Freezable
        {
            if (freezable.CanFreeze) freezable.Freeze();
            return freezable;
        }

        public RadarDrawingVisualControl()
        {
            ClipToBounds = true;
            Focusable = true;

            _visuals = new VisualCollection(this)
            {
                _backgroundVisual,
                _targetsVisual,
                _hudVisual
            };

            _normalTypeface = new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            _boldTypeface = new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        }

        protected override int VisualChildrenCount => _visuals.Count;
        protected override Visual GetVisualChild(int index) => _visuals[index];

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            _pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        }

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            _pixelsPerDip = newDpi.PixelsPerDip;
            InvalidateBackground();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            // 窗口尺寸改变时自动重算 Config 中的距离转像素比例系数
            (Config ?? new RadarDisplayConfig()).UpdateViewportSize(sizeInfo.NewSize.Width, sizeInfo.NewSize.Height);
            InvalidateBackground();
        }

        public void InvalidateBackground()
        {
            _isBackgroundDirty = true;
            RenderNextFrame();
        }

        public void ResetView()
        {
            _zoom = 1.0;
            _panOffset = new Vector(0, 0);
            InvalidateBackground();
        }

        public void RenderNextFrame()
        {
            if (ActualWidth <= 20 || ActualHeight <= 20) return;

            var cfg = Config ?? new RadarDisplayConfig();
            double centerX = ActualWidth * 0.5 + _panOffset.X;
            double centerY = ActualHeight * 0.5 + _panOffset.Y;

            if (_isBackgroundDirty)
            {
                cfg.UpdateViewportSize(ActualWidth, ActualHeight);
                RenderBackgroundLayer(cfg, centerX, centerY);
                _isBackgroundDirty = false;
            }

            RadarTarget? selectedTarget = RenderTargetsLayer(cfg, centerX, centerY);
            RenderHudLayer(cfg, selectedTarget);
        }

        #region 依赖属性

        public static readonly DependencyProperty ConfigProperty =
            DependencyProperty.Register(nameof(Config), typeof(RadarDisplayConfig), typeof(RadarDrawingVisualControl),
                new FrameworkPropertyMetadata(new RadarDisplayConfig(), OnConfigChanged));

        public RadarDisplayConfig Config
        {
            get => (RadarDisplayConfig)GetValue(ConfigProperty);
            set => SetValue(ConfigProperty, value);
        }

        private static void OnConfigChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (RadarDrawingVisualControl)d;
            if (e.OldValue is RadarDisplayConfig oldCfg) oldCfg.PropertyChanged -= ctrl.OnConfigPropertyChanged;
            if (e.NewValue is RadarDisplayConfig newCfg)
            {
                newCfg.PropertyChanged += ctrl.OnConfigPropertyChanged;
                newCfg.UpdateViewportSize(ctrl.ActualWidth, ctrl.ActualHeight);
            }
            ctrl.InvalidateBackground();
        }

        private void OnConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 忽略比例系数自身通知引发的循环触发，仅响应范围/样式配置变更
            if (e.PropertyName == nameof(RadarDisplayConfig.PixelsPerUnitX) ||
                e.PropertyName == nameof(RadarDisplayConfig.PixelsPerUnitY))
                return;

            InvalidateBackground();
        }

        public static readonly DependencyProperty TargetsSourceProperty =
            DependencyProperty.Register(nameof(TargetsSource), typeof(IReadOnlyList<RadarTarget>), typeof(RadarDrawingVisualControl),
                new FrameworkPropertyMetadata(null, (d, _) => ((RadarDrawingVisualControl)d).RenderNextFrame()));

        public IReadOnlyList<RadarTarget>? TargetsSource
        {
            get => (IReadOnlyList<RadarTarget>?)GetValue(TargetsSourceProperty);
            set => SetValue(TargetsSourceProperty, value);
        }

        public static readonly DependencyProperty SelectedTargetIdProperty =
            DependencyProperty.Register(nameof(SelectedTargetId), typeof(string), typeof(RadarDrawingVisualControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    (d, _) => ((RadarDrawingVisualControl)d).RenderNextFrame()));

        public string? SelectedTargetId
        {
            get => (string?)GetValue(SelectedTargetIdProperty);
            set => SetValue(SelectedTargetIdProperty, value);
        }

        #endregion

        #region 鼠标交互（直接利用 Config 中的比例系数换算）

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            var cfg = Config ?? new RadarDisplayConfig();
            Point mouseScreen = e.GetPosition(this);

            double centerX = ActualWidth * 0.5 + _panOffset.X;
            double centerY = ActualHeight * 0.5 + _panOffset.Y;
            Point worldBefore = cfg.PointToDistance(mouseScreen, _zoom, centerX, centerY);

            double factor = e.Delta > 0 ? 1.18 : (1.0 / 1.18);
            _zoom = Clamp(_zoom * factor, 0.1, 40.0);

            double sx = cfg.PixelsPerUnitX * _zoom;
            double sy = cfg.PixelsPerUnitY * _zoom;

            _panOffset = new Vector(
                mouseScreen.X - (worldBefore.X - cfg.WorldMidX) * sx - ActualWidth * 0.5,
                mouseScreen.Y + (worldBefore.Y - cfg.WorldMidY) * sy - ActualHeight * 0.5);

            InvalidateBackground();
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
            _mouseDownPos = e.GetPosition(this);
            _lastMousePos = _mouseDownPos;

            var hit = HitTestSpatialGrid(_mouseDownPos);
            if (hit != null)
            {
                SelectedTargetId = hit.Id;
                RenderNextFrame();
            }

            _isDragging = true;
            CaptureMouse();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging) return;

            Point current = e.GetPosition(this);
            _panOffset += current - _lastMousePos;
            _lastMousePos = current;

            InvalidateBackground();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (_isDragging)
            {
                _isDragging = false;
                ReleaseMouseCapture();

                Point upPos = e.GetPosition(this);
                if ((upPos - _mouseDownPos).Length < 4.0 && HitTestSpatialGrid(upPos) == null)
                {
                    SelectedTargetId = null;
                    RenderNextFrame();
                }
            }
        }

        private RadarTarget? HitTestSpatialGrid(Point mousePos)
        {
            const double hitRadiusSq = 15.0 * 15.0;
            int cx = (int)Math.Floor(mousePos.X / CellSize);
            int cy = (int)Math.Floor(mousePos.Y / CellSize);

            RadarTarget? best = null;
            double minDistSq = hitRadiusSq;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    long key = (((long)(cx + dx)) << 32) | (uint)(cy + dy);
                    if (!_spatialGrid.TryGetValue(key, out var bucket)) continue;

                    for (int i = 0; i < bucket.Count; i++)
                    {
                        var t = bucket[i];
                        double distX = mousePos.X - t.ScreenPosition.X;
                        double distY = mousePos.Y - t.ScreenPosition.Y;
                        double dSq = distX * distX + distY * distY;
                        if (dSq <= minDistSq)
                        {
                            minDistSq = dSq;
                            best = t;
                        }
                    }
                }
            }
            return best;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double w = double.IsInfinity(availableSize.Width) ? 800 : availableSize.Width;
            double h = double.IsInfinity(availableSize.Height) ? 600 : availableSize.Height;
            return new Size(Math.Max(200, w), Math.Max(200, h));
        }

        #endregion

        #region 三层 DrawingVisual 渲染

        private void RenderBackgroundLayer(RadarDisplayConfig cfg, double centerX, double centerY)
        {
            using var dc = _backgroundVisual.RenderOpen();
            dc.DrawRectangle(BgBrush, null, new Rect(0, 0, ActualWidth, ActualHeight));

            Point topLeftWorld = cfg.PointToDistance(new Point(0, 0), _zoom, centerX, centerY);
            Point bottomRightWorld = cfg.PointToDistance(new Point(ActualWidth, ActualHeight), _zoom, centerX, centerY);
            Point originScreen = cfg.DistanceToPoint(0, 0, _zoom, centerX, centerY);

            if (cfg.XStep > 0 && cfg.XMax > cfg.XMin)
            {
                double startX = Math.Max(cfg.XMin, Math.Floor(topLeftWorld.X / cfg.XStep) * cfg.XStep);
                double endX = Math.Min(cfg.XMax, Math.Ceiling(bottomRightWorld.X / cfg.XStep) * cfg.XStep);
                double baseLabelY = Clamp(originScreen.Y, 12, ActualHeight - 24);

                for (double x = startX; x <= endX + 1e-6; x += cfg.XStep)
                {
                    Point pTop = cfg.DistanceToPoint(x, cfg.YMax, _zoom, centerX, centerY);
                    Point pBottom = cfg.DistanceToPoint(x, cfg.YMin, _zoom, centerX, centerY);
                    bool isZero = Math.Abs(x) < 1e-6;

                    dc.DrawLine(isZero ? AxisPen : MinorGridPen, pTop, pBottom);
                    if (!isZero)
                    {
                        double val = x + cfg.XTickValueCompensation;
                        DrawText(dc, $"{val.ToString(cfg.TickFormat)}{cfg.Unit}", 10, false, GridTextBrush,
                            new Point(pBottom.X + cfg.XTickLabelPixelOffset.X, baseLabelY + cfg.XTickLabelPixelOffset.Y), true);
                    }
                }
            }

            if (cfg.YStep > 0 && cfg.YMax > cfg.YMin)
            {
                double startY = Math.Max(cfg.YMin, Math.Floor(bottomRightWorld.Y / cfg.YStep) * cfg.YStep);
                double endY = Math.Min(cfg.YMax, Math.Ceiling(topLeftWorld.Y / cfg.YStep) * cfg.YStep);
                double baseLabelX = Clamp(originScreen.X, 8, ActualWidth - 65);

                for (double y = startY; y <= endY + 1e-6; y += cfg.YStep)
                {
                    Point pLeft = cfg.DistanceToPoint(cfg.XMin, y, _zoom, centerX, centerY);
                    Point pRight = cfg.DistanceToPoint(cfg.XMax, y, _zoom, centerX, centerY);
                    bool isZero = Math.Abs(y) < 1e-6;

                    dc.DrawLine(isZero ? AxisPen : MinorGridPen, pLeft, pRight);
                    if (!isZero)
                    {
                        double val = y + cfg.YTickValueCompensation;
                        DrawText(dc, $"{val.ToString(cfg.TickFormat)}{cfg.Unit}", 10, false, GridTextBrush,
                            new Point(baseLabelX + cfg.YTickLabelPixelOffset.X, pLeft.Y + cfg.YTickLabelPixelOffset.Y), false);
                    }
                }
            }

            Point tl = cfg.DistanceToPoint(cfg.XMin, cfg.YMax, _zoom, centerX, centerY);
            Point br = cfg.DistanceToPoint(cfg.XMax, cfg.YMin, _zoom, centerX, centerY);
            dc.DrawRectangle(null, BorderPen, new Rect(tl, br));

            if (cfg.ShowRadarRings)
            {
                double maxR = Math.Min(Math.Max(Math.Abs(cfg.XMin), Math.Abs(cfg.XMax)), Math.Max(Math.Abs(cfg.YMin), Math.Abs(cfg.YMax)));
                double ringStep = Math.Max(cfg.XStep, cfg.YStep);
                if (ringStep > 0)
                {
                    double sx = cfg.PixelsPerUnitX * _zoom;
                    double sy = cfg.PixelsPerUnitY * _zoom;
                    for (double r = ringStep; r <= maxR + 1e-6; r += ringStep)
                        dc.DrawEllipse(null, RingPen, originScreen, r * sx, r * sy);
                }
            }

            if (cfg.ShowAxisArrowsAndTags)
                DrawAxisArrowsAndTags(dc, cfg, centerX, centerY);

            dc.DrawEllipse(Brushes.Cyan, null, originScreen, 4, 4);
            DrawText(dc, $"雷达原点({cfg.XTickValueCompensation:0.##},{cfg.YTickValueCompensation:0.##})",
                11, true, Brushes.Cyan, new Point(originScreen.X + 8, originScreen.Y + 4), false);

            string badge = $"[Radar多层] 比例: {cfg.PixelsPerUnitX * _zoom:F3} px/{cfg.Unit} | 缩放: {_zoom:P0}";
            DrawText(dc, badge, 11, false, GridTextBrush, new Point(14, 10), false);
        }

        private RadarTarget? RenderTargetsLayer(RadarDisplayConfig cfg, double centerX, double centerY)
        {
            using var dc = _targetsVisual.RenderOpen();

            foreach (var list in _spatialGrid.Values)
            {
                list.Clear();
                _cellPool.Push(list);
            }
            _spatialGrid.Clear();

            var targets = TargetsSource;
            if (targets == null || targets.Count == 0) return null;

            double cullMinX = -40, cullMaxX = ActualWidth + 40;
            double cullMinY = -40, cullMaxY = ActualHeight + 40;

            RadarTarget? selectedTarget = null;
            int renderedTagCount = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];

                // 输入雷达目标距离 (t.X, t.Y) 和 Config 中的比例系数，直接转为屏幕 Point
                Point sp = cfg.DistanceToPoint(t.X, t.Y, _zoom, centerX, centerY);
                t.ScreenPosition = sp;

                bool isSelected = !string.IsNullOrEmpty(SelectedTargetId) && t.Id == SelectedTargetId;
                if (isSelected) selectedTarget = t;

                if (sp.X < cullMinX || sp.X > cullMaxX || sp.Y < cullMinY || sp.Y > cullMaxY)
                    continue;

                int cx = (int)Math.Floor(sp.X / CellSize);
                int cy = (int)Math.Floor(sp.Y / CellSize);
                long key = (((long)cx) << 32) | (uint)cy;
                if (!_spatialGrid.TryGetValue(key, out var bucket))
                {
                    bucket = _cellPool.Count > 0 ? _cellPool.Pop() : new List<RadarTarget>(8);
                    _spatialGrid[key] = bucket;
                }
                bucket.Add(t);

                if (!isSelected)
                {
                    bool drawTag = cfg.ShowTargetTag && renderedTagCount < cfg.MaxVisibleTags;
                    if (drawTag) renderedTagCount++;
                    DrawTargetWithTag(dc, cfg, t, sp, false, drawTag);
                }
            }

            if (selectedTarget != null)
                DrawTargetWithTag(dc, cfg, selectedTarget, selectedTarget.ScreenPosition, true, true);

            DrawText(dc, $"在线目标: {targets.Count} 个", 11, true, Brushes.LightGreen, new Point(ActualWidth - 125, 10), false);
            return selectedTarget;
        }

        private void RenderHudLayer(RadarDisplayConfig cfg, RadarTarget? target)
        {
            using var dc = _hudVisual.RenderOpen();

            double panelWidth = 320;
            double panelHeight = target == null ? 54 : 255;
            double margin = 14;
            Rect hudRect = new Rect(margin, ActualHeight - panelHeight - margin, panelWidth, panelHeight);

            dc.DrawRoundedRectangle(HudBgBrush, target != null ? SelectedPen : HudNormalBorderPen, hudRect, 6, 6);

            if (target == null)
            {
                DrawText(dc, "目标详细信息：未选中目标", 12, true, Brushes.LightGray, new Point(hudRect.Left + 12, hudRect.Top + 10), false);
                DrawText(dc, "点击平面内任意运动目标查看完整雷达参数", 11, false, Brushes.Gray, new Point(hudRect.Left + 12, hudRect.Top + 30), false);
                return;
            }

            double x = hudRect.Left + 12;
            double y = hudRect.Top + 10;
            const double step = 19.5;

            DrawText(dc, $"目标批号：{target.Id}   [{target.TargetType}]", 13, true, Brushes.Gold, new Point(x, y), false); y += 23;
            DrawText(dc, $"雷达状态：{target.TargetState}", 11.5, true, cfg.GetStateStyle(target.TargetState, false).GetTargetBrush(), new Point(x, y), false); y += step;
            DrawText(dc, $"航迹状态：{target.TrackStatus}   置信度：{target.ExistenceProbability:P1}", 11.5, false, Brushes.White, new Point(x, y), false); y += step;
            DrawText(dc, $"补偿坐标：X = {target.X + cfg.XTickValueCompensation:F1}{cfg.Unit},  Y = {target.Y + cfg.YTickValueCompensation:F1}{cfg.Unit}", 11.5, false, Brushes.Cyan, new Point(x, y), false); y += step;
            DrawText(dc, $"极 坐 标：距离 = {target.Range:F1}{cfg.Unit},  方位 = {target.Azimuth:F2}°", 11.5, false, Brushes.White, new Point(x, y), false); y += step;
            DrawText(dc, $"运动状态：速度 = {target.Speed:F2} m/s,  航向 = {target.Heading:F1}°", 11.5, false, Brushes.LightGreen, new Point(x, y), false); y += step;
            DrawText(dc, $"加 速 度：{target.Acceleration:+0.00;-0.00;0.00} m/s²", 11.5, false, Brushes.White, new Point(x, y), false); y += step;
            DrawText(dc, $"信号特征：SNR = {target.Snr:F1} dB,  RCS = {target.Rcs:F2} m²", 11.5, false, Brushes.LightSkyBlue, new Point(x, y), false); y += step;
            DrawText(dc, $"点迹时间：{target.Timestamp:HH:mm:ss.fff}", 11.5, false, GridTextBrush, new Point(x, y), false);
        }

        private void DrawAxisArrowsAndTags(DrawingContext dc, RadarDisplayConfig cfg, double centerX, double centerY)
        {
            const double extend = 18.0, margin = 16.0;
            Point origin = cfg.DistanceToPoint(0, 0, _zoom, centerX, centerY);
            Point pXMin = cfg.DistanceToPoint(cfg.XMin, 0, _zoom, centerX, centerY);
            Point pXMax = cfg.DistanceToPoint(cfg.XMax, 0, _zoom, centerX, centerY);
            Point pYMax = cfg.DistanceToPoint(0, cfg.YMax, _zoom, centerX, centerY);
            Point pYMin = cfg.DistanceToPoint(0, cfg.YMin, _zoom, centerX, centerY);

            double axisY = Clamp(origin.Y, margin + 24, ActualHeight - margin - 34);
            double leftX = Clamp(pXMin.X - extend, margin, ActualWidth - margin - 40);
            double rightX = Clamp(pXMax.X + extend, margin + 40, ActualWidth - margin);

            dc.DrawLine(AxisPen, new Point(leftX, axisY), new Point(rightX, axisY));
            DrawArrowHeadAndTag(dc, new Point(rightX, axisY), AxisDirection.PositiveX, cfg.PositiveXTag);
            //DrawArrowHeadAndTag(dc, new Point(leftX, axisY), AxisDirection.NegativeX, cfg.NegativeXTag);

            double axisX = Clamp(origin.X, margin + 38, ActualWidth - margin - 24);
            double topY = Clamp(pYMax.Y - extend, margin, ActualHeight - margin - 40);
            double bottomY = Clamp(pYMin.Y + extend, margin + 40, ActualHeight - margin);

            dc.DrawLine(AxisPen, new Point(axisX, topY), new Point(axisX, bottomY));
            DrawArrowHeadAndTag(dc, new Point(axisX, topY), AxisDirection.PositiveY, cfg.PositiveYTag);
            //DrawArrowHeadAndTag(dc, new Point(axisX, bottomY), AxisDirection.NegativeY, cfg.NegativeYTag);
        }

        private void DrawArrowHeadAndTag(DrawingContext dc, Point tip, AxisDirection dir, string tagText)
        {
            const double len = 10.0, hw = 4.5;
            Point p1 = dir switch
            {
                AxisDirection.PositiveX => new Point(tip.X - len, tip.Y - hw),
                AxisDirection.NegativeX => new Point(tip.X + len, tip.Y - hw),
                AxisDirection.PositiveY => new Point(tip.X - hw, tip.Y + len),
                _ => new Point(tip.X - hw, tip.Y - len)
            };
            Point p2 = dir switch
            {
                AxisDirection.PositiveX => new Point(tip.X - len, tip.Y + hw),
                AxisDirection.NegativeX => new Point(tip.X + len, tip.Y + hw),
                AxisDirection.PositiveY => new Point(tip.X + hw, tip.Y + len),
                _ => new Point(tip.X + hw, tip.Y - len)
            };

            var geo = new StreamGeometry();
            using (var ctx = geo.Open()) { ctx.BeginFigure(tip, true, true); ctx.LineTo(p1, true, false); ctx.LineTo(p2, true, false); }
            geo.Freeze();
            dc.DrawGeometry(AxisArrowBrush, null, geo);

            if (string.IsNullOrWhiteSpace(tagText)) return;
            var ft = new FormattedText(tagText, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, _boldTypeface, 11.0, Brushes.Cyan, _pixelsPerDip);
            double boxW = ft.Width + 10, boxH = ft.Height + 4;
            Rect rect = dir switch
            {
                AxisDirection.PositiveX => new Rect(tip.X - boxW + 2, tip.Y + 8, boxW, boxH),
                AxisDirection.NegativeX => new Rect(tip.X - 2, tip.Y + 8, boxW, boxH),
                AxisDirection.PositiveY => new Rect(tip.X - boxW - 8, tip.Y - 2, boxW, boxH),
                _ => new Rect(tip.X - boxW - 8, tip.Y - boxH + 2, boxW, boxH)
            };
            dc.DrawRoundedRectangle(AxisTagBgBrush, AxisTagBorderPen, rect, 3, 3);
            dc.DrawText(ft, new Point(rect.Left + 5, rect.Top + 2));
        }

        private void DrawTargetWithTag(DrawingContext dc, RadarDisplayConfig cfg, RadarTarget t, Point sp, bool isSelected, bool drawTag)
        {
            var shapeStyle = cfg.GetShapeStyle(t.TargetType);
            var stateStyle = cfg.GetStateStyle(t.TargetState, isSelected);
            Brush fillBrush = stateStyle.GetTargetBrush();
            Pen strokePen = isSelected ? SelectedPen : shapeStyle.GetStrokePen();
            double size = isSelected ? shapeStyle.Size + 2.0 : shapeStyle.Size;

            if (isSelected || t.TargetState == RadarTargetState.Danger)
            {
                double haloRadius = isSelected ? 16.0 : 13.0;
                dc.DrawEllipse(stateStyle.GetHaloBrush(), stateStyle.GetHaloPen(), sp, haloRadius, haloRadius);
            }

            if (t.TargetState != RadarTargetState.Stopped)
            {
                double rad = (90.0 - t.Heading) * Math.PI / 180.0;
                double vecLen = Clamp(11.0 + t.Speed * 0.15, 11.0, 26.0);
                dc.DrawLine(new Pen(fillBrush, 1.5), sp, new Point(sp.X + Math.Cos(rad) * vecLen, sp.Y - Math.Sin(rad) * vecLen));
            }

            DrawTargetShape(dc, shapeStyle.Shape, sp, size, t.Heading, fillBrush, strokePen);

            if (drawTag && !string.IsNullOrEmpty(t.Id))
            {
                var ft = new FormattedText(t.Id, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    isSelected ? _boldTypeface : _normalTypeface, 10.0, Brushes.White, _pixelsPerDip);
                Rect tagRect = new Rect(sp.X + 10, sp.Y - ft.Height - 10, ft.Width + 9, ft.Height + 3);
                Pen borderPen = stateStyle.GetTagBorderPen();
                dc.DrawLine(borderPen, new Point(sp.X + 3, sp.Y - 3), new Point(tagRect.Left, tagRect.Bottom));
                dc.DrawRoundedRectangle(stateStyle.GetTagBackgroundBrush(), borderPen, tagRect, 3, 3);
                dc.DrawRectangle(fillBrush, null, new Rect(tagRect.Left, tagRect.Top, 2.5, tagRect.Height));
                dc.DrawText(ft, new Point(tagRect.Left + 5.5, tagRect.Top + 1.5));
            }
        }

        private static void DrawTargetShape(DrawingContext dc, TargetSymbolShape shape, Point c, double r, double heading, Brush fill, Pen stroke)
        {
            switch (shape)
            {
                case TargetSymbolShape.Triangle:
                    {
                        double rad = (90.0 - heading) * Math.PI / 180.0;
                        var geo = new StreamGeometry();
                        using (var ctx = geo.Open())
                        {
                            ctx.BeginFigure(new Point(c.X + Math.Cos(rad) * r * 1.45, c.Y - Math.Sin(rad) * r * 1.45), true, true);
                            ctx.LineTo(new Point(c.X + Math.Cos(rad + 2.45) * r, c.Y - Math.Sin(rad + 2.45) * r), true, false);
                            ctx.LineTo(new Point(c.X + Math.Cos(rad - 2.45) * r, c.Y - Math.Sin(rad - 2.45) * r), true, false);
                        }
                        geo.Freeze();
                        dc.DrawGeometry(fill, stroke, geo);
                        break;
                    }
                case TargetSymbolShape.Diamond:
                    {
                        var geo = new StreamGeometry();
                        using (var ctx = geo.Open())
                        {
                            ctx.BeginFigure(new Point(c.X, c.Y - r * 1.25), true, true);
                            ctx.LineTo(new Point(c.X + r * 1.15, c.Y), true, false);
                            ctx.LineTo(new Point(c.X, c.Y + r * 1.25), true, false);
                            ctx.LineTo(new Point(c.X - r * 1.15, c.Y), true, false);
                        }
                        geo.Freeze();
                        dc.DrawGeometry(fill, stroke, geo);
                        break;
                    }
                case TargetSymbolShape.Square:
                    dc.DrawRectangle(fill, stroke, new Rect(c.X - r, c.Y - r, r * 2, r * 2));
                    break;
                case TargetSymbolShape.Cross:
                    var cp = new Pen(fill, 2.0);
                    dc.DrawLine(cp, new Point(c.X - r, c.Y - r), new Point(c.X + r, c.Y + r));
                    dc.DrawLine(cp, new Point(c.X - r, c.Y + r), new Point(c.X + r, c.Y - r));
                    break;
                default:
                    dc.DrawEllipse(fill, stroke, c, r, r);
                    break;
            }
        }

        private void DrawText(DrawingContext dc, string text, double size, bool bold, Brush brush, Point origin, bool center)
        {
            if (string.IsNullOrEmpty(text)) return;
            var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                bold ? _boldTypeface : _normalTypeface, size, brush, _pixelsPerDip);
            dc.DrawText(ft, new Point(center ? origin.X - ft.Width * 0.5 : origin.X, origin.Y));
        }

        private static double Clamp(double val, double min, double max)
            => val < min ? min : (val > max ? max : val);

        #endregion
    }
}
