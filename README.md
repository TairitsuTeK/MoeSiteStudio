# 萌站工坊 · MoeSite Builder

> 不用写代码，把可爱的小站搭出来。 🌸

面向普通用户的**本地个人网站制造器**（Windows 桌面应用，清透的**水色系**二次元界面）。通过图形化界面选择模板（或从空白模板开始）、修改文字和图片、添加基础组件并实时预览，完成后一键导出为纯静态网站（HTML / CSS / JS），可以直接在浏览器里打开。所有数据保存在本地文件夹中，**不需要登录，也不依赖任何云端服务**。

> **当前主版本：`desktop/MoeSiteStudio` —— .NET 10 WPF 原生界面 + Rust 核心 DLL（单 exe，前端完全由 .NET 控件渲染，不使用 XAML / 网页页面）。** 旧的 Tauri 2 + Preact/Web 前端版本（`src/`、`src-tauri/src`、`package.json` 等）仍保留在仓库中作为参考（见文末「旧版：Tauri + Web 前端」）。

---

## 🖥️ 当前主版本：.NET WPF 桌面版（`desktop/MoeSiteStudio`）

- **界面**：纯 C# 代码构建的 WPF 原生控件（水色系配色，首页看板娘为 WPF 矢量图形「云朵星灵」并带有漂浮 / 眨眼 / 星光动画），**不使用任何 HTML / XAML / 本地网页来渲染应用界面**，不需要 localhost 开发服务器。窗口采用**自绘无边框设计 + Windows 11 风格适配**：DWM 圆角窗口、深浅色 DWM 属性、原生最小化 / 最大化动画、Segoe Fluent Icons 窗口按钮、页面切换淡入动画；输入框、下拉框、勾选框、标签页、列表、滑动条、滚动条、提示等控件全部使用统一的现代圆角样式（不再混用 Win7 / Win10 原生控件）；所有按钮与卡片在鼠标悬停时都有缩放 / 上浮动画。
- **组件库**：16 种组件——标题、段落、图片、按钮、卡片、分隔线、**列表、引用、代码块、视频、链接组、相册、间距、纯色背景**、自定义 HTML；组件既可点击添加，也可从组件库**拖拽到结构列表的任意位置**插入，列表内可拖拽排序。左侧面板顶部有 **「🧩 组件库 / ✨ 效果库」标签页**，点击切换；效果库内置打字机文字、流光渐变文字、漂浮卡片、飘落花瓣、闪烁星光、鼠标光晕 6 种特效，同样支持点击 / 拖拽添加。
- **后端**：Rust `moesite-core` 编译为 `moesite_core.dll`（`cdylib`），通过单一 C ABI 入口 `moesite_call(method, payload)` 供 .NET `DllImport` 调用；文件读写、校验、模板、渲染、导出、本地预览服务、最近项目全部在 Rust 中完成。
- **纯 exe**：`dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true` 生成一个 `MoeSiteStudio.exe`（自包含 .NET 运行时，Rust DLL 与 WebView2 加载器一起内嵌），不需要安装。
- **预览**：只有中间预览区嵌入 WebView2，显示 Rust 渲染出的真实本地静态网页（`http://127.0.0.1:随机端口`，仅本机回环，不访问互联网）；**预览与导出共用同一套渲染函数**，所见即所得。

### 与旧版相比的新交互

