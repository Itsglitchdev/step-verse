using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace StepVerse
{
    [Serializable]
    public sealed class MissionProgress
    {
        public int earlySteps;
        public int middaySteps;
        public int pixels;
        public int chestsOpened, newItemsEquipped, rivalsBeaten;
        public List<int> colors = new();

        public MissionProgress WithPixels(IEnumerable<int> painted)
        {
            var next = new MissionProgress
            {
                earlySteps = earlySteps, middaySteps = middaySteps, pixels = pixels,
                chestsOpened = chestsOpened, newItemsEquipped = newItemsEquipped, rivalsBeaten = rivalsBeaten,
                colors = colors == null ? new List<int>() : new List<int>(colors)
            };
            foreach (int color in painted)
            {
                next.pixels++;
                if (!next.colors.Contains(color))
                    next.colors.Add(color);
            }
            return next;
        }
    }

    public sealed class MissionService
    {
        private readonly RuleSet rules;
        public MissionService(RuleSet rules) => this.rules = rules;

        public int[] Select(string day)
        {
            var date = DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var options = new List<int[]>();
            for (int mask = 0; mask < 1 << rules.ActiveMissions.Length; mask++)
            {
                int[] set = Enumerable.Range(0, rules.ActiveMissions.Length).Where(i => (mask & (1 << i)) != 0).ToArray();
                if (set.Length == rules.missionCount)
                    options.Add(set);
            }
            return options[(int)((date.Ticks / TimeSpan.TicksPerDay) % options.Count)];
        }

        public void RecordSteps(MissionProgress progress, int delta, int hour)
        {
            if (hour < rules.ActiveMissions[0].endHour)
                progress.earlySteps += delta;
            var midday = rules.ActiveMissions[3];
            if (hour >= midday.startHour && hour < midday.endHour)
                progress.middaySteps += delta;
        }

        public static bool Claimed(GameState state, int index) => (state.missionClaims & (1 << index)) != 0;

        public bool IsClaimed(GameState state, int index) => rules.parkedFeaturesEnabled
            ? Claimed(state, index) : (state.pivotMissionClaims & (1 << index)) != 0;

        public bool IsBonusClaimed(GameState state) => rules.parkedFeaturesEnabled
            ? state.missionBonusClaimed : state.pivotMissionBonusClaimed;

        public long Progress(GameState state, int index, bool squad, long squadSteps) => index switch
        {
            0 => state.missionProgress.earlySteps,
            1 => rules.parkedFeaturesEnabled ? state.missionProgress.pixels : state.missionProgress.chestsOpened,
            2 => !rules.parkedFeaturesEnabled ? state.missionProgress.newItemsEquipped : squad ? squadSteps : state.todaySteps,
            3 => state.missionProgress.middaySteps,
            4 => rules.parkedFeaturesEnabled ? state.missionProgress.colors.Count : state.missionProgress.rivalsBeaten,
            _ => 0
        };

        public long Target(int index, bool squad, int members) => rules.parkedFeaturesEnabled && index == 2 && squad
            ? (long)rules.squadStepsPerMember * Math.Max(1, members) : rules.ActiveMissions[index].target;

        public bool Claim(GameState state, int index, bool squad, long squadSteps, int members)
        {
            int[] selected = Select(state.dayKey);
            if (!selected.Contains(index) || IsClaimed(state, index) ||
                Progress(state, index, squad, squadSteps) < Target(index, squad, members))
                return false;

            if (rules.parkedFeaturesEnabled) state.missionClaims |= 1 << index;
            else state.pivotMissionClaims |= 1 << index;
            state.bonusInk += rules.ActiveMissions[index].ink;
            if (!IsBonusClaimed(state) && selected.All(i => IsClaimed(state, i)))
            {
                if (rules.parkedFeaturesEnabled) state.missionBonusClaimed = true;
                else state.pivotMissionBonusClaimed = true;
                state.bonusInk += rules.allMissionsInk;
                state.unlocks.Add($"Daily sticker {state.dayKey}");
            }
            return true;
        }
    }
}
