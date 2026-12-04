using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace AyuUI.Controll.Controls
{
    public class DrawerControl : ContentControl
    {
        static DrawerControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DrawerControl), new FrameworkPropertyMetadata(typeof(DrawerControl)));
        }

        // ================= 依赖属性定义 =================

        // 1. 是否打开
        public static readonly DependencyProperty IsOpenProperty =
            DependencyProperty.Register("IsOpen", typeof(bool), typeof(DrawerControl),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        // 2. 弹出位置
        public static readonly DependencyProperty PlacementProperty =
            DependencyProperty.Register("Placement", typeof(DrawerPlacement), typeof(DrawerControl),
                new PropertyMetadata(DrawerPlacement.Right, OnPlacementChanged));

        public DrawerPlacement Placement
        {
            get => (DrawerPlacement)GetValue(PlacementProperty);
            set => SetValue(PlacementProperty, value);
        }

        // 3. 标题
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register("Title", typeof(string), typeof(DrawerControl), new PropertyMetadata("I am the title"));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        // 4. 底部内容
        public static readonly DependencyProperty FooterProperty =
            DependencyProperty.Register("Footer", typeof(object), typeof(DrawerControl), new PropertyMetadata(null));

        public object Footer
        {
            get => GetValue(FooterProperty);
            set => SetValue(FooterProperty, value);
        }

        // 5. 面板宽度 (Left/Right 生效)
        public static readonly DependencyProperty PanelWidthProperty =
            DependencyProperty.Register("PanelWidth", typeof(double), typeof(DrawerControl), new PropertyMetadata(400.0));

        public double PanelWidth
        {
            get => (double)GetValue(PanelWidthProperty);
            set => SetValue(PanelWidthProperty, value);
        }

        // 6. 面板高度 (Top/Bottom 生效)
        public static readonly DependencyProperty PanelHeightProperty =
            DependencyProperty.Register("PanelHeight", typeof(double), typeof(DrawerControl), new PropertyMetadata(300.0));

        public double PanelHeight
        {
            get => (double)GetValue(PanelHeightProperty);
            set => SetValue(PanelHeightProperty, value);
        }

        // ================= 逻辑处理 =================

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // 绑定遮罩层点击关闭事件
            if (GetTemplateChild("PART_Overlay") is FrameworkElement overlay)
            {
                overlay.MouseLeftButtonDown += (s, e) => IsOpen = false;
            }

            // 绑定关闭按钮点击事件
            if (GetTemplateChild("PART_CloseButton") is System.Windows.Controls.Button closeButton)
            {
                closeButton.Click += (s, e) => IsOpen = false;
            }

            // 初始化状态
            UpdateVisualState(false);
        }

        private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (DrawerControl)d;
            control.UpdateVisualState(true);
        }

        private static void OnPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (DrawerControl)d;
            if (control.IsOpen)
            {
                control.UpdateVisualState(true);
            }
        }

        private void UpdateVisualState(bool useTransitions)
        {
            if (!IsOpen)
            {
                VisualStateManager.GoToState(this, "Closed", useTransitions);
                return;
            }

            string stateName = Placement switch
            {
                DrawerPlacement.Left => "LeftOpened",
                DrawerPlacement.Right => "RightOpened",
                DrawerPlacement.Top => "TopOpened",
                DrawerPlacement.Bottom => "BottomOpened",
                _ => "Closed"
            };

            VisualStateManager.GoToState(this, stateName, useTransitions);
        }
    }
}