| 功能 | 说明 |
| --- | --- |
| 拖拽添加组件 | 左侧「组件库」的组件可以**拖拽**到「页面结构」列表的任意位置插入（蓝色插入线提示），也可以**直接拖到中间的预览页面上**（追加到页面末尾）；列表内还可以拖拽排序；单击组件则添加到当前选中区块之后。拖拽由编辑器根部的 Preview 鼠标事件统一启动（鼠标移出方块也不会丢失事件），拖到网页内容上时由编辑桥 JS 捕获并通知宿主添加 |
| 预览页直接拖动与缩放 | 在预览页面里**直接按住组件拖动**即可移动位置（跟手的组件副本 + 蓝色插入线 + 靠近窗口上下边缘自动滚动），松手后写回项目并刷新结构列表 / 详细设置；悬停或选中组件时出现**缩放手柄**：拖左右边调整宽度（`boxMaxWidth`，拖回全宽自动跟随页面容器）、拖底边调整高度（`boxMinHeight`，最小为内容自然高度）、拖右下角同时调整宽高，拖动时实时显示「宽 × 高」；详细设置 →「外观」同步新增「最小高度」滑块，宽度 / 高度设置随项目保存与导出 |
| 详细设置 · CSS代码 | 详细设置标签栏改为**自动换行胶囊**（不再互相遮挡重叠）；原「高级 · 代码」改为「**CSS代码**」，直接显示当前区块现有的 CSS（由外观、文字样式、按钮尺寸、自由位置与 customStyle 实时合成），修改后自动解析并同步回「外观」和基础设置，其余声明写入 `customStyle`，同时保留 customClass 输入 |
| 外观 · 按区块适配 | 「外观」按区块类型显示真正生效的设置：分隔线仅显示最大宽度 + 上下间距；间距区块仅显示上下间距；图片隐藏外层圆角（使用图片自身圆角）；无背景 / 边框 / 阴影的普通区块不显示无效果的「圆角大小」滑块（添加背景、边框或阴影后自动出现）；**卡片始终显示「卡片圆角」滑块，直接作用于卡片本身**（默认 24px，设为 0px 即为直角）；按钮的外观直接作用于按钮本身（颜色、圆角、内边距、边框、阴影、宽高，默认圆角 24px 且设为 0px 即为直角）；边框改为**下拉选择样式（无 / 实线 / 虚线 / 点线 / 双线）+ 粗细滑块 + 颜色选择器**，不再需要手写 CSS |
| 基础设置增强 | 对齐方式改为**下拉展开栏**并新增「**不对齐**」：选择后可直接在预览中按住组件拖到任意位置（写回 `freeX / freeY`，通过 `transform: translate` 实现，不影响其它区块排版）；含文字组件（标题/段落/卡片/列表/引用/按钮/链接组）新增**字体颜色、字体大小**；按钮新增**按钮颜色、文字颜色、字号、按钮宽度、按钮高度** |
| 按钮直接缩放 | 按钮区块的缩放手柄直接围绕按钮本身显示与拖动（拖边线 / 底边 / 右下角调整按钮宽高 `btnWidth / btnHeight`），外观与尺寸样式都写在按钮 `<a>` 上，**不再在按钮外围套一个框**；按钮文字居中，导出效果与预览一致 |
| 按钮 JS 逻辑 | 按钮新增「**JS 逻辑**」标签（以及基础设置里的输入框）：填写点击按钮时执行的 JavaScript（支持高亮 / 补全代码编辑器），渲染为 `onclick`；当跳转地址为 `#` 或为空时自动附加 `return false` 防止页面跳回顶部，填写真实链接时保留正常跳转 |
| 纯色背景 / 效果库 | 组件库新增「**纯色背景**」区块（可调背景颜色、高度、圆角）；组件库顶部独立出「**效果库**」标签页（点击切换），内置 6 种可添加的特效区块：打字机文字、流光渐变文字、漂浮卡片、飘落花瓣、闪烁星光、鼠标光晕，导出与预览共用同一套 CSS / JS 渲染 |
| 快捷键删除 | 选中组件后按 **Delete** 键即可删除（预览中由编辑桥捕获，WPF 界面中由根节点捕获；输入文字、代码编辑器或下拉框内不会误触发） |
| 页面右键菜单 | 页面标签的「✎ 重命名」按钮已移除，改为**右键点击页面标签**弹出圆角菜单进行重命名 / 删除；未保存退出提示改为自绘现代化圆角确认窗口（保存并退出 / 直接退出 / 继续编辑，支持 Esc 取消、Enter 保存） |
| 拖入动画 | 从组件库拖动组件到预览页面上时，页面内出现跟随指针的「松手添加组件」气泡与页面末尾的动画插入线，靠近上下边缘自动滚动；松手添加后新组件播放弹入动画并自动选中 |
| 主界面设置与多语言 | 首页右上角新增「⚙ 设置」入口；设置中新增**界面语言（简体中文 / English）**，切换后整体重建界面并保留未保存修改；按钮、菜单、标签页、字段、模板名称、提示与预览编辑桥气泡均支持英文 |
| 精简冗余按钮 | 移除预览栏中冗余的「刷新预览」按钮（编辑自动同步刷新）以及基础设置面板中与「详细设置 ↗」重复的「打开代码编辑器 / 打开 HTML 代码编辑器」按钮 |
| 单击看基础设置 | **单击**预览或结构列表中的组件：右侧栏自动切到「🧩 组件基础」标签，即时显示该组件的基础设置（文字、对齐、级别、链接、样式等），并可一键「详细设置 ↗」；右侧也可随时切回「⚙ 站点设置」|
| 双击打开详细设置标签页 | **双击**预览中的组件（或左侧结构列表的组件）：中间区域从预览切换为该组件的**详细设置页**（内容 / 样式 / 链接 / 图片 / 外观 · 自由度 / 高级 · 自定义代码等标签），**标签栏显示在中间区域底部**：`🖥 预览页` + 每个已打开的组件设置标签，点标签切换，**鼠标中键**（或标签上的 ✕）关闭标签页；可同时打开多个组件设置标签 |
| 页面内直接改文字 | 在预览里**单击**标题 / 段落 / 按钮文字 / 卡片标题与正文 / 卡片链接文字 / 图片说明，即可**直接输入修改**（内联编辑），输入内容实时写回项目模型，不会打断输入焦点；右侧基础设置同步刷新 |
| 现代代码编辑器 | 「HTML 源码 / 自定义 CSS / 自定义 JS / 自定义内联样式 / 代码块」等使用基于 **AvalonEdit** 的代码编辑器：语法高亮（HTML / CSS / JavaScript）、行号、自动缩进、Tab 转空格、括号与引号自动配对、撤销 / 重做（Ctrl+Z / Ctrl+Y）、查找（Ctrl+F）、**代码补全**（输入时自动弹出或 Ctrl+空格，方向键选择、回车 / Tab 插入，内置常用 HTML 标签与属性、CSS 属性片段、JS 关键字与常用片段）|
| 极高自由度 | ① 新增 **自定义 HTML 区块**：内容原样输出，可写 `<marquee>`、`<table>`、`<font>`、`<iframe>`、`<style>`、`<script>` 等（从老 IE 风格到现代效果都能做）；② 每个组件新增「**外观 · 自由度**」标签：背景（纯色 / 渐变）、圆角、内边距、上下外边距、最大宽度、最小高度、边框、柔和阴影；③ 每个区块「高级」标签页：`customClass` 类名 + 代码编辑器里写 `customStyle` 内联样式；④ 站点设置 →「高级 · 极致自由度」：全局**自定义 CSS** 与**自定义 JS**（追加到每个导出页面）；⑤ 页头 / 页脚独立开关；⑥ 主题预设、6 个颜色单独微调、4 种字体、3 种动效（花瓣 / 星光 / 无动效）|
| 编辑器设置 | 顶栏「⚙ 设置」可调整编辑器自身的 **浅色 / 深色模式**、**界面字号**（小 / 标准 / 大 / 特大）与**代码编辑器字号**；保存在本机 `prefs.json`，只影响编辑器界面，不会写入或影响导出的网站 |
| 自绘窗口与图标 | 自绘标题栏（应用图标 + 标题 + 最小化 / 最大化 / 关闭）、支持拖动标题栏与边框缩放、双击标题栏最大化；最大化时自动贴合工作区不遮挡任务栏；exe 与窗口均使用自绘应用图标 `Assets/app.ico` |
| Windows 11 风格与现代动效 | DWM 圆角窗口（`DWMWA_WINDOW_CORNER_PREFERENCE`）、深浅色 DWM 属性同步、保留 `WS_MINIMIZEBOX / WS_MAXIMIZEBOX` 以使用系统原生最小化 / 最大化动画；标题栏使用 Segoe Fluent Icons 窗口按钮并带悬停淡入底色；滚动条改为 12px 圆角细条、滑块改为圆点轨道；页面切换淡入上滑；按钮悬停缩放、卡片/组件悬停上浮、列表行与标签页悬停高亮；首页卡通形象换成会漂浮、眨眼、星星摇摆 / 闪烁的「云朵星灵」 |
| 深色模式切换 | 修复了切换深色模式时报错的问题（根因：WPF 封存模板时会冻结共享画刷，原地改颜色会抛冻结异常）。现在切换时会用全新主题画刷重建样式与整个窗口界面，并保留编辑器中未保存的修改；DWM 属性同步切换 |
| 空白模板保持纯白 | 修复了「空白模板添加组件后模板效果又回来」的问题：空白模板默认 `showHeader=false`、`showFooter=false`、`decorations=none`、纯白背景。添加组件后**不会**冒出导航栏、页脚、光斑、花瓣或入场动画；随时可在「站点设置 → 页头页脚 / 装饰动效」里手动打开 |
| 多页面 / 导出 / 图片导入 | 与旧版一致：顶部页面标签（新建 / 重命名 / 删除）、导出对话框（打开文件夹 / 在浏览器中打开）、图片导入到 `assets/`、校验提示点击跳转 |
| 命令行打开 | `MoeSiteStudio.exe "D:\某个项目文件夹"` 可直接打开已有项目（也可把快捷方式指向项目文件夹）|

