using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ndu.ClefInspect.ViewModel.ClefView;

namespace ndu.ClefInspect.Avalonia.Views
{
    public partial class ClefFilterView : UserControl
    {
        public ClefFilterView()
        {
            InitializeComponent();
        }

        private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

        // The filter-value rows have no live "Visible" notification, so refresh container
        // visibility directly when the search text changes (mirrors the WPF CollectionViewSource filter).
        private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            ListBox? list = this.FindControl<ListBox>("FilterValuesList");
            if (list?.ItemsSource is null)
            {
                return;
            }
            foreach (object? item in list.ItemsSource)
            {
                if (item is ClefFilterViewModel.ClefFilterValueViewModel vm
                    && list.ContainerFromItem(item) is Control container)
                {
                    container.IsVisible = vm.Visible;
                }
            }
        }
    }
}
