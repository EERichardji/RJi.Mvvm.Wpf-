# 更新日志

本文件记录 `RJi.Mvvm.Wpf` 各版本的可观察变化，格式遵循 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

## [4.0.1] — 2026-12-30

> 4.0.0 发布后的 API 收口与配套示例、文档更新。运行时导航、区域成员、对话框与参数行为未发生变化；源码级破坏性改动仅涉及此前无法用于写入历史的 `NavigationHistoryEntry` 公开构造。

### 变更（破坏性）

- `NavigationHistoryEntry` 收紧为只读输出模型：两个构造函数由 `public` 改为 `internal`，`Timestamp` 由 `{ get; internal set; }` 改为纯 `{ get; }`。条目仍由导航引擎在成功导航时创建，经 `INavigationHistory.BackStack` 与 `INavigationHistory.CurrentEntry` 读取；`ViewZoneName`、`ViewKey`、`Parameters`、`Timestamp` 四个成员以及参数只读快照语义不变。4.0.0 中 `INavigationHistory` 未提供公开写入通道，公开构造无法把条目加入历史或传给任何公开 API，因此正常业务代码不受影响；若存在自行 `new NavigationHistoryEntry(...)` 的源码，需改为从 `Journal` 读取。

### 文档

- 中英文手册删除 `NavigationHistoryEntry` 的构造重载表与 `new NavigationHistoryEntry(...)` 示例，改为说明条目的只读来源、成员语义与不可变时间戳，保留 `LimitNavigationHistory(100)` 容量设置与遍历 `Journal.BackStack` 的示例。
- 修正 `NavigationHistoryEntry` 与 `Timestamp` 的 XML 注释，移除「时间戳可在之后修正」等与实现不符的描述。
- 澄清中英文手册中 `SharedContext`「单向」的含义：仅指共享对象引用由宿主单向下发，成员不能通过 `SharedContext` 替换区域共享对象；父页与成员持有同一实例，对象属性可由任一方修改并通过自身 `INotifyPropertyChanged` 同步，替换整个共享对象须设置 `IViewZone.Context` 或父 ViewModel 的绑定属性。
- 将误置于「源码生成器」章节的 `CompositeCommand` 默认 `All` 与显式 `Any` 对照示例移回「组合多个子命令为单一入口」一节，中英文手册同步。
- 补充中英文手册「隔离作用域与访问区域实例」一节：说明 `Device/1`、`Device/2` 是同一 `Device` 视图的两个注册键及其内部固定命名子区域 `Details` 的冲突来源，并增加 `CreateScope()` 主动创建独立管理器的示例代码。
- 中英文手册「实现生命周期与复用策略」一节去掉未定义的「双调」「双收」简称，改为「双方调用」「双方接收」「View 优先」并给出定义，明确去重按 `ReferenceEquals` 引用相等执行。
- 中英文手册「区域导航」开头新增 6 个导航策略接口的作用速览表；「实现生命周期与复用策略」的合并示例逐成员标注所属接口与作用，并在代码块外补齐 6 个接口未实现时的默认行为表。
- 中英文手册「实现生命周期与关闭策略」同样补齐：`ConfirmVM` 示例补全 `IConfirmDialogClose` 并逐成员标注接口归属与调用时机，代码块外新增 3 个对话框接口未实现时的默认行为表。
- 中英文手册「使用导航历史执行后退与前进」补充历史记录前提：普通 `NavigateTo` 仅在 `INavigationHistoryRecordingPolicy.RecordInHistory` 返回 `true` 时写入历史，并在示例代码中注释说明。
- 中英文手册「视图作用域与资源释放」改写为 DI 作用域释放机制说明：由 Microsoft DI 自动调用其创建的可释放服务，并补充单例 ViewModel、预置 `DataContext`、异步后台释放异常写入 `Trace`、`KeepAlive` 保留作用域等边界。
- GitHub 文档仓库 `EERichardji/RJi.Mvvm.Wpf-` 新增 `Demo/` 目录，并在根 `README.md`、`README.zh.md` 加入 Demo 入口；`.gitignore` 补充 Rider、WorkBuddy 等 IDE 与 AI 本地配置忽略规则。

### 示例

- Demo 移除对库项目与源生成器的 `ProjectReference`，改为引用公开 NuGet 包 `RJi.Mvvm.Wpf` 4.0.0，可作为独立项目编译运行。
- Demo 全部命名空间与 `Features/*` 文件夹结构对齐（`x:Class`、`clr-namespace` 与 `using` 同步）；为 8 处无键 `[NavigationTarget]` / `[DialogTarget]` / `[DialogWindow]` 补齐显式 `Key="Views.Xxx"`，保持全部默认视图键、导航参数与行为不变。
- Demo 随 GitHub 文档仓库以 `Demo/` 子目录发布，其 README 说明独立运行路径与 NuGet 依赖。

