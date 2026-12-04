using JDCloudChat.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using SkiaSharp.Views.WPF;

namespace JDCloudChat.Views
{
    public class RadarSkiaControl : SKElement
    {
        private enum AxisDirection { PositiveX, NegativeX, PositiveY, NegativeY }

        private double _zoom = 1.0;
        private Vector _panOffset = new Vector(0, 0);
        private bool _isDragging;
        private Point _lastMousePos;
        private Point _mouseDownPos;

        private const int CellSize = 32;
        private readonly Dictionary<long, List<RadarTarget>> _spatialGrid = new Dictionary<long, List<RadarTarget>>(1024);
        private readonly Stack<List<RadarTarget>> _cellPool = new Stack<List<RadarTarget>>(1024);

        private readonly SKPaint _bgPaint = new SKPaint { Color = new SKColor(10, 16, 28), Style = SKPaintStyle.Fill };
        private readonly SKPaint _minorGridPaint = new SKPaint { Color = new SKColor(24, 38, 62), StrokeWidth = 1f, Style = SKPaintStyle.Stroke };
        private readonly SKPaint _axisPaint = new SKPaint { Color = new SKColor(56, 189, 248), StrokeWidth = 1.5f, Style = SKPaintStyle.Stroke, IsAntialias = true };
        private readonly SKPaint _axisArrowFillPaint = new SKPaint { Color = new SKColor(56, 189, 248), Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _axisTagBgPaint = new SKPaint { Color = new SKColor(12, 24, 44, 225), Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _ringPaint = new SKPaint { Color = new SKColor(34, 211, 238, 65), StrokeWidth = 1f, Style = SKPaintStyle.Stroke, IsAntialias = true };
        private readonly SKPaint _borderPaint = new SKPaint
        {
            Color = new SKColor(51, 65, 85),
            StrokeWidth = 1.4f,
            Style = SKPaintStyle.Stroke,
            PathEffect = SKPathEffect.CreateDash(new[] { 6f, 4f }, 0)
        };

        private readonly SKPaint _dynamicFillPaint = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _dynamicStrokePaint = new SKPaint { Style = SKPaintStyle.Stroke, IsAntialias = true };
        private readonly SKPaint _hudBgPaint = new SKPaint { Color = new SKColor(15, 23, 42, 232), Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _hudBorderPaint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = 1.3f, IsAntialias = true };

        private readonly SKFont _normalFont;
        private readonly SKFont _boldFont;
        private readonly SKFont _hudTitleFont;
        private readonly SKPaint _textPaint = new SKPaint { IsAntialias = true };

        public RadarSkiaControl()
        {
            Focusable = true;
            var typeface = SKTypeface.FromFamilyName("Microsoft YaHei", SKFontStyle.Normal) ?? SKTypeface.Default;
            var boldTypeface = SKTypeface.FromFamilyName("Microsoft YaHei", SKFontStyle.Bold) ?? SKTypeface.Default;

            _normalFont = new SKFont(typeface, 11f);
            _boldFont = new SKFont(boldTypeface, 11.5f);
            _hudTitleFont = new SKFont(boldTypeface, 13.5f);
        }

        public void RenderNextFrame() => InvalidateVisual();

        public void ResetView()
        {
            _zoom = 1.0;
            _panOffset = new Vector(0, 0);
            InvalidateVisual();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            // 窗口尺寸改变时自动更新 Config 中的比例系数
            (Config ?? new RadarDisplayConfig()).UpdateViewportSize(sizeInfo.NewSize.Width, sizeInfo.NewSize.Height);
            InvalidateVisual();
        }

        #region 依赖属性

        public static readonly DependencyProperty ConfigProperty =
            DependencyProperty.Register(nameof(Config), typeof(RadarDisplayConfig), typeof(RadarSkiaControl),
                new FrameworkPropertyMetadata(new RadarDisplayConfig(), OnConfigChanged));

        public RadarDisplayConfig Config
        {
            get => (RadarDisplayConfig)GetValue(ConfigProperty);
            set => SetValue(ConfigProperty, value);
        }

        private static void OnConfigChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (RadarSkiaControl)d;
            if (e.OldValue is RadarDisplayConfig oldCfg) oldCfg.PropertyChanged -= ctrl.OnConfigPropertyChanged;
            if (e.NewValue is RadarDisplayConfig newCfg)
            {
                newCfg.PropertyChanged += ctrl.OnConfigPropertyChanged;
                newCfg.UpdateViewportSize(ctrl.ActualWidth, ctrl.ActualHeight);
            }
            ctrl.InvalidateVisual();
        }

        private void OnConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(RadarDisplayConfig.PixelsPerUnitX) ||
                e.PropertyName == nameof(RadarDisplayConfig.PixelsPerUnitY))
                return;

