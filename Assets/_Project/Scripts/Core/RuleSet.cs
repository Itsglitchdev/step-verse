using System;

namespace StepVerse
{
    [Serializable]
    public sealed class MilestoneRule
    {
        public int steps;
        public int ink;
        public bool megaStamp;
    }

    [Serializable]
    public sealed class LevelRule
    {
        public int level;
        public int xp;
        public string[] unlocks;
    }

    [Serializable]
    public sealed class StreakUnlock
    {
        public int days;
        public string unlock;
    }

    [Serializable]
    public sealed class MissionRule
    {
        public string name;
        public int target;
        public int startHour;
        public int endHour;
        public int ink;
        public string description;
    }

    [Serializable]
    public sealed class RuleSet
    {
        public bool parkedFeaturesEnabled;
        public PivotConfig pivot;
        public MissionRule[] ActiveMissions => parkedFeaturesEnabled ? missions : pivot.missions;
        public int dailyGoal;
        public int rewardCap;
        public int stepsPerInk;
        public int stepsPerXp;
        public int dailyGoalXp;
        public int pixelCost;
        public int pixelCooldownSeconds;
        public int stepsPerSecond;
        public int megaStampSize;
        public int megaStampsPerGoal;
        public int basePaletteColors;
        public int canvasSize;
        public BrushRule[] brushes;
        public int squareBrushSize;
        public int squareBrushCost;
        public int glitterBrushCost;
        public int streakInkPerDay;
        public int streakBonusMaxDays;
        public int restTokenInterval;
        public int maxRestTokens;
        public int missionCount;
        public int allMissionsInk;
        public int squadStepsPerMember;
        public int squadMemberSnapshotHour;
        public int squadGoalInk;
        public int maxNotificationsPerDay;
        public bool notificationsEnabledByDefault;
        public int[] simulatedIncrements;

        public MilestoneRule[] milestones;

        public LevelRule[] levels;

        public StreakUnlock[] streakUnlocks;

        public MissionRule[] missions;
    }
}
