using CommunityToolkit.Mvvm.Input;
using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.ViewModels;
using static SMB4LeagueImportTool.Tests.SaveFolder;

namespace SMB4LeagueImportTool.Tests
{
    public sealed class MainWindowViewModelTests : IDisposable
    {
        private readonly SaveFolder _folder = SaveFolder.CreateTypical();
        private readonly FakeDialogs _dialogs = new();
        private readonly FakeFilePicker _picker = new();
        private readonly FakeSettings _settings = new();
        private readonly FakeSystem _system = new();
        private readonly MainWindowViewModel _vm;

        public MainWindowViewModelTests()
        {
            _picker.SavesFolder = _folder.Root;
            _vm = new MainWindowViewModel(_dialogs, _picker, _settings, _system);
        }

        public void Dispose() => _folder.Dispose();

        private static Task Run(IAsyncRelayCommand command)
        {
            Assert.True(command.CanExecute(null), "Command is disabled.");
            return command.ExecuteAsync(null);
        }

        private async Task SelectAndLoadAsync()
        {
            await Run(_vm.SelectSavesFolderCommand);
        }

        private LeagueGridRow Row(string rawGuid) =>
            _vm.Rows.Single(r => r.Model.Info.RawGuidHex == rawGuid);

        private void AssertButtons(bool load, bool save, bool export)
        {
            Assert.Equal(
                (load, save, export),
                (_vm.LoadCommand.CanExecute(null),
                    _vm.SaveCommand.CanExecute(null),
                    _vm.ExportCommand.CanExecute(null)));

            Assert.True(_vm.SelectSavesFolderCommand.CanExecute(null));
            Assert.True(_vm.OpenSavesFolderCommand.CanExecute(null));
            Assert.True(_vm.AboutCommand.CanExecute(null));
            Assert.True(_vm.OpenLogsCommand.CanExecute(null));
            Assert.True(_vm.QuitCommand.CanExecute(null));
        }

        // -------------------- startup and folder selection --------------------

        [Fact]
        public void Initial_state()
        {
            Assert.Equal($"SMB4 League Import Tool {VersionInfo.Version}", _vm.Title);
            Assert.Equal("Select your SMB4 saves folder to begin.", _vm.StatusText);
            Assert.Equal("No folder selected", _vm.SavesFolderText);
            AssertButtons(load: false, save: false, export: false);
        }

        [Fact]
        public async Task Startup_loads_the_last_valid_folder()
        {
            _settings.LastSavesFolder = _folder.Root;

            await _vm.InitializeAsync();

            Assert.Equal(_folder.Root, _vm.SavesFolderText);
            Assert.NotEmpty(_vm.Rows);
            Assert.Equal(0, _settings.SaveCount);
            AssertButtons(load: true, save: false, export: true);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(@"C:\does\not\exist")]
        public async Task Startup_ignores_an_unusable_last_folder(string? last)
        {
            _settings.LastSavesFolder = last;

            await _vm.InitializeAsync();

            Assert.Empty(_dialogs.Shown);
            Assert.Equal("Select your SMB4 saves folder to begin.", _vm.StatusText);
        }

        [Fact]
        public async Task Selecting_a_folder_remembers_it()
        {
            await Run(_vm.SelectSavesFolderCommand);

            Assert.Equal(_folder.Root, _settings.LastSavesFolder);
            Assert.Equal(_folder.Root, _vm.SavesFolderText);
            Assert.NotEmpty(_vm.Rows);
            AssertButtons(load: true, save: false, export: true);
        }

        [Fact]
        public async Task Canceling_the_picker_changes_nothing()
        {
            _picker.SavesFolder = null;

            await Run(_vm.SelectSavesFolderCommand);

            Assert.Equal("Select your SMB4 saves folder to begin.", _vm.StatusText);
            Assert.Equal(0, _settings.SaveCount);
        }

        [Fact]
        public async Task Selecting_an_invalid_folder_is_refused()
        {
            using var empty = new SaveFolder();
            _picker.SavesFolder = empty.Root;

            await Run(_vm.SelectSavesFolderCommand);

            Assert.Equal(["Invalid Saves Folder"], _dialogs.Titles);
            Assert.Equal("master.sav not found.", _vm.StatusText);
            Assert.Equal(0, _settings.SaveCount);
            AssertButtons(load: false, save: false, export: false);
        }

