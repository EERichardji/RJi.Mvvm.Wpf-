using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Dialogs;
using System.Windows;

namespace RJi.Mvvm.Wpf.Demo.Features.Dialogs
{
    [DialogWindow(Key = "Views.DeviceDialogWindow")]
    public partial class DeviceDialogWindow : Window, IDialogWindow
    {
        public DeviceDialogWindow()
        {
            InitializeComponent();
        }

        public DialogCloseResult? CloseResult { get; set; }
    }
}
