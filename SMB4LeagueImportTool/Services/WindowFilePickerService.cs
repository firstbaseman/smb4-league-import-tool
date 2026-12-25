using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace SMB4LeagueImportTool.Services
{
    public sealed class WindowFilePickerService(Window window) : IFilePickerService
    {
        public async Task<string?> PickSavesFolderAsync()
        {
            var folders = await window.StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions
                {
                    Title = "Select SMB4 Saves Folder",
                    AllowMultiple = false
                });

            return folders.Count == 0 ? null : GetLocalPath(folders[0]);
        }

        public async Task<string?> PickExportPathAsync(string suggestedFileName)
        {
            var file = await window.StorageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions
                {
                    Title = "Export league/franchise save",
                    SuggestedFileName = suggestedFileName,
                    DefaultExtension = "sav",
                    ShowOverwritePrompt = true,
                    FileTypeChoices =
                    [
                        new FilePickerFileType("SMB4 Save Files") { Patterns = ["*.sav"] },
                        new FilePickerFileType("All Files") { Patterns = ["*"] }
                    ]
                });

            return file is null ? null : GetLocalPath(file);
        }

        private static string GetLocalPath(IStorageItem item) =>
            item.TryGetLocalPath()
            ?? throw new InvalidOperationException(
                $"\"{item.Name}\" is not in a location this tool can access. Please choose a local folder.");
    }
}
