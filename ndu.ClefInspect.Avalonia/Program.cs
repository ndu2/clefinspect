using Avalonia;

namespace ndu.ClefInspect.Avalonia
{
    internal static class Program
    {
        /// <summary>
        /// The single-instance claim made before the UI starts. <c>null</c> means another instance is
        /// already running and this process is only forwarding file arguments; non-null means this
        /// process is the primary and <see cref="App"/> should start the listener.
        /// </summary>
        public static SingleInstanceManager? SingleInstance { get; private set; }

        // Avalonia configuration, don't remove; also used by the visual designer.
        [STAThread]
        public static void Main(string[] args)
        {
            SingleInstanceManager singleInstance = new();
            if (!singleInstance.TryClaim(args))
            {
                // A primary instance is already running; we forwarded our file arguments to it. Exit
                // before starting Avalonia so the UI lifetime is never spun up for this process.
                return;
            }
            SingleInstance = singleInstance;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace();
    }
}
