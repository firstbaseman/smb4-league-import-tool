using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Models;
using static SMB4LeagueImportTool.Tests.SaveFolder;

namespace SMB4LeagueImportTool.Tests
{
    public class LeagueImportLoaderTests
    {
        private static LeagueImportLoadResult Load(SaveFolder folder, bool repair = false) =>
            LeagueImportLoader.Load(folder.Root, _ => repair);

        [Fact]
        public void Rows_are_grouped_in_display_order()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.WriteMaster(FranchiseC, CustomA, Default2, Default1, Default3);

            var build = Load(folder).DisplayBuild!;

            Assert.Equal(
                [Default2, Default1, Default3, CustomA, FranchiseC, CustomB, FranchiseD],
                build.RowsInDisplayOrder.Select(r => r.Info.RawGuidHex));
            Assert.Equal(
                [true, true, true, true, true, false, false],
                build.RowsInDisplayOrder.Select(r => r.IsRegistered));
        }

        [Fact]
        public void Counts_and_baseline_match_the_folder()
        {
            using var folder = SaveFolder.CreateTypical();

            var build = Load(folder).DisplayBuild!;

            Assert.Equal(3, build.DefaultCount);
            Assert.Equal(2, build.CustomCount);
            Assert.Equal(2, build.FranchiseCount);
            Assert.Equal(5, build.InitialRegisteredCount);
            Assert.True(build.InitialRegisteredGuids.SetEquals(
                [Default1, Default2, Default3, CustomA, FranchiseC]));
        }

        [Fact]
        public void Details_count_distinct_memberships_only_in_the_selected_league()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.AddLeague(MissingE, "Playoffs", franchise: true, includeStructure: true);
            var rows = Load(folder).DisplayBuild!.RowsInDisplayOrder;
            LeagueStructure? Structure(string guid) => rows.Single(row => row.Info.RawGuidHex == guid).Info.Structure;

