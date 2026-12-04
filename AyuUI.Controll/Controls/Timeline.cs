using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace AyuUI.Controll.Controls
{
    // ================= 时间线数据模型 =================
    public class TimelineItem
    {
        public string Title { get; set; }
        public string Content { get; set; }

        public string TimeLine { get; set; } = "2026/11/26";
        // 控制是否隐藏下半部分的连接线
        public bool IsLast { get; set; } = false;
    }

    // ================= 自定义时间线控件 =================
    public enum TimelinePlacement { Left, Top }

    public class Timeline : ItemsControl
    {
        static Timeline()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata(typeof(Timeline)));
        }

        // 支持位置设置 (Left 或 Top)
        public static readonly DependencyProperty PlacementProperty =
            DependencyProperty.Register("Placement", typeof(TimelinePlacement), typeof(Timeline), new PropertyMetadata(TimelinePlacement.Left));

        public TimelinePlacement Placement
        {
            get => (TimelinePlacement)GetValue(PlacementProperty);
            set => SetValue(PlacementProperty, value);
        }
    }
}
