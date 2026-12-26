using Microsoft.Data.Sqlite;
using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool.Tests
{
    /// <summary>
    /// Builds a throwaway SMB4 saves folder with real zlib-compressed SQLite saves.
    /// </summary>
    internal sealed class SaveFolder : IDisposable
    {
        public const string Default1 = "99F30082775B4547ADD88C7D2C94FCE5";
        public const string Default2 = "1EE40D82453A474082E50827731C22E0";
        public const string Default3 = "7CBC32B9BD7F48D7AE0144C6595CD5A6";
        public const string CustomA = "AAAAAAAAAAAA4AAAAAAAAAAAAAAAAAA1";
        public const string CustomB = "BBBBBBBBBBBB4BBBBBBBBBBBBBBBBBB2";
        public const string FranchiseC = "CCCCCCCCCCCC4CCCCCCCCCCCCCCCCCC3";
        public const string FranchiseD = "DDDDDDDDDDDD4DDDDDDDDDDDDDDDDDD4";
        public const string MissingE = "EEEEEEEEEEEE4EEEEEEEEEEEEEEEEEE5";

        public string Root { get; } =
            Directory.CreateTempSubdirectory("smb4lit-tests-").FullName;

        public string MasterPath => Path.Combine(Root, "master.sav");

        public string PathOf(string fileName) => Path.Combine(Root, fileName);

        public static string FileNameFor(string rawGuid) =>
            LeagueSaveFileNameHelper.GetExpectedFileName(rawGuid);

        /// <summary>
        /// Three defaults, one registered custom and franchise, one unregistered of each.
        /// </summary>
        public static SaveFolder CreateTypical()
        {
            var folder = new SaveFolder();

            folder.AddLeague(Default1, "Super Mega League");
            folder.AddLeague(Default2, "Creator's League");
            folder.AddLeague(Default3, "Legends League");
            folder.AddLeague(CustomA, "Alpha League");
            folder.AddLeague(CustomB, "Beta League", includeStructure: true);
            folder.AddLeague(FranchiseC, "Gamma Franchise", franchise: true);
            folder.AddLeague(FranchiseD, "Delta Franchise", franchise: true);
            folder.WriteMaster(Default1, Default2, Default3, CustomA, FranchiseC);

            return folder;
        }

        public string AddLeague(
            string rawGuid,
            string name,
            bool franchise = false,
            string? fileName = null,
            bool includeStructure = false)
        {
            string path = PathOf(fileName ?? FileNameFor(rawGuid));

            WriteSave(path, conn =>
            {
                Execute(conn, "CREATE TABLE t_Leagues (GUID BLOB, name TEXT)");
                Execute(
                    conn,
                    "INSERT INTO t_Leagues VALUES (@guid, @name)",
                    ("@guid", Convert.FromHexString(rawGuid)),
                    ("@name", name));

                if (includeStructure)
                {
                    Execute(conn, """
                        CREATE TABLE t_conferences (GUID INTEGER, leagueGUID BLOB);
                        CREATE TABLE t_divisions (GUID INTEGER, conferenceGUID INTEGER);
                        CREATE TABLE t_division_teams (divisionGUID INTEGER, teamGUID INTEGER);
                        INSERT INTO t_conferences VALUES (1, @guid), (2, @guid), (3, randomblob(16));
                        INSERT INTO t_divisions VALUES (1,1), (2,1), (3,2), (4,2), (5,3);
                        WITH RECURSIVE teams(id) AS (VALUES(1) UNION ALL SELECT id+1 FROM teams WHERE id < 20)
                        INSERT INTO t_division_teams SELECT 1 + (id-1)/5, id FROM teams;
                        INSERT INTO t_division_teams VALUES (1,1), (5,21);
                        """, ("@guid", Convert.FromHexString(rawGuid)));
                }

                if (franchise)
                {
                    Execute(conn, "CREATE TABLE t_franchise (id INTEGER)");
                    Execute(conn, "INSERT INTO t_franchise VALUES (1)");
                }
            });

            return path;
        }

        public void WriteMaster(params string[] rawGuids) =>
            WriteMaster(rawGuids.Select(g => (g, 0)).ToArray());

        public void WriteMaster(params (string RawGuid, int IsMissing)[] rows)
        {
            WriteSave(MasterPath, conn =>
            {
                Execute(conn, "CREATE TABLE t_league_savedatas (GUID BLOB, isMissing INTEGER)");
                Execute(conn, "CREATE TABLE t_unrelated (value TEXT)");
                Execute(conn, "INSERT INTO t_unrelated VALUES ('keep me')");

                foreach (var (rawGuid, isMissing) in rows)
                {
                    Execute(
                        conn,
                        "INSERT INTO t_league_savedatas VALUES (@guid, @missing)",
                        ("@guid", Convert.FromHexString(rawGuid)),
                        ("@missing", isMissing));
                }
            });
        }

        /// <summary>Writes a valid zlib stream whose content is not a SQLite database.</summary>
        public string AddNonDatabaseSave(string fileName)
        {
            string plain = Path.GetTempFileName();

            try
            {
                File.WriteAllText(plain, new string('x', 4096));
                SavCompression.CompressSqliteToSav(plain, PathOf(fileName));
            }
            finally
            {
                File.Delete(plain);
            }

            return PathOf(fileName);
        }

        public List<string> ReadMasterRows() => ReadMasterRows(MasterPath);

        public static List<string> ReadMasterRows(string masterPath) =>
            Query(
                masterPath,
                "SELECT HEX(GUID) || ':' || isMissing FROM t_league_savedatas ORDER BY rowid");

        public static List<string> Query(string savPath, string sql)
        {
            string db = Path.GetTempFileName();

            try
            {
                SavCompression.DecompressSavToFile(savPath, db);

                using var conn = Open(db);
                using var cmd = new SqliteCommand(sql, conn);
                using var reader = cmd.ExecuteReader();

                var rows = new List<string>();
                while (reader.Read())
                    rows.Add(reader.GetString(0));

                return rows;
            }
            finally
            {
                File.Delete(db);
            }
        }

        public string[] FileNames() =>
            Directory.GetFiles(Root)
                .Select(p => Path.GetFileName(p)!)
                .Order(StringComparer.Ordinal)
                .ToArray();

        public void Dispose()
        {
            try
            {
                Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
                // Leftover temp files are harmless.
            }
        }

        private static void WriteSave(string savPath, Action<SqliteConnection> build)
        {
            string db = Path.GetTempFileName();

            try
            {
                using (var conn = Open(db))
                    build(conn);

                SavCompression.CompressSqliteToSav(db, savPath);
            }
            finally
            {
                File.Delete(db);
            }
        }

        private static SqliteConnection Open(string path)
        {
            var conn = new SqliteConnection($"Data Source={path};Pooling=False");
            conn.Open();
            return conn;
        }

        private static void Execute(
            SqliteConnection conn,
            string sql,
            params (string Name, object Value)[] parameters)
        {
            using var cmd = new SqliteCommand(sql, conn);

            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value);

            cmd.ExecuteNonQuery();
        }
    }
}
