using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

namespace StepVerse
{
    internal sealed class FirebaseBackend : IBackend
    {
        private const string DatabaseUrl = "https://stepverse-50cb4-default-rtdb.asia-southeast1.firebasedatabase.app/";
        private readonly SynchronizationContext unity;
        private readonly int mainThread;
        private readonly FirebaseApp app;
        private FirebaseAuth auth;
        private DatabaseReference root;
        private IDisposable connection;
        private bool firstReadSucceeded;

        public bool IsMock => false;
        public bool Connected { get; private set; }
        public string Uid { get; private set; }
        public event Action<bool> ConnectionChanged;

        private FirebaseBackend(FirebaseApp app, SynchronizationContext unity, int mainThread)
        {
            this.app = app;
            this.unity = unity;
            this.mainThread = mainThread;
        }

        public static async Task<FirebaseBackend> Initialize(bool dependenciesOnly = false)
        {
            var unity = SynchronizationContext.Current ?? throw new InvalidOperationException("Unity main-thread context is unavailable.");
            int mainThread = Thread.CurrentThread.ManagedThreadId;
            try
            {
                FirebaseStartupTrace.Phase("dependencies: begin");
                var status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (Thread.CurrentThread.ManagedThreadId != mainThread)
                    throw new InvalidOperationException("Firebase dependencies continued off the Unity main thread.");
                FirebaseStartupTrace.Phase($"dependencies: {status}");
                if (status != DependencyStatus.Available)
                    throw new InvalidOperationException($"Firebase dependencies: {status}");

                return dependenciesOnly ? null : new FirebaseBackend(FirebaseApp.DefaultInstance, unity, mainThread);
            }
            catch (Exception error)
            {
                FirebaseStartupTrace.Failure("dependencies / Firebase app", error);
                throw;
            }
        }

        public async Task SignIn(string handle)
        {
            string canonical = handle.ToLowerInvariant();
            string email = canonical + "@stepverse.demo";
            string password = "StepVerse-Demo-" + canonical + "-01";
            FirebaseStartupTrace.Phase("auth: begin");
            auth = Run("get Auth instance", () => FirebaseAuth.GetAuth(app));
            AuthResult result;
            try
            {
                result = await RunAsync("sign in", () => auth.SignInWithEmailAndPasswordAsync(email, password));
            }
            catch (Exception)
            {
                try
                {
                    result = await RunAsync("create demo account", () => auth.CreateUserWithEmailAndPasswordAsync(email, password));
                }
                catch (FirebaseException error) when (error.ErrorCode == (int)AuthError.EmailAlreadyInUse)
                {
                    throw new InvalidOperationException("Handle taken or wrong device, try another handle", error);
                }
            }
            Uid = Run("read authenticated user", () => result.User.UserId);
            FirebaseStartupTrace.Phase("auth: success");
        }

        private DatabaseReference DatabaseRoot()
        {
            if (root != null)
                return root;
            return root = Run("open Database instance", () =>
            {
                FirebaseStartupTrace.Phase("database: opening explicit instance URL");
                var database = FirebaseDatabase.GetInstance(app, DatabaseUrl);
                bool desktop = Application.isEditor || Application.platform is RuntimePlatform.WindowsPlayer
                    or RuntimePlatform.OSXPlayer or RuntimePlatform.LinuxPlayer;
                if (!desktop)
                {
                    FirebaseStartupTrace.Phase("database: enabling SDK persistence");
                    database.SetPersistenceEnabled(true);
                }
                else
                    FirebaseStartupTrace.Phase("database: desktop SDK persistence skipped");
                return database.RootReference;
            });
        }

        public async Task<DataNode> Read(string path)
        {
            if (!firstReadSucceeded)
                FirebaseStartupTrace.Phase("database: first read begin");
            var result = await RunAsync("database read", async () =>
            {
                var snapshot = await DatabaseRoot().Child(path).GetValueAsync();
                RequireMainThread();
                return new DataNode(snapshot.Value);
            });
            if (!firstReadSucceeded)
            {
                firstReadSucceeded = true;
                FirebaseStartupTrace.Phase("database: first read succeeded");
            }
            return result;
        }

        public void StartConnectionMonitoring()
        {
            RequireSuccessfulRead();
            FirebaseStartupTrace.Phase("listeners: starting connection monitor after successful read");
            connection?.Dispose();
            connection = Watch(".info/connected", snapshot =>
            {
                bool online = snapshot.True;
                if (Connected != online)
                {
                    Connected = online;
                    FirebaseStartupTrace.Phase($"connection: {(online ? "LIVE" : "disconnected")}");
                    ConnectionChanged?.Invoke(online);
                }
            });
        }

        public Task Update(IReadOnlyDictionary<string, object> changes) =>
            RunAsync("database update", () => DatabaseRoot().UpdateChildrenAsync(new Dictionary<string, object>(changes)));

        public Task Publish(string path, object value) =>
            RunAsync("publish", () => DatabaseRoot().Child(path).Push().SetValueAsync(value));

        public Task PlacePixels(PixelPlacement placement) => RunAsync("place pixels", () =>
            DatabaseRoot().UpdateChildrenAsync(placement.Changes(Uid, ServerValue.Timestamp)));

