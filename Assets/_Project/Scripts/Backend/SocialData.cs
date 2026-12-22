using System;
using System.Collections.Generic;
using System.Linq;

namespace StepVerse
{
    public static class SocialData
    {
        public const string SquadAwardKey = "_squadGoal";
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static Dictionary<string, object> Fields(params (string Key, object Value)[] fields) =>
            fields.ToDictionary(p => p.Key, p => p.Value);

        public static WallPixel? DecodePixel(DataNode node) =>
            node["c"].Exists && node["u"].Exists && node["t"].Exists
                ? new WallPixel((int)node["c"].Number, node["u"].Text, node["t"].Number)
                : null;

        public static Dictionary<string, object> EncodeMissionProgress(MissionProgress progress) =>
            Fields(("early", progress.earlySteps), ("midday", progress.middaySteps), ("pixels", progress.pixels),
                ("opened", progress.chestsOpened), ("equipped", progress.newItemsEquipped), ("rivals", progress.rivalsBeaten),
                ("colors", progress.colors.ToDictionary(c => c.ToString(), _ => (object)true)));

        private static MissionProgress DecodeMissionProgress(DataNode node) => new()
        {
            earlySteps = (int)node["early"].Number,
            middaySteps = (int)node["midday"].Number,
            pixels = (int)node["pixels"].Number,
            chestsOpened = (int)node["opened"].Number,
            newItemsEquipped = (int)node["equipped"].Number,
            rivalsBeaten = (int)node["rivals"].Number,
            colors = node["colors"].Children.Where(c => c.Value is true && int.TryParse(c.Key, out _))
                .Select(c => int.Parse(c.Key)).ToList()
        };

        public static string SourceName(StepSource source) => source switch
        {
            StepSource.Sensor => "sensor",
            StepSource.HealthConnect => "healthconnect",
            _ => "simulated"
        };

        public static GameState Reconcile(GameState local, GameState remote, string day,
            Func<GameState, IEnumerable<ChestReceipt>> settlePrevious = null)
        {
            if (remote == null)
                return local;
            SaveMigration.Apply(local);
            SaveMigration.Apply(remote);
            local.missionProgress ??= new MissionProgress();
            local.missionProgress.colors ??= new List<int>();
            local.unlocks ??= new List<string>();
            local.league = remote.league = LeagueWire.Reconcile(local.league, remote.league);
            MergeChestAndWardrobe(local, remote);
            int localBest = Math.Max(local.longestStreak, Math.Max(local.streak.count, local.streakAtDayStart.count));
            local.longestStreak = remote.longestStreak = Math.Max(localBest, remote.streak.count);
            remote.sensorReading = local.sensorReading;
            remote.preferSimulatedSteps = local.preferSimulatedSteps;
            if (local.dayKey == remote.dayKey && (local.hasSimulatedSteps || remote.hasSimulatedSteps))
            {
                local.hasSimulatedSteps = remote.hasSimulatedSteps = true;
                local.source = remote.source = StepSource.Simulated;
            }
            if (settlePrevious != null && local.dayKey != remote.dayKey)
            {
                var older = string.CompareOrdinal(local.dayKey, remote.dayKey) < 0 ? local : remote;
                if (!string.IsNullOrEmpty(older.dayKey) && string.CompareOrdinal(older.dayKey, day) < 0)
                {
                    var receipts = settlePrevious(older).ToArray();
                    if (older != local) local.pendingReveals.AddRange(receipts);
                    MergeChestAndWardrobe(local, remote);
                }
            }
            if (string.CompareOrdinal(local.dayKey, remote.dayKey) > 0 ||
                (local.dayKey == day && local.todaySteps > remote.todaySteps))
            {
                if (remote.dayKey == day)
                {
                    local.inkSpent = Math.Max(local.inkSpent, remote.inkSpent);
                    local.megaStampUsed |= remote.megaStampUsed;
                    local.chestClaimedMask |= remote.chestClaimedMask;
                    local.pivotMissionClaims |= remote.pivotMissionClaims;
                    local.pivotMissionBonusClaimed |= remote.pivotMissionBonusClaimed;
                    local.missionClaims |= remote.missionClaims;
                    local.missionBonusClaimed |= remote.missionBonusClaimed;
                    local.bonusInk = Math.Max(local.bonusInk, remote.bonusInk);
                    local.missionProgress.earlySteps = Math.Max(local.missionProgress.earlySteps, remote.missionProgress.earlySteps);
                    local.missionProgress.middaySteps = Math.Max(local.missionProgress.middaySteps, remote.missionProgress.middaySteps);
                    local.missionProgress.pixels = Math.Max(local.missionProgress.pixels, remote.missionProgress.pixels);
                    local.missionProgress.colors = local.missionProgress.colors.Union(remote.missionProgress.colors).ToList();
                    local.unlocks = local.unlocks.Union(remote.unlocks).ToList();
                    local.milestoneMask |= remote.milestoneMask;
                    if (!local.squadGoalAwarded && remote.squadGoalAwarded)
                    {
                        local.squadGoalAwarded = true;
                        local.bonusInk = Math.Max(local.bonusInk, remote.bonusInk);
                    }
                }
                return local;
            }

            remote.audioMuted = local.audioMuted;
            remote.musicEnabled = local.musicEnabled;
            remote.vibrationMuted = local.vibrationMuted;
            remote.pendingReveals = local.pendingReveals;
            remote.vault = local.vault;
            if (remote.dayKey == local.dayKey)
            {
                remote.chestClaimedMask |= local.chestClaimedMask;
                remote.pivotMissionClaims |= local.pivotMissionClaims;
                remote.pivotMissionBonusClaimed |= local.pivotMissionBonusClaimed;
                remote.bonusInk = Math.Max(remote.bonusInk, local.bonusInk);
                remote.unlocks = remote.unlocks.Union(local.unlocks).ToList();
            }
            remote.debugDayOffset = local.debugDayOffset;
            return remote;
        }

