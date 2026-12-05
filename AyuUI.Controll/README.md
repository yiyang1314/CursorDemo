# AyuUI.Controll

> 面向 WPF 桌面应用的轻量 UI 组件库：提供窗口外壳（CustomWindow / BaseWindow）、导航与状态控件、数据可视化、代码/Markdown/图片预览、Toast 与 MessageBox、IOC 容器、消息总线、MVVM 基础设施与一组通用 Helpers。

**文档范围**：本文档是控件库参考，覆盖安装引用、主题接入、控件属性/API、基础设施与库级排障。示例均可直接复制到 WPF 工程。

- 可运行的 Gallery 示例、界面操作与 26 个示例说明：[JDCloudChat/README.md](../JDCloudChat/README.md)
- 仓库结构、构建、安装包与 CI：[根 README](../README.md)

**阅读路径**：

- 第 1–4 节：定位、目标框架、引用方式、主题接入；
- 第 5–14 节：窗口、导航、反馈、布局、数据可视化与开发者工具控件；
- 第 15–17 节：MVVM、Helpers、命名空间对照；
- 第 18 节：常见编译与运行问题。

---

## 1. 框架定位

AyuUI.Controll 是一个**类库**（`OutputType=Library`），解决 WPF 应用里重复度最高的一层：

- 统一窗口外观与标题栏交互（四种标题栏风格的 `CustomWindow`、经典样式的 `BaseWindow`）；
- 常用交互控件（导航菜单、开关、状态指示灯、步骤条、抽屉、徽章、卡片、属性编辑器、图片预览）；
- 开发者工具型控件（代码块预览 `CodeViewer`、Markdown 阅读/编辑 `MarkdownViewer`、内置 150+ 矢量图标）；
- 应用级基础设施（IOC 容器与注解、消息总线、Toast、MessageBox、MVVM 基类、Helpers）。

不包含业务逻辑，也不强制 MVVM 框架；核心约束是：**所有控件都通过资源字典 `Themes/GenericTheme.xaml` 提供隐式样式**，宿主只需合并主题即可获得一致外观。

### 1.1 能力速览

| 分类 | 内容 |
| --- | --- |
| 窗口外壳 | `CustomWindow`（ModernTool / VisualStudio / MinimalEditor / ModernPortal 四种标题栏）、`BaseWindow` |
| 导航 | `AyuNavigationMenu`（Left / Top / Bottom）、`NavigationItem` |
| 状态与反馈 | `AyuStateIndicator`（Offline / Idle / Running / Warning / Error）、`AyuToggleSwitch`、`Badge`、`AyuToast`、`AyuMessageBox` |
| 布局与容器 | `CardControl`、`DrawerControl`、`OverlayDialogService`、`StepBar`、`Timeline` |
| 数据可视化 | `InteractiveChartControl`（折线 / 平滑曲线 / 条形，支持悬停、点击选中、实时追加） |
| 开发者工具 | `CodeViewer` + `SyntaxCodeBox`、`MarkdownViewer`、`ImageViewer`、`AutoPropertiesControl`、`AyuIcon`（约 150 个内置矢量图标） |
| 基础设施 | `AyuContainer`（注解 IoC）、`AyuMessenger`（弱引用消息总线）、`RelayCommand` / `AsyncRelayCommand`、`ViewModelBase` / `ObservableObject` |
| 通用 Helpers | `ByteConverterHelper`、`EncryptHelper`、`ConfigHelper`、`JsonHelper`、`XmlHelper`、`ZipHelper`、`ImageHelper`、`LoggerHelper`、`AiChatHelper` |

---

## 2. 目标框架与依赖差异

```xml
<TargetFrameworks>net48;net6.0-windows;net8.0-windows</TargetFrameworks>
<UseWPF>true</UseWPF>
<LangVersion>latest</LangVersion>
<Version>1.0.2</Version>
```

| 目标框架 | 适用宿主 | 条件编译符号 | 差异说明 |
| --- | --- | --- | --- |
| `net48` | .NET Framework 4.8 的 WPF（如 JDCloudChat） | `NET48` | 单独引用 `System.Text.Json` 8.0.5；`Math.Clamp` / `MD5.HashData` / `ZipFile.ExtractToDirectory(overwrite)` 等在库内做了手写兼容实现 |
| `net6.0-windows` | .NET 6 WPF | `NET6_0_WINDOWS` | 使用 `System.Text.Json` 8.0.5、`System.Drawing.Common` 6.0.0、`System.Configuration.ConfigurationManager` 6.0.0 |
| `net8.0-windows` | .NET 8 WPF | `NET8_0_WINDOWS` | 同上，版本提升到 8.0.0 |

三个目标编译的是**同一份源码**，API 完全一致；差异仅在内部 BCL 兼容实现与包版本。

NuGet 依赖（按框架条件引入）：

- `Markdig` 0.36.2（Markdown 渲染，三框架共用）
- `Newtonsoft.Json` 13.0.4（三框架共用）
- `System.Text.Json` 8.0.5、`System.Drawing.Common`、`System.Configuration.ConfigurationManager`（仅 net6/net8）

> WPF 引用：`net48` 宿主需引用 `WindowsBase`、`PresentationCore`、`PresentationFramework`；`net6/net8` 宿主使用 `UseWPF` 即可。

---

## 3. 三种引用方式

### 3.1 NuGet 包（推荐）

构建流程会产出 `AyuUI.Controll.<version>.nupkg`（版本取 csproj `<Version>`）。放入本地源或私有 feed 后：

```powershell
nuget install AyuUI.Controll -Version 1.0.2 -OutputDirectory packages
# 或
dotnet add package AyuUI.Controll --version 1.0.2
```

SDK 风格工程：

```xml
<PackageReference Include="AyuUI.Controll" Version="1.0.2" />
```

### 3.2 packages.config（.NET Framework 传统工程）

在 `packages.config` 中声明：

```xml
<packages>
  <package id="AyuUI.Controll" version="1.0.2" targetFramework="net48" />
</packages>
```

还原：

```powershell
nuget restore YourApp\packages.config -PackagesDirectory packages
```

随后在 csproj 添加引用：

```xml
<Reference Include="AyuUI.Controll">
  <HintPath>..\packages\AyuUI.Controll.1.0.2\lib\net48\AyuUI.Controll.dll</HintPath>
</Reference>
```

