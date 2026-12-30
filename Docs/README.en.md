# RJi.Mvvm.Wpf

[简体中文](README.zh.md)

> A lightweight WPF MVVM framework built on `CommunityToolkit.Mvvm` + `Microsoft.Extensions.DependencyInjection`, targeting .NET 8.0 / .NET Framework 4.8 for small-to-medium projects (especially industrial HMI apps). The framework hosts views in **named view zones**: `ContentControl` for single-view switching, `TabControl` for tabs, and `ItemsControl` for multiple simultaneously active views. All hosts share one navigation model. View–ViewModel pairs are registered explicitly at startup. Navigation, dialogs, and messaging all execute on the UI thread.

## Installation and requirements

```bash
dotnet add package RJi.Mvvm.Wpf
```

- **Targets**: .NET 8.0 (recommended) / .NET Framework 4.8
- **Dependencies**: `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection` (transitive)

> ⚠️ For `net48`, use an SDK-style project with `LangVersion` set to enable source generators. net8.0 needs no action.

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

## Quick Start
**App.xaml**: use `RJiApplication` as the root and **remove `StartupUri`**.

```xml
<rji:RJiApplication x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:rji="http://rji.mvvm.wpf/xaml" />
```

**App.xaml.cs**:

```csharp
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.IoC;
using Microsoft.Extensions.DependencyInjection;
public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddViewToNavigation<HomeView, HomeViewModel>();  // navigation view
        services.AddGeneratedRegistrations();  // generator output
    }
    protected override Window CreateShell() => new MainWindow();
}
```

**MainWindow.xaml**: define zones. All hosts use the same attached property.

```xml
<ContentControl rji:ViewZone.Name="Main" />
<TabControl rji:ViewZone.Name="Tabs" />
<ItemsControl rji:ViewZone.Name="Items" />
```

**Navigate**:

```csharp
using RJi.Mvvm.Wpf.Navigation;
var nav = ServiceProvider.GetRequiredService<IViewZoneManager>();
nav.NavigateTo("Main", "Views.Home");  // zone name + view registration key
```

---

# 1. View and ViewModel Registration

## Manually registering views, view models, and windows
`RJi.Mvvm.Wpf.IoC.ServiceCollectionExtensions` provides the registration methods for use in `ConfigureServices`.

| Method | Constraints | Description |
| ------ | ----------- | ----------- |
| `IServiceCollection AddViewToNavigation<TView, TViewModel>(params string[] viewKeys)` | `TView : UserControl`, `TViewModel : class` | Register navigation view + ViewModel |
| `IServiceCollection AddViewToDialog<TView, TViewModel>(string? viewKey = null)` | `TView : UserControl`, `TViewModel : class` | Register dialog view + ViewModel |
| `IServiceCollection AddDialogWindow<TDialogWindow>(string? windowKey = null)` | `TDialogWindow : Window, IDialogWindow` | Register custom dialog window |
| `IServiceCollection LimitNavigationHistory(int maximumEntries)` | — | Bound history entries per zone; at least 1, full history by default |

```csharp
using RJi.Mvvm.Wpf.IoC;
services.AddViewToNavigation<HomeView, HomeViewModel>();  // default key: Views.HomeView
services.AddViewToNavigation<SettingsView, SettingsVM>("settings");  // custom key
services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device.A", "Device.B");
services.AddViewToDialog<ConfirmView, ConfirmVM>();
services.AddViewToDialog<ConfirmView, ConfirmVM>("Dialogs.Confirm");
services.AddDialogWindow<MyDialogWindow>();  // custom window
services.AddDialogWindow<MyDialogWindow>("Windows.Custom");
services.LimitNavigationHistory(100);  // optional
```

Register every full key in `ConfigureServices` before building the provider. `Device.A` and `Device.B` each register the View and ViewModel with Microsoft DI. Pass an array variable when the set of devices comes from configuration:

```csharp
var keys = configuration.GetSection("Devices").Get<string[]>();
services.AddViewToNavigation<DeviceView, DeviceViewModel>(viewKeys: keys);
```

> **Default keys** use `last-namespace-segment.TypeName` (e.g. `Views.HomeView`); a type without a namespace uses its name alone.
>
> **Keys are purpose-isolated**: navigation, dialog content, and window hosts use separate lookups. Navigation and dialogs can both register `"Device"` with different View/ViewModel pairs.
>
> **Duplicate registration**: the same pair under the same key in the same category is idempotent; a different View or ViewModel throws `InvalidOperationException`.
>
> ViewModels are resolved by **type**, not by navigation key; multiple keys sharing a ViewModel type use one registration. The default lifetime is transient. To override it, register by type (e.g. `services.AddSingleton<T>()`). A View with an existing `DataContext` keeps it.

## Attribute-based generated registration
Annotate classes, then call once:

```csharp
services.AddGeneratedRegistrations();  // see "Source Generators"
```

Compared with manual registration (same registered result, can be mixed):

```csharp
// Manual: params accepts 0 / 1 / many keys in one call
services.AddViewToNavigation<DeviceView, DeviceViewModel>();  // default key
services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device.A");  // single key
services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device.A", "Device.B");  // multiple keys in one call
```

The generator places the attribute on the ViewModel: `Key` for one key, `Keys` for several. Both can be specified (all keys are registered, duplicates deduplicated). Omitting both uses the default key, derived from the **View** type as `last-namespace-segment.TypeName`, not the ViewModel type:

```csharp
// No Key: default key is Views.DeviceView (from the View type); navigate with that key
[NavigationTarget(typeof(DeviceView))]
public partial class DeviceViewModel : ObservableObject { }

// Single key "Device.A"
[NavigationTarget(typeof(DeviceView), Key = "Device.A")]
public partial class DeviceViewModel : ObservableObject { }

// Multiple keys
[NavigationTarget(typeof(DeviceView), Keys = new[] { "Device.A", "Device.B" })]
public partial class DeviceViewModel : ObservableObject { }
```

When `typeof` is omitted, the View is found by convention (`DeviceViewModel` → `Device` / `DeviceView`); the default key is still derived from the View type.

## Configuring view model lifetimes (singleton / scoped)
ViewModels are resolved by **type**, not by navigation key. The default is transient, giving each view instance a new model. To share a model or scope it to a view, register the lifetime by type; keyed lifetime registrations have no effect.

**Manual registration**

```csharp
services.AddSingleton<SharedViewModel>();  // singleton: one model shared by all keys
services.AddViewToNavigation<SharedView, SharedViewModel>("Shared/1", "Shared/2");
services.AddScoped<ScopedViewModel>();  // scoped: one model per view scope
services.AddViewToNavigation<ScopedView, ScopedViewModel>("Scoped/1", "Scoped/2");
```

**Generated registration** (equivalent; `Add*` attributes and `NavigationTarget` both register by ViewModel type)

```csharp
[AddSingleton]
[NavigationTarget(Keys = new[] { "Shared/1", "Shared/2" })]
public partial class SharedViewModel : ObservableObject { }
[AddScoped]
[NavigationTarget(Keys = new[] { "Scoped/1", "Scoped/2" })]
public partial class ScopedViewModel : ObservableObject { }
```

| Lifetime | Registration | Resolution | Released when |
| -------- | ------------ | ---------- | ------------- |
| Transient (default) | `AddViewToNavigation` only | one model per view instance | view scope is released |
| Scoped | `AddScoped<T>()` + navigation registration | one model per view scope | view scope is released |
| Singleton | `AddSingleton<T>()` + navigation registration | one model shared by all keys | root provider is released (shared app-wide) |

ViewModels are resolved by type, independent of navigation keys: multiple keys mapped to the same ViewModel type share one registration. With a singleton lifetime, all keys share a single instance; with a scoped lifetime, each view scope gets its own instance. A type can only have one lifetime; use distinct ViewModel types when different keys need different lifetimes.

---

# 2. API Reference

## Application entry

### Initializing the container and shell
| Member | Description |
| ------ | ----------- |
| `IServiceProvider ServiceProvider` | Global entry `Ioc.Default`; do not resolve after container disposal |
| `abstract void ConfigureServices(IServiceCollection services)` | Register services, must implement |
| `abstract Window CreateShell()` | Create the shell window, must implement |
| `virtual void ConfigureDefaultServices(IServiceCollection services)` | Register default services (messenger / dialog / navigation) |
| `virtual void Initialize()` / `virtual void InitializeShell(Window shell)` | Initialize container and shell |
| `virtual void OnInitialized()` / `void OnStartup(StartupEventArgs e)` / `void OnExit(ExitEventArgs e)` | Lifecycle hooks |

```csharp
public class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
        => services.AddSingleton<IMyService, MyService>();  // default services registered by the base class
    protected override Window CreateShell() => new MainWindow();
    protected override void InitializeShell(Window shell)
    {
        base.InitializeShell(shell);
        ((MainWindow)shell).ViewModel = ServiceProvider.GetRequiredService<MainViewModel>();
    }
}
```

Override the remaining virtual methods as needed:

```csharp
protected override void ConfigureDefaultServices(IServiceCollection services)
{
    base.ConfigureDefaultServices(services);  // messenger / dialog / navigation
    services.AddSingleton<IMyService, MyService>();
}
protected override void Initialize() => base.Initialize();  // container + shell
protected override void OnInitialized() => base.OnInitialized();  // show the shell
protected override void OnStartup(StartupEventArgs e) => base.OnStartup(e);
protected override void OnExit(ExitEventArgs e) => base.OnExit(e);  // dispose the root container
```

---

## Zone navigation
The zone and navigation APIs and their extensions share `RJi.Mvvm.Wpf.Navigation`. The `ViewZone` attached properties live in the `RJi.Mvvm.Wpf.Navigation.Xaml` CLR namespace and use `http://rji.mvvm.wpf/xaml` in XAML (`http://rji.mvvm.wpf/views` in 3.0.0). Each manager has its own zone collection, and each zone has its own navigation history. Resolve `IViewZoneManager` from the application service provider for the root manager. Inject `IViewZoneContext` into a View or ViewModel to access its manager and zone.

