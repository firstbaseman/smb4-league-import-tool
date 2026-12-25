namespace SMB4LeagueImportTool.Services
{
    /// <summary>
    /// Shows modal dialogs. Implementations must be callable from any thread,
    /// because the load pipeline asks its repair question from a worker thread.
    /// </summary>
    public interface IDialogService
    {
        Task ShowAsync(DialogMessage message);

        /// <summary>Asks a Yes/No question. Returns true only for Yes.</summary>
        Task<bool> ConfirmAsync(DialogMessage message);
    }
}
