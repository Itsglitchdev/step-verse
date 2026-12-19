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
            if (local.dayKey == day && (remote.dayKey != day || local.todaySteps > remote.todaySteps))
            {
                if (remote.dayKey == day)
                {
                    local.inkSpent = Math.Max(local.inkSpent, remote.inkSpent);
                    local.milestoneMask |= remote.milestoneMask;
                    if (!local.squadGoalAwarded && remote.squadGoalAwarded)
                    {
                        local.squadGoalAwarded = true;
                        local.bonusInk = Math.Max(local.bonusInk, remote.bonusInk);
                    }
                }
                return local;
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
            return state;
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
                    ("missionsDone", Fields((SquadAwardKey, s.squadGoalAwarded))), ("updatedAt", stamp)),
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
