using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace StepVerse
{
    public static class WeekKey
    {
        public const int Days = 7;
        public static DateTime Start(DateTime local) => local.Date.AddDays(-(((int)local.DayOfWeek + 6) % Days));
        public static string From(DateTime local) => FormattableString.Invariant(
            $"{ISOWeek.GetYear(local):0000}-W{ISOWeek.GetWeekOfYear(local):00}");
        public static DateTime Start(string key)
        {
            if (key == null || key.Length != 8 || key.Substring(4, 2) != "-W" ||
                !int.TryParse(key.Substring(0, 4), out int year) || !int.TryParse(key.Substring(6), out int week) ||
                year < 1 || year > 9999 || week < 1 || week > ISOWeek.GetWeeksInYear(year))
                throw new FormatException("Invalid ISO week: " + key);
            return ISOWeek.ToDateTime(year, week, DayOfWeek.Monday);
        }
    }

    public static class StableHash
    {
        public static ulong Of(string value)
        {
            ulong hash = 14695981039346656037UL;
            foreach (byte c in Encoding.UTF8.GetBytes(value ?? ""))
                hash = unchecked((hash ^ c) * 1099511628211UL);
            return hash;
        }
    }

    public struct SplitMix64
    {
        private ulong state;
        public SplitMix64(ulong seed) => state = seed;
        public ulong Next()
        {
            unchecked
            {
                ulong z = state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
        public int Index(int count) => (int)(Next() % (ulong)count);
    }

    [Serializable]
    public sealed class LeagueEntry
    {
        public string id, handle, look, title, source;
        public int steps, color;
        public bool sim, online;
        public string DisplayName => sim ? $"{handle} [SIM]" : handle;
    }

    [Serializable]
    public sealed class LeagueDay
    {
        public string key;
        public int steps;
    }

    public static class WeeklyScore
    {
        public static int Sum(IEnumerable<LeagueDay> days, string week, int limit)
        {
            var start = WeekKey.Start(week);
            var end = start.AddDays(WeekKey.Days);
            return days.Where(day => DateTime.TryParseExact(day.key, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date) && date >= start && date < end)
                .GroupBy(day => day.key).Sum(group => group.Max(day => Math.Clamp(day.steps, 0, limit)));
        }
    }

    public sealed class BotModel
    {
        private readonly PivotConfig config;
        private readonly string[][] picks;
        public BotModel(PivotConfig config, IEnumerable<ItemDefinition> items)
        {
            this.config = config;
            picks = Enum.GetValues(typeof(ItemSlot)).Cast<ItemSlot>().Select(slot =>
                items.Where(item => item.slot == slot).Select(item => item.id).OrderBy(id => id, StringComparer.Ordinal)
                    .DefaultIfEmpty("-").ToArray()).ToArray();
        }

        public LeagueEntry Evaluate(string botId, long seed, string weekKey, DateTime now)
        {
            var fixedRandom = new SplitMix64(unchecked((ulong)seed) ^ StableHash.Of(botId));
            int target = config.botDailyTargetMin + fixedRandom.Index(config.botDailyTargetMax - config.botDailyTargetMin + 1);
            bool early = fixedRandom.Index(2) == 0;
            int color = fixedRandom.Index(config.botColors.Length);
            string name = config.botNames[fixedRandom.Index(config.botNames.Length)];
            string look = string.Join(".", picks.Select(options =>
            {
                int index = fixedRandom.Index(options.Length);
                return options[index];
            }));
            var weekly = new SplitMix64(StableHash.Of(weekKey) ^ unchecked((ulong)seed));
            int low = weekly.Index(WeekKey.Days);
            var start = WeekKey.Start(weekKey);
            double hour = now.TimeOfDay.TotalHours;
            int begin = early ? config.botEarlyStart : config.botLateStart;
            int end = early ? config.botEarlyEnd : config.botLateEnd;
            double t = Math.Clamp((hour - begin) / (end - begin), 0, 1);
            double smooth = t * t * (3 - 2 * t);
            int score = 0;
            for (int day = 0; day < WeekKey.Days; day++)
            {
                var date = start.AddDays(day);
                if (date > now.Date) break;
                int total = Math.Min(config.dailyLeagueCap, day == low ? (int)(target * config.botRestFraction) : target);
                score += date == now.Date ? (int)(total * smooth) : total;
            }
            name = HandleFormatter.Plain(name, TagGenerator.Candidates(botId + seed, name, 1).First());
            return new LeagueEntry { id = botId, handle = name, steps = score, sim = true, source = "SIM",
                look = look, color = config.botColors[color] };
        }
    }

    public enum PromotionResult { Stayed, Promoted, Demoted }

    public static class LeagueEngine
    {
        public static LeagueEntry[] Rank(IEnumerable<LeagueEntry> entries) =>
            entries.OrderByDescending(entry => entry.steps).ThenBy(entry => entry.id, StringComparer.Ordinal).ToArray();

        public static int Position(IReadOnlyList<LeagueEntry> rows, string uid)
        {
            for (int i = 0; i < rows.Count; i++)
                if (rows[i].id == uid) return i + 1;
            return 0;
        }

        public static PromotionResult Result(int rank, int tier, PivotConfig config)
        {
            if (rank > 0 && rank <= config.promoteTop && tier < config.tierNames.Length) return PromotionResult.Promoted;
            if (rank > config.groupSize - config.demoteBottom && rank <= config.groupSize && tier > 1)
                return PromotionResult.Demoted;
            return PromotionResult.Stayed;
        }

        public static bool ApplyWeek(LeagueData state, string oldWeek, int rank, PivotConfig config)
        {
            if (rank <= 0 || oldWeek == state.lastProcessedWeekKey) return false;
            var result = Result(rank, state.tier, config);
            state.tier += result == PromotionResult.Promoted ? 1 : result == PromotionResult.Demoted ? -1 : 0;
            state.lastProcessedWeekKey = oldWeek;
            state.lastRank = rank;
            state.lastResult = result.ToString();
            state.weekResultPending = true;
            return true;
        }

        public static int RankDelta(int before, int after) => before > 0 && after > 0 ? before - after : 0;

        public static (LeagueEntry Entry, int Needed) FindRival(IReadOnlyList<LeagueEntry> rows, string uid)
        {
            int rank = Position(rows, uid);
            return rank <= 1 ? (null, 0) : (rows[rank - 2], rows[rank - 2].steps - rows[rank - 1].steps + 1);
        }

        public static (LeagueEntry[] Passed, LeagueEntry[] PassedBy) Passes(
            IReadOnlyList<LeagueEntry> before, IReadOnlyList<LeagueEntry> after, string uid)
        {
            int previous = Position(before, uid);
            int current = Position(after, uid);
            if (previous == 0 || current == 0) return (Array.Empty<LeagueEntry>(), Array.Empty<LeagueEntry>());
            var high = before.Take(previous - 1).Select(entry => entry.id).ToHashSet(StringComparer.Ordinal);
            var low = before.Skip(previous).Select(entry => entry.id).ToHashSet(StringComparer.Ordinal);
            return (after.Skip(current).Where(entry => high.Contains(entry.id)).ToArray(),
                after.Take(current - 1).Where(entry => low.Contains(entry.id)).ToArray());
        }

        public static bool ShouldReveal(long steps, int before, int after, int newReadyMask, int minimum) =>
            steps >= minimum || RankDelta(before, after) != 0 || newReadyMask != 0;
    }

    public static class GroupPlanner
    {
        public static string Choose(IEnumerable<(string Id, int RealCount)> groups, int capacity) =>
            groups.FirstOrDefault(group => group.RealCount < capacity).Id;

        public static LeagueEntry[] Fill(IReadOnlyCollection<LeagueEntry> real, IEnumerable<LeagueEntry> bots, int size) =>
            real.Concat(bots.Take(Math.Max(0, size - real.Count))).ToArray();
    }
}
