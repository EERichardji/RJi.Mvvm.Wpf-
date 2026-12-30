# HandyControl view-zone hosts

This example shows an all-active `ItemsControl`, a single-active `TabControl`, and a single-view `ContentControl`.
It uses HandyControl 3.5.1.

## Project and theme

`HostSample.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup>
        <OutputType>WinExe</OutputType>
        <TargetFrameworks>net8.0-windows;net48</TargetFrameworks>
        <UseWPF>true</UseWPF>
        <LangVersion>latest</LangVersion>
    </PropertyGroup>
    <ItemGroup>
        <PackageReference Include="RJi.Mvvm.Wpf" Version="xxx" />
        <PackageReference Include="HandyControl"
                          Version="3.5.1" />
    </ItemGroup>
</Project>
```

`App.xaml`

```xml
<rji:RJiApplication x:Class="HostSample.App"
                   xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   xmlns:rji="http://rji.mvvm.wpf/xaml"
                   ShutdownMode="OnMainWindowClose">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="pack://application:,,,/HandyControl;component/Themes/SkinDefault.xaml" />
                <ResourceDictionary Source="pack://application:,,,/HandyControl;component/Themes/Theme.xaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</rji:RJiApplication>
```

`App.xaml.cs`

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.IoC;
using RJi.Mvvm.Wpf.Navigation;
using System.Windows;
using System.Windows.Controls;

namespace HostSample;

public partial class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddGeneratedRegistrations();
        services.AddViewToNavigation<DeviceView, DeviceViewModel>("Device/A", "Device/B");
    }

    protected override Window CreateShell() => new MainWindow(
        ServiceProvider.GetRequiredService<IViewZoneManager>());
}

public sealed class DeviceView : UserControl
{
    public DeviceView()
    {
        var name = new TextBlock { Margin = new Thickness(8) };
        name.SetBinding(TextBlock.TextProperty, nameof(DeviceViewModel.DisplayName));
        Content = name;
    }
}

public sealed partial class DeviceViewModel : ObservableObject, INavigationLifecycle
{
    [ObservableProperty]
    private string _displayName = "Device";

    public void OnNavigationEntered(NavigationContext navigationContext) =>
        DisplayName = navigationContext.ViewKey == "Device/A" ? "Device A" : "Device B";

    public void OnNavigationExiting(NavigationContext navigationContext) { }
}
```

## Declaring and operating the three hosts

`MainWindow.xaml`

```xml
<Window x:Class="HostSample.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:rji="http://rji.mvvm.wpf/xaml"
        xmlns:hc="https://handyorg.github.io/handycontrol"
        Title="HandyControl view zones" Width="720" Height="320" Loaded="OnLoaded">
    <Window.Resources>
        <Style TargetType="ItemsControl">
            <Setter Property="Foreground" Value="{DynamicResource PrimaryTextBrush}" />
            <Setter Property="Background" Value="{DynamicResource RegionBrush}" />
        </Style>
        <Style TargetType="ContentControl">
            <Setter Property="Foreground" Value="{DynamicResource PrimaryTextBrush}" />
            <Setter Property="Background" Value="{DynamicResource RegionBrush}" />
        </Style>
    </Window.Resources>
    <DockPanel Margin="16">
        <StackPanel DockPanel.Dock="Top" Orientation="Horizontal" Margin="0,0,0,12">
            <Button Content="Show device A" Margin="0,0,8,0" Click="OnShowDeviceA" />
            <Button Content="Show device B" Margin="0,0,8,0" Click="OnShowDeviceB" />
            <Button Content="Clear all" Click="OnClear" />
        </StackPanel>
        <UniformGrid Columns="3">
            <GroupBox Header="All members" Margin="0,0,8,0">
                <ItemsControl rji:ViewZone.Name="Devices.Items" />
            </GroupBox>
            <GroupBox Header="Tabs" Margin="0,0,8,0">
                <hc:TabControl rji:ViewZone.Name="Devices.Tabs"
                               ShowCloseButton="False" CanBeClosedByMiddleButton="False"
                               ShowContextMenu="False" />
            </GroupBox>
            <GroupBox Header="Single content">
                <ContentControl rji:ViewZone.Name="Devices.Content" />
            </GroupBox>
        </UniformGrid>
    </DockPanel>
</Window>
```

`MainWindow.xaml.cs`

```csharp
using RJi.Mvvm.Wpf.Navigation;
using System.Windows;
using System.Windows.Threading;

namespace HostSample;

public partial class MainWindow : Window
{
    private static readonly string[] ViewZoneNames = { "Devices.Items", "Devices.Tabs", "Devices.Content" };
    private readonly IViewZoneManager _viewZoneManager;

    public MainWindow(IViewZoneManager viewZoneManager)
    {
        _viewZoneManager = viewZoneManager;
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await Dispatcher.Yield(DispatcherPriority.Background);
        foreach (var viewZoneName in ViewZoneNames)
            _viewZoneManager.AddView(viewZoneName, "Device/A");

        ShowDevice("Device/B");
    }

    private void OnShowDeviceA(object sender, RoutedEventArgs e) => ShowDevice("Device/A");

    private void OnShowDeviceB(object sender, RoutedEventArgs e) => ShowDevice("Device/B");

    private void ShowDevice(string viewKey)
    {
        foreach (var viewZoneName in ViewZoneNames)
            _viewZoneManager.NavigateTo(viewZoneName, viewKey, result => result.EnsureSuccess());
    }

