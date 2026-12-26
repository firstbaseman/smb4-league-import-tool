using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Models;
using SMB4LeagueImportTool.Services;
using System.Text;

namespace SMB4LeagueImportTool.ViewModels
{
    /// <summary>Every dialog text the main window can show.</summary>
    public static class UserMessages
    {
        public static readonly DialogMessage NoFolderToOpen = Info(
            "Please select a valid SMB4 saves folder first.",
            "No Saves Folder");

        public static readonly DialogMessage NoFolderToLoad = Warning(
            "Please select a valid SMB4 saves folder first.",
            "No Saves Folder");

        public static readonly DialogMessage NothingToSave = Info(
            "Please load your leagues and franchises before saving changes.",
            "Nothing to Save");

        public static readonly DialogMessage NoFolderToSave = Info(
            "Please select your SMB4 saves folder first.",
            "No Saves Folder Selected");

        public static readonly DialogMessage MasterSaveMissing = Error(
            "master.sav could not be found. Please reload a valid SMB4 saves folder before saving.",
            "Missing master.sav");

        public static readonly DialogMessage NoChanges = Info(
            "There are no changes to save.",
            "No Changes");

        public static readonly DialogMessage NothingToExport = Info(
            "Please load your leagues and franchises before exporting a save.",
            "Nothing to Export");

        public static readonly DialogMessage NoRowSelected = Info(
            "Please select a league or franchise row to export.",
            "No Row Selected");

        public static readonly DialogMessage SteamCloudDetected = Warning(
            "Steam Cloud appears to be enabled for Super Mega Baseball 4.\n\n" +
            "If Steam Cloud syncs after you edit/register saves, your changes may be overwritten by the cloud saves.\n\n" +
            "Recommended:\n" +
            "• Disable Steam Cloud for SMB4 while using this tool, or\n" +
            "• Back up your saves first.",
            "Steam Cloud Detected");

        public static readonly DialogMessage WrongProtonPrefix = Warning(
            "This tool appears to be running through Wine/Proton, but it does not look like it is running inside the Super Mega Baseball 4 Steam prefix.\n\n" +
            $"Expected Steam App ID: {Smb4SaveConstants.SteamAppId}\n\n" +
            "If you are using Protontricks, choose:\n\n" +
            $"{Smb4SaveConstants.SteamAppName} ({Smb4SaveConstants.SteamAppId})\n\n" +
            "The tool may still work if you manually select the correct saves folder, but using the SMB4 prefix is recommended.",
            "Wine/Proton Prefix Warning");

        public static readonly DialogMessage SqliteInitFailed = Error(
            "The SQLite engine the tool uses failed to initialize.\n\n" +
            "Extract the archive and try again. If the problem continues, open the logs and include the error in your bug report.",
            "SQLite Initialization Error");

        public static DialogMessage Help() => Info(
            "Close SMB4 and back up your saves. Copy your league file beside master.sav. Choose that folder or click Reload. Check the league, then review and save your changes. Unchecking a league keeps the file.\n\n" +
            "Registered and Unregistered show what's on disk. Pending changes shows every edit, even during a search.\n\nSelect a row and open File actions in Save details to export a copy. This leaves registration unchanged.\n\n" +
            "Ctrl+F   Search by name, type, GUID or filename\n" +
            "Space   Toggle the selected registration\n" +
            "Ctrl+S   Review changes\n" +
            "F5        Reload saves\n\n" +
            "Find your saves in the folder containing master.sav.\n" +
            (OperatingSystem.IsWindows()
                ? @"%LOCALAPPDATA%\Metalhead\Super Mega Baseball 4\<SteamID64>"
                : "Steam library → steamapps/compatdata/1487210/pfx/drive_c/users/steamuser/AppData/Local/Metalhead/Super Mega Baseball 4/<SteamID64>"),
            "Help");

