using System.Windows.Controls;
using RJi.Mvvm.Wpf.Navigation;

namespace RJi.Mvvm.Wpf.Demo.Features.Dialogs;

public partial class DialogOperationsView : UserControl, INavigationHistoryRecordingPolicy
{
    public DialogOperationsView() => InitializeComponent();

    public bool RecordInHistory => true;
}
