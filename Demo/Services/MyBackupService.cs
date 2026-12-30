using RJi.Mvvm.Wpf;

namespace RJi.Mvvm.Wpf.Demo.Services
{
    [AddKeyedSingleton(typeof(IMyService), "backup")]
    internal class MyBackupService : IMyService
    {
        public string GetMessage() => "Hello from Backup!";
    }
}
