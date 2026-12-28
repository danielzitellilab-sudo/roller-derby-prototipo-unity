using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RollerDerby.League;
using UnityEngine;

namespace RollerDerby
{
    /// <summary>
    /// Persistent player profile, roster, economy and current match setup.
    /// This service is deliberately separate from the physics and track simulation.
    /// </summary>
    public class RollerDerbyGameRuntime : MonoBehaviour
    {
        public const string BootSceneName = "Boot";
        public const string MenuSceneName = "MainMenu";
        public const string RaceSceneName = "RollerDerbyDemo";
        public const int PackPrice = 120;

        public static RollerDerbyGameRuntime Instance { get; private set; }

        public RollerDerbyDatabase Database { get; private set; }
        public RollerDerbySaveData Save { get; private set; }
        public string CurrentOpponentTeamId { get; private set; }
        public GooglePlayIapService Iap { get; private set; }
        public RollerDerbyAudioManager Audio { get; private set; }
        public LeagueService League { get; private set; }
        public event Action DataChanged;

        private string savePath;
        private System.Random random = new System.Random();
        private bool currentMatchIsLeague;

        public static RollerDerbyGameRuntime Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Roller Derby Persistent Game Data");
            return go.AddComponent<RollerDerbyGameRuntime>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            savePath = Path.Combine(Application.persistentDataPath, "roller_derby_profile.json");
            LoadDatabase();
            LoadSave();
            Iap = GetComponent<GooglePlayIapService>();
            if (Iap == null) Iap = gameObject.AddComponent<GooglePlayIapService>();
            Audio = GetComponent<RollerDerbyAudioManager>();
            if (Audio == null) Audio = gameObject.AddComponent<RollerDerbyAudioManager>();
            Audio.ApplySettings(Save.soundEnabled, Save.musicEnabled);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LoadDatabase()
        {
            TextAsset json = Resources.Load<TextAsset>("RollerDerbyDatabase");
            if (json == null)
            {
                Debug.LogError("No se encontró Resources/RollerDerbyDatabase.json. El menú no puede cargar el catálogo.");
                Database = new RollerDerbyDatabase();
                return;
            }

            try
            {
                Database = JsonUtility.FromJson<RollerDerbyDatabase>(json.text);
                if (Database == null) Database = new RollerDerbyDatabase();
                if (Database.teams == null) Database.teams = new List<DerbyTeamData>();
                if (Database.players == null) Database.players = new List<DerbyPlayerData>();
                ValidateDatabase();
            }
            catch (Exception ex)
            {
                Debug.LogError("Error leyendo RollerDerbyDatabase.json: " + ex.Message);
                Database = new RollerDerbyDatabase();
            }
        }

        private void ValidateDatabase()
        {
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < Database.teams.Count; i++)
            {
                DerbyTeamData team = Database.teams[i];
                if (team == null || string.IsNullOrWhiteSpace(team.id) || !ids.Add(team.id))
                    Debug.LogError("ID de equipo vacío o duplicado en RollerDerbyDatabase.json, índice " + i);
            }

            ids.Clear();
            for (int i = 0; i < Database.players.Count; i++)
            {
                DerbyPlayerData player = Database.players[i];
                if (player == null || string.IsNullOrWhiteSpace(player.id) || !ids.Add(player.id))
                    Debug.LogError("ID de jugadora vacío o duplicado en RollerDerbyDatabase.json, índice " + i);
                if (player == null) continue;
                if (player.stats == null) player.stats = new SkaterStats();
                if (string.IsNullOrWhiteSpace(player.displayName)) player.displayName = player.id;
                if (string.IsNullOrWhiteSpace(player.preferredRole)) player.preferredRole = "Blocker";
                if (string.IsNullOrWhiteSpace(player.archetype)) player.archetype = "Equilibrada";
                if (FindTeam(player.teamId) == null)
                    Debug.LogWarning("La jugadora " + player.displayName + " apunta a un teamId inexistente: " + player.teamId);
            }
        }

        private void LoadSave()
        {
            if (File.Exists(savePath))
            {
                try { Save = JsonUtility.FromJson<RollerDerbySaveData>(File.ReadAllText(savePath)); }
                catch (Exception ex) { Debug.LogWarning("No se pudo leer el guardado; se crea uno nuevo. " + ex.Message); }
            }

            if (Save == null) Save = CreateFreshSave();
            NormalizeSave();
            League = new LeagueService(this);
            // Must run before the save below: closing the game during a league match counts as a loss.
            Save.wheels += League.ResolveInterruptedMatch();
            SaveGame();
        }

