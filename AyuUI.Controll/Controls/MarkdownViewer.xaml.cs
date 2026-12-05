using Markdig;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Resources;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AyuUI.Controll.Controls
{
    public enum MarkdownViewMode
    {
        Both,
        EditorOnly,
        PreviewOnly
    }

    public partial class MarkdownViewer : UserControl
    {
        // ================= 依赖属性 =================

        public static readonly DependencyProperty IsTitleBarVisibieProperty =
            DependencyProperty.Register(nameof(IsTitleBarVisibie), typeof(Visibility), typeof(MarkdownViewer),
                new PropertyMetadata(Visibility.Visible, OnTitleBarChanged));

        public Visibility IsTitleBarVisibie
        {
            get => (Visibility)GetValue(IsTitleBarVisibieProperty);
            set => SetValue(IsTitleBarVisibieProperty, value);
        }

        public static readonly DependencyProperty FileNameProperty =
            DependencyProperty.Register(nameof(FileName), typeof(string), typeof(MarkdownViewer),
                new PropertyMetadata("Unknown.md", OnFileNameChanged));

        public string FileName
        {
            get => (string)GetValue(FileNameProperty);
            set => SetValue(FileNameProperty, value);
        }

        public static readonly DependencyProperty MarkdownTextProperty =
            DependencyProperty.Register(nameof(MarkdownText), typeof(string), typeof(MarkdownViewer),
                new FrameworkPropertyMetadata(string.Empty,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnMarkdownTextChanged));

        public string MarkdownText
        {
            get => (string)GetValue(MarkdownTextProperty);
            set => SetValue(MarkdownTextProperty, value);
        }

        public static readonly DependencyProperty ViewModeProperty =
            DependencyProperty.Register(nameof(ViewMode), typeof(MarkdownViewMode), typeof(MarkdownViewer),
                new PropertyMetadata(MarkdownViewMode.Both, OnViewModeChanged));

        public MarkdownViewMode ViewMode
        {
            get => (MarkdownViewMode)GetValue(ViewModeProperty);
            set => SetValue(ViewModeProperty, value);
        }

        public static readonly DependencyProperty ThemeProperty =
            DependencyProperty.Register(nameof(Theme), typeof(string), typeof(MarkdownViewer),
                new PropertyMetadata("Mo", OnThemeChanged));

        /// <summary>预览主题：Mo / Vue / Eyes Green。</summary>
        public string Theme
        {
            get => (string)GetValue(ThemeProperty);
            set => SetValue(ThemeProperty, value);
        }

        // ================= 静态资源 =================
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .UseSoftlineBreakAsHardlineBreak()
            .UseEmojiAndSmiley()
            .Build();

        // 模板只加载一次，线程安全
        private static readonly Lazy<string> PageShellLazy =
            new Lazy<string>(LoadPageShellFromResource, LazyThreadSafetyMode.ExecutionAndPublication);

        // ================= 实例字段 =================
        private readonly DispatcherTimer _debounce;
        private readonly DispatcherTimer _copyTimer;
        private bool _isSyncing;
        private bool _isLoadingFile;
        private bool _previewReady;
        private string _pendingBodyHtml;

        // ================= 静态构造：注册表强制 IE11 标准模式 =================
        static MarkdownViewer()
        {
            SetBrowserEmulation();
        }

        private static void SetBrowserEmulation()
        {
            try
            {
                string exeName = System.IO.Path.GetFileName(Environment.GetCommandLineArgs()[0]);
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION"))
                {
                    // 11001 = IE11 标准模式（忽略 <!DOCTYPE>）
                    key?.SetValue(exeName, 11001, RegistryValueKind.DWord);
                }
            }
            catch
            {
                // 注册表不可写时忽略；页面仍会运行，可能落回较老文档模式
            }
        }

        // ================= 构造 =================
        public MarkdownViewer()
        {
            InitializeComponent();

            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _debounce.Tick += (s, e) =>
            {
                _debounce.Stop();
                RenderPreview();
            };

            _copyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
            _copyTimer.Tick += (s, e) =>
            {
                _copyTimer.Stop();
                CopyIcon.Fill = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0x57, 0x60, 0x6A));
            };

            Preview.LoadCompleted += OnPreviewLoadCompleted;
            Preview.NavigateToString(BuildPageShell());

            UpdateToggleStates();
            ApplyViewMode();
        }
        private static void OnTitleBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var viewer = (MarkdownViewer)d;
            viewer.TitleBarName.Visibility = (Visibility)e.NewValue;
        }
        // ================= 属性变更回调 =================
        private static void OnFileNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((MarkdownViewer)d).TryLoadFileName(e.NewValue as string);
        }

        /// <summary>按 FileName 读取 Markdown；找不到时在正文给出明确提示，而不是留空白。</summary>
        private void TryLoadFileName(string fileName)
        {
            if (_isLoadingFile || string.IsNullOrWhiteSpace(fileName)) return;

            if (!LocalFileResolver.TryRead(fileName, out string content))
            {
                MarkdownText =
                    "> ⚠️ 未找到 Markdown 文件：`" + fileName + "`\r\n>\r\n" +
                    "> 该文件需与应用程序放在同一目录，或通过 `MarkdownText` 直接赋值。\r\n";
                return;
            }

            _isLoadingFile = true;
            try
            {
                // 头部只显示真实文件名，不显示完整路径
                SetCurrentValue(FileNameProperty, System.IO.Path.GetFileName(fileName));
                MarkdownText = content;
            }
            finally
            {
                _isLoadingFile = false;
            }
        }

        private static void OnMarkdownTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var viewer = (MarkdownViewer)d;
            if (viewer._isSyncing) return;

            viewer._isSyncing = true;
            try
            {
                string text = e.NewValue as string ?? string.Empty;
                if (viewer.Editor.Text != text)
                    viewer.Editor.Text = text;
            }
            finally
            {
                viewer._isSyncing = false;
            }

            viewer.SchedulePreview();
        }

        private static void OnViewModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var viewer = (MarkdownViewer)d;
            viewer.ApplyViewMode();
            viewer.UpdateToggleStates();
        }

        private static void OnThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((MarkdownViewer)d).ApplyTheme();
        }

        // ================= 事件 =================
        private void Editor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;

            _isSyncing = true;
            try
            {
                // SetCurrentValue 不破坏外部双向绑定
                SetCurrentValue(MarkdownTextProperty, Editor.Text);
            }
            finally
            {
                _isSyncing = false;
            }

            SchedulePreview();
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string text = MarkdownText ?? string.Empty;
                if (!string.IsNullOrEmpty(text))
                    Clipboard.SetText(text);

                // 图标短暂变绿，给出操作反馈
                CopyIcon.Fill = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0x2D, 0xA4, 0x4E));
                _copyTimer.Stop();
                _copyTimer.Start();
            }
            catch
            {
                // 剪贴板被占用时静默失败
            }
        }

        private void ViewMode_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is ToggleButton btn)) return;

            switch (btn.Tag as string)
            {
                case "Both": SetCurrentValue(ViewModeProperty, MarkdownViewMode.Both); break;
                case "EditorOnly": SetCurrentValue(ViewModeProperty, MarkdownViewMode.EditorOnly); break;
                case "PreviewOnly": SetCurrentValue(ViewModeProperty, MarkdownViewMode.PreviewOnly); break;
            }

            // 点击已选中项时 ToggleButton 会自动翻转 IsChecked，这里强制回正
            UpdateToggleStates();
        }

        // ================= 布局 =================
        private void ApplyViewMode()
        {
            switch (ViewMode)
            {
                case MarkdownViewMode.Both:
                    Editor.Visibility = Visibility.Visible;
                    Splitter.Visibility = Visibility.Visible;
                    Preview.Visibility = Visibility.Visible;
                    EditorColumn.Width = new GridLength(1, GridUnitType.Star);
                    SplitterColumn.Width = new GridLength(6);
                    PreviewColumn.Width = new GridLength(1, GridUnitType.Star);
                    break;

                case MarkdownViewMode.EditorOnly:
                    Editor.Visibility = Visibility.Visible;
                    Splitter.Visibility = Visibility.Collapsed;
                    Preview.Visibility = Visibility.Collapsed;
                    EditorColumn.Width = new GridLength(1, GridUnitType.Star);
                    SplitterColumn.Width = new GridLength(0);
                    PreviewColumn.Width = new GridLength(0);
                    break;

                case MarkdownViewMode.PreviewOnly:
                    Editor.Visibility = Visibility.Collapsed;
                    Splitter.Visibility = Visibility.Collapsed;
                    Preview.Visibility = Visibility.Visible;
                    EditorColumn.Width = new GridLength(0);
                    SplitterColumn.Width = new GridLength(0);
                    PreviewColumn.Width = new GridLength(1, GridUnitType.Star);
                    break;
            }

            // 从隐藏切回可见时补一次渲染，避免 pending 内容丢失
            if (Preview.Visibility == Visibility.Visible && _previewReady)
                RenderPreview();
        }

        private void UpdateToggleStates()
        {
            BothToggle.IsChecked = ViewMode == MarkdownViewMode.Both;
            EditorToggle.IsChecked = ViewMode == MarkdownViewMode.EditorOnly;
            PreviewToggle.IsChecked = ViewMode == MarkdownViewMode.PreviewOnly;
        }

        // ================= 渲染 =================
        private void ApplyTheme()
        {
            if (!_previewReady) return;

            try
            {
                Preview.InvokeScript("setTheme", new object[] { Theme });
            }
            catch
            {
                // 页面尚未就绪时忽略，LoadCompleted 后会再次应用
            }
        }

        private void SchedulePreview()
        {
            _debounce.Stop();
            _debounce.Start();
        }

        private void RenderPreview()
        {
            string markdown = MarkdownText ?? string.Empty;

            string bodyHtml;
            try
            {
                bodyHtml = Markdown.ToHtml(markdown, Pipeline);
            }
            catch
            {
                bodyHtml = "<pre>" + System.Security.SecurityElement.Escape(markdown) + "</pre>";
            }

            if (!_previewReady)
            {
                _pendingBodyHtml = bodyHtml;
                return;
            }

            try
            {
                Preview.InvokeScript("setBody", new object[] { bodyHtml });
            }
            catch
            {
                // 页面尚未就绪或脚本暂不可用，留到 LoadCompleted 再处理
                _pendingBodyHtml = bodyHtml;
            }
        }

        private void OnPreviewLoadCompleted(object sender, NavigationEventArgs e)
        {
            _previewReady = true;

            ApplyTheme();

            if (_pendingBodyHtml != null)
            {
                string html = _pendingBodyHtml;
                _pendingBodyHtml = null;
                try { Preview.InvokeScript("setBody", new object[] { html }); } catch { }
            }
            else if (!string.IsNullOrEmpty(MarkdownText))
            {
                RenderPreview();
            }
        }

        // ================= 公共便捷方法 =================
        /// <summary>从文件加载 Markdown 并同步文件名。</summary>
        public void LoadFile(string path)
        {
            TryLoadFileName(path);
        }

        // ================= 模板加载 =================
        private static string BuildPageShell() => PageShellLazy.Value;

        private static string LoadPageShellFromResource()
        {
            try
            {
                Assembly asm = typeof(MarkdownViewer).Assembly;
                string asmName = asm.GetName().Name;

                // pack URI 必须带程序集名，控件放到类库时才能定位到正确资源
                var uri = new Uri(
                    $"pack://application:,,,/{asmName};component/Templates/PreviewShell.html",
                    UriKind.Absolute);

                StreamResourceInfo info = Application.GetResourceStream(uri);
                if (info?.Stream == null)
                    throw new FileNotFoundException("未找到资源：" + uri);

                using (var reader = new StreamReader(info.Stream, Encoding.UTF8,
                           detectEncodingFromByteOrderMarks: true))
                {
                    string html = reader.ReadToEnd();
                    if (string.IsNullOrWhiteSpace(html))
                        throw new InvalidDataException("模板文件内容为空。");
                    return html;
                }
            }
            catch (Exception ex)
            {
                // 设计器里不要因模板缺失崩溃
                if (DesignerProperties.GetIsInDesignMode(new DependencyObject()))
                {
                    System.Diagnostics.Debug.WriteLine("[MarkdownViewer] 模板加载失败：" + ex);
                    return BuildDesignTimeFallbackShell();
                }

                throw new InvalidOperationException(
                    "加载 Markdown 预览模板失败。请确认 Templates/PreviewShell.html 的生成操作为 Resource，" +
                    "且 pack URI 与程序集名一致。", ex);
            }
        }

        private static string BuildDesignTimeFallbackShell()
        {
            // 保底 HTML：仍需提供 setBody，避免设计时预览调用报错
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"/>" +
                   "<script>window.setBody=function(h){document.body.innerHTML=h;};</script>" +
                   "</head><body></body></html>";
        }
    }
}
