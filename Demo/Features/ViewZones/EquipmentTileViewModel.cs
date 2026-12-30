using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Globalization;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

internal sealed partial class EquipmentTileViewModel(IViewZoneContext context) : ObservableObject, INavigationLifecycle, INavigationHistoryRecordingPolicy
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TileId))]
    [NotifyPropertyChangedFor(nameof(Reading))]
    private string _device = "00";

    public string TileId => $"Equipment-{Device}";
    public string Reading => $"{42 + int.Parse(Device, CultureInfo.InvariantCulture)} °C";
    public bool RecordInHistory => false;

    public void OnNavigationEntered(NavigationContext navigationContext) =>
        Device = navigationContext.Parameters.GetValue<string>("device") ?? "00";

    public void OnNavigationExiting(NavigationContext navigationContext) { }

    [RelayCommand]
    private void Open() => (context.SharedContext as Action<string>)?.Invoke(Device);
}
