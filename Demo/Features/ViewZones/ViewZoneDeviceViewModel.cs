using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Commands;
using RJi.Mvvm.Wpf.Navigation;
using System;
using RJi.Mvvm.Wpf.Demo.ViewModels;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

internal partial class ViewZoneDeviceViewModel : ObservableObject, INavigationLifecycle, IConfirmNavigationRequest,
    INavigationActivity, INavigationRetentionPolicy, IDisposable
{
    private readonly MainWindowViewModel _shell;
    private string? _zoneName;
    private CompositeCommand? _refreshGroup;

    private string? _deviceKey;
    public string DeviceName => _deviceKey == null ? Localization.Text("Device.Default") : Localization.F("Device.Name", _deviceKey);

    [ObservableProperty]
    private string _value = Localization.Text("Device.Editable");

    [ObservableProperty]
    private bool _rejectLeave;

    [ObservableProperty]
    private bool _isActive;

    public ViewZoneDeviceViewModel(MainWindowViewModel shell)
    {
        _shell = shell;
        Localization.Observe(OnLanguageChanged);
    }

    protected ViewZoneDeviceViewModel(MainWindowViewModel shell, IViewZoneContext context, string deviceKey) : this(shell)
    {
        _zoneName = context.ViewZone?.Name;
        SetDeviceKey(deviceKey);
    }

    public string EditorId => $"CollectionEditor-{_zoneName}-{_deviceKey}";
    public string ConfirmId => $"CollectionConfirm-{_zoneName}-{_deviceKey}";

    private void SetDeviceKey(string key)
    {
        _deviceKey = key;
        OnPropertyChanged(nameof(DeviceName));
    }

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        Value = Localization.RefreshDefault(Value, "Device.Editable");
        OnPropertyChanged(nameof(DeviceName));
    }

    public event EventHandler? IsActiveChanged;
    partial void OnIsActiveChanged(bool value) => IsActiveChanged?.Invoke(this, EventArgs.Empty);

    bool INavigationRetentionPolicy.KeepAlive => true;
    void INavigationLifecycle.OnNavigationEntered(NavigationContext navigationContext)
    {
        _zoneName = navigationContext.ViewZoneName;
        var key = navigationContext.ViewKey;
        SetDeviceKey(key.Substring(key.LastIndexOf('/') + 1));
        var group = navigationContext.Parameters.GetValue<CompositeCommand>("commands");
        if (group != null && !ReferenceEquals(group, _refreshGroup))
        {
            _refreshGroup?.RemoveCommand(RefreshCommand);
            _refreshGroup = group;
            group.AddCommand(RefreshCommand, this);
        }
        OnPropertyChanged(nameof(EditorId));
        OnPropertyChanged(nameof(ConfirmId));
    }

    void INavigationLifecycle.OnNavigationExiting(NavigationContext navigationContext) { }

    void IConfirmNavigationRequest.ConfirmNavigationRequest(NavigationContext navigationContext, Action<bool> continuationCallback)
    {
        if (RejectLeave) _shell.AddResult(() => Localization.F("Device.Veto", _zoneName, DeviceName));
        continuationCallback(!RejectLeave);
    }

    [RelayCommand]
    private void Refresh() => _shell.AddResult(() => Localization.F("Device.Refresh", _zoneName, DeviceName));

    /// <summary>Logs the device name when its instance scope is disposed.</summary>
    public void Dispose()
    {
        _refreshGroup?.RemoveCommand(RefreshCommand);
        _shell.AddResult(() => Localization.F("Device.Dispose", _zoneName, DeviceName));
    }
}
