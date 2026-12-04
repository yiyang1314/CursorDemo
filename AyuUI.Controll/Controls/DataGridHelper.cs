using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace AyuUI.Controll.Controls
{
    public enum GridBorderMode
    {
        HorizontalOnly,
        FullGrid
    }

    public static class DataGridHelper
    {
        // 1. 边框模式
        public static readonly DependencyProperty BorderModeProperty =
            DependencyProperty.RegisterAttached(
                "BorderMode",
                typeof(GridBorderMode),
                typeof(DataGridHelper),
                new PropertyMetadata(GridBorderMode.HorizontalOnly));

        public static GridBorderMode GetBorderMode(DependencyObject obj) =>
            (GridBorderMode)obj.GetValue(BorderModeProperty);

        public static void SetBorderMode(DependencyObject obj, GridBorderMode value) =>
            obj.SetValue(BorderModeProperty, value);

        // 2. 冻结列右侧阴影
        public static readonly DependencyProperty ShowFrozenShadowProperty =
            DependencyProperty.RegisterAttached(
                "ShowFrozenShadow",
                typeof(bool),
                typeof(DataGridHelper),
                new PropertyMetadata(false));

        public static bool GetShowFrozenShadow(DependencyObject obj) =>
            (bool)obj.GetValue(ShowFrozenShadowProperty);

        public static void SetShowFrozenShadow(DependencyObject obj, bool value) =>
            obj.SetValue(ShowFrozenShadowProperty, value);

        // 3. 行状态背景画刷
        public static readonly DependencyProperty RowStateBrushProperty =
            DependencyProperty.RegisterAttached(
                "RowStateBrush",
                typeof(Brush),
                typeof(DataGridHelper),
                new PropertyMetadata(null));

        public static Brush? GetRowStateBrush(DependencyObject obj) =>
            (Brush?)obj.GetValue(RowStateBrushProperty);

        public static void SetRowStateBrush(DependencyObject obj, Brush? value) =>
            obj.SetValue(RowStateBrushProperty, value);

        // 4. 数据更新后自动下拉
        public static readonly DependencyProperty AutoScrollToBottomProperty =
            DependencyProperty.RegisterAttached(
                "AutoScrollToBottom",
                typeof(bool),
                typeof(DataGridHelper),
                new PropertyMetadata(false, OnAutoScrollToBottomChanged));

        public static bool GetAutoScrollToBottom(DependencyObject obj) =>
            (bool)obj.GetValue(AutoScrollToBottomProperty);

        public static void SetAutoScrollToBottom(DependencyObject obj, bool value) =>
            obj.SetValue(AutoScrollToBottomProperty, value);

        // 5. 是否仅在用户位于底部附近时才自动跟随（true=更贴近用户阅读体验，false=每次新增都强制滚到底部）
        public static readonly DependencyProperty OnlyScrollWhenNearBottomProperty =
            DependencyProperty.RegisterAttached(
                "OnlyScrollWhenNearBottom",
                typeof(bool),
                typeof(DataGridHelper),
                new PropertyMetadata(false));

        public static bool GetOnlyScrollWhenNearBottom(DependencyObject obj) =>
            (bool)obj.GetValue(OnlyScrollWhenNearBottomProperty);

        public static void SetOnlyScrollWhenNearBottom(DependencyObject obj, bool value) =>
            obj.SetValue(OnlyScrollWhenNearBottomProperty, value);

        private static readonly DependencyProperty CurrentObservedCollectionProperty =
            DependencyProperty.RegisterAttached(
                "CurrentObservedCollection",
                typeof(INotifyCollectionChanged),
                typeof(DataGridHelper),
                new PropertyMetadata(null));

        private static readonly ConditionalWeakTable<INotifyCollectionChanged, HashSet<DataGrid>> CollectionGridsMap = new();

        private static void OnAutoScrollToBottomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not DataGrid dataGrid) return;

            var itemsSourceDescriptor = DependencyPropertyDescriptor.FromProperty(
                ItemsControl.ItemsSourceProperty, typeof(DataGrid));

            if ((bool)e.NewValue)
            {
                dataGrid.Loaded += OnDataGridLoaded;
                dataGrid.Unloaded += OnDataGridUnloaded;
                itemsSourceDescriptor?.AddValueChanged(dataGrid, OnItemsSourceChanged);

                AttachCollection(dataGrid, dataGrid.ItemsSource as INotifyCollectionChanged);

                if (dataGrid.IsLoaded)
                {
                    ScrollToLastItem(dataGrid, force: true);
                }
            }
            else
            {
                dataGrid.Loaded -= OnDataGridLoaded;
                dataGrid.Unloaded -= OnDataGridUnloaded;
                itemsSourceDescriptor?.RemoveValueChanged(dataGrid, OnItemsSourceChanged);

                DetachCollection(dataGrid);
            }
        }

        private static void OnDataGridLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is DataGrid dataGrid && GetAutoScrollToBottom(dataGrid))
            {
                AttachCollection(dataGrid, dataGrid.ItemsSource as INotifyCollectionChanged);
                ScrollToLastItem(dataGrid, force: true);
            }
        }

        private static void OnDataGridUnloaded(object sender, RoutedEventArgs e)
        {
            if (sender is DataGrid dataGrid)
            {
                DetachCollection(dataGrid);
            }
        }

        private static void OnItemsSourceChanged(object? sender, EventArgs e)
        {
            if (sender is DataGrid dataGrid && GetAutoScrollToBottom(dataGrid))
            {
                AttachCollection(dataGrid, dataGrid.ItemsSource as INotifyCollectionChanged);
                ScrollToLastItem(dataGrid, force: true);
            }
        }

        private static void AttachCollection(DataGrid dataGrid, INotifyCollectionChanged? newCollection)
        {
            var oldCollection = dataGrid.GetValue(CurrentObservedCollectionProperty) as INotifyCollectionChanged;
            if (ReferenceEquals(oldCollection, newCollection)) return;

            DetachCollection(dataGrid);

            if (newCollection == null) return;

            dataGrid.SetValue(CurrentObservedCollectionProperty, newCollection);

            var grids = CollectionGridsMap.GetOrCreateValue(newCollection);
            bool isFirstGrid = grids.Count == 0;
            grids.Add(dataGrid);

            if (isFirstGrid)
            {
                newCollection.CollectionChanged += OnCollectionChanged;
            }
        }

        private static void DetachCollection(DataGrid dataGrid)
        {
            if (dataGrid.GetValue(CurrentObservedCollectionProperty) is not INotifyCollectionChanged oldCollection)
                return;

            dataGrid.ClearValue(CurrentObservedCollectionProperty);

            if (CollectionGridsMap.TryGetValue(oldCollection, out var grids))
            {
                grids.Remove(dataGrid);
                if (grids.Count == 0)
                {
                    oldCollection.CollectionChanged -= OnCollectionChanged;
                    CollectionGridsMap.Remove(oldCollection);
                }
            }
        }

        private static void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action != NotifyCollectionChangedAction.Add &&
                e.Action != NotifyCollectionChangedAction.Reset)
            {
                return;
            }

            if (sender is not INotifyCollectionChanged collection) return;
            if (!CollectionGridsMap.TryGetValue(collection, out var grids)) return;

            foreach (var grid in grids)
            {
                if (GetAutoScrollToBottom(grid))
                {
                    bool force = e.Action == NotifyCollectionChangedAction.Reset ||
                                 !GetOnlyScrollWhenNearBottom(grid);
                    ScrollToLastItem(grid, force);
                }
            }
        }

        public static void ScrollToLastItem(DataGrid dataGrid, bool force = true)
        {
            if (dataGrid == null) return;

            var scrollViewer = FindVisualChild<ScrollViewer>(dataGrid);
            bool shouldScroll = force;

            if (!shouldScroll && scrollViewer != null)
            {
                // 允许 24px 误差视为停留在底部
                shouldScroll = scrollViewer.VerticalOffset >= scrollViewer.ScrollableHeight - 24.0;
            }

            if (!shouldScroll) return;

            dataGrid.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
            {
                if (dataGrid.Items.Count == 0) return;

                var lastItem = dataGrid.Items[dataGrid.Items.Count - 1];
                dataGrid.UpdateLayout();
                dataGrid.ScrollIntoView(lastItem);
            }));
        }

        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild)
                {
                    return typedChild;
                }

                var result = FindVisualChild<T>(child);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }
    }

    public class BoolToFrozenCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is true ? 1 : 0;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class BoolToAlternationCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is true ? 2 : 1;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class BoolToBorderModeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is true ? GridBorderMode.FullGrid : GridBorderMode.HorizontalOnly;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class NotNullConverter : IValueConverter
    {
        public static readonly NotNullConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value != null;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
