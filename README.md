# RJi.Mvvm.Wpf

[中文](README.zh.md)

A WPF MVVM framework built on `CommunityToolkit.Mvvm` and `Microsoft.Extensions.DependencyInjection` (.NET 8 / .NET Framework 4.8). It brings view-zone navigation, dialogs, commands, messaging, ordered parameters, and DI together in one lightweight package, leaving application modularity to the host project's own composition.

> **⚠️ .NET Framework 4.8**: Source generators require SDK-style project (`Microsoft.NET.Sdk`) with `<LangVersion>latest</LangVersion>`. See the full docs for migration steps.

The primary use case is **industrial automation (工控) development**. Each named view zone owns a collection of view instances. `NavigateTo` uses that collection to reuse or create views.

- **MVVM Foundation** — ObservableObject, RelayCommand, Messenger with automatic UI thread dispatch
- **Compile-time Registration** — A Roslyn incremental source generator emits explicit View–ViewModel bindings, DI registrations (12 lifetime attributes), ViewModel locators, and host-adapter mappings as C# source (`[NavigationTarget]`, `[DialogTarget]`, `[AddSingleton]`, `[ViewModelLocator]`, `[ViewZoneAdapter]`, etc.), applied with a single `AddGeneratedRegistrations()` call. CommunityToolkit.Mvvm's `[ObservableProperty]` and `[RelayCommand]` generators complement it. No startup assembly scanning or naming-convention reflection is involved
- **View-zone navigation** — ContentControl, TabControl and ItemsControl with lifecycle, history, instance reuse and extensible host adapters
- **Zone membership** — `IViewZoneManager` manages members by zone name, and `IViewZone.ViewsStateChanged` reports committed member and activity snapshots
- **Dialog Windows** — Built-in DialogWindow with lifecycle hooks, custom window support, and awaitable `ShowAsync` / `ShowDialogAsync`
- **DI Container** — `IServiceCollection`-based, 12 DI attributes covering all lifetimes
- **Navigation Service** — Zone registry, navigation confirmation (callback pattern), ViewModel locator, and start/complete notifications on each zone’s navigation service
- **UI Thread Dispatching** — `IUIDispatcher` interface for safe background-to-UI thread operations
- **Composite Commands** — `CompositeCommand` combines child commands into one button entry with `All` / `Any` execution modes

Dialog window style examples: [HandyControl (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.dialog.en.md) / [HandyControl (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.dialog.zh.md) · [MaterialDesignThemes (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.dialog.en.md) / [MaterialDesignThemes (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.dialog.zh.md)

## 4.0.1

4.0.1 tightens `NavigationHistoryEntry` into a read-only output model: its constructors are now internal and `Timestamp` is immutable. Entries are created by the navigation engine and read from `Journal.BackStack` / `CurrentEntry`. The Demo now references the published NuGet package and aligns namespaces with folders. See the [full changelog](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/CHANGELOG.md).

## 4.0.0

4.0.0 is a breaking upgrade from 3.0.0: navigation moves to named view zones with per-view DI scopes, membership APIs, ordered parameters, and refreshed dialog results.

- The three built-in adapters cover `ContentControl`, `TabControl`, and `ItemsControl`. The first two have at most one active member, and `ItemsControl` keeps all members active. Built-in and custom adapters share `IViewZoneHostAdapter`. Register custom adapters by control type with `AddViewZoneAdapter` or `[ViewZoneAdapter]`. Lookup checks the runtime type and then its base types. The latest registration for a type wins. `ListBox` uses the `ItemsControl` adapter by default. Register a custom `SelectorViewZoneAdapterBase<TControl>` for the list type to support single selection and restore the prior selection when leaving is vetoed.
- Use `IViewZoneManager` to locate a zone by name. Each zone identifies members by `ViewZoneEntry.ViewKey` and supports `AddView`, `RemoveView`, and `RemoveAllViews`. Membership operations leave the journal unchanged. Clearing a zone confirms with active members and commits once, preserving the zone registration, shared context, and journal. `CreateScope()` and `AddView(viewKey, createScope: true)` isolate identically named child zones. Read member snapshots through `ViewsState` or `GetViewsState`, and subscribe to `ViewsStateChanged` on the zone instance.
- A zone's `NavigationService` exposes `Journal`, `NavigationStarting`, and `NavigationCompleted`. The completion event and navigation callback share the same read-only `INavigationResult`. `NavigationStatus.Success` is the success status. `LimitNavigationHistory` caps the total history per zone, including the current entry and entries in both directions.
- `INavigationLifecycle` reports entry and exit through `OnNavigationEntered` and `OnNavigationExiting`. `INavigationReusePolicy`, `INavigationRetentionPolicy`, and `INavigationHistoryRecordingPolicy` govern reuse, retention, and history recording. `IConfirmNavigationRequest` handles leave confirmation.
- `NavigationParameters` and `DialogParameters` are ordered, multi-value collections with read-only indexers. `Add` appends values, single-value reads return the first value, and `GetValues<T>` reads repeats in order. Navigation appends explicit parameters after query-string values. Read the registration key through `NavigationContext.ViewKey`. Entry-point parameters remain writable, and contexts, history entries, and dialog results expose `IReadOnlyParameters` snapshots.
- `Show` and `ShowDialog` deliver `IDialogResult` through callbacks. `ShowAsync` and `ShowDialogAsync` return it after dialog scope cleanup. Read the button through `Button` and submit a `DialogCloseResult` through `RequestClose` or `IDialogWindow.CloseResult`. `CloseAttemptFailed` reports a close-confirmation exception while the dialog remains open for another attempt. Navigation and dialog results support `EnsureSuccess()`.
- In XAML use `ViewZone.InitialView` and `ViewZone.Context` for the initial view and shared data. Use `DialogProperties.WindowStyle` and `DialogProperties.WindowStartupLocation` to customize the dialog host. The XAML namespace URI is `http://rji.mvvm.wpf/xaml` (changed from `http://rji.mvvm.wpf/views` in 3.0.0), with the `rji` prefix unchanged. In C#, the exported types are `RJi.Mvvm.Wpf.Navigation.Xaml.ViewZone` and `RJi.Mvvm.Wpf.Dialogs.Xaml.DialogProperties`; the latter replaces `RJi.Mvvm.Wpf.Dialogs.XamlExports.Dialog`.

[Full upgrade notes](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/CHANGELOG.md) [GitHub project](https://github.com/EERichardji/RJi.Mvvm.Wpf-)

---

## 3.0.0

When upgrading from 2.2.0:

- Navigation views and their ViewModels share a DI scope per view instance. Scoped dependencies are released when the view is evicted or its zone unloads. Worker-thread navigation requests are queued to the WPF dispatcher. Use the navigation callback to observe completion.
- Unhandled `UIThread` message-handler exceptions now reach the WPF application's `DispatcherUnhandledException` event.
- Navigation and dialogs can use the same key independently. Reusing a key for a different View or ViewModel within the same category throws during registration.
- Dialog result callbacks run after the service clears the window content and data context. The new `ShowAsync` and `ShowDialogAsync` methods return awaitable results.

---

[Full Documentation (English)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.en.md) | [完整文档 (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.zh.md)

Theme host examples: [HandyControl (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.en.md) / [HandyControl (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.handlycontrol.zh.md) · [MaterialDesignThemes (EN)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.en.md) / [MaterialDesignThemes (中文)](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/hosts/README.materialdesign.zh.md)

Demo application (references the public NuGet package `RJi.Mvvm.Wpf` 4.0.0): [Demo/](Demo/)