            InvalidateVisual();
        }

        public static readonly DependencyProperty TargetsSourceProperty =
            DependencyProperty.Register(nameof(TargetsSource), typeof(IReadOnlyList<RadarTarget>), typeof(RadarSkiaControl),
                new FrameworkPropertyMetadata(null, (d, _) => ((RadarSkiaControl)d).InvalidateVisual()));

        public IReadOnlyList<RadarTarget>? TargetsSource
        {
            get => (IReadOnlyList<RadarTarget>?)GetValue(TargetsSourceProperty);
            set => SetValue(TargetsSourceProperty, value);
        }

        public static readonly DependencyProperty SelectedTargetIdProperty =
            DependencyProperty.Register(nameof(SelectedTargetId), typeof(string), typeof(RadarSkiaControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    (d, _) => ((RadarSkiaControl)d).InvalidateVisual()));

        public string? SelectedTargetId
        {
            get => (string?)GetValue(SelectedTargetIdProperty);
            set => SetValue(SelectedTargetIdProperty, value);
        }

        #endregion

        #region 鼠标交互（直接使用 Config 中的比例系数换算）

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

            InvalidateVisual();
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
                InvalidateVisual();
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

            InvalidateVisual();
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
                    InvalidateVisual();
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

        #endregion

        #region SkiaSharp 渲染主循环

        protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
        {
            base.OnPaintSurface(e);

            var canvas = e.Surface.Canvas;
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 20 || height <= 20) return;

            float dpiScaleX = (float)(e.Info.Width / width);
            float dpiScaleY = (float)(e.Info.Height / height);
            canvas.Save();
            canvas.Scale(dpiScaleX, dpiScaleY);

            var cfg = Config ?? new RadarDisplayConfig();
            double centerX = width * 0.5 + _panOffset.X;
            double centerY = height * 0.5 + _panOffset.Y;

            DrawGridAndAxes(canvas, cfg, width, height, centerX, centerY);
            RadarTarget? selectedTarget = DrawTargetsBatch(canvas, cfg, width, height, centerX, centerY);
            DrawSelectedTargetHud(canvas, cfg, selectedTarget, height);

