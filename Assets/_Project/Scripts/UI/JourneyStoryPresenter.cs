using StepVerse.Gameplay.Story;

namespace StepVerse.UI
{
    internal sealed class JourneyStoryPresenter
    {
        private readonly JourneyStoryController _story;

        public JourneyStoryPresenter(JourneyStoryController story)
        {
            _story = story;
        }

        public string Title => JourneyStories.Stories[_story.Episode][0];

        public (string Text, string PageLabel, string Gate, bool ShowLock, bool Choosing,
            string FirstChoice, string SecondChoice, bool Rain, bool Interior, bool Previous, bool Next)
            Present(int pronoun)
        {
            int episode = _story.Episode;
            int page = _story.Page;
            int unlocked = _story.ReadablePage;
            bool choosing = _story.IsChoosing;
            bool next = page < unlocked;
            bool last = page == _story.PageCount - 1;
            var fork = JourneyStories.Forks[episode];
            string text = choosing ? fork.Prompt :
                JourneyStories.Page(episode, page, pronoun, _story.Progress.cornerChoice, _story.Progress.EpisodeOption);
            string gate = choosing ? "Choose what to do" : next ? "Swipe to turn page" :
                last ? "Story complete" : $"Next page at {JourneyIdentity.Compact(_story.StepsForPage(unlocked + 1))} steps";

            return (text, $"{page + 1} / {_story.PageCount}", gate, !choosing && !next && !last, choosing,
                fork.First.Label, fork.Second.Label, episode == 2 || episode == 3 || episode == 6 || (episode == 0 && page == 0),
                (episode == 0 && page > 0) || episode == 8, page > 0, next);
        }
    }
}
