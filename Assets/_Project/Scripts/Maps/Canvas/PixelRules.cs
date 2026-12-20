using System;
using System.Collections.Generic;

namespace StepVerse
{
    [Serializable]
    public sealed class BrushRule
    {
        public string name;
        public string unlock;
        public int size;
        public int cost;
        public bool randomColor;
    }

    public readonly struct WallPixel : IEquatable<WallPixel>
    {
        public readonly int Color;
        public readonly string Uid;
        public readonly long Timestamp;

        public WallPixel(int color, string uid, long timestamp)
        {
            Color = color;
            Uid = uid;
            Timestamp = timestamp;
        }

        public bool Equals(WallPixel other) => Color == other.Color && Uid == other.Uid && Timestamp == other.Timestamp;
    }

    public sealed class PixelRules
    {
        private readonly RuleSet rules;
        public PixelRules(RuleSet rules) => this.rules = rules;
        public int Cost(BrushRule brush, bool stamp) => stamp ? 0 : brush.cost;
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < rules.canvasSize && y < rules.canvasSize;

        public bool CanOverwrite(WallPixel existing, string uid, long now, bool stamp) =>
            stamp || existing.Uid == uid || now - existing.Timestamp >= rules.pixelCooldownSeconds * 1000L;

        public string Validate(IReadOnlyDictionary<int, int> cells, IReadOnlyDictionary<int, WallPixel> wall,
            string uid, long now, int ink, BrushRule brush, bool stamp, bool stampAvailable)
        {
            if (stamp && !stampAvailable) return "No Mega Stamp available today.";
            if (ink < Cost(brush, stamp)) return "You need more Coins.";
            if (cells == null || cells.Count == 0) return "The brush must fit on the wall.";
            foreach (var cell in cells)
            {
                if (cell.Key < 0 || cell.Key >= rules.canvasSize * rules.canvasSize || cell.Value < 0 || cell.Value > 255)
                    return "That pixel is outside the wall.";
                if (wall.TryGetValue(cell.Key, out var existing) && !CanOverwrite(existing, uid, now, stamp))
                    return "That pixel was just placed. Try another cell.";
            }
            return null;
        }

        public IReadOnlyDictionary<int, int> Shape(int x, int y, int color, BrushRule brush, Random random,
            IReadOnlyList<int> palette, string bitmap = null)
        {
            int size = bitmap == null ? brush.size : rules.megaStampSize;
            var result = new Dictionary<int, int>();
            for (int dy = 0; dy < size; dy++)
            for (int dx = 0; dx < size; dx++)
            {
                if (bitmap != null && bitmap[dy * size + dx] != '1')
                    continue;
                if (!InBounds(x + dx, y + dy))
                    return null;
                int shade = bitmap == null && brush.randomColor ? palette[random.Next(palette.Count)] : color;
                result[(y + dy) * rules.canvasSize + x + dx] = shade;
            }

            return result;
        }

        public static bool Unlocked(string unlock, IReadOnlyCollection<string> unlocked) =>
            string.IsNullOrEmpty(unlock) || System.Linq.Enumerable.Contains(unlocked, unlock);
    }

    public sealed class PixelPlacement
    {
        public string Day { get; }
        public IReadOnlyDictionary<int, int> Cells { get; }
        public int InkSpent { get; }
        public bool Stamp { get; }
        public MissionProgress Progress { get; }

        public PixelPlacement(string day, IReadOnlyDictionary<int, int> cells, int inkSpent, bool stamp,
            MissionProgress progress)
        {
            Day = day;
            Cells = cells;
            InkSpent = inkSpent;
            Stamp = stamp;
            Progress = progress;
        }

        public Dictionary<string, object> Changes(string uid, object timestamp)
        {
            var changes = new Dictionary<string, object>();
            string today = $"users/{uid}/today";
            foreach (var cell in Cells)
                changes[$"canvas/{Day}/pixels/{cell.Key}"] = SocialData.Fields(("c", cell.Value), ("u", uid), ("t", timestamp));
            changes[$"{today}/inkSpent"] = InkSpent;
            changes[$"{today}/missionProgress"] = SocialData.EncodeMissionProgress(Progress);
            if (Stamp)
                changes[$"{today}/megaStampUsed"] = true;
            return changes;
        }
    }
}