        private RollerDerbySaveData CreateFreshSave()
        {
            RollerDerbySaveData fresh = new RollerDerbySaveData();
            fresh.homeTeamId = Database != null && !string.IsNullOrEmpty(Database.homeTeamId) ? Database.homeTeamId : "HOME_CLUB";
            fresh.wheels = 500;
            // The first five are the initial active roster. The following ten are capsule-only.
            for (int i = 1; i <= 5; i++)
            {
                string id = "OWN" + i.ToString("000");
                fresh.ownedPlayerIds.Add(id);
                fresh.startingLineupIds.Add(id);
            }
            return fresh;
        }

        private void NormalizeSave()
        {
            if (Save.ownedPlayerIds == null) Save.ownedPlayerIds = new List<string>();
            if (Save.startingLineupIds == null) Save.startingLineupIds = new List<string>();
            if (Save.reservePlayerIds == null) Save.reservePlayerIds = new List<string>();
            if (Save.upgrades == null) Save.upgrades = new List<PlayerUpgradeData>();
            if (Save.processedIapTransactionIds == null) Save.processedIapTransactionIds = new List<string>();
            if (Save.league == null) Save.league = new LeagueSaveData();
            if (string.IsNullOrEmpty(Save.homeTeamId) || FindTeam(Save.homeTeamId) == null)
                Save.homeTeamId = Database != null && !string.IsNullOrEmpty(Database.homeTeamId) && FindTeam(Database.homeTeamId) != null
                    ? Database.homeTeamId : "HOME_CLUB";

            // Forward-compatible repair: guarantee five valid active slots with the initial players if absent.
            while (Save.startingLineupIds.Count < 5)
            {
                string fallback = "OWN" + (Save.startingLineupIds.Count + 1).ToString("000");
                if (!Save.ownedPlayerIds.Contains(fallback)) Save.ownedPlayerIds.Add(fallback);
                if (!Save.startingLineupIds.Contains(fallback)) Save.startingLineupIds.Add(fallback);
            }
            if (Save.startingLineupIds.Count > 5) Save.startingLineupIds.RemoveRange(5, Save.startingLineupIds.Count - 5);

            for (int i = Save.reservePlayerIds.Count - 1; i >= 0; i--)
            {
                if (!Save.ownedPlayerIds.Contains(Save.reservePlayerIds[i]) || Save.startingLineupIds.Contains(Save.reservePlayerIds[i]))
                    Save.reservePlayerIds.RemoveAt(i);
            }
            for (int i = Save.ownedPlayerIds.Count - 1; i >= 0; i--)
            {
                if (Save.startingLineupIds.Contains(Save.ownedPlayerIds[i])) continue;
                if (!Save.reservePlayerIds.Contains(Save.ownedPlayerIds[i])) Save.reservePlayerIds.Add(Save.ownedPlayerIds[i]);
            }
        }