        public static DialogMessage About() => Info(
            $"{VersionInfo.FullVersion}\n\n" +
            "Register custom leagues and franchises in Super Mega Baseball 4.\n\n" +
            "Developed by Ari: https://github.com/firstbaseman/\n\n" +
            "Ko-fi Support: https://ko-fi.com/firstbaseman/\n\n" +
            $"Log file:\n{AppLogger.LogFilePath}\n",
            "About SMB4 League Import Tool");

        public static DialogMessage UnexpectedError(Exception ex) => Error(
            "An unexpected error occurred.\n\n" +
            "The error was written to the log file. Please check the logs folder for details.\n\n" +
            ex.Message,
            "Unexpected Error");

        public static DialogMessage InvalidSavesFolder(SaveFolderValidationResult validation) =>
            Error(validation.Message, "Invalid Saves Folder");

        public static DialogMessage OpenSavesFolderFailed(Exception ex) => Error(
            "The saves folder could not be opened.\n\n" + ex.Message,
            "Open Saves Folder Error");

        public static DialogMessage OpenLogsFolderFailed(Exception ex) => Error(
            "The logs folder could not be opened.\n\n" + ex.Message,
            "Open Logs Folder Error");

        public static DialogMessage LoadFailed(Exception ex) => Error(
            $"An error occurred while loading your leagues and franchises:\n\n{ex.Message}",
            "Error Loading Data");

        public static DialogMessage SaveFailed(Exception ex) => Error(
            "An error occurred while saving changes to master.sav:\n\n" + ex.Message,
            "Save Error");

        public static DialogMessage ExportHasNoSaveFile(InvalidOperationException ex) => Info(
            ex.Message + "\n\nIt may be a missing or invalid registration.",
            "No Save File");

        public static DialogMessage ExportSaveFileMissing(FileNotFoundException ex) => Error(
            "The underlying save file could not be found on disk:\n\n" + ex.FileName,
            "Save File Missing");

        public static DialogMessage ExportPreparationFailed(Exception ex) => Error(
            "The selected save could not be prepared for export:\n\n" + ex.Message,
            "Export Error");

        public static DialogMessage ExportFailed(Exception ex) => Error(
            "An error occurred while exporting the save file:\n\n" + ex.Message,
            "Export Error");

        public static DialogMessage DiscardChanges(string? actionDescription = null) => Warning(
            (actionDescription is null
                ? "Discard all pending changes, including edits hidden by filters?\n\n"
                : $"You'll lose your pending changes if you {actionDescription}.\n\n") +
            "Your saved registrations and league files will stay as they are.",
            "Discard Unsaved Changes?") with
            {
                DefaultNo = true,
                AcceptLabel = "Discard changes",
                CancelLabel = "Keep editing"
            };

        public static DialogMessage ConfirmSave(int registeredBefore, int registeredAfter,
            string folder, IEnumerable<LeagueGridRow> changes)
        {
            var rows = changes.OrderByDescending(row => row.IsRegistered).ToArray();
            var actions = rows.Select(row => $"{row.Status}: {row.Name}  ·  {row.ShortId}");
            var identifiers = rows.Select(row => $"{row.Status}: {row.Name}\n{row.DisplayGuid}");

            return Warning(
                string.Join("\n", actions) +
                $"\n\nRegistered saves: {registeredBefore} → {registeredAfter}\n\n" +
                "LIT will back up master.sav before updating it. Unregistering a save leaves its file in place.",
                "Confirm Save Changes") with
            {
                AcceptLabel = "Save changes",
                CancelLabel = "Cancel",
                Details = Path.Combine(folder, "master.sav") + "\n\n" + string.Join("\n", identifiers)
            };
        }