### 构建桌面版

```powershell
# 1) 编译 Rust 核心 DLL（需要 Rust 工具链；仅普通 cdylib，无需 MSVC）
cd src-tauri/core
cargo build --release --lib        # 产出 src-tauri/target/release/moesite_core.dll

# 2) 编译 / 运行 WPF 前端（需要 .NET 8 或更高版本的 SDK，Windows）
cd desktop/MoeSiteStudio
dotnet build -c Release            # 运行 bin/Release/net10.0-windows/MoeSiteStudio.exe

# 3) 发布为单个 exe（输出到项目根目录的 release/ 文件夹）
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true `
  -o ../../release
```

> 说明：`MoeSiteStudio.csproj` 目标框架为 `net10.0-windows`（本机 SDK 10.0.405）。如果使用 .NET 8 SDK，把 `TargetFramework` 改为 `net8.0-windows` 即可，代码无需修改。
> 发布产物：`release/MoeSiteStudio.exe`（项目根目录的 `release` 文件夹）单文件约 60 MB，已内嵌 .NET 运行时、`moesite_core.dll` 与 `WebView2Loader.dll`，可只拷贝这一个 exe 到任意空目录直接运行。
> 预览区依赖系统自带的 WebView2 Runtime（Windows 11 内置，Windows 10 通常已随 Edge 安装）；应用界面本身完全不依赖 WebView2。

### 目录结构（桌面版）

```text
desktop/MoeSiteStudio/
├─ MoeSiteStudio.csproj      # net10.0-windows, UseWPF, Microsoft.Web.WebView2, AvalonEdit, 内嵌 moesite_core.dll, ApplicationIcon
├─ Assets/app.ico            # 应用图标（窗口、标题栏、exe 图标）
├─ App.cs                    # [STAThread] 入口（支持命令行项目路径、启动异常日志）
├─ MainWindow.cs / .Chrome.cs / .Util.cs   # 自绘标题栏窗口：首页 ↔ 编辑器、Toast、退出保存确认、设置后重建、最大化贴合工作区
├─ Win11.cs                  # Windows 11 窗口适配：DWM 圆角 / 深浅色属性 / 原生窗口动画所需样式
├─ LandingView.cs            # 水色/深色大厅：英雄区 + 动画看板娘「云朵星灵」 + 4 模板卡片 + 最近打开
├─ NewProjectDialog.cs       # 新建项目（名称 + 2×2 模板选择 + 保存位置）
├─ Prefs.cs                  # 编辑器偏好设置（深浅色 / 界面语言 / 界面字号 / 代码字号，本机 prefs.json）
├─ SettingsDialog.cs         # 「⚙ 设置」对话框
├─ CodeEditor.cs             # 现代代码编辑器（AvalonEdit：语法高亮 / 行号 / 自动缩进 / 括号配对 / 查找 / 代码补全）
├─ EditorView*.cs            # 编辑器（按职责拆成多个 partial 文件）：
│   ├─ EditorView.cs         #   字段与整体布局（顶栏 / 三栏）、快照与停用
│   ├─ EditorView.Model.cs   #   14 种区块元数据、默认值、摘要
│   ├─ EditorView.Panels.cs  #   顶栏、页面标签、组件库（拖拽添加）、结构列表（双击详细设置/拖拽排序）、区块增删改
│   ├─ EditorView.Preview.cs #   WebView2 预览、同步、编辑桥消息（选中/内联文字/双击）、保存、导出、校验弹层
│   ├─ EditorView.Workspace*.cs  # 中间工作区：预览页 ↔ 详细设置页 + 底部标签栏（中键关闭）
│   ├─ EditorView.Basic*.cs  #   右侧「组件基础」设置面板（单击组件时显示）
│   ├─ EditorView.Detail*.cs #   详细设置页标签（内容/样式/外观/高级）与各类型字段
│   ├─ EditorView.Fields*.cs #   字段工厂（文本框/颜色/图片/链接/分段/代码编辑器）
│   ├─ EditorView.Site.cs    #   右侧「站点设置」（页头页脚开关、主题预设、配色、字体动效、自定义 CSS/JS 代码编辑器）
├─ ExportDialog.cs           # 导出对话框（文件列表 / 打开文件夹 / 浏览器打开）
├─ Dialogs.cs                # 确认、输入框、颜色选择器
├─ Bridge.cs                 # 注入预览页面的编辑桥 JS（仅预览生效，导出不含）
├─ BridgeDrag.cs             # 注入预览页面的「直接拖动排序 / 自由拖动 / 按钮与区块手柄缩放」JS（仅预览生效，导出不含）
├─ L.cs / L.En*.cs           # 界面多语言（简体中文 / English）与英文字典
├─ EditorView.Appearance.cs  # 按区块类型适配的「外观」标签与边框样式选择器
├─ EditorView.CssCode.cs     # 「CSS代码」标签：合成当前区块 CSS
├─ EditorView.CssParse.cs    # 「CSS代码」修改解析并同步回区块属性
├─ Core.cs                   # FFI 封装、JSON 工具、诊断日志
├─ Ui.cs / Ui.Styles*.cs     # 水色/深色主题画刷（切换时重建）、悬停 / 淡入动画工具、现代圆角控件样式（TextBox/CheckBox/ComboBox/TabControl/ListBox/ToolTip/ScrollBar/Slider 等）
└─ GlobalUsings.cs

