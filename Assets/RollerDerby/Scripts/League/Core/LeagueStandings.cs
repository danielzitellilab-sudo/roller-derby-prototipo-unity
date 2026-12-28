using System.Collections.Generic;

namespace RollerDerby.League
{
    public class LeagueStandingRow
    {
        public string teamId;
        public int position;
        public int played;
        public int won;
        public int drawn;
        public int lost;
        public int passesFor;
        public int passesAgainst;
        public int points;
        internal int drawOrder;
        internal int headToHeadPoints;

        public int Difference => passesFor - passesAgainst;
    }

    /// <summary>
    /// Always derived from the played matches. Order: points, difference, passes for,
    /// head-to-head among the tied teams, and the season's fixed draw.
    /// </summary>
    public static class LeagueStandings
    {
        public static List<LeagueStandingRow> Calculate(LeagueSeason season)
        {
            Dictionary<string, LeagueStandingRow> byId = new Dictionary<string, LeagueStandingRow>();
            List<LeagueStandingRow> rows = new List<LeagueStandingRow>();
            foreach (LeagueTeam team in season.teams)
            {
                LeagueStandingRow row = new LeagueStandingRow { teamId = team.id, drawOrder = team.drawOrder };
                byId[team.id] = row;
                rows.Add(row);
            }

            foreach (LeagueMatch match in season.matches)
            {
                if (!match.played) continue;
                AddResult(byId[match.homeTeamId], match.homePasses, match.awayPasses);
                AddResult(byId[match.awayTeamId], match.awayPasses, match.homePasses);
            }

            rows.Sort(CompareTotals);
            int start = 0;
            while (start < rows.Count)
            {
                int end = start + 1;
                while (end < rows.Count && CompareTotals(rows[start], rows[end]) == 0) end++;
                if (end - start > 1) ResolveTie(rows, start, end - start, season.matches);
                start = end;
            }

            for (int i = 0; i < rows.Count; i++) rows[i].position = i + 1;
            return rows;
        }

        private static void AddResult(LeagueStandingRow row, int passesFor, int passesAgainst)
        {
            row.played++;
            row.passesFor += passesFor;
            row.passesAgainst += passesAgainst;
            row.points += GetPoints(passesFor, passesAgainst);
            if (passesFor > passesAgainst) row.won++;
            else if (passesFor < passesAgainst) row.lost++;
            else row.drawn++;
        }

        private static int GetPoints(int passesFor, int passesAgainst)
        {
            if (passesFor > passesAgainst) return LeagueRules.PointsPerWin;
            return passesFor == passesAgainst ? LeagueRules.PointsPerDraw : LeagueRules.PointsPerLoss;
        }

        private static int CompareTotals(LeagueStandingRow a, LeagueStandingRow b)
        {
            int result = b.points.CompareTo(a.points);
            if (result == 0) result = b.Difference.CompareTo(a.Difference);
            if (result == 0) result = b.passesFor.CompareTo(a.passesFor);
            return result;
        }

        private static void ResolveTie(List<LeagueStandingRow> rows, int start, int count, List<LeagueMatch> matches)
        {
            List<LeagueStandingRow> tied = rows.GetRange(start, count);
            foreach (LeagueMatch match in matches)
            {
                if (!match.played) continue;
                LeagueStandingRow home = tied.Find(r => r.teamId == match.homeTeamId);
                LeagueStandingRow away = tied.Find(r => r.teamId == match.awayTeamId);
                if (home == null || away == null) continue;
                home.headToHeadPoints += GetPoints(match.homePasses, match.awayPasses);
                away.headToHeadPoints += GetPoints(match.awayPasses, match.homePasses);
            }

            tied.Sort((a, b) =>
            {
                int result = b.headToHeadPoints.CompareTo(a.headToHeadPoints);
                return result != 0 ? result : a.drawOrder.CompareTo(b.drawOrder);
            });
            for (int i = 0; i < count; i++) rows[start + i] = tied[i];
        }
    }
}
