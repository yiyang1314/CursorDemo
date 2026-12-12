using AyuUI.Controll.Commands;
using AyuUI.Controll.Controls;
using AyuUI.Controll.Helpers;
using AyuUI.Controll.ViewModels;
using Markdig;
using Markdig.Extensions.CustomContainers;
using Markdig.Syntax;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AyuUI.Controll.ViewModels
{

    public class DocViewerViewModel : ViewModelBase
    {
        private bool _isLeftMenuCollapsed;
        private bool _expandAllLeftMenu = true;
        private bool _isRightOutlineVisible = true;
        private string _currentFolderPath;
        private string _currentFilePath;
        private string _currentMarkdownText;
        public bool IsLeftMenuCollapsed
        {
            get => _isLeftMenuCollapsed;
            set => SetProperty(ref _isLeftMenuCollapsed, value);
        }

        public bool ExpandAllLeftMenu
        {
            get => _expandAllLeftMenu;
            set
            {
                if (SetProperty(ref _expandAllLeftMenu, value))
                {
                    SetAllNavExpanded(value);
                }
            }
        }

        public bool IsRightOutlineVisible
        {
            get => _isRightOutlineVisible;
            set => SetProperty(ref _isRightOutlineVisible, value);
        }

        public string CurrentFolderPath
        {
            get => _currentFolderPath;
            set => SetProperty(ref _currentFolderPath, value);
        }

        public string CurrentFilePath
        {
            get => _currentFilePath;
            set => SetProperty(ref _currentFilePath, value);
        }

        public string CurrentMarkdownText
        {
            get => _currentMarkdownText;
            set => SetProperty(ref _currentMarkdownText, value);
        }

        public const int MaxNavDepth = 3;

        private string _filterKeyword = string.Empty;
        private LeftNavItem _selectedNavItem;
        private string _currentSourceLabel = "未导入文档";

        public ObservableCollection<LeftNavItem> NavItems { get; } = new ObservableCollection<LeftNavItem>();
        public ObservableCollection<MdBlockItem> Blocks { get; } = new ObservableCollection<MdBlockItem>();
        public ObservableCollection<DocAnchorNode> Anchors { get; } = new ObservableCollection<DocAnchorNode>();

        public RelayCommand<DocAnchorNode> JumpToAnchorCommand { get; }
        public RelayCommand<LeftNavItem> SelectNavCommand { get; }
        public RelayCommand<LeftNavItem> ToggleNavExpandCommand { get; }
        public RelayCommand ImportFolderCommand { get; set; }
        public RelayCommand ImportFileCommand { get; set; }
        public RelayCommand ImportSampleTextCommand { get; set; }

        public RelayCommand ToggleLeftMenuCollapseCommand { get; }
        public RelayCommand ToggleExpandAllCommand { get; }
        public RelayCommand ToggleRightOutlineCommand { get; }

        public event Action<int> RequestJumpToBlockIndex;

        public DocViewerViewModel()
        {
            JumpToAnchorCommand = new RelayCommand<DocAnchorNode>(anchor =>
            {
                if (anchor != null)
                {
                    RequestJumpToBlockIndex?.Invoke(anchor.TargetBlockIndex);
                }
            });

            SelectNavCommand = new RelayCommand<LeftNavItem>(item =>
            {
                if (item != null)
                {
                    SelectedNavItem = item;
                }
            });

            ToggleNavExpandCommand = new RelayCommand<LeftNavItem>(item =>
            {
                if (item != null && item.HasChildren)
                {
                    item.IsExpanded = !item.IsExpanded;
                }
            });
            ImportFolderCommand = new RelayCommand(ExecuteImportFolder);
            ImportFileCommand = new RelayCommand(ExecuteImportFile);
            ImportSampleTextCommand = new RelayCommand(ExecuteImportSampleText);
            ToggleLeftMenuCollapseCommand = new RelayCommand(() => IsLeftMenuCollapsed = !IsLeftMenuCollapsed);
            ToggleExpandAllCommand = new RelayCommand(() => ExpandAllLeftMenu = !ExpandAllLeftMenu);
            ToggleRightOutlineCommand = new RelayCommand(() => IsRightOutlineVisible = !IsRightOutlineVisible);

            ExecuteImportSampleText();
        }


        private void ExecuteImportFolder()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择包含 Markdown (.md) 文件的文件夹",
                Filter = "文件夹|*.this_extension_does_not_exist", // 关键
                CheckFileExists = false,
                CheckPathExists = true,
                FileName = "选择文件夹" // 让用户知道这不是选文件
            };

            if (dialog.ShowDialog() == true )
            {
                CurrentFilePath = null;
                CurrentMarkdownText = null;
                CurrentFolderPath = System.IO.Path.GetDirectoryName(dialog.FileName);
            }
        }

        private void ExecuteImportFile()
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择 Markdown 文件",
                Filter = "Markdown 文件 (*.md)|*.md|所有文件 (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true && File.Exists(dialog.FileName))
            {
                CurrentFolderPath = null;
                CurrentMarkdownText = null;
                CurrentFilePath = dialog.FileName;
            }
        }

        private void ExecuteImportSampleText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# 快速安装与端口配置指南");
            sb.AppendLine();
            sb.AppendLine("支持通过 `FolderPath`、`FilePath`、`MarkdownText` 依赖属性导入文档，渲染支持 **加粗**、*斜体*、~~删除线~~ 以及 [官方文档](https://learn.microsoft.com)。");
            sb.AppendLine();
            sb.AppendLine("## 一、环境与端口准备");
            sb.AppendLine();
            sb.AppendLine("部署前请确认防火墙与安全组已放行对应端口（如 `8888`、`80`、`443`）。");
            sb.AppendLine();
            sb.AppendLine("### 1. 端口检查命令");
            sb.AppendLine();
            sb.AppendLine("```bash");
            sb.AppendLine("ss -tulpn | grep 8888");
            sb.AppendLine("firewall-cmd --zone=public --add-port=8888/tcp --permanent");
            sb.AppendLine("firewall-cmd --reload");
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("::: tip 提示");
            sb.AppendLine("可通过顶部“显示/隐藏右侧大纲”切换右侧 On this page 栏的可见性。");
            sb.AppendLine(":::");

            for (int i = 1; i <= 15; i++)
            {
                sb.AppendLine();
                sb.AppendLine($"## 章节 {i}：常见问题排查");
                sb.AppendLine();
                sb.AppendLine($"第 {i} 节说明：点击左侧或右侧目录项可平滑滚动定位到对应章节。");
            }

            CurrentFolderPath = null;
            CurrentFilePath = null;
            CurrentMarkdownText = sb.ToString();
        }
    

        public string CurrentSourceLabel
        {
            get => _currentSourceLabel;
            private set => SetProperty(ref _currentSourceLabel, value);
        }

        public string FilterKeyword
        {
            get => _filterKeyword;
            set
            {
                if (SetProperty(ref _filterKeyword, value))
                {
                    ApplyNavFilter();
                }
            }
        }

        public LeftNavItem SelectedNavItem
        {
            get => _selectedNavItem;
            set
            {
                if (SetProperty(ref _selectedNavItem, value) && value != null)
                {
                    MarkSelectedRecursive(NavItems, value);
                    HandleNavItemSelected(value);
                }
            }
        }

        public void SetAllNavExpanded(bool expanded)
        {
            foreach (var item in NavItems)
            {
                SetExpandedRecursive(item, expanded);
            }
        }

        private static void SetExpandedRecursive(LeftNavItem item, bool expanded)
        {
            if (item == null) return;
            item.IsExpanded = expanded;
            foreach (var child in item.Children)
            {
                SetExpandedRecursive(child, expanded);
            }
        }

        private static void MarkSelectedRecursive(IEnumerable<LeftNavItem> items, LeftNavItem target)
        {
            foreach (var item in items)
            {
                item.IsSelected = ReferenceEquals(item, target);
                if (item.Children.Count > 0)
                {
                    MarkSelectedRecursive(item.Children, target);
                }
            }
        }

        public void ImportFromFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return;

            NavItems.Clear();
            CurrentSourceLabel = $"文件夹：{folderPath}";

            var rootNodes = BuildFolderTree(folderPath, currentDepth: 1);
            foreach (var node in rootNodes)
            {
                NavItems.Add(node);
            }

            ApplyNavFilter();

            var firstDoc = FindFirstDocumentItem(NavItems);
            if (firstDoc != null)
            {
                SelectedNavItem = firstDoc;
                LoadMarkdownFromFile(firstDoc.FilePath);
            }
            else
            {
                Blocks.Clear();
                Anchors.Clear();
            }
        }

        public void ImportFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            string fullPath = Path.GetFullPath(filePath);
            string mdText = File.ReadAllText(fullPath);
            string baseDir = Path.GetDirectoryName(fullPath);
            string docTitle = ExtractDocumentTitle(mdText, Path.GetFileNameWithoutExtension(fullPath));

            NavItems.Clear();
            CurrentSourceLabel = $"文件：{Path.GetFileName(fullPath)}";

            LoadMarkdown(mdText, baseDir);

            var rootItem = new LeftNavItem
            {
                Depth = 1,
                Title = docTitle,
                FilePath = fullPath,
                MarkdownText = mdText,
                BaseDirectory = baseDir,
                IsExpanded = true
            };

            foreach (var h2 in Anchors.Where(a => a.Level == 2))
            {
                var level2Item = new LeftNavItem
                {
                    Depth = 2,
                    Title = h2.Title,
                    FilePath = fullPath,
                    BaseDirectory = baseDir,
                    TargetBlockIndex = h2.TargetBlockIndex,
                    IsExpanded = false
                };

                var h3List = Anchors
                    .SkipWhile(a => a != h2)
                    .Skip(1)
                    .TakeWhile(a => a.Level != 2)
                    .Where(a => a.Level == 3);

                foreach (var h3 in h3List)
                {
                    level2Item.Children.Add(new LeftNavItem
                    {
                        Depth = 3,
                        Title = h3.Title,
                        FilePath = fullPath,
                        BaseDirectory = baseDir,
                        TargetBlockIndex = h3.TargetBlockIndex
                    });
                }

                rootItem.Children.Add(level2Item);
            }

            NavItems.Add(rootItem);
            SelectedNavItem = rootItem;
        }

        public void ImportFromText(string markdownText, string baseDirectory = null, string title = "文本内容")
        {
            string safeText = markdownText ?? string.Empty;
            string docTitle = ExtractDocumentTitle(safeText, title);

            NavItems.Clear();
            CurrentSourceLabel = $"文本：{docTitle}";

            LoadMarkdown(safeText, baseDirectory);

            var rootItem = new LeftNavItem
            {
                Depth = 1,
                Title = docTitle,
                MarkdownText = safeText,
                BaseDirectory = baseDirectory,
                IsExpanded = true
            };

            foreach (var h2 in Anchors.Where(a => a.Level == 2))
            {
                var level2Item = new LeftNavItem
                {
                    Depth = 2,
                    Title = h2.Title,
                    BaseDirectory = baseDirectory,
                    TargetBlockIndex = h2.TargetBlockIndex,
                    IsExpanded = false
                };

                var h3After = Anchors
                    .SkipWhile(a => a != h2)
                    .Skip(1)
                    .TakeWhile(a => a.Level != 2)
                    .Where(a => a.Level == 3);

                foreach (var h3 in h3After)
                {
                    level2Item.Children.Add(new LeftNavItem
                    {
                        Depth = 3,
                        Title = h3.Title,
                        BaseDirectory = baseDirectory,
                        TargetBlockIndex = h3.TargetBlockIndex
                    });
                }

                rootItem.Children.Add(level2Item);
            }

            NavItems.Add(rootItem);
            SelectedNavItem = rootItem;
        }

        private void LoadMarkdownFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            string fullPath = Path.GetFullPath(filePath);
            string mdText = File.ReadAllText(fullPath);
            string baseDir = Path.GetDirectoryName(fullPath);
            CurrentSourceLabel = $"文件：{Path.GetFileName(fullPath)}";
            LoadMarkdown(mdText, baseDir);
        }

        public void LoadMarkdown(string markdownText, string baseDirectory = null)
        {
            Blocks.Clear();
            Anchors.Clear();

            var pipeline = new MarkdownPipelineBuilder()
                .UseAdvancedExtensions()
                .Build();

            MarkdownDocument doc = Markdown.Parse(markdownText ?? string.Empty, pipeline);

            int index = 0;
            foreach (var block in doc)
            {
                switch (block)
                {
                    case HeadingBlock heading:
                        string title = MarkdigInlineHelper.ExtractPlainText(heading.Inline);
                        Blocks.Add(new MdBlockItem
                        {
                            Index = index,
                            Kind = MdBlockKind.Heading,
                            HeadingLevel = heading.Level,
                            Title = title,
                            InlineContainer = heading.Inline,
                            BaseDirectory = baseDirectory,
                            EstimatedHeight = heading.Level == 1 ? 56 : 44
                        });

                        if (heading.Level <= 3)
                        {
                            Anchors.Add(new DocAnchorNode
                            {
                                Title = title,
                                Level = heading.Level,
                                TargetBlockIndex = index
                            });
                        }
                        index++;
                        break;

                    case ParagraphBlock para:
                        Blocks.Add(new MdBlockItem
                        {
                            Index = index++,
                            Kind = MdBlockKind.Paragraph,
                            InlineContainer = para.Inline,
                            BaseDirectory = baseDirectory,
                            EstimatedHeight = 52
                        });
                        break;

                    case FencedCodeBlock code:
                        Blocks.Add(new MdBlockItem
                        {
                            Index = index++,
                            Kind = MdBlockKind.CodeBlock,
                            Language = code.Info,
                            Content = code.Lines.ToString().TrimEnd('\r', '\n'),
                            EstimatedHeight = 110
                        });
                        break;

                    case CustomContainer container:
                        string tipBody = string.Empty;
                        if (container.FirstOrDefault() is ParagraphBlock innerPara)
                        {
                            tipBody = MarkdigInlineHelper.ExtractPlainText(innerPara.Inline);
                        }
                        Blocks.Add(new MdBlockItem
                        {
                            Index = index++,
                            Kind = MdBlockKind.TipCallout,
                            Title = string.IsNullOrWhiteSpace(container.Info) ? "提示" : container.Info,
                            Content = tipBody,
                            EstimatedHeight = 84
                        });
                        break;

                    case QuoteBlock quote:
                        var quoteLines = new List<MdQuoteLine>();
                        CollectQuoteLines(quote, 0, 0, quoteLines);
                        Blocks.Add(new MdBlockItem
                        {
                            Index = index++,
                            Kind = MdBlockKind.QuoteBlock,
                            QuoteLines = quoteLines,
                            Content = string.Join(Environment.NewLine, quoteLines.Select(l => l.Text ?? MarkdigInlineHelper.ExtractPlainText(l.Inline))),
                            BaseDirectory = baseDirectory,
                            EstimatedHeight = 16 + quoteLines.Count * 26
                        });
                        break;
                }
            }

            if (Anchors.Count > 0)
            {
                SetActiveAnchor(Anchors[0]);
            }
        }

        private static void CollectQuoteLines(ContainerBlock container, int level, int quoteDepth, List<MdQuoteLine> lines)
        {
            foreach (var child in container)
            {
                switch (child)
                {
                    case ParagraphBlock para:
                        lines.Add(new MdQuoteLine { Inline = para.Inline, Level = level, QuoteDepth = quoteDepth });
                        break;

                    case HeadingBlock heading:
                        lines.Add(new MdQuoteLine { Inline = heading.Inline, Level = level, QuoteDepth = quoteDepth, IsHeading = true });
                        break;

                    case ListBlock list:
                        CollectQuoteList(list, level + 1, quoteDepth, lines);
                        break;

                    case QuoteBlock nested:
                        CollectQuoteLines(nested, level + 1, quoteDepth + 1, lines);
                        break;

                    case LeafBlock leaf when leaf.Lines.Count > 0:
                        lines.Add(new MdQuoteLine { Text = leaf.Lines.ToString().TrimEnd('\r', '\n'), Level = level, QuoteDepth = quoteDepth });
                        break;
                }
            }
        }

        private static void CollectQuoteList(ListBlock list, int level, int quoteDepth, List<MdQuoteLine> lines)
        {
            int orderedIndex = 1;
            foreach (var item in list)
            {
                if (!(item is ListItemBlock listItem)) continue;

                string marker = list.IsOrdered ? $"{orderedIndex}." : "•";
                bool markerUsed = false;

                foreach (var child in listItem)
                {
                    if (child is ParagraphBlock para)
                    {
                        lines.Add(new MdQuoteLine
                        {
                            Inline = para.Inline,
                            Level = level,
                            QuoteDepth = quoteDepth,
                            Marker = markerUsed ? null : marker
                        });
                        markerUsed = true;
                    }
                    else if (child is ListBlock nestedList)
                    {
                        CollectQuoteList(nestedList, level + 1, quoteDepth, lines);
                    }
                    else if (child is QuoteBlock nestedQuote)
                    {
                        CollectQuoteLines(nestedQuote, level, quoteDepth + 1, lines);
                    }
                }

                orderedIndex++;
            }
        }

        public void SetActiveAnchor(DocAnchorNode active)
        {
            foreach (var anchor in Anchors)
            {
                anchor.IsActive = ReferenceEquals(anchor, active);
            }
        }

        private void HandleNavItemSelected(LeftNavItem navItem)
        {
            if (!string.IsNullOrEmpty(navItem.FilePath) && File.Exists(navItem.FilePath))
            {
                LoadMarkdownFromFile(navItem.FilePath);
                if (navItem.TargetBlockIndex.HasValue)
                {
                    RequestJumpToBlockIndex?.Invoke(navItem.TargetBlockIndex.Value);
                }
            }
            else if (!string.IsNullOrEmpty(navItem.MarkdownText))
            {
                CurrentSourceLabel = $"文本：{navItem.Title}";
                LoadMarkdown(navItem.MarkdownText, navItem.BaseDirectory);
                if (navItem.TargetBlockIndex.HasValue)
                {
                    RequestJumpToBlockIndex?.Invoke(navItem.TargetBlockIndex.Value);
                }
            }
            else if (navItem.TargetBlockIndex.HasValue)
            {
                RequestJumpToBlockIndex?.Invoke(navItem.TargetBlockIndex.Value);
            }
        }

        private List<LeftNavItem> BuildFolderTree(string currentDir, int currentDepth)
        {
            var result = new List<LeftNavItem>();
            if (currentDepth > MaxNavDepth) return result;

            if (currentDepth < MaxNavDepth)
            {
                var subDirs = Directory.GetDirectories(currentDir)
                    .Where(d => !Path.GetFileName(d).StartsWith("."))
                    .OrderBy(d => d, StringComparer.OrdinalIgnoreCase);

                foreach (var dir in subDirs)
                {
                    var children = BuildFolderTree(dir, currentDepth + 1);
                    if (children.Count > 0)
                    {
                        result.Add(new LeftNavItem
                        {
                            Depth = currentDepth,
                            Title = Path.GetFileName(dir),
                            BaseDirectory = dir,
                            IsFolder = true,
                            IsExpanded = currentDepth == 1,
                            Children = new ObservableCollection<LeftNavItem>(children)
                        });
                    }
                }
            }

            var mdFiles = Directory.GetFiles(currentDir, "*.md")
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

            foreach (var file in mdFiles)
            {
                string fallbackName = Path.GetFileNameWithoutExtension(file);
                string content = File.ReadAllText(file);
                string docTitle = ExtractDocumentTitle(content, fallbackName);

                var fileItem = new LeftNavItem
                {
                    Depth = currentDepth,
                    Title = docTitle,
                    FilePath = file,
                    BaseDirectory = Path.GetDirectoryName(file),
                    IsFolder = false,
                    IsExpanded = false
                };

                if (currentDepth < MaxNavDepth)
                {
                    var headings = ExtractHeadingsOnly(content);
                    foreach (var h in headings.Where(x => x.Level == 2))
                    {
                        var childHeading = new LeftNavItem
                        {
                            Depth = currentDepth + 1,
                            Title = h.Title,
                            FilePath = file,
                            BaseDirectory = Path.GetDirectoryName(file),
                            TargetBlockIndex = h.TargetBlockIndex,
                            IsExpanded = false
                        };

                        if (currentDepth + 1 < MaxNavDepth)
                        {
                            var level3Headings = headings
                                .SkipWhile(x => x != h)
                                .Skip(1)
                                .TakeWhile(x => x.Level != 2)
                                .Where(x => x.Level == 3);

                            foreach (var h3 in level3Headings)
                            {
                                childHeading.Children.Add(new LeftNavItem
                                {
                                    Depth = currentDepth + 2,
                                    Title = h3.Title,
                                    FilePath = file,
                                    BaseDirectory = Path.GetDirectoryName(file),
                                    TargetBlockIndex = h3.TargetBlockIndex
                                });
                            }
                        }

                        fileItem.Children.Add(childHeading);
                    }
                }

                result.Add(fileItem);
            }

            return result;
        }

        private static LeftNavItem FindFirstDocumentItem(IEnumerable<LeftNavItem> items)
        {
            foreach (var item in items)
            {
                if (!item.IsFolder && !string.IsNullOrEmpty(item.FilePath))
                    return item;

                var found = FindFirstDocumentItem(item.Children);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static string ExtractDocumentTitle(string markdownText, string fallbackTitle)
        {
            if (string.IsNullOrWhiteSpace(markdownText)) return fallbackTitle;

            var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
            var doc = Markdown.Parse(markdownText, pipeline);
            var firstHeading = doc.Descendants<HeadingBlock>().FirstOrDefault();
            if (firstHeading != null)
            {
                string headingText = MarkdigInlineHelper.ExtractPlainText(firstHeading.Inline).Trim();
                if (!string.IsNullOrEmpty(headingText))
                    return headingText;
            }

            return fallbackTitle;
        }

        private static List<DocAnchorNode> ExtractHeadingsOnly(string markdownText)
        {
            var list = new List<DocAnchorNode>();
            if (string.IsNullOrWhiteSpace(markdownText)) return list;

            var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
            var doc = Markdown.Parse(markdownText, pipeline);

            int idx = 0;
            foreach (var block in doc)
            {
                if (block is HeadingBlock h)
                {
                    if (h.Level >= 2 && h.Level <= 3)
                    {
                        list.Add(new DocAnchorNode
                        {
                            Title = MarkdigInlineHelper.ExtractPlainText(h.Inline).Trim(),
                            Level = h.Level,
                            TargetBlockIndex = idx
                        });
                    }
                    idx++;
                }
                else if (block is ParagraphBlock || block is FencedCodeBlock || block is CustomContainer)
                {
                    idx++;
                }
            }

            return list;
        }

        private void ApplyNavFilter()
        {
            string keyword = _filterKeyword?.Trim() ?? string.Empty;
            foreach (var item in NavItems)
            {
                FilterRecursive(item, keyword);
            }
        }

        private bool FilterRecursive(LeftNavItem item, string keyword)
        {
            bool anyChildVisible = false;
            foreach (var child in item.Children)
            {
                if (FilterRecursive(child, keyword))
                {
                    anyChildVisible = true;
                }
            }

            bool selfMatched = string.IsNullOrEmpty(keyword) ||
                               (!string.IsNullOrEmpty(item.Title) &&
                                item.Title.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);

            bool visible = selfMatched || anyChildVisible;
            item.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

            if (!string.IsNullOrEmpty(keyword) && anyChildVisible)
            {
                item.IsExpanded = true;
            }

            return visible;
        }
    }
}

