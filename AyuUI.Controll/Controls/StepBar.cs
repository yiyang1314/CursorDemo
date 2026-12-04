using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AyuUI.Controll.Controls
{
    /// <summary>
    /// 步骤状态
    /// </summary>
    public enum StepStatus
    {
        Wait,    // 未开始（灰色）
        Process, // 进行中（深黑加粗）
        Finish   // 已完成（蓝色）
    }

    /// <summary>
    /// 显示模式（对应图片中的三种样式）
    /// </summary>
    public enum StepDisplayMode
    {
        HorizontalIcon, // 样式1：横向带图标
        Vertical,       // 样式2：垂直步骤条
        Simple          // 样式3：简洁风格
    }

    /// <summary>
    /// MVVM 数据模型
    /// </summary>
    public class StepModel : ViewModelBase
    {
        private string _title;
        private Geometry _iconData;
        private StepStatus _status;

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        // 矢量图标路径数据
        public Geometry IconData
        {
            get => _iconData;
            set { _iconData = value; OnPropertyChanged(); }
        }

        public StepStatus Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }
    }

    public class StepBar : ItemsControl
    {
        static StepBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(StepBar), new FrameworkPropertyMetadata(typeof(StepBar)));
        }

        // 当前激活的步骤索引（支持双向绑定）
        public int ActiveIndex
        {
            get => (int)GetValue(ActiveIndexProperty);
            set => SetValue(ActiveIndexProperty, value);
        }
        public static readonly DependencyProperty ActiveIndexProperty =
            DependencyProperty.Register(nameof(ActiveIndex), typeof(int), typeof(StepBar),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnStepPropertyChanged));

        // 显示模式（HorizontalIcon / Vertical / Simple）
        public StepDisplayMode DisplayMode
        {
            get => (StepDisplayMode)GetValue(DisplayModeProperty);
            set => SetValue(DisplayModeProperty, value);
        }
        public static readonly DependencyProperty DisplayModeProperty =
            DependencyProperty.Register(nameof(DisplayMode), typeof(StepDisplayMode), typeof(StepBar),
                new PropertyMetadata(StepDisplayMode.HorizontalIcon));

        private static void OnStepPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is StepBar bar) bar.UpdateStepsState();
        }

        protected override DependencyObject GetContainerForItemOverride() => new StepBarItem();
        protected override bool IsItemItsOwnContainerOverride(object item) => item is StepBarItem;

        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            UpdateStepsState();
        }

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            UpdateStepsState();
        }

        private void UpdateStepsState()
        {
            int count = Items.Count;
            for (int i = 0; i < count; i++)
            {
                if (ItemContainerGenerator.ContainerFromIndex(i) is StepBarItem container)
                {
                    container.StepIndex = i + 1;
                    container.IsFirst = (i == 0);
                    container.IsLast = (i == count - 1);

                    // 计算当前项的状态
                    StepStatus currentStatus = i < ActiveIndex ? StepStatus.Finish :
                                               i == ActiveIndex ? StepStatus.Process : StepStatus.Wait;
                    container.Status = currentStatus;

                    // 同步回 MVVM Model
                    if (Items[i] is StepModel model)
                    {
                        model.Status = currentStatus;
                    }
                }
            }
        }
    }

    public class StepBarItem : ContentControl
    {
        static StepBarItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(StepBarItem), new FrameworkPropertyMetadata(typeof(StepBarItem)));
        }

        public int StepIndex
        {
            get => (int)GetValue(StepIndexProperty);
            set => SetValue(StepIndexProperty, value);
        }
        public static readonly DependencyProperty StepIndexProperty =
            DependencyProperty.Register(nameof(StepIndex), typeof(int), typeof(StepBarItem), new PropertyMetadata(1));

        public bool IsFirst
        {
            get => (bool)GetValue(IsFirstProperty);
            set => SetValue(IsFirstProperty, value);
        }
        public static readonly DependencyProperty IsFirstProperty =
            DependencyProperty.Register(nameof(IsFirst), typeof(bool), typeof(StepBarItem), new PropertyMetadata(false));

        public bool IsLast
        {
            get => (bool)GetValue(IsLastProperty);
            set => SetValue(IsLastProperty, value);
        }
        public static readonly DependencyProperty IsLastProperty =
            DependencyProperty.Register(nameof(IsLast), typeof(bool), typeof(StepBarItem), new PropertyMetadata(false));

        public StepStatus Status
        {
            get => (StepStatus)GetValue(StatusProperty);
            set => SetValue(StatusProperty, value);
        }
        public static readonly DependencyProperty StatusProperty =
            DependencyProperty.Register(nameof(Status), typeof(StepStatus), typeof(StepBarItem), new PropertyMetadata(StepStatus.Wait));
    }
}
