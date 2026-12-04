using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AyuUI.Controll.Controls
{
    /// <summary>
    /// NotificationWindow.xaml 的交互逻辑
    /// </summary>
    public partial class NotificationWindow : Window
    {
        private DispatcherTimer _closeTimer;

        public NotificationWindow(string title, string message, int durationSeconds = 4)
        {
            InitializeComponent();
            TxtTitle.Text = title;
            TxtMessage.Text = message;

            // 自动关闭定时器
            _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(durationSeconds) };
            _closeTimer.Tick += (s, e) => CloseWithAnimation();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // 获取屏幕工作区（自动避开任务栏）
            var workArea = SystemParameters.WorkArea;
            this.Left = workArea.Right - this.Width;
            double targetTop = workArea.Bottom - this.Height;

            // 从屏幕底部滑入动画
            DoubleAnimation slideIn = new DoubleAnimation
            {
                From = workArea.Bottom,
                To = targetTop,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            this.BeginAnimation(Window.TopProperty, slideIn);
            _closeTimer.Start();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => CloseWithAnimation();

        private void CloseWithAnimation()
        {
            _closeTimer.Stop();
            DoubleAnimation fadeOut = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(250)
            };
            fadeOut.Completed += (s, e) => this.Close();
            this.BeginAnimation(Window.OpacityProperty, fadeOut);
        }
    }
}
