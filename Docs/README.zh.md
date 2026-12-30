# RJi.Mvvm.Wpf

[English](README.en.md)

> 基于 `CommunityToolkit.Mvvm` + `Microsoft.Extensions.DependencyInjection` 的轻量级 WPF MVVM 框架，支持 .NET 8.0 / .NET Framework 4.8，面向中小型项目（尤其工控上位机）的区域导航。框架用**命名视图区域**承载视图：`ContentControl` 单视图切换，`TabControl` 标签页，`ItemsControl` 多视图同时活动。宿主共用一套导航逻辑。View–ViewModel 在启动时显式配对。导航切换、对话框与消息处理统一在 UI 线程执行。

## 安装与运行环境

```bash
dotnet add package RJi.Mvvm.Wpf
```

- **目标框架**：.NET 8.0（推荐）/ .NET Framework 4.8
- **依赖**：`CommunityToolkit.Mvvm`、`Microsoft.Extensions.DependencyInjection`（自动引入）

> ⚠️ net48 需用 SDK 风格项目并设置 `LangVersion` 以启用源码生成器；net8.0 无需处理。

```xml
<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup>
        <OutputType>WinExe</OutputType>
        <TargetFramework>net48</TargetFramework>
        <LangVersion>latest</LangVersion>
        <Nullable>enable</Nullable>
        <UseWPF>true</UseWPF>
    </PropertyGroup>
    <ItemGroup>
        <PackageReference Include="RJi.Mvvm.Wpf" Version="..." />
    </ItemGroup>
</Project>
```

---

## 快速开始
**App.xaml**：根元素换成 `RJiApplication`，删除 `StartupUri`。

```xml
<rji:RJiApplication x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:rji="http://rji.mvvm.wpf/xaml" />
```

**App.xaml.cs**：

```csharp
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.IoC;
using Microsoft.Extensions.DependencyInjection;
public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddViewToNavigation<HomeView, HomeViewModel>();  // 导航视图
        services.AddGeneratedRegistrations();  // 生成器产出
    }
    protected override Window CreateShell() => new MainWindow();
}
```

**MainWindow.xaml**：定义区域，宿主共用同一个附加属性。

```xml
<ContentControl rji:ViewZone.Name="Main" />
<TabControl rji:ViewZone.Name="Tabs" />
<ItemsControl rji:ViewZone.Name="Items" />
```

**导航**：

```csharp
using RJi.Mvvm.Wpf.Navigation;
var nav = ServiceProvider.GetRequiredService<IViewZoneManager>();
nav.NavigateTo("Main", "Views.Home");  // 区域名 + 视图注册键
```

---

# 一、视图与 ViewModel 注册

## 手动注册视图、ViewModel 与窗口
`RJi.Mvvm.Wpf.IoC.ServiceCollectionExtensions` 提供注册扩展方法，在 `ConfigureServices` 中调用。

| 方法 | 泛型约束 | 说明 |
| ---- | -------- | ---- |
| `IServiceCollection AddViewToNavigation<TView, TViewModel>(params string[] viewKeys)` | `TView : UserControl`, `TViewModel : class` | 注册导航视图 + ViewModel |
| `IServiceCollection AddViewToDialog<TView, TViewModel>(string? viewKey = null)` | `TView : UserControl`, `TViewModel : class` | 注册对话框视图 + ViewModel |
| `IServiceCollection AddDialogWindow<TDialogWindow>(string? windowKey = null)` | `TDialogWindow : Window, IDialogWindow` | 注册自定义对话框窗口 |
| `IServiceCollection LimitNavigationHistory(int maximumEntries)` | — | 限制每区域历史条数，至少为 1，默认完整保留 |

```csharp
using RJi.Mvvm.Wpf.IoC;
services.AddViewToNavigation<HomeView, HomeViewModel>();  // 默认 key：Views.HomeView
services.AddViewToNavigation<SettingsView, SettingsVM>("settings");  // 自定义 key
services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device.A", "Device.B");
services.AddViewToDialog<ConfirmView, ConfirmVM>();
services.AddViewToDialog<ConfirmView, ConfirmVM>("Dialogs.Confirm");
services.AddDialogWindow<MyDialogWindow>();  // 自定义窗口
services.AddDialogWindow<MyDialogWindow>("Windows.Custom");
services.LimitNavigationHistory(100);  // 可选
```

在 `ConfigureServices` 中注册每个完整键，再构建容器。`Device.A` 和 `Device.B` 分别向 Microsoft DI 注册对应的 View 和 ViewModel。设备数量由配置决定时，传入数组变量：

```csharp
var keys = configuration.GetSection("Devices").Get<string[]>();
services.AddViewToNavigation<DeviceView, DeviceViewModel>(viewKeys: keys);
```

> **默认注册键**为 `命名空间末段.类型名`（如 `Views.HomeView`），无命名空间时只用类型名。
>
> **键按用途隔离**：导航、对话框内容、窗口宿主各自查找。导航与对话框可同时使用 `"Device"`，各自映射到不同的 View/ViewModel。
>
> **重复注册**：同一用途内同键同配对幂等；同键改用不同 View 或 ViewModel 抛 `InvalidOperationException`。
>
> ViewModel 按**类型**解析，默认瞬态注册，与导航键无关；相同 ViewModel 类型的多个键共用一个注册。要自定义生命周期，按类型注册（如 `services.AddSingleton<T>()`）。已设置 `DataContext` 的 View 保留原值。

## 使用特性生成注册代码
在类上打特性，`ConfigureServices` 中调用一次：

```csharp
services.AddGeneratedRegistrations();  // 详见"源码生成器"
```

与手动注册对照（注册结果相同，可混用）：

```csharp
// 手动：params 一次调用可传 0 / 1 / 多个键
services.AddViewToNavigation<DeviceView, DeviceViewModel>();  // 默认键
services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device.A");  // 单键
services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device.A", "Device.B");  // 多键，一次调用
```

生成器把特性写在 ViewModel 上：`Key` 单键、`Keys` 多键，可同时写（全部注册，重复键去重）。不写键时用默认键，即 **View 类型**的 `命名空间末段.类型名`，不是 ViewModel 的类型名：

```csharp
// 不写 Key：默认键为 Views.DeviceView（取 View 类型），导航须用这个键
[NavigationTarget(typeof(DeviceView))]
public partial class DeviceViewModel : ObservableObject { }

// 单键 "Device.A"
[NavigationTarget(typeof(DeviceView), Key = "Device.A")]
public partial class DeviceViewModel : ObservableObject { }

// 多键
[NavigationTarget(typeof(DeviceView), Keys = new[] { "Device.A", "Device.B" })]
public partial class DeviceViewModel : ObservableObject { }
```

省略 `typeof` 时按命名约定查找 View（`DeviceViewModel` → `Device` / `DeviceView`），找到后默认键同样取 View 类型。

## 配置 ViewModel 的生命周期（单例 / 作用域）
ViewModel 按**类型**解析，与导航键无关。默认瞬态注册，每个视图实例得到一个新模型；要共享或按视图作用域管理，按类型注册生命周期即可，按键的生命周期注册无效。

**手动注册**

```csharp
services.AddSingleton<SharedViewModel>();  // 单例：所有键共用同一模型
services.AddViewToNavigation<SharedView, SharedViewModel>("Shared/1", "Shared/2");
services.AddScoped<ScopedViewModel>();  // 作用域：每个视图作用域一个模型
services.AddViewToNavigation<ScopedView, ScopedViewModel>("Scoped/1", "Scoped/2");
```

**生成器注册**（等价，`Add*` 特性与 `NavigationTarget` 都按 ViewModel 类型注册）

```csharp
[AddSingleton]
[NavigationTarget(Keys = new[] { "Shared/1", "Shared/2" })]
public partial class SharedViewModel : ObservableObject { }
[AddScoped]
[NavigationTarget(Keys = new[] { "Scoped/1", "Scoped/2" })]
public partial class ScopedViewModel : ObservableObject { }
```

| 生命周期 | 注册方式 | 解析结果 | 释放时机 |
| ---- | ---- | ---- | ---- |
| 瞬态（默认） | 仅 `AddViewToNavigation` | 每个视图实例一个模型 | 视图作用域释放时 |
| 作用域 | `AddScoped<T>()` + 导航注册 | 每个视图作用域一个模型 | 视图作用域释放时 |
| 单例 | `AddSingleton<T>()` + 导航注册 | 所有键共用同一模型 | 根容器释放时（应用内共享） |

ViewModel 按类型解析，与导航键无关：同一 ViewModel 类型配置多个导航键时，这些键共用同一份注册。单例生命周期下，所有键共享同一个实例；作用域生命周期下，每个视图作用域各自持有一个实例。同一类型只能设置一种生命周期；若不同键需要不同生命周期，须改用不同的 ViewModel 类型。

---

# 二、API 参考

## 应用程序入口

### 初始化容器与主窗口
| 成员 | 说明 |
| ---- | ---- |
| `IServiceProvider ServiceProvider` | 全局入口 `Ioc.Default`；容器释放后勿再解析 |
| `abstract void ConfigureServices(IServiceCollection services)` | 注册服务，必须实现 |
| `abstract Window CreateShell()` | 创建主窗口，必须实现 |
| `virtual void ConfigureDefaultServices(IServiceCollection services)` | 注册默认服务（信使 / 对话框 / 导航） |
| `virtual void Initialize()` / `virtual void InitializeShell(Window shell)` | 初始化容器与主窗口 |
| `virtual void OnInitialized()` / `void OnStartup(StartupEventArgs e)` / `void OnExit(ExitEventArgs e)` | 生命周期钩子 |

```csharp
public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
        => services.AddSingleton<IMyService, MyService>();  // 默认服务已由基类注册
    protected override Window CreateShell() => new MainWindow();
    protected override void InitializeShell(Window shell)
    {
        base.InitializeShell(shell);
        ((MainWindow)shell).ViewModel = ServiceProvider.GetRequiredService<MainViewModel>();
    }
}
```

其余虚方法按需重写：

```csharp
protected override void ConfigureDefaultServices(IServiceCollection services)
{
    base.ConfigureDefaultServices(services);  // 信使 / 对话框 / 导航
    services.AddSingleton<IMyService, MyService>();
}
protected override void Initialize() => base.Initialize();  // 容器 + 外壳
protected override void OnInitialized() => base.OnInitialized();  // 显示主窗口
protected override void OnStartup(StartupEventArgs e) => base.OnStartup(e);
protected override void OnExit(ExitEventArgs e) => base.OnExit(e);  // 释放根容器
```

---

## 区域导航
区域与导航 API 及其扩展方法同在 `RJi.Mvvm.Wpf.Navigation`。`ViewZone` 附加属性的 CLR 命名空间是 `RJi.Mvvm.Wpf.Navigation.Xaml`，XAML 使用 `http://rji.mvvm.wpf/xaml`（3.0.0 为 `http://rji.mvvm.wpf/views`）。每个管理器有独立的区域集合，每个区域有自己的导航历史。从应用的服务容器解析 `IViewZoneManager` 可取得根管理器。在 View 或 ViewModel 中注入 `IViewZoneContext` 可取得所属管理器和区域。

