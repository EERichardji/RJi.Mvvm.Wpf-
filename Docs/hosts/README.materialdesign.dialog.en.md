# Material Design dialog window styles

This example uses the framework’s default dialog window.
The content view applies the MaterialDesignThemes 5.4.0 window style through `rji:DialogProperties.WindowStyle`.

## Project and theme

`DialogStyleSample.csproj`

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
        <PackageReference Include="MaterialDesignThemes" Version="5.4.0" />
        <PackageReference Include="MaterialDesignColors" Version="5.4.0" />
    </ItemGroup>
</Project>
```

`MaterialDialogResources.xaml`

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:md="http://materialdesigninxaml.net/winfx/xaml/themes">
    <ResourceDictionary.MergedDictionaries>
        <md:BundledTheme BaseTheme="Light"
                         PrimaryColor="Indigo"
                         SecondaryColor="Teal" />
        <ResourceDictionary Source="pack://application:,,,/MaterialDesignThemes.Wpf;component/Themes/MaterialDesign3.Defaults.xaml" />
        <ResourceDictionary Source="pack://application:,,,/MaterialDesignThemes.Wpf;component/Themes/MaterialDesignTheme.Window.xaml" />
    </ResourceDictionary.MergedDictionaries>

</ResourceDictionary>
```

`App.xaml`

```xml
<rji:RJiApplication x:Class="DialogStyleSample.App"
                   xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   xmlns:rji="http://rji.mvvm.wpf/xaml">
    <Application.Resources>
        <ResourceDictionary Source="MaterialDialogResources.xaml" />
    </Application.Resources>
</rji:RJiApplication>
```

`App.xaml.cs`

```csharp
using Microsoft.Extensions.DependencyInjection;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Dialogs;
using RJi.Mvvm.Wpf.IoC;
using System.Windows;

namespace DialogStyleSample;

public partial class App : RJiApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddGeneratedRegistrations();
        services.AddViewToDialog<InspectionDialogView, InspectionDialogViewModel>("Inspection.Result");
    }

    protected override Window CreateShell() => new MainWindow(
        ServiceProvider.GetRequiredService<IDialogService>());
}
```

## Declaring and opening the dialog

`MainWindow.xaml`

```xml
<Window x:Class="DialogStyleSample.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Inspection station" Width="460" Height="230">
    <StackPanel Margin="24">
        <Button Content="Open inspection result" HorizontalAlignment="Left" Click="OnOpenDialog" />
        <TextBlock x:Name="DialogOutcome" Margin="0,16,0,0" TextWrapping="Wrap" />
    </StackPanel>
</Window>
```

`MainWindow.xaml.cs`

```csharp
using RJi.Mvvm.Wpf.Dialogs;
using System.Windows;

namespace DialogStyleSample;

public partial class MainWindow : Window
{
    private readonly IDialogService _dialogService;

    public MainWindow(IDialogService dialogService)
    {
        _dialogService = dialogService;
        InitializeComponent();
    }

    private void OnOpenDialog(object sender, RoutedEventArgs e)
    {
        _dialogService.ShowDialog("Inspection.Result", parameters: null, dialogCallback: OnDialogClosed);
    }

    private void OnDialogClosed(IDialogResult result)
    {
        DialogOutcome.Text = result.Success
            ? $"Dialog closed: {result.Button}"
            : $"Dialog status: {result.Status}. {result.ErrorMessage}";
    }
}
```

`InspectionDialogView.xaml`

```xml
<UserControl x:Class="DialogStyleSample.InspectionDialogView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:rji="http://rji.mvvm.wpf/xaml"
             rji:DialogProperties.WindowStartupLocation="CenterOwner">
    <rji:DialogProperties.WindowStyle>
        <Style TargetType="Window" BasedOn="{StaticResource MaterialDesignWindow}">
            <Setter Property="MinWidth" Value="420" />
            <Setter Property="MinHeight" Value="140" />
        </Style>
    </rji:DialogProperties.WindowStyle>
    <StackPanel Margin="24">
        <TextBlock Text="Equipment inspection completed." />
        <Button Content="OK" Margin="0,16,0,0" HorizontalAlignment="Right" Click="OnAcknowledge" />
    </StackPanel>
</UserControl>
```

`InspectionDialogView.xaml.cs`

```csharp
using RJi.Mvvm.Wpf.Dialogs;
using System;
using System.Windows;
using System.Windows.Controls;

namespace DialogStyleSample;

public partial class InspectionDialogView : UserControl
{
    public InspectionDialogView() => InitializeComponent();

    private void OnAcknowledge(object sender, RoutedEventArgs e)
    {
        if (DataContext is InspectionDialogViewModel model)
            model.Acknowledge();
    }
}

public sealed class InspectionDialogViewModel : IDialogCloseRequest
{
    public event Action<DialogCloseResult> RequestClose = delegate { };

    public void Acknowledge() => RequestClose(new DialogCloseResult(ButtonResult.OK));
}
```

Save each code block to its named file, replace `xxx` with the RJi.Mvvm.Wpf package version you are using, and run `dotnet run --framework net8.0-windows`. Click `Open inspection result` and `OK` to see `Dialog closed: OK` in the main window.
For a custom window template or title bar, register an `IDialogWindow` and pass its `windowKey` when opening the dialog.
