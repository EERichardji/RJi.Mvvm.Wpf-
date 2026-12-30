using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Markup;

namespace RJi.Mvvm.Wpf.Demo;

internal sealed class Localization
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RJi.Mvvm.Wpf.Demo", "language.txt");

    private ResourceDictionary? _dictionary;
    private volatile Dictionary<string, string> _strings = new(StringComparer.Ordinal);

    internal static Localization Current { get; } = new();
    internal string Language { get; private set; } = "zh";
    private Dictionary<string, string> _previousStrings = new(StringComparer.Ordinal);
    public event EventHandler<EventArgs>? LanguageChanged;

    internal void Initialize()
    {
        _dictionary = Application.Current.Resources.MergedDictionaries.FirstOrDefault(dictionary =>
            dictionary.Source?.OriginalString.EndsWith("Resources/Strings.zh.xaml", StringComparison.Ordinal) == true);
        var language = "zh";
        try
        {
            if (File.Exists(SettingsPath)) language = File.ReadAllText(SettingsPath).Trim();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Apply(language);
    }

    internal void ChangeLanguage(string language)
    {
        if (language == Language) return;
        Apply(language);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, Language);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void Apply(string language)
    {
        _previousStrings = _strings;
        Language = language == "en" ? "en" : "zh";
        var resources = Application.Current.Resources.MergedDictionaries;
        var next = Language == "zh" && _dictionary?.Source?.OriginalString.EndsWith("Strings.zh.xaml", StringComparison.Ordinal) == true
            ? _dictionary : new ResourceDictionary
            {
                Source = new Uri($"/RJi.Mvvm.Wpf.Demo;component/Resources/Strings.{Language}.xaml", UriKind.Relative)
            };
        _strings = next.Keys.Cast<string>().ToDictionary(key => key, key => (string)next[key], StringComparer.Ordinal);
        if (_dictionary == null) resources.Add(next);
        else if (!ReferenceEquals(_dictionary, next)) resources[resources.IndexOf(_dictionary)] = next;
        _dictionary = next;
        if (Application.Current.MainWindow is { } window)
            window.Language = XmlLanguage.GetLanguage(Language == "en" ? "en-US" : "zh-CN");
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    internal static string Text(string key) => Current._strings[key];

    internal static string? Find(string key) => Current._strings.TryGetValue(key, out var value) ? value : null;

    internal static string F(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Text(key), args);

    internal static string RefreshDefault(string value, params string[] keys)
    {
        foreach (var key in keys)
            if (Current._previousStrings.TryGetValue(key, out var previous) && value == previous) return Text(key);
        return value;
    }

    internal static void Observe(EventHandler<EventArgs> handler) =>
        WeakEventManager<Localization, EventArgs>.AddHandler(Current, nameof(LanguageChanged), handler);
}
