using System;

namespace StepVerse
{
    public enum ItemSlot { Head, Face, Body, Feet }
    public enum ItemRarity { Common, Rare, Epic }

    [Serializable]
    public sealed class ChestRule
    {
        public int steps, coins, xp;
        public bool dropsItem;
        public ItemRarity[] poolOrder;
    }

    [Serializable]
    public sealed class PivotConfig
    {
        public int[] worldStageThresholds;
        public ChestRule[] chests;
        public int fallbackCoins;
        public int shopItemCount, commonShopCoins, rareShopCoins;
        public int groupSize, maxRealPerGroup, promoteTop, demoteBottom, dailyLeagueCap;
        public int startingTier, botDailyTargetMin, botDailyTargetMax;
        public string[] tierNames;
        public LevelRule[] levelUnlocks;
        public MissionRule[] missions;
    }
}
