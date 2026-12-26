using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool.ViewModels;

public sealed partial class MainWindowViewModel
{
    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSearch), nameof(EmptyMessage))]
    public partial int Filter { get; set; }
    [ObservableProperty] public partial bool DetailsOpen { get; set; } = true;
    [ObservableProperty] public partial IReadOnlyList<LeagueGridRow> VisibleRows { get; private set; } = [];
    [ObservableProperty] public partial string Summary { get; private set; } = "";
    [ObservableProperty] public partial string Totals { get; private set; } = "";
    [ObservableProperty] public partial bool NoMatches { get; private set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MissingAction))]
    [NotifyPropertyChangedFor(nameof(CanSearch))]
    public partial bool ShowMissingOnly { get; private set; }

    // Keep the search intact when temporarily showing every pending or missing save.
    public bool CanSearch => !ShowMissingOnly && Filter != PendingChangesTab;
    public string EmptyMessage => Filter == PendingChangesTab ? "No pending changes" : "No matching saves";
    public string MissingAction => ShowMissingOnly ? "Back to results" : "Show missing";
    [ObservableProperty] public partial string MissingMessage { get; private set; } = "";
    [ObservableProperty] public partial bool HasMissingFiles { get; private set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string Notice { get; private set; } = "";

    public bool HasNotice => Notice.Length > 0;

    public void AnnounceCopy(string message) => Notice = message;

    private LeagueGridRow? _beforeMissing;

    [RelayCommand]
    private void ToggleMissing()
    {
        if (!ShowMissingOnly)
            _beforeMissing = SelectedRow;

        ShowMissingOnly = !ShowMissingOnly;
        RefreshView(ShowMissingOnly ? null : _beforeMissing);
        if (!ShowMissingOnly)
            _beforeMissing = null;
    }

    [RelayCommand]
    private void DismissNotice() => Notice = "";

    [RelayCommand]
    private void ClearFilters()
    {
        Search = string.Empty;
        Filter = AllSavesTab;
    }

    [ObservableProperty] public partial bool? NameAscending { get; private set; }

    [RelayCommand]
    private void SortByName()
    {
        IsSortedAscending = null;
        NameAscending = NameAscending != true;
        Rows = NameAscending == true
            ? [.. Rows.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)]
            : [.. Rows.OrderByDescending(r => r.Name, StringComparer.OrdinalIgnoreCase)];
        RefreshView(SelectedRow);
    }

    // TabStrip.SelectedIndex follows the tab order in MainWindow.axaml.
    private const int AllSavesTab = 0;
    private const int RegisteredTab = 1;
    private const int UnregisteredTab = 2;
    private const int PendingChangesTab = 3;

    private bool _restoringRegistrations;

    partial void OnFilterChanged(int value) => RefreshView(SelectedRow);
    partial void OnSearchChanged(string value) => RefreshView(SelectedRow);
    partial void OnIsFolderReadyChanged(bool value) => RefreshView(SelectedRow);

    // Filtering only changes the viewport. Saving, validation and undo use every row.
    private void RefreshView(LeagueGridRow? keep = null)
    {
        if (_restoringRegistrations)
            return;

        string query = CanSearch ? Search.Trim() : string.Empty;
        // Temporarily reveal missing entries without destroying the previous search or tab.
        var visible = ShowMissingOnly
            ? Rows.Where(row => row.Missing).ToArray()
            : Rows.Where(row => MatchesFilter(row) && MatchesSearch(row, query)).ToArray();

        // Replacing the collection also resets the table selection.
        if (!VisibleRows.SequenceEqual(visible))
            VisibleRows = visible;

        SelectedRow = keep != null && visible.Contains(keep) ? keep : visible.FirstOrDefault();
        UpdateCounts(visible);
        NoMatches = visible.Length == 0 && Rows.Count > 0;
    }

    // Registered and Unregistered show the state on disk until the user saves.
    private bool MatchesFilter(LeagueGridRow row) => Filter switch
    {
        RegisteredTab => row.Saved,
        UnregisteredTab => !row.Saved,
        PendingChangesTab => row.Changed,
        _ => true
    };

    private static bool MatchesSearch(LeagueGridRow row, string query)
    {
        if (query.Length == 0)
            return true;

        const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
        var info = row.Model.Info;
        return row.Name.Contains(query, comparison)
            || row.TypeText.Contains(query, comparison)
            || info.SaveFileName.Contains(query, comparison)
            || row.DisplayGuid.Contains(query, comparison)
            || info.RawGuidHex.Contains(query, comparison);
    }

    private void UpdateCounts(LeagueGridRow[] visible)
    {
        int missing = Rows.Count(row => row.Missing);
        bool blocked = Rows.Any(row => row.Model.IsMissingNonDefaultSave && row.IsRegistered);
        HasMissingFiles = missing > 0;
        string files = missing == 1 ? "1 missing file" : $"{missing} missing files";
        MissingMessage = blocked
            ? $"{files} · Restore and reload, or uncheck missing entries to save."
            : $"{files} · Restore and reload to use the missing saves.";

        int toRegister = Rows.Count(row => row.Changed && row.IsRegistered);
        int toUnregister = Rows.Count(row => row.Changed && !row.IsRegistered);
        int pending = toRegister + toUnregister;
        int hidden = pending - visible.Count(row => row.Changed);

        string summary = pending == 1 ? "1 pending change" : $"{pending} pending changes";
        Summary = hidden > 0 ? $"{summary} · {hidden} hidden" : summary;

        string totals = $"{Rows.Count} saves · {Rows.Count(row => row.Saved)} currently registered";
        if (toRegister > 0)
            totals += $" · {toRegister} to register";
        if (toUnregister > 0)
            totals += $" · {toUnregister} to unregister";
        Totals = totals;
    }

    [RelayCommand]
    private void UndoRow()
    {
        if (IsIdle && SelectedRow is { Changed: true } row)
            row.IsRegistered = row.Saved;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private Task DiscardAsync() => RunExclusiveAsync(async () =>
    {
        if (!HasUnsavedChanges || !await dialogs.ConfirmAsync(UserMessages.DiscardChanges()))
            return;

        // Restore the whole batch before recalculating the visible rows and pending counts.
        _restoringRegistrations = true;
        try
        {
            foreach (var row in Rows)
                row.IsRegistered = row.Saved;
        }
        finally
        {
            _restoringRegistrations = false;
        }

        RefreshUnsavedChangesState();
    });

    [RelayCommand]
    private Task RevealAsync() => RunExclusiveAsync(async () =>
    {
        if (_savesFolderPath == null || SelectedRow is not { Model.HasSaveFile: true } row)
            return;

        try
        {
            string path = LeagueSaveExporter.GetSourcePath(_savesFolderPath, row.Model.Info);
            ShellFolderOpener.Reveal(path);
        }
        catch (Exception ex)
        {
            await dialogs.ShowAsync(UserMessages.OpenSavesFolderFailed(ex));
        }
    });
}