            Assert.Equal(new LeagueStructure(20, 4, 2), Structure(CustomB));
            Assert.Equal(new LeagueStructure(20, 4, 2), Structure(MissingE));
            Assert.Null(Structure(CustomA));
        }

        [Fact]
        public void Row_details_come_from_the_save()
        {
            using var folder = SaveFolder.CreateTypical();

            var row = Load(folder).DisplayBuild!.RowsInDisplayOrder
                .Single(r => r.Info.RawGuidHex == FranchiseC);

            Assert.Equal("Gamma Franchise", row.Info.Name);
            Assert.Equal(LeagueKind.Franchise, row.Info.Kind);
            Assert.Equal("CCCCCCCC-CCCC-4CCC-CCCC-CCCCCCCCCCC3", row.Info.DisplayGuid);
            Assert.Equal("league-CCCCCCCC-CCCC-4CCC-CCCC-CCCCCCCCCCC3.sav", row.Info.SaveFileName);
        }

        [Fact]
        public void Registered_guid_without_a_file_is_shown_as_missing()
        {
            using var folder = SaveFolder.CreateTypical();
            File.Delete(folder.PathOf(FileNameFor(Default3)));
            folder.WriteMaster(Default1, Default2, Default3, MissingE);

            var rows = Load(folder).DisplayBuild!.RowsInDisplayOrder;

            var missingDefault = rows.Single(r => r.Info.RawGuidHex == Default3);
            Assert.Equal("(Default league – save file missing)", missingDefault.Info.Name);
            Assert.False(missingDefault.IsMissingNonDefaultSave);

            var missingCustom = rows.Single(r => r.Info.RawGuidHex == MissingE);
            Assert.Equal("(Missing save file)", missingCustom.Info.Name);
            Assert.True(missingCustom.IsRegistered);
            Assert.True(missingCustom.IsMissingNonDefaultSave);
        }

        [Fact]
        public void Rows_flagged_missing_in_master_are_not_registered()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.WriteMaster((Default1, 0), (CustomA, 1));

            var rows = Load(folder).DisplayBuild!.RowsInDisplayOrder;

            Assert.False(rows.Single(r => r.Info.RawGuidHex == CustomA).IsRegistered);
        }

        [Fact]
        public void No_league_files_returns_a_status_instead_of_rows()
        {
            using var folder = new SaveFolder();
            folder.WriteMaster(Default1);

            var result = Load(folder);

            Assert.False(result.HasLeagueSaveFiles);
            Assert.Null(result.DisplayBuild);
            Assert.Equal(
                "master.sav found, but no league-*.sav files were detected.",
                result.StatusText);
        }

        [Fact]
        public void File_that_cannot_be_decompressed_becomes_an_unknown_row()
        {
            using var folder = SaveFolder.CreateTypical();
            File.WriteAllText(folder.PathOf("league-broken.sav"), "not zlib");

            var row = Load(folder).DisplayBuild!.RowsInDisplayOrder[^1];

            Assert.Equal("league-broken (failed to open)", row.Info.Name);
            Assert.Equal(LeagueKind.Unknown, row.Info.Kind);
            Assert.Equal("N/A", row.Info.DisplayGuid);
            Assert.False(row.IsRegistered);
        }

        [Fact]
        public void Corrupt_database_becomes_an_unknown_row_without_stopping_the_load()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.AddNonDatabaseSave("league-corrupt.sav");

            var rows = LeagueImportLoader.Load(folder.Root, _ => false).DisplayBuild!.RowsInDisplayOrder;

            Assert.Equal(8, rows.Count);
            Assert.Equal("league-corrupt (failed to open)", rows[^1].Info.Name);
            Assert.Equal(LeagueKind.Unknown, rows[^1].Info.Kind);
        }

        [Fact]
        public void Declined_repair_leaves_the_file_alone_and_reports_it()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.AddLeague(MissingE, "Echo League", fileName: "league-echo.sav");
            LeagueFilenameMismatchInfo? asked = null;

            var result = LeagueImportLoader.Load(folder.Root, m => { asked = m; return false; });

            Assert.Equal("league-echo.sav", asked!.OldName);
            Assert.Equal(FileNameFor(MissingE), asked.CorrectName);
            Assert.Equal("Echo League", asked.LeagueName);
            Assert.Equal(
                ("league-echo.sav", FileNameFor(MissingE), "Echo League"),
                Assert.Single(result.SkippedRenames));
            Assert.True(File.Exists(folder.PathOf("league-echo.sav")));
            Assert.Equal(
                "league-echo.sav",
                result.DisplayBuild!.RowsInDisplayOrder
                    .Single(r => r.Info.RawGuidHex == MissingE).Info.SaveFileName);
        }

        [Fact]
        public void Declined_duplicate_repair_keeps_the_game_filename_for_export()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.AddLeague(CustomA, "Renamed copy", fileName: "league-zzz.sav");

            var result = LeagueImportLoader.Load(folder.Root, _ => false);
            var row = result.DisplayBuild!.RowsInDisplayOrder.Single(r => r.Info.RawGuidHex == CustomA);

            Assert.Equal(FileNameFor(CustomA), row.Info.SaveFileName);
            Assert.Equal("Alpha League", row.Info.Name);
            Assert.True(File.Exists(folder.PathOf("league-zzz.sav")));
        }

        [Fact]
        public void Invalid_ids_are_individual_unreadable_files()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.AddLeague("ABCD", "Broken", fileName: "league-bad1.sav");
            folder.AddLeague("ABCD", "Broken", fileName: "league-bad2.sav");

            var result = LeagueImportLoader.Load(folder.Root, _ => false);
            Assert.Equal(2, result.DisplayBuild!.RowsInDisplayOrder.Count(r => !r.HasValidGuid));
            Assert.Empty(result.SkippedRenames);
        }

        [Fact]
        public void Accepted_repair_renames_the_file()
        {
            using var folder = SaveFolder.CreateTypical();
            folder.AddLeague(MissingE, "Echo League", fileName: "league-echo.sav");

            var result = Load(folder, repair: true);

            Assert.Equal(
                ("league-echo.sav", FileNameFor(MissingE), "Echo League"),
                Assert.Single(result.RenamedSaves));
            Assert.False(File.Exists(folder.PathOf("league-echo.sav")));
            Assert.True(File.Exists(folder.PathOf(FileNameFor(MissingE))));
        }

        [Fact]
        public void Repair_backs_up_an_existing_target()
        {
            using var folder = SaveFolder.CreateTypical();
            string target = folder.PathOf(FileNameFor(CustomA));
            byte[] original = File.ReadAllBytes(target);
            folder.AddLeague(CustomA, "Alpha Copy", fileName: "league-aaa-copy.sav");

            Load(folder, repair: true);

            string backup = Assert.Single(
                Directory.GetFiles(folder.Root, FileNameFor(CustomA) + ".*.bak"));
            Assert.Matches(@"\.sav\.\d{8}-\d{6}-\d{3}\.bak$", backup);
            Assert.Equal(original, File.ReadAllBytes(backup));
            Assert.Equal("Alpha Copy", Assert.Single(Query(target, "SELECT name FROM t_Leagues")));
        }
    }
}
