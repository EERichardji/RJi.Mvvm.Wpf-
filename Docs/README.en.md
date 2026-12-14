# RJi.Mvvm.Wpf

[简体中文](README.zh.md)

> A lightweight WPF MVVM framework built on `CommunityToolkit.Mvvm` + `Microsoft.Extensions.DependencyInjection`, targeting .NET 8.0 / .NET Framework 4.8 for small-to-medium projects (especially industrial HMI apps).

It uses `ContentControl` zone switching — one view per zone at a time — with View–ViewModel registered explicitly at startup (**zero runtime reflection**).

## Installation

```bash
dotnet add package RJi.Mvvm.Wpf
```

- **Targets**: .NET 8.0 (recommended) / .NET Framework 4.8
- **Dependencies**: `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection` (transitive)

> ⚠️ **net48 requires an SDK-style project**: all source generators here (CT.Mvvm and framework attributes) need C# 8.0+ and NuGet analyzer auto-loading, which the legacy `packages.config` + old csproj cannot provide. Clear the `.csproj` with the skeleton below, delete `packages.config`, then rebuild. net8.0 needs no action.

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

## Quick Start

### App.xaml

Use `RJiApplication` as the root and **remove `StartupUri`** (otherwise a second window opens). One namespace declaration is enough:

```xml
<rj:RJiApplication x:Class="MyApp.App"
                   xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   xmlns:rj="http://rji.mvvm.wpf/views">
    <rj:RJiApplication.Resources>
        <!-- Application resources -->
    </rj:RJiApplication.Resources>
</rj:RJiApplication>
```

### App.xaml.cs

```csharp
using RJi.Mvvm.Wpf;              // RJiApplication
using RJi.Mvvm.Wpf.IoC;          // registration extensions
using Microsoft.Extensions.DependencyInjection;

public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddViewToNavigation<HomeView, HomeViewModel>();        // register a view
        services.AddGeneratedRegistrations();                           // apply generators (see Source Generators)
    }

    protected override Window CreateShell() => new MainWindow();        // shell window
}
```

### MainWindow.xaml — define a zone

```xml
<!-- Only ContentControl can host a view zone -->
<ContentControl rj:ViewZone.Name="Main" />
```

### Navigate

```csharp
var nav = ServiceProvider.GetRequiredService<INavigationService>();
nav.NavigateTo("Main", "Views.Home");   // zone name + view key
```

---

# 1. Registration

Two approaches, both mixable. **Manual** suits a few views or custom lifetimes; **generator** removes boilerplate when you have many views.

## Manual registration

Namespace `RJi.Mvvm.Wpf.IoC`, called inside `ConfigureServices`:

| Method | Constraints | Description |
| ------ | ----------- | ----------- |
| `AddViewToNavigation<TView,TViewModel>(key?)` | `TView : UserControl`, `TViewModel : class` | Register navigation view + ViewModel |
| `AddViewToDialog<TView,TViewModel>(key?)` | `TView : UserControl`, `TViewModel : class, IDialogLifecycle` | Register dialog view + ViewModel |
| `AddDialogWindow<TWindow>(key?)` | `TWindow : Window, IDialogWindow` | Register custom dialog window |

```csharp
services.AddViewToNavigation<HomeView, HomeViewModel>();              // default key: Views.HomeView
services.AddViewToNavigation<SettingsView, SettingsVM>("settings");   // custom key
services.AddViewToDialog<ConfirmView, ConfirmVM>();                   // VM must implement IDialogLifecycle
services.AddDialogWindow<MyDialogWindow>();                           // custom window
services.AddDialogWindow<PopupWindow>("popup");                       // keyed, multiple windows allowed
```

> **Default key rule**: `{view namespace last segment}.{view type name}`, e.g. `Views.HomeView`. Navigation/dialog views support only `UserControl` and `ContentControl`, not `Window` / `Page`.

## Generator registration

