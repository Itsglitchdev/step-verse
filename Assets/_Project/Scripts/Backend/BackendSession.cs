using System;
using System.Threading.Tasks;
using UnityEngine;

namespace StepVerse
{
    internal sealed class LinkedAccountSignInRequired : InvalidOperationException { }

    internal static class BackendSession
    {
        private static Task<IBackend> initialization;
        public static IBackend Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            initialization = null;
            Current = null;
        }

        public static async Task<IBackend> SignIn(GuestIdentity guest, bool useMock = false)
        {
            if (useMock)
            {
                var mock = new MockBackend();
                await mock.SignInGuest(guest);
                FirebaseStartupTrace.Phase("auth: MOCK selected after displayed startup failure");
                return Current = mock;
            }

            initialization ??= SelectBackend();
            IBackend backend;
            try
            {
                backend = await initialization;
            }
            catch (Exception error)
            {
                initialization = null;
                FirebaseStartupTrace.Failure("backend initialization", error);
                throw new FirebaseStartupException(error);
            }

            await backend.SignInGuest(guest);
            return Current = backend;
        }

        public static async Task<FirebaseBackend> SignInAccount(string email, string password)
        {
            initialization ??= SelectBackend();
            IBackend backend;
            try { backend = await initialization; }
            catch { initialization = null; throw; }
            if (backend is not FirebaseBackend firebase)
                throw new InvalidOperationException("Account sign-in requires an online Firebase session.");
            await firebase.SignInAccount(email, password);
            Current = firebase;
            return firebase;
        }

        private static async Task<IBackend> SelectBackend()
        {
            if ((Application.isBatchMode && !FirebaseStartupTrace.AutoLogin)
                || Array.Exists(Environment.GetCommandLineArgs(), a => a == "-stepverse-mock"))
                return new MockBackend();

            var init = FirebaseBackend.Initialize();
            if (await Task.WhenAny(init, Task.Delay(TimeSpan.FromSeconds(12))) != init)
                throw new TimeoutException("Firebase initialization exceeded 12 seconds.");
            return await init;
        }
    }
}
