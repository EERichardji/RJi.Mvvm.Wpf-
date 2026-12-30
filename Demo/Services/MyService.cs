using RJi.Mvvm.Wpf;

namespace RJi.Mvvm.Wpf.Demo.Services
{
    [AddSingleton(typeof(IMyService))]
    internal class MyService : IMyService
    {
        public string GetMessage() => "Hello from MyService!";
    }
}
