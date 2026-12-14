# RJi.Mvvm.Wpf

[English](README.en.md)

> 基于 `CommunityToolkit.Mvvm` + `Microsoft.Extensions.DependencyInjection` 的轻量级 WPF MVVM 框架，支持 .NET 8.0 / .NET Framework 4.8，面向中小型项目（尤其工控上位机）的单页导航。

采用 `ContentControl` 区域切换：每个区域同时只显示一个视图，View–ViewModel 在启动时显式注册，**运行时零反射解析**。

## 安装

```bash
dotnet add package RJi.Mvvm.Wpf
```

- **目标框架**：.NET 8.0（推荐）/ .NET Framework 4.8
- **依赖**：`CommunityToolkit.Mvvm`、`Microsoft.Extensions.DependencyInjection`（自动引入）

> ⚠️ **net48 必须用 SDK 风格项目**：本文所有源码生成器（CT.Mvvm 与框架自带特性）依赖 C# 8.0+ 与 NuGet 分析器自动加载，旧式 `packages.config` + csproj 不支持。清空 `.csproj` 粘贴下方骨架、删除 `packages.config` 后重新生成；net8.0 无需处理。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net48</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <UseWPF>true</UseWPF>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RJi.Mvvm.Wpf" Version="..." />
  </ItemGroup>
</Project>
```

---

## 快速开始

### App.xaml

根元素换成 `RJiApplication`，**删除 `StartupUri`**（否则会多开一个窗口）。XAML 只需引用一次命名空间：

```xml
<rj:RJiApplication x:Class="MyApp.App"
                   xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   xmlns:rj="http://rji.mvvm.wpf/views">
    <rj:RJiApplication.Resources>
        <!-- 应用资源 -->
    </rj:RJiApplication.Resources>
</rj:RJiApplication>
```

### App.xaml.cs

```csharp
using RJi.Mvvm.Wpf;              // RJiApplication
using RJi.Mvvm.Wpf.IoC;          // 注册扩展方法
using Microsoft.Extensions.DependencyInjection;

public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddViewToNavigation<HomeView, HomeViewModel>();        // 注册导航视图
        services.AddGeneratedRegistrations();                           // 应用生成器产出（见"源码生成器"）
    }

    protected override Window CreateShell() => new MainWindow();        // 主窗口
}
```

### MainWindow.xaml 定义区域

```xml
<!-- 只有 ContentControl 能作为视图区域 -->
<ContentControl rj:ViewZone.Name="Main" />
```

### 导航

```csharp
var nav = ServiceProvider.GetRequiredService<INavigationService>();
nav.NavigateTo("Main", "Views.Home");   // 区域名 + 视图 key
```

---

# 一、注册

框架提供两种注册方式，可混用。**手动注册**适合少量视图或需要自定义生命周期；**生成器注册**适合视图多、想省样板代码。

## 手动注册

命名空间 `RJi.Mvvm.Wpf.IoC`，在 `ConfigureServices` 中调用：

| 方法 | 泛型约束 | 说明 |
| ---- | -------- | ---- |
| `AddViewToNavigation<TView,TViewModel>(key?)` | `TView : UserControl`, `TViewModel : class` | 注册导航视图 + ViewModel |
| `AddViewToDialog<TView,TViewModel>(key?)` | `TView : UserControl`, `TViewModel : class, IDialogLifecycle` | 注册对话框视图 + ViewModel |
| `AddDialogWindow<TWindow>(key?)` | `TWindow : Window, IDialogWindow` | 注册自定义对话框窗口 |

```csharp
services.AddViewToNavigation<HomeView, HomeViewModel>();              // 默认 key：Views.HomeView
services.AddViewToNavigation<SettingsView, SettingsVM>("settings");   // 自定义 key
services.AddViewToDialog<ConfirmView, ConfirmVM>();                   // ViewModel 必须实现 IDialogLifecycle
services.AddDialogWindow<MyDialogWindow>();                           // 自定义窗口
services.AddDialogWindow<PopupWindow>("popup");                       // 带 key，可注册多个
```

> **默认 key 规则**：`{视图命名空间末段}.{视图类型名}`，如 `Views.HomeView`。导航/对话框视图只支持 `UserControl` 与 `ContentControl`，不支持 `Window` / `Page`。

## 生成器注册

在类上打特性，`ConfigureServices` 中调用一次 `AddGeneratedRegistrations()` 即可，无需逐个手写。详见[源码生成器](#三源码生成器)。

```csharp
[NavigationTarget]
public partial class HomeViewModel : ObservableObject { }

