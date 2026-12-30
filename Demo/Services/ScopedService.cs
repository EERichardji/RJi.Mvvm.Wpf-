using RJi.Mvvm.Wpf;

namespace RJi.Mvvm.Wpf.Demo.Services;

[AddScoped(typeof(IMyService))]               // One instance per scope.
internal class ScopedService : IMyService
{
    public string GetMessage() => "Hello from Scoped!";
}
