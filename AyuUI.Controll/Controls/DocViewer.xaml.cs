using AyuUI.Controll.Controls.PackIcon;
using AyuUI.Controll.Dialogs;
using AyuUI.Controll.Helpers;
using AyuUI.Controll.Toasts;
using AyuUI.Controll.ViewModels;
using DocumentFormat.OpenXml.ExtendedProperties;
using Markdig;
using Markdig.Extensions.CustomContainers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AyuUI.Controll.Controls
{
    /// <summary>
    /// DocViewer.xaml 的交互逻辑
    /// </summary>
    public partial class DocViewer : UserControl
    {
        #region 依赖属性
        public static readonly DependencyProperty CodeThemeProperty =
            DependencyProperty.Register(
                nameof(CodeTheme),
                typeof(CodeThemeMode),
                typeof(DocViewer),
                new FrameworkPropertyMetadata(
                    CodeThemeMode.Dark,
                    FrameworkPropertyMetadataOptions.AffectsRender,
                    OnCodeThemeChanged));

        public static readonly DependencyProperty IsLeftMenuCollapsedProperty =
            DependencyProperty.Register(
                nameof(IsLeftMenuCollapsed),
                typeof(bool),
                typeof(DocViewer),
                new PropertyMetadata(false, OnLeftMenuLayoutChanged));

        public static readonly DependencyProperty LeftMenuWidthProperty =
            DependencyProperty.Register(
                nameof(LeftMenuWidth),
                typeof(double),
                typeof(DocViewer),
                new PropertyMetadata(260.0, OnLeftMenuLayoutChanged));

        public static readonly DependencyProperty ExpandAllLeftMenuProperty =
            DependencyProperty.Register(
                nameof(ExpandAllLeftMenu),
                typeof(bool),
                typeof(DocViewer),
                new PropertyMetadata(true, OnExpandAllLeftMenuChanged));

        public static readonly DependencyProperty FolderPathProperty =
            DependencyProperty.Register(
                nameof(FolderPath),
                typeof(string),
                typeof(DocViewer),
                new PropertyMetadata(null, OnFolderPathChanged));

        public static readonly DependencyProperty FilePathProperty =
            DependencyProperty.Register(
                nameof(FilePath),
                typeof(string),
                typeof(DocViewer),
                new PropertyMetadata(null, OnFilePathChanged));

        public static readonly DependencyProperty MarkdownTextProperty =
            DependencyProperty.Register(
                nameof(MarkdownText),
                typeof(string),
                typeof(DocViewer),
                new PropertyMetadata(null, OnMarkdownTextChanged));

        public static readonly DependencyProperty IsRightOutlineVisibleProperty =
            DependencyProperty.Register(
                nameof(IsRightOutlineVisible),
                typeof(bool),
                typeof(DocViewer),
                new PropertyMetadata(true, OnRightOutlineVisibilityChanged));
        #endregion

        private DocViewerViewModel _boundViewModel;
        private bool _isProgrammaticScrolling;
        private bool _isScrollSpyRunning;
        private bool _isSyncingFromDp;
        private CancellationTokenSource _jumpCts;

        public ObservableCollection<MdBlockItem> Blocks { get; } = new ObservableCollection<MdBlockItem>();
        public ObservableCollection<LeftNavItem> NavItems { get; } = new ObservableCollection<LeftNavItem>();

        public DocViewer()
        {
            InitializeComponent();
            SyncCodeThemeToSelector(CodeTheme);
            SyncLeftMenuLayout();
            SyncRightOutlineVisibility();
            DataContextChanged += OnDataContextChanged;
        }

        #region 依赖属性事件
        public CodeThemeMode CodeTheme
        {
            get => (CodeThemeMode)GetValue(CodeThemeProperty);
            set => SetValue(CodeThemeProperty, value);
        }

        public bool IsLeftMenuCollapsed
        {
            get => (bool)GetValue(IsLeftMenuCollapsedProperty);
            set => SetValue(IsLeftMenuCollapsedProperty, value);
        }

        public double LeftMenuWidth
        {
            get => (double)GetValue(LeftMenuWidthProperty);
            set => SetValue(LeftMenuWidthProperty, value);
        }

        public bool ExpandAllLeftMenu
        {
            get => (bool)GetValue(ExpandAllLeftMenuProperty);
            set => SetValue(ExpandAllLeftMenuProperty, value);
        }

        public string FolderPath
        {
            get => (string)GetValue(FolderPathProperty);
            set => SetValue(FolderPathProperty, value);
        }

        public string FilePath
        {
            get => (string)GetValue(FilePathProperty);
            set => SetValue(FilePathProperty, value);
        }

        public string MarkdownText
        {
            get => (string)GetValue(MarkdownTextProperty);
            set => SetValue(MarkdownTextProperty, value);
        }

        public bool IsRightOutlineVisible
        {
            get => (bool)GetValue(IsRightOutlineVisibleProperty);
            set => SetValue(IsRightOutlineVisibleProperty, value);
        }

        private static void OnCodeThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer && e.NewValue is CodeThemeMode mode)
            {
                viewer.SyncCodeThemeToSelector(mode);
            }
        }

        private void SyncCodeThemeToSelector(CodeThemeMode mode)
        {
            if (Resources["MdBlockTemplateSelector"] is MdBlockTemplateSelector selector)
            {
                selector.UpdateTheme(mode);
            }
        }

        private static void OnLeftMenuLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer)
            {
                viewer.SyncLeftMenuLayout();
            }
        }

        private static void OnExpandAllLeftMenuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer && viewer._boundViewModel != null && e.NewValue is bool expanded)
            {
                viewer._boundViewModel.SetAllNavExpanded(expanded);
            }
        }

        private static void OnFolderPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer && e.NewValue is string folder && !string.IsNullOrWhiteSpace(folder))
            {
                viewer.ApplyFolderPath(folder);
            }
        }

        private static void OnFilePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer && e.NewValue is string file && !string.IsNullOrWhiteSpace(file))
            {
                viewer.ApplyFilePath(file);
            }
        }

        private static void OnMarkdownTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer && e.NewValue is string text)
            {
                viewer.ApplyMarkdownText(text);
            }
        }

        private static void OnRightOutlineVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DocViewer viewer)
            {
                viewer.SyncRightOutlineVisibility();
            }
        }
        private void DocScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            var vm = _boundViewModel;
            if (vm == null || _isProgrammaticScrolling || _isScrollSpyRunning || vm.Anchors.Count == 0)
                return;

            _isScrollSpyRunning = true;
            try
            {
                double thresholdY = DocScrollViewer.VerticalOffset + 56;
                DocAnchorNode current = vm.Anchors[0];

                foreach (var anchor in vm.Anchors)
                {
                    var container = DocItemsControl.ItemContainerGenerator.ContainerFromIndex(anchor.TargetBlockIndex) as FrameworkElement;
                    double topY;

                    if (container != null && DocItemsControl.IsAncestorOf(container))
                    {
                        topY = container.TransformToAncestor(DocItemsControl).Transform(new Point(0, 0)).Y;
                    }
                    else
                    {
                        topY = vm.Blocks
                            .Take(anchor.TargetBlockIndex)
                            .Sum(b => b.EstimatedHeight > 0 ? b.EstimatedHeight : 48);
                    }

                    if (topY <= thresholdY)
                    {
                        current = anchor;
                    }
                    else
                    {
                        break;
                    }
                }

                vm.SetActiveAnchor(current);
            }
            finally
            {
                _isScrollSpyRunning = false;
            }
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_boundViewModel != null)
            {
                _boundViewModel.RequestJumpToBlockIndex -= OnRequestJumpToBlockIndex;
            }

            _boundViewModel = e.NewValue as DocViewerViewModel;

            if (_boundViewModel != null)
            {
                _boundViewModel.RequestJumpToBlockIndex += OnRequestJumpToBlockIndex;
                _boundViewModel.SetAllNavExpanded(ExpandAllLeftMenu);

                if (!string.IsNullOrWhiteSpace(FolderPath))
                {
                    ApplyFolderPath(FolderPath);
                }
                else if (!string.IsNullOrWhiteSpace(FilePath))
                {
                    ApplyFilePath(FilePath);
                }
                else if (MarkdownText != null)
                {
                    ApplyMarkdownText(MarkdownText);
                }
            }
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typed) return typed;
                var found = FindVisualChild<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        private void ApplyFolderPath(string folderPath)
        {
            if (_boundViewModel == null || _isSyncingFromDp) return;
            folderPath = ResolveRelativePath(folderPath);
            if (!Directory.Exists(folderPath)) return;

            _isSyncingFromDp = true;
            try
            {
                _boundViewModel.ImportFromFolder(folderPath);
            }
            finally
            {
                _isSyncingFromDp = false;
            }
        }

        private void ApplyFilePath(string filePath)
        {
            if (_boundViewModel == null || _isSyncingFromDp) return;
            filePath = ResolveRelativePath(filePath);
            if (!File.Exists(filePath)) return;

            _isSyncingFromDp = true;
            try
            {
                _boundViewModel.ImportFromFile(filePath);
            }
            finally
            {
                _isSyncingFromDp = false;
            }
        }

        /// <summary>
        /// 相对路径优先按程序所在目录解析，避免因进程工作目录不同（如从 VS、快捷方式启动）导致找不到文件。
        /// </summary>
        private static string ResolveRelativePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || System.IO.Path.IsPathRooted(path))
                return path;

            string relative = path.Replace('/', System.IO.Path.DirectorySeparatorChar);
            if (relative.StartsWith("." + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal))
                relative = relative.Substring(2);

            string fromBaseDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relative));
            if (File.Exists(fromBaseDir) || Directory.Exists(fromBaseDir))
                return fromBaseDir;

            return System.IO.Path.GetFullPath(System.IO.Path.Combine(Directory.GetCurrentDirectory(), relative));
        }

        private void ApplyMarkdownText(string markdownText)
        {
            if (_boundViewModel == null || _isSyncingFromDp) return;

            _isSyncingFromDp = true;
            try
            {
                _boundViewModel.ImportFromText(markdownText);
            }
            finally
            {
                _isSyncingFromDp = false;
            }
        }
        #endregion

        private void SyncLeftMenuLayout()
        {
            if (LeftMenuColumn == null || LeftMenuBorder == null) return;

            if (IsLeftMenuCollapsed)
            {
                LeftMenuColumn.Width = new GridLength(0);
                LeftMenuBorder.Visibility = Visibility.Collapsed;
            }
            else
            {
                double w = LeftMenuWidth > 80 ? LeftMenuWidth : 260.0;
                LeftMenuColumn.Width = new GridLength(w);
                LeftMenuBorder.Visibility = Visibility.Visible;
            }
        }

        private void SyncRightOutlineVisibility()
        {
            if (RightOutlineColumn == null || RightOutlineBorder == null) return;

            if (IsRightOutlineVisible)
            {
                RightOutlineColumn.Width = new GridLength(220);
                RightOutlineBorder.Visibility = Visibility.Visible;
            }
            else
            {
                RightOutlineColumn.Width = new GridLength(0);
                RightOutlineBorder.Visibility = Visibility.Collapsed;
            }
        }

        private async void OnRequestJumpToBlockIndex(int blockIndex)
        {
            await JumpToBlockIndexAsync(blockIndex);
        }

        public async Task JumpToBlockIndexAsync(int blockIndex)
        {
            var vm = _boundViewModel;
            if (vm == null || blockIndex < 0 || blockIndex >= vm.Blocks.Count) return;

            _jumpCts?.Cancel();
            _jumpCts = new CancellationTokenSource();
            var token = _jumpCts.Token;

            _isProgrammaticScrolling = true;
            try
            {
                var panel = FindVisualChild<PublicVirtualizingStackPanel>(DocItemsControl);
                panel?.BringIndexIntoViewPublic(blockIndex);

                await Dispatcher.Yield(DispatcherPriority.Background);
                if (token.IsCancellationRequested) return;

                var container = DocItemsControl.ItemContainerGenerator.ContainerFromIndex(blockIndex) as FrameworkElement;
                double targetY;

                if (container != null && DocItemsControl.IsAncestorOf(container))
                {
                    Point pos = container.TransformToAncestor(DocItemsControl).Transform(new Point(0, 0));
                    targetY = pos.Y;
                }
                else
                {
                    targetY = vm.Blocks
                        .Take(blockIndex)
                        .Sum(b => b.EstimatedHeight > 0 ? b.EstimatedHeight : 48);
                }

                DocScrollViewer.AnimateScrollToVerticalOffset(Math.Max(0, targetY - 16), 280);

                var matchedAnchor = vm.Anchors.FirstOrDefault(a => a.TargetBlockIndex == blockIndex);
                if (matchedAnchor != null)
                {
                    vm.SetActiveAnchor(matchedAnchor);
                }

                await Task.Delay(300, token);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    _isProgrammaticScrolling = false;
                }
            }
        }

        private async void Export_Click(object sender, RoutedEventArgs e)
        {
            var blocks = DocItemsControl.ItemsSource.Cast<MdBlockItem>();
            string defaultName = blocks.FirstOrDefault()?.Title ?? "Document";
            var dialog = new SaveFileDialog
            {
                Title = "导出文档",
                Filter = "Word 文档 (*.docx)|*.docx|PDF 文档 (*.pdf)|*.pdf|网页文件 (*.html)|*.html|md(*.md)|*.md",
                DefaultExt = ".pdf",
                FileName = defaultName,
                AddExtension = true,        // 自动补全扩展名
                OverwritePrompt = true,     // 覆盖前提示
                CheckPathExists = true,
                RestoreDirectory = true
            };
            if (dialog.ShowDialog() != true)
            {
                return; // 用户点了取消
            }
            string path = dialog.FileName;
            var format = System.IO.Path.GetExtension(path) switch
            {
                ".html" => ExportFormat.Html,
                ".docx" => ExportFormat.Docx,
                ".pdf" => ExportFormat.Pdf,
                ".md" => ExportFormat.MD,
                _ => ExportFormat.Pdf
            };
            bool ok = false;
            string docTitle = _boundViewModel?.NavItems.FirstOrDefault()?.Title ?? defaultName;
            // 6. 调用对应导出方法
            try
            {
                switch (format)
                {
                    case ExportFormat.Html:
                        DocExportHelper.ExportHtml(blocks, path, docTitle, CodeTheme);
                        ok = true;
                        break;

                    case ExportFormat.Docx:
                        DocExportHelper.ExportDocx(blocks, path, docTitle, CodeTheme);
                        ok = true;
                        break;

                    case ExportFormat.Pdf:
                        ok = await DocExportHelper.ExportPdfAsync(blocks, path, docTitle, CodeTheme);
                        break;
                    default:
                        ok = await DocExportHelper.ExportMarkdownAsync(blocks, path, docTitle, CodeTheme);
                        break;
                }
                if (!ok)
                {
                    AyuMessageBox.Error("PDF 导出失败。", "文件导出");
                    return;
                }
                
                // 可选：询问是否在资源管理器中定位该文件
                if (AyuMessageBox.Confirm("导出成功：\n" + path + "\n是否打开文件所在文件夹？", "文件导出"))
                {
                    System.Diagnostics.Process.Start(
                        "explorer.exe", $"/select,\"{path}\"");
                }
            }
            catch (Exception ex)
            {
                AyuMessageBox.Show("导出失败：" + ex.Message, "错误");
            }
        }
    }
    #region control

    public class PublicVirtualizingStackPanel : VirtualizingStackPanel
    {
        public void BringIndexIntoViewPublic(int index)
        {
            BringIndexIntoView(index);
        }
    }
    public enum CodeThemeMode
    {
        Dark,
        Light
    }

    public sealed class CodeThemePalette
    {
        public Brush BgCard { get; set; }
        public Brush BgHeader { get; set; }
        public Brush BorderColor { get; set; }
        public Brush HeaderFg { get; set; }
        public Brush LineNumFg { get; set; }
        public Brush DefaultCodeFg { get; set; }
        public Brush CommentFg { get; set; }
        public Brush KeywordFg { get; set; }
        public Brush StringFg { get; set; }
        public Brush NumberFg { get; set; }
        public Brush KeyFg { get; set; }
        public Brush CopyButtonBg { get; set; }
        public Brush CopyButtonFg { get; set; }


        public Brush QueteBG { get; set; }
        public Brush QueteBorder { get; set; }
        public Brush QueteFg { get; set; }

        public static CodeThemePalette Dark { get; } = CreateDark();
        public static CodeThemePalette Light { get; } = CreateLight();

        private static Brush FreezeBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static CodeThemePalette CreateDark() => new CodeThemePalette
        {
            QueteBG = FreezeBrush(243, 245, 247),
            QueteBorder = FreezeBrush(66, 185, 131),
            QueteFg = FreezeBrush(121, 134, 145),
            BgCard = FreezeBrush(0x28, 0x2C, 0x34),
            BgHeader = FreezeBrush(0x1E, 0x29, 0x3B),
            BorderColor = FreezeBrush(0x3B, 0x42, 0x52),
            HeaderFg = FreezeBrush(0x94, 0xA3, 0xB8),
            LineNumFg = FreezeBrush(0x67, 0x6A, 0x70),
            DefaultCodeFg = FreezeBrush(0xFF, 0xFF, 0xDE),
            CommentFg = FreezeBrush(0x99, 0x99, 0x99),
            KeywordFg = FreezeBrush(0x7D, 0xD3, 0xFC),
            StringFg = FreezeBrush(0x86, 0xEF, 0xAC),
            NumberFg = FreezeBrush(0xFB, 0xBF, 0x24),
            KeyFg = FreezeBrush(0xC0, 0x84, 0xFC),
            CopyButtonBg = FreezeBrush(0x33, 0x41, 0x55),
            CopyButtonFg = FreezeBrush(0xE2, 0xE8, 0xF0)
        };

        private static CodeThemePalette CreateLight() => new CodeThemePalette
        {
            QueteBG = FreezeBrush(221, 245, 237),
            QueteBorder = FreezeBrush(43, 163, 222),
            QueteFg = FreezeBrush(121, 134, 145),
            BgCard = FreezeBrush(0xF8, 0xFA, 0xFC),
            BgHeader = FreezeBrush(0xF1, 0xF5, 0xF9),
            BorderColor = FreezeBrush(0xE2, 0xE8, 0xF0),
            HeaderFg = FreezeBrush(0x47, 0x55, 0x69),
            LineNumFg = FreezeBrush(0x94, 0xA3, 0xB8),
            DefaultCodeFg = FreezeBrush(0x0F, 0x17, 0x2A),
            CommentFg = FreezeBrush(0x6A, 0x73, 0x7D),
            KeywordFg = FreezeBrush(0x03, 0x69, 0xA1),
            StringFg = FreezeBrush(0x15, 0x80, 0x3D),
            NumberFg = FreezeBrush(0xB4, 0x53, 0x09),
            KeyFg = FreezeBrush(0x6D, 0x28, 0xD9),
            CopyButtonBg = FreezeBrush(0xE2, 0xE8, 0xF0),
            CopyButtonFg = FreezeBrush(0x1E, 0x29, 0x3B)
        };

        public static CodeThemePalette FromMode(CodeThemeMode mode) =>
            mode == CodeThemeMode.Light ? Light : Dark;
    }

    public class MdBlockTemplateSelector : DataTemplateSelector
    {
        private static readonly Brush HeadingDividerBrush = Freeze(0xE5, 0xE7, 0xEB);
        private static readonly Brush HeadingFgBrush = Freeze(0x11, 0x18, 0x27);
        private static readonly Brush TipBgBrush = Freeze(0xF0, 0xFD, 0xF4);
        private static readonly Brush TipBorderBrush = Freeze(0x86, 0xEF, 0xAC);
        private static readonly Brush TipFgBrush = Freeze(0x14, 0x53, 0x2D);
        private static readonly Brush TipTitleBrush = Freeze(0x16, 0x65, 0x34);
        private static readonly Brush QuoteBgBrush = Freeze(0xF9, 0xFA, 0xFB);
        private static readonly Brush QuoteBorderBrush = Freeze(0x00, 0xFF, 0x00);
        private static readonly Brush QuoteFgBrush = Freeze(0x4B, 0x55, 0x63);

        private readonly DataTemplate _sharedBlockTemplate;
        private readonly Dictionary<ContentControl, (MdBlockItem Block, CodeThemeMode Theme)> _hostMap = new();

        public MdBlockTemplateSelector()
        {
            _sharedBlockTemplate = CreateBlockTemplate();
        }

        public CodeThemeMode CodeTheme { get; set; } = CodeThemeMode.Dark;

        public event Action<CodeThemeMode> ThemeChanged;

        public void UpdateTheme(CodeThemeMode mode)
        {
            if (CodeTheme == mode) return;
            CodeTheme = mode;
            RefreshAllHosts(mode);
            ThemeChanged?.Invoke(mode);
        }

        private void RefreshAllHosts(CodeThemeMode mode)
        {
            var hosts = new List<ContentControl>(_hostMap.Keys);
            foreach (var host in hosts)
            {
                if (!host.IsLoaded) continue;
                if (host.DataContext is MdBlockItem block)
                {
                    if (block.Kind == MdBlockKind.CodeBlock)
                    {
                        block.CachedVisual = null;
                    }
                    AttachVisual(host, block, mode, forceRebuild: block.Kind == MdBlockKind.CodeBlock);
                }
            }
        }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is MdBlockItem)
            {
                return _sharedBlockTemplate;
            }

            return base.SelectTemplate(item, container);
        }

        private DataTemplate CreateBlockTemplate()
        {
            var template = new DataTemplate(typeof(MdBlockItem));
            var hostFactory = new FrameworkElementFactory(typeof(ContentControl));
            hostFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            hostFactory.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch);
            hostFactory.SetBinding(FrameworkElement.TagProperty, new Binding());

            hostFactory.AddHandler(FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) =>
            {
                if (sender is ContentControl host && host.DataContext is MdBlockItem block)
                {
                    AttachVisual(host, block, CodeTheme, forceRebuild: false);
                }
            }));

            hostFactory.AddHandler(FrameworkElement.UnloadedEvent, new RoutedEventHandler((sender, _) =>
            {
                if (sender is ContentControl host)
                {
                    _hostMap.Remove(host);
                }
            }));

            template.VisualTree = hostFactory;
            return template;
        }

        private void AttachVisual(ContentControl host, MdBlockItem block, CodeThemeMode theme, bool forceRebuild)
        {
            bool needBuild = forceRebuild
                || block.CachedVisual == null
                || (block.Kind == MdBlockKind.CodeBlock &&
                    (!_hostMap.TryGetValue(host, out var prev) || prev.Theme != theme));

            FrameworkElement visual;
            if (needBuild)
            {
                visual = BuildVisual(block, theme);
                block.CachedVisual = visual;
            }
            else
            {
                visual = block.CachedVisual;
            }

            if (visual == null)
            {
                host.Content = null;
                _hostMap[host] = (block, theme);
                return;
            }

            if (visual.Parent is ContentControl oldParent && !ReferenceEquals(oldParent, host))
            {
                oldParent.Content = null;
            }

            if (!ReferenceEquals(host.Content, visual))
            {
                host.Content = visual;
            }

            _hostMap[host] = (block, theme);
        }

        private static FrameworkElement BuildVisual(MdBlockItem block, CodeThemeMode theme)
        {
            switch (block.Kind)
            {
                case MdBlockKind.Heading:
                    double fontSize = block.HeadingLevel == 1 ? 30 :
                                      block.HeadingLevel == 2 ? 22 :
                                      block.HeadingLevel == 3 ? 18 : 16;
                    double topMargin = block.HeadingLevel == 1 ? 8 : 22;

                    var titleTb = new TextBlock
                    {
                        Text = block.Title,
                        FontSize = fontSize,
                        FontWeight = FontWeights.Bold,
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = HeadingFgBrush
                    };

                    if (block.HeadingLevel <= 2)
                    {
                        return new Border
                        {
                            Margin = new Thickness(0, topMargin, 0, 10),
                            Padding = new Thickness(0, 0, 0, 8),
                            BorderBrush = HeadingDividerBrush,
                            BorderThickness = new Thickness(0, 0, 0, 1),
                            Child = titleTb
                        };
                    }

                    titleTb.Margin = new Thickness(0, topMargin, 0, 8);
                    return titleTb;

                case MdBlockKind.CodeBlock:
                    return BuildCodeBlockVisual(block, CodeThemePalette.FromMode(theme));

                case MdBlockKind.TipCallout:
                    var stack = new StackPanel();
                    stack.Children.Add(new TextBlock
                    {
                        Text = $"💡 {block.Title}",
                        FontSize = 14.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = TipTitleBrush,
                        Margin = new Thickness(0, 0, 0, 6)
                    });
                    stack.Children.Add(new TextBlock
                    {
                        Text = block.Content,
                        FontSize = 14,
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = TipFgBrush
                    });

                    return new Border
                    {
                        Margin = new Thickness(0, 8, 0, 12),
                        Padding = new Thickness(16, 12, 16, 12),
                        Background = TipBgBrush,
                        BorderBrush = TipBorderBrush,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Child = stack
                    };

                case MdBlockKind.QuoteBlock:
                    return BuildQuoteBlockVisual(block, CodeThemePalette.FromMode(theme));

                default:
                    var paraTb = MarkdigInlineHelper.CreateTextBlock(block.InlineContainer, block.BaseDirectory);
                    paraTb.Margin = new Thickness(0, 4, 0, 10);
                    return paraTb;
            }
        }

        private static FrameworkElement BuildQuoteBlockVisual(MdBlockItem block, CodeThemePalette palette)
        {
            var stack = new StackPanel();
            var lines = block.QuoteLines;

            if (lines == null || lines.Count == 0)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = block.Content ?? string.Empty,
                    FontSize = 14.5,
                    LineHeight = 24,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = QuoteFgBrush
                });
            }
            else
            {
                foreach (var line in lines)
                {
                    TextBlock textBlock;
                    if (line.Inline != null)
                    {
                        textBlock = MarkdigInlineHelper.CreateTextBlock(
                            line.Inline,
                            block.BaseDirectory,
                            fontSize: 14.5,
                            lineHeight: 24,
                            defaultWeight: line.IsHeading ? FontWeights.SemiBold : null,
                            defaultForeground: QuoteFgBrush);
                    }
                    else
                    {
                        textBlock = new TextBlock
                        {
                            Text = line.Text ?? string.Empty,
                            FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New"),
                            FontSize = 13.5,
                            LineHeight = 24,
                            TextWrapping = TextWrapping.Wrap,
                            Foreground = QuoteFgBrush,
                            FontWeight = line.IsHeading ? FontWeights.SemiBold : FontWeights.Normal
                        };
                    }

                    if (!string.IsNullOrEmpty(line.Marker))
                    {
                        var existing = textBlock.Inlines.ToList();
                        textBlock.Inlines.Clear();
                        textBlock.Inlines.Add(new System.Windows.Documents.Run(line.Marker + " "));
                        foreach (var inline in existing)
                        {
                            textBlock.Inlines.Add(inline);
                        }
                    }

                    textBlock.Margin = new Thickness(line.Level * 16, 0, 0, 4);
                    stack.Children.Add(textBlock);
                }
            }

            return new Border
            {
                Margin = new Thickness(0, 6, 0, 12),
                Padding = new Thickness(14, 10, 14, 6),
                CornerRadius = new CornerRadius(5, 1, 5, 1),
                Background = palette.QueteBG,
                BorderBrush = palette.QueteBorder,
                BorderThickness = new Thickness(5, 0, 0, 0),
                Child = stack
            };
        }

        private static FrameworkElement BuildCodeBlockVisual(MdBlockItem block, CodeThemePalette palette)
        {
            string normalizedLang = NormalizeLanguage(block.Language);
            string rawCode = (block.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
            string[] lines = rawCode.Split('\n');
            int lineDigits = Math.Max(2, lines.Length.ToString().Length);
            double gutterWidth = lineDigits * 10 + 18;

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerBorder = new Border
            {
                Background = palette.BgHeader,
                Padding = new Thickness(14, 7, 10, 7),
                BorderBrush = palette.BorderColor,
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            var headerDock = new DockPanel { LastChildFill = false };
            var langLabel = new TextBlock
            {
                Text = string.IsNullOrEmpty(normalizedLang) ? "text" : normalizedLang,
                FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.HeaderFg,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(langLabel, Dock.Left);

            var copyBtn = new Button
            {
                Content = new AyuIcon() { Kind= AyuIconKind .Copy,Height=18,Width=20},
                FontSize = 11.5,
                Padding = new Thickness(8, 2, 8, 2),
                Background = palette.CopyButtonBg,
                Foreground = palette.CopyButtonFg,
                BorderBrush = palette.BorderColor,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
           

            copyBtn.Click += (_, _) =>
            {
                try
                {
                    copyBtn.Foreground = Freeze(153, 153, 153);
                    Clipboard.SetText(rawCode);
                    AyuToast.Info("code is already copy!", "Code Tip");
                  //  copyBtn.Content = "已复制";
                }
                catch { }
            };
            DockPanel.SetDock(copyBtn, Dock.Right);

            headerDock.Children.Add(langLabel);
            headerDock.Children.Add(copyBtn);
            headerBorder.Child = headerDock;
            Grid.SetRow(headerBorder, 0);
            rootGrid.Children.Add(headerBorder);

            var bodyPanel = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
            var fontFamily = new FontFamily("Consolas, Cascadia Code, Courier New");

            for (int i = 0; i < lines.Length; i++)
            {
                string lineText = lines[i];

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gutterWidth) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var lineNoBorder = new Border
                {
                    BorderBrush = palette.BorderColor,
                    BorderThickness = new Thickness(0, 0, 1, 0),
                    Padding = new Thickness(0, 1, 10, 1),
                    Child = new TextBlock
                    {
                        Text = (i + 1).ToString(),
                        FontFamily = fontFamily,
                        FontSize = 13,
                        Foreground = palette.LineNumFg,
                        TextAlignment = TextAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top
                    }
                };
                Grid.SetColumn(lineNoBorder, 0);

                var codeTb = new TextBlock
                {
                    FontFamily = fontFamily,
                    FontSize = 13,
                    LineHeight = 20,
                    TextWrapping = TextWrapping.Wrap,
                    Padding = new Thickness(14, 1, 14, 1),
                    VerticalAlignment = VerticalAlignment.Top
                };
                AppendHighlightedLine(codeTb.Inlines, lineText, normalizedLang, palette);
                Grid.SetColumn(codeTb, 1);

                rowGrid.Children.Add(lineNoBorder);
                rowGrid.Children.Add(codeTb);
                bodyPanel.Children.Add(rowGrid);
            }

            Grid.SetRow(bodyPanel, 1);
            rootGrid.Children.Add(bodyPanel);

            return new Border
            {
                Margin = new Thickness(0, 8, 0, 14),
                Background = palette.BgCard,
                BorderBrush = palette.BorderColor,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Child = rootGrid
            };
        }

        private static Brush Freeze(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static string NormalizeLanguage(string rawLang)
        {
            if (string.IsNullOrWhiteSpace(rawLang)) return string.Empty;
            string token = rawLang.Trim().Split(new[] { ' ', ':', '{' }, StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();
            return token switch
            {
                "yml" or "yaml" => "yaml",
                "cs" or "c#" or "csharp" => "csharp",
                "sh" or "shell" or "zsh" or "bash" => "bash",
                "js" or "javascript" => "javascript",
                "ts" or "typescript" => "typescript",
                "py" or "python" => "python",
                _ => token
            };
        }

        private static void AppendHighlightedLine(InlineCollection inlines, string line, string lang, CodeThemePalette palette)
        {
            if (string.IsNullOrEmpty(line))
            {
                inlines.Add(new Run(" ") { Foreground = palette.DefaultCodeFg });
                return;
            }

            string trimmed = line.TrimStart();
            if ((lang == "yaml" || lang == "bash" || lang == "python" || lang == "dockerfile") && trimmed.StartsWith("#"))
            {
                inlines.Add(new Run(line) { Foreground = palette.CommentFg });
                return;
            }
            if (lang == "sql" && trimmed.StartsWith("--"))
            {
                inlines.Add(new Run(line) { Foreground = palette.CommentFg });
                return;
            }

            if (lang == "yaml")
            {
                var yamlMatch = Regex.Match(line, @"^(\s*)([A-Za-z0-9_.-]+)(\s*:\s*)(.*)$");
                if (yamlMatch.Success)
                {
                    if (yamlMatch.Groups[1].Length > 0)
                        inlines.Add(new Run(yamlMatch.Groups[1].Value) { Foreground = palette.DefaultCodeFg });
                    inlines.Add(new Run(yamlMatch.Groups[2].Value) { Foreground = palette.KeyFg });
                    inlines.Add(new Run(yamlMatch.Groups[3].Value) { Foreground = palette.DefaultCodeFg });
                    AppendInlineTokens(inlines, yamlMatch.Groups[4].Value, allowHashComment: true, keywords: null, palette);
                    return;
                }
            }

            HashSet<string> keywords = GetKeywords(lang);
            bool allowHashComment = lang == "yaml" || lang == "bash" || lang == "python" || lang == "dockerfile";
            AppendInlineTokens(inlines, line, allowHashComment, keywords, palette);
        }

        private static void AppendInlineTokens(
            InlineCollection inlines,
            string text,
            bool allowHashComment,
            HashSet<string> keywords,
            CodeThemePalette palette)
        {
            if (string.IsNullOrEmpty(text)) return;

            string pattern = allowHashComment
                ? @"(#.*$|""[^""]*""|'[^']*'|\b\d+(?:\.\d+)?\b|\b[A-Za-z_][A-Za-z0-9_-]*\b)"
                : @"(//.*$|""[^""]*""|'[^']*'|\b\d+(?:\.\d+)?\b|\b[A-Za-z_][A-Za-z0-9_-]*\b)";

            int lastIndex = 0;
            foreach (Match m in Regex.Matches(text, pattern))
            {
                if (m.Index > lastIndex)
                {
                    inlines.Add(new Run(text.Substring(lastIndex, m.Index - lastIndex)) { Foreground = palette.DefaultCodeFg });
                }

                string val = m.Value;
                if (val.StartsWith("#") || val.StartsWith("//"))
                {
                    inlines.Add(new Run(val) { Foreground = palette.CommentFg });
                }
                else if (val.StartsWith("\"") || val.StartsWith("'"))
                {
                    inlines.Add(new Run(val) { Foreground = palette.StringFg });
                }
                else if (char.IsDigit(val[0]))
                {
                    inlines.Add(new Run(val) { Foreground = palette.NumberFg });
                }
                else if (keywords != null && keywords.Contains(val))
                {
                    inlines.Add(new Run(val) { Foreground = palette.KeywordFg, FontWeight = FontWeights.SemiBold });
                }
                else
                {
                    inlines.Add(new Run(val) { Foreground = palette.DefaultCodeFg });
                }

                lastIndex = m.Index + m.Length;
            }

            if (lastIndex < text.Length)
            {
                inlines.Add(new Run(text.Substring(lastIndex)) { Foreground = palette.DefaultCodeFg });
            }
        }

        private static HashSet<string> GetKeywords(string lang)
        {
            return lang switch
            {
                "csharp" => new HashSet<string>(StringComparer.Ordinal)
                {
                    "using", "namespace", "class", "public", "private", "protected", "internal",
                    "static", "async", "await", "return", "var", "new", "if", "else", "for",
                    "foreach", "in", "switch", "case", "try", "catch", "finally", "true", "false", "null"
                },
                "bash" => new HashSet<string>(StringComparer.Ordinal)
                {
                    "if", "then", "else", "fi", "for", "do", "done", "export", "echo", "sudo"
                },
                "sql" => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "select", "from", "where", "insert", "into", "values", "update", "set", "delete",
                    "create", "table", "and", "or", "join", "on", "order", "by"
                },
                "python" => new HashSet<string>(StringComparer.Ordinal)
                {
                    "def", "class", "import", "from", "return", "if", "elif", "else", "for", "in",
                    "True", "False", "None", "try", "except", "with", "as"
                },
                _ => null
            };
        }
    }
    #endregion

    #region Model
    public enum MdBlockKind
    {
        Heading,
        Paragraph,
        CodeBlock,
        TipCallout,
        QuoteBlock
    }

    public class MdBlockItem
    {
        public int Index { get; set; }
        public MdBlockKind Kind { get; set; }
        public int HeadingLevel { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string Language { get; set; }
        public ContainerInline InlineContainer { get; set; }
        public List<MdQuoteLine> QuoteLines { get; set; }
        public string BaseDirectory { get; set; }
        public FrameworkElement CachedVisual { get; set; }
        public double EstimatedHeight { get; set; } = 48;
    }

    /// <summary>
    /// 引用块（&gt; 语法）中的单行内容，支持段落、列表项与嵌套引用的层级。
    /// </summary>
    public sealed class MdQuoteLine
    {
        public ContainerInline Inline { get; set; }
        public string Text { get; set; }
        public int Level { get; set; }
        public int QuoteDepth { get; set; }
        public string Marker { get; set; }
        public bool IsHeading { get; set; }
    }

    public class DocAnchorNode : ViewModelBase
    {
        private bool _isActive;

        public string Title { get; set; }
        public int Level { get; set; }
        public int TargetBlockIndex { get; set; }

        public Thickness IndentMargin => new Thickness((Level - 1) * 12, 4, 0, 4);

        public bool IsActive
        {
            get => _isActive;
            set => SetProperty(ref _isActive, value);
        }
    }

    public class LeftNavItem : ViewModelBase
    {
        private bool _isExpanded = true;
        private bool _isSelected;
        private Visibility _visibility = Visibility.Visible;

        /// <summary>
        /// 菜单层级深度（1 为顶层分组，2 为二级项，3 为最深三级项）
        /// </summary>
        public int Depth { get; set; } = 1;

        public string Title { get; set; }
        public string FilePath { get; set; }
        public string MarkdownText { get; set; }
        public string BaseDirectory { get; set; }
        public int? TargetBlockIndex { get; set; }
        public bool IsFolder { get; set; }

        public ObservableCollection<LeftNavItem> Children { get; set; } = new ObservableCollection<LeftNavItem>();

        public bool HasChildren => Children != null && Children.Count > 0;

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public Visibility Visibility
        {
            get => _visibility;
            set => SetProperty(ref _visibility, value);
        }
    }

    public enum DocImportKind
    {
        Folder,
        File,
        Text
    }

    public sealed class DocImportSource
    {
        public DocImportKind Kind { get; private set; }
        public string FolderPath { get; private set; }
        public string FilePath { get; private set; }
        public string MarkdownText { get; private set; }
        public string BaseDirectory { get; private set; }
        public string DisplayTitle { get; private set; }

        private DocImportSource() { }

        public static DocImportSource FromFolder(string folderPath)
        {
            return new DocImportSource
            {
                Kind = DocImportKind.Folder,
                FolderPath = folderPath,
                BaseDirectory = folderPath,
                DisplayTitle = System.IO.Path.GetFileName(folderPath?.TrimEnd('\\', '/')) ?? folderPath
            };
        }

        public static DocImportSource FromFile(string filePath)
        {
            return new DocImportSource
            {
                Kind = DocImportKind.File,
                FilePath = filePath,
                BaseDirectory = System.IO.Path.GetDirectoryName(filePath),
                DisplayTitle = System.IO.Path.GetFileNameWithoutExtension(filePath)
            };
        }

        public static DocImportSource FromText(string markdownText, string baseDirectory = null, string title = "文本内容")
        {
            return new DocImportSource
            {
                Kind = DocImportKind.Text,
                MarkdownText = markdownText ?? string.Empty,
                BaseDirectory = baseDirectory,
                DisplayTitle = title
            };
        }
    }
    #endregion
}
