using SMB4LeagueImportTool.Services;

namespace SMB4LeagueImportTool.Tests
{
    public sealed class JsonSettingsStoreTests : IDisposable
    {
        private readonly string _root = Directory.CreateTempSubdirectory("smb4lit-settings-").FullName;

        public void Dispose() => Directory.Delete(_root, recursive: true);

        private void WriteLegacyConfig(string install, string folder, DateTime lastWrite)
        {
            string directory = Path.Combine(_root, install, "1.0.0.0");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "user.config");

            File.WriteAllText(path, $"""
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                    <userSettings>
                        <SMB4LeagueImportTool.Properties.Settings>
                            <setting name="LastSavesFolder" serializeAs="String">
                                <value>{folder}</value>
                            </setting>
                        </SMB4LeagueImportTool.Properties.Settings>
                    </userSettings>
                </configuration>
                """);
            File.SetLastWriteTimeUtc(path, lastWrite);
        }

        [Fact]
        public void Round_trips_the_folder_and_creates_the_directory()
        {
            string appData = Path.Combine(_root, "new");

            new JsonSettingsStore(appData).SaveLastSavesFolder(@"C:\Saves\Ünïcode & more");

            Assert.Equal(@"C:\Saves\Ünïcode & more", new JsonSettingsStore(appData).LoadLastSavesFolder());
        }

        [Fact]
        public void Nothing_stored_returns_null()
        {
            Assert.Null(new JsonSettingsStore(_root).LoadLastSavesFolder());
            Assert.Null(new JsonSettingsStore(Path.Combine(_root, "missing")).LoadLastSavesFolder());
        }

        [Fact]
        public void Falls_back_to_the_newest_winforms_setting_until_a_folder_is_saved()
        {
            WriteLegacyConfig("SMB4LeagueImportTool_Path_a", @"C:\Old", new DateTime(2026, 1, 1));
            WriteLegacyConfig("SMB4LeagueImportTool_Url_b", @"C:\Newest", new DateTime(2026, 5, 1));
            WriteLegacyConfig("SMB4LeagueImportTool_Path_c", "", new DateTime(2026, 6, 1));
            var store = new JsonSettingsStore(_root);

            Assert.Equal(@"C:\Newest", store.LoadLastSavesFolder());

            store.SaveLastSavesFolder(@"C:\Chosen");
            Assert.Equal(@"C:\Chosen", store.LoadLastSavesFolder());
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("{\"LastSavesFolder\": 5}")]
        public void Damaged_settings_are_ignored(string content)
        {
            File.WriteAllText(Path.Combine(_root, "settings.json"), content);

            Assert.Null(new JsonSettingsStore(_root).LoadLastSavesFolder());
        }
    }
}