        [Fact]
        public async Task Environment_warnings_appear_once_per_session_in_order()
        {
            File.WriteAllText(_folder.PathOf("steam_autocloud.vdf"), "");
            _system.WrongProtonPrefix = true;

            await Run(_vm.SelectSavesFolderCommand);
            await Run(_vm.SelectSavesFolderCommand);

            Assert.Equal(["Steam Cloud Detected", "Wine/Proton Prefix Warning"], _dialogs.Titles);
        }

        // -------------------- loading --------------------

        [Fact]
        public async Task Load_fills_rows_and_selects_the_first()
        {
            await SelectAndLoadAsync();

            Assert.Equal(7, _vm.Rows.Count);
            Assert.Same(_vm.Rows[0], _vm.SelectedRow);
            Assert.Equal(
                "Loaded 7 of 7 saves.",
                _vm.StatusText);
            Assert.Empty(_dialogs.Shown);
            Assert.False(_vm.IsBusy);
            AssertButtons(load: true, save: false, export: true);
        }

        [Fact]
        public async Task Default_rows_are_locked()
        {
            await SelectAndLoadAsync();

            Assert.False(Row(Default1).CanToggleRegistration);
            Assert.True(Row(CustomA).CanToggleRegistration);
        }

        [Fact]
        public async Task Rows_without_a_guid_are_locked()
        {
            _folder.AddNonDatabaseSave("league-corrupt.sav");
            await SelectAndLoadAsync();

            Assert.Equal("league-corrupt (failed to open)", _vm.Rows[^1].Name);
            Assert.False(_vm.Rows[^1].CanToggleRegistration);
        }

        [Fact]
        public async Task Folder_that_became_invalid_disables_load()
        {
            await Run(_vm.SelectSavesFolderCommand);
            File.Delete(_folder.MasterPath);

            await Run(_vm.LoadCommand);

            Assert.Equal(["Invalid Saves Folder"], _dialogs.Titles);
            Assert.Equal("master.sav not found.", _vm.StatusText);
            AssertButtons(load: false, save: false, export: false);
        }

        [Fact]
        public async Task Folder_without_leagues_clears_the_rows()
        {
            await SelectAndLoadAsync();

            foreach (string file in Directory.GetFiles(_folder.Root, "league-*.sav"))
                File.Delete(file);

            await Run(_vm.LoadCommand);

            Assert.Empty(_vm.Rows);
            Assert.Null(_vm.SelectedRow);
            Assert.Equal("master.sav found, but no league-*.sav files were detected.", _vm.StatusText);
            AssertButtons(load: true, save: false, export: false);
        }

        [Fact]
        public async Task Rows_of_another_folder_or_a_failed_load_do_not_stay_visible()
        {
            await SelectAndLoadAsync();
            var previous = _vm.SelectedRow;
            await Run(_vm.SelectSavesFolderCommand);
            Assert.NotSame(previous, _vm.SelectedRow);
            Assert.NotEmpty(_vm.Rows);

            _folder.AddNonDatabaseSave("master.sav");
            await Run(_vm.LoadCommand);
            Assert.Empty(_vm.Rows);
        }

        [Fact]
        public async Task Load_error_is_shown_and_leaves_save_and_export_disabled()
        {
            _folder.AddNonDatabaseSave("master.sav");

            await SelectAndLoadAsync();

            Assert.Equal(["Error Loading Data"], _dialogs.Titles);
            Assert.Equal("Loading failed.", _vm.StatusText);
            AssertButtons(load: true, save: false, export: false);
        }

        [Fact]
        public async Task Repair_question_is_asked_once_and_results_are_listed()
        {
            _folder.AddLeague(MissingE, "Echo", fileName: "league-1.sav");
            _folder.AddLeague("FFFFFFFFFFFF4FFFFFFFFFFFFFFFFFF6", "Foxtrot", fileName: "league-2.sav");

            await SelectAndLoadAsync();

            Assert.Contains("league-1.sav", _dialogs.Shown[0].Text);
            Assert.Contains("league-2.sav", _dialogs.Shown[0].Text);
            Assert.True(_dialogs.Shown[0].DefaultNo);
            Assert.Equal(
                ["Repair League Save Filenames?", "League Save Filenames Normalized"],
                _dialogs.Titles);
            Assert.Contains(
                $"league-1.sav → {FileNameFor(MissingE)}   (Echo){Environment.NewLine}league-2.sav → ",
                _dialogs.Shown[1].Text);
        }

