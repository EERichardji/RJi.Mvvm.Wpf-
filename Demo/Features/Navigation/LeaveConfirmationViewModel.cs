using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Windows;

namespace RJi.Mvvm.Wpf.Demo.Features.Navigation
{
    [NavigationTarget(Key = "Views.LeaveConfirmationView")]
    internal class LeaveConfirmationViewModel : INavigationHistoryRecordingPolicy, IConfirmNavigationRequest
    {
        public bool RecordInHistory => true;

        public void ConfirmNavigationRequest(NavigationContext navigationContext, Action<bool> continuationCallback)
        {
            continuationCallback(
                MessageBox.Show(Localization.Text("Dialog.Leave6"), Localization.Text("Dialog.Confirm"),
                    MessageBoxButton.YesNo)==MessageBoxResult.Yes);
        }
    }
}
