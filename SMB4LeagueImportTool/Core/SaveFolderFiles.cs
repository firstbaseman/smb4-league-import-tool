namespace SMB4LeagueImportTool.Core
{
    // Finds save files without caring about upper/lower case, as Windows and the game do.
    // Linux file systems are case-sensitive. Names are compared here instead of with a
    // search pattern, because .NET does not apply its casing option on every system.
    public static class SaveFolderFiles
    {
        /// <summary>
        /// Returns the path of the existing file with this name, ignoring case.
        /// When there is none, returns the path the file would have.
        /// </summary>
        public static string GetPath(string folderPath, string fileName)
        {
            string exactPath = Path.Combine(folderPath, fileName);

            if (File.Exists(exactPath) || !Directory.Exists(folderPath))
                return exactPath;

            try
            {
                return Directory
                    .EnumerateFiles(folderPath)
                    .FirstOrDefault(
                        path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase),
                        exactPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A folder that cannot be listed has no usable save files.
                return exactPath;
            }
        }

        /// <summary>Returns every league-*.sav file, sorted by name.</summary>
        public static string[] GetLeagueSaves(string folderPath) =>
        [
            .. Directory
                .EnumerateFiles(folderPath)
                .Where(LeagueSaveFileNameHelper.IsLeagueSaveFileName)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
        ];
    }
}