        [Fact]
        public async Task Declining_repair_applies_to_every_mismatch()
        {
            _folder.AddLeague(MissingE, "Echo", fileName: "league-1.sav");
            _folder.AddLeague("FFFFFFFFFFFF4FFFFFFFFFFFFFFFFFF6", "Foxtrot", fileName: "league-2.sav");
            _dialogs.AnswerNo.Add("Repair League Save Filenames?");

            await SelectAndLoadAsync();

            Assert.Equal(
                ["Repair League Save Filenames?", "League Save Filename Repair Skipped"],
                _dialogs.Titles);
            Assert.True(File.Exists(_folder.PathOf("league-1.sav")));
            Assert.True(File.Exists(_folder.PathOf("league-2.sav")));
        }

        [Fact]
        public async Task Everything_is_disabled_while_a_load_is_running()
        {
            var dialogOpen = new TaskCompletionSource();
            _folder.AddLeague(MissingE, "Echo", fileName: "league-1.sav");
            _dialogs.Gate = dialogOpen.Task;

            Task load = Run(_vm.SelectSavesFolderCommand);

            Assert.True(_vm.IsBusy);
            Assert.Equal("Loading leagues and franchises…", _vm.StatusText);
            Assert.False(_vm.LoadCommand.CanExecute(null));
            Assert.False(_vm.SelectSavesFolderCommand.CanExecute(null));
            Assert.False(_vm.QuitCommand.CanExecute(null));
            Assert.False(await _vm.TryCloseAsync());

            dialogOpen.SetResult();
            await load;
            Assert.False(_vm.IsBusy);
        }

        // -------------------- editing --------------------

        [Fact]
        public async Task Toggling_tracks_changes_against_the_loaded_state()
        {
            await SelectAndLoadAsync();

            Row(CustomB).IsRegistered = true;
            Assert.Equal("Pending changes…", _vm.StatusText);
            AssertButtons(load: true, save: true, export: true);

            Row(CustomB).IsRegistered = false;
            Assert.Equal("No pending changes.", _vm.StatusText);
            AssertButtons(load: true, save: false, export: true);
        }

        [Fact]
        public async Task Sorting_is_stable_toggles_and_keeps_the_selection()
        {
            await SelectAndLoadAsync();
            var selected = _vm.SelectedRow = Row(CustomA);

            _vm.SortByRegisteredCommand.Execute(null);
            Assert.Equal(
                [CustomB, FranchiseD, Default1, Default2, Default3, CustomA, FranchiseC],
                _vm.Rows.Select(r => r.Model.Info.RawGuidHex));
            Assert.True(_vm.IsSortedAscending);
            Assert.Same(selected, _vm.SelectedRow);

            Row(CustomB).IsRegistered = true;
            Assert.Equal(CustomB, _vm.Rows[0].Model.Info.RawGuidHex);

            _vm.SortByRegisteredCommand.Execute(null);
            Assert.Equal(
                [CustomB, Default1, Default2, Default3, CustomA, FranchiseC, FranchiseD],
                _vm.Rows.Select(r => r.Model.Info.RawGuidHex));
            Assert.False(_vm.IsSortedAscending);
        }

        [Fact]
        public async Task Rows_copy_as_tab_separated_text()
        {
            await SelectAndLoadAsync();

            Assert.Equal(
                "False\tCustom\tBeta League\tBBBBBBBB-BBBB-4BBB-BBBB-BBBBBBBBBBB2",
                Row(CustomB).ClipboardText);
        }

        // -------------------- saving --------------------

        [Fact]
        public async Task Save_confirms_counts_and_writes_the_registrations()
        {
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;
            Row(FranchiseD).IsRegistered = true;
            Row(CustomA).IsRegistered = false;

            await Run(_vm.SaveCommand);

            var confirm = Assert.Single(_dialogs.Shown);
            Assert.Equal("Confirm Save Changes", confirm.Title);
            Assert.Contains("Registered saves: 5 → 6", confirm.Text);
            Assert.Contains(_folder.MasterPath, confirm.Details);
            Assert.Equal(
                new[] { Default1, Default2, Default3, FranchiseC, CustomB, FranchiseD }.Select(g => g + ":0"),
                _folder.ReadMasterRows());
            Assert.Equal(
                "Saved changes successfully. A timestamped backup of master.sav was created.",
                _vm.StatusText);
            AssertButtons(load: true, save: false, export: true);

            // The saved state is the new baseline.
            Row(CustomA).IsRegistered = true;
            AssertButtons(load: true, save: true, export: true);
        }

