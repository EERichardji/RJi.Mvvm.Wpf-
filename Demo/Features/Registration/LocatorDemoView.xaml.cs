using System.Windows.Controls;

namespace RJi.Mvvm.Wpf.Demo.Features.Registration;

public partial class LocatorDemoView : UserControl
{
    public LocatorDemoView() => InitializeComponent();
}

public sealed class ApiGeneratedView : UserControl
{
    public ApiGeneratedView()
    {
        var text = new TextBlock();
        text.SetResourceReference(TextBlock.TextProperty, "View.GeneratedPair");
        Content = text;
    }
}

[NavigationTarget(typeof(ApiGeneratedView), Key = "Views.ApiGeneratedView")]
internal sealed class ApiGeneratedModel { }

[NavigationTarget(typeof(ApiGeneratedView), Key = "Demo.Generated.One")]
internal sealed class ApiGeneratedKeyModel { }

[NavigationTarget(typeof(ApiGeneratedView), Keys = new[] { "Demo.Generated.A", "Demo.Generated.B" })]
internal sealed class ApiGeneratedKeysModel { }
