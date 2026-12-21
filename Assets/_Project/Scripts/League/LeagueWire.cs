using System.Collections.Generic;
using System.Linq;

namespace StepVerse
{
    public static class LeagueWire
    {
        public static Dictionary<string, object> Encode(LeagueData data) => SocialData.Fields(
            ("tier", data.tier), ("weekKey", data.weekKey), ("groupId", data.groupId),
            ("lastProcessedWeekKey", data.lastProcessedWeekKey), ("lastRank", data.lastRank), ("lastResult", data.lastResult),
            ("weekResultPending", data.weekResultPending), ("lastSeenRank", data.lastSeenRank),
            ("lastSeenSteps", data.lastSeenSteps), ("lastSeenAt", data.lastSeenAt), ("lastSeenReadyMask", data.lastSeenReadyMask),
            ("lastSeenDayKey", data.lastSeenDayKey),
            ("days", data.days.GroupBy(day => day.key).ToDictionary(g => g.Key, g => (object)g.Max(day => day.steps))),
            ("simulatedDays", data.simulatedDays.Distinct().ToDictionary(day => day, _ => (object)true)));

        public static LeagueData Decode(DataNode node)
        {
            if (!node.Exists) return null;
            return new LeagueData
            {
                tier = (int)node["tier"].Number,
                weekKey = node["weekKey"].Text,
                groupId = node["groupId"].Text,
                lastProcessedWeekKey = node["lastProcessedWeekKey"].Text,
                lastRank = (int)node["lastRank"].Number,
                lastResult = node["lastResult"].Text,
                weekResultPending = node["weekResultPending"].True,
                lastSeenRank = (int)node["lastSeenRank"].Number,
                lastSeenSteps = node["lastSeenSteps"].Number,
                lastSeenAt = node["lastSeenAt"].Number,
                lastSeenReadyMask = (int)node["lastSeenReadyMask"].Number,
                lastSeenDayKey = node["lastSeenDayKey"].Text,
                simulatedDays = node["simulatedDays"].Children.Where(day => day.Value is true).Select(day => day.Key).ToList(),
                days = node["days"].Children.Select(day => new LeagueDay { key = day.Key, steps = (int)new DataNode(day.Value).Number }).ToList()
            };
        }

        public static LeagueData Reconcile(LeagueData local, LeagueData server)
        {
            if (server == null) return local;
            if (local == null) return server;
            var result = string.CompareOrdinal(local.weekKey, server.weekKey) > 0 ||
                (local.weekKey == server.weekKey && !string.IsNullOrEmpty(local.lastProcessedWeekKey) &&
                    string.CompareOrdinal(local.lastProcessedWeekKey, server.lastProcessedWeekKey) > 0)
                ? local : server;
            if (!string.IsNullOrEmpty(local.lastProcessedWeekKey) && local.lastProcessedWeekKey == server.lastProcessedWeekKey)
                result.weekResultPending = local.weekResultPending && server.weekResultPending;
            var latestSeen = local.lastSeenAt >= server.lastSeenAt ? local : server;
            result.lastSeenSteps = latestSeen.lastSeenSteps;
            result.lastSeenRank = latestSeen.lastSeenRank;
            result.lastSeenAt = latestSeen.lastSeenAt;
            result.lastSeenReadyMask = latestSeen.lastSeenReadyMask;
            result.lastSeenRows = latestSeen.lastSeenRows;
            result.lastSeenDayKey = latestSeen.lastSeenDayKey;
            result.simulatedDays = local.simulatedDays.Union(server.simulatedDays).ToList();
            result.days = local.days.Concat(server.days).GroupBy(day => day.key)
                .Select(group => new LeagueDay { key = group.Key, steps = group.Max(day => day.steps) }).ToList();
            return result;
        }

        public static Dictionary<string, object> Score(LeagueEntry entry) => SocialData.Fields(
            ("handle", entry.handle), ("look", entry.look), ("title", entry.title), ("color", entry.color), ("steps", entry.steps),
            ("source", entry.source), ("updatedAt", SocialData.Now));

        public static LeagueEntry DecodeScore(string id, DataNode data) => new()
        {
            id = id, handle = data["handle"].Text, look = data["look"].Text, title = data["title"].Text,
            steps = (int)data["steps"].Number, source = data["source"].Text, color = (int)data["color"].Number
        };
    }
}
