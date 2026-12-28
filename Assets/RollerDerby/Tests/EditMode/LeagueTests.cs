using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RollerDerby.League.Tests
{
    public class LeagueTests
    {
        private const string Player = "HOME_CLUB";

        private static LeagueSaveData CreateSave(int seed = 1234)
        {
            List<LeagueTeam> teams = new List<LeagueTeam> { new LeagueTeam { id = Player } };
            for (int i = 1; i < LeagueRules.TeamCount; i++) teams.Add(new LeagueTeam { id = "T" + i, rating = i * 0.3f - 1f });
            LeagueSaveData save = new LeagueSaveData();
            LeagueSeasonEngine.StartSeason(save, Player, teams, seed);
            return save;
        }

        private static int PlayRound(LeagueSaveData save, int passesFor, int passesAgainst)
        {
            save.season.matchInProgress = true;
            Assert.IsTrue(LeagueSeasonEngine.ApplyPlayerResult(save, passesFor, passesAgainst, out int prize));
            return prize;
        }

        private static LeagueSeason Table(string[] ids, params object[][] results)
        {
            LeagueSeason season = new LeagueSeason();
            // Reverse draw order: alphabetical order can never pass a tie-break test by accident.
            for (int i = 0; i < ids.Length; i++) season.teams.Add(new LeagueTeam { id = ids[i], drawOrder = ids.Length - i });
            foreach (object[] r in results)
                season.matches.Add(new LeagueMatch
                {
                    homeTeamId = (string)r[0], homePasses = (int)r[1], awayPasses = (int)r[2], awayTeamId = (string)r[3], played = true
                });
            return season;
        }

        private static object[] R(string home, int homePasses, int awayPasses, string away)
        {
            return new object[] { home, homePasses, awayPasses, away };
        }

        private static string Order(LeagueSeason season)
        {
            return string.Join("", LeagueStandings.Calculate(season).Select(r => r.teamId));
        }

        [Test]
        public void Fixture_EveryPairMeetsOnce_AndEveryTeamPlaysEachRound()
        {
            LeagueSeason season = CreateSave().season;
            Assert.AreEqual(28, season.matches.Count);
            Assert.AreEqual(7, season.RoundCount);
            for (int round = 0; round < 7; round++)
            {
                List<LeagueMatch> matches = season.GetRound(round);
                Assert.AreEqual(4, matches.Count);
                Assert.AreEqual(8, matches.SelectMany(m => new[] { m.homeTeamId, m.awayTeamId }).Distinct().Count());
            }
            int pairs = season.matches.Select(m => string.CompareOrdinal(m.homeTeamId, m.awayTeamId) < 0
                ? m.homeTeamId + m.awayTeamId : m.awayTeamId + m.homeTeamId).Distinct().Count();
            Assert.AreEqual(28, pairs);
            foreach (LeagueTeam team in season.teams)
                Assert.That(season.matches.Count(m => m.homeTeamId == team.id), Is.InRange(3, 4), team.id);
        }

        [Test]
        public void Standings_CountsPointsAndPasses()
        {
            LeagueStandingRow a = LeagueStandings.Calculate(Table(new[] { "A", "B", "C" },
                R("A", 4, 1, "B"), R("C", 2, 2, "A"))).Find(r => r.teamId == "A");
            Assert.AreEqual(4, a.points);
            Assert.AreEqual(1, a.won);
            Assert.AreEqual(1, a.drawn);
            Assert.AreEqual(0, a.lost);
            Assert.AreEqual(6, a.passesFor);
            Assert.AreEqual(3, a.Difference);
            Assert.AreEqual(1, a.position);
        }

        [Test]
        public void TieBreak_Difference()
        {
            Assert.AreEqual("ABDC", Order(Table(new[] { "A", "B", "C", "D" }, R("A", 4, 0, "C"), R("B", 5, 3, "D"))));
        }

        [Test]
        public void TieBreak_PassesFor()
        {
            Assert.AreEqual("ABCD", Order(Table(new[] { "A", "B", "C", "D" }, R("A", 5, 3, "C"), R("B", 2, 0, "D"))));
        }

        [Test]
        public void TieBreak_HeadToHead()
        {
            // A and B: 3 points, 3-3. A won their match.
            LeagueSeason season = Table(new[] { "A", "B", "C" }, R("A", 2, 1, "B"), R("B", 2, 1, "C"), R("C", 2, 1, "A"));
            season.matches.Add(new LeagueMatch { homeTeamId = "C", awayTeamId = "D", homePasses = 0, awayPasses = 9, played = true });
            season.teams.Add(new LeagueTeam { id = "D" });
            Assert.AreEqual("DABC", Order(season));
        }

        [Test]
        public void TieBreak_ThreeTeams_UsesMiniTable()
        {
            // A, B and C finish with 4 points and 1-1. Among them: A 4 points, B 3, C 1.
            Assert.AreEqual("ABCXYZ", Order(Table(new[] { "A", "B", "C", "X", "Y", "Z" },
                R("A", 1, 0, "B"), R("A", 0, 0, "C"), R("B", 1, 0, "C"),
                R("X", 1, 0, "A"), R("Y", 0, 0, "B"), R("C", 1, 0, "Z"))));
        }

        [Test]
        public void TieBreak_FixedDraw_WhenEverythingElseIsEqual()
        {
            Assert.AreEqual("CBA", Order(Table(new[] { "A", "B", "C" }, R("A", 1, 0, "B"), R("B", 1, 0, "C"), R("C", 1, 0, "A"))));
        }

        [Test]
        public void Simulation_SameSeedSameResults_DifferentSeedDiffers()
        {
            string Play(int seed)
            {
                LeagueSaveData save = CreateSave(seed);
                for (int i = 0; i < 7; i++) PlayRound(save, 3, 2);
                return JsonUtility.ToJson(save);
            }
            Assert.AreEqual(Play(7), Play(7));
            Assert.AreNotEqual(Play(7), Play(8));
        }

        [Test]
        public void Simulation_FavouriteWinsMoreOften_ButNotAlways()
        {
            int favourite = 0, underdog = 0, passes = 0;
            const int count = 2000;
            for (int seed = 0; seed < count; seed++)
            {
                LeagueSeason season = new LeagueSeason { seed = seed };
                season.teams.Add(new LeagueTeam { id = "A", rating = 1f });
                season.teams.Add(new LeagueTeam { id = "B", rating = -1f });
                LeagueMatch match = new LeagueMatch { homeTeamId = "A", awayTeamId = "B" };
                season.matches.Add(match);
                LeagueMatchSimulator.Simulate(season, match);
                if (match.homePasses > match.awayPasses) favourite++;
                if (match.homePasses < match.awayPasses) underdog++;
                passes += match.homePasses + match.awayPasses;
            }
            Debug.Log("Favorito " + favourite + ", sorpresa " + underdog + ", pases por partido " + passes / (float)count);
            Assert.Greater(favourite, underdog * 2);
            Assert.Greater(underdog, count / 20);
        }

        [Test]
        public void Ratings_AreNormalizedAndOrdered()
        {
            List<float[]> reference = new List<float[]>();
            for (int i = 0; i < 50; i++) reference.Add(new[] { 6f + i * 0.01f, 110f + i * 0.2f });
            List<float> ratings = reference.ConvertAll(r => LeagueRatings.Rate(reference, r));
            Assert.AreEqual(0f, ratings.Average(), 0.001f);
            Assert.Less(ratings[0], -1f);
            Assert.Greater(ratings[49], 1f);
        }

        [Test]
        public void Season_WinningEverything_GrantsPrizeOnceAndRecordsHistory()
        {
            LeagueSaveData save = CreateSave();
            for (int i = 0; i < 6; i++) Assert.AreEqual(0, PlayRound(save, 9, 0));
            Assert.IsFalse(save.season.finished);
            Assert.AreEqual(LeagueRules.FirstPlacePrize, PlayRound(save, 9, 0));
            Assert.IsTrue(save.season.finished);
            Assert.IsTrue(save.season.matches.All(m => m.played));

            save.season.matchInProgress = true;
            Assert.IsFalse(LeagueSeasonEngine.ApplyPlayerResult(save, 9, 0, out int prize));
            Assert.AreEqual(0, prize);
            Assert.AreEqual(1, save.history.Count);
            Assert.IsTrue(save.history[0].playerWasChampion);
            Assert.AreEqual(21, save.history[0].playerPoints);
            Assert.AreEqual(2, save.nextSeasonNumber);
        }

        [Test]
        public void Result_IsIgnored_WhenNoMatchIsInProgress()
        {
            LeagueSaveData save = CreateSave();
            PlayRound(save, 3, 1);
            Assert.IsFalse(LeagueSeasonEngine.ApplyPlayerResult(save, 3, 1, out _));
            Assert.AreEqual(1, save.season.currentRound);
        }

        [Test]
        public void Forfeit_IsAThreeNilLoss_AppliedOnce()
        {
            LeagueSaveData save = CreateSave();
            save.season.matchInProgress = true;
            Assert.IsTrue(LeagueSeasonEngine.ApplyForfeit(save, out _));
            Assert.IsFalse(LeagueSeasonEngine.ApplyForfeit(save, out _));

            LeagueMatch match = save.season.GetPlayerMatch(0);
            Assert.IsTrue(match.forfeit);
            Assert.AreEqual(1, save.season.currentRound);
            Assert.AreEqual(4, save.season.matches.Count(m => m.played));
            LeagueStandingRow row = LeagueStandings.Calculate(save.season).Find(r => r.teamId == Player);
            Assert.AreEqual(1, row.lost);
            Assert.AreEqual(-3, row.Difference);
        }

        [Test]
        public void Forfeit_OnLastRound_FinishesSeason()
        {
            LeagueSaveData save = CreateSave();
            for (int i = 0; i < 6; i++) PlayRound(save, 9, 0);
            save.season.matchInProgress = true;
            Assert.IsTrue(LeagueSeasonEngine.ApplyForfeit(save, out int prize));
            Assert.IsTrue(save.season.finished);
            Assert.AreEqual(prize, save.history.Single().prize);
        }

        [Test]
        public void Abandon_KeepsHistoryAndReusesNumber()
        {
            LeagueSaveData save = CreateSave();
            PlayRound(save, 1, 0);
            LeagueSeasonEngine.AbandonSeason(save);
            Assert.IsFalse(save.hasSeason);
            Assert.AreEqual(0, save.history.Count);
            Assert.AreEqual(1, save.nextSeasonNumber);
        }

        [Test]
        public void Save_SurvivesJsonRoundTrip()
        {
            LeagueSaveData save = CreateSave();
            PlayRound(save, 4, 2);
            save.season.matchInProgress = true;
            string json = JsonUtility.ToJson(save);
            LeagueSaveData loaded = JsonUtility.FromJson<LeagueSaveData>(json);
            Assert.AreEqual(json, JsonUtility.ToJson(loaded));
            Assert.IsTrue(LeagueSeasonEngine.ApplyForfeit(loaded, out _));
        }

        [System.Serializable]
        private class ProfileStub
        {
            public int wheels;
            public LeagueSaveData league = new LeagueSaveData();
        }

        [Test]
        public void OldProfile_WithoutLeague_LoadsAsNoSeason()
        {
            ProfileStub profile = JsonUtility.FromJson<ProfileStub>("{\"wheels\":320}");
            Assert.AreEqual(320, profile.wheels);
            Assert.IsNotNull(profile.league);
            Assert.IsFalse(profile.league.hasSeason);
            Assert.AreEqual(1, profile.league.nextSeasonNumber);
        }
    }
}