        public void SaveGame()
        {
            if (Save == null || string.IsNullOrEmpty(savePath)) return;
            try
            {
                string directory = Path.GetDirectoryName(savePath);
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(savePath, JsonUtility.ToJson(Save, true));
            }
            catch (Exception ex) { Debug.LogError("No se pudo guardar el perfil: " + ex.Message); }
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) SaveGame();
        }

        private void OnApplicationQuit() { SaveGame(); }

        public DerbyTeamData FindTeam(string id)
        {
            if (Database == null || Database.teams == null) return null;
            return Database.teams.Find(t => t != null && t.id == id);
        }

        public DerbyPlayerData FindPlayer(string id)
        {
            if (Database == null || Database.players == null) return null;
            return Database.players.Find(p => p != null && p.id == id);
        }

        public List<DerbyPlayerData> GetLineupPlayers()
        {
            List<DerbyPlayerData> result = new List<DerbyPlayerData>();
            for (int i = 0; i < Save.startingLineupIds.Count; i++)
            {
                DerbyPlayerData player = FindPlayer(Save.startingLineupIds[i]);
                if (player != null) result.Add(player);
            }
            return result;
        }

        public List<DerbyPlayerData> GetReservePlayers()
        {
            List<DerbyPlayerData> result = new List<DerbyPlayerData>();
            for (int i = 0; i < Save.reservePlayerIds.Count; i++)
            {
                DerbyPlayerData player = FindPlayer(Save.reservePlayerIds[i]);
                if (player != null) result.Add(player);
            }
            return result;
        }

        public List<DerbyPlayerData> GetPlayersForTeam(string teamId)
        {
            if (Database == null || Database.players == null) return new List<DerbyPlayerData>();
            List<DerbyPlayerData> result = Database.players.Where(p => p != null && p.teamId == teamId)
                .OrderBy(p => p.rosterOrder).ToList();
            return result;
        }

        public SkaterStats GetEffectiveStats(DerbyPlayerData player)
        {
            if (player == null || player.stats == null) return new SkaterStats();
            SkaterStats stats = player.stats.Clone();
            PlayerUpgradeData upgrade = GetUpgradeData(player.id, false);
            if (upgrade != null)
            {
                stats.strength += upgrade.strengthLevel * 0.30f;
                stats.balance += upgrade.strengthLevel * 0.08f;
                stats.maxForwardSpeed += upgrade.speedLevel * 0.18f;
                stats.cruiseForwardSpeed += upgrade.speedLevel * 0.10f;
                stats.depthSpeed += upgrade.agilityLevel * 0.22f;
                stats.steeringAcceleration += upgrade.agilityLevel * 0.55f;
                stats.maxStamina += upgrade.staminaLevel * 8f;
            }
            stats.cruiseForwardSpeed = Mathf.Min(stats.cruiseForwardSpeed, stats.maxForwardSpeed * 0.78f);
            return stats;
        }

        public TeamAverageStats GetTeamAverage(IEnumerable<DerbyPlayerData> players)
        {
            TeamAverageStats average = new TeamAverageStats();
            int count = 0;
            foreach (DerbyPlayerData player in players)
            {
                if (player == null) continue;
                SkaterStats stats = GetEffectiveStats(player);
                average.speed += stats.maxForwardSpeed;
                average.strength += stats.strength;
                average.agility += stats.depthSpeed;
                average.stamina += stats.maxStamina;
                average.balance += stats.balance;
                count++;
            }
            if (count > 0)
            {
                average.speed /= count;
                average.strength /= count;
                average.agility /= count;
                average.stamina /= count;
                average.balance /= count;
            }
            return average;
        }

        public PlayerUpgradeData GetUpgradeData(string playerId, bool create)
        {
            PlayerUpgradeData data = Save.upgrades.Find(u => u != null && u.playerId == playerId);
            if (data == null && create)
            {
                data = new PlayerUpgradeData { playerId = playerId };
                Save.upgrades.Add(data);
            }
            return data;
        }

        public int GetUpgradeLevel(string playerId, PlayerUpgradeType type)
        {
            PlayerUpgradeData data = GetUpgradeData(playerId, false);
            if (data == null) return 0;
            switch (type)
            {
                case PlayerUpgradeType.Strength: return data.strengthLevel;
                case PlayerUpgradeType.Speed: return data.speedLevel;
                case PlayerUpgradeType.Agility: return data.agilityLevel;
                default: return data.staminaLevel;
            }
        }

        public bool TryUpgrade(string playerId, PlayerUpgradeType type, out int cost)
        {
            cost = 0;
            if (!Save.ownedPlayerIds.Contains(playerId)) return false;
            PlayerUpgradeData data = GetUpgradeData(playerId, true);
            int level = GetUpgradeLevel(playerId, type);
            if (level >= 10) return false;
            cost = 75 + level * 40;
            if (Save.wheels < cost) return false;
            Save.wheels -= cost;
            switch (type)
            {
                case PlayerUpgradeType.Strength: data.strengthLevel++; break;
                case PlayerUpgradeType.Speed: data.speedLevel++; break;
                case PlayerUpgradeType.Agility: data.agilityLevel++; break;
                case PlayerUpgradeType.Stamina: data.staminaLevel++; break;
            }
            SaveGame();
            DataChanged?.Invoke();
            return true;
        }

        public bool PromoteReservePlayer(string playerId, int lineupSlot)
        {
            if (lineupSlot < 0 || lineupSlot >= 5 || !Save.reservePlayerIds.Contains(playerId)) return false;
            string outgoing = Save.startingLineupIds[lineupSlot];
            Save.startingLineupIds[lineupSlot] = playerId;
            Save.reservePlayerIds.Remove(playerId);
            if (!string.IsNullOrEmpty(outgoing) && !Save.reservePlayerIds.Contains(outgoing)) Save.reservePlayerIds.Add(outgoing);
            if (!Save.ownedPlayerIds.Contains(playerId)) Save.ownedPlayerIds.Add(playerId);
            SaveGame();
            DataChanged?.Invoke();
            return true;
        }

        public string SelectRandomOpponentTeam()
        {
            List<DerbyTeamData> opponents = Database.teams.Where(t => t != null && t.id != Save.homeTeamId && GetPlayersForTeam(t.id).Count >= 5).ToList();
            if (opponents.Count == 0) return null;
            CurrentOpponentTeamId = opponents[random.Next(opponents.Count)].id;
            return CurrentOpponentTeamId;
        }

        /// <summary>Sets up a friendly match.</summary>
        public void SetOpponentTeam(string teamId)
        {
            CurrentOpponentTeamId = teamId;
            currentMatchIsLeague = false;
        }

        /// <summary>
        /// Sets up the next league match and saves it as started, so closing the game before the end is a loss.
        /// </summary>
        public bool TryBeginLeagueMatch()
        {
            string opponentId = League.NextOpponentId;
            if (string.IsNullOrEmpty(opponentId)) return false;
            CurrentOpponentTeamId = opponentId;
            currentMatchIsLeague = true;
            Save.league.season.matchInProgress = true;
            SaveGame();
            return true;
        }

        public DerbyPlayerData GetMatchPlayer(bool isPlayerTeam, int rosterIndex)
        {
            if (isPlayerTeam)
            {
                if (rosterIndex < 0 || rosterIndex >= Save.startingLineupIds.Count) return null;
                return FindPlayer(Save.startingLineupIds[rosterIndex]);
            }
            if (string.IsNullOrEmpty(CurrentOpponentTeamId)) SelectRandomOpponentTeam();
            List<DerbyPlayerData> players = GetPlayersForTeam(CurrentOpponentTeamId);
            if (rosterIndex < 0 || rosterIndex >= players.Count) return null;
            return players[rosterIndex];
        }

        public Color GetTeamColor(string teamId, Color fallback)
        {
            DerbyTeamData team = FindTeam(teamId);
            Color color;
            return team != null && ColorUtility.TryParseHtmlString(team.primaryColor, out color) ? color : fallback;
        }

        public void SetAudioSettings(bool sound, bool music)
        {
            Save.soundEnabled = sound;
            Save.musicEnabled = music;
            if (Audio != null) Audio.ApplySettings(sound, music);
            SaveGame();
            DataChanged?.Invoke();
        }

        public int OpenPack(out DerbyPlayerData newPlayer, out int wheelReward)
        {
            newPlayer = null;
            wheelReward = 0;
            if (Save.wheels < PackPrice) return -1;
            Save.wheels -= PackPrice;

            List<DerbyPlayerData> available = Database.players.Where(p => p != null && p.id.StartsWith("OWN") &&
                !Save.ownedPlayerIds.Contains(p.id)).OrderBy(p => p.rosterOrder).ToList();
            bool rollPlayer = available.Count > 0 && random.NextDouble() < 0.42;
            if (rollPlayer)
            {
                newPlayer = available[random.Next(available.Count)];
                Save.ownedPlayerIds.Add(newPlayer.id);
                Save.reservePlayerIds.Add(newPlayer.id);
            }
            else
            {
                wheelReward = random.Next(35, 111);
                Save.wheels += wheelReward;
            }

            SaveGame();
            DataChanged?.Invoke();
            return newPlayer != null ? 1 : 0;
        }

        public void GrantPurchasedWheels(int amount)
        {
            GrantPurchasedWheels(amount, null);
        }

        public bool GrantPurchasedWheels(int amount, string transactionId)
        {
            if (amount <= 0) return false;
            if (!string.IsNullOrEmpty(transactionId))
            {
                if (Save.processedIapTransactionIds.Contains(transactionId)) return false;
                Save.processedIapTransactionIds.Add(transactionId);
            }
            Save.wheels += amount;
            SaveGame();
            DataChanged?.Invoke();
            return true;
        }

        public int RegisterMatchResult(int playerPasses, int opponentPasses)
        {
            // The user requested rewards for victories only. Draws and defeats do not award currency.
            int reward = playerPasses > opponentPasses ? 150 : 0;
            Save.wheels += reward;
            if (currentMatchIsLeague)
            {
                // Score, victory reward and season prize are stored by the same save.
                currentMatchIsLeague = false;
                Save.wheels += League.RegisterResult(playerPasses, opponentPasses);
            }
            SaveGame();
            DataChanged?.Invoke();
            return reward;
        }
    }
}
