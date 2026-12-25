using System;
using System.IO;
using System.Linq;

namespace SMB4LeagueImportTool.Core
{
    public static class AppPathResolver
    {
        /// <summary>
        /// Set this environment variable to keep settings and logs in a folder of your choice.
        /// </summary>
        public const string DataFolderVariable = "SMB4LIT_DATA_DIR";

        /// <summary>Folder for settings. Logs are in a subfolder, except under Wine/Proton.</summary>
        public static string GetAppDataFolderPath() =>
            GetDataFolderOverride() ??
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData,
                    Environment.SpecialFolderOption.Create),
                "SMB4LeagueImportTool");

        public static string GetLogFolderPath()
        {
            if (GetDataFolderOverride() is { } dataFolder)
                return Path.Combine(dataFolder, "Logs");

            if (RuntimeEnvironmentInfo.IsProbablyWineOrProton())
            {
                string? linuxFriendlyLogPath = TryGetLinuxFriendlyLogPath(Environment.GetEnvironmentVariable);

                if (!string.IsNullOrWhiteSpace(linuxFriendlyLogPath))
                    return linuxFriendlyLogPath;
            }

            return Path.Combine(GetAppDataFolderPath(), "Logs");
        }

        public static string GetLogFolderDisplayPath()
        {
            string logFolderPath = GetLogFolderPath();

            if (TryConvertWineZPathToUnixPath(logFolderPath, out string unixPath))
                return unixPath;

            return logFolderPath;
        }

        private static string? GetDataFolderOverride()
        {
            string? folder = Environment.GetEnvironmentVariable(DataFolderVariable);
            return string.IsNullOrWhiteSpace(folder) ? null : folder;
        }

        /// <summary>
        /// Under Wine/Proton, finds a log folder in the Linux home folder, as a Wine path.
        /// </summary>
        public static string? TryGetLinuxFriendlyLogPath(Func<string, string?> getVariable)
        {
            string? xdgDataHome = getVariable("XDG_DATA_HOME");

            if (LooksLikeUnixAbsolutePath(xdgDataHome))
            {
                return ConvertUnixPathToWinePath(
                    CombineUnixPath(xdgDataHome!, "SMB4LeagueImportTool", "Logs"));
            }

            string? home = getVariable("HOME");

            if (LooksLikeUnixAbsolutePath(home))
            {
                return ConvertUnixPathToWinePath(
                    CombineUnixPath(home!, ".local", "share", "SMB4LeagueImportTool", "Logs"));
            }

            string? steamCompatDataPath = getVariable("STEAM_COMPAT_DATA_PATH");
            string? derivedHome = TryDeriveHomeFromUnixPath(steamCompatDataPath);

            if (LooksLikeUnixAbsolutePath(derivedHome))
            {
                return ConvertUnixPathToWinePath(
                    CombineUnixPath(derivedHome!, ".local", "share", "SMB4LeagueImportTool", "Logs"));
            }

            return null;
        }

        private static string? TryDeriveHomeFromUnixPath(string? unixPath)
        {
            if (!LooksLikeUnixAbsolutePath(unixPath))
                return null;

            string normalized = unixPath!.Replace('\\', '/');

            // Common cases:
            // /home/deck/.local/share/Steam/steamapps/compatdata/...
            // /home/ari/.steam/steam/steamapps/compatdata/...
            if (!normalized.StartsWith("/home/", StringComparison.Ordinal))
                return null;

            string[] parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2)
                return null;

            // parts[0] = home
            // parts[1] = username
            return "/home/" + parts[1];
        }

        private static string ConvertUnixPathToWinePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return path;

            // Already Windows-style.
            if (path.Length >= 2 && path[1] == ':')
                return path;

            string normalized = path.Replace('\\', '/');

            // Wine commonly maps Linux filesystem root "/" to Z:\.
            // This can be changed by users, so this is best-effort.
            if (normalized.StartsWith("/", StringComparison.Ordinal))
                return "Z:" + normalized.Replace('/', '\\');

            return normalized.Replace('/', '\\');
        }

        private static bool TryConvertWineZPathToUnixPath(
            string path,
            out string unixPath)
        {
            unixPath = string.Empty;

            if (string.IsNullOrWhiteSpace(path))
                return false;

            if (!path.StartsWith(@"Z:\", StringComparison.OrdinalIgnoreCase))
                return false;

            unixPath = "/" + path.Substring(3).Replace('\\', '/');
            return true;
        }

        private static bool LooksLikeUnixAbsolutePath(string? path)
        {
            return !string.IsNullOrWhiteSpace(path) &&
                   path.StartsWith("/", StringComparison.Ordinal);
        }

        // Note: Path.Combine is intentionally not used here.
        // Under Wine/Proton, this app still runs as a Windows .NET process,
        // so Path.Combine would use backslashes even when constructing Unix-style paths.
        private static string CombineUnixPath(params string[] parts)
        {
            return "/" + string.Join(
                "/",
                parts
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => p.Trim('/')));
        }
    }
}