using System;
using System.Collections.Generic;
using System.Linq;

namespace StepVerse
{
    [Serializable]
    public sealed class ChestReceipt
    {
        public string dayKey, itemId;
        public int index, coins, xp, level, priorLevel;
        public bool away;
        public string Key => dayKey + "/" + index;
    }

    public sealed class ChestService
    {
        private readonly GameState state;
        private readonly PivotConfig config;
        private readonly IReadOnlyList<ItemDefinition> items;
        private readonly RewardEngine rewards;
        private readonly string uid;

        public event Action<int> ChestReady;
        public event Action<ChestReceipt> ChestClaimed;
        public event Action<string> ItemDropped;
        public event Action<int> XpGained, LevelUp;

        public ChestService(GameState state, PivotConfig config, IReadOnlyList<ItemDefinition> items,
            RewardEngine rewards, string uid)
        {
            this.state = state;
            this.config = config;
            this.items = items;
            this.rewards = rewards;
            this.uid = uid;
        }

        public ChestState Status(int index) => ChestStatus.FromSteps(state.todaySteps,
            config.worldStageThresholds[index], config.chests[index].steps,
            (state.chestClaimedMask & (1 << index)) != 0);

        public void PublishReady(int previousSteps)
        {
            for (int i = 0; i < config.chests.Length; i++)
                if (previousSteps < config.chests[i].steps && Status(i) == ChestState.Ready)
                    ChestReady?.Invoke(i);
        }

        internal ChestReceipt Apply(int index, bool away)
        {
            if (index < 0 || index >= config.chests.Length || Status(index) != ChestState.Ready)
                return null;
            var rule = config.chests[index];
            string item = rule.dropsItem ? ItemDropPicker.Pick(uid, rule.poolOrder, items, state.wardrobe.owned) : null;
            int priorLevel = rewards.LevelForXp(state.lifetimeXp);
            var result = new ChestReceipt
            {
                dayKey = state.dayKey, index = index, itemId = item, away = away, xp = rule.xp,
                coins = rule.coins + (rule.dropsItem && item == null ? config.fallbackCoins : 0),
                priorLevel = priorLevel
            };
            state.chestClaimedMask |= 1 << index;
            state.chestCoins += result.coins;
            state.chestXp += result.xp;
            state.lifetimeXp += result.xp;
            result.level = rewards.LevelForXp(state.lifetimeXp);
            if (item != null)
            {
                state.wardrobe.owned.Add(item);
                state.wardrobe.dropsSeedIndex++;
            }
            WardrobeRules.RefreshSets(state.wardrobe, items);
            state.missionProgress.chestsOpened++;
            state.chestLedger.Add(result);
            state.pendingReveals.Add(result);
            return result;
        }

        internal void Publish(ChestReceipt result)
        {
            ChestClaimed?.Invoke(result);
            if (result.itemId != null) ItemDropped?.Invoke(result.itemId);
            if (result.xp > 0) XpGained?.Invoke(result.xp);
            if (result.level > result.priorLevel) LevelUp?.Invoke(result.level);
        }
    }

    public static class ItemDropPicker
    {
        public static string Pick(string uid, IEnumerable<ItemRarity> order, IReadOnlyList<ItemDefinition> catalog,
            ICollection<string> owned)
        {
            foreach (var rarity in order)
            {
                var pool = catalog.Where(item => item.rarity == rarity).OrderBy(item => item.id, StringComparer.Ordinal)
                    .Select(item => item.id).ToArray();
                uint seed = 2166136261;
                foreach (char c in uid ?? "")
                    seed = unchecked((seed ^ c) * 16777619);
                seed = unchecked((seed ^ (uint)rarity) * 16777619);
                for (int i = pool.Length - 1; i > 0; i--)
                {
                    seed = unchecked(seed * 1664525 + 1013904223);
                    int j = (int)((seed >> 8) % (uint)(i + 1));
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }
                foreach (string id in pool)
                    if (!owned.Contains(id)) return id;
            }
            return null;
        }
    }
}
