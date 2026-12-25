using SMB4LeagueImportTool.Core;
using System.Runtime.CompilerServices;

namespace SMB4LeagueImportTool.Tests
{
    internal static class TestEnvironment
    {
        // Keeps test runs out of the real settings and log file.
        [ModuleInitializer]
        internal static void RedirectAppData() =>
            Environment.SetEnvironmentVariable(
                AppPathResolver.DataFolderVariable,
                Path.Combine(Path.GetTempPath(), "smb4lit-test-data"));
    }
}
