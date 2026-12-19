using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StepVerse
{
    public sealed class CanvasPaintService : IDisposable
    {
        private readonly IBackend backend;
        private readonly SocialSession social;
        private readonly GameSession game;
        private readonly PixelRules rules;
        private readonly RuleSet config;
        private readonly Dictionary<int, WallPixel> wall = new();
        private readonly Dictionary<int, WallPixel> previews = new();
        private IDisposable subscription;
        private string day;
        private bool disposed;
        private bool painting;

        public event Action<int, WallPixel?, bool> PixelChanged;
        public event Action WallReset;
        public bool Loaded { get; private set; }

        public CanvasPaintService(IBackend backend, SocialSession social, GameSession game, RuleSet config)
        {
            this.backend = backend;
            this.social = social;
            this.game = game;
            this.config = config;
            rules = new PixelRules(config);
        }

        public WallPixel? PixelAt(int index)
        {
            if (previews.TryGetValue(index, out var preview))
                return preview;
            return wall.TryGetValue(index, out var pixel) ? pixel : null;
        }

        public async Task Load(string newDay)
        {
            subscription?.Dispose();
            day = newDay;
            Loaded = false;
            wall.Clear();
            previews.Clear();
            WallReset?.Invoke();
            var touched = new HashSet<int>();
            subscription = backend.WatchPixels(newDay, (index, pixel) =>
            {
                if (disposed || day != newDay || index < 0 || index >= config.canvasSize * config.canvasSize)
                    return;
                if (!Loaded)
                    touched.Add(index);
                Apply(index, pixel, Loaded && pixel.HasValue && pixel.Value.Uid != backend.Uid);
            });
            var snapshot = await backend.Read($"canvas/{newDay}/pixels");
            if (disposed || day != newDay)
                return;
            foreach (var entry in snapshot.Children)
                if (int.TryParse(entry.Key, out int index) && index >= 0 &&
                    index < config.canvasSize * config.canvasSize && !touched.Contains(index))
                    Apply(index, SocialData.DecodePixel(new DataNode(entry.Value)), false);
            Loaded = true;
        }

        private void Apply(int index, WallPixel? pixel, bool remote)
        {
            if (pixel.HasValue)
            {
                if (remote && wall.TryGetValue(index, out var previous) && previous.Equals(pixel.Value))
                    return;
                wall[index] = pixel.Value;
            }
            else
                wall.Remove(index);
            if (!previews.ContainsKey(index))
                PixelChanged?.Invoke(index, pixel, remote);
            if (remote)
                UnityEngine.Debug.Log($"[Step Canvas] pixel received from another uid={pixel.Value.Uid} index={index} color={pixel.Value.Color}");
        }

        public async Task Place(IReadOnlyDictionary<int, int> cells, BrushRule brush, bool stamp, double time)
        {
            if (painting || !Loaded || day != game.State.dayKey)
                throw new InvalidOperationException("The wall is still syncing.");
            painting = true;
            try
            {
                await social.WithCanvasWrite(time, async () =>
                {
                    string current = day;
                    if (disposed || current != game.State.dayKey)
                        throw new InvalidOperationException("The wall changed days.");
                    var error = rules.Validate(cells, wall, backend.Uid, SocialData.Now, game.Ink, brush, stamp, game.CanStamp);
                    if (error != null)
                        throw new InvalidOperationException(error);
                    int cost = rules.Cost(brush, stamp);
                    int before = game.Ink;
                    var placement = new PixelPlacement(current, cells, game.State.inkSpent + cost, stamp,
                        game.State.missionProgress.WithPixels(cells.Values));
                    var prior = cells.Keys.ToDictionary(index => index, PixelAt);
                    foreach (var cell in cells)
                    {
                        var preview = new WallPixel(cell.Value, backend.Uid, SocialData.Now);
                        previews[cell.Key] = preview;
                        PixelChanged?.Invoke(cell.Key, preview, false);
                    }

                    try
                    {
                        await backend.PlacePixels(placement);
                    }
                    catch (Exception)
                    {
                        if (day == current)
                            foreach (var item in prior)
                            {
                                previews.Remove(item.Key);
                                if (!wall.TryGetValue(item.Key, out var latest) || latest.Uid == backend.Uid)
                                    Apply(item.Key, item.Value, false);
                                else
                                    PixelChanged?.Invoke(item.Key, latest, false);
                            }
                        throw;
                    }

                    game.CommitPixels(placement);
                    if (day == current)
                        foreach (var cell in cells)
                        {
                            previews.Remove(cell.Key);
                            if (!wall.TryGetValue(cell.Key, out var committed))
                                wall[cell.Key] = committed = new WallPixel(cell.Value, backend.Uid, SocialData.Now);
                            PixelChanged?.Invoke(cell.Key, committed, false);
                        }
                    foreach (var cell in cells)
                        UnityEngine.Debug.Log($"[Step Canvas] pixel placed uid={backend.Uid} index={cell.Key} color={cell.Value} cost={cost}");
                    UnityEngine.Debug.Log($"[Step Canvas] ink after placement={game.Ink} before={before} cost={cost}");
                });
            }
            finally
            {
                painting = false;
            }
        }

        public void Dispose()
        {
            disposed = true;
            subscription?.Dispose();
        }
    }
}
