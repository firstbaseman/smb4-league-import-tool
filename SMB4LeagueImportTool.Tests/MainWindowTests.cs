using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SMB4LeagueImportTool.Services;
using SMB4LeagueImportTool.ViewModels;
using SMB4LeagueImportTool.Views;
using static SMB4LeagueImportTool.Tests.SaveFolder;

namespace SMB4LeagueImportTool.Tests
{
    public sealed class MainWindowTests : IDisposable
    {
        private readonly SaveFolder _folder = SaveFolder.CreateTypical();
        private readonly FakeSettings _settings = new();
        private readonly FakeFilePicker _picker = new();
        private readonly FakeSystem _system = new();
        private MainWindow _window = null!;
        private MainWindowViewModel _vm = null!;

        public void Dispose() => _folder.Dispose();

        /// <summary>Opens the real window with real dialogs and a remembered folder.</summary>
        private void OpenWindow()
        {
            _settings.LastSavesFolder = _folder.Root;
            _picker.SavesFolder = _folder.Root;
            _window = new MainWindow();
            _vm = new MainWindowViewModel(
                new WindowDialogService(_window), _picker, _settings, _system);
            _window.DataContext = _vm;
            _window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        private async Task OpenAndLoadAsync()
        {
            OpenWindow();
            Click("LoadButton");
            await WaitUntil(() => _vm.Rows.Count > 0 && _vm.IsIdle);
        }

        private static async Task WaitUntil(Func<bool> condition)
        {
            for (int i = 0; i < 500 && !condition(); i++)
                await Task.Delay(10);

            Assert.True(condition(), "Timed out.");
            Dispatcher.UIThread.RunJobs();
        }

        private T Find<T>(string name) where T : Control =>
            _window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

        private void Click(string buttonName)
        {
            if (buttonName == "QuitButton")
            {
                ClickAt(Find<Button>("MoreButton"));
                var menu = Assert.IsType<MenuFlyout>(Find<Button>("MoreButton").Flyout);
                var item = menu.Items.OfType<MenuItem>().Single(i => i.Name == buttonName);
                Assert.True(item.IsEffectivelyEnabled);
                var command = Assert.IsAssignableFrom<System.Windows.Input.ICommand>(item.Command);
                menu.Hide();
                command.Execute(null);
                Dispatcher.UIThread.RunJobs();
                return;
            }
            ClickAt(Find<Button>(buttonName));
        }

        private void ClickAt(Control control, Window? window = null)
        {
            window ??= _window;
            Dispatcher.UIThread.RunJobs();
            var center = control.TranslatePoint(
                new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private void Press(Key key, RawInputModifiers modifiers = RawInputModifiers.None, Window? window = null)
        {
            window ??= _window;
            window.KeyPress(key, modifiers, PhysicalKey.None, null);
            // The key press may have closed the window.
            if (window.IsVisible)
                window.KeyRelease(key, modifiers, PhysicalKey.None, null);

            Dispatcher.UIThread.RunJobs();
        }

        private TableViewRow RowControl(string rawGuid) =>
            _window.GetVisualDescendants().OfType<TableViewRow>()
                .Single(r => r.DataContext is LeagueGridRow row && row.Model.Info.RawGuidHex == rawGuid);

        private static CheckBox Box(TableViewRow row) =>
            row.GetVisualDescendants().OfType<CheckBox>().Single();

        private MessageDialog Dialog => Assert.IsType<MessageDialog>(Assert.Single(_window.OwnedWindows));

        private static Button DialogButton(MessageDialog dialog, string content) =>
            dialog.GetVisualDescendants().OfType<Button>().Single(b => b.IsVisible && Equals(b.Content, content));

        [AvaloniaFact]
        public async Task Load_button_shows_rows_and_selects_the_first()
        {
            await OpenAndLoadAsync();

            var rows = _window.GetVisualDescendants().OfType<TableViewRow>().ToList();
            Assert.Equal(7, rows.Count);
            Assert.Same(_vm.Rows[0], _vm.SelectedRow);
            Assert.True(RowControl(_vm.Rows[0].Model.Info.RawGuidHex!).IsSelected);
            Assert.True(Find<Button>("ExportButton").IsEffectivelyEnabled);
            Assert.False(Find<Button>("SaveButton").IsEffectivelyEnabled);
            Assert.True(Find<Button>("LoadButton").IsFocused);
        }

        [AvaloniaFact]
        public async Task One_click_on_a_checkbox_toggles_and_selects_its_row()
        {
            await OpenAndLoadAsync();

            ClickAt(Box(RowControl(CustomB)));

            Assert.Equal(CustomB, _vm.SelectedRow!.Model.Info.RawGuidHex);
            Assert.True(_vm.SelectedRow.IsRegistered);
            Assert.Equal("Pending changes…", Find<TextBlock>("Status").Text);
            Assert.Equal(
                "Beta League, Custom, registered",
                AutomationProperties.GetName(RowControl(CustomB)));
            Assert.True(Find<Button>("SaveButton").IsEffectivelyEnabled);
        }

        [AvaloniaFact]
        public async Task Locked_rows_can_be_selected_but_not_changed()
        {
            await OpenAndLoadAsync();
            var row = RowControl(Default2);

            ClickAt(Box(row));

            Assert.Equal(Default2, _vm.SelectedRow!.Model.Info.RawGuidHex);
            Assert.True(_vm.SelectedRow.IsRegistered);
            Assert.Contains("locked", row.Classes);
            Assert.DoesNotContain("locked", RowControl(CustomA).Classes);

            Press(Key.Space);
            Assert.True(_vm.SelectedRow.IsRegistered);
        }

        [AvaloniaFact]
        public async Task Keyboard_moves_toggles_and_copies()
        {
            await OpenAndLoadAsync();
            ClickAt(RowControl(FranchiseC));

            Press(Key.Down);
            Assert.Equal(CustomB, _vm.SelectedRow!.Model.Info.RawGuidHex);

            Press(Key.Space);
            Assert.True(_vm.SelectedRow.IsRegistered);
            Press(Key.Space);
            Assert.False(_vm.SelectedRow.IsRegistered);

            Press(Key.C, RawInputModifiers.Control);
            Assert.Equal(_vm.SelectedRow.ClipboardText, await _window.Clipboard!.TryGetTextAsync());
        }

        [AvaloniaFact]
        public async Task Header_click_sorts_and_keeps_row_styles_right()
        {
            await OpenAndLoadAsync();

            Click("RegisteredHeader");

            Assert.True(_vm.IsSortedAscending);
            var shown = _window.GetVisualDescendants().OfType<TableViewRow>().OrderBy(r => r.Bounds.Y).ToList();
            Assert.Equal(_vm.Rows, shown.Select(r => (LeagueGridRow)r.DataContext!));
            Assert.All(shown, r => Assert.Equal(
                ((LeagueGridRow)r.DataContext!).IsDefaultLeague, r.Classes.Contains("locked")));
        }

        [AvaloniaFact]
        public async Task Repair_question_works_while_loading_in_the_background()
        {
            _folder.AddLeague(MissingE, "Echo", fileName: "league-1.sav");
            OpenWindow();

            Click("LoadButton");
            await WaitUntil(() => _window.OwnedWindows.Count == 1);
            Assert.Equal("Repair League Save Filenames?", Dialog.Title);
            Assert.False(_vm.QuitCommand.CanExecute(null));

            ClickAt(DialogButton(Dialog, "Yes"), Dialog);
            await WaitUntil(() => _window.OwnedWindows.Any(w => w.Title == "League Save Filenames Normalized"));
            Press(Key.Enter, window: Dialog);

            Assert.Empty(_window.OwnedWindows);
            Assert.True(File.Exists(_folder.PathOf(FileNameFor(MissingE))));
        }

        [AvaloniaFact]
        public async Task Closing_with_unsaved_changes_asks_first()
        {
            await OpenAndLoadAsync();
            ClickAt(Box(RowControl(CustomB)));

            _window.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Discard Unsaved Changes?", Dialog.Title);

            Press(Key.Escape, window: Dialog);
            Assert.Empty(_window.OwnedWindows);
            Assert.True(_window.IsVisible);

            Click("QuitButton");
            Press(Key.Enter, window: Dialog);
            Assert.False(_window.IsVisible);
        }

        [AvaloniaFact]
        public async Task Y_and_N_answer_a_question()
        {
            await OpenAndLoadAsync();
            ClickAt(Box(RowControl(CustomB)));

            _window.Close();
            Dispatcher.UIThread.RunJobs();
            Press(Key.N, window: Dialog);
            Assert.Empty(_window.OwnedWindows);
            Assert.True(_window.IsVisible);

            _window.Close();
            Dispatcher.UIThread.RunJobs();
            Press(Key.Y, RawInputModifiers.Alt, Dialog);
            Assert.False(_window.IsVisible);
        }

        [AvaloniaFact]
        public async Task Copy_keys_copy_the_whole_message()
        {
            OpenWindow();
            Click("AboutButton");

            Press(Key.N, window: Dialog);
            Press(Key.C, RawInputModifiers.Control, Dialog);

            string? copied = await Dialog.Clipboard!.TryGetTextAsync();
            Assert.StartsWith("About SMB4 League Import Tool", copied);
            Assert.Contains("SMB4LeagueImportTool.log", copied);

            // With focus in the text, a selection is copied on its own. Without one, everything is.
            var text = Dialog.GetVisualDescendants().OfType<SelectableTextBlock>().Single();
            text.Focus();
            text.SelectionStart = 0;
            text.SelectionEnd = 7;
            Press(Key.C, RawInputModifiers.Control, Dialog);
            Assert.Equal("Version", await Dialog.Clipboard!.TryGetTextAsync());

            text.SelectionEnd = 0;
            Press(Key.C, RawInputModifiers.Control, Dialog);
            Assert.Equal(copied, await Dialog.Clipboard!.TryGetTextAsync());
        }

        [AvaloniaFact]
        public void Open_message_does_not_block_a_shutdown()
        {
            // A second warning is waiting. It must not be shown once the window is gone.
            _system.WrongProtonPrefix = true;
            File.WriteAllText(_folder.PathOf("steam_autocloud.vdf"), "");
            OpenWindow();
            Assert.Equal("Steam Cloud Detected", Dialog.Title);

            _window.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.False(_window.IsVisible);
        }

        [AvaloniaFact]
        public void Closing_without_changes_does_not_ask()
        {
            OpenWindow();

            Click("QuitButton");

            Assert.False(_window.IsVisible);
        }

        [AvaloniaFact]
        public void Startup_warning_appears_on_top_of_the_window()
        {
            File.WriteAllText(_folder.PathOf("steam_autocloud.vdf"), "");

            OpenWindow();

            Assert.Equal("Steam Cloud Detected", Dialog.Title);
            Assert.True(_window.IsVisible);
            ClickAt(DialogButton(Dialog, "OK"), Dialog);
            Assert.Equal(_folder.Root, _vm.SavesFolderText);
        }

        [AvaloniaFact]
        public async Task Long_text_is_trimmed_with_a_tooltip()
        {
            _folder.AddLeague(MissingE, new string('W', 80));
            await OpenAndLoadAsync();

            TrimmedTextBlock NameOf(string guid) =>
                RowControl(guid).GetVisualDescendants().OfType<TrimmedTextBlock>().First();

            Assert.True(NameOf(MissingE).IsTrimmed);
            Assert.Equal(new string('W', 80), ToolTip.GetTip(NameOf(MissingE)));
            Assert.False(NameOf(CustomA).IsTrimmed);
        }

        [AvaloniaFact]
        public async Task Registering_a_league_creates_a_backup_and_updates_the_status()
        {
            OpenWindow();
            // Keep the temporary directory and Windows account out of tutorial images.
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            Save(_window, "folder");
            Click("LoadButton");
            await WaitUntil(() => _vm.Rows.Count > 0 && _vm.IsIdle);
            Save(_window, "loaded");

            ClickAt(Box(RowControl(CustomB)));
            Save(_window, "registered");
            Click("SaveButton");
            Assert.Equal("Confirm Save Changes", Dialog.Title);
            // The review includes the real destination. Use the tutorial folder in public images.
            var review = Dialog.GetVisualDescendants().OfType<SelectableTextBlock>().Single();
            Assert.Contains(_folder.Root, review.Text);
            review.Text = review.Text!.Replace(_folder.Root, @"C:\SMB4\Example Saves");
            Dispatcher.UIThread.RunJobs();
            Save(Dialog, "confirm");
            ClickAt(DialogButton(Dialog, "Yes"), Dialog);
            await WaitUntil(() => _vm.IsIdle);
            Assert.StartsWith("Saved changes successfully", _vm.StatusText);
            Assert.Single(Directory.GetFiles(_folder.Root, "master.sav.*.bak"));
            Save(_window, "saved");
        }

        // Set SMB4LIT_SCREENSHOTS to a folder to look at the result.
        [AvaloniaTheory]
        [InlineData("Light")]
        [InlineData("Dark")]
        public async Task Window_and_dialogs_render(string theme)
        {
            _folder.WriteMaster(Default1, Default2, Default3, CustomA, FranchiseC, MissingE);
            Application.Current!.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

            try
            {
                await OpenAndLoadAsync();
                Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
                ClickAt(Box(RowControl(CustomB)));
                Click("RegisteredHeader");
                Save(_window, $"main-{theme}");

                Click("AboutButton");
                Save(Dialog, $"about-{theme}");
                Press(Key.Enter, window: Dialog);

                _window.Close();
                Dispatcher.UIThread.RunJobs();
                Save(Dialog, $"question-{theme}");
                Press(Key.Enter, window: Dialog);
            }
            finally
            {
                Application.Current.RequestedThemeVariant = ThemeVariant.Default;
            }
        }

        [AvaloniaFact]
        public async Task Search_keeps_hidden_edits_and_undo_works_in_pending_filter()
        {
            await OpenAndLoadAsync();
            ClickAt(Box(RowControl(CustomB)));
            Find<TextBox>("SearchBox").Text = CustomA;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(CustomA, Assert.Single(_vm.VisibleRows).Model.Info.RawGuidHex);
            Assert.Contains("1 hidden", _vm.Summary);
            Assert.True(Find<Button>("SaveButton").IsEffectivelyEnabled);
            _vm.Search = "";
            _vm.Filter = 3;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(CustomB, Assert.Single(_vm.VisibleRows).Model.Info.RawGuidHex);
            Click("UndoButton");
            Assert.Empty(_vm.VisibleRows);
            Assert.False(_vm.HasUnsavedChanges);
        }

        [AvaloniaFact]
        public async Task Narrow_layout_exposes_guid_and_real_filename_and_can_hide_details()
        {
            await OpenAndLoadAsync();
            _window.Width = _window.MinWidth;
            _window.Height = _window.MinHeight;
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            _vm.Search = "Beta";
            Dispatcher.UIThread.RunJobs();
            var selected = Assert.Single(_vm.VisibleRows);
            Assert.Same(selected, _vm.SelectedRow);
            var fields = _window.GetVisualDescendants().OfType<SelectableTextBlock>().Select(b => b.Text);
            Assert.Contains(selected.DisplayGuid, fields);
            Assert.Contains(selected.Model.Info.SaveFileName, fields);
            Save(_window, "compact");
            _vm.DetailsOpen = false;
            Dispatcher.UIThread.RunJobs();
            Assert.True(Find<TableView>("LeaguesTable").Bounds.Width > 700);
        }

        [AvaloniaFact]
        public async Task Identifiers_use_embedded_Cascadia_Mono_while_names_use_Inter()
        {
            await OpenAndLoadAsync();
            _vm.Search = "Beta";
            Dispatcher.UIThread.RunJobs();
            var row = RowControl(CustomB).GetVisualDescendants().OfType<TrimmedTextBlock>().ToArray();
            Assert.Equal("Inter", new Avalonia.Media.Typeface(row[0].FontFamily).GlyphTypeface.FamilyName);
            var details = _window.GetVisualDescendants().OfType<SelectableTextBlock>().ToArray();
            Assert.Equal(2, details.Length);
            foreach (var field in details.Cast<TextBlock>().Append(row[1]))
            {
                Assert.Contains("avares://", field.FontFamily.ToString());
                Assert.Equal("Cascadia Mono", new Avalonia.Media.Typeface(field.FontFamily).GlyphTypeface.FamilyName);
                Assert.Equal(12, field.FontSize);
            }
        }

        private static void Save(Window window, string name)
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);

            if (Environment.GetEnvironmentVariable("SMB4LIT_SCREENSHOTS") is { Length: > 0 } folder)
                frame.Save(Path.Combine(folder, name + ".png"), new PngBitmapEncoderOptions());
        }
    }
}