> `packages\` 通常被 gitignore，CI/本地都要在编译前完成还原。

### 3.3 ProjectReference（仓库内调试）

```xml
<ProjectReference Include="..\AyuUI.Controll\AyuUI.Controll.csproj" />
```

直接引用源码工程时，WPF 资源仍通过程序集名定位，XAML 中的 `assembly=AyuUI.Controll` 不需要改动。

---

## 4. 主题接入

### 4.1 App.xaml 合并主题（必须）

```xml
<Application x:Class="YourApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="pack://application:,,,/AyuUI.Controll;component/Themes/GenericTheme.xaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

`GenericTheme.xaml` 内部再合并 `BadgeButtonStyle.xaml`、`CardStyle.xaml`、`DataGridStyle.xaml`、`SideDrawer.xaml`。

### 4.2 隐式样式（无需显式 Style 即生效）

以下类型在主题里定义了 `TargetType` 隐式样式，放进界面即自动套用：

`CustomWindow`、`BaseWindow`、`CodeViewer`、`SyntaxCodeBox`、`AyuToggleSwitch`、`AyuStateIndicator`、`AyuIcon`、`StepBar`、`StepBarItem`、`AutoPropertiesControl`、`Timeline`、`CardControl`、`Badge`、`DrawerControl`、`TabControl` / `TabItem`、`MenuItem`、`ListBoxItem`、基础 `Button`。

### 4.3 常用资源键

画刷 / 效果：

| Key | 值 | 用途 |
| --- | --- | --- |
| `PrimaryBrush` | `#5E35B1` | 主色 |
| `BlueAccentBrush` | `#2196F3` | 强调蓝 |
| `BorderGrayBrush` | `#E0E0E0` | 边框 |
| `SurfaceGrayBrush` | `#F5F7FA` | 浅底色 |
| `TextPrimaryBrush` | `#222222` | 主文字 |
| `TextSecondaryBrush` | `#666666` | 次文字 |
| `StepFinishBrush` / `StepProcessBrush` / `StepWaitBrush` / `StepLineBrush` | 步骤条配色 | StepBar |
| `CardShadowEffect` / `PopupShadowEffect` | DropShadowEffect | 卡片/弹层阴影 |

样式 / 模板：

`CardGroupBoxStyle`、`UnderlineTabControlStyle`、`ClosableUnderlineTabItemStyle`、`TagStyle`、`SplitButtonStyle`、`SegmentedListBoxStyle`、`SegmentedStyle`、`PopGroupStyle`、`ModalDialogTemplate`、`KeycapSubMenuItemStyle`、`KeycapDarkMenuStyle`、`VsSubMenuItemStyle`、`VsDarkMenuStyle`、`TitleBarBtn`、`CloseWinBtn`、`PortalSearchBoxStyle`、`TitleBarButtonStyle`、`CloseButtonStyle`、`CodeViewerTabItemStyle`、`ToolToggle`、`FlatComboBox`、`DefaultTextTemplate`、`DefaultEnumTemplate`、`DefaultBoolTemplate`、`DefaultSelector`。

转换器资源：

```xml
<BooleanToVisibilityConverter x:Key="BoolToVis" />
<con:BoolToVisibilityConverter x:Key="BoolToVisibilityConverter" />
<local:ShortcutKeyConverter x:Key="ShortcutKeyConverter" />
```

---

## 5. 窗口：CustomWindow / BaseWindow

### 5.1 CustomWindow（四种标题栏风格）

`TitleBarStyleMode`：`ModernTool`（现代工具栏）、`VisualStudio`（VS 风格：Logo + 菜单 + 搜索 + 项目徽章 + 头像）、`MinimalEditor`（极简编辑器）、`ModernPortal`（门户导航：多色 Logo + 导航 + 主题/GitHub + 高亮按钮 + 搜索框）。

主要依赖属性：

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `StyleMode` | `TitleBarStyleMode` | 标题栏风格 |
| `AppIcon` | `ImageSource` | 应用图标 |
| `IsDarkTheme` | `bool` | 暗色主题标记 |
| `TitleBarMenuContent` | `object` | 标题栏中部自定义内容 |
| `ProjectBadgeText` | `string` | VS 风格项目胶囊文字 |
| `HighlightActionText` / `HighlightActionCommand` | `string` / `ICommand` | 高亮动作按钮 |
| `SearchText` / `SearchCommand` | `string` / `ICommand` | VS 风格搜索框 |
| `SettingsCommand` / `HelpCommand` / `ToggleThemeCommand` / `ToggleLanguageCommand` / `ToggleSidebarCommand` | `ICommand` | 右侧功能按钮命令 |
| `LanguageText` | `string` | 语言按钮文字（默认 `中`） |
| `UserAvatar` | `ImageSource` | VS 风格头像 |

XAML：

```xml
<control:CustomWindow x:Class="YourApp.MainWindow"
                      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                      xmlns:control="clr-namespace:AyuUI.Controll.Controls;assembly=AyuUI.Controll"
                      StyleMode="MinimalEditor"
                      Title="AyuUI Demo"
                      Height="880" Width="1200"
                      WindowStartupLocation="CenterScreen"
                      ToggleSidebarCommand="{Binding ToggleSidebarCommand}">
    <Grid>
        <!-- 页面内容 -->
    </Grid>
</control:CustomWindow>
```

代码后置：

```csharp
using AyuUI.Controll.Controls;

public partial class MainWindow : CustomWindow
{
    public MainWindow()
    {
        InitializeComponent();
        StyleMode = TitleBarStyleMode.VisualStudio;
        ProjectBadgeText = "JDCloudChat";
        SearchCommand = new RelayCommand(() => { /* 搜索 */ });
    }
}
```

### 5.2 BaseWindow（经典标题栏）

`BaseWindow` 提供与 CustomWindow 相近的按钮区（`SettingsCommand`、`HelpCommand`、`ToggleThemeCommand`、`ToggleLanguageCommand`、`IsDarkTheme`、`LanguageText`、`AppIcon`），但保留系统标题栏：

```xml
<control:BaseWindow x:Class="YourApp.SettingsWindow"
                    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:control="clr-namespace:AyuUI.Controll.Controls;assembly=AyuUI.Controll"
                    Title="设置" Height="600" Width="800"
                    IsDarkTheme="False"
                    LanguageText="中">
    <Grid />
</control:BaseWindow>
```

