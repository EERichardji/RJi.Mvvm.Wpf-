using RJi.Mvvm.Wpf.Commands;

namespace RJi.Mvvm.Wpf.Demo.Services;

/// <summary>Provides commands that start all units in a group or only the ready units.</summary>
internal interface IApplicationCommands
{
    /// <summary>Composite command for units 1, 3, and 5.</summary>
    CompositeCommand Start135Command { get; }

    /// <summary>Starts the units in group 135 that can currently execute.</summary>
    CompositeCommand StartReady135Command { get; }

    /// <summary>Composite command for units 2, 4, and 6.</summary>
    CompositeCommand Start246Command { get; }
}
