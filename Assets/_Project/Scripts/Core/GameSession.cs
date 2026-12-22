using System;
using System.Collections.Generic;
using System.Globalization;

namespace StepVerse
{
    public sealed class GameSession
    {
        private readonly RuleSet rules;
        private readonly ISaveStore save;
        private readonly IClock clock;
        public EventBus Events { get; } = new();
        public GameState State { get; }
        public RewardEngine Rewards { get; }
        public MissionService Missions { get; }
        public ChestService Chests { get; }
        public IReadOnlyList<ItemDefinition> Items { get; }
        public event Action WardrobeChanged;
        public bool UsesChests => Chests != null;
        public int Ink => RewardEngine.InkBalance(Rewards.InkFromSteps(State.todaySteps), State.bonusInk + State.chestCoins, State.inkSpent);
        public int Level => Rewards.LevelForXp(State.lifetimeXp);

        public GameSession(RuleSet rules, ISaveStore save, IClock clock, GameState initial = null,
            IReadOnlyList<ItemDefinition> items = null, string uid = null, bool initializeDay = true)
        {
            this.rules = rules;
            this.save = save;
            this.clock = clock;
            Rewards = new RewardEngine(rules);
            Missions = new MissionService(rules);
            State = SaveMigration.Apply(initial ?? save.Load(), rules.pivot?.startingTier ?? 1);
            State.longestStreak = Math.Max(State.longestStreak, Math.Max(State.streak.count, State.streakAtDayStart.count));
            State.missionProgress ??= new MissionProgress();
            State.missionProgress.colors ??= new List<int>();
            State.unlocks ??= new List<string>();
            State.unlocksAtDayStart ??= new List<string>();
            Items = items ?? Array.Empty<ItemDefinition>();
            if (!rules.parkedFeaturesEnabled && rules.pivot?.chests != null)
            {
                Chests = new ChestService(State, rules.pivot, Items, Rewards, uid);
                Chests.LevelUp += Events.PublishLevel;
                WardrobeRules.RefreshSets(State.wardrobe, Items);
                TransferLegacyChestCredit();
            }
            if (initializeDay) RefreshDay();
        }

        public void RefreshDay()
        {
            string current = clock.DayKey;
            if (State.dayKey == current)
                return;

            var autoClaims = new List<ChestReceipt>();
            if (DateTime.TryParseExact(State.dayKey, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime previous))
            {
                int elapsedDays = (clock.Now.Date - previous).Days;
                if (elapsedDays <= 0)
                    return;
                autoClaims.AddRange(SettleUnclaimedChests());
                int missed = elapsedDays - (GoalReached(State.todaySteps) ? 1 : 0);
                while (missed-- > 0 && State.streak.count > 0)
                    State.streak = Rewards.ApplyDay(State.streak, false, State.streak.restTokens > 0).State;
            }

            State.dayKey = current;
            UpdateUnlocks();
            State.streakAtDayStart = State.streak;
            State.unlocksAtDayStart = new List<string>(State.unlocks);
            ClearToday();
            PersistAndPublish();
            foreach (var receipt in autoClaims) Chests.Publish(receipt);
            if (autoClaims.Exists(receipt => receipt.itemId != null)) WardrobeChanged?.Invoke();
        }

        internal IEnumerable<ChestReceipt> SettleUnclaimedChests()
        {
            if (!UsesChests) yield break;
            for (int i = 0; i < rules.pivot.chests.Length; i++)
            {
                var result = Chests.Apply(i, true);
                if (result != null) yield return result;
            }
        }

