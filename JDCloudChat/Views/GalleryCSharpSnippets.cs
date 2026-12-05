using System;
using System.Collections.Generic;

namespace JDCloudChat.Views
{
    /// <summary>
    /// Gallery 各示例对应的后台代码用法，按 README 的功能说明整理。
    /// </summary>
    internal static class GalleryCSharpSnippets
    {
        private static readonly Dictionary<string, string> Snippets =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["UsageGuide"] = J(
                    "// 1. App.xaml 合并主题资源",
                    "// <ResourceDictionary Source=\"pack://application:,,,/AyuUI.Controll;component/Themes/GenericTheme.xaml\" />",
                    "",
                    "// 2. ViewModel 继承 ViewModelBase，属性使用 SetProperty",
                    "public class GalleryViewModel : ViewModelBase",
                    "{",
                    "    private bool _isOn;",
                    "    public bool IsOn",
                    "    {",
                    "        get => _isOn;",
                    "        set => SetProperty(ref _isOn, value);",
                    "    }",
                    "}",
                    "",
                    "// 3. 通过容器解析服务",
                    "var vm = AyuContainer.Default.Resolve<GalleryViewModel>();"),

                ["UsageColor"] = J(
                    "// 读取 GenericTheme.xaml 中的主题画刷",
                    "var primary = (Brush)Application.Current.FindResource(\"PrimaryBrush\");",
                    "var surface = (Brush)Application.Current.FindResource(\"SurfaceGrayBrush\");",
                    "",
                    "// 自定义画刷建议 Freeze，避免跨线程访问开销",
                    "var accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#2196F3\"));",
                    "accent.Freeze();"),

                ["AyuIcon"] = J(
                    "using AyuUI.Controll.Controls.PackIcon;",
                    "",
                    "// 内置图标",
                    "icon.Kind = AyuIconKind.Home;",
                    "icon.Width = 20;",
                    "icon.Height = 20;",
                    "icon.Foreground = (Brush)FindResource(\"PrimaryBrush\");",
                    "",
                    "// 自定义 SVG 路径（与 Kind 二选一，PathData 优先）",
                    "icon.PathData = \"M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z\";"),

                ["AyuNavigationMenu"] = J(
                    "using System.Windows.Media;",
                    "",
                    "public ObservableCollection<NavigationItem> MenuItems { get; }",
                    "    = new ObservableCollection<NavigationItem>();",
                    "",
                    "private NavigationItem _selectedMenuItem;",
                    "public NavigationItem SelectedMenuItem",
                    "{",
                    "    get => _selectedMenuItem;",
                    "    set => SetProperty(ref _selectedMenuItem, value);",
                    "}",
                    "",
                    "MenuItems.Add(new NavigationItem",
                    "{",
                    "    Id = \"home\",",
                    "    Title = \"首页概览\",",
                    "    IconData = Geometry.Parse(\"M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z\"),",
                    "    Command = new RelayCommand(() => Navigate(\"home\"))",
                    "});"),

                ["AyuToggleSwitch"] = J(
                    "private bool _isToggleOn = true;",
                    "public bool IsToggleOn",
                    "{",
                    "    get => _isToggleOn;",
                    "    set => SetProperty(ref _isToggleOn, value);",
                    "}",
                    "",
                    "// XAML：IsChecked=\"{Binding IsToggleOn, Mode=TwoWay}\"",
                    "// 事件方式：toggle.Checked += (s, e) => IsToggleOn = true;",
                    "//           toggle.Unchecked += (s, e) => IsToggleOn = false;"),

                ["AyuStateIndicator"] = J(
                    "private IndicatorState _state = IndicatorState.Idle;",
                    "public IndicatorState State",
                    "{",
                    "    get => _state;",
                    "    set => SetProperty(ref _state, value);",
                    "}",
                    "",
                    "// 设备上报后更新状态",
                    "State = IndicatorState.Error;",
                    "indicator.Label = \"急停报警\";",
                    "indicator.IndicatorSize = 14;"),