release/                      # dotnet publish 单文件产物（MoeSiteStudio.exe，git 忽略）

src-tauri/core/
├─ Cargo.toml                # crate-type = ["rlib", "cdylib"]
├─ src/ffi.rs                # C ABI 统一入口 moesite_call / moesite_free
├─ examples/make_project.rs  # 测试用：按模板创建项目
└─ ...                       # 其余模块（models/validate/templates/project/render/export/preview/recent）
```

---

## 🗂️ 旧版：Tauri + Web 前端（保留参考）

以下内容描述的是上一代 Tauri 2 + Preact/TypeScript 前端版本（`src/`、`src-tauri/src` 等），其 Rust 核心 `src-tauri/core` 仍被桌面版直接复用（并新增了 FFI、自定义代码/HTML 区块、页头页脚开关等功能）。

---

## ✨ 功能特性（第一版）

| 模块 | 说明 |
| --- | --- |
| 项目管理 | 新建（从模板）、打开已有项目、保存（`Ctrl+S`）、最近打开列表（最多 10 个，存于应用配置目录 `recent.json`）。项目文件夹包含 `project.json`、`assets/` 和 `export/` |
| 区块组件 | 标题、段落、图片、按钮、卡片、分隔线。采用**上下排列的有序区块列表**，支持新增、删除、复制、上移 / 下移（第一版不做自由拖拽） |
| 编辑界面 | 左侧：组件库 + 页面区块列表；中间：实时预览（仿浏览器外框，支持桌面 / 手机宽度切换与刷新）；右侧：区块属性面板 + 站点设置 |
| 实时预览 | 由 Rust 在 `127.0.0.1` 随机端口启动本地临时静态服务，编辑器 iframe 直接加载渲染结果。**预览与导出共用同一套渲染函数**，所见即所得；编辑后约 0.3 秒自动刷新，并保持滚动位置 |
| 模板系统 | 4 个内置模板：🌸 樱色个人主页（双页面）、🌙 星夜作品集（深色星夜）、🍀 薄荷小介绍（一页式）以及 📄 **空白模板**（初始就是一张**纯白空白页**：没有页头、页脚、装饰和任何预设区块；添加区块后依然保持纯白、不会冒出导航栏/页脚/装饰，需要时可在「站点设置 → 页头页脚 / 装饰动效」里手动打开）。每个模板 = 一份默认 `project.json`（前三个另带 SVG 插图素材） |
| 多页面 | 顶部页面标签，支持新建 / 重命名 / 删除页面；多页面时自动生成站点顶部导航，按钮和卡片支持跳转到站内页面 |
| 站点设置 | 站点标题、描述、页脚文字（支持 `{year}` / `{siteTitle}`）、5 套配色预设（💧 水色澄空 / 🌸 樱粉甜心 / 🌙 星夜幻想 / 🍀 薄荷苏打 / 🍑 蜜桃奶油）、6 个颜色单独微调、4 种字体风格、3 种背景装饰动效（飘落花瓣 / 闪烁星光 / 无动效） |
| 图片管理 | 在属性面板选择本地图片 → 复制到项目 `assets/` 并规范化文件名（同名不同内容自动追加 `-2`）；也可直接填写网络图片地址 |
| 校验与提示 | 顶栏「项目检查」：错误阻止保存 / 导出（如缺少首页、未知区块类型、别名冲突）；提示不会阻止（如未选图片、空链接、待补文字），点击可定位到对应页面和区块 |
| 导出 | 输出纯静态站点：各页面 `.html`、`style.css`、`site.js`、`favicon.svg` 以及被引用到的 `assets/` 图片。导出对话框可一键「在浏览器中打开」或「打开导出文件夹」 |
| 本地数据 | 无数据库、无账号、无网络请求；`project.json` 是唯一数据源，可直接拷贝整个项目文件夹迁移或备份 |

**非目标（第一版不做）**：自由像素级拖拽、AI 生成、账号系统、云同步、复杂响应式编辑器、多人协作、部署功能、WordPress 对接。

---

## 🧱 技术栈与架构

```text
┌─────────────────────────────── Tauri 窗口（WebView2）───────────────────────────────┐
│  前端 Preact + TypeScript（src/）                                                    │
│  首页 Landing │ 编辑器 Editor（组件库 / 实时预览 iframe / 属性面板）                 │
└───────────────┬───────────────────────────────────────────────┬─────────────────────┘
                │ invoke 命令（src-tauri/src/commands.rs 薄层）   │ iframe 加载 http://127.0.0.1:port
                ▼                                               ▼
