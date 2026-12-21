using ndu.ClefInspect.Services;
using ndu.ClefInspect.Services.WpfServices;
using ndu.ClefInspect.View;
using System.Windows;

namespace ndu.ClefInspect
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private SingleInstanceManager? _instanceManager;
        private void Clef_Startup(object sender, StartupEventArgs e)
        {
            // Install the WPF adapters for the Core services
            UiDispatcher.Instance = new WpfUiDispatcher();
            MessageService.Instance = new WpfMessageService();
            ClipboardService.Instance = new WpfClipboardService();
            FileDialogService.Instance = new WpfFileDialogService();
            ApplicationHost.Instance = new WpfApplicationHost();

            _instanceManager = new SingleInstanceManager(this, e, () => { return new MainView(); });
        }

        private void Clef_Exit(object sender, ExitEventArgs e)
        {
            _instanceManager?.Dispose();
            _instanceManager = null;
        }

        public static void ApplyTheme(bool dark)
        {
            // the theme dictionary is the first merged dictionary in App.xaml
            Current.Resources.MergedDictionaries[0] = new ResourceDictionary
            {
                Source = new Uri(dark ? "/Resources/DarkTheme.xaml" : "/Resources/LightTheme.xaml", UriKind.Relative)
            };
        }
    }
}
