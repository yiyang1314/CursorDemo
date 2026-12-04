# CursorWpf

**CursorWpf 1.1.0** is a desktop IDE-style workspace prototype built with **WPF + .NET Framework 4.8 + MVVM**.

## Highlights
- Custom Windows title bar and app icon; three-column workspace (activity rail, explorer, AI chat, editor).
- Dark / Light palettes with high-contrast editor text.
- Local file/folder open, text editing and save; image preview; user profile popup.
- Chinese/English switching command foundation; help documentation.
- Local build/package scripts and GitHub Actions CI/release workflow.

> AI chat is explicitly a local UI demo in this version. No model endpoint is configured and no remote AI response is simulated as a real service.

## Requirements
- Windows 10/11
- Visual Studio 2019 or 2022 with .NET desktop development workload
- .NET Framework 4.8 Developer Pack / Targeting Pack
- Optional: Inno Setup 6 for the EXE installer

## Build and package
Run `Build\\build_all.bat`. It locates MSBuild via PATH, `vswhere.exe`, and common Visual Studio paths, then compiles Release, stages `Publish`, and creates `Release\\CursorWpf_V1.1.0.zip`. If Inno Setup 6 is installed, it also creates the EXE installer.

## GitHub CI and release
- Push/PR to `main`: Windows 2022 build + ZIP artifact.
- Push a version tag such as `v1.1.0`: build + ZIP + Inno Setup EXE + GitHub Release.
- Update `Build/version.txt` before tagging. The release filename convention is `CursorWpf_VX.x.x.zip` and `CursorWpf_VX.x.x.exe`.

## Project layout
- `CursorWpf.App/` WPF application, MVVM view model, services, themes and assets.
- `Docs/` requirements, architecture, usage and build documentation.
- `Build/` version and local build/package scripts.
- `Installer/` Inno Setup configuration.
- `.github/workflows/` CI and release automation.


## 安装包构建

项目现提供三种版本化发布产物：

- `CursorWpf_VX.X.X.zip`：便携 ZIP 包。
- `CursorWpf_VX.X.X.exe`：Inno Setup 安装程序。
- `CursorWpf_VX.X.X.msi`：WiX Toolset 5 Windows Installer，工程位于 `CursorWpf.MSI`。

本机一键构建请运行 `Build\build.bat`。MSI 构建需要 .NET 8 SDK；WPF 主程序仍以 .NET Framework 4.8 为目标。详细说明见 `Docs/MSI安装包构建与部署.md`。

---

# JDCloudChat 中的 AyuUI 控件库 Demo

> JDCloudChat 在原有 IDE 风格工作区之外，内置了一个完整的 AyuUI.Controll 控件库 Gallery，用于演示框架全部控件与推荐用法。
> 
> *Github 地址* ：***https://github.com/yiyang1314/CursorDemo.git***

## 1. 运行方式

1. 使用 Visual Studio 2019/2022 打开 `CursorDemo.sln`。
2. 将 `JDCloudChat` 设为启动项目（目标框架 .NET Framework 4.8）。
3. `JDCloudChat` 已通过项目引用依赖 `AyuUI.Controll`，无需额外安装 NuGet 包。
4. 启动后，在主窗口顶部页签中切换到 **控件库**。

> `AyuUI.Controll` 同时支持 `net48`、`net6.0-windows`、`net8.0-windows`；JDCloudChat 使用 `net48` 目标。

## 2. Gallery 交互说明

Gallery 页面位于 `Views/AyuGalleryView.xaml`，交互与参考界面一致：

- **左侧搜索框**：按控件名称实时过滤，输入即生效。
- **Custom / Basic 切换**：`Custom` 展示 AyuUI 自定义控件，`Basic` 展示经主题统一的基础控件。
- **控件列表**：点击任意菜单项，右侧同步更新。
- **右侧页签**：
  - `Sample`：实时可交互示例，直接实例化对应 `DataTemplate`。
  - `Xaml`：直接从 `AyuGalleryView.xaml` 中对应的 `DataTemplate` 源码提取真实 XAML（不是另写的示例片段），因此示例与文档始终一致。
  - `CSharp`：展示该示例对应的后台代码用法，内容集中在 `Views/GalleryCSharpSnippets.cs`。

相关文件：

