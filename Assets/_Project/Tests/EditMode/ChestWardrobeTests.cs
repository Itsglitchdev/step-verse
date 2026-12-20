using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StepVerse.Tests
{
    public sealed class ChestWardrobeTests
    {
        private GameConfig config;
        private TestClock clock;
        private Store store;

        [SetUp]
        public void SetUp()
        {
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset");
            clock = new TestClock();
            store = new Store();
        }

        private GameSession Open(string uid = "rose") =>
            new(config.Rules, store, clock, items: config.ItemCatalog.items, uid: uid);

        [Test]
        public void ClaimsUseThresholdsAndPayExactlyOnceInAnyOrder()
        {
            var game = Open();
            Assert.That(game.ClaimChest(1), Is.Null);
            int ready = 0, claimed = 0, dropped = 0, xp = 0;
            game.Chests.ChestReady += _ => ready++;
            game.Chests.ChestClaimed += _ => claimed++;
            game.Chests.ItemDropped += _ => dropped++;
            game.Chests.XpGained += amount => xp += amount;
            game.Record(10000, StepSource.Simulated);
            Assert.That(ready, Is.EqualTo(4));
            Assert.That(game.Ink, Is.EqualTo(105));
            foreach (int index in new[] { 3, 1, 0, 2 })
            {
                Assert.That(game.Chests.Status(index), Is.EqualTo(ChestState.Ready));
                Assert.That(game.ClaimChest(index), Is.Not.Null);
                Assert.That(game.ClaimChest(index), Is.Null);
            }
            Assert.That((claimed, dropped, xp), Is.EqualTo((4, 2, 100)));
            Assert.That(game.State.lifetimeXp, Is.EqualTo(1100));
            Assert.That(Open().Ink, Is.EqualTo(215));
        }

        [Test]
        public void RolloverPersistsActualDropsAndReceiptsUntilAcknowledged()
        {
            var game = Open();
            game.Record(10000, StepSource.Simulated);
            game.ClaimChest(0);
            clock.Now = clock.Now.AddDays(1);
            var next = Open();
            Assert.That(next.State.pendingReveals.Count, Is.EqualTo(4));
            Assert.That(next.State.pendingReveals.Count(receipt => receipt.away), Is.EqualTo(3));
            Assert.That(next.State.wardrobe.owned.Count, Is.EqualTo(2));
            Assert.That(next.Ink, Is.EqualTo(110));
            var drops = next.State.wardrobe.owned.ToArray();
            next.AcknowledgeChest(next.State.pendingReveals[0]);
            var reloaded = Open();
            Assert.That(reloaded.State.pendingReveals.Count, Is.EqualTo(3));
            Assert.That(reloaded.State.wardrobe.owned, Is.EqualTo(drops));
            Assert.That(reloaded.State.lifetimeXp, Is.EqualTo(1100));
        }

        [Test]
        public void PoolsAreStableAndExhaustAllItemsBeforeFallback()
        {
            var items = config.ItemCatalog.items;
            var rule = config.Rules.pivot.chests[1];
            string Sequence(string uid)
            {
                var owned = new System.Collections.Generic.List<string>();
                for (int i = 0; i < items.Length; i++) owned.Add(ItemDropPicker.Pick(uid, rule.poolOrder, items, owned));
                return string.Join(".", owned);
            }
            Assert.That(Sequence("rose"), Is.EqualTo(Sequence("rose")));
            Assert.That(Sequence("rose"), Is.Not.EqualTo(Sequence("saffron")));
            var game = Open();
            for (int i = 0; i < 8; i++)
            {
                game.Record(10000, StepSource.Simulated);
                var common = game.ClaimChest(1);
                var rare = game.ClaimChest(3);
                if (i == 0)
                {
                    Assert.That(items.Single(item => item.id == common.itemId).rarity, Is.EqualTo(ItemRarity.Common));
                    Assert.That(items.Single(item => item.id == rare.itemId).rarity, Is.EqualTo(ItemRarity.Rare));
                }
                clock.Now = clock.Now.AddDays(1);
                game.RefreshDay();
            }
            Assert.That(game.State.wardrobe.owned, Is.EquivalentTo(items.Select(item => item.id)));
            game.Record(10000, StepSource.Simulated);
            Assert.That(game.ClaimChest(1).coins, Is.EqualTo(45));
            Assert.That(game.ClaimChest(3).coins, Is.EqualTo(75));
        }

        [Test]
        public void EquipChecksOwnershipSlotAndFirstEquipToday()
        {
            var game = Open();
            Assert.That(game.Equip(ItemSlot.Head, "beanie"), Is.False);
            game.DebugWardrobe(true);
            Assert.That(game.Equip(ItemSlot.Face, "beanie"), Is.False);
            Assert.That(game.Equip(ItemSlot.Head, "beanie"), Is.True);
            Assert.That(game.Equip(ItemSlot.Head, null), Is.True);
            Assert.That(game.Equip(ItemSlot.Head, "beanie"), Is.True);
            Assert.That(game.State.missionProgress.newItemsEquipped, Is.EqualTo(1));
            Assert.That(game.State.wardrobe.setTitles.Count, Is.EqualTo(4));
            Assert.That(game.State.wardrobe.glow, Is.True);
            game.Record(5000, StepSource.Simulated);
            game.ClaimChest(0);
            game.ClaimChest(1);
            Assert.That(game.State.missionProgress.chestsOpened, Is.EqualTo(2));
            Assert.That(LookCode.TryParse("beanie.shades.-.crocs", out var look), Is.True);
            Assert.That(LookCode.Build(look), Is.EqualTo("beanie.shades.-.crocs"));
            Assert.That(LookCode.TryParse("beanie.shades.bad!.crocs", out _), Is.False);
        }

        [Test]
        public void LegacyPaidMaskPreservesBalanceAndNeverDrops()
        {
            store.Save(new GameState { saveVersion = 2, dayKey = clock.DayKey, todaySteps = 5000,
                milestoneMask = 3, bonusInk = 30, inkSpent = 7, lifetimeXp = 500 });
            var game = Open();
            Assert.That(game.Ink, Is.EqualTo(73));
            Assert.That(game.State.chestClaimedMask, Is.EqualTo(3));
            Assert.That(game.ClaimChest(1), Is.Null);
            Assert.That(game.State.wardrobe.owned, Is.Empty);
            Assert.That(game.State.pendingReveals, Is.Empty);
        }

        [Test]
        public void WardrobeAndRewardLedgerReconcileAndSnapshotCarriesLook()
        {
            var game = Open();
            game.Record(5000, StepSource.Simulated);
            var first = game.ClaimChest(1);
            var item = game.Items.Single(definition => definition.id == first.itemId);
            game.Equip(item.slot, item.id);
            var snapshot = SocialData.Snapshot("rose", "Rose", "", 1, game);
            Assert.That(new DataNode(snapshot["leaderboard/" + clock.DayKey + "/rose"])["look"].Text,
                Is.EqualTo(LookCode.Build(game.State.wardrobe.equipped)));
            Assert.That(new DataNode(snapshot["users/rose/wardrobe"])["owned"][item.id].True, Is.True);
            var remote = new GameState { saveVersion = SaveMigration.CurrentVersion, dayKey = clock.DayKey };
            remote.wardrobe.owned.Add("beanie");
            var merged = SocialData.Reconcile(game.State, remote, clock.DayKey);
            Assert.That(merged.wardrobe.owned, Does.Contain("beanie").And.Contain(item.id));
            Assert.That(LookCode.Get(merged.wardrobe.equipped, item.slot), Is.EqualTo(item.id));
            Assert.That(merged.chestCoins, Is.EqualTo(20));
        }

        private sealed class TestClock : IClock
        {
            public DateTime Now { get; set; } = new(2026, 12, 20, 10, 0, 0);
            public string DayKey => Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        private sealed class Store : ISaveStore
        {
            private string json;
            public GameState Load() => json == null ? new GameState() : JsonUtility.FromJson<GameState>(json);
            public void Save(GameState state) => json = JsonUtility.ToJson(state);
        }
    }
}
