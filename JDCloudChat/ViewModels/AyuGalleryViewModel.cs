using AyuUI.Controll.Commands;
using AyuUI.Controll.Controls;
using AyuUI.Controll.Dialogs;
using AyuUI.Controll.IOC.Attributes;
using AyuUI.Controll.Messaging;
using AyuUI.Controll.Toasts;
using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace JDCloudChat.ViewModels
{
    /// <summary>
    /// Gallery 左侧列表项：Id 同时用于匹配 Sample 数据模板（Sample_{Id}）。
    /// </summary>
    public class GalleryItem : ViewModelBase
    {
        private string _id = string.Empty;
        public string Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        private string _title = string.Empty;
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private string _category = "Custom";
        public string Category
        {
            get => _category;
            set => SetProperty(ref _category, value);
        }

        private string _xamlCode = string.Empty;
        public string XamlCode
        {
            get => _xamlCode;
            set => SetProperty(ref _xamlCode, value);
        }

        private string _csharpCode = string.Empty;
        public string CSharpCode
        {
            get => _csharpCode;
            set => SetProperty(ref _csharpCode, value);
        }
    }

    public class GalleryDemoRow
    {
        public string Name { get; set; }
        public string Value { get; set; }
        public string Status { get; set; }
    }

    [Service(ServiceLifetime.Singleton)]
    public class AyuGalleryViewModel : ViewModelBase
    {
        private string _searchText = string.Empty;
        private string _selectedCategory = "Custom";
        private GalleryItem _selectedItem;
        private int _selectedTabIndex;
        private bool _isToggleOn = true;
        private bool _isDrawerOpen;
        private int _stepIndex = 1;
        private string _messageStatus = "点击按钮体验各类对话框";
        private string _chartStatus = "点击图表数据点查看选中详情";
        private ChartDataPoint _selectedChartPoint;

        public AyuGalleryViewModel()
        {
            AllItems = new ObservableCollection<GalleryItem>();
            LoadItems();

            ItemsView = CollectionViewSource.GetDefaultView(AllItems);
            ItemsView.Filter = FilterItem;

            MenuItems = new ObservableCollection<NavigationItem>
            {
                new NavigationItem { Id = "home", Title = "首页概览", IconData = "M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z", IsSelected = true },
                new NavigationItem { Id = "device", Title = "设备监控", IconData = "M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M12,4A8,8 0 0,1 20,12A8,8 0 0,1 12,20A8,8 0 0,1 4,12A8,8 0 0,1 12,4Z" },
                new NavigationItem { Id = "recipe", Title = "配方管理", IconData = "M14,2H6A2,2 0 0,0 4,4V20A2,2 0 0,0 6,22H18A2,2 0 0,0 20,20V8L14,2M18,20H6V4H13V9H18V20Z" },
                new NavigationItem { Id = "settings", Title = "系统设置", IconData = "M12,8A4,4 0 0,1 16,12A4,4 0 0,1 12,16A4,4 0 0,1 8,12A4,4 0 0,1 12,8M12,2L14.4,4.4L17.6,3.6L18.4,6.8L21.6,7.6L20.8,10.8L23.2,13.2L20.8,15.6L21.6,18.8L18.4,19.6L17.6,22.8L14.4,22L12,24L9.6,22L6.4,22.8L5.6,19.6L2.4,18.8L3.2,15.6L0.8,13.2L3.2,10.8L2.4,7.6L5.6,6.8L6.4,3.6L9.6,4.4L12,2Z" }
            };
            SelectedMenuItem = MenuItems[0];

            Steps = new ObservableCollection<StepModel>
            {
                new StepModel { Title = "选择文件", IconData = Geometry.Parse("M10,4H4C2.89,4 2,4.89 2,6V18A2,2 0 0,0 4,20H20A2,2 0 0,0 22,18V8C22,6.89 21.1,6 20,6H12L10,4Z"), Status = StepStatus.Finish },
                new StepModel { Title = "上传", IconData = Geometry.Parse("M5,20H19V18H5M19,9H15V3H9V9H5L12,16L19,9Z"), Status = StepStatus.Process },
                new StepModel { Title = "完成", IconData = Geometry.Parse("M21,7L9,19L3.5,13.5L4.91,12.09L9,16.17L19.59,5.59L21,7Z"), Status = StepStatus.Wait }
            };

            TimelineItems = new ObservableCollection<TimelineItem>
            {
                new TimelineItem { Title = "创建订单", TimeLine = "09:20", Content = "订单已创建，等待财务审核。" },
                new TimelineItem { Title = "审核通过", TimeLine = "10:05", Content = "财务审核通过，进入仓库配货。" },
                new TimelineItem { Title = "仓库出库", TimeLine = "13:30", Content = "仓库完成拣货并交付物流。" },
                new TimelineItem { Title = "签收完成", TimeLine = "16:40", Content = "客户已签收，订单流程结束。", IsLast = true }
            };

            ChartPoints = new ObservableCollection<ChartDataPoint>();
            ResetChart();

            PropertyDemo = new DeviceSettings { DeviceName = "Sensor-A01", IsActive = true, BaudRate = 9600, Threshold = 24.5, Mode = DrawerPlacement.Right };
            SampleRows = new List<GalleryDemoRow>
            {
                new GalleryDemoRow { Name = "PLC-01", Value = "42.5 ℃", Status = "运行中" },
                new GalleryDemoRow { Name = "PLC-02", Value = "37.2 ℃", Status = "待机" },
                new GalleryDemoRow { Name = "Scanner-03", Value = "18.0 ℃", Status = "离线" },
                new GalleryDemoRow { Name = "Robot-04", Value = "51.6 ℃", Status = "报警" }
            };

            MarkdownSample = "# AyuUI MarkdownViewer\n\n基于 **Markdig + MdXaml** 的预览与编辑控件。\n\n- 支持 GFM 表格、任务列表、代码块\n- `ViewMode` 可选 `Both` / `EditorOnly` / `PreviewOnly`\n\n```csharp\nAyuToast.Success(\"Markdown 渲染成功\");\n```";

            ShowInfoCommand = new RelayCommand(() => AyuMessageBox.Info("这是一条信息提示，用于展示 AyuMessageBox.Info。", "系统提示"));
            ShowErrorCommand = new RelayCommand(() => AyuMessageBox.Error("无法连接到服务器，请检查网络。", "操作异常"));
            ShowConfirmCommand = new RelayCommand(() =>
            {
                bool ok = AyuMessageBox.Confirm("确定要删除选中的记录吗？此操作不可撤销。", "确认操作");
                MessageStatus = ok ? "已确认删除。" : "已取消删除。";
            });
            ShowInputCommand = new RelayCommand(() =>
            {
                string value = AyuMessageBox.Input("请输入项目名称", "新建项目", "例如：AyuUI", "JDCloudChat");
                MessageStatus = value == null ? "输入已取消。" : "输入内容：" + value;
            });
            ShowLoadingCommand = new AsyncRelayCommand(async () =>
            {
                using (LoadingController loading = AyuMessageBox.ShowLoading("正在导出数据..."))
                {
                    await Task.Delay(1200);
                    loading.UpdateMessage("正在写入文件...");
                    await Task.Delay(1200);
                }
                AyuToast.Success("数据导出完成", "导出成功");
            });

            ToastSuccessCommand = new RelayCommand(() => AyuToast.Success("内容已复制到剪贴板", "已复制"));
            ToastInfoCommand = new RelayCommand(() => AyuToast.Info("有新版本可用，可在设置中更新", "更新提示"));
            ToastWarningCommand = new RelayCommand(() => AyuToast.Warning("当前配置尚未保存，离开将丢失修改", "警告", 4, ToastPosition.TopRight));
            ToastErrorCommand = new RelayCommand(() => AyuToast.Error("网络连接失败，请稍后重试", "错误", 5, ToastPosition.BottomRight));

            OpenDrawerCommand = new RelayCommand(() => IsDrawerOpen = true);
            CloseDrawerCommand = new RelayCommand(() => IsDrawerOpen = false);
            NextStepCommand = new RelayCommand(() => StepIndex = Math.Min(Steps.Count - 1, StepIndex + 1));
            PreviousStepCommand = new RelayCommand(() => StepIndex = Math.Max(0, StepIndex - 1));
            AppendChartCommand = new RelayCommand(AppendChartPoint);
            ResetChartCommand = new RelayCommand(ResetChart);
            PublishMessageCommand = new RelayCommand(() => AyuMessenger.Default.Publish(new DeviceStatusMessage("PLC-01", "运行正常", 42.5), "Gallery"));
            PublishBackgroundMessageCommand = new RelayCommand(() => Task.Run(() => AyuMessenger.Default.Publish(new DeviceStatusMessage("Scanner-03", "扫描完成", 31.8), "Gallery")));

            AyuMessenger.Default.Subscribe<DeviceStatusMessage>(this, "Gallery", msg =>
            {
                MessageStatus = string.Format("收到 {0}：{1}，温度 {2:0.0}℃", msg.DeviceName, msg.Status, msg.Temperature);
            }, ThreadOption.UIThread);

            SelectedItem = AllItems.FirstOrDefault();
            Assembly asm = typeof(AyuUI.Controll.Controls.BaseWindow).Assembly;
            var v = asm.GetName().Version;
            Version = $"{v?.Major}.{v?.Minor}.{v?.Build}";
        }

        public ObservableCollection<GalleryItem> AllItems { get; }
        public ICollectionView ItemsView { get; }

        public ObservableCollection<NavigationItem> MenuItems { get; }
        public ObservableCollection<StepModel> Steps { get; }
        public ObservableCollection<TimelineItem> TimelineItems { get; }
        public ObservableCollection<ChartDataPoint> ChartPoints { get; }
        public List<GalleryDemoRow> SampleRows { get; }
        public DeviceSettings PropertyDemo { get; }
        public string MarkdownSample { get; }

        public RelayCommand ShowInfoCommand { get; }
        public RelayCommand ShowErrorCommand { get; }
        public RelayCommand ShowConfirmCommand { get; }
        public RelayCommand ShowInputCommand { get; }
        public AsyncRelayCommand ShowLoadingCommand { get; }
        public RelayCommand ToastSuccessCommand { get; }
        public RelayCommand ToastInfoCommand { get; }
        public RelayCommand ToastWarningCommand { get; }
        public RelayCommand ToastErrorCommand { get; }
        public RelayCommand OpenDrawerCommand { get; }
        public RelayCommand CloseDrawerCommand { get; }
        public RelayCommand NextStepCommand { get; }
        public RelayCommand PreviousStepCommand { get; }
        public RelayCommand AppendChartCommand { get; }
        public RelayCommand ResetChartCommand { get; }
        public RelayCommand PublishMessageCommand { get; }
        public RelayCommand PublishBackgroundMessageCommand { get; }

        private string version = "1.0.0";

        public string Version
        {
            get { return version; }
            set { SetProperty(ref version, value); }
        }
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ItemsView.Refresh();
                    EnsureSelection();
                }
            }
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    OnPropertyChanged("IsCustomCategory");
                    OnPropertyChanged("IsBasicCategory");
                    ItemsView.Refresh();
                    EnsureSelection();
                }
            }
        }

        public bool IsCustomCategory
        {
            get => SelectedCategory == "Custom";
            set { if (value) SelectedCategory = "Custom"; }
        }

        public bool IsBasicCategory
        {
            get => SelectedCategory == "Basic";
            set { if (value) SelectedCategory = "Basic"; }
        }

        public GalleryItem SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (SetProperty(ref _selectedItem, value))
                    SelectedTabIndex = 0;
            }
        }

        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        public bool IsToggleOn
        {
            get => _isToggleOn;
            set => SetProperty(ref _isToggleOn, value);
        }

        public bool IsDrawerOpen
        {
            get => _isDrawerOpen;
            set => SetProperty(ref _isDrawerOpen, value);
        }

        public int StepIndex
        {
            get => _stepIndex;
            set => SetProperty(ref _stepIndex, value);
        }

        public NavigationItem SelectedMenuItem { get; set; }

        public string MessageStatus
        {
            get => _messageStatus;
            set => SetProperty(ref _messageStatus, value);
        }

        public string ChartStatus
        {
            get => _chartStatus;
            set => SetProperty(ref _chartStatus, value);
        }

        public ChartDataPoint SelectedChartPoint
        {
            get => _selectedChartPoint;
            set
            {
                if (SetProperty(ref _selectedChartPoint, value) && value != null)
                    ChartStatus = string.Format("已选中 X={0}，Y={1}，标签：{2}", value.X, value.Y, value.Label);
            }
        }
        private Dock _currentPlacement = Dock.Left;
        public Dock CurrentPlacement
        {
            get => _currentPlacement;
            set { _currentPlacement = value; OnPropertyChanged(); }
        }
        private bool FilterItem(object obj)
        {
            GalleryItem item = obj as GalleryItem;
            if (item == null) return false;
            if (item.Category != SelectedCategory) return false;

            if (!string.IsNullOrWhiteSpace(SearchText))
                return item.Title.IndexOf(SearchText.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;

            return true;
        }

        private void EnsureSelection()
        {
            if (SelectedItem != null && ItemsView.Contains(SelectedItem)) return;
            SelectedItem = ItemsView.Cast<GalleryItem>().FirstOrDefault();
        }

        private void ResetChart()
        {
            ChartPoints.Clear();
            double[] values = { 18, 32, 28, 64, 52, 79, 45, 60 };
            for (int i = 0; i < values.Length; i++)
            {
                ChartPoints.Add(new ChartDataPoint { X = i, Y = values[i], Label = "采样 #" + (i + 1) });
            }
            ChartStatus = "点击图表数据点查看选中详情";
            SelectedChartPoint = null;
        }

        private void AppendChartPoint()
        {
            var random = new Random();
            ChartDataPoint last = ChartPoints.LastOrDefault();
            double nextX = last == null ? 0 : last.X + 1;
            ChartPoints.Add(new ChartDataPoint { X = nextX, Y = random.Next(15, 95), Label = "采样 #" + (ChartPoints.Count + 1) });
            ChartStatus = "已追加 1 个数据点，共 " + ChartPoints.Count + " 个";
        }

        private void LoadItems()
        {
            Add("UsageGuide", "UsageGuide", "Custom",
                Join("<Window ...", "    xmlns:control=\"clr-namespace:AyuUI.Controll.Controls;assembly=AyuUI.Controll\">", "", "    <!-- 1. App.xaml 合并主题 -->", "    <!-- 2. 使用 control: 前缀放置控件 -->", "</Window>"),
                Join("// 1. App.xaml 中合并 GenericTheme.xaml", "// 2. 需要数据时继承 ViewModelBase，", "//    命令使用 RelayCommand / AsyncRelayCommand", "// 3. 通过 AyuContainer.Default 解析服务"));

            Add("UsageColor", "UsageColor", "Custom",
                Join("<Border Background=\"{StaticResource PrimaryBrush}\" />", "<Border Background=\"{StaticResource BlueAccentBrush}\" />", "<Border Background=\"{StaticResource SurfaceGrayBrush}\" />"),
                Join("// 主题画刷键", "PrimaryBrush       #5E35B1", "BlueAccentBrush    #2196F3", "SurfaceGrayBrush   #F5F7FA"));
            Add("AyuIcon", "AyuIcon", "Custom",
                Join("<icon:AyuIcon Kind=\"Home\" Width=\"20\" Height=\"20\" />", "<icon:AyuIcon Kind=\"UserAdd\" Width=\"20\" Height=\"20\" />", "<icon:AyuIcon Kind=\"Warning\" Foreground=\"#F59E0B\" />"),
                Join("using AyuUI.Controll.Controls.PackIcon;", "", "// Kind 或 PathData 二选一", "icon.Kind = AyuIconKind.CheckCircle;"));

            Add("AyuNavigationMenu", "AyuNavigationMenu", "Custom",
                Join("<control:AyuNavigationMenu Width=\"200\"", "    ItemsSource=\"{Binding MenuItems}\"", "    SelectedItem=\"{Binding SelectedMenuItem}\"", "    Position=\"Left\" />"),
                Join("public ObservableCollection<NavigationItem> MenuItems { get; }", "    = new ObservableCollection<NavigationItem>();", "", "// NavigationItem: Id / Title / IconData / IsSelected / Command"));

            Add("AyuToggleSwitch", "AyuToggleSwitch", "Custom",
                Join("<control:AyuToggleSwitch Width=\"64\" Height=\"28\"", "    OnText=\"ON\" OffText=\"OFF\"", "    CheckedBackground=\"#22C55E\"", "    IsChecked=\"{Binding IsToggleOn, Mode=TwoWay}\" />"),
                Join("// 本质是 ToggleButton，直接绑定 IsChecked", "private bool _isOn;", "public bool IsOn", "{", "    get => _isOn;", "    set => SetProperty(ref _isOn, value);", "}"));

            Add("AyuStateIndicator", "AyuStateIndicator", "Custom",
                Join("<control:AyuStateIndicator State=\"Running\" Label=\"运行中\" />", "<control:AyuStateIndicator State=\"Warning\" Label=\"温度预警\" />", "<control:AyuStateIndicator State=\"Error\" Label=\"急停报警\" />"),
                Join("// State: Offline / Idle / Running / Warning / Error", "indicator.State = IndicatorState.Warning;"));

            Add("StepBar", "StepBar", "Custom",
                Join("<control:StepBar ActiveIndex=\"{Binding StepIndex, Mode=TwoWay}\"", "    DisplayMode=\"HorizontalIcon\"", "    ItemsSource=\"{Binding Steps}\" />"),
                Join("steps.Add(new StepModel", "{", "    Title = \"上传\",", "    IconData = Geometry.Parse(iconPath),", "    Status = StepStatus.Process", "});"));

            Add("Timeline", "Timeline", "Custom",
                Join("<control:Timeline ItemsSource=\"{Binding TimelineItems}\" />"),
                Join("TimelineItems.Add(new TimelineItem", "{", "    Title = \"创建订单\",", "    TimeLine = \"09:20\",", "    Content = \"订单已创建。\",", "    IsLast = false", "});"));

            Add("Badge", "Badge", "Custom",
                Join("<control:Badge Value=\"12\" Max=\"99\"",
                     "    BadgeBackground=\"#DC2626\">",
                     "    <Button Content=\"消息\" Width=\"88\" Height=\"32\" />",
                     "</control:Badge>"),
                Join("badge.Value = unreadCount;",
                     "badge.Max = 99;",
                     "badge.BadgeBackground = Brushes.Red;"));

            Add("CardControl", "CardControl", "Custom",
                Join("<control:CardControl Header=\"运行状态\"", "    Footer=\"最后更新：10:24\">", "    <TextBlock Text=\"设备运行正常\" />", "</control:CardControl>"),
                Join("// Header / Content / Footer 三个区域", "card.Header = \"运行状态\";", "card.Footer = DateTime.Now.ToString();"));

            Add("DrawerControl", "DrawerControl", "Custom",
                Join("<control:DrawerControl IsOpen=\"{Binding IsDrawerOpen, Mode=TwoWay}\"", "    Placement=\"Right\" Title=\"筛选条件\" PanelWidth=\"360\">", "    <StackPanel Margin=\"16\">", "        <TextBlock Text=\"抽屉内容\" />", "    </StackPanel>", "</control:DrawerControl>"),
                Join("// 支持 Left / Right / Top / Bottom", "drawer.IsOpen = true;", "drawer.Placement = DrawerPlacement.Left;"));

            Add("MessageBox", "MessageBox", "Custom",
                Join("AyuMessageBox.Info(\"保存成功\", \"提示\");",
                     "AyuMessageBox.Error(\"连接失败\", \"错误\");",
                     "bool ok = AyuMessageBox.Confirm(\"确定删除？\", \"确认操作\");",
                     "string name = AyuMessageBox.Input(\"请输入名称\", \"新建项目\");",
                     "using (var loading = AyuMessageBox.ShowLoading(\"正在导出...\"))",
                     "{",
                     "    await ExportAsync();",
                     "}"),
                Join("using AyuUI.Controll.Dialogs;", "",
                     "AyuMessageBox.Info(\"配置已保存。\", \"提示\");",
                     "if (AyuMessageBox.Confirm(\"确定删除？\", \"确认操作\")) { Delete(); }",
                     "string value = AyuMessageBox.Input(\"请输入项目名称\", \"新建项目\",",
                     "    \"例如：AyuUI\", \"JDCloudChat\");"));

            Add("Toast", "Toast", "Custom",
                Join("AyuToast.Success(\"内容已复制\", \"已复制\");", "AyuToast.Warning(\"配置未保存\", \"警告\");", "AyuToast.Error(\"网络异常\", \"错误\", 5);"),
                Join("using AyuUI.Controll.Toasts;", "", "AyuToast.Success(message, title: \"成功\");", "AyuToast.Show(\"更新提示\", \"有新版本可用\", ToastType.Info, 3,", "              ToastPosition.TopRight, () => { /* 点击回调 */ });"));

            Add("Loading", "Loading", "Custom",
                Join("using (var loading = AyuMessageBox.ShowLoading(\"正在导出...\"))", "{", "    await ExportAsync();", "    loading.UpdateMessage(\"写入文件...\");", "}"),
                Join("using AyuUI.Controll.Dialogs;", "", "using (LoadingController loading = AyuMessageBox.ShowLoading(\"处理中...\"))", "{", "    await Task.Delay(1500);", "}"));

            Add("CodeViewer", "CodeViewer", "Custom",
                Join("<control:CodeViewer Header=\"示例\">", "    <control:CodeViewer.SourceCodes>", "        <control:SourceCodeItem Header=\"Xaml\" Language=\"Xaml\"", "            Code=\"{x:Static views:GalleryEmbeddedSources.MainWindowXaml}\" />", "    </control:CodeViewer.SourceCodes>", "    <TextBlock Text=\"Sample 实时预览\" />", "</control:CodeViewer>"),
                Join("// SourceCodes 是附加属性，必须写在 Content 之前", "// 源码通过嵌入资源提供，不复制到输出目录"));

            Add("MarkdownViewer", "MarkdownViewer", "Custom",
                Join("<control:MarkdownViewer FileName=\"README.md\"", "    ViewMode=\"Both\" />"),
                Join("mdViewer.MarkdownText = \"# 标题\\n\\n正文\";", "mdViewer.LoadFile(@\"D:\\docs\\guide.md\");"));

            Add("ImageViewer", "ImageViewer", "Custom",
                Join("<control:ImageViewer x:Name=\"ImageViewer\" />"),
                Join("// 支持导入、缩放、旋转、拖拽", "ImageViewer.LoadImage(@\"D:\\pictures\\demo.png\");"));

            Add("AutoPropertiesControl", "AutoPropertiesControl", "Custom",
                Join("<control:AutoPropertiesControl SourceObject=\"{Binding PropertyDemo}\"", "    Header=\"设备参数\" />"),
                Join("// 自动反射公共可读写属性", "// bool -> CheckBox，enum -> ComboBox，其余 -> TextBox", "props.SourceObject = device;"));

            Add("InteractiveChartControl", "InteractiveChartControl", "Custom",
                Join("<control:InteractiveChartControl Height=\"320\"", "    ChartTitle=\"CPU 实时负载\" SeriesType=\"Curve\"", "    XMin=\"0\" XMax=\"10\" XStep=\"2\"", "    YMin=\"0\" YMax=\"100\" YStep=\"20\"", "    ItemsSource=\"{Binding ChartPoints}\"", "    SelectedItem=\"{Binding SelectedChartPoint, Mode=TwoWay}\" />"),
                Join("// SeriesType: Line / Curve / Bar", "// 数据集实现 INotifyCollectionChanged 时自动重绘", "chart.SeriesType = ChartSeriesType.Bar;"));

            Add("Framework", "Framework", "Custom",
                Join("<ioc:Inject Type=\"{x:Type vm:MainViewModel}\" />", "", "AyuMessenger.Default.Publish(", "    new DeviceStatusMessage(\"PLC-01\", \"运行正常\", 42.5),", "    token: \"Gallery\");"),
                Join("[Service(ServiceLifetime.Singleton)]", "public class ChatService : IChatService", "{", "    [Inject] public ILoggerService Logger { get; set; }", "}", "", "var svc = AyuContainer.Default.Resolve<IChatService>();"));

            Add("Button", "Button", "Custom",
                Join("<Button Content=\"主要按钮\" Padding=\"16,8\" />", "<Button Content=\"次要按钮\" Padding=\"16,8\" />"),
                Join("public RelayCommand SaveCommand { get; }", "    = new RelayCommand(() => Save());", "", "// XAML: Command=\"{Binding SaveCommand}\""));

            Add("Inputs", "Inputs", "Custom",
                Join("<TextBox Text=\"{Binding DeviceName, UpdateSourceTrigger=PropertyChanged}\" />", "<PasswordBox />", "<ComboBox ItemsSource=\"{Binding MenuItems}\" DisplayMemberPath=\"Title\" />", "<DatePicker />"),
                Join("private string _deviceName = \"AyuUI.Controll\";", "public string DeviceName", "{", "    get => _deviceName;", "    set => SetProperty(ref _deviceName, value);", "}"));

            Add("Selection", "Selection", "Custom",
                Join("<CheckBox Content=\"启用自动保存\" IsChecked=\"{Binding AutoSave}\" />", "<RadioButton Content=\"选项 A\" IsChecked=\"True\" />", "<Slider Minimum=\"0\" Maximum=\"100\" Value=\"{Binding Threshold}\" />", "<ProgressBar Value=\"65\" Height=\"8\" />"),
                Join("private bool _autoSave = true;", "public bool AutoSave", "{", "    get => _autoSave;", "    set => SetProperty(ref _autoSave, value);", "}"));

            Add("ListBox", "ListBox", "Custom",
                Join("<ListBox ItemsSource=\"{Binding SampleRows}\"", "    DisplayMemberPath=\"Name\"", "    SelectedItem=\"{Binding SelectedRow, Mode=TwoWay}\" />"),
                Join("public ObservableCollection<GalleryDemoRow> Rows { get; }", "    = new ObservableCollection<GalleryDemoRow>();", "", "// XAML: ItemsSource=\"{Binding Rows}\""));

            Add("TabControl", "TabControl", "Custom",
                Join("<TabControl Style=\"{StaticResource UnderlineTabControlStyle}\"", "    SelectedIndex=\"{Binding SelectedTabIndex}\">", "    <TabItem Header=\"概览\" />", "    <TabItem Header=\"详情\" />", "</TabControl>"),
                Join("private int _selectedTabIndex;", "public int SelectedTabIndex", "{", "    get => _selectedTabIndex;", "    set => SetProperty(ref _selectedTabIndex, value);", "}"));

            Add("DataGrid", "DataGrid", "Custom",
                Join("<DataGrid ItemsSource=\"{Binding SampleRows}\"", "    AutoGenerateColumns=\"True\"", "    CanUserAddRows=\"False\" />"),
                Join("public ObservableCollection<GalleryDemoRow> Rows { get; }", "    = new ObservableCollection<GalleryDemoRow>();", "", "// XAML: ItemsSource=\"{Binding Rows}\""));

        }

        private void Add(string id, string title, string category, string xaml, string csharp)
        {
            AllItems.Add(new GalleryItem { Id = id, Title = title, Category = category, XamlCode = xaml, CSharpCode = csharp });
        }

        private static string Join(params string[] lines) => string.Join(Environment.NewLine, lines);
    }
}