        [Fact]
        public async Task Saving_from_a_filtered_list_keeps_hidden_edits_and_load_order()
        {
            await SelectAndLoadAsync();
            Row(CustomA).IsRegistered = false;
            Row(CustomB).IsRegistered = true;
            _vm.SortByNameCommand.Execute(null);
            _vm.Search = "Beta";
            Assert.Same(Row(CustomB), Assert.Single(_vm.VisibleRows));

            await Run(_vm.SaveCommand);

            Assert.Equal(
                new[] { Default1, Default2, Default3, FranchiseC, CustomB }.Select(g => g + ":0"),
                _folder.ReadMasterRows());
            Assert.False(_vm.HasUnsavedChanges);
            Assert.DoesNotContain(_vm.Rows, row => row.Changed);
        }

        [Fact]
        public async Task Sorting_does_not_change_the_saved_order()
        {
            await SelectAndLoadAsync();
            _vm.SortByRegisteredCommand.Execute(null);
            Row(CustomB).IsRegistered = true;

            await Run(_vm.SaveCommand);

            Assert.Equal(
                new[] { Default1, Default2, Default3, CustomA, FranchiseC, CustomB }.Select(g => g + ":0"),
                _folder.ReadMasterRows());
        }

        [Fact]
        public async Task Declining_the_save_confirmation_writes_nothing()
        {
            await SelectAndLoadAsync();
            byte[] original = File.ReadAllBytes(_folder.MasterPath);
            Row(CustomB).IsRegistered = true;
            _dialogs.AnswerNo.Add("Confirm Save Changes");

            await Run(_vm.SaveCommand);

            Assert.Equal(original, File.ReadAllBytes(_folder.MasterPath));
            AssertButtons(load: true, save: true, export: true);
        }

        [Fact]
        public async Task Save_is_refused_when_a_checked_save_is_missing()
        {
            _folder.WriteMaster(Default1, Default2, Default3, MissingE);
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;

            await Run(_vm.SaveCommand);

            var message = Assert.Single(_dialogs.Shown);
            Assert.Equal("Missing Save Files", message.Title);
            Assert.Contains("• (Missing save file) (EEEEEEEE-EEEE-4EEE-EEEE-EEEEEEEEEEE5)", message.Text);
            Assert.Equal("Save canceled. One or more checked saves are missing.", _vm.StatusText);
            Assert.Equal(4, _folder.ReadMasterRows().Count);
        }

        [Fact]
        public async Task Save_checks_master_sav_before_confirming()
        {
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;
            File.Delete(_folder.MasterPath);

            await Run(_vm.SaveCommand);

            Assert.Equal(["Missing master.sav"], _dialogs.Titles);
        }

        [Fact]
        public async Task Save_errors_keep_the_pending_changes()
        {
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;
            _folder.AddNonDatabaseSave("master.sav");

            await Run(_vm.SaveCommand);

            Assert.Equal(["Confirm Save Changes", "Save Error"], _dialogs.Titles);
            AssertButtons(load: true, save: true, export: true);
        }

        // -------------------- running game --------------------

        [Fact]
        public async Task Auto_load_waits_for_the_game_to_close_and_allows_retry()
        {
            _system.RunningGame = new Smb4GameProcessInfo("supermegabaseball", 42);
            await Run(_vm.SelectSavesFolderCommand);
            Assert.Empty(_vm.Rows);
            Assert.Contains("Retry loading", _vm.StatusText);
            Assert.True(_vm.LoadCommand.CanExecute(null));

            _system.RunningGame = null;
            await Run(_vm.LoadCommand);
            Assert.NotEmpty(_vm.Rows);
        }

