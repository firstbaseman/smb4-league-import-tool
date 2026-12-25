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
        [NotifyPropertyChangedFor(nameof(Changed), nameof(Status), nameof(Positive), nameof(Warning))]
        public partial bool IsRegistered { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Changed), nameof(Status), nameof(Current), nameof(Positive), nameof(Warning), nameof(CanToggleRegistration))]
        public partial bool Saved { get; internal set; }

        public bool Changed => IsRegistered != Saved;
        public bool Missing => !Model.HasSaveFile;
        public bool Unreadable => !LeagueGuidHelper.IsValidRawGuidHex(Model.Info.RawGuidHex);
        public bool Locked => IsDefaultLeague && !Missing;
        public bool Warning => Missing || Unreadable || (Changed && !IsRegistered);
        public bool Positive => !Warning && !Changed && IsRegistered && !Locked;
        public string Current => Saved ? "Registered" : "Unregistered";
        public string Status => Changed ? (IsRegistered ? "Will register" : "Will unregister")
            : Missing ? "Missing file" : Unreadable ? "Unreadable" : Locked ? "Locked" : Current;
        public string Guidance => Missing ? "Restore the file and reload to enable export."
            : Unreadable ? "Replace this unreadable save and reload."
            : Locked ? "Default league registration is locked." : "Check or uncheck to stage a change.";
        public string Description => Model.IsFranchise ? "Franchise" : TypeText + " league";

        public string TypeText => Model.Info.Kind.ToDisplayText();

        public string Name => Model.Info.Name;

        public string DisplayGuid => Model.Info.DisplayGuid;

        public bool IsDefaultLeague => Model.IsDefaultLeague;

        /// <summary>Default leagues are locked. Without a valid GUID there is nothing to register.</summary>
        public bool CanToggleRegistration =>
            !IsDefaultLeague && !Unreadable && (!Missing || Saved);

        /// <summary>What a screen reader announces for the row.</summary>
        public string AccessibleName =>
            $"{Name}, {TypeText}, {(IsRegistered ? "registered" : "not registered")}";

        /// <summary>Visible cells separated by tabs, as the WinForms grid copied them.</summary>
        public string ClipboardText =>
            string.Join('\t', IsRegistered, TypeText, Name, DisplayGuid);

        partial void OnIsRegisteredChanged(bool value) => _registrationChanged?.Invoke();
    }
}
