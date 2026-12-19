using System;
using System.Collections.Generic;
using UnityEngine;

namespace StepVerse
{
    [Serializable]
    public sealed class GameState
    {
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
        public PlayerPrefsSaveStore(string handle) => key = "StepVerse.Save." + handle.ToUpperInvariant();

        public GameState Load()
        {
            string json = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(json))
                return new GameState();
            try
            {
                return JsonUtility.FromJson<GameState>(json) ?? new GameState();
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
