using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace AyuUI.Controll.Controls
{

    // 继承 HeaderedContentControl，自带 Header 和 Content 属性
    public class CardControl : HeaderedContentControl
    {
        static CardControl()
        {
            // 指定默认样式所在的资源位置
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CardControl),
                new FrameworkPropertyMetadata(typeof(CardControl)));
        }

        // 添加 Footer（底部内容）依赖属性
        public static readonly DependencyProperty FooterProperty =
            DependencyProperty.Register("Footer", typeof(object), typeof(CardControl), new PropertyMetadata(null));

        public object Footer
        {
            get => GetValue(FooterProperty);
            set => SetValue(FooterProperty, value);
        }
    }
}
