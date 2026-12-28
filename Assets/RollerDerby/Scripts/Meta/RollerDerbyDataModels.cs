using System;
using System.Collections.Generic;
using RollerDerby.League;

namespace RollerDerby
{
    [Serializable]
    public class RollerDerbyDatabase
    {
        public int schemaVersion = 1;
        public string homeTeamId = "HOME_CLUB";
        public List<DerbyTeamData> teams = new List<DerbyTeamData>();
        public List<DerbyPlayerData> players = new List<DerbyPlayerData>();
    }

    /// <summary>Team identity is independent from players. Players point to a team through teamId.</summary>
    [Serializable]
    public class DerbyTeamData
    {
        public string id;
        public string name;
        public string city;
        public string logoText;
        public string primaryColor;
        public string secondaryColor;
        public string description;
    }

    /// <summary>Player records live in one flat collection and can change teamId without being moved between team objects.</summary>
    [Serializable]
    public class DerbyPlayerData
    {
        public string id;
        public string displayName;
        public string teamId;
        public string preferredRole;
        public string archetype;
        public int jerseyNumber;
        public int rosterOrder;
        public int portraitSeed;
        public string cardArtKey;
        public SkaterStats stats = new SkaterStats();
    }

    [Serializable]
    public class RollerDerbySaveData
    {
        public int schemaVersion = 1;
        public int wheels = 500;
        public string homeTeamId = "HOME_CLUB";
        public List<string> ownedPlayerIds = new List<string>();
        public List<string> startingLineupIds = new List<string>();
        public List<string> reservePlayerIds = new List<string>();
        public List<PlayerUpgradeData> upgrades = new List<PlayerUpgradeData>();
        // Local transaction IDs prevent a redelivered pending consumable from granting twice on this device.
        public List<string> processedIapTransactionIds = new List<string>();
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public LeagueSaveData league = new LeagueSaveData();
    }

    [Serializable]
    public class PlayerUpgradeData
    {
        public string playerId;
        public int strengthLevel;
        public int speedLevel;
        public int agilityLevel;
        public int staminaLevel;
    }

    public enum PlayerUpgradeType
    {
        Strength,
        Speed,
        Agility,
        Stamina
    }

    public struct TeamAverageStats
    {
        public float speed;
        public float strength;
        public float agility;
        public float stamina;
        public float balance;

        public override string ToString()
        {
            return "VEL " + speed.ToString("0.0") + "   FUE " + strength.ToString("0.0") +
                   "   AGI " + agility.ToString("0.0") + "   RES " + stamina.ToString("0") +
                   "   EQ " + balance.ToString("0.0");
        }
    }
}