| 文件 | 作用 |
| --- | --- |
| `Views/AyuGalleryView.xaml` | Gallery 布局、搜索/分类/列表、26 个 Sample 的 DataTemplate |
| `Views/AyuGalleryView.xaml.cs` | 选中项切换、XAML 源码提取、Sample 模板切换 |
| `ViewModels/AyuGalleryViewModel.cs` | 菜单数据、示例数据、命令与交互状态 |
| `Views/GalleryCSharpSnippets.cs` | 每个菜单项对应的后台代码用法 |
| `MainWindow.xaml` | 宿主主窗口，「控件库」页签入口 |

构建时会通过 `JDCloudChat.csproj` 中的 `CopyCodeViewerSources` 目标把 `Views/AyuGalleryView.xaml` 复制到输出目录，Xaml 页签运行时从该文件提取 DataTemplate 原文。

## 3. 控件清单

| 分类 | 菜单项 | 功能 |
| --- | --- | --- |
| Custom | UsageGuide | 框架安装、主题合并、IoC 与消息总线快速上手 |
| Custom | UsageColor | 主题色板与画刷资源键 |
| Custom | AyuIcon | 内置矢量图标与自定义 SVG Path |
| Custom | AyuNavigationMenu | 左/上/下三种位置的导航菜单 |
| Custom | AyuToggleSwitch | 开关控件 |
| Custom | AyuStateIndicator | 离线/待机/运行/警告/故障状态灯 |
| Custom | StepBar | 步骤条与步骤状态 |
| Custom | Timeline | 时间线/流程记录 |
| Custom | Badge | 数字与文本徽章 |
| Custom | CardControl | 三段式 Material 卡片 |
| Custom | DrawerControl | 四方向抽屉面板 |
| Custom | MessageBox | 信息/错误/确认/输入/加载对话框 |
| Custom | Toast | 六位置轻量通知 |
| Custom | Loading | 全局加载遮罩 |
| Custom | CodeViewer | 多页签源码查看器 |
| Custom | MarkdownViewer | Markdown 编辑与预览 |
| Custom | ImageViewer | 图片导入、缩放、旋转、拖拽 |
| Custom | AutoPropertiesControl | 反射生成属性编辑器 |
| Custom | InteractiveChartControl | 折线/曲线/柱状交互图表 |
| Custom | Framework | AyuContainer、AyuMessenger、RelayCommand |
| Basic | Button | 主题按钮样式 |
| Basic | Inputs | TextBox / PasswordBox / ComboBox / DatePicker |
| Basic | Selection | CheckBox / RadioButton / Slider / ProgressBar |
| Basic | ListBox | 列表与分段样式 |
| Basic | TabControl | 底部指示条页签 |
| Basic | DataGrid | 表格与主题样式 |

## 4. 各功能示例与用法

### 4.1 UsageGuide：快速开始

合并主题资源并声明命名空间：

```xml
<!-- App.xaml -->
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/AyuUI.Controll;component/Themes/GenericTheme.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

```xml
xmlns:control="clr-namespace:AyuUI.Controll.Controls;assembly=AyuUI.Controll"
```

ViewModel 继承 `ViewModelBase`，命令使用 `RelayCommand` / `AsyncRelayCommand`：

```csharp
public class GalleryViewModel : ViewModelBase
{
    private bool _isOn;
    public bool IsOn
    {
        get => _isOn;
        set => SetProperty(ref _isOn, value);
    }
}

var vm = AyuContainer.Default.Resolve<GalleryViewModel>();
```

### 4.2 UsageColor：主题色板

```xml
<Border Background="{StaticResource PrimaryBrush}" />
<Border Background="{StaticResource BlueAccentBrush}" />
<Border Background="{StaticResource SurfaceGrayBrush}" />
```

```csharp
var primary = (Brush)Application.Current.FindResource("PrimaryBrush");
var accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2196F3"));
accent.Freeze();
```

### 4.3 AyuIcon：图标

```xml
<icon:AyuIcon Kind="Home" Width="20" Height="20" />
<icon:AyuIcon PathData="M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z" />
```

```csharp
using AyuUI.Controll.Controls.PackIcon;

icon.Kind = AyuIconKind.Home;
icon.Foreground = (Brush)FindResource("PrimaryBrush");
```

### 4.4 AyuNavigationMenu：导航菜单

```xml
<control:AyuNavigationMenu Width="200"
                           ItemsSource="{Binding MenuItems}"
                           SelectedItem="{Binding SelectedMenuItem, Mode=TwoWay}"
                           Position="Left" />
```

```csharp
public ObservableCollection<NavigationItem> MenuItems { get; }
    = new ObservableCollection<NavigationItem>();

