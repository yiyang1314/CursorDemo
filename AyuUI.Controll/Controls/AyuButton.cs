using AyuUI.Controll.Controls.PackIcon;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AyuUI.Controll.Controls
{
    public enum IconPosition
    {
        Left,
        Right,
        Top,
        Bottom
    }

    public class AyuButton : Control
    {
        static AyuButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(AyuButton), new FrameworkPropertyMetadata(typeof(AyuButton)));
        }

        #region 依赖属性

        // 1. 图标 (⚠️ 修正：类型改为具体的枚举，而不是 object，确保 TemplateBinding 能正确赋值)
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(nameof(Icon), typeof(AyuIconKind), typeof(AyuButton), new PropertyMetadata(default(AyuIconKind)));

        public AyuIconKind Icon
        {
            get => (AyuIconKind)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        // 2. 文字
        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string), typeof(AyuButton), new PropertyMetadata(string.Empty));
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        // 3. 图标位置
        public static readonly DependencyProperty IconPositionProperty =
            DependencyProperty.Register(nameof(IconPosition), typeof(IconPosition), typeof(AyuButton), new PropertyMetadata(IconPosition.Left));
        public IconPosition IconPosition
        {
            get => (IconPosition)GetValue(IconPositionProperty);
            set => SetValue(IconPositionProperty, value);
        }

        // 4. 命令
        public static readonly DependencyProperty CommandProperty =
            DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(AyuButton), new PropertyMetadata(null));
        public ICommand Command
        {
            get => (ICommand)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        public static readonly DependencyProperty CommandParameterProperty =
            DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(AyuButton), new PropertyMetadata(null));
        public object CommandParameter
        {
            get => (object)GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }

        #endregion

        #region 点击事件及交互
        public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
            "Click", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(AyuButton));

        public event RoutedEventHandler Click
        {
            add { AddHandler(ClickEvent, value); }
            remove { RemoveHandler(ClickEvent, value); }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (IsEnabled)
            {
                Focus();
                CaptureMouse();
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
                if (IsMouseOver && IsEnabled) OnClick();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (IsEnabled && (e.Key == Key.Enter || e.Key == Key.Space))
            {
                OnClick();
                e.Handled = true;
            }
        }

        protected virtual void OnClick()
        {
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
            if (Command != null && Command.CanExecute(CommandParameter))
            {
                Command.Execute(CommandParameter);
            }
        }
        #endregion
    }
}