        [Fact]
        public async Task Running_game_blocks_load_save_and_export()
        {
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;
            _system.RunningGame = new Smb4GameProcessInfo("supermegabaseball", 42);

            await Run(_vm.LoadCommand);
            await Run(_vm.SaveCommand);
            await Run(_vm.ExportCommand);

            Assert.Equal(
                Enumerable.Repeat("Super Mega Baseball 4 Is Running", 3),
                _dialogs.Titles);
            Assert.Contains("Detected process: supermegabaseball.exe (PID 42)", _dialogs.Shown[0].Text);
            Assert.Contains("then try to load leagues and franchises again.", _dialogs.Shown[0].Text);
            Assert.Contains("then try to save registration changes again.", _dialogs.Shown[1].Text);
            Assert.Contains("then try to export a save file again.", _dialogs.Shown[2].Text);
            Assert.Null(_picker.SuggestedExportName);
            Assert.Equal(5, _folder.ReadMasterRows().Count);
        }

        // -------------------- exporting --------------------

        [Fact]
        public async Task Export_leaves_destination_untouched_if_game_starts_in_the_picker()
        {
            await SelectAndLoadAsync();
            _vm.SelectedRow = Row(CustomB);
            _picker.ExportPath = _folder.PathOf("shared.sav");
            File.WriteAllText(_picker.ExportPath, "original");
            _picker.OnPickingExportPath = () =>
                _system.RunningGame = new Smb4GameProcessInfo("supermegabaseball", 42);

            await Run(_vm.ExportCommand);

            Assert.Equal("original", File.ReadAllText(_picker.ExportPath));
            Assert.Equal(["Super Mega Baseball 4 Is Running"], _dialogs.Titles);
        }

        [Fact]
        public async Task Export_refuses_the_active_master_and_explains_why()
        {
            await SelectAndLoadAsync();
            _vm.SelectedRow = Row(CustomB);
            _picker.ExportPath = _folder.MasterPath;
            var original = File.ReadAllBytes(_folder.MasterPath);

            await Run(_vm.ExportCommand);

            Assert.Equal(original, File.ReadAllBytes(_folder.MasterPath));
            Assert.Contains("master.sav", Assert.Single(_dialogs.Shown).Text);
        }

        [Fact]
        public async Task Duplicate_registrations_count_once_from_load_through_save()
        {
            _folder.WriteMaster(Default1, CustomA, Default1, FranchiseC, CustomA);
            var original = File.ReadAllBytes(_folder.MasterPath);
            await SelectAndLoadAsync();

            Assert.Equal(3, _vm.Rows.Count(row => row.IsRegistered));
            Assert.Contains("3 currently registered", _vm.Totals);
            Assert.False(_vm.HasUnsavedChanges);
            Assert.Equal(original, File.ReadAllBytes(_folder.MasterPath));

            Row(CustomB).IsRegistered = true;
            await Run(_vm.SaveCommand);

            var review = Assert.Single(_dialogs.Shown);
            Assert.Contains("Registered saves: 3 → 4", review.Text);
            Assert.Contains("4 currently registered", _vm.Totals);
            Assert.Equal(new[] { Default1, CustomA, FranchiseC, CustomB }.Select(g => g + ":0"),
                _folder.ReadMasterRows());
        }

        [Fact]
        public async Task Export_copies_the_selected_row()
        {
            using var target = new SaveFolder();
            _picker.ExportPath = target.PathOf("shared.sav");
            await SelectAndLoadAsync();
            _vm.SelectedRow = Row(FranchiseD);

            await Run(_vm.ExportCommand);

            Assert.Equal(FileNameFor(FranchiseD), _picker.SuggestedExportName);
            Assert.Equal(
                File.ReadAllBytes(_folder.PathOf(FileNameFor(FranchiseD))),
                File.ReadAllBytes(_picker.ExportPath));
            Assert.Equal("Exported Delta Franchise to shared.sav.", _vm.Notice);
            Assert.Empty(_dialogs.Shown);
        }

        [Fact]
        public async Task Export_problems_have_their_own_messages()
        {
            _folder.WriteMaster(Default1, Default2, Default3, MissingE);
            await SelectAndLoadAsync();

            _vm.SelectedRow = null;
            Assert.False(_vm.ExportCommand.CanExecute(null));
            await _vm.ExportCommand.ExecuteAsync(null);

            _vm.SelectedRow = Row(MissingE);
            Assert.False(_vm.ExportCommand.CanExecute(null));
            await _vm.ExportCommand.ExecuteAsync(null);

            _vm.SelectedRow = Row(CustomA);
            File.Delete(_folder.PathOf(FileNameFor(CustomA)));
            await Run(_vm.ExportCommand);

            _vm.SelectedRow = Row(CustomB);
            _picker.ExportPath = _folder.PathOf(Path.Combine("no-such-folder", "x.sav"));
            await Run(_vm.ExportCommand);

            Assert.Equal(
                ["No Row Selected", "No Save File", "Save File Missing", "Export Error"],
                _dialogs.Titles);
        }