                ["StepBar"] = J(
                    "using System.Windows.Media;",
                    "",
                    "public ObservableCollection<StepModel> Steps { get; }",
                    "    = new ObservableCollection<StepModel>();",
                    "",
                    "private int _stepIndex;",
                    "public int StepIndex",
                    "{",
                    "    get => _stepIndex;",
                    "    set => SetProperty(ref _stepIndex, value);",
                    "}",
                    "",
                    "Steps.Add(new StepModel",
                    "{",
                    "    Title = \"上传\",",
                    "    IconData = Geometry.Parse(\"M5,20H19V18H5M19,9H15V3H9V9H5L12,16L19,9Z\"),",
                    "    Status = StepStatus.Process",
                    "});"),

                ["Timeline"] = J(
                    "public ObservableCollection<TimelineItem> TimelineItems { get; }",
                    "    = new ObservableCollection<TimelineItem>();",
                    "",
                    "TimelineItems.Add(new TimelineItem",
                    "{",
                    "    Title = \"创建订单\",",
                    "    TimeLine = \"09:20\",",
                    "    Content = \"订单已创建，等待财务审核。\",",
                    "    IsLast = false",
                    "});",
                    "",
                    "// 最后一项设置 IsLast = true，隐藏下半段连接线"),

                ["Badge"] = J(
                    "// 数字超过 Max 时显示 N+",
                    "badge.Value = unreadCount;",
                    "badge.Max = 99;",
                    "badge.BadgeBackground = Brushes.Red;",
                    "",
                    "// 隐藏徽章",
                    "badge.Hidden = true;"),

                ["CardControl"] = J(
                    "var card = new CardControl",
                    "{",
                    "    Header = \"设备运行状态\",",
                    "    Footer = \"最后更新：\" + DateTime.Now.ToString(\"HH:mm\"),",
                    "    Content = new TextBlock { Text = \"设备运行正常\" }",
                    "};",
                    "",
                    "// 也可以直接绑定数据",
                    "card.Header = device.Name;",
                    "card.Footer = $\"温度 {device.Temperature:0.0}℃\";"),

                ["DrawerControl"] = J(
                    "private bool _isDrawerOpen;",
                    "public bool IsDrawerOpen",
                    "{",
                    "    get => _isDrawerOpen;",
                    "    set => SetProperty(ref _isDrawerOpen, value);",
                    "}",
                    "",
                    "OpenDrawerCommand = new RelayCommand(() => IsDrawerOpen = true);",
                    "CloseDrawerCommand = new RelayCommand(() => IsDrawerOpen = false);",
                    "",
                    "drawer.Placement = DrawerPlacement.Right;",
                    "drawer.PanelWidth = 340;"),

                ["MessageBox"] = J(
                    "using AyuUI.Controll.Dialogs;",
                    "",
                    "AyuMessageBox.Info(\"配置已保存。\", \"提示\");",
                    "AyuMessageBox.Error(\"连接服务器失败。\", \"错误\");",
                    "",
                    "bool ok = AyuMessageBox.Confirm(\"确定删除？\", \"确认操作\");",
                    "if (ok) { Delete(); }",
                    "",
                    "string name = AyuMessageBox.Input(\"请输入项目名称\", \"新建项目\",",
                    "    \"例如：AyuUI\", \"JDCloudChat\");",
                    "",
                    "using (var loading = AyuMessageBox.ShowLoading(\"正在导出...\"))",
                    "{",
                    "    await ExportAsync();",
                    "    loading.UpdateMessage(\"正在写入文件...\");",
                    "}"),

                ["Toast"] = J(
                    "using AyuUI.Controll.Toasts;",
                    "",
                    "AyuToast.Success(\"内容已复制\", \"已复制\");",
                    "AyuToast.Info(\"有新版本可用\", \"更新提示\");",
                    "AyuToast.Warning(\"配置尚未保存\", \"警告\", 4, ToastPosition.TopRight);",
                    "AyuToast.Error(\"网络连接失败\", \"错误\", 5, ToastPosition.BottomRight);",
                    "",
                    "// 自定义位置、时长与点击回调",
                    "AyuToast.Show(\"更新提示\", \"有新版本可用\", ToastType.Info, 3,",
                    "    ToastPosition.TopRight, () => OpenUpdatePage());"),

