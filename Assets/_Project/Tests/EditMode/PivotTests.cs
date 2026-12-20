using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StepVerse.Tests
{
    public sealed class PivotTests
    {
        private static GameConfig Config =>
            AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset");

        [Test]
        public void PivotConfigurationMatchesV2()
        {
            var config = Config.Rules.pivot;
            Assert.That(Config.Rules.parkedFeaturesEnabled, Is.False);
            Assert.That(config.worldStageThresholds, Is.EqualTo(new[] { 0, 2500, 5000, 7500, 10000 }));
            Assert.That(config.chests.Select(c => c.steps), Is.EqualTo(new[] { 2500, 5000, 7500, 10000 }));
            Assert.That(config.chests.Select(c => c.coins), Is.EqualTo(new[] { 10, 20, 30, 50 }));
            Assert.That(config.chests.Select(c => c.xp), Is.EqualTo(new[] { 0, 0, 0, 100 }));
            Assert.That(config.chests.Select(c => c.dropsItem), Is.EqualTo(new[] { false, true, false, true }));
            Assert.That(config.chests[1].poolOrder, Is.EqualTo(new[] { ItemRarity.Common, ItemRarity.Rare, ItemRarity.Epic }));
            Assert.That(config.chests[3].poolOrder, Is.EqualTo(new[] { ItemRarity.Rare, ItemRarity.Epic, ItemRarity.Common }));
            Assert.That(new[] { config.fallbackCoins, config.shopItemCount, config.commonShopCoins, config.rareShopCoins },
                Is.EqualTo(new[] { 25, 2, 60, 150 }));
            Assert.That(new[] { config.groupSize, config.maxRealPerGroup, config.promoteTop, config.demoteBottom, config.dailyLeagueCap,
                config.botDailyTargetMin, config.botDailyTargetMax }, Is.EqualTo(new[] { 20, 10, 5, 5, 20000, 3000, 14000 }));
            Assert.That(config.tierNames, Is.EqualTo(new[] { "Chronically Online", "Touching Grass", "Main Character", "Certified Outside" }));
            var items = Config.ItemCatalog.items;
            Assert.That(items.Select(i => i.id).Distinct().Count(), Is.EqualTo(16));
            Assert.That(items.GroupBy(i => i.slot).Select(g => g.Count()), Is.EqualTo(new[] { 4, 4, 4, 4 }));
            Assert.That(items.Count(i => i.rarity == ItemRarity.Common), Is.EqualTo(8));
            Assert.That(items.Count(i => i.rarity == ItemRarity.Rare), Is.EqualTo(4));
            Assert.That(items.Count(i => i.rarity == ItemRarity.Epic), Is.EqualTo(4));
        }

        [Test]
        public void OldStageThreeSaveKeepsBalanceAndPaidFlags()
        {
            const string previous = "{\"dayKey\":\"2026-12-20\",\"todaySteps\":5000,\"milestoneMask\":3," +
                "\"inkSpent\":7,\"bonusInk\":30,\"lifetimeXp\":550,\"lifetimeSteps\":5600,\"megaStampUsed\":true," +
                "\"missionClaims\":11,\"missionBonusClaimed\":true,\"missionProgress\":{\"pixels\":7,\"colors\":[2,5]}," +
                "\"unlocks\":[\"Base palette\"]}";
            string handle = "PivotTest" + Guid.NewGuid().ToString("N");
            string key = "StepVerse.Save." + handle.ToUpperInvariant();
            try
            {
                PlayerPrefs.SetString(key, previous);
                var store = new PlayerPrefsSaveStore(handle);
                var state = store.Load();
                Assert.That(state.saveVersion, Is.EqualTo(SaveMigration.CurrentVersion));
                Assert.That(state.chestClaimedMask, Is.EqualTo(3));
                Assert.That(state.inkSpent, Is.EqualTo(7));
                Assert.That(state.lifetimeXp, Is.EqualTo(550));
                Assert.That(RewardEngine.InkBalance(50, state.bonusInk, state.inkSpent), Is.EqualTo(73));
                Assert.That(state.missionProgress.pixels, Is.EqualTo(7));
                Assert.That(state.megaStampUsed, Is.True);
                Assert.That(state.missionClaims, Is.EqualTo(11));
                Assert.That(state.pivotMissionClaims, Is.EqualTo(9));
                Assert.That(state.pivotMissionBonusClaimed, Is.True);
                Assert.That(state.league.tier, Is.EqualTo(1));
                Assert.That(state.wardrobe.owned, Is.Empty);
                Assert.That(state.vault.claimed, Is.Empty);
                state.wardrobe.owned.Add("beanie");
                store.Save(state);
                Assert.That(store.Load().wardrobe.owned, Does.Contain("beanie"));
                Assert.That(store.Load().bonusInk, Is.EqualTo(30));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void NewMissionPoolSelectsThreeAndClaimsOnce()
        {
            var rules = Config.Rules;
            var missions = new MissionService(rules);
            Assert.That(rules.ActiveMissions.Select(m => m.name), Is.EquivalentTo(
                new[] { "Early Bird", "Midday Reset", "Open 2 chests", "Equip a new item", "Beat a rival" }));
            const string day = "2026-12-20";
            int[] chosen = missions.Select(day);
            Assert.That(chosen.Length, Is.EqualTo(3));
            Assert.That(missions.Select(day), Is.EqualTo(chosen));
            Assert.That(missions.Select("2026-12-21"), Is.Not.EquivalentTo(chosen));
            var state = new GameState { dayKey = day };
            missions.RecordSteps(state.missionProgress, 1500, 11);
            missions.RecordSteps(state.missionProgress, 1000, 12);
            state.missionProgress.chestsOpened = 2;
            state.missionProgress.newItemsEquipped = 1;
            state.missionProgress.rivalsBeaten = 1;
            foreach (int index in chosen)
            {
                Assert.That(missions.Claim(state, index, false, 0, 0), Is.True);
                Assert.That(missions.Claim(state, index, false, 0, 0), Is.False);
            }
            Assert.That(state.bonusInk, Is.EqualTo(65));
            Assert.That(state.missionClaims, Is.Zero);
            Assert.That(state.pivotMissionBonusClaimed, Is.True);
        }

        [Test]
        public async Task MockUsesV2PathsWithoutStartingLeagueLogic()
        {
            var mock = new MockBackend();
            await mock.SignIn("Pivot");
            await mock.WriteWardrobe(new WardrobeData { owned = { "beanie" }, equipped = new WardrobeLook { head = "beanie" } });
            await mock.WritePlayerLeague(new LeagueData { tier = 1, lastSeenRank = 4 });
            await mock.WriteVault(new VaultData { claimed = { "sim-voucher" } });
            Assert.That((await mock.ReadWardrobe())["equipped"]["head"].Text, Is.EqualTo("beanie"));
            Assert.That((await mock.Read("users/pivot/league"))["lastSeenRank"].Number, Is.EqualTo(4));
            Assert.That((await mock.ReadVault())["claimed"]["sim-voucher"].True, Is.True);

            const string week = "2026-W51";
            await mock.CreateLeagueGroup(week, "one", SocialData.Fields(("tier", 1)), SocialData.Fields(("bot-1", 10)));
            Assert.That(await mock.TryReserveLeagueSeat(week, "one", 1), Is.True);
            Assert.That(await mock.TryReserveLeagueSeat(week, "one", 1), Is.False);
            await mock.WriteLeagueScore(week, "one", SocialData.Fields(("steps", 50)));
            Assert.That((await mock.ReadLeagueGroup(week, "one"))["scores"]["pivot"]["steps"].Number, Is.EqualTo(50));
        }
    }
}
