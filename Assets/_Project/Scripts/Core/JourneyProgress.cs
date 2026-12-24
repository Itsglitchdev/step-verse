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
        public int legacyReal;
        public int importedRealTotal;
        public List<DeviceWalkingTotal> walkingDevices;
    }

    [Serializable]
    public sealed class DeviceWalkingTotal
    {
        public string device;
        public int steps;
    }

    [Serializable]
    public sealed class JourneyProgress
    {
        public enum CornerChoice { None, Company, WarmDrink }
        public CornerChoice cornerChoice;
        public bool cornerChoiceRequired;
        public bool cornerOutcomeRead;
        public bool cornerEndingRead;

        public void EnableCornerChoice(int goal)
        {
            if (episode == 0 && episodeSteps < goal) cornerChoiceRequired = true;
        }

        public bool ChooseAtCorner(CornerChoice choice, int[] gates)
        {
            if (episode != 0 || !cornerChoiceRequired || cornerChoice != CornerChoice.None ||
                Page(gates) < 1 || (choice != CornerChoice.Company && choice != CornerChoice.WarmDrink))
                return false;
            cornerChoice = choice;
            return true;
        }

        [Serializable]
        public sealed class EpisodeDecision
        {
            public int episode;
            public int option;
            public bool outcomeRead;
            public bool endingRead;
        }

        public List<EpisodeDecision> episodeDecisions = new();
        public int branchFromEpisode;

        public void EnableEpisodeChoices(int goal)
        {
            if (branchFromEpisode == 0)
                branchFromEpisode = Math.Max(1, episode + (episodeSteps >= goal ? 1 : 0));
        }

        public bool HasEpisodeChoice =>
            branchFromEpisode > 0 && episode >= branchFromEpisode && episode < JourneyStories.Forks.Length;

        private EpisodeDecision CurrentDecision => episodeDecisions?.Find(item => item.episode == episode);
        public int EpisodeOption => CurrentDecision?.option ?? 0;

        public bool ChooseEpisodeOption(int option, int[] gates)
        {
            if (!HasEpisodeChoice || EpisodeOption != 0 || (option != 1 && option != 2) ||
                Page(gates) < JourneyStories.Forks[episode].Page) return false;
            episodeDecisions ??= new List<EpisodeDecision>();
            episodeDecisions.Add(new EpisodeDecision { episode = episode, option = option });
            return true;
        }

        public bool RecordReading(int page, int[] gates)
        {
            if (episode == 0 && cornerChoice != CornerChoice.None)
            {
                if (page == 2 && !cornerOutcomeRead) { cornerOutcomeRead = true; return true; }
                if (page == gates.Length - 1 && !cornerEndingRead) { cornerEndingRead = true; return true; }
            }
            else if (HasEpisodeChoice && CurrentDecision is EpisodeDecision decision)
            {
                if (page == JourneyStories.Forks[episode].Page + 1 && !decision.outcomeRead)
                {
                    decision.outcomeRead = true;
                    return true;
                }
                if (page == gates.Length - 1 && !decision.endingRead)
                {
                    decision.endingRead = true;
                    return true;
                }
            }
            return false;
        }

        public int ReadablePage(int[] gates)
        {
            int unlocked = Page(gates);
            if (episode == 0 && cornerChoiceRequired && cornerChoice == CornerChoice.None) return Math.Min(1, unlocked);
            if (HasEpisodeChoice && EpisodeOption == 0) return Math.Min(JourneyStories.Forks[episode].Page, unlocked);
            return unlocked;
        }

        public int ResumePage(int[] gates)
        {
            int unlocked = ReadablePage(gates);
            if (episode == 0 && cornerChoiceRequired && !cornerOutcomeRead) return Math.Min(1, unlocked);
            if (HasEpisodeChoice && CurrentDecision?.outcomeRead != true)
                return Math.Min(JourneyStories.Forks[episode].Page, unlocked);
            return unlocked;
        }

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

        public bool HasFinishedJourney(int goal, int episodeCount) =>
            episodeCount > 0 && episode >= episodeCount - 1 && episodeSteps >= goal &&
            (!HasEpisodeChoice || CurrentDecision?.endingRead == true);

        public string StoryReturnMilestone(DateTime now, int goal)
        {
            if (episodeSteps >= goal || CurrentStreak(now, goal) > 0) return null;
            string beforeYesterday = Clock.Key(now.Date.AddDays(-2));
            return days.Where(day => day.steps >= goal && string.CompareOrdinal(day.date, beforeYesterday) <= 0)
                .Select(day => day.date).OrderByDescending(date => date, StringComparer.Ordinal).FirstOrDefault();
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
            if (episode == 0 && cornerChoiceRequired && !cornerEndingRead) return false;
            if (HasEpisodeChoice && CurrentDecision?.endingRead != true) return false;
            if (episodeSteps < goal || string.IsNullOrEmpty(completedDate) ||
                string.CompareOrdinal(Clock.Key(date), completedDate) <= 0 || episode + 1 >= count)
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

        // Reconcile daily cumulative totals by high-water mark. Both devices may
        // have read the same walk, so summing complete days would double-credit it.
        public void ReconcileWalkingHistory(JourneyProgress remote, DateTime now, int goal, int episodeCount)
        {
            if (remote == null) return;
            if (remote.branchFromEpisode > 0)
                branchFromEpisode = branchFromEpisode == 0 ? remote.branchFromEpisode :
                    Math.Min(branchFromEpisode, remote.branchFromEpisode);
            episodeDecisions ??= new List<EpisodeDecision>();
            if (remote.episodeDecisions != null)
            {
                foreach (var incoming in remote.episodeDecisions)
                {
                    if (incoming == null || (incoming.option != 1 && incoming.option != 2)) continue;
                    var chosen = episodeDecisions.Find(item => item.episode == incoming.episode);
                    bool sameChoice = chosen?.option == incoming.option;
                    if (chosen == null)
                    {
                        chosen = new EpisodeDecision { episode = incoming.episode };
                        episodeDecisions.Add(chosen);
                    }
                    chosen.option = incoming.option;
                    chosen.outcomeRead = incoming.outcomeRead || (sameChoice && chosen.outcomeRead);
                    chosen.endingRead = incoming.endingRead || (sameChoice && chosen.endingRead);
                }
            }
            cornerChoiceRequired |= remote.cornerChoiceRequired;
            if (remote.cornerChoice != CornerChoice.None)
            {
                if (cornerChoice != remote.cornerChoice)
                {
                    cornerOutcomeRead = false;
                    cornerEndingRead = false;
                }
                cornerChoice = remote.cornerChoice;
                cornerOutcomeRead |= remote.cornerOutcomeRead;
                cornerEndingRead |= remote.cornerEndingRead;
            }
            days ??= new List<JourneyDay>();
            if (remote.episode > episode || (remote.episode == episode && remote.episodeSteps > episodeSteps))
            {
                episode = remote.episode;
                episodeSteps = remote.episodeSteps;
                completedDate = remote.completedDate;
            }
            int extraToday = 0;
            string today = Clock.Key(now);
            foreach (var incoming in remote.days ?? new List<JourneyDay>())
            {
                var day = days.FirstOrDefault(d => d.date == incoming.date);
                if (day == null)
                {
                    day = new JourneyDay { date = incoming.date };
                    days.Add(day);
                }
                int previousTotal = Math.Max(day.steps, incoming.steps);
                int real = MergeWalkingTotals(day, incoming);
                day.simulatedSteps = Math.Min(Math.Max(day.simulatedSteps, incoming.simulatedSteps), Math.Max(0, 20000 - real));
                day.steps = Math.Clamp(real + day.simulatedSteps, 0, 20000);
                if (day.date == today) extraToday = Math.Max(0, day.steps - previousTotal);
            }
            lifetimeSteps = Math.Max(Math.Max(lifetimeSteps, remote.lifetimeSteps), days.Sum(d => (long)d.steps));
            if (extraToday > 0 && episodeSteps < goal)
            {
                episodeSteps = Math.Min(goal, episodeSteps + extraToday);
                if (episodeSteps == goal) completedDate = today;
            }
            AdvanceIfReady(now, goal, episodeCount);
        }

        public void CreditWalking(DateTime day, string device, int sensorDelta, int? healthTotal, int goal, int episodeCount)
        {
            var record = Today(day);
            EnableWalkingTotals(record);
            if (healthTotal.HasValue)
                record.importedRealTotal = Math.Max(record.importedRealTotal, Math.Clamp(healthTotal.Value, 0, 20000));
            else if (sensorDelta > 0)
            {
                var entry = record.walkingDevices.FirstOrDefault(item => item.device == device);
                if (entry == null)
                {
                    entry = new DeviceWalkingTotal { device = device };
                    record.walkingDevices.Add(entry);
                }
                entry.steps = (int)Math.Min(20000L, (long)entry.steps + sensorDelta);
            }
            int credited = Math.Max(0, record.steps - record.simulatedSteps);
            Add(Math.Max(0, WalkingTotal(record) - credited), false, day, goal, episodeCount);
        }

        private static void EnableWalkingTotals(JourneyDay day)
        {
            if (day.walkingDevices != null) return;
            day.legacyReal = Math.Max(0, day.steps - day.simulatedSteps);
            day.walkingDevices = new List<DeviceWalkingTotal>();
        }

        private static int WalkingTotal(JourneyDay day) => (int)Math.Min(20000L,
            Math.Max(day.importedRealTotal, day.legacyReal + day.walkingDevices.Sum(device => (long)device.steps)));

        private static int MergeWalkingTotals(JourneyDay local, JourneyDay remote)
        {
            int previous = Math.Max(local.steps - local.simulatedSteps, remote.steps - remote.simulatedSteps);
            if (local.walkingDevices == null && remote.walkingDevices == null) return previous;
            EnableWalkingTotals(local);
            int remoteLegacy = remote.walkingDevices == null ? remote.steps - remote.simulatedSteps : remote.legacyReal;
            local.legacyReal = Math.Max(local.legacyReal, remoteLegacy);
            local.importedRealTotal = Math.Max(local.importedRealTotal, remote.importedRealTotal);
            foreach (var incoming in remote.walkingDevices ?? new List<DeviceWalkingTotal>())
            {
                var entry = local.walkingDevices.FirstOrDefault(item => item.device == incoming.device);
                if (entry == null) local.walkingDevices.Add(new DeviceWalkingTotal { device = incoming.device, steps = incoming.steps });
                else entry.steps = Math.Max(entry.steps, incoming.steps);
            }
            return Math.Max(previous, WalkingTotal(local));
        }

        public bool ContainsProgressFrom(JourneyProgress previous)
        {
            if (previous == null || lifetimeSteps <= previous.lifetimeSteps || episode < previous.episode ||
                (episode == previous.episode && episodeSteps < previous.episodeSteps)) return false;
            if (previous.cornerChoice != CornerChoice.None &&
                (cornerChoice != previous.cornerChoice ||
                 (previous.cornerOutcomeRead && !cornerOutcomeRead) ||
                 (previous.cornerEndingRead && !cornerEndingRead))) return false;
            if (previous.episodeDecisions != null && previous.episodeDecisions.Any(old => old != null &&
                !(episodeDecisions?.Any(current => current != null && current.episode == old.episode &&
                    current.option == old.option && (!old.outcomeRead || current.outcomeRead) &&
                    (!old.endingRead || current.endingRead)) ?? false))) return false;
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

