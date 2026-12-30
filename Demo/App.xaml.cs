using Microsoft.Extensions.DependencyInjection;
using RJi.Mvvm.Wpf;
using RJi.Mvvm.Wpf.IoC;
using RJi.Mvvm.Wpf.Navigation;
using System.Windows;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using System.Globalization;
using RJi.Mvvm.Wpf.Demo.Features.Commands;
using RJi.Mvvm.Wpf.Demo.Features.DialogStyles;
using RJi.Mvvm.Wpf.Demo.Features.Dialogs;
using RJi.Mvvm.Wpf.Demo.Features.HostAdapters;
using RJi.Mvvm.Wpf.Demo.Features.Registration;
using RJi.Mvvm.Wpf.Demo.Features.ViewZones;
using RJi.Mvvm.Wpf.Demo.Services;
using RJi.Mvvm.Wpf.Demo.ViewModels;

namespace RJi.Mvvm.Wpf.Demo
{
    public partial class App : RJiApplication
    {
        private DemoTraceListener? _trace;
        internal List<string> Lifecycle { get; } = new();

        protected override void OnStartup(StartupEventArgs e)
        {
            Localization.Current.Initialize();
            Lifecycle.Add(nameof(OnStartup));
            DispatcherUnhandledException += (_, args) =>
            {
                ReportDiagnostic(() => $"DispatcherUnhandledException · {DemoResults.DescribeError(args.Exception)}");
            };
            _trace = new DemoTraceListener(ReportDiagnostic);
            Trace.Listeners.Add(_trace);
            base.OnStartup(e);
        }

        protected override void Initialize()
        {
            Lifecycle.Add(nameof(Initialize));
            base.Initialize();
        }

        protected override void ConfigureDefaultServices(IServiceCollection services)
        {
            Lifecycle.Add(nameof(ConfigureDefaultServices));
            base.ConfigureDefaultServices(services);
        }

        protected override void ConfigureServices(IServiceCollection services)
        {
            Lifecycle.Add(nameof(ConfigureServices));
            // Source-generated registration adds all attributed types in one call.
            services.AddGeneratedRegistrations();
            services.AddViewZoneAdapter<HandyControl.Controls.TabControl, TracingHandyTabZoneAdapter>();
            services.AddViewZoneAdapter<TracingHandyTabZoneAdapter>(typeof(HandyControl.Controls.TabControl));
            services.AddViewZoneAdapter<DemoSingleSelectionList, DemoSingleSelectionListAdapter>();
            services.AddViewToNavigation<EquipmentDashboardView, EquipmentDashboardViewModel>("Equipment.Dashboard");
            services.AddViewToNavigation<RegistrationView, RegistrationViewModel>("Equipment.Registration");
            services.AddViewToNavigation<DeviceParametersView, DeviceParametersViewModel>("Equipment.Parameters");
            services.AddViewToNavigation<DialogOperationsView, MainWindowViewModel>("Equipment.Dialogs");
            var deviceNumbers = Enumerable.Range(1, 10).Select(number => number.ToString("00", CultureInfo.InvariantCulture)).ToArray();
            services.AddViewToNavigation<EquipmentTileView, EquipmentTileViewModel>(deviceNumbers.Select(number => $"Equipment/Tile/{number}").ToArray());
            services.AddViewToNavigation<EquipmentDetailView, EquipmentDetailViewModel>(deviceNumbers.Select(number => $"Equipment/Detail/{number}").ToArray());
            services.AddViewToNavigation<EquipmentDetailView, EquipmentDetailViewModel>(deviceNumbers.Select(number => $"Equipment/Tab/{number}").ToArray());

            services.AddViewToDialog<DeviceDialogView, DeviceDialogViewModel>("Equipment.Parameters");
            services.AddDialogWindow<DeviceDialogWindow>("Equipment.CustomWindow");
            services.AddViewToDialog<PlainDialogContextView, object>("Demo.PlainDataContext");
            services.AddScoped<Services.DialogScopeDemo>();
            services.LimitNavigationHistory(10);
            services.AddSingleton<Services.IApplicationCommands, Services.ApplicationCommands>();
            services.AddViewToNavigation<CompositeCommandsView, CompositeCommandsViewModel>("Views.CompositeCommands");
            services.AddViewToNavigation<ViewZonesDemoView, ViewZonesDemoViewModel>("Views.ViewZonesDemo");
            services.AddViewToNavigation<HandyHostsDemoView, ThemedHostsDemoViewModel>("Views.HandyHostsDemo");
            services.AddViewToNavigation<MaterialHostsDemoView, ThemedHostsDemoViewModel>("Views.MaterialHostsDemo");
            services.AddViewToNavigation<HandyDialogStyleView, MainWindowViewModel>("Views.HandyDialogStyle");
            services.AddViewToNavigation<MaterialDialogStyleView, MainWindowViewModel>("Views.MaterialDialogStyle");
            services.AddViewToNavigation<ViewZoneDeviceView, ViewZoneDeviceViewModel>(
                "Device/Default", "Device/A", "Device/B", ViewZonesDemoViewModel.AddedDeviceKey);
            services.AddViewToNavigation<ViewZoneDeviceView, ThemedDeviceAViewModel>("ThemedDevice/A");
            services.AddViewToNavigation<ViewZoneDeviceView, ThemedDeviceBViewModel>("ThemedDevice/B");
        }

        protected override Window CreateShell()
        {
            Lifecycle.Add(nameof(CreateShell));
            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.DataContext = ServiceProvider.GetRequiredService<MainWindowViewModel>();
            return mainWindow;
        }

        protected override void InitializeShell(Window shell)
        {
            Lifecycle.Add(nameof(InitializeShell));
            base.InitializeShell(shell);
        }

        protected override void OnInitialized()
        {
            Lifecycle.Add(nameof(OnInitialized));
            var navigationService = ServiceProvider.GetRequiredService<IViewZoneManager>();
            navigationService.SetInitialView("MainContentZone", "Equipment.Dashboard", null);
            base.OnInitialized();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Lifecycle.Add(nameof(OnExit));
            Trace.WriteLine(string.Join(" → ", Lifecycle));
            if (_trace != null) Trace.Listeners.Remove(_trace);
            base.OnExit(e);
        }

        private void ReportDiagnostic(Func<string> message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => ReportDiagnostic(message));
                return;
            }
            if (MainWindow?.DataContext is MainWindowViewModel shell) shell.AddResult(message);
        }

        private sealed class DemoTraceListener(Action<Func<string>> report) : TraceListener
        {
            public override void Write(string? message) { }
            public override void WriteLine(string? message)
            {
                if (message == null) return;
                // The debugger and other listeners still receive the original framework trace.
                if (System.Text.RegularExpressions.Regex.IsMatch(message, @"[\u3400-\u9fff]"))
                {
                    var tokens = System.Text.RegularExpressions.Regex.Matches(message, @"\b(?:[A-Za-z]+Exception|ViewZoneNotFound|ViewNotFound|InvalidContentHost)\b")
                        .Cast<System.Text.RegularExpressions.Match>().Select(match => match.Value).Distinct().ToArray();
                    report(() => Localization.F("Diag.TraceFramework", string.Join(" · ", tokens)));
                }
                else report(() => $"Trace · {message}");
            }
        }
    }
}