                ["Loading"] = J(
                    "using AyuUI.Controll.Dialogs;",
                    "",
                    "// using 结束自动关闭遮罩",
                    "using (LoadingController loading = AyuMessageBox.ShowLoading(\"正在导出数据...\"))",
                    "{",
                    "    await ExportAsync();",
                    "    loading.UpdateMessage(\"正在写入文件...\");",
                    "    await WriteFileAsync();",
                    "}",
                    "AyuToast.Success(\"数据导出完成\", \"导出成功\");"),

                ["CodeViewer"] = J(
                    "using AyuUI.Controll.Controls;",
                    "",
                    "var codes = CodeViewer.GetSourceCodes(codeViewer);",
                    "codes.Add(new SourceCodeItem",
                    "{",
                    "    Header = \"Xaml\",",
                    "    Language = CodeLanguage.Xaml,",
                    "    Code = GalleryEmbeddedSources.MainWindowXaml",
                    "});",
                    "",
                    "codes.Add(new SourceCodeItem",
                    "{",
                    "    Header = \"CSharp\",",
                    "    Language = CodeLanguage.CSharp,",
                    "    Code = GalleryEmbeddedSources.MainWindowCSharp",
                    "});",
                    "",
                    "// 源码以嵌入资源打包，不依赖程序输出目录中的 .xaml/.cs 文件"),

                ["MarkdownViewer"] = J(
                    "using AyuUI.Controll.Controls;",
                    "",
                    "mdViewer.ViewMode = MarkdownViewMode.Both;",
                    "mdViewer.MarkdownText = \"# 标题\\n\\n正文\";",
                    "mdViewer.LoadFile(@\"D:\\docs\\guide.md\");",
                    "",
                    "// ViewMode: Both / EditorOnly / PreviewOnly"),

                ["ImageViewer"] = J(
                    "using AyuUI.Controll.Controls;",
                    "",
                    "imageViewer.LoadImage(@\"D:\\pictures\\demo.png\");",
                    "",
                    "// 控件内置导入、缩放、旋转、拖拽与适应窗口"),

                ["AutoPropertiesControl"] = J(
                    "using AyuUI.Controll.Controls;",
                    "",
                    "public DeviceSettings Device { get; } = new DeviceSettings();",
                    "props.SourceObject = Device;",
                    "",
                    "public class DeviceSettings",
                    "{",
                    "    public string DeviceName { get; set; } = \"Sensor-A01\";",
                    "    public bool IsActive { get; set; } = true;",
                    "    public int BaudRate { get; set; } = 9600;",
                    "    public double Threshold { get; set; } = 24.5;",
                    "}",
                    "",
                    "// bool -> CheckBox，enum -> ComboBox，其余 -> TextBox"),

                ["InteractiveChartControl"] = J(
                    "using AyuUI.Controll.Controls;",
                    "",
                    "public ObservableCollection<ChartDataPoint> ChartPoints { get; }",
                    "    = new ObservableCollection<ChartDataPoint>();",
                    "",
                    "private ChartDataPoint _selectedPoint;",
                    "public ChartDataPoint SelectedPoint",
                    "{",
                    "    get => _selectedPoint;",
                    "    set => SetProperty(ref _selectedPoint, value);",
                    "}",
                    "",
                    "ChartPoints.Add(new ChartDataPoint { X = 0, Y = 42, Label = \"采样 #1\" });",
                    "chart.SeriesType = ChartSeriesType.Curve;",
                    "chart.ShowGridLines = true;"),

