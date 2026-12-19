using System.Collections.Generic;

namespace StepVerse
{
    public sealed class LevelTable
    {
        private readonly LevelRule[] levels;
        public LevelTable(LevelRule[] levels) => this.levels = levels;

        public LevelRule ForXp(long xp)
        {
            for (int i = levels.Length - 1; i > 0; i--)
                if (xp >= levels[i].xp)
                    return levels[i];
            return levels[0];
        }

        public LevelRule Next(long xp)
        {
            foreach (var level in levels)
                if (level.xp > xp)
                    return level;
            return null;
        }

        public IEnumerable<string> UnlocksForXp(long xp)
        {
            foreach (var level in levels)
                if (level.xp <= xp)
                    foreach (string unlock in level.unlocks)
                        yield return unlock;
        }
    }
}