        public IDisposable WatchPixels(string day, Action<int, WallPixel?> observer)
        {
            RequireSuccessfulRead();
            return Run("attach canvas listeners", () =>
            {
                var path = DatabaseRoot().Child($"canvas/{day}/pixels");
                bool active = true;
                void Receive(ChildChangedEventArgs change, bool removed)
                {
                    void Deliver()
                    {
                        if (!active)
                            return;
                        try
                        {
                            RequireMainThread();
                            if (change.DatabaseError != null)
                                throw new InvalidOperationException(change.DatabaseError.Message);
                            if (int.TryParse(change.Snapshot.Key, out int index))
                                observer(index, removed ? null : SocialData.DecodePixel(new DataNode(change.Snapshot.Value)));
                        }
                        catch (Exception error) { FirebaseStartupTrace.Failure("canvas listener", error); }
                    }

                    if (Thread.CurrentThread.ManagedThreadId == mainThread) Deliver();
                    else unity.Post(_ => Deliver(), null);
                }

                void Upsert(object sender, ChildChangedEventArgs args) => Receive(args, false);
                void Remove(object sender, ChildChangedEventArgs args) => Receive(args, true);
                path.ChildAdded += Upsert;
                path.ChildChanged += Upsert;
                path.ChildRemoved += Remove;
                return new Subscription(() =>
                {
                    active = false;
                    void Detach()
                    {
                        try
                        {
                            Run("detach canvas listeners", () =>
                            {
                                path.ChildAdded -= Upsert;
                                path.ChildChanged -= Upsert;
                                path.ChildRemoved -= Remove;
                                return true;
                            });
                        }
                        catch (Exception) { }
                    }
                    if (Thread.CurrentThread.ManagedThreadId == mainThread) Detach();
                    else unity.Post(_ => Detach(), null);
                });
            });
        }

        public Task<DataNode> ReadWardrobe() => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task WriteWardrobe(WardrobeData wardrobe) => Update(SocialData.Fields(($"users/{Uid}/wardrobe", SocialData.EncodeWardrobe(wardrobe))));
        public Task<DataNode> ReadPlayerLeague() => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task WritePlayerLeague(LeagueData league) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task<DataNode> ReadVault() => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task WriteVault(VaultData vault) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task<DataNode> ReadLeagueGroup(string weekKey, string groupId) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task CreateLeagueGroup(string weekKey, string groupId, object info, object bots) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task<bool> TryReserveLeagueSeat(string weekKey, string groupId, int maxReal) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public Task WriteLeagueScore(string weekKey, string groupId, object score) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");
        public IDisposable WatchLeagueScores(string weekKey, string groupId, Action<DataNode> observer) => throw new NotSupportedException("Live pivot operations are deferred beyond Stage 3A.");

        public async Task RegisterPresence()
        {
            RequireSuccessfulRead();
            FirebaseStartupTrace.Phase("presence: onDisconnect begin");
            await RunAsync("register onDisconnect", () => DatabaseRoot().Child($"presence/{Uid}").OnDisconnect()
                .SetValue(SocialData.Fields(("online", false), ("lastSeen", ServerValue.Timestamp))));
            FirebaseStartupTrace.Phase("presence: onDisconnect acknowledged");
            await RunAsync("publish online presence", () => DatabaseRoot().Child($"presence/{Uid}")
                .SetValueAsync(SocialData.Fields(("online", true), ("lastSeen", ServerValue.Timestamp))));
            FirebaseStartupTrace.Phase("presence: online acknowledged");
        }

        public IDisposable Watch(string path, Action<DataNode> observer, string order = null, int last = 0)
        {
            RequireSuccessfulRead();
            return Run("attach Database listener", () =>
            {
                Query query = DatabaseRoot().Child(path);
                if (order != null)
                    query = query.OrderByChild(order);
                if (last > 0)
                    query = query.LimitToLast(last);

                bool active = true;
                void Receive(object sender, ValueChangedEventArgs message)
                {
                    void Deliver()
                    {
                        if (!active)
                            return;
                        try
                        {
                            RequireMainThread();
                            if (message.DatabaseError != null)
                                throw new InvalidOperationException(message.DatabaseError.Message);
                            observer(new DataNode(message.Snapshot.Value));
                        }
                        catch (Exception error)
                        {
                            FirebaseStartupTrace.Failure($"listener {path}", error);
                        }
                    }

                    if (Thread.CurrentThread.ManagedThreadId == mainThread)
                        Deliver();
                    else
                        unity.Post(_ => Deliver(), null);
                }

                query.ValueChanged += Receive;
                return new Subscription(() =>
                {
                    void Remove()
                    {
                        active = false;
                        try
                        {
                            Run("detach Database listener", () => { query.ValueChanged -= Receive; return true; });
                        }
                        catch (Exception) { /* The SDK failure was already logged. */ }
                    }

                    if (Thread.CurrentThread.ManagedThreadId == mainThread)
                        Remove();
                    else
                        unity.Post(_ => Remove(), null);
                });
            });
        }

        private void RequireSuccessfulRead()
        {
            if (!firstReadSucceeded)
                throw new InvalidOperationException("Firebase listeners require a successful initial Database read.");
        }

        private void RequireMainThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != mainThread)
                throw new InvalidOperationException("Firebase SDK call attempted off the Unity main thread.");
        }

        private T Run<T>(string operation, Func<T> call)
        {
            try
            {
                RequireMainThread();
                return call();
            }
            catch (Exception error)
            {
                FirebaseStartupTrace.Failure(operation, error);
                throw;
            }
        }

        private async Task<T> RunAsync<T>(string operation, Func<Task<T>> call)
        {
            try
            {
                RequireMainThread();
                var result = await call();
                RequireMainThread();
                return result;
            }
            catch (Exception error)
            {
                FirebaseStartupTrace.Failure(operation, error);
                throw;
            }
        }

        private Task RunAsync(string operation, Func<Task> call) =>
            RunAsync(operation, async () => { await call(); return true; });
    }
}
