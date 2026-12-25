using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SMB4LeagueImportTool.Core;

namespace SMB4LeagueImportTool.ViewModels;

public sealed partial class MainWindowViewModel
{
    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial int Filter { get; set; }
    [ObservableProperty] public partial bool DetailsOpen { get; set; } = true;
    [ObservableProperty] public partial IReadOnlyList<LeagueGridRow> VisibleRows { get; private set; } = [];
    [ObservableProperty] public partial string Summary { get; private set; } = "";
    [ObservableProperty] public partial string Totals { get; private set; } = "";
    [ObservableProperty] public partial string EmptyMessage { get; private set; } = "Choose the SMB4 folder containing master.sav.";
    public string LoadCaption => IsDataLoaded ? "Reload" : "Load saves";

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

    private bool _resetting;
    partial void OnFilterChanged(int value) => RefreshView(SelectedRow);
    partial void OnSearchChanged(string value) => RefreshView(SelectedRow);
    partial void OnIsFolderReadyChanged(bool value) => RefreshView(SelectedRow);

    // Filtering only changes the viewport. Saving, validation and undo use every row.
    private void RefreshView(LeagueGridRow? keep = null)
    {
        if (_resetting) return;
        string query = Search.Trim();
        bool Matches(LeagueGridRow row) =>
            (Filter switch { 1 => row.Saved, 2 => !row.Saved, 3 => row.Changed, _ => true }) &&
            (row.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             row.TypeText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             row.Model.Info.SaveFileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             row.DisplayGuid.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             row.Model.Info.RawGuidHex.Contains(query, StringComparison.OrdinalIgnoreCase));

        var visible = Rows.Where(Matches).ToArray();
        if (!VisibleRows.SequenceEqual(visible))
            VisibleRows = visible;
        SelectedRow = keep != null && visible.Contains(keep) ? keep : visible.FirstOrDefault();
        int add = Rows.Count(r => r.Changed && r.IsRegistered);
        int remove = Rows.Count(r => r.Changed && !r.IsRegistered);
        int pending = add + remove;
        int hidden = pending - visible.Count(r => r.Changed);
        Summary = pending == 1 ? "1 pending change" : $"{pending} pending changes";
        if (hidden > 0) Summary += $" · {hidden} hidden";
        Totals = $"{Rows.Count} saves · {Rows.Count(r => r.Saved)} currently registered";
        if (pending > 0) Totals += $" · {add} to register · {remove} to unregister";
        EmptyMessage = visible.Length > 0 ? "" : Rows.Count > 0 ? "No matches. Clear the search or select All saves."
            : IsFolderReady ? "Load saves to view your leagues and franchises."
            : "Choose the SMB4 folder containing master.sav.";
    }

    [RelayCommand]
    private void UndoRow()
    {
        if (IsIdle && SelectedRow is { Changed: true } row) row.IsRegistered = row.Saved;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private Task DiscardAsync() => RunExclusiveAsync(async () =>
    {
        if (!HasUnsavedChanges || !await dialogs.ConfirmAsync(UserMessages.DiscardChanges("restore the saved registrations")))
            return;
        _resetting = true;
        try
        {
            foreach (var row in Rows) row.IsRegistered = row.Saved;
        }
        finally { _resetting = false; }
        RefreshUnsavedChangesState();
    });

    [RelayCommand]
    private Task RevealAsync() => RunExclusiveAsync(async () =>
    {
        if (_savesFolderPath == null || SelectedRow is not { Model.HasSaveFile: true } row) return;
        try { ShellFolderOpener.Reveal(LeagueSaveExporter.GetSourcePath(_savesFolderPath, row.Model.Info)); }
        catch (Exception ex) { await dialogs.ShowAsync(UserMessages.OpenSavesFolderFailed(ex)); }
    });
}
