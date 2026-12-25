using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Services;

namespace SMB4LeagueImportTool.Tests
{
    public sealed class RuntimeEnvironmentTests
    {
        [Fact]
        public void Starting_from_steam_is_not_mistaken_for_wine()
        {
            string[] variables = ["SteamAppId", "SteamGameId", "STEAM_COMPAT_DATA_PATH", "WINEPREFIX"];

            try
            {
                foreach (string variable in variables)
                    Environment.SetEnvironmentVariable(variable, "480");

                Assert.False(RuntimeEnvironmentInfo.IsProbablyWineOrProton());
                Assert.False(new SystemServices().IsRunningInWrongProtonPrefix());
                Assert.StartsWith("Native ", RuntimeEnvironmentInfo.GetRuntimeLabel());
            }
            finally
            {
                foreach (string variable in variables)
                    Environment.SetEnvironmentVariable(variable, null);
            }
        }
    }
}