MenuItems.Add(new NavigationItem
{
    Id = "home",
    Title = "首页概览",
    IconData = Geometry.Parse("M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z"),
    Command = new RelayCommand(() => Navigate("home"))
});
```

### 4.5 AyuToggleSwitch：开关

```xml
<control:AyuToggleSwitch Width="64" Height="28"
                         OnText="ON" OffText="OFF"
                         CheckedBackground="#22C55E"
                         IsChecked="{Binding IsToggleOn, Mode=TwoWay}" />
```

```csharp
private bool _isToggleOn = true;
public bool IsToggleOn
{
    get => _isToggleOn;
    set => SetProperty(ref _isToggleOn, value);
}
```

### 4.6 AyuStateIndicator：状态灯

```xml
<control:AyuStateIndicator State="Running" Label="运行中" />
<control:AyuStateIndicator State="Warning" Label="温度预警" />
<control:AyuStateIndicator State="Error" Label="急停报警" IndicatorSize="14" />
```

`IndicatorState`：`Offline` / `Idle` / `Running` / `Warning` / `Error`。

```csharp
State = IndicatorState.Error;
indicator.Label = "急停报警";
```

### 4.7 StepBar：步骤条

```xml
<control:StepBar ActiveIndex="{Binding StepIndex, Mode=TwoWay}"
                 DisplayMode="HorizontalIcon"
                 ItemsSource="{Binding Steps}" />
```

```csharp
public ObservableCollection<StepModel> Steps { get; }
    = new ObservableCollection<StepModel>();

Steps.Add(new StepModel
{
    Title = "上传",
    IconData = Geometry.Parse("M5,20H19V18H5M19,9H15V3H9V9H5L12,16L19,9Z"),
    Status = StepStatus.Process
});
```

### 4.8 Timeline：时间线

```xml
<control:Timeline ItemsSource="{Binding TimelineItems}" />
```

```csharp
TimelineItems.Add(new TimelineItem
{
    Title = "创建订单",
    TimeLine = "09:20",
    Content = "订单已创建，等待财务审核。",
    IsLast = false
});
```

最后一项设置 `IsLast = true` 可隐藏下半段连接线。

### 4.9 Badge：徽章

```xml
<control:Badge Value="12" Max="99" BadgeBackground="#DC2626">
    <Button Content="消息" Width="96" Height="34" />
</control:Badge>
```

```csharp
badge.Value = unreadCount;
badge.Max = 99;
badge.BadgeBackground = Brushes.Red;
badge.Hidden = true;   // 隐藏徽章
```

### 4.10 CardControl：卡片

```xml
<control:CardControl Header="设备运行状态" Footer="最后更新：10:24">
    <TextBlock Text="设备运行正常" />
</control:CardControl>
```

```csharp
card.Header = "设备运行状态";
card.Footer = "最后更新：" + DateTime.Now.ToString("HH:mm");
card.Content = new TextBlock { Text = "设备运行正常" };
```

### 4.11 DrawerControl：抽屉

```xml
<control:DrawerControl IsOpen="{Binding IsDrawerOpen, Mode=TwoWay}"
                       Placement="Right"
                       Title="筛选条件"
                       PanelWidth="340">
    <StackPanel Margin="18">
        <TextBlock Text="抽屉内容" />
    </StackPanel>
</control:DrawerControl>
```

```csharp
private bool _isDrawerOpen;
public bool IsDrawerOpen
{
    get => _isDrawerOpen;
    set => SetProperty(ref _isDrawerOpen, value);
}

OpenDrawerCommand = new RelayCommand(() => IsDrawerOpen = true);
```

`DrawerPlacement`：`Left` / `Right` / `Top` / `Bottom`。

### 4.12 MessageBox：对话框

```csharp
using AyuUI.Controll.Dialogs;

AyuMessageBox.Info("配置已保存。", "提示");
AyuMessageBox.Error("连接服务器失败。", "错误");

bool ok = AyuMessageBox.Confirm("确定删除？", "确认操作");

string name = AyuMessageBox.Input("请输入项目名称", "新建项目",
    "例如：AyuUI", "JDCloudChat");

using (var loading = AyuMessageBox.ShowLoading("正在导出..."))
{
    await ExportAsync();
    loading.UpdateMessage("正在写入文件...");
}
```

### 4.13 Toast：轻量通知

```csharp
using AyuUI.Controll.Toasts;

