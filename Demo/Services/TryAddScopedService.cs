using RJi.Mvvm.Wpf;

namespace RJi.Mvvm.Wpf.Demo.Services;

[TryAddScoped(typeof(IMyService))]            // Skips registration if the interface already has an unkeyed registration.
internal class TryAddScopedService : IMyService
{
    public string GetMessage() => "Hello from TryAddScoped!";
}
