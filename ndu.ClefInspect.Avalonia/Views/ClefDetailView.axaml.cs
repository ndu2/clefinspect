using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace ndu.ClefInspect.Avalonia.Views
{
    public partial class ClefDetailView : UserControl
    {
        public ClefDetailView()
        {
            InitializeComponent();
        }

        private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
    }
}
