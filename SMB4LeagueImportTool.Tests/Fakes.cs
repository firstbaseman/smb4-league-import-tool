using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Services;

namespace SMB4LeagueImportTool.Tests
{
    internal sealed class FakeDialogs : IDialogService
    {
        public List<DialogMessage> Shown { get; } = [];

        public IEnumerable<string> Titles => Shown.Select(m => m.Title);

        /// <summary>Titles of Yes/No questions that should be answered No.</summary>
        public HashSet<string> AnswerNo { get; } = [];

        /// <summary>When set, dialogs stay open until this completes.</summary>
        public Task Gate { get; set; } = Task.CompletedTask;

        public async Task ShowAsync(DialogMessage message)
        {
            Shown.Add(message);
            await Gate;
        }

        public async Task<bool> ConfirmAsync(DialogMessage message)
        {
            Shown.Add(message);
            await Gate;
            return !AnswerNo.Contains(message.Title);
        }
    }

    internal sealed class FakeFilePicker : IFilePickerService
    {
        public string? SavesFolder { get; set; }

        public Action? OnPickingExportPath { get; set; }

        public string? ExportPath { get; set; }

        public string? SuggestedExportName { get; private set; }

        public Task<string?> PickSavesFolderAsync() => Task.FromResult(SavesFolder);

        public Task<string?> PickExportPathAsync(string suggestedFileName)
        {
            SuggestedExportName = suggestedFileName;
            OnPickingExportPath?.Invoke();
            return Task.FromResult(ExportPath);
        }
    }

    internal sealed class FakeSettings : ISettingsStore
    {
        public string? LastSavesFolder { get; set; }

        public int SaveCount { get; private set; }

        public string? LoadLastSavesFolder() => LastSavesFolder;

        public void SaveLastSavesFolder(string savesFolderPath)
        {
            LastSavesFolder = savesFolderPath;
            SaveCount++;
        }
    }

    internal sealed class FakeSystem : ISystemServices
    {
        public Smb4GameProcessInfo? RunningGame { get; set; }

        public bool WrongProtonPrefix { get; set; }

        public Exception? OpenFolderError { get; set; }

        public List<string> OpenedFolders { get; } = [];

        public Smb4GameProcessInfo? FindRunningGame() => RunningGame;

        public bool IsRunningInWrongProtonPrefix() => WrongProtonPrefix;

        public void OpenExistingFolder(string folderPath) => Open(folderPath);

        public void CreateAndOpenFolder(string folderPath) => Open(folderPath);

        private void Open(string folderPath)
        {
            if (OpenFolderError is not null)
                throw OpenFolderError;

            OpenedFolders.Add(folderPath);
        }
    }
}
