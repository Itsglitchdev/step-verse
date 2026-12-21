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
        [UnityEngine.SerializeField] private int nameMin = 3, nameMax = 12, tagAttempts = 12;
        public int welcomeMinName => nameMin;
        public int welcomeMaxName => nameMax;
        public int welcomeTagAttempts => tagAttempts;
        [UnityEngine.SerializeField] private float loginTimeout = 4;
        public float welcomeTimeout => loginTimeout;
        [UnityEngine.SerializeField] private string[] blockedNames = { "fuck", "shit", "bitch", "cunt" };
        public string[] welcomeBlocked => blockedNames;
        public string[] stageBanners;
        public float worldTransitionSeconds, worldPulseRate, gremlinJump, gremlinBob, gremlinSquash;
        public float worldShakeFrequency, worldShakeDistance, chestShakeSeconds, chestShakeFrequency, chestShakeAngle;
        public float stepCountSeconds;
        public float chestBeatSeconds, chestRevealStepSeconds;
        public int chestShakeBeats;
        public int stageBurstCount, goldenBurstCount;
        public ChestRule[] chests;
        public int fallbackCoins;
        public int shopItemCount, commonShopCoins, rareShopCoins;
        public int groupSize, maxRealPerGroup, promoteTop, demoteBottom, dailyLeagueCap;
        public int startingTier, botDailyTargetMin, botDailyTargetMax;
        public string[] tierNames, botNames;
        public int[] botColors;
        public int botEarlyStart, botEarlyEnd, botLateStart, botLateEnd;
        public float botRestFraction, leagueRefreshSeconds, leagueToastSeconds, leagueRevealSeconds, debugAutowalkSeconds;
        public int leagueGroupReadLimit, leagueJoinAttempts, leagueBotRosterSize, minStepsForReveal, revealNameLimit;
        public int debugResumeSteps, debugLeagueIncrement;
        public int androidStepSensorType, androidPermissionApi, androidPermanentDenials;
        public float androidSampleTimeoutSeconds;
        public LevelRule[] levelUnlocks;
        public MissionRule[] missions;
    }
}
