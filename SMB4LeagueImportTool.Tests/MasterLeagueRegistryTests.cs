using SMB4LeagueImportTool.Core;
using static SMB4LeagueImportTool.Tests.SaveFolder;

namespace SMB4LeagueImportTool.Tests
{
    public class MasterLeagueRegistryTests
    {
        [Fact]
        public void Read_skips_missing_entries_and_keeps_order()
        {
            using var folder = new SaveFolder();
            folder.WriteMaster((CustomB, 0), (CustomA, 1), (Default1, 0));

            Assert.Equal(
                [CustomB, Default1],
                MasterLeagueRegistry.ReadRegisteredGuids(folder.Root));
        }

        [Fact]
        public void Rewrite_stores_given_order_without_duplicates_or_invalid_values()
        {
            using var folder = SaveFolder.CreateTypical();

            MasterLeagueRegistry.RewriteRegisteredGuids(
                folder.Root,
                [Default1, CustomB, CustomB.ToLowerInvariant(), "not-a-guid", FranchiseC]);

            Assert.Equal(
                [Default1 + ":0", CustomB + ":0", FranchiseC + ":0"],
                folder.ReadMasterRows());
        }

        [Fact]
        public void Rewrite_keeps_other_tables()
        {
            using var folder = SaveFolder.CreateTypical();

            MasterLeagueRegistry.RewriteRegisteredGuids(folder.Root, [Default1]);

            Assert.Equal(["keep me"], Query(folder.MasterPath, "SELECT value FROM t_unrelated"));
        }

        [Fact]
        public void Rewrite_leaves_one_identical_backup_and_no_temp_files()
        {
            using var folder = SaveFolder.CreateTypical();
            byte[] original = File.ReadAllBytes(folder.MasterPath);

            MasterLeagueRegistry.RewriteRegisteredGuids(folder.Root, [Default1]);

            string backup = Assert.Single(Directory.GetFiles(folder.Root, "master.sav.*.bak"));
            Assert.Matches(@"master\.sav\.\d{8}-\d{6}-\d{3}\.bak$", backup);
            Assert.Equal(original, File.ReadAllBytes(backup));
            Assert.Empty(Directory.GetFiles(folder.Root, "*.tmp"));
        }

        [Fact]
        public void Failed_rewrite_leaves_master_untouched()
        {
            using var folder = new SaveFolder();
            folder.AddNonDatabaseSave("master.sav");
            byte[] original = File.ReadAllBytes(folder.MasterPath);

            Assert.ThrowsAny<Exception>(
                () => MasterLeagueRegistry.RewriteRegisteredGuids(folder.Root, [Default1]));

            Assert.Equal(original, File.ReadAllBytes(folder.MasterPath));
            Assert.Equal(["master.sav"], folder.FileNames());
        }
    }
}
