using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using UnityEngine;
using UnityEngine.Networking;

namespace StepVerse
{
    internal static class JourneyCloudSave
    {
        private const string DatabaseUrl = "https://stepverse-50cb4-default-rtdb.asia-southeast1.firebasedatabase.app/";
        private const string RestoreApp = "NextStopCloudRestore";
        private const int RequestTimeoutSeconds = 15;
        private const int PreconditionFailed = 412;

        [Serializable]
        internal sealed class Snapshot
        {
            public string revision, playerName, tag, sensorDevice;
            public int pronouns;
            public bool reserved;
            public bool pending;
            public int unshownWalkSteps;
            public long unshownWalkCoins;
            public JourneyProgress progress;
        }

        private static string RecoveryKey(string uid) => "NextStop.Pending." + uid;

        internal static void StoreRecovery(string uid, Snapshot snapshot)
        {
            if (string.IsNullOrWhiteSpace(uid)) throw new ArgumentException("Save owner is required.");
            PlayerPrefs.SetString(RecoveryKey(uid), JsonUtility.ToJson(snapshot));
            PlayerPrefs.Save();
        }

        internal static Snapshot LoadRecovery(string uid)
        {
            if (string.IsNullOrWhiteSpace(uid) || !PlayerPrefs.HasKey(RecoveryKey(uid))) return null;
            try
            {
                var snapshot = JsonUtility.FromJson<Snapshot>(PlayerPrefs.GetString(RecoveryKey(uid)));
                return snapshot?.progress?.days != null ? snapshot : null;
            }
            catch (ArgumentException) { return null; }
        }

        internal static async Task<T> WithDeadline<T>(Task<T> operation, int milliseconds = 10000)
        {
            using var timer = new System.Threading.CancellationTokenSource();
            if (await Task.WhenAny(operation, Task.Delay(milliseconds, timer.Token)).ConfigureAwait(false) != operation)
            {
                _ = operation.ContinueWith(task => { var ignored = task.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted);
                throw new TimeoutException("Firebase authentication did not respond.");
            }
            timer.Cancel();
            return await operation.ConfigureAwait(false);
        }

        internal static async Task<Snapshot> CheckCredentials(string email, string password)
        {
            await NextStopWelcomeView.InitializeAuth();
            var app = FirebaseApp.GetInstance(RestoreApp) ?? FirebaseApp.Create(FirebaseApp.DefaultInstance.Options, RestoreApp);
            var auth = FirebaseAuth.GetAuth(app);
            try
            {
                var user = (await auth.SignInWithEmailAndPasswordAsync(email, password)).User;
                return await Read(user);
            }
            finally { auth.SignOut(); }
        }

        internal static async Task<Snapshot> Read(FirebaseUser user)
        {
            using var request = UnityWebRequest.Get(await SaveUrl(user));
            await Send(request);
            RequireSuccess(request, "read");
            return Parse(request.downloadHandler.data);
        }

        internal static async Task<string> Write(FirebaseUser user, Snapshot snapshot, string expectedRevision)
        {
            snapshot.revision = Guid.NewGuid().ToString("N");
            var portable = JsonUtility.FromJson<Snapshot>(JsonUtility.ToJson(snapshot));
            portable.pending = false;
            portable.progress.soundOff = portable.progress.musicOff = portable.progress.vibrationOff = false;
            string payload = JsonUtility.ToJson(portable);

            string url = await SaveUrl(user);
            using var read = UnityWebRequest.Get(url);
            read.SetRequestHeader("X-Firebase-ETag", "true");
            await Send(read);
            RequireSuccess(read, "read before write");
            if (Parse(read.downloadHandler.data)?.revision != expectedRevision) return null;
            string etag = read.GetResponseHeader("ETag");
            if (string.IsNullOrEmpty(etag)) throw new InvalidOperationException("Cloud save response omitted its ETag.");

            using var body = new MemoryStream();
            new DataContractJsonSerializer(typeof(string)).WriteObject(body, payload);
            using var write = UnityWebRequest.Put(url, body.ToArray());
            write.SetRequestHeader("Content-Type", "application/json");
            write.SetRequestHeader("If-Match", etag);
            await Send(write);
            if (write.responseCode == PreconditionFailed) return null;
            RequireSuccess(write, "conditional write");
            return snapshot.revision;
        }

        [Serializable]
        private sealed class DeleteAccountResponse
        {
            public DeleteAccountResult result;
        }

        [Serializable]
        private sealed class DeleteAccountResult
        {
            public bool deleted;
        }

        internal static async Task DeleteAccount(FirebaseUser user)
        {
            const string endpoint = "https://asia-southeast1-stepverse-50cb4.cloudfunctions.net/deleteNextStopAccount";
            string token = await WithDeadline(user.TokenAsync(true));
            using var request = new UnityWebRequest(endpoint, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"data\":{}}")),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            await Send(request);
            RequireSuccess(request, "account deletion");
            var response = JsonUtility.FromJson<DeleteAccountResponse>(request.downloadHandler.text);
            if (response?.result?.deleted != true) throw new InvalidOperationException("Account deletion was not confirmed.");
        }

