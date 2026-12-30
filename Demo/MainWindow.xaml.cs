using RJi.Mvvm.Wpf;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;

namespace RJi.Mvvm.Wpf.Demo
{
    [AddSingleton]
    public partial class MainWindow : Window
    {
        private readonly GridLength _defaultLogHeight;

        public MainWindow()
        {
            InitializeComponent();
            _defaultLogHeight = LogRow.Height;
            LanguagePicker.SelectedValue = Localization.Current.Language;
            Language = XmlLanguage.GetLanguage(Localization.Current.Language == "en" ? "en-US" : "zh-CN");
        }

        private void OnLanguageSelected(object sender, SelectionChangedEventArgs args)
        {
            if (IsInitialized && ((ComboBox)sender).SelectedValue is string language)
                Localization.Current.ChangeLanguage(language);
        }

        private void ResetLogHeight(object sender, MouseButtonEventArgs args)
        {
            LogRow.Height = _defaultLogHeight;
            args.Handled = true;
        }
    }
}
