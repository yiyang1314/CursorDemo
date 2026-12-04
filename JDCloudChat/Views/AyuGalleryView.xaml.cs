using AyuUI.Controll.IOC;
using AyuUI.Controll.Toasts;
using JDCloudChat.ViewModels;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace JDCloudChat.Views
{
    /// <summary>
    /// AyuUI 控件库演示页：左侧搜索 + Custom/Basic 分类 + 控件列表，
    /// 右侧 Sample / Xaml / CSharp 页签。
    /// </summary>
    public partial class AyuGalleryView : UserControl
    {
        private static string _galleryXamlSource;
        private readonly AyuGalleryViewModel _viewModel;

        public AyuGalleryView()
        {
            InitializeComponent();

            _viewModel = AyuContainer.Default.Resolve<AyuGalleryViewModel>();
            DataContext = _viewModel;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            UpdateSelectedContent();
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AyuGalleryViewModel.SelectedItem))
                UpdateSelectedContent();
        }

        /// <summary>
        /// 切换 Sample 模板，同时从模板源码中提取真实 XAML，并补全对应的后台代码用法。
        /// </summary>
        private void UpdateSelectedContent()
        {
            GalleryItem item = _viewModel.SelectedItem;
            if (SampleHost == null || item == null)
                return;

            string templateXaml = ExtractTemplateXaml(item.Id);
            if (!string.IsNullOrEmpty(templateXaml))
                item.XamlCode = templateXaml;

            string csharp = GalleryCSharpSnippets.Get(item.Id);
            if (!string.IsNullOrEmpty(csharp))
                item.CSharpCode = csharp;

            SampleHost.Content = _viewModel;
            SampleHost.ContentTemplate =
                TryFindResource("Sample_" + item.Id) as DataTemplate
                ?? TryFindResource("Sample_Fallback") as DataTemplate;
        }
        private void RadioButton_Checked(object sender, RoutedEventArgs e)
        {
            var radioButton = sender as RadioButton;
            if (radioButton != null)
            {
                if (Enum.TryParse(radioButton.Content.ToString(), out Dock position))
                    AyuToast.Show("位置：",radioButton.Content.ToString());
            }
        }
        /// <summary>
        /// 从 AyuGalleryView.xaml 源文件中提取指定 DataTemplate 的原始 XAML。
        /// 这样 Xaml 页签展示的始终是实际运行的模板，而不是另外维护的代码片段。
        /// </summary>
        private static string ExtractTemplateXaml(string id)
        {
            string source = LoadGalleryXamlSource();
            if (string.IsNullOrEmpty(source))
                return null;

            Match match = Regex.Match(
                source,
                "<DataTemplate\\s+x:Key=\"Sample_" + Regex.Escape(id) + "\"[^>]*>");
            if (!match.Success)
                return null;

            int start = match.Index;
            int depth = 0;
            int index = start;
            int end = -1;

            while (index < source.Length)
            {
                int open = source.IndexOf("<DataTemplate", index, StringComparison.Ordinal);
                int close = source.IndexOf("</DataTemplate>", index, StringComparison.Ordinal);
                if (close < 0)
                    break;

                if (open >= 0 && open < close)
                {
                    depth++;
                    index = open + 13;
                }
                else
                {
                    depth--;
                    index = close + 14;
                    if (depth == 0)
                    {
                        end = index;
                        break;
                    }
                }
            }

            if (end < 0)
                return null;

            string block = Dedent(source.Substring(start, end - start));

            // 单独展示 DataTemplate 时补上根节点命名空间
            int tagEnd = block.IndexOf('>');
            if (tagEnd > 0)
            {
                const string namespaces =
                    " xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"" +
                    " xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"" +
                    " xmlns:control=\"clr-namespace:AyuUI.Controll.Controls;assembly=AyuUI.Controll\"" +
                    " xmlns:icon=\"clr-namespace:AyuUI.Controll.Controls.PackIcon;assembly=AyuUI.Controll\"";
                block = block.Insert(tagEnd, namespaces);
            }

            return block;
        }

        private static string Dedent(string block)
        {
            string[] lines = block.Replace("\r\n", "\n").Split('\n');
            int minIndent = int.MaxValue;

            foreach (string line in lines)
            {
                if (line.Trim().Length == 0)
                    continue;

                int spaces = 0;
                while (spaces < line.Length && line[spaces] == ' ')
                    spaces++;

                if (spaces < minIndent)
                    minIndent = spaces;
            }

            if (minIndent == int.MaxValue || minIndent == 0)
                return string.Join(Environment.NewLine, lines).TrimEnd();

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length >= minIndent)
                    lines[i] = lines[i].Substring(minIndent);
            }

            return string.Join(Environment.NewLine, lines).TrimEnd();
        }

        private static string LoadGalleryXamlSource()
        {
            if (_galleryXamlSource != null)
                return _galleryXamlSource;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "Views", "AyuGalleryView.xaml"),
                Path.Combine(baseDir, "AyuGalleryView.xaml"),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "Views", "AyuGalleryView.xaml")),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Views", "AyuGalleryView.xaml"))
            };

            foreach (string path in candidates)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        _galleryXamlSource = File.ReadAllText(path);
                        return _galleryXamlSource;
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }

            _galleryXamlSource = string.Empty;
            return _galleryXamlSource;
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true // .NET Core / .NET 5+ 必须设为 true 才能用默认浏览器打开
            });
            e.Handled = true;
        }
    }
}
