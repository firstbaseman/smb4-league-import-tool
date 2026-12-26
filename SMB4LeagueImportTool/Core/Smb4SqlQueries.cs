namespace SMB4LeagueImportTool.Core
{
    public static class Smb4SqlQueries
    {
        public const string ReadRegisteredLeagueGuids =
            "SELECT HEX(GUID), isMissing FROM t_league_savedatas ORDER BY rowid";

        public const string DeleteRegisteredLeagueGuids =
            "DELETE FROM t_league_savedatas;";

        public const string InsertRegisteredLeagueGuid =
            "INSERT INTO t_league_savedatas (GUID, isMissing) VALUES (@guid, 0);";

        public const string ReadLeagueGuidAndName =
            "SELECT HEX(GUID), name FROM t_Leagues LIMIT 1";

        // Count league memberships, excluding teams outside this league and duplicate assignments.
        public const string ReadLeagueStructure = """
            SELECT COUNT(DISTINCT membership.teamGUID),
                   COUNT(DISTINCT division.GUID),
                   COUNT(DISTINCT conference.GUID)
            FROM t_conferences AS conference
            LEFT JOIN t_divisions AS division ON division.conferenceGUID = conference.GUID
            LEFT JOIN t_division_teams AS membership ON membership.divisionGUID = division.GUID
            WHERE conference.leagueGUID = @leagueGuid
            HAVING COUNT(DISTINCT conference.GUID) > 0
            """;

        public const string DetectFranchiseSave =
            "SELECT 1 FROM t_franchise LIMIT 1";
    }
}