                ["Framework"] = J(
                    "using AyuUI.Controll.IOC;",
                    "using AyuUI.Controll.IOC.Attributes;",
                    "using AyuUI.Controll.Messaging;",
                    "",
                    "[Service(ServiceLifetime.Singleton)]",
                    "public class ChatService : IChatService",
                    "{",
                    "    [Inject] public ILoggerService Logger { get; set; }",
                    "}",
                    "",
                    "var service = AyuContainer.Default.Resolve<IChatService>();",
                    "",
                    "AyuMessenger.Default.Publish(",
                    "    new DeviceStatusMessage(\"PLC-01\", \"运行正常\", 42.5),",
                    "    token: \"Gallery\");"),

                ["Button"] = J(
                    "public RelayCommand SaveCommand { get; }",
                    "    = new RelayCommand(() => Save());",
                    "",
                    "private void OnSaveClick(object sender, RoutedEventArgs e)",
                    "{",
                    "    AyuToast.Success(\"保存成功\", \"提示\");",
                    "}",
                    "",
                    "// XAML: <Button Content=\"保存\" Command=\"{Binding SaveCommand}\" />"),

                ["Inputs"] = J(
                    "private string _deviceName = \"AyuUI.Controll\";",
                    "public string DeviceName",
                    "{",
                    "    get => _deviceName;",
                    "    set => SetProperty(ref _deviceName, value);",
                    "}",
                    "",
                    "// XAML: <TextBox Text=\"{Binding DeviceName, UpdateSourceTrigger=PropertyChanged}\" />",
                    "//       <ComboBox ItemsSource=\"{Binding Devices}\" DisplayMemberPath=\"Name\" />"),

                ["Selection"] = J(
                    "private bool _autoSave = true;",
                    "public bool AutoSave",
                    "{",
                    "    get => _autoSave;",
                    "    set => SetProperty(ref _autoSave, value);",
                    "}",
                    "",
                    "private double _threshold = 60;",
                    "public double Threshold",
                    "{",
                    "    get => _threshold;",
                    "    set => SetProperty(ref _threshold, value);",
                    "}",
                    "",
                    "// XAML: <CheckBox IsChecked=\"{Binding AutoSave}\" />",
                    "//       <Slider Value=\"{Binding Threshold}\" Minimum=\"0\" Maximum=\"100\" />"),

                ["ListBox"] = J(
                    "public ObservableCollection<DeviceRow> Devices { get; }",
                    "    = new ObservableCollection<DeviceRow>();",
                    "",
                    "private DeviceRow _selectedDevice;",
                    "public DeviceRow SelectedDevice",
                    "{",
                    "    get => _selectedDevice;",
                    "    set => SetProperty(ref _selectedDevice, value);",
                    "}",
                    "",
                    "// XAML: ItemsSource=\"{Binding Devices}\"",
                    "//       SelectedItem=\"{Binding SelectedDevice, Mode=TwoWay}\""),

                ["TabControl"] = J(
                    "private int _selectedTabIndex;",
                    "public int SelectedTabIndex",
                    "{",
                    "    get => _selectedTabIndex;",
                    "    set => SetProperty(ref _selectedTabIndex, value);",
                    "}",
                    "",
                    "// XAML: <TabControl SelectedIndex=\"{Binding SelectedTabIndex}\">",
                    "//           <TabItem Header=\"概览\" />",
                    "//           <TabItem Header=\"详情\" />",
                    "//       </TabControl>"),

                ["DataGrid"] = J(
                    "public ObservableCollection<DeviceRow> Devices { get; }",
                    "    = new ObservableCollection<DeviceRow>();",
                    "",
                    "// XAML:",
                    "// <DataGrid ItemsSource=\"{Binding Devices}\" AutoGenerateColumns=\"False\">",
                    "//     <DataGridTextColumn Header=\"名称\" Binding=\"{Binding Name}\" />",
                    "//     <DataGridTextColumn Header=\"状态\" Binding=\"{Binding Status}\" />",
                    "// </DataGrid>")
            };

        public static string Get(string id)
        {
            return Snippets.TryGetValue(id, out string code) ? code : string.Empty;
        }

        private static string J(params string[] lines)
        {
            return string.Join(Environment.NewLine, lines);
        }
    }
}
