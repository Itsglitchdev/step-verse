using System;
using System.IO;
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
            public JourneyProgress progress;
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

        private static async Task<string> SaveUrl(FirebaseUser user)
        {
            string token = await user.TokenAsync(false);
            return DatabaseUrl + "nextStopCloudSaves/" + Uri.EscapeDataString(user.UserId)
                + ".json?auth=" + Uri.EscapeDataString(token);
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