        public static GameState Decode(DataNode user, RuleSet rules)
        {
            if (!user.Exists)
                return null;
            var today = user["today"];
            var lifetime = user["lifetime"];
            var streak = user["streak"];
            var day = today["dayKey"].Text;
            bool goalHit = streak["lastGoalDay"].Text == day && today["steps"].Number >= rules.dailyGoal;
            var state = new GameState
            {
                dayKey = day,
                hasSimulatedSteps = today["hasSimulatedSteps"].True,
                wardrobe = DecodeWardrobe(user["wardrobe"]),
                league = LeagueWire.Decode(user["league"]) ?? new LeagueData(),
                legacyChestCoins = (int)user["lifetime"]["legacyChestCoins"].Number,
                chestLedger = DecodeReceipts(user["chestLedger"]),
                itemsEquippedToday = today["equippedToday"].Children.Where(pair => pair.Value is true).Select(pair => pair.Key).ToList(),
                legacyChestCreditMask = (int)today["legacyChestCreditMask"].Number,
                todaySteps = (int)today["steps"].Number,
                milestoneMask = (int)today["milestoneMask"].Number,
                inkSpent = (int)today["inkSpent"].Number,
                bonusInk = (int)today["bonusInk"].Number,
                squadGoalAwarded = today["missionsDone"][SquadAwardKey].True,
                megaStamps = goalHit ? rules.megaStampsPerGoal : 0,
                megaStampUsed = today["megaStampUsed"].True,
                saveVersion = (int)today["saveVersion"].Number,
                chestClaimedMask = (int)today["chestClaimedMask"].Number,
                pivotMissionClaims = (int)today["missionsDone"]["pivotClaims"].Number,
                pivotMissionBonusClaimed = today["missionsDone"]["pivotAllClaimed"].True,
                missionClaims = (int)today["missionsDone"]["claims"].Number,
                missionBonusClaimed = today["missionsDone"]["allClaimed"].True,
                missionProgress = DecodeMissionProgress(today["missionProgress"]),
                lastGoalDay = streak["lastGoalDay"].Text,
                lifetimeSteps = lifetime["steps"].Number,
                lifetimeXp = lifetime["xp"].Number,
                streak = new StreakState { count = (int)streak["count"].Number, restTokens = (int)streak["restTokens"].Number },
                source = today["source"].Text switch
                {
                    "sensor" => StepSource.Sensor,
                    "healthconnect" => StepSource.HealthConnect,
                    _ => StepSource.Simulated
                }
            };

            state.chestCoins = state.legacyChestCoins + state.chestLedger.Sum(receipt => receipt.coins);
            state.chestXp = state.chestLedger.Sum(receipt => receipt.xp);
            state.streakAtDayStart = state.streak;
            if (goalHit)
            {
                state.streakAtDayStart.count = Math.Max(0, state.streak.count - 1);
                if (state.streak.count > 0 && state.streak.count % rules.restTokenInterval == 0)
                    state.streakAtDayStart.restTokens = Math.Max(0, state.streak.restTokens - 1);
            }

            foreach (var group in user["unlocks"].Children)
                foreach (var unlock in new DataNode(group.Value).Children)
                    if (unlock.Value is true)
                        state.unlocks.Add(unlock.Key);
            state.unlocksAtDayStart.AddRange(state.unlocks);
            return SaveMigration.Apply(state, rules.pivot?.startingTier ?? 1);
        }

