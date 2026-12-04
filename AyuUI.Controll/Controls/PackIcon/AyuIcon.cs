using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AyuUI.Controll.Controls.PackIcon
{
    public enum AyuIconRenderMode
    {
        None,
        Vector,
        Image
    }

    public class AyuIcon : Control
    {
        static AyuIcon()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(AyuIcon),
                new FrameworkPropertyMetadata(typeof(AyuIcon)));
        }

        #region 1. Enum 模式: Kind

        public static readonly DependencyProperty KindProperty =
            DependencyProperty.Register(nameof(Kind), typeof(AyuIconKind), typeof(AyuIcon),
                new PropertyMetadata(AyuIconKind.None, OnIconSourceChanged));

        public AyuIconKind Kind
        {
            get => (AyuIconKind)GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        #endregion

        #region 2. PathData 模式: 支持直接传入 SVG Path 字符串

        public static readonly DependencyProperty PathDataProperty =
            DependencyProperty.Register(nameof(PathData), typeof(string), typeof(AyuIcon),
                new PropertyMetadata(string.Empty, OnIconSourceChanged));

        public string PathData
        {
            get => (string)GetValue(PathDataProperty);
            set => SetValue(PathDataProperty, value);
        }

        #endregion

        #region 3. Image 模式: 支持传入 ImageSource (PNG/ICO/DrawingImage)

        public static readonly DependencyProperty ImageSourceProperty =
            DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(AyuIcon),
                new PropertyMetadata(null, OnIconSourceChanged));

        public ImageSource ImageSource
        {
            get => (ImageSource)GetValue(ImageSourceProperty);
            set => SetValue(ImageSourceProperty, value);
        }

        #endregion

        #region 内部计算属性（供 ControlTemplate 绑定）

        private static readonly DependencyPropertyKey GeometryPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(Geometry), typeof(Geometry), typeof(AyuIcon),
                new PropertyMetadata(null));

        public static readonly DependencyProperty GeometryProperty = GeometryPropertyKey.DependencyProperty;

        public Geometry Geometry
        {
            get => (Geometry)GetValue(GeometryProperty);
            private set => SetValue(GeometryPropertyKey, value);
        }

        private static readonly DependencyPropertyKey RenderModePropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(RenderMode), typeof(AyuIconRenderMode), typeof(AyuIcon),
                new PropertyMetadata(AyuIconRenderMode.None));

        public static readonly DependencyProperty RenderModeProperty = RenderModePropertyKey.DependencyProperty;

        public AyuIconRenderMode RenderMode
        {
            get => (AyuIconRenderMode)GetValue(RenderModeProperty);
            private set => SetValue(RenderModePropertyKey, value);
        }

        #endregion

        private static void OnIconSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is AyuIcon icon)
            {
                icon.UpdateIconVisual();
            }
        }

        private void UpdateIconVisual()
        {
            // 优先级 1：Image 模式
            if (ImageSource != null)
            {
                Geometry = null;
                RenderMode = AyuIconRenderMode.Image;
                return;
            }

            // 优先级 2：自定义 PathData 字符串模式
            if (!string.IsNullOrWhiteSpace(PathData))
            {
                try
                {
                    Geometry = Geometry.Parse(PathData);
                    RenderMode = AyuIconRenderMode.Vector;
                    return;
                }
                catch
                {
                    Geometry = null;
                }
            }

            // 优先级 3：内置 Enum 模式
            if (Kind != AyuIconKind.None)
            {
                Geometry = AyuIconData.GetGeometry(Kind);
                RenderMode = Geometry != null ? AyuIconRenderMode.Vector : AyuIconRenderMode.None;
                return;
            }

            Geometry = null;
            RenderMode = AyuIconRenderMode.None;
        }
    }
}
