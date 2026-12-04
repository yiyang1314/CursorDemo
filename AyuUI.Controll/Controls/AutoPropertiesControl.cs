using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace AyuUI.Controll.Controls
{
    public class AutoPropertiesControl : Control
    {
        static AutoPropertiesControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(AutoPropertiesControl),
                new FrameworkPropertyMetadata(typeof(AutoPropertiesControl)));
        }

        // 核心依赖属性：传入需要解析的 Model
        public static readonly DependencyProperty SourceObjectProperty =
            DependencyProperty.Register("SourceObject", typeof(object), typeof(AutoPropertiesControl),
                new PropertyMetadata(null, OnSourceObjectChanged));


        public object SourceObject
        {
            get => GetValue(SourceObjectProperty);
            set => SetValue(SourceObjectProperty, value);
        }

        // 核心依赖属性：传入需要解析的 Model
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(nameof(Header), typeof(string), typeof(AutoPropertiesControl),
                new PropertyMetadata("Properties", OnHeaderChanged));

        private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (AutoPropertiesControl)d;
            control.Header = e.NewValue.ToString();
        }

        public string Header
        {
            get => (string)GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        // 内部生成的属性集合，绑定到 UI
        public ObservableCollection<PropertyItem> Properties { get; } = new ObservableCollection<PropertyItem>();

        private static void OnSourceObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (AutoPropertiesControl)d;
            control.ParseProperties(e.NewValue);
        }

        private void ParseProperties(object? source)
        {
            Properties.Clear();
            if (source == null) return;

            // 利用反射解析公共且可读写的属性
            foreach (var prop in source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.CanRead && prop.CanWrite)
                {
                    Properties.Add(new PropertyItem(source, prop));
                }
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            // 可以在模板应用后找到 ItemsControl 绑定数据，
            // 但这里我们通过 DataContext 或 TemplateBinding 更简洁地在 XAML 中绑定。
            var itemsControl = GetTemplateChild("PART_ItemsControl") as ItemsControl;
            if (itemsControl != null)
            {
                itemsControl.ItemsSource = Properties;
            }
        }
    }

    /// <summary>
    /// 属性包装器
    /// </summary>
    public class PropertyItem : INotifyPropertyChanged
    {
        private readonly object _sourceObject;
        private readonly PropertyInfo _propertyInfo;

        public string PropertyName { get; }
        public Type PropertyType { get; }
        public Array? EnumValues { get; }
        public List<bool> BoolValues { get; } = new List<bool> { true, false };

        public PropertyItem(object source, PropertyInfo property)
        {
            _sourceObject = source;
            _propertyInfo = property;
            PropertyName = property.Name;
            PropertyType = property.PropertyType;

            if (PropertyType.IsEnum)
            {
                EnumValues = Enum.GetValues(PropertyType);
            }

            // 监听源对象的属性变化，实现 UI 自动同步
            if (source is INotifyPropertyChanged npc)
            {
                npc.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == PropertyName)
                        OnPropertyChanged(nameof(Value));
                };
            }
        }

        public object? Value
        {
            get => _propertyInfo.GetValue(_sourceObject);
            set
            {
                try
                {
                    object? convertedValue = value;
                    if (value != null && value.GetType() != PropertyType)
                    {
                        TypeConverter converter = TypeDescriptor.GetConverter(PropertyType);
                        if (converter.CanConvertFrom(value.GetType()))
                            convertedValue = converter.ConvertFrom(value);
                    }

                    if (!Equals(convertedValue, _propertyInfo.GetValue(_sourceObject)))
                    {
                        _propertyInfo.SetValue(_sourceObject, convertedValue);
                        OnPropertyChanged();
                    }
                }
                catch { /* 忽略转换错误 */ }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // 模板选择器
    public class PropertyTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? BoolTemplate { get; set; }
        public DataTemplate? EnumTemplate { get; set; }
        public DataTemplate? TextTemplate { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
        {
            if (item is PropertyItem prop)
            {
                if (prop.PropertyType == typeof(bool)) return BoolTemplate;
                if (prop.PropertyType.IsEnum) return EnumTemplate;
                return TextTemplate; // int, double, string, 其他类型
            }
            return base.SelectTemplate(item, container);
        }
    }
}
