using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Dialogs;
using System;
using RJi.Mvvm.Wpf.Demo.Services;
using RJi.Mvvm.Wpf.Demo.Features.DialogStyles;

namespace RJi.Mvvm.Wpf.Demo.Features.Dialogs
{
    [DialogTarget(Key = "Views.DeviceDialogView")]
    [DialogTarget(typeof(HandyThemedDialogView), Key = "Demo.HandyThemedDialog")]
    [DialogTarget(typeof(MaterialThemedDialogView), Key = "Demo.MaterialThemedDialog")]
    internal partial class DeviceDialogViewModel : ObservableObject, IDialogLifecycle, IDialogCloseRequest, IConfirmDialogClose
    {
        private readonly DialogScopeDemo _scope;
        private IDialogParameters _parameters = new DialogParameters();
        private bool _vetoOnce;
        private bool _failConfirmationOnce;

        private string? _closeStatusKey;
        public string DialogWindowTitle => Localization.Text("Dialog.WindowTitle");
        public string Details => Localization.F("Dialog.ScopeInput", _parameters.GetValue<string>("source"),
            string.Join(", ", _parameters.GetValues<int>("id")), _scope.Id);
        public string CloseStatus => _closeStatusKey == null ? "" : Localization.Text(_closeStatusKey);

        public DeviceDialogViewModel(DialogScopeDemo scope)
        {
            _scope = scope;
            Localization.Observe(OnLanguageChanged);
        }

        private void OnLanguageChanged(object? sender, EventArgs args)
        {
            OnPropertyChanged(nameof(DialogWindowTitle));
            OnPropertyChanged(nameof(Details));
            OnPropertyChanged(nameof(CloseStatus));
        }

        public event Action<DialogCloseResult>? RequestClose;

        public bool CanCloseDialog()
        {
            if (_failConfirmationOnce)
            {
                _failConfirmationOnce = false;
                _closeStatusKey = "Dialog.RetryFault";
                OnPropertyChanged(nameof(CloseStatus));
                throw DemoResults.LocalizedError(new InvalidOperationException(Localization.Text("Dialog.ConfirmationError")), "Dialog.ConfirmationError");
            }

            if (!_vetoOnce) return true;
            _vetoOnce = false;
            _closeStatusKey = "Dialog.RetryVeto";
            OnPropertyChanged(nameof(CloseStatus));
            _scope.Report?.Invoke(() => Localization.F("Dialog.ScopeVeto", _scope.Id));
            return false;
        }

        public void OnDialogClosed()
        {
            _scope.Report?.Invoke(() => Localization.F("Dialog.ScopeClosed", _scope.Id));
            if (_parameters.GetValue<bool>("failClosed"))
                throw DemoResults.LocalizedError(new InvalidOperationException(Localization.Text("Dialog.ClosedError")), "Dialog.ClosedError");
        }

        public void OnDialogOpening(IDialogParameters parameters)
        {
            _parameters = parameters;
            _scope.Report = parameters.GetValue<Action<Func<string>>>("report");
            _vetoOnce = parameters.GetValue<bool>("veto");
            _failConfirmationOnce = parameters.GetValue<bool>("failConfirmation");
            OnPropertyChanged(nameof(Details));
            _scope.Report?.Invoke(() => $"OnDialogOpening · {Details}");
            if (parameters.GetValue<bool>("failOpening"))
                throw DemoResults.LocalizedError(new InvalidOperationException(Localization.Text("Dialog.OpenError")), "Dialog.OpenError");
        }

        [RelayCommand]
        private void CloseButtonOnly() => RequestClose?.Invoke(new DialogCloseResult(ButtonResult.Cancel));

        [RelayCommand]
        private void Close(ButtonResult button)
        {
            var result = new DialogParameters { { "scope", _scope.Id } };
            foreach (var id in _parameters.GetValues<int>("id"))
                result.Add("id", id);
            RequestClose?.Invoke(new DialogCloseResult(button, result));
        }
    }
}
