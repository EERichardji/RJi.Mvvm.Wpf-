using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.Navigation;
using RJi.Mvvm.Wpf.Threading;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace RJi.Mvvm.Wpf.Demo.Features.Messaging
{
    [NavigationTarget(Key = "Views.ThreadMessagingView")]
    internal partial class ThreadMessagingViewModel : ObservableObject, INavigationHistoryRecordingPolicy, IDisposable
    {
        private readonly IDispatcherMessenger _messenger;
        private readonly IUIDispatcher _uIDispatcher;

        public ObservableCollection<string> Messages { get; } = new();
        private readonly List<Func<string>> _messages = new();

        [ObservableProperty]
        private string _messageText = Localization.Text("Message.Sample");

        public bool RecordInHistory => true;

        public ThreadMessagingViewModel(IDispatcherMessenger messenger, IUIDispatcher uIDispatcher)
        {
            _messenger = messenger;
            _uIDispatcher = uIDispatcher;
            Localization.Observe(OnLanguageChanged);

            messenger.Register<TestMessage>(this, (r, m) =>
            {
                var handlerId = Thread.CurrentThread.ManagedThreadId;
                var onUI = _uIDispatcher.CheckAccess();
                AddMessage(() => Localization.F("Message.Received", "UIThread", onUI ? "UI" : Localization.Text("Message.Background"), handlerId, m.Content));
            });

            messenger.Register<PublisherTestMessage>(this, (r, m) =>
            {
                var handlerId = Thread.CurrentThread.ManagedThreadId;
                var onUI = _uIDispatcher.CheckAccess();
                _uIDispatcher.Invoke(() => AddMessage(() => Localization.F("Message.Received", "PublisherThread",
                    onUI ? "UI" : Localization.Text("Message.Background"), handlerId, m.Content)));
            }, DispatchMode.PublisherThread);
        }

        [RelayCommand]
        private void SendFromUIThread()
        {
            var senderId = Thread.CurrentThread.ManagedThreadId;
            AddMessage(() => Localization.F("Message.UISender", senderId));
            _messenger.Send(new TestMessage(MessageText));
            _messenger.Send(new PublisherTestMessage(MessageText));
        }

        [RelayCommand]
        private async Task SendFromBackgroundThread()
        {
            var text = MessageText;
            AddMessage(() => Localization.Text("Message.StartBackground"));
            await Task.Run(() =>
            {
                _messenger.Send(new TestMessage(text));
                _messenger.Send(new PublisherTestMessage(text));
            });
        }

        // Demonstrates asynchronous UI dispatch with IUIDispatcher.InvokeAsync.
        [RelayCommand]
        private async Task DispatchAsync()
        {
            await Task.Run(async () =>
            {
                var beforeId = Thread.CurrentThread.ManagedThreadId;
                await _uIDispatcher.InvokeAsync(() =>
                {
                    var uiId = Thread.CurrentThread.ManagedThreadId;
                    var access = _uIDispatcher.CheckAccess();
                    AddMessage(() => Localization.F("Message.Dispatched", beforeId, uiId, access));
                });
            });
        }

        [RelayCommand]
        private void SendPublisherFailure()
        {
            var recipient = new object();
            var failure = DemoResults.LocalizedError(new InvalidOperationException(Localization.Text("Message.PublisherError")), "Message.PublisherError");
            _messenger.Register<PublisherFailureMessage>(recipient, (_, _) => throw failure, DispatchMode.PublisherThread);
            try
            {
                _messenger.Send(new PublisherFailureMessage());
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, failure))
            {
                AddMessage(() => Localization.F("Message.Captured", "PublisherThread · Send", DemoResults.DescribeError(exception)));
            }
            finally
            {
                _messenger.UnregisterAll(recipient);
            }
        }

        [RelayCommand]
        private async Task SendUiFailureAsync()
        {
            var application = Application.Current;
            var recipient = new object();
            var failure = DemoResults.LocalizedError(new InvalidOperationException(Localization.Text("Message.DispatcherError")), "Message.DispatcherError");

            void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs args)
            {
                // Handle only the exception thrown by this demonstration.
                if (!ReferenceEquals(args.Exception, failure)) return;
                args.Handled = true;
                AddMessage(() => Localization.F("Message.Captured", "UIThread · DispatcherUnhandledException", DemoResults.DescribeError(failure)));
            }

            _messenger.Register<UiFailureMessage>(recipient, (_, _) => throw failure);
            application.DispatcherUnhandledException += OnDispatcherException;
            try
            {
                _messenger.Send(new UiFailureMessage());
                AddMessage(() => Localization.Text("Message.Queued"));
                // Run after the messenger's Normal-priority work so the handler remains subscribed.
                await _uIDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            }
            finally
            {
                application.DispatcherUnhandledException -= OnDispatcherException;
                _messenger.UnregisterAll(recipient);
            }
        }

        [RelayCommand]
        private async Task DispatchFailureAsync()
        {
            var failure = DemoResults.LocalizedError(new InvalidOperationException(Localization.Text("Message.TaskError")), "Message.TaskError");
            try
            {
                await _uIDispatcher.InvokeAsync(() => throw failure);
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, failure))
            {
                AddMessage(() => Localization.F("Message.Captured", "InvokeAsync · await", DemoResults.DescribeError(exception)));
            }
        }

        private void AddMessage(Func<string> render)
        {
            _messages.Insert(0, render);
            Messages.Insert(0, render());
            if (Messages.Count <= 100) return;
            _messages.RemoveAt(100);
            Messages.RemoveAt(100);
        }

        [RelayCommand]
        private void ClearMessages()
        {
            _messages.Clear();
            Messages.Clear();
        }

        private void OnLanguageChanged(object? sender, EventArgs args)
        {
            MessageText = Localization.RefreshDefault(MessageText, "Message.Sample");
            Messages.Clear();
            foreach (var render in _messages) Messages.Add(render());
        }

        public void Dispose() => _messenger.UnregisterAll(this);

    }

}
