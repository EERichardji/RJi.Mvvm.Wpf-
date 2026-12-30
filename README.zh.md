# RJi.Mvvm.Wpf

[English](README.md)

基于 `CommunityToolkit.Mvvm` 与 `Microsoft.Extensions.DependencyInjection` 构建的 WPF MVVM 框架（.NET 8 / .NET Framework 4.8）。在一个轻量包中提供区域导航、对话框、命令、消息、有序参数与依赖注入，应用模块化由宿主项目自行组织。

> **⚠️ .NET Framework 4.8**：源生成器要求使用 SDK 风格项目（`Microsoft.NET.Sdk`）并设置 `<LangVersion>latest</LangVersion>`，迁移步骤见完整手册。

主要应用场景为**工业自动化（工控）开发**。每个命名区域持有一组视图实例，`NavigateTo` 使用这组实例复用或创建视图。

- **MVVM 基础** — ObservableObject、RelayCommand、自动派发到 UI 线程的 Messenger
- **编译期注册** — Roslyn 增量源生成器在编译期将显式 View–ViewModel 绑定、DI 注册（12 个生命周期特性）、ViewModel 定位器与宿主适配器映射输出为 C# 源码（`[NavigationTarget]`、`[DialogTarget]`、`[AddSingleton]`、`[ViewModelLocator]`、`[ViewZoneAdapter]` 等），通过一次 `AddGeneratedRegistrations()` 调用生效；CommunityToolkit.Mvvm 的 `[ObservableProperty]` 与 `[RelayCommand]` 生成器与之配套。启动时无需程序集扫描，也不依赖命名约定反射
- **区域导航** — 支持 ContentControl、TabControl 与 ItemsControl，提供生命周期、历史、实例复用与可扩展宿主适配器
- **区域成员** — `IViewZoneManager` 按区域名管理成员，`IViewZone.ViewsStateChanged` 报告提交后的成员与活动状态快照
- **对话框窗口** — 内置 DialogWindow，支持生命周期钩子、自定义窗口与可 await 的 `ShowAsync` / `ShowDialogAsync`
- **DI 容器** — 基于 `IServiceCollection`，12 个 DI 生命周期特性覆盖全部生存期
- **导航服务** — 区域注册表、确认回调、ViewModel 定位器，以及各区域导航服务的开始与完成通知
- **UI 线程派发** — `IUIDispatcher` 接口，安全地将后台线程操作切换到 UI 线程
- **复合命令** — `CompositeCommand` 以 `All` / `Any` 执行模式将子命令合并为一个按钮入口

