
using AyuUI.Controll.Controls;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;
using WpColor = DocumentFormat.OpenXml.Wordprocessing.Color;
using WpRun = DocumentFormat.OpenXml.Wordprocessing.Run;
using WpText = DocumentFormat.OpenXml.Wordprocessing.Text;

namespace AyuUI.Controll.Helpers
{
    public enum ExportFormat
    {
        Html,
        Docx,
        Pdf,
        MD
    }
    public static class DocExportHelper
     {
            /// <summary>
            /// ==================== 1. 导出 HTML（自包含样式 + 行号 + 高亮） ====================
            /// </summary>
            /// <param name="blocks"></param>
            /// <param name="title"></param>
            /// <param name="theme"></param>
            /// <returns></returns>
            public static string BuildHtml(IEnumerable<MdBlockItem> blocks,string title,CodeThemeMode theme = CodeThemeMode.Light)
            {
                var palette = CodeThemePalette.FromMode(theme);
                bool isDark = theme == CodeThemeMode.Dark;

                string pageBg = isDark ? "#0F172A" : "#FFFFFF";
                string pageFg = isDark ? "#E2E8F0" : "#1F2937";
                string headingFg = isDark ? "#F8FAFC" : "#111827";
                string divider = isDark ? "#334155" : "#E5E7EB";
                string tipBg = isDark ? "#052E16" : "#F0FDF4";
                string tipBorder = isDark ? "#166534" : "#86EFAC";
                string tipFg = isDark ? "#DCFCE7" : "#14532D";
                string quoteBg = isDark ? "#1E293B" : "#F9FAFB";
                string quoteBorder = isDark ? "#475569" : "#D1D5DB";
                string quoteFg = isDark ? "#CBD5E1" : "#4B5563";

                string cardBg = BrushToHex(palette.BgCard);
                string headerBg = BrushToHex(palette.BgHeader);
                string borderHex = BrushToHex(palette.BorderColor);
                string headerFg = BrushToHex(palette.HeaderFg);
                string lineNumFg = BrushToHex(palette.LineNumFg);
                string defaultCodeFg = BrushToHex(palette.DefaultCodeFg);
                string commentFg = BrushToHex(palette.CommentFg);
                string keywordFg = BrushToHex(palette.KeywordFg);
                string stringFg = BrushToHex(palette.StringFg);
                string numberFg = BrushToHex(palette.NumberFg);
                string keyFg = BrushToHex(palette.KeyFg);

                var sb = new StringBuilder();
                sb.AppendLine("<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"/>");
                sb.AppendLine($"<title>{WebUtility.HtmlEncode(title ?? "Document")}</title>");
                sb.AppendLine("<style>");
                sb.AppendLine("* { box-sizing: border-box; }");
                sb.AppendLine($"body {{ margin: 0; padding: 32px 20px; background: {pageBg}; color: {pageFg}; font-family: \"Segoe UI\", \"Microsoft YaHei\", sans-serif; line-height: 1.7; }}");
                sb.AppendLine(".doc-wrap { max-width: 860px; margin: 0 auto; }");
                sb.AppendLine($"h1, h2, h3, h4 {{ color: {headingFg}; margin: 24px 0 12px; font-weight: 700; }}");
                sb.AppendLine($"h1 {{ font-size: 30px; padding-bottom: 8px; border-bottom: 1px solid {divider}; }}");
                sb.AppendLine($"h2 {{ font-size: 22px; padding-bottom: 6px; border-bottom: 1px solid {divider}; }}");
                sb.AppendLine("h3 { font-size: 18px; }");
                sb.AppendLine("p { margin: 8px 0 12px; font-size: 15px; }");
                sb.AppendLine($".callout {{ margin: 12px 0 16px; padding: 14px 18px; border-radius: 8px; background: {tipBg}; border: 1px solid {tipBorder}; color: {tipFg}; }}");
                sb.AppendLine(".callout-title { font-weight: 600; margin-bottom: 6px; }");
                sb.AppendLine($"blockquote.quote {{ margin: 12px 0 16px; padding: 12px 16px; border-left: 3px solid {quoteBorder}; background: {quoteBg}; border-radius: 2px; color: {quoteFg}; }}");
                sb.AppendLine("blockquote.quote p { margin: 0 0 4px; font-size: 14.5px; line-height: 1.6; }");
                sb.AppendLine("blockquote.quote p:last-child { margin-bottom: 0; }");
                sb.AppendLine($".code-card {{ margin: 12px 0 18px; border: 1px solid {borderHex}; border-radius: 8px; overflow: hidden; background: {cardBg}; break-inside: avoid; }}");
                sb.AppendLine($".code-header {{ display: flex; justify-content: space-between; align-items: center; padding: 7px 14px; background: {headerBg}; border-bottom: 1px solid {borderHex}; color: {headerFg}; font-family: Consolas, \"Cascadia Code\", monospace; font-size: 12px; font-weight: 600; }}");
                sb.AppendLine(".code-table { width: 100%; border-collapse: collapse; font-family: Consolas, \"Cascadia Code\", monospace; font-size: 13px; line-height: 1.55; }");
                sb.AppendLine($".code-line-no {{ width: 48px; text-align: right; padding: 1px 10px 1px 0; color: {lineNumFg}; border-right: 1px solid {borderHex}; user-select: none; vertical-align: top; }}");
                sb.AppendLine(".code-line-body { padding: 1px 14px; white-space: pre-wrap; word-break: break-word; vertical-align: top; }");
                sb.AppendLine("code.inline-code { padding: 1px 6px; border-radius: 4px; background: rgba(128,128,128,0.16); font-family: Consolas, \"Cascadia Code\", monospace; font-size: 0.9em; }");
                sb.AppendLine("img { max-width: 100%; border-radius: 6px; margin: 8px 0; }");
                sb.AppendLine("@media print { body { background: #fff; color: #111; padding: 0; } }");
                sb.AppendLine("</style></head><body><div class=\"doc-wrap\">");

                foreach (var block in blocks ?? Enumerable.Empty<MdBlockItem>())
                {
                    switch (block.Kind)
                    {
                        case MdBlockKind.Heading:
                            int lvl = ClampLevel(block.HeadingLevel, 1, 4);
                            sb.AppendLine($"<h{lvl}>{WebUtility.HtmlEncode(block.Title)}</h{lvl}>");
                            break;

                        case MdBlockKind.TipCallout:
                            sb.AppendLine("<div class=\"callout\">");
                            sb.AppendLine($"<div class=\"callout-title\">💡 {WebUtility.HtmlEncode(block.Title)}</div>");
                            sb.AppendLine($"<div>{WebUtility.HtmlEncode(block.Content)}</div>");
                            sb.AppendLine("</div>");
                            break;

                        case MdBlockKind.QuoteBlock:
                            sb.AppendLine("<blockquote class=\"quote\">");
                            if (block.QuoteLines != null && block.QuoteLines.Count > 0)
                            {
                                foreach (var quoteLine in block.QuoteLines)
                                {
                                    string quoteInner = quoteLine.Inline != null
                                        ? InlineContainerToHtml(quoteLine.Inline, block.BaseDirectory)
                                        : WebUtility.HtmlEncode(quoteLine.Text ?? string.Empty);
                                    string quotePrefix = string.IsNullOrEmpty(quoteLine.Marker)
                                        ? string.Empty
                                        : WebUtility.HtmlEncode(quoteLine.Marker + " ");
                                    string quoteIndent = quoteLine.Level > 0
                                        ? $" style=\"margin-left:{quoteLine.Level * 18}px\""
                                        : string.Empty;
                                    sb.AppendLine($"<p{quoteIndent}>{quotePrefix}{quoteInner}</p>");
                                }
                            }
                            else
                            {
                                sb.AppendLine($"<p>{WebUtility.HtmlEncode(block.Content ?? string.Empty)}</p>");
                            }
                            sb.AppendLine("</blockquote>");
                            break;

                        case MdBlockKind.CodeBlock:
                            string lang = NormalizeLang(block.Language);
                            string raw = (block.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
                            string[] lines = raw.Split('\n');

                            sb.AppendLine("<div class=\"code-card\">");
                            sb.AppendLine($"<div class=\"code-header\"><span>{WebUtility.HtmlEncode(string.IsNullOrEmpty(lang) ? "text" : lang)}</span></div>");
                            sb.AppendLine("<table class=\"code-table\">");
                            for (int i = 0; i < lines.Length; i++)
                            {
                                string highlighted = HighlightLineToHtml(
                                    lines[i], lang,
                                    defaultCodeFg, commentFg, keywordFg, stringFg, numberFg, keyFg);
                                sb.AppendLine("<tr>");
                                sb.AppendLine($"<td class=\"code-line-no\">{i + 1}</td>");
                                sb.AppendLine($"<td class=\"code-line-body\">{highlighted}</td>");
                                sb.AppendLine("</tr>");
                            }
                            sb.AppendLine("</table></div>");
                            break;

                        default:
                            string inlineHtml = block.InlineContainer != null
                                ? InlineContainerToHtml(block.InlineContainer, block.BaseDirectory)
                                : WebUtility.HtmlEncode(block.Content ?? string.Empty);
                            sb.AppendLine($"<p>{inlineHtml}</p>");
                            break;
                    }
                }

                sb.AppendLine("</div></body></html>");
                return sb.ToString();
            }

            public static void ExportHtml( IEnumerable<MdBlockItem> blocks, string outputPath, string title = "Document", CodeThemeMode theme = CodeThemeMode.Light)
            {
                EnsureParentDir(outputPath);
                string html = BuildHtml(blocks, title, theme);
                File.WriteAllText(outputPath, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            }

            /// <summary>
            /// ==================== 2. 导出 DOCX（保留层级、Callout、代码块卡片与着色） ====================
            /// </summary>
            /// <param name="blocks"></param>
            /// <param name="outputPath"></param>
            /// <param name="title"></param>
            /// <param name="theme"></param>
            public static void ExportDocx( IEnumerable<MdBlockItem> blocks,  string outputPath, string title = "Document", CodeThemeMode theme = CodeThemeMode.Light)
            {
                EnsureParentDir(outputPath);
                var palette = CodeThemePalette.FromMode(theme);
                bool isDark = theme == CodeThemeMode.Dark;

                using (var doc = WordprocessingDocument.Create(outputPath, WordprocessingDocumentType.Document))
                {
                    var mainPart = doc.AddMainDocumentPart();
                    mainPart.Document = new Document(new Body());
                    var body = mainPart.Document.Body;

                    body.Append(new SectionProperties(
                        new PageMargin { Top = 1080, Bottom = 1080, Left = 1080, Right = 1080 }
                    ));

                    foreach (var block in blocks ?? Enumerable.Empty<MdBlockItem>())
                    {
                        switch (block.Kind)
                        {
                            case MdBlockKind.Heading:
                                body.Append(CreateHeadingParagraph(block.Title, block.HeadingLevel, isDark));
                                break;

                            case MdBlockKind.TipCallout:
                                body.Append(CreateCalloutTable(block.Title, block.Content, isDark));
                                body.Append(new Paragraph(new WpRun(new WpText(""))));
                                break;

                            case MdBlockKind.CodeBlock:
                                body.Append(CreateCodeBlockTable(block, palette));
                                body.Append(new Paragraph(new WpRun(new WpText(""))));
                                break;

                            case MdBlockKind.QuoteBlock:
                                body.Append(CreateQuoteBlockTable(block, isDark));
                                body.Append(new Paragraph(new WpRun(new WpText(""))));
                                break;
                        default:
                                string text = block.InlineContainer != null
                                    ? MarkdigInlineHelper.ExtractPlainText(block.InlineContainer)
                                    : (block.Content ?? string.Empty);

                                var p = new Paragraph(
                                    new ParagraphProperties(
                                        new SpacingBetweenLines { After = "140", Line = "276" }
                                    )
                                );
                                var r = new WpRun(new WpText(text) { Space = SpaceProcessingModeValues.Preserve });
                                r.RunProperties = new RunProperties(
                                    new RunFonts { Ascii = "Microsoft YaHei", EastAsia = "Microsoft YaHei" },
                                    new FontSize { Val = "22" },
                                    new WpColor { Val = isDark ? "E2E8F0" : "1F2937" }
                                );
                                p.Append(r);
                                body.Append(p);
                                break;
                        }
                    }

                    mainPart.Document.Save();
                }
            }

            /// <summary>
            /// ==================== 3. 导出 PDF（优先 Headless Edge/Chrome 保真渲染） ====================
            /// </summary>
            /// <param name="blocks"></param>
            /// <param name="outputPdfPath"></param>
            /// <param name="title"></param>
            /// <param name="theme"></param>
            /// <returns></returns>
            public static async Task<bool> ExportPdfAsync( IEnumerable<MdBlockItem> blocks, string outputPdfPath, string title = "Document", CodeThemeMode theme = CodeThemeMode.Light)
            {
                EnsureParentDir(outputPdfPath);

                string tempHtml = Path.Combine(Path.GetTempPath(), $"docviewer_{Guid.NewGuid():N}.html");
                try
                {
                    ExportHtml(blocks, tempHtml, title, theme);

                    string browserPath = FindChromiumOrEdge();
                    if (string.IsNullOrEmpty(browserPath))
                    {
                        return false;
                    }

                    string fullPdf = Path.GetFullPath(outputPdfPath);
                    string fileUri = new Uri(Path.GetFullPath(tempHtml)).AbsoluteUri;

                    var psi = new ProcessStartInfo
                    {
                        FileName = browserPath,
                        Arguments = $"--headless --disable-gpu --no-margins --print-to-pdf=\"{fullPdf}\" \"{fileUri}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };

                    using (var proc = Process.Start(psi))
                    {
                        if (proc == null) return false;
                        await Task.Run(() => proc.WaitForExit());
                        return proc.ExitCode == 0 && File.Exists(fullPdf);
                    }
                }
                finally
                {
                    try { if (File.Exists(tempHtml)) File.Delete(tempHtml); } catch { }
                }
            }

        /// <summary>
        /// ==================== 4. 导出 Markdown（保留标题层级、引用块、代码块与提示块） ====================
        /// </summary>
        /// <param name="blocks"></param>
        /// <param name="outputPath"></param>
        /// <param name="title"></param>
        /// <param name="theme"></param>
        /// <returns></returns>
        public static Task<bool> ExportMarkdownAsync(IEnumerable<MdBlockItem> blocks, string outputPath, string title = "Document", CodeThemeMode theme = CodeThemeMode.Light)
        {
            EnsureParentDir(outputPath);

            var sb = new StringBuilder();
            foreach (var block in blocks ?? Enumerable.Empty<MdBlockItem>())
            {
                switch (block.Kind)
                {
                    case MdBlockKind.Heading:
                        sb.Append('#', ClampLevel(block.HeadingLevel, 1, 6));
                        sb.Append(' ').AppendLine(block.Title ?? string.Empty);
                        sb.AppendLine();
                        break;

                    case MdBlockKind.TipCallout:
                        sb.Append("::: tip ").AppendLine(block.Title ?? string.Empty);
                        sb.AppendLine(block.Content ?? string.Empty);
                        sb.AppendLine(":::");
                        sb.AppendLine();
                        break;

                    case MdBlockKind.CodeBlock:
                        string lang = NormalizeLang(block.Language);
                        sb.Append("```").AppendLine(lang);
                        sb.AppendLine((block.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n"));
                        sb.AppendLine("```");
                        sb.AppendLine();
                        break;

                    case MdBlockKind.QuoteBlock:
                        AppendQuoteMarkdown(sb, block);
                        sb.AppendLine();
                        break;

                    default:
                        sb.AppendLine(block.InlineContainer != null
                            ? MarkdigInlineHelper.ExtractPlainText(block.InlineContainer)
                            : block.Content ?? string.Empty);
                        sb.AppendLine();
                        break;
                }
            }

            File.WriteAllText(outputPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return Task.FromResult(true);
        }

        private static void AppendQuoteMarkdown(StringBuilder sb, MdBlockItem block)
        {
            if (block.QuoteLines == null || block.QuoteLines.Count == 0)
            {
                string raw = (block.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
                foreach (string rawLine in raw.Split('\n'))
                {
                    sb.Append("> ").AppendLine(rawLine);
                }
                return;
            }

            foreach (var line in block.QuoteLines)
            {
                for (int depth = 0; depth <= line.QuoteDepth; depth++)
                {
                    sb.Append("> ");
                }

                if (!string.IsNullOrEmpty(line.Marker))
                {
                    sb.Append(line.Marker == "•" ? "- " : line.Marker + " ");
                }

                sb.AppendLine(line.Inline != null
                    ? MarkdigInlineHelper.ExtractPlainText(line.Inline)
                    : line.Text ?? string.Empty);
            }
        }

        /// <summary>
        /// ==================== 内部辅助 ====================
        /// </summary>
        /// <param name="text"></param>
        /// <param name="level"></param>
        /// <param name="isDark"></param>
        /// <returns></returns>
        private static Paragraph CreateHeadingParagraph(string text, int level, bool isDark)
            {
                string size;
                switch (level)
                {
                    case 1: size = "48"; break;
                    case 2: size = "36"; break;
                    case 3: size = "28"; break;
                    default: size = "24"; break;
                }

                var pPr = new ParagraphProperties(
                    new SpacingBetweenLines { Before = "240", After = "120" }
                );

                if (level <= 2)
                {
                    pPr.ParagraphBorders = new ParagraphBorders(
                        new BottomBorder { Val = BorderValues.Single, Size = 6, Color = isDark ? "334155" : "E5E7EB" }
                    );
                }

                var run = new WpRun(new WpText(text ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })
                {
                    RunProperties = new RunProperties(
                        new Bold(),
                        new RunFonts { Ascii = "Microsoft YaHei", EastAsia = "Microsoft YaHei" },
                        new FontSize { Val = size },
                        new WpColor { Val = isDark ? "F8FAFC" : "111827" }
                    )
                };

                return new Paragraph(pPr, run);
            }

            private static Table CreateCalloutTable(string title, string content, bool isDark)
            {
                string fill = isDark ? "052E16" : "F0FDF4";
                string border = isDark ? "166534" : "86EFAC";
                string fg = isDark ? "DCFCE7" : "14532D";

                var pTitle = new Paragraph(
                    new ParagraphProperties(
                        new Indentation { Left = "160", Right = "160" },
                        new SpacingBetweenLines { Before = "140", After = "60" }
                    ),
                    new WpRun(new WpText($"💡 {title}") { Space = SpaceProcessingModeValues.Preserve })
                    {
                        RunProperties = new RunProperties(
                            new Bold(),
                            new WpColor { Val = fg },
                            new RunFonts { Ascii = "Microsoft YaHei", EastAsia = "Microsoft YaHei" },
                            new FontSize { Val = "21" }
                        )
                    }
                );

                var pBody = new Paragraph(
                    new ParagraphProperties(
                        new Indentation { Left = "160", Right = "160" },
                        new SpacingBetweenLines { Before = "0", After = "140" }
                    ),
                    new WpRun(new WpText(content ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })
                    {
                        RunProperties = new RunProperties(
                            new WpColor { Val = fg },
                            new RunFonts { Ascii = "Microsoft YaHei", EastAsia = "Microsoft YaHei" },
                            new FontSize { Val = "20" }
                        )
                    }
                );

                var cell = new TableCell(
                    new TableCellProperties(
                        new Shading { Val = ShadingPatternValues.Clear, Fill = fill }
                    ),
                    pTitle,
                    pBody
                );

                return CreateSingleCellCardTable(cell, border);
            }

            private static Table CreateQuoteBlockTable(MdBlockItem block, bool isDark)
            {
                string fill = isDark ? "1E293B" : "F9FAFB";
                string border = isDark ? "475569" : "D1D5DB";
                string fg = isDark ? "CBD5E1" : "4B5563";

                var paragraphs = new List<OpenXmlElement>();

                if (block.QuoteLines != null && block.QuoteLines.Count > 0)
                {
                    foreach (var line in block.QuoteLines)
                    {
                        string text = (string.IsNullOrEmpty(line.Marker) ? string.Empty : line.Marker + " ")
                            + (line.Inline != null
                                ? MarkdigInlineHelper.ExtractPlainText(line.Inline)
                                : line.Text ?? string.Empty);

                        paragraphs.Add(CreateQuoteLineParagraph(text, line.Level, fg));
                    }
                }
                else
                {
                    string raw = (block.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
                    foreach (string line in raw.Split('\n'))
                    {
                        paragraphs.Add(CreateQuoteLineParagraph(line, 0, fg));
                    }
                }

                var cell = new TableCell(
                    new TableCellProperties(
                        new Shading { Val = ShadingPatternValues.Clear, Fill = fill },
                        new TableCellMargin(
                            new TopMargin { Width = "120", Type = TableWidthUnitValues.Dxa },
                            new BottomMargin { Width = "120", Type = TableWidthUnitValues.Dxa },
                            new LeftMargin { Width = "160", Type = TableWidthUnitValues.Dxa },
                            new RightMargin { Width = "160", Type = TableWidthUnitValues.Dxa })
                    )
                );

                foreach (var paragraph in paragraphs)
                {
                    cell.Append(paragraph);
                }

                return CreateSingleCellCardTable(cell, border);
            }

            private static Paragraph CreateQuoteLineParagraph(string text, int level, string fg)
            {
                return new Paragraph(
                    new ParagraphProperties(
                        new Indentation { Left = (160 + level * 240).ToString() },
                        new SpacingBetweenLines { Before = "0", After = "60" }
                    ),
                    new WpRun(new WpText(text ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })
                    {
                        RunProperties = new RunProperties(
                            new WpColor { Val = fg },
                            new RunFonts { Ascii = "Microsoft YaHei", EastAsia = "Microsoft YaHei" },
                            new FontSize { Val = "20" }
                        )
                    }
                );
            }

            private static Table CreateCodeBlockTable(MdBlockItem block, CodeThemePalette palette)
            {
                string lang = NormalizeLang(block.Language);
                string fill = BrushToHex(palette.BgCard).TrimStart('#');
                string border = BrushToHex(palette.BorderColor).TrimStart('#');
                string headerFill = BrushToHex(palette.BgHeader).TrimStart('#');
                string headerFg = BrushToHex(palette.HeaderFg).TrimStart('#');
                string lineNumFg = BrushToHex(palette.LineNumFg).TrimStart('#');
                string codeFg = BrushToHex(palette.DefaultCodeFg).TrimStart('#');

                string raw = (block.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
                string[] lines = raw.Split('\n');

                var table = new Table(
                    new TableProperties(
                        new TableWidth { Width = "100%", Type = TableWidthUnitValues.Pct },
                        new TableBorders(
                            new TopBorder { Val = BorderValues.Single, Size = 6, Color = border },
                            new BottomBorder { Val = BorderValues.Single, Size = 6, Color = border },
                            new LeftBorder { Val = BorderValues.Single, Size = 6, Color = border },
                            new RightBorder { Val = BorderValues.Single, Size = 6, Color = border },
                            new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = border },
                            new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = border }
                        )
                    )
                );

                var headerRow = new TableRow(
                    new TableCell(
                        new TableCellProperties(
                            new GridSpan { Val = 2 },
                            new Shading { Val = ShadingPatternValues.Clear, Fill = headerFill }
                        ),
                        new Paragraph(
                            new ParagraphProperties(
                                new Indentation { Left = "120", Right = "120" },
                                new SpacingBetweenLines { Before = "80", After = "80" }
                            ),
                            new WpRun(new WpText(string.IsNullOrEmpty(lang) ? "text" : lang))
                            {
                                RunProperties = new RunProperties(
                                    new Bold(),
                                    new WpColor { Val = headerFg },
                                    new RunFonts { Ascii = "Consolas" },
                                    new FontSize { Val = "18" }
                                )
                            }
                        )
                    )
                );
                table.Append(headerRow);

                for (int i = 0; i < lines.Length; i++)
                {
                    var numCell = new TableCell(
                        new TableCellProperties(
                            new TableCellWidth { Width = "700", Type = TableWidthUnitValues.Dxa },
                            new Shading { Val = ShadingPatternValues.Clear, Fill = fill }
                        ),
                        new Paragraph(
                            new ParagraphProperties(
                                new Justification { Val = JustificationValues.Right },
                                new SpacingBetweenLines { Before = "20", After = "20" }
                            ),
                            new WpRun(new WpText((i + 1).ToString()))
                            {
                                RunProperties = new RunProperties(
                                    new WpColor { Val = lineNumFg },
                                    new RunFonts { Ascii = "Consolas" },
                                    new FontSize { Val = "18" }
                                )
                            }
                        )
                    );

                    var codeCell = new TableCell(
                        new TableCellProperties(
                            new Shading { Val = ShadingPatternValues.Clear, Fill = fill }
                        ),
                        new Paragraph(
                            new ParagraphProperties(
                                new Indentation { Left = "120", Right = "120" },
                                new SpacingBetweenLines { Before = "20", After = "20" }
                            ),
                            new WpRun(new WpText(lines[i]) { Space = SpaceProcessingModeValues.Preserve })
                            {
                                RunProperties = new RunProperties(
                                    new WpColor { Val = codeFg },
                                    new RunFonts { Ascii = "Consolas" },
                                    new FontSize { Val = "18" }
                                )
                            }
                        )
                    );

                    table.Append(new TableRow(numCell, codeCell));
                }

                return table;
            }

            private static Table CreateSingleCellCardTable(TableCell cell, string borderHex)
            {
                return new Table(
                    new TableProperties(
                        new TableWidth { Width = "100%", Type = TableWidthUnitValues.Pct },
                        new TableBorders(
                            new TopBorder { Val = BorderValues.Single, Size = 6, Color = borderHex },
                            new BottomBorder { Val = BorderValues.Single, Size = 6, Color = borderHex },
                            new LeftBorder { Val = BorderValues.Single, Size = 18, Color = borderHex },
                            new RightBorder { Val = BorderValues.Single, Size = 6, Color = borderHex }
                        )
                    ),
                    new TableRow(cell)
                );
            }

            private static string InlineContainerToHtml(ContainerInline container, string baseDirectory)
            {
                var sb = new StringBuilder();
                foreach (var inline in container)
                {
                    switch (inline)
                    {
                        case LiteralInline lit:
                            sb.Append(WebUtility.HtmlEncode(lit.Content.ToString()));
                            break;
                        case CodeInline code:
                            sb.Append($"<code class=\"inline-code\">{WebUtility.HtmlEncode(code.Content)}</code>");
                            break;
                        case EmphasisInline em:
                            string inner = InlineContainerToHtml(em, baseDirectory);
                            if (em.DelimiterChar == '~' && em.DelimiterCount == 2)
                                sb.Append($"<del>{inner}</del>");
                            else if (em.DelimiterCount >= 2)
                                sb.Append($"<strong>{inner}</strong>");
                            else
                                sb.Append($"<em>{inner}</em>");
                            break;
                        case LineBreakInline lb:
                            sb.Append(lb.IsHard ? "<br/>" : " ");
                            break;
                        case LinkInline link when !link.IsImage:
                            string href = WebUtility.HtmlEncode(link.Url ?? "#");
                            sb.Append($"<a href=\"{href}\" target=\"_blank\">{InlineContainerToHtml(link, baseDirectory)}</a>");
                            break;
                        case LinkInline img when img.IsImage:
                            string src = ResolveImageSrcForHtml(img.Url, baseDirectory);
                            sb.Append($"<img src=\"{WebUtility.HtmlEncode(src)}\" alt=\"{WebUtility.HtmlEncode(MarkdigInlineHelper.ExtractPlainText(img))}\"/>");
                            break;
                        case ContainerInline nested:
                            sb.Append(InlineContainerToHtml(nested, baseDirectory));
                            break;
                    }
                }
                return sb.ToString();
            }

            private static string ResolveImageSrcForHtml(string url, string baseDirectory)
            {
                if (string.IsNullOrWhiteSpace(url)) return string.Empty;
                if (Uri.TryCreate(url, UriKind.Absolute, out _)) return url;
                if (!string.IsNullOrWhiteSpace(baseDirectory))
                {
                    string full = Path.GetFullPath(Path.Combine(baseDirectory, url));
                    if (File.Exists(full)) return new Uri(full).AbsoluteUri;
                }
                return url;
            }

            private static string HighlightLineToHtml( string line, string lang, string defaultFg, string commentFg,
                string keywordFg, string stringFg, string numberFg, string keyFg)
            {
                if (string.IsNullOrEmpty(line)) return "&nbsp;";

                string trimmed = line.TrimStart();
                if ((lang == "yaml" || lang == "bash" || lang == "python") && trimmed.StartsWith("#"))
                    return $"<span style=\"color:{commentFg}\">{WebUtility.HtmlEncode(line)}</span>";

                if (lang == "yaml")
                {
                    var m = Regex.Match(line, @"^(\s*)([A-Za-z0-9_.-]+)(\s*:\s*)(.*)$");
                    if (m.Success)
                    {
                        return WebUtility.HtmlEncode(m.Groups[1].Value)
                               + $"<span style=\"color:{keyFg}\">{WebUtility.HtmlEncode(m.Groups[2].Value)}</span>"
                               + WebUtility.HtmlEncode(m.Groups[3].Value)
                               + TokenizeHtml(m.Groups[4].Value, true, null, defaultFg, commentFg, keywordFg, stringFg, numberFg);
                    }
                }

                var kw = GetKeywords(lang);
                bool hashComment = lang == "yaml" || lang == "bash" || lang == "python";
                return TokenizeHtml(line, hashComment, kw, defaultFg, commentFg, keywordFg, stringFg, numberFg);
            }

            private static string TokenizeHtml( string text, bool hashComment, HashSet<string> keywords, string defaultFg, string commentFg,
                string keywordFg, string stringFg, string numberFg)
            {
                if (string.IsNullOrEmpty(text)) return string.Empty;
                string pattern = hashComment
                    ? @"(#.*$|""[^""]*""|'[^']*'|\b\d+(?:\.\d+)?\b|\b[A-Za-z_][A-Za-z0-9_-]*\b)"
                    : @"(//.*$|""[^""]*""|'[^']*'|\b\d+(?:\.\d+)?\b|\b[A-Za-z_][A-Za-z0-9_-]*\b)";

                var sb = new StringBuilder();
                int last = 0;
                foreach (Match m in Regex.Matches(text, pattern))
                {
                    if (m.Index > last)
                        sb.Append($"<span style=\"color:{defaultFg}\">{WebUtility.HtmlEncode(text.Substring(last, m.Index - last))}</span>");

                    string v = m.Value;
                    string enc = WebUtility.HtmlEncode(v);
                    if (v.StartsWith("#") || v.StartsWith("//"))
                        sb.Append($"<span style=\"color:{commentFg}\">{enc}</span>");
                    else if (v.StartsWith("\"") || v.StartsWith("'"))
                        sb.Append($"<span style=\"color:{stringFg}\">{enc}</span>");
                    else if (char.IsDigit(v[0]))
                        sb.Append($"<span style=\"color:{numberFg}\">{enc}</span>");
                    else if (keywords != null && keywords.Contains(v))
                        sb.Append($"<span style=\"color:{keywordFg};font-weight:600\">{enc}</span>");
                    else
                        sb.Append($"<span style=\"color:{defaultFg}\">{enc}</span>");

                    last = m.Index + m.Length;
                }
                if (last < text.Length)
                    sb.Append($"<span style=\"color:{defaultFg}\">{WebUtility.HtmlEncode(text.Substring(last))}</span>");

                return sb.ToString();
            }

            private static HashSet<string> GetKeywords(string lang)
            {
                switch (lang)
                {
                    case "csharp":
                        return new HashSet<string>(StringComparer.Ordinal)
                    {
                        "using", "namespace", "class", "public", "private", "static", "async", "await",
                        "return", "var", "new", "if", "else", "for", "foreach", "in", "try", "catch",
                        "true", "false", "null"
                    };
                    case "python":
                        return new HashSet<string>(StringComparer.Ordinal)
                    {
                        "def", "class", "import", "from", "return", "if", "elif", "else", "for", "in",
                        "True", "False", "None", "try", "except", "with", "as"
                    };
                    case "bash":
                        return new HashSet<string>(StringComparer.Ordinal)
                    {
                        "if", "then", "else", "fi", "for", "do", "done", "export", "echo", "sudo"
                    };
                    default:
                        return null;
                }
            }

            private static string NormalizeLang(string raw)
            {
                if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
                string t = raw.Trim().Split(new[] { ' ', ':', '{' }, StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();
                switch (t)
                {
                    case "yml":
                    case "yaml": return "yaml";
                    case "cs":
                    case "c#":
                    case "csharp": return "csharp";
                    case "sh":
                    case "shell":
                    case "bash": return "bash";
                    case "py":
                    case "python": return "python";
                    default: return t;
                }
            }

            private static string BrushToHex(Brush brush)
            {
                if (brush is SolidColorBrush scb)
                {
                    var c = scb.Color;
                    return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
                }
                return "#282C34";
            }

            private static int ClampLevel(int value, int min, int max)
            {
                if (value < min) return min;
                if (value > max) return max;
                return value;
            }

            private static string FindChromiumOrEdge()
            {
                string[] candidates =
                {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
            };
                return candidates.FirstOrDefault(File.Exists);
            }

            private static void EnsureParentDir(string filePath)
            {
                string dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            }
        }
}