using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Dialogs;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using RJi.Mvvm.Wpf.Demo.Features.Dialogs;

namespace RJi.Mvvm.Wpf.Demo.ViewModels
{
    [AddSingleton]
    internal partial class MainWindowViewModel : ObservableObject
    {
        private const string MainZone = "MainContentZone";
        private const string DialogView = "Views.DeviceDialogView";
        private const string CustomDialogWindow = "Equipment.CustomWindow";
        private readonly IViewZoneManager _navigationService;
        private readonly IDialogService _dialogService;
        private INavigationHistory? _history;
        private Func<string>? _renderObservation;
        private Func<string>? _renderDialogFeedback;
        private readonly List<(DateTime Time, Func<string> Render)> _log = new();

        [ObservableProperty]
        private string _observation = Localization.Text("Log.EmptyObservation");

        public string DialogFeedback => _renderDialogFeedback?.Invoke() ?? Localization.Text("Dialog.NoResult");

        [ObservableProperty]
        private bool _canGoBack;

        [ObservableProperty]
        private bool _canGoForward;

        [ObservableProperty]
        private string _currentPageInfo = Localization.Text("Log.HistoryEmpty");

        [ObservableProperty]
        private string _historyStackDisplay = Localization.F("Log.HistoryCount", 0, "");

        public string LocatorInfo => Localization.F("Log.Locator", VmLocator.Instance.GetType().Name);
        public ObservableCollection<string> Results { get; } = new();

        public MainWindowViewModel(IViewZoneManager navigationService, IDialogService dialogService)
        {
            _navigationService = navigationService;
            _dialogService = dialogService;
            Localization.Observe(OnLanguageChanged);
        }

        private void OnLanguageChanged(object? sender, EventArgs args)
        {
            Observation = _renderObservation?.Invoke() ?? Localization.Text("Log.EmptyObservation");
            OnPropertyChanged(nameof(DialogFeedback));
            RefreshHistoryState();
            OnPropertyChanged(nameof(LocatorInfo));
            Results.Clear();
            foreach (var entry in _log) Results.Add(RenderLog(entry));
        }

        internal void ObserveResult(Func<string> render, Func<string>? summarize = null)
        {
            _renderObservation = render;
            Observation = render();
            AddResult(summarize ?? render);
        }

        [RelayCommand]
        private void NavigateToPage(string viewKey) => _navigationService.NavigateTo(MainZone, viewKey, OnNavigationResult);

