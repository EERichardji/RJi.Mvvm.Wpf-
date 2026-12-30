using CommunityToolkit.Mvvm.ComponentModel;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;
using System;

namespace RJi.Mvvm.Wpf.Demo.Features.Registration
{
    // Demonstrates manual registration through AddViewToNavigation in App.ConfigureServices.
    // It is equivalent to registration generated from NavigationTarget.
    internal partial class DeviceParametersViewModel : ObservableObject, INavigationLifecycle, INavigationRetentionPolicy, INavigationHistoryRecordingPolicy
    {
        private (string? From, int FirstId, string AllIds)? _input;

        public DeviceParametersViewModel() => Localization.Observe(OnLanguageChanged);

        public string Status
        {
            get
            {
                if (_input is not { } input) return Localization.Text("Manual.Status");
                return Localization.F("Manual.Input", input.From ?? Localization.Text("Log.None"), input.FirstId, input.AllIds);
            }
        }

        private void OnLanguageChanged(object? sender, EventArgs args) => OnPropertyChanged(nameof(Status));

        public bool RecordInHistory => true;

        /// <inheritdoc />
        public bool KeepAlive => true;

        public void OnNavigationEntered(NavigationContext ctx)
        {
            // Convert on entry so invalid parameters surface as navigation failures.
            _input = (ctx.Parameters.GetValue<string>("from"), ctx.Parameters.GetValue<int>("id"),
                string.Join(", ", ctx.Parameters.GetValues<int>("id")));
            OnPropertyChanged(nameof(Status));
        }

        public void OnNavigationExiting(NavigationContext ctx) { }
    }
}
