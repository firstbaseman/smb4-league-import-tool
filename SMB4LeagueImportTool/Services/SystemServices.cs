using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool.Services
{
    public sealed class SystemServices : ISystemServices
    {
        public Smb4GameProcessInfo? FindRunningGame() =>
            Smb4GameProcessDetector.TryFindRunningGame(out var processInfo)
                ? processInfo
                : null;

        public bool IsRunningInWrongProtonPrefix() =>
            RuntimeEnvironmentInfo.IsProbablyWineOrProton() &&
            !RuntimeEnvironmentInfo.IsExpectedSmb4SteamContext();

        public void OpenExistingFolder(string folderPath) =>
            ShellFolderOpener.OpenExistingFolder(folderPath);

        public void CreateAndOpenFolder(string folderPath) =>
            ShellFolderOpener.CreateAndOpenFolder(folderPath);
    }
}
