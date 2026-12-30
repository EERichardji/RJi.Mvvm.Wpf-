using System;
using System.Windows.Controls;

namespace RJi.Mvvm.Wpf.Demo.Features.Navigation
{
    public partial class ViewReuseView : UserControl
    {
        private readonly string _instanceId = Guid.NewGuid().ToString("N").Substring(0, 8);

        public ViewReuseView()
        {
            InitializeComponent();
            UpdateInstanceLabel(null, EventArgs.Empty);
            Localization.Observe(UpdateInstanceLabel);
        }

        private void UpdateInstanceLabel(object? sender, EventArgs args) =>
            ViewInstance.Text = Localization.F("View.Instance", _instanceId);
    }
}
