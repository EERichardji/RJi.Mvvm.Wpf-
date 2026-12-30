using RJi.Mvvm.Wpf.Demo.ViewModels;
using RJi.Mvvm.Wpf.Navigation;
using HandyTabControl = HandyControl.Controls.TabControl;
using HandyTabItem = HandyControl.Controls.TabItem;

namespace RJi.Mvvm.Wpf.Demo.Features.HostAdapters;

/// <summary>Logs adapter calls made by a HandyControl tab host.</summary>
internal sealed class TracingHandyTabZoneAdapter(MainWindowViewModel shell) : SelectorViewZoneAdapterBase<HandyTabControl>
{
    public override bool AllActive { get { Log(nameof(AllActive)); return base.AllActive; } }

    public override object CreateItem(object view)
    {
        Log(nameof(CreateItem));
        return new HandyTabItem { Header = view.ToString(), Content = view };
    }

    public override void Insert(int index, object item) { Log(nameof(Insert)); base.Insert(index, item); }
    public override void Remove(object item) { Log(nameof(Remove)); base.Remove(item); }
    public override void Clear() { Log(nameof(Clear)); base.Clear(); }
    public override void Restore(int index, object item) { Log(nameof(Restore)); base.Restore(index, item); }
    public override void Select(object? item) { Log(nameof(Select)); base.Select(item); }
    public override void AttachContext(object view) { Log(nameof(AttachContext)); base.AttachContext(view); }
    public override void Dispose() { Log(nameof(Dispose)); base.Dispose(); }

    private void Log(string operation) => shell.AddResult($"{nameof(TracingHandyTabZoneAdapter)}.{operation}");
}