> 主题变更时通过消息总线广播 `ThemeChangedMessage`，订阅方自行切换资源（见第 11 节）。

---

## 6. 导航与状态控件

### 6.1 AyuNavigationMenu

依赖属性：

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `ItemsSource` | `IEnumerable` | 元素类型为 `NavigationItem` |
| `SelectedItem` | `object` | 双向绑定（`BindsTwoWayByDefault`） |
| `Position` | `NavigationPosition` | `Left`（竖排、左侧指示条）/ `Top`（顶部、底部指示条）/ `Bottom` |
| `GroupName` | `string` | 单选组名，默认 `AyuNavGroup` |

`NavigationItem`（`AyuUI.Controll.Controls`，继承 `ObservableObject`）：`Id`、`Title`、`IconData`（Path 形状的几何字符串）、`IsSelected`、`Command`。

选中项只显示**左侧一条通高竖条**（Left 模式），没有整圈描边。

```xml
<control:AyuNavigationMenu Width="200"
                           ItemsSource="{Binding MenuItems}"
                           SelectedItem="{Binding SelectedMenuItem}"
                           Position="Left" />
```

```csharp
using AyuUI.Controll.Controls;

public ObservableCollection<NavigationItem> MenuItems { get; } = new()
{
    new NavigationItem { Id = "home",  Title = "首页概览", IconData = "M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z" },
    new NavigationItem { Id = "chat",  Title = "AI 聊天",  IconData = "M20,2H4A2,2 0 0,0 2,4V22L6,18H20A2,2 0 0,0 22,16V4A2,2 0 0,0 20,2Z" },
    new NavigationItem { Id = "icons", Title = "图标库",  IconData = "M12,2A10,10 0 1,0 22,12A10,10 0 0,0 12,2Z" },
};

private NavigationItem? _selectedMenuItem;
public NavigationItem? SelectedMenuItem
{
    get => _selectedMenuItem;
    set
    {
        if (SetProperty(ref _selectedMenuItem, value) && value != null)
        {
            // 切换页面 / 执行 value.Command
        }
    }
}
```

### 6.2 AyuToggleSwitch

`ToggleButton` 的派生类：`CheckedBackground`、`UncheckedBackground`（`Brush`）、`OnText`、`OffText`（默认文案随状态显示）。

```xml
<control:AyuToggleSwitch Width="64" Height="26"
                         CheckedBackground="#22C55E"
                         UncheckedBackground="#CBD5E1"
                         OnText="开" OffText="关"
                         IsChecked="{Binding IsAutoSave, Mode=TwoWay}" />
```

### 6.3 AyuStateIndicator

状态灯：`State`（`IndicatorState`：`Offline` / `Idle` / `Running` / `Warning` / `Error`）、`Label`（`string`）、`IndicatorSize`（`double`）。`Error` 为高频呼吸闪烁的警示红，适合急停/报警场景。

```xml
<StackPanel Orientation="Horizontal">
    <control:AyuStateIndicator State="Running" Label="运行中" IndicatorSize="10" />
    <control:AyuStateIndicator State="Warning" Label="告警" IndicatorSize="10" Margin="12,0,0,0" />
    <control:AyuStateIndicator State="Offline" Label="离线" IndicatorSize="10" Margin="12,0,0,0" />
</StackPanel>
```

---

## 7. CodeViewer 代码块预览器

`CodeViewer : HeaderedContentControl`：默认自带一个 **Sample** Tab（显示 Content 内容），再按 `SourceCodes` 生成代码 Tab。

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| `Header` | `object` | 标题（继承自 `HeaderedContentControl`） |
| `TabPlacement` | `CodeViewerTabPlacement` | `Top` / `Bottom` / `Left` |
| `SourceCodes` | `ObservableCollection<SourceCodeItem>` | **附加属性**，XAML 用 `control:CodeViewer.SourceCodes` |
| `IsSampleSelected` | `bool` | 当前是否停留在 Sample |
| `IsCopied` | `bool` | 复制按钮反馈状态 |

`SourceCodeItem`（`AyuUI.Controll.Controls`，`Freezable`）：`Header`、`Language`（`CodeLanguage`：`Xaml` / `CSharp` / `PlainText`）、`Code`（直接给文本）、`FilePath`（给文件路径，读取后填充 `Code`）。

```xml
<control:CodeViewer Header="MarkdownViewer" TabPlacement="Top">
    <control:CodeViewer.SourceCodes>
        <control:SourceCodeItem Header="Xaml"   Language="Xaml"   FilePath="./MainWindow.xaml" />
        <control:SourceCodeItem Header="CSharp" Language="CSharp" FilePath="./MainWindow.xaml.cs" />
        <control:SourceCodeItem Header="Snippet" Language="CSharp">
            <control:SourceCodeItem.Code><![CDATA[
AyuToast.Success("文件已保存");
            ]]></control:SourceCodeItem.Code>
        </control:SourceCodeItem>
    </control:CodeViewer.SourceCodes>

    <!-- 默认内容 = Sample Tab -->
    <Grid Margin="16">
        <TextBlock Text="这里是 Sample 实时交互预览" />
    </Grid>
</control:CodeViewer>
```

**文件解析规则**（`LocalFileResolver`）：先按当前工作目录解析；失败则尝试程序所在目录；再逐级向上查找父目录。`FilePath` 适合开发期快速引用工程文件。

发布或正式构建建议把源码作为**嵌入资源**打包，运行期读取后赋给 `Code`，避免在输出目录留下 `.xaml` / `.cs`：

```xml
<ItemGroup>
  <EmbeddedResource Include="Views\MainWindow.xaml">
    <LogicalName>MyApp.Sources.MainWindow.xaml</LogicalName>
  </EmbeddedResource>
</ItemGroup>
```

```csharp
using (var stream = typeof(App).Assembly.GetManifestResourceStream("MyApp.Sources.MainWindow.xaml"))
using (var reader = new StreamReader(stream))
{
    item.Code = reader.ReadToEnd();
}
```

> 若某个页面不需要 Sample/源码 Tab（例如纯画廊页），不要用 CodeViewer 包裹页面内容——否则会额外出现 Sample/Xaml/CSharp 三个页签。

