using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace RJi.Mvvm.Wpf.Demo.Features.Registration;

internal sealed partial class RegistrationViewModel : ObservableObject, INavigationHistoryRecordingPolicy
{
    private const string PreviewZone = "Registration.Preview";
    private readonly IViewZoneManager _zones;
    private INavigationResult? _result;
    private bool _invalidNumber;

    public bool RecordInHistory => true;

    [ObservableProperty]
    private string _deviceNumber = "3";

    public string Feedback => _invalidNumber ? Localization.Text("Registration.InvalidNumber") : _result == null ? "" :
        Localization.F("Registration.Callback", _result.Context.ViewKey, DemoResults.NavigationOutcome(_result.Status));

    public RegistrationViewModel(IViewZoneManager zones)
    {
        _zones = zones;
        Localization.Observe(OnLanguageChanged);
    }

    [RelayCommand]
    private void OpenDevice()
    {
        if (!int.TryParse(DeviceNumber, NumberStyles.None, CultureInfo.InvariantCulture, out var device) || device < 1 || device > 10)
        {
            _invalidNumber = true;
            OnPropertyChanged(nameof(Feedback));
            return;
        }

        var parameters = new NavigationParameters { { "id", device } };
        _zones.NavigateTo(PreviewZone, "Equipment.Parameters?from=Registration&id=1&id=2", parameters, OnNavigationResult);
    }

    [RelayCommand]
    private void OpenGenerated(string viewKey) => _zones.NavigateTo(PreviewZone, viewKey, OnNavigationResult);

    [RelayCommand]
    private async Task ResetPreviewAsync()
    {
        var result = await _zones.RemoveAllViews(PreviewZone);
        if (!result.Success)
        {
            OnNavigationResult(result);
            return;
        }
        DeviceNumber = "3";
        _invalidNumber = false;
        _result = null;
        OnPropertyChanged(nameof(Feedback));
    }

    private void OnNavigationResult(INavigationResult result)
    {
        _invalidNumber = false;
        _result = result;
        OnPropertyChanged(nameof(Feedback));
    }

    private void OnLanguageChanged(object? sender, EventArgs args) => OnPropertyChanged(nameof(Feedback));
}
