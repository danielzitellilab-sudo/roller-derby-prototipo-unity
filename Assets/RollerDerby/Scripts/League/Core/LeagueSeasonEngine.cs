using System.Collections.Generic;

namespace RollerDerby.League
{
    /// <summary>Season lifecycle over the serialized data. It never saves nor grants currency by itself.</summary>
    public static class LeagueSeasonEngine
    {
        public static void StartSeason(LeagueSaveData save, string playerTeamId, IEnumerable<LeagueTeam> teams, int seed)
        {
            LeagueSeason season = new LeagueSeason
            {
                number = save.nextSeasonNumber,
                seed = seed,
                playerTeamId = playerTeamId,
                teams = new List<LeagueTeam>(teams)
            };

            LeagueRandom random = new LeagueRandom(seed);
            random.Shuffle(season.teams);
            List<string> ids = season.teams.ConvertAll(t => t.id);
            season.matches = LeagueFixtureGenerator.Generate(ids);

            // Independent from the fixture order, so the draw does not favour the first team listed.
            random.Shuffle(ids);
            foreach (LeagueTeam team in season.teams) team.drawOrder = ids.IndexOf(team.id);

            save.season = season;
            save.hasSeason = true;
        }

        /// <summary>
        /// Records the player's match, simulates the rest of the round and closes the season after the last one.
        /// Returns false, changing nothing, when there is no pending league match.
        /// </summary>
        public static bool ApplyPlayerResult(LeagueSaveData save, int playerPasses, int rivalPasses, out int prize)
        {
            return ApplyResult(save, playerPasses, rivalPasses, false, out prize);
        }

        /// <summary>Loss for closing the game during a league match. Same effects as a played round.</summary>
        public static bool ApplyForfeit(LeagueSaveData save, out int prize)
        {
            return ApplyResult(save, 0, LeagueRules.ForfeitPassesAgainst, true, out prize);
        }

        public static void AbandonSeason(LeagueSaveData save)
        {
            save.hasSeason = false;
            save.season = new LeagueSeason();
        }

        private static bool ApplyResult(LeagueSaveData save, int playerPasses, int rivalPasses, bool forfeit, out int prize)
        {
            prize = 0;
            if (!save.hasSeason || save.season.finished || !save.season.matchInProgress) return false;

            LeagueSeason season = save.season;
            season.matchInProgress = false;
            foreach (LeagueMatch match in season.GetRound(season.currentRound))
            {
                if (!match.Involves(season.playerTeamId))
                {
                    LeagueMatchSimulator.Simulate(season, match);
                    continue;
                }

                bool playerIsHome = match.homeTeamId == season.playerTeamId;
                match.homePasses = playerIsHome ? playerPasses : rivalPasses;
                match.awayPasses = playerIsHome ? rivalPasses : playerPasses;
                match.forfeit = forfeit;
                match.played = true;
            }

            season.currentRound++;
            season.summaryPending = true;
            if (season.currentRound >= season.RoundCount) prize = FinishSeason(save);
            return true;
        }

        private static int FinishSeason(LeagueSaveData save)
        {
            LeagueSeason season = save.season;
            season.finished = true;
            List<LeagueStandingRow> table = LeagueStandings.Calculate(season);
            LeagueStandingRow player = table.Find(r => r.teamId == season.playerTeamId);
            int prize = LeagueRules.GetPrize(player.position);
            save.history.Add(new LeagueSeasonRecord
            {
                seasonNumber = season.number,
                championTeamId = table[0].teamId,
                playerWasChampion = player.position == 1,
                playerPosition = player.position,
                playerPoints = player.points,
                prize = prize
            });
            save.nextSeasonNumber = season.number + 1;
            return prize;
        }
    }
}
