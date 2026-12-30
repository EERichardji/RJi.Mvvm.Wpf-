using RJi.Mvvm.Wpf.Dialogs;
using System.Windows;
using System.Windows.Controls;

namespace RJi.Mvvm.Wpf.Demo.Features.Dialogs;

public partial class DeviceDialogBody : UserControl
{
    public DeviceDialogBody() => InitializeComponent();

    private void CloseFromHost(object sender, RoutedEventArgs args)
    {
        if (Window.GetWindow(this) is not IDialogWindow window) return;
        window.CloseResult = new DialogCloseResult(ButtonResult.OK, new DialogParameters("source=host"));
        window.Close();
    }
}
