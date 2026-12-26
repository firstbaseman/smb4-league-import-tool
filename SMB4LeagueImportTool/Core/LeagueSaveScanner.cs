using Microsoft.Data.Sqlite;
using SMB4LeagueImportTool.Models;

namespace SMB4LeagueImportTool.Core
{
    /// <summary>
    /// Scans league-*.sav files, reads their metadata, classifies them,
    /// and optionally repairs filename/internal GUID mismatches.
    /// </summary>
    public static class LeagueSaveScanner
    {
        public static LeagueSaveScanResult ScanLeagueSaveFiles(
            string savesFolderPath,
            IReadOnlyList<string> leagueSaveFiles,
            Func<LeagueFilenameMismatchInfo, bool> shouldRepairFilenameMismatch)
        {
            if (string.IsNullOrWhiteSpace(savesFolderPath))
                throw new ArgumentException("Saves folder path cannot be empty.", nameof(savesFolderPath));

            ArgumentNullException.ThrowIfNull(leagueSaveFiles);
            ArgumentNullException.ThrowIfNull(shouldRepairFilenameMismatch);

            var result = new LeagueSaveScanResult();

            using var savManager = new SavManager();

            foreach (var originalLeagueSavPath in leagueSaveFiles)
            {
                string leagueSavPath = originalLeagueSavPath;
                string fileName = Path.GetFileName(leagueSavPath);
                string rawGuid;
                string displayName;
                bool isFranchise;
                LeagueStructure? structure;

                try
                {
                    string tempSqlitePath = savManager.DecompressSavToTemp(leagueSavPath);

                    (rawGuid, string? name, isFranchise, structure) = ReadLeague(tempSqlitePath);
                    if (!LeagueGuidHelper.IsValidRawGuidHex(rawGuid))
                        throw new InvalidDataException("Missing or invalid league ID.");
                    displayName = name ?? Path.GetFileNameWithoutExtension(fileName);
                }
                // A TypeInitializationException means SQLite itself is broken, not this file.
                catch (Exception ex) when (ex is not TypeInitializationException)
                {
                    AppLogger.Error($"Failed to open league save: {fileName}", ex);

                    var brokenInfo = new LeagueRowInfo
                    {
                        RawGuidHex = string.Empty,
                        DisplayGuid = "N/A",
                        Name = Path.GetFileNameWithoutExtension(fileName) + " (failed to open)",
                        Kind = LeagueKind.Unknown,
                        SaveFileName = fileName
                    };

                    result.LeagueInfos[fileName] = brokenInfo;
                    continue;
                }

                TryRepairFilenameMismatch(
                    result,
                    originalLeagueSavPath,
                    ref leagueSavPath,
                    ref fileName,
                    rawGuid,
                    displayName,
                    shouldRepairFilenameMismatch);

                LeagueKind kind;

                if (!string.IsNullOrEmpty(rawGuid) &&
                    LeagueGuidHelper.IsDefaultLeagueGuidRaw(rawGuid))
                {
                    kind = LeagueKind.Default;
                }
                else
                {
                    kind = isFranchise ? LeagueKind.Franchise : LeagueKind.Custom;
                }

                var info = new LeagueRowInfo
                {
                    RawGuidHex = rawGuid,
                    DisplayGuid = LeagueGuidHelper.ToDisplayGuid(rawGuid),
                    Name = displayName,
                    Kind = kind,
                    Structure = structure,
                    SaveFileName = fileName
                };

                // When repair is declined, export the matching file rather than a
                // renamed copy of the same league encountered later in the scan.
                if (!result.LeagueInfos.ContainsKey(rawGuid) ||
                    fileName.Equals(LeagueSaveFileNameHelper.GetExpectedFileName(rawGuid), StringComparison.OrdinalIgnoreCase))
                    result.LeagueInfos[rawGuid] = info;
            }

            AppLogger.Info($"Scanned {leagueSaveFiles.Count} league save file(s).");

            return result;
        }

        private static (string RawGuid, string? Name, bool IsFranchise, LeagueStructure? Structure) ReadLeague(string sqlitePath)
        {
            string rawGuid = string.Empty;
            string? name = null;

            using var conn = SqliteConnectionFactory.CreateReadOnly(sqlitePath);
            conn.Open();

            using (var cmd = new SqliteCommand(Smb4SqlQueries.ReadLeagueGuidAndName, conn))
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                        rawGuid = LeagueGuidHelper.NormalizeRawGuidHex(reader.GetString(0));

                    if (!reader.IsDBNull(1))
                        name = reader.GetString(1);
                }
            }

