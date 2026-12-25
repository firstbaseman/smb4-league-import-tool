using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool.Services
{
    /// <summary>Operating system interactions the main window depends on.</summary>
    public interface ISystemServices
    {
        Smb4GameProcessInfo? FindRunningGame();

        bool IsRunningInWrongProtonPrefix();

        void OpenExistingFolder(string folderPath);

        void CreateAndOpenFolder(string folderPath);
    }
}
