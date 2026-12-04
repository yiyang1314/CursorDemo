using AyuUI.Controll.Commands;
using AyuUI.Controll.Controls;
using AyuUI.Controll.IOC;
using AyuUI.Controll.Toasts;
using JDCloudChat.ViewModels;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace JDCloudChat
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : CustomWindow
    {
        public MainWindow()
        {
            InitializeComponent();
            var vm = AyuContainer.Default.Resolve<MainWindowViewModel>();
            vm.RadarVM.DisplayConfig.UpdateViewportSize(RadarView.ActualWidth, RadarView.ActualHeight);
            RadarView.ResetView();
            vm.RadarVM.BatchUpdated += () => RadarView.RenderNextFrame();
            DataContext = vm;
        }

        private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void OnFileActionClick(object sender, RoutedEventArgs e)
        {

        }

        private void OnShowBottomDrawer(object sender, RoutedEventArgs e)
        {

        }

        private void OnShowTopDrawer(object sender, RoutedEventArgs e)
        {

        }

        private void OnShowRightDrawer(object sender, RoutedEventArgs e)
        {

        }

        private void OnShowLeftDrawer(object sender, RoutedEventArgs e)
        {

        }

        private void OnShowModalDialog(object sender, RoutedEventArgs e)
        {

        }
        private void BtnClick(object sender, RoutedEventArgs e)
        {
            var tag = (sender as System.Windows.Controls.Button).Tag.ToString();
            switch (tag)
            {
                case "LeftDrawer":
                //    OverlayService.ShowDrawer(BuildDrawerContent("左侧抽屉（Left）"), DrawerPlacement.Left);
                //    break;
                //case "RightDrawer":
                //    OverlayService.ShowDrawer(BuildDrawerContent("右侧抽屉（Right）"), DrawerPlacement.Right);
                //    break;
                //case "TopDrawer":
                //    OverlayService.ShowDrawer(BuildDrawerContent("顶部抽屉（Top）"), DrawerPlacement.Top);
                //    break;
                //case "BottomDrawer":
                //    OverlayService.ShowDrawer(BuildDrawerContent("底部抽屉（Bottom）"), DrawerPlacement.Bottom);
                //    break;
                //case "Dialog":
                //    OverlayService.ShowDialog(BuildSimpleDialog("File 操作", "点击了 SplitButton 左侧主按钮。"));
                    break;
                default:
                    break;
            }
        }
        private UIElement BuildSimpleDialog(string title, string message)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });
            panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18) });

            var okBtn = new System.Windows.Controls.Button
            {
                Content = "确定",
                HorizontalAlignment = HorizontalAlignment.Right,
                Padding = new Thickness(16, 6, 16, 6)
            };
            okBtn.Command = new RelayCommand(() => AyuToast.Info("微信提示", "微信提示"));
            panel.Children.Add(okBtn);
            return panel;
        }

        private UIElement BuildDrawerContent(string title)
        {
            var dock = new DockPanel { Margin = new Thickness(18) };
            var closeBtn = new System.Windows.Controls.Button
            {
                Content = "关闭抽屉",
                HorizontalAlignment = HorizontalAlignment.Right,
                Padding = new Thickness(12, 6, 12, 6)
            };
            closeBtn.Command = new RelayCommand(() => AyuToast.Info("微信提示", "微信提示"));

            DockPanel.SetDock(closeBtn, Dock.Bottom);
            dock.Children.Add(closeBtn);
            dock.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold
            });
            return dock;
        }
        private void OnTagLoaded(object sender, RoutedEventArgs e)
        {

        }

        private void OnTabItemLoaded(object sender, RoutedEventArgs e)
        {

        }
        private void OnToggleSegmentOrientation(object sender, RoutedEventArgs e)
        {

        }

        private void ResetView_Click(object sender, RoutedEventArgs e)
        {
            RadarView.ResetView();
        }

        private void BtnLoadDbc_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "DBC 文件 (*.dbc)|*.dbc|所有文件 (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    AyuContainer.Default.Resolve<MainWindowViewModel>().DbcVM.LoadDbcFromFile(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载 DBC 失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void TxtLog_TextChanged(object sender, TextChangedEventArgs e)
        {
            TxtLog.ScrollToEnd();
        }
    }

    [ValueConversion(typeof(bool), typeof(string))]
    public class UserToAvatarConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isUser = (bool)value;
            return isUser ? "我" : "AI";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
