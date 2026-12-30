using CommunityToolkit.Mvvm.ComponentModel;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;
using System;

namespace RJi.Mvvm.Wpf.Demo.Features.Navigation
{
    [NavigationTarget(Key = "Views.ViewReuseView")]
    [AddSingleton]
    internal partial class ViewReuseViewModel : ObservableObject, INavigationLifecycle, INavigationRetentionPolicy, INavigationHistoryRecordingPolicy
    {
        private string _statusKey = "View.ReuseIdle";
        public string Status => Localization.F(_statusKey, EnterCount);

        public ViewReuseViewModel() => Localization.Observe(OnLanguageChanged);

        private void OnLanguageChanged(object? sender, EventArgs args) => OnPropertyChanged(nameof(Status));

        [ObservableProperty]
        private int _enterCount;

        public bool RecordInHistory => true;

        /// <inheritdoc />
        public bool KeepAlive => true;

        public void OnNavigationEntered(NavigationContext navigationContext)
        {
            EnterCount++;
            _statusKey = "View.ReuseEntered";
            OnPropertyChanged(nameof(Status));
        }

        public void OnNavigationExiting(NavigationContext navigationContext)
        {
            _statusKey = "View.ReuseExited";
            OnPropertyChanged(nameof(Status));
        }
    }
}
