using SMB4LeagueImportTool.Models;

namespace SMB4LeagueImportTool.Core
{
    // Handles filesystem export logic for league/franchise .sav files.
    public static class LeagueSaveExporter
    {
        public static string GetSourcePath(
            string savesFolderPath,
            LeagueRowInfo leagueInfo)
        {
            if (string.IsNullOrWhiteSpace(savesFolderPath))
                throw new ArgumentException("Saves folder path cannot be empty.", nameof(savesFolderPath));

            ArgumentNullException.ThrowIfNull(leagueInfo);

            if (!leagueInfo.HasSaveFile)
                throw new InvalidOperationException(
                    "This entry does not have a corresponding league-*.sav file to export.");

            string sourcePath = Path.Combine(savesFolderPath, leagueInfo.SaveFileName);

            if (!File.Exists(sourcePath))
                throw new FileNotFoundException("The underlying save file could not be found.", sourcePath);

            return sourcePath;
        }

        public static void Export(
            string savesFolderPath,
            LeagueRowInfo leagueInfo,
            string destinationPath)
        {
            if (string.IsNullOrWhiteSpace(destinationPath))
                throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

            string sourcePath = GetSourcePath(savesFolderPath, leagueInfo);

            string destination = Path.GetFullPath(destinationPath);
            string fileName = Path.GetFileName(Path.TrimEndingDirectorySeparator(destination)).TrimEnd(' ', '.');
            if (fileName.Equals("master.sav", StringComparison.OrdinalIgnoreCase) ||
                fileName.StartsWith("master.sav:", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Export can't replace master.sav. Choose a different filename for the league or franchise.");
            }

            if (string.Equals(Path.GetFullPath(sourcePath), destination, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a destination different from the original save.");

            // Replace the directory entry instead of writing through a link to master.sav.
            string folder = Path.GetDirectoryName(destination)!;
            string temporaryPath = Path.Combine(folder, Path.GetRandomFileName());
            var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (output)
                using (var input = File.OpenRead(sourcePath))
                    input.CopyTo(output);

                File.Move(temporaryPath, destination, overwrite: true);
            }
            catch
            {
                File.Delete(temporaryPath);
                throw;
            }

            AppLogger.Info(
                $"Exported '{leagueInfo.Name}' from '{sourcePath}' to '{destinationPath}'.");
        }
    }
}