using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace AyuUI.Controll.Helpers
{
    public static class ScrollViewerAnimationHelper
    {
        public static readonly DependencyProperty SmoothVerticalOffsetProperty =
            DependencyProperty.RegisterAttached(
                "SmoothVerticalOffset",
                typeof(double),
                typeof(ScrollViewerAnimationHelper),
                new PropertyMetadata(0.0, OnSmoothVerticalOffsetChanged));

        public static double GetSmoothVerticalOffset(DependencyObject obj)
            => (double)obj.GetValue(SmoothVerticalOffsetProperty);

        public static void SetSmoothVerticalOffset(DependencyObject obj, double value)
            => obj.SetValue(SmoothVerticalOffsetProperty, value);

        private static void OnSmoothVerticalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToVerticalOffset((double)e.NewValue);
            }
        }

        public static void AnimateScrollToVerticalOffset(
            this ScrollViewer scrollViewer,
            double targetOffset,
            int durationMilliseconds = 300)
        {
            if (scrollViewer == null) return;

            double maxOffset = Math.Max(0, scrollViewer.ScrollableHeight);
            targetOffset = Math.Max(0, Math.Min(targetOffset, maxOffset));

            double currentOffset = scrollViewer.VerticalOffset;
            if (Math.Abs(targetOffset - currentOffset) < 0.5) return;

            scrollViewer.SetCurrentValue(SmoothVerticalOffsetProperty, currentOffset);

            var animation = new DoubleAnimation
            {
                From = currentOffset,
                To = targetOffset,
                Duration = TimeSpan.FromMilliseconds(durationMilliseconds),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };

            animation.Completed += (s, e) =>
            {
                scrollViewer.SetCurrentValue(SmoothVerticalOffsetProperty, targetOffset);
                scrollViewer.ScrollToVerticalOffset(targetOffset);
            };

            scrollViewer.BeginAnimation(SmoothVerticalOffsetProperty, animation);
        }
    }
}