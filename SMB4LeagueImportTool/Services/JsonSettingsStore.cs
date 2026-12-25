using SMB4LeagueImportTool.Core;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace SMB4LeagueImportTool.Services
{
    /// <summary>
    /// Stores settings in settings.json. Until that file exists, falls back to the
    /// last folder remembered by the WinForms releases (v0.20 and earlier).
    /// </summary>
    public sealed class JsonSettingsStore(string appDataFolder) : ISettingsStore
    {
        private const string LastSavesFolderName = "LastSavesFolder";

        private readonly string _settingsPath = Path.Combine(appDataFolder, "settings.json");

        public string? LoadLastSavesFolder()
        {
            try
            {
                if (!File.Exists(_settingsPath))
                    return LoadLegacyLastSavesFolder();

                using var json = JsonDocument.Parse(File.ReadAllText(_settingsPath));

                return json.RootElement.ValueKind == JsonValueKind.Object &&
                       json.RootElement.TryGetProperty(LastSavesFolderName, out var value) &&
                       value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                AppLogger.Error("Settings could not be read.", ex);
                return null;
            }
        }

        public void SaveLastSavesFolder(string savesFolderPath)
        {
            try
            {
                Directory.CreateDirectory(appDataFolder);

                using var stream = File.Create(_settingsPath);
                using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

                writer.WriteStartObject();
                writer.WriteString(LastSavesFolderName, savesFolderPath);
                writer.WriteEndObject();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Forgetting the folder is not worth interrupting the user.
                AppLogger.Error("Settings could not be saved.", ex);
            }
        }

        // The WinForms releases wrote one user.config per install location, for example
        // SMB4LeagueImportTool_Path_<hash>\1.0.0.0\user.config. The newest one wins.
        private string? LoadLegacyLastSavesFolder()
        {
            var appData = new DirectoryInfo(appDataFolder);

            if (!appData.Exists)
                return null;

            var configs = appData
                .EnumerateDirectories("SMB4LeagueImportTool_*")
                .SelectMany(d => d.EnumerateDirectories())
                .SelectMany(d => d.EnumerateFiles("user.config"))
                .OrderByDescending(f => f.LastWriteTimeUtc);

            foreach (var config in configs)
            {
                try
                {
                    string? folder = XDocument.Load(config.FullName)
                        .Descendants("setting")
                        .FirstOrDefault(s => (string?)s.Attribute("name") == LastSavesFolderName)
                        ?.Element("value")
                        ?.Value;

                    if (!string.IsNullOrWhiteSpace(folder))
                        return folder;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
                {
                    AppLogger.Error($"Old settings could not be read: {config.FullName}", ex);
                }
            }

            return null;
        }
    }
}