AyuToast.Success("内容已复制", "已复制");
AyuToast.Warning("配置尚未保存", "警告", 4, ToastPosition.TopRight);
AyuToast.Error("网络连接失败", "错误", 5, ToastPosition.BottomRight);
```

`ToastPosition` 支持 `TopLeft` / `TopCenter` / `TopRight` / `BottomLeft` / `BottomCenter` / `BottomRight`。

### 4.14 Loading：加载遮罩

```csharp
using (LoadingController loading = AyuMessageBox.ShowLoading("正在导出数据..."))
{
    await ExportAsync();
    loading.UpdateMessage("正在写入文件...");
}
```

`using` 结束时自动关闭加载遮罩。

### 4.15 CodeViewer：源码查看器

```xml
<control:CodeViewer Header="示例">
    <control:CodeViewer.SourceCodes>
        <control:SourceCodeItem Header="Xaml" Language="Xaml" FilePath="./MainWindow.xaml" />
        <control:SourceCodeItem Header="CSharp" Language="CSharp" FilePath="./MainWindow.xaml.cs" />
    </control:CodeViewer.SourceCodes>
    <TextBlock Text="Sample 实时预览" />
</control:CodeViewer>
```

```csharp
var codes = CodeViewer.GetSourceCodes(codeViewer);
codes.Add(new SourceCodeItem
{
    Header = "Xaml",
    Language = CodeLanguage.Xaml,
    Code = File.ReadAllText(@"Views\AyuGalleryView.xaml")
});
```

> `SourceCodes` 是附加属性，XAML 中必须写在 `Content` 之前。

### 4.16 MarkdownViewer：Markdown

```xml
<control:MarkdownViewer MarkdownText="{Binding MarkdownSample}" ViewMode="PreviewOnly" />
```

```csharp
mdViewer.ViewMode = MarkdownViewMode.Both;
mdViewer.MarkdownText = "# 标题\n\n正文";
mdViewer.LoadFile(@"D:\docs\guide.md");
```

`ViewMode`：`Both` / `EditorOnly` / `PreviewOnly`。

### 4.17 ImageViewer：图片预览

```xml
<control:ImageViewer x:Name="ImageViewer" />
```

```csharp
ImageViewer.LoadImage(@"D:\pictures\demo.png");
```

控件内置导入、缩放、旋转、拖拽与适应窗口。

### 4.18 AutoPropertiesControl：属性编辑器

```xml
<control:AutoPropertiesControl SourceObject="{Binding PropertyDemo}" Header="设备参数" />
```

```csharp
public DeviceSettings Device { get; } = new DeviceSettings();
props.SourceObject = Device;

public class DeviceSettings
{
    public string DeviceName { get; set; } = "Sensor-A01";
    public bool IsActive { get; set; } = true;
    public int BaudRate { get; set; } = 9600;
    public double Threshold { get; set; } = 24.5;
}
```

`bool` 渲染为 CheckBox，`enum` 渲染为 ComboBox，其余类型渲染为 TextBox。

### 4.19 InteractiveChartControl：交互图表

```xml
<control:InteractiveChartControl Height="320"
                                 ChartTitle="CPU 实时负载"
                                 SeriesType="Curve"
                                 XMin="0" XMax="10" XStep="2"
                                 YMin="0" YMax="100" YStep="20"
                                 XUnit="" YUnit="%"
                                 SeriesBrush="#2563EB"
                                 ItemsSource="{Binding ChartPoints}"
                                 SelectedItem="{Binding SelectedChartPoint, Mode=TwoWay}" />
```

```csharp
public ObservableCollection<ChartDataPoint> ChartPoints { get; }
    = new ObservableCollection<ChartDataPoint>();

ChartPoints.Add(new ChartDataPoint { X = 0, Y = 42, Label = "采样 #1" });
chart.SeriesType = ChartSeriesType.Curve;
```

`SeriesType`：`Line` / `Curve` / `Bar`。数据集合变化会自动重绘。

### 4.20 Framework：IoC 与消息总线

```csharp
using AyuUI.Controll.IOC;
using AyuUI.Controll.IOC.Attributes;
using AyuUI.Controll.Messaging;

[Service(ServiceLifetime.Singleton)]
public class ChatService : IChatService
{
    [Inject] public ILoggerService Logger { get; set; }
}

var service = AyuContainer.Default.Resolve<IChatService>();

AyuMessenger.Default.Publish(
    new DeviceStatusMessage("PLC-01", "运行正常", 42.5),
    token: "Gallery");
