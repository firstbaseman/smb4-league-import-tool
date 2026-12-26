using SMB4LeagueImportTool.Models;

namespace SMB4LeagueImportTool.Core
{
    /// <summary>
    /// Converts raw registry + scanned league save data into display-ready rows,
    /// including ordering, counts, and the initial registered GUID baseline.
    /// </summary>
    public static class LeagueDisplayBuilder
    {
        public static LeagueDisplayBuildResult Build(
            IReadOnlyDictionary<string, LeagueRowInfo> leagueInfos,
            IReadOnlyList<string> registeredGuids)
        {
            ArgumentNullException.ThrowIfNull(leagueInfos);
            ArgumentNullException.ThrowIfNull(registeredGuids);

            var rows = new List<LeagueRowViewModel>();
            var registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string guid in registeredGuids)
            {
                // Only the first occurrence in master.sav determines the row's position.
                if (!registered.Add(guid))
                    continue;

                if (!leagueInfos.TryGetValue(guid, out var info))
                    info = MissingSave(guid);

                rows.Add(new LeagueRowViewModel(info, isRegistered: true));
            }

            // Unreadable saves are keyed by filename instead of a 32-character GUID.
            foreach (var (key, info) in leagueInfos)
            {
                if (key.Length == 32 && registered.Contains(key))
                    continue;

                rows.Add(new LeagueRowViewModel(info, isRegistered: false));
            }

            var result = new LeagueDisplayBuildResult
            {
                DefaultCount = rows.Count(row => row.IsRegistered && row.IsDefaultLeague),
                CustomCount = rows.Count(row => row.IsCustomLeague),
                FranchiseCount = rows.Count(row => row.IsFranchise),
                InitialRegisteredCount = rows.Count(IsRegisteredLeague)
            };

            // OrderBy is stable. Keep master.sav order within each registered group.
            foreach (var row in rows.OrderBy(DisplayOrder))
            {
                result.RowsInDisplayOrder.Add(row);
                if (IsRegisteredLeague(row) && row.HasValidGuid)
                    result.InitialRegisteredGuids.Add(row.Info.RawGuidHex);
            }

            return result;
        }

        private static bool IsRegisteredLeague(LeagueRowViewModel row) =>
            row.IsRegistered && (row.IsDefaultLeague || row.IsCustomLeague || row.IsFranchise);

        private static int DisplayOrder(LeagueRowViewModel row) =>
            (row.IsRegistered, row.Info.Kind) switch
            {
                (true, LeagueKind.Default) => 0,
                (true, LeagueKind.Custom) => 1,
                (true, LeagueKind.Franchise) => 2,
                (false, LeagueKind.Custom) => 3,
                (false, LeagueKind.Franchise) => 4,
                _ => 5
            };

        private static LeagueRowInfo MissingSave(string guid)
        {
            bool isDefault = LeagueGuidHelper.IsDefaultLeagueGuidRaw(guid);
            return new LeagueRowInfo
            {
                RawGuidHex = guid,
                DisplayGuid = LeagueGuidHelper.ToDisplayGuid(guid),
                Name = isDefault ? "(Default league – save file missing)" : "(Missing save file)",
                Kind = isDefault ? LeagueKind.Default : LeagueKind.Custom
            };
        }
    }
}