        public static DialogMessage GameIsRunning(
            Smb4GameProcessInfo process,
            string attemptedAction) => Warning(
            "Super Mega Baseball 4 appears to be running.\n\n" +
            "Close the game before using this tool. SMB4 loads .sav files into memory on startup, " +
            "so editing save files while the game is open can cause your changes to be ignored or overwritten later.\n\n" +
            $"Detected process: {process.DisplayText}\n\n" +
            $"Close SMB4, then try to {attemptedAction} again.",
            "Super Mega Baseball 4 Is Running");

        public static DialogMessage RepairFilenames(IEnumerable<LeagueFilenameMismatchInfo> items) => Warning(
            "These filenames differ from their internal IDs. Repairs happen immediately, separately from registration changes.\n\n" +
            string.Join("\n\n", items.Select(m => $"{m.LeagueName}\n{m.OldName} → {m.CorrectName}" +
                (m.Conflict ? "\nSkipped: overlapping filenames. Resolve manually and reload."
                : m.BackupName != null ? $"\nExisting file will be backed up to {m.BackupName}" : ""))) +
            "\n\nRepair the eligible files now?",
            "Repair League Save Filenames?") with { DefaultNo = true, AcceptLabel = "Repair filenames", CancelLabel = "Skip repair" };

        public static DialogMessage MissingCheckedSaves(IEnumerable<LeagueRowInfo> missing) => Warning(
            Lines(
                [
                    "One or more checked entries do not have a matching league-*.sav file.",
                    "",
                    "Choose Show missing to find them. Restore the files and reload, or uncheck the entries to unregister them. Reloading discards pending changes.",
                    "",
                    "Missing checked saves:",
                    ""
                ],
                missing
                    .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(i => $"• {i.Name} ({i.DisplayGuid})")),
            "Missing Save Files");

        public static DialogMessage SavesRenamed(
            IEnumerable<(string OldName, string NewName, string LeagueName)> renamed) => Info(
            Lines(
                [
                    "One or more league save files had filenames that didn't match",
                    "their internal IDs. The tool normalized them so the game and",
                    "other tools can recognize them reliably.",
                    "",
                    "Renamed saves:",
                    ""
                ],
                renamed
                    .OrderBy(r => r.LeagueName, StringComparer.OrdinalIgnoreCase)
                    .Select(r => $"{r.OldName} → {r.NewName}   ({r.LeagueName})")),
            "League Save Filenames Normalized");

        public static DialogMessage RepairsSkipped(
            IEnumerable<(string OldName, string CorrectName, string LeagueName)> skipped) => Info(
            Lines(
                [
                    "One or more league save files had filenames that did not match their internal IDs.",
                    "You chose not to repair them during this load.",
                    "",
                    "Skipped repairs:",
                    ""
                ],
                skipped
                    .OrderBy(r => r.LeagueName, StringComparer.OrdinalIgnoreCase)
                    .Select(r => $"{r.OldName} → {r.CorrectName}   ({r.LeagueName})")),
            "League Save Filename Repair Skipped");

        public static DialogMessage RepairsFailed(
            IEnumerable<(string FileName, string Reason)> failed) => Warning(
            Lines(
                [
                    "One or more league save files could not be renamed to match their internal IDs.",
                    "These files were loaded as-is and may not register correctly.",
                    "",
                    "Failed renames:",
                    ""
                ],
                failed
                    .OrderBy(r => r.FileName, StringComparer.OrdinalIgnoreCase)
                    .Select(r => $"{r.FileName}: {r.Reason}")),
            "League Save Rename Failed");

        private static string Lines(IEnumerable<string> intro, IEnumerable<string> entries)
        {
            var sb = new StringBuilder();

            foreach (string line in intro.Concat(entries))
                sb.AppendLine(line);

            return sb.ToString();
        }

        private static DialogMessage Info(string text, string title) =>
            new(text, title, DialogIcon.Information);

        private static DialogMessage Warning(string text, string title) =>
            new(text, title, DialogIcon.Warning);

        private static DialogMessage Error(string text, string title) =>
            new(text, title, DialogIcon.Error);
    }
}
