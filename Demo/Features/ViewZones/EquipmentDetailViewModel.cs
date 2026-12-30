using CommunityToolkit.Mvvm.ComponentModel;
using RJi.Mvvm.Wpf.Navigation;
using System;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

internal sealed partial class EquipmentDetailViewModel(IViewZoneContext context)
    : ObservableObject, INavigationLifecycle, IConfirmNavigationRequest, INavigationRetentionPolicy
{
    [ObservableProperty]
    private string? _device;

    [ObservableProperty]
    private string? _note;

    [ObservableProperty]
    private bool _preventSwitch;

    [ObservableProperty]
    private bool _retainOnExit = true;

    public bool IsDetail => context.ViewZone?.Name == EquipmentDashboardViewModel.DetailZone;
    public bool KeepAlive => !IsDetail || RetainOnExit;

    public void OnNavigationEntered(NavigationContext navigationContext)
    {
        var device = navigationContext.Parameters.GetValue<string>("device");
        if (Device != device) Note = null;
        Device = device;
    }

    public void OnNavigationExiting(NavigationContext navigationContext) { }

    public void ConfirmNavigationRequest(NavigationContext navigationContext, Action<bool> continuationCallback) =>
        continuationCallback(!IsDetail || !PreventSwitch);
}