---

## 8. MarkdownViewer

`MarkdownViewer : UserControl`，基于 Markdig + MdXaml，支持预览 / 编辑 / 双栏。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `FileName` | `string` | 要加载的文件（相对或绝对路径，解析规则同 CodeViewer） |
| `MarkdownText` | `string` | 直接给 Markdown 文本；在 `FileName` 之后设置会覆盖文件内容 |
| `ViewMode` | `MarkdownViewMode` | `Both`（默认）/ `EditorOnly` / `PreviewOnly` |
| `LoadFile(string path)` | 方法 | 显式加载文件 |

```xml
<control:MarkdownViewer x:Name="MdViewer"
                        FileName="README.md"
                        ViewMode="Both" />
```

```csharp
MdViewer.LoadFile(@"D:\docs\guide.md");
// 或直接给文本
MdViewer.MarkdownText = "# 标题\n\n正文内容";
```

文件读取成功后，头部显示**真实文件名**；读取失败时正文区显示“未找到 Markdown 文件”提示，不会空白。

---

## 9. 图标：AyuIcon

`AyuIcon : Control`（`AyuUI.Controll.Controls.PackIcon`），内置 `AyuIconKind` 枚举（约 150 个图标，分为基础操作、编辑、文件、用户权限、设备五组）。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Kind` | `AyuIconKind` | 图标种类，如 `Add`、`CheckCircle`、`Warning`、`Error`、`Home`、`FileCode`、`User`、`Cpu`、`Usb` |
| `PathData` | `string` | 自定义几何字符串（优先于 Kind） |
| `Geometry` | `Geometry` | 只读，解析后的几何 |
| `RenderMode` | `AyuIconRenderMode` | 渲染模式（填充/描边） |
| `ImageSource` | `ImageSource` | 图片型图标 |

```xml
<Window xmlns:icon="clr-namespace:AyuUI.Controll.Controls.PackIcon;assembly=AyuUI.Controll">
    <StackPanel Orientation="Horizontal">
        <icon:AyuIcon Kind="UserAdd" Width="16" Height="16" />
        <icon:AyuIcon Kind="Video"   Width="16" Height="16" Margin="8,0,0,0" />
        <icon:AyuIcon Kind="Cpu"     Width="16" Height="16" Margin="8,0,0,0" />
    </StackPanel>
</Window>
```

> 颜色随 `Foreground` 走；主题中的隐式样式已经处理了 `Fill` 绑定。

---

## 10. IOC：Service / Inject

命名空间：`AyuUI.Controll.IOC`、`AyuUI.Controll.IOC.Attributes`、`AyuUI.Controll.IOC.Simple`。

### 10.1 注解注册

```csharp
using AyuUI.Controll.IOC.Attributes;

[Service]                                  // 默认 Singleton
public class ChatService : IChatService
{
    [Inject] public ILoggerService Logger { get; set; } = null!;   // 属性注入

    [Inject]
    public ChatService(IConfigService config) { }                  // 构造函数注入
}

[Service(ServiceLifetime.Transient, ServiceType = typeof(IPlcClient), Name = "PLC_Device")]
public class PlcClient : IPlcClient { }
```

`ServiceAttribute`：`Lifetime`（`Singleton` / `Transient`）、`ServiceType`（显式暴露的接口/基类）、`Name`（命名实例）。
`InjectAttribute`：可用于构造函数、构造函数参数、属性、字段；带 `Name` 时注入命名实例。

### 10.2 容器

```csharp
using AyuUI.Controll.IOC;

var container = AyuContainer.Default;          // 或 new AyuContainer()
container.RegisterFromAssembly(typeof(App).Assembly);   // 扫描 [Service]
container.RegisterSingleton<IMyService, MyService>();
container.RegisterTransient<IFoo, Foo>();
container.RegisterInstance<ISettings>(settings);
container.RegisterSingleton<IPlcClient, PlcClient>("PLC_Device");

var svc = container.Resolve<IMyService>();
var named = container.Resolve<IPlcClient>("PLC_Device");
var all = container.ResolveAll<IMyService>();
container.InjectProperties(this);              // 给已创建对象（Window/UserControl）注入 [Inject] 成员
```

### 10.3 XAML 标记扩展

`InjectExtension`（`AyuUI.Controll.IOC`）可直接给 `DataContext` 赋值：

```xml
<Window xmlns:ioc="clr-namespace:AyuUI.Controll.IOC;assembly=AyuUI.Controll"
        xmlns:vm="clr-namespace:YourApp.ViewModels"
        DataContext="{ioc:Inject Type={x:Type vm:MainViewModel}}">
```

命名实例：

```xml
DataContext="{ioc:Inject Type={x:Type vm:DeviceViewModel}, Name=PLC_Device}"
```

---

## 11. 消息总线 AyuMessenger

`AyuMessenger.Default` 为全局单例；订阅默认弱引用，支持 token 区分频道与线程调度模式。

API：

```csharp
public void Subscribe<TMessage>(object recipient, Action<TMessage> action,
                                ThreadOption threadOption = ThreadOption.PublisherThread);
public void Subscribe<TMessage>(object recipient, string token, Action<TMessage> action,
                                ThreadOption threadOption = ThreadOption.PublisherThread);
public void Publish<TMessage>(TMessage message, string? token = null);
public void Unsubscribe(object recipient);
public void Unsubscribe<TMessage>(object recipient, string? token = null);
```

`ThreadOption`：`PublisherThread`（同步）、`UIThread`（调度到 UI 线程）、`BackgroundThread`（线程池）。

内置消息：`ThemeChangedMessage(bool IsDarkTheme)`、`DeviceStatusMessage(string DeviceName, string Status, double Temperature)`。

```csharp
using AyuUI.Controll.Messaging;

// 订阅（UI 线程回调）
AyuMessenger.Default.Subscribe<DeviceStatusMessage>(
    this,
    msg => StatusText = $"{msg.DeviceName}: {msg.Status} ({msg.Temperature:F1}℃)",
    ThreadOption.UIThread);

// 后台线程发布
Task.Run(() => AyuMessenger.Default.Publish(new DeviceStatusMessage("PLC-01", "Running", 42.5)));

