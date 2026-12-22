using System;
using System.Collections.Generic;
using UnityEngine;

namespace StepVerse
{
    [Serializable]
    public sealed class GameState
    {
        public bool audioMuted, musicEnabled, vibrationMuted, preferSimulatedSteps, hasSimulatedSteps;
        public int profileColor;
        public SavedSensorReading sensorReading = new();
        public int saveVersion;
        public int chestClaimedMask;
        public int chestCoins, chestXp, legacyChestCreditMask, legacyChestCoins;
        public List<ChestReceipt> chestLedger = new();
        public List<ChestReceipt> pendingReveals = new();
        public List<string> itemsEquippedToday = new();
        public WardrobeData wardrobe = new();
        public LeagueData league = new();
        public VaultData vault = new();
        public int pivotMissionClaims;
        public bool pivotMissionBonusClaimed;
        public string dayKey;
        public int todaySteps;
        public int milestoneMask;
        public int inkSpent;
        public int bonusInk;
        public bool squadGoalAwarded;
        public string lastGoalDay;
        public int megaStamps;
        public bool megaStampUsed;
        public int missionClaims;
        public bool missionBonusClaimed;
        public MissionProgress missionProgress = new();
        public long lifetimeXp;
        public long lifetimeSteps;
        public int longestStreak;
        public StreakState streak;
        public StreakState streakAtDayStart;
        public List<string> unlocks = new();
        public List<string> unlocksAtDayStart = new();
        public int debugDayOffset;
        public StepSource source;
    }

    public interface ISaveStore
    {
        GameState Load();
        void Save(GameState state);
    }

    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        private readonly string key;
        public PlayerPrefsSaveStore(string handle, bool legacyUnscoped = false)
        {
            string original = "StepVerse.Save." + handle.ToUpperInvariant();
            key = legacyUnscoped ? original : GuestStore.Scoped(original);
        }

        public GameState Load()
        {
            string json = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(json))
                return new GameState();
            try
            {
                return SaveMigration.Apply(JsonUtility.FromJson<GameState>(json));
            }
            catch (ArgumentException)
            {
                new Logger().Warning("Could not read the local progress save.");
                return new GameState();
            }
        }

        public void Save(GameState state)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }
}
