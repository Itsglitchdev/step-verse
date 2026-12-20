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
                ("colors", progress.colors.ToDictionary(c => c.ToString(), _ => (object)true)));

        private static MissionProgress DecodeMissionProgress(DataNode node) => new()
        {
            earlySteps = (int)node["early"].Number,
            middaySteps = (int)node["midday"].Number,
            pixels = (int)node["pixels"].Number,
            colors = node["colors"].Children.Where(c => c.Value is true && int.TryParse(c.Key, out _))
                .Select(c => int.Parse(c.Key)).ToList()
        };

        public static string SourceName(StepSource source) => source switch
        {
            StepSource.Sensor => "sensor",
            StepSource.HealthConnect => "healthconnect",
            _ => "simulated"
        };

        public static GameState Reconcile(GameState local, GameState remote, string day)
        {
            if (remote == null)
                return local;
            SaveMigration.Apply(local);
            SaveMigration.Apply(remote);
            local.missionProgress ??= new MissionProgress();
            local.missionProgress.colors ??= new List<int>();
            local.unlocks ??= new List<string>();
            if (local.dayKey == day && (remote.dayKey != day || local.todaySteps > remote.todaySteps))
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
            remote.wardrobe = local.wardrobe;
            remote.league = local.league;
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
                [$"{user}/profile"] = Fields(("handle", handle), ("color", "green"), ("level", session.Level),
                    ("xp", s.lifetimeXp), ("createdAt", created)),
                [$"{user}/today"] = Fields(("dayKey", s.dayKey), ("steps", s.todaySteps), ("source", source),
                    ("milestoneMask", s.milestoneMask), ("inkSpent", s.inkSpent), ("bonusInk", s.bonusInk),
                                        ("missionsDone", Fields((SquadAwardKey, s.squadGoalAwarded), ("claims", s.missionClaims),
                        ("allClaimed", s.missionBonusClaimed), ("pivotClaims", s.pivotMissionClaims),
                        ("pivotAllClaimed", s.pivotMissionBonusClaimed))), ("chestClaimedMask", s.chestClaimedMask), ("saveVersion", s.saveVersion), ("missionProgress", EncodeMissionProgress(s.missionProgress)),
                    ("megaStampUsed", s.megaStampUsed), ("updatedAt", stamp)),
                [$"{user}/lifetime"] = Fields(("steps", s.lifetimeSteps), ("xp", s.lifetimeXp)),
                [$"{user}/streak"] = Fields(("count", s.streak.count), ("lastGoalDay", s.lastGoalDay ?? ""),
                    ("restTokens", s.streak.restTokens)),
                [$"{user}/unlocks"] = s.unlocks.GroupBy(UnlockGroup)
                    .ToDictionary(g => g.Key, g => (object)g.ToDictionary(k => k, _ => (object)true)),
                [$"leaderboard/{s.dayKey}/{uid}"] = Fields(("handle", handle), ("level", session.Level),
                    ("steps", s.todaySteps), ("source", source), ("updatedAt", stamp))
            };
            if (!string.IsNullOrEmpty(squad))
                fields[$"squadDaily/{s.dayKey}/{squad}/{uid}"] = s.todaySteps;
            return fields;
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
