using System.Windows.Controls;

namespace RJi.Mvvm.Wpf.Demo.Features.Dialogs
{
    internal sealed class PlainDialogContextView : UserControl
    {
        public PlainDialogContextView() => DataContext = Localization.Text("Demo.PlainContext");
    }
}
