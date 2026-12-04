using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace AyuUI.Controll.Controls
{
    public enum ChartSeriesType
    {
        Line,   // 折线图
        Curve,  // 平滑曲线图
        Bar     // 条形/柱状图
    }

    public class ChartDataPoint
    {
        /// <summary>
        /// X轴数值（若为分类数据，可按 0, 1, 2... 传入，配合 X 轴格式化或标签使用）
        /// </summary>
        public double X { get; set; }

        /// <summary>
        /// Y轴数值
        /// </summary>
        public double Y { get; set; }

        /// <summary>
        /// 可选标签（用于提示框或自定义显示）
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// 业务扩展对象
        /// </summary>
        public object? Tag { get; set; }

        /// <summary>
        /// 内部缓存：渲染后的命中区域（用于条形图或数据点点击/悬停判断）
        /// </summary>
        internal Rect HitBounds { get; set; }

        /// <summary>
        /// 内部缓存：渲染后的屏幕坐标点
        /// </summary>
        internal Point ScreenPoint { get; set; }
    }

    public class ChartDataUpdatedEventArgs : RoutedEventArgs
    {
        public int ItemCount { get; }

        public ChartDataUpdatedEventArgs(RoutedEvent routedEvent, object source, int itemCount)
            : base(routedEvent, source)
        {
            ItemCount = itemCount;
        }
    }

    public class ChartSelectionChangedEventArgs : RoutedEventArgs
    {
        public int SelectedIndex { get; }
        public ChartDataPoint? SelectedItem { get; }

        public ChartSelectionChangedEventArgs(
            RoutedEvent routedEvent,
            object source,
            int selectedIndex,
            ChartDataPoint? selectedItem)
            : base(routedEvent, source)
        {
            SelectedIndex = selectedIndex;
            SelectedItem = selectedItem;
        }
    }

    public class InteractiveChartControl : FrameworkElement
    {
        private INotifyCollectionChanged? _subscribedCollection;
        private Rect _plotArea;
        private int _hoveredIndex = -1;
        private int _selectedIndex = -1;

        private readonly ToolTip _hoverToolTip;

        public InteractiveChartControl()
        {
            ClipToBounds = true;
            _hoverToolTip = new ToolTip();
            ToolTip = _hoverToolTip;
            ToolTipService.SetInitialShowDelay(this, 0);
            ToolTipService.SetBetweenShowDelay(this, 0);
        }

        #region 路由事件

        public static readonly RoutedEvent DataUpdatedEvent = EventManager.RegisterRoutedEvent(
            nameof(DataUpdated),
            RoutingStrategy.Bubble,
            typeof(EventHandler<ChartDataUpdatedEventArgs>),
            typeof(InteractiveChartControl));

        public event EventHandler<ChartDataUpdatedEventArgs> DataUpdated
        {
            add => AddHandler(DataUpdatedEvent, value);
            remove => RemoveHandler(DataUpdatedEvent, value);
        }

        public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(EventHandler<ChartSelectionChangedEventArgs>),
            typeof(InteractiveChartControl));

        public event EventHandler<ChartSelectionChangedEventArgs> SelectionChanged
        {
            add => AddHandler(SelectionChangedEvent, value);
            remove => RemoveHandler(SelectionChangedEvent, value);
        }

        public static readonly RoutedEvent PointHoveredEvent = EventManager.RegisterRoutedEvent(
            nameof(PointHovered),
            RoutingStrategy.Bubble,
            typeof(EventHandler<ChartSelectionChangedEventArgs>),
            typeof(InteractiveChartControl));

        public event EventHandler<ChartSelectionChangedEventArgs> PointHovered
        {
            add => AddHandler(PointHoveredEvent, value);
            remove => RemoveHandler(PointHoveredEvent, value);
        }

        #endregion

        #region 依赖属性 - 标题、单位与图表类型

        public static readonly DependencyProperty ChartTitleProperty =
            DependencyProperty.Register(nameof(ChartTitle), typeof(string), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata("图表标题", FrameworkPropertyMetadataOptions.AffectsRender));

        public string ChartTitle
        {
            get => (string)GetValue(ChartTitleProperty);
            set => SetValue(ChartTitleProperty, value);
        }

        public static readonly DependencyProperty XAxisTitleProperty =
            DependencyProperty.Register(nameof(XAxisTitle), typeof(string), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata("X 轴", FrameworkPropertyMetadataOptions.AffectsRender));

        public string XAxisTitle
        {
            get => (string)GetValue(XAxisTitleProperty);
            set => SetValue(XAxisTitleProperty, value);
        }

        public static readonly DependencyProperty YAxisTitleProperty =
            DependencyProperty.Register(nameof(YAxisTitle), typeof(string), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata("Y 轴", FrameworkPropertyMetadataOptions.AffectsRender));

        public string YAxisTitle
        {
            get => (string)GetValue(YAxisTitleProperty);
            set => SetValue(YAxisTitleProperty, value);
        }

        public static readonly DependencyProperty XUnitProperty =
            DependencyProperty.Register(nameof(XUnit), typeof(string), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string XUnit
        {
            get => (string)GetValue(XUnitProperty);
            set => SetValue(XUnitProperty, value);
        }

        public static readonly DependencyProperty YUnitProperty =
            DependencyProperty.Register(nameof(YUnit), typeof(string), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string YUnit
        {
            get => (string)GetValue(YUnitProperty);
            set => SetValue(YUnitProperty, value);
        }

        public static readonly DependencyProperty SeriesTypeProperty =
            DependencyProperty.Register(nameof(SeriesType), typeof(ChartSeriesType), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(ChartSeriesType.Line, FrameworkPropertyMetadataOptions.AffectsRender));

        public ChartSeriesType SeriesType
        {
            get => (ChartSeriesType)GetValue(SeriesTypeProperty);
            set => SetValue(SeriesTypeProperty, value);
        }

        public static readonly DependencyProperty FontFamilyProperty =
    TextElement.FontFamilyProperty.AddOwner(
        typeof(InteractiveChartControl),
        new FrameworkPropertyMetadata(
            SystemFonts.MessageFontFamily,
            FrameworkPropertyMetadataOptions.AffectsRender));

        public FontFamily FontFamily
        {
            get => (FontFamily)GetValue(FontFamilyProperty);
            set => SetValue(FontFamilyProperty, value);
        }

        // 2. 补充 SelectedItem 依赖属性（支持 MVVM 双向绑定）
        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.Register(
                nameof(SelectedItem),
                typeof(ChartDataPoint),
                typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender,
                    OnSelectedItemChanged));

        public ChartDataPoint? SelectedItem
        {
            get => (ChartDataPoint?)GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (InteractiveChartControl)d;
            if (control.ItemsSource == null)
            {
                control._selectedIndex = -1;
                return;
            }

            var list = control.ItemsSource.ToList();
            control._selectedIndex = e.NewValue is ChartDataPoint pt ? list.IndexOf(pt) : -1;
            control.InvalidateVisual();
        }
        #endregion

        #region 依赖属性 - 坐标轴范围与刻度

        public static readonly DependencyProperty XMinProperty =
            DependencyProperty.Register(nameof(XMin), typeof(double), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double XMin
        {
            get => (double)GetValue(XMinProperty);
            set => SetValue(XMinProperty, value);
        }

        public static readonly DependencyProperty XMaxProperty =
            DependencyProperty.Register(nameof(XMax), typeof(double), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double XMax
        {
            get => (double)GetValue(XMaxProperty);
            set => SetValue(XMaxProperty, value);
        }

        public static readonly DependencyProperty XStepProperty =
            DependencyProperty.Register(nameof(XStep), typeof(double), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double XStep
        {
            get => (double)GetValue(XStepProperty);
            set => SetValue(XStepProperty, value);
        }

        public static readonly DependencyProperty YMinProperty =
            DependencyProperty.Register(nameof(YMin), typeof(double), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double YMin
        {
            get => (double)GetValue(YMinProperty);
            set => SetValue(YMinProperty, value);
        }

        public static readonly DependencyProperty YMaxProperty =
            DependencyProperty.Register(nameof(YMax), typeof(double), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double YMax
        {
            get => (double)GetValue(YMaxProperty);
            set => SetValue(YMaxProperty, value);
        }

        public static readonly DependencyProperty YStepProperty =
            DependencyProperty.Register(nameof(YStep), typeof(double), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(20.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double YStep
        {
            get => (double)GetValue(YStepProperty);
            set => SetValue(YStepProperty, value);
        }

        public static readonly DependencyProperty ShowGridLinesProperty =
            DependencyProperty.Register(nameof(ShowGridLines), typeof(bool), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowGridLines
        {
            get => (bool)GetValue(ShowGridLinesProperty);
            set => SetValue(ShowGridLinesProperty, value);
        }

        #endregion

        #region 依赖属性 - 样式与数据源

        public static readonly DependencyProperty SeriesBrushProperty =
            DependencyProperty.Register(nameof(SeriesBrush), typeof(Brush), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush SeriesBrush
        {
            get => (Brush)GetValue(SeriesBrushProperty);
            set => SetValue(SeriesBrushProperty, value);
        }

        public static readonly DependencyProperty HoverBrushProperty =
            DependencyProperty.Register(nameof(HoverBrush), typeof(Brush), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(Brushes.Orange, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush HoverBrush
        {
            get => (Brush)GetValue(HoverBrushProperty);
            set => SetValue(HoverBrushProperty, value);
        }

        public static readonly DependencyProperty SelectedBrushProperty =
            DependencyProperty.Register(nameof(SelectedBrush), typeof(Brush), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(Brushes.Crimson, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush SelectedBrush
        {
            get => (Brush)GetValue(SelectedBrushProperty);
            set => SetValue(SelectedBrushProperty, value);
        }

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable<ChartDataPoint>), typeof(InteractiveChartControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnItemsSourceChanged));

        public IEnumerable<ChartDataPoint>? ItemsSource
        {
            get => (IEnumerable<ChartDataPoint>?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (InteractiveChartControl)d;

            if (control._subscribedCollection != null)
            {
                control._subscribedCollection.CollectionChanged -= control.OnCollectionChanged;
                control._subscribedCollection = null;
            }

            if (e.NewValue is INotifyCollectionChanged newCollection)
            {
                control._subscribedCollection = newCollection;
                newCollection.CollectionChanged += control.OnCollectionChanged;
            }

            control._hoveredIndex = -1;
            control._selectedIndex = -1;
            control.NotifyDataUpdated();
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_selectedIndex >= GetItemCount())
            {
                _selectedIndex = -1;
            }
            if (_hoveredIndex >= GetItemCount())
            {
                _hoveredIndex = -1;
            }

            InvalidateVisual();
            NotifyDataUpdated();
        }

        private int GetItemCount() => ItemsSource?.Count() ?? 0;

        private void NotifyDataUpdated()
        {
            RaiseEvent(new ChartDataUpdatedEventArgs(DataUpdatedEvent, this, GetItemCount()));
        }

        #endregion

        #region 交互事件（鼠标经过 & 点击选中）

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var pos = e.GetPosition(this);
            int hitIndex = HitTestDataPoint(pos);

            if (hitIndex != _hoveredIndex)
            {
                _hoveredIndex = hitIndex;
                InvalidateVisual();

                var points = ItemsSource?.ToList();
                var item = (points != null && hitIndex >= 0 && hitIndex < points.Count) ? points[hitIndex] : null;

                RaiseEvent(new ChartSelectionChangedEventArgs(PointHoveredEvent, this, _hoveredIndex, item));

                if (item != null)
                {
                    string xText = string.IsNullOrWhiteSpace(XUnit) ? $"{item.X:0.##}" : $"{item.X:0.##} {XUnit}";
                    string yText = string.IsNullOrWhiteSpace(YUnit) ? $"{item.Y:0.##}" : $"{item.Y:0.##} {YUnit}";
                    string prefix = string.IsNullOrWhiteSpace(item.Label) ? "" : $"{item.Label}\n";
                    _hoverToolTip.Content = $"{prefix}X: {xText}\nY: {yText}";
                    _hoverToolTip.IsOpen = true;
                }
                else
                {
                    _hoverToolTip.IsOpen = false;
                }
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverToolTip.IsOpen = false;
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                InvalidateVisual();
                RaiseEvent(new ChartSelectionChangedEventArgs(PointHoveredEvent, this, -1, null));
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var pos = e.GetPosition(this);
            int hitIndex = HitTestDataPoint(pos);

            if (hitIndex != -1)
            {
                _selectedIndex = hitIndex;
                var points = ItemsSource?.ToList();
                var item = points?[hitIndex];
                SelectedItem = item; // 同步通知 ViewModel 的 SelectedItem 属性
                InvalidateVisual();
                RaiseEvent(new ChartSelectionChangedEventArgs(SelectionChangedEvent, this, _selectedIndex, item));
            }
        }

        private int HitTestDataPoint(Point mousePos)
        {
            if (ItemsSource == null) return -1;
            var list = ItemsSource.ToList();
            const double pointHitRadius = 10.0;

            for (int i = 0; i < list.Count; i++)
            {
                var pt = list[i];
                if (SeriesType == ChartSeriesType.Bar)
                {
                    if (!pt.HitBounds.IsEmpty && pt.HitBounds.Contains(mousePos))
                        return i;
                }
                else
                {
                    double dx = mousePos.X - pt.ScreenPoint.X;
                    double dy = mousePos.Y - pt.ScreenPoint.Y;
                    if (dx * dx + dy * dy <= pointHitRadius * pointHitRadius)
                        return i;
                }
            }

            return -1;
        }

        #endregion

        #region 渲染逻辑

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            if (ActualWidth <= 40 || ActualHeight <= 40)
                return;

            // 1. 绘制背景
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight));

            // 2. 计算绘图区域（留出标题、Y轴标题与刻度、X轴标题与刻度空间）
            double leftMargin = 75;
            double rightMargin = 25;
            double topMargin = 50;
            double bottomMargin = 65;

            double plotWidth = Math.Max(20, ActualWidth - leftMargin - rightMargin);
            double plotHeight = Math.Max(20, ActualHeight - topMargin - bottomMargin);
            _plotArea = new Rect(leftMargin, topMargin, plotWidth, plotHeight);

            // 3. 绘制图表主标题
            DrawText(dc, ChartTitle, 16, FontWeights.Bold, Brushes.Black,
                new Point(ActualWidth / 2.0, 14), centerHorizontal: true);

            // 4. 绘制坐标轴、网格线、刻度与单位
            DrawAxesAndGrid(dc);

            // 5. 绘制数据系列（折线 / 平滑曲线 / 条形）
            DrawSeries(dc);
        }

        private void DrawAxesAndGrid(DrawingContext dc)
        {
            var axisPen = new Pen(Brushes.Gray, 1.2);
            var gridPen = new Pen(new SolidColorBrush(Color.FromRgb(230, 232, 235)), 1.0)
            {
                DashStyle = DashStyles.Dash
            };

            // 绘制 X 轴与 Y 轴线
            dc.DrawLine(axisPen, new Point(_plotArea.Left, _plotArea.Bottom), new Point(_plotArea.Right, _plotArea.Bottom));
            dc.DrawLine(axisPen, new Point(_plotArea.Left, _plotArea.Top), new Point(_plotArea.Left, _plotArea.Bottom));

            // X 轴刻度
            if (XStep > 0 && XMax > XMin)
            {
                int steps = (int)Math.Floor((XMax - XMin) / XStep);
                for (int i = 0; i <= steps; i++)
                {
                    double val = XMin + i * XStep;
                    if (val > XMax + 1e-9) break;

                    double xPos = MapX(val);
                    if (ShowGridLines && i > 0)
                    {
                        dc.DrawLine(gridPen, new Point(xPos, _plotArea.Top), new Point(xPos, _plotArea.Bottom));
                    }
                    dc.DrawLine(axisPen, new Point(xPos, _plotArea.Bottom), new Point(xPos, _plotArea.Bottom + 5));

                    string label = string.IsNullOrWhiteSpace(XUnit) ? $"{val:0.##}" : $"{val:0.##}{XUnit}";
                    DrawText(dc, label, 11, FontWeights.Normal, Brushes.DimGray,
                        new Point(xPos, _plotArea.Bottom + 8), centerHorizontal: true);
                }
            }

            // Y 轴刻度
            if (YStep > 0 && YMax > YMin)
            {
                int steps = (int)Math.Floor((YMax - YMin) / YStep);
                for (int i = 0; i <= steps; i++)
                {
                    double val = YMin + i * YStep;
                    if (val > YMax + 1e-9) break;

                    double yPos = MapY(val);
                    if (ShowGridLines && i > 0)
                    {
                        dc.DrawLine(gridPen, new Point(_plotArea.Left, yPos), new Point(_plotArea.Right, yPos));
                    }
                    dc.DrawLine(axisPen, new Point(_plotArea.Left - 5, yPos), new Point(_plotArea.Left, yPos));

                    string label = string.IsNullOrWhiteSpace(YUnit) ? $"{val:0.##}" : $"{val:0.##}{YUnit}";
                    DrawTextRightAligned(dc, label, 11, FontWeights.Normal, Brushes.DimGray,
                        new Point(_plotArea.Left - 8, yPos - 7));
                }
            }

            // X 轴标题（含单位说明）
            string xTitle = string.IsNullOrWhiteSpace(XUnit) ? XAxisTitle : $"{XAxisTitle} ({XUnit})";
            DrawText(dc, xTitle, 12, FontWeights.SemiBold, Brushes.Black,
                new Point(_plotArea.Left + _plotArea.Width / 2.0, ActualHeight - 22), centerHorizontal: true);

            // Y 轴标题（含单位说明，旋转 -90 度）
            string yTitle = string.IsNullOrWhiteSpace(YUnit) ? YAxisTitle : $"{YAxisTitle} ({YUnit})";
            dc.PushTransform(new RotateTransform(-90, 18, _plotArea.Top + _plotArea.Height / 2.0));
            DrawText(dc, yTitle, 12, FontWeights.SemiBold, Brushes.Black,
                new Point(18, _plotArea.Top + _plotArea.Height / 2.0 - 7), centerHorizontal: true);
            dc.Pop();
        }

        private void DrawSeries(DrawingContext dc)
        {
            if (ItemsSource == null) return;
            var points = ItemsSource.ToList();
            if (points.Count == 0) return;

            // 先计算所有数据点的屏幕坐标
            for (int i = 0; i < points.Count; i++)
            {
                points[i].ScreenPoint = new Point(MapX(points[i].X), MapY(points[i].Y));
                points[i].HitBounds = Rect.Empty;
            }

            dc.PushClip(new RectangleGeometry(_plotArea));

            switch (SeriesType)
            {
                case ChartSeriesType.Bar:
                    DrawBars(dc, points);
                    break;
                case ChartSeriesType.Curve:
                    DrawSmoothCurve(dc, points);
                    DrawDataPoints(dc, points);
                    break;
                case ChartSeriesType.Line:
                default:
                    DrawPolyline(dc, points);
                    DrawDataPoints(dc, points);
                    break;
            }

            dc.Pop();
        }

        private void DrawPolyline(DrawingContext dc, List<ChartDataPoint> points)
        {
            if (points.Count < 2) return;
            var pen = new Pen(SeriesBrush, 2.2);
            for (int i = 0; i < points.Count - 1; i++)
            {
                dc.DrawLine(pen, points[i].ScreenPoint, points[i + 1].ScreenPoint);
            }
        }

        private void DrawSmoothCurve(DrawingContext dc, List<ChartDataPoint> points)
        {
            if (points.Count < 2) return;

            var geometry = new PathGeometry();
            var figure = new PathFigure { StartPoint = points[0].ScreenPoint, IsClosed = false };

            for (int i = 0; i < points.Count - 1; i++)
            {
                Point p0 = i == 0 ? points[0].ScreenPoint : points[i - 1].ScreenPoint;
                Point p1 = points[i].ScreenPoint;
                Point p2 = points[i + 1].ScreenPoint;
                Point p3 = (i + 2 < points.Count) ? points[i + 2].ScreenPoint : p2;

                // Catmull-Rom 转三次贝塞尔控制点
                const double tension = 0.5;
                Point cp1 = new Point(
                    p1.X + (p2.X - p0.X) / 6.0 * tension * 2,
                    p1.Y + (p2.Y - p0.Y) / 6.0 * tension * 2);
                Point cp2 = new Point(
                    p2.X - (p3.X - p1.X) / 6.0 * tension * 2,
                    p2.Y - (p3.Y - p1.Y) / 6.0 * tension * 2);

                figure.Segments.Add(new BezierSegment(cp1, cp2, p2, true));
            }

            geometry.Figures.Add(figure);
            dc.DrawGeometry(null, new Pen(SeriesBrush, 2.2), geometry);
        }

        private void DrawDataPoints(DrawingContext dc, List<ChartDataPoint> points)
        {
            for (int i = 0; i < points.Count; i++)
            {
                Brush fill = SeriesBrush;
                double radius = 4.5;

                if (i == _selectedIndex)
                {
                    fill = SelectedBrush;
                    radius = 7.0;
                }
                else if (i == _hoveredIndex)
                {
                    fill = HoverBrush;
                    radius = 6.5;
                }

                dc.DrawEllipse(fill, new Pen(Brushes.White, 1.5), points[i].ScreenPoint, radius, radius);
            }
        }

        private void DrawBars(DrawingContext dc, List<ChartDataPoint> points)
        {
            double baseY = MapY(Math.Max(YMin, Math.Min(YMax, 0)));
            double barWidth = Math.Max(8.0, (_plotArea.Width / Math.Max(points.Count, 1)) * 0.55);

            for (int i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                double top = Math.Min(pt.ScreenPoint.Y, baseY);
                double height = Math.Max(1.0, Math.Abs(baseY - pt.ScreenPoint.Y));
                double left = pt.ScreenPoint.X - barWidth / 2.0;

                var rect = new Rect(left, top, barWidth, height);
                pt.HitBounds = rect;

                Brush fill = SeriesBrush;
                if (i == _selectedIndex)
                    fill = SelectedBrush;
                else if (i == _hoveredIndex)
                    fill = HoverBrush;

                dc.DrawRectangle(fill, new Pen(Brushes.White, 1.0), rect);
            }
        }

        private double MapX(double x)
        {
            if (Math.Abs(XMax - XMin) < 1e-9) return _plotArea.Left;
            double ratio = (x - XMin) / (XMax - XMin);
            return _plotArea.Left + ratio * _plotArea.Width;
        }

        private double MapY(double y)
        {
            if (Math.Abs(YMax - YMin) < 1e-9) return _plotArea.Bottom;
            double ratio = (y - YMin) / (YMax - YMin);
            return _plotArea.Bottom - ratio * _plotArea.Height;
        }

        private void DrawText(
            DrawingContext dc,
            string text,
            double fontSize,
            FontWeight weight,
            Brush brush,
            Point origin,
            bool centerHorizontal)
        {
            if (string.IsNullOrEmpty(text)) return;

            var formatted = new FormattedText(
                text,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyles.Normal, weight, FontStretches.Normal),
                fontSize,
                brush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);

            double x = centerHorizontal ? origin.X - formatted.Width / 2.0 : origin.X;
            dc.DrawText(formatted, new Point(x, origin.Y));
        }

        private void DrawTextRightAligned(
            DrawingContext dc,
            string text,
            double fontSize,
            FontWeight weight,
            Brush brush,
            Point topRight)
        {
            if (string.IsNullOrEmpty(text)) return;

            var formatted = new FormattedText(
                text,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyles.Normal, weight, FontStretches.Normal),
                fontSize,
                brush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);

            dc.DrawText(formatted, new Point(topRight.X - formatted.Width, topRight.Y));
        }

        #endregion
    }
}
