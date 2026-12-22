using System.Windows;

namespace ndu.ClefInspect.Services.WpfServices
{
    public sealed class WpfUiDispatcher : IUiDispatcher
    {
        public void Invoke(Action action)
        {
            System.Windows.Threading.Dispatcher? dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.HasShutdownStarted)
            {
                if (dispatcher.CheckAccess())
                {
                    action();
                }
                else
                {
                    dispatcher.Invoke(action);
                }
            }
        }

        public void BeginInvoke(Action action)
        {
            System.Windows.Threading.Dispatcher? dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.HasShutdownStarted)
            {
                dispatcher.BeginInvoke(action);
            }
        }
    }

    public sealed class WpfMessageService : IMessageService
    {
        public void ShowError(string message, string caption)
            => MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public sealed class WpfClipboardService : IClipboardService
    {
        public Task<string?> GetTextAsync()
            => Task.FromResult<string?>(Clipboard.ContainsText() ? Clipboard.GetText() : null);
    }
    public sealed class WpfFileDialogService : IFileDialogService
    {
        public Task<IReadOnlyList<string>?> PickFilesToOpenAsync()
        {
            Microsoft.Win32.OpenFileDialog dialog = new()
            {
                Title = "Open log files",
                Multiselect = true,
                Filter = "All supported logs|*.json;*.clef|JSON (*.json)|*.json|CLEF (*.clef)|*.clef|All files|*.*",
            };
            bool? ok = dialog.ShowDialog();
            IReadOnlyList<string>? result = ok == true && dialog.FileNames.Length > 0 ? dialog.FileNames : null;
            return Task.FromResult(result);
        }
    }
    public sealed class WpfApplicationHost : IApplicationHost
    {
        public void Shutdown() => Application.Current.Shutdown();
    }
}
