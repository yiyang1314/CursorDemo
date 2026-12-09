using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace AyuUI.Controll.Controls
{

    /// <summary>
    /// 外部元数据配置项：无需在实体类上写特性即可定制显示规则
    /// </summary>
    public class PropertyMetadataConfig
    {
        public string DisplayName { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public bool? IsBrowsable { get; set; }
        public bool? IsReadOnly { get; set; }
        public int Order { get; set; } = 1000;
    }

    public class AyuPropertyItem : INotifyPropertyChanged, IDisposable
    {
        private readonly object _target;
        private readonly PropertyInfo _propertyInfo;
        private string _rawText;
        private bool _hasError;
        private string _errorMessage;
        private bool _isDisposed;

        public AyuPropertyItem(object target, PropertyInfo propertyInfo, PropertyMetadataConfig externalConfig = null)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _propertyInfo = propertyInfo ?? throw new ArgumentNullException(nameof(propertyInfo));

            var displayAttr = _propertyInfo.GetCustomAttribute<DisplayNameAttribute>();
            var categoryAttr = _propertyInfo.GetCustomAttribute<CategoryAttribute>();
            var descAttr = _propertyInfo.GetCustomAttribute<DescriptionAttribute>();
            var readOnlyAttr = _propertyInfo.GetCustomAttribute<ReadOnlyAttribute>();

            PropertyName = _propertyInfo.Name;

            // 优先级：外部字典配置 > 特性 Attribute > 默认属性名/常规
            DisplayName = !string.IsNullOrWhiteSpace(externalConfig?.DisplayName)
                ? externalConfig.DisplayName
                : (!string.IsNullOrWhiteSpace(displayAttr?.DisplayName)
                    ? displayAttr.DisplayName
                    : _propertyInfo.Name);

            Category = !string.IsNullOrWhiteSpace(externalConfig?.Category)
                ? externalConfig.Category
                : (!string.IsNullOrWhiteSpace(categoryAttr?.Category)
                    ? categoryAttr.Category
                    : "常规");

            Description = !string.IsNullOrWhiteSpace(externalConfig?.Description)
                ? externalConfig.Description
                : (descAttr?.Description ?? string.Empty);

            bool attrReadOnly = readOnlyAttr?.IsReadOnly ?? false;
            IsReadOnly = !_propertyInfo.CanWrite || (externalConfig?.IsReadOnly ?? attrReadOnly);

            Order = externalConfig?.Order ?? 1000;
            UnderlyingType = Nullable.GetUnderlyingType(_propertyInfo.PropertyType) ?? _propertyInfo.PropertyType;

            _rawText = FormatRawText(_propertyInfo.GetValue(_target));

            if (_target is INotifyPropertyChanged notifyTarget)
            {
                notifyTarget.PropertyChanged += OnTargetPropertyChanged;
            }
        }

        public string PropertyName { get; }
        public string DisplayName { get; }
        public string Category { get; }
        public string Description { get; }
        public Type UnderlyingType { get; }
        public bool IsReadOnly { get; }
        public int Order { get; }

        public bool HasError
        {
            get => _hasError;
            private set
            {
                if (_hasError != value)
                {
                    _hasError = value;
                    OnPropertyChanged(nameof(HasError));
                }
            }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            private set
            {
                if (_errorMessage != value)
                {
                    _errorMessage = value;
                    OnPropertyChanged(nameof(ErrorMessage));
                }
            }
        }

        public string TextValue
        {
            get => _rawText;
            set
            {
                _rawText = value ?? string.Empty;
                OnPropertyChanged(nameof(TextValue));

                if (IsReadOnly) return;

                if (TryConvertValue(_rawText, _propertyInfo.PropertyType, out object converted, out string err))
                {
                    HasError = false;
                    ErrorMessage = string.Empty;

                    object current = _propertyInfo.GetValue(_target);
                    if (!Equals(current, converted))
                    {
                        _propertyInfo.SetValue(_target, converted);
                    }

                    string formatted = FormatRawText(converted);
                    if (_rawText != formatted)
                    {
                        _rawText = formatted;
                        OnPropertyChanged(nameof(TextValue));
                    }
                    OnPropertyChanged(nameof(Value));
                }
                else
                {
                    HasError = true;
                    ErrorMessage = err;
                }
            }
        }

        public object Value
        {
            get => _propertyInfo.GetValue(_target);
            set
            {
                if (IsReadOnly) return;

                if (TryConvertValue(value, _propertyInfo.PropertyType, out object converted, out string err))
                {
                    HasError = false;
                    ErrorMessage = string.Empty;

                    object current = _propertyInfo.GetValue(_target);
                    if (!Equals(current, converted))
                    {
                        _propertyInfo.SetValue(_target, converted);
                    }

                    _rawText = FormatRawText(converted);
                    OnPropertyChanged(nameof(Value));
                    OnPropertyChanged(nameof(TextValue));
                }
                else
                {
                    HasError = true;
                    ErrorMessage = err;
                    OnPropertyChanged(nameof(Value));
                }
            }
        }

        private void OnTargetPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == PropertyName)
            {
                object current = _propertyInfo.GetValue(_target);
                _rawText = FormatRawText(current);
                HasError = false;
                ErrorMessage = string.Empty;
                OnPropertyChanged(nameof(Value));
                OnPropertyChanged(nameof(TextValue));
            }
        }

        private static string FormatRawText(object val)
        {
            if (val == null) return string.Empty;
            if (val is IFormattable fmt)
                return fmt.ToString(null, CultureInfo.InvariantCulture);
            return val.ToString();
        }

        private static bool TryConvertValue(object input, Type targetType, out object result, out string error)
        {
            result = null;
            error = null;

            bool isNullable = Nullable.GetUnderlyingType(targetType) != null;
            Type coreType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (input == null || (input is string sEmpty && string.IsNullOrWhiteSpace(sEmpty)))
            {
                if (isNullable || !coreType.IsValueType)
                {
                    result = null;
                    return true;
                }
                error = $"{coreType.Name} 类型不能为空";
                return false;
            }

            if (coreType.IsInstanceOfType(input))
            {
                result = input;
                return true;
            }

            try
            {
                if (coreType.IsEnum)
                {
                    result = Enum.Parse(coreType, input.ToString(), ignoreCase: true);
                    return true;
                }

                if (coreType == typeof(bool))
                {
                    if (input is bool b) { result = b; return true; }
                    if (bool.TryParse(input.ToString(), out bool parsedBool))
                    {
                        result = parsedBool;
                        return true;
                    }
                    error = "请输入 true 或 false";
                    return false;
                }

                result = Convert.ChangeType(input, coreType, CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                error = $"无法将“{input}”转换为 {coreType.Name}";
                return false;
            }
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            if (_target is INotifyPropertyChanged notifyTarget)
            {
                notifyTarget.PropertyChanged -= OnTargetPropertyChanged;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public class PropertyGrid : Control
    {
        private readonly List<AyuPropertyItem> _allItems = new List<AyuPropertyItem>();
        private ItemsControl _itemsControl;
        private TextBox _searchBox;
        private TextBlock _descriptionBlock;

        static PropertyGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PropertyGrid),
                new FrameworkPropertyMetadata(typeof(PropertyGrid)));
        }

        public static readonly DependencyProperty SelectedObjectProperty =
            DependencyProperty.Register(nameof(SelectedObject), typeof(object), typeof(PropertyGrid),
                new PropertyMetadata(null, OnSelectedObjectChanged));

        public object SelectedObject
        {
            get => GetValue(SelectedObjectProperty);
            set => SetValue(SelectedObjectProperty, value);
        }

        public static readonly DependencyProperty MetadataMapProperty =
            DependencyProperty.Register(nameof(MetadataMap), typeof(IDictionary<string, PropertyMetadataConfig>), typeof(PropertyGrid),
                new PropertyMetadata(null, OnMetadataMapChanged));

        /// <summary>
        /// 外部元数据字典：Key 为属性名（如 "Port"），Value 为自定义配置
        /// </summary>
        public IDictionary<string, PropertyMetadataConfig> MetadataMap
        {
            get => (IDictionary<string, PropertyMetadataConfig>)GetValue(MetadataMapProperty);
            set => SetValue(MetadataMapProperty, value);
        }

        private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PropertyGrid grid) grid.RebuildItems();
        }

        private static void OnMetadataMapChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PropertyGrid grid) grid.RebuildItems();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_searchBox != null)
            {
                _searchBox.TextChanged -= OnSearchTextChanged;
            }

            _itemsControl = GetTemplateChild("PART_ItemsControl") as ItemsControl;
            _searchBox = GetTemplateChild("PART_SearchBox") as TextBox;
            _descriptionBlock = GetTemplateChild("PART_DescriptionBlock") as TextBlock;

            if (_searchBox != null)
            {
                _searchBox.TextChanged += OnSearchTextChanged;
            }

            RebuildItems();
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter(_searchBox?.Text);
        }

        private void RebuildItems()
        {
            foreach (var oldItem in _allItems)
            {
                oldItem.Dispose();
            }
            _allItems.Clear();

            if (_itemsControl == null) return;

            if (SelectedObject == null)
            {
                _itemsControl.ItemsSource = null;
                if (_descriptionBlock != null) _descriptionBlock.Text = string.Empty;
                return;
            }

            var props = SelectedObject.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetIndexParameters().Length == 0 && p.CanRead);

            var builtItems = new List<AyuPropertyItem>();
            foreach (var prop in props)
            {
                PropertyMetadataConfig extCfg = null;
                if (MetadataMap != null && MetadataMap.TryGetValue(prop.Name, out var cfg))
                {
                    extCfg = cfg;
                }

                bool attrBrowsable = prop.GetCustomAttribute<BrowsableAttribute>()?.Browsable ?? true;
                bool isBrowsable = extCfg?.IsBrowsable ?? attrBrowsable;
                if (!isBrowsable) continue;

                builtItems.Add(new AyuPropertyItem(SelectedObject, prop, extCfg));
            }

            _allItems.AddRange(builtItems.OrderBy(x => x.Order));
            ApplyFilter(_searchBox?.Text);
        }

        private void ApplyFilter(string keyword)
        {
            if (_itemsControl == null) return;

            string filter = keyword?.Trim() ?? string.Empty;
            var filtered = string.IsNullOrEmpty(filter)
                ? _allItems.ToList()
                : _allItems.Where(item =>
                    item.DisplayName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    item.PropertyName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    item.Category.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            var view = new ListCollectionView(filtered);
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(AyuPropertyItem.Category)));
            _itemsControl.ItemsSource = view;
        }

        internal FrameworkElement CreateEditorElement(AyuPropertyItem item)
        {
            if (item == null) return new TextBlock();

            if (item.UnderlyingType == typeof(bool))
            {
                var cb = new CheckBox
                {
                    IsEnabled = !item.IsReadOnly,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 0, 0)
                };
                cb.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(AyuPropertyItem.Value))
                {
                    Source = item,
                    Mode = item.IsReadOnly ? BindingMode.OneWay : BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                AttachFocusDescription(cb, item);
                return cb;
            }

            if (item.UnderlyingType.IsEnum)
            {
                var combo = new ComboBox
                {
                    ItemsSource = Enum.GetValues(item.UnderlyingType),
                    IsEnabled = !item.IsReadOnly,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(6, 3, 6, 3)
                };
                combo.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(AyuPropertyItem.Value))
                {
                    Source = item,
                    Mode = item.IsReadOnly ? BindingMode.OneWay : BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                AttachFocusDescription(combo, item);
                return combo;
            }

            if (item.UnderlyingType == typeof(Color))
            {
                var colors = typeof(Colors)
                    .GetProperties(BindingFlags.Public | BindingFlags.Static)
                    .Where(p => p.PropertyType == typeof(Color))
                    .Select(p => (Color)p.GetValue(null))
                    .ToList();

                var combo = new ComboBox
                {
                    ItemsSource = colors,
                    IsEnabled = !item.IsReadOnly,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(4, 2, 4, 2),
                    ItemTemplate = BuildColorTemplate()
                };
                combo.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(AyuPropertyItem.Value))
                {
                    Source = item,
                    Mode = item.IsReadOnly ? BindingMode.OneWay : BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                AttachFocusDescription(combo, item);
                return combo;
            }

            var tb = new TextBox
            {
                IsReadOnly = item.IsReadOnly,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(6, 3, 6, 3),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromRgb(208, 215, 222)),
                Background = item.IsReadOnly
                    ? new SolidColorBrush(Color.FromRgb(246, 248, 250))
                    : Brushes.White
            };

            tb.SetBinding(TextBox.TextProperty, new Binding(nameof(AyuPropertyItem.TextValue))
            {
                Source = item,
                Mode = item.IsReadOnly ? BindingMode.OneWay : BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.LostFocus
            });

            var style = new Style(typeof(TextBox), tb.Style);
            var errorTrigger = new DataTrigger
            {
                Binding = new Binding(nameof(AyuPropertyItem.HasError)) { Source = item },
                Value = true
            };
            errorTrigger.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Crimson));
            errorTrigger.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1.5)));
            errorTrigger.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,
                new Binding(nameof(AyuPropertyItem.ErrorMessage)) { Source = item }));
            style.Triggers.Add(errorTrigger);
            tb.Style = style;

            AttachFocusDescription(tb, item);
            return tb;
        }

        private DataTemplate BuildColorTemplate()
        {
            var dt = new DataTemplate(typeof(Color));
            var panel = new FrameworkElementFactory(typeof(StackPanel));
            panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

            var swatch = new FrameworkElementFactory(typeof(Border));
            swatch.SetValue(Border.WidthProperty, 14.0);
            swatch.SetValue(Border.HeightProperty, 14.0);
            swatch.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
            swatch.SetValue(Border.MarginProperty, new Thickness(0, 0, 6, 0));
            swatch.SetValue(Border.BorderBrushProperty, Brushes.Gray);
            swatch.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            swatch.SetBinding(Border.BackgroundProperty, new Binding(".")
            {
                Converter = new ColorBrushConverter()
            });

            var label = new FrameworkElementFactory(typeof(TextBlock));
            label.SetBinding(TextBlock.TextProperty, new Binding("."));
            label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            panel.AppendChild(swatch);
            panel.AppendChild(label);
            dt.VisualTree = panel;
            return dt;
        }

        private void AttachFocusDescription(FrameworkElement element, AyuPropertyItem item)
        {
            element.GotFocus += (_, __) =>
            {
                if (_descriptionBlock == null) return;
                _descriptionBlock.Text = string.IsNullOrWhiteSpace(item.Description)
                    ? $"{item.DisplayName}（{item.UnderlyingType.Name}）"
                    : $"{item.DisplayName}：{item.Description}";
            };
        }
    }

    public class PropertyEditorHost : ContentControl
    {
        public static readonly DependencyProperty AyuPropertyItemProperty =
            DependencyProperty.Register(nameof(AyuPropertyItem), typeof(AyuPropertyItem), typeof(PropertyEditorHost),
                new PropertyMetadata(null, OnAyuPropertyItemChanged));

        public AyuPropertyItem AyuPropertyItem
        {
            get => (AyuPropertyItem)GetValue(AyuPropertyItemProperty);
            set => SetValue(AyuPropertyItemProperty, value);
        }

        private static void OnAyuPropertyItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PropertyEditorHost host) host.UpdateEditor();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            UpdateEditor();
        }

        private void UpdateEditor()
        {
            if (AyuPropertyItem == null)
            {
                Content = null;
                return;
            }

            var grid = FindAncestor<PropertyGrid>(this);
            if (grid != null)
            {
                Content = grid.CreateEditorElement(AyuPropertyItem);
            }
        }

        private static T FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T match) return match;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }
    }

    public class ColorBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is Color c ? new SolidColorBrush(c) : Brushes.Transparent;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value is SolidColorBrush b ? b.Color : Colors.Transparent;
    }
}