### 测试

- `ParameterTests` 改用反射调用 `NavigationHistoryEntry` 的内部构造，延续测试项目对内部契约的既有验证方式，未引入 `InternalsVisibleTo`。编译 0 警告 0 错误，157 项测试全部通过。

## [4.0.0] — 2026-12-30

> 从 3.0.0 升级。本节以已发布的 3.0.0（源码标签 `v3.0.0`）为基线，描述 4.0.0 的最终公开 API 与行为差异。中英文手册已同步。

### 新增

- 内置适配器对应 `ContentControl`、`TabControl` 和 `ItemsControl`。前两者最多一个活动成员，`ItemsControl` 的成员全部活动。内置与自定义适配器共用 `IViewZoneHostAdapter`，公开的两个抽象基类为 `ViewZoneAdapterBase<TControl>` 与 `SelectorViewZoneAdapterBase<TControl>`。通过 `AddViewZoneAdapter` 或 `[ViewZoneAdapter]` 注册自定义映射，先匹配控件实际类型，再查基类，同类型最后一次注册生效。`ListBox` 默认沿基类命中 `ItemsControl` 适配器。为相应控件类型注册基于 `SelectorViewZoneAdapterBase<TControl>` 的适配器可实现单选与离开否决时的选择回滚。
- 区域成员以 `ViewZoneEntry.ViewKey` 标识。`IViewZoneManager` 和 `IViewZone` 提供 `AddView`、`RemoveView` 和 `RemoveAllViews`，成员操作不写历史。批量清空先确认所有活动成员，再一次提交，保留区域注册、上下文与历史。空区域清空成功且不发通知。
- 管理器通过 `IViewZoneCollection ViewZones` 公开可观察区域集合。`GetViews(viewZoneName)` 与区域的 `Views`、`ActiveViews` 提供可绑定集合，`CollectionChanged` 报告增删和重置，集合的 `PropertyChanged` 报告 `Count` 和索引器变化。`GetViewsState(viewZoneName)` 与 `IViewZone.ViewsState` 读取成员和活动项的只读快照，`ViewsStateChanged` 在提交后交付 `ViewZoneViewsState`，发送者为区域实例。
- `CreateScope()` 与 `AddView(viewKey, createScope: true)` 支持在不同管理器中隔离同名子区域。XAML 可用 `rji:ViewZone.Manager` 指定所属管理器。`IViewZoneContext.ViewZone` 为成员提供所属区域，`SharedContext` 读取其实时共享值。
- `rji:ViewZone.InitialView` 声明加载时打开的视图，加载前提交的 `SetInitialView` 优先。`rji:ViewZone.Context` 与 `IViewZone.Context` 共享宿主属性，默认双向绑定，成员通过 `rji:ViewZone.SharedContext` 单向读取。替换共享值时区域的 `INotifyPropertyChanged` 报告 `Context`，共享对象内部属性变化由对象自身通知。
- 区域实例的导航服务提供 `NavigationStarting` 和 `NavigationCompleted`，通过 `RequestId` 配对。完成事件提供前进与后退状态快照，并与导航回调共享同一个 `INavigationResult`。导航和对话框结果均可调用 `EnsureSuccess()` 主动抛出故障。
- `LimitNavigationHistory(maximumEntries)` 可限制每个区域的历史总条数，包含当前项和前进、后退项。至少为 1，多次设置采用最后一次配置，默认保留完整历史。
- `GetValues<T>` 按顺序读取同键全部值，缺键返回空序列。`ToString()` 生成转义查询字符串并保留条目顺序与重复键，空集合返回空字符串，空值写为空字符串值。泛型读取采用固定区域格式，支持枚举和可空类型。转换失败时 `TryGetValue<T>` 返回 `false`，`GetValue<T>` 与 `GetValues<T>` 抛出带键名的 `InvalidCastException`。
- `DialogContext` 提供内容键、宿主键及请求参数。`ButtonResult` 新增 `Abort`、`Retry` 和 `Ignore`。
- 默认对话框支持应用的隐式 `Window` 样式和内容视图的 `WindowStyle` 叠加。内容显式声明 `WindowStartupLocation` 时才覆盖宿主的启动位置。Demo 提供 HandyControl 和 Material Design 样式演示。
- `CompositeCommand` 使用 `CompositeCommandExecutionMode.All` 或 `Any` 聚合子命令，并可通过 `INavigationActivity` 按成员活动状态过滤命令。成员的活动状态由区域更新，修改 `IsActive` 不切换视图。
- `AddViewToNavigation<TView, TViewModel>(params string[] viewKeys)` 与 `NavigationTarget.Keys` 支持将多个注册键映射到同一 View 和 ViewModel。对话框内容、导航视图及窗口宿主分别按用途查找注册键。
- 中英文手册同步重写，并按 HandyControl 3.5.1 与 MaterialDesignThemes 5.4.0 提供区域宿主与对话框窗口样式的独立示例手册。

