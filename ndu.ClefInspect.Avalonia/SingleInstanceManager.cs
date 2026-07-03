using System.IO;
using System.IO.Pipes;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using ndu.ClefInspect.Services;

namespace ndu.ClefInspect.Avalonia
{
    /// <summary>
    /// Cross-platform single-instance coordinator. The first instance owns a named mutex and runs a
    /// named-pipe server; later instances launched with file arguments forward those paths to the
    /// owner (which opens them and activates its window) and then exit. A named mutex and
    /// <see cref="NamedPipeServerStream"/> both work on Linux (the pipe is backed by a unix socket),
    /// so this is a faithful port of the WPF version with the WPF/dispatcher bits swapped out.
    /// </summary>
    public sealed class SingleInstanceManager : IDisposable
    {
        // Same identifiers as the WPF build so behaviour is unchanged on Windows.
        private const string PipeName = "1cd72b42-7bf4-4fca-9a1b-67d3bb849886";
        private const char FileSeparator = '\u0002';
        private readonly Mutex _mutex = new(false, "c44c5066-fbaa-479c-b015-7a34429bee03");
        private bool _owned;
        private bool _disposed;

        /// <summary>
        /// Tries to become the primary instance. Returns <c>true</c> when this process should run the
        /// app (it is the owner, or it was launched without file arguments so it opens its own window);
        /// returns <c>false</c> when it forwarded its arguments to an already-running instance and the
        /// caller should shut down.
        /// </summary>
        public bool TryClaim(string[] args)
        {
            try
            {
                _owned = _mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                _owned = true;
            }

            if (_owned || args.Length == 0)
            {
                return true;
            }

            ForwardToPrimary(args);
            return false;
        }

        /// <summary>
        /// Starts listening for forwarded file arguments. If this process is not yet the mutex owner
        /// (a near-simultaneous no-arg launch), it keeps retrying until it becomes the owner.
        /// </summary>
        public void StartServer(Window window, IClassicDesktopStyleApplicationLifetime desktop, Action<string[]> openFiles)
        {
            if (_owned)
            {
                RunServerLoop(window, openFiles);
                return;
            }

            // Not the owner yet: poll until the current owner exits, then take over the server role.
            Timer? timer = null;
            timer = new Timer(_ =>
            {
                bool acquired;
                try
                {
                    acquired = _mutex.WaitOne(0);
                }
                catch (AbandonedMutexException)
                {
                    acquired = true;
                }
                if (acquired)
                {
                    _owned = true;
                    timer?.Dispose();
                    RunServerLoop(window, openFiles);
                }
            }, null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        }

        private static void RunServerLoop(Window window, Action<string[]> openFiles)
        {
            Task.Run(() =>
            {
                while (true)
                {
                    try
                    {
                        using NamedPipeServerStream server = new(PipeName, PipeDirection.In);
                        server.WaitForConnection();
                        using StreamReader reader = new(server);
                        string? data = reader.ReadLine();
                        string[] files = data?.Split(FileSeparator) ?? [];
                        if (files.Length > 0)
                        {
                            UiDispatcher.Instance.Invoke(() =>
                            {
                                if (window.WindowState == WindowState.Minimized)
                                {
                                    window.WindowState = WindowState.Normal;
                                }
                                window.Activate();
                                openFiles(files);
                            });
                        }
                    }
                    catch (Exception)
                    {
                        // The previous owner may release the mutex slightly before it closes its pipe;
                        // back off briefly and retry.
                        Thread.Sleep(100);
                    }
                }
            });
        }

        private static void ForwardToPrimary(string[] args)
        {
            try
            {
                using NamedPipeClientStream client = new(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
                client.Connect(1000);
                using StreamWriter writer = new(client) { AutoFlush = true };
                writer.WriteLine(string.Join(FileSeparator, args));
            }
            catch (Exception)
            {
                MessageService.Instance.ShowError("Could not communicate with the running ClefInspect to open the file.", "ClefInspect");
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            if (_owned)
            {
                try
                {
                    _mutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                    // not held on this thread; ignore
                }
            }
            _mutex.Dispose();
        }
    }
}
