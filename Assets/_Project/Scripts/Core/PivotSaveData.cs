using System;
using System.Collections.Generic;

namespace StepVerse
{
    [Serializable]
    public sealed class WardrobeData
    {
        public List<string> owned = new();
        public WardrobeLook equipped = new();
        public int dropsSeedIndex;
        public long equippedAt;
        public List<string> setTitles = new();
        public string equippedTitle;
        public bool glow;
    }

    [Serializable]
    public sealed class WardrobeLook
    {
        public string head, face, body, feet;
    }

    [Serializable]
    public sealed class LeagueData
    {
        public int tier;
        public string weekKey, groupId, lastResult, lastProcessedWeekKey, lastSeenDayKey;
        public bool weekResultPending;
        public int lastSeenReadyMask;
        public List<LeagueDay> days = new();
        public List<string> simulatedDays = new();
        public List<LeagueEntry> lastSeenRows = new();
        public int lastRank, lastSeenRank;
        public long lastSeenSteps;
        public long lastSeenAt;
    }

    [Serializable]
    public sealed class VaultData
    {
        public List<string> claimed = new();
    }

    public static class SaveMigration
    {
        public const int CurrentVersion = 3;
        // Early Bird and Midday Reset retain their original indices.
        private const int SharedMissionBits = (1 << 0) | (1 << 3);

        public static GameState Apply(GameState state, int startingTier = 1)
        {
            state ??= new GameState();
            state.sensorReading ??= new SavedSensorReading();
            state.sensorReading.counter ??= new SensorBaseline();
            state.hasSimulatedSteps |= state.todaySteps > 0 && state.source == StepSource.Simulated;
            state.wardrobe ??= new WardrobeData();
            state.wardrobe.owned ??= new List<string>();
            state.wardrobe.equipped ??= new WardrobeLook();
            state.wardrobe.setTitles ??= new List<string>();
            state.pendingReveals ??= new List<ChestReceipt>();
            state.chestLedger ??= new List<ChestReceipt>();
            state.itemsEquippedToday ??= new List<string>();
            state.league ??= new LeagueData();
            state.league.days ??= new List<LeagueDay>();
            state.league.simulatedDays ??= new List<string>();
            state.league.lastSeenRows ??= new List<LeagueEntry>();
            if (state.league.tier == 0)
                state.league.tier = startingTier;
            state.vault ??= new VaultData();
            state.vault.claimed ??= new List<string>();
            if (state.saveVersion < 2)
            {
                state.chestClaimedMask |= state.milestoneMask;
                state.pivotMissionClaims |= state.missionClaims & SharedMissionBits;
                state.pivotMissionBonusClaimed |= state.missionBonusClaimed;
            }
            if (state.saveVersion < CurrentVersion)
            {
                state.chestClaimedMask |= state.milestoneMask;
                state.legacyChestCreditMask |= state.milestoneMask;
                state.saveVersion = CurrentVersion;
            }
            return state;
        }
    }
}