┌────────────────────────────── moesite-core（src-tauri/core，纯 Rust 库）──────────────┐
│ models 数据模型 │ validate 校验 │ templates 模板 │ project 项目读写/图片导入           │
│ render 静态渲染（HTML/CSS/JS）│ export 导出 │ preview 本地预览服务 │ recent 最近项目   │
└──────────────────────────────────────────────────────────────────────────────────────┘
```

- **Rust 负责重活**：文件读写、项目校验、模板加载、静态渲染、导出、本地预览服务。
- **前端只负责编辑器、预览与交互**：所有数据操作都通过 `invoke` 调用 Rust 命令。
- **预览 = 导出**：`preview.rs` 与 `export.rs` 都调用 `render.rs` 中的同一组函数（`render_page_html` / `render_css` / `render_site_js` / `render_favicon`），不存在第二套“假画布”渲染。

### 目录结构

```text
Personal Website Builder/
├─ package.json / tsconfig.json / vite.config.ts / index.html   # 前端工程
├─ public/favicon.svg                                           # 编辑器窗口图标
├─ scripts/generate_icons.py                                    # 生成应用图标（Pillow）
├─ src/                                                         # 前端源码
│  ├─ main.tsx / app.tsx
│  ├─ lib/            types.ts api.ts blocks.ts project.ts themes.ts color.ts format.ts id.ts
│  ├─ components/     Landing Editor TopBar BlockLibrary BlockList PreviewPane
│  │                  PropertiesPanel BlockInspector ExportModal NewProjectModal
│  │                  PageDialog Modal Toast fields TemplateThumb Mascot icons
│  └─ styles/         base.css landing.css editor.css panels.css
└─ src-tauri/                                                   # Tauri 应用（Rust）
   ├─ Cargo.toml                # 应用包 + workspace（成员：core）
   ├─ tauri.conf.json           # 窗口 / 打包配置
   ├─ capabilities/default.json # 主窗口权限（core + dialog）
   ├─ icons/                    # 应用图标（PNG + ICO）
   ├─ src/                      # Tauri 薄层：main.rs / lib.rs / commands.rs
   └─ core/                     # moesite-core：可独立测试的核心库
      ├─ src/                   # models validate templates project render export preview recent error
      │  └─ assets/             # site.css / site.js（导出网站使用的样式与脚本模板）
      ├─ templates/             # 4 个内置模板的 project.json（含 blank.json）+ assets/*.svg
      └─ tests/core_tests.rs    # 集成测试（模板/校验/渲染/导出/预览服务/项目读写…）
