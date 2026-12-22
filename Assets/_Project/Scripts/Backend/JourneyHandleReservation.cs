using System;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Database;

namespace StepVerse
{
    internal static class JourneyHandleReservation
    {
        private const string DatabaseUrl = "https://stepverse-50cb4-default-rtdb.asia-southeast1.firebasedatabase.app/";

        public static async Task<string> Reserve(FirebaseAuth auth, string name, string uid, string preferred)
        {
            if (auth.CurrentUser?.UserId != uid) throw new InvalidOperationException("Profile session is unavailable.");
            var root = FirebaseDatabase.GetInstance(auth.App, DatabaseUrl).RootReference
                .Child("nextStopHandles").Child(JourneyIdentity.NameKey(name));
            for (int attempt = 0; attempt < 64; attempt++)
            {
                string tag = attempt == 0 && !string.IsNullOrEmpty(preferred) ? preferred :
                    JourneyIdentity.Candidate(name, uid, attempt);
                var candidate = root.Child(tag);
                var existing = await candidate.GetValueAsync();
                if (existing.Exists)
                {
                    if (existing.Value?.ToString() == uid) return tag;
                    continue;
                }
                try
                {
                    var result = await candidate.RunTransaction(data =>
                    {
                        if (data.Value != null && data.Value.ToString() != uid) return TransactionResult.Abort();
                        data.Value = uid;
                        return TransactionResult.Success(data);
                    }, false);
                    if (result.Value?.ToString() == uid) return tag;
                }
                catch
                {
                    var current = await candidate.GetValueAsync();
                    if (!current.Exists) throw;
                    if (current.Value?.ToString() == uid) return tag;
                }
            }
            throw new InvalidOperationException("Could not reserve a unique handle. Please try again later.");
        }
    }
}

