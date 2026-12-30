using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Commands;
using System;

namespace RJi.Mvvm.Wpf.Demo.Features.Commands;

internal sealed partial class CommandUnitViewModel : ObservableObject, IDisposable
{
    private readonly CompositeCommand[] _groups;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    private bool _hasFault;

    [ObservableProperty]
    private int _startCount;

    internal CommandUnitViewModel(int number, params CompositeCommand[] groups)
    {
        Number = number;
        _groups = groups;
        Localization.Observe(OnLanguageChanged);
        foreach (var group in _groups)
            group.AddCommand(StartCommand);
    }

    public int Number { get; }
    public string FaultLabel => Localization.F("Unit.Fault", Number);
    public string StartLabel => Localization.F("Unit.Start", Number);

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        OnPropertyChanged(nameof(FaultLabel));
        OnPropertyChanged(nameof(StartLabel));
    }

    private bool CanStart() => !HasFault;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start() => StartCount++;

    /// <summary>Unregisters this unit from the shared composite commands.</summary>
    public void Dispose()
    {
        foreach (var group in _groups)
            group.RemoveCommand(StartCommand);
    }
}
