using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ndu.ClefInspect.Services;

namespace ndu.ClefInspect.Avalonia.Services
{
    /// <summary>Marshals onto the Avalonia UI thread. Implements <see cref="IUiDispatcher"/>.</summary>
    public sealed class AvaloniaUiDispatcher : IUiDispatcher
    {
        // after shutdown started, calls from background threads (e.g. file scanning) are ignored
        private volatile bool _shutdownStarted;

        public AvaloniaUiDispatcher()
        {
            Dispatcher.UIThread.ShutdownStarted += (_, _) => _shutdownStarted = true;
        }

        public void Invoke(Action action)
        {
            if (_shutdownStarted)
            {
                return;
            }
            if (Dispatcher.UIThread.CheckAccess())
            {
                action();
            }
            else
            {
                Dispatcher.UIThread.Invoke(action);
            }
        }

        public void BeginInvoke(Action action)
        {
            if (!_shutdownStarted)
            {
                Dispatcher.UIThread.Post(action);
            }
        }
    }

    /// <summary>Reads the clipboard via the window's <see cref="TopLevel"/>.</summary>
    public sealed class AvaloniaClipboardService(TopLevel topLevel) : IClipboardService
    {
        public async Task<string?> GetTextAsync()
        {
            IClipboard? clipboard = topLevel.Clipboard;
            return clipboard is null ? null : await clipboard.TryGetTextAsync();
        }
    }

    /// <summary>Shows the open-file picker via the window's <see cref="IStorageProvider"/>.</summary>
    public sealed class AvaloniaFileDialogService(TopLevel topLevel) : IFileDialogService
    {
        public async Task<IReadOnlyList<string>?> PickFilesToOpenAsync()
        {
            IReadOnlyList<IStorageFile> files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open log files",
                AllowMultiple = true,
                FileTypeFilter =
                [
                    new FilePickerFileType("All supported logs") { Patterns = ["*.json", "*.clef"] },
                    new FilePickerFileType("JSON (*.json)") { Patterns = ["*.json"] },
                    new FilePickerFileType("CLEF (*.clef)") { Patterns = ["*.clef"] },
                    FilePickerFileTypes.All,
                ],
            });
            if (files.Count == 0)
            {
                return null;
            }
            List<string> paths = [];
            foreach (IStorageFile file in files)
            {
                string? path = file.TryGetLocalPath();
                if (path != null)
                {
                    paths.Add(path);
                }
            }
            return paths.Count > 0 ? paths : null;
        }
    }

    /// <summary>Shows a simple error window. Implements <see cref="IMessageService"/>.</summary>
    public sealed class AvaloniaMessageService(Func<Window?> ownerProvider) : IMessageService
    {
        public void ShowError(string message, string caption)
        {
            void Show()
            {
                Button ok = new() { Content = "OK", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 80 };
                Window dialog = new()
                {
                    Title = caption,
                    Width = 480,
                    SizeToContent = SizeToContent.Height,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    CanResize = false,
                    Content = new StackPanel
                    {
                        Margin = new Thickness(16),
                        Spacing = 12,
                        Children =
                        {
                            new TextBlock { Text = message, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap },
                            ok,
                        },
                    },
                };
                ok.Click += (_, _) => dialog.Close();

                Window? owner = ownerProvider();
                if (owner is { IsVisible: true })
                {
                    dialog.ShowDialog(owner);
                }
                else
                {
                    dialog.Show();
                }
            }

            if (Dispatcher.UIThread.CheckAccess())
            {
                Show();
            }
            else
            {
                Dispatcher.UIThread.Post(Show);
            }
        }
    }

    /// <summary>Shuts down the desktop application. Implements <see cref="IApplicationHost"/>.</summary>
    public sealed class AvaloniaApplicationHost(IClassicDesktopStyleApplicationLifetime lifetime) : IApplicationHost
    {
        public void Shutdown() => lifetime.Shutdown();
    }
}
