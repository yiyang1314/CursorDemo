using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AyuUI.Controll.Controls
{
    public class Badge : ContentControl
    {
        static Badge()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(Badge),
                new FrameworkPropertyMetadata(typeof(Badge)));
        }

        // 徽章值（支持数字、字符串或自定义对象）
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(object),
                typeof(Badge),
                new PropertyMetadata(null, OnBadgePropertyChanged));

        public object? Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        // 最大值（仅在 Value 为数字时生效，超出显示 "{Max}+"）
        public static readonly DependencyProperty MaxProperty =
            DependencyProperty.Register(
                nameof(Max),
                typeof(int?),
                typeof(Badge),
                new PropertyMetadata(null, OnBadgePropertyChanged));

        public int? Max
        {
            get => (int?)GetValue(MaxProperty);
            set => SetValue(MaxProperty, value);
        }

        // 是否显示为小红点
        public static readonly DependencyProperty IsDotProperty =
            DependencyProperty.Register(
                nameof(IsDot),
                typeof(bool),
                typeof(Badge),
                new PropertyMetadata(false, OnBadgePropertyChanged));

        public bool IsDot
        {
            get => (bool)GetValue(IsDotProperty);
            set => SetValue(IsDotProperty, value);
        }

        // 是否隐藏徽章
        public static readonly DependencyProperty HiddenProperty =
            DependencyProperty.Register(
                nameof(Hidden),
                typeof(bool),
                typeof(Badge),
                new PropertyMetadata(false, OnBadgePropertyChanged));

        public bool Hidden
        {
            get => (bool)GetValue(HiddenProperty);
            set => SetValue(HiddenProperty, value);
        }

        // 徽章背景色（默认珊瑚红 #F56C6C）
        public static readonly DependencyProperty BadgeBackgroundProperty =
            DependencyProperty.Register(
                nameof(BadgeBackground),
                typeof(Brush),
                typeof(Badge),
                new PropertyMetadata(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F56C6C"))));

        public Brush BadgeBackground
        {
            get => (Brush)GetValue(BadgeBackgroundProperty);
            set => SetValue(BadgeBackgroundProperty, value);
        }

        // 徽章文字颜色
        public static readonly DependencyProperty BadgeForegroundProperty =
            DependencyProperty.Register(
                nameof(BadgeForeground),
                typeof(Brush),
                typeof(Badge),
                new PropertyMetadata(Brushes.White));

        public Brush BadgeForeground
        {
            get => (Brush)GetValue(BadgeForegroundProperty);
            set => SetValue(BadgeForegroundProperty, value);
        }

        // 徽章描边颜色
        public static readonly DependencyProperty BadgeBorderBrushProperty =
            DependencyProperty.Register(
                nameof(BadgeBorderBrush),
                typeof(Brush),
                typeof(Badge),
                new PropertyMetadata(Brushes.White));

        public Brush BadgeBorderBrush
        {
            get => (Brush)GetValue(BadgeBorderBrushProperty);
            set => SetValue(BadgeBorderBrushProperty, value);
        }

        // 自定义徽章内容模板（用于图标 + 文字等复杂角标）
        public static readonly DependencyProperty BadgeContentTemplateProperty =
            DependencyProperty.Register(
                nameof(BadgeContentTemplate),
                typeof(DataTemplate),
                typeof(Badge),
                new PropertyMetadata(null, OnBadgePropertyChanged));

        public DataTemplate? BadgeContentTemplate
        {
            get => (DataTemplate?)GetValue(BadgeContentTemplateProperty);
            set => SetValue(BadgeContentTemplateProperty, value);
        }

        // 徽章偏移量
        public static readonly DependencyProperty BadgeOffsetProperty =
            DependencyProperty.Register(
                nameof(BadgeOffset),
                typeof(Thickness),
                typeof(Badge),
                new PropertyMetadata(new Thickness(0, -7, -7, 0)));

        public Thickness BadgeOffset
        {
            get => (Thickness)GetValue(BadgeOffsetProperty);
            set => SetValue(BadgeOffsetProperty, value);
        }

        // 实际显示文本
        public static readonly DependencyProperty DisplayTextProperty =
            DependencyProperty.Register(
                nameof(DisplayText),
                typeof(string),
                typeof(Badge),
                new PropertyMetadata(string.Empty));

        public string DisplayText
        {
            get => (string)GetValue(DisplayTextProperty);
            private set => SetValue(DisplayTextProperty, value);
        }

        // 徽章是否可见
        public static readonly DependencyProperty IsBadgeVisibleProperty =
            DependencyProperty.Register(
                nameof(IsBadgeVisible),
                typeof(bool),
                typeof(Badge),
                new PropertyMetadata(false));

        public bool IsBadgeVisible
        {
            get => (bool)GetValue(IsBadgeVisibleProperty);
            private set => SetValue(IsBadgeVisibleProperty, value);
        }

        private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Badge badge)
            {
                badge.UpdateBadgeState();
            }
        }

        private void UpdateBadgeState()
        {
            if (Hidden)
            {
                IsBadgeVisible = false;
                DisplayText = string.Empty;
                return;
            }

            if (IsDot)
            {
                if (TryGetNumber(Value, out double dotNum) && dotNum <= 0)
                {
                    IsBadgeVisible = false;
                    return;
                }

                IsBadgeVisible = true;
                DisplayText = string.Empty;
                return;
            }

            if (TryGetNumber(Value, out double number))
            {
                if (number <= 0)
                {
                    IsBadgeVisible = false;
                    DisplayText = string.Empty;
                    return;
                }

                IsBadgeVisible = true;
                if (Max.HasValue && number > Max.Value)
                {
                    DisplayText = $"{Max.Value}+";
                }
                else
                {
                    DisplayText = Math.Abs(number % 1) < double.Epsilon
                        ? ((long)number).ToString()
                        : number.ToString();
                }
                return;
            }

            string? text = Value?.ToString();
            if (!string.IsNullOrEmpty(text) || BadgeContentTemplate != null)
            {
                IsBadgeVisible = true;
                DisplayText = text ?? string.Empty;
            }
            else
            {
                IsBadgeVisible = false;
                DisplayText = string.Empty;
            }
        }

        private static bool TryGetNumber(object? value, out double result)
        {
            result = 0;
            if (value == null || value is bool)
                return false;

            // Value 在 XAML 中通常以字符串形式赋值（如 Value="200"），
            // 这里需要识别数字字符串，才能正确应用 Max 截断。
            if (value is string text)
            {
                return double.TryParse(
                           text,
                           NumberStyles.Float,
                           CultureInfo.InvariantCulture,
                           out result)
                       && !double.IsNaN(result)
                       && !double.IsInfinity(result);
            }

            try
            {
                result = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return !double.IsNaN(result) && !double.IsInfinity(result);
            }
            catch
            {
                return false;
            }
        }
    }
}
