using System.Collections.Generic;
using System.Linq;
using RollerDerby.League;

namespace RollerDerby
{
    /// <summary>
    /// Connects the league rules with the team catalogue and the player profile.
    /// Results are saved by RollerDerbyGameRuntime together with the wheels they award.
    /// </summary>
    public class LeagueService
    {
        private readonly RollerDerbyGameRuntime runtime;

        public LeagueService(RollerDerbyGameRuntime owner) { runtime = owner; }

        private LeagueSaveData Data => runtime.Save.league;

        public bool HasSeason => Data.hasSeason;
        public LeagueSeason Season => Data.hasSeason ? Data.season : null;
        public int NextSeasonNumber => Data.nextSeasonNumber;
        public IReadOnlyList<LeagueSeasonRecord> History => Data.history;
        public bool SummaryPending => Data.hasSeason && Data.season.summaryPending;

        public LeagueMatch NextMatch =>
            Data.hasSeason && !Data.season.finished ? Data.season.GetPlayerMatch(Data.season.currentRound) : null;

        public string NextOpponentId
        {
            get
            {
                LeagueMatch match = NextMatch;
                return match != null ? match.GetRival(Data.season.playerTeamId) : null;
            }
        }

        public List<LeagueStandingRow> GetStandings() { return LeagueStandings.Calculate(Data.season); }

        /// <summary>Starts a season against random teams. Replaces a finished one, never one in progress.</summary>
        public bool TryStartSeason()
        {
            if (Data.hasSeason && !Data.season.finished) return false;

            string homeId = runtime.Save.homeTeamId;
            List<string> rivals = runtime.Database.teams
                .Where(t => t != null && t.id != homeId && runtime.GetPlayersForTeam(t.id).Count >= 5)
                .Select(t => t.id).ToList();
            if (rivals.Count < LeagueRules.TeamCount - 1) return false;

            int seed = System.Guid.NewGuid().GetHashCode();
            List<float[]> reference = rivals.ConvertAll(id => GetStats(runtime.GetPlayersForTeam(id).Take(5)));
            List<LeagueTeam> candidates = new List<LeagueTeam>();
            for (int i = 0; i < rivals.Count; i++)
                candidates.Add(new LeagueTeam { id = rivals[i], rating = LeagueRatings.Rate(reference, reference[i]) });
            new LeagueRandom(seed, -1).Shuffle(candidates);

            // The player's matches are never simulated, so that rating is only informative.
            List<LeagueTeam> teams = candidates.Take(LeagueRules.TeamCount - 1).ToList();
            teams.Add(new LeagueTeam { id = homeId, rating = LeagueRatings.Rate(reference, GetStats(runtime.GetLineupPlayers())) });
            LeagueSeasonEngine.StartSeason(Data, homeId, teams, seed);
            runtime.SaveGame();
            return true;
        }

        public void AbandonSeason()
        {
            LeagueSeasonEngine.AbandonSeason(Data);
            runtime.SaveGame();
        }

        public void AcknowledgeSummary()
        {
            Data.season.summaryPending = false;
            runtime.SaveGame();
        }

        /// <summary>Returns the season prize, if this match closed the season. The caller grants and saves it.</summary>
        public int RegisterResult(int playerPasses, int rivalPasses)
        {
            LeagueSeasonEngine.ApplyPlayerResult(Data, playerPasses, rivalPasses, out int prize);
            return prize;
        }

        /// <summary>Counts a league match that was closed before the end as a loss. The caller grants and saves the prize.</summary>
        public int ResolveInterruptedMatch()
        {
            LeagueSeasonEngine.ApplyForfeit(Data, out int prize);
            return prize;
        }

        private float[] GetStats(IEnumerable<DerbyPlayerData> players)
        {
            TeamAverageStats average = runtime.GetTeamAverage(players);
            return new[] { average.speed, average.strength, average.agility, average.stamina, average.balance };
        }
    }
}
