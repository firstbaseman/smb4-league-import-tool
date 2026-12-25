using Microsoft.Win32;
using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace SMB4LeagueImportTool.Core
{
    public static class RuntimeEnvironmentInfo
    {
        /// <summary>
        /// True when the Windows build runs on Wine/Proton. Steam's environment variables
        /// are no evidence of that, because Steam sets them on real Windows as well.
        /// </summary>
        public static bool IsProbablyWineOrProton() =>
            OperatingSystem.IsWindows() &&
            (HasWineVersionExport() || HasWineRegistryKey());

        public static bool IsExpectedSmb4SteamContext()
        {
            string steamAppId = Environment.GetEnvironmentVariable("SteamAppId") ?? string.Empty;
            string steamGameId = Environment.GetEnvironmentVariable("SteamGameId") ?? string.Empty;
            string steamCompatDataPath = Environment.GetEnvironmentVariable("STEAM_COMPAT_DATA_PATH") ?? string.Empty;

            if (string.Equals(steamAppId, Smb4SaveConstants.SteamAppId, StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(steamGameId, Smb4SaveConstants.SteamAppId, StringComparison.OrdinalIgnoreCase))
                return true;

            return PathContainsSteamAppIdSegment(
                steamCompatDataPath,
                Smb4SaveConstants.SteamAppId);
        }

        public static string GetRuntimeLabel()
        {
            if (OperatingSystem.IsLinux())
                return "Native Linux environment detected";

            return IsProbablyWineOrProton()
                ? "Wine/Proton compatibility environment detected"
                : "Native Windows environment detected";
        }

        public static string GetEnvironmentDetails()
        {
            string winePrefix = Environment.GetEnvironmentVariable("WINEPREFIX") ?? string.Empty;
            string steamCompatDataPath = Environment.GetEnvironmentVariable("STEAM_COMPAT_DATA_PATH") ?? string.Empty;
            string steamAppId = Environment.GetEnvironmentVariable("SteamAppId") ?? string.Empty;
            string steamGameId = Environment.GetEnvironmentVariable("SteamGameId") ?? string.Empty;
            string xdgDataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? string.Empty;
            string home = Environment.GetEnvironmentVariable("HOME") ?? string.Empty;

            return
                $"Wine registry key detected: {HasWineRegistryKey()}{Environment.NewLine}" +
                $"WINEPREFIX: {ValueOrNone(winePrefix)}{Environment.NewLine}" +
                $"STEAM_COMPAT_DATA_PATH: {ValueOrNone(steamCompatDataPath)}{Environment.NewLine}" +
                $"SteamAppId: {ValueOrNone(steamAppId)}{Environment.NewLine}" +
                $"SteamGameId: {ValueOrNone(steamGameId)}{Environment.NewLine}" +
                $"XDG_DATA_HOME: {ValueOrNone(xdgDataHome)}{Environment.NewLine}" +
                $"HOME: {ValueOrNone(home)}{Environment.NewLine}" +
                $"Expected SMB4 Steam App ID: {Smb4SaveConstants.SteamAppId}{Environment.NewLine}" +
                $"Running in expected SMB4 Steam context: {IsExpectedSmb4SteamContext()}";
        }

        private static bool HasWineRegistryKey()
        {
            if (!OperatingSystem.IsWindows())
                return false;

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Wine");
                return key is not null;
            }
            catch
            {
                return false;
            }
        }

        // Wine's ntdll.dll exports this function. The one in Windows does not.
        private static bool HasWineVersionExport() =>
            NativeLibrary.TryLoad("ntdll.dll", out nint ntdll) &&
            NativeLibrary.TryGetExport(ntdll, "wine_get_version", out _);

        private static bool PathContainsSteamAppIdSegment(
            string path,
            string steamAppId)
        {
            if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(steamAppId))
                return false;

            string normalized = path.Replace('\\', '/');

            string[] segments = normalized.Split(
                '/',
                StringSplitOptions.RemoveEmptyEntries);

            return segments.Any(segment =>
                string.Equals(segment, steamAppId, StringComparison.OrdinalIgnoreCase));
        }

        private static string ValueOrNone(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "(none)" : value;
        }
    }
}