        [RelayCommand]
        private void RunNavigationFailure(string scenario)
        {
            try
            {
                switch (scenario)
                {
                    case "missingView":
                        _navigationService.NavigateTo(MainZone, "Demo.MissingView", null, OnNavigationResult);
                        break;
                    case "missingViewWithoutCallback":
                        _navigationService.NavigateTo(MainZone, "Demo.MissingView", null, null);
                        break;
                    case "missingZone":
                        _navigationService.NavigateTo("Demo.MissingZone", "Equipment.Dashboard", null, OnNavigationResult);
                        break;
                    case "badArgument":
                        _navigationService.NavigateTo(MainZone, "", null, OnNavigationResult);
                        break;
                    case "badParameter":
                        _navigationService.NavigateTo(MainZone, "Equipment.Parameters?from=Demo&id=abc", null, OnNavigationResult);
                        break;
                }
            }
            catch (ArgumentException exception)
            {
                ObserveResult(() => Localization.F("Log.NavCatch", DemoResults.DescribeError(exception)));
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _history?.GoBack();
            RefreshHistoryState();
        }

        [RelayCommand]
        private void GoForward()
        {
            _history?.GoForward();
            RefreshHistoryState();
        }

        [RelayCommand]
        private void ClearHistory()
        {
            _history?.Clear();
            RefreshHistoryState();
        }

        [RelayCommand]
        private void ShowDefaultDialog() => ShowWithCallback(modal: true);

        [RelayCommand]
        private void ShowHandyStyledDialog() => ShowWithCallback(modal: true, viewKey: "Demo.HandyThemedDialog");

        [RelayCommand]
        private void ShowMaterialStyledDialog() => ShowWithCallback(modal: true, viewKey: "Demo.MaterialThemedDialog");

        [RelayCommand]
        private void ShowCustomDialog() => ShowWithCallback(modal: true, windowKey: CustomDialogWindow);

        [RelayCommand]
        private void ShowModelessDialog() => ShowWithCallback(modal: false);

        [RelayCommand]
        private Task ShowAsyncDialog() => ShowAndAwaitAsync(modal: false, viewKey: "Equipment.Parameters");

        [RelayCommand]
        private Task ShowModalAsyncDialog() => ShowAndAwaitAsync(modal: true);

        [RelayCommand]
        private Task RunDialogScenario(string scenario)
        {
            if (scenario == "callbackMissingView")
            {
                ShowWithCallback(modal: false, viewKey: "Demo.MissingDialog");
                return Task.CompletedTask;
            }

            var viewKey = scenario switch
            {
                "missingView" => "Demo.MissingDialog",
                "plainContext" => "Demo.PlainDataContext",
                _ => DialogView
            };
            var windowKey = scenario switch
            {
                "missingWindow" => "Demo.MissingWindow",
                "generatedWindow" => "Views.DeviceDialogWindow",
                _ => null
            };
            return ShowAndAwaitAsync(modal: true, viewKey: viewKey, windowKey: windowKey, scenario: scenario);
        }

        private void ShowWithCallback(bool modal, string? windowKey = null, string viewKey = DialogView)
        {
            var api = modal ? "ShowDialog" : "Show";
            var parameters = CreateDialogParameters(api);
            void OnClosed(IDialogResult result) => AddDialogResult("Log.Callback", result);
            SetDialogFeedback(() => Localization.Text("Dialog.WaitingForClose"));

            if (modal)
                _dialogService.ShowDialog(viewKey, parameters, OnClosed, windowKey);
            else
                _dialogService.Show(viewKey, parameters, OnClosed, windowKey);
        }

        private async Task ShowAndAwaitAsync(bool modal, string viewKey = DialogView, string? windowKey = null,
            string? scenario = null)
        {
            var api = modal ? "ShowDialogAsync" : "ShowAsync";
            var parameters = CreateDialogParameters(api);
            switch (scenario)
            {
                case "veto":
                    parameters.Add("veto", true);
                    break;
                case "failOpening":
                    parameters.Add("failOpening", true);
                    break;
                case "failConfirmation":
                    parameters.Add("failConfirmation", true);
                    break;
                case "failClosed":
                    parameters.Add("failClosed", true);
                    break;
            }

            void OnCloseAttemptFailed(object? sender, DialogCloseAttemptFailedEventArgs args) =>
                ObserveResult(() => string.Join("\n", DemoResults.Field("ViewKey", args.ViewKey),
                    DemoResults.Field("Status", args.Status), DemoResults.Field("Exception", DemoResults.DescribeError(args.Exception))));

            SetDialogFeedback(() => Localization.Text("Dialog.WaitingForClose"));
            _dialogService.CloseAttemptFailed += OnCloseAttemptFailed;
            try
            {
                var pending = modal
                    ? _dialogService.ShowDialogAsync(viewKey, parameters, windowKey)
                    : _dialogService.ShowAsync(viewKey, parameters, windowKey);
                AddDialogResult("Log.Awaited", await pending);
            }
            finally
            {
                _dialogService.CloseAttemptFailed -= OnCloseAttemptFailed;
            }
        }

        private DialogParameters CreateDialogParameters(string source) => new DialogParameters("id=1&id=2")
        {
            { "id", 3 },
            { "source", source },
            { "report", (Action<Func<string>>)AddResult }
        };

        private void AddDialogResult(string delivery, IDialogResult result)
        {
            var ids = string.Join(", ", result.Parameters.GetValues<int>("id"));
            string Summary() => result.Success
                ? Localization.F("Dialog.Receipt", Localization.Text(delivery), result.Button, ids.Length == 0 ? Localization.Text("Log.None") : ids)
                : Localization.F("Dialog.FailedReceipt", Localization.Text(delivery), DemoResults.DialogOutcome(result), result.Status);
            SetDialogFeedback(Summary);
            ObserveResult(() => DemoResults.Format(result), Summary);
        }

        private void SetDialogFeedback(Func<string> render)
        {
            _renderDialogFeedback = render;
            OnPropertyChanged(nameof(DialogFeedback));
        }

        [RelayCommand]
        private void ClearDialogFeedback()
        {
            _renderDialogFeedback = null;
            OnPropertyChanged(nameof(DialogFeedback));
        }

        private void OnNavigationResult(INavigationResult result)
        {
            if (!result.Success)
                ObserveResult(() => DemoResults.Format(result), () => Localization.F("Outcome.Navigation.Log",
                    result.Context.ViewZoneName, result.Context.ViewKey, DemoResults.NavigationOutcome(result.Status)));
            if (result.Context.NavigationService?.Journal is { } history)
                _history = history;

            RefreshHistoryState();
        }

        private void RefreshHistoryState()
        {
            CanGoBack = _history?.CanGoBack ?? false;
            CanGoForward = _history?.CanGoForward ?? false;
            var current = _history?.CurrentEntry;
            CurrentPageInfo = current == null ? Localization.Text("Log.HistoryEmpty") : $"{current.ViewKey} ({current.Timestamp:HH:mm:ss})";

            var path = _history?.BackStack.Select(entry => entry.ViewKey.Split('.').Last()).ToArray()
                ?? Array.Empty<string>();
            HistoryStackDisplay = Localization.F("Log.HistoryCount", path.Length, string.Join(" → ", path));
        }

        [RelayCommand]
        private void ClearResults()
        {
            _log.Clear();
            Results.Clear();
            _renderObservation = null;
            Observation = Localization.Text("Log.EmptyObservation");
        }

        [RelayCommand]
        private void CopyResults()
        {
            if (Results.Count == 0) return;
            try { Clipboard.SetText(string.Join(Environment.NewLine, Results)); }
            catch (System.Runtime.InteropServices.ExternalException error)
            {
                AddResult(() => Localization.F("Log.CopyFailed", error.GetType().Name));
            }
        }

        internal void AddResult(string message) => AddResult(() => message);

        internal void AddResult(Func<string> render)
        {
            var entry = (DateTime.Now, render);
            _log.Insert(0, entry);
            Results.Insert(0, RenderLog(entry));
            if (Results.Count <= 100) return;
            _log.RemoveAt(100);
            Results.RemoveAt(100);
        }

        private static string RenderLog((DateTime Time, Func<string> Render) entry) =>
            $"[{entry.Time:HH:mm:ss.fff}] {entry.Render()}";

    }
}
