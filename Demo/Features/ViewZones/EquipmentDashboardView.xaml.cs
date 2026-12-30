using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

public partial class EquipmentDashboardView : UserControl
{
    public EquipmentDashboardView() => InitializeComponent();

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        // Wait until the nested view zones have processed their Loaded handlers.
        await System.Windows.Threading.Dispatcher.Yield(DispatcherPriority.Loaded);
        if (IsLoaded && DataContext is EquipmentDashboardViewModel dashboard) dashboard.Initialize();
    }
}
