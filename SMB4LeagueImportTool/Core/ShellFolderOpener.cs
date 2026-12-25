using System;
using System.Diagnostics;
using System.IO;

namespace SMB4LeagueImportTool.Core
{
    // Opens folders in the system file manager.
    // Keeps shell/process launching details out of the view model.
    public static class ShellFolderOpener
    {
        public static void OpenExistingFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                throw new ArgumentException("Folder path cannot be empty.", nameof(folderPath));

            if (!Directory.Exists(folderPath))
                throw new DirectoryNotFoundException($"Folder not found: {folderPath}");

            OpenFolder(folderPath);
        }

        public static void CreateAndOpenFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                throw new ArgumentException("Folder path cannot be empty.", nameof(folderPath));

            Directory.CreateDirectory(folderPath);
            OpenFolder(folderPath);
        }

        public static void Reveal(string path)
        {
            if (OperatingSystem.IsWindows())
                Process.Start(new ProcessStartInfo("explorer.exe") { Arguments = $"/select,\"{path}\"" });
            else
                OpenExistingFolder(Path.GetDirectoryName(path)!);
        }

        private static void OpenFolder(string folderPath)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = folderPath,
                UseShellExecute = true
            });
        }
    }
}
