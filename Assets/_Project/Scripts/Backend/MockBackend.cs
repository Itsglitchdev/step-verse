using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StepVerse
{
    public sealed class MockDatabase
    {
        internal Dictionary<string, object> Root = new();
        internal event Action Changed;
        internal void Notify() => Changed?.Invoke();
    }

    public sealed class MockBackend : IBackend
    {
        private readonly MockDatabase database;
        public bool IsMock => true;
        public bool Connected { get; private set; } = true;
        public string Uid { get; private set; }
        public event Action<bool> ConnectionChanged;

        public MockBackend(MockDatabase database = null) => this.database = database ?? new MockDatabase();

        public Task SignIn(string handle)
        {
            Uid = handle.ToLowerInvariant();
            return Task.CompletedTask;
        }

        public Task<DataNode> Read(string path) => Task.FromResult(At(path));

        public Task Update(IReadOnlyDictionary<string, object> changes)
        {
            if (!Connected)
                throw new InvalidOperationException("MOCK is disconnected.");
            foreach (var change in changes)
                Set(change.Key, change.Value);
            database.Notify();
            return Task.CompletedTask;
        }

        public Task Publish(string path, object value) => Update(new Dictionary<string, object>
        {
            [path + "/" + Guid.NewGuid().ToString("N")] = value
        });

        public Task PlacePixels(PixelPlacement placement) => Update(placement.Changes(Uid, SocialData.Now));

        public IDisposable WatchPixels(string day, Action<int, WallPixel?> observer)
        {
            var previous = new Dictionary<int, WallPixel>();
            return Watch($"canvas/{day}/pixels", snapshot =>
            {
                var current = new Dictionary<int, WallPixel>();
                foreach (var item in snapshot.Children)
                {
                    if (!int.TryParse(item.Key, out int index))
                        continue;
                    var pixel = SocialData.DecodePixel(new DataNode(item.Value));
                    if (!pixel.HasValue)
                        continue;
                    current[index] = pixel.Value;
                    if (!previous.TryGetValue(index, out var old) || !old.Equals(pixel.Value))
                        observer(index, pixel);
                }
                foreach (int index in previous.Keys)
                    if (!current.ContainsKey(index))
                        observer(index, null);
                previous = current;
            });
        }

        public Task RegisterPresence() => Update(new Dictionary<string, object>
        {
            [$"presence/{Uid}"] = SocialData.Fields(("online", true), ("lastSeen", SocialData.Now))
        });

        public void SetConnected(bool connected)
        {
            if (Connected == connected)
                return;
            Connected = connected;
            if (!connected && Uid != null)
            {
                Set($"presence/{Uid}/online", false);
                database.Notify();
            }
            ConnectionChanged?.Invoke(connected);
        }

        public IDisposable Watch(string path, Action<DataNode> observer, string order = null, int last = 0)
        {
            void Notify()
            {
                var node = At(path);
                if (last > 0)
                    node = new DataNode(node.Children.OrderBy(p => new DataNode(p.Value)[order ?? "t"].Number)
                        .ThenBy(p => p.Key, StringComparer.Ordinal).TakeLast(last).ToDictionary(p => p.Key, p => p.Value));
                observer(node);
            }

            database.Changed += Notify;
            Notify();
            return new Subscription(() => database.Changed -= Notify);
        }

        private DataNode At(string path)
        {
            var node = new DataNode(database.Root);
            foreach (string segment in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
                node = node[segment];
            return node;
        }

        private void Set(string path, object value)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            IDictionary<string, object> target = database.Root;
            foreach (string segment in segments.Take(segments.Length - 1))
            {
                if (!target.TryGetValue(segment, out object nested) || nested is not IDictionary<string, object>)
                    target[segment] = nested = new Dictionary<string, object>();
                target = (IDictionary<string, object>)nested;
            }
            if (value == null)
                target.Remove(segments[^1]);
            else
                target[segments[^1]] = value;
        }
    }
}
