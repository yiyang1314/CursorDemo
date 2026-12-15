# AyuUI.ShareCode
> AyuUI.ShareCode是一个文件嵌入的资源文件，通过添加软连接映射到指定的文件夹，方便在WPF中使用DocViewer控件代码，编译后资源打包进行dll里。


---

## 1. 功能概述

在演示程序（Demo/Gallery）中，每个示例页面右上角通常提供 **Sample / XAML / C#** 三个视图标签页，用于实时查看当前示例的源码：
- **运行目录不存放源码文件**：发布包中仅包含编译后的 DLL（如 `AyuUI.ShareCode.dll`）。
- **源码随程序集嵌入**：`.xaml` 与 `.cs` 原始代码作为纯文本资源（`<Resource>`）嵌入到独立类库中。
- **运行时动态解析**：通过 **Pack URI + `Application.GetResourceStream`** 读取文本流，交由 `AvalonEdit` 进行语法高亮渲染。

---

## 2. 核心架构设计

| 项目/模块 | 职责 | 编译操作 (`Build Action`) |
| :--- | :--- | :--- |
| **主业务/控件库 (`AyuUI` / `AyuUI.Controll`)** | 实际编译运行控件、窗口与示例逻辑 | XAML 保持 `Page`，C# 保持 `Compile` |
| **源码资源库 (`AyuUI.ShareCode`)** | 空类库，仅用于收集并嵌入源码文本副本 | 全部设为 `Resource`（纯文本嵌入，不参与编译） |

### 为什么不能直接把业务项目的 XAML 改成 `Resource`？
- `Page` 模式会将 XAML 编译为 BAML，并自动生成 `InitializeComponent()` 方法。
- 若改为 `Resource`，XAML 仅作为原始文本嵌入，不再生成 `InitializeComponent()`，导致 `.xaml.cs` 编译报错。
- **正确做法**：业务项目保持 `Page`；新建独立的 `AyuUI.ShareCode` 类库，通过链接（Link）将其作为 `Resource` 嵌入。

---

## 3. 操作流程：配置 `AyuUI.ShareCode`

### 步骤 1：新建空类库
在解决方案中新建一个空的 C# 类库项目，命名为 `AyuUI.ShareCode`（目标框架与主项目一致）。

### 步骤 2：卸载项目并编辑 `.csproj`
右键 `AyuUI.ShareCode` → **卸载项目** → 再次右键 → **编辑项目文件 (.csproj)**。

### 步骤 3：使用通配符批量链接（保留目录层级）
不要通过 VS 界面逐个点“添加为链接”（界面默认会平铺到根目录，且不同目录同名文件会报错）。直接在 `.csproj` 中添加通配符配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net6.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>

  <ItemGroup>
    <!-- 1. 批量链接 Views 目录（含所有子目录）下的 XAML -->
    <Resource Include="..\AyuUI\Views\**\*.xaml">
      <Link>Views\%(RecursiveDir)%(Filename)%(Extension)</Link>
    </Resource>

    <!-- 2. 批量链接 Views 目录下的 C# 代码 -->
    <Resource Include="..\AyuUI\Views\**\*.cs">
      <Link>Views\%(RecursiveDir)%(Filename)%(Extension)</Link>
    </Resource>

    <!-- 3. 批量链接 ViewModels 目录 -->
    <Resource Include="..\AyuUI\ViewModels\**\*.cs">
      <Link>ViewModels\%(RecursiveDir)%(Filename)%(Extension)</Link>
    </Resource>

    <!-- 4. 批量链接 Models 目录 -->
    <Resource Include="..\AyuUI\Models\**\*.cs">
      <Link>Models\%(RecursiveDir)%(Filename)%(Extension)</Link>
    </Resource>

    <!-- 5. 根目录下的 XAML/CS，排除 App 与 Properties 防止冲突 -->
    <Resource Include="..\AyuUI\*.xaml;..\AyuUI\*.cs"
              Exclude="..\AyuUI\App.xaml;..\AyuUI\App.xaml.cs;..\AyuUI\Properties\**;..\AyuUI\obj\**;..\AyuUI\bin\**">
      <Link>%(Filename)%(Extension)</Link>
    </Resource>
  </ItemGroup>
</Project>