// 页面卸载时取消
Unloaded += (_, _) => AyuMessenger.Default.Unsubscribe(this);
```

带 token 的场景：

```csharp
AyuMessenger.Default.Subscribe<string>(this, "log", line => AppendLog(line));
AyuMessenger.Default.Publish("连接成功", "log");
```

---

## 12. AyuMessageBox

命名空间 `AyuUI.Controll.Dialogs`。静态入口 `AyuMessageBox`，四种标准状态 + Loading。

外观：**状态色实心 header 条 + 白色标题 + 右侧白色关闭叉 + 浅色正文**。

| 状态 | header 色 | 图标 | 主按钮 |
| --- | --- | --- | --- |
| Info | `#1D4ED8` 蓝 | 圆 i | 蓝 |
| Error | `#B91C1C` 红 | 圆叉 | 红 |
| Confirm | `#B45309` 琥珀 | 问号 | 琥珀 |
| Input | `#4F46E5` 靛蓝 | 铅笔 | 靛蓝 |

```csharp
using AyuUI.Controll.Dialogs;

// 信息
AyuMessageBox.Info("配置已保存。", "提示");

// 错误
AyuMessageBox.Error("无法连接到服务器，请检查网络。", "操作异常");

// 确认（返回 bool）
if (AyuMessageBox.Confirm("确定要删除这条记录吗？", "确认操作"))
{
    DeleteRecord();
}

// 输入（取消返回 null）
string? name = AyuMessageBox.Input("请输入项目名称", "新建项目", "例如：JDCloudChat", "JDCloudChat");
if (name is not null)
{
    CreateProject(name);
}

// Loading（IDisposable + 可更新文案）
using (var loading = AyuMessageBox.ShowLoading("正在导出数据..."))
{
    await ExportAsync();
    loading.UpdateMessage("正在写入文件...");
}
```

服务化封装（便于测试/替换）：

```csharp
using AyuUI.Controll.Dialogs;

IDialogService dialog = new DialogService();
dialog.Info("保存成功");
if (dialog.Confirm("继续执行？")) { /* ... */ }
string? input = dialog.Input("请输入备注");
using var lc = dialog.ShowLoading("处理中...");
```

---

## 13. AyuToast

命名空间 `AyuUI.Controll.Toasts`。静态入口 `AyuToast`，容器窗口按位置缓存复用，无需在 App 中注册。

外观：**状态色实心 header 条（高约 30px）+ 白色粗体标题 + 右侧白色关闭叉 + 白色正文区**；正文区有 32px 状态图标徽标（图标 18px，Viewbox 确保完整不变形）；Loading 图标持续旋转。

header 色：成功 `#047857`、信息 `#1D4ED8`、警告 `#B45309`、错误 `#B91C1C`、加载 `#334155`。

完整 API：

```csharp
public static void Show(string title, string message,
                        ToastType type = ToastType.Info,
                        int durationSeconds = 3,
                        ToastPosition position = ToastPosition.BottomRight,
                        Action? onClick = null);

public static void Success(string message, string title = "成功", int duration = 3, ToastPosition pos = ToastPosition.BottomRight);
public static void Info(string message, string title = "提示", int duration = 3, ToastPosition pos = ToastPosition.BottomRight);
public static void Warning(string message, string title = "警告", int duration = 4, ToastPosition pos = ToastPosition.BottomRight);
public static void Error(string message, string title = "错误", int duration = 5, ToastPosition pos = ToastPosition.BottomRight);
```

`ToastType`：`Success` / `Info` / `Warning` / `Error` / `Loading`；
`ToastPosition`：`TopRight` / `BottomRight` / `TopLeft` / `BottomLeft` / `TopCenter` / `BottomCenter`。

```csharp
using AyuUI.Controll.Toasts;

// 成功（绿色 header）
AyuToast.Success("内容已复制到剪贴板", "已复制");

// 信息（蓝色 header）
AyuToast.Info("有新版本可用，可在设置中更新", "提示");

// 警告（琥珀 header）
AyuToast.Warning("当前配置尚未保存，离开将丢失修改", "警告");

// 错误（红色 header，默认停留 5 秒）
AyuToast.Error("网络连接失败，请稍后重试", "错误");

// 加载（中性深灰 header，图标旋转）
AyuToast.Show("正在导出数据...", "请稍候", ToastType.Loading, 30);

// 完整参数：位置 + 点击回调
AyuToast.Show("有 3 条未读消息", "消息中心", ToastType.Info, 5,
              ToastPosition.TopRight,
              () => { /* 点击 Toast 后跳转 */ });
```

> 点击 Toast 卡片任意位置会立即关闭并触发 `onClick`；连续出现时右上角显示聚合计数徽标。

---

## 14. 其他控件

### 14.1 StepBar 步骤条

`StepBar : ItemsControl`（`ActiveIndex`、`DisplayMode`）；`DisplayMode`：`HorizontalIcon` / `Vertical` / `Simple`。
`StepModel`：`Title`、`IconData`（`Geometry`）、`Status`（`StepStatus`：`Wait` / `Process` / `Finish`）。

```xml
<control:StepBar ActiveIndex="1" DisplayMode="HorizontalIcon"
                 ItemsSource="{Binding Steps}" />
```

```csharp
public ObservableCollection<StepModel> Steps { get; } = new()
{
    new StepModel { Title = "选择文件", IconData = Geometry.Parse("M10,4H4C2.89,4 2,4.89 2,6V18A2,2 0 0,0 4,20H20A2,2 0 0,0 22,18V8C22,6.89 21.1,6 20,6H12L10,4Z"), Status = StepStatus.Finish },
    new StepModel { Title = "上传",     IconData = Geometry.Parse("M5,20H19V18H5M19,9H15V3H9V9H5L12,16L19,9Z"), Status = StepStatus.Process },
    new StepModel { Title = "完成",     IconData = Geometry.Parse("M21,7L9,19L3.5,13.5L4.91,12.09L9,16.17L19.59,5.59L21,7Z"), Status = StepStatus.Wait },
};
```

### 14.2 DrawerControl 抽屉

`DrawerControl : ContentControl`：`IsOpen`、`Placement`（`Left` / `Right` / `Top` / `Bottom`）、`Title`、`Footer`、`PanelWidth`、`PanelHeight`。