对话框窗口样式示例：[HandyControl (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.dialog.en.md) / [HandyControl (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.dialog.zh.md) · [MaterialDesignThemes (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.dialog.en.md) / [MaterialDesignThemes (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.dialog.zh.md)

## 4.0.1

4.0.1 将 `NavigationHistoryEntry` 收紧为只读输出模型：构造函数改为 internal，`Timestamp` 构造后不可变。条目由导航引擎创建，通过 `Journal.BackStack` / `CurrentEntry` 读取。Demo 改为引用已发布的 NuGet 包并对齐命名空间与文件夹结构。详见[完整升级说明](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/CHANGELOG.md)。

## 4.0.0

4.0.0 是相对 3.0.0 的破坏性升级：导航迁移到命名区域与按视图隔离的 DI 作用域，新增成员 API、有序参数，并刷新了对话框结果。

- 三个内置适配器覆盖 `ContentControl`、`TabControl` 与 `ItemsControl`。前两者最多一个活动成员，`ItemsControl` 的全部成员同时活动。内置与自定义适配器共用 `IViewZoneHostAdapter`。通过 `AddViewZoneAdapter` 或 `[ViewZoneAdapter]` 按控件类型注册自定义适配器；查找先匹配运行时类型，再沿基类向上，同类型最后一次注册生效。`ListBox` 默认使用 `ItemsControl` 适配器；为相应列表类型注册基于 `SelectorViewZoneAdapterBase<TControl>` 的适配器，可支持单选及离开被否决时恢复原选择。
- 通过 `IViewZoneManager` 按名称定位区域。每个区域以 `ViewZoneEntry.ViewKey` 标识成员，提供 `AddView`、`RemoveView` 与 `RemoveAllViews`，成员操作不写导航历史。清空区域先与活动成员确认再一次提交，保留区域注册、共享上下文与历史。`CreateScope()` 与 `AddView(viewKey, createScope: true)` 可隔离同名子区域。通过 `ViewsState` 或 `GetViewsState` 读取成员快照，在区域实例上订阅 `ViewsStateChanged`。
- 区域的 `NavigationService` 提供 `Journal`、`NavigationStarting` 与 `NavigationCompleted`。完成事件与导航回调共享同一个只读 `INavigationResult`；成功状态为 `NavigationStatus.Success`。`LimitNavigationHistory` 限制每个区域的历史总条数，包含当前项及前后双向条目。
- `INavigationLifecycle` 通过 `OnNavigationEntered` 与 `OnNavigationExiting` 报告进入与离开；`INavigationReusePolicy`、`INavigationRetentionPolicy` 与 `INavigationHistoryRecordingPolicy` 分别控制复用、保留与历史记录；`IConfirmNavigationRequest` 负责离开确认。
- `NavigationParameters` 与 `DialogParameters` 是有序多值集合，索引器只读。`Add` 追加同键值，单值读取返回首项，`GetValues<T>` 按顺序读取重复键。导航在查询串值之后追加显式参数，完整注册键通过 `NavigationContext.ViewKey` 读取。入口参数可写，上下文、历史条目与对话框结果提供 `IReadOnlyParameters` 快照。
- `Show` 与 `ShowDialog` 通过回调交付 `IDialogResult`；`ShowAsync` 与 `ShowDialogAsync` 在对话框作用域清理后返回结果。通过 `Button` 读取按钮选择，通过 `RequestClose` 或 `IDialogWindow.CloseResult` 提交 `DialogCloseResult`。`CloseAttemptFailed` 报告关闭确认阶段异常，此时对话框保持打开以便重试。导航与对话框结果均支持 `EnsureSuccess()`。
- 在 XAML 中使用 `ViewZone.InitialView` 与 `ViewZone.Context` 声明初始视图与共享数据；使用 `DialogProperties.WindowStyle` 与 `DialogProperties.WindowStartupLocation` 自定义对话框宿主。XAML 命名空间 URI 为 `http://rji.mvvm.wpf/xaml`（3.0.0 为 `http://rji.mvvm.wpf/views`），`rji` 前缀不变。C# 导出类型为 `RJi.Mvvm.Wpf.Navigation.Xaml.ViewZone` 与 `RJi.Mvvm.Wpf.Dialogs.Xaml.DialogProperties`，后者替代 3.0.0 的 `RJi.Mvvm.Wpf.Dialogs.XamlExports.Dialog`。

[完整升级说明](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/CHANGELOG.md) [GitHub 项目](https://github.com/EERichardji/RJi.Mvvm.Wpf-)

---

## 3.0.0

从 2.2.0 升级时：

- 每个导航视图与其 ViewModel 按视图实例共享一个 DI 作用域；视图被淘汰或区域卸载时释放 Scoped 依赖。工作线程发起的导航请求排队到 WPF Dispatcher，通过导航回调观察完成。
- `UIThread` 消息处理函数未捕获的异常现交由 WPF 应用的 `DispatcherUnhandledException` 事件处理。
- 导航与对话框可独立使用相同的键；同一类别内将相同键绑定到不同 View 或 ViewModel 会在注册时抛出异常。
- 对话框结果回调在清理窗口内容与 DataContext 之后执行；新增的 `ShowAsync` 与 `ShowDialogAsync` 返回可 await 的结果。

---

[完整文档 (English)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.en.md) | [完整文档 (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.zh.md)

三方主题宿主示例：[HandyControl (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.en.md) / [HandyControl (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.zh.md) · [MaterialDesignThemes (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.en.md) / [MaterialDesignThemes (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.zh.md)

演示程序（引用公开 NuGet 包 `RJi.Mvvm.Wpf` 4.0.0）：[Demo/](Demo/)
