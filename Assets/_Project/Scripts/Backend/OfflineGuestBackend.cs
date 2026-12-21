using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace StepVerse
{
    /// <summary>Provides a stable disconnected backend while the returning guest reconnects.</summary>
    internal sealed class OfflineGuestBackend : IBackend, IDisposable
    {
        private readonly GuestIdentity guest;
        private readonly List<Action> attach = new();
        private IBackend live;
        private bool disposed;
        public OfflineGuestBackend(GuestIdentity guest) => this.guest = guest;
        public bool IsMock => live?.IsMock ?? false;
        public bool Connected => live?.Connected ?? false;
        public string Uid => guest.Uid;
        public event Action<bool> ConnectionChanged;
        private IBackend Required => live ?? throw new InvalidOperationException("Reconnecting...");
        public Task Start() { Retry(); return Task.CompletedTask; }
        private async void Retry()
        {
            while (!disposed && live == null)
            {
                try
                {
                    var backend = await BackendSession.SignIn(guest);
                    await backend.Read("users/" + backend.Uid);
                    if (disposed) return;
                    if (backend is FirebaseBackend firebase) firebase.StartConnectionMonitoring();
                    live = backend;
                    live.ConnectionChanged += OnConnection;
                    foreach (var action in attach.ToArray()) action();
                    OnConnection(Connected);
                }
                catch (Exception error)
                {
                    FirebaseStartupTrace.Failure("guest reconnect", error);
                    await Task.Delay(TimeSpan.FromSeconds(4));
                }
            }
        }
        private void OnConnection(bool connected) => ConnectionChanged?.Invoke(connected);
        public Task SignIn(string handle) => throw new NotSupportedException();
        public Task SignInGuest(GuestIdentity identity) => Start();
        public Task<bool> ReserveHandle(string key) => Required.ReserveHandle(key);
        public Task<DataNode> Read(string path) => live == null ? Task.FromResult(new DataNode(null)) : live.Read(path);
        public Task Update(IReadOnlyDictionary<string, object> changes) => Required.Update(changes);
        public Task Publish(string path, object value) => Required.Publish(path,value);
        public Task RegisterPresence() => Required.RegisterPresence();
        public Task<DataNode> ReadWardrobe() => Required.ReadWardrobe();
        public Task WriteWardrobe(WardrobeData wardrobe) => Required.WriteWardrobe(wardrobe);
        public Task<DataNode> ReadPlayerLeague() => Required.ReadPlayerLeague();
        public Task WritePlayerLeague(LeagueData league) => Required.WritePlayerLeague(league);
        public Task<DataNode> ReadVault() => Required.ReadVault();
        public Task WriteVault(VaultData vault) => Required.WriteVault(vault);
        public Task<DataNode> ListLeagueGroups(string weekKey,int tier,int limit) => Required.ListLeagueGroups(weekKey,tier,limit);
        public Task<DataNode> ReadLeagueGroup(string weekKey,string groupId,int tier=0) => Required.ReadLeagueGroup(weekKey,groupId,tier);
        public Task CreateLeagueGroup(string weekKey,string groupId,object info,object bots,int tier=0) => Required.CreateLeagueGroup(weekKey,groupId,info,bots,tier);
        public Task<bool> TryReserveLeagueSeat(string weekKey,string groupId,int maxReal,int tier=0) => Required.TryReserveLeagueSeat(weekKey,groupId,maxReal,tier);
        public Task WriteLeagueScore(string weekKey,string groupId,object score,int tier=0) => Required.WriteLeagueScore(weekKey,groupId,score,tier);
        public IDisposable WatchLeagueScores(string weekKey,string groupId,Action<DataNode> observer,int tier=0,Action<string> onError=null) =>
            WatchWhenReady(b=>b.WatchLeagueScores(weekKey,groupId,observer,tier,onError));
        public Task PlacePixels(PixelPlacement placement) => Required.PlacePixels(placement);
        public IDisposable WatchPixels(string day,Action<int,WallPixel?> observer) => WatchWhenReady(b=>b.WatchPixels(day,observer));
        public IDisposable Watch(string path,Action<DataNode> observer,string order=null,int last=0) => WatchWhenReady(b=>b.Watch(path,observer,order,last));
        private IDisposable WatchWhenReady(Func<IBackend,IDisposable> subscribe)
        {
            IDisposable watch = null;
            void Connect() { watch = subscribe(live); }
            if (live != null) Connect(); else attach.Add(Connect);
            return new Subscription(()=> { attach.Remove(Connect); watch?.Dispose(); });
        }
        public void Dispose()
        {
            disposed = true;
            if (live != null) live.ConnectionChanged -= OnConnection;
            attach.Clear();
        }
    }
}