protected override void ConfigureServices(IServiceCollection services)
{
    services.AddGeneratedRegistrations();   // 自动注册所有带特性的类（需 using RJi.Mvvm.Wpf.IoC;）
}
```

> **注册通用规则**：
>
> - **Key 冲突**：同一 key 注册不同视图类型抛 `InvalidOperationException`；相同视图类型重复注册被忽略。
> - **DataContext 优先级**：View 已有 `DataContext`（XAML 或手动设置）时不使用注册的 ViewModel，支持 View-First。
> - **生命周期**：扩展方法注册的视图均为瞬态（Transient）；需要 Singleton / Scoped 时直接在容器手动注册，**无需关注注册顺序**。

---

# 二、API 总览

## RJiApplication

| 成员 | 类型 | 说明 |
| ---- | ---- | ---- |
| `ServiceProvider` | 属性 `IServiceProvider` | 全局容器（即 `Ioc.Default`） |
| `ConfigureServices` | 抽象方法 | 注册应用服务，必须实现 |
| `CreateShell` | 抽象方法 | 创建主窗口，必须实现 |
| `ConfigureDefaultServices` | 虚方法 | 注册默认服务（信使 / 对话框 / 导航），一般无需重写 |
| `Initialize` / `InitializeShell` | 虚方法 | 初始化容器与主窗口 |
| `OnInitialized` / `OnStartup` / `OnExit` | 虚方法 | 生命周期钩子 |

```csharp
public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        // 默认服务已由 ConfigureDefaultServices 注册，直接注入即可使用：
        // INavigationService / IDialogService / IDispatcherMessenger / IUIDispatcher
        services.AddSingleton<IMyService, MyService>();
    }

    protected override Window CreateShell() => new MainWindow();

    protected override void InitializeShell(Window shell)
    {
        base.InitializeShell(shell);
        ((MainWindow)shell).ViewModel = ServiceProvider.GetRequiredService<MainViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // 清理逻辑
        base.OnExit(e);
    }
}
```

---

## ViewZone（XAML 附加属性）

| 附加属性 | 类型 | 说明 |
| -------- | ---- | ---- |
| `rj:ViewZone.Name` | `string` | 把 `ContentControl` 标记为具名视图区域 |

```xml
<!-- 只能设在 ContentControl 上；其他控件抛 ViewInitializationException -->
<ContentControl rj:ViewZone.Name="Main" />
```

> 区域在 `Loaded` 时注册、`Unloaded` 时注销；同名区域重复注册抛 `ViewZoneAlreadyRegisteredException`。

---

## INavigationService

| 方法 | 说明 |
| ---- | ---- |
| `NavigateTo(zone, key, parameters, callback)` | 核心签名：导航到指定区域的目标视图 |
| `SetInitialView(zone, key, parameters)` | 设置初始视图：跳过确认、不记历史、不触发 OnNavigationExit |
| `NavigateTo(zone, key)` | 便捷重载：无参数无回调 |
| `NavigateTo(zone, key, parameters)` | 便捷重载：带参数无回调 |
| `NavigateTo(zone, key, callback)` | 便捷重载：无参数带回调 |
| `SetInitialView(zone, key)` | 便捷重载：无参数 |

```csharp
INavigationService nav = ServiceProvider.GetRequiredService<INavigationService>();