```xml
<control:DrawerControl IsOpen="{Binding IsDrawerOpen, Mode=TwoWay}"
                       Placement="Right" Title="过滤器"
                       PanelWidth="360" Footer="{Binding DrawerFooter}">
    <StackPanel Margin="16">
        <TextBlock Text="抽屉内容" />
    </StackPanel>
</control:DrawerControl>
```

### 14.3 OverlayDialogService 页面内弹层

`OverlayDialogService : ViewModelBase`：`ShowDialog(object content)` / `CloseDialog()` / `ShowDrawer(object content, DrawerPlacement placement = DrawerPlacement.Right)` / `CloseDrawer()`，配合 `DialogContent`、`IsDialogOpen`、`DrawerContent`、`IsDrawerOpen`、`CloseActiveOverlayCommand` 使用。

```csharp
public OverlayDialogService Overlay { get; } = new();

Overlay.ShowDialog(new TextBlock { Text = "页面内提示", Margin = new Thickness(24) });
// 或
Overlay.ShowDrawer(new FilterView(), DrawerPlacement.Left);
```

### 14.4 Badge 徽章

`Badge : ContentControl`：`Value`、`Max`（超过显示 `Max+`）、`IsDot`、`Hidden`、`BadgeBackground`、`BadgeForeground`、`BadgeBorderBrush`、`BadgeOffset`、`BadgeContentTemplate`、`DisplayText`。

```xml
<control:Badge Value="12" Max="99" BadgeBackground="#DC2626">
    <Button Content="消息" Width="88" Height="32" />
</control:Badge>
```

### 14.5 CardControl 卡片

`CardControl : HeaderedContentControl`：`Footer`（底部区），标题用 `Header`。

```xml
<control:CardControl Header="运行状态" Footer="最后更新：10:24">
    <TextBlock Text="设备运行正常" />
</control:CardControl>
```

### 14.6 ImageViewer 图片预览

`ImageViewer : UserControl`：`LoadImage(string filePath)`，带缩放/拖拽浏览。

```csharp
ImageViewer.LoadImage(@"D:\pictures\demo.png");
```

### 14.7 AutoPropertiesControl 属性编辑器

`AutoPropertiesControl : Control`：`SourceObject`（任意对象），自动枚举公共属性并用内置 `PropertyTemplateSelector`（`DefaultBoolTemplate` / `DefaultEnumTemplate` / `DefaultTextTemplate`）渲染。

```xml
<control:AutoPropertiesControl SourceObject="{Binding EditingDevice}" />
```

### 14.8 SyntaxCodeBox 语法代码框

`SyntaxCodeBox : Control`：`CodeText`、`Language`（`CodeLanguage`），CodeViewer 内部使用，也可单独用：

```xml
<control:SyntaxCodeBox Language="Xaml" CodeText="&lt;Button Content=&quot;OK&quot; /&gt;" />
```

### 14.9 Timeline 时间线

`Timeline : ItemsControl`，元素类型为 `TimelineItem`；`Placement`（`Left` / `Top`）。每一项显示标题、时间与正文，若不是最后一项会自动绘制向下延伸的连接线。

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| `TimelineItem.Title` | `string` | 标题 |
| `TimelineItem.Content` | `string` | 正文 |
| `TimelineItem.TimeLine` | `string` | 时间文本（默认 `2026/11/26`） |
| `TimelineItem.IsLast` | `bool` | 最后一项设为 `true`，隐藏下半段连接线 |
| `Timeline.Placement` | `TimelinePlacement` | 预留的排布方向 |

```xml
<control:Timeline ItemsSource="{Binding TimelineItems}" />
```

```csharp
public ObservableCollection<TimelineItem> TimelineItems { get; } = new()
{
    new TimelineItem { Title = "创建订单", TimeLine = "09:20", Content = "订单已创建，等待审核。" },
    new TimelineItem { Title = "审核通过", TimeLine = "10:05", Content = "财务审核通过。" },
    new TimelineItem { Title = "发货完成", TimeLine = "15:40", Content = "仓库已完成出库。", IsLast = true },
};
```

### 14.10 InteractiveChartControl 交互式图表

`InteractiveChartControl : FrameworkElement`，纯 WPF 绘制，无第三方图表依赖。支持折线、平滑曲线、柱状三种形态，鼠标悬停高亮、点击选中，并通过 `SelectedItem` 支持 MVVM 双向绑定。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `ItemsSource` | `IEnumerable<ChartDataPoint>` | 数据源，监听集合变更实时重绘 |
| `SeriesType` | `ChartSeriesType` | `Line` / `Curve` / `Bar` |
| `ChartTitle` / `XAxisTitle` / `YAxisTitle` | `string` | 标题与坐标轴名称 |
| `XUnit` / `YUnit` | `string` | 坐标轴单位 |
| `XMin` / `XMax` / `XStep` | `double` | X 轴范围与刻度 |
| `YMin` / `YMax` / `YStep` | `double` | Y 轴范围与刻度 |
| `ShowGridLines` | `bool` | 是否显示网格线（默认 `true`） |
| `SeriesBrush` / `HoverBrush` / `SelectedBrush` | `Brush` | 系列色 / 悬停色 / 选中色 |
| `SelectedItem` | `ChartDataPoint` | 当前选中点（双向绑定） |

路由事件：`DataUpdated`（数据刷新）、`SelectionChanged`（选中变化）、`PointHovered`（悬停点变化），事件参数分别为 `ChartDataUpdatedEventArgs` / `ChartSelectionChangedEventArgs`。

`ChartDataPoint`：`X`、`Y`、`Label`、`Tag`。

```xml
<control:InteractiveChartControl
    Height="320"
    ChartTitle="CPU 实时负载"
    XAxisTitle="时间" YAxisTitle="占用率"
    XUnit="s" YUnit="%"
    XMin="0" XMax="10" XStep="2"
    YMin="0" YMax="100" YStep="20"
    SeriesType="Curve"
    SeriesBrush="#2563EB"
    ItemsSource="{Binding DataPoints}"
    SelectedItem="{Binding SelectedPoint, Mode=TwoWay}" />
```

```csharp
public ObservableCollection<ChartDataPoint> DataPoints { get; } = new()
{
    new ChartDataPoint { X = 0, Y = 18, Label = "采样 #1" },
    new ChartDataPoint { X = 1, Y = 32, Label = "采样 #2" },
    new ChartDataPoint { X = 2, Y = 28, Label = "采样 #3" },
};
```