导航行为可通过以下可选接口定制，均由 View 或 ViewModel 实现；详细调用策略与示例见[实现生命周期与复用策略](#实现生命周期与复用策略)：

| 接口 | 作用 |
| ---- | ---- |
| `INavigationLifecycle` | 进入/离开通知（`OnNavigationEntered` / `OnNavigationExiting`） |
| `IConfirmNavigationRequest` | 离开前确认，可延迟答复 |
| `INavigationReusePolicy` | 同键再次导航时复用还是替换成员 |
| `INavigationRetentionPolicy` | 离开时是否保留成员（`KeepAlive`），不释放其 DI 作用域 |
| `INavigationHistoryRecordingPolicy` | 是否写入导航历史 |
| `INavigationActivity` | 发布视图是否为当前区域活动成员，详见[发布视图的活动状态](#发布视图的活动状态) |

### 切换视图与设置初始页
按注册键切换视图（复用或新建）。`SetInitialView` 设初始视图，跳过确认、不记历史、不触发离开钩子。

| 方法 | 说明 |
| ---- | ---- |
| `void NavigateTo(string viewZoneName, string viewKey, INavigationParameters? parameters, Action<INavigationResult>? navigationCallback)` | 核心签名：参数 + 回调 |
| `void NavigateTo(string viewZoneName, string viewKey, INavigationParameters parameters)` | 带参数，无回调 |
| `void NavigateTo(string viewZoneName, string viewKey, Action<INavigationResult> navigationCallback)` | 带回调，无参数 |
| `void NavigateTo(string viewZoneName, string viewKey)` | 无参数无回调 |
| `void SetInitialView(string viewZoneName, string viewKey, INavigationParameters? parameters)` | 核心签名：初始视图带参数 |
| `void SetInitialView(string viewZoneName, string viewKey)` | 初始视图，省略参数 |

以下简化重载由 `RJi.Mvvm.Wpf.Navigation.ViewZoneManagerExtensions` 提供。参数类型为 `INavigationParameters`；`key` 内嵌查询串只是简单字符串的快捷写法，见下方说明。

```csharp
IViewZoneManager nav = ServiceProvider.GetRequiredService<IViewZoneManager>();
nav.NavigateTo("Main", "Views.Home");  // = NavigateTo(viewZoneName, viewKey, null, null)
nav.NavigateTo("Tabs", "Device.A?id=1");  // 快捷写法：仅字符串参数，推荐用下一行的参数对象
nav.NavigateTo("Tabs", "Device.A", new NavigationParameters { { "id", 1 } });  // 推荐：类型安全
nav.NavigateTo("Tabs", "Device.A", result => { });  // 带回调，无参数
nav.NavigateTo(
    "Tabs",
    "Device.A?id=1",  // 查询串与显式参数可叠加
    new NavigationParameters { { "id", 2 } },
    result =>
    {
        if (!result.Success) Console.WriteLine(result.ErrorMessage);
    });
// ctx.Parameters.GetValues<int>("id") → [1, 2]
nav.SetInitialView("Main", "Views.Home");  // 初始视图
nav.SetInitialView("Main", "Views.Home?id=42",  // 初始视图带参数
    new NavigationParameters { { "mode", "edit" } });
```

查询串传参约束：
> - 查询串里的值一律是字符串，`GetValue<T>` 靠转换；复杂类型（对象、命令、委托）无法用查询串传递。
> - 它只适合静态字符串：一般用于测试代码，或临时给导航加一个静态字符串参数，以及 XAML 中 `InitialView` 这类静态声明。
> - 后台代码传参请优先使用 `INavigationParameters` 对象，类型安全且无解析歧义。
> - 查询串可省略，参数对象可与之叠加；同名键按添加顺序保留多值。
> - `key` 中的 `#` 及其后内容会被忽略，不是有效语法，不要使用。

ViewModel 读到的参数：

```csharp
IReadOnlyParameters parameters = ctx.Parameters;  // 仅用户参数
parameters.GetValue<int>("id");  // 1
parameters["viewKey"];  // 若显式传入了名为 viewKey 的用户参数，原样保留
```

> `ctx.ViewKey` 返回不含查询串的完整注册键。框架不再向 `ctx.Parameters` 注入保留键 `viewKey`，该名称现在作为普通用户参数原样保留；传入的 `INavigationParameters` 对象保持原样。
>
> **线程与失败**：切换与回调都在 UI 线程，后台调用先排队。失败通过 `result.Status` 回报，`Exception` / `ErrorMessage` 给出原因，也可调用 `result.EnsureSuccess()` 改用异常式处理；省略回调时写 `Trace`。同一区域的新请求取消尚未完成的旧请求。详见[异常处理](#五异常处理)。
>
> 完整键在同一区域内唯一。导航进入保留的成员或重建后的成员时，`OnNavigationEntered` 收到本次参数。复用与保留规则见[导航生命周期接口](#实现生命周期与复用策略)。

### 构造与读取导航参数
参数集合按添加顺序保存，同一键可多值，实现 `IEnumerable<KeyValuePair<string, object?>>`，**不是字典**（索引器只读，追加用 `Add` 或集合初始化器）。

| 契约与类型 | 命名空间 | 说明 |
| ---- | ---- | ---- |
| `IReadOnlyParameters : IEnumerable<KeyValuePair<string, object?>>` | `RJi.Mvvm.Wpf.Common` | 只读有序多值参数视图 |
| `IParameters : IReadOnlyParameters` | `RJi.Mvvm.Wpf.Common` | 在 `IReadOnlyParameters` 之上追加 `Add` |
| `INavigationParameters : IParameters` | `RJi.Mvvm.Wpf.Navigation` | 导航入口使用的可写参数契约 |
| `IDialogParameters : IParameters` | `RJi.Mvvm.Wpf.Dialogs` | 对话框入口和打开通知使用的可写参数契约 |
| `ParametersBase : IParameters` | `RJi.Mvvm.Wpf.Common` | 抽象基类，实现 `IParameters` 的全部成员 |
| `NavigationParameters : ParametersBase, INavigationParameters` | `RJi.Mvvm.Wpf.Navigation` | 导航参数契约的默认有序多值实现 |
| `DialogParameters : ParametersBase, IDialogParameters` | `RJi.Mvvm.Wpf.Dialogs` | 对话框参数契约的默认有序多值实现 |

`IReadOnlyParameters` 的读取成员和 `IParameters` 的追加成员如下。

| 成员 | 说明 |
| ---- | ---- |
| `int Count` | 条数（含重复键） |
| `IEnumerable<string> Keys` | 按首次出现顺序的互不重复的键 |
| `object? this[string key]` | 首个原始值，缺键返回 `null` |
| `void Add(string key, object? value)` | `IParameters` 专有成员，追加一条参数并保留同键已有值 |
| `bool ContainsKey(string key)` | 是否含键 |
| `T? GetValue<T>(string key)` | 首个值并转换；缺键返回 `default`，转换失败抛 `InvalidCastException` |
| `bool TryGetValue<T>(string key, out T? value)` | 缺键或转换失败返回 `false` |
| `IEnumerable<T?> GetValues<T>(string key)` | 全部值并转换；缺键返回空序列 |
| `IEnumerator<KeyValuePair<string, object?>> GetEnumerator()` | 按添加顺序枚举全部键值对（含重复键） |

具体集合的构造与序列化：

| 构造与方法 | 说明 |
| ---- | ---- |
| `NavigationParameters()` / `NavigationParameters(string? query)` | 空集合 / 从查询字符串构造（可带前导 `?`，保留重复键） |
| `DialogParameters()` / `DialogParameters(string? query)` | 空集合 / 从查询字符串构造（规则相同） |
| `protected ParametersBase(string? query)` | 派生类构造入口，由上述具体类型构造函数调用 |
| `override string ToString()` | 转义查询字符串，保留顺序和重复键 |

```csharp
INavigationParameters p = new NavigationParameters("?id=1&id=2");
IDialogParameters dialogParams = new DialogParameters("?tab=general");
p.Add("mode", "edit");
p.ContainsKey("id");  // true
p.Keys.ToArray();  // ["id", "mode"] —— 互不重复的键
int first = p.GetValue<int>("id");  // 1 —— 首个值
int[] ids = p.GetValues<int>("id").ToArray();  // [1, 2] —— 全部值
if (p.TryGetValue("mode", out string? mode)) { }  // true, mode = "edit"；缺键或转换失败返回 false
object? raw = p["id"];  // 首个原始值 "1"（字符串）
int count = p.Count;  // 3 —— 含重复键的条数
foreach (var entry in p)  // 按添加顺序枚举 KeyValuePair<string, object?>
    Console.WriteLine($"{entry.Key}={entry.Value}");
string query = p.ToString();  // ?id=1&id=2&mode=edit
dialogParams.GetValue<string>("tab");  // "general"
```

> 键区分大小写（`StringComparer.Ordinal`）。转换使用固定区域格式（小数点为 `.`），支持枚举、可空类型与对象原类型返回。
>
> 导航入口使用可写的 `INavigationParameters`，对话框入口和 `IDialogLifecycle.OnDialogOpening` 使用可写的 `IDialogParameters`。应用可传入自己的实现。`NavigationContext.Parameters`、`NavigationHistoryEntry.Parameters`、`IDialogResult.Parameters`、`DialogContext.Parameters` 是构造时复制的只读快照。快照保留用户参数的顺序、重复键和值对象引用，无深拷贝。

也可以从空集合开始添加参数。序列化后可用查询串构造函数恢复条目。

```csharp
var navigationInput = new NavigationParameters();
navigationInput.Add("id", 1);
var navigationCopy = new NavigationParameters(navigationInput.ToString());
var dialogInput = new DialogParameters();
dialogInput.Add("id", 2);
var dialogCopy = new DialogParameters(dialogInput.ToString());
```

### 读取导航上下文与结果
`NavigationContext` 从生命周期钩子参数（`OnNavigationEntered(ctx)` 等）取得；`INavigationResult` 从 `NavigateTo` 的回调参数取得，下文分别演示。

| 类型 | 成员 |
| ---- | ---- |
| `NavigationContext` | `string ViewZoneName`（请求的目标区域名，始终可用）、`IViewZoneManager? Manager`（框架按 `(Manager, ViewZoneName)` 身份键赋值，未解析到区域时仍可区分不同作用域内的同名区域）、`IViewZoneNavigationService? NavigationService`（已解析区域的导航服务，未解析到区域时为 `null`）、`string ViewKey`、`IReadOnlyParameters Parameters`（仅用户参数的只读快照） |
| `INavigationResult` | 只读成员：`NavigationStatus Status`、`NavigationContext Context`（非空）、`Exception? Exception`、`bool Success`（`Status` 为 `Success` 时为 `true`）、`bool Canceled`（`Status` 为 `Canceled` 时为 `true`）、`string? ErrorMessage`（来自 `Exception?.Message`） |

构造重载：`NavigationContext(string viewZoneName, string viewKey, IReadOnlyParameters? parameters)` 解析查询串并复制用户参数，同名 `viewKey` 用户参数原样保留；`NavigationResult(NavigationContext context)` 默认成功，`NavigationResult(NavigationStatus status, NavigationContext context, Exception? exception = null)` 指定状态与可选异常，成功结果不可携带异常。通过区域导航服务的 `Journal` 观察历史变化。 `NavigationResult` 是框架内置实现，公开构造函数可用于直接构造结果或测试。服务回调和事件通过 `INavigationResult` 交付。

`ViewZoneName` 和 `Manager` 记录请求身份，`NavigationService` 提供区域解析结果。解析到区域后，`NavigationService.ViewZone.Name` 和 `NavigationService.ViewZone.Manager` 分别与请求的 `ViewZoneName` 和 `Manager` 一致。目标区域未加载或不存在而导致 `NavigationService` 为 `null` 时，例如查找返回 `ViewZoneNotFound`，回调仍可通过请求身份定位到正确作用域内的同名区域。

```csharp
nav.NavigateTo("Details", "Views.Detail", null, result =>
{
    var scope = result.Context.Manager;  // 发起导航的作用域
    var viewZoneName = result.Context.ViewZoneName;  // 请求的目标区域名
    var zone = result.Context.NavigationService?.ViewZone;  // 已解析的区域实例
    var journal = result.Context.NavigationService?.Journal;  // 已解析区域的历史
});
```

`NavigationStatus`：`Success`、`Canceled`、`ViewNotFound`、`ViewZoneNotFound`、`InvalidContentHost`、`ViewInstanceNotFound`，以及 `ConfirmationFailed`、`ViewCreationFailed`、`ViewModelBindingFailed`、`ViewExitFailed`、`ViewActivationFailed`、`ViewEnterFailed`、`ViewReuseCheckFailed`、`ViewCachePolicyFailed`、`HistoryPolicyFailed`、`HistoryUpdateFailed`。

```csharp
public void OnNavigationEntered(NavigationContext ctx)
{
    IReadOnlyParameters parameters = ctx.Parameters;  // 仅用户参数
    Console.WriteLine(ctx.ViewZoneName);  // 区域名
    Console.WriteLine(ctx.ViewKey);  // 注册键，不含查询串
    foreach (var p in parameters)  // 全部用户参数：查询串 + 显式参数
        Console.WriteLine($"  {p.Key}={p.Value}");
    ctx.NavigationService?.Journal.Clear();  // 本区域的历史服务
}
```

手动构造结果可用于测试。实际导航的结果由回调或完成事件交付。

```csharp
var context = new NavigationContext("Main", "Views.Home?id=1", null);
INavigationResult success = new NavigationResult(context);
INavigationResult canceled = new NavigationResult(NavigationStatus.Canceled, context);
INavigationResult failure = new NavigationResult(
    NavigationStatus.ViewEnterFailed, context, new InvalidOperationException("Sample"));
Console.WriteLine($"{success.Success}, {canceled.Canceled}, {failure.ErrorMessage}");
```

### 使用导航历史执行后退与前进
| 成员 | 说明 |
| ---- | ---- |
| `bool CanGoBack` / `bool CanGoForward` | 是否可后退 / 前进 |
| `IEnumerable<NavigationHistoryEntry> BackStack` | 后退栈快照（最早 → 当前），可在后台读取 |
| `NavigationHistoryEntry? CurrentEntry` | 当前条目，历史为空时为 `null` |
| `void GoBack()` / `void GoForward()` | 后退 / 前进；无记录直接返回，经确认且切换成功后才更新历史 |
| `void Clear()` | 清空历史 |

框架找到区域后，可通过 `result.Context.NavigationService?.ViewZone` 访问所属区域，通过 `result.Context.NavigationService?.Journal` 访问区域历史。取消和未记录历史的导航也可访问同一个区域历史。

> 普通 `NavigateTo` 仅在目标视图或 ViewModel 实现 `INavigationHistoryRecordingPolicy` 且 `RecordInHistory` 返回 `true` 时写入历史；未实现时不记录，详见[实现生命周期与复用策略](#实现生命周期与复用策略)。

```csharp
var journal = manager.ViewZones["Main"].NavigationService.Journal;  // 直接取区域历史
nav.NavigateTo("Main", "Views.A", null, result =>  // Views.A 需实现 INavigationHistoryRecordingPolicy 且返回 true 才记录历史
{
    var history = result.Context.NavigationService?.Journal;
    if (history is { CanGoBack: true }) history.GoBack();  // 后退
    if (history is { CanGoForward: true }) history.GoForward();  // 前进
    foreach (var e in history?.BackStack ?? Enumerable.Empty<NavigationHistoryEntry>())
    {
        // 每条历史条目携带区域名、键、当时的参数和发生时间
        Console.WriteLine($"{e.ViewZoneName}/{e.ViewKey} @ {e.Timestamp:HH:mm:ss}");
        foreach (var p in e.Parameters)
            Console.WriteLine($"  {p.Key}={p.Value}");  // 当时的导航参数
    }
    var current = history?.CurrentEntry;  // 当前条目，无历史时为 null
    if (current != null) Console.WriteLine(current.Parameters.GetValue<int>("id"));
    history?.Clear();  // 如登出时清空
});
```

> `services.LimitNavigationHistory(100)` 将每个区域的历史总条数限制为 100，包含当前项、后退项和前进项。前进与后退只在两栈之间移动条目，新记录会清空前进栈，超过上限时移除最早的条目。默认完整保留。`NavigationHistoryEntry` 是由导航引擎创建的只读历史条目，从导航回调里的 `result.Context.NavigationService?.Journal.BackStack` 或 `CurrentEntry` 取得（用法见[使用导航历史执行后退与前进](#使用导航历史执行后退与前进)）。成员：`string ViewZoneName`、`string ViewKey`、`IReadOnlyParameters Parameters`（非空只读快照）、`DateTime Timestamp`（创建时记录的本地时间，构造后不可变）。应用无需也不能自行创建条目或写入历史；前进和后退按键恢复成员，已移除的成员按历史参数重建。

---

在注册阶段设置历史容量；历史条目的遍历读取见上文示例。

```csharp
services.LimitNavigationHistory(100);
```

## 区域声明与配置

### 在 XAML 中声明宿主与附加属性
使用 `rji:ViewZone.Name` 把宿主标记为视图区域。附加属性都可在 XAML 中设置，`Name` 决定区域身份，`Manager` 指定子树使用的区域管理器，其余控制初始视图与共享数据；对应的 C# 等效写法见[区域配置：初始视图与共享上下文](#在-xaml-中声明宿主与附加属性)。

| 附加属性 | 类型 | 说明 |
| ---- | ---- | ---- |
| `rji:ViewZone.Name` | `string` | 把宿主标记为具名视图区域 |
| `rji:ViewZone.Manager` | `IViewZoneManager?` | 为此视图子树指定区域管理器，未设置时用 DI 作用域的 `IViewZoneManager` |
| `rji:ViewZone.InitialView` | `string?` | 宿主加载时打开的初始导航键，支持查询串 |
| `rji:ViewZone.Context` | `object?` | 父视图向区域成员提供的共享对象 |
| `rji:ViewZone.SharedContext` | `object?` | 区域内成员读取共享上下文（继承），见[在 XAML 中配置区域](#在-xaml-中声明宿主与附加属性) |
| 宿主 | 行为 |
| ---- | ---- |
| `ContentControl` | 显示当前活动页，其余实例保留在区域集合中 |
| `TabControl` | 每个实例一个标签，点击标签经离开确认切换 |
| `ItemsControl` | 所有成员同时显示并活动 |

```xml
<ContentControl rji:ViewZone.Name="Main" />
<TabControl rji:ViewZone.Name="Tabs" />
<ItemsControl rji:ViewZone.Name="Items" />
```

未单独注册适配器时，空的 `ListBox` 等 `ItemsControl` 派生控件沿基类匹配 `ItemsControl` 适配器，区域成员全部活动。需要让点选触发单选导航和离开确认时，可为对应控件类型注册自定义选择适配器。

**为视图子树指定独立管理器**：在宿主或其祖先上设置 `rji:ViewZone.Manager`，框架沿逻辑树向上查找，子树内的具名区域都归属该管理器。管理器可用 `IViewZoneManager.CreateScope()` 创建，或从注入的 `IViewZoneContext.Manager` 取得：

```csharp
public class ParentViewModel
{
    public IViewZoneManager ChildManager { get; }
    public ParentViewModel(IViewZoneManager root)
    {
        ChildManager = root.CreateScope();  // 独立管理器，子树内同名区域互不干扰
    }
}
```

```xml
<Grid rji:ViewZone.Manager="{Binding ChildManager}">
    <ContentControl rji:ViewZone.Name="Details" />
</Grid>
```

等效 C# 写法：`ViewZone.SetManager(host, childManager);`（读取用 `ViewZone.GetManager(host)`）。

> 未设置 `rji:ViewZone.Manager` 时，区域使用当前 DI 作用域的 `IViewZoneManager`。通过 `IViewZone.AddView(viewKey, createScope: true)` 加入成员时，框架会自动为成员设置独立管理器，无需再手写该属性。
> 区域在 `Loaded` 注册、`Unloaded` 注销并释放实例。内置宿主须为空，请勿预置 `Content`、`Items` 或 `ItemsSource`。框架在首次需要适配器时查找宿主类型，未找到映射会报告 `NavigationException`（`InvalidContentHost`）。

`TabControl` 的默认 `Header` 取自视图的 `ToString()`。可通过 `TabControl.ItemContainerStyle` 为 `TabItem.Header` 设置绑定。下面的示例绑定到成员视图 `DataContext` 上的 `DeviceName`。

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

public partial class DeviceViewModel : ObservableObject
{
    [ObservableProperty]
    private string _deviceName = "Device A";
}
```

```xml
<TabControl rji:ViewZone.Name="Tabs">
    <TabControl.ItemContainerStyle>
        <Style TargetType="TabItem">
            <Setter Property="Header"
                    Value="{Binding Content.DataContext.DeviceName, RelativeSource={RelativeSource Self}}" />
        </Style>
    </TabControl.ItemContainerStyle>
</TabControl>
```

如果标题存放在视图的 `Tag` 上，可将绑定路径换成 `Content.Tag`。自定义宿主也可在 `SelectorViewZoneAdapterBase.CreateItem` 中为标签容器配置 `Header`。

以下 C# 对应宿主的四个可写附加属性。成员侧的 `SharedContext` 只有 getter，框架负责下发共享值。

```csharp
using Zone = RJi.Mvvm.Wpf.Navigation.Xaml.ViewZone;

Zone.SetName(host, "Details");
Zone.SetManager(host, childManager);
Zone.SetInitialView(host, "Views.Detail?id=42");
Zone.SetContext(host, currentDevice);
Console.WriteLine(Zone.GetName(host));
Console.WriteLine(Zone.GetManager(host));
Console.WriteLine(Zone.GetInitialView(host));
Console.WriteLine(Zone.GetContext(host));
Console.WriteLine(Zone.GetSharedContext(memberView));
```

### 第三方控件宿主

内置适配器对应 `ContentControl`、`TabControl` 和 `ItemsControl`。派生控件会沿 `BaseType` 查找并自动复用相应映射。只有需要改变现有行为时才注册自定义适配器，例如让 `ListBox` 的点选发起导航并遵守离开确认，或替换第三方单选控件的成员容器。

按宿主控件类型和所需的定制程度，选择以下两个抽象基类之一。

`ViewZoneAdapterBase<TControl>` → `SelectorViewZoneAdapterBase<TControl>`

| 基类 | 何时使用 |
| ---- | ---- |
| `ViewZoneAdapterBase<TControl>` | 自行管理宿主的成员与选择。必须实现 `Insert`、`Remove`、`Clear`、`Restore`、`Select`。 |
| `SelectorViewZoneAdapterBase<TControl>` | 复用单选宿主的成员操作与离开否决时的选择回滚。重写 `CreateItem` 可替换成员容器，也可在 `OnAttached()` 中校验宿主。 |

#### 基类成员与附接流程

| 成员 | 是什么 | 什么时候用 |
| --- | --- | --- |
| `Host` (`protected TControl`) | 当前区域的宿主控件，编译期类型为 `TControl`。宿主在 `Loaded` 时注册，框架在首次需要适配器时通过内部 `Attach` 注入宿主。 | 从 `OnAttached()` 起可用。由框架负责附接。用它校验宿主、订阅事件，并在 `Insert`、`Remove`、`Clear`、`Restore`、`Select` 中操作宿主。 |
| `OnAttached()` (`protected virtual`) | 宿主与选择回调就绪后，每个适配器实例调用一次的附接钩子。 | 重写时校验宿主、订阅所需事件，最后调用 `base.OnAttached()`。`SelectorViewZoneAdapterBase<TControl>` 在这里校验宿主为空并订阅 `SelectionChanged`。 |
| `Update(Action)` (`protected`) | 在执行宿主写入期间把 `IsUpdating` 设为 `true`，结束后恢复原值。 | 包装框架发起的宿主写入，避免写入触发的事件被当成用户点选。 |
| `IsUpdating` (`protected bool`) | 标记框架正在更新宿主。 | 在宿主选择事件处理器中先检查此属性。为 `true` 时直接返回。 |
| `RequestSelection` (`protected Action<object>`) | 将用户主动点选的成员容器上报给引擎确认。 | 自定义选择事件处理器用它上报用户点选。`SelectorViewZoneAdapterBase<TControl>` 已封装此流程，通常无需额外调用。 |
| `CreateItem(object view)` (`public virtual`) | 生成宿主使用的成员条目，默认返回 `view` 本身。 | 宿主需要原生标签项等自定义容器时重写。 |
| `AllActive` (`public virtual bool`) | 指示所有成员是否同时活动，默认 `false`。 | 宿主允许所有成员同时活动时重写为 `true`。 |
| `AttachContext(object view)` (`public virtual`) | 框架创建成员时调用，将区域的 `Context` 单向绑定到成员视图的 `SharedContext`。 | 通常沿用基类的共享上下文绑定。 |
| `Dispose()` (`public virtual`) | 宿主永久卸载或适配器附接失败时的清理入口。 | 在这里退订适配器订阅的宿主事件。 |

用户点选后，若控件已改变选中项，适配器先恢复上次提交的选择，再通过 `RequestSelection` 上报引擎确认。确认通过后，引擎按操作调用 `Insert`、`Remove`、`Clear`、`Restore` 或 `Select` 更新宿主。宿主更新失败时，引擎可用 `Restore` 恢复被移除的条目，并用 `Select` 恢复原选择。框架发起的宿主写入均用 `Update` 包住。

同一个适配器可叠加多个 `[ViewZoneAdapter(typeof(…))]`，由 `AddGeneratedRegistrations()` 注册。手动注册使用 `AddViewZoneAdapter<TControl, TAdapter>()` 指定一个宿主类型，或用 `AddViewZoneAdapter<TAdapter>(params Type[] controlTypes)` 一次指定多个。每个宿主类型须为适配器的 `TControl` 本身或其派生类。

#### 可复制的自定义适配器案例

以下两个案例只使用公开 API。可复制到 WPF 应用项目，按项目调整类型名、命名空间和导航键，无需了解框架内部实现。把注册代码放入应用的 `ConfigureServices`，使用正常的视图注册 API 注册各区域的导航目标。

##### WPF ListBox 点选导航

将适配器和 `Views.Device` 注册到服务集合，在 XAML 中声明 `Devices` 区域。宿主加载并注册后，从应用取得 `IViewZoneManager`，调用 `OpenDevice` 加载并激活设备视图。区域已有多个成员时，用户点选可请求切换。

```csharp
using System;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.IoC;
using RJi.Mvvm.Wpf.Navigation;

namespace AdapterGuide;

[ViewZoneAdapter(typeof(ListBox))]
public sealed class SingleSelectionListBoxAdapter : SelectorViewZoneAdapterBase<ListBox>
{
    protected override void OnAttached()
    {
        if (Host.SelectionMode != SelectionMode.Single)
            throw new InvalidOperationException("A ListBox view zone requires SelectionMode.Single.");

        base.OnAttached();
    }
}

public sealed class DeviceSampleView : UserControl
{
    public DeviceSampleView()
    {
        Tag = "Device A";
        Content = new TextBlock { Text = "Device A" };
    }
}

public static class DeviceListExample
{
    public static void ConfigureServices(IServiceCollection services)
    {
        services.AddGeneratedRegistrations();
        services.AddViewToNavigation<DeviceSampleView, object>("Views.Device");
    }

    public static void OpenDevice(IViewZoneManager manager, INavigationParameters parameters,
        Action<INavigationResult> callback)
    {
        manager.NavigateTo("Devices", "Views.Device", parameters, callback);
    }
}
```

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:rji="http://rji.mvvm.wpf/xaml">
    <ListBox rji:ViewZone.Name="Devices" SelectionMode="Single" />
</Grid>
```

使用前确认以下四项。

- 调用 `AddGeneratedRegistrations()` 应用特性注册，或改用 `services.AddViewZoneAdapter<ListBox, SingleSelectionListBoxAdapter>()` 手动注册该映射。
- 宿主附接时 `Items` 必须为空，`ItemsSource` 保持未设置。附接后由 `AddView` 或 `NavigateTo` 加入的区域成员不受此限制。
- `ListBox` 默认使用 `SelectionMode.Single`。示例中的校验是可选的防御性写法，用于防止 `Multiple` 或 `Extended` 破坏单活动选择与回滚。XAML 显式声明 `SelectionMode="Single"` 与之配套。
- 需要绑定自有业务数据时，使用普通 `ListBox` 并省略 `rji:ViewZone.Name`。需要观察区域成员时，另用一个普通 `ListBox` 将 `ItemsSource` 绑定到 `GetViews` 返回的集合，见 [GetViews 观察者示例](#增删成员与观察区域状态)。

##### 非 Selector 宿主模板

这个应用侧宿主使用按钮栏请求切换，用内容区显示已确认的视图。按钮点选只发出请求，内容保持上一次提交的状态，直到引擎调用 `Select`。以此模板接入自己的非 `Selector` 宿主时，把五个重写中的操作替换为该宿主的公开 API。

```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using RJi.Mvvm.Wpf.IoC;
using RJi.Mvvm.Wpf.Navigation;

namespace AdapterGuide;

public sealed class DeviceButtonHost : DockPanel
{
    public StackPanel Menu { get; } = new() { Orientation = Orientation.Horizontal };
    public ContentControl Display { get; } = new();

    public DeviceButtonHost()
    {
        SetDock(Menu, Dock.Top);
        Children.Add(Menu);
        Children.Add(Display);
    }
}

public sealed class DeviceButtonHostAdapter : ViewZoneAdapterBase<DeviceButtonHost>
{
    protected override void OnAttached()
    {
        // 校验宿主为空，再订阅应用控件的点选事件。
        if (Host.Menu.Children.Count != 0 || Host.Display.Content != null)
            throw new InvalidOperationException("The device button host must be empty.");

        Host.Menu.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnMemberClick));
        base.OnAttached();
    }

    public override object CreateItem(object view) => new Button
    {
        Content = (view as FrameworkElement)?.Tag as string ?? "Device",
        Tag = view
    };

    // 按框架给出的索引插入成员。用 Update 包住宿主写入。
    public override void Insert(int index, object item) =>
        Update(() => Host.Menu.Children.Insert(index, (Button)item));

    // 移除成员。同一条目可重复移除。
    public override void Remove(object item) => Update(() =>
    {
        var button = (Button)item;
        if (Host.Menu.Children.Contains(button)) Host.Menu.Children.Remove(button);
    });

    // 清空成员和当前显示的视图。
    public override void Clear() => Update(() =>
    {
        Host.Display.Content = null;
        Host.Menu.Children.Clear();
    });

    // 条目已在宿主内时保持原位，否则按原索引插回。
    public override void Restore(int index, object item) => Update(() =>
    {
        var button = (Button)item;
        if (!Host.Menu.Children.Contains(button)) Host.Menu.Children.Insert(index, button);
    });

    // 显示已确认的活动成员。传入 null 时清空选择。
    public override void Select(object? item) =>
        Update(() => Host.Display.Content = ((Button?)item)?.Tag);

    private void OnMemberClick(object sender, RoutedEventArgs e)
    {
        if (IsUpdating || e.Source is not Button requested || !Host.Menu.Children.Contains(requested)) return;
        // 把用户点选交给引擎确认。当前视图留在 Display 中，直到 Select 应用确认结果。
        RequestSelection(requested);
    }

    public override void Dispose()
    {
        // 卸载或附接失败后退订，与 OnAttached 中的订阅配对。
        Host.Menu.RemoveHandler(Button.ClickEvent, new RoutedEventHandler(OnMemberClick));
        base.Dispose();
    }
}

public static class DeviceButtonHostExample
{
    public static void ConfigureServices(IServiceCollection services) =>
        services.AddViewZoneAdapter<DeviceButtonHost, DeviceButtonHostAdapter>();
}
```

```xml
<local:DeviceButtonHost xmlns:local="clr-namespace:AdapterGuide"
                        xmlns:rji="http://rji.mvvm.wpf/xaml"
                        rji:ViewZone.Name="DeviceButtons" />
```

**选型三步**

1. 宿主派生自 `Selector` 且采用单选时，继承 `SelectorViewZoneAdapterBase<TControl>`。按需重写 `CreateItem` 或 `OnAttached()`。
2. 宿主未派生自 `Selector` 时，继承 `ViewZoneAdapterBase<TControl>` 并实现 `Insert`、`Remove`、`Clear`、`Restore` 和 `Select`。
3. 用 `AddGeneratedRegistrations()` 应用特性注册，或用 `AddViewZoneAdapter` 手动注册宿主和适配器的映射。

- [HandyControl 3.5.1 宿主完整示例](hosts/README.handlycontrol.zh.md)
- [MaterialDesignThemes 5.4.0 宿主完整示例](hosts/README.materialdesign.zh.md)

#### 活动模型边界与多选控件

区域只支持两种活动模型。

- **单活动**。`ContentControl`、`TabControl` 以及注册了单选适配器的 `Selector` 宿主，同时最多有一个活动成员。
- **全活动**。`ItemsControl` 及未单独注册适配器的派生宿主，所有成员同时活动。普通 `ListBox` 默认沿基类匹配 `ItemsControl` 适配器，点选一个或多个条目都不会改变区域的活动成员。

全活动区域适合用 `AddView` 按完整注册键批量装填成员。在宿主已加载且 UI 线程空闲时，`AddView` 同步提交。重复加入同键没有效果，带查询串的键会被拒绝。新增成员会按全活动模型成为活动成员，但不会切换选择、调用 `OnNavigationEntered` 或写入导航历史。需要传参、应用导航复用策略或触发进入生命周期时，使用 `NavigateTo`。活跃成员的移除会先通过 `IConfirmNavigationRequest` 确认，获准后调用 `OnNavigationExiting`。`RemoveView` 返回 `Task<INavigationResult>`。

区域无法激活成员的任意子集。`SelectionMode="Multiple"` 或 `SelectionMode="Extended"` 只改变控件的选中项，不能让区域支持多激活。需要多选时，将控件作为普通列表或独立观察者使用，并省略 `rji:ViewZone.Name`。

多选列表可以绑定自有业务数据，也可以绑定 `GetViews` 返回的 `ViewZoneViews` 并设置 `SelectionMode="Multiple"`。后者可沿用 [GetViews 观察者示例](#增删成员与观察区域状态)中的 `DeviceViews` 绑定。

```xml
<ListBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
         ItemsSource="{Binding DeviceViews}" DisplayMemberPath="ViewKey"
         SelectionMode="Multiple" />
```

ViewModel 根据选中项和操作意图调用 `NavigateTo` 切换到一个目标视图，或按需调用 `AddView`、`RemoveView` 增删区域成员。多个选中项可用于批量增删，区域仍按实际宿主的活动模型更新。

### 配置初始视图与共享上下文
在宿主上声明区域名、初始视图和父页面共享的数据。宿主的 `Context` 默认与父 ViewModel 的 `CurrentDevice` 双向绑定。

```csharp
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private DeviceInfo? _currentDevice;  // 区域宿主 Context 绑定此属性
}
```

```xml
<ContentControl rji:ViewZone.Name="Main"
    rji:ViewZone.InitialView="Views.Home?id=42"
    rji:ViewZone.Context="{Binding CurrentDevice}" />
```

成员视图通过 `SharedContext` 单向接收区域共享的对象引用，并读取同一个 `DeviceInfo` 的 `DeviceName` 属性。这里的「单向」指引用由宿主下发到成员，成员不能通过 `SharedContext` 替换整个共享对象；双方持有的是同一个 `DeviceInfo` 实例，任一方修改其属性都会通过对象自身的 `INotifyPropertyChanged` 同步给另一侧。

```csharp
public partial class DeviceInfo : ObservableObject
{
    [ObservableProperty]
    private string _deviceName = "";
}
```

```xml
<TextBlock Text="{Binding RelativeSource={RelativeSource Self}, Path=(rji:ViewZone.SharedContext).DeviceName}" />
```

在 UI 线程通过区域实例读写 `Context`。赋值保留宿主绑定并回填 `CurrentDevice`，父 ViewModel 更新该属性时也会同步区域和成员。替换共享对象会触发区域的 `PropertyChanged`，属性名为 `Context`。例如，父页与成员修改同一个 `DeviceInfo` 的 `DeviceName` 时，由该对象自己的 `INotifyPropertyChanged` 通知绑定方；成员若需替换整个共享对象，应在 UI 线程设置 `IViewZone.Context`（或由父 ViewModel 更新 `CurrentDevice`），而非写入 `SharedContext`。宿主重新加载时，新区域实例读取宿主保留的值。成员可通过注入的 `IViewZoneContext.ViewZone` 和 `SharedContext` 读取所属区域和当前共享值。

```csharp
void UpdateSharedContext(IViewZoneManager manager)
{
    IViewZone mainZone = manager.ViewZones["Main"];
    object? current = mainZone.Context;
    mainZone.Context = new DeviceInfo { DeviceName = "Station 02" };
}

public class DeviceMemberViewModel(IViewZoneContext context)
{
    public object? SharedContext => context.SharedContext;
}
```

`InitialView` 在宿主加载时打开指定视图，与 `SetInitialView` 等效。查询串适合传入静态字符串参数。复杂参数可通过 `SetInitialView(viewZoneName, viewKey, parameters)` 传入。

```csharp
nav.SetInitialView("Main", "Views.Home?id=42");
nav.SetInitialView("Main", "Views.Home?id=42", new NavigationParameters { { "mode", "edit" } });

// VM 读到：
ctx.Parameters.GetValue<int>("id") → 42（首个值）
```

XAML 属性都有对应的静态方法，可用代码读写：

```csharp
string name = ViewZone.GetName(host);  // 读取区域名
ViewZone.SetName(host, "Main");  // 设置区域名（设计器外）
IViewZoneManager? manager = ViewZone.GetManager(host);  // 读取此子树的管理器
ViewZone.SetManager(host, childManager);  // 为子树指定独立管理器
string? initialView = ViewZone.GetInitialView(host);  // 读取初始键
ViewZone.SetInitialView(host, "Views.Home?id=42");  // 设置下次加载的初始键
object? context = ViewZone.GetContext(host);  // 读取父视图共享对象
ViewZone.SetContext(host, currentDevice);  // 设置共享对象
object? shared = ViewZone.GetSharedContext(child);  // 成员读取父页面共享的对象
```

> `Context` 给当前区域附加一个上下文，供区域内所有成员共享；它不是 `DataContext`，成员仍用 `DataContext` 访问自己的 ViewModel，通过 `SharedContext` 读取这个附加上下文。
>
> `Context` 是 `object`，可放字符串、数据对象、ViewModel 等。绑定源按 WPF 惯例实现 `INotifyPropertyChanged` 即可刷新。

### 嵌套区域的暂停与恢复
当内容或标签区域切走一个仍保留在区域内的父页时，随父页卸载的子区域会暂停注册和活动状态，并保留成员实例、页面状态与导航历史。父页重新显示时恢复同一个区域与历史。移除父页时，框架注销其子区域、释放其 DI 作用域，并取消仍在等待的子导航请求。详见[区域管理器](#区域导航)。

正常退出时，导航服务在 UI 线程清理区域，不等待普通导航队列。若从后台调用导航服务的 `IDisposable.Dispose`，该调用提交清理请求后即返回。Dispatcher 开始关闭时会一并清理尚未释放的区域。

---

## 区域成员与作用域

### 增删成员与观察区域状态
在 UI 线程管理区域成员。`AddView`、`RemoveView`、`RemoveAllViews`、`GetViews` 负责成员集合，`NavigateTo` 和 `SetInitialView` 负责显示目标视图。成员操作不写历史。添加和移除非活动成员会保留当前选择，移除当前活动项时会选中邻项，清空则取消选择。

区域没有 `Activate` 或 `Deactivate` 方法。导航提交决定显示哪一项。`ContentControl` 和 `TabControl` 同时最多有一个活动项，`ItemsControl` 的成员全部活动。实现 `INavigationActivity` 可以接收活动状态变化，并让 `CompositeCommand` 筛选活动成员。给 `IsActive` 赋值不会切换视图。

宿主 `Loaded` 且区域注册后，可先用 `AddView` 预置成员，再用 `NavigateTo` 显示初始页。也可以在加载前用 `rji:ViewZone.InitialView` 或 `SetInitialView` 指定初始页。需要带参数进入页面时，直接调用 `NavigateTo` 即可。重置工作区或切换设备、账号时，用 `RemoveAllViews` 一次清空成员。

| 成员 | 说明 |
| ---- | ---- |
| `void AddView(string viewZoneName, string viewKey)` | 按完整键添加成员。重复添加同键成员时直接返回。操作保留原选择，跳过导航回调与历史。 |
| `Task<INavigationResult> RemoveView(string viewZoneName, string viewKey)` | 等待移除结果。找不到成员时返回 `ViewInstanceNotFound`。移除活动项前执行离开确认，单激活宿主优先选择右侧成员，其次左侧。 |
| `Task<INavigationResult> RemoveAllViews(string viewZoneName)` | 等待指定区域的清空结果。区域未加载时返回 `ViewZoneNotFound`，空区域成功且不通知。 |
| `Task<INavigationResult> IViewZone.RemoveAllViews()` | 清空当前区域实例的全部成员，返回相同的结果契约。 |
| `ViewZoneViewsState? GetViewsState(string viewZoneName)` | 最近一次提交的成员和活动项快照。在 UI 线程调用，区域未加载时返回 `null`。 |
| `ViewZoneViews GetViews(string viewZoneName)` | 只读可观察成员集合，可直接绑定到 `ItemsSource` |

区域在 UI 线程提供三类通知。

- `IViewZone.ViewsStateChanged` 交付成员与活动项一次提交后的权威快照。成员增删、活动项切换、`RemoveAllViews` 清空成员、区域卸载和恢复时可收到该事件。事件与 `INotifyPropertyChanged` 独立，`ViewsState` 不发属性通知。
- `ViewZoneViews.CollectionChanged` 报告成员增删和重置，供 `ItemsSource` 绑定。集合自己的 `PropertyChanged` 在成员数变化时报告 `Count`，在索引器变化时报告 `Item[]`。集合项通过 `ViewKey` 提供注册键。
- `IViewZone.PropertyChanged` 只报告 `Context` 的值被替换。共享对象内部属性的变化由对象自身通知，不触发区域的属性通知或 `ViewsStateChanged`。

```csharp
public partial class DeviceListViewModel : ObservableObject
{
    // ListBox 绑定此属性
    public ViewZoneViews DeviceViews { get; }

    public DeviceListViewModel(IViewZoneManager zones)
    {
        DeviceViews = zones.GetViews("Tabs");
        int count = DeviceViews.Count;  // 成员数
        string firstKey = DeviceViews.Count > 0 ? DeviceViews[0].ViewKey : "";  // 索引器 → ViewZoneEntry.ViewKey
        DeviceViews.CollectionChanged += (_, _) => { /* INotifyCollectionChanged：成员增删，WPF 绑定自动订阅 */ };
        DeviceViews.PropertyChanged += (_, _) => { /* INotifyPropertyChanged：Count / 索引器变化 */ };
    }
}
```

```xml
<ListBox ItemsSource="{Binding DeviceViews}" DisplayMemberPath="ViewKey" />
```

可在宿主加载前绑定，成员提交后自动刷新，卸载时清空，同名区域重新加载后继续更新。观察者销毁时退订事件。`AddView` 接受完整注册键，键含 `?` 时会抛 `ArgumentException`。以下代码在宿主加载并注册后预置成员并导航到初始页。

```csharp
IViewZoneManager zones = ServiceProvider.GetRequiredService<IViewZoneManager>();

zones.AddView("DeviceTabs", "Device.A");
zones.AddView("DeviceTabs", "Device.B");

zones.NavigateTo("DeviceTabs", "Device.A?id=1");
```

`RemoveView` 按完整键移除，返回可等待结果：

```csharp
var result = await zones.RemoveView("DeviceTabs", "Device.A");  // 找不到成员时为 ViewInstanceNotFound
Console.WriteLine(result.Status);
```

批量清空时，每个活动成员最多执行一次离开确认。所有确认通过后才清空宿主、启动成员作用域释放，并为各受影响的成员集合发布一次 `Reset`，为区域发布一次空状态快照。区域注册、`Context` 和 `Journal` 保留。清空不触发导航开始或完成事件。

在 UI 线程等待 `RemoveAllViews` 返回的任务即可取得 `INavigationResult`。`Context.ViewZoneName` 与 `Context.Manager` 标识区域，`Context.ViewKey` 为空字符串。可检查 `Status` 和 `Exception`，也可以调用 `EnsureSuccess()` 将失败转成异常。

```csharp
using System.Threading.Tasks;
using RJi.Mvvm.Wpf.Navigation;

static async Task ResetDeviceTabsAsync(IViewZoneManager zones)
{
    INavigationResult result = await zones.RemoveAllViews("DeviceTabs");
    result.EnsureSuccess();
}
```

按 `manager.ViewZones[viewZoneName].ViewsStateChanged` 订阅指定区域。事件发送者是区域实例，参数是该区域的 `ViewZoneViewsState` 快照。

```csharp
void OnViewsStateChanged(object? sender, ViewZoneViewsState state)
{
    var keys = state.Views.Select(v => v.ViewKey).ToArray();  // 全部成员
    var active = state.ActiveView?.ViewKey;  // 当前活动项
}
var zone = manager.ViewZones[viewZoneName];
zone.ViewsStateChanged += OnViewsStateChanged;

// 观察者销毁时：
zone.ViewsStateChanged -= OnViewsStateChanged;
```

可从 `zone.ViewsState` 或 `zones.GetViewsState(viewZoneName)` 主动读取快照，也可从 `ViewsStateChanged` 事件参数取得。`state.Views` 与 `zones.GetViews(viewZoneName)` 的集合项都是 `ViewZoneEntry`。

| 类型 | 成员 |
| ---- | ---- |
| `ViewZoneViewsState` | `string ViewZoneName`、`IReadOnlyList<ViewZoneEntry> Views`（按加入顺序）、`ViewZoneEntry? ActiveView`（单激活宿主的活动项）、`IReadOnlyList<ViewZoneEntry> ActiveViews` |
| `ViewZoneEntry` | `string ViewKey` |
| `ViewZoneViews` | `GetViews` 返回的只读集合，实现 `IReadOnlyList<ViewZoneEntry>`、`INotifyCollectionChanged`、`INotifyPropertyChanged`；含 `Count` + 索引器，可直接绑定 `ItemsSource` 自动刷新 |

### 隔离作用域与访问区域实例
| 类型 | 成员 |
| ---- | ---- |
| `IViewZoneManager` | `IViewZoneCollection ViewZones`、`IViewZoneManager CreateScope()`、`ViewZoneViewsState? GetViewsState(string viewZoneName)` |
| `IViewZoneCollection : IEnumerable<IViewZone>, INotifyCollectionChanged` | `IViewZone this[string viewZoneName]`、`void Add(IViewZone viewZone)`、`bool Remove(string viewZoneName)`、`bool Contains(string viewZoneName)` |
| `IViewZone : INotifyPropertyChanged` | `string Name`、`IViewZoneManager Manager`、`IViewZoneNavigationService NavigationService`、`ViewZoneViews Views` / `ActiveViews`、`object? Context { get; set; }`、`ViewZoneViewsState ViewsState`、`event EventHandler<ViewZoneViewsState>? ViewsStateChanged`、`void AddView(string viewKey)`、`Task<INavigationResult> RemoveView(string viewKey)`、`Task<INavigationResult> RemoveAllViews()`、`IViewZoneManager AddView(string viewKey, bool createScope)` |
| `IViewZoneNavigationService` | `IViewZone ViewZone`、`void NavigateTo(string viewKey, INavigationParameters? parameters, Action<INavigationResult>? navigationCallback)`、`INavigationHistory Journal`、`event EventHandler<NavigationStartingEventArgs>? NavigationStarting` / `event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted` |
| `IViewZoneContext` | `IViewZoneManager Manager`、`IViewZone? ViewZone`、`object? SharedContext { get; }` |

以下简化重载由 `RJi.Mvvm.Wpf.Navigation.ViewZoneNavigationServiceExtensions` 提供，通过 `IViewZone.NavigationService` 调用。

| 方法 | 说明 |
| ---- | ---- |
| `void NavigateTo(string viewKey)` | 无参数无回调 |
| `void NavigateTo(string viewKey, INavigationParameters parameters)` | 带参数，无回调 |
| `void NavigateTo(string viewKey, Action<INavigationResult> navigationCallback)` | 带回调，无参数 |

`CreateScope()` 创建独立管理器，供视图子树显式指定；`AddView(key, createScope: true)` 在加入成员时自动为成员创建独立管理器。

```csharp
IViewZoneManager root = ServiceProvider.GetRequiredService<IViewZoneManager>();

// 访问注册到根管理器的区域
IViewZone main = root.ViewZones["Main"];
main.NavigationService.NavigateTo("Device.A");  // 只在该区域内导航，简化重载
main.NavigationService.Journal.GoBack();  // 该区域独立的导航历史
```

**主动创建作用域**：`CreateScope()` 返回拥有独立 `ViewZones` 的管理器。把它赋给视图子树（XAML 用 `rji:ViewZone.Manager`，代码用 `ViewZone.SetManager`），子树内的具名区域即归属该管理器，可与根管理器中的区域同名。

```csharp
IViewZoneManager custom = root.CreateScope();  // 独立管理器，拥有自己的 ViewZones
ViewZone.SetManager(host, custom);  // 等效 XAML：rji:ViewZone.Manager="{Binding CustomManager}"
custom.SetInitialView("Details", "Views.Detail");  // 在子树加载前提交初始视图
```

**成员隔离作用域**：假设 `Device` 视图以 `Device/1`、`Device/2` 两个注册键加入 `Tabs` 区域，该视图内部声明了固定名称 `rji:ViewZone.Name="Details"` 的子区域。若共用根管理器，两个实例的 `Details` 会因同名而冲突；使用 `createScope: true` 加入后，每个成员各自获得独立管理器，同名子区域互不干扰。

```csharp
IViewZoneManager child1 = root.ViewZones["Tabs"].AddView("Device/1", createScope: true);
IViewZoneManager child2 = root.ViewZones["Tabs"].AddView("Device/2", createScope: true);
child1.SetInitialView("Details", "Views.Detail");  // 简化重载
child2.SetInitialView("Details", "Views.Detail");  // 各自的 Details 互不干扰
child1.ViewZones["Details"].NavigationService.NavigateTo("Views.Detail?id=1");  // 区域导航的简化重载
IViewZone details = child1.ViewZones["Details"];  // 只在此作用域可见
// 在视图中取得所属作用域
// context 是当前成员构造函数收到的 IViewZoneContext。
IViewZoneManager myManager = context.Manager;  // 当前视图的区域管理器
IViewZone? myZone = context.ViewZone;  // 承载当前视图的区域
object? fromScope = context.SharedContext;  // 通过成员作用域读取实时值
```

> 同名区域在各自的管理器内独立注册：同一管理器内区域名唯一，不同管理器可同名。通过 `IViewZone.NavigationService` 订阅指定区域实例的导航事件。
>
> `AddView(key, createScope: true)` 创建的成员管理器随成员一起释放；`createScope` 为 `false` 时成员共用当前管理器，同键成员已存在时返回其原有管理器。视图子树也可用 `rji:ViewZone.Manager` 显式指定管理器。

在 UI 线程从已加载的区域读取状态。下例在末尾注销区域。如需再次创建宿主实例，请让宿主重新加载。

```csharp
IViewZoneCollection zones = manager.ViewZones;
NotifyCollectionChangedEventHandler changed = (_, e) => Console.WriteLine(e.Action);
zones.CollectionChanged += changed;
try
{
    if (!zones.Contains("Details")) return;
    IViewZone zone = zones["Details"];
    zones.Add(zone);
    foreach (var registeredZone in zones) Console.WriteLine(registeredZone.Name);
    var pulled = manager.GetViews("Details");
    var snapshot = manager.GetViewsState("Details");
    var active = zone.ActiveViews;
    Console.WriteLine($"{zone.Views.Count}/{active.Count}: {snapshot?.ActiveView?.ViewKey}");
    EventHandler<ViewZoneViewsState> committed = (_, state) => Console.WriteLine(state.ViewZoneName);
    zone.ViewsStateChanged += committed;
    try
    {
        zone.Context = "Station 02";
        zone.AddView("Device.A");
        var scopedManager = zone.AddView("Device.B", createScope: true);
        IViewZoneNavigationService navigator = zone.NavigationService;
        var input = new NavigationParameters("id=42");
        Action<INavigationResult> completed = result => Console.WriteLine(result.Status);
        navigator.NavigateTo("Device.A");
        navigator.NavigateTo("Device.A", input);
        navigator.NavigateTo("Device.A", completed);
        navigator.NavigateTo("Device.A", input, completed);
        Console.WriteLine(navigator.ViewZone.Manager == zone.Manager);
        (await zone.RemoveView("Device.A")).EnsureSuccess();
        (await zone.RemoveAllViews()).EnsureSuccess();
    }
    finally { zone.ViewsStateChanged -= committed; }
    Console.WriteLine(zones.Remove("Details"));
}
finally { zones.CollectionChanged -= changed; }
```

### 发布视图的活动状态
`INavigationActivity` 用于发布"当前视图是否是区域活动成员"这一状态：区域在切换成功后写入 `IsActive`，实现者触发 `IsActiveChanged` 向外通知，订阅者据此响应活动状态变化。View 或 ViewModel 均可实现。

```csharp
public partial class DeviceViewModel : ObservableObject, INavigationActivity
{
    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (SetProperty(ref _isActive, value))
                IsActiveChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public event EventHandler? IsActiveChanged;
}
```

`IsActiveChanged` 的参数是 `EventArgs.Empty`，不携带业务数据，订阅者从 `IsActive` 读取当前状态：

```csharp
device.IsActiveChanged += (_, _) => UpdateButtonState(device.IsActive);
```

与命令组配合的用法见 [CompositeCommand（组合命令）](#组合多个子命令为单一入口)。

> `IsActive` 由区域在切换成功后于 UI 线程更新；取消或失败时保留原状态。写该属性只改状态，切换视图请用导航接口。View 与 ViewModel 都实现时两个目标都更新，按对象身份（`ReferenceEquals`）去重；`DataContext` 为 View 自身时只更新一次。单例 ViewModel 被多视图共用时，任一视图活动即为 `true`。

---

## 导航策略与事件

### 实现生命周期与复用策略
下列接口可由 View 或 ViewModel 实现，也可两者都实现。表中「调用策略」说明两者都实现时的处理方式：

- **双方调用**：View 与 ViewModel 各调用一次；标 `AND` 时两个返回结果取逻辑与，任一 `false` 即否决。
- **双方接收**：View 与 ViewModel 都收到通知或状态更新。
- **View 优先**：只取一个实现，View 实现时不再读 ViewModel。

| 接口 | 成员 | 调用策略 | 说明 |
| ---- | ---- | ---- | ---- |
| `INavigationLifecycle` | `void OnNavigationEntered(NavigationContext ctx)` / `void OnNavigationExiting(NavigationContext ctx)` | 双方调用 | 离开前调用 `OnNavigationExiting`。宿主切换后、提交历史及发出完成事件前调用 `OnNavigationEntered`。 |
| `INavigationReusePolicy` | `bool ShouldReuseInstance(NavigationContext ctx)` | 双方调用 AND | 两者都读取，任一 `false` 即替换成员 |
| `INavigationActivity` | `bool IsActive { get; set; }` + `event EventHandler? IsActiveChanged` | 双方接收 | 两个目标都更新，已按对象身份去重 |
| `INavigationRetentionPolicy` | `bool KeepAlive { get; }` | View 优先 | View 未实现时才读 ViewModel |
| `IConfirmNavigationRequest` | `void ConfirmNavigationRequest(NavigationContext ctx, Action<bool> callback)` | View 优先 | 离开前确认；可延迟答复，只答一次。无实现时默认允许离开 |
| `INavigationHistoryRecordingPolicy` | `bool RecordInHistory { get; }` | 双方调用 AND | 两者都读取，任一 `false` 不记录；无实现时不记录 |

「双方调用」与「双方接收」按对象身份（即 `ReferenceEquals` 引用的实例相等）去重：`DataContext` 为 View 自身时，同一个对象只处理一次。只有 ViewModel 实现时行为与单一实现相同。同一个区域内，每个键最多对应一个成员。复用与保留策略决定该成员是复用、替换还是移除。初始导航、显式移除、`ItemsControl` 区域导航以及已被同键替换的离开成员均跳过 `KeepAlive`。前进与后退通过同一导航流程使用历史键及记录的参数。

`INavigationLifecycle` 仅提供进入和离开通知。复用、保留和历史记录由各自的策略接口决定。`AddView` 不触发生命周期回调。`RemoveView` 移除活动成员时调用其 `OnNavigationExiting`，若选中接替成员则调用其 `OnNavigationEntered`。`RemoveAllViews` 对活动成员调用 `OnNavigationExiting`。

```csharp
public class DetailViewModel : ObservableObject,
    INavigationLifecycle,              // 进入/离开通知
    INavigationReusePolicy,            // 同键再次导航时决定是否复用
    INavigationRetentionPolicy,        // 离开时决定是否保留成员与 DI 作用域
    IConfirmNavigationRequest,         // 离开前确认，可延迟答复
    INavigationHistoryRecordingPolicy  // 决定是否写入导航历史
{
    // INavigationReusePolicy：与 View 的结果取 AND；任一 false 即替换成员
    public bool ShouldReuseInstance(NavigationContext ctx) => true;

    // INavigationRetentionPolicy：View 未实现时才读此值
    public bool KeepAlive => true;

    // INavigationHistoryRecordingPolicy：与 View 的结果取 AND
    public bool RecordInHistory => true;

    // INavigationLifecycle：宿主切换后、提交历史及发出完成事件前调用；View 也实现时两者都收到
    public void OnNavigationEntered(NavigationContext ctx) { }

    // INavigationLifecycle：离开前调用；确认被否决或导航失败时不触发
    public void OnNavigationExiting(NavigationContext ctx) { }

    // IConfirmNavigationRequest：可立即或稍后调用 callback，只答一次；false 取消本次导航
    public void ConfirmNavigationRequest(NavigationContext ctx, Action<bool> callback)
        => dialog.ShowDialog("Confirm", null, r => callback(r.Button == ButtonResult.Yes));
}
// View 也可实现同一接口；DataContext 指向自身时仍按引用相等只处理一次。
public partial class DetailView : UserControl, INavigationLifecycle, INavigationReusePolicy
{
    public void OnNavigationEntered(NavigationContext ctx) { }        // INavigationLifecycle
    public void OnNavigationExiting(NavigationContext ctx) { }        // INavigationLifecycle
    public bool ShouldReuseInstance(NavigationContext ctx) => true;   // INavigationReusePolicy
}
```

未实现相应接口时的默认行为：

| 接口 | 未实现时 |
| ---- | ---- |
| `INavigationLifecycle` | 不发出进入/离开通知 |
| `IConfirmNavigationRequest` | 允许离开 |
| `INavigationReusePolicy` | 复用同键成员 |
| `INavigationRetentionPolicy` | 保留离开的成员，不释放其 DI 作用域 |
| `INavigationHistoryRecordingPolicy` | 不写入导航历史（须实现并返回 `true` 才记录） |
| `INavigationActivity` | 不写入 `IsActive`；组合命令须显式传入 `activitySource` 才能按活动状态过滤 |

`INavigationActivity` 的单独示例见[发布视图的活动状态](#发布视图的活动状态)。

### 订阅导航开始与完成事件
`IViewZoneNavigationService` 提供 `NavigationStarting` 和 `NavigationCompleted`。从 `manager.ViewZones["Main"].NavigationService` 获取区域导航服务，或在视图及 ViewModel 中从已注入的 `IViewZoneContext.ViewZone?.NavigationService` 获取。区域卸载后重新创建时，向新的实例订阅。事件在 UI 线程同步发出，完成事件先于结果回调。订阅者抛出的异常会写入 `Trace`，其他订阅者仍会收到事件。目标区域不存在时，通过 `NavigateTo` 的结果回调读取 `ViewZoneNotFound`。

| 类型 | 成员 |
| ---- | ---- |
| `NavigationStartingEventArgs` | `long RequestId`、`NavigationContext Context`、`IViewZoneManager? Manager`、`string ViewZoneName`、`string ViewKey` |
| `NavigationCompletedEventArgs` | `NavigationStartingEventArgs Request`、`INavigationResult Result`、`NavigationContext Context`、`bool CanGoBack`、`bool CanGoForward` |

通过 `RequestId` 配对开始和完成事件，完成事件的 `Request` 就是开始事件的参数实例。订阅者通过 `args.Result` 读取状态和异常，通过 `args.Context` 读取请求身份和所属管理器。`Result` 与 `NavigateTo` 回调收到的是同一个实例。`CanGoBack` 和 `CanGoForward` 是完成事件发出时的历史快照。开始事件、完成事件与回调中的 `Context.Parameters` 均为只读快照，订阅者无法改写其中的条目。

```csharp
var navigation = manager.ViewZones["Main"].NavigationService;
navigation.NavigationStarting += OnStarting;
navigation.NavigationCompleted += OnCompleted;

// 订阅者释放时退订
navigation.NavigationStarting -= OnStarting;
navigation.NavigationCompleted -= OnCompleted;
```

---

## 对话框

### 打开非模态与模态窗口
`IDialogService` 声明非模态的 `Show`、模态的 `ShowDialog` 及其可等待关闭结果的异步版本。`RJi.Mvvm.Wpf.Dialogs.DialogServiceExtensions` 为 `Show` 和 `ShowDialog` 提供便捷重载。

| 方法 | 说明 |
| ---- | ---- |
| `void Show(string viewKey, IDialogParameters? parameters, Action<IDialogResult>? dialogCallback, string? windowKey = null)` | 核心签名：非模态，参数 + 回调 + 自定义窗口 |
| `void Show(string viewKey, Action<IDialogResult>? dialogCallback = null, string? windowKey = null)` | 省略参数对象 |
| `void Show(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | 省略回调 |
| `void Show(string viewKey, string windowKey)` | 只指定窗口键 |
| `void Show(string viewKey)` | 只指定视图键 |
| `void ShowDialog(string viewKey, IDialogParameters? parameters, Action<IDialogResult>? dialogCallback, string? windowKey = null)` | 核心签名：模态，关闭后返回 |
| `void ShowDialog(string viewKey, Action<IDialogResult>? dialogCallback = null, string? windowKey = null)` | 省略参数对象 |
| `void ShowDialog(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | 省略回调 |
| `void ShowDialog(string viewKey, string windowKey)` | 只指定窗口键 |
| `void ShowDialog(string viewKey)` | 只指定视图键 |
| `Task<IDialogResult> ShowAsync(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | 非模态，等待结果 |
| `Task<IDialogResult> ShowDialogAsync(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | 模态，等待结果 |

`Show` 和 `ShowDialog` 的第二个参数可传 `IDialogParameters`、`Action<IDialogResult>` 或作为 `windowKey` 的字符串。传字面量 `null` 时，用 `parameters:` 或 `dialogCallback:` 指定重载。`Show("Key", null)` 和 `ShowDialog("Key", null)` 都会产生编译歧义。

```csharp
dialog.Show("Key", parameters: null);
dialog.Show("Key", dialogCallback: null);
dialog.ShowDialog("Key", parameters: null);
dialog.ShowDialog("Key", dialogCallback: null);
```

便捷重载都是核心签名的等效简化：

```csharp
using RJi.Mvvm.Wpf.Dialogs;
IDialogService dialog = ServiceProvider.GetRequiredService<IDialogService>();

// Show：从完整签名到最简
dialog.Show(
    "Settings",
    new DialogParameters { { "tab", "general" } },
    result => { /* 关闭后回调 */ },
    windowKey: "popup");
dialog.Show("Settings", result => { /* 回调 */ });  // 省略参数对象
dialog.Show("Settings", new DialogParameters());  // 省略回调
dialog.Show("Settings", "popup");  // 只指定窗口键
dialog.Show("Settings");  // 只指定视图键
// ShowDialog：与 Show 完全对应
dialog.ShowDialog(
    "Confirm",
    new DialogParameters { { "message", "确定删除？" } },
    result =>
    {
        if (result.Success && result.Button == ButtonResult.Yes) { /* 确认 */ }
    },
    windowKey: "popup");
dialog.ShowDialog("Confirm", result => { });
dialog.ShowDialog("Confirm", new DialogParameters());
dialog.ShowDialog("Confirm", "popup");
dialog.ShowDialog("Confirm");

// 异步版本：接口方法，参数为可选项
var login = await dialog.ShowAsync("Login");
var confirm = await dialog.ShowDialogAsync("Confirm", new DialogParameters { { "id", 1 } }, "popup");
```

> `viewKey` 只用于查找注册键，**不解析查询字符串**；省略参数时 `OnDialogOpening` 收到空集合。

以下各行独立运行。参数与回调俱全的签名和两个异步方法由 `IDialogService` 声明，四个简化形式由 `DialogServiceExtensions` 转发。

```csharp
var requestParameters = new DialogParameters("id=1&id=2");
Action<IDialogResult> closed = result => Console.WriteLine(result.Status);

dialogs.Show(viewKey);
dialogs.Show(viewKey, windowKey);
dialogs.Show(viewKey, requestParameters);
dialogs.Show(viewKey, closed);
dialogs.Show(viewKey, requestParameters, closed, windowKey);

dialogs.ShowDialog(viewKey);
dialogs.ShowDialog(viewKey, windowKey);
dialogs.ShowDialog(viewKey, requestParameters);
dialogs.ShowDialog(viewKey, closed);
dialogs.ShowDialog(viewKey, requestParameters, closed, windowKey);

IDialogResult modeless = await dialogs.ShowAsync(viewKey, requestParameters, windowKey);
IDialogResult modal = await dialogs.ShowDialogAsync(viewKey, requestParameters, windowKey);
```

### 实现生命周期与关闭策略
对话框数据上下文可独立实现以下三个可选接口。各阶段优先使用当前窗口的数据上下文，缺失时回退到内容视图的数据上下文；表中的 `IDialogWindow` 由窗口实现。

| 接口 | 成员 | 说明 |
| ---- | ---- | ---- |
| `IDialogCloseRequest` | `event Action<DialogCloseResult> RequestClose` | 请求关闭，可后台触发，框架在 UI 线程处理 |
| `IConfirmDialogClose` | `bool CanCloseDialog()` | 是否允许关闭；拒绝后可再次请求 |
| `IDialogLifecycle` | `void OnDialogOpening(IDialogParameters parameters)` | 显示前在 UI 线程调用，接收参数 |
| | `void OnDialogClosed()` | 关闭后清理 |
| `IDialogWindow` | `object? DataContext`、`object? Content`、`Window? Owner`、`Style? Style`、`WindowStartupLocation WindowStartupLocation` | 窗口属性 |
| | `bool? DialogResult`、`DialogCloseResult? CloseResult` | WPF 模态布尔结果、ViewModel 或窗口提交给服务的关闭载荷。调用方从服务获得 `IDialogResult`。 |
| | `event EventHandler? Closed`、`event CancelEventHandler? Closing`、`event RoutedEventHandler? Loaded` | 窗口事件 |
| | `void Show()`、`bool? ShowDialog()`、`void Close()` | 窗口行为 |

```csharp
public partial class ConfirmVM : ObservableObject,
    IDialogLifecycle,       // 显示前接收参数、关闭后清理
    IDialogCloseRequest,    // 请求关闭
    IConfirmDialogClose     // 关闭前确认，可否决
{
    [ObservableProperty]
    private string _message = "";

    // IDialogCloseRequest：可后台触发，框架在 UI 线程处理
    public event Action<DialogCloseResult> RequestClose = delegate { };

    // IDialogLifecycle：窗口显示前在 UI 线程调用
    public void OnDialogOpening(IDialogParameters p) => Message = p.GetValue<string>("message") ?? "";

    // IDialogLifecycle：窗口关闭后调用，用于清理
    public void OnDialogClosed() { }

    // IConfirmDialogClose：返回 false 阻止关闭，窗口保持打开
    public bool CanCloseDialog() => true;

    private void Confirm() => RequestClose(new DialogCloseResult(ButtonResult.Yes));  // 提交关闭载荷
}
public partial class MyDialogWindow : Window, IDialogWindow
{
    public MyDialogWindow() => InitializeComponent();
    public DialogCloseResult? CloseResult { get; set; }  // 窗口提交给服务的关闭载荷
}
// services.AddDialogWindow<MyDialogWindow>(); 注册后用 windowKey 指定
```

未实现相应接口时的默认行为：

| 接口 | 未实现时 |
| ---- | ---- |
| `IDialogLifecycle` | 不调用 `OnDialogOpening` / `OnDialogClosed` |
| `IDialogCloseRequest` | ViewModel 无法通过 `RequestClose` 请求关闭，可由窗口 `Close()`、`DialogResult` 或 `CloseResult` 关闭 |
| `IConfirmDialogClose` | 允许关闭（等价于 `CanCloseDialog()` 返回 `true`） |

`RequestClose` 接收 `DialogCloseResult`。视图模型在关闭时提交按钮选择和返回参数。

```csharp
private void Confirm() => RequestClose(
    new DialogCloseResult(ButtonResult.Yes, new DialogParameters { { "reason", "user" } }));
```

`DialogCloseResult` 提供 `(ButtonResult button)` 和 `(ButtonResult button, IReadOnlyParameters? parameters)` 两个构造重载。`DialogContext(string viewKey, string? windowKey, IReadOnlyParameters? parameters)` 保存请求键及入参快照，默认宿主的 `WindowKey` 为 `null`。

| API | 成员 |
| --- | --- |
| `DialogContext` | `string ViewKey`、`string? WindowKey`、`IReadOnlyParameters Parameters`（输入快照） |
| `DialogCloseResult` | `ButtonResult Button`、`IReadOnlyParameters Parameters`（返回快照） |
| `IDialogResult` | `DialogStatus Status`、`bool Success`、`DialogContext Context`（非空）、`Exception? Exception`、`string? ErrorMessage`、`ButtonResult Button`、`IReadOnlyParameters Parameters` |
| `IDialogService.CloseAttemptFailed` | `event EventHandler<DialogCloseAttemptFailedEventArgs>?`。事件参数包含 `ViewKey`、`WindowKey`、`Status` 和 `Exception`。 |

`Show` / `ShowDialog` 的回调和 `await ShowAsync` / `await ShowDialogAsync` 使用同一个 `IDialogResult` 契约。正常关闭及终态故障都以结果交付。用户点取消并关窗时 `Success` 为 `true`，`Button` 为 `Cancel`。直接关窗且没有提交载荷时 `Button` 为 `None`。对话框执行故障不会让任务进入故障态，可主动调用 `result.EnsureSuccess()` 重新抛出原始异常。同步回调与异步 `await` 的异常落点及全局诊断见[异常处理](#五异常处理)。 `DialogResult` 是框架内置实现，由服务构造。应用通过 `IDialogResult` 读取终态，视图模型通过 `DialogCloseResult` 提交关闭载荷。

关闭确认抛异常时，服务在 UI 线程发出 `CloseAttemptFailed` 并写入 `Trace`，窗口保持打开，调用继续等待终态。

> `ButtonResult`：`None`、`OK`、`Cancel`、`Yes`、`No`、`Abort`、`Retry`、`Ignore`。

视图模型可提交仅按钮或按钮加参数的关闭载荷。自定义窗口也可设置 `CloseResult`，随后按 WPF 的方式关闭。

```csharp
var buttonOnly = new DialogCloseResult(ButtonResult.Cancel);
var withParameters = new DialogCloseResult(ButtonResult.OK, new DialogParameters("id=1&id=2"));
window.CloseResult = withParameters;
window.Close();
var request = new DialogContext("Views.Confirm", "Windows.Custom", new DialogParameters());
Console.WriteLine($"{request.ViewKey} / {request.WindowKey} / {request.Parameters.Count}");
```

### 配置内容视图的窗口附加属性
`RJi.Mvvm.Wpf.Dialogs.Xaml.DialogProperties` 提供对话框内容视图 `UserControl` 的附加属性。

| 附加属性 | 类型 | 说明 |
| -------- | ---- | ---- |
| `rji:DialogProperties.WindowStyle` | `Style?` | 窗口样式；`GetWindowStyle(DependencyObject)` / `SetWindowStyle(DependencyObject, Style)` |
| `rji:DialogProperties.WindowStartupLocation` | `WindowStartupLocation` | 启动位置，显式声明后覆盖宿主；`GetWindowStartupLocation(DependencyObject)` / `SetWindowStartupLocation(DependencyObject, WindowStartupLocation)` |

```xml
<UserControl x:Class="MyApp.Dialogs.ConfirmView"
    xmlns:rji="http://rji.mvvm.wpf/xaml"
    rji:DialogProperties.WindowStartupLocation="CenterOwner">
    <rji:DialogProperties.WindowStyle>
        <Style TargetType="Window">
            <Setter Property="Width" Value="400" />
        </Style>
    </rji:DialogProperties.WindowStyle>
</UserControl>
```

---

通过静态方法读写窗口附加属性。可从自定义窗口的关闭实现中调用关闭确认。

```csharp
var originalStyle = DialogProperties.GetWindowStyle(contentView);
var originalLocation = DialogProperties.GetWindowStartupLocation(contentView);
DialogProperties.SetWindowStyle(contentView, new Style(typeof(Window)));
DialogProperties.SetWindowStartupLocation(contentView, WindowStartupLocation.CenterOwner);
if (contentView.DataContext is IConfirmDialogClose policy)
    Console.WriteLine(policy.CanCloseDialog());
```

### 第三方库窗口样式

使用框架的默认对话框窗口即可套用第三方窗口样式，并按需调整尺寸等属性。

1. 在应用资源中合并主题。默认窗口可使用隐式 `Window` 样式，具名窗口样式通过 `BasedOn` 指定。
2. 在内容视图的 `rji:DialogProperties.WindowStyle` 中只写需要覆写的属性。需要指定打开位置时，显式设置 `rji:DialogProperties.WindowStartupLocation`。

```xml
<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:rji="http://rji.mvvm.wpf/xaml"
             rji:DialogProperties.WindowStartupLocation="CenterOwner">
    <rji:DialogProperties.WindowStyle>
        <Style TargetType="Window" BasedOn="{StaticResource {x:Type Window}}">
            <Setter Property="MinWidth" Value="420" />
            <Setter Property="MinHeight" Value="140" />
        </Style>
    </rji:DialogProperties.WindowStyle>
    <TextBlock Margin="24" Text="Equipment inspection completed." />
</UserControl>
```

- HandyControl 示例在应用资源中提供隐式 `Window` 样式，默认窗口可直接使用。
- MaterialDesignThemes 示例通过 `BasedOn="{StaticResource MaterialDesignWindow}"` 套用具名样式。

需要自定义窗口模板、标题栏或按钮时，注册自定义 `IDialogWindow` 并在打开时传入 `windowKey`。

- [HandyControl 3.5.1 对话框窗口样式完整示例](hosts/README.handlycontrol.dialog.zh.md)
- [MaterialDesignThemes 5.4.0 对话框窗口样式完整示例](hosts/README.materialdesign.dialog.zh.md)

## 基础设施

### 调度 UI 线程与发送消息
`IUIDispatcher`、`IDispatcherMessenger` 和 `DispatcherMessengerExtensions` 都位于 `RJi.Mvvm.Wpf.Threading`。

| 接口 | 成员 | 说明 |
| ---- | ---- | ---- |
| `IUIDispatcher` | `void Invoke(Action action, DispatcherPriority priority = Normal)` | 同步调度到 UI 线程（已在 UI 线程则直接执行） |
| | `Task InvokeAsync(Action action, DispatcherPriority priority = Normal)` | 异步调度到 UI 线程 |
| | `bool CheckAccess()` | 当前是否为 UI 线程 |
| `IDispatcherMessenger` | `void Register<TMessage>(object recipient, MessageHandler<object, TMessage> handler, DispatchMode mode = UIThread)` | 注册 handler，`mode` 默认 `UIThread` |
| | `void Send<TMessage>(TMessage message)` | 发送，使用与 Register 一致的默认 token  |

`DispatchMode`：`UIThread`（默认，排入 UI 队列，未捕获异常交给 `DispatcherUnhandledException`）、`PublisherThread`（发送线程同步执行，发送方可捕获异常）。

```csharp
using RJi.Mvvm.Wpf.Threading;
var messenger = ServiceProvider.GetRequiredService<IDispatcherMessenger>();
messenger.Register<DataUpdatedMessage>(this, (r, m) => Value = m.Value);  // 默认 UIThread
messenger.Register<RawMessage>(this, (r, m) => Log(m), DispatchMode.PublisherThread);  // 发送线程同步执行
messenger.Send(new DataUpdatedMessage(1.5f));  // 后台发送 → handler 自动切 UI 线程
var dispatcher = ServiceProvider.GetRequiredService<IUIDispatcher>();
bool onUi = dispatcher.CheckAccess();  // 当前是否为 UI 线程
dispatcher.Invoke(() => Text = "更新");  // 同步；已在 UI 线程则直接执行
dispatcher.Invoke(() => Text = "更新", DispatcherPriority.Send);  // 指定优先级
await dispatcher.InvokeAsync(() => Text = "更新");  // 异步
```

> ⚠️ 必须用注入的 `IDispatcherMessenger`，不能用 `WeakReferenceMessenger.Default`，否则不会自动切 UI 线程；`Send` 也用配套扩展方法保证 token 一致。

在后台任务中分别调用默认优先级、指定优先级与异步调度。

```csharp
await Task.Run(async () =>
{
    dispatcher.Invoke(() => Console.WriteLine(dispatcher.CheckAccess()));
    dispatcher.Invoke(() => Console.WriteLine("Background"), DispatcherPriority.Background);
    await dispatcher.InvokeAsync(() => Console.WriteLine("Async"));
});
```

### 组合多个子命令为单一入口
命名空间 `RJi.Mvvm.Wpf.Commands`，把多个子命令合成一个可绑定入口，实现 `ICommand`。

| 成员 | 说明 |
| ---- | ---- |
| `CompositeCommand()` / `CompositeCommand(CompositeCommandExecutionMode executionMode)` | 构造；默认 `All` |
| `void AddCommand(ICommand command)` / `void AddCommand(ICommand command, INavigationActivity? activitySource)` | 追加子命令；后者关联 `INavigationActivity`，非活动成员不参与判断与执行 |
| `void RemoveCommand(ICommand command)` | 移除并退订；未登记直接返回 |
| `bool CanExecute(object? parameter)` / `void Execute(object? parameter)` | 检查 / 执行 |
| `event EventHandler? CanExecuteChanged` | 成员或状态变化时触发，界面自动刷新；参数 `EventArgs.Empty` |

`CompositeCommandExecutionMode`：`All`（全部就绪才执行）、`Any`（任一就绪即启用，执行时跳过不可执行项）。空组均不可执行；子命令异常结束本次调用，已执行项不回滚。

在同一组子命令上比较默认 All 与显式 Any。

```csharp
var ready = new RelayCommand(() => Console.WriteLine("Ready"));
var blocked = new RelayCommand(() => { }, () => false);
var all = new CompositeCommand();
var any = new CompositeCommand(CompositeCommandExecutionMode.Any);
foreach (var group in new[] { all, any })
{
    group.CanExecuteChanged += (_, _) => Console.WriteLine(group.CanExecute(null));
    group.AddCommand(ready);
    group.AddCommand(blocked);
    if (group.CanExecute(null)) group.Execute(null);
    group.RemoveCommand(blocked);
}
```

```csharp
public partial class MainWindowViewModel : ObservableObject
{
    public CompositeCommand StartAll { get; } = new();  // 默认 All，按钮绑定此属性
    public CompositeCommand StartReady { get; } = new(CompositeCommandExecutionMode.Any);
    public MainWindowViewModel(UnitViewModel unitA, UnitViewModel unitB)
    {
        StartAll.AddCommand(unitA.StartCommand);  // = AddCommand(command, null)：始终参与
        StartReady.AddCommand(unitB.StartCommand, unitB);  // 关联 INavigationActivity，非活动时跳过
    }
    public void Run()
    {
        if (StartAll.CanExecute(null)) StartAll.Execute(null);
        StartReady.Execute(null);

        // 视图释放时：
        StartAll.RemoveCommand(unitA.StartCommand);
    }
}
```

```xml
<Button Content="启动全部" Command="{Binding StartAll}" />
```

`CanExecuteChanged` 的参数是 `EventArgs.Empty`，WPF 绑定自动订阅并重新查询 `CanExecute`；手动订阅时从命令读取状态：

```csharp
StartAll.CanExecuteChanged += (_, _) => Console.WriteLine($"可执行：{StartAll.CanExecute(null)}");
```

**与 `INavigationActivity` 联合使用**：设备页 ViewModel 实现活动状态接口，把自己的命令连同活动状态登记进组合命令。非活动页的命令不参与判断与执行；区域切走页面时按钮自动刷新，无需手动调用 `RaiseCanExecuteChanged`。

```csharp
public partial class DeviceViewModel : ObservableObject, INavigationActivity
{
    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (SetProperty(ref _isActive, value))
                IsActiveChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public event EventHandler? IsActiveChanged;

    // 构造函数登记：this 作为 activity，非活动时该命令被跳过
    public DeviceViewModel(CompositeCommand startAll)
    {
        startAll.AddCommand(StartCommand, this);
    }

    // 视图释放时：
    startAll.RemoveCommand(StartCommand);
}
```

关联 `activity` 后，活动状态变化会自动触发命令组的 `CanExecuteChanged`，按钮随之刷新，无需手动调用：

```csharp
// 区域切走当前页 → IsActive = false → 按钮自动禁用
// 切回 → IsActive = true → 按钮自动重新查询 CanExecute
```

> 组合命令持有子命令强引用，子视图释放时须 `RemoveCommand`。创建、登记、注销、查询与执行须在同一 UI 线程，跨线程调用抛 `InvalidOperationException`。

---

# 三、源码生成器
Roslyn 增量生成器在编译期产出注册代码。命名空间均为 `RJi.Mvvm.Wpf`。
> ⚠️ net48 需先转为 SDK 风格项目（见[安装](#安装与运行环境)）。

1. 在类上打特性
2. `ConfigureServices` 中调用一次：

```csharp
services.AddGeneratedRegistrations();  // 展开为对应的注册调用，与手动注册等价，可混用
```

## 视图与窗口的注册特性

| 特性 | 构造签名 | 命名参数 | 默认 key |
| ---- | -------- | -------- | -------- |
| `[NavigationTarget]` | `NavigationTargetAttribute()` / `NavigationTargetAttribute(Type viewType)` | `string? Key`、`string[]? Keys` | `{命名空间末段}.{View类型名}` |
| `[DialogTarget]` | `DialogTargetAttribute()` / `DialogTargetAttribute(Type viewType)` | 同上 | 同上 |
| `[DialogWindow]` | `DialogWindowAttribute()` | `string? Key` | `{命名空间末段}.{Window类型名}`  |

`Key` 注册单个键，`Keys` 注册多个键，可同时指定（全部注册，重复项去重）；都不指定时用默认键。`viewType` 省略时按命名约定在 `.Views` 下查找 View。特性参数必须是编译期常量：多键只能内联 `new[] { ... }`，不能引用事先定义的数组变量。键由运行时配置决定时，用手动注册在 `ConfigureServices` 中遍历生成。

```csharp
[NavigationTarget]  // 按命名约定查找 View
public partial class HomeVM : ObservableObject { }
[NavigationTarget(typeof(SpecialView), Key = "sp")]  // 显式 View + 自定义 Key
public partial class SpecialVM : ObservableObject { }
[NavigationTarget(typeof(DeviceView), Keys = new[] { "Device.A", "Device.B" })]
public partial class DeviceViewModel : ObservableObject { }
[DialogTarget]
public partial class ConfirmVM { }
[DialogWindow(Key = "popup")]
public partial class PopupWindow { }
```

> 未指定 View 类型时按命名约定在 `.Views` 命名空间查找 `{基名}` 或 `{基名}View`；找不到产生编译错误 `RJI001`。

## 依赖注入生命周期特性（12 个）
三种生命周期 × 四种注册方式。构造签名：`()` / `(serviceType)` / `(serviceType, implType)`；键控版 `(key)` / `(serviceType, key)` / `(serviceType, implType, key)`。

| 类别 | 特性 |
| ---- | ---- |
| 生命周期 | `[AddSingleton]`、`[AddScoped]`、`[AddTransient]` |
| 已注册则跳过 | `[TryAddSingleton]`、`[TryAddScoped]`、`[TryAddTransient]` |
| 键控 | `[AddKeyedSingleton]`、`[AddKeyedScoped]`、`[AddKeyedTransient]` |
| 键控跳过 | `[TryAddKeyedSingleton]`、`[TryAddKeyedScoped]`、`[TryAddKeyedTransient]` |

```csharp
[AddSingleton(typeof(IMyService))]  // 接口 → 标注类
internal class MyService : IMyService { }
[TryAddTransient]  // 注册类自身，已注册则跳过
internal class Helper { }
[AddKeyedSingleton(typeof(IMyService), "primary")]  // 键控
internal class PrimaryService : IMyService { }
```

**生成等价代码：**

```csharp
services.AddSingleton<IMyService, MyService>();
services.TryAddTransient<Helper>();
services.AddKeyedSingleton<IMyService, PrimaryService>("primary");
```

> `TryAdd*` 仅当服务类型尚未注册时生效；`*Keyed*` 用 key 区分同一服务类型的多个实现。net48 需确认 MSDI 版本支持键控服务。

## 生成强类型 ViewModel 定位器
用 `[ViewModelLocator]` 标记 `partial class`，生成器为所有已注册的 ViewModel 生成强类型属性。收集范围：视图特性注册的 ViewModel + DI 特性中类名以 `ViewModel` 结尾的实现类型，去重；带 Key 的注册属性名追加 `_` + key。

```csharp
[ViewModelLocator]
internal partial class VmLocator { }
// 生成：VmLocator.Instance.HomeViewModel → Ioc.Default.GetRequiredService<HomeViewModel>()
var vm = VmLocator.Instance.HomeViewModel;
```

```xml
<UserControl.DataContext>
    <Binding Source="{x:Static local:VmLocator.Instance}" Path="HomeViewModel"/>
</UserControl.DataContext>
```

---

# 四、重要说明

## 视图作用域与资源释放
框架为每个视图成员（以及每个对话框）创建独立 DI 作用域，并通过该作用域解析 View 与 ViewModel。成员被替换、移除、区域卸载或创建失败时，框架释放这个作用域；Microsoft DI 在释放作用域时会自动调用它创建且实现了 `IDisposable` / `IAsyncDisposable` 的服务。因此有清理需求时，在 ViewModel 上实现 `IDisposable`（或 `IAsyncDisposable`）即可，无需手动调用 `Dispose`。

```csharp
public class MyViewModel : ObservableObject, INavigationLifecycle, IDisposable
{
    public void Dispose() => WeakReferenceMessenger.Default.UnregisterAll(this);  // 作用域释放时由 DI 自动调用
}
```

> 只有由该作用域解析的对象适用：ViewModel 注册为单例时，由根容器释放时调用 `Dispose`；View 已预先设置 `DataContext` 时，框架不从作用域解析 ViewModel。作用域释放在后台异步执行，释放异常写入 `Trace` 而不抛给导航调用方；`KeepAlive` 保留离开的成员时，其作用域随成员一起保留。

## 信使默认 token 与混用限制
框架信使内部使用统一 `MessengerToken`，`Register<T>` / `Send<T>` 扩展方法共用它。**不要混用** `WeakReferenceMessenger.Default` 与注入的 `IDispatcherMessenger`，否则消息收不到。

---

# 五、异常处理
导航与对话框把终态故障作为结果对象交付，而不是自动抛出。`INavigationResult` 与 `IDialogResult` 提供 `EnsureSuccess()` 扩展方法用于改用异常式处理；未传回调且失败时，框架写入 `System.Diagnostics.Trace`。WPF 应用可通过 `Trace` 监听器与 `Dispatcher.UnhandledException` 建立全局诊断。

## 结果状态与异常类型
导航失败通过 `INavigationResult.Status` 定位，`Exception` / `ErrorMessage` 给出原始原因；仅 `NavigationStatus.Success` 使 `Success` 为 `true`。

| 导航失败位置 | 对应状态 |
| --- | --- |
| 查找区域、校验宿主、查找视图注册 | `ViewZoneNotFound`、`InvalidContentHost`、`ViewNotFound` |
| 确认、创建、绑定 | `ConfirmationFailed`、`ViewCreationFailed`、`ViewModelBindingFailed` |
| 离开、激活、进入钩子 | `ViewExitFailed`、`ViewActivationFailed`、`ViewEnterFailed` |
| 同键复用判断、离开成员的保留策略 | `ViewReuseCheckFailed`、`ViewCachePolicyFailed` |
| 历史策略、历史写入 | `HistoryPolicyFailed`、`HistoryUpdateFailed` |
| 实例不存在 | `ViewInstanceNotFound` |

```csharp
nav.NavigateTo("Main", "NonExistentView", null, result =>
{
    if (result.Success) return;  // 仅 Success 状态返回 true
    Console.WriteLine($"[{result.Status}] {result.ErrorMessage}");
    if (result.Status == NavigationStatus.ViewNotFound) { /* 视图未注册 */ }
    if (result.Exception != null) Console.WriteLine(result.Exception.Message);
});
```

`NavigationException` 的四个构造重载，`Status` 属性只在带 status 的重载中赋值：

```csharp
throw new NavigationException("消息");  // Status = null
throw new NavigationException("消息", NavigationStatus.ViewNotFound);  // Status 有值
throw new NavigationException("消息", innerException);  // 带内部异常
throw new NavigationException("消息", NavigationStatus.ViewNotFound, innerException);  // 两者都有
```

对话框终态由 `IDialogResult.Status` 报告，`Context` 保留请求键，`Exception` 是原始异常，`ErrorMessage` 来自异常消息。`DialogStatus` 包含 `Success`、`ViewNotFound`、`WindowNotFound`、`ViewCreation`、`ViewModelBinding`、`WindowCreation`、`WindowConfiguration`、`Opening`、`Display`、`CloseConfirmation`、`CloseRequest`、`ClosedNotification`、`Cleanup`。其中 `CloseConfirmation` 用于关闭尝试通知。每次对话框使用独立的 DI 作用域，释放结束后才交付终态。

| 异常 | 构造 | 读取属性 |
| ---- | ---- | ---- |
| `NavigationException` | `(string message)` / `(string message, NavigationStatus status)` / `(string message, Exception inner)` / `(string message, NavigationStatus status, Exception inner)` | `NavigationStatus? Status` |
| `ViewNotFoundException` | `(string viewKey)` | `string ViewKey` |
| `ViewZoneNotFoundException` | `(string viewZoneName)` | `string ViewZoneName` |
| `ViewModelNotFoundException` | `(string viewKey, Type viewModelType)` | `string ViewKey`、`Type ViewModelType` |
| `ViewZoneAlreadyRegisteredException` | `(string viewZoneName)` | `string ViewZoneName` |
| `DialogException` | `(string message)` / `(string message, Exception inner)` | 继承 `Exception` |
| `DialogViewNotFoundException` | `(string viewKey)` | `string ViewKey` |
| `DialogWindowNotFoundException` | `(string windowKey)` | `string WindowKey` |
| `DialogWindowContentException` | `(string viewKey)` | `string ViewKey` |
| `DialogViewTypeNotSupportedException` | `(Type viewType)` | `Type ViewType` |
| `DialogLifecycleException` | `(string viewKey, string? windowKey, Type? dataContextType)` | `string ViewKey`、`string? WindowKey`、`Type DataContextType` |
| `InvalidOperationException` | 注册键冲突、跨线程调用等 | — |

`DialogException` 可用 `DialogException(string message)` 或 `DialogException(string message, Exception inner)` 构造。

下面构造类型化异常供自定义实现或测试使用。

```csharp
var inner = new InvalidOperationException("Sample cause");
Exception[] failures =
{
    new ViewNotFoundException("Views.Missing"),
    new ViewZoneNotFoundException("Details"),
    new ViewModelNotFoundException("Views.Home", typeof(HomeViewModel)),
    new ViewZoneAlreadyRegisteredException("Details"),
    new DialogException("Sample"),
    new DialogException("Sample", inner),
    new DialogViewNotFoundException("Views.Confirm"),
    new DialogWindowNotFoundException("Windows.Custom"),
    new DialogWindowContentException("Views.Confirm"),
    new DialogViewTypeNotSupportedException(typeof(object)),
    new DialogLifecycleException("Views.Confirm", "Windows.Custom", typeof(object)),
    new InvalidOperationException("Duplicate registration")
};
```

## 使用 EnsureSuccess() 改用异常式处理

| 扩展方法 | 所在类与命名空间 | 行为 |
| ---- | ---- | ---- |
| `void EnsureSuccess(this INavigationResult result)` | `NavigationResultExtensions`，`RJi.Mvvm.Wpf.Navigation` | `Success` 时直接返回；否则 `Exception` 非空时保留原堆栈重新抛出该异常，无异常时抛 `InvalidOperationException`（消息含 `ViewZoneName` 与 `Status`） |
| `void EnsureSuccess(this IDialogResult result)` | `DialogResultExtensions`，`RJi.Mvvm.Wpf.Dialogs` | `Success` 时直接返回；否则 `Exception` 非空时保留原堆栈重新抛出该异常，无异常时抛 `InvalidOperationException`（消息含 `ViewKey`、`WindowKey` 与 `Status`） |

`result` 为 `null` 时抛 `ArgumentNullException`。`Success` 为 `true` 时不抛异常，因此用户点取消并关窗（`Success` 为 `true`、`Button` 为 `Cancel`）不会被当作故障。

同步与异步的异常落点不同：
- 同步入口 `NavigateTo`、`Show`、`ShowDialog` 在 UI 线程回调中交付结果。在回调里调用 `EnsureSuccess()` 会抛到 WPF Dispatcher，由 `Dispatcher.UnhandledException` 捕获，不会传回原调用方。
- 异步入口 `ShowAsync`、`ShowDialogAsync` 以及任务式 `IViewZone.RemoveView` 返回 `Task<...>`。终态故障不使任务进入 `Faulted`，需 `await` 后检查 `Success` 或调用 `EnsureSuccess()`；在 `try/catch` 中调用即可捕获原始异常。若在 `async void` 事件处理器中未捕获，异常同样进入 `Dispatcher.UnhandledException`。
- 传了回调时框架不再写 `Trace`，仅把失败交给回调；省略回调时失败写 `Trace`。导航事件订阅者抛出的异常由框架捕获并写 `Trace`，不会中断其他订阅者。

导航会话（开始/完成事件与 `NavigateTo` 回调）演示：

```csharp
var navigation = manager.ViewZones["Main"].NavigationService;
navigation.NavigationStarting += (_, start) =>
    Console.WriteLine($"开始 {start.RequestId}: {start.ViewZoneName}/{start.ViewKey}");
navigation.NavigationCompleted += (_, end) =>
    Console.WriteLine($"完成 {end.Request.Id}: {end.Result.Status}, 可后退={end.CanGoBack}");

manager.NavigateTo("Main", "Views.Home", null, result =>
{
    result.EnsureSuccess();  // 同步回调：异常进入 Dispatcher.UnhandledException
});
```

任务式导航演示：

```csharp
try
{
    var result = await manager.ViewZones["Tabs"].RemoveView("Device.A");
    result.EnsureSuccess();  // 失败时抛到当前 await 上下文
}
catch (Exception error)
{
    Console.WriteLine($"移除失败：{error.Message}");
}
```

对话框会话（同步回调、异步 `await` 与关闭确认失败通知）演示：

```csharp
dialog.CloseAttemptFailed += (_, e) =>
    Console.WriteLine($"关闭确认失败：{e.ViewKey}/{e.WindowKey} {e.Status} {e.Exception.Message}");

// 同步：Show / ShowDialog + 回调，EnsureSuccess 抛到 WPF Dispatcher
dialog.Show("Settings", result =>
{
    result.EnsureSuccess();
    if (result.Button == ButtonResult.Yes) { /* 确认 */ }
});

// 异步：await 后是同一个 IDialogResult 契约，故障不使任务 Faulted
try
{
    var result = await dialog.ShowDialogAsync("Settings");
    result.EnsureSuccess();
    if (result.Button == ButtonResult.Yes) { /* 确认 */ }
}
catch (Exception error)
{
    Console.WriteLine($"对话框失败：{error.Message}");
}
```

`IDialogService.CloseAttemptFailed` 在关闭确认抛错时于 UI 线程发出；`DialogCloseAttemptFailedEventArgs` 提供 `string ViewKey`、`string? WindowKey`、`DialogStatus Status`（固定为 `DialogStatus.CloseConfirmation`）与 `Exception`。此时窗口保持打开，调用继续等待终态。

## 在 WPF 中配置全局诊断
在 `App : RJiApplication` 中注册 `Trace` 监听器和 `Dispatcher.UnhandledException`，即可集中观察无回调失败、回调中主动抛出的异常及 UI 线程未捕获异常：

```csharp
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;

public partial class App : RJiApplication
{
    private readonly TextWriterTraceListener _trace = new("diagnostics.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        Trace.AutoFlush = true;
        Trace.Listeners.Add(_trace);
        Dispatcher.UnhandledException += OnUnhandled;
        base.OnStartup(e);
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        Trace.TraceError("未处理异常：{0}", args.Exception);
        args.Handled = true;  // 按应用策略决定是否阻止进程退出
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Dispatcher.UnhandledException -= OnUnhandled;
        Trace.Listeners.Remove(_trace);
        _trace.Dispose();
        base.OnExit(e);
    }
}
```

框架自动写入 `Trace` 的场景：无回调的导航失败、无回调的对话框终态故障、导航与区域集合事件订阅者异常、关闭确认失败及清理异常。同步回调或 `async void` 处理器中由 `EnsureSuccess()` 抛出的异常、以及 `IDispatcherMessenger` 的 `DispatchMode.UIThread` 未捕获异常，进入 `Dispatcher.UnhandledException`。

## 许可证
MIT License
