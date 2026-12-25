using System.Text;

namespace SMB4LeagueImportTool.Core
{
    /// <summary>
    /// Finds SMB4 running through Proton on Linux. .NET reports such a process by its
    /// Wine loader or a shortened name, so this reads its command line from /proc instead.
    /// </summary>
    public static class LinuxGameProcessFinder
    {
        // Linux keeps only the first 15 characters of a process name.
        private const int MaxProcessNameLength = 15;

        public static Smb4GameProcessInfo? Find(string procPath = "/proc")
        {
            foreach (string processPath in Directory.EnumerateDirectories(procPath))
            {
                if (int.TryParse(Path.GetFileName(processPath), out int processId) &&
                    IsGame(processPath))
                {
                    return new Smb4GameProcessInfo(Smb4SaveConstants.GameProcessName, processId);
                }
            }

            return null;
        }

        private static bool IsGame(string processPath)
        {
            // Only the program itself counts. Launchers such as reaper and the Proton
            // script also have the game's path in their later arguments.
            string program = ReadFirstValue(Path.Combine(processPath, "cmdline"));
            string programName = program[(program.LastIndexOfAny(['\\', '/']) + 1)..];

            if (IsName(programName, Smb4SaveConstants.GameProcessName + ".exe") ||
                IsName(programName, Smb4SaveConstants.GameProcessName))
            {
                return true;
            }

            string processName = ReadFirstValue(Path.Combine(processPath, "comm"));

            return IsName(processName, Smb4SaveConstants.GameProcessName[..MaxProcessNameLength]);
        }

        private static bool IsName(string actual, string expected) =>
            string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);

        private static string ReadFirstValue(string path)
        {
            try
            {
                return Encoding.UTF8.GetString(File.ReadAllBytes(path)).Split('\0', '\n')[0];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The process ended, or belongs to another user.
                return string.Empty;
            }
        }
    }
}
