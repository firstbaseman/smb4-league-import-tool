using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Models;
using SMB4LeagueImportTool.Services;

namespace SMB4LeagueImportTool.ViewModels
{
    /// <summary>
    /// Everything the main window does: selecting a saves folder, loading leagues,
    /// tracking registration changes, saving, exporting and closing.
    /// </summary>
    public sealed partial class MainWindowViewModel(
        IDialogService dialogs,
        IFilePickerService filePicker,
        ISettingsStore settings,
        ISystemServices system) : ObservableObject
    {
        private string? _savesFolderPath;
        private IReadOnlyList<LeagueGridRow> _rowsInLoadOrder = [];
        private int _initialRegisteredCount;
        private HashSet<string> _initialRegisteredGuids = new(StringComparer.OrdinalIgnoreCase);
        private bool _steamCloudWarningShown;
        private bool _protonPrefixWarningShown;
        private bool _isHandlingAction;

        /// <summary>Raised when the user asks to quit. The window decides how to close.</summary>
        public event EventHandler? CloseRequested;

        public string Title { get; } = $"SMB4 League Import Tool {VersionInfo.Version}";

        [ObservableProperty]
        public partial string StatusText { get; private set; } = "Select your SMB4 saves folder to begin.";

        [ObservableProperty]
        public partial string SavesFolderText { get; private set; } = "No folder selected";

        [ObservableProperty]
        public partial IReadOnlyList<LeagueGridRow> Rows { get; private set; } = [];

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
        public partial LeagueGridRow? SelectedRow { get; set; }

        /// <summary>Null until the user sorts by the Registered column.</summary>
        [ObservableProperty]
        public partial bool? IsSortedAscending { get; private set; }

        /// <summary>True while a load or save is running on a worker thread.</summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SelectSavesFolderCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenSavesFolderCommand))]
        [NotifyCanExecuteChangedFor(nameof(LoadCommand))]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        [NotifyCanExecuteChangedFor(nameof(DiscardCommand))]
        [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
        [NotifyCanExecuteChangedFor(nameof(QuitCommand))]
        [NotifyPropertyChangedFor(nameof(IsIdle))]
        public partial bool IsBusy { get; private set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(LoadCommand))]
        public partial bool IsFolderReady { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        [NotifyCanExecuteChangedFor(nameof(DiscardCommand))]
        [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
        public partial bool IsDataLoaded { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        [NotifyCanExecuteChangedFor(nameof(DiscardCommand))]
        public partial bool HasUnsavedChanges { get; set; }

        public bool IsIdle => !IsBusy;

        private bool CanLoad => IsIdle && IsFolderReady;

        private bool CanSave => IsIdle && IsDataLoaded && HasUnsavedChanges;

        private bool CanExport => IsIdle && IsDataLoaded && SelectedRow?.Model.HasSaveFile == true;

        // -------------------- lifecycle --------------------

        /// <summary>Restores the last used folder. Call once the window is visible.</summary>
        public Task InitializeAsync() => RunExclusiveAsync(async () =>
        {
            string? last = settings.LoadLastSavesFolder();

            // Nothing saved, folder missing, or not a valid SMB4 saves folder.
            if (last is null || !Smb4SaveFolderValidator.IsValid(last))
                return;

            await ApplySelectedSavesFolderAsync(last, remember: false);
        });

        /// <summary>
        /// Asks about unsaved changes and cleans up. Returns false when the window must stay open.
        /// </summary>
        public async Task<bool> TryCloseAsync()
        {
            // A message or picker is open, but nothing can be lost. Do not hold up a system shutdown.
            if (_isHandlingAction && !IsBusy && !HasUnsavedChanges)
            {
                TempCleanupService.CleanupForSavesFolder(_savesFolderPath);
                return true;
            }

            bool canClose = false;

            await RunExclusiveAsync(async () =>
            {
                if (!await ConfirmDiscardUnsavedChangesAsync("close the tool"))
                    return;

                TempCleanupService.CleanupForSavesFolder(_savesFolderPath);
                canClose = true;
            });

            return canClose;
        }

        // -------------------- commands --------------------

        [RelayCommand(AllowConcurrentExecutions = true)]
        private Task HelpAsync() => RunExclusiveAsync(() => dialogs.ShowAsync(UserMessages.Help()));

        [RelayCommand(AllowConcurrentExecutions = true)]
        private Task AboutAsync() => RunExclusiveAsync(() => dialogs.ShowAsync(UserMessages.About()));

        [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(IsIdle))]
        private Task SelectSavesFolderAsync() => RunExclusiveAsync(async () =>
        {
            string? selectedPath = await filePicker.PickSavesFolderAsync();

            if (selectedPath is null)
                return;

            var validation = Smb4SaveFolderValidator.Validate(selectedPath);

            if (!validation.IsValid)
            {
                await dialogs.ShowAsync(UserMessages.InvalidSavesFolder(validation));
                StatusText = validation.StatusText;
                return;
            }

            if (!await ConfirmDiscardUnsavedChangesAsync("select a different saves folder"))
                return;

            await ApplySelectedSavesFolderAsync(selectedPath, remember: true);
        });

        [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(IsIdle))]
        private Task OpenSavesFolderAsync() => RunExclusiveAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(_savesFolderPath))
            {
                await dialogs.ShowAsync(UserMessages.NoFolderToOpen);
                return;
            }

            try
            {
                system.OpenExistingFolder(_savesFolderPath);
                AppLogger.Info($"Opened saves folder: {_savesFolderPath}");
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to open saves folder.", ex);
                await dialogs.ShowAsync(UserMessages.OpenSavesFolderFailed(ex));
            }
        });

        [RelayCommand(AllowConcurrentExecutions = true)]
        private Task OpenLogsAsync() => RunExclusiveAsync(async () =>
        {
            try
            {
                AppLogger.Info("Open Logs Folder requested.");
                system.CreateAndOpenFolder(AppLogger.LogFolderPath);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to open logs folder.", ex);
                await dialogs.ShowAsync(UserMessages.OpenLogsFolderFailed(ex));
            }
        });

        [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanLoad))]
        private Task LoadAsync() => RunExclusiveAsync(LoadCurrentFolderAsync);

        private async Task LoadCurrentFolderAsync()
        {
            if (_savesFolderPath is null)
            {
                AppLogger.Warning("Load requested but no saves folder is selected.");
                await dialogs.ShowAsync(UserMessages.NoFolderToLoad);
                return;
            }

            if (await BlockIfSmb4IsRunningAsync("load leagues and franchises"))
            {
                if (!IsDataLoaded)
                    StatusText = "Close SMB4, then click Retry loading.";
                return;
            }

            if (!await ConfirmDiscardUnsavedChangesAsync("reload leagues and franchises"))
                return;

            try
            {
                AppLogger.Info($"Load requested for saves folder: {_savesFolderPath}");
                await LoadLeaguesAndFranchisesAsync(_savesFolderPath);
                AppLogger.Info("Load completed successfully.");
            }
            catch (Exception ex)
            {
                AppLogger.Error("Load failed.", ex);
                ClearLoadedData();
                StatusText = "Loading failed.";
                await dialogs.ShowAsync(
                    IsSqliteInitError(ex) ? UserMessages.SqliteInitFailed : UserMessages.LoadFailed(ex));
            }
        }

        // Workflow for Save Changes:
        // 1. Build the new list of registered GUIDs, in load order even when the rows are sorted.
        // 2. Refuse if a registered non-default row has no backing league-*.sav file.
        // 3. Confirm with the user (before/after counts).
        // 4. Ask MasterLeagueRegistry to rewrite t_league_savedatas in master.sav.
        [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanSave))]
        private Task SaveAsync() => RunExclusiveAsync(async () =>
        {
            if (!await ValidateSaveRequestAsync())
                return;

            var changePlan = BuildCurrentRegistrationChangePlan();

            if (!changePlan.HasChanges)
            {
                StatusText = "No changes to save.";
                HasUnsavedChanges = false;
                await dialogs.ShowAsync(UserMessages.NoChanges);
                return;
            }

            if (changePlan.MissingCheckedSaves.Count > 0)
            {
                await dialogs.ShowAsync(UserMessages.MissingCheckedSaves(changePlan.MissingCheckedSaves));
                StatusText = "Save canceled. One or more checked saves are missing.";
                return;
            }

            if (!await dialogs.ConfirmAsync(
                    UserMessages.ConfirmSave(_initialRegisteredCount, changePlan.NewRegisteredCount, _savesFolderPath!, Rows.Where(r => r.Changed))))
                return;

            if (await BlockIfSmb4IsRunningAsync("save registration changes"))
                return;

            AppLogger.Info(
                $"Save confirmed. Registered before={_initialRegisteredCount}, after={changePlan.NewRegisteredCount}.");

            await SaveRegistrationChangesAsync(_savesFolderPath!, changePlan);
        });

        [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanExport))]
        private Task ExportAsync() => RunExclusiveAsync(async () =>
        {
            DismissNotice();
            if (await BlockIfSmb4IsRunningAsync("export a save file"))
                return;

            if (!IsDataLoaded || _savesFolderPath is null)
            {
                await dialogs.ShowAsync(UserMessages.NothingToExport);
                return;
            }

            if (SelectedRow is null)
            {
                await dialogs.ShowAsync(UserMessages.NoRowSelected);
                return;
            }

            var info = SelectedRow.Model.Info;
            string sourcePath;

            try
            {
                sourcePath = LeagueSaveExporter.GetSourcePath(_savesFolderPath, info);
            }
            catch (InvalidOperationException ex)
            {
                await dialogs.ShowAsync(UserMessages.ExportHasNoSaveFile(ex));
                return;
            }
            catch (FileNotFoundException ex)
            {
                await dialogs.ShowAsync(UserMessages.ExportSaveFileMissing(ex));
                return;
            }
            catch (Exception ex)
            {
                AppLogger.Error("Export source validation failed.", ex);
                await dialogs.ShowAsync(UserMessages.ExportPreparationFailed(ex));
                return;
            }

            string? destination = await filePicker.PickExportPathAsync(Path.GetFileName(sourcePath));

            // The game can start while the export dialog is open.
            if (destination is null || await BlockIfSmb4IsRunningAsync("export a save file"))
                return;

            try
            {
                LeagueSaveExporter.Export(_savesFolderPath, info, destination);
                Notice = $"Exported {info.Name} to {Path.GetFileName(destination)}.";
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Export failed for destination path: {destination}", ex);
                await dialogs.ShowAsync(UserMessages.ExportFailed(ex));
            }
        });

        [RelayCommand(CanExecute = nameof(IsIdle))]
        private void Quit()
        {
            // Let the user know something is happening before we close.
            StatusText = "Doing some cleanup...";
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Sorts by the current checkbox values: unchecked first, then checked first.
        /// Rows with equal values keep their order, and later edits do not move rows.
        /// </summary>
        [RelayCommand]
        private void SortByRegistered()
        {
            NameAscending = null;
            bool ascending = IsSortedAscending != true;
            var selected = SelectedRow;

            Rows = ascending
                ? [.. Rows.OrderBy(r => r.IsRegistered)]
                : [.. Rows.OrderByDescending(r => r.IsRegistered)];

            RefreshView(selected);
            IsSortedAscending = ascending;
        }

        // -------------------- loading and saving --------------------

        // Rebuilds the rows from disk:
        // - Decompresses master.sav and league-*.sav files
        // - Resolves each GUID to a name/type
        // - Marks default/custom/franchise + registered/unregistered
        // - Buckets rows into a stable, user-friendly display order
        private async Task LoadLeaguesAndFranchisesAsync(string savesFolderPath)
        {
            ClearLoadedData();
            StatusText = "Loading leagues and franchises…";
            AppLogger.Info($"Starting scan of saves folder: {savesFolderPath}");

            var validation = Smb4SaveFolderValidator.Validate(savesFolderPath);

            if (!validation.IsValid)
            {
                ClearLoadedData();
                await dialogs.ShowAsync(UserMessages.InvalidSavesFolder(validation));
                IsFolderReady = false;
                StatusText = validation.StatusText;
                return;
            }

            var loadResult = await RunWhileBusyAsync(() => ScanAndRepairAsync(savesFolderPath));

            if (!loadResult.HasLeagueSaveFiles || loadResult.DisplayBuild is null)
            {
                ClearLoadedData();
                StatusText = loadResult.StatusText;
                return;
            }

            ApplyLeagueDisplayBuild(loadResult.DisplayBuild);

            if (loadResult.RenamedSaves.Count > 0)
                await dialogs.ShowAsync(UserMessages.SavesRenamed(loadResult.RenamedSaves));

            if (loadResult.SkippedRenames.Count > 0)
                await dialogs.ShowAsync(UserMessages.RepairsSkipped(loadResult.SkippedRenames));

            if (loadResult.FailedRenames.Count > 0)
                await dialogs.ShowAsync(UserMessages.RepairsFailed(loadResult.FailedRenames));
        }

        private async Task<LeagueImportLoadResult> ScanAndRepairAsync(string savesFolderPath)
        {
            var preview = new List<LeagueFilenameMismatchInfo>();

            // The first scan only collects proposed renames. No files move before review.
            var scan = await Task.Run(() => LeagueImportLoader.Load(savesFolderPath, mismatch =>
            {
                preview.Add(mismatch);
                return false;
            }));

            if (preview.Count == 0)
                return scan;

            MarkConflictingRenames(preview);
            if (!await dialogs.ConfirmAsync(UserMessages.RepairFilenames(preview)))
                return scan;

            if (await BlockIfSmb4IsRunningAsync("repair filenames"))
                return scan;

            return await Task.Run(() => ApplyReviewedRenames(savesFolderPath, preview));
        }

        private static void MarkConflictingRenames(List<LeagueFilenameMismatchInfo> preview)
        {
            // Never rename onto another source or let two files claim the same name.
            var comparer = StringComparer.OrdinalIgnoreCase;
            var sourceNames = preview.Select(item => item.OldName).ToHashSet(comparer);

            foreach (var destination in preview.GroupBy(item => item.CorrectName, comparer))
            {
                if (!sourceNames.Contains(destination.Key) && destination.Count() == 1)
                    continue;

                foreach (var item in destination)
                    item.Conflict = true;
            }
        }

        private static LeagueImportLoadResult ApplyReviewedRenames(
            string savesFolderPath,
            List<LeagueFilenameMismatchInfo> preview)
        {
            var approved = preview.Where(item => !item.Conflict).ToDictionary(item => item.OldName);

            bool MatchesReview(LeagueFilenameMismatchInfo current)
            {
                if (!approved.TryGetValue(current.OldName, out var reviewed))
                    return false;

                // A destination may have appeared or disappeared while the dialog was open.
                bool sameBackupRequirement = (reviewed.BackupName is null) == (current.BackupName is null);
                if (reviewed.CorrectName != current.CorrectName ||
                    reviewed.LeagueName != current.LeagueName ||
                    !sameBackupRequirement)
                    return false;

                current.BackupName = reviewed.BackupName;
                return true;
            }

            var result = LeagueImportLoader.Load(savesFolderPath, MatchesReview);
            if (result.RenamedSaves.Count == 0)
                return result;

            // A rename may have replaced a file already scanned. Rebuild rows from disk.
            var refreshed = LeagueImportLoader.Load(savesFolderPath, _ => false);
            refreshed.RenamedSaves.AddRange(result.RenamedSaves);
            refreshed.FailedRenames.AddRange(result.FailedRenames);
            return refreshed;
        }

        private void ApplyLeagueDisplayBuild(LeagueDisplayBuildResult displayBuild)
        {
            _initialRegisteredCount = displayBuild.InitialRegisteredCount;
            _initialRegisteredGuids = new HashSet<string>(
                displayBuild.InitialRegisteredGuids,
                StringComparer.OrdinalIgnoreCase);

            SetRows(displayBuild.RowsInDisplayOrder);

            int available = Rows.Count(row => !row.Missing && !row.Unreadable);
            int unreadable = Rows.Count(row => row.Unreadable);
            StatusText = $"Loaded {available} of {Rows.Count} saves.";
            if (unreadable > 0)
                StatusText += $" {unreadable} unreadable.";

            AppLogger.Info(
                $"Load summary: defaults={displayBuild.DefaultCount}, customs={displayBuild.CustomCount}, franchises={displayBuild.FranchiseCount}, registered={_initialRegisteredCount}.");

            IsDataLoaded = true;
            HasUnsavedChanges = false;
        }

        private void ClearLoadedData()
        {
            SetRows([]);
            _initialRegisteredCount = 0;
            _initialRegisteredGuids = new(StringComparer.OrdinalIgnoreCase);
            IsDataLoaded = false;
            HasUnsavedChanges = false;
        }

        private void SetRows(IEnumerable<LeagueRowViewModel> models)
        {
            DismissNotice();
            ShowMissingOnly = false;
            _beforeMissing = null;
            IsSortedAscending = NameAscending = null;
            _rowsInLoadOrder = [.. models.Select(m => new LeagueGridRow(m, RefreshUnsavedChangesState))];
            Rows = _rowsInLoadOrder;
            Search = string.Empty;
            Filter = AllSavesTab;
            RefreshView();

            // Export works on the selected row, so there is always one after a load.
            SelectedRow = Rows.Count > 0 ? Rows[0] : null;
        }

        private async Task<bool> ValidateSaveRequestAsync()
        {
            if (!IsDataLoaded)
            {
                await dialogs.ShowAsync(UserMessages.NothingToSave);
                return false;
            }

            if (string.IsNullOrWhiteSpace(_savesFolderPath))
            {
                await dialogs.ShowAsync(UserMessages.NoFolderToSave);
                return false;
            }

            if (await BlockIfSmb4IsRunningAsync("save registration changes"))
                return false;

            // Catch a missing master.sav before asking the user to confirm
            // a save operation that cannot succeed.
            if (!File.Exists(Smb4SaveFolderValidator.GetMasterSavPath(_savesFolderPath)))
            {
                await dialogs.ShowAsync(UserMessages.MasterSaveMissing);
                return false;
            }

            return true;
        }

        private async Task SaveRegistrationChangesAsync(
            string savesFolderPath,
            LeagueRegistrationChangePlan changePlan)
        {
            try
            {
                await RunWhileBusyAsync(() => Task.Run(() =>
                {
                    MasterLeagueRegistry.RewriteRegisteredGuids(savesFolderPath, changePlan.NewRegisteredGuids);
                    return true;
                }));

                AppLogger.Info("Save operation completed successfully.");

                _initialRegisteredCount = changePlan.NewRegisteredCount;
                _initialRegisteredGuids = new HashSet<string>(
                    changePlan.NewRegisteredGuids,
                    StringComparer.OrdinalIgnoreCase);

                foreach (var row in Rows)
                    row.Saved = row.IsRegistered;

                // A missing entry that was unregistered no longer exists in either source.
                if (Rows.Any(row => row.Missing && !row.Saved))
                {
                    _rowsInLoadOrder = _rowsInLoadOrder.Where(row => !row.Missing || row.Saved).ToArray();
                    Rows = Rows.Where(row => !row.Missing || row.Saved).ToArray();
                    if (ShowMissingOnly && !Rows.Any(row => row.Missing))
                        ToggleMissing();
                }

                RefreshView(SelectedRow);
                StatusText = "Saved changes successfully. A timestamped backup of master.sav was created.";
                HasUnsavedChanges = false;
            }
            catch (Exception ex)
            {
                AppLogger.Error("Save failed while updating master.sav.", ex);
                await dialogs.ShowAsync(
                    IsSqliteInitError(ex) ? UserMessages.SqliteInitFailed : UserMessages.SaveFailed(ex));
            }
        }

        // -------------------- helpers --------------------

        private async Task ApplySelectedSavesFolderAsync(string savesFolderPath, bool remember)
        {
            _savesFolderPath = savesFolderPath;
            ClearLoadedData();

            AppLogger.Info($"Using saves folder: {_savesFolderPath}");

            if (!_steamCloudWarningShown && SteamCloudDetector.IsDetected(savesFolderPath))
            {
                _steamCloudWarningShown = true;
                await dialogs.ShowAsync(UserMessages.SteamCloudDetected);
            }

            if (!_protonPrefixWarningShown && system.IsRunningInWrongProtonPrefix())
            {
                _protonPrefixWarningShown = true;
                await dialogs.ShowAsync(UserMessages.WrongProtonPrefix);
            }

            SavesFolderText = savesFolderPath;
            if (remember)
                settings.SaveLastSavesFolder(savesFolderPath);

            IsFolderReady = true;
            await LoadCurrentFolderAsync();
        }

        private async Task<bool> BlockIfSmb4IsRunningAsync(string attemptedAction)
        {
            var process = system.FindRunningGame();

            if (process is null)
                return false;

            AppLogger.Warning(
                $"Blocked '{attemptedAction}' because Super Mega Baseball 4 appears to be running. " +
                $"Detected {process.DisplayText}.");

            await dialogs.ShowAsync(UserMessages.GameIsRunning(process, attemptedAction));
            return true;
        }

        private async Task<bool> ConfirmDiscardUnsavedChangesAsync(string actionDescription)
        {
            RefreshUnsavedChangesState();

            if (!HasUnsavedChanges)
                return true;

            if (!await dialogs.ConfirmAsync(UserMessages.DiscardChanges(actionDescription)))
                return false;

            AppLogger.Warning($"User discarded unsaved changes to {actionDescription}.");
            return true;
        }

        private void RefreshUnsavedChangesState()
        {
            if (_restoringRegistrations)
                return;
            HasUnsavedChanges = IsDataLoaded && BuildCurrentRegistrationChangePlan().HasChanges;
            RefreshView(SelectedRow);
            StatusText = HasUnsavedChanges ? "Pending changes…" : "No pending changes.";
        }

        private LeagueRegistrationChangePlan BuildCurrentRegistrationChangePlan() =>
            LeagueRegistrationChangePlanner.BuildPlan(
                _rowsInLoadOrder.Select(r => (r.Model, r.IsRegistered)),
                _initialRegisteredGuids);

        private static bool IsSqliteInitError(Exception ex) =>
            ex is TypeInitializationException tie &&
            tie.TypeName?.Contains("Microsoft.Data.Sqlite.SqliteConnection") == true;

        private async Task<T> RunWhileBusyAsync<T>(Func<Task<T>> work)
        {
            IsBusy = true;

            try
            {
                return await work();
            }
            finally
            {
                IsBusy = false;
            }
        }

        // Dialogs are awaited, so a second click could otherwise start a second action
        // before the first one has opened its dialog or finished its work.
        private async Task RunExclusiveAsync(Func<Task> action)
        {
            if (_isHandlingAction)
                return;

            _isHandlingAction = true;

            try
            {
                await action();
            }
            finally
            {
                _isHandlingAction = false;
            }
        }
    }
}