### 变更（破坏性）

- 移除 `INavigationService` 和 `INavigationServiceExtension`。应用通过 `IViewZoneManager` 定位区域，用 `IViewZone` 管理成员，并通过 `IViewZoneNavigationService` 访问区域导航。`NavigationContext.History` 迁移到 `NavigationService.Journal`。`NavigationContext.Manager` 和 `ViewZoneName` 标识请求作用域和区域，区域解析成功后才提供 `NavigationService`。区域按键保留成员，移除全局视图缓存上限。
- `NavigationResult` 为只读并实现 `INavigationResult`，导航回调接收接口类型，`Canceled` 对应取消状态。移除 `SuccessWithHistory`，成功统一为 `NavigationStatus.Success`，历史通过 `Journal` 读取。对话框回调和异步方法统一交付 `IDialogResult`，按钮选择通过 `Button` 读取。`ShowAsync` 和 `ShowDialogAsync` 由 `IDialogService` 直接声明。
- `NavigationParameters` 和 `DialogParameters` 从字典改为基于 `ParametersBase` 的有序多值集合。索引器只读，`Add` 追加同键值，单值读取取首项。导航和对话框入口分别接受可写的 `INavigationParameters` 和 `IDialogParameters`，共享 `IParameters` 契约。`NavigationContext.Parameters`、`NavigationHistoryEntry.Parameters`、`DialogContext.Parameters`、`DialogCloseResult.Parameters` 和 `IDialogResult.Parameters` 均交付非空的 `IReadOnlyParameters` 快照，保留条目顺序、重复键和值对象引用。导航结果通过 `Context.Parameters` 提供参数。
- 导航目标可附查询字符串。查询值先加入快照，显式参数随后追加，调用方集合保持原样。完整键通过 `NavigationContext.ViewKey` 读取，`viewKey` 可作为普通用户参数。对话框通过显式参数传值。
- `IDialogWindow.Result` 的关闭载荷迁移到 `DialogCloseResult? CloseResult`，应用可由窗口或 `IDialogCloseRequest.RequestClose` 提交 `DialogCloseResult`。关闭确认由可选的 `IConfirmDialogClose` 实现。`IDialogLifecycle` 保留打开与关闭通知，打开入参改为 `IDialogParameters`，注册对话框不再要求 ViewModel 实现生命周期接口。
- `IHistoryRecordable` 改为 `INavigationHistoryRecordingPolicy`。原 `INavigationLifecycle` 的复用与保留判断分别由 `INavigationReusePolicy`、`INavigationRetentionPolicy` 提供，阶段方法改为 `OnNavigationEntered` 与 `OnNavigationExiting`。`IConfirmNavigationRequest` 继续负责离开确认。可选策略未实现时允许离开、复用和保留，历史记录由记录策略决定。
- 导航公开 API 位于 `RJi.Mvvm.Wpf.Navigation`，扩展见 `ViewZoneManagerExtensions` 和 `ViewZoneNavigationServiceExtensions`。对话框扩展见 `RJi.Mvvm.Wpf.Dialogs.DialogServiceExtensions`，DI 注册扩展见 `RJi.Mvvm.Wpf.IoC.ServiceCollectionExtensions`。按名称传参时，导航注册、对话框内容注册和窗口注册分别使用 `viewKeys`、`viewKey` 和 `windowKey`。消息扩展统一为 `RJi.Mvvm.Wpf.Threading.DispatcherMessengerExtensions`。
- XAML 导出类型、CLR 命名空间与 XAML 命名空间 URI 均发生变更：`RJi.Mvvm.Wpf.ViewZone.XamlExports.ViewZone` 迁移到 `RJi.Mvvm.Wpf.Navigation.Xaml.ViewZone`；对话框附加属性类由 `RJi.Mvvm.Wpf.Dialogs.XamlExports.Dialog`（`Dialog.WindowStyle`、`Dialog.WindowStartupLocation`）更名为 `RJi.Mvvm.Wpf.Dialogs.Xaml.DialogProperties`（`rji:DialogProperties.WindowStyle`、`rji:DialogProperties.WindowStartupLocation`）。XAML 命名空间 URI 由 `http://rji.mvvm.wpf/views` 改为 `http://rji.mvvm.wpf/xaml`，前缀仍为 `rji`。跨模块内部工具归入 `RJi.Mvvm.Wpf.Internal`。

