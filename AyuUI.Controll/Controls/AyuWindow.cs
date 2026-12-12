using AyuUI.Controll.Commands;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;

namespace AyuUI.Controll.Controls
{
    public class AyuWindow : Window
    {
        // 主题画刷统一放在这个独立字典里，避免被 XAML 解析时替换 Resources 冲掉
        private readonly ResourceDictionary _themeResources = new ResourceDictionary();

        // 1. 主题控制
        public static readonly DependencyProperty ThemeProperty =
            DependencyProperty.Register("Theme", typeof(AyuThemeType), typeof(AyuWindow),
                new PropertyMetadata(AyuThemeType.Dark, OnThemePropertiesChanged));
        public AyuThemeType Theme
        {
            get => (AyuThemeType)GetValue(ThemeProperty);
            set => SetValue(ThemeProperty, value);
        }

        /// <summary>主题刷新完成后触发，宿主可据此同步自身调色板。</summary>
        public event EventHandler? ThemeChanged;

        // 2. Custom 主题自定义颜色
        public static readonly DependencyProperty CustomBackgroundProperty =
            DependencyProperty.Register("CustomBackground", typeof(Brush), typeof(AyuWindow),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x2E, 0x24, 0x40)), OnThemePropertiesChanged));
        public Brush CustomBackground
        {
            get => (Brush)GetValue(CustomBackgroundProperty);
            set => SetValue(CustomBackgroundProperty, value);
        }

        public static readonly DependencyProperty CustomForegroundProperty =
            DependencyProperty.Register("CustomForeground", typeof(Brush), typeof(AyuWindow),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0xED, 0xE7, 0xFF)), OnThemePropertiesChanged));
        public Brush CustomForeground
        {
            get => (Brush)GetValue(CustomForegroundProperty);
            set => SetValue(CustomForegroundProperty, value);
        }

        // 3. 左侧 Logo 与 标题
        public static readonly DependencyProperty AppIconProperty =
            DependencyProperty.Register("AppIcon", typeof(ImageSource), typeof(AyuWindow));
        public ImageSource? AppIcon
        {
            get => (ImageSource?)GetValue(AppIconProperty);
            set => SetValue(AppIconProperty, value);
        }

        public static readonly DependencyProperty AppTitleProperty =
            DependencyProperty.Register("AppTitle", typeof(string), typeof(AyuWindow), new PropertyMetadata("App Title"));
        public string AppTitle
        {
            get => (string)GetValue(AppTitleProperty);
            set => SetValue(AppTitleProperty, value);
        }

        public static readonly DependencyProperty AppSubtitleProperty =
            DependencyProperty.Register("AppSubtitle", typeof(string), typeof(AyuWindow), new PropertyMetadata(string.Empty));
        public string AppSubtitle
        {
            get => (string)GetValue(AppSubtitleProperty);
            set => SetValue(AppSubtitleProperty, value);
        }

        // 4. 菜单占位符
        public static readonly DependencyProperty NavigationContentProperty =
            DependencyProperty.Register("NavigationContent", typeof(object), typeof(AyuWindow));
        public object? NavigationContent
        {
            get => GetValue(NavigationContentProperty);
            set => SetValue(NavigationContentProperty, value);
        }

        // 5. 外部命令绑定
        public static readonly DependencyProperty ToggleThemeCommandProperty =
            DependencyProperty.Register("ToggleThemeCommand", typeof(ICommand), typeof(AyuWindow));
        public ICommand? ToggleThemeCommand
        {
            get => (ICommand?)GetValue(ToggleThemeCommandProperty);
            set => SetValue(ToggleThemeCommandProperty, value);
        }

        public static readonly DependencyProperty HelpCommandProperty =
            DependencyProperty.Register("HelpCommand", typeof(ICommand), typeof(AyuWindow));
        public ICommand? HelpCommand
        {
            get => (ICommand?)GetValue(HelpCommandProperty);
            set => SetValue(HelpCommandProperty, value);
        }

        public AyuWindow()
        {
            // 应用 WindowChrome 消除默认边框
            WindowStyle = WindowStyle.None;   // 强制无边框
            AllowsTransparency = false;       // 保持系统性能
            ResizeMode = ResizeMode.CanResize;

            // 关键：标题栏高度与 WindowStyle.xaml 中的模板保持一致
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 60,
                ResizeBorderThickness = new Thickness(4),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                UseAeroCaptionButtons = false
            });

            // 模板里的系统按钮通过 SystemCommands 命令路由到窗口，必须显式注册命令绑定
            CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand,
                (s, e) => SystemCommands.CloseWindow(this)));
            CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand,
                (s, e) => SystemCommands.MinimizeWindow(this)));
            CommandBindings.Add(new CommandBinding(SystemCommands.MaximizeWindowCommand,
                (s, e) => SystemCommands.MaximizeWindow(this)));
            CommandBindings.Add(new CommandBinding(SystemCommands.RestoreWindowCommand,
                (s, e) => SystemCommands.RestoreWindow(this)));

            // 初始化内置的主题切换命令 (Light -> Dark -> Custom)
            ToggleThemeCommand = new RelayCommand(() =>
            {
                Theme = Theme switch
                {
                    AyuThemeType.Light => AyuThemeType.Dark,
                    AyuThemeType.Dark => AyuThemeType.Custom,
                    _ => AyuThemeType.Light
                };
            });

            UpdateThemeResources();
            // XAML 解析会替换 Resources，Loaded 时再同步一次，保证样式模板拿到正确的画刷
            Loaded += (s, e) => UpdateThemeResources();
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);

            // WPF 的隐式样式只按元素的实际类型匹配，派生窗口（MainWindow : AyuWindow）拿不到
            // TargetType=AyuWindow 的隐式样式，这里显式套用一次，否则 WindowStyle=None 会变成无标题栏空白窗口。
            if (Style == null && TryFindResource(typeof(AyuWindow)) is Style style && style.TargetType.IsInstanceOfType(this))
            {
                Style = style;
            }
        }

        private static void OnThemePropertiesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is AyuWindow window) window.UpdateThemeResources();
        }

        private void UpdateThemeResources()
        {
            if (!Resources.MergedDictionaries.Contains(_themeResources))
                Resources.MergedDictionaries.Insert(0, _themeResources);

            _themeResources.Clear();

            if (Theme == AyuThemeType.Custom)
            {
                Color bg = GetColor(CustomBackground, Color.FromRgb(0x2E, 0x24, 0x40));
                Color fg = GetColor(CustomForeground, Color.FromRgb(0xED, 0xE7, 0xFF));

                SetThemeBrush("WindowBackgroundBrush", new SolidColorBrush(bg));
                SetThemeBrush("WindowForegroundBrush", new SolidColorBrush(fg));
                SetThemeBrush("WindowBorderBrush", new SolidColorBrush(Mix(bg, fg, 0.22)));
                SetThemeBrush("TitleBarBackgroundBrush", new SolidColorBrush(Mix(bg, fg, 0.07)));
                SetThemeBrush("TitleBarForegroundBrush", new SolidColorBrush(fg));
                SetThemeBrush("NavButtonHoverBrush", new SolidColorBrush(Color.FromArgb(40, fg.R, fg.G, fg.B)));
                SetThemeBrush("NavButtonCheckedBrush", new SolidColorBrush(Color.FromArgb(80, fg.R, fg.G, fg.B)));
            }
            else
            {
                AyuThemeColors palette = Theme == AyuThemeType.Light ? AyuThemeColors.Light : AyuThemeColors.Dark;

                SetThemeBrush("WindowBackgroundBrush", palette.WindowBackground);
                SetThemeBrush("WindowForegroundBrush", palette.WindowForeground);
                SetThemeBrush("WindowBorderBrush", palette.WindowBorder);
                SetThemeBrush("TitleBarBackgroundBrush", palette.TitleBarBackground);
                SetThemeBrush("TitleBarForegroundBrush", palette.TitleBarForeground);
                SetThemeBrush("NavButtonHoverBrush", palette.NavButtonHover);
                SetThemeBrush("NavButtonCheckedBrush", palette.NavButtonChecked);
            }

            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }

        private void SetThemeBrush(string key, Brush brush)
        {
            if (brush.CanFreeze && !brush.IsFrozen) brush.Freeze();
            _themeResources[key] = brush;
        }

        private static Color GetColor(Brush? brush, Color fallback)
        {
            return brush is SolidColorBrush solid ? solid.Color : fallback;
        }

        private static Color Mix(Color from, Color to, double ratio)
        {
            if (ratio < 0) ratio = 0;
            if (ratio > 1) ratio = 1;
            return Color.FromArgb(
                (byte)(from.A + (to.A - from.A) * ratio),
                (byte)(from.R + (to.R - from.R) * ratio),
                (byte)(from.G + (to.G - from.G) * ratio),
                (byte)(from.B + (to.B - from.B) * ratio));
        }

        protected void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 判断是否双击，且点击源不是 Button 等控件
            if (e.ClickCount == 2 && e.OriginalSource is FrameworkElement element && element.TemplatedParent == this)
            {
                if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
                else SystemCommands.MaximizeWindow(this);
            }
            else if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }

    #region 主题颜色
    public enum AyuThemeType { Light, Dark, Custom }

    public class AyuThemeColors
    {
        public Brush TitleBarBackground { get; set; } = new SolidColorBrush(Colors.Transparent);
        public SolidColorBrush TitleBarForeground { get; set; } = new SolidColorBrush(Colors.Black);
        public SolidColorBrush WindowBackground { get; set; } = new SolidColorBrush(Colors.White);
        public SolidColorBrush WindowForeground { get; set; } = new SolidColorBrush(Colors.Black);
        public SolidColorBrush WindowBorder { get; set; } = new SolidColorBrush(Colors.Gray);
        public SolidColorBrush NavButtonHover { get; set; } = new SolidColorBrush(Color.FromArgb(20, 0, 0, 0));
        public SolidColorBrush NavButtonChecked { get; set; } = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0));

        public static AyuThemeColors Light = new AyuThemeColors()
        {
            TitleBarBackground = new LinearGradientBrush(
            Color.FromRgb(240, 244, 249), Color.FromRgb(220, 230, 242), new Point(0, 0), new Point(1, 0)),
            TitleBarForeground = new SolidColorBrush(Color.FromRgb(31, 31, 31)),
            WindowBackground = new SolidColorBrush(Color.FromRgb(250, 250, 250)),
            WindowForeground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
            WindowBorder = new SolidColorBrush(Color.FromRgb(209, 217, 227)),
            NavButtonHover = new SolidColorBrush(Color.FromArgb(20, 0, 0, 0)),
            NavButtonChecked = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0))
        };

        public static AyuThemeColors Dark = new AyuThemeColors()
        {
            TitleBarBackground = new LinearGradientBrush(
            Color.FromRgb(30, 30, 30), Color.FromRgb(45, 45, 45), new Point(0, 0), new Point(1, 0)),
            TitleBarForeground = new SolidColorBrush(Color.FromRgb(224, 224, 224)),
            WindowBackground = new SolidColorBrush(Color.FromRgb(25, 25, 25)),
            WindowForeground = new SolidColorBrush(Color.FromRgb(220, 220, 220)),
            WindowBorder = new SolidColorBrush(Color.FromRgb(58, 58, 58)),
            NavButtonHover = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            NavButtonChecked = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255))
        };
    }
    #endregion
}
