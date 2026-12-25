namespace SMB4LeagueImportTool.Models
{
    public sealed class LeagueFilenameMismatchInfo
    {
        public string? BackupName { get; set; }
        public bool Conflict { get; set; }
        public string OldName { get; set; } = string.Empty;
        public string CorrectName { get; set; } = string.Empty;
        public string LeagueName { get; set; } = string.Empty;
    }
}
