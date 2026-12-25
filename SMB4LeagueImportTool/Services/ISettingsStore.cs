namespace SMB4LeagueImportTool.Services
{
    public interface ISettingsStore
    {
        string? LoadLastSavesFolder();

        void SaveLastSavesFolder(string savesFolderPath);
    }
}
