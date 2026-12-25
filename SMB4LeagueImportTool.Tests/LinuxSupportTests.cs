using SMB4LeagueImportTool.Core;
using static SMB4LeagueImportTool.Tests.SaveFolder;

namespace SMB4LeagueImportTool.Tests
{
    public sealed class LinuxSupportTests : IDisposable
    {
        private readonly string _proc = Directory.CreateTempSubdirectory("smb4lit-proc-").FullName;

        public LinuxSupportTests()
        {
            AddProcess("1", "/sbin/init\0splash\0", "systemd");
            AddProcess("2", "", "kthreadd");
            Directory.CreateDirectory(Path.Combine(_proc, "sys"));
            Directory.CreateDirectory(Path.Combine(_proc, "77")); // Ended while being read.
        }

        public void Dispose() => Directory.Delete(_proc, recursive: true);

        private void AddProcess(string id, string cmdline, string comm)
        {
            string path = Path.Combine(_proc, id);
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "cmdline"), cmdline);
            File.WriteAllText(Path.Combine(path, "comm"), comm + "\n");
        }

        [Theory]
        [InlineData("Z:\\home\\deck\\.steam\\common\\Super Mega Baseball 4\\supermegabaseball.exe\0-x\0", "supermegabaseba")]
        [InlineData("S:\\common\\SMB4\\SuperMegaBaseball.exe\0", "wine64-preloade")]
        [InlineData("/home/deck/SMB4/supermegabaseball.exe\0", "main")]
        [InlineData("supermegabaseball\0", "main")]
        [InlineData("", "supermegabaseba")]
        public void Finds_the_game_running_through_proton(string cmdline, string comm)
        {
            AddProcess("4242", cmdline, comm);

            Assert.Equal("supermegabaseball.exe (PID 4242)", LinuxGameProcessFinder.Find(_proc)?.DisplayText);
        }

        [Theory]
        [InlineData("/home/deck/ubuntu12_32/reaper\0SteamLaunch\0--\0/x/supermegabaseball.exe\0", "reaper")]
        [InlineData("python3\0/x/proton\0waitforexitandrun\0/x/supermegabaseball.exe\0", "python3")]
        [InlineData("/opt/SMB4LeagueImportTool/SMB4LeagueImportTool\0", "SMB4LeagueImpor")]
        [InlineData("/usr/bin/supermegabaseball-notes\0", "notes")]
        public void Ignores_other_processes(string cmdline, string comm)
        {
            AddProcess("4242", cmdline, comm);

            Assert.Null(LinuxGameProcessFinder.Find(_proc));
        }

        // Only meaningful where file names are case-sensitive: on Linux, or on Windows with
        // TEMP set to a folder prepared with "fsutil file setCaseSensitiveInfo <folder> enable".
        [Fact]
        public void Save_files_are_found_whatever_their_casing()
        {
            using var folder = SaveFolder.CreateTypical();
            File.WriteAllText(folder.PathOf("Steam_AutoCloud.VDF"), "");
            Rename(folder, "master.sav", "Master.SAV");
            Rename(folder, FileNameFor(CustomA), FileNameFor(CustomA).ToLowerInvariant().Replace("league", "LEAGUE"));

            Assert.True(Smb4SaveFolderValidator.IsValid(folder.Root));
            Assert.True(SteamCloudDetector.IsDetected(folder.Root));

            var result = LeagueImportLoader.Load(folder.Root, _ => throw new Exception("Not a mismatch."));
            Assert.Equal(7, result.LeagueSaveFileCount);

            MasterLeagueRegistry.RewriteRegisteredGuids(folder.Root, [Default1]);
            Assert.Single(Directory.GetFiles(folder.Root), f =>
                Path.GetFileName(f).Equals("master.sav", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void Missing_files_get_the_expected_path()
        {
            using var folder = new SaveFolder();

            Assert.Equal(folder.PathOf("master.sav"), SaveFolderFiles.GetPath(folder.Root, "master.sav"));
            Assert.Equal(
                Path.Combine(folder.Root, "none", "master.sav"),
                SaveFolderFiles.GetPath(Path.Combine(folder.Root, "none"), "master.sav"));
        }

        private static void Rename(SaveFolder folder, string from, string to)
        {
            File.Move(folder.PathOf(from), folder.PathOf("renaming"));
            File.Move(folder.PathOf("renaming"), folder.PathOf(to));
        }
    }
}
