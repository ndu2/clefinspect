namespace ndu.ClefInspect.Services
{
    /// <summary>
    /// Marshals an action onto the UI thread
    /// </summary>
    public interface IUiDispatcher
    {
        void Invoke(Action action);
        void BeginInvoke(Action action);
    }

    public sealed class InlineUiDispatcher : IUiDispatcher
    {
        public void Invoke(Action action) => action();
        public void BeginInvoke(Action action) => action();
    }

    public static class UiDispatcher
    {
        public static IUiDispatcher Instance { get; set; } = new InlineUiDispatcher();
    }

    /// <summary>Shows a modal error message to the user. Replaces <c>MessageBox.Show</c>.</summary>
    public interface IMessageService
    {
        void ShowError(string message, string caption);
    }

    public sealed class NoOpMessageService : IMessageService
    {
        public void ShowError(string message, string caption)
            => Console.Error.WriteLine($"{caption}: {message}");
    }

    public static class MessageService
    {
        public static IMessageService Instance { get; set; } = new NoOpMessageService();
    }

    /// <summary>
    /// Reads text from the system clipboard. Replaces <c>System.Windows.Clipboard</c>. Async because
    /// the Avalonia clipboard API is async-only (blocking it on the UI thread would deadlock).
    /// </summary>
    public interface IClipboardService
    {
        Task<string?> GetTextAsync();
    }

    public sealed class NoOpClipboardService : IClipboardService
    {
        public Task<string?> GetTextAsync() => Task.FromResult<string?>(null);
    }

    public static class ClipboardService
    {
        public static IClipboardService Instance { get; set; } = new NoOpClipboardService();
    }

    /// <summary>
    /// Shows the "open log file(s)" picker. Replaces <c>Microsoft.Win32.OpenFileDialog</c>.
    /// Returns the chosen paths, or <c>null</c> if the user cancelled. Async because Avalonia's
    /// <c>StorageProvider</c> picker is async-only.
    /// </summary>
    public interface IFileDialogService
    {
        Task<IReadOnlyList<string>?> PickFilesToOpenAsync();
    }

    public sealed class NoOpFileDialogService : IFileDialogService
    {
        public Task<IReadOnlyList<string>?> PickFilesToOpenAsync() => Task.FromResult<IReadOnlyList<string>?>(null);
    }

    public static class FileDialogService
    {
        public static IFileDialogService Instance { get; set; } = new NoOpFileDialogService();
    }

    /// <summary>Interface to Application.Current.Shutdown()</c>.</summary>
    public interface IApplicationHost
    {
        void Shutdown();
    }

    public sealed class NoOpApplicationHost : IApplicationHost
    {
        public void Shutdown() { }
    }

    public static class ApplicationHost
    {
        public static IApplicationHost Instance { get; set; } = new NoOpApplicationHost();
    }
}
