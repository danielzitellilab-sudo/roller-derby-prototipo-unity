using System;

namespace RollerDerby.League
{
    /// <summary>Score-only simulation. The same season seed and match index always give the same result.</summary>
    public static class LeagueMatchSimulator
    {
        public static void Simulate(LeagueSeason season, LeagueMatch match)
        {
            LeagueTeam home = season.teams.Find(t => t.id == match.homeTeamId);
            LeagueTeam away = season.teams.Find(t => t.id == match.awayTeamId);
            // Stream 0 belongs to the season draw.
            LeagueRandom random = new LeagueRandom(season.seed, season.matches.IndexOf(match) + 1);
            double tilt = LeagueRules.SimulatedRatingWeight * (home.rating - away.rating);
            match.homePasses = RollPasses(random, tilt);
            match.awayPasses = RollPasses(random, -tilt);
            match.played = true;
        }

        private static int RollPasses(LeagueRandom random, double tilt)
        {
            int passes = random.NextPoisson(LeagueRules.SimulatedBasePasses * Math.Exp(tilt));
            return Math.Min(passes, LeagueRules.SimulatedMaxPasses);
        }
    }
}
