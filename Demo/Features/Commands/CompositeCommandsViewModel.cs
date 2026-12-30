using System;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf.Demo.Services;

namespace RJi.Mvvm.Wpf.Demo.Features.Commands
{
    internal sealed partial class CompositeCommandsViewModel : IDisposable
    {
        private readonly CommandUnitViewModel[] _units;

        public CompositeCommandsViewModel(IApplicationCommands commands)
        {
            AppCommands = commands;
            _units = new[]
            {
                new CommandUnitViewModel(1, commands.Start135Command, commands.StartReady135Command),
                new CommandUnitViewModel(2, commands.Start246Command),
                new CommandUnitViewModel(3, commands.Start135Command, commands.StartReady135Command),
                new CommandUnitViewModel(4, commands.Start246Command),
                new CommandUnitViewModel(5, commands.Start135Command, commands.StartReady135Command),
                new CommandUnitViewModel(6, commands.Start246Command)
            };
        }

        public IApplicationCommands AppCommands { get; }
        public CommandUnitViewModel[] Units => _units;

        [RelayCommand]
        private void ResetUnits()
        {
            foreach (var unit in _units)
            {
                unit.HasFault = false;
                unit.StartCount = 0;
            }
        }

        /// <summary>Unregisters the page's child commands when its scope is disposed.</summary>
        public void Dispose()
        {
            foreach (var unit in _units)
                unit.Dispose();
        }
    }

}