    private async void OnClear(object sender, RoutedEventArgs e)
    {
        foreach (var viewZoneName in ViewZoneNames)
        {
            var result = await _viewZoneManager.RemoveAllViews(viewZoneName);
            result.EnsureSuccess();
        }
    }
}
```

## Common host controls and adapter effort

RJi maps `ContentControl` (single view), `ItemsControl` (all-active), and `TabControl` (single-active tabs) by default. Lookup starts at the control’s runtime type and walks up `BaseType`. `Selector` has no mapping of its own. Set `rji:ViewZone.Name` to enable the zone. The host must be empty at attachment, so leave `Content`, `Items`, and `ItemsSource` unset. Zones support single-active and all-active behavior. They cannot activate a subset of members.

### Grouped by WPF base class

| WPF base class | Representative controls | Default mapping | Activity model | Custom adapter needed | Effort |
| --- | --- | --- | --- | --- | --- |
| `ContentControl` | `Card`, `Badge`, `TransitioningContentControl`, `CarouselItem`, `Col`, `CoverViewContent`, `Empty`, `Gravatar`, `LoadingBase` (abstract), `RibbonTabHeader`, `RunningBlock`, `SelectableItem`, `SlidingTabContainer`, `Tag`, `Dialog` | `ContentControl` | Single-active, one view | No. `TransitioningContentControl` provides its own transitions. | 0 lines |
| `ItemsControl` (including `HeaderedItemsControl`) | `StepBar`, `ButtonGroup`, `ElementGroup`, `RibbonTabHeaderItemsControl`, `RibbonGroup`, `RibbonTab`, `TagContainer` | `ItemsControl` | All-active | No. Use `AddView` to populate in bulk. | 0 lines |
| WPF `TabControl` | `HandyControl.Controls.TabControl` | `TabControl` | Single-active tabs | The default WPF `TabItem` container works as-is. For a native HC container, use [DeviceTabAdapter](#registering-a-custom-adapter). For titles alone, `ItemContainerStyle` is also available. | 0 lines by default. Override one `CreateItem` method for native containers. |
| `ListBox` | `CheckComboBox`, `Transfer`, `PropertyItemsControl` | `ItemsControl` through `Selector` | All-active by default | For multiple selections or checked items, bind application data and drive navigation from the ViewModel. | 0 lines of zone adapter code |
| `Selector` | `Ribbon` | `ItemsControl` | All-active by default | For single-active behavior, register an adapter derived from `SelectorViewZoneAdapterBase<Ribbon>`. | An empty subclass can switch the activity model. Override one `CreateItem` method for a dedicated container. |
| `Control` | `SimpleItemsControl`, `RegularItemsControl`, `Carousel` | None | No matching zone model | Place the control inside a member view. Hosting a zone directly requires a custom adapter. | See the non-`Selector` tier |

### Effort tiers

| Effort | When to use it | Implementation |
| --- | --- | --- |
| 0 lines | The default `ContentControl`, `ItemsControl`, or `TabControl` mapping meets the need. | Set `rji:ViewZone.Name` on the empty host. |
| One `CreateItem` override | A `Selector`-derived host needs a native member container. | Derive from `SelectorViewZoneAdapterBase<TControl>`. The base handles insertion, removal, clearing, indexed restoration, and selection rollback. Override `CreateItem`. |
| Zero or one `OnAttached` check | A `Selector`-derived host needs single-active behavior with its existing containers. | Register a subclass of the selector adapter. If the host exposes `SelectionMode`, check `SelectionMode.Single` in `OnAttached` as needed and call the base hook. |
| Five member methods plus `AllActive` | An `ItemsControl`-derived host outside the `Selector` hierarchy needs different containers while keeping every member active. | Derive from `ViewZoneAdapterBase<TControl>`. In addition to overriding `CreateItem`, implement `Insert`, `Remove`, `Clear`, `Restore`, and `Select`, and override `AllActive` to return `true`. Register it for a dedicated empty host subclass to avoid replacing the global `ItemsControl` mapping. For card styling alone, use `hc:Card` as the member view’s root and keep adapter code at zero lines. |
| Use application data or a member view | Multi-select and hierarchical controls. | Bind your own data or place the entire control inside one member view. |

`HandyControl.Controls.TabItem` is a member container for `TabControl`. Set the zone name on the tab host.

## Registering a custom adapter

The tab header binds to the content view's `DeviceViewModel.DisplayName` and updates when the device name changes. The header displays `Device` when the binding has no value.

`DeviceTabAdapter.cs`

```csharp
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;
using System.Windows.Data;

namespace HostSample;

[ViewZoneAdapter(typeof(HandyControl.Controls.TabControl))]
public sealed class DeviceTabAdapter : SelectorViewZoneAdapterBase<HandyControl.Controls.TabControl>
{
    public override object CreateItem(object view)
    {
        var tab = new HandyControl.Controls.TabItem { Content = view };
        tab.SetBinding(HandyControl.Controls.TabItem.HeaderProperty,
            new Binding($"DataContext.{nameof(DeviceViewModel.DisplayName)}")
            {
                Source = view,
                FallbackValue = "Device",
                TargetNullValue = "Device"
            });
        return tab;
    }
}
```

Save each code block to its named file, replace `xxx` with the RJi.Mvvm.Wpf package version you are using, and run `dotnet run --framework net8.0-windows` from the project directory.
`AddGeneratedRegistrations()` registers the tab adapter. Use the device buttons to switch the active view and `Clear all` to empty the three zones.
