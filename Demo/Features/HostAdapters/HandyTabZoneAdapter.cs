using RJi.Mvvm.Wpf.Navigation;
using HandyTabControl = HandyControl.Controls.TabControl;
using HandyTabItem = HandyControl.Controls.TabItem;

namespace RJi.Mvvm.Wpf.Demo.Features.HostAdapters;

/// <summary>Hosts view zone members in native HandyControl tabs.</summary>
[ViewZoneAdapter(typeof(HandyTabControl))]
public sealed class HandyTabZoneAdapter : SelectorViewZoneAdapterBase<HandyTabControl>
{
    /// <inheritdoc />
    public override object CreateItem(object view) => new HandyTabItem
    {
        Header = view.ToString(),
        Content = view
    };
}