Navigation behavior can be customized through the following optional interfaces, implemented by the View or its ViewModel. See [Implementing lifecycle and reuse policies](#implementing-lifecycle-and-reuse-policies) for dispatch rules and examples:

| Interface | Role |
| --------- | ---- |
| `INavigationLifecycle` | Entry and exit notifications (`OnNavigationEntered` / `OnNavigationExiting`) |
| `IConfirmNavigationRequest` | Confirm before leaving, with a deferred reply |
| `INavigationReusePolicy` | Whether to reuse or replace the member on a repeat navigation to the same key |
| `INavigationRetentionPolicy` | Whether to keep a departing member (`KeepAlive`) without releasing its DI scope |
| `INavigationHistoryRecordingPolicy` | Whether to record the navigation in history |
| `INavigationActivity` | Publish whether this view is the zone's active member; see [Publishing whether a view is active](#publishing-whether-a-view-is-active) |

### Switching views and setting the initial page
Switches views by registration key (reuse or create). `SetInitialView` sets the initial view, skipping confirmation, history, and the exit hook.

| Method | Description |
| ------ | ----------- |
| `void NavigateTo(string viewZoneName, string viewKey, INavigationParameters? parameters, Action<INavigationResult>? navigationCallback)` | Core signature: parameters + callback |
| `void NavigateTo(string viewZoneName, string viewKey, INavigationParameters parameters)` | Parameters, no callback |
| `void NavigateTo(string viewZoneName, string viewKey, Action<INavigationResult> navigationCallback)` | Callback, no parameters |
| `void NavigateTo(string viewZoneName, string viewKey)` | No parameters or callback |
| `void SetInitialView(string viewZoneName, string viewKey, INavigationParameters? parameters)` | Core signature: initial view with parameters |
| `void SetInitialView(string viewZoneName, string viewKey)` | Initial view, no parameters |

The following convenience overloads come from `RJi.Mvvm.Wpf.Navigation.ViewZoneManagerExtensions`. The overloads accept `INavigationParameters`. A query string embedded in the key is shorthand for simple string values.

```csharp
IViewZoneManager nav = ServiceProvider.GetRequiredService<IViewZoneManager>();
nav.NavigateTo("Main", "Views.Home");  // = NavigateTo(viewZoneName, viewKey, null, null)
nav.NavigateTo("Tabs", "Device.A?id=1");  // shorthand: strings only; prefer the parameter object below
nav.NavigateTo("Tabs", "Device.A", new NavigationParameters { { "id", 1 } });  // preferred: type-safe
nav.NavigateTo("Tabs", "Device.A", result => { });  // callback, no parameters
nav.NavigateTo(
    "Tabs",
    "Device.A?id=1",  // query string and explicit parameters can be combined
    new NavigationParameters { { "id", 2 } },
    result =>
    {
        if (!result.Success) Console.WriteLine(result.ErrorMessage);
    });
// ctx.Parameters.GetValues<int>("id") → [1, 2]
nav.SetInitialView("Main", "Views.Home");  // initial view
nav.SetInitialView("Main", "Views.Home?id=42",  // initial view with parameters
    new NavigationParameters { { "mode", "edit" } });
```

Query-string parameter constraints:
> - Values in a query string are always strings, converted by `GetValue<T>`; complex types (objects, commands, delegates) cannot be passed this way.
> - It suits static strings only: typically test code, a temporary static string parameter, or static declarations such as XAML `InitialView`.
> - For code-behind, prefer an `INavigationParameters` object — type-safe and free of parsing ambiguity.
> - The query string can be omitted, and a parameter object can be combined with it; duplicate keys are kept in order.
> - `#` and everything after it in the key is ignored — not valid syntax, do not use.

Parameters the ViewModel reads:

```csharp
IReadOnlyParameters parameters = ctx.Parameters;  // user parameters only
parameters.GetValue<int>("id");  // 1
parameters["viewKey"];  // a user parameter named viewKey is preserved as-is
```

> `ctx.ViewKey` returns the full registration key without the query string. The framework no longer injects a reserved `viewKey` entry into `ctx.Parameters`; that name is kept as an ordinary user parameter. The incoming `INavigationParameters` object stays intact.
>
> **Threading and failure**: switching and callbacks run on the UI thread; background calls are queued. Failures are reported through `result.Status` with `Exception` / `ErrorMessage`, or you can call `result.EnsureSuccess()` for exception-based handling; without a callback they go to `Trace`. A newer request in the same zone cancels the previous unfinished one. See [Exception Handling](#5-exception-handling).
>
> Each full key identifies one member within a zone. On navigation, the current parameters go to the retained or replacement member through `OnNavigationEntered`. See [Navigation lifecycle interfaces](#implementing-lifecycle-and-reuse-policies) for the reuse and retention policies.

### Constructing and reading navigation parameters
Parameter collections preserve insertion order and allow multiple values per key. They implement `IEnumerable<KeyValuePair<string, object?>>` and are **not dictionaries** (read-only indexer; append via `Add` or collection initializers).

| Contract / type | Namespace | Description |
| --------------- | --------- | ----------- |
| `IReadOnlyParameters : IEnumerable<KeyValuePair<string, object?>>` | `RJi.Mvvm.Wpf.Common` | Read-only view of ordered, multi-value parameters |
| `IParameters : IReadOnlyParameters` | `RJi.Mvvm.Wpf.Common` | Adds `Add` to `IReadOnlyParameters` |
| `INavigationParameters : IParameters` | `RJi.Mvvm.Wpf.Navigation` | Writable parameter contract for navigation entry points |
| `IDialogParameters : IParameters` | `RJi.Mvvm.Wpf.Dialogs` | Writable parameter contract for dialog entry points and opening notifications |
| `ParametersBase : IParameters` | `RJi.Mvvm.Wpf.Common` | Abstract base class implementing all `IParameters` members |
| `NavigationParameters : ParametersBase, INavigationParameters` | `RJi.Mvvm.Wpf.Navigation` | Default ordered, multi-value implementation of the navigation parameter contract |
| `DialogParameters : ParametersBase, IDialogParameters` | `RJi.Mvvm.Wpf.Dialogs` | Default ordered, multi-value implementation of the dialog parameter contract |

Reading members of `IReadOnlyParameters` and the append member of `IParameters` are listed below.

| Member | Description |
| ------ | ----------- |
| `int Count` | Entry count (including repeated keys) |
| `IEnumerable<string> Keys` | Distinct keys in first-appearance order |
| `object? this[string key]` | First raw value, `null` when missing |
| `void Add(string key, object? value)` | Available on `IParameters`. Appends an entry and keeps existing values for the key |
| `bool ContainsKey(string key)` | Whether the key is present |
| `T? GetValue<T>(string key)` | Convert first value; `default` when missing, `InvalidCastException` on failure |
| `bool TryGetValue<T>(string key, out T? value)` | `false` when missing or conversion fails |
| `IEnumerable<T?> GetValues<T>(string key)` | Convert all values; empty sequence when missing |
| `IEnumerator<KeyValuePair<string, object?>> GetEnumerator()` | Enumerate all entries in insertion order, including repeated keys |

Concrete collection constructors and serialization:

| Constructor / method | Description |
| -------------------- | ----------- |
| `NavigationParameters()` / `NavigationParameters(string? query)` | Empty / parse a query string (leading `?` allowed, repeated keys kept) |
| `DialogParameters()` / `DialogParameters(string? query)` | Empty / parse a query string (same rules) |
| `protected ParametersBase(string? query)` | Derived-class constructor entry, called by the concrete constructors above |
| `override string ToString()` | Escaped query string preserving order and repeated keys |

```csharp
INavigationParameters p = new NavigationParameters("?id=1&id=2");
IDialogParameters dialogParams = new DialogParameters("?tab=general");
p.Add("mode", "edit");
p.ContainsKey("id");  // true
p.Keys.ToArray();  // ["id", "mode"] — distinct keys
int first = p.GetValue<int>("id");  // 1 — first value
int[] ids = p.GetValues<int>("id").ToArray();  // [1, 2] — all values
if (p.TryGetValue("mode", out string? mode)) { }  // true, mode = "edit"; false if missing or conversion fails
object? raw = p["id"];  // first raw value "1" (string)
int count = p.Count;  // 3 — entries including repeats
foreach (var entry in p)  // enumerate KeyValuePair<string, object?> in insertion order
    Console.WriteLine($"{entry.Key}={entry.Value}");
string query = p.ToString();  // ?id=1&id=2&mode=edit
dialogParams.GetValue<string>("tab");  // "general"
```

> Keys are case-sensitive (`StringComparer.Ordinal`). Conversion uses invariant formatting (`.` decimal separator) and supports enums, nullable types, and original object references.
>
> Navigation entry points use writable `INavigationParameters`. Dialog entry points and `IDialogLifecycle.OnDialogOpening` use writable `IDialogParameters`. Callers can supply their own implementations. `NavigationContext.Parameters`, `NavigationHistoryEntry.Parameters`, `IDialogResult.Parameters`, and `DialogContext.Parameters` are read-only snapshots created at construction. They preserve the order and duplicate keys of user parameters and retain references to value objects.

You can start with an empty collection and append values. Use the query constructor to read the serialized entries back.

```csharp
var navigationInput = new NavigationParameters();
navigationInput.Add("id", 1);
var navigationCopy = new NavigationParameters(navigationInput.ToString());
var dialogInput = new DialogParameters();
dialogInput.Add("id", 2);
var dialogCopy = new DialogParameters(dialogInput.ToString());
```

### Reading navigation context and result
`NavigationContext` comes from lifecycle hook parameters (`OnNavigationEntered(ctx)`, etc.); `INavigationResult` comes from the `NavigateTo` callback parameter. Both are shown below.

| Type | Members |
| ---- | ------- |
| `NavigationContext` | `string ViewZoneName` (requested zone name, always available), `IViewZoneManager? Manager` (set by the framework from the `(Manager, ViewZoneName)` identity key, distinguishes same-named zones across scopes even when lookup fails), `IViewZoneNavigationService? NavigationService` (navigation service for the resolved zone, `null` when no zone was resolved), `string ViewKey`, `IReadOnlyParameters Parameters` (read-only snapshot of user parameters) |
| `INavigationResult` | Read-only members: `NavigationStatus Status`, `NavigationContext Context` (non-null), `Exception? Exception`, `bool Success` (`true` when `Status` is `Success`), `bool Canceled` (`true` when `Status` is `Canceled`), `string? ErrorMessage` (from `Exception?.Message`) |

Constructor overloads: `NavigationContext(string viewZoneName, string viewKey, IReadOnlyParameters? parameters)` parses the query string and copies user parameters, preserving a user parameter named `viewKey`; `NavigationResult(NavigationContext context)` defaults to success, and `NavigationResult(NavigationStatus status, NavigationContext context, Exception? exception = null)` sets an explicit status and optional exception. Successful results cannot carry an exception. Observe history changes through the zone navigation service’s `Journal`. `NavigationResult` is the built-in implementation. Its public constructors can be used to construct results directly, including in tests. Service callbacks and events deliver `INavigationResult`.

`ViewZoneName` and `Manager` identify the request. `NavigationService` provides the resolved result. Once the zone is resolved, `NavigationService.ViewZone.Name` and `NavigationService.ViewZone.Manager` match the requested `ViewZoneName` and `Manager`, respectively. When the zone is unloaded or missing at lookup and `NavigationService` is `null`, as in a lookup that returns `ViewZoneNotFound`, the callback can still use the request identity to attribute the failure to the right scoped manager among identically named zones.

```csharp
nav.NavigateTo("Details", "Views.Detail", null, result =>
{
    var scope = result.Context.Manager;  // Scope that initiated navigation
    var viewZoneName = result.Context.ViewZoneName;  // Requested zone name
    var zone = result.Context.NavigationService?.ViewZone;  // Resolved zone instance
    var journal = result.Context.NavigationService?.Journal;  // Resolved zone history
});
```

`NavigationStatus`: `Success`, `Canceled`, `ViewNotFound`, `ViewZoneNotFound`, `InvalidContentHost`, `ViewInstanceNotFound`, plus stage failures `ConfirmationFailed`, `ViewCreationFailed`, `ViewModelBindingFailed`, `ViewExitFailed`, `ViewActivationFailed`, `ViewEnterFailed`, `ViewReuseCheckFailed`, `ViewCachePolicyFailed`, `HistoryPolicyFailed`, `HistoryUpdateFailed`.

```csharp
public void OnNavigationEntered(NavigationContext ctx)
{
    IReadOnlyParameters parameters = ctx.Parameters;  // user parameters only
    Console.WriteLine(ctx.ViewZoneName);  // zone name
    Console.WriteLine(ctx.ViewKey);  // registration key, no query string
    foreach (var p in parameters)  // all user parameters: query string + explicit parameters
        Console.WriteLine($"  {p.Key}={p.Value}");
    ctx.NavigationService?.Journal.Clear();  // this zone's history service
}
```

Construct results explicitly in tests. Live navigation delivers its result through the callback or completion event.

```csharp
var context = new NavigationContext("Main", "Views.Home?id=1", null);
INavigationResult success = new NavigationResult(context);
INavigationResult canceled = new NavigationResult(NavigationStatus.Canceled, context);
INavigationResult failure = new NavigationResult(
    NavigationStatus.ViewEnterFailed, context, new InvalidOperationException("Sample"));
Console.WriteLine($"{success.Success}, {canceled.Canceled}, {failure.ErrorMessage}");
```

### Navigating back and forward with history
| Member | Description |
| ------ | ----------- |
| `bool CanGoBack` / `bool CanGoForward` | Whether back / forward is available |
| `IEnumerable<NavigationHistoryEntry> BackStack` | Snapshot (earliest → current), readable from background threads |
| `NavigationHistoryEntry? CurrentEntry` | Current entry, `null` if empty |
| `void GoBack()` / `void GoForward()` | Navigate back / forward; return when no entry exists; history updates only after confirmation and a successful switch |
| `void Clear()` | Clear history |

Once the framework resolves the zone, use `result.Context.NavigationService?.ViewZone` to access the zone and `result.Context.NavigationService?.Journal` to access its history. Canceled navigation and navigation that adds no history entry still expose the same journal.

> A regular `NavigateTo` records history only when the target View or its ViewModel implements `INavigationHistoryRecordingPolicy` and `RecordInHistory` returns `true`; without an implementation no entry is recorded. See [Implementing lifecycle and reuse policies](#implementing-lifecycle-and-reuse-policies).

```csharp
var journal = manager.ViewZones["Main"].NavigationService.Journal;  // direct access to the zone history
nav.NavigateTo("Main", "Views.A", null, result =>  // Views.A must implement INavigationHistoryRecordingPolicy and return true to record history
{
    var history = result.Context.NavigationService?.Journal;
    if (history is { CanGoBack: true }) history.GoBack();  // back
    if (history is { CanGoForward: true }) history.GoForward();  // forward
    foreach (var e in history?.BackStack ?? Enumerable.Empty<NavigationHistoryEntry>())
    {
        // each entry carries zone name, key, parameters at that time, and timestamp
        Console.WriteLine($"{e.ViewZoneName}/{e.ViewKey} @ {e.Timestamp:HH:mm:ss}");
        foreach (var p in e.Parameters)
            Console.WriteLine($"  {p.Key}={p.Value}");  // parameters captured at navigation
    }
    var current = history?.CurrentEntry;  // current entry, null when empty
    if (current != null) Console.WriteLine(current.Parameters.GetValue<int>("id"));
    history?.Clear();  // e.g. on logout
});
```

> `services.LimitNavigationHistory(100)` caps each zone at 100 total entries, including the current entry and entries in both directions. Going back or forward moves entries between stacks. Recording a new entry clears the forward stack and removes the oldest entry if the limit is exceeded. The default retains the full history. `NavigationHistoryEntry` is a read-only history entry created by the navigation engine and obtained from `result.Context.NavigationService?.Journal.BackStack` or `CurrentEntry` in a navigation callback (see [Navigating back and forward with history](#navigating-back-and-forward-with-history)). Members: `string ViewZoneName`, `string ViewKey`, `IReadOnlyParameters Parameters` (non-null, read-only snapshot), `DateTime Timestamp` (local time recorded when the entry was created, immutable afterward). Applications neither create entries nor write to history; back and forward restore the member by key and recreate it with recorded parameters if removed.

---

Set the history capacity during registration; see the example above for reading entries.

```csharp
services.LimitNavigationHistory(100);
```

## Zone declaration and configuration

### Declaring hosts and attached properties in XAML
Use `rji:ViewZone.Name` to mark a host as a view zone. The attached properties can be set in XAML; `Name` defines the zone identity, `Manager` selects the manager for the subtree, the others control the initial view and shared data. The equivalent C# calls are shown in [Zone configuration: initial view and shared context](#configuring-the-initial-view-and-shared-context).

| Attached property | Type | Description |
| ----------------- | ---- | ----------- |
| `rji:ViewZone.Name` | `string` | Mark a host as a named view zone |
| `rji:ViewZone.Manager` | `IViewZoneManager?` | Manager for this view subtree; defaults to the DI-scoped `IViewZoneManager` |
| `rji:ViewZone.InitialView` | `string?` | Navigation key to open when the host loads, accepts a query string |
| `rji:ViewZone.Context` | `object?` | Shared object the parent view provides to zone members |
| `rji:ViewZone.SharedContext` | `object?` | Shared context read by zone members (inherited); see [Configure zones in XAML](#configuring-the-initial-view-and-shared-context) |
| Host | Behavior |
| ---- | -------- |
| `ContentControl` | Displays the active view; retained instances stay in the zone collection |
| `TabControl` | One tab per instance; selection runs leave confirmation |
| `ItemsControl` | All members are displayed and active simultaneously |

```xml
<ContentControl rji:ViewZone.Name="Main" />
<TabControl rji:ViewZone.Name="Tabs" />
<ItemsControl rji:ViewZone.Name="Items" />
```

An empty `ListBox` or another `ItemsControl`-derived host uses the `ItemsControl` adapter by default, so all view zone members are active. Register a custom selector adapter for the control type to route selection through single-selection navigation and leave confirmation.

**Assigning an independent manager to a view subtree**: set `rji:ViewZone.Manager` on the host or one of its ancestors. The framework walks up the logical tree, and named zones inside that subtree belong to the assigned manager. Create a manager with `IViewZoneManager.CreateScope()`, or obtain one from an injected `IViewZoneContext.Manager`:

```csharp
public class ParentViewModel
{
    public IViewZoneManager ChildManager { get; }
    public ParentViewModel(IViewZoneManager root)
    {
        ChildManager = root.CreateScope();  // independent manager; same-named child zones stay isolated
    }
}
```

```xml
<Grid rji:ViewZone.Manager="{Binding ChildManager}">
    <ContentControl rji:ViewZone.Name="Details" />
</Grid>
```

Equivalent C#: `ViewZone.SetManager(host, childManager);` (read with `ViewZone.GetManager(host)`).

> Without `rji:ViewZone.Manager`, a zone uses the `IViewZoneManager` from the current DI scope. When a member is added through `IViewZone.AddView(viewKey, createScope: true)`, the framework assigns an independent manager to that member automatically, so this property is not needed.
> Zones register on `Loaded` and release instances on `Unloaded`. Built-in hosts must be empty. Leave `Content`, `Items`, and `ItemsSource` unset. The framework looks up the host type when it first needs an adapter and reports `NavigationException` (`InvalidContentHost`) if no mapping applies.

A `TabControl` tab's default `Header` comes from the view's `ToString()`. Use `TabControl.ItemContainerStyle` to bind `TabItem.Header`. This example binds to `DeviceName` on the member view's `DataContext`.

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

If the view stores its title in `Tag`, use `Content.Tag` as the binding path. A custom host can also configure the tab container's `Header` in `SelectorViewZoneAdapterBase.CreateItem`.

These C# calls correspond to the four writable attached properties on the host. Members read `SharedContext` through its getter after the framework propagates the value.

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

### Third-party control hosts

The built-in adapters cover `ContentControl`, `TabControl`, and `ItemsControl`. A derived control automatically uses the corresponding mapping through `BaseType` lookup. Register a custom adapter when you need different behavior, such as making `ListBox` selection request navigation and honor leave confirmation, or replacing member containers in a third-party single-selection control.

Choose one of these two abstract base classes based on the host control type and how much behavior you need to customize.

`ViewZoneAdapterBase<TControl>` → `SelectorViewZoneAdapterBase<TControl>`

| Base class | When to use it |
| ---- | ---- |
| `ViewZoneAdapterBase<TControl>` | Manage host membership and selection yourself. Implement `Insert`, `Remove`, `Clear`, `Restore`, and `Select`. |
| `SelectorViewZoneAdapterBase<TControl>` | Reuse single-selection membership operations and selection rollback after a leave veto. Override `CreateItem` to replace the member container, and use `OnAttached()` to validate the host. |

#### Base class members and attachment flow

| Member | What it does | When to use it |
| --- | --- | --- |
| `Host` (`protected TControl`) | The zone’s host control, typed as `TControl` at compile time. The host registers on `Loaded`, and the framework injects it through `Attach` when the zone first needs its adapter. | Use it from `OnAttached()` onward. The framework owns attachment. Use the host for validation, event subscriptions, and operations in `Insert`, `Remove`, `Clear`, `Restore`, and `Select`. |
| `OnAttached()` (`protected virtual`) | An attachment hook called once per adapter instance after the host and selection callback are ready. | Override it to validate the host and subscribe to events, then call `base.OnAttached()`. `SelectorViewZoneAdapterBase<TControl>` validates that the host is empty and subscribes to `SelectionChanged` here. |
| `Update(Action)` (`protected`) | Sets `IsUpdating` to `true` during a host write and restores its previous value when the write finishes. | Wrap framework-driven host writes so their events do not become user selection requests. |
| `IsUpdating` (`protected bool`) | Indicates that the framework is updating the host. | Check it first in a host selection event handler. Return when it is `true`. |
| `RequestSelection` (`protected Action<object>`) | Sends the container the user selected to the engine for confirmation. | Use it in a custom selection handler to report user input. `SelectorViewZoneAdapterBase<TControl>` already handles this flow. |
| `CreateItem(object view)` (`public virtual`) | Creates the member item the host uses. By default, it returns `view` itself. | Override it when the host requires a custom container such as a native tab item. |
| `AllActive` (`public virtual bool`) | Indicates whether all members are active at once. The default is `false`. | Override it to return `true` for a host that keeps all members active. |
| `AttachContext(object view)` (`public virtual`) | The framework calls it when creating a member to bind the zone’s `Context` one way to the view’s `SharedContext`. | Use the base implementation for the usual shared context binding. |
| `Dispose()` (`public virtual`) | Cleans up when a host is permanently unloaded or attachment fails. | Unsubscribe from the host events that the adapter subscribed to. |

When the user clicks an item and the control changes its selection, the adapter restores the last committed selection before calling `RequestSelection`. After confirmation, the engine applies the operation through `Insert`, `Remove`, `Clear`, `Restore`, or `Select` as needed. If a host update fails, the engine can restore removed items with `Restore` and reapply the previous selection with `Select`. Wrap all framework-driven host writes in `Update`.

Stack multiple `[ViewZoneAdapter(typeof(…))]` attributes on one adapter and apply them with `AddGeneratedRegistrations()`. For manual registration, use `AddViewZoneAdapter<TControl, TAdapter>()` for one host type or `AddViewZoneAdapter<TAdapter>(params Type[] controlTypes)` for several. Each host type must be the adapter’s `TControl` or a type derived from it.

#### Copyable custom adapter examples

These two examples use public APIs. Copy them into a WPF application and adapt the type names, namespaces, and navigation keys to your project. Place the registration calls in the application’s `ConfigureServices` and register each zone’s navigation targets using the standard view registration API.

##### WPF ListBox selection-driven navigation

Register the adapter and `Views.Device` with the service collection, then declare the `Devices` zone in XAML. After the host loads and registers, resolve `IViewZoneManager` and call `OpenDevice` to load and activate the device view. When the zone has multiple members, a click can request a switch.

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

Check these four details before using the adapter.

- Call `AddGeneratedRegistrations()` to apply the attribute registration, or register this mapping manually with `services.AddViewZoneAdapter<ListBox, SingleSelectionListBoxAdapter>()`.
- At attachment, `Items` must be empty and `ItemsSource` must be unset. Members added later through `AddView` or `NavigateTo` are allowed.
- `ListBox` defaults to `SelectionMode.Single`. The optional check guards against `Multiple` or `Extended` breaking single-active selection and rollback. The XAML explicitly declares `SelectionMode="Single"` to match.
- To bind your own application data, use a regular `ListBox` and omit `rji:ViewZone.Name`. To observe zone membership, bind an independent `ListBox`’s `ItemsSource` to the collection returned by `GetViews`. See the [GetViews observer example](#adding-removing-and-observing-members).

##### Template for a non-Selector host

This application-defined host uses a button bar to request navigation and a content area to display the confirmed view. A click requests a switch while the content stays as last committed until the engine calls `Select`. To adapt this template to your own non-`Selector` host, use that host’s public APIs in the five overrides.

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
        // Validate that the host is empty, then subscribe to clicks from the application control.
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

    // Insert at the index provided by the framework. Wrap host writes in Update.
    public override void Insert(int index, object item) =>
        Update(() => Host.Menu.Children.Insert(index, (Button)item));

    // Remove the member. Repeated removal of the same item is safe.
    public override void Remove(object item) => Update(() =>
    {
        var button = (Button)item;
        if (Host.Menu.Children.Contains(button)) Host.Menu.Children.Remove(button);
    });

    // Clear the members and the displayed view.
    public override void Clear() => Update(() =>
    {
        Host.Display.Content = null;
        Host.Menu.Children.Clear();
    });

    // Leave an existing item in place. Reinsert a missing item at its original index.
    public override void Restore(int index, object item) => Update(() =>
    {
        var button = (Button)item;
        if (!Host.Menu.Children.Contains(button)) Host.Menu.Children.Insert(index, button);
    });

    // Display the confirmed active member. A null item clears the selection.
    public override void Select(object? item) =>
        Update(() => Host.Display.Content = ((Button?)item)?.Tag);

    private void OnMemberClick(object sender, RoutedEventArgs e)
    {
        if (IsUpdating || e.Source is not Button requested || !Host.Menu.Children.Contains(requested)) return;
        // Ask the engine to confirm the user request. Keep the current view in Display until Select applies the result.
        RequestSelection(requested);
    }

    public override void Dispose()
    {
        // Unsubscribe on unload or failed attachment, matching the subscription in OnAttached.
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

**Choosing an adapter in three steps**

1. For a single-selection host derived from `Selector`, inherit from `SelectorViewZoneAdapterBase<TControl>`. Override `CreateItem` or `OnAttached()` as needed.
2. For a host outside the `Selector` hierarchy, inherit from `ViewZoneAdapterBase<TControl>` and implement `Insert`, `Remove`, `Clear`, `Restore`, and `Select`.
3. Apply attribute registration with `AddGeneratedRegistrations()`, or register the host-to-adapter mapping manually with `AddViewZoneAdapter`.

- [Complete HandyControl 3.5.1 host example](hosts/README.handlycontrol.en.md)
- [Complete MaterialDesignThemes 5.4.0 host example](hosts/README.materialdesign.en.md)

#### Activity model boundaries and multi-select controls

A view zone supports two activity models.

- **Single-active**. A `ContentControl`, a `TabControl`, or a `Selector` host with a registered single-selection adapter has at most one active member at a time.
- **All-active**. An `ItemsControl` and its derived hosts without a more specific adapter keep every member active at once. A regular `ListBox` uses the `ItemsControl` adapter through base-type lookup by default. Selecting one or more items leaves zone activity unchanged.

Use `AddView` with full registration keys to populate an all-active zone in bulk. Once the host is loaded, `AddView` commits synchronously on the UI thread when no transition is in progress. Adding the same key again has no effect, and keys with query strings are rejected. Each new member becomes active under the all-active model without switching selection, calling `OnNavigationEntered`, or recording history. Use `NavigateTo` when you need parameters, the navigation reuse policy, or the entry lifecycle. Removing an active member checks `IConfirmNavigationRequest` and then calls `OnNavigationExiting` when allowed. `RemoveView` returns a `Task<INavigationResult>`.

A zone cannot activate an arbitrary subset of members. `SelectionMode="Multiple"` and `SelectionMode="Extended"` change the control’s selection only. For multi-selection, use the control as a regular list or an independent observer and omit `rji:ViewZone.Name`.

A multi-select list can bind to application data or bind to the `ViewZoneViews` returned by `GetViews` with `SelectionMode="Multiple"`. For the latter, reuse the `DeviceViews` binding in the [GetViews observer example](#adding-removing-and-observing-members).

```xml
<ListBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
         ItemsSource="{Binding DeviceViews}" DisplayMemberPath="ViewKey"
         SelectionMode="Multiple" />
```

The ViewModel uses the selected items and the requested action to call `NavigateTo` for a single target or to add and remove members through `AddView` and `RemoveView`. Multiple selected items can drive batch adds or removals. The zone updates activity according to its host’s model.

### Configuring the initial view and shared context
Declare the zone name, initial view, and shared data on the host. The host’s `Context` binds to the parent ViewModel’s `CurrentDevice` in two-way mode by default.

```csharp
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private DeviceInfo? _currentDevice;  // host Context binds to this property
}
```

```xml
<ContentControl rji:ViewZone.Name="Main"
    rji:ViewZone.InitialView="Views.Home?id=42"
    rji:ViewZone.Context="{Binding CurrentDevice}" />
```

Member views receive the zone's shared object reference through a one-way `SharedContext` binding and read the `DeviceName` property of the same `DeviceInfo`. "One-way" applies only to the reference flowing from the host to members: a member cannot replace the zone's shared object through `SharedContext`. Both sides hold the same `DeviceInfo` instance, so a property change made by either side is reported to the other by that object's own `INotifyPropertyChanged`.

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

Read and write `Context` through the zone instance on the UI thread. Assigning it preserves the host binding and updates `CurrentDevice`. Changing the parent property also updates the zone and its members. Replacing the shared object raises the zone’s `PropertyChanged` for `Context`. For example, changing `DeviceName` on the same `DeviceInfo` from either the parent page or a member is reported to bindings by that object's own `INotifyPropertyChanged`; to replace the entire shared object, a member should set `IViewZone.Context` on the UI thread (or update `CurrentDevice` in the parent ViewModel) rather than writing to `SharedContext`. When the host reloads, the new zone instance reads the value retained by the host. Members can use the injected `IViewZoneContext.ViewZone` and `SharedContext` to read their zone and its current shared value.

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

`InitialView` opens the specified view when the host loads, equivalent to `SetInitialView`. Use the query string for static string parameters. Pass complex parameters through `SetInitialView(viewZoneName, viewKey, parameters)`.

```csharp
nav.SetInitialView("Main", "Views.Home?id=42");
nav.SetInitialView("Main", "Views.Home?id=42", new NavigationParameters { { "mode", "edit" } });

// VM reads:
ctx.Parameters.GetValue<int>("id") → 42 (first value)
```

Each XAML property has an equivalent static method for code access:

```csharp
string name = ViewZone.GetName(host);  // read the zone name
ViewZone.SetName(host, "Main");  // set the zone name (outside the designer)
IViewZoneManager? manager = ViewZone.GetManager(host);  // read this subtree's manager
ViewZone.SetManager(host, childManager);  // assign a separate manager to the subtree
string? initialView = ViewZone.GetInitialView(host);  // read the initial key
ViewZone.SetInitialView(host, "Views.Home?id=42");  // set the key for the next load
object? context = ViewZone.GetContext(host);  // read the parent's shared object
ViewZone.SetContext(host, currentDevice);  // set the shared object
object? shared = ViewZone.GetSharedContext(child);  // member reads the parent page's shared object
```

> `Context` attaches an extra context to the zone, shared by all its members. It is not `DataContext`: members still use `DataContext` for their own ViewModel and read this extra context through `SharedContext`.
>
> `Context` is `object` — a string, a data object, a ViewModel, etc. The binding source refreshes as usual when it implements `INotifyPropertyChanged`.

### Suspending and restoring nested zones
When a content or tab zone switches away from a parent view that stays in its zone, child zones that unload with it pause registration and activity. Their member instances, view state, and navigation history are retained and restored with the same zones and journals when the parent is shown again. Removing the parent unregisters its child zones, releases their DI scopes, and cancels any pending child navigation. See [Zone managers](#zone-navigation).

On normal exit the navigation service cleans up zones on the UI thread ahead of queued navigation. A background call to the service’s `IDisposable.Dispose` returns after requesting UI cleanup. Dispatcher shutdown also cleans up any remaining zones.

---

## Zone membership and scopes

### Adding, removing, and observing members
Manage zone members on the UI thread. `AddView`, `RemoveView`, `RemoveAllViews`, and `GetViews` manage membership. `NavigateTo` and `SetInitialView` display a target view. Membership operations leave history untouched. Adding members or removing inactive members preserves selection. Removing the selected member selects a neighbor, and clearing the zone clears selection.

Zones have no `Activate` or `Deactivate` methods. Navigation commits determine which view is displayed. `ContentControl` and `TabControl` have at most one active member. All members of an `ItemsControl` are active. Implement `INavigationActivity` to receive activity changes and let `CompositeCommand` filter for active members. Assigning `IsActive` does not switch views.

Once the host has loaded and registered its zone, use `AddView` to preload members and `NavigateTo` to show the initial view. You can also set the initial view before loading with `rji:ViewZone.InitialView` or `SetInitialView`. To enter a view with parameters, call `NavigateTo` directly. Use `RemoveAllViews` to clear members when resetting the workspace or switching devices or accounts.

| Member | Description |
| ------ | ----------- |
| `void AddView(string viewZoneName, string viewKey)` | Add a member by its full key. Repeated calls for the same key leave the member unchanged. The operation preserves selection and skips navigation hooks and history. |
| `Task<INavigationResult> RemoveView(string viewZoneName, string viewKey)` | Await the removal result. A missing member returns `ViewInstanceNotFound`. An active member goes through leave confirmation. A single-active host selects the next member on the right or, if absent, the one on the left. |
| `Task<INavigationResult> RemoveAllViews(string viewZoneName)` | Await the result of clearing the named zone. An unloaded zone returns `ViewZoneNotFound`, and an empty zone succeeds without notifications. |
| `Task<INavigationResult> IViewZone.RemoveAllViews()` | Clear all members of this zone instance and receive the same result contract. |
| `ViewZoneViewsState? GetViewsState(string viewZoneName)` | Snapshot of the last committed members and active items. Call on the UI thread. An unloaded zone returns `null`. |
| `ViewZoneViews GetViews(string viewZoneName)` | Read-only observable member collection that can be bound directly to `ItemsSource` |

The zone exposes three kinds of notifications on the UI thread.

- `IViewZone.ViewsStateChanged` delivers the authoritative snapshot of members and active items after one commit. Observe it for member changes, active-item changes, clearing with `RemoveAllViews`, unloading, and restoration. The event is independent of `INotifyPropertyChanged`. The zone raises no property notification for `ViewsState`.
- `ViewZoneViews.CollectionChanged` reports additions, removals, and resets to `ItemsSource` bindings. The collection’s own `PropertyChanged` reports `Count` when the count changes and `Item[]` when indexer values change. Each entry exposes its registration key as `ViewKey`.
- `IViewZone.PropertyChanged` reports only replacement of the `Context` value. The shared object reports changes to its own properties without raising the zone’s property notification or `ViewsStateChanged`.

```csharp
public partial class DeviceListViewModel : ObservableObject
{
    // ListBox binds to this property
    public ViewZoneViews DeviceViews { get; }

    public DeviceListViewModel(IViewZoneManager zones)
    {
        DeviceViews = zones.GetViews("Tabs");
        int count = DeviceViews.Count;  // member count
        string firstKey = DeviceViews.Count > 0 ? DeviceViews[0].ViewKey : "";  // indexer → ViewZoneEntry.ViewKey
        DeviceViews.CollectionChanged += (_, _) => { /* INotifyCollectionChanged: member add/remove, WPF binding subscribes automatically */ };
        DeviceViews.PropertyChanged += (_, _) => { /* INotifyPropertyChanged: Count / indexer changes */ };
    }
}
```

```xml
<ListBox ItemsSource="{Binding DeviceViews}" DisplayMemberPath="ViewKey" />
```

You can bind before the host loads. The list updates after member changes commit, clears on unload, and resumes updates when a zone of the same name loads again. Unsubscribe when the observer is disposed. `AddView` accepts a full registration key. A key containing `?` throws `ArgumentException`. The following code preloads members and navigates to the initial view after the host has loaded and registered.

```csharp
IViewZoneManager zones = ServiceProvider.GetRequiredService<IViewZoneManager>();

zones.AddView("DeviceTabs", "Device.A");
zones.AddView("DeviceTabs", "Device.B");

zones.NavigateTo("DeviceTabs", "Device.A?id=1");
```

`RemoveView` removes by full key and returns an awaitable result:

```csharp
var result = await zones.RemoveView("DeviceTabs", "Device.A");  // ViewInstanceNotFound if the key is absent
Console.WriteLine(result.Status);
```

Clearing a zone asks each active member for leave confirmation at most once. After all confirmations pass, the host is cleared, disposal of member scopes starts, each affected member collection publishes one `Reset`, and the zone publishes one empty state snapshot. The zone registration, `Context`, and `Journal` remain available. Clearing raises no navigation starting or completed events.

Await the `RemoveAllViews` task on the UI thread to receive the `INavigationResult`. `Context.ViewZoneName` and `Context.Manager` identify the zone, and `Context.ViewKey` is an empty string. Inspect `Status` and `Exception`, or call `EnsureSuccess()` to raise an exception on failure.

```csharp
using System.Threading.Tasks;
using RJi.Mvvm.Wpf.Navigation;

static async Task ResetDeviceTabsAsync(IViewZoneManager zones)
{
    INavigationResult result = await zones.RemoveAllViews("DeviceTabs");
    result.EnsureSuccess();
}
```

Subscribe to a specific zone with `manager.ViewZones[viewZoneName].ViewsStateChanged`. The sender is the zone instance, and the event argument is that zone’s `ViewZoneViewsState` snapshot.

```csharp
void OnViewsStateChanged(object? sender, ViewZoneViewsState state)
{
    var keys = state.Views.Select(v => v.ViewKey).ToArray();  // all members
    var active = state.ActiveView?.ViewKey;  // active item
}
var zone = manager.ViewZones[viewZoneName];
zone.ViewsStateChanged += OnViewsStateChanged;

// Unsubscribe when the observer is disposed:
zone.ViewsStateChanged -= OnViewsStateChanged;
```

Read a snapshot from `zone.ViewsState` or `zones.GetViewsState(viewZoneName)`, or receive it as the `ViewsStateChanged` event argument. Items in both `state.Views` and `zones.GetViews(viewZoneName)` are `ViewZoneEntry` objects.

| Type | Members |
| ---- | ------- |
| `ViewZoneViewsState` | `string ViewZoneName`, `IReadOnlyList<ViewZoneEntry> Views` (opening order), `ViewZoneEntry? ActiveView` (single-active host), `IReadOnlyList<ViewZoneEntry> ActiveViews` |
| `ViewZoneEntry` | `string ViewKey` |
| `ViewZoneViews` | Returned by `GetViews`; implements `IReadOnlyList<ViewZoneEntry>`, `INotifyCollectionChanged`, `INotifyPropertyChanged`; has `Count` + indexer, bindable directly to `ItemsSource` with automatic refresh |

### Isolating scopes and accessing zone instances
| Type | Members |
| ---- | ------- |
| `IViewZoneManager` | `IViewZoneCollection ViewZones`, `IViewZoneManager CreateScope()`, `ViewZoneViewsState? GetViewsState(string viewZoneName)` |
| `IViewZoneCollection : IEnumerable<IViewZone>, INotifyCollectionChanged` | `IViewZone this[string viewZoneName]`, `void Add(IViewZone viewZone)`, `bool Remove(string viewZoneName)`, `bool Contains(string viewZoneName)` |
| `IViewZone : INotifyPropertyChanged` | `string Name`, `IViewZoneManager Manager`, `IViewZoneNavigationService NavigationService`, `ViewZoneViews Views` / `ActiveViews`, `object? Context { get; set; }`, `ViewZoneViewsState ViewsState`, `event EventHandler<ViewZoneViewsState>? ViewsStateChanged`, `void AddView(string viewKey)`, `Task<INavigationResult> RemoveView(string viewKey)`, `Task<INavigationResult> RemoveAllViews()`, `IViewZoneManager AddView(string viewKey, bool createScope)` |
| `IViewZoneNavigationService` | `IViewZone ViewZone`, `void NavigateTo(string viewKey, INavigationParameters? parameters, Action<INavigationResult>? navigationCallback)`, `INavigationHistory Journal`, `event EventHandler<NavigationStartingEventArgs>? NavigationStarting` / `event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted` |
| `IViewZoneContext` | `IViewZoneManager Manager`, `IViewZone? ViewZone`, `object? SharedContext { get; }` |

The following convenience overloads come from `RJi.Mvvm.Wpf.Navigation.ViewZoneNavigationServiceExtensions`. Call them through `IViewZone.NavigationService`.

| Method | Description |
| ------ | ----------- |
| `void NavigateTo(string viewKey)` | No parameters or callback |
| `void NavigateTo(string viewKey, INavigationParameters parameters)` | Parameters only |
| `void NavigateTo(string viewKey, Action<INavigationResult> navigationCallback)` | Callback only |

`CreateScope()` creates an independent manager for a view subtree to select explicitly; `AddView(key, createScope: true)` automatically creates one for a member when adding it.

```csharp
IViewZoneManager root = ServiceProvider.GetRequiredService<IViewZoneManager>();

// Access a zone registered with the root manager
IViewZone main = root.ViewZones["Main"];
main.NavigationService.NavigateTo("Device.A");  // navigate within that zone only, convenience overload
main.NavigationService.Journal.GoBack();  // that zone's own history
```

**Creating a scope explicitly**: `CreateScope()` returns a manager with its own `ViewZones`. Assign it to a view subtree (in XAML via `rji:ViewZone.Manager`, in code via `ViewZone.SetManager`); named zones inside that subtree then belong to this manager and may share names with zones in the root manager.

```csharp
IViewZoneManager custom = root.CreateScope();  // independent manager with its own ViewZones
ViewZone.SetManager(host, custom);  // XAML equivalent: rji:ViewZone.Manager="{Binding CustomManager}"
custom.SetInitialView("Details", "Views.Detail");  // submit the initial view before the subtree loads
```

**Isolating scopes per member**: suppose the `Device` view is added to the `Tabs` zone under two registration keys, `Device/1` and `Device/2`, and declares a child zone with the fixed name `rji:ViewZone.Name="Details"`. Sharing the root manager would make the two `Details` zones collide by name; with `createScope: true`, each member gets its own manager so the same-named child zones stay isolated.

```csharp
IViewZoneManager child1 = root.ViewZones["Tabs"].AddView("Device/1", createScope: true);
IViewZoneManager child2 = root.ViewZones["Tabs"].AddView("Device/2", createScope: true);
child1.SetInitialView("Details", "Views.Detail");  // convenience overload
child2.SetInitialView("Details", "Views.Detail");  // each Details stays isolated
child1.ViewZones["Details"].NavigationService.NavigateTo("Views.Detail?id=1");  // zone navigation convenience overload
IViewZone details = child1.ViewZones["Details"];  // visible only in this scope
// Get the scope a view belongs to
// context is the IViewZoneContext injected into the current member.
IViewZoneManager myManager = context.Manager;  // this view's zone manager
IViewZone? myZone = context.ViewZone;  // the zone hosting this view
object? fromScope = context.SharedContext;  // read the live value from the member scope
```

> Same-named zones register independently in their own managers: zone names are unique within a manager, while different managers may reuse the same name. Use `IViewZone.NavigationService` to subscribe to a specific zone instance.
>
> A manager created by `AddView(key, createScope: true)` is released with its member; when `createScope` is `false` the member shares the current manager, and an existing member returns its original manager. A view subtree can also select its manager explicitly with `rji:ViewZone.Manager`.

Read a loaded zone from the UI thread. This example unregisters the zone at the end. To recreate the host instance, reload the host.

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

### Publishing whether a view is active
`INavigationActivity` publishes whether a view is the zone's active member: the zone writes `IsActive` after a successful switch, and the implementation raises `IsActiveChanged` so subscribers can react to activity changes. Implement it on the View or ViewModel.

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

`IsActiveChanged` carries `EventArgs.Empty` with no business data; subscribers read the current state from `IsActive`:

```csharp
device.IsActiveChanged += (_, _) => UpdateButtonState(device.IsActive);
```

See [CompositeCommand](#aggregating-child-commands-into-one-entry) for the command-group usage.

> `IsActive` is set by the zone on the UI thread after a successful switch; a canceled or failed switch preserves the previous state. Writing the property only changes state — use navigation to switch views. When both the View and its ViewModel implement it, both targets are updated, deduplicated by object identity (`ReferenceEquals`); when `DataContext` is the View itself, it is updated once. A singleton ViewModel shared by multiple active views is `true` if any view is active.

---

## Navigation policies and events

### Implementing lifecycle and reuse policies
These interfaces can be implemented by the View, the ViewModel, or both. The Dispatch column describes how both implementations are handled:

- **Both**: the interface is called (or the state update is applied) on both the View and its ViewModel.
- **Both, AND**: both implementations are read and their results are combined with logical AND; any `false` rejects.
- **View first**: only one implementation is used; the ViewModel is read only when the View does not implement it.

| Interface | Member | Dispatch | Description |
| --------- | ------ | -------- | ----------- |
| `INavigationLifecycle` | `void OnNavigationEntered(NavigationContext ctx)` / `void OnNavigationExiting(NavigationContext ctx)` | Both | `OnNavigationExiting` runs before the host switches. `OnNavigationEntered` runs after the switch and before history commits and the completion event. |
| `INavigationReusePolicy` | `bool ShouldReuseInstance(NavigationContext ctx)` | Both, AND | Both are read; any `false` replaces the member |
| `INavigationActivity` | `bool IsActive { get; set; }` + `event EventHandler? IsActiveChanged` | Both | Both targets are updated, deduplicated by object identity |
| `INavigationRetentionPolicy` | `bool KeepAlive { get; }` | View first | ViewModel is read only when the View does not implement it |
| `IConfirmNavigationRequest` | `void ConfirmNavigationRequest(NavigationContext ctx, Action<bool> callback)` | View first | Confirm before leaving; may answer later, answer once. Allows leaving by default. |
| `INavigationHistoryRecordingPolicy` | `bool RecordInHistory { get; }` | Both, AND | Both are read; any `false` skips recording; no implementation also skips recording |

Both and Both, AND paths deduplicate by object identity (reference equality via `ReferenceEquals`): when `DataContext` is the View itself, the same object is handled once. A ViewModel-only implementation behaves the same as before. A key identifies at most one member in a zone. These policies control whether that member is reused, replaced, or removed. `KeepAlive` is skipped on initial navigation, explicit removal, navigation in an `ItemsControl` zone, and for a departing member already being replaced. Back and forward use the recorded key and parameters through the same navigation path.

`INavigationLifecycle` provides entry and exit notifications. Separate policy interfaces govern reuse, retention, and history recording. `AddView` skips lifecycle callbacks. When `RemoveView` removes an active member, it calls `OnNavigationExiting` on that member and `OnNavigationEntered` on the replacement if one is selected. `RemoveAllViews` calls `OnNavigationExiting` on active members.

```csharp
public class DetailViewModel : ObservableObject,
    INavigationLifecycle,              // entry and exit notifications
    INavigationReusePolicy,            // reuse or replace on a repeat navigation to the same key
    INavigationRetentionPolicy,        // keep a departing member and its DI scope or not
    IConfirmNavigationRequest,         // confirm before leaving, with a deferred reply
    INavigationHistoryRecordingPolicy  // whether to record the navigation in history
{
    // INavigationReusePolicy: ANDed with the View's result; any false replaces the member
    public bool ShouldReuseInstance(NavigationContext ctx) => true;

    // INavigationRetentionPolicy: used only when the View does not implement it
    public bool KeepAlive => true;

    // INavigationHistoryRecordingPolicy: ANDed with the View's result
    public bool RecordInHistory => true;

    // INavigationLifecycle: after the host switches, before history commits and the completion event
    public void OnNavigationEntered(NavigationContext ctx) { }

    // INavigationLifecycle: before leaving; skipped when confirmation is denied or navigation fails
    public void OnNavigationExiting(NavigationContext ctx) { }

    // IConfirmNavigationRequest: call callback immediately or later, exactly once; false cancels navigation
    public void ConfirmNavigationRequest(NavigationContext ctx, Action<bool> callback)
        => dialog.ShowDialog("Confirm", null, r => callback(r.Button == ButtonResult.Yes));
}
// The View can implement the same interfaces; when DataContext points to itself, it is still handled once.
public partial class DetailView : UserControl, INavigationLifecycle, INavigationReusePolicy
{
    public void OnNavigationEntered(NavigationContext ctx) { }       // INavigationLifecycle
    public void OnNavigationExiting(NavigationContext ctx) { }       // INavigationLifecycle
    public bool ShouldReuseInstance(NavigationContext ctx) => true;  // INavigationReusePolicy
}
```

Default behavior when an interface is not implemented:

| Interface | Default |
| --------- | ------- |
| `INavigationLifecycle` | No entry or exit notifications |
| `IConfirmNavigationRequest` | Leaving is allowed |
| `INavigationReusePolicy` | The member with the same key is reused |
| `INavigationRetentionPolicy` | The departing member is kept; its DI scope is not released |
| `INavigationHistoryRecordingPolicy` | No history entry is recorded (implement and return `true` to record) |
| `INavigationActivity` | `IsActive` is not set; a composite command needs an explicit `activitySource` to filter by activity |

A separate `INavigationActivity` example appears in [Publishing whether a view is active](#publishing-whether-a-view-is-active).

### Subscribing to navigation starting and completion
`IViewZoneNavigationService` exposes `NavigationStarting` and `NavigationCompleted`. Get the service from `manager.ViewZones["Main"].NavigationService` or from an injected `IViewZoneContext.ViewZone?.NavigationService` in a view or ViewModel. Subscribe to the new instance when a zone is unloaded and recreated. Events run synchronously on the UI thread, and completion is delivered before the result callback. Subscriber exceptions are written to `Trace`, and the remaining subscribers still receive the event. When the target zone does not exist, read `ViewZoneNotFound` from the `NavigateTo` result callback.

| Type | Members |
| ---- | ------- |
| `NavigationStartingEventArgs` | `long RequestId`, `NavigationContext Context`, `IViewZoneManager? Manager`, `string ViewZoneName`, `string ViewKey` |
| `NavigationCompletedEventArgs` | `NavigationStartingEventArgs Request`, `INavigationResult Result`, `NavigationContext Context`, `bool CanGoBack`, `bool CanGoForward` |

Use `RequestId` to match the starting and completed events. The completed event’s `Request` is the starting event’s argument instance. Read the status and exception through `args.Result`, and use `args.Context` to identify the request and its manager. `Result` is the same instance the `NavigateTo` callback receives. `CanGoBack` and `CanGoForward` capture the history state when the completed event fires. `Context.Parameters` is a read-only snapshot in the starting event, completed event, and callback. Subscribers cannot modify its entries.

```csharp
var navigation = manager.ViewZones["Main"].NavigationService;
navigation.NavigationStarting += OnStarting;
navigation.NavigationCompleted += OnCompleted;

// Unsubscribe when the observer is disposed
navigation.NavigationStarting -= OnStarting;
navigation.NavigationCompleted -= OnCompleted;
```

---

## Dialogs

### Opening modeless and modal windows
`IDialogService` declares the modeless `Show`, the modal `ShowDialog`, and their asynchronous counterparts that await the result. `RJi.Mvvm.Wpf.Dialogs.DialogServiceExtensions` provides convenience overloads for `Show` and `ShowDialog`.

| Method | Description |
| ------ | ----------- |
| `void Show(string viewKey, IDialogParameters? parameters, Action<IDialogResult>? dialogCallback, string? windowKey = null)` | Core signature: parameters + callback + custom window |
| `void Show(string viewKey, Action<IDialogResult>? dialogCallback = null, string? windowKey = null)` | Omit the parameter object |
| `void Show(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | Omit the callback |
| `void Show(string viewKey, string windowKey)` | Window key only |
| `void Show(string viewKey)` | View key only |
| `void ShowDialog(string viewKey, IDialogParameters? parameters, Action<IDialogResult>? dialogCallback, string? windowKey = null)` | Core signature: modal, returns after closing |
| `void ShowDialog(string viewKey, Action<IDialogResult>? dialogCallback = null, string? windowKey = null)` | Omit the parameter object |
| `void ShowDialog(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | Omit the callback |
| `void ShowDialog(string viewKey, string windowKey)` | Window key only |
| `void ShowDialog(string viewKey)` | View key only |
| `Task<IDialogResult> ShowAsync(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | Non-modal, await the result |
| `Task<IDialogResult> ShowDialogAsync(string viewKey, IDialogParameters? parameters = null, string? windowKey = null)` | Modal, await the result |

The second argument to `Show` or `ShowDialog` can be an `IDialogParameters`, an `Action<IDialogResult>`, or a string `windowKey`. When passing a `null` literal, use `parameters:` or `dialogCallback:` to select an overload. Both `Show("Key", null)` and `ShowDialog("Key", null)` are ambiguous.

```csharp
dialog.Show("Key", parameters: null);
dialog.Show("Key", dialogCallback: null);
dialog.ShowDialog("Key", parameters: null);
dialog.ShowDialog("Key", dialogCallback: null);
```

Convenience overloads are equivalent simplifications of the core signature:

```csharp
using RJi.Mvvm.Wpf.Dialogs;
IDialogService dialog = ServiceProvider.GetRequiredService<IDialogService>();

// Show: from full signature to shortest
dialog.Show(
    "Settings",
    new DialogParameters { { "tab", "general" } },
    result => { /* closed callback */ },
    windowKey: "popup");
dialog.Show("Settings", result => { /* callback */ });  // omit parameters
dialog.Show("Settings", new DialogParameters());  // omit callback
dialog.Show("Settings", "popup");  // window key only
dialog.Show("Settings");  // view key only
// ShowDialog: mirrors Show
dialog.ShowDialog(
    "Confirm",
    new DialogParameters { { "message", "Delete?" } },
    result =>
    {
        if (result.Success && result.Button == ButtonResult.Yes) { /* confirmed */ }
    },
    windowKey: "popup");
dialog.ShowDialog("Confirm", result => { });
dialog.ShowDialog("Confirm", new DialogParameters());
dialog.ShowDialog("Confirm", "popup");
dialog.ShowDialog("Confirm");

// Async versions: interface methods with optional parameters
var login = await dialog.ShowAsync("Login");
var confirm = await dialog.ShowDialogAsync("Confirm", new DialogParameters { { "id", 1 } }, "popup");
```

> The `viewKey` is only a lookup key — it **does not parse a query string**; omitted parameters yield an empty collection in `OnDialogOpening`.

Run each call independently. `IDialogService` declares the full callback signature and both asynchronous calls. `DialogServiceExtensions` forwards the four short forms.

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

### Implementing lifecycle and close policies
A dialog data context can implement each of these three optional interfaces independently. Each stage uses the current window data context when it implements the required interface and otherwise falls back to the content view's data context; `IDialogWindow` in the table is implemented by the window.

| Interface | Members | Description |
| --------- | ------- | ----------- |
| `IDialogCloseRequest` | `event Action<DialogCloseResult> RequestClose` | Request close, may fire in background, handled on UI thread |
| `IConfirmDialogClose` | `bool CanCloseDialog()` | Whether closing is allowed; a veto can be retried |
| `IDialogLifecycle` | `void OnDialogOpening(IDialogParameters parameters)` | Called on UI thread before the window shows |
| | `void OnDialogClosed()` | Cleanup after close |
| `IDialogWindow` | `object? DataContext`, `object? Content`, `Window? Owner`, `Style? Style`, `WindowStartupLocation WindowStartupLocation` | Window properties |
| | `bool? DialogResult`, `DialogCloseResult? CloseResult` | WPF modal Boolean result and the close payload submitted by the ViewModel or window. The caller receives `IDialogResult` from the service. |
| | `event EventHandler? Closed`, `event CancelEventHandler? Closing`, `event RoutedEventHandler? Loaded` | Window events |
| | `void Show()`, `bool? ShowDialog()`, `void Close()` | Window behaviors |

```csharp
public partial class ConfirmVM : ObservableObject,
    IDialogLifecycle,       // receive parameters before opening, clean up after close
    IDialogCloseRequest,    // request closing
    IConfirmDialogClose     // confirm or veto closing
{
    [ObservableProperty]
    private string _message = "";

    // IDialogCloseRequest: may fire in the background; handled on the UI thread
    public event Action<DialogCloseResult> RequestClose = delegate { };

    // IDialogLifecycle: called on the UI thread before the window shows
    public void OnDialogOpening(IDialogParameters p) => Message = p.GetValue<string>("message") ?? "";

    // IDialogLifecycle: called after the window closes, for cleanup
    public void OnDialogClosed() { }

    // IConfirmDialogClose: returning false prevents closing and keeps the window open
    public bool CanCloseDialog() => true;

    private void Confirm() => RequestClose(new DialogCloseResult(ButtonResult.Yes));  // submit the close payload
}
public partial class MyDialogWindow : Window, IDialogWindow
{
    public MyDialogWindow() => InitializeComponent();
    public DialogCloseResult? CloseResult { get; set; }  // close payload submitted by the window
}
// services.AddDialogWindow<MyDialogWindow>(); then select via windowKey
```

Default behavior when an interface is not implemented:

| Interface | Default |
| --------- | ------- |
| `IDialogLifecycle` | `OnDialogOpening` and `OnDialogClosed` are not called |
| `IDialogCloseRequest` | The ViewModel cannot request closing via `RequestClose`; the window can still close via `Close()`, `DialogResult`, or `CloseResult` |
| `IConfirmDialogClose` | Closing is allowed (equivalent to `CanCloseDialog()` returning `true`) |

`RequestClose` takes a `DialogCloseResult`. The view model submits the button choice and return parameters when it requests closing.

```csharp
private void Confirm() => RequestClose(
    new DialogCloseResult(ButtonResult.Yes, new DialogParameters { { "reason", "user" } }));
```

`DialogCloseResult` provides `(ButtonResult button)` and `(ButtonResult button, IReadOnlyParameters? parameters)`. `DialogContext(string viewKey, string? windowKey, IReadOnlyParameters? parameters)` captures the request keys and input parameters. The default host uses a `null` `WindowKey`.

| API | Members |
| --- | --- |
| `DialogContext` | `string ViewKey`, `string? WindowKey`, `IReadOnlyParameters Parameters` (input snapshot) |
| `DialogCloseResult` | `ButtonResult Button`, `IReadOnlyParameters Parameters` (output snapshot) |
| `IDialogResult` | `DialogStatus Status`, `bool Success`, `DialogContext Context` (non-null), `Exception? Exception`, `string? ErrorMessage`, `ButtonResult Button`, `IReadOnlyParameters Parameters` |
| `IDialogService.CloseAttemptFailed` | `event EventHandler<DialogCloseAttemptFailedEventArgs>?`. Event arguments contain `ViewKey`, `WindowKey`, `Status`, and `Exception`. |

Callbacks from `Show` / `ShowDialog` and awaited calls to `ShowAsync` / `ShowDialogAsync` use the same `IDialogResult` contract. Both normal closure and terminal execution failures are delivered as results. Closing with Cancel yields `Success == true` and `Button == Cancel`. Closing without a payload yields `Button == None`. Dialog execution failures do not fault the task. Call `result.EnsureSuccess()` to rethrow the original exception explicitly. See [Exception Handling](#5-exception-handling) for where exceptions surface in synchronous callbacks versus asynchronous `await`, and for WPF global diagnostics. `DialogResult` is the built-in implementation constructed by the service. Applications read the outcome through `IDialogResult`, and view models submit `DialogCloseResult` to request closing.

When close confirmation throws, the service raises `CloseAttemptFailed` on the UI thread and logs to `Trace`. The window stays open and the call continues to wait for its terminal result.

> `ButtonResult`: `None`, `OK`, `Cancel`, `Yes`, `No`, `Abort`, `Retry`, `Ignore`.

A view model can submit a button alone or a button with parameters. A custom window can set `CloseResult` and then close through WPF.

```csharp
var buttonOnly = new DialogCloseResult(ButtonResult.Cancel);
var withParameters = new DialogCloseResult(ButtonResult.OK, new DialogParameters("id=1&id=2"));
window.CloseResult = withParameters;
window.Close();
var request = new DialogContext("Views.Confirm", "Windows.Custom", new DialogParameters());
Console.WriteLine($"{request.ViewKey} / {request.WindowKey} / {request.Parameters.Count}");
```

### Configuring window attached properties on content views
`RJi.Mvvm.Wpf.Dialogs.Xaml.DialogProperties` provides attached properties for the dialog content `UserControl`.

| Attached property | Type | Description |
| ----------------- | ---- | ----------- |
| `rji:DialogProperties.WindowStyle` | `Style?` | Window style; `GetWindowStyle(DependencyObject)` / `SetWindowStyle(DependencyObject, Style)` |
| `rji:DialogProperties.WindowStartupLocation` | `WindowStartupLocation` | Startup location. An explicit value overrides the host setting. `GetWindowStartupLocation(DependencyObject)` / `SetWindowStartupLocation(DependencyObject, WindowStartupLocation)` |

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

Use the static methods to read or write window attached properties. A custom window can invoke the close policy when handling a close request.

```csharp
var originalStyle = DialogProperties.GetWindowStyle(contentView);
var originalLocation = DialogProperties.GetWindowStartupLocation(contentView);
DialogProperties.SetWindowStyle(contentView, new Style(typeof(Window)));
DialogProperties.SetWindowStartupLocation(contentView, WindowStartupLocation.CenterOwner);
if (contentView.DataContext is IConfirmDialogClose policy)
    Console.WriteLine(policy.CanCloseDialog());
```

### Third-party window styles

Use a third-party window style with the default dialog and override properties such as its minimum dimensions.

1. Merge the theme into application resources. The default window can use an implicit `Window` style. Use `BasedOn` to select a named window style.
2. Put only the properties you want to override in the content view’s `rji:DialogProperties.WindowStyle`. Set `rji:DialogProperties.WindowStartupLocation` explicitly to choose a startup location.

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

- The HandyControl sample provides an implicit `Window` style in application resources for the default dialog.
- The MaterialDesignThemes sample applies the named style with `BasedOn="{StaticResource MaterialDesignWindow}"`.

For a custom window template, title bar, or buttons, register an `IDialogWindow` and pass its `windowKey` when opening the dialog.

- [Complete HandyControl 3.5.1 dialog window style example](hosts/README.handlycontrol.dialog.en.md)
- [Complete MaterialDesignThemes 5.4.0 dialog window style example](hosts/README.materialdesign.dialog.en.md)

## Infrastructure

### Dispatching to the UI thread and sending messages
`IUIDispatcher`, `IDispatcherMessenger`, and `DispatcherMessengerExtensions` are in `RJi.Mvvm.Wpf.Threading`.

| Interface | Members | Description |
| --------- | ------- | ----------- |
| `IUIDispatcher` | `void Invoke(Action action, DispatcherPriority priority = Normal)` | Synchronously dispatch to the UI thread (inline if already there) |
| | `Task InvokeAsync(Action action, DispatcherPriority priority = Normal)` | Asynchronously dispatch to the UI thread |
| | `bool CheckAccess()` | Whether on the UI thread |
| `IDispatcherMessenger` | `void Register<TMessage>(object recipient, MessageHandler<object, TMessage> handler, DispatchMode mode = UIThread)` | Register handler, `mode` defaults to `UIThread` |
| | `void Send<TMessage>(TMessage message)` | Send using the same default token as Register |

`DispatchMode` describes where handlers run. `UIThread` is the default and queues handlers on the UI dispatcher. Unhandled exceptions go to `DispatcherUnhandledException`. `PublisherThread` runs synchronously on the sender thread, which can catch exceptions.

```csharp
using RJi.Mvvm.Wpf.Threading;
var messenger = ServiceProvider.GetRequiredService<IDispatcherMessenger>();
messenger.Register<DataUpdatedMessage>(this, (r, m) => Value = m.Value);  // default UIThread
messenger.Register<RawMessage>(this, (r, m) => Log(m), DispatchMode.PublisherThread);  // inline on sender thread
messenger.Send(new DataUpdatedMessage(1.5f));  // background send → handler switches to UI thread
var dispatcher = ServiceProvider.GetRequiredService<IUIDispatcher>();
bool onUi = dispatcher.CheckAccess();  // whether on the UI thread
dispatcher.Invoke(() => Text = "Updated");  // synchronous; inline if already on UI thread
dispatcher.Invoke(() => Text = "Updated", DispatcherPriority.Send);  // explicit priority
await dispatcher.InvokeAsync(() => Text = "Updated");  // asynchronous
```

> ⚠️ Use the injected `IDispatcherMessenger`, not `WeakReferenceMessenger.Default`, or handlers won't switch to the UI thread. Use the companion `Send` extension so the token matches.

From a worker task, invoke the dispatcher with the default priority, with an explicit priority, and asynchronously.

```csharp
await Task.Run(async () =>
{
    dispatcher.Invoke(() => Console.WriteLine(dispatcher.CheckAccess()));
    dispatcher.Invoke(() => Console.WriteLine("Background"), DispatcherPriority.Background);
    await dispatcher.InvokeAsync(() => Console.WriteLine("Async"));
});
```

### Aggregating child commands into one entry
Namespace `RJi.Mvvm.Wpf.Commands`. Combines child commands into one bindable entry point; implements `ICommand`.

| Member | Description |
| ------ | ----------- |
| `CompositeCommand()` / `CompositeCommand(CompositeCommandExecutionMode executionMode)` | Construct; default `All` |
| `void AddCommand(ICommand command)` / `void AddCommand(ICommand command, INavigationActivity? activitySource)` | Append child; the latter associates `INavigationActivity`, excluding inactive members from checks and execution |
| `void RemoveCommand(ICommand command)` | Remove and unsubscribe; unregistered instances are ignored |
| `bool CanExecute(object? parameter)` / `void Execute(object? parameter)` | Check / execute |
| `event EventHandler? CanExecuteChanged` | Raised when membership or state changes, refreshing the UI; carries `EventArgs.Empty` |

`CompositeCommandExecutionMode`: `All` (every child ready) and `Any` (at least one ready, skipping those not ready). Empty groups are non-executable; a child exception ends the call without rolling back executed commands.

Compare the default All mode with explicit Any using the same child commands.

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
    public CompositeCommand StartAll { get; } = new();  // All by default; button binds here
    public CompositeCommand StartReady { get; } = new(CompositeCommandExecutionMode.Any);
    public MainWindowViewModel(UnitViewModel unitA, UnitViewModel unitB)
    {
        StartAll.AddCommand(unitA.StartCommand);  // = AddCommand(command, null): always participates
        StartReady.AddCommand(unitB.StartCommand, unitB);  // associate INavigationActivity, skip when inactive
    }
    public void Run()
    {
        if (StartAll.CanExecute(null)) StartAll.Execute(null);
        StartReady.Execute(null);

        // Unregister on view disposal:
        StartAll.RemoveCommand(unitA.StartCommand);
    }
}
```

```xml
<Button Content="Start all" Command="{Binding StartAll}" />
```

`CanExecuteChanged` carries `EventArgs.Empty`; WPF bindings subscribe automatically and re-query `CanExecute`. Manual subscribers read the state from the command:

```csharp
StartAll.CanExecuteChanged += (_, _) => Console.WriteLine($"Can execute: {StartAll.CanExecute(null)}");
```

**Used with `INavigationActivity`**: a device page ViewModel implements the activity interface and registers its command together with its activity state. Commands from inactive pages are skipped in checks and execution, and the button refreshes automatically when the zone switches away — no manual `RaiseCanExecuteChanged` needed.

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

    // Register in the constructor: this is the activity; the command is skipped when inactive
    public DeviceViewModel(CompositeCommand startAll)
    {
        startAll.AddCommand(StartCommand, this);
    }

    // On view disposal:
    startAll.RemoveCommand(StartCommand);
}
```

Once an `activity` is associated, activity changes automatically raise `CanExecuteChanged` and refresh the button — no manual call needed:

```csharp
// Zone switches away → IsActive = false → button disables automatically
// Switches back → IsActive = true → button re-queries CanExecute automatically
```

> A composite command holds strong references to children; call `RemoveCommand` when the child view is released. Creation, registration, unregistration, queries, and execution must happen on the same UI thread; cross-thread calls throw `InvalidOperationException`.

---

# 3. Source Generators
A Roslyn incremental generator emits registration code at compile time. All attributes are in namespace `RJi.Mvvm.Wpf`.

> ⚠️ net48 must be converted to an SDK-style project first (see [Installation](#installation-and-requirements)).
1. Annotate classes
2. Call once in `ConfigureServices`:

```csharp
services.AddGeneratedRegistrations();  // expands to matching registrations; equivalent to manual, can be mixed
```

## Registration attributes for views and windows

| Attribute | Constructor signature | Named params | Default key |
| --------- | --------------------- | ------------ | ----------- |
| `[NavigationTarget]` | `NavigationTargetAttribute()` / `NavigationTargetAttribute(Type viewType)` | `string? Key`, `string[]? Keys` | `{namespace last segment}.{View type name}` |
| `[DialogTarget]` | `DialogTargetAttribute()` / `DialogTargetAttribute(Type viewType)` | same | same |
| `[DialogWindow]` | `DialogWindowAttribute()` | `string? Key` | `{namespace last segment}.{Window type name}` |

`Key` registers one key, `Keys` registers several; both can be specified (all are registered, duplicates deduplicated). Omitting both uses the default key. When `viewType` is omitted, the View is found by convention under `.Views`. Attribute arguments must be compile-time constants: multiple keys require an inline `new[] { ... }`; a previously declared array variable cannot be referenced. When keys come from runtime configuration, use manual registration and build them in `ConfigureServices`.

```csharp
[NavigationTarget]  // find View by convention
public partial class HomeVM : ObservableObject { }
[NavigationTarget(typeof(SpecialView), Key = "sp")]  // explicit View + custom Key
public partial class SpecialVM : ObservableObject { }
[NavigationTarget(typeof(DeviceView), Keys = new[] { "Device.A", "Device.B" })]
public partial class DeviceViewModel : ObservableObject { }
[DialogTarget]
public partial class ConfirmVM { }
[DialogWindow(Key = "popup")]
public partial class PopupWindow { }
```

> Without an explicit View type, naming convention searches `.Views` for `{baseName}` or `{baseName}View`; a miss emits compile error `RJI001`.

## Dependency injection lifetime attributes (12)
Three lifetimes × four registration styles. Constructors: `()` / `(serviceType)` / `(serviceType, implType)`; keyed variants `(key)` / `(serviceType, key)` / `(serviceType, implType, key)`.

| Category | Attributes |
| -------- | ---------- |
| Lifetime | `[AddSingleton]`, `[AddScoped]`, `[AddTransient]` |
| Skip if registered | `[TryAddSingleton]`, `[TryAddScoped]`, `[TryAddTransient]` |
| Keyed | `[AddKeyedSingleton]`, `[AddKeyedScoped]`, `[AddKeyedTransient]` |
| Keyed skip | `[TryAddKeyedSingleton]`, `[TryAddKeyedScoped]`, `[TryAddKeyedTransient]` |

```csharp
[AddSingleton(typeof(IMyService))]  // interface → annotated class
internal class MyService : IMyService { }
[TryAddTransient]  // self, skip if registered
internal class Helper { }
[AddKeyedSingleton(typeof(IMyService), "primary")]  // keyed
internal class PrimaryService : IMyService { }
```

**Generated equivalent code:**

```csharp
services.AddSingleton<IMyService, MyService>();
services.TryAddTransient<Helper>();
services.AddKeyedSingleton<IMyService, PrimaryService>("primary");
```

> `TryAdd*` only applies when the service type is not yet registered; `*Keyed*` distinguishes implementations by key. net48 needs an MSDI version with keyed-service support.

## Generating a strongly typed view model locator
Mark a `partial class` with `[ViewModelLocator]` to generate strongly-typed properties for all registered ViewModels. Collection: ViewModels from view attributes + DI registrations whose implementation class name ends with `ViewModel`, deduplicated; keyed registrations append `_` + key to the property name.

```csharp
[ViewModelLocator]
internal partial class VmLocator { }
// Generated: VmLocator.Instance.HomeViewModel → Ioc.Default.GetRequiredService<HomeViewModel>()
var vm = VmLocator.Instance.HomeViewModel;
```

```xml
<UserControl.DataContext>
    <Binding Source="{x:Static local:VmLocator.Instance}" Path="HomeViewModel"/>
</UserControl.DataContext>
```

---

# 4. Important Notes

## View scopes and resource cleanup
The framework creates a separate DI scope for each view member (and each dialog) and resolves the View and ViewModel from that scope. When the member is replaced, removed, its zone unloads, or creation fails, the framework releases the scope; Microsoft DI then automatically calls `Dispose` / `DisposeAsync` on the services it created that implement `IDisposable` or `IAsyncDisposable`. Implement `IDisposable` (or `IAsyncDisposable`) on the ViewModel when cleanup is needed — there is no need to call `Dispose` manually.

```csharp
public class MyViewModel : ObservableObject, INavigationLifecycle, IDisposable
{
    public void Dispose() => WeakReferenceMessenger.Default.UnregisterAll(this);  // called automatically by DI when the scope is released
}
```

> This applies only to objects resolved from that scope: a singleton ViewModel is disposed with the root container, and when a View already has `DataContext` set, the framework does not resolve a ViewModel from the scope. Scope release runs asynchronously in the background and logs disposal failures to `Trace` rather than throwing to the navigation caller. When `KeepAlive` retains a departing member, its scope is retained with it.

## Messenger default token and restrictions
The framework messenger uses a shared `MessengerToken` for the `Register<T>` / `Send<T>` extensions. **Do not mix** `WeakReferenceMessenger.Default` with the injected `IDispatcherMessenger`, or messages won't arrive.

---

# 5. Exception Handling
Navigation and dialogs deliver terminal failures as result objects rather than throwing automatically. `INavigationResult` and `IDialogResult` expose `EnsureSuccess()` extension methods for exception-based handling; when no callback is supplied and a failure occurs, the framework writes to `System.Diagnostics.Trace`. WPF applications can set up global diagnostics with a `Trace` listener and `Dispatcher.UnhandledException`.

## Result statuses and exception types
Navigation failures are located through `INavigationResult.Status`, with `Exception` / `ErrorMessage` giving the original cause. `Success` is `true` only for `NavigationStatus.Success`.

| Navigation failure | Status |
| ------------------ | ------ |
| Find zone, validate host, find view registration | `ViewZoneNotFound`, `InvalidContentHost`, `ViewNotFound` |
| Confirmation, creation, binding | `ConfirmationFailed`, `ViewCreationFailed`, `ViewModelBindingFailed` |
| Exit, activation, enter hooks | `ViewExitFailed`, `ViewActivationFailed`, `ViewEnterFailed` |
| Reuse check or retention policy | `ViewReuseCheckFailed`, `ViewCachePolicyFailed` |
| History policy and update | `HistoryPolicyFailed`, `HistoryUpdateFailed` |
| Instance not found | `ViewInstanceNotFound` |

```csharp
nav.NavigateTo("Main", "NonExistentView", null, result =>
{
    if (result.Success) return;  // true only when the status is Success
    Console.WriteLine($"[{result.Status}] {result.ErrorMessage}");
    if (result.Status == NavigationStatus.ViewNotFound) { /* view not registered */ }
    if (result.Exception != null) Console.WriteLine(result.Exception.Message);
});
```

`NavigationException` has four constructor overloads; `Status` is set only by the overloads that take a status:

```csharp
throw new NavigationException("message");  // Status = null
throw new NavigationException("message", NavigationStatus.ViewNotFound);  // Status set
throw new NavigationException("message", innerException);  // with inner exception
throw new NavigationException("message", NavigationStatus.ViewNotFound, innerException);  // both
```

`IDialogResult.Status` reports the terminal outcome. `Context` preserves the request keys, `Exception` stores the original exception, and `ErrorMessage` comes from its message. `DialogStatus` includes `Success`, `ViewNotFound`, `WindowNotFound`, `ViewCreation`, `ViewModelBinding`, `WindowCreation`, `WindowConfiguration`, `Opening`, `Display`, `CloseConfirmation`, `CloseRequest`, `ClosedNotification`, and `Cleanup`. `CloseConfirmation` is used for the close-attempt event. Each dialog uses a dedicated DI scope that is released before the terminal result is delivered.

| Exception | Constructors | Readable properties |
| --------- | ------------ | ------------------- |
| `NavigationException` | `(string message)` / `(string message, NavigationStatus status)` / `(string message, Exception inner)` / `(string message, NavigationStatus status, Exception inner)` | `NavigationStatus? Status` |
| `ViewNotFoundException` | `(string viewKey)` | `string ViewKey` |
| `ViewZoneNotFoundException` | `(string viewZoneName)` | `string ViewZoneName` |
| `ViewModelNotFoundException` | `(string viewKey, Type viewModelType)` | `string ViewKey`, `Type ViewModelType` |
| `ViewZoneAlreadyRegisteredException` | `(string viewZoneName)` | `string ViewZoneName` |
| `DialogException` | `(string message)` / `(string message, Exception inner)` | inherits `Exception` |
| `DialogViewNotFoundException` | `(string viewKey)` | `string ViewKey` |
| `DialogWindowNotFoundException` | `(string windowKey)` | `string WindowKey` |
| `DialogWindowContentException` | `(string viewKey)` | `string ViewKey` |
| `DialogViewTypeNotSupportedException` | `(Type viewType)` | `Type ViewType` |
| `DialogLifecycleException` | `(string viewKey, string? windowKey, Type? dataContextType)` | `string ViewKey`, `string? WindowKey`, `Type DataContextType` |
| `InvalidOperationException` | Key conflict, cross-thread call, etc. | — |

Construct `DialogException` with `DialogException(string message)` or `DialogException(string message, Exception inner)`.

Construct the typed exceptions in a custom implementation or test as shown below.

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

## Opting into exceptions with EnsureSuccess()

| Extension method | Declaring class / namespace | Behavior |
| ---------------- | --------------------------- | -------- |
| `void EnsureSuccess(this INavigationResult result)` | `NavigationResultExtensions`, `RJi.Mvvm.Wpf.Navigation` | Returns when `Success`; otherwise rethrows `Exception` with its original stack if present, or throws `InvalidOperationException` containing `ViewZoneName` and `Status` |
| `void EnsureSuccess(this IDialogResult result)` | `DialogResultExtensions`, `RJi.Mvvm.Wpf.Dialogs` | Returns when `Success`; otherwise rethrows `Exception` with its original stack if present, or throws `InvalidOperationException` containing `ViewKey`, `WindowKey`, and `Status` |

A `null` `result` throws `ArgumentNullException`. `EnsureSuccess()` does nothing when `Success` is `true`, so canceling a dialog (`Success == true`, `Button == Cancel`) is not treated as a failure.

Where the exception surfaces depends on the entry point:
- Synchronous `NavigateTo`, `Show`, and `ShowDialog` deliver results in a callback on the UI thread. Calling `EnsureSuccess()` inside that callback throws to the WPF Dispatcher (`Dispatcher.UnhandledException`), not back to the original caller.
- Asynchronous `ShowAsync`, `ShowDialogAsync`, and task-based `IViewZone.RemoveView` return `Task<...>`. Terminal failures do not fault the task; check `Success` or call `EnsureSuccess()` after `await`, where `try/catch` can handle the original exception. In an unhandled `async void` event handler, the exception also reaches `Dispatcher.UnhandledException`.
- When a callback is supplied, the framework does not write to `Trace`; without a callback, failures go to `Trace`. Exceptions thrown by navigation event subscribers are caught by the framework and written to `Trace` without interrupting other subscribers.

Navigation session (starting/completed events and `NavigateTo` callback):

```csharp
var navigation = manager.ViewZones["Main"].NavigationService;
navigation.NavigationStarting += (_, start) =>
    Console.WriteLine($"Starting {start.RequestId}: {start.ViewZoneName}/{start.ViewKey}");
navigation.NavigationCompleted += (_, end) =>
    Console.WriteLine($"Completed {end.Request.Id}: {end.Result.Status}, CanGoBack={end.CanGoBack}");

manager.NavigateTo("Main", "Views.Home", null, result =>
{
    result.EnsureSuccess();  // synchronous callback: exception goes to Dispatcher.UnhandledException
});
```

Task-based navigation:

```csharp
try
{
    var result = await manager.ViewZones["Tabs"].RemoveView("Device.A");
    result.EnsureSuccess();  // throws into the current await context on failure
}
catch (Exception error)
{
    Console.WriteLine($"Removal failed: {error.Message}");
}
```

Dialog session (synchronous callback, asynchronous `await`, and close-attempt notification):

```csharp
dialog.CloseAttemptFailed += (_, e) =>
    Console.WriteLine($"Close confirmation failed: {e.ViewKey}/{e.WindowKey} {e.Status} {e.Exception.Message}");

// Synchronous: Show / ShowDialog + callback; EnsureSuccess throws to the WPF Dispatcher
dialog.Show("Settings", result =>
{
    result.EnsureSuccess();
    if (result.Button == ButtonResult.Yes) { /* confirmed */ }
});

// Asynchronous: await yields the same IDialogResult contract without faulting the task
try
{
    var result = await dialog.ShowDialogAsync("Settings");
    result.EnsureSuccess();
    if (result.Button == ButtonResult.Yes) { /* confirmed */ }
}
catch (Exception error)
{
    Console.WriteLine($"Dialog failed: {error.Message}");
}
```

`IDialogService.CloseAttemptFailed` is raised on the UI thread when close confirmation throws. `DialogCloseAttemptFailedEventArgs` provides `string ViewKey`, `string? WindowKey`, `DialogStatus Status` (always `DialogStatus.CloseConfirmation`), and `Exception`. The window stays open and the call continues waiting for the terminal result.

## Configuring WPF global diagnostics
Register a `Trace` listener and subscribe to `Dispatcher.UnhandledException` in `App : RJiApplication` to observe callback-less failures, exceptions deliberately thrown by `EnsureSuccess()`, and unhandled UI-thread exceptions in one place:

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
        Trace.TraceError("Unhandled exception: {0}", args.Exception);
        args.Handled = true;  // set according to your application policy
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

The framework writes to `Trace` for callback-less navigation failures, callback-less dialog terminal failures, navigation and zone collection event subscriber exceptions, close-confirmation failures, and cleanup errors. Exceptions thrown by `EnsureSuccess()` in synchronous callbacks or `async void` handlers, as well as uncaught `IDispatcherMessenger` exceptions in `DispatchMode.UIThread`, reach `Dispatcher.UnhandledException`.

## License
MIT License
