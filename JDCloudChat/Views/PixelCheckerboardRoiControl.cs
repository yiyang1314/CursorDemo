using JDCloudChat.Models;
using JDCloudChat.Models.ChibiAnimeStudio.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JDCloudChat.Views
{
    public enum RoiInteractionMode
    {
        None,       // 浏览 / 绘制完成态
        Draw,       // 绘制态
        Select      // 仅用于选中/不选中（供抠图使用）
    }

    public sealed class PixelCheckerboardRoiControl : FrameworkElement
    {
        private enum DragMode
        {
            None,
            PanCanvas,
            CreatingShape,
            MoveShape,
            DragVertex,
            DragBoxCorner,
            DragCrossSize,
            DragEllipseRadiusX,
            DragEllipseRadiusY,
            DragOuterRadius,
            DragInnerRadius,
            DragCornerRadius,
            RotateShape
        }

        private readonly VisualCollection _visuals;
        private readonly DrawingVisual _backdropVisual = new DrawingVisual();
        private readonly DrawingVisual _imageVisual = new DrawingVisual();
        private readonly DrawingVisual _roiVisual = new DrawingVisual();

        private BitmapSource _bitmap;
        private string _imagePath;
        private readonly List<RoiShapeData> _shapes = new List<RoiShapeData>();
        private RoiShapeData _activeShape;          // 仅用于“选中/不选中”（抠图目标）
        private RoiShapeData _editingShape;         // 独立修改目标（仅 IsModifying == true 时有效）
        private string _editingSnapshotJson;        // 修改前快照，支持取消修改回滚
        private RoiShapeData _creatingShape;
        private Point _creatingStartImage;
        private Point _polygonHoverPoint;

        private Rect _checkerboardRect = new Rect(20, 20, 800, 600);
        private double _zoom = 1.0;
        private Vector _panOffset = new Vector(70, 50);

        private DragMode _dragMode = DragMode.None;
        private Point _lastMouseScreen;
        private int _activeHandleIndex = -1;

        public event Action<Point, bool> CursorPixelChanged;
        public event Action<RoiShapeData> SelectionChanged;
        public event Action<RoiInteractionMode, bool> EditorStateChanged;
        public event Action ShapesModified;

        #region DependencyProperties

        public static readonly DependencyProperty InteractionModeProperty =
            DependencyProperty.Register(
                nameof(InteractionMode),
                typeof(RoiInteractionMode),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(RoiInteractionMode.None, OnEditorStatePropertyChanged));

        public RoiInteractionMode InteractionMode
        {
            get { return (RoiInteractionMode)GetValue(InteractionModeProperty); }
            set { SetValue(InteractionModeProperty, value); }
        }

        public static readonly DependencyProperty IsModifyingProperty =
            DependencyProperty.Register(
                nameof(IsModifying),
                typeof(bool),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(false, OnEditorStatePropertyChanged));

        /// <summary>独立修改标识：仅在为 true 时显示绿色控制锚点并允许修改 ROI</summary>
        public bool IsModifying
        {
            get { return (bool)GetValue(IsModifyingProperty); }
            set { SetValue(IsModifyingProperty, value); }
        }

        private static void OnEditorStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PixelCheckerboardRoiControl ctrl = (PixelCheckerboardRoiControl)d;
            if (ctrl.InteractionMode == RoiInteractionMode.Draw && ctrl.IsModifying)
            {
                ctrl.SetValue(IsModifyingProperty, false);
            }
            if (ctrl.InteractionMode != RoiInteractionMode.Draw && ctrl._creatingShape != null)
            {
                ctrl._creatingShape = null;
                ctrl._dragMode = DragMode.None;
            }
            if (!ctrl.IsModifying)
            {
                ctrl._editingShape = null;
                ctrl._editingSnapshotJson = null;
                if (ctrl._dragMode != DragMode.PanCanvas && ctrl._dragMode != DragMode.CreatingShape)
                    ctrl._dragMode = DragMode.None;
            }
            if (ctrl.EditorStateChanged != null)
                ctrl.EditorStateChanged(ctrl.InteractionMode, ctrl.IsModifying);
            ctrl.RenderRoiLayer();
        }

        public static readonly DependencyProperty CurrentToolProperty =
            DependencyProperty.Register(
                nameof(CurrentTool),
                typeof(RoiToolType),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(RoiToolType.Circle));

        public RoiToolType CurrentTool
        {
            get { return (RoiToolType)GetValue(CurrentToolProperty); }
            set { SetValue(CurrentToolProperty, value); }
        }

        public static readonly DependencyProperty CheckerboardWidthProperty =
            DependencyProperty.Register(
                nameof(CheckerboardWidth),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(double.NaN, OnLayoutParamChanged));

        public double CheckerboardWidth
        {
            get { return (double)GetValue(CheckerboardWidthProperty); }
            set { SetValue(CheckerboardWidthProperty, value); }
        }

        public static readonly DependencyProperty CheckerboardHeightProperty =
            DependencyProperty.Register(
                nameof(CheckerboardHeight),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(double.NaN, OnLayoutParamChanged));

        public double CheckerboardHeight
        {
            get { return (double)GetValue(CheckerboardHeightProperty); }
            set { SetValue(CheckerboardHeightProperty, value); }
        }

        public static readonly DependencyProperty CanvasPaddingProperty =
            DependencyProperty.Register(
                nameof(CanvasPadding),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(20.0, OnLayoutParamChanged));

        public double CanvasPadding
        {
            get { return (double)GetValue(CanvasPaddingProperty); }
            set { SetValue(CanvasPaddingProperty, value); }
        }

        public static readonly DependencyProperty ImageMarginXProperty =
            DependencyProperty.Register(
                nameof(ImageMarginX),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(50.0, OnLayoutParamChanged));

        public double ImageMarginX
        {
            get { return (double)GetValue(ImageMarginXProperty); }
            set { SetValue(ImageMarginXProperty, value); }
        }

        public static readonly DependencyProperty ImageMarginYProperty =
            DependencyProperty.Register(
                nameof(ImageMarginY),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(30.0, OnLayoutParamChanged));

        public double ImageMarginY
        {
            get { return (double)GetValue(ImageMarginYProperty); }
            set { SetValue(ImageMarginYProperty, value); }
        }

        public static readonly DependencyProperty RoiStrokeThicknessProperty =
            DependencyProperty.Register(
                nameof(RoiStrokeThickness),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(2.0, OnRoiStylePropertyChanged));

        public double RoiStrokeThickness
        {
            get { return (double)GetValue(RoiStrokeThicknessProperty); }
            set { SetValue(RoiStrokeThicknessProperty, value); }
        }

        public static readonly DependencyProperty RoiStrokeColorProperty =
            DependencyProperty.Register(
                nameof(RoiStrokeColor),
                typeof(Color),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(Color.FromRgb(59, 130, 246), OnRoiStylePropertyChanged));

        public Color RoiStrokeColor
        {
            get { return (Color)GetValue(RoiStrokeColorProperty); }
            set { SetValue(RoiStrokeColorProperty, value); }
        }

        public static readonly DependencyProperty RoiFillColorProperty =
            DependencyProperty.Register(
                nameof(RoiFillColor),
                typeof(Color),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(Colors.Transparent, OnRoiStylePropertyChanged));

        public Color RoiFillColor
        {
            get { return (Color)GetValue(RoiFillColorProperty); }
            set { SetValue(RoiFillColorProperty, value); }
        }

        public static readonly DependencyProperty RoiSelectedColorProperty =
            DependencyProperty.Register(
                nameof(RoiSelectedColor),
                typeof(Color),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(Color.FromRgb(250, 204, 21), OnVisualRedrawPropertyChanged));

        public Color RoiSelectedColor
        {
            get { return (Color)GetValue(RoiSelectedColorProperty); }
            set { SetValue(RoiSelectedColorProperty, value); }
        }

        public static readonly DependencyProperty DefaultCircleRadiusProperty =
            DependencyProperty.Register(
                nameof(DefaultCircleRadius),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(50.0, OnCircleParamPropertyChanged));

        public double DefaultCircleRadius
        {
            get { return (double)GetValue(DefaultCircleRadiusProperty); }
            set { SetValue(DefaultCircleRadiusProperty, value); }
        }

        public static readonly DependencyProperty DefaultRingGapProperty =
            DependencyProperty.Register(
                nameof(DefaultRingGap),
                typeof(double),
                typeof(PixelCheckerboardRoiControl),
                new FrameworkPropertyMetadata(20.0, OnCircleParamPropertyChanged));

        public double DefaultRingGap
        {
            get { return (double)GetValue(DefaultRingGapProperty); }
            set { SetValue(DefaultRingGapProperty, value); }
        }

        private static void OnLayoutParamChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((PixelCheckerboardRoiControl)d).FitToView();
        }

        private static void OnVisualRedrawPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((PixelCheckerboardRoiControl)d).RenderRoiLayer();
        }

        private static void OnRoiStylePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PixelCheckerboardRoiControl ctrl = (PixelCheckerboardRoiControl)d;
            RoiShapeData target = ctrl._editingShape ?? ctrl._activeShape;
            if (target != null)
            {
                target.StrokeThickness = Math.Max(0.5, ctrl.RoiStrokeThickness);
                Color sc = ctrl.RoiStrokeColor;
                Color fc = ctrl.RoiFillColor;
                target.StrokeColor = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", sc.A, sc.R, sc.G, sc.B);
                target.FillColor = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", fc.A, fc.R, fc.G, fc.B);
                if (ctrl.ShapesModified != null) ctrl.ShapesModified();
            }
            ctrl.RenderRoiLayer();
        }

        private static void OnCircleParamPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PixelCheckerboardRoiControl ctrl = (PixelCheckerboardRoiControl)d;
            RoiShapeData target = ctrl._editingShape ?? ctrl._activeShape;
            if (target != null)
            {
                if (target.Type == RoiToolType.Circle)
                {
                    target.RadiusX = Math.Max(4.0, ctrl.DefaultCircleRadius);
                    target.RadiusY = Math.Max(4.0, ctrl.DefaultCircleRadius);
                    ctrl.ClampShapeToImageBounds(target);
                }
                else if (target.Type == RoiToolType.Ring)
                {
                    target.OuterRadius = Math.Max(6.0, ctrl.DefaultCircleRadius);
                    target.InnerRadius = Math.Max(2.0, target.OuterRadius - Math.Max(2.0, ctrl.DefaultRingGap));
                    ctrl.ClampShapeToImageBounds(target);
                }
                if (ctrl.SelectionChanged != null) ctrl.SelectionChanged(target);
                if (ctrl.ShapesModified != null) ctrl.ShapesModified();
            }
            ctrl.RenderRoiLayer();
        }

        #endregion

        public bool HasImage { get { return _bitmap != null; } }
        public IReadOnlyList<RoiShapeData> Shapes { get { return _shapes; } }
        public RoiShapeData SelectedShape { get { return _activeShape; } }
        public RoiShapeData EditingShape { get { return _editingShape; } }

        public PixelCheckerboardRoiControl()
        {
            ClipToBounds = true;
            Focusable = true;
            _visuals = new VisualCollection(this) { _backdropVisual, _imageVisual, _roiVisual };
            SizeChanged += delegate { FitToView(); };
        }

        protected override int VisualChildrenCount { get { return _visuals.Count; } }
        protected override Visual GetVisualChild(int index) { return _visuals[index]; }

        #region 独立指令（绘制 / 取消绘制 / 选中 / 不选中 / 修改 / 完成修改 / 取消修改 / 删除 / 清除）

        public void BeginDraw()
        {
            if (_bitmap == null) return;
            CommitModify();
            InteractionMode = RoiInteractionMode.Draw;
        }

        public void CancelDraw()
        {
            _creatingShape = null;
            _dragMode = DragMode.None;
            if (InteractionMode == RoiInteractionMode.Draw) InteractionMode = RoiInteractionMode.None;
            RenderRoiLayer();
        }

        public void EnterSelectMode()
        {
            if (_creatingShape != null) _creatingShape = null;
            CommitModify();
            InteractionMode = RoiInteractionMode.Select;
        }

        public void UnselectAll()
        {
            SelectShape(null);
            if (InteractionMode == RoiInteractionMode.Select) InteractionMode = RoiInteractionMode.None;
            RenderRoiLayer();
        }

        /// <summary>进入独立修改态（不依赖选中状态；若当前有选中图形则优先修改它，否则点击图形进入修改）</summary>
        public void BeginModify()
        {
            if (_bitmap == null) return;
            _creatingShape = null;
            _dragMode = DragMode.None;
            InteractionMode = RoiInteractionMode.None;

            RoiShapeData target = _activeShape ?? (_shapes.Count > 0 ? _shapes[_shapes.Count - 1] : null);
            if (target != null)
            {
                AttachEditingShape(target);
            }
            IsModifying = true;
            RenderRoiLayer();
        }

        /// <summary>右键/显式确认完成修改</summary>
        public void CommitModify()
        {
            if (!IsModifying && _editingShape == null) return;
            if (_editingShape != null && _bitmap != null)
            {
                ClampShapeToImageBounds(_editingShape);
                _editingShape.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                if (ShapesModified != null) ShapesModified();
            }
            _editingShape = null;
            _editingSnapshotJson = null;
            _dragMode = DragMode.None;
            _activeHandleIndex = -1;
            IsModifying = false;
            RenderRoiLayer();
        }

        /// <summary>取消修改并回滚到修改前快照</summary>
        public void CancelModify()
        {
            if (_editingShape != null && !string.IsNullOrEmpty(_editingSnapshotJson))
            {
                int idx = _shapes.IndexOf(_editingShape);
                RoiShapeData restored = JsonConvert.DeserializeObject<RoiShapeData>(_editingSnapshotJson);
                if (idx >= 0 && restored != null)
                {
                    restored.IsSelected = _editingShape.IsSelected;
                    if (_bitmap != null) restored.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                    _shapes[idx] = restored;
                    if (_activeShape == _editingShape) _activeShape = restored;
                    if (SelectionChanged != null) SelectionChanged(_activeShape);
                }
            }
            _editingShape = null;
            _editingSnapshotJson = null;
            _dragMode = DragMode.None;
            _activeHandleIndex = -1;
            IsModifying = false;
            RenderRoiLayer();
        }

        public void DeleteSelectedShape()
        {
            RoiShapeData target = IsModifying ? _editingShape : _activeShape;
            if (target == null) return;
            _shapes.Remove(target);
            if (_editingShape == target) { _editingShape = null; _editingSnapshotJson = null; IsModifying = false; }
            if (_activeShape == target) SelectShape(null);
            if (ShapesModified != null) ShapesModified();
            RenderRoiLayer();
        }

        public void ClearAllShapes()
        {
            _shapes.Clear();
            _creatingShape = null;
            _editingShape = null;
            _editingSnapshotJson = null;
            _dragMode = DragMode.None;
            SelectShape(null);
            IsModifying = false;
            InteractionMode = RoiInteractionMode.None;
            if (ShapesModified != null) ShapesModified();
            RenderRoiLayer();
        }

        private void AttachEditingShape(RoiShapeData shape)
        {
            _editingShape = shape;
            _editingSnapshotJson = JsonConvert.SerializeObject(shape);
        }

        #endregion

        #region 布局、导入导出与抠图

        private void UpdateCheckerboardBounds()
        {
            double pad = Math.Max(0.0, CanvasPadding);
            double availW = Math.Max(1.0, ActualWidth - pad * 2.0);
            double availH = Math.Max(1.0, ActualHeight - pad * 2.0);

            double targetW = (double.IsNaN(CheckerboardWidth) || CheckerboardWidth <= 0) ? availW : CheckerboardWidth;
            double targetH = (double.IsNaN(CheckerboardHeight) || CheckerboardHeight <= 0) ? availH : CheckerboardHeight;

            double scale = Math.Min(1.0, Math.Min(availW / targetW, availH / targetH));
            double cbW = targetW * scale;
            double cbH = targetH * scale;

            double cbX = pad + (availW - cbW) * 0.5;
            double cbY = pad + (availH - cbH) * 0.5;
            _checkerboardRect = new Rect(cbX, cbY, cbW, cbH);
        }

        public void LoadImage(string filePath)
        {
            BitmapImage bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(filePath);
            bmp.EndInit();
            bmp.Freeze();

            _bitmap = bmp;
            _imagePath = filePath;
            FitToView();
        }

        public void FitToView()
        {
            if (ActualWidth <= 20 || ActualHeight <= 20) return;

            UpdateCheckerboardBounds();

            if (_bitmap != null)
            {
                double marginX = Math.Min(ImageMarginX, _checkerboardRect.Width * 0.25);
                double marginY = Math.Min(ImageMarginY, _checkerboardRect.Height * 0.25);

                double innerW = Math.Max(40.0, _checkerboardRect.Width - marginX * 2.0);
                double innerH = Math.Max(40.0, _checkerboardRect.Height - marginY * 2.0);

                _zoom = ClampDouble(Math.Min(innerW / _bitmap.PixelWidth, innerH / _bitmap.PixelHeight), 0.02, 60.0);
                _panOffset = new Vector(
                    _checkerboardRect.Left + (_checkerboardRect.Width - _bitmap.PixelWidth * _zoom) * 0.5,
                    _checkerboardRect.Top + (_checkerboardRect.Height - _bitmap.PixelHeight * _zoom) * 0.5);
            }

            RenderBackdropLayer();
            RenderImageLayer();
            RenderRoiLayer();
        }

        public PixelBoundingBox ExportSelectedMattingPng(string outputPngPath, bool cropToBoundingBox = true)
        {
            if (_bitmap == null) throw new InvalidOperationException("请先导入底图后再执行抠图。");
            if (_activeShape == null) throw new InvalidOperationException("请先使用「选中」选择一个封闭 ROI 再抠图。");
            return RoiImageExtractor.ExtractMattingPng(_bitmap, _activeShape, outputPngPath, cropToBoundingBox);
        }

        public void ExportToJsonFile(string jsonPath)
        {
            int w = _bitmap != null ? _bitmap.PixelWidth : 0;
            int h = _bitmap != null ? _bitmap.PixelHeight : 0;
            for (int i = 0; i < _shapes.Count; i++) _shapes[i].RecalculatePixelMetrics(w, h);

            RoiDocument doc = new RoiDocument
            {
                ImageFileName = _imagePath != null ? Path.GetFileName(_imagePath) : null,
                ImageWidth = w,
                ImageHeight = h,
                Shapes = new List<RoiShapeData>(_shapes)
            };
            File.WriteAllText(jsonPath, JsonConvert.SerializeObject(doc, Formatting.Indented));
        }

        public void ImportFromJsonFile(string jsonPath)
        {
            RoiDocument doc = JsonConvert.DeserializeObject<RoiDocument>(File.ReadAllText(jsonPath));
            if (doc == null) throw new InvalidDataException("无效的 ROI JSON 文件");

            _shapes.Clear();
            for (int i = 0; i < doc.Shapes.Count; i++)
            {
                RoiShapeData s = doc.Shapes[i];
                s.IsSelected = false;
                if (_bitmap != null) ClampShapeToImageBounds(s);
                _shapes.Add(s);
            }
            SelectShape(null);
            _editingShape = null;
            _editingSnapshotJson = null;
            IsModifying = false;
            if (ShapesModified != null) ShapesModified();
            RenderRoiLayer();
        }

        public void SetSelectedRotation(double angleDegrees)
        {
            RoiShapeData target = IsModifying ? _editingShape : _activeShape;
            if (target == null) return;
            target.RotationAngle = Math.Round((angleDegrees % 360.0 + 360.0) % 360.0, 1);
            if (_bitmap != null) target.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
            if (SelectionChanged != null) SelectionChanged(_activeShape);
            if (ShapesModified != null) ShapesModified();
            RenderRoiLayer();
        }

        private void SelectShape(RoiShapeData shape)
        {
            for (int i = 0; i < _shapes.Count; i++) _shapes[i].IsSelected = false;
            _activeShape = shape;
            if (_activeShape != null)
            {
                _activeShape.IsSelected = true;
                if (_bitmap != null) _activeShape.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
            }
            if (SelectionChanged != null) SelectionChanged(_activeShape);
        }

        private Point ScreenToImage(Point screen) { return new Point((screen.X - _panOffset.X) / _zoom, (screen.Y - _panOffset.Y) / _zoom); }
        private Point ImageToScreen(Point img) { return new Point(img.X * _zoom + _panOffset.X, img.Y * _zoom + _panOffset.Y); }

        private Point ClampToImage(Point imgPt)
        {
            if (_bitmap == null) return imgPt;
            return new Point(ClampDouble(imgPt.X, 0, _bitmap.PixelWidth), ClampDouble(imgPt.Y, 0, _bitmap.PixelHeight));
        }

        private void ClampShapeToImageBounds(RoiShapeData s)
        {
            if (_bitmap == null) return;
            int w = _bitmap.PixelWidth;
            int h = _bitmap.PixelHeight;
            s.X1 = ClampDouble(s.X1, 0, w);
            s.Y1 = ClampDouble(s.Y1, 0, h);
            s.X2 = ClampDouble(s.X2, 0, w);
            s.Y2 = ClampDouble(s.Y2, 0, h);
            s.CenterX = ClampDouble(s.CenterX, 0, w);
            s.CenterY = ClampDouble(s.CenterY, 0, h);
            s.CrossSize = ClampDouble(s.CrossSize, 4.0, Math.Max(w, h));

            double maxRx = Math.Min(s.CenterX, w - s.CenterX);
            double maxRy = Math.Min(s.CenterY, h - s.CenterY);
            s.RadiusX = ClampDouble(s.RadiusX, 2.0, Math.Max(2.0, maxRx));
            s.RadiusY = ClampDouble(s.RadiusY, 2.0, Math.Max(2.0, maxRy));

            double maxRadius = Math.Min(maxRx, maxRy);
            s.OuterRadius = ClampDouble(s.OuterRadius, 2.0, Math.Max(2.0, maxRadius));
            s.InnerRadius = ClampDouble(s.InnerRadius, 0.0, Math.Max(0.0, s.OuterRadius - 2.0));

            for (int i = 0; i < s.Vertices.Count; i++)
            {
                s.Vertices[i].X = ClampDouble(s.Vertices[i].X, 0, w);
                s.Vertices[i].Y = ClampDouble(s.Vertices[i].Y, 0, h);
            }
            s.RecalculatePixelMetrics(w, h);
        }

        #endregion

        #region 渲染层

        private void RenderBackdropLayer()
        {
            using (DrawingContext dc = _backdropVisual.RenderOpen())
            {
                if (ActualWidth <= 0 || ActualHeight <= 0) return;

                SolidColorBrush outerBg = new SolidColorBrush(Color.FromRgb(15, 23, 42));
                outerBg.Freeze();
                dc.DrawRectangle(outerBg, null, new Rect(0, 0, ActualWidth, ActualHeight));

                SolidColorBrush cbBase = new SolidColorBrush(Color.FromRgb(235, 235, 240));
                Pen cbBorder = new Pen(new SolidColorBrush(Color.FromRgb(100, 116, 139)), 1.5);
                cbBase.Freeze();
                cbBorder.Freeze();
                dc.DrawRectangle(cbBase, cbBorder, _checkerboardRect);

                dc.PushClip(new RectangleGeometry(_checkerboardRect));
                double pixelStep = _zoom >= 3.0 ? 1.0 : Math.Ceiling(4.0 / _zoom);
                double cellScreenSize = pixelStep * _zoom;

                int startCol = (int)Math.Floor((_checkerboardRect.Left - _panOffset.X) / cellScreenSize) - 1;
                int endCol = (int)Math.Ceiling((_checkerboardRect.Right - _panOffset.X) / cellScreenSize) + 1;
                int startRow = (int)Math.Floor((_checkerboardRect.Top - _panOffset.Y) / cellScreenSize) - 1;
                int endRow = (int)Math.Ceiling((_checkerboardRect.Bottom - _panOffset.Y) / cellScreenSize) + 1;

                SolidColorBrush darkCellBrush = new SolidColorBrush(Color.FromRgb(30, 32, 38));
                darkCellBrush.Freeze();

                StreamGeometry darkSquares = new StreamGeometry();
                using (StreamGeometryContext ctx = darkSquares.Open())
                {
                    for (int r = startRow; r <= endRow; r++)
                    {
                        double y = _panOffset.Y + r * cellScreenSize;
                        for (int c = startCol; c <= endCol; c++)
                        {
                            if (((r + c) & 1) != 0) continue;
                            double x = _panOffset.X + c * cellScreenSize;
                            ctx.BeginFigure(new Point(x, y), true, true);
                            ctx.LineTo(new Point(x + cellScreenSize, y), false, false);
                            ctx.LineTo(new Point(x + cellScreenSize, y + cellScreenSize), false, false);
                            ctx.LineTo(new Point(x, y + cellScreenSize), false, false);
                        }
                    }
                }
                darkSquares.Freeze();
                dc.DrawGeometry(darkCellBrush, null, darkSquares);
                dc.Pop();
            }
        }

        private void RenderImageLayer()
        {
            using (DrawingContext dc = _imageVisual.RenderOpen())
            {
                if (ActualWidth <= 0 || ActualHeight <= 0) return;
                double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

                if (_bitmap == null)
                {
                    string hint = string.Format("可视像素画布 ({0:F0}×{1:F0}) · 请导入底图并点击「绘制」",
                        _checkerboardRect.Width, _checkerboardRect.Height);
                    FormattedText ft = new FormattedText(hint, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        new Typeface("Microsoft YaHei"), 13, Brushes.White, dpi);
                    Point pos = new Point(
                        _checkerboardRect.Left + (_checkerboardRect.Width - ft.Width) * 0.5,
                        _checkerboardRect.Top + (_checkerboardRect.Height - ft.Height) * 0.5);
                    SolidColorBrush bg = new SolidColorBrush(Color.FromArgb(215, 15, 23, 42));
                    bg.Freeze();
                    dc.DrawRoundedRectangle(bg, null, new Rect(pos.X - 14, pos.Y - 8, ft.Width + 28, ft.Height + 16), 8, 8);
                    dc.DrawText(ft, pos);
                    return;
                }

                dc.PushClip(new RectangleGeometry(_checkerboardRect));
                Rect imgRect = new Rect(_panOffset.X, _panOffset.Y, _bitmap.PixelWidth * _zoom, _bitmap.PixelHeight * _zoom);
                RenderOptions.SetBitmapScalingMode(_imageVisual, _zoom >= 3.0 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
                dc.DrawImage(_bitmap, imgRect);

                Pen borderPen = new Pen(new SolidColorBrush(Color.FromRgb(59, 130, 246)), 1.5);
                borderPen.Freeze();
                dc.DrawRectangle(null, borderPen, imgRect);

                if (_zoom >= 6.0)
                {
                    Pen gridPen = new Pen(new SolidColorBrush(Color.FromArgb(110, 148, 163, 184)), 0.7);
                    gridPen.Freeze();
                    int startCol = Math.Max(1, (int)Math.Floor((_checkerboardRect.Left - _panOffset.X) / _zoom));
                    int endCol = Math.Min(_bitmap.PixelWidth - 1, (int)Math.Ceiling((_checkerboardRect.Right - _panOffset.X) / _zoom));
                    for (int x = startCol; x <= endCol; x++)
                    {
                        double sx = imgRect.Left + x * _zoom;
                        dc.DrawLine(gridPen, new Point(sx, Math.Max(_checkerboardRect.Top, imgRect.Top)), new Point(sx, Math.Min(_checkerboardRect.Bottom, imgRect.Bottom)));
                    }
                    int startRow = Math.Max(1, (int)Math.Floor((_checkerboardRect.Top - _panOffset.Y) / _zoom));
                    int endRow = Math.Min(_bitmap.PixelHeight - 1, (int)Math.Ceiling((_checkerboardRect.Bottom - _panOffset.Y) / _zoom));
                    for (int y = startRow; y <= endRow; y++)
                    {
                        double sy = imgRect.Top + y * _zoom;
                        dc.DrawLine(gridPen, new Point(Math.Max(_checkerboardRect.Left, imgRect.Left), sy), new Point(Math.Min(_checkerboardRect.Right, imgRect.Right), sy));
                    }
                }
                dc.Pop();

                long totalPixels = (long)_bitmap.PixelWidth * _bitmap.PixelHeight;
                string sizeTag = string.Format("图片像素: {0} × {1} px ({2:N0} px) | 缩放: {3:F0}%",
                    _bitmap.PixelWidth, _bitmap.PixelHeight, totalPixels, _zoom * 100.0);
                FormattedText sizeFt = new FormattedText(sizeTag, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"), 11.5, Brushes.White, dpi);

                double badgeW = sizeFt.Width + 16;
                double badgeH = sizeFt.Height + 8;
                Rect badgeRect = new Rect(_checkerboardRect.Right - badgeW - 8, _checkerboardRect.Bottom - badgeH - 8, badgeW, badgeH);
                SolidColorBrush badgeBg = new SolidColorBrush(Color.FromArgb(220, 15, 23, 42));
                Pen badgeBorder = new Pen(new SolidColorBrush(Color.FromRgb(71, 85, 105)), 1.0);
                badgeBg.Freeze();
                badgeBorder.Freeze();
                dc.DrawRoundedRectangle(badgeBg, badgeBorder, badgeRect, 5, 5);
                dc.DrawText(sizeFt, new Point(badgeRect.Left + 8, badgeRect.Top + 4));
            }
        }

        private void RenderRoiLayer()
        {
            using (DrawingContext dc = _roiVisual.RenderOpen())
            {
                if (ActualWidth <= 0 || ActualHeight <= 0 || _bitmap == null) return;
                dc.PushClip(new RectangleGeometry(_checkerboardRect));
                for (int i = 0; i < _shapes.Count; i++) DrawSingleShape(dc, _shapes[i], false);
                if (_creatingShape != null) DrawSingleShape(dc, _creatingShape, true);
                dc.Pop();
            }
        }

        private void DrawSingleShape(DrawingContext dc, RoiShapeData s, bool isCreatingPreview)
        {
            bool isEditingThis = IsModifying && s == _editingShape;
            bool isSelectedForMatting = s.IsSelected && !isCreatingPreview;

            Color strokeColor = ParseColor(s.StrokeColor, RoiStrokeColor);
            Color fillColor = ParseColor(s.FillColor, RoiFillColor);
            if (isEditingThis) strokeColor = Color.FromRgb(34, 197, 94);
            else if (isSelectedForMatting) strokeColor = RoiSelectedColor;

            double thickness = (isSelectedForMatting || isEditingThis) ? s.StrokeThickness + 1.2 : s.StrokeThickness;
            Pen contrastPen = new Pen(new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)), thickness + 1.8);
            Pen pen = new Pen(new SolidColorBrush(strokeColor), thickness);
            if (isCreatingPreview || isEditingThis) pen.DashStyle = DashStyles.Dash;

            Brush fill = fillColor.A == 0 ? (Brush)Brushes.Transparent : new SolidColorBrush(fillColor);
            contrastPen.Freeze();
            pen.Freeze();
            if (fill.CanFreeze) fill.Freeze();

            Point centerScr = ImageToScreen(s.GetPivotCenter());
            dc.PushTransform(new RotateTransform(s.RotationAngle, centerScr.X, centerScr.Y));

            switch (s.Type)
            {
                case RoiToolType.Line:
                    Point lp1 = ImageToScreen(new Point(s.X1, s.Y1));
                    Point lp2 = ImageToScreen(new Point(s.X2, s.Y2));
                    dc.DrawLine(contrastPen, lp1, lp2);
                    dc.DrawLine(pen, lp1, lp2);
                    break;

                case RoiToolType.ArrowLine:
                    Point ap1 = ImageToScreen(new Point(s.X1, s.Y1));
                    Point ap2 = ImageToScreen(new Point(s.X2, s.Y2));
                    DrawArrowLine(dc, contrastPen, ap1, ap2);
                    DrawArrowLine(dc, pen, ap1, ap2);
                    break;

                case RoiToolType.Crosshair:
                    double arm = Math.Max(2.0, s.CrossSize) * _zoom;
                    Point h1 = new Point(centerScr.X - arm, centerScr.Y);
                    Point h2 = new Point(centerScr.X + arm, centerScr.Y);
                    Point v1 = new Point(centerScr.X, centerScr.Y - arm);
                    Point v2 = new Point(centerScr.X, centerScr.Y + arm);
                    dc.DrawLine(contrastPen, h1, h2);
                    dc.DrawLine(contrastPen, v1, v2);
                    dc.DrawLine(pen, h1, h2);
                    dc.DrawLine(pen, v1, v2);
                    break;

                case RoiToolType.Circle:
                    dc.DrawEllipse(fill, contrastPen, centerScr, s.RadiusX * _zoom, s.RadiusY * _zoom);
                    dc.DrawEllipse(null, pen, centerScr, s.RadiusX * _zoom, s.RadiusY * _zoom);
                    break;

                case RoiToolType.Ring:
                    CombinedGeometry ringGeo = new CombinedGeometry(
                        GeometryCombineMode.Exclude,
                        new EllipseGeometry(centerScr, s.OuterRadius * _zoom, s.OuterRadius * _zoom),
                        new EllipseGeometry(centerScr, Math.Max(0, s.InnerRadius) * _zoom, Math.Max(0, s.InnerRadius) * _zoom));
                    ringGeo.Freeze();
                    dc.DrawGeometry(fill, contrastPen, ringGeo);
                    dc.DrawGeometry(null, pen, ringGeo);
                    break;

                case RoiToolType.Rectangle:
                case RoiToolType.RoundedRectangle:
                    Rect rect = GetNormalizedScreenRect(s);
                    double r = s.Type == RoiToolType.RoundedRectangle ? s.CornerRadius * _zoom : 0;
                    dc.DrawRoundedRectangle(fill, contrastPen, rect, r, r);
                    dc.DrawRoundedRectangle(null, pen, rect, r, r);
                    break;

                case RoiToolType.Triangle:
                case RoiToolType.Polygon:
                    if (isCreatingPreview && s.Type == RoiToolType.Polygon)
                    {
                        DrawCreatingPolygonPreview(dc, s, _polygonHoverPoint, pen);
                    }
                    else if (s.Vertices.Count >= 3)
                    {
                        StreamGeometry geo = new StreamGeometry();
                        using (StreamGeometryContext ctx = geo.Open())
                        {
                            ctx.BeginFigure(ImageToScreen(s.Vertices[0].ToPoint()), true, true);
                            for (int i = 1; i < s.Vertices.Count; i++) ctx.LineTo(ImageToScreen(s.Vertices[i].ToPoint()), true, true);
                        }
                        geo.Freeze();
                        dc.DrawGeometry(fill, contrastPen, geo);
                        dc.DrawGeometry(null, pen, geo);
                    }
                    break;
            }

            // 仅在「绘制中」或「独立修改态（IsModifying）」下显示绿色锚点；选中态只用于抠图
            if (isCreatingPreview || isEditingThis)
                DrawGreenControlHandles(dc, s, includeRotationHandle: isEditingThis);

            dc.Pop();

            if (isCreatingPreview || isEditingThis)
            {
                Rect screenBounds = GetShapeScreenBounds(s);
                double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
                string labelText;
                if (isCreatingPreview)
                {
                    if (s.Type == RoiToolType.Circle)
                        labelText = string.Format("Rx={0:F0}, Ry={1:F0} px · 右键完成", s.RadiusX, s.RadiusY);
                    else if (s.Type == RoiToolType.Crosshair)
                        labelText = string.Format("十字臂长={0:F0} px · 右键完成", s.CrossSize);
                    else
                        labelText = "移动鼠标调整大小，右键完成绘制";
                }
                else
                {
                    labelText = s.Type == RoiToolType.Crosshair
                        ? string.Format("修改十字 臂长={0:F0}px | {1:F1}° · 右键完成修改", s.CrossSize, s.RotationAngle)
                        : string.Format("修改 {0} | {1:F1}° · 右键完成修改", s.Type, s.RotationAngle);
                }

                FormattedText ft = new FormattedText(labelText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Microsoft YaHei"), 11, Brushes.White, dpi);
                double boxW = ft.Width + 12;
                double boxH = ft.Height + 6;
                double labelX = ClampDouble(centerScr.X - boxW * 0.5, _checkerboardRect.Left + 4, _checkerboardRect.Right - boxW - 4);
                double labelY = screenBounds.Bottom + 14;
                if (labelY + boxH > _checkerboardRect.Bottom - 28)
                    labelY = Math.Max(_checkerboardRect.Top + 6, screenBounds.Top - 48 - boxH);

                SolidColorBrush tagBg = new SolidColorBrush(Color.FromArgb(225, 15, 23, 42));
                Pen tagBorder = new Pen(new SolidColorBrush(Color.FromRgb(51, 65, 85)), 1.0);
                tagBg.Freeze();
                tagBorder.Freeze();
                dc.DrawRoundedRectangle(tagBg, tagBorder, new Rect(labelX, labelY, boxW, boxH), 4, 4);
                dc.DrawText(ft, new Point(labelX + 6, labelY + 3));
            }
        }

        private void DrawGreenControlHandles(DrawingContext dc, RoiShapeData s, bool includeRotationHandle)
        {
            SolidColorBrush greenHandleBrush = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            Pen greenHandleBorder = new Pen(new SolidColorBrush(Color.FromRgb(5, 46, 22)), 1.5);
            greenHandleBrush.Freeze();
            greenHandleBorder.Freeze();

            if (s.Type == RoiToolType.Circle)
            {
                Point cScr = ImageToScreen(s.GetPivotCenter());
                Pen axisPen = new Pen(new SolidColorBrush(Color.FromArgb(180, 34, 197, 94)), 1.2) { DashStyle = DashStyles.Dash };
                axisPen.Freeze();
                dc.DrawLine(axisPen, cScr, new Point(cScr.X + s.RadiusX * _zoom, cScr.Y));
                dc.DrawLine(axisPen, cScr, new Point(cScr.X, cScr.Y + s.RadiusY * _zoom));
            }

            List<Point> handles = GetHandleScreenPositions(s);
            for (int i = 0; i < handles.Count; i++)
                dc.DrawEllipse(greenHandleBrush, greenHandleBorder, handles[i], 5.6, 5.6);

            if (s.Type == RoiToolType.RoundedRectangle)
            {
                Rect rect = GetNormalizedScreenRect(s);
                Point crPt = new Point(rect.Left + Math.Min(rect.Width * 0.5, s.CornerRadius * _zoom), rect.Top);
                dc.DrawRectangle(greenHandleBrush, greenHandleBorder, new Rect(crPt.X - 4.8, crPt.Y - 4.8, 9.6, 9.6));
            }

            if (includeRotationHandle)
            {
                Point topAnchor = GetTopAnchorScreen(s);
                Point rotHandle = new Point(topAnchor.X, topAnchor.Y - 26);
                Pen rotLinePen = new Pen(greenHandleBrush, 1.8);
                rotLinePen.Freeze();
                dc.DrawLine(rotLinePen, topAnchor, rotHandle);
                dc.DrawEllipse(greenHandleBrush, greenHandleBorder, rotHandle, 6.0, 6.0);
            }
        }

        private static void DrawArrowLine(DrawingContext dc, Pen pen, Point p1, Point p2)
        {
            dc.DrawLine(pen, p1, p2);
            Vector vec = p1 - p2;
            if (vec.Length < 1) return;
            vec.Normalize();
            const double headLen = 14.0;
            const double angle = 26.0 * Math.PI / 180.0;
            Vector left = new Vector(vec.X * Math.Cos(angle) - vec.Y * Math.Sin(angle), vec.X * Math.Sin(angle) + vec.Y * Math.Cos(angle));
            Vector right = new Vector(vec.X * Math.Cos(-angle) - vec.Y * Math.Sin(-angle), vec.X * Math.Sin(-angle) + vec.Y * Math.Cos(-angle));
            dc.DrawLine(pen, p2, p2 + left * headLen);
            dc.DrawLine(pen, p2, p2 + right * headLen);
        }

        private void DrawCreatingPolygonPreview(DrawingContext dc, RoiShapeData poly, Point hoverScreen, Pen pen)
        {
            if (poly.Vertices.Count == 0) return;
            SolidColorBrush greenBrush = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            Pen ptPen = new Pen(new SolidColorBrush(Color.FromRgb(5, 46, 22)), 1.5);
            greenBrush.Freeze();
            ptPen.Freeze();

            for (int i = 0; i < poly.Vertices.Count - 1; i++)
                dc.DrawLine(pen, ImageToScreen(poly.Vertices[i].ToPoint()), ImageToScreen(poly.Vertices[i + 1].ToPoint()));
            dc.DrawLine(pen, ImageToScreen(poly.Vertices[poly.Vertices.Count - 1].ToPoint()), hoverScreen);
            for (int i = 0; i < poly.Vertices.Count; i++)
                dc.DrawEllipse(greenBrush, ptPen, ImageToScreen(poly.Vertices[i].ToPoint()), 5.2, 5.2);
        }

        #endregion

        #region 鼠标交互

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_bitmap == null) return;
            Point mousePos = e.GetPosition(this);
            if (!_checkerboardRect.Contains(mousePos)) return;

            Point imgBefore = ScreenToImage(mousePos);
            _zoom = ClampDouble(_zoom * (e.Delta > 0 ? 1.15 : 1.0 / 1.15), 0.05, 60.0);
            _panOffset = new Vector(mousePos.X - imgBefore.X * _zoom, mousePos.Y - imgBefore.Y * _zoom);

            RenderBackdropLayer();
            RenderImageLayer();
            RenderRoiLayer();
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (_bitmap == null) return;

            Point screenPos = e.GetPosition(this);
            Point rawImgPos = ScreenToImage(screenPos);
            Point clampedImgPos = ClampToImage(rawImgPos);
            _lastMouseScreen = screenPos;

            if (e.ChangedButton == MouseButton.Middle)
            {
                _dragMode = DragMode.PanCanvas;
                CaptureMouse();
                return;
            }

            // 1. 绘制中：右键直接完成（状态归为 None，不进入修改态）
            if (_creatingShape != null)
            {
                if (e.ChangedButton == MouseButton.Right)
                {
                    if (_creatingShape.Type == RoiToolType.Polygon)
                    {
                        if (_creatingShape.Vertices.Count >= 3)
                        {
                            _creatingShape.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                            _shapes.Add(_creatingShape);
                            if (ShapesModified != null) ShapesModified();
                        }
                    }
                    else
                    {
                        ClampShapeToImageBounds(_creatingShape);
                        _shapes.Add(_creatingShape);
                        if (ShapesModified != null) ShapesModified();
                    }

                    _creatingShape = null;
                    _dragMode = DragMode.None;
                    InteractionMode = RoiInteractionMode.None;
                    RenderRoiLayer();
                    return;
                }

                if (e.ChangedButton == MouseButton.Left && _creatingShape.Type == RoiToolType.Polygon)
                {
                    _creatingShape.Vertices.Add(RoiPoint.FromPoint(clampedImgPos));
                    RenderRoiLayer();
                    return;
                }
                return;
            }

            // 2. 独立修改态：右键直接完成修改并退出 IsModifying
            if (IsModifying && e.ChangedButton == MouseButton.Right)
            {
                CommitModify();
                return;
            }

            if (e.ChangedButton != MouseButton.Left) return;

            // 3. 独立修改态（仅由 IsModifying 控制，不看 IsSelected）
            if (IsModifying)
            {
                if (_editingShape != null && TryBeginHandleDrag(_editingShape, screenPos))
                {
                    CaptureMouse();
                    return;
                }

                RoiShapeData hitForEdit = HitTestShapes(screenPos);
                if (hitForEdit != null)
                {
                    AttachEditingShape(hitForEdit);
                    _dragMode = DragMode.MoveShape;
                    CaptureMouse();
                    RenderRoiLayer();
                    return;
                }

                _dragMode = DragMode.PanCanvas;
                CaptureMouse();
                return;
            }

            // 4. 选中态（仅用于抠图选择/不选中，不触发修改）
            if (InteractionMode == RoiInteractionMode.Select)
            {
                RoiShapeData hit = HitTestShapes(screenPos);
                SelectShape(hit);
                _dragMode = DragMode.PanCanvas;
                CaptureMouse();
                RenderRoiLayer();
                return;
            }

            // 5. 绘制态
            if (InteractionMode == RoiInteractionMode.Draw)
            {
                bool insideImage = rawImgPos.X >= 0 && rawImgPos.Y >= 0 &&
                                   rawImgPos.X <= _bitmap.PixelWidth && rawImgPos.Y <= _bitmap.PixelHeight;
                if (!insideImage) return;

                _creatingStartImage = clampedImgPos;
                _creatingShape = CreateInitialShape(CurrentTool, clampedImgPos);
                _polygonHoverPoint = screenPos;
                _dragMode = DragMode.CreatingShape;
                RenderRoiLayer();
                return;
            }

            _dragMode = DragMode.PanCanvas;
            CaptureMouse();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_bitmap == null) return;

            Point screenPos = e.GetPosition(this);
            Point rawImgPos = ScreenToImage(screenPos);
            Point imgPos = ClampToImage(rawImgPos);

            bool inside = rawImgPos.X >= 0 && rawImgPos.Y >= 0 &&
                          rawImgPos.X < _bitmap.PixelWidth && rawImgPos.Y < _bitmap.PixelHeight;
            if (CursorPixelChanged != null) CursorPixelChanged(rawImgPos, inside);

            if (_creatingShape != null)
            {
                if (_creatingShape.Type == RoiToolType.Polygon)
                    _polygonHoverPoint = ImageToScreen(imgPos);
                else
                {
                    UpdateCreatingShape(_creatingShape, _creatingStartImage, imgPos);
                    ClampShapeToImageBounds(_creatingShape);
                }
                RenderRoiLayer();
                return;
            }

            if (_dragMode == DragMode.None)
            {
                UpdateHoverCursor(screenPos);
                return;
            }

            if (_dragMode == DragMode.PanCanvas)
            {
                _panOffset += screenPos - _lastMouseScreen;
                _lastMouseScreen = screenPos;
                RenderBackdropLayer();
                RenderImageLayer();
                RenderRoiLayer();
                return;
            }

            RoiShapeData target = _editingShape;
            if (target == null) return;

            switch (_dragMode)
            {
                case DragMode.MoveShape:
                    MoveShapeBy(target, rawImgPos - ScreenToImage(_lastMouseScreen));
                    ClampShapeToImageBounds(target);
                    _lastMouseScreen = screenPos;
                    break;

                case DragMode.DragVertex:
                    Point localImg = ClampToImage(UnrotateImagePoint(target, imgPos));
                    if (target.Type == RoiToolType.Line || target.Type == RoiToolType.ArrowLine)
                    {
                        if (_activeHandleIndex == 0) { target.X1 = localImg.X; target.Y1 = localImg.Y; }
                        else { target.X2 = localImg.X; target.Y2 = localImg.Y; }
                    }
                    else if (_activeHandleIndex >= 0 && _activeHandleIndex < target.Vertices.Count)
                        target.Vertices[_activeHandleIndex] = RoiPoint.FromPoint(localImg);
                    target.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                    break;

                case DragMode.DragBoxCorner:
                    UpdateBoxCorner(target, _activeHandleIndex, ClampToImage(UnrotateImagePoint(target, imgPos)));
                    target.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                    break;

                case DragMode.DragCrossSize:
                    target.CrossSize = ClampDouble((imgPos - target.GetPivotCenter()).Length, 4.0, Math.Max(_bitmap.PixelWidth, _bitmap.PixelHeight));
                    target.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                    break;

                case DragMode.DragEllipseRadiusX:
                    target.RadiusX = Math.Max(4.0, Math.Abs(UnrotateImagePoint(target, imgPos).X - target.CenterX));
                    ClampShapeToImageBounds(target);
                    break;

                case DragMode.DragEllipseRadiusY:
                    target.RadiusY = Math.Max(4.0, Math.Abs(UnrotateImagePoint(target, imgPos).Y - target.CenterY));
                    ClampShapeToImageBounds(target);
                    break;

                case DragMode.DragOuterRadius:
                    target.OuterRadius = Math.Max(4.0, (imgPos - target.GetPivotCenter()).Length);
                    if (target.Type == RoiToolType.Ring && target.InnerRadius >= target.OuterRadius - 2.0)
                        target.InnerRadius = Math.Max(2.0, target.OuterRadius - 2.0);
                    ClampShapeToImageBounds(target);
                    break;

                case DragMode.DragInnerRadius:
                    target.InnerRadius = ClampDouble((imgPos - target.GetPivotCenter()).Length, 2.0, Math.Max(2.0, target.OuterRadius - 2.0));
                    target.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                    break;

                case DragMode.DragCornerRadius:
                    double minX = Math.Min(target.X1, target.X2);
                    double maxR = Math.Min(Math.Abs(target.X2 - target.X1), Math.Abs(target.Y2 - target.Y1)) * 0.5;
                    target.CornerRadius = ClampDouble(UnrotateImagePoint(target, imgPos).X - minX, 0, maxR);
                    break;

                case DragMode.RotateShape:
                    Point cScr = ImageToScreen(target.GetPivotCenter());
                    double angleRad = Math.Atan2(screenPos.Y - cScr.Y, screenPos.X - cScr.X);
                    target.RotationAngle = Math.Round((angleRad * 180.0 / Math.PI + 90.0 + 360.0) % 360.0, 1);
                    target.RecalculatePixelMetrics(_bitmap.PixelWidth, _bitmap.PixelHeight);
                    break;
            }

            if (SelectionChanged != null) SelectionChanged(_activeShape);
            RenderRoiLayer();
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (_creatingShape != null) return;
            if (_dragMode != DragMode.None)
            {
                if (_dragMode != DragMode.PanCanvas && ShapesModified != null) ShapesModified();
                _dragMode = DragMode.None;
                _activeHandleIndex = -1;
                ReleaseMouseCapture();
                RenderRoiLayer();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Delete) DeleteSelectedShape();
            else if (e.Key == Key.Escape)
            {
                if (_creatingShape != null) CancelDraw();
                else if (IsModifying) CancelModify();
                else UnselectAll();
            }
        }

        private void UpdateHoverCursor(Point screenPos)
        {
            if (IsModifying && _editingShape != null)
            {
                Point centerScr = ImageToScreen(_editingShape.GetPivotCenter());
                Point localScr = RotatePointAround(screenPos, centerScr, -_editingShape.RotationAngle);

                Point topAnchor = GetTopAnchorScreen(_editingShape);
                if ((localScr - new Point(topAnchor.X, topAnchor.Y - 26)).Length <= 9.5) { Cursor = Cursors.Hand; return; }

                List<Point> handles = GetHandleScreenPositions(_editingShape);
                for (int i = 0; i < handles.Count; i++)
                    if ((localScr - handles[i]).Length <= 9.5) { Cursor = Cursors.SizeAll; return; }

                if (IsPointOnShape(_editingShape, screenPos)) { Cursor = Cursors.SizeAll; return; }
            }

            if (InteractionMode == RoiInteractionMode.Select && HitTestShapes(screenPos) != null)
            {
                Cursor = Cursors.Hand;
                return;
            }

            Cursor = InteractionMode == RoiInteractionMode.Draw ? Cursors.Cross : Cursors.Arrow;
        }

        #endregion

        #region 几何辅助

        private RoiShapeData CreateInitialShape(RoiToolType type, Point start)
        {
            Color sc = RoiStrokeColor;
            Color fc = RoiFillColor;
            RoiShapeData s = new RoiShapeData
            {
                Type = type,
                StrokeColor = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", sc.A, sc.R, sc.G, sc.B),
                FillColor = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", fc.A, fc.R, fc.G, fc.B),
                StrokeThickness = Math.Max(0.5, RoiStrokeThickness),
                X1 = start.X,
                Y1 = start.Y,
                X2 = start.X,
                Y2 = start.Y,
                CenterX = start.X,
                CenterY = start.Y
            };

            if (type == RoiToolType.Crosshair)
            {
                s.CrossSize = Math.Max(8.0, DefaultCircleRadius * 0.6);
            }
            else if (type == RoiToolType.Circle)
            {
                double r = Math.Max(4.0, DefaultCircleRadius);
                s.RadiusX = r;
                s.RadiusY = r;
            }
            else if (type == RoiToolType.Ring)
            {
                s.OuterRadius = Math.Max(6.0, DefaultCircleRadius);
                s.InnerRadius = Math.Max(2.0, s.OuterRadius - Math.Max(2.0, DefaultRingGap));
            }
            else if (type == RoiToolType.Triangle || type == RoiToolType.Polygon)
            {
                s.Vertices = new List<RoiPoint> { RoiPoint.FromPoint(start) };
            }
            return s;
        }

        private void UpdateCreatingShape(RoiShapeData s, Point start, Point cur)
        {
            s.X1 = start.X; s.Y1 = start.Y; s.X2 = cur.X; s.Y2 = cur.Y;
            double dx = Math.Abs(cur.X - start.X);
            double dy = Math.Abs(cur.Y - start.Y);
            double dragDist = (cur - start).Length;

            switch (s.Type)
            {
                case RoiToolType.Crosshair:
                    s.CenterX = start.X; s.CenterY = start.Y;
                    if (dragDist > 3.0) s.CrossSize = Math.Max(4.0, dragDist);
                    break;

                case RoiToolType.Circle:
                    s.CenterX = start.X; s.CenterY = start.Y;
                    if (dragDist > 3.0) { s.RadiusX = Math.Max(4.0, dx); s.RadiusY = Math.Max(4.0, dy); }
                    else { double r = Math.Max(4.0, DefaultCircleRadius); s.RadiusX = r; s.RadiusY = r; }
                    break;

                case RoiToolType.Ring:
                    s.CenterX = start.X; s.CenterY = start.Y;
                    s.OuterRadius = dragDist > 6.0 ? dragDist : Math.Max(6.0, DefaultCircleRadius);
                    s.InnerRadius = Math.Max(2.0, s.OuterRadius - Math.Max(2.0, DefaultRingGap));
                    break;

                case RoiToolType.Triangle:
                    s.Vertices = new List<RoiPoint>
                    {
                        new RoiPoint((start.X + cur.X) * 0.5, start.Y),
                        new RoiPoint(cur.X, cur.Y),
                        new RoiPoint(start.X, cur.Y)
                    };
                    break;
            }
        }

        private static void MoveShapeBy(RoiShapeData s, Vector delta)
        {
            s.X1 += delta.X; s.Y1 += delta.Y; s.X2 += delta.X; s.Y2 += delta.Y;
            s.CenterX += delta.X; s.CenterY += delta.Y;
            for (int i = 0; i < s.Vertices.Count; i++) { s.Vertices[i].X += delta.X; s.Vertices[i].Y += delta.Y; }
        }

        private static void UpdateBoxCorner(RoiShapeData s, int cornerIdx, Point pt)
        {
            double minX = Math.Min(s.X1, s.X2), maxX = Math.Max(s.X1, s.X2);
            double minY = Math.Min(s.Y1, s.Y2), maxY = Math.Max(s.Y1, s.Y2);
            switch (cornerIdx)
            {
                case 0: minX = pt.X; minY = pt.Y; break;
                case 1: maxX = pt.X; minY = pt.Y; break;
                case 2: maxX = pt.X; maxY = pt.Y; break;
                case 3: minX = pt.X; maxY = pt.Y; break;
            }
            s.X1 = minX; s.Y1 = minY; s.X2 = maxX; s.Y2 = maxY;
        }

        private bool TryBeginHandleDrag(RoiShapeData s, Point screenPos)
        {
            const double hitRadius = 9.5;
            Point centerScr = ImageToScreen(s.GetPivotCenter());
            Point localScr = RotatePointAround(screenPos, centerScr, -s.RotationAngle);

            Point topAnchor = GetTopAnchorScreen(s);
            if ((localScr - new Point(topAnchor.X, topAnchor.Y - 26)).Length <= hitRadius) { _dragMode = DragMode.RotateShape; return true; }

            if (s.Type == RoiToolType.RoundedRectangle)
            {
                Rect rect = GetNormalizedScreenRect(s);
                Point crPt = new Point(rect.Left + Math.Min(rect.Width * 0.5, s.CornerRadius * _zoom), rect.Top);
                if ((localScr - crPt).Length <= hitRadius) { _dragMode = DragMode.DragCornerRadius; return true; }
            }

            List<Point> handles = GetHandleScreenPositions(s);
            for (int i = 0; i < handles.Count; i++)
            {
                if ((localScr - handles[i]).Length > hitRadius) continue;
                _activeHandleIndex = i;
                switch (s.Type)
                {
                    case RoiToolType.Line:
                    case RoiToolType.ArrowLine:
                    case RoiToolType.Triangle:
                    case RoiToolType.Polygon: _dragMode = DragMode.DragVertex; break;
                    case RoiToolType.Crosshair: _dragMode = DragMode.DragCrossSize; break;
                    case RoiToolType.Rectangle:
                    case RoiToolType.RoundedRectangle: _dragMode = DragMode.DragBoxCorner; break;
                    case RoiToolType.Circle: _dragMode = (i == 0) ? DragMode.DragEllipseRadiusX : DragMode.DragEllipseRadiusY; break;
                    case RoiToolType.Ring: _dragMode = (i == 0) ? DragMode.DragOuterRadius : DragMode.DragInnerRadius; break;
                    default: _dragMode = DragMode.None; break;
                }
                return _dragMode != DragMode.None;
            }
            return false;
        }

        private RoiShapeData HitTestShapes(Point screenPos)
        {
            for (int i = _shapes.Count - 1; i >= 0; i--)
                if (IsPointOnShape(_shapes[i], screenPos)) return _shapes[i];
            return null;
        }

        private bool IsPointOnShape(RoiShapeData s, Point screenPos)
        {
            Point centerScr = ImageToScreen(s.GetPivotCenter());
            Point localScr = RotatePointAround(screenPos, centerScr, -s.RotationAngle);
            switch (s.Type)
            {
                case RoiToolType.Line:
                case RoiToolType.ArrowLine:
                    return DistanceToSegment(localScr, ImageToScreen(new Point(s.X1, s.Y1)), ImageToScreen(new Point(s.X2, s.Y2))) <= 8.0;
                case RoiToolType.Crosshair:
                    {
                        double arm = Math.Max(2.0, s.CrossSize) * _zoom;
                        return DistanceToSegment(localScr, new Point(centerScr.X - arm, centerScr.Y), new Point(centerScr.X + arm, centerScr.Y)) <= 8.0 ||
                               DistanceToSegment(localScr, new Point(centerScr.X, centerScr.Y - arm), new Point(centerScr.X, centerScr.Y + arm)) <= 8.0;
                    }
                case RoiToolType.Circle:
                    {
                        double rx = Math.Max(4.0, s.RadiusX * _zoom), ry = Math.Max(4.0, s.RadiusY * _zoom);
                        double dx = localScr.X - centerScr.X, dy = localScr.Y - centerScr.Y;
                        return (dx * dx) / ((rx + 6.0) * (rx + 6.0)) + (dy * dy) / ((ry + 6.0) * (ry + 6.0)) <= 1.0;
                    }
                case RoiToolType.Ring:
                    {
                        double dist = (localScr - centerScr).Length;
                        return dist <= s.OuterRadius * _zoom + 6.0 && dist >= Math.Max(0, s.InnerRadius * _zoom - 6.0);
                    }
                case RoiToolType.Rectangle:
                case RoiToolType.RoundedRectangle:
                    return Rect.Inflate(GetNormalizedScreenRect(s), 6, 6).Contains(localScr);
                case RoiToolType.Triangle:
                case RoiToolType.Polygon:
                    return IsPointInPolygon(localScr, s.Vertices.Select(v => ImageToScreen(v.ToPoint())).ToList());
                default:
                    return false;
            }
        }

        private List<Point> GetHandleScreenPositions(RoiShapeData s)
        {
            Point centerScr = ImageToScreen(s.GetPivotCenter());
            switch (s.Type)
            {
                case RoiToolType.Line:
                case RoiToolType.ArrowLine:
                    return new List<Point> { ImageToScreen(new Point(s.X1, s.Y1)), ImageToScreen(new Point(s.X2, s.Y2)) };
                case RoiToolType.Crosshair:
                    return new List<Point> { new Point(centerScr.X + Math.Max(2.0, s.CrossSize) * _zoom, centerScr.Y) };
                case RoiToolType.Circle:
                    return new List<Point> { new Point(centerScr.X + s.RadiusX * _zoom, centerScr.Y), new Point(centerScr.X, centerScr.Y + s.RadiusY * _zoom) };
                case RoiToolType.Ring:
                    return new List<Point> { new Point(centerScr.X + s.OuterRadius * _zoom, centerScr.Y), new Point(centerScr.X + s.InnerRadius * _zoom, centerScr.Y) };
                case RoiToolType.Rectangle:
                case RoiToolType.RoundedRectangle:
                    Rect r = GetNormalizedScreenRect(s);
                    return new List<Point> { r.TopLeft, r.TopRight, r.BottomRight, r.BottomLeft };
                case RoiToolType.Triangle:
                case RoiToolType.Polygon:
                    return s.Vertices.Select(v => ImageToScreen(v.ToPoint())).ToList();
                default:
                    return new List<Point>();
            }
        }

        private Point GetTopAnchorScreen(RoiShapeData s)
        {
            Point centerScr = ImageToScreen(s.GetPivotCenter());
            switch (s.Type)
            {
                case RoiToolType.Crosshair: return new Point(centerScr.X, centerScr.Y - Math.Max(2.0, s.CrossSize) * _zoom);
                case RoiToolType.Circle: return new Point(centerScr.X, centerScr.Y - s.RadiusY * _zoom);
                case RoiToolType.Ring: return new Point(centerScr.X, centerScr.Y - s.OuterRadius * _zoom);
                case RoiToolType.Rectangle:
                case RoiToolType.RoundedRectangle:
                    Rect r = GetNormalizedScreenRect(s);
                    return new Point(r.Left + r.Width * 0.5, r.Top);
                case RoiToolType.Triangle:
                case RoiToolType.Polygon:
                    return s.Vertices.Count > 0 ? new Point(centerScr.X, s.Vertices.Min(v => ImageToScreen(v.ToPoint()).Y)) : centerScr;
                default:
                    return new Point(centerScr.X, Math.Min(ImageToScreen(new Point(s.X1, s.Y1)).Y, ImageToScreen(new Point(s.X2, s.Y2)).Y));
            }
        }

        private Rect GetShapeScreenBounds(RoiShapeData s)
        {
            Point centerScr = ImageToScreen(s.GetPivotCenter());
            switch (s.Type)
            {
                case RoiToolType.Crosshair:
                    double arm = Math.Max(2.0, s.CrossSize) * _zoom;
                    return new Rect(centerScr.X - arm, centerScr.Y - arm, arm * 2, arm * 2);
                case RoiToolType.Circle:
                    double maxR = Math.Max(s.RadiusX, s.RadiusY) * _zoom;
                    return new Rect(centerScr.X - maxR, centerScr.Y - maxR, maxR * 2, maxR * 2);
                case RoiToolType.Ring:
                    double outR = s.OuterRadius * _zoom;
                    return new Rect(centerScr.X - outR, centerScr.Y - outR, outR * 2, outR * 2);
                case RoiToolType.Rectangle:
                case RoiToolType.RoundedRectangle:
                    return GetNormalizedScreenRect(s);
                case RoiToolType.Triangle:
                case RoiToolType.Polygon:
                    if (s.Vertices.Count > 0)
                    {
                        List<Point> pts = s.Vertices.Select(v => RotatePointAround(ImageToScreen(v.ToPoint()), centerScr, s.RotationAngle)).ToList();
                        return new Rect(pts.Min(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.X) - pts.Min(p => p.X), pts.Max(p => p.Y) - pts.Min(p => p.Y));
                    }
                    return new Rect(centerScr, new Size(1, 1));
                default:
                    return new Rect(ImageToScreen(new Point(s.X1, s.Y1)), ImageToScreen(new Point(s.X2, s.Y2)));
            }
        }

        private Rect GetNormalizedScreenRect(RoiShapeData s)
        {
            Point p1 = ImageToScreen(new Point(s.X1, s.Y1));
            Point p2 = ImageToScreen(new Point(s.X2, s.Y2));
            return new Rect(Math.Min(p1.X, p2.X), Math.Min(p1.Y, p2.Y), Math.Abs(p2.X - p1.X), Math.Abs(p2.Y - p1.Y));
        }

        private static Point UnrotateImagePoint(RoiShapeData s, Point worldImg) { return RotatePointAround(worldImg, s.GetPivotCenter(), -s.RotationAngle); }

        private static Point RotatePointAround(Point pt, Point pivot, double angleDeg)
        {
            if (Math.Abs(angleDeg) < 0.001) return pt;
            double rad = angleDeg * Math.PI / 180.0;
            double cos = Math.Cos(rad), sin = Math.Sin(rad);
            double dx = pt.X - pivot.X, dy = pt.Y - pivot.Y;
            return new Point(pivot.X + dx * cos - dy * sin, pivot.Y + dx * sin + dy * cos);
        }

        private static double DistanceToSegment(Point p, Point a, Point b)
        {
            Vector ab = b - a;
            double lenSq = ab.LengthSquared;
            if (lenSq < 0.001) return (p - a).Length;
            double t = ClampDouble(((p - a) * ab) / lenSq, 0, 1);
            return (p - (a + ab * t)).Length;
        }

        private static bool IsPointInPolygon(Point p, IReadOnlyList<Point> poly)
        {
            if (poly.Count < 3) return false;
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                if (((poly[i].Y > p.Y) != (poly[j].Y > p.Y)) &&
                    (p.X < (poly[j].X - poly[i].X) * (p.Y - poly[i].Y) / (poly[j].Y - poly[i].Y + 1e-9) + poly[i].X))
                    inside = !inside;
            }
            return inside;
        }

        private static double ClampDouble(double val, double min, double max) { return val < min ? min : (val > max ? max : val); }

        private static Color ParseColor(string hex, Color fallback)
        {
            try { object obj = ColorConverter.ConvertFromString(hex); return obj is Color ? (Color)obj : fallback; }
            catch { return fallback; }
        }

        #endregion
    }

    public static class RoiImageExtractor
    {
        public static PixelBoundingBox ExtractMattingPng(
            BitmapSource source,
            RoiShapeData shape,
            string outputPngPath,
            bool cropToBoundingBox = true)
        {
            if (!shape.IsClosedRegion)
                throw new InvalidOperationException("直线或箭头属于测量线，请选择封闭 ROI 进行抠图。");

            int imgW = source.PixelWidth;
            int imgH = source.PixelHeight;
            shape.RecalculatePixelMetrics(imgW, imgH);

            Geometry clipGeo = BuildImageSpaceGeometry(shape);
            PixelBoundingBox box = shape.BoundingBoxPixels;

            int targetW = cropToBoundingBox ? box.Width : imgW;
            int targetH = cropToBoundingBox ? box.Height : imgH;

            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                if (cropToBoundingBox)
                    dc.PushTransform(new TranslateTransform(-box.X, -box.Y));

                dc.PushClip(clipGeo);
                dc.DrawImage(source, new Rect(0, 0, imgW, imgH));
                dc.Pop();

                if (cropToBoundingBox)
                    dc.Pop();
            }

            RenderTargetBitmap rtb = new RenderTargetBitmap(targetW, targetH, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);

            string dir = Path.GetDirectoryName(Path.GetFullPath(outputPngPath));
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            using (FileStream fs = File.Create(outputPngPath))
                encoder.Save(fs);

            return box;
        }

        private static Geometry BuildImageSpaceGeometry(RoiShapeData s)
        {
            Point pivot = s.GetPivotCenter();
            Geometry raw;

            switch (s.Type)
            {
                case RoiToolType.Circle:
                    raw = new EllipseGeometry(pivot, s.RadiusX, s.RadiusY);
                    break;

                case RoiToolType.Ring:
                    raw = new CombinedGeometry(
                        GeometryCombineMode.Exclude,
                        new EllipseGeometry(pivot, s.OuterRadius, s.OuterRadius),
                        new EllipseGeometry(pivot, Math.Max(0, s.InnerRadius), Math.Max(0, s.InnerRadius)));
                    break;

                case RoiToolType.Rectangle:
                    raw = new RectangleGeometry(
                        new Rect(Math.Min(s.X1, s.X2), Math.Min(s.Y1, s.Y2), Math.Abs(s.X2 - s.X1), Math.Abs(s.Y2 - s.Y1)));
                    break;

                case RoiToolType.RoundedRectangle:
                    raw = new RectangleGeometry(
                        new Rect(Math.Min(s.X1, s.X2), Math.Min(s.Y1, s.Y2), Math.Abs(s.X2 - s.X1), Math.Abs(s.Y2 - s.Y1)),
                        s.CornerRadius, s.CornerRadius);
                    break;

                case RoiToolType.Triangle:
                case RoiToolType.Polygon:
                    raw = BuildPolygonGeometry(s.Vertices);
                    break;

                default:
                    raw = Geometry.Empty;
                    break;
            }

            if (Math.Abs(s.RotationAngle) > 0.001)
                raw.Transform = new RotateTransform(s.RotationAngle, pivot.X, pivot.Y);

            raw.Freeze();
            return raw;
        }

        private static Geometry BuildPolygonGeometry(IReadOnlyList<RoiPoint> vertices)
        {
            if (vertices == null || vertices.Count < 3) return Geometry.Empty;
            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(vertices[0].ToPoint(), true, true);
                for (int i = 1; i < vertices.Count; i++)
                    ctx.LineTo(vertices[i].ToPoint(), true, true);
            }
            return geo;
        }
    }
}