> 追加数据只需要向 `ObservableCollection` 执行 `Add`，控件会自动刷新并保留当前选中项。

### 14.11 可运行示例

完整可运行示例位于仓库内的 `JDCloudChat` 宿主工程：左侧搜索 + Custom/Basic 分类 + 控件列表，右侧 Sample / Xaml / CSharp 三个页签分别展示实时效果、真实模板源码和对应 C# 用法。

运行方式、26 个示例的演示内容与 Gallery 操作见 [JDCloudChat/README.md](../JDCloudChat/README.md)。

---

## 15. MVVM 基础设施

| 类型 | 说明 |
| --- | --- |
| `ViewModelBase`（`AyuUI.Controll.ViewModels`） | 抽象基类，`INotifyPropertyChanged` + 常用 `SetProperty` |
| `ObservableObject` | 同上（轻量实现，`NavigationItem` 等继承它） |
| `RelayCommand` / `RelayCommand<T>` | 同步命令，构造参数 `execute`、可选 `canExecute`，支持 `RaiseCanExecuteChanged()` |
| `AsyncRelayCommand` | 异步命令，支持 `Func<Task>` 或 `Func<CancellationToken, Task>`、`onException`、`IsExecuting`、`Cancel()` |

```csharp
public class MainViewModel : ViewModelBase
{
    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand ExportCommand { get; }

    public MainViewModel()
    {
        RefreshCommand = new RelayCommand(() => Load(), () => !IsBusy);
        ExportCommand = new AsyncRelayCommand(async ct =>
        {
            IsBusy = true;
            try { await ExportAsync(ct); }
            finally { IsBusy = false; }
        });
    }
}
```

转换器（`AyuUI.Controll.Convertors`）：

- `BoolToVisibilityConverter`（true→Visible；支持 `Invert` 类参数由实现决定）
- `BoolToIndicatorStateConverter`（bool → `IndicatorState`）
- `NullOrZeroToCollapsedConverter`（null / 0 → Collapsed）

```xml
<Window xmlns:con="clr-namespace:AyuUI.Controll.Convertors;assembly=AyuUI.Controll">
    <Window.Resources>
        <con:BoolToVisibilityConverter x:Key="BoolToVisibilityConverter" />
    </Window.Resources>
    <TextBlock Text="仅可见时显示" Visibility="{Binding IsVisible, Converter={StaticResource BoolToVisibilityConverter}}" />
</Window>
```

---

## 16. Helpers 清单

命名空间 `AyuUI.Controll.Helpers`，全部为静态类。

| 类 | 主要方法 |
| --- | --- |
| `ByteConverterHelper` | `ToHex(byte[])`、`FromHex(string)`、`GetBytes/GetString(text, Encoding)`、`ToBytes(short/ushort/int/uint/long/ulong/float/double, isLittleEndian)`、`ToInt16/ToUInt16/ToInt32/ToUInt32/ToSingle/ToDouble(bytes, startIndex, isLittleEndian)` |
| `EncryptHelper` | `AesEncrypt(plainText, secretKey?)`、`AesDecrypt(cipherText, secretKey?)`、`ToMd5(text)`、`ToSha256(text)` |
| `ConfigHelper` | `GetAppSetting<T>(key, defaultValue)`、`SetAppSetting(key, value)`、`LoadJsonConfig<T>(path)`、`SaveJsonConfig<T>(obj, path)` |
| `JsonHelper` | `Serialize<T>(obj, pretty)`、`Deserialize<T>(json)`、`SaveToFile<T>`、`LoadFromFile<T>` |
| `XmlHelper` | `Serialize<T>(obj, omitXmlDeclaration)`、`Deserialize<T>(xml)`、`SaveToFile<T>`、`LoadFromFile<T>` |
| `ZipHelper` | `CompressDirectory(srcDir, zipPath, includeBaseDirectory)`、`ExtractZip(zipPath, destDir)` |
| `ImageHelper` | `ConvertImageToIco(src, destIco)`、`AddTextWatermark(src, dest, text, position)`、`AddTileTextWatermark(...)`、`AddImageWatermark(src, logo, dest, position, opacityPercent)`、`ImageFileToBase64(path)` |
| `LoggerHelper` | `Info(msg)`、`Warn(msg)`、`Error(msg, ex?)` |
| `AiChatHelper` | `SendStreamChatAsync(...)`、`SendStreamChatAttachAsync(...)`、`SendPostAsync(apiUrl, apiKey, payload)` |

```csharp
using AyuUI.Controll.Helpers;

string hex = ByteConverterHelper.ToHex(new byte[] { 0x01, 0xAB });
byte[] data = ByteConverterHelper.FromHex("01 AB");
int value = ByteConverterHelper.ToInt32(new byte[] { 0x78, 0x56, 0x34, 0x12 }, 0, true); // 0x12345678

string cipher = EncryptHelper.AesEncrypt("hello");
string json = JsonHelper.Serialize(new { Name = "Ayu", Version = 1 }, pretty: true);
ZipHelper.CompressDirectory(@"D:\out", @"D:\out.zip");
```

---

## 17. 命名空间对照

