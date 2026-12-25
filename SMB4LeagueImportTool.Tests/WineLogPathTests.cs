using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool.Tests
{
    public sealed class WineLogPathTests
    {
        [Theory]
        [InlineData("XDG_DATA_HOME", "/data/", @"Z:\data\SMB4LeagueImportTool\Logs")]
        [InlineData("HOME", "/home/deck", @"Z:\home\deck\.local\share\SMB4LeagueImportTool\Logs")]
        [InlineData(
            "STEAM_COMPAT_DATA_PATH",
            "/home/deck/.local/share/Steam/steamapps/compatdata/1487210",
            @"Z:\home\deck\.local\share\SMB4LeagueImportTool\Logs")]
        [InlineData("HOME", @"C:\users\steamuser", null)]
        public void Log_folder_is_an_absolute_wine_path(string variable, string value, string? expected)
        {
            Assert.Equal(
                expected,
                AppPathResolver.TryGetLinuxFriendlyLogPath(name => name == variable ? value : null));
        }
    }
}
