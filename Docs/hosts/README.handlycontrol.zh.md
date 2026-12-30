# HandyControl 区域宿主

此示例展示同时显示全部成员的 `ItemsControl`、单标签活动的 `TabControl` 与单内容的 `ContentControl`。
示例使用 HandyControl 3.5.1。

## 项目与主题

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

## 声明并操作三个宿主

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

## 常见宿主控件与适配器工作量

RJi 默认映射 `ContentControl`（单视图）、`ItemsControl`（全活动）和 `TabControl`（单活动标签）。查找从控件运行时类型开始，沿 `BaseType` 向上匹配；`Selector` 本身没有默认映射。设置 `rji:ViewZone.Name` 才启用区域。附接时宿主须为空，请勿预置 `Content`、`Items` 或 `ItemsSource`。区域支持单活动和全活动，无法只激活成员子集。

### 按 WPF 基类分组

| WPF 基类 | 代表控件 | 默认命中 | 活动模型 | 是否需要自定义 | 工作量 |
| --- | --- | --- | --- | --- | --- |
| `ContentControl` | `Card`、`Badge`、`TransitioningContentControl`、`CarouselItem`、`Col`、`CoverViewContent`、`Empty`、`Gravatar`、`LoadingBase`（抽象类）、`RibbonTabHeader`、`RunningBlock`、`SelectableItem`、`SlidingTabContainer`、`Tag`、`Dialog` | `ContentControl` | 单活动，单视图 | 否。`TransitioningContentControl` 的过渡效果由控件提供。 | 0 行 |
| `ItemsControl`（含 `HeaderedItemsControl`） | `StepBar`、`ButtonGroup`、`ElementGroup`、`RibbonTabHeaderItemsControl`、`RibbonGroup`、`RibbonTab`、`TagContainer` | `ItemsControl` | 全活动 | 否。批量装填用 `AddView`。 | 0 行 |
| WPF `TabControl` | `HandyControl.Controls.TabControl` | `TabControl` | 单活动标签 | 默认 WPF `TabItem` 类型的容器可直接用。需要 HC 原生容器时用 [DeviceTabAdapter](#注册自定义适配器)。只改标题也可用 `ItemContainerStyle`。 | 默认 0 行。换原生容器重写 1 个 `CreateItem`。 |
| `ListBox` | `CheckComboBox`、`Transfer`、`PropertyItemsControl` | 沿 `Selector` 命中 `ItemsControl` | 默认全活动 | 多选和复选场景使用业务数据绑定，由 ViewModel 驱动导航。 | 0 行区域适配器代码 |
| `Selector` | `Ribbon` | `ItemsControl` | 默认全活动 | 需要单活动时注册 `SelectorViewZoneAdapterBase<Ribbon>` 的派生适配器。 | 仅切换活动模型可用空派生类。专用容器重写 1 个 `CreateItem`。 |
| `Control` | `SimpleItemsControl`、`RegularItemsControl`、`Carousel` | 无 | 未匹配区域模型 | 建议将控件放在成员 View 内。作为区域宿主需自行实现适配器。 | 见非 `Selector` 档 |

### 工作量分档

| 工作量 | 何时使用 | 实现方式 |
| --- | --- | --- |
| 0 行 | 现有 `ContentControl`、`ItemsControl` 与 `TabControl` 映射已符合需求。 | 给空宿主声明 `rji:ViewZone.Name`。 |
| 1 个 `CreateItem` | `Selector` 派生宿主需要原生成员容器。 | 继承 `SelectorViewZoneAdapterBase<TControl>`。基类处理成员增删、清空、按索引恢复和选择回滚，子类重写 `CreateItem`。 |
| 0 至 1 个 `OnAttached` 校验 | `Selector` 派生宿主需要单活动，且沿用现有成员容器。 | 注册单选基类的派生类。控件暴露 `SelectionMode` 时，按需在 `OnAttached` 校验 `SelectionMode.Single`，并调用基类。 |
| 5 个成员方法加 `AllActive` | 非 `Selector` 的 `ItemsControl` 派生宿主要换容器，并继续保持全活动。 | 继承 `ViewZoneAdapterBase<TControl>`。除重写 `CreateItem` 外，还要实现 `Insert`、`Remove`、`Clear`、`Restore`、`Select`，并重写 `AllActive` 返回 `true`。为一个空派生宿主类型注册，避免覆盖整个 `ItemsControl` 映射。仅需卡片外观时，可让成员 View 的根元素直接使用 `hc:Card`，保持 0 行适配器代码。 |
| 不建议自定义区域宿主 | 多选控件、层级控件。 | 绑定自有业务数据，或把整个控件放进一个成员 View。 |

`HandyControl.Controls.TabItem` 是 `TabControl` 的成员容器。将区域名设在标签宿主上。

## 注册自定义适配器

标签标题绑定到内容视图的 `DeviceViewModel.DisplayName`，随设备名称更新。绑定无值时显示 `Device`。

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

将各代码块保存为对应文件，把 `xxx` 换成所用的 RJi.Mvvm.Wpf 包版本，从项目目录运行 `dotnet run --framework net8.0-windows`。
`AddGeneratedRegistrations()` 注册标签适配器。点击设备按钮切换活动视图，点击 `Clear all` 清空三个区域。
