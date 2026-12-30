using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Threading.Tasks;
using RJi.Mvvm.Wpf.Demo.Features.ViewZones;
using RJi.Mvvm.Wpf.Demo.ViewModels;

namespace RJi.Mvvm.Wpf.Demo.Features.HostAdapters;

internal sealed partial class ThemedHostsDemoViewModel : ObservableObject
{
    private readonly IViewZoneManager _zones;
    private readonly MainWindowViewModel _shell;

    public ThemedHostsDemoViewModel(IViewZoneManager zones, MainWindowViewModel shell)
    {
        _zones = zones;
        _shell = shell;
        Localization.Observe(OnLanguageChanged);
    }

    [ObservableProperty]
    private string _sharedSite = Localization.Text("View.Site1");

    private void OnLanguageChanged(object? sender, EventArgs args) =>
        SharedSite = Localization.RefreshDefault(SharedSite, "View.Site1", "View.Site2");

    [RelayCommand]
    private void ShowDevices(string viewZoneName)
    {
        _zones.AddView(viewZoneName, "ThemedDevice/A");
        _zones.NavigateTo(viewZoneName, "ThemedDevice/B", result => _shell.ObserveResult(() => DemoResults.Format(result)));
    }

    [RelayCommand]
    private async Task ClearDevices(string viewZoneName)
    {
        var result = await _zones.RemoveAllViews(viewZoneName);
        _shell.ObserveResult(() => DemoResults.Format(result));
    }
}

internal sealed class ThemedDeviceAViewModel(MainWindowViewModel shell, IViewZoneContext context)
    : ViewZoneDeviceViewModel(shell, context, "A")
{
}

internal sealed class ThemedDeviceBViewModel(MainWindowViewModel shell, IViewZoneContext context)
    : ViewZoneDeviceViewModel(shell, context, "B")
{
}