nav.NavigateTo("Main", "Views.Home");                              // 最简：区域名 + 视图 key

// 完整签名：参数 + 回调
nav.NavigateTo(
    "Main",                                          // 目标视图区域
    "Views.Detail",                                  // 目标视图注册键
    new NavigationParameters { { "userId", 123 } },  // 导航参数
    result =>                                        // 完成回调
    {
        if (result.Status == NavigationStatus.SuccessWithHistory)
            result.Context.History?.GoBack();        // 从结果取历史服务
    });

nav.SetInitialView("Main", "Views.Home");            // 启动时设置初始视图
```

> 上述 4 个 `NavigateTo` / 2 个 `SetInitialView` 重载只是省略参数或回调，行为与完整签名一致——**参数省略时传 null，回调省略时不调用**。异常见[异常处理](#异常处理)。

---

## NavigationParameters

继承 `Dictionary<string, object>`，增加泛型取值与查询字符串构造。

| 成员 | 说明 |
| ---- | ---- |
| `NavigationParameters()` | 空集合 |
| `NavigationParameters("id=1&name=Test")` | 从查询字符串构造 |
| `GetValue<T>(key)` | 取值；不存在或类型不符返回 `default` |
| `TryGetValue<T>(key, out value)` | 安全取值，返回是否成功 |

```csharp
var p = new NavigationParameters { { "id", 1 }, { "name", "Test" } };  // 字典初始化器
var p2 = new NavigationParameters("id=1&name=Test");                   // 查询字符串（值为字符串）

int? id = p.GetValue<int>("id");                                      // 强类型取值
if (p.TryGetValue<string>("name", out var name))
    Console.WriteLine(name);
```

> ⚠️ 查询字符串构造出的值都是字符串，`GetValue<int>` 会返回 `default`；需要强类型时请用字典初始化器。

**NavigationContext / NavigationResult / NavigationStatus：**

| 类型 | 成员 |
| ---- | ---- |
| `NavigationContext` | `ViewZoneName`、`ViewKey`、`Parameters`、`History` |
| `NavigationResult` | `Status`、`Context`、`Exception`、`ErrorMessage` |
| `NavigationStatus` | `Success`、`SuccessWithHistory`、`ViewNotFound`、`ViewZoneNotFound`、`Canceled`、`InvalidContentHost`、`ViewInitializationFailed` |

```csharp
// NavigationContext 由框架创建并传给生命周期方法 / 回调
public void OnNavigationEnter(NavigationContext ctx)
{
    string zone = ctx.ViewZoneName;                  // 目标区域
    int id = ctx.Parameters?.GetValue<int>("id") ?? 0;  // 参数
    ctx.History?.Clear();                            // 历史服务
}

