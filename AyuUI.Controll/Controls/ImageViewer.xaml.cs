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
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AyuUI.Controll.Controls
{
    /// <summary>
    /// ImageViewer.xaml 的交互逻辑
    /// </summary>
    public partial class ImageViewer : UserControl
    {
        // 拖拽相关变量
        private bool _isDragging = false;
        private Point _lastMousePosition;

        public ImageViewer()
        {
            InitializeComponent();
        }

        #region 1. 文件导入

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp;*.gif|所有文件|*.*",
                Title = "选择要预览的图片"
            };

            if (dialog.ShowDialog() == true)
            {
                LoadImage(dialog.FileName);
            }
        }

        public void LoadImage(string filePath)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
                // 核心：使用 OnLoad 可以让 WPF 立即加载图片并释放文件句柄，防止图片文件被占用
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                DisplayImage.Source = bitmap;
                ResetTransform(); // 加载新图时重置状态
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region 2. 旋转与按钮缩放

        private void BtnZoomIn_Click(object sender, RoutedEventArgs e) => ZoomByCenter(1.2);
        private void BtnZoomOut_Click(object sender, RoutedEventArgs e) => ZoomByCenter(1 / 1.2);

        private void BtnRotateLeft_Click(object sender, RoutedEventArgs e) => ImgRotate.Angle -= 90;
        private void BtnRotateRight_Click(object sender, RoutedEventArgs e) => ImgRotate.Angle += 90;

        private void BtnReset_Click(object sender, RoutedEventArgs e) => ResetTransform();

        private void ResetTransform()
        {
            ImgScale.ScaleX = 1;
            ImgScale.ScaleY = 1;
            ImgRotate.Angle = 0;
            ImgTranslate.X = 0;
            ImgTranslate.Y = 0;
        }

        // 针对工具栏按钮的以中心点缩放
        private void ZoomByCenter(double ratio)
        {
            if (DisplayImage.Source == null) return;
            double newScale = ImgScale.ScaleX * ratio;
            if (newScale > 0.05 && newScale < 50) // 限制缩放边界
            {
                ImgScale.ScaleX = newScale;
                ImgScale.ScaleY = newScale;
            }
        }

        #endregion

        #region 3. 鼠标交互 (滚轮中心缩放、拖拽平移)

        private void ImageContainer_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (DisplayImage.Source == null) return;

            // 获取鼠标在容器中的坐标
            Point mousePos = e.GetPosition(ImageContainer);

            // 滚轮向上放大，向下缩小
            double zoomFactor = e.Delta > 0 ? 1.15 : 1 / 1.15;
            double newScale = ImgScale.ScaleX * zoomFactor;

            if (newScale > 0.05 && newScale < 50)
            {
                // 核心算法：围绕鼠标中心点缩放
                // 1. 计算鼠标相对于容器中心点的偏移量
                double offsetX = mousePos.X - ImageContainer.ActualWidth / 2;
                double offsetY = mousePos.Y - ImageContainer.ActualHeight / 2;

                // 2. 更新平移矩阵，抵消缩放带来的位移，让鼠标中心点保持不动
                ImgTranslate.X -= offsetX * (zoomFactor - 1);
                ImgTranslate.Y -= offsetY * (zoomFactor - 1);

                // 3. 应用新的缩放比例
                ImgScale.ScaleX = newScale;
                ImgScale.ScaleY = newScale;
            }
        }

        private void ImageContainer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DisplayImage.Source == null) return;

            _isDragging = true;
            _lastMousePosition = e.GetPosition(ImageContainer);
            ImageContainer.CaptureMouse(); // 捕获鼠标，防止快速拖动时鼠标移出控件导致丢失事件
            Cursor = Cursors.Hand;         // 改变光标为手型
        }

        private void ImageContainer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isDragging = false;
            ImageContainer.ReleaseMouseCapture();
            Cursor = Cursors.Arrow;
        }

        private void ImageContainer_MouseLeave(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                ImageContainer.ReleaseMouseCapture();
                Cursor = Cursors.Arrow;
            }
        }

        private void ImageContainer_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                Point currentPos = e.GetPosition(ImageContainer);
                // 计算鼠标移动的位移差
                Vector delta = currentPos - _lastMousePosition;

                // 更新平移坐标
                ImgTranslate.X += delta.X;
                ImgTranslate.Y += delta.Y;

                _lastMousePosition = currentPos;
            }
        }

        #endregion
    }
}
