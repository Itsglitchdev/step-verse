using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StepVerse.Tests
{
    [Ignore("Step Canvas is parked in Spec v2. Re-enable the legacy flow before running these tests.")]
    public sealed class CanvasTests
    {
        private RuleSet config;
        private PixelRules rules;
        private MissionService missions;

        [SetUp]
        public void SetUp()
        {
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset").Rules;
            rules = new PixelRules(config);
            missions = new MissionService(config);
        }

        [Test]
        public void PixelCostAndExactCooldown()
        {
            var old = new WallPixel(1, "a", 1000);
            Assert.That(rules.CanOverwrite(old, "b", 30999, false), Is.False);
            Assert.That(rules.CanOverwrite(old, "b", 31000, false), Is.True);
            Assert.That(rules.CanOverwrite(old, "a", 1000, false), Is.True);
            Assert.That(rules.CanOverwrite(old, "b", 1000, true), Is.True);
            var empty = new Dictionary<int, WallPixel>();
            Assert.That(rules.Validate(new Dictionary<int, int> { [20] = 0 }, empty, "a", 1000, 0, config.brushes[0], false, false),
                Does.Contain("more Coins"));
            Assert.That(rules.Validate(new Dictionary<int, int> { [4096] = 1 }, empty, "a", 1000, 10, config.brushes[0], false, false),
                Does.Contain("outside"));
        }

        [Test]
        public void BrushShapesAndCosts()
        {
            int[] palette = { 2, 5, 11 };
            var random = new System.Random(8);
            Assert.That(rules.Shape(4, 7, 1, config.brushes[1], random, palette).Keys, Is.EquivalentTo(new[] { 452, 453, 516, 517 }));
            Assert.That(rules.Shape(63, 63, 1, config.brushes[1], random, palette), Is.Null);
            Assert.That(palette, Does.Contain(rules.Shape(1, 1, 0, config.brushes[2], random, palette).Values.Single()));
            Assert.That(palette, Does.Contain(rules.Shape(1, 1, 0, config.brushes[3], random, palette).Values.Single()));
            Assert.That(config.brushes.Select(b => rules.Cost(b, false)), Is.EqualTo(new[] { 1, 4, 2, 1 }));
            Assert.That(rules.Shape(2, 3, 4, config.brushes[0], random, palette, new string('1', 25)).Count, Is.EqualTo(25));
            Assert.That(rules.Cost(config.brushes[0], true), Is.Zero);
        }

        [Test]
        public void StampIsClaimedOnceAndResetsNextDay()
        {
            var clock = new TestClock();
            var game = new GameSession(config, new MemoryStore(), clock);
            game.Record(10000, StepSource.Simulated);
            Assert.That(game.CanStamp, Is.True);
            var pixels = new Dictionary<int, int> { [1] = 0 };
            game.CommitPixels(new PixelPlacement(clock.DayKey, pixels, 0, true, new MissionProgress()));
            Assert.That(game.CanStamp, Is.False);
            game.ResetDay();
            game.Record(10000, StepSource.Simulated);
            Assert.That(game.CanStamp, Is.False);
            clock.Now = clock.Now.AddDays(1);
            game.RefreshDay();
            game.Record(10000, StepSource.Simulated);
            Assert.That(game.CanStamp, Is.True);
        }

        [Test]
        public void MissionSelectionIsDeterministicAndChanges()
        {
            var chosen = missions.Select("2026-12-19");
            Assert.That(missions.Select("2026-12-19"), Is.EqualTo(chosen));
            Assert.That(missions.Select("2026-12-20"), Is.Not.EquivalentTo(chosen));
            Assert.That(chosen.Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void MissionProgressAndIdempotentClaims()
        {
            var game = new GameState { dayKey = "2026-12-19", todaySteps = 9000 };
            missions.RecordSteps(game.missionProgress, 1500, 11);
            missions.RecordSteps(game.missionProgress, 1000, 15);
            missions.RecordSteps(game.missionProgress, 500, 16);
            game.missionProgress = game.missionProgress.WithPixels(Enumerable.Range(0, 20).Select(i => i % 5));
            Assert.That(missions.Progress(game, 0, false, 0), Is.EqualTo(1500));
            Assert.That(missions.Progress(game, 1, false, 0), Is.EqualTo(20));
            Assert.That(missions.Progress(game, 2, true, 15000), Is.EqualTo(15000));
            Assert.That(missions.Target(2, true, 2), Is.EqualTo(16000));
            Assert.That(missions.Progress(game, 3, false, 0), Is.EqualTo(1000));
            Assert.That(missions.Progress(game, 4, false, 0), Is.EqualTo(5));
            foreach (int i in missions.Select(game.dayKey))
            {
                Assert.That(missions.Claim(game, i, false, 0, 0), Is.True);
                Assert.That(missions.Claim(game, i, false, 0, 0), Is.False);
            }
            Assert.That(game.bonusInk, Is.EqualTo(65));
            Assert.That(game.unlocks.Count(n => n == "Daily sticker 2026-12-19"), Is.EqualTo(1));
        }

        [Test]
        public void GatingUsesExistingUnlocks()
        {
            var palettes = AssetDatabase.LoadAssetAtPath<PaletteSet>("Assets/_Project/ScriptableObjects/CanvasPalettes.asset");
            var table = new RewardEngine(config).Levels;
            var start = table.UnlocksForXp(0).ToList();
            Assert.That(palettes.palettes[0].colors.Length, Is.EqualTo(16));
            Assert.That(PixelRules.Unlocked(palettes.palettes[0].unlock, start), Is.True);
            Assert.That(PixelRules.Unlocked(palettes.palettes[1].unlock, start), Is.False);
            Assert.That(PixelRules.Unlocked(config.brushes[1].unlock, table.UnlocksForXp(5000).ToList()), Is.True);
            Assert.That(PixelRules.Unlocked(config.brushes[2].unlock, table.UnlocksForXp(29999).ToList()), Is.False);
            Assert.That(PixelRules.Unlocked(config.brushes[3].unlock, new[] { "Rainbow brush" }), Is.True);
            Assert.That(PixelRules.Unlocked(palettes.palettes[4].unlock, new[] { "Aurora palette" }), Is.True);
        }

        [Test]
        public async Task AtomicMockPixelSyncAndInkSurvivesReload()
        {
            var shared = new MockDatabase();
            var a = new MockBackend(shared);
            var b = new MockBackend(shared);
            await a.SignIn("alice");
            await b.SignIn("bob");
            var clock = new TestClock();
            var save = new MemoryStore();
            var game = new GameSession(config, save, clock);
            game.Record(1000, StepSource.Simulated);
            var social = new SocialSession(a, game, config, "Alice", new DataNode(null));
            social.Start();
            using var painter = new CanvasPaintService(a, social, game, config);
            await painter.Load(clock.DayKey);
            int received = -1;
            WallPixel? pixel = null;
            using var watch = b.WatchPixels(clock.DayKey, (index, value) => { received = index; pixel = value; });
            await painter.Place(new Dictionary<int, int> { [63] = 4 }, config.brushes[0], false, 0);
            Assert.That(received, Is.EqualTo(63));
            Assert.That(pixel.Value.Uid, Is.EqualTo("alice"));
            Assert.That(pixel.Value.Color, Is.EqualTo(4));
            Assert.That((await b.Read("users/alice/today/inkSpent")).Number, Is.EqualTo(1));
            Assert.That(new GameSession(config, save, clock).Ink, Is.EqualTo(9));
            Assert.That(game.State.missionProgress.pixels, Is.EqualTo(1));
            social.Dispose();
        }

        [Test]
        public void DenseFirebaseListsRetainNumericPixelAndColorKeys()
        {
            var parsed = new DataNode(new List<object> { null, SocialData.Fields(("c", 2), ("u", "alice"), ("t", 1000)) });
            Assert.That(parsed.Children.Single().Key, Is.EqualTo("1"));
            Assert.That(SocialData.DecodePixel(parsed["1"]).Value.Color, Is.EqualTo(2));
            var colors = new DataNode(new List<object> { true, null, true });
            Assert.That(colors.Children.Select(item => item.Key), Is.EqualTo(new[] { "0", "2" }));
        }

        private sealed class TestClock : IClock
        {
            public DateTime Now { get; set; } = new(2026, 12, 19, 11, 0, 0);
            public string DayKey => Clock.Key(Now);
        }

        private sealed class MemoryStore : ISaveStore
        {
            private string text;
            public GameState Load() => text == null ? new GameState() : JsonUtility.FromJson<GameState>(text);
            public void Save(GameState game) => text = JsonUtility.ToJson(game);
        }
    }
}
