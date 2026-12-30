using CommunityToolkit.Mvvm.ComponentModel;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;
using System;

namespace RJi.Mvvm.Wpf.Demo.Features.Navigation
{
    // The framework calls Dispose when a member is removed or its view zone unloads.
    [NavigationTarget(Key = "Views.NavigationLifecycleView")]
    internal partial class NavigationLifecycleViewModel : ObservableObject, INavigationLifecycle, INavigationRetentionPolicy, INavigationHistoryRecordingPolicy, IDisposable
    {
        private string _statusKey = "View.LifecycleIdle";
        public string Status => Localization.Text(_statusKey);

        public NavigationLifecycleViewModel() => Localization.Observe(OnLanguageChanged);

        private void OnLanguageChanged(object? sender, EventArgs args) => OnPropertyChanged(nameof(Status));

        public bool RecordInHistory => true;

        /// <inheritdoc />
        public bool KeepAlive => true;

        public void OnNavigationEntered(NavigationContext navigationContext)
        {
            _statusKey = "View.LifecycleEntered";
            OnPropertyChanged(nameof(Status));
        }

        public void OnNavigationExiting(NavigationContext navigationContext)
        {
            _statusKey = "View.LifecycleExited";
            OnPropertyChanged(nameof(Status));
        }

        /// <summary>Logs scope disposal when the member is removed or the view zone unloads.</summary>
        public void Dispose()
        {
            System.Diagnostics.Debug.WriteLine(Localization.Text("View.LifecycleDisposed"));
        }
    }
}
