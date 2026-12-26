using Microsoft.Data.Sqlite;

namespace SMB4LeagueImportTool.Core
{
    // Reads and writes the league/franchise registration list stored in master.sav.
    public static class MasterLeagueRegistry
    {
        public static List<string> ReadRegisteredGuids(string savesFolderPath)
        {
            if (string.IsNullOrWhiteSpace(savesFolderPath))
                throw new ArgumentException("Saves folder path cannot be empty.", nameof(savesFolderPath));

            string masterSavPath = Smb4SaveFolderValidator.GetMasterSavPath(savesFolderPath);

            if (!File.Exists(masterSavPath))
                throw new FileNotFoundException("master.sav was not found.", masterSavPath);

            var registeredGuids = new List<string>();

            using var savManager = new SavManager();
            string masterSqlitePath = savManager.DecompressSavToTemp(masterSavPath);

            using var conn = SqliteConnectionFactory.CreateReadOnly(masterSqlitePath);

            conn.Open();

            using var cmd = new SqliteCommand(
                Smb4SqlQueries.ReadRegisteredLeagueGuids,
                conn);

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                string rawHex = reader.IsDBNull(0)
                    ? string.Empty
                    : LeagueGuidHelper.NormalizeRawGuidHex(reader.GetString(0));

                int isMissing = reader.IsDBNull(1)
                    ? 0
                    : reader.GetInt32(1);

                if (!LeagueGuidHelper.IsValidRawGuidHex(rawHex))
                    continue;

                // SMB4 treats missing entries as invalid; do not treat them as registered.
                if (isMissing != 0)
                    continue;

                registeredGuids.Add(rawHex);
            }

            AppLogger.Info($"Read {registeredGuids.Count} registered GUID(s) from master.sav.");

            return registeredGuids;
        }

        public static void RewriteRegisteredGuids(
            string savesFolderPath,
            IEnumerable<string> rawGuidHexValues)
        {
            if (string.IsNullOrWhiteSpace(savesFolderPath))
                throw new ArgumentException("Saves folder path cannot be empty.", nameof(savesFolderPath));

            ArgumentNullException.ThrowIfNull(rawGuidHexValues);

            string masterSavPath = Smb4SaveFolderValidator.GetMasterSavPath(savesFolderPath);

            if (!File.Exists(masterSavPath))
                throw new FileNotFoundException("master.sav was not found.", masterSavPath);

            var normalizedGuids = rawGuidHexValues
                .Select(LeagueGuidHelper.NormalizeRawGuidHex)
                .Where(LeagueGuidHelper.IsValidRawGuidHex)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            using var savManager = new SavManager();
            string tempSqlitePath = savManager.DecompressSavToTemp(masterSavPath);

            // Close SQLite before compressing the edited database into the replacement save.
            ReplaceRegistrations(tempSqlitePath, normalizedGuids);
            savManager.RepackTempSqliteToSav(tempSqlitePath, masterSavPath);

            AppLogger.Info(
                $"Rewrote master.sav registration list with {normalizedGuids.Count} GUID(s).");
        }

        private static void ReplaceRegistrations(string sqlitePath, IEnumerable<string> guids)
        {
            using var connection = SqliteConnectionFactory.CreateReadWrite(sqlitePath);
            connection.Open();

            using var transaction = connection.BeginTransaction();
            using var delete = connection.CreateCommand();
            delete.Transaction = transaction;
            delete.CommandText = Smb4SqlQueries.DeleteRegisteredLeagueGuids;
            delete.ExecuteNonQuery();

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = Smb4SqlQueries.InsertRegisteredLeagueGuid;
            var guidParameter = insert.Parameters.Add("@guid", SqliteType.Blob);

            foreach (string guid in guids)
            {
                guidParameter.Value = LeagueGuidHelper.HexToBytes(guid);
                insert.ExecuteNonQuery();
            }

            transaction.Commit();
        }
    }
}