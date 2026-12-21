using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using ndu.ClefInspect.Avalonia.Services;
using ndu.ClefInspect.Services;
using ndu.ClefInspect.ViewModel.MainView;

namespace ndu.ClefInspect.Avalonia
{
    public partial class App : Application
    {
        private SingleInstanceManager? _singleInstance;

        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                // The single-instance claim was already made in Program.Main; if we got here we are
                // the primary instance and own the listener.
                _singleInstance = Program.SingleInstance;

                MainWindow window = new();

                // Install the Avalonia adapters for the Core service seams BEFORE constructing the
                // view-model, since MainViewModel opens command-line files (which scan via the
                // dispatcher) and may surface config errors through the message service.
                UiDispatcher.Instance = new AvaloniaUiDispatcher();
                ApplicationHost.Instance = new AvaloniaApplicationHost(desktop);
                ClipboardService.Instance = new AvaloniaClipboardService(window);
                FileDialogService.Instance = new AvaloniaFileDialogService(window);
                MessageService.Instance = new AvaloniaMessageService(() => window);

                MainViewModel viewModel = new();
                ApplyTheme(viewModel.Theme);
                viewModel.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainViewModel.Theme))
                    {
                        ApplyTheme(viewModel.Theme);
                    }
                };
                window.DataContext = viewModel;
                desktop.MainWindow = window;

                if (_singleInstance is not null)
                {
                    _singleInstance.StartServer(window, desktop, viewModel.OpenFiles);
                    desktop.Exit += (_, _) => _singleInstance.Dispose();
                }
            }
            base.OnFrameworkInitializationCompleted();
        }

        private void ApplyTheme(string theme)
        {
            if (string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase))
            {
                RequestedThemeVariant = ThemeVariant.Light;
            }
            else if (string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase))
            {
                RequestedThemeVariant = ThemeVariant.Dark;
            }
            else
            {
                RequestedThemeVariant = ThemeVariant.Default;
            }
        }
    }
}
