using System;
using System.Collections.Generic;

namespace StepVerse
{
    [Flags]
    public enum MilestoneSet { None = 0 }

    [Serializable]
    public struct StreakState
    {
        public int count;
        public int restTokens;
    }

    public readonly struct StreakResult
    {
        public StreakState State { get; }
        public int BonusInk { get; }
        public StreakResult(StreakState state, int bonusInk)
        {
            State = state;
            BonusInk = bonusInk;
        }
    }

    public sealed class RewardEngine
    {
        private readonly RuleSet rules;
        public LevelTable Levels { get; }

        public RewardEngine(RuleSet rules)
        {
            this.rules = rules;
            Levels = new LevelTable(rules.levels);
        }

        public int InkFromSteps(int steps) => Rewardable(steps) / rules.stepsPerInk;
        public int XpFromSteps(int steps) => Rewardable(steps) / rules.stepsPerXp;
        public int LevelForXp(long xp) => Levels.ForXp(xp).level;
        public static int InkBalance(int inkFromSteps, int bonuses, int inkSpent) =>
            inkFromSteps + bonuses - inkSpent;

        public static MilestoneSet Bit(int index) => (MilestoneSet)(1u << index);

        public MilestoneSet NewMilestones(int stepsBefore, int stepsAfter, MilestoneSet claimed)
        {
            var earned = MilestoneSet.None;
            for (int i = 0; i < rules.milestones.Length; i++)
            {
                int threshold = rules.milestones[i].steps;
                var bit = Bit(i);
                if (stepsBefore < threshold && stepsAfter >= threshold && (claimed & bit) == 0)
                    earned |= bit;
            }
            return earned;
        }

        public StreakResult ApplyDay(StreakState s, bool goalHit, bool restTokenAvailable)
        {
            if (!goalHit)
            {
                if (restTokenAvailable && s.restTokens > 0)
                    s.restTokens--;
                else
                    s.count = 0;
                return new StreakResult(s, 0);
            }

            s.count++;
            if (s.count % rules.restTokenInterval == 0)
                s.restTokens = Math.Min(s.restTokens + 1, rules.maxRestTokens);
            return new StreakResult(s, rules.streakInkPerDay * Math.Min(s.count, rules.streakBonusMaxDays));
        }

        private int Rewardable(int steps) => Math.Clamp(steps, 0, rules.rewardCap);
    }
}