// NavigationResult 由回调接收
nav.NavigateTo("Main", "Views.A", null, result =>
{
    if (result.Status == NavigationStatus.ViewNotFound)
        Console.WriteLine(result.ErrorMessage);      // 失败原因
});
```

> `NavigationHistoryEntry`：`ViewZoneName`、`ViewKey`、`Parameters`、`Timestamp`（导航时间戳）。

---

## 导航生命周期接口

三个接口可按需单独实现，无强制组合。

| 接口 | 成员 | 说明 |
| ---- | ---- | ---- |
| `INavigationLifecycle` | `bool KeepAlive` | `true` 表示离开后保留实例（默认不保留） |
| | `bool ShouldReuseInstance(ctx)` | 是否复用已有实例 |
| | `void OnNavigationEnter(ctx)` | 进入视图时调用 |
| | `void OnNavigationExit(ctx)` | 离开视图时调用 |
| `IConfirmNavigationRequest` | `void ConfirmNavigationRequest(ctx, Action<bool> callback)` | 离开前确认；`callback(true)` 允许，`false` 取消 |
| `IHistoryRecordable` | `bool RecordInHistory` | 是否把本次导航写入历史 |

```csharp
public class DetailViewModel : ObservableObject,
    INavigationLifecycle, IConfirmNavigationRequest, IHistoryRecordable
{
    public bool KeepAlive => true;                                   // 缓存实例
    public bool RecordInHistory => true;                             // 记入历史

    public bool ShouldReuseInstance(NavigationContext ctx) => true; // 复用

    public void OnNavigationEnter(NavigationContext ctx) { }        // 进入：初始化数据
    public void OnNavigationExit(NavigationContext ctx) { }         // 离开：清理资源

    // 异步确认：先弹框，再回调结果（true=允许离开，false=取消）
    public void ConfirmNavigationRequest(NavigationContext ctx, Action<bool> callback)
        => dialog.ShowDialog("Confirm", null,
            r => callback(r.Result == ButtonResult.Yes));
}
```

> ViewModel 实现 `IDisposable` 时，实例被缓存驱逐（`KeepAlive=false` 切走、LRU 满、区域卸载）会自动 `Dispose()`——在此处 `UnregisterAll` 信使订阅、停定时器。

---

## INavigationHistory

| 成员 | 说明 |
| ---- | ---- |
| `CanGoBack` / `CanGoForward` | 是否可后退 / 前进 |
| `BackStack` | 后退栈条目（最早 → 当前） |
| `CurrentEntry` | 当前条目，历史为空时为 null |
| `GoBack()` / `GoForward()` | 后退 / 前进，不可用时抛 `InvalidOperationException` |
| `Clear()` | 清空全部历史 |

```csharp
nav.NavigateTo("Main", "Views.A", null, result =>
{
    var history = result.Context.History;
    if (history is { CanGoBack: true }) history.GoBack();            // 先判断再调用
    if (history is { CanGoForward: true }) history.GoForward();

    foreach (var e in history?.BackStack ?? Enumerable.Empty<NavigationHistoryEntry>())
        Console.WriteLine($"{e.ViewKey} @ {e.Timestamp:HH:mm:ss}");

    history?.Clear();                                               // 如登出时清空
});
```

> ⚠️ `GoBack()` / `GoForward()` 在 `CanGoXxx == false` 时抛异常，务必先判断。

---

## IDialogService

| 方法 | 说明 |
| ---- | ---- |
| `Show(viewKey, parameters, callback, windowKey)` | 显示非模态对话框 |
| `ShowDialog(viewKey, parameters, callback, windowKey)` | 显示模态对话框（阻塞 UI） |

```csharp
IDialogService dialog = ServiceProvider.GetRequiredService<IDialogService>();

dialog.Show("Settings", new DialogParameters { { "tab", "general" } },
    result => { /* 关闭后回调 */ });                       // 非模态

dialog.ShowDialog("Confirm",                              // 模态
    new DialogParameters { { "message", "确定删除？" } },   // 参数
    result =>
    {
        if (result.Result == ButtonResult.Yes) { /* 确认 */ }
    },
    windowKey: "popup");                                   // 指定自定义窗口（可选）
```

> `Show` / `ShowDialog` 各有 8 个便捷重载，可省略参数、回调、`windowKey`（如 `Show("Settings")`、`Show("Settings", callback)`），行为与完整签名一致。**对话框 ViewModel 必须实现 `IDialogLifecycle`**，否则抛 `DialogLifecycleException`。

---

## IDialogLifecycle

| 成员 | 说明 |
| ---- | ---- |
| `event Action<DialogResult> RequestClose` | ViewModel 触发它以请求关闭，携带结果 |
| `bool CanCloseDialog()` | 是否允许关闭 |
| `void OnDialogOpening(DialogParameters)` | 打开时调用，接收参数 |
| `void OnDialogClosed()` | 关闭后调用，清理资源 |

```csharp
public partial class ConfirmVM : ObservableObject, IDialogLifecycle
{
    [ObservableProperty] private string _message = "";

