namespace SMB4LeagueImportTool.Core
{
    public sealed class Smb4GameProcessInfo(
        string processName,
        int processId)
    {
        public string ProcessName { get; } = processName;

        public int ProcessId { get; } = processId;

        public string DisplayText =>
            $"{Smb4SaveConstants.GameExecutableFileName} (PID {ProcessId})";
    }
}