| 命名空间 | 主要类型 |
| --- | --- |
| `AyuUI.Controll.Controls` | `CustomWindow`、`BaseWindow`、`TitleBarStyleMode`、`AyuNavigationMenu`、`NavigationItem`、`NavigationPosition`、`AyuToggleSwitch`、`AyuStateIndicator`、`IndicatorState`、`CodeViewer`、`SyntaxCodeBox`、`SourceCodeItem`、`MarkdownViewer`、`MarkdownViewMode`、`StepBar`、`StepBarItem`、`StepModel`、`StepStatus`、`StepDisplayMode`、`DrawerControl`、`DrawerPlacement`、`OverlayDialogService`、`Badge`、`CardControl`、`Timeline`、`TimelineItem`、`TimelinePlacement`、`InteractiveChartControl`、`ChartDataPoint`、`ChartSeriesType`、`ChartDataUpdatedEventArgs`、`ChartSelectionChangedEventArgs`、`ImageViewer`、`AutoPropertiesControl`、`PropertyItem`、`PropertyTemplateSelector`、`LocalFileResolver`、`ShortcutKeyConverter` |
| `AyuUI.Controll.Controls.PackIcon` | `AyuIcon`、`AyuIconKind`、`AyuIconRenderMode`、`AyuIconData` |
| `AyuUI.Controll.Convertors` | `BoolToVisibilityConverter`、`BoolToIndicatorStateConverter`、`NullOrZeroToCollapsedConverter` |
| `AyuUI.Controll.ViewModels` | `ViewModelBase`、`ObservableObject`、`CodeLanguage`、`CodeViewerTabPlacement`、`MainViewModel` |
| `AyuUI.Controll.Toasts` | `AyuToast`、`ToastType`、`ToastPosition`、`ToastModel` |
| `AyuUI.Controll.Dialogs` | `AyuMessageBox`、`DialogService`、`IDialogService`、`MessageDialogType`、`LoadingController` |
| `AyuUI.Controll.IOC` | `AyuContainer`、`ServiceDescriptor`、`InjectExtension` |
| `AyuUI.Controll.IOC.Attributes` | `ServiceAttribute`、`InjectAttribute`、`ServiceLifetime` |
| `AyuUI.Controll.Messaging` | `AyuMessenger`、`IMessenger`、`ThreadOption`、`ThemeChangedMessage`、`DeviceStatusMessage` |
| `AyuUI.Controll.Commands` | `RelayCommand`、`RelayCommand<T>`、`AsyncRelayCommand` |
| `AyuUI.Controll.Helpers` | `ByteConverterHelper`、`EncryptHelper`、`ConfigHelper`、`JsonHelper`、`XmlHelper`、`ZipHelper`、`ImageHelper`、`LoggerHelper`、`AiChatHelper` |
| `AyuUI.Controll.Pages` | `AyuMessageWindow`、`AyuToastContainer`（内部窗口，一般不直接使用） |

XAML 命名空间写法：

```xml
xmlns:control="clr-namespace:AyuUI.Controll.Controls;assembly=AyuUI.Controll"
xmlns:icon="clr-namespace:AyuUI.Controll.Controls.PackIcon;assembly=AyuUI.Controll"
xmlns:con="clr-namespace:AyuUI.Controll.Convertors;assembly=AyuUI.Controll"
xmlns:vm="clr-namespace:AyuUI.Controll.ViewModels;assembly=AyuUI.Controll"
xmlns:ioc="clr-namespace:AyuUI.Controll.IOC;assembly=AyuUI.Controll"
```

---

## 18. 排障：常见编译与运行问题

### 18.1 MC4011：无法在 Style 的 Setter 上设置 `TargetName`

现象：XAML 编译直接失败，报 `MC4011`，同时其它资源文件出现大批 **XDG0008**（提示某个 `clr-namespace:...;assembly=...` 不存在）。

原因：`VisualStateManager.VisualStateGroups` 写在 `<Style>` 的 `<Setter>` 里，其中的 `Storyboard.TargetName`（如 `PART_Overlay`、`PART_Panel`）在 Style 名称域内解析不到；XAML 编译器在此中断，其余资源文件连带报 XDG0008（这些 XDG 错误是误报，修掉 MC4011 后自动消失）。

正确写法：把 `VisualStateGroups` 放进 `ControlTemplate` 内（模板名称域），模板部件才能被 `TargetName` 引用：

```xml
<ControlTemplate TargetType="{x:Type control:DrawerControl}">
    <Grid x:Name="RootGrid">
        <VisualStateManager.VisualStateGroups>
            <VisualStateGroup>
                <VisualState x:Name="Closed">
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName="PART_Overlay"
                                         Storyboard.TargetProperty="Opacity" To="0" />
                    </Storyboard>
                </VisualState>
            </VisualStateGroup>
        </VisualStateManager.VisualStateGroups>
        <!-- 模板内容 -->
    </Grid>
</ControlTemplate>
```

同理：`Setter Property="Template"` 之外的 `Setter` 不能携带 `TargetName`；`Style.Triggers` 里也不能给模板内部件设值，必须移到 `ControlTemplate.Triggers`。

### 18.2 MC3088：属性元素必须写在内容之前

`CodeViewer` 的 `SourceCodes` 是属性元素，必须写在默认 Content 内容**之前**：

```xml
<control:CodeViewer Header="示例">
    <!-- ✅ 属性元素在前 -->
    <control:CodeViewer.SourceCodes>
        <control:SourceCodeItem Header="Xaml" Language="Xaml" FilePath="./MainWindow.xaml" />
    </control:CodeViewer.SourceCodes>

    <!-- ✅ 默认内容在后 -->
    <Grid>这里是 Sample</Grid>
</control:CodeViewer>
```

若把 `<Grid>` 写在 `SourceCodes` 前面，会报 `MC3088`（属性元素位置非法），或出现“裸文本”解析错误。

### 18.3 CodeViewer 源码 Tab 空白

现象：Tab 存在但内容为空。
排查：

1. 源码项是否设置了 `Code`，或 `FilePath` 是否指向真实文件——`FilePath` 的解析顺序为「当前工作目录 → 程序目录 → 逐级父目录」；
2. 发布/构建场景建议使用嵌入资源并在运行期读取后赋给 `Code`，不要依赖输出目录中的源文件（参见第 7 节）；
3. `Language` 是否设置正确（`Xaml` / `CSharp` / `PlainText`），否则语法高亮不生效但不影响文本显示。

### 18.4 MarkdownViewer 正文空白

`MarkdownViewer` 的头部绑定依赖控件内部的 `x:Name="Root"`；若自定义/修改模板时移除了该命名元素，`FileName` 显示与内容绑定会失效。自定义模板时保留根元素名称，或直接使用默认模板。

另外：`FileName` 与 `MarkdownText` 同时设置时，后设置的会覆盖前者，注意 XAML 属性顺序。

### 18.5 控件外观与预期不符

- 先确认 `App.xaml` 已合并 `pack://application:,,,/AyuUI.Controll;component/Themes/GenericTheme.xaml`；
- 若通过 nupkg 引用，清理 `packages\AyuUI.Controll.<ver>` 后重新安装（旧包不含新样式时，主题里的资源键会找不到）；
- 自定义 `Window` 想用标题栏风格时，根元素必须是 `control:CustomWindow` / `control:BaseWindow`，并让代码后置继承对应类型。
