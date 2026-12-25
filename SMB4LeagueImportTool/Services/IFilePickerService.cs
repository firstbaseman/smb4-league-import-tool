namespace SMB4LeagueImportTool.Services
{
    public interface IFilePickerService
    {
        /// <summary>Returns the chosen folder path, or null when canceled.</summary>
        Task<string?> PickSavesFolderAsync();

        /// <summary>Returns the chosen destination path, or null when canceled.</summary>
        Task<string?> PickExportPathAsync(string suggestedFileName);
    }
}