        public void Record(int delta, StepSource source)
        {
            int before = State.todaySteps;
            int after = (int)Math.Min(int.MaxValue, (long)before + Math.Max(0, delta));
            if (after == before)
                return;

            int oldLevel = Level;
            State.todaySteps = after;
            Missions.RecordSteps(State.missionProgress, after - before, clock.Now.Hour);
            State.hasSimulatedSteps |= source == StepSource.Simulated;
            State.source = State.hasSimulatedSteps ? StepSource.Simulated : source;
            State.lifetimeSteps += after - before;
            var existingUnlocks = new HashSet<string>(State.unlocks);
            State.lifetimeXp += Rewards.XpFromSteps(after) - Rewards.XpFromSteps(before);
            var earned = Rewards.NewMilestones(before, after, (MilestoneSet)State.milestoneMask);
            State.milestoneMask |= (int)earned;
            for (int i = 0; i < rules.milestones.Length; i++)
            {
                if ((earned & RewardEngine.Bit(i)) == 0)
                    continue;
                var rule = rules.milestones[i];
                if (!UsesChests) State.bonusInk += rule.ink;
                if (rule.megaStamp)
                    State.megaStamps += rules.megaStampsPerGoal;
            }

            if (!GoalReached(before) && GoalReached(after))
            {
                if (!UsesChests) State.lifetimeXp += rules.dailyGoalXp;
                State.lastGoalDay = State.dayKey;
                var streak = Rewards.ApplyDay(State.streak, true, State.streak.restTokens > 0);
                State.streak = streak.State;
                State.longestStreak = Math.Max(State.longestStreak, State.streak.count);
                State.bonusInk += streak.BonusInk;
            }

            UpdateUnlocks();
            PersistAndPublish();
            Chests?.PublishReady(before);
            for (int i = 0; i < rules.milestones.Length; i++)
                if ((earned & RewardEngine.Bit(i)) != 0)
                    Events.PublishMilestone(rules.milestones[i]);
            if (Level > oldLevel)
                Events.PublishLevel(Level);
            foreach (var unlock in rules.streakUnlocks)
                if (State.unlocks.Contains(unlock.unlock) && !existingUnlocks.Contains(unlock.unlock))
                    Events.PublishStreakUnlock(unlock.unlock);
        }

        public void ResetDay()
        {
            State.lifetimeSteps -= State.todaySteps;
            State.lifetimeXp -= Rewards.XpFromSteps(State.todaySteps);
            if (!UsesChests && GoalReached(State.todaySteps))
                State.lifetimeXp -= rules.dailyGoalXp;
            int spent = State.inkSpent;
            bool stampUsed = State.megaStampUsed;
            int claims = State.missionClaims;
            int pivotClaims = State.pivotMissionClaims;
            int chestClaims = State.chestClaimedMask;
            var equippedToday = State.itemsEquippedToday;
            bool pivotBonus = State.pivotMissionBonusClaimed;
            bool missionBonus = State.missionBonusClaimed;
            var painted = new MissionProgress { pixels = State.missionProgress.pixels, colors = State.missionProgress.colors,
                chestsOpened = State.missionProgress.chestsOpened, newItemsEquipped = State.missionProgress.newItemsEquipped,
                rivalsBeaten = State.missionProgress.rivalsBeaten };
            string sticker = $"Daily sticker {State.dayKey}";
            State.streak = State.streakAtDayStart;
            State.unlocks = new List<string>(State.unlocksAtDayStart);
            if (State.lastGoalDay == State.dayKey)
                State.lastGoalDay = null;
            bool squadClaimed = State.squadGoalAwarded;
            ClearToday();
            State.inkSpent = spent;
            State.megaStampUsed = stampUsed;
            State.missionClaims = claims;
            State.pivotMissionClaims = pivotClaims;
            State.chestClaimedMask = chestClaims;
            State.itemsEquippedToday = equippedToday;
            State.pivotMissionBonusClaimed = pivotBonus;
            State.missionBonusClaimed = missionBonus;
            State.missionProgress = painted;
            for (int i = 0; i < rules.missions.Length; i++)
                if (MissionService.Claimed(State, i))
                    State.bonusInk += rules.missions[i].ink;
            if (!rules.parkedFeaturesEnabled)
                for (int i = 0; i < rules.pivot.missions.Length; i++)
                    if ((pivotClaims & ~claims & (1 << i)) != 0 || ((i == 1 || i == 2 || i == 4) && (pivotClaims & claims & (1 << i)) != 0))
                        State.bonusInk += rules.pivot.missions[i].ink;
            if (missionBonus || pivotBonus)
            {
                State.bonusInk += rules.allMissionsInk;
                AddUnlock(sticker);
            }
            if (squadClaimed)
            {
                State.squadGoalAwarded = true;
                State.bonusInk += rules.squadGoalInk;
            }
            PersistAndPublish();
        }

        public bool AwardSquadGoal()
        {
            if (State.squadGoalAwarded)
                return false;
            State.squadGoalAwarded = true;
            State.bonusInk += rules.squadGoalInk;
            PersistAndPublish();
            return true;
        }

        public bool CanStamp => State.megaStamps > 0 && !State.megaStampUsed;

