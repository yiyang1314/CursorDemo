using AyuUI.Controll.Controls;
using System;
using System.Windows;
using System.Windows.Media;
namespace CursorWpf.Services
{
    /// <summary>
    /// 应用级调色板切换：只替换上一次应用的主题字典，保留 GenericTheme 等基础样式。
    /// </summary>
    public static class ThemeService
    {
        private static ResourceDictionary _current;

        public static void Apply(AyuThemeType theme, Brush customBackground = null, Brush customForeground = null)
        {
            var app = Application.Current;
            if (app == null) return;

            var merged = app.Resources.MergedDictionaries;

            // 只移除主题调色板字典，不能 Clear()，否则会连带移除 GenericTheme（窗口模板也一起消失）
            for (int i = merged.Count - 1; i >= 0; i--)
            {
                if (merged[i] == _current || IsPaletteDictionary(merged[i]))
                    merged.RemoveAt(i);
            }

            ResourceDictionary dictionary;
            if (theme == AyuThemeType.Custom)
            {
                dictionary = BuildCustomPalette(customBackground, customForeground);
            }
            else
            {
                var uri = new Uri(theme == AyuThemeType.Light ? "Themes/Light.xaml" : "Themes/Dark.xaml", UriKind.Relative);
                dictionary = new ResourceDictionary { Source = uri };
            }

            merged.Add(dictionary);
            _current = dictionary;
        }

        private static bool IsPaletteDictionary(ResourceDictionary dictionary)
        {
            var source = dictionary.Source == null ? null : dictionary.Source.OriginalString;
            if (string.IsNullOrEmpty(source)) return false;
            return source.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase)
                || source.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase)
                || source.EndsWith("Custom.xaml", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Custom 主题：以用户自定义的前景/背景色推导整套调色板。</summary>
        private static ResourceDictionary BuildCustomPalette(Brush background, Brush foreground)
        {
            Color bg = ToColor(background, Color.FromRgb(0x2E, 0x24, 0x40));
            Color fg = ToColor(foreground, Color.FromRgb(0xED, 0xE7, 0xFF));
            Color accent = Color.FromRgb(0xA7, 0x8B, 0xFA);

            var d = new ResourceDictionary();
            d["WindowBrush"] = Brush(bg);
            d["TitleBrush"] = Brush(Mix(bg, fg, 0.07));
            d["RailBrush"] = Brush(Mix(bg, fg, 0.04));
            d["SidebarBrush"] = Brush(Mix(bg, fg, 0.07));
            d["ChatBrush"] = Brush(bg);
            d["PanelBrush"] = Brush(Mix(bg, fg, 0.09));
            d["PanelAltBrush"] = Brush(Mix(bg, fg, 0.13));
            d["MessageBrush"] = Brush(Mix(bg, fg, 0.12));
            d["InputBrush"] = Brush(Mix(bg, fg, 0.07));
            d["EditorBrush"] = Brush(bg);
            d["EditorTextBrush"] = Brush(fg);
            d["EditorStatusBrush"] = Brush(Mix(bg, fg, 0.07));
            d["TextBrush"] = Brush(fg);
            d["MutedBrush"] = Brush(Mix(fg, bg, 0.45));
            d["BorderBrush"] = Brush(Mix(bg, fg, 0.22));
            d["HoverBrush"] = Brush(Mix(bg, fg, 0.16));
            d["SelectedBrush"] = Brush(Mix(bg, accent, 0.24));
            d["ControlBrush"] = Brush(Mix(bg, fg, 0.09));
            d["SplitterBrush"] = Brush(Mix(bg, fg, 0.22));
            d["AccentBrush"] = Brush(accent);
            d["StatusBrush"] = Brush(Mix(accent, Colors.Black, 0.25));
            d["SelectionBrush"] = Brush(Mix(bg, accent, 0.40));
            return d;
        }

        private static SolidColorBrush Brush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static Color ToColor(Brush brush, Color fallback)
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
    }
}
