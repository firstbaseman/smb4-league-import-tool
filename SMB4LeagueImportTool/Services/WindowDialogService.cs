using Avalonia.Controls;
using Avalonia.Threading;
using SMB4LeagueImportTool.Views;

namespace SMB4LeagueImportTool.Services
{
    /// <summary>Shows dialogs on top of the main window, from any thread.</summary>
    public sealed class WindowDialogService(Window mainWindow) : IDialogService
    {
        public Task ShowAsync(DialogMessage message) => OpenAsync(message, isQuestion: false);

        public Task<bool> ConfirmAsync(DialogMessage message) => OpenAsync(message, isQuestion: true);

        private Task<bool> OpenAsync(DialogMessage message, bool isQuestion) =>
            Dispatcher.UIThread.InvokeAsync(() =>
                // The window can be gone when the system shuts down while an action is waiting.
                mainWindow.IsVisible
                    ? new MessageDialog(message, isQuestion).ShowDialog<bool>(GetTopWindow())
                    : Task.FromResult(false));

        // An unexpected error can occur while another dialog is already open.
        private Window GetTopWindow()
        {
            Window top = mainWindow;

            while (top.OwnedWindows.LastOrDefault(w => w.IsVisible) is { } owned)
                top = owned;

            return top;
        }
    }
}
