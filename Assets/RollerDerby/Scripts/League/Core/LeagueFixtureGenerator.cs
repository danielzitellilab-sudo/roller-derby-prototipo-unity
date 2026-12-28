using System;
using System.Collections.Generic;

namespace RollerDerby.League
{
    /// <summary>Single round-robin using the circle method: the first team stays and the rest rotate.</summary>
    public static class LeagueFixtureGenerator
    {
        public static List<LeagueMatch> Generate(IList<string> teamIds)
        {
            int count = teamIds.Count;
            if (count < 2 || count % 2 != 0)
                throw new ArgumentException("La liga necesita una cantidad par de equipos.", nameof(teamIds));

            List<LeagueMatch> matches = new List<LeagueMatch>();
            List<string> circle = new List<string>(teamIds);
            for (int round = 0; round < count - 1; round++)
            {
                for (int i = 0; i < count / 2; i++)
                {
                    string first = circle[i];
                    string second = circle[count - 1 - i];
                    // The fixed team alternates by round and the others by pairing, which keeps venues balanced.
                    bool swap = i == 0 ? round % 2 == 1 : i % 2 == 1;
                    matches.Add(new LeagueMatch
                    {
                        round = round,
                        homeTeamId = swap ? second : first,
                        awayTeamId = swap ? first : second
                    });
                }

                string last = circle[count - 1];
                circle.RemoveAt(count - 1);
                circle.Insert(1, last);
            }
            return matches;
        }
    }
}
