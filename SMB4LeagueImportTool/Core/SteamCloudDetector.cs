namespace SMB4LeagueImportTool.Core
{
    public static class SteamCloudDetector
    {
        public static bool IsDetected(string? savesFolderPath)
        {
            if (string.IsNullOrWhiteSpace(savesFolderPath))
                return false;

            if (!Directory.Exists(savesFolderPath))
                return false;

            string autoCloudPath = SaveFolderFiles.GetPath(
                savesFolderPath,
                Smb4SaveConstants.SteamAutoCloudFileName);

            return File.Exists(autoCloudPath);
        }
    }
}