```

---

## 🛠 环境要求

| 依赖 | 版本 | 说明 |
| --- | --- | --- |
| Windows | 10 / 11 x64 | 需要 WebView2 运行时（Windows 11 自带；Win10 可由 Tauri 安装包自动安装） |
| Node.js | ≥ 20（已在 v26 LTS 上验证） | 构建前端与运行 Tauri CLI |
| Rust | stable ≥ 1.77 | 通过 [rustup](https://rustup.rs) 安装，Windows 官方推荐 `stable-x86_64-pc-windows-msvc` 工具链 |
| MSVC Build Tools | Visual Studio 2022 生成工具（“使用 C++ 的桌面开发”） | Tauri 在 Windows 上链接依赖时需要 MSVC 链接器 |

> 说明：本仓库的 Rust 核心库（`moesite-core`）不依赖任何原生库，可以在任意 Rust 目标上编译与测试（包括 `x86_64-pc-windows-gnu` + MinGW gcc）。但**完整打包 Tauri 应用**请使用官方要求的 MSVC 工具链 + WebView2。

## 🚀 开发与运行

```bash
# 1. 安装前端依赖
npm install

# 2. 开发模式运行（同时启动 Vite 开发服务器 :1420 与 Tauri 窗口）
npm run tauri dev

# 仅启动前端开发服务器（在浏览器中打开只会看到提示页，因为它不在 Tauri 环境里）
npm run dev

# 前端类型检查 + 构建（产物在 dist/）
npm run build
```

首次运行 `tauri dev` 会编译 Rust 依赖，需要几分钟；之后是增量编译。前端改动热更新，Rust 改动会自动重新编译并重启窗口。

> ⚠️ 注意：**debug 构建的 exe 依赖 Vite 开发服务器**（`http://localhost:1420`），不能脱离 `tauri dev` / `npm run dev` 独立运行；想要独立运行、分发给别人的 exe，请看下面的 **release 打包**。

## ✅ 测试

```bash
# 运行核心库集成测试（不依赖 Tauri，秒级完成）
cargo test --manifest-path src-tauri/core/Cargo.toml
# 等价写法：在 src-tauri 目录下执行 cargo test -p moesite-core
```

测试覆盖：4 个内置模板（含空白模板）的完整性与校验、空白模板的创建 / 渲染 / 保存 / 导出、页面 / 链接 / 颜色渲染、HTML 转义与危险链接过滤、校验错误与提示、项目新建 / 打开 / 保存往返、图片导入（命名规范化、去重、同名追加 `-2`）、静态导出（文件清单、资源去重、缺图提示）、本地预览服务（HTML / CSS / JS / 图标 / 图片 / 404 / 路径穿越防护 / 草稿更新）、最近项目持久化。

### 直接导出模板预览（开发小工具）

不想打开应用也可以把内置模板直接导出成静态网站，在浏览器里查看渲染效果：

```bash
cargo run --manifest-path src-tauri/core/Cargo.toml --example export_demo -- sakura ./export-demo/sakura
cargo run --manifest-path src-tauri/core/Cargo.toml --example export_demo -- starry ./export-demo/starry
cargo run --manifest-path src-tauri/core/Cargo.toml --example export_demo -- mint   ./export-demo/mint
```

## 📦 打包 Windows .exe

```bash
# 只生成可执行文件（最快，产物：src-tauri/target/release/moesite-builder.exe）
npm run tauri build -- --no-bundle

# 生成 exe + NSIS 安装包（首次会自动下载 NSIS）
npm run tauri build
```

> 不使用 Tauri CLI、手动用 cargo 打包时，**必须启用 `custom-protocol` feature**（Tauri CLI 会自动加上），否则 exe 仍会去加载 `http://localhost:1420`：
>
> ```bash
> npm run build   # 先构建前端 dist/
> cargo build --release --manifest-path src-tauri/Cargo.toml --features custom-protocol
> # 产物：src-tauri/target/release/moesite-builder.exe（内嵌前端，独立运行）
> ```

产物位置：

| 产物 | 路径 |
| --- | --- |
| 可执行文件 | `src-tauri/target/release/moesite-builder.exe` |
| NSIS 安装包 | `src-tauri/target/release/bundle/nsis/` 下的 `*-setup.exe` |

> 后续要支持 macOS / Linux：Tauri 配置、前端与 `moesite-core` 都是跨平台的，只需在对应系统上安装工具链并执行 `npm run tauri build`，再为 `bundle.icon` 补充 `icon.icns`（macOS）等图标即可。

### 重新生成应用图标（可选）

```bash
pip install pillow
python scripts/generate_icons.py
```

---

## 🗂 数据结构（project.json）

项目文件夹结构：

```text
我的小站/
├─ project.json   # 页面数据（唯一数据源，UTF-8 的 JSON）
├─ assets/        # 图片素材（模板自带素材 + 用户导入的图片）
└─ export/        # 默认导出目录（导出时可在对话框里更换）
```

`project.json` 示例（节选）：

```json
{
  "formatVersion": 1,
  "id": "prj_3f9a1c2b",
  "name": "小樱的小站",
  "createdAt": "2026-12-15T10:00:00Z",
  "updatedAt": "2026-12-15T10:05:00Z",
  "settings": {
    "siteTitle": "小樱的小站",
    "siteDescription": "小樱的个人小站。",
    "footerText": "© {year} {siteTitle} ✿ 用 ♡ 制作",
    "decorations": "petals",
    "theme": {
      "preset": "sakura", "mode": "light",
      "primary": "#ff6fa5", "accent": "#8b7cff",
      "background": "#fff5f9", "surface": "#ffffff",
      "text": "#3a2b4d", "muted": "#8a7a9e",
      "font": "rounded"
    }
  },
  "pages": [
    {
      "id": "pg_1a2b3c4d",
      "title": "首页",
      "slug": "index",
      "isHome": true,
      "blocks": [
        { "id": "blk_5e6f7a8b", "type": "heading",
          "props": { "text": "你好呀，我是小樱 ✿", "level": 1, "align": "center", "color": "", "anchor": "" } },
        { "id": "blk_9c0d1e2f", "type": "button",
          "props": { "label": "认识一下小樱", "href": "page:about", "style": "primary", "align": "center", "newTab": false } }
      ]
    }
  ]
}
```

