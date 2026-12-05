# JDCloudChat — AyuUI 控件库 Gallery

> `JDCloudChat` 是 `AyuUI框架` 的Demo示例程序，基于目标框架 `.NET Framework 4.8`实现的。主窗口顶部提供「控件库」页签，打开后是一个可搜索、可分类、可查看真实源码的控件 Gallery。

> 本文档只说明 **Demo 如何运行、Gallery 如何操作、每个示例演示什么**。
> 控件属性、完整 API 与接入方式见 [AyuUI.Controll/README.md](../AyuUI.Controll/README.md)。
> 仓库构建、安装包与 CI 见 [根 README](../README.md)。

## 1. 运行

1. 使用 Visual Studio 2019/2022 打开仓库根目录的 `CursorWpf.sln`。
2. 将 `JDCloudChat` 设为启动项目。
3. 直接运行。项目已通过 `ProjectReference` 引用 `AyuUI.Controll`，无需安装 NuGet 包。
4. 在主窗口顶部切换到「控件库」页签。

`AyuUI.Controll` 同时提供 `net48`、`net6.0-windows`、`net8.0-windows` 三个目标；本 Demo 使用 `net48`。

## 2. Gallery 交互

Gallery 页面由 `Views/AyuGalleryView.xaml` 实现，交互分为四个区域：

- **搜索框**：按控件名称实时过滤，输入即生效。
- **Custom / Basic 切换**：`Custom` 展示 AyuUI 自定义控件，`Basic` 展示经主题统一的基础控件。
- **控件列表**：点击任意菜单项，右侧内容同步切换。
- **右侧页签**：同一示例可以从「运行效果」「XAML 源码」「C# 用法」三个角度查看。

### 2.1 右侧页签

| 页签 | 内容 | 说明 |
| --- | --- | --- |
| `Sample` | 实时可交互示例 | 直接实例化对应 `DataTemplate`，不是静态截图 |
| `Xaml` | 该示例的真实模板源码 | 运行时从嵌入的 `AyuGalleryView.xaml` 中提取同名 `DataTemplate`，与示例始终一致 |
| `CSharp` | 该示例对应的后台代码用法 | 内容集中在 `Views/GalleryCSharpSnippets.cs` |

### 2.2 相关文件

| 文件 | 作用 |
| --- | --- |
| `Views/AyuGalleryView.xaml` | Gallery 布局、搜索/分类/列表，以及 26 个示例的 `DataTemplate` |
| `Views/AyuGalleryView.xaml.cs` | 选中项切换、XAML 模板提取、示例模板加载 |
| `ViewModels/AyuGalleryViewModel.cs` | 菜单数据、搜索过滤、分类切换与示例元数据 |
| `Views/GalleryCSharpSnippets.cs` | 每个菜单项对应的 C# 用法文本 |
| `Views/GalleryEmbeddedSources.cs` | 运行期读取嵌入的 XAML/C# 源码 |
| `MainWindow.xaml` | 宿主主窗口与「控件库」入口 |

### 2.3 源码读取方式

`Views/AyuGalleryView.xaml`、`MainWindow.xaml` 和 `MainWindow.xaml.cs` 以 **嵌入资源** 方式打包，运行时由 `GalleryEmbeddedSources` 读取：

- `Xaml` 页签按 `x:Key` 从 `AyuGalleryView.xaml` 原文中截取对应 `DataTemplate`；
- `CSharp` 页签读取 `GalleryCSharpSnippets.cs` 中的示例代码；
- 因此 `JDCloudChat\bin\Debug` 只包含编译产物，不会出现 `.xaml` / `.cs` 源文件。

## 3. 示例目录

菜单顺序与 Gallery 左侧列表一致。

