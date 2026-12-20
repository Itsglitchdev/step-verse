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
        public string weekKey, groupId, lastResult;
        public int lastRank, lastSeenRank;
        public int lastSeenSteps;
        public long lastSeenAt;
    }

    [Serializable]
    public sealed class VaultData
    {
        public List<string> claimed = new();
    }

    public static class SaveMigration
    {
        public const int CurrentVersion = 2;
        // Early Bird and Midday Reset retain their original indices.
        private const int SharedMissionBits = (1 << 0) | (1 << 3);

        public static GameState Apply(GameState state, int startingTier = 1)
        {
            state ??= new GameState();
            state.wardrobe ??= new WardrobeData();
            state.wardrobe.owned ??= new List<string>();
            state.wardrobe.equipped ??= new WardrobeLook();
            state.league ??= new LeagueData();
            if (state.league.tier == 0)
                state.league.tier = startingTier;
            state.vault ??= new VaultData();
            state.vault.claimed ??= new List<string>();
            if (state.saveVersion < CurrentVersion)
            {
                state.chestClaimedMask |= state.milestoneMask;
                state.pivotMissionClaims |= state.missionClaims & SharedMissionBits;
                state.pivotMissionBonusClaimed |= state.missionBonusClaimed;
                state.saveVersion = CurrentVersion;
            }
            return state;
        }
    }
}
