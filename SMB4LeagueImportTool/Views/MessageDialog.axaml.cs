using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using SMB4LeagueImportTool.Services;

namespace SMB4LeagueImportTool.Views
{
    /// <summary>
    /// Shows a message or a choice with action-specific labels.
    /// Escape and closing the dialog cancel the action.
    /// </summary>
    public sealed partial class MessageDialog : Window
    {
        private readonly bool _isQuestion;

        // For the XAML previewer.
        public MessageDialog()
            : this(new DialogMessage("Message text", "Title", DialogIcon.Information), isQuestion: true)
        {
        }

        public MessageDialog(DialogMessage message, bool isQuestion)
        {
            InitializeComponent();

            _isQuestion = isQuestion;

            Title = message.Title;
            MessageText.Text = message.Text.TrimEnd();
            AcceptButton.Content = isQuestion ? message.AcceptLabel : "OK";
            NoButton.Content = message.CancelLabel;
            AcceptButton.Classes.Set("accent", !message.DefaultNo);
            NoButton.Classes.Set("accent", message.DefaultNo);
            ReviewDetails.IsVisible = message.Details != null;
            DetailsText.Text = message.Details;
            AcceptButton.IsCancel = !isQuestion;
            NoButton.IsVisible = isQuestion;

            (string shape, string color) = message.Icon switch
            {
                DialogIcon.Error => (
                    "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M15.5,7 L17,8.5 13.5,12 17,15.5 15.5,17 12,13.5 8.5,17 7,15.5 10.5,12 7,8.5 8.5,7 12,10.5 Z",
                    "#D13438"),
                DialogIcon.Warning => (
                    "M12,2 L23,21 1,21 Z M11,9 L11,15 13,15 13,9 Z M11,16.5 L11,18.5 13,18.5 13,16.5 Z",
                    "#E0A100"),
                _ => (
                    "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M11,6.5 L11,8.5 13,8.5 13,6.5 Z M11,10.5 L11,17.5 13,17.5 13,10.5 Z",
                    "#1F7FD1")
            };

            MessageIcon.Data = Geometry.Parse(shape);
            MessageIcon.Foreground = Brush.Parse(color);

            AcceptButton.IsDefault = !message.DefaultNo;
            NoButton.IsDefault = message.DefaultNo;
            Opened += (_, _) => (message.DefaultNo ? NoButton : AcceptButton).Focus();

            // Tunneling, because the message text handles the copy keys even with nothing selected.
            AddHandler(KeyDownEvent, Dialog_KeyDown, RoutingStrategies.Tunnel);
        }

        // Require an intentional Alt+Y for actions that default to keeping the user's work.
        private async void Dialog_KeyDown(object? sender, KeyEventArgs e)
        {
            if (_isQuestion &&
                e.Key is Key.Y or Key.N &&
                e.KeyModifiers is KeyModifiers.None or KeyModifiers.Alt)
            {
                e.Handled = true;
                if (e.Key == Key.Y && NoButton.IsDefault && e.KeyModifiers == KeyModifiers.None)
                    return;

                Close(e.Key == Key.Y);
            }
            else if (string.IsNullOrEmpty(MessageText.SelectedText) &&
                     Application.Current?.PlatformSettings?.HotkeyConfiguration.Copy
                         .Any(gesture => gesture.Matches(e)) == true)
            {
                e.Handled = true;

                if (Clipboard is not null)
                    await Clipboard.SetTextAsync($"{Title}\n\n{MessageText.Text}" +
                        (ReviewDetails.IsVisible ? $"\n\n{DetailsText.Text}" : ""));
            }
        }

        private void AcceptButton_Click(object? sender, RoutedEventArgs e) => Close(true);

        private void NoButton_Click(object? sender, RoutedEventArgs e) => Close(false);
    }
}
