using Avalonia;
using Avalonia.Headless;
using SMB4LeagueImportTool.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApp))]

namespace SMB4LeagueImportTool.Tests
{
    public static class TestApp
    {
        // Skia draws real frames, so tests measure real text and can save screenshots.
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UseSkia()
                .WithInterFont()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