    public event Action<DialogResult> RequestClose = delegate { };

    public bool CanCloseDialog() => true;

    public void OnDialogOpening(DialogParameters p)
        => Message = p.GetValue<string>("message") ?? "";             // 读取传入参数

    public void OnDialogClosed() { }                                  // 清理

    private void Confirm() => RequestClose(new DialogResult(ButtonResult.Yes));  // 请求关闭并回传结果
    private void Cancel()  => RequestClose(new DialogResult(ButtonResult.No));
}
```

**ButtonResult / DialogResult / DialogParameters：**

| 类型 | 成员 |
| ---- | ---- |
| `ButtonResult` | `None`、`OK`、`Cancel`、`Yes`、`No` |
| `DialogResult` | `Result`（ButtonResult）、`Parameters`（DialogParameters?） |
| `DialogParameters` | 同 `NavigationParameters`：`GetValue<T>` / `TryGetValue<T>` / 查询字符串构造 |

```csharp
var result = new DialogResult(ButtonResult.OK,                        // 按钮结果
    new DialogParameters { { "file", "a.txt" } });                    // 回传参数
RequestClose?.Invoke(result);
```

---

## IDialogWindow

自定义窗口必须同时**继承 `Window` 并实现 `IDialogWindow`**。框架已内置 `DialogWindow`，通常无需自定义。

| 成员 | 说明 |
| ---- | ---- |
| `DataContext` / `Content` / `Owner` / `Style` | 内容相关属性 |
| `DialogResult` | WPF 标准结果（`bool?`） |
| `Result` | 框架自定义结果（`DialogResult?`） |
| `WindowStartupLocation` | 启动位置 |
| `Closed` / `Closing` / `Loaded` | 窗口事件 |
| `Show()` / `ShowDialog()` / `Close()` | 窗口行为 |

```csharp
public partial class MyDialogWindow : Window, IDialogWindow
{
    public MyDialogWindow() => InitializeComponent();
    public DialogResult? Result { get; set; }                         // 必须实现
}

services.AddDialogWindow<MyDialogWindow>();                           // 注册后用 windowKey 指定
```

---

## Dialog 附加属性（XAML）

设置在**对话框内容视图（UserControl）**上，`DialogService` 读取后显式应用到窗口；默认窗口与自定义窗口都生效。

| 附加属性 | 类型 | 说明 |
| -------- | ---- | ---- |
| `rj:Dialog.WindowStyle` | `Style` | 窗口样式（支持内联定义） |
| `rj:Dialog.WindowStartupLocation` | `WindowStartupLocation` | 启动位置，默认 `CenterOwner` |

```xml
<UserControl x:Class="MyApp.Dialogs.ConfirmView"
             xmlns:rj="http://rji.mvvm.wpf/views"
             rj:Dialog.WindowStartupLocation="CenterOwner">
    <rj:Dialog.WindowStyle>
        <Style TargetType="Window">
            <Setter Property="Width" Value="400" />
            <Setter Property="Height" Value="250" />
        </Style>
    </rj:Dialog.WindowStyle>
    <!-- 内容 -->
</UserControl>
```

> 基于标准 WPF 依赖属性，理论上兼容 MaterialDesignThemes / MahApps.Metro / HandyControl；接入前建议实测。

---

## IUIDispatcher / IDispatcherMessenger

| 接口 | 成员 | 说明 |
| ---- | ---- | ---- |
| `IUIDispatcher` | `Invoke(action, priority?)` | 同步调度到 UI 线程（已在 UI 线程则直接执行） |
| | `Task InvokeAsync(action, priority?)` | 异步调度到 UI 线程 |
| | `bool CheckAccess()` | 当前是否为 UI 线程 |
| `IDispatcherMessenger` | 继承 `IMessenger` | 带 UI 线程自动调度的信使 |
| 扩展方法 | `Register<T>(recipient, handler, mode?)` | 注册 handler，`mode` 默认 `UIThread` |
| | `Send<T>(message)` | 发送，使用与 Register 一致的默认 token |

`DispatchMode`：`UIThread`（默认，handler 自动切 UI 线程）/ `PublisherThread`（在发送方线程直接执行，无调度开销）。

```csharp
public class DataViewModel
{
    private readonly IDispatcherMessenger _messenger;
    public DataViewModel(IDispatcherMessenger messenger) => _messenger = messenger;

