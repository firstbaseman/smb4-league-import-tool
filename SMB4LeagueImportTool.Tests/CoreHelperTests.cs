using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Models;
using static SMB4LeagueImportTool.Tests.SaveFolder;

namespace SMB4LeagueImportTool.Tests
{
    public class CoreHelperTests
    {
        [Fact]
        public void Folder_that_cannot_be_listed_is_reported_as_invalid()
        {
            string folder = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory)!, "System Volume Information");
            Assert.SkipUnless(Directory.Exists(folder), "Needs a protected Windows folder.");

            Assert.Equal("master.sav not found.", Smb4SaveFolderValidator.Validate(folder).StatusText);
        }

        // Older versions have a known vulnerability (GHSA-2m69-gcr7-jv3q).
        [Fact]
        public void Bundled_sqlite_is_not_a_vulnerable_version()
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
            connection.Open();

            Assert.True(
                Version.Parse(connection.ServerVersion) >= new Version(3, 50, 2),
                connection.ServerVersion);
        }

        private static LeagueRowViewModel Row(
            string guid,
            LeagueKind kind = LeagueKind.Custom,
            string saveFileName = "league-x.sav") =>
            new(
                new LeagueRowInfo { RawGuidHex = guid, Kind = kind, SaveFileName = saveFileName },
                isRegistered: false);

        [Fact]
        public void Plan_has_no_changes_when_the_same_set_is_registered()
        {
            var plan = LeagueRegistrationChangePlanner.BuildPlan(
                [(Row(CustomB), true), (Row(CustomA), true), (Row(FranchiseC), false)],
                new HashSet<string> { CustomA, CustomB });

            Assert.False(plan.HasChanges);
            Assert.Equal([CustomB, CustomA], plan.NewRegisteredGuids);
        }

        [Fact]
        public void Plan_reports_checked_rows_without_a_save()
        {
            var plan = LeagueRegistrationChangePlanner.BuildPlan(
                [
                    (Row(CustomA, saveFileName: ""), true),
                    (Row(Default1, LeagueKind.Default, saveFileName: ""), true),
                    (Row("", LeagueKind.Unknown), true),
                ],
                new HashSet<string>());

            Assert.True(plan.HasChanges);
            Assert.Equal(2, plan.NewRegisteredCount);
            Assert.Equal(CustomA, Assert.Single(plan.MissingCheckedSaves).RawGuidHex);
        }

        [Theory]
        [InlineData(null, "No saves folder selected.")]
        [InlineData(@"C:\does\not\exist", "Saves folder not found.")]
        public void Validator_rejects_bad_paths(string? path, string status)
        {
            var result = Smb4SaveFolderValidator.Validate(path);

            Assert.False(result.IsValid);
            Assert.Equal(status, result.StatusText);
        }

        [Fact]
        public void Validator_requires_master_sav()
        {
            using var folder = new SaveFolder();
            Assert.Equal("master.sav not found.", Smb4SaveFolderValidator.Validate(folder.Root).StatusText);

            folder.WriteMaster(Default1);
            Assert.True(Smb4SaveFolderValidator.IsValid(folder.Root));
        }

        [Theory]
        [InlineData("master.sav")]
        [InlineData("MASTER.SAV")]
        [InlineData("Master.Sav. ")]
        public void Export_rejects_master_names_even_in_another_folder(string name)
        {
            using var folder = SaveFolder.CreateTypical();
            using var target = SaveFolder.CreateTypical();
            var original = File.ReadAllBytes(target.MasterPath);
            var info = new LeagueRowInfo { SaveFileName = FileNameFor(CustomA) };

            var error = Assert.Throws<InvalidOperationException>(() =>
                LeagueSaveExporter.Export(folder.Root, info, target.PathOf(name)));

            Assert.Contains("master.sav", error.Message);
            Assert.Equal(original, File.ReadAllBytes(target.MasterPath));
        }

        [Fact]
        public void Plan_counts_each_normalized_guid_once_in_first_seen_order()
        {
            var plan = LeagueRegistrationChangePlanner.BuildPlan(
                [(Row(CustomB), true), (Row(CustomA), true), (Row(CustomB.ToLowerInvariant()), true)],
                new HashSet<string> { CustomA, CustomB });

            Assert.Equal([CustomB, CustomA], plan.NewRegisteredGuids);
            Assert.Equal(2, plan.NewRegisteredCount);
            Assert.False(plan.HasChanges);
        }

        [Fact]
        public void Export_copies_the_save()
        {
            using var folder = SaveFolder.CreateTypical();
            using var target = new SaveFolder();
            var info = new LeagueRowInfo { Name = "Alpha", SaveFileName = FileNameFor(CustomA) };

            File.WriteAllText(target.PathOf("out.sav"), "previous export");
            LeagueSaveExporter.Export(folder.Root, info, target.PathOf("out.sav"));

            Assert.Equal(
                File.ReadAllBytes(folder.PathOf(info.SaveFileName)),
                File.ReadAllBytes(target.PathOf("out.sav")));
        }

        [Fact]
        public void Export_source_errors_are_distinguishable()
        {
            using var folder = new SaveFolder();

            Assert.Throws<InvalidOperationException>(
                () => LeagueSaveExporter.GetSourcePath(folder.Root, new LeagueRowInfo()));
            Assert.Throws<FileNotFoundException>(
                () => LeagueSaveExporter.GetSourcePath(
                    folder.Root,
                    new LeagueRowInfo { SaveFileName = "league-gone.sav" }));
        }

        [Fact]
        public void Steam_cloud_is_detected_by_its_marker_file()
        {
            using var folder = new SaveFolder();
            Assert.False(SteamCloudDetector.IsDetected(folder.Root));

            File.WriteAllText(folder.PathOf("steam_autocloud.vdf"), "");
            Assert.True(SteamCloudDetector.IsDetected(folder.Root));
        }

        [Fact]
        public void Cleanup_removes_only_the_legacy_temp_folder()
        {
            using var folder = SaveFolder.CreateTypical();
            Directory.CreateDirectory(folder.PathOf("_smb4_temp"));
            File.WriteAllText(Path.Combine(folder.PathOf("_smb4_temp"), "old.sqlite"), "");
            string[] files = folder.FileNames();

            TempCleanupService.CleanupForSavesFolder(folder.Root);

            Assert.False(Directory.Exists(folder.PathOf("_smb4_temp")));
            Assert.Equal(files, folder.FileNames());
        }
    }
}