        private static async Task<string> SaveUrl(FirebaseUser user)
        {
            string token = await WithDeadline(user.TokenAsync(false));
            return AuthenticatedUrl("nextStopCloudSaves/" + Uri.EscapeDataString(user.UserId), token);
        }

        internal static string AuthenticatedUrl(string path, string token) =>
            DatabaseUrl + path + ".json?auth=" + Uri.EscapeDataString(token);

        [Serializable]
        internal sealed class Score
        {
            public string name;
            public int steps, pronoun;
        }

        internal static async Task<List<LeagueEntry>> ReadRankings(FirebaseUser user, string periodPath,
            Func<bool> isCurrent)
        {
            var tokenTask = user.TokenAsync(false);
            if (await Task.WhenAny(tokenTask, Task.Delay(TimeSpan.FromSeconds(10))) != tokenTask)
                throw new TimeoutException("Leaderboard token timed out.");
            string token = await tokenTask;
            if (!isCurrent()) return null;
            using var request = UnityWebRequest.Get(AuthenticatedUrl(periodPath, token));
            if (!await SendWhileCurrent(request, isCurrent)) return null;
            RequireSuccess(request, "leaderboard read");
            return ParseRankings(request.downloadHandler.data);
        }

        internal static List<LeagueEntry> ParseRankings(byte[] data)
        {
            using var body = new MemoryStream(data, writable: false);
            var serializer = new DataContractJsonSerializer(typeof(Dictionary<string, Score>),
                new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
            var scores = (Dictionary<string, Score>)serializer.ReadObject(body);
            var entries = new List<LeagueEntry>();
            if (scores == null) return entries;
            foreach (var pair in scores)
            {
                var score = pair.Value;
                if (score == null || string.IsNullOrWhiteSpace(score.name) || score.steps < 0) continue;
                entries.Add(new LeagueEntry { id = pair.Key, handle = score.name, steps = score.steps });
            }
            return entries;
        }

        private static async Task<bool> SendWhileCurrent(UnityWebRequest request, Func<bool> isCurrent)
        {
            request.timeout = RequestTimeoutSeconds;
            request.redirectLimit = 0;
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (!isCurrent())
                {
                    request.Abort();
                    return false;
                }
                await Task.Yield();
            }
            return isCurrent();
        }

        private static async Task Send(UnityWebRequest request)
        {
            request.timeout = RequestTimeoutSeconds;
            request.redirectLimit = 0;
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();
        }

        private static void RequireSuccess(UnityWebRequest request, string operation)
        {
            if (request.result != UnityWebRequest.Result.Success)
                throw new InvalidOperationException($"Cloud save {operation} failed ({request.result}, HTTP {request.responseCode}).");
        }

        private static Snapshot Parse(byte[] bytes)
        {
            using var body = new MemoryStream(bytes, writable: false);
            var json = (string)new DataContractJsonSerializer(typeof(string)).ReadObject(body);
            if (json == null) return null;
            var snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (snapshot?.progress == null || string.IsNullOrWhiteSpace(snapshot.playerName) ||
                string.IsNullOrWhiteSpace(snapshot.revision) || snapshot.pronouns < 0 || snapshot.pronouns > 2)
                throw new InvalidOperationException("Invalid cloud save.");
            return snapshot;
        }
    }
}
