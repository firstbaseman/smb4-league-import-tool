using Avalonia;
using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        // Also used by the Avalonia previewer, so it must not start anything itself.
        public static AppBuilder BuildAvaloniaApp()
        {
            var builder = AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace();

            if (UseSoftwareRendering())
            {
                builder = builder
                    .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] })
                    .With(new X11PlatformOptions { RenderingMode = [X11RenderingMode.Software] });
            }

            return builder;
        }

        // GPU rendering is unreliable under Wine/Proton, so it is off there by default.
        // SMB4LIT_SOFTWARE_RENDERING=1 or 0 overrides the choice on any system.
        private static bool UseSoftwareRendering() =>
            Environment.GetEnvironmentVariable("SMB4LIT_SOFTWARE_RENDERING") switch
            {
                "1" => true,
                "0" => false,
                _ => RuntimeEnvironmentInfo.IsProbablyWineOrProton()
            };

        private static void CurrentDomain_UnhandledException(
            object sender,
            UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                AppLogger.Error("Unhandled application exception.", ex);
            }
            else
            {
                AppLogger.Error(
                    "Unhandled application exception. Exception object was not a System.Exception.");
            }
        }
    }
}
