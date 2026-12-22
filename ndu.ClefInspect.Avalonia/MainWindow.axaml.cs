using System.Reflection;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using ndu.ClefInspect.ViewModel.ClefView;
using ndu.ClefInspect.ViewModel.MainView;

namespace ndu.ClefInspect.Avalonia
{
    public partial class MainWindow : Window
    {
        private readonly MenuItem? _columnsMenu;
        private MainViewModel? _vm;

        public MainWindow()
        {
            InitializeComponent();
            Version v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 1);
            Title += $" {v.Major}.{v.Minor}.{v.Build}";

            _columnsMenu = this.FindControl<MenuItem>("ColumnsMenu");
            _columnsMenu?.SubmenuOpened += (_, _) => RebuildColumnsMenu();

            AddHandler(DragDrop.DropEvent, OnDrop);
            AddHandler(DragDrop.DragOverEvent, OnDragOver);

            DataContextChanged += OnDataContextChanged;
        }

        private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

        private void OnDataContextChanged(object? sender, EventArgs e)
        {
            _vm = DataContext as MainViewModel;
        }

        protected override void OnClosed(EventArgs e)
        {
            // stop the file scanning of all tabs before the dispatcher shuts down
            _vm?.CloseAllTabs();
            base.OnClosed(e);
        }

        private void RebuildColumnsMenu()
        {
            if (_columnsMenu is null || _vm?.ActiveTab?.ClefViewModel is not ClefViewModel cvm)
            {
                return;
            }
            cvm.ColumnsMenu.Execute(null); // let the view-model refresh its discovered columns
            _columnsMenu.Items.Clear();
            foreach (ClefViewModel.DataColumnView col in cvm.DataColumns)
            {
                MenuItem item = new()
                {
                    Header = col.Header,
                    ToggleType = MenuItemToggleType.CheckBox,
                    IsChecked = col.Enabled,
                };
                ClefViewModel.DataColumnView captured = col;
                item.Click += (_, _) => captured.Enabled = item.IsChecked;
                _columnsMenu.Items.Add(item);
            }
        }

        private void OnDragOver(object? sender, DragEventArgs e)
        {
            e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void OnDrop(object? sender, DragEventArgs e)
        {
            if (_vm is null || !e.DataTransfer.Contains(DataFormat.File))
            {
                return;
            }

            string[] files = [.. (e.DataTransfer.TryGetFiles() ?? [])
                .Select(f => f.TryGetLocalPath())
                .Where(p => p != null)
                .Select(p => p!)];
            if (files.Length == 0)
            {
                return;
            }
            if (files.Length > 1)
            {
                _vm.SetSelectedFilesSorted(files);
            }
            else
            {
                _vm.OpenFiles(files);
            }
        }
    }
}