    // 后台线程发送 → handler 自动在 UI 线程执行
    public void OnDataReceived(float value)
        => _messenger.Send(new DataUpdatedMessage(value));

    // 注册接收：可直接改绑定属性，无需 Dispatcher.Invoke
    public void Subscribe() => _messenger.Register<DataUpdatedMessage>(this,
        (r, m) => Value = m.Value, DispatchMode.UIThread);
}

public record DataUpdatedMessage(float Value);

// 需要手动调度时注入 IUIDispatcher
await dispatcher.InvokeAsync(() => Text = "更新");
```

> ⚠️ **必须用注入的 `IDispatcherMessenger`**，不能用 `WeakReferenceMessenger.Default`，否则 handler 不会自动切 UI 线程；`Send` 也用配套扩展方法，保证 token 一致。

---

# 三、源码生成器

框架含一个 Roslyn 增量生成器，编译期产出注册代码，**消除手动注册样板**。命名空间均为 `RJi.Mvvm.Wpf`。

> ⚠️ net48 需先按[安装](#安装)转为 SDK 风格项目，否则生成器不生效。

## 注册步骤

1. 在类上打特性（下方 16 个）
2. `ConfigureServices` 中调用一次 `AddGeneratedRegistrations()`（需 `using RJi.Mvvm.Wpf.IoC;`）

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.AddGeneratedRegistrations();   // 一行注册所有带特性的类
}
```

> `AddGeneratedRegistrations()` 内部展开为对应的 `AddViewToNavigation` / `AddViewToDialog` / `AddDialogWindow` / `services.AddXxx` 调用，与手动注册完全等价，可混用。

## 视图特性

| 特性 | 构造参数 | 命名参数 | 默认 key |
| ---- | -------- | -------- | -------- |
| `[NavigationTarget]` | `viewType`（可选，显式指定 View） | `Key`（可选） | `{命名空间末段}.{View类型名}` |
| `[DialogTarget]` | 同上 | 同上 | 同上 |
| `[DialogWindow]` | 无 | `Key`（可选） | `{命名空间末段}.{Window类型名}` |

```csharp
[NavigationTarget]                                       // View 按约定查找，Key 用默认
public partial class HomeVM : ObservableObject { }

[NavigationTarget(Key = "home")]                         // 自定义 Key
public partial class AboutVM : ObservableObject { }

[NavigationTarget(typeof(SpecialView))]                  // 显式指定 View 类型
public partial class SpecialVM : ObservableObject { }

[NavigationTarget(typeof(OtherView), Key = "other")]     // 两者都指定
public partial class OtherVM : ObservableObject { }

[DialogTarget]                                           // 对话框视图（VM 需实现 IDialogLifecycle）
public partial class ConfirmVM : IDialogLifecycle { }

[DialogWindow]                                           // 自定义对话框窗口
public partial class MyDialogWindow { }

[DialogWindow(Key = "popup")]                            // 带 Key，可注册多个窗口
public partial class PopupWindow { }
```

**生成的等价代码**（均在 `AddGeneratedRegistrations()` 内）：

