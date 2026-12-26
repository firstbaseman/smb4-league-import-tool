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
        private void OpenWindow(bool rememberFolder = true)
        {
            _settings.LastSavesFolder = rememberFolder ? _folder.Root : null;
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
            if (buttonName is "QuitButton" or "AboutButton" or "ExportButton" or "CopyGuidButton" or "HelpButton")
            {
                string name = buttonName is "ExportButton" or "CopyGuidButton" ? "FileMenu" : "AppMenu";
                ClickAt(Find<Button>(name));
                var menu = Assert.IsType<MenuFlyout>(Find<Button>(name).Flyout);
                var item = menu.Items.OfType<MenuItem>().Single(i => i.Name == buttonName);
                Assert.True(item.IsEffectivelyEnabled);
                ClickAt(item);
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
        public async Task Startup_shows_rows_and_selects_the_first()
        {
            await OpenAndLoadAsync();

            var rows = _window.GetVisualDescendants().OfType<TableViewRow>().ToList();
            Assert.Equal(7, rows.Count);
            Assert.Same(_vm.Rows[0], _vm.SelectedRow);
            Assert.True(RowControl(_vm.Rows[0].Model.Info.RawGuidHex!).IsSelected);
            Assert.True(_vm.ExportCommand.CanExecute(null));
            Assert.False(Find<Button>("SaveButton").IsEffectivelyEnabled);
            Assert.True(Find<Button>("ReloadButton").IsEffectivelyEnabled);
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
                "Beta League, Custom, Unregistered on disk, pending: Pending registration",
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

            await WaitUntil(() => _window.OwnedWindows.Count == 1);
            Assert.Equal("Repair League Save Filenames?", Dialog.Title);
            Assert.False(_vm.QuitCommand.CanExecute(null));

            Assert.True(DialogButton(Dialog, "Skip repair").IsDefault);
            ClickAt(DialogButton(Dialog, "Repair filenames"), Dialog);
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
            Assert.True(DialogButton(Dialog, "Keep editing").IsDefault);
            Press(Key.Enter, window: Dialog);
            Assert.True(_window.IsVisible);
            Assert.True(_vm.HasUnsavedChanges);
            Click("QuitButton");
            ClickAt(DialogButton(Dialog, "Discard changes"), Dialog);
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
            Press(Key.Y, window: Dialog);
            Assert.True(_window.IsVisible);
            Assert.True(_vm.HasUnsavedChanges);
            Press(Key.Y, RawInputModifiers.Alt, Dialog);
            Assert.False(_window.IsVisible);
        }

        [AvaloniaFact]
        public async Task Copy_keys_copy_the_whole_message()
        {
            await OpenAndLoadAsync();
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
        public async Task Closing_without_changes_does_not_ask()
        {
            await OpenAndLoadAsync();

            _window.Close();

            Assert.False(_window.IsVisible);
        }

        [AvaloniaFact]
        public async Task Startup_warning_appears_on_top_of_the_window()
        {
            File.WriteAllText(_folder.PathOf("steam_autocloud.vdf"), "");

            OpenWindow();

            Assert.Equal("Steam Cloud Detected", Dialog.Title);
            Assert.True(_window.IsVisible);
            ClickAt(DialogButton(Dialog, "OK"), Dialog);
            await WaitUntil(() => _vm.IsIdle);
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
            OpenWindow(rememberFolder: false);
            Save(_window, "folder");
            Click("ChooseFirstFolder");
            await WaitUntil(() => _vm.Rows.Count > 0 && _vm.IsIdle);
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            _window.MouseMove(new Point(1, 1));
            Dispatcher.UIThread.RunJobs();
            Save(_window, "loaded");

            ClickAt(Box(RowControl(CustomB)));
            Assert.Contains(_window.GetVisualDescendants().OfType<TextBlock>(),
                text => text.IsEffectivelyVisible && text.Text?.Replace('\u00a0', ' ') == "20 teams  ·  4 divisions  ·  2 conferences");
            Save(_window, "registered");
            Click("SaveButton");
            Assert.Equal("Confirm Save Changes", Dialog.Title);
            Save(Dialog, "confirm");
            ClickAt(DialogButton(Dialog, "Save changes"), Dialog);
            await WaitUntil(() => _vm.IsIdle);
            Assert.StartsWith("Saved changes successfully", _vm.StatusText);
            Assert.Single(Directory.GetFiles(_folder.Root, "master.sav.*.bak"));
            Assert.Equal("Include Beta League in SMB4", AutomationProperties.GetName(Box(RowControl(CustomB))));
            Assert.Equal("Beta League, Custom, Registered on disk",
                AutomationProperties.GetName(RowControl(CustomB)));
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
            _vm.Filter = 3;
            Assert.False(_vm.CanSearch);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(CustomB, Assert.Single(_vm.VisibleRows).Model.Info.RawGuidHex);
            Click("UndoButton");
            Assert.Empty(_vm.VisibleRows);
            Assert.Equal("No pending changes", _vm.EmptyMessage);
            Assert.False(_vm.HasUnsavedChanges);
            _vm.Filter = 0;
            Assert.Equal(CustomA, _vm.Search);
            Assert.Equal(CustomA, Assert.Single(_vm.VisibleRows).Model.Info.RawGuidHex);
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
            Assert.False(_vm.DetailsOpen);
            Save(_window, "compact-list");
            Click("DetailsButton");
            Assert.True(_vm.DetailsOpen);
            var fields = _window.GetVisualDescendants().OfType<SelectableTextBlock>().Select(b => b.Text);
            Assert.Contains(selected.DisplayGuid, fields);
            Assert.Contains(selected.Model.Info.SaveFileName, fields);
            Save(_window, "compact");
            var scroll = Find<ScrollViewer>("DetailsScroll");
            scroll.ScrollToEnd();
            Dispatcher.UIThread.RunJobs();
            Assert.True(scroll.Offset.Y > 0);
            _vm.Search = "Alpha";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, scroll.Offset.Y);
            _vm.DetailsOpen = false;
            Dispatcher.UIThread.RunJobs();
            Assert.True(Find<TableView>("LeaguesTable").Bounds.Width > 700);
        }

        [AvaloniaFact]
        public async Task Missing_files_can_be_revealed_without_losing_search_or_edits()
        {
            _folder.WriteMaster(Default1, CustomA, MissingE);
            await OpenAndLoadAsync();
            _vm.Search = "Beta";
            Dispatcher.UIThread.RunJobs();
            ClickAt(Box(RowControl(CustomB)));
            Click("MissingButton");
            Assert.True(Assert.Single(_vm.VisibleRows).Missing);
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            Save(_window, "missing");
            ClickAt(Box(RowControl(MissingE)));
            Click("MissingButton");
            Assert.Equal("Beta", _vm.Search);
            Assert.True(Assert.Single(_vm.VisibleRows).Changed);
            Assert.Contains("1 hidden", _vm.Summary);
            Click("MissingButton");
            Click("SaveButton");
            ClickAt(DialogButton(Dialog, "Save changes"), Dialog);
            await WaitUntil(() => _vm.IsIdle);
            Assert.False(_vm.HasMissingFiles);
            Assert.False(_vm.ShowMissingOnly);
            Assert.Equal(CustomB, Assert.Single(_vm.VisibleRows).Model.Info.RawGuidHex);
        }

        [AvaloniaFact]
        public async Task Export_feedback_and_pending_edits_are_visible_together()
        {
            await OpenAndLoadAsync();
            ClickAt(Box(RowControl(CustomB)));
            _picker.ExportPath = _folder.PathOf("example.sav");
            Click("ExportButton");
            Assert.True(Find<TextBlock>("ActionFeedback").IsEffectivelyVisible);
            Assert.Contains("example.sav", _vm.Notice);
            Assert.True(_vm.HasUnsavedChanges);
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            Save(_window, "export");
        }

        [AvaloniaFact]
        public async Task First_run_guides_folder_selection_load_and_keyboard_search()
        {
            OpenWindow(rememberFolder: false);
            Assert.False(Find<Button>("LoadButton").IsEffectivelyVisible);
            Assert.True(Find<Button>("ChooseFirstFolder").IsEffectivelyVisible);
            Save(_window, "first-run");
            Click("ChooseFirstFolder");
            await WaitUntil(() => _vm.Rows.Count > 0 && _vm.IsIdle);

            ClickAt(RowControl(CustomB));
            Press(Key.F, RawInputModifiers.Control);
            var search = Find<TextBox>("SearchBox");
            Assert.True(search.IsFocused);
            search.Text = "nothing-matches";
            Dispatcher.UIThread.RunJobs();
            Assert.True(Find<Button>("ClearFiltersButton").IsEffectivelyVisible);
            Click("ClearFiltersButton");
            Assert.Equal(7, _vm.VisibleRows.Count);
        }

        [AvaloniaFact]
        public async Task Keyboard_review_exposes_full_ids_and_cancel_keeps_the_edit()
        {
            await OpenAndLoadAsync();
            ClickAt(Box(RowControl(CustomB)));
            Press(Key.S, RawInputModifiers.Control);
            Assert.Equal("Confirm Save Changes", Dialog.Title);
            var details = Dialog.GetVisualDescendants().OfType<Expander>().Single();
            Assert.False(details.IsExpanded);
            details.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(_vm.SelectedRow!.DisplayGuid, Assert.IsType<TextBlock>(details.Content).Text);
            Press(Key.Escape, window: Dialog);
            Assert.True(_vm.HasUnsavedChanges);
            Assert.Empty(_window.OwnedWindows);
        }

        [AvaloniaFact]
        public async Task Dark_compact_window_handles_long_names_and_an_unreadable_save()
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            try
            {
                _folder.AddNonDatabaseSave("league-broken.sav");
                _folder.AddLeague(MissingE, new string('W', 80));
                await OpenAndLoadAsync();
                _window.Width = _window.MinWidth;
                _window.Height = _window.MinHeight;
                _vm.Search = "broken";
                Dispatcher.UIThread.RunJobs();
                Assert.Contains("unreadable", Assert.Single(_vm.VisibleRows).AccessibleName);
                Assert.Contains("1 unreadable", _vm.StatusText);
                Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
                Save(_window, "compact-dark");
            }
            finally
            {
                Application.Current.RequestedThemeVariant = ThemeVariant.Default;
            }
        }

        [AvaloniaTheory]
        [InlineData(1.25)]
        [InlineData(1.5)]
        [InlineData(2.0)]
        public async Task Scaled_compact_layout_keeps_search_and_review_reachable(double scale)
        {
            await OpenAndLoadAsync();
            _window.Width = _window.MinWidth;
            _window.Height = _window.MinHeight;
            _window.SetRenderScaling(scale);
            Dispatcher.UIThread.RunJobs();
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            _vm.Search = "Beta";
            Dispatcher.UIThread.RunJobs();
            ClickAt(Box(RowControl(CustomB)));
            var search = Find<TextBox>("SearchBox");
            var menu = Find<Button>("OpenSavesFolderButton");
            Assert.True(menu.TranslatePoint(new Point(menu.Bounds.Width, 0), search)!.Value.X <= 0);
            var review = Find<Button>("SaveButton");
            var corner = review.TranslatePoint(new Point(review.Bounds.Width, review.Bounds.Height), _window)!.Value;
            Assert.True(corner.X <= _window.Bounds.Width && corner.Y <= _window.Bounds.Height);
            if (scale == 1.5)
                Save(_window, "scaled");
            Click("SaveButton");
            Assert.True(DialogButton(Dialog, "Save changes").IsEffectivelyVisible);
            Press(Key.Escape, window: Dialog);
            Assert.True(_vm.HasUnsavedChanges);
        }

        [AvaloniaFact]
        public async Task Escape_restores_results_and_dismisses_feedback_without_losing_edits()
        {
            await OpenAndLoadAsync();
            ClickAt(Box(RowControl(CustomB)));
            _vm.Search = "Beta";
            Dispatcher.UIThread.RunJobs();
            Click("CopyGuidButton");
            Assert.Equal(_vm.SelectedRow!.DisplayGuid, await _window.Clipboard!.TryGetTextAsync());
            Assert.Contains("Beta League", _vm.Notice);
            Press(Key.Escape);
            Assert.Equal(7, _vm.VisibleRows.Count);
            Press(Key.Escape);
            Assert.False(_vm.HasNotice);
            Assert.True(_vm.HasUnsavedChanges);
        }

        [AvaloniaFact]
        public async Task Undo_restores_the_saved_accessible_state_and_repair_defaults_to_skip()
        {
            _folder.AddLeague(MissingE, "Echo", fileName: "league-1.sav");
            OpenWindow();
            await WaitUntil(() => _window.OwnedWindows.Count == 1);
            Press(Key.Enter, window: Dialog);
            await WaitUntil(() => _window.OwnedWindows.Any(w => w.Title == "League Save Filename Repair Skipped"));
            Press(Key.Enter, window: Dialog);
            await WaitUntil(() => _vm.IsIdle && _vm.IsDataLoaded);
            Assert.True(File.Exists(_folder.PathOf("league-1.sav")));
            Assert.Contains("locked", AutomationProperties.GetName(RowControl(Default1)));
            ClickAt(Box(RowControl(CustomB)));
            Click("UndoButton");
            Assert.Equal("Beta League, Custom, Unregistered on disk",
                AutomationProperties.GetName(RowControl(CustomB)));
        }

        [AvaloniaTheory]
        [InlineData("AppMenu")]
        [InlineData("FileMenu")]
        public async Task Menu_displays_every_action_in_a_vertical_list(string name)
        {
            await OpenAndLoadAsync();
            Find<TrimmedTextBlock>("SavesFolderPath").Text = @"C:\SMB4\Example Saves";
            Click(name);
            var menu = Assert.IsType<MenuFlyout>(Find<Button>(name).Flyout);
            Assert.True(menu.IsOpen);
            var items = menu.Items.OfType<MenuItem>().ToArray();
            Assert.Equal(4, items.Length);
            var popup = TopLevel.GetTopLevel(items[0])!;
            Save(popup, name);
            var presenter = items[0].GetVisualAncestors().OfType<MenuFlyoutPresenter>().First();

            double previousBottom = 0;
            foreach (var item in items)
            {
                var origin = item.TranslatePoint(default, presenter)!.Value;
                Assert.True(origin.Y >= previousBottom, $"Overlapping menu action: {item.Header}");
                Assert.True(item.Bounds.Height > 0);
                Assert.True(origin.X + item.Bounds.Width <= presenter.Bounds.Width + 1);
                previousBottom = origin.Y + item.Bounds.Height;
            }
            Assert.True(previousBottom <= presenter.Bounds.Height + 1);
            menu.Hide();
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
            foreach (var field in details.Cast<TextBlock>().Append(RowControl(CustomB).GetVisualDescendants().OfType<TextBlock>().Single(b => b.Classes.Contains("shortId"))))
            {
                Assert.Contains("avares://", field.FontFamily.ToString());
                Assert.Equal("Cascadia Mono", new Avalonia.Media.Typeface(field.FontFamily).GlyphTypeface.FamilyName);
                Assert.Equal(12, field.FontSize);
            }
        }

        private static void Save(TopLevel window, string name)
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);

            if (Environment.GetEnvironmentVariable("SMB4LIT_SCREENSHOTS") is { Length: > 0 } folder)
                frame.Save(Path.Combine(folder, name + ".png"), new PngBitmapEncoderOptions());
        }
    }
}
