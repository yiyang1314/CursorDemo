using AyuUI.Controll.Commands;
using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AyuUI.Controll.Controls
{
    public enum DrawerPlacement
    {
        Left,
        Right,
        Top,
        Bottom
    }

    // 1. 分段选择器方向附加属性
    public static class SegmentHelper
    {
        public static readonly DependencyProperty OrientationProperty =
            DependencyProperty.RegisterAttached(
                "Orientation",
                typeof(Orientation),
                typeof(SegmentHelper),
                new PropertyMetadata(Orientation.Horizontal));

        public static void SetOrientation(DependencyObject element, Orientation value) =>
            element.SetValue(OrientationProperty, value);

        public static Orientation GetOrientation(DependencyObject element) =>
            (Orientation)element.GetValue(OrientationProperty);
    }

    // 2. 模态 Dialog 与 Drawer 统一调度器
    public class OverlayDialogService : ViewModelBase
    {
        private object? _dialogContent;
        public object? DialogContent
        {
            get => _dialogContent;
            set { _dialogContent = value; OnPropertyChanged(); }
        }

        private bool _isDialogOpen;
        public bool IsDialogOpen
        {
            get => _isDialogOpen;
            set { _isDialogOpen = value; OnPropertyChanged(); }
        }

        private object? _drawerContent;
        public object? DrawerContent
        {
            get => _drawerContent;
            set { _drawerContent = value; OnPropertyChanged(); }
        }

        private bool _isDrawerOpen;
        public bool IsDrawerOpen
        {
            get => _isDrawerOpen;
            set { _isDrawerOpen = value; OnPropertyChanged(); }
        }

        private DrawerPlacement _drawerPlacement = DrawerPlacement.Right;
        public DrawerPlacement DrawerPlacement
        {
            get => _drawerPlacement;
            set { _drawerPlacement = value; OnPropertyChanged(); }
        }

        public ICommand CloseActiveOverlayCommand { get; }

        public OverlayDialogService()
        {
            CloseActiveOverlayCommand = new RelayCommand(() =>
            {
                if (IsDialogOpen) CloseDialog();
                else if (IsDrawerOpen) CloseDrawer();
            });
        }

        public void ShowDialog(object content)
        {
            DialogContent = content;
            IsDialogOpen = true;
        }

        public void CloseDialog()
        {
            IsDialogOpen = false;
            DialogContent = null;
        }

        public void ShowDrawer(object content, DrawerPlacement placement = DrawerPlacement.Right)
        {
            DrawerPlacement = placement;
            DrawerContent = content;
            IsDrawerOpen = true;
        }

        public void CloseDrawer()
        {
            IsDrawerOpen = false;
        }
    }
}
