using System;
using System.Collections.Generic;

namespace RollerDerby.League
{
    /// <summary>Serialized inside the player profile. JsonUtility cannot store null objects, hence hasSeason.</summary>
    [Serializable]
    public class LeagueSaveData
    {
        public bool hasSeason;
        public int nextSeasonNumber = 1;
        public LeagueSeason season = new LeagueSeason();
        public List<LeagueSeasonRecord> history = new List<LeagueSeasonRecord>();
    }

    [Serializable]
    public class LeagueSeason
    {
        public int number;
        public int seed;
        public string playerTeamId;
        /// <summary>Zero-based next round to play. Equals the round count once the season is finished.</summary>
        public int currentRound;
        public bool finished;
        public bool summaryPending;
        /// <summary>Saved before loading the match. Still set on the next launch means the match was closed.</summary>
        public bool matchInProgress;
        public List<LeagueTeam> teams = new List<LeagueTeam>();
        public List<LeagueMatch> matches = new List<LeagueMatch>();

        public int RoundCount => teams.Count - 1;

        public List<LeagueMatch> GetRound(int round)
        {
            return matches.FindAll(m => m.round == round);
        }

        public LeagueMatch GetPlayerMatch(int round)
        {
            return matches.Find(m => m.round == round && m.Involves(playerTeamId));
        }
    }

    [Serializable]
    public class LeagueTeam
    {
        public string id;
        public float rating;
        /// <summary>Random but fixed for the season: last tie-break criterion.</summary>
        public int drawOrder;
    }

    [Serializable]
    public class LeagueMatch
    {
        public int round;
        public string homeTeamId;
        public string awayTeamId;
        public int homePasses;
        public int awayPasses;
        public bool played;
        public bool forfeit;

        public bool Involves(string teamId) { return homeTeamId == teamId || awayTeamId == teamId; }
        public string GetRival(string teamId) { return homeTeamId == teamId ? awayTeamId : homeTeamId; }
    }

    [Serializable]
    public class LeagueSeasonRecord
    {
        public int seasonNumber;
        public string championTeamId;
        public bool playerWasChampion;
        public int playerPosition;
        public int playerPoints;
        public int prize;
    }
}
