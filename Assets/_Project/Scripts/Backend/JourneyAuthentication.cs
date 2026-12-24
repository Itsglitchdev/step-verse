using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;

namespace StepVerse
{
    internal static class JourneyAuthentication
    {
        private const string AuthAppName = "TheNextStopWelcome";
        private static Task<FirebaseAuth> authInitialization;

        internal static async Task<bool> RestoreSession(string uid)
        {
            var auth = await GetAuth();
            if (auth.CurrentUser?.UserId != uid) return false;
            await auth.CurrentUser.TokenAsync(false);
            return auth.CurrentUser?.UserId == uid;
        }

        internal static async Task<string> SignInAnonymously()
        {
            var auth = await GetAuth();
            var user = auth.CurrentUser;
            if (user == null) user = (await auth.SignInAnonymouslyAsync()).User;
            if (user == null) throw new InvalidOperationException("Firebase did not return an anonymous user.");
            return user.UserId;
        }

        internal static async Task<FirebaseAuth> InitializeAuth()
        {
            var dependencies = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (dependencies != DependencyStatus.Available)
                throw new InvalidOperationException("Firebase dependencies are unavailable.");
            var app = FirebaseApp.GetInstance(AuthAppName) ?? FirebaseApp.Create(FirebaseApp.DefaultInstance.Options, AuthAppName);
            return FirebaseAuth.GetAuth(app);
        }

        internal static async Task<FirebaseAuth> GetAuth()
        {
            authInitialization ??= InitializeAuth();
            try { return await authInitialization; }
            catch { authInitialization = null; throw; }
        }
    }
}