        public static Dictionary<string, object> Snapshot(string uid, string handle, string squad, long created,
            GameSession session)
        {
            var s = session.State;
            var stamp = Now;
            string source = SourceName(s.source);
            string user = $"users/{uid}";
            var fields = new Dictionary<string, object>
            {
                [$"{user}/profile"] = Fields(("handle", handle), ("name", handle.Split('#')[0]), ("tag", handle.Contains("#") ? handle.Split('#')[1] : "AAA"), ("color", session.State.profileColor), ("level", session.Level),
                    ("xp", s.lifetimeXp), ("createdAt", created)),
                [$"{user}/today"] = Fields(("dayKey", s.dayKey), ("steps", s.todaySteps), ("source", source), ("hasSimulatedSteps", s.hasSimulatedSteps),
                    ("milestoneMask", s.milestoneMask), ("inkSpent", s.inkSpent), ("bonusInk", s.bonusInk),
                                        ("missionsDone", Fields((SquadAwardKey, s.squadGoalAwarded), ("claims", s.missionClaims),
                        ("allClaimed", s.missionBonusClaimed), ("pivotClaims", s.pivotMissionClaims),
                        ("pivotAllClaimed", s.pivotMissionBonusClaimed))), ("chestClaimedMask", s.chestClaimedMask), ("saveVersion", s.saveVersion), ("missionProgress", EncodeMissionProgress(s.missionProgress)),
                    ("megaStampUsed", s.megaStampUsed), ("legacyChestCreditMask", s.legacyChestCreditMask),
                    ("equippedToday", Keys(s.itemsEquippedToday)), ("updatedAt", stamp)),
                [$"{user}/lifetime"] = Fields(("steps", s.lifetimeSteps), ("xp", s.lifetimeXp), ("legacyChestCoins", s.legacyChestCoins)),
                [$"{user}/wardrobe"] = EncodeWardrobe(s.wardrobe),
                [$"{user}/streak"] = Fields(("count", s.streak.count), ("lastGoalDay", s.lastGoalDay ?? ""),
                    ("restTokens", s.streak.restTokens)),
                [$"{user}/unlocks"] = s.unlocks.GroupBy(UnlockGroup)
                    .ToDictionary(g => g.Key, g => (object)g.ToDictionary(k => k, _ => (object)true)),
                [$"leaderboard/{s.dayKey}/{uid}"] = Fields(("handle", handle), ("level", session.Level),
                    ("steps", s.todaySteps), ("source", source), ("updatedAt", stamp),
                    ("look", LookCode.Build(s.wardrobe.equipped)), ("title", s.wardrobe.equippedTitle ?? ""))
            };
            foreach (var receipt in s.chestLedger)
                fields[$"{user}/chestLedger/{receipt.dayKey}_{receipt.index}"] = Fields(
                    ("day", receipt.dayKey), ("index", receipt.index), ("coins", receipt.coins), ("xp", receipt.xp),
                    ("item", receipt.itemId));
            if (!string.IsNullOrEmpty(squad))
                fields[$"squadDaily/{s.dayKey}/{squad}/{uid}"] = s.todaySteps;
            return fields;
        }

        private static Dictionary<string, object> Keys(IEnumerable<string> values) =>
            values.Distinct().ToDictionary(value => value, _ => (object)true);

