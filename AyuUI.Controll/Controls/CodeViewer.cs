using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace AyuUI.Controll.Controls
{
    [TemplatePart(Name = PART_TabControl, Type = typeof(TabControl))]
    [TemplatePart(Name = PART_CopyButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PART_TabControl, Type = typeof(TabControl))]
    [TemplatePart(Name = PART_CopyButton, Type = typeof(ButtonBase))]
    public class CodeViewer : HeaderedContentControl
    {
        private const string PART_TabControl = "PART_TabControl";
        private const string PART_CopyButton = "PART_CopyButton";

        private TabControl _tabControl;
        private ButtonBase _copyButton;
        private TabItem _sampleTabItem;

        static CodeViewer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CodeViewer),
                new FrameworkPropertyMetadata(typeof(CodeViewer)));
        }

        public CodeViewer()
        {
            // 每个实例持有独立的源码集；XAML 里 <CodeViewer.SourceCodes> 属性元素
            // 要求该集合在控件构造时就非 null，否则 XamlObjectWriter 会报
            // "Collection property ... is null"。
            SetValue(SourceCodesProperty, new ObservableCollection<SourceCodeItem>());
        }

        #region 依赖属性: TabPlacement (Top / Bottom / Left)

        public static readonly DependencyProperty TabPlacementProperty =
            DependencyProperty.Register(
                nameof(TabPlacement),
                typeof(CodeViewerTabPlacement),
                typeof(CodeViewer),
                new PropertyMetadata(CodeViewerTabPlacement.Top));

        /// <summary>
        /// Tab 页签停靠位置：Top（顶部右侧）、Bottom（底部）、Left（左侧边栏）
        /// </summary>
        public CodeViewerTabPlacement TabPlacement
        {
            get => (CodeViewerTabPlacement)GetValue(TabPlacementProperty);
            set => SetValue(TabPlacementProperty, value);
        }

        #endregion

        #region 附加属性: SourceCodes

        public static readonly DependencyProperty SourceCodesProperty =
            DependencyProperty.RegisterAttached(
                "SourceCodes",
                typeof(ObservableCollection<SourceCodeItem>),
                typeof(CodeViewer),
                new PropertyMetadata(null, OnSourceCodesChanged));

        public static ObservableCollection<SourceCodeItem> GetSourceCodes(DependencyObject obj)
        {
            var collection = (ObservableCollection<SourceCodeItem>)obj.GetValue(SourceCodesProperty);
            if (collection == null)
            {
                collection = new ObservableCollection<SourceCodeItem>();
                obj.SetValue(SourceCodesProperty, collection);
            }
            return collection;
        }

        public static void SetSourceCodes(DependencyObject obj, ObservableCollection<SourceCodeItem> value)
        {
            obj.SetValue(SourceCodesProperty, value);
        }

        private static void OnSourceCodesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CodeViewer viewer)
            {
                if (e.OldValue is ObservableCollection<SourceCodeItem> oldCol)
                    oldCol.CollectionChanged -= viewer.OnSourceCodesCollectionChanged;

                if (e.NewValue is ObservableCollection<SourceCodeItem> newCol)
                    newCol.CollectionChanged += viewer.OnSourceCodesCollectionChanged;

                viewer.RebuildTabs();
            }
        }

        #endregion

        #region 依赖属性: IsSampleSelected & IsCopied

        public static readonly DependencyProperty IsSampleSelectedProperty =
            DependencyProperty.Register(nameof(IsSampleSelected), typeof(bool), typeof(CodeViewer), new PropertyMetadata(true));

        public bool IsSampleSelected
        {
            get => (bool)GetValue(IsSampleSelectedProperty);
            private set => SetValue(IsSampleSelectedProperty, value);
        }

        public static readonly DependencyProperty IsCopiedProperty =
            DependencyProperty.Register(nameof(IsCopied), typeof(bool), typeof(CodeViewer), new PropertyMetadata(false));

        public bool IsCopied
        {
            get => (bool)GetValue(IsCopiedProperty);
            private set => SetValue(IsCopiedProperty, value);
        }

        #endregion

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_tabControl != null)
                _tabControl.SelectionChanged -= OnTabSelectionChanged;

            if (_copyButton != null)
                _copyButton.Click -= OnCopyButtonClick;

            _tabControl = GetTemplateChild(PART_TabControl) as TabControl;
            _copyButton = GetTemplateChild(PART_CopyButton) as ButtonBase;

            if (_tabControl != null)
            {
                _tabControl.SelectionChanged += OnTabSelectionChanged;
                RebuildTabs();
            }

            if (_copyButton != null)
            {
                _copyButton.Click += OnCopyButtonClick;
            }
        }

        private void OnSourceCodesCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            RebuildTabs();
        }

        private void RebuildTabs()
        {
            if (_tabControl == null) return;

            _tabControl.Items.Clear();

            // 1. 默认第一个 Tab 为 Sample（显示当前界面效果）
            _sampleTabItem = new TabItem
            {
                Header = "Sample",
                Content = new ContentPresenter
                {
                    Content = Content,
                    ContentTemplate = ContentTemplate
                }
            };
            _tabControl.Items.Add(_sampleTabItem);

            // 2. 动态添加通过 controls:CodeViewer.SourceCodes 扩展的源码 Tab
            var sourceCodes = GetSourceCodes(this);
            if (sourceCodes != null)
            {
                foreach (var item in sourceCodes)
                {
                    // FilePath 指向的文件可能晚于集合初始化才就绪（或 XAML 里只写了相对路径），
                    // 这里兜底再解析一次；仍失败则给出可见提示而非空白 Tab。
                    string code = item.Code;
                    if (string.IsNullOrEmpty(code) && !string.IsNullOrWhiteSpace(item.FilePath))
                    {
                        LocalFileResolver.TryRead(item.FilePath, out code);
                    }
                    if (string.IsNullOrEmpty(code))
                    {
                        code = "// 未能读取源文件：" + (item.FilePath ?? "(未指定 FilePath)") + "\r\n" +
                               "// 请确认该文件位于应用程序目录，或在 SourceCodeItem.Code 中直接提供内容。";
                    }

                    var codeEditor = new SyntaxCodeBox
                    {
                        CodeText = code,
                        Language = item.Language
                    };

                    var tab = new TabItem
                    {
                        Header = item.Header,
                        Tag = item,
                        Content = codeEditor
                    };
                    _tabControl.Items.Add(tab);
                }
            }

            _tabControl.SelectedIndex = 0;
            IsSampleSelected = true;
        }

        protected override void OnContentChanged(object oldContent, object newContent)
        {
            base.OnContentChanged(oldContent, newContent);
            if (_sampleTabItem != null && _sampleTabItem.Content is ContentPresenter presenter)
            {
                presenter.Content = newContent;
            }
        }

        private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_tabControl == null) return;
            IsSampleSelected = _tabControl.SelectedIndex == 0;
            IsCopied = false;
        }

        private async void OnCopyButtonClick(object sender, RoutedEventArgs e)
        {
            if (_tabControl?.SelectedItem is TabItem selectedTab && selectedTab.Tag is SourceCodeItem item)
            {
                if (!string.IsNullOrEmpty(item.Code))
                {
                    try
                    {
                        Clipboard.SetDataObject(item.Code, true);
                        IsCopied = true;
                        await Task.Delay(1500);
                        IsCopied = false;
                    }
                    catch
                    {
                        // 忽略剪贴板瞬时占用异常
                    }
                }
            }
        }
    }

    public class SyntaxCodeBox : Control
    {
        private RichTextBox _richTextBox;
        private ItemsControl _lineNumbersControl;

        static SyntaxCodeBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(SyntaxCodeBox),
                new FrameworkPropertyMetadata(typeof(SyntaxCodeBox)));
        }

        public static readonly DependencyProperty CodeTextProperty =
            DependencyProperty.Register(nameof(CodeText), typeof(string), typeof(SyntaxCodeBox),
                new PropertyMetadata(string.Empty, OnCodeChanged));

        public string CodeText
        {
            get => (string)GetValue(CodeTextProperty);
            set => SetValue(CodeTextProperty, value);
        }

        public static readonly DependencyProperty LanguageProperty =
            DependencyProperty.Register(nameof(Language), typeof(CodeLanguage), typeof(SyntaxCodeBox),
                new PropertyMetadata(CodeLanguage.Xaml, OnCodeChanged));

        public CodeLanguage Language
        {
            get => (CodeLanguage)GetValue(LanguageProperty);
            set => SetValue(LanguageProperty, value);
        }

        private static void OnCodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SyntaxCodeBox box)
            {
                box.RenderCode();
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _richTextBox = GetTemplateChild("PART_RichTextBox") as RichTextBox;
            _lineNumbersControl = GetTemplateChild("PART_LineNumbers") as ItemsControl;
            RenderCode();
        }

        private void RenderCode()
        {
            if (_richTextBox == null) return;

            var code = (CodeText ?? string.Empty).Replace("\r\n", "\n");
            var lines = code.Split('\n');

            if (_lineNumbersControl != null)
            {
                _lineNumbersControl.ItemsSource = Enumerable.Range(1, Math.Max(1, lines.Length)).ToList();
            }

            var doc = new FlowDocument
            {
                PageWidth = 2000, // 防止长代码自动折行导致与左侧行号错位
                FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
                FontSize = 13,
                LineHeight = 20
            };

            var paragraph = new Paragraph { Margin = new Thickness(0) };

            if (Language == CodeLanguage.Xaml)
                HighlightXaml(paragraph, code);
            else if (Language == CodeLanguage.CSharp)
                HighlightCSharp(paragraph, code);
            else
                paragraph.Inlines.Add(new Run(code) { Foreground = Brushes.Black });

            doc.Blocks.Add(paragraph);
            _richTextBox.Document = doc;
        }

        private static void HighlightXaml(Paragraph paragraph, string code)
        {
            // 匹配：注释 | 标签符号与标签名 | 属性名 | 双引号属性值
            string pattern = @"(<!--[\s\S]*?-->)|(<\/?[a-zA-Z0-9_:\.]+|\/?>)|(\s+[a-zA-Z0-9_:\.]+)(?=\s*=)|(""[^""]*"")";
            int lastIndex = 0;

            var tagBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A31515"));
            var attrBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF0000"));
            var valBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0000FF"));
            var commentBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#008000"));

            foreach (Match m in Regex.Matches(code, pattern))
            {
                if (m.Index > lastIndex)
                {
                    paragraph.Inlines.Add(new Run(code.Substring(lastIndex, m.Index - lastIndex)));
                }

                Brush brush = Brushes.Black;
                if (m.Groups[1].Success) brush = commentBrush;
                else if (m.Groups[2].Success) brush = tagBrush;
                else if (m.Groups[3].Success) brush = attrBrush;
                else if (m.Groups[4].Success) brush = valBrush;

                paragraph.Inlines.Add(new Run(m.Value) { Foreground = brush });
                lastIndex = m.Index + m.Length;
            }

            if (lastIndex < code.Length)
            {
                paragraph.Inlines.Add(new Run(code.Substring(lastIndex)));
            }
        }

        private static void HighlightCSharp(Paragraph paragraph, string code)
        {
            string pattern = @"(\/\/.*|\/\*[\s\S]*?\*\/)|(""[^""]*"")|\b(using|namespace|public|private|protected|internal|class|struct|interface|enum|void|int|string|bool|var|new|return|if|else|for|foreach|while|async|await|static|readonly|override|partial|get|set)\b";
            int lastIndex = 0;

            var keywordBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0000FF"));
            var stringBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A31515"));
            var commentBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#008000"));

            foreach (Match m in Regex.Matches(code, pattern))
            {
                if (m.Index > lastIndex)
                {
                    paragraph.Inlines.Add(new Run(code.Substring(lastIndex, m.Index - lastIndex)));
                }

                Brush brush = Brushes.Black;
                if (m.Groups[1].Success) brush = commentBrush;
                else if (m.Groups[2].Success) brush = stringBrush;
                else if (m.Groups[3].Success) brush = keywordBrush;

                paragraph.Inlines.Add(new Run(m.Value) { Foreground = brush });
                lastIndex = m.Index + m.Length;
            }

            if (lastIndex < code.Length)
            {
                paragraph.Inlines.Add(new Run(code.Substring(lastIndex)));
            }
        }
    }


    public class SourceCodeItem : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SourceCodeItem();

        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(nameof(Header), typeof(string), typeof(SourceCodeItem), new PropertyMetadata(string.Empty));

        public string Header
        {
            get => (string)GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        public static readonly DependencyProperty LanguageProperty =
            DependencyProperty.Register(nameof(Language), typeof(CodeLanguage), typeof(SourceCodeItem), new PropertyMetadata(CodeLanguage.Xaml));

        public CodeLanguage Language
        {
            get => (CodeLanguage)GetValue(LanguageProperty);
            set => SetValue(LanguageProperty, value);
        }

        public static readonly DependencyProperty CodeProperty =
            DependencyProperty.Register(nameof(Code), typeof(string), typeof(SourceCodeItem), new PropertyMetadata(string.Empty));

        public string Code
        {
            get => (string)GetValue(CodeProperty);
            set => SetValue(CodeProperty, value);
        }

        public static readonly DependencyProperty FilePathProperty =
            DependencyProperty.Register(nameof(FilePath), typeof(string), typeof(SourceCodeItem),
                new PropertyMetadata(string.Empty, OnFilePathChanged));

        public string FilePath
        {
            get => (string)GetValue(FilePathProperty);
            set => SetValue(FilePathProperty, value);
        }

        private static void OnFilePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SourceCodeItem item && e.NewValue is string path && !string.IsNullOrWhiteSpace(path))
            {
                // 相对路径需要按应用程序目录解析，不能直接用 File.Exists
                if (LocalFileResolver.TryRead(path, out string content))
                {
                    item.Code = content;
                }
            }
        }
    }
}
