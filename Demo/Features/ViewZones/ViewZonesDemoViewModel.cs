using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Commands;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Collections.Specialized;
using System.Threading.Tasks;
using RJi.Mvvm.Wpf.Demo.ViewModels;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

internal sealed partial class ViewZonesDemoViewModel : ObservableObject, INavigationHistoryRecordingPolicy, IDisposable
{
    internal const string AddedDeviceKey = "Device/C";
    private readonly IViewZoneManager _zones;
    private const string TabZoneName = "Demo.TabZone";
    private IViewZoneNavigationService? _tabNavigation;
    private IViewZone? _observedZone;
    private readonly MainWindowViewModel _shell;
    private INavigationResult? _clearResult;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Members))]
    private string _selectedZone = "Demo.ContentZone";

    [ObservableProperty]
    private string _sharedDeviceContext = Localization.Text("View.Site1");

    public ViewZonesDemoViewModel(IViewZoneManager zones, MainWindowViewModel shell)
    {
        _zones = zones;
        _shell = shell;
        Localization.Observe(OnLanguageChanged);
        _zones.ViewZones.CollectionChanged += OnZonesChanged;
        ObserveTabZone();
        ObserveSelectedZone();
    }

    public CompositeCommand RefreshActiveDevices { get; } = new();
    public bool RecordInHistory => true;
    public string ClearFeedback => _clearResult == null ? string.Empty : Localization.F("Zone.ClearFeedback",
        _clearResult.Context.ViewZoneName, _clearResult.Success ? Localization.Text("Zone.MembersCleared") : DemoResults.NavigationOutcome(_clearResult.Status));

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        SharedDeviceContext = Localization.RefreshDefault(SharedDeviceContext, "View.Site1", "View.Site2");
        OnPropertyChanged(nameof(ClearFeedback));
    }

    /// <summary>Provides the selected view zone's members for direct binding to a separate list.</summary>
    public ViewZoneViews Members => _zones.GetViews(SelectedZone);

    [RelayCommand]
    private void NavigateToDevice(string device)
    {
        var key = "Device/" + device;
        var parameters = new NavigationParameters { { "commands", RefreshActiveDevices } };
        _zones.NavigateTo(SelectedZone, key, parameters, Report);
    }

    [RelayCommand]
    private void NavigateToMissingView() => _zones.NavigateTo(SelectedZone, "Demo.MissingCollectionView", null, Report);

    [RelayCommand]
    private void AddDevice() => _zones.AddView(SelectedZone, AddedDeviceKey);

    [RelayCommand]
    private async Task RemoveDevice()
    {
        var result = await _zones.RemoveView(SelectedZone, AddedDeviceKey);
        _shell.AddResult(() => Localization.F("Zone.Removed", result.Context.ViewZoneName, result.Context.ViewKey, result.Status));
    }

    [RelayCommand]
    private async Task ClearSelectedZoneAsync()
    {
        var result = await _zones.RemoveAllViews(SelectedZone);
        _clearResult = result;
        OnPropertyChanged(nameof(ClearFeedback));
        if (!result.Success) Report(result);
    }

    private void Report(INavigationResult result)
    {
        _shell.ObserveResult(() => DemoResults.Format(result), () => Localization.F("Outcome.Navigation.Log",
            result.Context.ViewZoneName, result.Context.ViewKey, DemoResults.NavigationOutcome(result.Status)));
    }

    private void OnViewsStateChanged(object? sender, ViewZoneViewsState state)
    {
        if (_clearResult != null)
        {
            _clearResult = null;
            OnPropertyChanged(nameof(ClearFeedback));
        }
        _shell.AddResult(() => Localization.F("Zone.State", state.ViewZoneName, state.Views.Count, state.ActiveViews.Count));
    }

    [RelayCommand]
    private void ToggleContentZoneContext()
    {
        if (_zones.ViewZones.Contains("Demo.ContentZone"))
        {
            var zone = _zones.ViewZones["Demo.ContentZone"];
            zone.Context = Equals(zone.Context, Localization.Text("View.Site1")) ? Localization.Text("View.Site2") : Localization.Text("View.Site1");
        }
    }

    partial void OnSelectedZoneChanged(string value)
    {
        _clearResult = null;
        OnPropertyChanged(nameof(ClearFeedback));
        ObserveSelectedZone();
    }

    private void OnZonesChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        ObserveTabZone();
        ObserveSelectedZone();
    }

    private void ObserveSelectedZone() => SetObservedZone(_zones.ViewZones.Contains(SelectedZone)
        ? _zones.ViewZones[SelectedZone]
        : null);

    private void SetObservedZone(IViewZone? zone)
    {
        if (ReferenceEquals(zone, _observedZone)) return;
        if (_observedZone != null) _observedZone.ViewsStateChanged -= OnViewsStateChanged;
        _observedZone = zone;
        if (_observedZone != null) _observedZone.ViewsStateChanged += OnViewsStateChanged;
    }

    private void ObserveTabZone() => SetTabNavigation(_zones.ViewZones.Contains(TabZoneName)
        ? _zones.ViewZones[TabZoneName].NavigationService
        : null);

    private void SetTabNavigation(IViewZoneNavigationService? navigation)
    {
        if (ReferenceEquals(navigation, _tabNavigation)) return;
        if (_tabNavigation != null)
        {
            _tabNavigation.NavigationStarting -= OnTabNavigationStarting;
            _tabNavigation.NavigationCompleted -= OnTabNavigationCompleted;
        }
        _tabNavigation = navigation;
        if (_tabNavigation != null)
        {
            _tabNavigation.NavigationStarting += OnTabNavigationStarting;
            _tabNavigation.NavigationCompleted += OnTabNavigationCompleted;
        }
    }

    private void OnTabNavigationStarting(object? sender, NavigationStartingEventArgs args) =>
        _shell.AddResult(() => Localization.F("Zone.TabStart", args.RequestId, args.ViewKey));

    private void OnTabNavigationCompleted(object? sender, NavigationCompletedEventArgs args) =>
        _shell.AddResult(() => Localization.F("Zone.TabEnd", args.Request.RequestId, args.Result.Status));

    /// <summary>Unsubscribes from navigation and state events when the demo page's scope is disposed.</summary>
    public void Dispose()
    {
        _zones.ViewZones.CollectionChanged -= OnZonesChanged;
        SetTabNavigation(null);
        SetObservedZone(null);
    }
}
