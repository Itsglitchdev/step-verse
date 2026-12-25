using System;
using System.Linq;
using Firebase;
using Firebase.Auth;
using UnityEditor;
using UnityEngine;

namespace StepVerse.Editor
{
    internal static class GuestLoginDebug
    {
        private const string SignOutMenu = "The Next Stop/Debug/Sign Out Guest";
        private const string RestoreMenu = "The Next Stop/Debug/Restore Previous Guest";
        private static bool busy;

        private static string ActiveGuestKey => GuestStore.Scoped(GuestStore.GuestKey);
        private static string ActiveHandleKey => GuestStore.Scoped(GameServices.HandleKey);
        private static string PreviousGuestKey => GuestStore.Scoped("StepVerse.Editor.PreviousGuest");

        [MenuItem(SignOutMenu, true)]
        private static bool CanSignOut() => IsIdle() && PlayerPrefs.HasKey(ActiveGuestKey);

        [MenuItem(RestoreMenu, true)]
        private static bool CanRestore() => IsIdle() && PlayerPrefs.HasKey(PreviousGuestKey);

        private static bool IsIdle() => !busy && !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(SignOutMenu)]
        private static async void SignOut()
        {
            if (!CanSignOut()) return;
            if (PlayerPrefs.HasKey(PreviousGuestKey) && !EditorUtility.DisplayDialog("Replace remembered guest?",
                "The Restore Previous Guest command will remember the guest you're signing out now.", "Sign out", "Cancel"))
                return;

            busy = true;
            try
            {
                string saved = PlayerPrefs.GetString(ActiveGuestKey);
                await SignOutFirebase(JsonUtility.FromJson<GuestIdentity>(saved));
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Stop Play Mode before switching guests.");
                PlayerPrefs.SetString(PreviousGuestKey, saved);
                PlayerPrefs.DeleteKey(ActiveGuestKey);
                PlayerPrefs.DeleteKey(ActiveHandleKey);
                PlayerPrefs.Save();
                Debug.Log("The Next Stop guest signed out. Play from Boot to enter a new name.");
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { busy = false; }
        }

        [MenuItem(RestoreMenu)]
        private static async void Restore()
        {
            if (!CanRestore()) return;
            if (PlayerPrefs.HasKey(ActiveGuestKey) && !EditorUtility.DisplayDialog("Switch back to previous guest?",
                "The current guest will be remembered so you can switch back.", "Switch guest", "Cancel"))
                return;

            busy = true;
            try
            {
                string current = PlayerPrefs.GetString(ActiveGuestKey);
                string previous = PlayerPrefs.GetString(PreviousGuestKey);
                if (!string.IsNullOrEmpty(current))
                    await SignOutFirebase(JsonUtility.FromJson<GuestIdentity>(current));
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Stop Play Mode before switching guests.");

                var guest = JsonUtility.FromJson<GuestIdentity>(previous);
                GuestStore.Save(guest);
                if (string.IsNullOrEmpty(guest.Name)) PlayerPrefs.DeleteKey(ActiveHandleKey);
                else PlayerPrefs.SetString(ActiveHandleKey, guest.Name);
                if (string.IsNullOrEmpty(current)) PlayerPrefs.DeleteKey(PreviousGuestKey);
                else PlayerPrefs.SetString(PreviousGuestKey, current);
                PlayerPrefs.Save();
                Debug.Log("The Next Stop guest restored. Play from Boot to sign in again.");
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { busy = false; }
        }

        private static async System.Threading.Tasks.Task SignOutFirebase(GuestIdentity guest)
        {
            if (string.IsNullOrEmpty(guest?.Uid) || guest.Uid == "guest-" + guest.Key ||
                Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-stepverse-mock"))
                return;

            var status = await FirebaseApp.CheckDependenciesAsync();
            if (status != DependencyStatus.Available)
                throw new InvalidOperationException($"Guest sign-out could not access Firebase ({status}).");
            var auth = FirebaseAuth.DefaultInstance;
            if (auth.CurrentUser?.UserId == guest.Uid) auth.SignOut();
        }
    }
}

