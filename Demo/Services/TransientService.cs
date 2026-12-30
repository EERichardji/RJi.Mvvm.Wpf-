using RJi.Mvvm.Wpf;

namespace RJi.Mvvm.Wpf.Demo.Services;

[AddTransient]                                // Registers the class itself and creates a new instance on each resolution.
internal class TransientService
{
    public string Id { get; } = System.Guid.NewGuid().ToString("N").Substring(0, 8);
}
