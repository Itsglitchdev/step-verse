using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace StepVerse
{
    public interface IBackend
    {
        bool IsMock { get; }
        bool Connected { get; }
        string Uid { get; }
        event Action<bool> ConnectionChanged;

        Task SignIn(string handle);
        Task SignInGuest(GuestIdentity guest);
        Task<bool> ReserveHandle(string key);
        Task<DataNode> Read(string path);
        Task Update(IReadOnlyDictionary<string, object> changes);
        Task Publish(string path, object value);
        Task RegisterPresence();
        Task<DataNode> ReadWardrobe();
        Task WriteWardrobe(WardrobeData wardrobe);
        Task<DataNode> ReadPlayerLeague();
        Task WritePlayerLeague(LeagueData league);
        Task<DataNode> ReadVault();
        Task WriteVault(VaultData vault);
        Task<DataNode> ListLeagueGroups(string weekKey, int tier, int limit);
        Task<DataNode> ReadLeagueGroup(string weekKey, string groupId, int tier = 0);
        Task CreateLeagueGroup(string weekKey, string groupId, object info, object bots, int tier = 0);
        Task<bool> TryReserveLeagueSeat(string weekKey, string groupId, int maxReal, int tier = 0);
        Task WriteLeagueScore(string weekKey, string groupId, object score, int tier = 0);
        IDisposable WatchLeagueScores(string weekKey, string groupId, Action<DataNode> observer, int tier = 0, Action<string> onError = null);
        Task PlacePixels(PixelPlacement placement);
        IDisposable WatchPixels(string day, Action<int, WallPixel?> observer);
        IDisposable Watch(string path, Action<DataNode> observer, string order = null, int last = 0);
    }

    public sealed class DataNode
    {
        public object Value { get; }
        public DataNode(object value) => Value = value;
        public IEnumerable<KeyValuePair<string, object>> Children => Value switch
        {
            IDictionary<string, object> map => map,
            IList<object> list => list.Select((entry, i) =>
                new KeyValuePair<string, object>(i.ToString(CultureInfo.InvariantCulture), entry)).Where(entry => entry.Value != null),
            _ => Array.Empty<KeyValuePair<string, object>>()
        };

        public DataNode this[string key]
        {
            get
            {
                if (Value is IDictionary<string, object> map && map.TryGetValue(key, out object child))
                    return new DataNode(child);
                if (Value is IList<object> list && int.TryParse(key, NumberStyles.None,
                    CultureInfo.InvariantCulture, out int index) && index < list.Count)
                    return new DataNode(list[index]);
                return new DataNode(null);
            }
        }
        public bool Exists => Value != null;
        public string Text => Value as string ?? "";
        public long Number => Value is IConvertible ? Convert.ToInt64(Value) : 0;
        public bool True => Value is true;
    }

    internal sealed class Subscription : IDisposable
    {
        private Action remove;
        public Subscription(Action remove) => this.remove = remove;
        public void Dispose()
        {
            remove?.Invoke();
            remove = null;
        }
    }
}