### 字段说明

- **页面 `pages[]`**
  - `slug`：页面别名。首页固定为 `index`（导出 `index.html`），其它页面为 `page-N`（导出 `page-N.html`）；`assets`、`style.css`、`site.js`、`favicon.svg` 为保留名。
  - `isHome`：有且只能有一个 `true`。
- **区块 `blocks[]`**：`{ id, type, props }`，`type` 为以下六种之一：

| type | props 字段 |
| --- | --- |
| `heading` 标题 | `text`、`level`(1/2/3)、`align`(left/center/right)、`color`(空=主题色)、`anchor`(可选锚点名称，字母开头) |
| `paragraph` 段落 | `text`(支持换行)、`size`(sm/md/lg)、`align`、`color`(空=主题色) |
| `image` 图片 | `src`(assets/… 或 https://…)、`alt`、`caption`、`width`(full/wide/medium/small)、`radius`(0–64)、`align` |
| `button` 按钮 | `label`、`href`、`style`(primary/soft/ghost)、`align`、`newTab`(bool) |
| `card` 卡片 | `title`、`text`、`image`、`linkLabel`、`href`、`layout`(vertical/horizontal)、`accent`(bool 渐变描边) |
| `divider` 分隔线 | `style`(solid/dashed/dotted/gradient)、`color`、`width`(full/medium/small) |

### 链接写法

| 写法 | 导出结果 |
| --- | --- |
| `page:<slug>`（如 `page:about`）或直接写页面别名 `about` | 对应页面文件，如 `about.html` / `index.html` |
| `#works` | 原样保留；在标题区块的「锚点名称」里填 `works` 即可作为滚动目标（`#top` 回到顶部） |
| `https://…` / `http://…` / `mailto:…` / `tel:…` | 原样保留 |
| 空或危险协议（`javascript:`、`vbscript:`、`data:` 等） | 统一替换为 `#`，并在校验中给出提示 |

> 属性面板的链接输入框下方提供「或选择跳转到站内页面…」下拉框，选中后会自动写入 `page:<slug>`，普通用户无需手写别名。

---

## 📤 导出产物

导出到指定文件夹（默认 `<项目>/export`）后得到一份**完全自包含的纯静态网站**：

```text
export/
├─ index.html          # 首页
├─ about.html          # 其它页面（<slug>.html）
├─ style.css           # 主题变量 + 全部样式（由 render_css 生成）
├─ site.js             # 装饰动效（花瓣/星光）+ 入场动画 + 预览滚动记忆
├─ favicon.svg         # 按主题色生成的站点图标
└─ assets/             # 仅复制被页面引用到的图片（webp/png/svg… 原样复制）
```

特点：

- 双击 `index.html` 即可在任意现代浏览器中离线打开，不需要服务器，也不需要联网；
- 直接把整个文件夹上传到任意静态托管（GitHub Pages、Netlify、对象存储等）即可发布（第一版不包含部署功能）；
- 导出前会自动保存项目；存在“错误”时禁止导出，仅有“提示”时照常导出并在结果中列出；
- 同名文件会被覆盖，文件夹里的其它文件不会被删除；导出目录不能是项目文件夹本身。

## 🌐 本地预览服务

- 由 `moesite-core::preview::PreviewManager` 启动，`tiny_http` 绑定 `127.0.0.1:0`（随机空闲端口），只监听本机回环地址；
- 路由：`/` 与 `/index.html`（首页）、`/<slug>.html`（其它页面）、`/style.css`、`/site.js`、`/favicon.svg`、`/assets/<文件名>`；其余返回 404；
- 响应头带 `Cache-Control: no-store`，图片直接读取项目 `assets/` 目录（带文件名安全校验，拒绝 `..`、路径分隔符等）；
- 编辑器每次修改草稿后（防抖 320ms）调用 `preview_update` 推送最新 `Project`，Rust 端版本号 +1 并即时重新渲染，前端把 iframe 的 `src` 换成带新 `?v=` 的地址即可刷新；
- iframe 内的 `site.js` 检测到自己被嵌入时，会通过 `postMessage` 上报滚动位置；前端在刷新时把位置写进 `_scroll` 查询参数，页面加载后自动恢复滚动位置，编辑长页面时不会“跳回顶部”；
- 预览里的链接守卫：点击站内页面链接（如 `about.html`）时 `site.js` 会通知编辑器自动切换到对应页面标签；点击外部链接则调用系统默认浏览器打开，避免 iframe 跳走；
- 预览服务与导出共用 `render.rs`，因此看到的页面就是最终导出的页面。

## 🧩 模块划分速览

**Rust 核心库 `moesite-core`（`src-tauri/core`）**

| 模块 | 职责 |
| --- | --- |
| `models.rs` | `Project` / `Page` / `Block` / `SiteSettings` / `Theme` 等数据结构与命令返回值，对应 `project.json` |
| `validate.rs` | 校验：错误（阻止保存/导出）与提示（不阻止），块级问题带 `pageId` / `blockId` 便于界面定位 |
| `templates.rs` | 4 个内置模板（`include_str!` 编译进二进制，含空白模板），实例化时重新生成全部 id 与时间戳 |
| `project.rs` | 新建 / 打开 / 保存（原子写入）/ 图片导入（命名规范化、去重）/ 名称清洗 |
| `render.rs` | 把项目渲染为 HTML / CSS / favicon；链接解析、颜色规范化、HTML 转义、危险协议过滤 |
| `export.rs` | 导出静态站点：页面、共享资源、按引用复制图片，统计文件与大小，汇总提示 |
| `preview.rs` | 本地预览服务：`PreviewManager`（启动/更新/停止）+ 简易 HTTP 路由 |
| `recent.rs` | 最近打开列表的读取、保存、去重、截断（最多 10 条） |
| `error.rs` | 统一错误 `AppError { code, message }` |
| `assets/site.css`、`assets/site.js` | 导出网站的样式与脚本模板（`{{THEME_VARS}}` 由 Rust 动态替换） |

**Tauri 壳（`src-tauri/src`）**：`main.rs` 入口；`lib.rs` 注册插件、全局状态与命令；`commands.rs` 把 `moesite-core` 暴露为 `#[tauri::command]`（模板列表、默认目录、新建/打开/保存、校验、图片导入、导出、预览启动/更新/停止、最近项目、用系统默认程序打开文件/文件夹）。

**前端（`src/`）**：`lib/` 放类型、`invoke` 封装、区块元数据、主题预设与工具函数；`components/` 每个文件对应一个界面部件（首页、编辑器、顶栏、组件库、区块列表、预览、属性面板、各弹窗等）；`styles/` 按 `base / landing / editor / panels` 拆分。

## ⚠️ 已知限制与后续路线

- 第一版没有撤销 / 重做；删除区块、页面之前请留意（删除页面会弹确认框）。
- 区块是上下排列的列表，不支持自由拖拽布局；不支持自定义 HTML / CSS 区块。
- 页面别名由程序自动生成（首页 `index`，其余 `page-N`），暂不支持手动修改。
- 图片只支持本地导入或填写网络地址，不提供裁剪 / 压缩。
- 导出不会清理目标文件夹中上一次留下的旧文件。
- 后续计划：撤销重做、更多区块（列表、相册、时间线等）与模板、页面别名编辑、产物预览截图、macOS / Linux 安装包、部署向导。

## ❓ 常见问题（FAQ）

**Q：`npm run tauri dev` 提示找不到 Rust / cargo？**
安装 [rustup](https://rustup.rs) 后重新打开终端，并确认 `cargo --version` 可用。

**Q：双击运行 `src-tauri/target/debug/moesite-builder.exe`，窗口里提示「localhost 拒绝连接 / ERR_CONNECTION_REFUSED」？**
debug 构建（`cargo build`）**不会内嵌前端**，它加载的是 Vite 开发服务器 `http://localhost:1420`，所以只有 `npm run tauri dev`（或先 `npm run dev` 保持运行）时才能访问。想要**独立运行的可执行文件**，请构建启用了 `custom-protocol` feature 的 release 版：`npm run tauri build -- --no-bundle`，或手动执行 `npm run build` 后 `cargo build --release --manifest-path src-tauri/Cargo.toml --features custom-protocol`（产物 `src-tauri/target/release/moesite-builder.exe`，约 10 MB，内嵌 `dist/` 前端产物，不依赖任何本地端口或开发服务器）。

**Q：Windows 上编译 Tauri 报链接错误（link.exe not found 等）？**
需要安装 Visual Studio 2022 生成工具里的「使用 C++ 的桌面开发」工作负载（MSVC 工具链），这是 Tauri 官方要求的 Windows 构建环境。

**Q：可以只用 MinGW（GNU 工具链）吗？**
`moesite-core` 核心库与它的测试不依赖任何原生库，用 `x86_64-pc-windows-gnu` 也能编译运行（在安装了 `rust-mingw` 组件的较新工具链上，可通过 `RUSTFLAGS="-C linker=rust-lld -C link-self-contained=yes"` 让 rustc 使用自带的链接器和 MinGW 库）。但完整的 Tauri 桌面应用（WebView2 绑定）仍建议使用官方支持的 MSVC 工具链。

**Q：导出的网页需要联网吗？**
不需要。`style.css`、`site.js`、`favicon.svg` 都是本地文件，字体使用系统字体栈；只有你主动填写了 `https://` 的图片或链接时才会访问网络。

**Q：项目保存在哪里？可以换位置吗？**
新建项目时默认保存在「文档/MoeSiteProjects/项目名」，可以在新建对话框里点「更改文件夹…」选择任意位置。项目就是一个普通文件夹，可以直接拷贝或备份。

**Q：导出的网站在哪里？**
默认在 `<项目文件夹>/export`，也可以在导出对话框里换到任意文件夹（不能是项目文件夹本身）。

## 📄 License

MIT