        public bool CommitPixels(PixelPlacement placement)
        {
            if (State.dayKey != placement.Day || (placement.Stamp && !CanStamp))
                return false;
            State.inkSpent = placement.InkSpent;
            placement.Progress.earlySteps = State.missionProgress.earlySteps;
            placement.Progress.middaySteps = State.missionProgress.middaySteps;
            State.missionProgress = placement.Progress;
            if (placement.Stamp)
                State.megaStampUsed = true;
            PersistAndPublish();
            return true;
        }

        public void SaveLocal() => save.Save(State);

        public void RecordRivalPass()
        {
            if (State.missionProgress.rivalsBeaten > 0) return;
            State.missionProgress.rivalsBeaten++;
            PersistAndPublish();
        }

        public bool ClaimMission(int index, bool squad, long total, int members)
        {
            if (!Missions.Claim(State, index, squad, total, members))
                return false;
            PersistAndPublish();
            return true;
        }

        public ChestReceipt ClaimChest(int index)
        {
            var result = Chests?.Apply(index, false);
            if (result == null) return null;
            UpdateUnlocks();
            PersistAndPublish();
            Chests.Publish(result);
            if (result.itemId != null) WardrobeChanged?.Invoke();
            return result;
        }

        public void AcknowledgeChest(ChestReceipt receipt)
        {
            if (State.pendingReveals.Remove(receipt)) save.Save(State);
        }

        public bool Equip(ItemSlot slot, string item)
        {
            if (!WardrobeRules.Equip(State.wardrobe, Items, slot, item)) return false;
            State.wardrobe.equippedAt = Math.Max(State.wardrobe.equippedAt + 1,
                new DateTimeOffset(clock.Now).ToUnixTimeMilliseconds());
            if (item != null && !State.itemsEquippedToday.Contains(item))
            {
                State.itemsEquippedToday.Add(item);
                State.missionProgress.newItemsEquipped++;
            }
            PersistAndPublish();
            WardrobeChanged?.Invoke();
            return true;
        }

        public void DebugWardrobe(bool grant)
        {
            var previous = State.wardrobe;
            if (grant)
            {
                foreach (var item in Items)
                    if (!previous.owned.Contains(item.id)) previous.owned.Add(item.id);
            }
            else
                State.wardrobe = new WardrobeData { equippedAt = Math.Max(previous.equippedAt + 1,
                    new DateTimeOffset(clock.Now).ToUnixTimeMilliseconds()) };
            WardrobeRules.RefreshSets(State.wardrobe, Items);
            PersistAndPublish();
            WardrobeChanged?.Invoke();
        }

        private void TransferLegacyChestCredit()
        {
            int mask = State.legacyChestCreditMask;
            if (mask == 0) return;
            int credit = 0;
            for (int i = 0; i < rules.pivot.chests.Length; i++)
                if ((mask & (1 << i)) != 0) credit += rules.pivot.chests[i].coins;
            credit = Math.Min(credit, Math.Max(0, State.bonusInk));
            State.chestCoins += credit;
            State.legacyChestCoins += credit;
            State.bonusInk -= credit;
            State.legacyChestCreditMask = 0;
        }

        private bool GoalReached(int steps) => steps >= rules.dailyGoal;

        private void ClearToday()
        {
            State.todaySteps = State.milestoneMask = State.inkSpent = State.bonusInk = State.megaStamps = 0;
            State.source = StepSource.Simulated;
            State.hasSimulatedSteps = false;
            State.missionProgress = new MissionProgress();
            State.missionClaims = 0;
            State.pivotMissionClaims = 0;
            State.pivotMissionBonusClaimed = false;
            State.chestClaimedMask = 0;
            State.itemsEquippedToday = new List<string>();
            State.missionBonusClaimed = false;
            State.megaStampUsed = false;
            State.squadGoalAwarded = false;
        }

        private void UpdateUnlocks()
        {
            foreach (string unlock in Rewards.Levels.UnlocksForXp(State.lifetimeXp))
                AddUnlock(unlock);
            foreach (var rule in rules.streakUnlocks)
                if (State.streak.count >= rule.days)
                    AddUnlock(rule.unlock);
        }

        private void AddUnlock(string unlock)
        {
            if (!State.unlocks.Contains(unlock))
                State.unlocks.Add(unlock);
        }

        private void PersistAndPublish()
        {
            if (clock is Clock local)
                State.debugDayOffset = local.DayOffset;
            save.Save(State);
            Events.PublishProgress(State.todaySteps, State.source, Ink);
        }
    }
}
