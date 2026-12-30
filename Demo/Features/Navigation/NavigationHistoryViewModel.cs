using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;

namespace RJi.Mvvm.Wpf.Demo.Features.Navigation
{
    [NavigationTarget(Key = "Views.NavigationHistoryView")]
    internal class NavigationHistoryViewModel : INavigationHistoryRecordingPolicy
    {
        public bool RecordInHistory => true;
    }
}
