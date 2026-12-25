using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Services;
using SMB4LeagueImportTool.ViewModels;
using SMB4LeagueImportTool.Views;

namespace SMB4LeagueImportTool
{
    public sealed partial class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                AppLogger.WriteSessionHeader();

                var window = new MainWindow();
                var dialogs = new WindowDialogService(window);

                Dispatcher.UIThread.UnhandledException += (_, e) =>
                {
                    AppLogger.Error("Unhandled UI thread exception.", e.Exception);

                    // Keep running, as long as there is a window to report the error in.
                    if (!window.IsVisible)
                        return;

                    e.Handled = true;
                    _ = dialogs.ShowAsync(UserMessages.UnexpectedError(e.Exception));
                };

                window.DataContext = new MainWindowViewModel(
                    dialogs,
                    new WindowFilePickerService(window),
                    new JsonSettingsStore(AppPathResolver.GetAppDataFolderPath()),
                    new SystemServices());

                desktop.MainWindow = window;
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