        [Fact]
        public async Task Review_and_discard_cover_hidden_rows_and_an_even_swap()
        {
            await SelectAndLoadAsync();
            Row(CustomA).IsRegistered = false;
            Row(CustomB).IsRegistered = true;
            _vm.Search = FileNameFor(CustomB);
            Assert.Equal(Row(CustomB), Assert.Single(_vm.VisibleRows));
            Assert.Contains("1 hidden", _vm.Summary);
            _dialogs.AnswerNo.Add("Confirm Save Changes");
            await Run(_vm.SaveCommand);
            var review = Assert.Single(_dialogs.Shown);
            Assert.Contains("Pending removal: Alpha League", review.Text);
            Assert.Contains("Pending registration: Beta League", review.Text);
            await Run(_vm.DiscardCommand);
            Assert.True(Row(CustomA).IsRegistered);
            Assert.False(Row(CustomB).IsRegistered);
            Assert.False(_vm.HasUnsavedChanges);
        }

        // -------------------- folders, about, closing --------------------

        [Fact]
        public async Task Open_saves_folder_needs_a_folder()
        {
            await Run(_vm.OpenSavesFolderCommand);
            Assert.Equal(["No Saves Folder"], _dialogs.Titles);

            await Run(_vm.SelectSavesFolderCommand);
            await Run(_vm.OpenSavesFolderCommand);
            Assert.Equal([_folder.Root], _system.OpenedFolders);
        }

        [Fact]
        public async Task Folder_opening_errors_are_shown()
        {
            await Run(_vm.SelectSavesFolderCommand);
            _system.OpenFolderError = new IOException("no file manager");

            await Run(_vm.OpenSavesFolderCommand);
            await Run(_vm.OpenLogsCommand);

            Assert.Equal(["Open Saves Folder Error", "Open Logs Folder Error"], _dialogs.Titles);
        }

        [Fact]
        public async Task About_shows_version_and_log_path()
        {
            await Run(_vm.AboutCommand);

            var about = Assert.Single(_dialogs.Shown);
            Assert.StartsWith(VersionInfo.FullVersion, about.Text);
            Assert.Contains(AppLogger.LogFilePath, about.Text);
        }

        [Theory]
        [InlineData("close the tool")]
        [InlineData("reload leagues and franchises")]
        [InlineData("select a different saves folder")]
        public async Task Unsaved_changes_are_kept_when_the_user_says_no(string action)
        {
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;
            _dialogs.AnswerNo.Add("Discard Unsaved Changes?");

            if (action.StartsWith("close"))
                Assert.False(await _vm.TryCloseAsync());
            else
                await Run(action.StartsWith("reload") ? _vm.LoadCommand : _vm.SelectSavesFolderCommand);

            Assert.Contains($"if you {action}.", Assert.Single(_dialogs.Shown).Text);
            Assert.True(Row(CustomB).IsRegistered);
            AssertButtons(load: true, save: true, export: true);
        }

        [Fact]
        public async Task Open_question_about_unsaved_changes_keeps_the_window_open()
        {
            await SelectAndLoadAsync();
            Row(CustomB).IsRegistered = true;
            var dialogOpen = new TaskCompletionSource();
            _dialogs.Gate = dialogOpen.Task;
            Task about = Run(_vm.AboutCommand);

            Assert.False(await _vm.TryCloseAsync());

            dialogOpen.SetResult();
            await about;
        }

        [Fact]
        public async Task Closing_cleans_up_the_legacy_temp_folder()
        {
            Directory.CreateDirectory(_folder.PathOf("_smb4_temp"));
            await Run(_vm.SelectSavesFolderCommand);

            Assert.True(await _vm.TryCloseAsync());
            Assert.False(Directory.Exists(_folder.PathOf("_smb4_temp")));
        }

        [Fact]
        public void Quit_asks_the_window_to_close()
        {
            bool requested = false;
            _vm.CloseRequested += (_, _) => requested = true;

            _vm.QuitCommand.Execute(null);

            Assert.True(requested);
            Assert.Equal("Doing some cleanup...", _vm.StatusText);
        }
    }
}
