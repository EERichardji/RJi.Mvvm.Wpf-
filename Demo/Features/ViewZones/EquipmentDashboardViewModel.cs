using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Globalization;
using System.Threading.Tasks;
using RJi.Mvvm.Wpf.Demo.ViewModels;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

internal sealed partial class EquipmentDashboardViewModel : ObservableObject, INavigationHistoryRecordingPolicy
{
    internal const string DevicesZone = "Dashboard.Devices";
    internal const string DetailZone = "Dashboard.Detail";
    internal const string TabsZone = "Dashboard.Tabs";
    private readonly IViewZoneManager _zones;
    private readonly MainWindowViewModel _shell;
    private IViewZone? _initializedZone;
    private int _activeCount;
    private INavigationResult? _resetFailure;

    public bool RecordInHistory => true;
    public string DeviceSummary => Localization.F("Dashboard.Count", _activeCount);
    public string ResetFeedback => _resetFailure?.Status switch
    {
        null => string.Empty,
        NavigationStatus.Canceled => Localization.Text("Dashboard.ResetCanceled"),
        var status => DemoResults.NavigationOutcome(status.Value)
    };

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadDevicesCommand))]
    private bool _isResetting;

    public EquipmentDashboardViewModel(IViewZoneManager zones, MainWindowViewModel shell)
    {
        _zones = zones;
        _shell = shell;
        Localization.Observe(OnLanguageChanged);
    }

    internal void Initialize()
    {
        if (!_zones.ViewZones.Contains(DevicesZone)) return;
        var zone = _zones.ViewZones[DevicesZone];
        if (ReferenceEquals(zone, _initializedZone)) return;
        _initializedZone = zone;
        LoadDevices();
    }

    [RelayCommand(CanExecute = nameof(CanLoadDevices))]
    private void LoadDevices()
    {
        if (!_zones.ViewZones.Contains(DevicesZone)) return;
        SetResetFailure(null);
        var zone = _zones.ViewZones[DevicesZone];
        zone.Context = (Action<string>)OpenDevice;
        if (zone.Views.Count != 0) return;
        for (var number = 1; number <= 10; number++)
        {
            var device = number.ToString("00", CultureInfo.InvariantCulture);
            zone.NavigationService.NavigateTo($"Equipment/Tile/{device}", new NavigationParameters { { "device", device } }, ReportFailure);
        }
        UpdateCount(zone);
    }

    private bool CanLoadDevices() => !IsResetting;

    [RelayCommand]
    private async Task ClearDevicesAsync()
    {
        IsResetting = true;
        SetResetFailure(null);
        try
        {
            // Confirm leaving the detail before removing tabs or cards.
            foreach (var viewZoneName in new[] { DetailZone, TabsZone, DevicesZone })
            {
                if (!_zones.ViewZones.Contains(viewZoneName)) continue;
                var zone = _zones.ViewZones[viewZoneName];
                var result = await zone.RemoveAllViews();
                if (viewZoneName == DevicesZone) UpdateCount(zone);
                if (result.Success) continue;
                SetResetFailure(result);
                ReportFailure(result);
                return;
            }
        }
        finally
        {
            IsResetting = false;
        }
    }

    private void OpenDevice(string device)
    {
        if (IsResetting) return;
        var parameters = new NavigationParameters { { "device", device } };
        _zones.NavigateTo(DetailZone, $"Equipment/Detail/{device}", parameters, result =>
        {
            if (result.Success)
                _zones.NavigateTo(TabsZone, $"Equipment/Tab/{device}", parameters, ReportFailure);
            else
                ReportFailure(result);
        });
    }

    private void ReportFailure(INavigationResult result)
    {
        if (result.Context.ViewZoneName == DevicesZone && _zones.ViewZones.Contains(DevicesZone))
            UpdateCount(_zones.ViewZones[DevicesZone]);
        if (!result.Success) _shell.ObserveResult(() => DemoResults.Format(result));
    }

    private void UpdateCount(IViewZone zone)
    {
        _activeCount = zone.ActiveViews.Count;
        OnPropertyChanged(nameof(DeviceSummary));
    }

    private void SetResetFailure(INavigationResult? result)
    {
        _resetFailure = result;
        OnPropertyChanged(nameof(ResetFeedback));
    }

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        OnPropertyChanged(nameof(DeviceSummary));
        OnPropertyChanged(nameof(ResetFeedback));
    }
}
