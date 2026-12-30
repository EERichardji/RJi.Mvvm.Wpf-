using System.Windows.Controls;

namespace RJi.Mvvm.Wpf.Demo.Features.ViewZones;

public partial class ViewZoneDeviceView : UserControl
{
    /// <summary>Initializes a device view. A view zone can contain multiple instances.</summary>
    public ViewZoneDeviceView() => InitializeComponent();

    /// <summary>Supplies the device name to hosts that derive tab headers from the view.</summary>
    /// <returns>The current device name.</returns>
    public override string ToString() => (DataContext as ViewZoneDeviceViewModel)?.DeviceName ?? Localization.Text("Device.Default");
}