### 诊断

- `NavigationStatus` 区分确认、视图创建、ViewModel 绑定、复用、保留、离开、宿主切换、进入、历史策略及历史更新失败。请求结果回调交付一次并保留原始异常。无回调时，框架将携带异常的导航失败写入 `Trace`。`ViewModelNotFoundException` 提供 `ViewKey` 和 `ViewModelType`。
- `DialogStatus` 区分内容或宿主查找、创建、绑定、配置、打开、显示、关闭请求、关闭通知及清理故障。终态经过回调或 `await` 交付一次，保留原始异常，无回调的终态故障写入 `Trace`。`CanCloseDialog()` 返回 `false` 时否决本次关闭。若它抛出异常，`IDialogService.CloseAttemptFailed` 交付 `CloseConfirmation` 阶段诊断，窗口保持打开，原调用继续等待，用户可重试。

### 修复

- 每次对话框使用独立 DI 作用域解析窗口、内容与 ViewModel。实际关闭或打开故障后完成清理和作用域释放，再交付终态。释放故障在没有先前故障时由 `DialogStatus.Cleanup` 报告，已有故障时保留原异常并将释放故障写入 `Trace`。
- 区域成员被移除、替换、按保留策略淘汰或随区域卸载时释放 DI 作用域。缓存父页切走时暂停嵌套区域，恢复同一父页时保留子区域成员及历史，移除父页时注销其子区域。Dispatcher 关闭时清理剩余区域。
- `ItemsControl` 移除成员时，离开确认与生命周期通知使用原成员的导航参数。生命周期或通知中发起的区域操作排到当前提交之后执行。

## [3.0.0] — 2026-12-15

> 此日期对应源码标签 `v3.0.0`。

### 变更

- 每个导航视图与其 ViewModel 共享一个 DI 作用域；Scoped 依赖随视图实例生存，在驱逐或区域卸载时释放。
- 工作线程发起的导航调用排队到 WPF Dispatcher，完成逻辑统一在导航回调中处理。
- UIThread 消息处理函数未捕获的异常交由 `Application.DispatcherUnhandledException` 处理。
- 同一注册用途内，相同键绑定不同 View 或 ViewModel 时注册即报错；导航与对话框可各自独立使用相同的键。
- 对话框结果回调在窗口内容与 DataContext 清理之后调用。

### 新增

- `ShowAsync`：非模态对话框的异步结果，可 `await`。
- `ShowDialogAsync`：模态对话框的异步结果，可 `await`。

### 修复

- 导航确认、历史记录与缓存淘汰保护活动视图，忽略过期确认答复。
- 对话框关闭否决后允许重试，打开期间的关闭请求得到处理，窗口样式保留触发器与资源。
- 源码生成保留双用途视图注册，避免 partial 类上的特性被重复处理。

## [2.2.0] — 2026-06-03

> NuGet 已发布版本；发布说明来自包内 nuspec。

### 变更（破坏性）

- 移除 `IConfirmNavigationRequest.CanClose()`，统一使用 `ConfirmNavigationRequest`。
- 移除 Conductor / `IChildLifecycle`，由 Messenger 与导航参数替代。

### 新增

- `DispatcherMessenger` 的 UIThread 模式改用 `InvokeAsync`（与 Prism 行为一致），不再吞掉异常。
- `ParameterCollection` 合并到 `Mvvm/Internal`，移除 `Dialogs` 下的重复实现。

### 修复

- `ViewZoneRegistry.Contains` 不再为被 GC 回收的 `WeakReference` 返回过期数据。
- `DataContext` 为 null 时 `DialogService` 不再抛出 `NullReferenceException`。
- `MessengerToken.GetHashCode` 返回非零值，避免字典哈希冲突。
- `RJiApplication.ServiceProvider` 在释放后返回 null，而非已释放的容器。
- ViewZone 内部改用 `IDispatcherMessenger`，而非直接使用 `IMessenger`。

## [1.2.7] — 2026-04-13

> NuGet 已发布版本。该版本包未提供 releaseNotes，以下信息来自包元数据的客观描述。

### 概况

- **技术基础**：基于 `Microsoft.Extensions.Hosting` 与 `CommunityToolkit.Mvvm`。
- **目标框架**：`net6.0-windows`（包内包含 `net6.0-windows7.0` 的程序集与 XML 文档）。
- **核心能力**：自动上下文绑定、`ContentControl` 承载 `UserControl` 的导航、会话窗口服务。
- **定位**：适用于中小型应用程序。
- **版权**：Copyright © 2025 Richar Ji。

---

完整 API 与用法参见 [中文手册](README.zh.md) / [English](README.en.md)。