| 菜单项 | 演示内容 | 建议操作 |
| --- | --- | --- |
| UsageGuide | 主题合并、命名空间、`ViewModelBase`、`RelayCommand`、IoC 快速上手 | 阅读页面中的步骤与代码 |
| UsageColor | 主题画刷、资源键与颜色转换 | 对照色块与资源键 |
| AyuIcon | 内置矢量图标与自定义 `PathData` | 观察图标在不同尺寸/颜色下的效果 |
| AyuNavigationMenu | `Left` / `Top` / `Bottom` 三种导航位置与选中态 | 点击不同菜单项切换选中 |
| AyuToggleSwitch | 开关的开/关文案与背景色 | 点击开关切换状态 |
| AyuStateIndicator | 离线/待机/运行/警告/故障五种状态灯 | 对比五种状态的颜色与动效 |
| StepBar | 横向图标、纵向、简洁三种步骤条 | 观察三种展示模式与完成/进行中/等待状态 |
| Timeline | 时间线与最后一项的连接线处理 | 查看每项标题、时间、正文与连接线 |
| Badge | 数字角标、`Max` 截断、文本角标、自定义模板、小红点 | 观察 `99+`、`new`/`hot`、图标角标与 `IsDot` |
| CardControl | 三段式卡片：Header / Content / Footer | 查看标题、正文与底部信息布局 |
| DrawerControl | 左/右/上/下四方向抽屉 | 选择方向后点击「打开抽屉」，点击遮罩或关闭按钮收起 |
| MessageBox | Info / Error / Confirm / Input / Loading 对话框 | 逐个点击按钮查看不同对话框 |
| Toast | 成功/信息/警告/错误四类通知与状态色 | 点击按钮触发，观察右下/右上角通知 |
| Loading | 全局加载遮罩与文案更新 | 点击显示，观察遮罩与关闭 |
| CodeViewer | Sample / 多语言源码页签、复制 | 切换源码页签并复制内容 |
| MarkdownViewer | 编辑、预览、双栏三种模式 | 切换 `ViewMode` 并编辑 Markdown |
| ImageViewer | 图片导入、缩放、旋转、拖拽、适应窗口 | 导入图片后使用工具栏操作 |
| AutoPropertiesControl | 反射生成属性编辑器 | 修改 `bool` / `enum` / 文本 / 数值属性 |
| InteractiveChartControl | 折线、平滑曲线、柱状图，悬停与点击选中 | 悬停数据点、点击选中、观察实时追加 |
| Framework | `AyuContainer`、`AyuMessenger`、`RelayCommand` | 发布消息并观察订阅端更新 |
| Button | 主题按钮、主要/次要/描边样式 | 对比不同按钮的悬停与按下态 |
| Inputs | `TextBox` / `PasswordBox` / `ComboBox` / `DatePicker` | 输入文本、选择下拉项与日期 |
| Selection | `CheckBox` / `RadioButton` / `Slider` / `ProgressBar` | 勾选、切换、拖动并观察数值 |
| ListBox | 普通列表与分段列表样式 | 点击列表项切换选中 |
| TabControl | 底部指示条页签 | 切换页签观察指示条移动 |
| DataGrid | 表格、主题样式与列生成 | 浏览行、排序并观察选中态 |

## 4. 新增示例

新增一个 Gallery 示例需要三处改动，然后重新构建：

1. 在 `Views/AyuGalleryView.xaml` 的资源中新增 `DataTemplate x:Key="Sample_YourId"`；
2. 在 `ViewModels/AyuGalleryViewModel.LoadItems()` 中增加 `Add("YourId", "YourControl", "Custom", "...", "...")`；
3. 在 `Views/GalleryCSharpSnippets.cs` 的字典中补充 `["YourId"]` 对应的后台代码。

`Xaml` 页签不需要单独维护：`AyuGalleryView.xaml.cs` 会在运行时从嵌入的 `AyuGalleryView.xaml` 中提取同名 `DataTemplate` 原样显示。

> `Add` 的 XAML 字符串参数只是源码不可用时的兜底文本；正常运行时会被真实模板覆盖，请以 `AyuGalleryView.xaml` 中的模板为准。
> 由于 XAML 以嵌入资源打包，新增或修改示例后需要重新构建才会反映到 `Xaml` 页签。

## 5. 构建与输出

- 在 Visual Studio 中生成 `JDCloudChat` 即可，构建与打包的完整说明见 [根 README](../README.md)。
- 调试输出目录：`JDCloudChat\bin\Debug`。
- 源码以嵌入资源打包，输出目录只包含编译产物，不会复制 `MainWindow.xaml`、`MainWindow.xaml.cs` 或 `Views\AyuGalleryView.xaml`。

## 6. 相关文档

- 控件库安装、主题、属性与 API：[AyuUI.Controll/README.md](../AyuUI.Controll/README.md)
- 仓库结构、构建、安装包与 CI：[根 README](../README.md)
- 需求、架构、部署与更新日志：[Docs/](../Docs/)