        internal static Dictionary<string, object> EncodeWardrobe(WardrobeData data)
        {
            var look = data.equipped;
            var equipped = Fields(("head", look.head), ("face", look.face), ("body", look.body), ("feet", look.feet));
            return Fields(("owned", Keys(data.owned)), ("equipped", equipped),
                ("dropsSeedIndex", data.dropsSeedIndex), ("equippedAt", data.equippedAt),
                ("setTitles", Keys(data.setTitles)), ("title", data.equippedTitle), ("glow", data.glow));
        }

        private static WardrobeData DecodeWardrobe(DataNode node) => new()
        {
            owned = node["owned"].Children.Where(pair => pair.Value is true).Select(pair => pair.Key).ToList(),
            equipped = new WardrobeLook { head = Optional(node["equipped"]["head"].Text),
                face = Optional(node["equipped"]["face"].Text), body = Optional(node["equipped"]["body"].Text),
                feet = Optional(node["equipped"]["feet"].Text) },
            dropsSeedIndex = (int)node["dropsSeedIndex"].Number,
            equippedAt = node["equippedAt"].Number,
            setTitles = node["setTitles"].Children.Where(pair => pair.Value is true).Select(pair => pair.Key).ToList(),
            equippedTitle = Optional(node["title"].Text),
            glow = node["glow"].True
        };

        private static string Optional(string value) => string.IsNullOrEmpty(value) ? null : value;

        private static List<ChestReceipt> DecodeReceipts(DataNode node) => node.Children
            .Select(pair => new DataNode(pair.Value))
            .Where(value => value["day"].Exists && value["index"].Exists)
            .Select(value => new ChestReceipt { dayKey = value["day"].Text, index = (int)value["index"].Number,
                coins = (int)value["coins"].Number, xp = (int)value["xp"].Number, itemId = Optional(value["item"].Text) })
            .ToList();

        private static void MergeChestAndWardrobe(GameState local, GameState remote)
        {
            var wardrobe = WardrobeRules.Merge(local.wardrobe, remote.wardrobe);
            var ledger = remote.chestLedger.Concat(local.chestLedger).GroupBy(receipt => receipt.Key)
                .Select(group => group.First()).ToList();
            int legacy = Math.Max(local.legacyChestCoins, remote.legacyChestCoins);
            int coins = legacy + ledger.Sum(receipt => receipt.coins);
            int xp = ledger.Sum(receipt => receipt.xp);
            foreach (var state in new[] { local, remote })
            {
                state.lifetimeXp = state.lifetimeXp - state.chestXp + xp;
                state.legacyChestCoins = legacy;
                state.chestCoins = coins;
                state.chestXp = xp;
                state.chestLedger = ledger;
                state.wardrobe = wardrobe;
                foreach (var receipt in ledger)
                    if (receipt.dayKey == state.dayKey && receipt.index >= 0 && receipt.index < 4)
                        state.chestClaimedMask |= 1 << receipt.index;
            }
            if (local.dayKey != remote.dayKey) return;
            var equipped = local.itemsEquippedToday.Union(remote.itemsEquippedToday).ToList();
            int opened = Math.Max(Math.Max(local.missionProgress.chestsOpened, remote.missionProgress.chestsOpened),
                ledger.Count(receipt => receipt.dayKey == local.dayKey));
            int rivals = Math.Max(local.missionProgress.rivalsBeaten, remote.missionProgress.rivalsBeaten);
            foreach (var state in new[] { local, remote })
            {
                state.missionProgress.rivalsBeaten = rivals;
                state.itemsEquippedToday = equipped;
                state.missionProgress.chestsOpened = opened;
                state.missionProgress.newItemsEquipped = equipped.Count;
            }
        }

        private static string UnlockGroup(string name)
        {
            if (name.Contains("palette", StringComparison.OrdinalIgnoreCase)) return "palettes";
            if (name.Contains("brush", StringComparison.OrdinalIgnoreCase)) return "brushes";
            if (name.Contains("skin", StringComparison.OrdinalIgnoreCase) || name == "Default gremlin") return "skins";
            if (name is "Outside Legend" or "Certified Grass Toucher") return "titles";
            return "stickers";
        }
    }
}
