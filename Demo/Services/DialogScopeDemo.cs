using System;

namespace RJi.Mvvm.Wpf.Demo.Services
{
    internal sealed class DialogScopeDemo : IDisposable
    {
        internal string Id { get; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        internal Action<Func<string>>? Report { get; set; }

        public void Dispose()
        {
            Report?.Invoke(() => Localization.F("Scope.Disposed", Id));
            Report = null;
        }
    }
}