```csharp
services.AddViewToNavigation<Views.Home, ViewModels.HomeVM>();
services.AddViewToNavigation<Views.About, ViewModels.AboutVM>("home");
services.AddViewToNavigation<Views.SpecialView, ViewModels.SpecialVM>();
services.AddViewToNavigation<Views.OtherView, ViewModels.OtherVM>("other");
services.AddViewToDialog<Views.Confirm, ViewModels.ConfirmVM>();
services.AddDialogWindow<Views.MyDialogWindow>();
services.AddDialogWindow<Views.PopupWindow>("popup");
```

> **命名约定**：未指定 View 类型时，要求 ViewModel 类名以 `ViewModel` 结尾（如 `HomeViewModel` → `Home`），在 `.Views` 命名空间查找 `{基名}` 或 `{基名}View`（如 `Views.Home`、`Views.HomeView`）。找不到时产生编译错误 `RJI001` 并跳过该注册——请检查命名或显式传 `viewType`。

## DI 特性（12 个）

三种生命周期 × 四种注册方式，构造签名统一，仅方法名不同。

| 特性 | 构造重载 | 生成的调用 |
| ---- | -------- | ---------- |
| `[AddSingleton]` | `()` / `(serviceType)` / `(serviceType, implType)` | `AddSingleton<T>()` 或 `AddSingleton<TService,TImpl>()` |
| `[AddScoped]` | 同上 | `AddScoped<...>` |
| `[AddTransient]` | 同上 | `AddTransient<...>` |
| `[TryAddSingleton]` | 同上 | `TryAddSingleton<...>`（已注册则跳过） |
| `[TryAddScoped]` / `[TryAddTransient]` | 同上 | 同上模式 |
| `[AddKeyedSingleton]` | `(key)` / `(serviceType, key)` / `(serviceType, implType, key)` | `AddKeyedSingleton<...>(key)` |
| `[AddKeyedScoped]` / `[AddKeyedTransient]` | 同上 | 同上模式 |
| `[TryAddKeyedSingleton]` | 同上 | `TryAddKeyedSingleton<...>(key)` |
| `[TryAddKeyedScoped]` / `[TryAddKeyedTransient]` | 同上 | 同上模式 |

```csharp
[AddSingleton(typeof(IMyService))]                        // 服务类型=接口，实现=标注类
internal class MyService : IMyService { }

[AddScoped(typeof(IMyService), typeof(OtherService))]     // 显式指定实现类型
internal class Marker { }

[TryAddTransient]                                         // 注册类自身，已注册则跳过
internal class Helper { }

[AddKeyedSingleton("backup")]                             // 键控：仅指定 key
internal class BackupService { }

[AddKeyedSingleton(typeof(IMyService), "primary")]        // 键控：接口 + key
internal class PrimaryService : IMyService { }

[AddKeyedTransient(typeof(IMyService), typeof(OtherService), "second")]  // 键控：接口 + 实现 + key
internal class SecondMarker { }
```

**生成的等价代码：**

```csharp
services.AddSingleton<IMyService, MyService>();
services.AddScoped<IMyService, OtherService>();
services.TryAddTransient<Helper>();
services.AddKeyedSingleton<BackupService>("backup");
services.AddKeyedSingleton<IMyService, PrimaryService>("primary");
services.AddKeyedTransient<IMyService, OtherService>("second");
```

> `TryAdd*` 系列仅在当前服务类型尚未注册时生效；`*Keyed*` 系列用 key 区分同一服务类型的多个实现。新版 .NET 8 支持键控服务；net48 需确认 MSDI 版本支持。

## ViewModelLocator

用 `[ViewModelLocator]` 标记 `partial class`，生成器为所有已注册的 ViewModel 生成强类型属性。

- **收集范围**：视图特性注册的 ViewModel + DI 特性中**类名以 `ViewModel` 结尾**的实现类型，去重
- **带 Key 的注册**：属性名追加 `_` + key（非法字符替换为 `_`）

```csharp
[ViewModelLocator]
internal partial class VmLocator { }
```

**生成代码：**