            LeagueStructure? structure = ReadStructure(conn, rawGuid);
            try
            {
                using var franchiseCmd = new SqliteCommand(Smb4SqlQueries.DetectFranchiseSave, conn);
                using var franchiseReader = franchiseCmd.ExecuteReader();

                return (rawGuid, name, franchiseReader.Read(), structure);
            }
            catch (SqliteException)
            {
                // Table may not exist in pure league saves; that's fine.
                return (rawGuid, name, false, structure);
            }
        }

        private static LeagueStructure? ReadStructure(SqliteConnection connection, string rawGuid)
        {
            if (!LeagueGuidHelper.IsValidRawGuidHex(rawGuid))
                return null;

            try
            {
                using var query = new SqliteCommand(Smb4SqlQueries.ReadLeagueStructure, connection);
                query.Parameters.Add("@leagueGuid", SqliteType.Blob).Value = LeagueGuidHelper.HexToBytes(rawGuid);
                using var reader = query.ExecuteReader();
                return reader.Read()
                    ? new LeagueStructure(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2))
                    : null;
            }
            catch (SqliteException)
            {
                // Some saves lack the optional membership tables. Registration still works.
                return null;
            }
        }

        private static void TryRepairFilenameMismatch(
            LeagueSaveScanResult result,
            string originalLeagueSavPath,
            ref string leagueSavPath,
            ref string fileName,
            string rawGuid,
            string displayName,
            Func<LeagueFilenameMismatchInfo, bool> shouldRepairFilenameMismatch)
        {
            try
            {
                if (string.IsNullOrEmpty(rawGuid))
                    return;

                if (!LeagueGuidHelper.IsValidRawGuidHex(rawGuid))
                    return;

                string newFileName = LeagueSaveFileNameHelper.GetExpectedFileName(rawGuid);

                bool hasFilenameMismatch =
                    !string.Equals(fileName, newFileName, StringComparison.OrdinalIgnoreCase);

                if (!hasFilenameMismatch)
                    return;

                string folderPath = Path.GetDirectoryName(leagueSavPath)!;
                string newPath = Path.Combine(folderPath, newFileName);

                var mismatch = new LeagueFilenameMismatchInfo
                {
                    OldName = Path.GetFileName(originalLeagueSavPath),
                    CorrectName = newFileName,
                    LeagueName = displayName
                };

                string existingPath = SaveFolderFiles.GetPath(folderPath, newFileName);
                if (File.Exists(existingPath))
                    mismatch.BackupName = $"{newFileName}.{DateTime.Now:yyyyMMdd-HHmmss-fff}.bak";

                bool shouldRepair = shouldRepairFilenameMismatch(mismatch);

                if (shouldRepair)
                {
                    string? backup = null;
                    if (mismatch.BackupName != null)
                    {
                        backup = Path.Combine(folderPath, mismatch.BackupName);
                        File.Move(existingPath, backup);
                    }
                    try
                    {
                        File.Move(leagueSavPath, newPath);
                    }
                    catch
                    {
                        if (backup != null && !File.Exists(existingPath))
                            File.Move(backup, existingPath);
                        throw;
                    }

                    leagueSavPath = newPath;
                    fileName = Path.GetFileName(newPath);

                    result.RenamedSaves.Add((
                        Path.GetFileName(originalLeagueSavPath),
                        fileName,
                        displayName));

                    AppLogger.Info(
                        $"Renamed league save '{Path.GetFileName(originalLeagueSavPath)}' to '{fileName}' for '{displayName}'.");
                }
                else
                {
                    result.SkippedRenames.Add((
                        Path.GetFileName(originalLeagueSavPath),
                        newFileName,
                        displayName));

                    AppLogger.Warning(
                        $"Skipped filename repair for '{Path.GetFileName(originalLeagueSavPath)}'. Correct filename would be '{newFileName}' for '{displayName}'.");
                }
            }
            catch (Exception ex)
            {
                result.FailedRenames.Add((Path.GetFileName(originalLeagueSavPath), ex.Message));

                AppLogger.Error(
                    $"Failed to repair filename for '{Path.GetFileName(originalLeagueSavPath)}'.",
                    ex);
            }
        }
    }
}
