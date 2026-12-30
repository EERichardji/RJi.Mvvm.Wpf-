using RJi.Mvvm.Wpf;

namespace RJi.Mvvm.Wpf.Demo.Services;

[AddKeyedSingleton(typeof(IMyService), "keyed-singleton")]   // MyBackupService uses the same registration form.
internal class KeyedSingletonService : IMyService
{
    public string GetMessage() => "Hello from Keyed Singleton!";
}