```csharp
internal partial class VmLocator
{
    private VmLocator() { }
    public static VmLocator Instance { get; } = new VmLocator();

    public HomeViewModel HomeViewModel =>
        Ioc.Default.GetRequiredService<HomeViewModel>();
    public ConfirmViewModel ConfirmViewModel =>
        Ioc.Default.GetRequiredService<ConfirmViewModel>();
    public SettingsViewModel SettingsViewModel_home =>    // 带 Key 的注册追加后缀
        Ioc.Default.GetRequiredService<SettingsViewModel>();
}
```

**用法：**

```csharp
// 代码
var vm = VmLocator.Instance.HomeViewModel;

// XAML（纯声明式）
<UserControl.DataContext>
    <Binding Source="{x:Static local:VmLocator.Instance}" Path="HomeViewModel"/>
</UserControl.DataContext>

// 或 code-behind
public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        DataContext = VmLocator.Instance.HomeViewModel;
    }
}
```

---

# 四、重要说明

### 视图缓存与资源释放

- `KeepAlive = true` + `ShouldReuseInstance` 返回 `true` 时复用实例，避免重复初始化。
- 缓存采用 LRU，容量满时驱逐最久未用实例。
- 实现 `IDisposable` 的 ViewModel 在驱逐时自动 `Dispose()`。

```csharp
public class MyViewModel : ObservableObject, INavigationLifecycle, IDisposable
{
    public void Dispose() => WeakReferenceMessenger.Default.UnregisterAll(this);  // 防止订阅泄漏
}
```

### 信使与默认 token

框架信使内部使用统一 `MessengerToken`，`Register<T>` / `Send<T>` 扩展方法共用它。**不要混用** `WeakReferenceMessenger.Default` 与注入的 `IDispatcherMessenger`，否则消息收不到。

---

# 五、异常处理

| 异常 | 说明 |
| ---- | ---- |
| `NavigationException` | 导航异常基类（`Status` / `NavigationContext`） |
| `ViewNotFoundException` | 视图未注册 |
| `ViewZoneNotFoundException` | 视图区域未找到 |
| `ViewModelNotFoundException` | 视图键对应的 ViewModel 未注册 |
| `ViewInitializationException` | 视图初始化失败 |
| `ViewZoneAlreadyRegisteredException` | 区域重复注册 |
| `NavigationCanceledException` | 用户取消导航 |
| `DialogException` | 对话框异常基类 |
| `DialogViewNotFoundException` | 对话框视图未注册 |
| `DialogWindowNotFoundException` | 自定义窗口未注册 |
| `DialogWindowContentException` | 视图类型为 `Window`，不能作为对话框内容 |
| `DialogViewTypeNotSupportedException` | 视图类型不是 `FrameworkElement` |
| `DialogLifecycleException` | ViewModel 缺少 `IDialogLifecycle` |

```csharp
try
{
    nav.NavigateTo("Main", "NonExistentView", null, null);
}
catch (ViewNotFoundException ex)       { Console.WriteLine($"视图未注册: {ex.ViewKey}"); }
catch (ViewZoneNotFoundException ex)   { Console.WriteLine($"区域未找到: {ex.ViewZoneName}"); }
catch (NavigationCanceledException)    { /* 用户取消 */ }
catch (NavigationException ex)         { Console.WriteLine($"导航失败: {ex.Message}"); }

try
{
    dialog.ShowDialog("MissingDialog", null, null);
}
catch (DialogViewNotFoundException ex) { Console.WriteLine($"对话框未注册: {ex.ViewKey}"); }
catch (DialogLifecycleException ex)    { Console.WriteLine($"缺少 IDialogLifecycle: {ex.DataContextType}"); }
catch (DialogException ex)             { Console.WriteLine($"对话框失败: {ex.Message}"); }
```

> ⚠️ 子类异常要放在基类 `NavigationException` / `DialogException` **之前**捕获，否则会被基类吞掉。

## 许可证

MIT License