            canvas.Restore();
        }

        private static SKPoint ToSKPoint(Point pt) => new SKPoint((float)pt.X, (float)pt.Y);

        private void DrawGridAndAxes(SKCanvas canvas, RadarDisplayConfig cfg, double width, double height, double centerX, double centerY)
        {
            canvas.DrawRect(0, 0, (float)width, (float)height, _bgPaint);

            Point topLeftWorld = cfg.PointToDistance(new Point(0, 0), _zoom, centerX, centerY);
            Point bottomRightWorld = cfg.PointToDistance(new Point(width, height), _zoom, centerX, centerY);
            SKPoint originScreen = ToSKPoint(cfg.DistanceToPoint(0, 0, _zoom, centerX, centerY));

            _textPaint.Color = new SKColor(148, 163, 184);

            if (cfg.XStep > 0 && cfg.XMax > cfg.XMin)
            {
                double startX = Math.Max(cfg.XMin, Math.Floor(topLeftWorld.X / cfg.XStep) * cfg.XStep);
                double endX = Math.Min(cfg.XMax, Math.Ceiling(bottomRightWorld.X / cfg.XStep) * cfg.XStep);
                float baseLabelY = (float)Clamp(originScreen.Y, 14, height - 24);

                for (double x = startX; x <= endX + 1e-6; x += cfg.XStep)
                {
                    SKPoint pTop = ToSKPoint(cfg.DistanceToPoint(x, cfg.YMax, _zoom, centerX, centerY));
                    SKPoint pBottom = ToSKPoint(cfg.DistanceToPoint(x, cfg.YMin, _zoom, centerX, centerY));
                    bool isZero = Math.Abs(x) < 1e-6;

                    canvas.DrawLine(pTop, pBottom, isZero ? _axisPaint : _minorGridPaint);

                    if (!isZero)
                    {
                        string text = $"{(x + cfg.XTickValueCompensation).ToString(cfg.TickFormat)}{cfg.Unit}";
                        float textW = _normalFont.MeasureText(text);
                        canvas.DrawText(text,
                            pBottom.X - textW * 0.5f + (float)cfg.XTickLabelPixelOffset.X,
                            baseLabelY + 11f + (float)cfg.XTickLabelPixelOffset.Y,
                            _normalFont, _textPaint);
                    }
                }
            }

            if (cfg.YStep > 0 && cfg.YMax > cfg.YMin)
            {
                double startY = Math.Max(cfg.YMin, Math.Floor(bottomRightWorld.Y / cfg.YStep) * cfg.YStep);
                double endY = Math.Min(cfg.YMax, Math.Ceiling(topLeftWorld.Y / cfg.YStep) * cfg.YStep);
                float baseLabelX = (float)Clamp(originScreen.X, 8, width - 65);

                for (double y = startY; y <= endY + 1e-6; y += cfg.YStep)
                {
                    SKPoint pLeft = ToSKPoint(cfg.DistanceToPoint(cfg.XMin, y, _zoom, centerX, centerY));
                    SKPoint pRight = ToSKPoint(cfg.DistanceToPoint(cfg.XMax, y, _zoom, centerX, centerY));
                    bool isZero = Math.Abs(y) < 1e-6;

                    canvas.DrawLine(pLeft, pRight, isZero ? _axisPaint : _minorGridPaint);

                    if (!isZero)
                    {
                        string text = $"{(y + cfg.YTickValueCompensation).ToString(cfg.TickFormat)}{cfg.Unit}";
                        canvas.DrawText(text,
                            baseLabelX + (float)cfg.YTickLabelPixelOffset.X,
                            pLeft.Y + 4f + (float)cfg.YTickLabelPixelOffset.Y,
                            _normalFont, _textPaint);
                    }
                }
            }

            SKPoint tl = ToSKPoint(cfg.DistanceToPoint(cfg.XMin, cfg.YMax, _zoom, centerX, centerY));
            SKPoint br = ToSKPoint(cfg.DistanceToPoint(cfg.XMax, cfg.YMin, _zoom, centerX, centerY));
            canvas.DrawRect(new SKRect(tl.X, tl.Y, br.X, br.Y), _borderPaint);

            if (cfg.ShowRadarRings)
            {
                double maxR = Math.Min(Math.Max(Math.Abs(cfg.XMin), Math.Abs(cfg.XMax)), Math.Max(Math.Abs(cfg.YMin), Math.Abs(cfg.YMax)));
                double ringStep = Math.Max(cfg.XStep, cfg.YStep);
                if (ringStep > 0)
                {
                    double sx = cfg.PixelsPerUnitX * _zoom;
                    double sy = cfg.PixelsPerUnitY * _zoom;
                    for (double r = ringStep; r <= maxR + 1e-6; r += ringStep)
                    {
                        float rx = (float)(r * sx);
                        float ry = (float)(r * sy);
                        canvas.DrawOval(originScreen, new SKSize(rx, ry), _ringPaint);
                    }
                }
            }

            if (cfg.ShowAxisArrowsAndTags)
                DrawAxisArrowsAndTags(canvas, cfg, width, height, centerX, centerY);

            canvas.DrawCircle(originScreen, 4f, _axisArrowFillPaint);
            _textPaint.Color = SKColors.Cyan;
            canvas.DrawText($"雷达原点({cfg.XTickValueCompensation:0.##},{cfg.YTickValueCompensation:0.##})",
                originScreen.X + 8, originScreen.Y + 14, _boldFont, _textPaint);

            _textPaint.Color = new SKColor(148, 163, 184);
            string badge = $"[SkiaSharp引擎] 比例: {cfg.PixelsPerUnitX * _zoom:F3} px/{cfg.Unit} | 缩放: {_zoom:P0}";
            canvas.DrawText(badge, 14, 22, _normalFont, _textPaint);
        }

        private void DrawAxisArrowsAndTags(SKCanvas canvas, RadarDisplayConfig cfg, double width, double height, double centerX, double centerY)
        {
            const float extend = 18f, margin = 16f;
            Point origin = cfg.DistanceToPoint(0, 0, _zoom, centerX, centerY);
            Point pXMin = cfg.DistanceToPoint(cfg.XMin, 0, _zoom, centerX, centerY);
            Point pXMax = cfg.DistanceToPoint(cfg.XMax, 0, _zoom, centerX, centerY);
            Point pYMax = cfg.DistanceToPoint(0, cfg.YMax, _zoom, centerX, centerY);
            Point pYMin = cfg.DistanceToPoint(0, cfg.YMin, _zoom, centerX, centerY);

            float axisY = (float)Clamp(origin.Y, margin + 24, height - margin - 34);
            float leftX = (float)Clamp(pXMin.X - extend, margin, width - margin - 40);
            float rightX = (float)Clamp(pXMax.X + extend, margin + 40, width - margin);

            canvas.DrawLine(leftX, axisY, rightX, axisY, _axisPaint);
            DrawArrowAndTag(canvas, new SKPoint(rightX, axisY), AxisDirection.PositiveX, cfg.PositiveXTag);
            DrawArrowAndTag(canvas, new SKPoint(leftX, axisY), AxisDirection.NegativeX, cfg.NegativeXTag);

            float axisX = (float)Clamp(origin.X, margin + 38, width - margin - 24);
            float topY = (float)Clamp(pYMax.Y - extend, margin, height - margin - 40);
            float bottomY = (float)Clamp(pYMin.Y + extend, margin + 40, height - margin);

            canvas.DrawLine(axisX, topY, axisX, bottomY, _axisPaint);
            DrawArrowAndTag(canvas, new SKPoint(axisX, topY), AxisDirection.PositiveY, cfg.PositiveYTag);
            DrawArrowAndTag(canvas, new SKPoint(axisX, bottomY), AxisDirection.NegativeY, cfg.NegativeYTag);
        }

        private void DrawArrowAndTag(SKCanvas canvas, SKPoint tip, AxisDirection dir, string tagText)
        {
            const float len = 10f, hw = 4.5f;
            using var path = new SKPath();
            path.MoveTo(tip);
            switch (dir)
            {
                case AxisDirection.PositiveX:
                    path.LineTo(tip.X - len, tip.Y - hw);
                    path.LineTo(tip.X - len, tip.Y + hw);
                    break;
                case AxisDirection.NegativeX:
                    path.LineTo(tip.X + len, tip.Y - hw);
                    path.LineTo(tip.X + len, tip.Y + hw);
                    break;
                case AxisDirection.PositiveY:
                    path.LineTo(tip.X - hw, tip.Y + len);
                    path.LineTo(tip.X + hw, tip.Y + len);
                    break;
                default:
                    path.LineTo(tip.X - hw, tip.Y - len);
                    path.LineTo(tip.X + hw, tip.Y - len);
                    break;
            }
            path.Close();
            canvas.DrawPath(path, _axisArrowFillPaint);

            if (string.IsNullOrWhiteSpace(tagText)) return;

            float textW = _boldFont.MeasureText(tagText);
            float boxW = textW + 10f, boxH = 18f;
            SKRect rect = dir switch
            {
                AxisDirection.PositiveX => new SKRect(tip.X - boxW + 2, tip.Y + 8, tip.X + 2, tip.Y + 8 + boxH),
                AxisDirection.NegativeX => new SKRect(tip.X - 2, tip.Y + 8, tip.X - 2 + boxW, tip.Y + 8 + boxH),
                AxisDirection.PositiveY => new SKRect(tip.X - boxW - 8, tip.Y - 2, tip.X - 8, tip.Y - 2 + boxH),
                _ => new SKRect(tip.X - boxW - 8, tip.Y - boxH + 2, tip.X - 8, tip.Y + 2)
            };

            canvas.DrawRoundRect(rect, 3f, 3f, _axisTagBgPaint);
            canvas.DrawRoundRect(rect, 3f, 3f, _axisPaint);
            _textPaint.Color = SKColors.Cyan;
            canvas.DrawText(tagText, rect.Left + 5f, rect.Bottom - 5f, _boldFont, _textPaint);
        }

        private RadarTarget? DrawTargetsBatch(SKCanvas canvas, RadarDisplayConfig cfg, double width, double height, double centerX, double centerY)
        {
            foreach (var list in _spatialGrid.Values)
            {
                list.Clear();
                _cellPool.Push(list);
            }
            _spatialGrid.Clear();

            var targets = TargetsSource;
            if (targets == null || targets.Count == 0) return null;

            double cullMinX = -40, cullMaxX = width + 40;
            double cullMinY = -40, cullMaxY = height + 40;

            RadarTarget? selectedTarget = null;
            int renderedTagCount = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];

                // 输入雷达目标距离 (t.X, t.Y) 和 Config 中的比例系数，直接转为屏幕 Point
                Point screenPt = cfg.DistanceToPoint(t.X, t.Y, _zoom, centerX, centerY);
                t.ScreenPosition = screenPt;

                bool isSelected = !string.IsNullOrEmpty(SelectedTargetId) && t.Id == SelectedTargetId;
                if (isSelected) selectedTarget = t;

                if (screenPt.X < cullMinX || screenPt.X > cullMaxX || screenPt.Y < cullMinY || screenPt.Y > cullMaxY)
                    continue;

                int cx = (int)Math.Floor(screenPt.X / CellSize);
                int cy = (int)Math.Floor(screenPt.Y / CellSize);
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
                    DrawSingleTarget(canvas, cfg, t, ToSKPoint(screenPt), false, drawTag);
                }
            }

            if (selectedTarget != null)
                DrawSingleTarget(canvas, cfg, selectedTarget, ToSKPoint(selectedTarget.ScreenPosition), true, true);

            _textPaint.Color = SKColors.LightGreen;
            canvas.DrawText($"在线目标: {targets.Count} 批", (float)(width - 135), 22, _boldFont, _textPaint);
            return selectedTarget;
        }

        private void DrawSingleTarget(SKCanvas canvas, RadarDisplayConfig cfg, RadarTarget t, SKPoint sp, bool isSelected, bool drawTag)
        {
            var shapeStyle = cfg.GetShapeStyle(t.TargetType);
            var stateStyle = cfg.GetStateStyle(t.TargetState, isSelected);

            SKColor targetCol = ToSKColor(stateStyle.TargetColor);
            SKColor strokeCol = isSelected ? SKColors.Gold : ToSKColor(shapeStyle.StrokeColor);
            float radius = (float)(isSelected ? shapeStyle.Size + 2.0 : shapeStyle.Size);

            if (isSelected || t.TargetState == RadarTargetState.Danger)
            {
                float haloR = isSelected ? 16f : 13f;
                _dynamicFillPaint.Color = ToSKColor(stateStyle.HaloColor);
                canvas.DrawCircle(sp, haloR, _dynamicFillPaint);

                _dynamicStrokePaint.Color = targetCol;
                _dynamicStrokePaint.StrokeWidth = 1.6f;
                canvas.DrawCircle(sp, haloR, _dynamicStrokePaint);
            }

            if (t.TargetState != RadarTargetState.Stopped)
            {
                double rad = (90.0 - t.Heading) * Math.PI / 180.0;
                float vecLen = (float)Clamp(11.0 + t.Speed * 0.15, 11.0, 26.0);
                _dynamicStrokePaint.Color = targetCol;
                _dynamicStrokePaint.StrokeWidth = 1.5f;
                canvas.DrawLine(sp.X, sp.Y,
                    sp.X + (float)Math.Cos(rad) * vecLen,
                    sp.Y - (float)Math.Sin(rad) * vecLen,
                    _dynamicStrokePaint);
            }

            _dynamicFillPaint.Color = targetCol;
            _dynamicStrokePaint.Color = strokeCol;
            _dynamicStrokePaint.StrokeWidth = 1.3f;
            DrawSkiaShape(canvas, shapeStyle.Shape, sp, radius, t.Heading);

            if (drawTag && !string.IsNullOrEmpty(t.Id))
            {
                var font = isSelected ? _boldFont : _normalFont;
                float textW = font.MeasureText(t.Id);
                float boxW = textW + 10f;
                float boxH = 16f;
                SKRect tagRect = new SKRect(sp.X + 10f, sp.Y - boxH - 8f, sp.X + 10f + boxW, sp.Y - 8f);

                _dynamicStrokePaint.Color = ToSKColor(stateStyle.TagBorderColor);
                _dynamicStrokePaint.StrokeWidth = 1.1f;

                canvas.DrawLine(sp.X + 3f, sp.Y - 3f, tagRect.Left, tagRect.Bottom, _dynamicStrokePaint);

                _dynamicFillPaint.Color = ToSKColor(stateStyle.TagBackgroundColor);
                canvas.DrawRoundRect(tagRect, 3f, 3f, _dynamicFillPaint);
                canvas.DrawRoundRect(tagRect, 3f, 3f, _dynamicStrokePaint);

                _dynamicFillPaint.Color = targetCol;
                canvas.DrawRect(tagRect.Left, tagRect.Top, 2.5f, tagRect.Height, _dynamicFillPaint);

                _textPaint.Color = SKColors.White;
                canvas.DrawText(t.Id, tagRect.Left + 5.5f, tagRect.Bottom - 4f, font, _textPaint);
            }
        }

        private void DrawSkiaShape(SKCanvas canvas, TargetSymbolShape shape, SKPoint c, float r, double headingDeg)
        {
            switch (shape)
            {
                case TargetSymbolShape.Triangle:
                    {
                        double rad = (90.0 - headingDeg) * Math.PI / 180.0;
                        using var path = new SKPath();
                        path.MoveTo(c.X + (float)Math.Cos(rad) * r * 1.45f, c.Y - (float)Math.Sin(rad) * r * 1.45f);
                        path.LineTo(c.X + (float)Math.Cos(rad + 2.45) * r, c.Y - (float)Math.Sin(rad + 2.45) * r);
                        path.LineTo(c.X + (float)Math.Cos(rad - 2.45) * r, c.Y - (float)Math.Sin(rad - 2.45) * r);
                        path.Close();
                        canvas.DrawPath(path, _dynamicFillPaint);
                        canvas.DrawPath(path, _dynamicStrokePaint);
                        break;
                    }
                case TargetSymbolShape.Diamond:
                    {
                        using var path = new SKPath();
                        path.MoveTo(c.X, c.Y - r * 1.25f);
                        path.LineTo(c.X + r * 1.15f, c.Y);
                        path.LineTo(c.X, c.Y + r * 1.25f);
                        path.LineTo(c.X - r * 1.15f, c.Y);
                        path.Close();
                        canvas.DrawPath(path, _dynamicFillPaint);
                        canvas.DrawPath(path, _dynamicStrokePaint);
                        break;
                    }
                case TargetSymbolShape.Square:
                    var sq = new SKRect(c.X - r, c.Y - r, c.X + r, c.Y + r);
                    canvas.DrawRect(sq, _dynamicFillPaint);
                    canvas.DrawRect(sq, _dynamicStrokePaint);
                    break;
                case TargetSymbolShape.Cross:
                    _dynamicStrokePaint.Color = _dynamicFillPaint.Color;
                    _dynamicStrokePaint.StrokeWidth = 2.0f;
                    canvas.DrawLine(c.X - r, c.Y - r, c.X + r, c.Y + r, _dynamicStrokePaint);
                    canvas.DrawLine(c.X - r, c.Y + r, c.X + r, c.Y - r, _dynamicStrokePaint);
                    break;
                default:
                    canvas.DrawCircle(c, r, _dynamicFillPaint);
                    canvas.DrawCircle(c, r, _dynamicStrokePaint);
                    break;
            }
        }

        private void DrawSelectedTargetHud(SKCanvas canvas, RadarDisplayConfig cfg, RadarTarget? target, double height)
        {
            float panelW = 320f;
            float panelH = target == null ? 54f : 255f;
            float margin = 14f;
            SKRect hudRect = new SKRect(margin, (float)height - panelH - margin, margin + panelW, (float)height - margin);

            _hudBorderPaint.Color = target != null ? SKColors.Gold : new SKColor(71, 85, 105);
            canvas.DrawRoundRect(hudRect, 6f, 6f, _hudBgPaint);
            canvas.DrawRoundRect(hudRect, 6f, 6f, _hudBorderPaint);

            if (target == null)
            {
                _textPaint.Color = SKColors.LightGray;
                canvas.DrawText("目标详细信息：未选中目标", hudRect.Left + 12, hudRect.Top + 22, _boldFont, _textPaint);
                _textPaint.Color = SKColors.Gray;
                canvas.DrawText("点击平面内任意运动目标查看完整雷达参数", hudRect.Left + 12, hudRect.Top + 42, _normalFont, _textPaint);
                return;
            }

            float x = hudRect.Left + 12;
            float y = hudRect.Top + 23;
            const float step = 19.5f;

            _textPaint.Color = SKColors.Gold;
            canvas.DrawText($"目标批号：{target.Id}   [{target.TargetType}]", x, y, _hudTitleFont, _textPaint); y += 23;

            _textPaint.Color = ToSKColor(cfg.GetStateStyle(target.TargetState, false).TargetColor);
            canvas.DrawText($"雷达状态：{target.TargetState}", x, y, _boldFont, _textPaint); y += step;

            _textPaint.Color = SKColors.White;
            canvas.DrawText($"航迹状态：{target.TrackStatus}   置信度：{target.ExistenceProbability:P1}", x, y, _normalFont, _textPaint); y += step;

            _textPaint.Color = SKColors.Cyan;
            canvas.DrawText($"补偿坐标：X = {target.X + cfg.XTickValueCompensation:F1}{cfg.Unit},  Y = {target.Y + cfg.YTickValueCompensation:F1}{cfg.Unit}", x, y, _normalFont, _textPaint); y += step;

            _textPaint.Color = SKColors.White;
            canvas.DrawText($"极 坐 标：距离 = {target.Range:F1}{cfg.Unit},  方位 = {target.Azimuth:F2}°", x, y, _normalFont, _textPaint); y += step;

            _textPaint.Color = SKColors.LightGreen;
            canvas.DrawText($"运动状态：速度 = {target.Speed:F2} m/s,  航向 = {target.Heading:F1}°", x, y, _normalFont, _textPaint); y += step;

            _textPaint.Color = SKColors.White;
            canvas.DrawText($"加 速 度：{target.Acceleration:+0.00;-0.00;0.00} m/s²", x, y, _normalFont, _textPaint); y += step;

            _textPaint.Color = SKColors.LightSkyBlue;
            canvas.DrawText($"信号特征：SNR = {target.Snr:F1} dB,  RCS = {target.Rcs:F2} m²", x, y, _normalFont, _textPaint); y += step;

            _textPaint.Color = new SKColor(148, 163, 184);
            canvas.DrawText($"点迹时间：{target.Timestamp:HH:mm:ss.fff}", x, y, _normalFont, _textPaint);
        }

        private static SKColor ToSKColor(Color c) => new SKColor(c.R, c.G, c.B, c.A);

        private static double Clamp(double val, double min, double max)
            => val < min ? min : (val > max ? max : val);

        #endregion
    }
}