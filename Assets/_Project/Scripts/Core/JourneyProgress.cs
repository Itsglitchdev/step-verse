using System;
using System.Collections.Generic;
using System.Linq;

namespace StepVerse
{
    [Serializable]
    public sealed class JourneyDay
    {
        public string date;
        public int steps;
        public int simulatedSteps;
    }

    [Serializable]
    public sealed class JourneyProgress
    {
        public int episode;
        public int episodeSteps;
        public string completedDate;
        public long lifetimeSteps;
        public List<JourneyDay> days = new();
        public SavedSensorReading sensor = new();
        public bool soundOff, musicOff, vibrationOff;

        public int Page(int[] gates) => Array.FindLastIndex(gates, gate => episodeSteps >= gate);
        public long Xp => lifetimeSteps / 4;
        public int Level
        {
            get
            {
                long cost = 50;
                int level = 0;
                while (Xp >= cost && cost <= long.MaxValue / 2)
                {
                    level++;
                    cost *= 2;
                }
                return level;
            }
        }
        public long Coins => lifetimeSteps / 100;

        public float LevelProgress
        {
            get
            {
                long current = 0, next = 50;
                while (Xp >= next && next <= long.MaxValue / 2)
                {
                    current = next;
                    next *= 2;
                }
                return (float)Math.Clamp((double)(Xp - current) / (next - current), 0, 1);
            }
        }

        public int LongestStreak(int dailyGoal)
        {
            var dates = days.Where(day => day.steps >= dailyGoal)
                .Select(day => day.date).Distinct().OrderBy(day => day, StringComparer.Ordinal);
            DateTime? previous = null;
            int current = 0, best = 0;
            foreach (string date in dates)
            {
                if (!DateTime.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var completed)) continue;
                current = previous.HasValue && (completed - previous.Value).Days == 1 ? current + 1 : 1;
                best = Math.Max(best, current);
                previous = completed;
            }
            return best;
        }

        public int CurrentStreak(DateTime date, int dailyGoal)
        {
            var completed = new HashSet<string>(days.Where(day => day.steps >= dailyGoal).Select(day => day.date));
            var cursor = date.Date;
            if (!completed.Contains(Clock.Key(cursor))) cursor = cursor.AddDays(-1);
            int count = 0;
            while (completed.Contains(Clock.Key(cursor)))
            {
                count++;
                cursor = cursor.AddDays(-1);
            }
            return count;
        }

        public JourneyDay Today(DateTime date)
        {
            string key = Clock.Key(date);
            var day = days.FirstOrDefault(item => item.date == key);
            if (day != null) return day;
            day = new JourneyDay { date = key };
            days.Add(day);
            return day;
        }

        public bool AdvanceIfReady(DateTime date, int goal, int count)
        {
            if (episodeSteps < goal || completedDate == Clock.Key(date) || episode + 1 >= count)
                return false;
            episode++;
            episodeSteps = 0;
            completedDate = null;
            return true;
        }

        public void Add(int delta, bool simulated, DateTime date, int goal, int count)
        {
            if (delta <= 0) return;
            var day = Today(date);
            int accepted = Math.Min(delta, Math.Max(0, 20000 - day.steps));
            if (accepted <= 0) return;
            day.steps += accepted;
            if (simulated) day.simulatedSteps += accepted;
            lifetimeSteps += accepted;
            AdvanceIfReady(date, goal, count);
            if (episodeSteps < goal)
            {
                episodeSteps = Math.Min(goal, episodeSteps + accepted);
                if (episodeSteps == goal) completedDate = Clock.Key(date);
            }
        }

        public void AddHistoricalSimulatedGoal(DateTime date, int goal)
        {
            var day = Today(date);
            int delta = Math.Max(0, goal - day.steps);
            day.steps += delta;
            day.simulatedSteps += delta;
            lifetimeSteps += delta;
        }

        public bool ContainsProgressFrom(JourneyProgress previous)
        {
            if (previous == null || lifetimeSteps <= previous.lifetimeSteps || episode < previous.episode ||
                (episode == previous.episode && episodeSteps < previous.episodeSteps)) return false;
            return previous.days == null || previous.days.All(old => days != null &&
                days.Any(day => day.date == old.date && day.steps >= old.steps &&
                    day.steps - day.simulatedSteps >= old.steps - old.simulatedSteps));
        }

        public int MissingRealStepsForTotal(DateTime date, long measuredSteps)
        {
            var day = Today(date);
            int realSteps = Math.Max(0, day.steps - day.simulatedSteps);
            long cappedTotal = Math.Clamp(measuredSteps, 0, 20000);
            return (int)Math.Max(0, cappedTotal - realSteps);
        }

        public int Total(DateTime from, DateTime through, bool realOnly)
        {
            string first = Clock.Key(from), last = Clock.Key(through);
            return days.Where(day => string.CompareOrdinal(day.date, first) >= 0 && string.CompareOrdinal(day.date, last) <= 0)
                .Sum(day => realOnly ? Math.Max(0, day.steps - day.simulatedSteps) : day.steps);
        }
    }
}

