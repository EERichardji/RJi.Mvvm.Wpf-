using RJi.Mvvm.Wpf.Common;
using RJi.Mvvm.Wpf.Dialogs;
using RJi.Mvvm.Wpf.Navigation;
using System;
using System.Linq;

namespace RJi.Mvvm.Wpf.Demo;

internal static class DemoResults
{
    internal static string NavigationOutcome(NavigationStatus status) =>
        Localization.Find($"Outcome.Navigation.{status}") ?? status.ToString();

    internal static string DialogOutcome(IDialogResult result) => result.Success
        ? Localization.F("Outcome.Dialog.Closed", result.Button)
        : Localization.Find($"Outcome.Dialog.{result.Status}") ?? result.Status.ToString();

    internal static string Format(INavigationResult result)
    {
        var context = result.Context;
        return string.Join("\n", NavigationOutcome(result.Status), Field("Status", result.Status), Localization.Text("Log.Context"),
            "  " + Field("Zone", context.ViewZoneName), "  " + Field("ViewKey", context.ViewKey),
            Format(context.Parameters), Field("Exception", result.Exception == null ? null : DescribeError(result.Exception)));
    }

    internal static string Format(IDialogResult result) => string.Join("\n", DialogOutcome(result),
        Field("Status", result.Status), Field("Button", result.Button), Localization.Text("Log.Context"),
        "  " + Field("ViewKey", result.Context.ViewKey),
        "  " + Field("WindowKey", result.Context.WindowKey ?? Localization.Text("Log.Default")),
        Format(result.Context.Parameters, "Input"), Format(result.Parameters, "Output"),
        Field("Exception", result.Exception == null ? null : DescribeError(result.Exception)));

    private static string Format(IReadOnlyParameters parameters, string label = "Parameters")
    {
        if (parameters.Count == 0) return Field(label, null);
        var lines = parameters.Where(entry => entry.Value is not Delegate).GroupBy(entry => entry.Key, StringComparer.Ordinal).Select(group =>
        {
            var values = group.Select(entry => entry.Value switch
            {
                null => Localization.Text("Log.Null"),
                _ => entry.Value.ToString()
            }).ToArray();
            return values.Length == 1 ? $"  {group.Key}: {values[0]}" : $"  {group.Key}: [{string.Join(", ", values)}]";
        });
        return Localization.Text($"Log.{label}") + "\n" + string.Join("\n", lines);
    }

    internal static string Field(string key, object? value) =>
        $"{Localization.Text($"Log.{key}")}: {value ?? Localization.Text("Log.None")}";


    internal static string DescribeError(Exception error)
    {
        var detail = error switch
        {
            NavigationException navigation => Localization.F("Log.ExceptionWithStatus", error.GetType().Name, navigation.Status),
            _ => error.GetType().Name
        };
        // Retain the exception type and status when the original message cannot follow the Demo language.
        if (error.Data["DemoResourceKey"] is string key) detail += $": {Localization.Text(key)}";
        else if (!System.Text.RegularExpressions.Regex.IsMatch(error.Message, @"[\u3400-\u9fff]")) detail += $": {error.Message}";
        return error.InnerException == null ? detail : $"{detail} → {DescribeError(error.InnerException)}";
    }

    internal static T LocalizedError<T>(T error, string key) where T : Exception
    {
        error.Data["DemoResourceKey"] = key;
        return error;
    }
}
