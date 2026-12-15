using AyuUI.Controll.Controls;
using JDCloudChat.Models;
using JDCloudChat.Models.ChibiAnimeStudio.Models;
using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JDCloudChat.Views
{
    /// <summary>
    /// RoiWindow.xaml 的交互逻辑
    /// </summary>
    public partial class RoiWindow : AyuWindow
    {
        public RoiWindow()
        {
            InitializeComponent();
            RoiCanvas.EditorStateChanged += delegate (RoiInteractionMode mode, bool isModifying)
            {
                BtnDraw.IsChecked = (mode == RoiInteractionMode.Draw);
                BtnSelect.IsChecked = (mode == RoiInteractionMode.Select);
                BtnModify.IsChecked = isModifying;

                string modeText;
                if (mode == RoiInteractionMode.Draw)
                    modeText = "绘制中：左键定起点 → 移动调整 → 右键完成";
                else if (isModifying)
                    modeText = "修改中：拖动绿色锚点/旋转 → 右键完成修改（Esc 或「取消修改」回滚）";
                else if (mode == RoiInteractionMode.Select)
                    modeText = "选中模式：点击图形用于抠图导出";
                else
                    modeText = "就绪（绘制/修改已完成）";

                Title = "WPF ROI 编辑器示例 - " + modeText;
            };

            RoiCanvas.CursorPixelChanged += delegate (Point pt, bool inside)
            {
                PixelInfoText.Text = inside
                    ? string.Format("像素坐标: ({0}, {1})", (int)Math.Floor(pt.X), (int)Math.Floor(pt.Y))
                    : string.Format("画布外: ({0:F1}, {1:F1})", pt.X, pt.Y);
            };

            RoiCanvas.SelectionChanged += delegate (RoiShapeData shape)
            {
                RoiShapeData infoShape = RoiCanvas.EditingShape ?? shape;
                if (infoShape == null)
                {
                    SelectedInfoText.Text = "未选中 ROI";
                    AngleBox.Text = "0";
                    return;
                }

                PixelBoundingBox b = infoShape.BoundingBoxPixels;
                AngleBox.Text = infoShape.RotationAngle.ToString("F1");

                string prefix = RoiCanvas.IsModifying ? "正在修改" : "已选中(抠图)";
                if (infoShape.Type == RoiToolType.Circle)
                {
                    SelectedInfoText.Text = string.Format("{0}: 圆/椭圆 Rx={1:F1}, Ry={2:F1}px | 旋转={3:F1}°",
                        prefix, infoShape.RadiusX, infoShape.RadiusY, infoShape.RotationAngle);
                }
                else if (infoShape.Type == RoiToolType.Crosshair)
                {
                    SelectedInfoText.Text = string.Format("{0}: 十字 臂长={1:F1}px | 旋转={2:F1}°",
                        prefix, infoShape.CrossSize, infoShape.RotationAngle);
                }
                else
                {
                    SelectedInfoText.Text = string.Format("{0}: {1} ({2}, {3}, {4}×{5}px) | 旋转={6:F1}°",
                        prefix, infoShape.Type, b.X, b.Y, b.Width, b.Height, infoShape.RotationAngle);
                }
            };
        }

        private void OnLoadImageClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.webp" };
            if (dlg.ShowDialog() == true) RoiCanvas.LoadImage(dlg.FileName);
        }

        private void OnCreateSampleImageClick(object sender, RoutedEventArgs e)
        {
            const int w = 640, h = 480;
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42), 45), null, new Rect(0, 0, w, h));
                dc.DrawEllipse(Brushes.DodgerBlue, new Pen(Brushes.White, 2), new Point(320, 240), 120, 90);
            }
            RenderTargetBitmap rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);

            string path = Path.Combine(Path.GetTempPath(), "roi_sample.png");
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (FileStream fs = File.Create(path)) enc.Save(fs);
            RoiCanvas.LoadImage(path);
        }

        private void OnToolChanged(object sender, SelectionChangedEventArgs e)
        {
            ComboBoxItem item = ToolCombo.SelectedItem as ComboBoxItem;
            RoiToolType tool;
            if (RoiCanvas != null && item != null && item.Tag != null && Enum.TryParse(item.Tag.ToString(), out tool))
                RoiCanvas.CurrentTool = tool;
        }

        private void OnDrawToggleClick(object sender, RoutedEventArgs e)
        {
            if (BtnDraw.IsChecked == true) RoiCanvas.BeginDraw();
            else RoiCanvas.CancelDraw();
        }

        private void OnCancelDrawClick(object sender, RoutedEventArgs e)
        {
            RoiCanvas.CancelDraw();
        }

        private void OnSelectToggleClick(object sender, RoutedEventArgs e)
        {
            if (BtnSelect.IsChecked == true) RoiCanvas.EnterSelectMode();
            else RoiCanvas.UnselectAll();
        }

        private void OnUnselectClick(object sender, RoutedEventArgs e)
        {
            RoiCanvas.UnselectAll();
        }

        private void OnModifyToggleClick(object sender, RoutedEventArgs e)
        {
            if (BtnModify.IsChecked == true) RoiCanvas.BeginModify();
            else RoiCanvas.CommitModify();
        }

        private void OnCancelModifyClick(object sender, RoutedEventArgs e)
        {
            RoiCanvas.CancelModify();
        }

        private void OnDeleteClick(object sender, RoutedEventArgs e)
        {
            RoiCanvas.DeleteSelectedShape();
        }

        private void OnClearAllClick(object sender, RoutedEventArgs e)
        {
            RoiCanvas.ClearAllShapes();
        }

        private void OnAngleKeyDown(object sender, KeyEventArgs e)
        {
            double angle;
            if (e.Key == Key.Enter && double.TryParse(AngleBox.Text, out angle))
                RoiCanvas.SetSelectedRotation(angle);
        }

        private void OnExportJsonClick(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "roi.json" };
            if (dlg.ShowDialog() == true) RoiCanvas.ExportToJsonFile(dlg.FileName);
        }

        private void OnImportJsonClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "JSON|*.json" };
            if (dlg.ShowDialog() == true) RoiCanvas.ImportFromJsonFile(dlg.FileName);
        }

        private void OnFitViewClick(object sender, RoutedEventArgs e)
        {
            RoiCanvas.FitToView();
        }

        private void OnExportMattingClick(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = "PNG|*.png", FileName = "roi_cutout.png" };
            if (dlg.ShowDialog() != true) return;
            try
            {
                PixelBoundingBox b = RoiCanvas.ExportSelectedMattingPng(dlg.FileName, cropToBoundingBox: true);
                MessageBox.Show(string.Format("已导出: ({0}, {1}, {2}×{3})", b.X, b.Y, b.Width, b.Height), "完成");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "提示"); }
        }
    }
}