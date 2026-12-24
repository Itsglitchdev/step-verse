using System;

namespace StepVerse.Gameplay.Story
{
    internal sealed class JourneyStoryController
    {
        private readonly int[] _gates;
        public JourneyProgress Progress { get; }
        public int Page { get; private set; }
        public int Goal => _gates[PageCount - 1];
        public int PageCount => _gates.Length;
        public int ReadablePage => Progress.ReadablePage(_gates);
        public int Episode => Progress.episode;
        public int SelectedOption => Episode == 0 ? (int)Progress.cornerChoice : Progress.EpisodeOption;
        public bool IsChoosing => Page == JourneyStories.Forks[Episode].Page && SelectedOption == 0 &&
            (Episode == 0 ? Progress.cornerChoiceRequired : Progress.HasEpisodeChoice);
        public bool IsJourneyComplete => Progress.HasFinishedJourney(Goal, JourneyStories.Stories.Length);

        public JourneyStoryController(JourneyProgress progress, int[] gates)
        {
            Progress = progress;
            _gates = gates;
        }

        public bool Resume(DateTime date)
        {
            Progress.episode = Math.Clamp(Episode, 0, JourneyStories.Stories.Length - 1);
            bool advanced = AdvanceDay(date);
            Progress.EnableCornerChoice(Goal);
            Progress.EnableEpisodeChoices(Goal);
            Page = Progress.ResumePage(_gates);
            return advanced;
        }

        public bool AdvanceDay(DateTime date)
        {
            if (!Progress.AdvanceIfReady(date, Goal, JourneyStories.Stories.Length))
            {
                return false;
            }

            Page = 0;
            return true;
        }

        public bool Credit(int delta, bool simulated, DateTime date)
        {
            int episode = Episode;
            int unlocked = Progress.Page(_gates);
            Progress.Add(delta, simulated, date, Goal, JourneyStories.Stories.Length);
            return FollowUnlock(episode, unlocked);
        }

        public bool CreditWalking(DateTime date, string device, int delta, int? healthTotal)
        {
            int episode = Episode;
            int unlocked = Progress.Page(_gates);
            Progress.CreditWalking(date, device, delta, healthTotal, Goal, JourneyStories.Stories.Length);
            return FollowUnlock(episode, unlocked);
        }

        private bool FollowUnlock(int previousEpisode, int previousUnlocked)
        {
            if (Episode == previousEpisode && Progress.Page(_gates) <= previousUnlocked)
            {
                return false;
            }

            Page = Progress.ResumePage(_gates);
            return true;
        }

        public void ReconcileWalkingHistory(JourneyProgress remote, DateTime date) =>
            Progress.ReconcileWalkingHistory(remote, date, Goal, JourneyStories.Stories.Length);

        public int StepsForPage(int page) => _gates[page];

        public bool Choose(int option)
        {
            if (!IsChoosing)
            {
                return false;
            }

            return Episode == 0 ? Progress.ChooseAtCorner((JourneyProgress.CornerChoice)option, _gates) :
                Progress.ChooseEpisodeOption(option, _gates);
        }

        public bool TryGetTurnTarget(int direction, out int target)
        {
            target = Page + direction;
            return target >= 0 && target <= ReadablePage;
        }

        public void ShowPage(int target)
        {
            Page = Math.Clamp(target, 0, ReadablePage);
        }

        public bool IsOutcomeReveal(int target, int direction) =>
            direction > 0 && SelectedOption != 0 && target == JourneyStories.Forks[Episode].Page + 1;

        public bool RecordReading() => Progress.RecordReading(Page, _gates);
    }
}
