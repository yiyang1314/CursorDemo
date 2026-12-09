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

namespace JDCloudChat.Views
{
    /// <summary>
    /// SplashWindow.xaml 的交互逻辑
    /// </summary>
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 更新加载提示文本（支持跨线程调用）
        /// </summary>
        public void UpdateStatus(string message)
        {
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = message;
            });
        }

        /// <summary>
        /// 平滑淡出并关闭启动窗口
        /// </summary>
        public Task CloseWithFadeOutAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300));
            fadeOut.Completed += (s, e) =>
            {
                Close();
                tcs.SetResult(true);
            };
            RootBorder.BeginAnimation(OpacityProperty, fadeOut);
            return tcs.Task;
        }
    }
}
