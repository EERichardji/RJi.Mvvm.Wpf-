using RJi.Mvvm.Wpf.Commands;

namespace RJi.Mvvm.Wpf.Demo.Services
{
    internal sealed class ApplicationCommands : IApplicationCommands
    {
        /// <inheritdoc />
        public CompositeCommand Start135Command { get; } = new();

        /// <inheritdoc />
        public CompositeCommand StartReady135Command { get; } = new(CompositeCommandExecutionMode.Any);

        /// <inheritdoc />
        public CompositeCommand Start246Command { get; } = new();
    }
}
