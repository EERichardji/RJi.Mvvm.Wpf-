using RJi.Mvvm.Wpf.Demo.ViewModels;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Windows.Controls;

namespace RJi.Mvvm.Wpf.Demo.Features.HostAdapters;

/// <summary>Provides single-selection navigation for the explicitly registered demo list.</summary>
public sealed class DemoSingleSelectionList : ListBox { }

/// <summary>Validates single-selection mode and logs adapter calls.</summary>
internal sealed class DemoSingleSelectionListAdapter(MainWindowViewModel shell) : SelectorViewZoneAdapterBase<DemoSingleSelectionList>
{
    protected override void OnAttached()
    {
        VerifySingleSelection(Host);
        base.OnAttached();
    }

    public override object CreateItem(object view) { Log(nameof(CreateItem)); return base.CreateItem(view); }
    public override void Insert(int index, object item) { Log(nameof(Insert)); base.Insert(index, item); }
    public override void Remove(object item) { Log(nameof(Remove)); base.Remove(item); }
    public override void Clear() { Log(nameof(Clear)); base.Clear(); }
    public override void Restore(int index, object item) { Log(nameof(Restore)); base.Restore(index, item); }
    public override void Select(object? item) { Log(nameof(Select)); base.Select(item); }
    public override void AttachContext(object view) { Log(nameof(AttachContext)); base.AttachContext(view); }
    public override void Dispose() { Log(nameof(Dispose)); base.Dispose(); }

    private void Log(string operation) => shell.AddResult($"{nameof(DemoSingleSelectionListAdapter)}.{operation}");

    private static void VerifySingleSelection(ListBox host)
    {
        if (host.SelectionMode != SelectionMode.Single) throw new InvalidOperationException(Localization.Text("Zone.ListMode"));
    }
}