```

```csharp
AyuMessenger.Default.Subscribe<DeviceStatusMessage>(this, "Gallery", msg =>
{
    MessageStatus = msg.DeviceName + "：" + msg.Status;
}, ThreadOption.UIThread);
```

### 4.21 Button：基础按钮

```xml
<Button Content="主要操作" Padding="18,8" Background="#2563EB"
        Foreground="White" BorderThickness="0" />
<Button Content="次要操作" Padding="18,8" />
```

```csharp
public RelayCommand SaveCommand { get; } = new RelayCommand(() => Save());
```

### 4.22 Inputs：输入控件

```xml
<TextBox Text="{Binding DeviceName, UpdateSourceTrigger=PropertyChanged}" />
<PasswordBox />
<ComboBox ItemsSource="{Binding MenuItems}" DisplayMemberPath="Title" />
<DatePicker />
```

```csharp
private string _deviceName = "AyuUI.Controll";
public string DeviceName
{
    get => _deviceName;
    set => SetProperty(ref _deviceName, value);
}
```

### 4.23 Selection：选择控件

```xml
<CheckBox Content="启用自动保存" IsChecked="{Binding AutoSave}" />
<Slider Minimum="0" Maximum="100" Value="{Binding Threshold}" />
<ProgressBar Value="65" Height="8" />
```

```csharp
private bool _autoSave = true;
public bool AutoSave
{
    get => _autoSave;
    set => SetProperty(ref _autoSave, value);
}
```

### 4.24 ListBox：列表

```xml
<ListBox ItemsSource="{Binding Devices}"
         DisplayMemberPath="Name"
         SelectedItem="{Binding SelectedDevice, Mode=TwoWay}"
         Style="{StaticResource SegmentedListBoxStyle}" />
```

```csharp
public ObservableCollection<DeviceRow> Devices { get; }
    = new ObservableCollection<DeviceRow>();
```

### 4.25 TabControl：页签

```xml
<TabControl Style="{StaticResource UnderlineTabControlStyle}"
            SelectedIndex="{Binding SelectedTabIndex}">
    <TabItem Header="概览" />
    <TabItem Header="详情" />
    <TabItem Header="设置" />
</TabControl>
```

```csharp
private int _selectedTabIndex;
public int SelectedTabIndex
{
    get => _selectedTabIndex;
    set => SetProperty(ref _selectedTabIndex, value);
}
```

### 4.26 DataGrid：表格

```xml
<DataGrid ItemsSource="{Binding SampleRows}"
          AutoGenerateColumns="True"
          CanUserAddRows="False" />
```

```csharp
public ObservableCollection<GalleryDemoRow> Rows { get; }
    = new ObservableCollection<GalleryDemoRow>();
```

## 5. 项目内扩展方式

新增一个 Gallery 示例只需两步：

1. 在 `Views/AyuGalleryView.xaml` 的资源中新增 `DataTemplate x:Key="Sample_YourId"`，Sample 页签会自动显示它。
2. 在 `ViewModels/AyuGalleryViewModel.LoadItems()` 中增加 `Add("YourId", "YourControl", "Custom", "...", "...")`。
3. 在 `Views/GalleryCSharpSnippets.cs` 的字典中补充 `["YourId"]` 对应的后台代码。

Xaml 页签无需额外维护，`AyuGalleryView.xaml.cs` 会在运行时从源文件中读取同名 `DataTemplate` 并原样展示。

> `Add` 的第 4 个参数（XAML 字符串）仅作为源文件不可用时的兜底文本；正常运行时会被对应 `DataTemplate` 的原文覆盖，因此请以模板源码为准。

## 6. 构建说明

- 常规构建：在 Visual Studio 中生成 `JDCloudChat`。
- 命令行（本仓库的 legacy WPF 兼容构建）：

```powershell
$root = (Get-Location).Path
$winfx = 'C:\Program Files\dotnet\sdk\10.0.401\Sdks\Microsoft.NET.Sdk.WindowsDesktop\targets\Microsoft.WinFX.targets'
dotnet msbuild JDCloudChat\JDCloudChat.csproj /t:Build /p:Configuration=Debug /p:Platform=AnyCPU `
  /p:IncludePackageReferencesDuringMarkupCompilation=false `
  "/p:CustomAfterMicrosoftCommonTargets=$root\Build\wpf-legacy.targets" `
  "/p:WpfSdkWinFXTargets=$winfx"
```

输出目录：`JDCloudChat\bin\Debug`。构建后会同时复制 `Views\AyuGalleryView.xaml` 到输出目录，供 Xaml 页签提取模板源码。
