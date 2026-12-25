namespace SMB4LeagueImportTool.Services
{
    public enum DialogIcon
    {
        Information,
        Warning,
        Error
    }

    public sealed record DialogMessage(string Text, string Title, DialogIcon Icon, bool DefaultNo = false);
}