Annotate classes, then call `AddGeneratedRegistrations()` once in `ConfigureServices`. See [Source Generators](#3-source-generators).

```csharp
[NavigationTarget]
public partial class HomeViewModel : ObservableObject { }

protected override void ConfigureServices(IServiceCollection services)
{
    services.AddGeneratedRegistrations();   // registers all annotated classes (requires using RJi.Mvvm.Wpf.IoC;)
}
```

> **General rules**:
>
> - **Key conflicts**: different view types under the same key throw `InvalidOperationException`; duplicate registration of the same view type is ignored.
> - **DataContext priority**: if the View already has a `DataContext` (XAML or code), the registered ViewModel is not used — supports View-First.
> - **Lifetime**: views registered via extensions are transient; for Singleton / Scoped, register manually in the container — **order does not matter**.

---

# 2. API Overview

## RJiApplication

| Member | Type | Description |
| ------ | ---- | ----------- |
| `ServiceProvider` | property `IServiceProvider` | Global container (i.e. `Ioc.Default`) |
| `ConfigureServices` | abstract | Register application services, must implement |
| `CreateShell` | abstract | Create the shell window, must implement |
| `ConfigureDefaultServices` | virtual | Register default services (messenger / dialog / navigation) |
| `Initialize` / `InitializeShell` | virtual | Initialize container and shell |
| `OnInitialized` / `OnStartup` / `OnExit` | virtual | Lifecycle hooks |

```csharp
public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        // Default services registered by ConfigureDefaultServices, inject directly:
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
        // cleanup
        base.OnExit(e);
    }
}
```

---

## ViewZone (XAML attached property)

| Attached property | Type | Description |
| ----------------- | ---- | ----------- |
| `rj:ViewZone.Name` | `string` | Mark a `ContentControl` as a named view zone |

```xml
<!-- Only ContentControl is supported; other controls throw ViewInitializationException -->
<ContentControl rj:ViewZone.Name="Main" />
```

> Zones register on `Loaded` and unregister on `Unloaded`; registering the same name twice throws `ViewZoneAlreadyRegisteredException`.

---

## INavigationService

| Method | Description |
| ------ | ----------- |
| `NavigateTo(zone, key, parameters, callback)` | Core signature |
| `SetInitialView(zone, key, parameters)` | Set initial view: skips confirmation, no history, no OnNavigationExit |
| `NavigateTo(zone, key)` | Convenience: no parameters, no callback |
| `NavigateTo(zone, key, parameters)` | Convenience: parameters, no callback |
| `NavigateTo(zone, key, callback)` | Convenience: no parameters, callback |
| `SetInitialView(zone, key)` | Convenience: no parameters |

```csharp
INavigationService nav = ServiceProvider.GetRequiredService<INavigationService>();

nav.NavigateTo("Main", "Views.Home");                              // simplest: zone + view key

// Full signature: parameters + callback
nav.NavigateTo(
    "Main",                                          // target zone
    "Views.Detail",                                  // target view key
    new NavigationParameters { { "userId", 123 } },  // parameters
    result =>                                        // completion callback
    {
        if (result.Status == NavigationStatus.SuccessWithHistory)
            result.Context.History?.GoBack();        // get history from result
    });

nav.SetInitialView("Main", "Views.Home");            // initial view at startup
```

> The 4 `NavigateTo` / 2 `SetInitialView` overloads only omit parameters or callbacks — behavior matches the full signature (**null when omitted, callback not invoked**). Errors: see [Exception Handling](#5-exception-handling).

---

## NavigationParameters

Extends `Dictionary<string, object>` with generic access and query-string construction.

| Member | Description |
| ------ | ----------- |
| `NavigationParameters()` | Empty collection |
| `NavigationParameters("id=1&name=Test")` | Build from query string |
| `GetValue<T>(key)` | Get value; `default` if missing or wrong type |
| `TryGetValue<T>(key, out value)` | Safe get, returns success flag |

```csharp
var p = new NavigationParameters { { "id", 1 }, { "name", "Test" } };  // dictionary initializer
var p2 = new NavigationParameters("id=1&name=Test");                   // query string (string values)

int? id = p.GetValue<int>("id");                                      // typed get
if (p.TryGetValue<string>("name", out var name))
    Console.WriteLine(name);
```

> ⚠️ Query-string values are all strings, so `GetValue<int>` returns `default`; use the dictionary initializer for typed values.

**NavigationContext / NavigationResult / NavigationStatus:**

| Type | Members |
| ---- | ------- |
| `NavigationContext` | `ViewZoneName`, `ViewKey`, `Parameters`, `History` |
| `NavigationResult` | `Status`, `Context`, `Exception`, `ErrorMessage` |
| `NavigationStatus` | `Success`, `SuccessWithHistory`, `ViewNotFound`, `ViewZoneNotFound`, `Canceled`, `InvalidContentHost`, `ViewInitializationFailed` |

```csharp
// NavigationContext is created by the framework and passed to lifecycle methods / callbacks
public void OnNavigationEnter(NavigationContext ctx)
{
    string zone = ctx.ViewZoneName;                       // target zone
    int id = ctx.Parameters?.GetValue<int>("id") ?? 0;    // parameters
    ctx.History?.Clear();                                 // history service
}

// NavigationResult is received by the callback
nav.NavigateTo("Main", "Views.A", null, result =>
{
    if (result.Status == NavigationStatus.ViewNotFound)
        Console.WriteLine(result.ErrorMessage);           // error message
});
```

> `NavigationHistoryEntry`: `ViewZoneName`, `ViewKey`, `Parameters`, `Timestamp`.

---

## Navigation lifecycle interfaces

Three interfaces, implement any combination as needed.

| Interface | Member | Description |
| --------- | ------ | ----------- |
| `INavigationLifecycle` | `bool KeepAlive` | `true` keeps the instance after leaving (default false) |
| | `bool ShouldReuseInstance(ctx)` | Whether to reuse an existing instance |
| | `void OnNavigationEnter(ctx)` | Called on entering |
| | `void OnNavigationExit(ctx)` | Called on leaving |
| `IConfirmNavigationRequest` | `void ConfirmNavigationRequest(ctx, Action<bool> callback)` | Confirm before leaving; `true` allows, `false` cancels |
| `IHistoryRecordable` | `bool RecordInHistory` | Whether to record this navigation in history |

```csharp
public class DetailViewModel : ObservableObject,
    INavigationLifecycle, IConfirmNavigationRequest, IHistoryRecordable
{
    public bool KeepAlive => true;                                    // cache instance
    public bool RecordInHistory => true;                              // record in history

    public bool ShouldReuseInstance(NavigationContext ctx) => true;

    public void OnNavigationEnter(NavigationContext ctx) { }          // initialize
    public void OnNavigationExit(NavigationContext ctx) { }           // clean up

    // Async confirmation: show dialog, then report result (true=allow, false=cancel)
    public void ConfirmNavigationRequest(NavigationContext ctx, Action<bool> callback)
        => dialog.ShowDialog("Confirm", null,
            r => callback(r.Result == ButtonResult.Yes));
}
```

> A ViewModel implementing `IDisposable` is disposed automatically when evicted from cache (`KeepAlive=false` + leave, LRU full, or zone unloaded) — unregister messenger subscriptions and stop timers here.

---

## INavigationHistory

| Member | Description |
| ------ | ----------- |
| `CanGoBack` / `CanGoForward` | Whether back / forward is available |
| `BackStack` | Back-stack entries (earliest → current) |
| `CurrentEntry` | Current entry, null if empty |
| `GoBack()` / `GoForward()` | Navigate back / forward, throws if unavailable |
| `Clear()` | Clear all history |

```csharp
nav.NavigateTo("Main", "Views.A", null, result =>
{
    var history = result.Context.History;
    if (history is { CanGoBack: true }) history.GoBack();             // check first
    if (history is { CanGoForward: true }) history.GoForward();

    foreach (var e in history?.BackStack ?? Enumerable.Empty<NavigationHistoryEntry>())
        Console.WriteLine($"{e.ViewKey} @ {e.Timestamp:HH:mm:ss}");

    history?.Clear();                                                // e.g. on logout
});
```

> ⚠️ `GoBack()` / `GoForward()` throw when `CanGoXxx == false` — check first.

---

## IDialogService

| Method | Description |
| ------ | ----------- |
| `Show(viewKey, parameters, callback, windowKey)` | Show non-modal dialog |
| `ShowDialog(viewKey, parameters, callback, windowKey)` | Show modal dialog (blocks UI) |

```csharp
IDialogService dialog = ServiceProvider.GetRequiredService<IDialogService>();

dialog.Show("Settings", new DialogParameters { { "tab", "general" } },
    result => { /* closed callback */ });                    // non-modal

dialog.ShowDialog("Confirm",                                 // modal
    new DialogParameters { { "message", "Delete?" } },        // parameters
    result =>
    {
        if (result.Result == ButtonResult.Yes) { /* confirmed */ }
    },
    windowKey: "popup");                                      // custom window (optional)
```

> `Show` / `ShowDialog` each have 8 convenience overloads that omit parameters, callback, or `windowKey` (e.g. `Show("Settings")`, `Show("Settings", callback)`) — behavior matches the full signature. **Dialog ViewModels must implement `IDialogLifecycle`**, otherwise `DialogLifecycleException` is thrown.

---

## IDialogLifecycle

| Member | Description |
| ------ | ----------- |
| `event Action<DialogResult> RequestClose` | ViewModel raises it to request close, carrying a result |
| `bool CanCloseDialog()` | Whether closing is allowed |
| `void OnDialogOpening(DialogParameters)` | Called on open with parameters |
| `void OnDialogClosed()` | Called after close, clean up |

```csharp
public partial class ConfirmVM : ObservableObject, IDialogLifecycle
{
    [ObservableProperty] private string _message = "";

    public event Action<DialogResult> RequestClose = delegate { };

    public bool CanCloseDialog() => true;

    public void OnDialogOpening(DialogParameters p)
        => Message = p.GetValue<string>("message") ?? "";              // read incoming parameters

    public void OnDialogClosed() { }                                   // clean up

    private void Confirm() => RequestClose(new DialogResult(ButtonResult.Yes));  // request close with result
    private void Cancel()  => RequestClose(new DialogResult(ButtonResult.No));
}
```

**ButtonResult / DialogResult / DialogParameters:**

| Type | Members |
| ---- | ------- |
| `ButtonResult` | `None`, `OK`, `Cancel`, `Yes`, `No` |
| `DialogResult` | `Result` (ButtonResult), `Parameters` (DialogParameters?) |
| `DialogParameters` | Same as `NavigationParameters`: `GetValue<T>` / `TryGetValue<T>` / query-string constructor |

```csharp
var result = new DialogResult(ButtonResult.OK,                         // button result
    new DialogParameters { { "file", "a.txt" } });                     // return parameters
RequestClose?.Invoke(result);
```

---

## IDialogWindow

A custom window must **inherit `Window` and implement `IDialogWindow`**. The framework ships a default `DialogWindow`; custom windows are usually unnecessary.

| Member | Description |
| ------ | ----------- |
| `DataContext` / `Content` / `Owner` / `Style` | Content properties |
| `DialogResult` | WPF standard result (`bool?`) |
| `Result` | Framework result (`DialogResult?`) |
| `WindowStartupLocation` | Startup location |
| `Closed` / `Closing` / `Loaded` | Window events |
| `Show()` / `ShowDialog()` / `Close()` | Window behaviors |

```csharp
public partial class MyDialogWindow : Window, IDialogWindow
{
    public MyDialogWindow() => InitializeComponent();
    public DialogResult? Result { get; set; }                          // must implement
}

services.AddDialogWindow<MyDialogWindow>();                            // register, then select via windowKey
```

---

## Dialog attached properties (XAML)

Set on the **dialog content view (UserControl)**; `DialogService` reads them and applies them to the window — works for both default and custom windows.

| Attached property | Type | Description |
| ----------------- | ---- | ----------- |
| `rj:Dialog.WindowStyle` | `Style` | Window style (supports inline definition) |
| `rj:Dialog.WindowStartupLocation` | `WindowStartupLocation` | Startup location, default `CenterOwner` |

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
    <!-- content -->
</UserControl>
```

> Built on standard WPF dependency properties; theoretically compatible with MaterialDesignThemes / MahApps.Metro / HandyControl — verify with a real test.

---

## IUIDispatcher / IDispatcherMessenger

| Interface | Member | Description |
| --------- | ------ | ----------- |
| `IUIDispatcher` | `Invoke(action, priority?)` | Synchronously dispatch to UI thread (inline if already there) |
| | `Task InvokeAsync(action, priority?)` | Asynchronously dispatch to UI thread |
| | `bool CheckAccess()` | Whether current thread is the UI thread |
| `IDispatcherMessenger` | extends `IMessenger` | Messenger with automatic UI-thread dispatch |
| extensions | `Register<T>(recipient, handler, mode?)` | Register handler, `mode` defaults to `UIThread` |
| | `Send<T>(message)` | Send using the same default token as Register |

`DispatchMode`: `UIThread` (default, handler auto-dispatched to UI thread) / `PublisherThread` (runs on sender's thread with no dispatch overhead).

```csharp
public class DataViewModel
{
    private readonly IDispatcherMessenger _messenger;
    public DataViewModel(IDispatcherMessenger messenger) => _messenger = messenger;

    // Send from a background thread → handler automatically runs on UI thread
    public void OnDataReceived(float value)
        => _messenger.Send(new DataUpdatedMessage(value));

    // Register: can update bound properties directly, no Dispatcher.Invoke needed
    public void Subscribe() => _messenger.Register<DataUpdatedMessage>(this,
        (r, m) => Value = m.Value, DispatchMode.UIThread);
}

public record DataUpdatedMessage(float Value);

// Manual dispatch when needed
await dispatcher.InvokeAsync(() => Text = "Updated");
```

> ⚠️ **Use the injected `IDispatcherMessenger`**, not `WeakReferenceMessenger.Default` — otherwise handlers won't switch to the UI thread. Use the companion `Send` extension too, so the token matches.

---

# 3. Source Generators

A Roslyn incremental generator emits registration code at compile time, **removing manual registration boilerplate**. All attributes are in namespace `RJi.Mvvm.Wpf`.

> ⚠️ net48 must be converted to an SDK-style project first (see [Installation](#installation)), otherwise the generators won't run.

## Registration steps

1. Annotate classes with the attributes below (all 16 listed)
2. Call `AddGeneratedRegistrations()` once in `ConfigureServices` (requires `using RJi.Mvvm.Wpf.IoC;`)

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.AddGeneratedRegistrations();   // one line registers all annotated classes
}
```

> Internally `AddGeneratedRegistrations()` expands to the corresponding `AddViewToNavigation` / `AddViewToDialog` / `AddDialogWindow` / `services.AddXxx` calls — fully equivalent to manual registration, and the two can be mixed.

## View attributes

| Attribute | Constructor params | Named param | Default key |
| --------- | ------------------ | ----------- | ----------- |
| `[NavigationTarget]` | `viewType` (optional, explicit View) | `Key` (optional) | `{namespace last segment}.{View type name}` |
| `[DialogTarget]` | same | same | same |
| `[DialogWindow]` | none | `Key` (optional) | `{namespace last segment}.{Window type name}` |

```csharp
[NavigationTarget]                                       // View by convention, default Key
public partial class HomeVM : ObservableObject { }

[NavigationTarget(Key = "home")]                         // custom Key
public partial class AboutVM : ObservableObject { }

[NavigationTarget(typeof(SpecialView))]                  // explicit View type
public partial class SpecialVM : ObservableObject { }

[NavigationTarget(typeof(OtherView), Key = "other")]     // both specified
public partial class OtherVM : ObservableObject { }

[DialogTarget]                                           // dialog view (VM must implement IDialogLifecycle)
public partial class ConfirmVM : IDialogLifecycle { }

[DialogWindow]                                           // custom dialog window
public partial class MyDialogWindow { }

[DialogWindow(Key = "popup")]                            // keyed, multiple windows allowed
public partial class PopupWindow { }
```

**Generated equivalent code** (all inside `AddGeneratedRegistrations()`):

```csharp
services.AddViewToNavigation<Views.Home, ViewModels.HomeVM>();
services.AddViewToNavigation<Views.About, ViewModels.AboutVM>("home");
services.AddViewToNavigation<Views.SpecialView, ViewModels.SpecialVM>();
services.AddViewToNavigation<Views.OtherView, ViewModels.OtherVM>("other");
services.AddViewToDialog<Views.Confirm, ViewModels.ConfirmVM>();
services.AddDialogWindow<Views.MyDialogWindow>();
services.AddDialogWindow<Views.PopupWindow>("popup");
```

> **Naming convention**: when no View type is given, the ViewModel class name must end with `ViewModel` (e.g. `HomeViewModel` → `Home`); it searches the `.Views` namespace for `{baseName}` or `{baseName}View` (e.g. `Views.Home`, `Views.HomeView`). If not found, compile error `RJI001` is emitted and the registration is skipped — check naming or pass `viewType` explicitly.

## DI attributes (12)

Three lifetimes × four registration styles, with uniform constructor signatures — only the method name differs.

| Attribute | Constructor overloads | Generated call |
| --------- | --------------------- | -------------- |
| `[AddSingleton]` | `()` / `(serviceType)` / `(serviceType, implType)` | `AddSingleton<T>()` or `AddSingleton<TService,TImpl>()` |
| `[AddScoped]` | same | `AddScoped<...>` |
| `[AddTransient]` | same | `AddTransient<...>` |
| `[TryAddSingleton]` | same | `TryAddSingleton<...>` (skip if registered) |
| `[TryAddScoped]` / `[TryAddTransient]` | same | same pattern |
| `[AddKeyedSingleton]` | `(key)` / `(serviceType, key)` / `(serviceType, implType, key)` | `AddKeyedSingleton<...>(key)` |
| `[AddKeyedScoped]` / `[AddKeyedTransient]` | same | same pattern |
| `[TryAddKeyedSingleton]` | same | `TryAddKeyedSingleton<...>(key)` |
| `[TryAddKeyedScoped]` / `[TryAddKeyedTransient]` | same | same pattern |

```csharp
[AddSingleton(typeof(IMyService))]                        // service type = interface, impl = annotated class
internal class MyService : IMyService { }

[AddScoped(typeof(IMyService), typeof(OtherService))]     // explicit implementation type
internal class Marker { }

[TryAddTransient]                                         // register self, skip if registered
internal class Helper { }

[AddKeyedSingleton("backup")]                             // keyed: key only
internal class BackupService { }

[AddKeyedSingleton(typeof(IMyService), "primary")]        // keyed: interface + key
internal class PrimaryService : IMyService { }

[AddKeyedTransient(typeof(IMyService), typeof(OtherService), "second")]  // keyed: interface + impl + key
internal class SecondMarker { }
```

**Generated equivalent code:**

```csharp
services.AddSingleton<IMyService, MyService>();
services.AddScoped<IMyService, OtherService>();
services.TryAddTransient<Helper>();
services.AddKeyedSingleton<BackupService>("backup");
services.AddKeyedSingleton<IMyService, PrimaryService>("primary");
services.AddKeyedTransient<IMyService, OtherService>("second");
```

> `TryAdd*` only takes effect when the service type is not yet registered; `*Keyed*` variants distinguish multiple implementations of the same service type by key. Keyed services require a recent MSDI version (net48: verify support).

## ViewModelLocator

Mark a `partial class` with `[ViewModelLocator]` to generate strongly-typed properties for all registered ViewModels.

- **Collection**: ViewModels from view attributes + DI registrations whose **implementation class name ends with `ViewModel`**, deduplicated
- **Keyed registrations**: property name appends `_` + key (invalid chars replaced with `_`)

```csharp
[ViewModelLocator]
internal partial class VmLocator { }
```

**Generated code:**

```csharp
internal partial class VmLocator
{
    private VmLocator() { }
    public static VmLocator Instance { get; } = new VmLocator();

    public HomeViewModel HomeViewModel =>
        Ioc.Default.GetRequiredService<HomeViewModel>();
    public ConfirmViewModel ConfirmViewModel =>
        Ioc.Default.GetRequiredService<ConfirmViewModel>();
    public SettingsViewModel SettingsViewModel_home =>    // keyed registration appends suffix
        Ioc.Default.GetRequiredService<SettingsViewModel>();
}
```

**Usage:**

```csharp
// In code
var vm = VmLocator.Instance.HomeViewModel;

// In XAML (declarative)
<UserControl.DataContext>
    <Binding Source="{x:Static local:VmLocator.Instance}" Path="HomeViewModel"/>
</UserControl.DataContext>

// Or in code-behind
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

# 4. Important Notes

### View caching and cleanup

- `KeepAlive = true` with `ShouldReuseInstance` returning `true` reuses the instance, avoiding re-initialization.
- Cache uses LRU; the least-recently-used instance is evicted when full.
- ViewModels implementing `IDisposable` are disposed on eviction.

```csharp
public class MyViewModel : ObservableObject, INavigationLifecycle, IDisposable
{
    public void Dispose() => WeakReferenceMessenger.Default.UnregisterAll(this);  // avoid subscription leaks
}
```

### Messenger and default token

The framework messenger uses a shared `MessengerToken` used by the `Register<T>` / `Send<T>` extensions. **Do not mix** `WeakReferenceMessenger.Default` with the injected `IDispatcherMessenger` — messages won't arrive.

---

# 5. Exception Handling

| Exception | Description |
| --------- | ----------- |
| `NavigationException` | Navigation base exception (`Status` / `NavigationContext`) |
| `ViewNotFoundException` | View not registered |
| `ViewZoneNotFoundException` | View zone not found |
| `ViewModelNotFoundException` | ViewModel not registered for the view key |
| `ViewInitializationException` | View initialization failed |
| `ViewZoneAlreadyRegisteredException` | Zone registered twice |
| `NavigationCanceledException` | Navigation canceled by user |
| `DialogException` | Dialog base exception |
| `DialogViewNotFoundException` | Dialog view not registered |
| `DialogWindowNotFoundException` | Custom window not registered |
| `DialogWindowContentException` | View type is `Window`, cannot be dialog content |
| `DialogViewTypeNotSupportedException` | View type is not a `FrameworkElement` |
| `DialogLifecycleException` | ViewModel missing `IDialogLifecycle` |

```csharp
try
{
    nav.NavigateTo("Main", "NonExistentView", null, null);
}
catch (ViewNotFoundException ex)        { Console.WriteLine($"View not registered: {ex.ViewKey}"); }
catch (ViewZoneNotFoundException ex)    { Console.WriteLine($"Zone not found: {ex.ViewZoneName}"); }
catch (NavigationCanceledException)     { /* canceled by user */ }
catch (NavigationException ex)          { Console.WriteLine($"Navigation failed: {ex.Message}"); }

try
{
    dialog.ShowDialog("MissingDialog", null, null);
}
catch (DialogViewNotFoundException ex)  { Console.WriteLine($"Dialog not registered: {ex.ViewKey}"); }
catch (DialogLifecycleException ex)     { Console.WriteLine($"Missing IDialogLifecycle: {ex.DataContextType}"); }
catch (DialogException ex)              { Console.WriteLine($"Dialog failed: {ex.Message}"); }
```

> ⚠️ Catch derived exceptions **before** the base `NavigationException` / `DialogException`, otherwise they'll be swallowed.

## License

MIT License
