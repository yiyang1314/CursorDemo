using AyuUI.Controll.Controls;
using Markdig;
using Markdig.Extensions.CustomContainers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AyuUI.Controll.Helpers
{
    public static class MarkdigInlineHelper
    {
        public static TextBlock CreateTextBlock( ContainerInline containerInline, string baseDirectory = null, double fontSize = 15,
                 double lineHeight = 26, FontWeight? defaultWeight = null, Brush defaultForeground = null) {
            var textBlock = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                LineHeight = lineHeight,
                FontSize = fontSize,
                FontWeight = defaultWeight ?? FontWeights.Normal,
                Foreground = defaultForeground ?? new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37))
            };

            if (containerInline != null)
            {
                AppendInlines(
                    textBlock.Inlines,
                    containerInline,
                    baseDirectory,
                    isBold: defaultWeight == FontWeights.Bold,
                    isItalic: false,
                    isStrikethrough: false);
            }

            return textBlock;
        }

        private static void AppendInlines( InlineCollection targetInlines, ContainerInline container, string baseDirectory, bool isBold, bool isItalic, bool isStrikethrough)
        {
            foreach (Markdig.Syntax.Inlines.Inline inline in container)
            {
                switch (inline)
                {
                    case LiteralInline literal:
                        var run = new Run(literal.Content.ToString())
                        {
                            FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                            FontStyle = isItalic ? FontStyles.Italic : FontStyles.Normal
                        };
                        if (isStrikethrough)
                        {
                            run.TextDecorations = TextDecorations.Strikethrough;
                        }
                        targetInlines.Add(run);
                        break;

                    case EmphasisInline emphasis:
                        bool nextBold = isBold;
                        bool nextItalic = isItalic;
                        bool nextStrike = isStrikethrough;

                        if (emphasis.DelimiterChar == '~' && emphasis.DelimiterCount == 2)
                        {
                            nextStrike = true;
                        }
                        else if (emphasis.DelimiterCount >= 2)
                        {
                            nextBold = true;
                        }
                        else if (emphasis.DelimiterCount == 1)
                        {
                            nextItalic = true;
                        }

                        AppendInlines(targetInlines, emphasis, baseDirectory, nextBold, nextItalic, nextStrike);
                        break;

                    case CodeInline code:
                        var codeBorder = new Border
                        {
                            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF6)),
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)),
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(4),
                            Padding = new Thickness(5, 1, 5, 1),
                            Margin = new Thickness(2, 0, 2, 0),
                            Child = new TextBlock
                            {
                                Text = code.Content,
                                FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New"),
                                FontSize = 13.5,
                                Foreground = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26))
                            }
                        };

                        targetInlines.Add(new InlineUIContainer(codeBorder)
                        {
                            BaselineAlignment = BaselineAlignment.Center
                        });
                        break;

                    case LineBreakInline lineBreak:
                        targetInlines.Add(lineBreak.IsHard ? new LineBreak() : new Run(" "));
                        break;

                    case LinkInline link when !link.IsImage:
                        var hyperlink = new Hyperlink
                        {
                            Foreground = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)),
                            TextDecorations = TextDecorations.Underline
                        };

                        if (!string.IsNullOrWhiteSpace(link.Url) &&
                            Uri.TryCreate(link.Url, UriKind.RelativeOrAbsolute, out var uri))
                        {
                            hyperlink.NavigateUri = uri;
                            hyperlink.RequestNavigate += (s, e) =>
                            {
                                try
                                {
                                    if (e.Uri.IsAbsoluteUri &&
                                        (e.Uri.Scheme == Uri.UriSchemeHttp || e.Uri.Scheme == Uri.UriSchemeHttps))
                                    {
                                        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
                                    }
                                }
                                catch { }
                                e.Handled = true;
                            };
                        }

                        AppendInlines(hyperlink.Inlines, link, baseDirectory, isBold, isItalic, isStrikethrough);
                        targetInlines.Add(hyperlink);
                        break;

                    case LinkInline imageLink when imageLink.IsImage:
                        var imageElement = CreateImageElement(imageLink.Url, baseDirectory);
                        if (imageElement != null)
                        {
                            targetInlines.Add(new InlineUIContainer(imageElement)
                            {
                                BaselineAlignment = BaselineAlignment.Bottom
                            });
                        }
                        else
                        {
                            string alt = ExtractPlainText(imageLink);
                            targetInlines.Add(new Run($"[图片: {alt}]")
                            {
                                Foreground = Brushes.Gray,
                                FontStyle = FontStyles.Italic
                            });
                        }
                        break;

                    case ContainerInline nested:
                        AppendInlines(targetInlines, nested, baseDirectory, isBold, isItalic, isStrikethrough);
                        break;
                }
            }
        }

        private static FrameworkElement CreateImageElement(string url, string baseDirectory)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;

                if (Uri.TryCreate(url, UriKind.Absolute, out var absUri) &&
                    (absUri.Scheme == Uri.UriSchemeHttp ||
                     absUri.Scheme == Uri.UriSchemeHttps ||
                     absUri.Scheme == Uri.UriSchemeFile))
                {
                    bitmap.UriSource = absUri;
                }
                else if (!string.IsNullOrWhiteSpace(baseDirectory))
                {
                    string fullPath = Path.GetFullPath(Path.Combine(baseDirectory, url));
                    if (!File.Exists(fullPath)) return null;
                    bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                }
                else
                {
                    return null;
                }

                bitmap.EndInit();
                bitmap.Freeze();

                return new Border
                {
                    Margin = new Thickness(0, 8, 0, 8),
                    CornerRadius = new CornerRadius(6),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)),
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true,
                    Child = new Image
                    {
                        Source = bitmap,
                        MaxWidth = 720,
                        Stretch = Stretch.Uniform
                    }
                };
            }
            catch
            {
                return null;
            }
        }

        public static string ExtractPlainText(ContainerInline container)
        {
            if (container == null) return string.Empty;
            var sb = new StringBuilder();
            foreach (var item in container)
            {
                if (item is LiteralInline lit) sb.Append(lit.Content);
                else if (item is CodeInline code) sb.Append(code.Content);
                else if (item is ContainerInline sub) sb.Append(ExtractPlainText(sub));
            }
            return sb.ToString();
        }
    }
}