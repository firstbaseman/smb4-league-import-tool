using CommunityToolkit.Mvvm.ComponentModel;
using SMB4LeagueImportTool.Core;
using SMB4LeagueImportTool.Models;

namespace SMB4LeagueImportTool.ViewModels
{
    /// <summary>One league/franchise row, with its editable Registered checkbox.</summary>
    public sealed partial class LeagueGridRow : ObservableObject
    {
        private readonly Action? _registrationChanged;

        public LeagueGridRow(LeagueRowViewModel model, Action registrationChanged)
        {
            Model = model;
            Saved = IsRegistered = model.IsRegistered;

            // Assigned last so the initial value does not count as a change.
            _registrationChanged = registrationChanged;
        }

        public LeagueRowViewModel Model { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AccessibleName))]
        [NotifyPropertyChangedFor(nameof(Changed), nameof(Guidance), nameof(Status), nameof(Positive), nameof(Warning))]
        public partial bool IsRegistered { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Changed), nameof(Guidance), nameof(Status), nameof(Current), nameof(Positive), nameof(Warning), nameof(CanToggleRegistration))]
        [NotifyPropertyChangedFor(nameof(AccessibleName))]
        public partial bool Saved { get; internal set; }

        public bool Changed => IsRegistered != Saved;
        public bool Missing => !Model.HasSaveFile;
        public bool Unreadable => !LeagueGuidHelper.IsValidRawGuidHex(Model.Info.RawGuidHex);
        public bool Locked => IsDefaultLeague && !Missing;
        public bool Warning => Missing || Unreadable || (Changed && !IsRegistered);
        public bool Positive => !Warning && !Changed && IsRegistered && !Locked;
        public string Current => Saved ? "Registered" : "Unregistered";
        public string Status => Changed ? (IsRegistered ? "Pending registration" : "Pending removal")
            : Missing ? "Missing file" : Unreadable ? "Unreadable" : Locked ? "Locked" : Current;
        public string Guidance => Changed && !Missing
            ? (IsRegistered ? "Save changes to add this to SMB4." : "Saving removes this entry from SMB4. The file stays on disk.")
            : Missing ? (IsDefaultLeague ? "Restore the default save and reload." : "Restore the file and reload, or uncheck Registered to remove the missing entry.")
            : Unreadable ? "Replace this unreadable save and reload."
            : Locked ? "Default league registration is locked."
            : Saved ? "Uncheck to remove this entry from SMB4. The file stays on disk."
            : "Check to register this save in SMB4.";
        public string Description => Model.IsFranchise ? "Franchise" : TypeText + " league";

        public string StructureSummary => Model.Info.Structure is { } counts
            ? string.Join("  ·  ", CountLabel(counts.Teams, "team"),
                CountLabel(counts.Divisions, "division"), CountLabel(counts.Conferences, "conference"))
            : string.Empty;

        private static string CountLabel(int count, string label) =>
            count == 1 ? $"1\u00a0{label}" : $"{count}\u00a0{label}s";

        public string TypeText => Model.Info.Kind.ToDisplayText();

        public string Name => Model.Info.Name;

        public string DisplayGuid => Model.Info.DisplayGuid;
        public string ShortId => DisplayGuid.Length > 6 ? "…" + DisplayGuid[^6..] : DisplayGuid;

        public bool IsDefaultLeague => Model.IsDefaultLeague;

        /// <summary>Default leagues are locked. Without a valid GUID there is nothing to register.</summary>
        public bool CanToggleRegistration =>
            !IsDefaultLeague && !Unreadable && (!Missing || Saved);

        public string CheckboxName => $"Include {Name} in SMB4";

        /// <summary>The row describes the saved state separately from pending edits.</summary>
        public string AccessibleName
        {
            get
            {
                string description = $"{Name}, {TypeText}, {Current} on disk";
                if (Missing) description += ", missing file";
                if (Unreadable) description += ", unreadable";
                if (Locked) description += ", locked";
                return Changed ? $"{description}, pending: {Status}" : description;
            }
        }

        /// <summary>Visible cells separated by tabs, as the WinForms grid copied them.</summary>
        public string ClipboardText =>
            string.Join('\t', IsRegistered, TypeText, Name, DisplayGuid);

        partial void OnIsRegisteredChanged(bool value) => _registrationChanged?.Invoke();
    }
}
