using System;
using System.Threading.Tasks;
using Firebase.Auth;
using UnityEngine;

namespace StepVerse
{
    internal sealed class JourneyAccountSession : IDisposable
    {
        private const string DeviceKey = "NextStop.SensorDevice";
        private const string PreferencesKey = "NextStop.DeviceSettings";

        private readonly int _goal;
        private readonly Func<DateTime> _now;
        private readonly Func<double> _uptime;
        private readonly Func<(int Steps, long Coins)> _readRecap;
        private readonly Action<string, int, string, string, bool> _rememberAccount;
        private readonly Action _forgetTicket;
        private bool _disposed;
        private bool hasLocalBaseline, cloudReady, cloudBusy, cloudDirty, switchingAccount, preview, offline, handleReserved;
        private string linkedEmail, cloudRevision, deviceKey, player, displayHandle, uid, saveKey;
        private int pronoun;
        private double nextCloudSave;
        private JourneyProgress progress, legacyProgress;

        public JourneyProgress Progress => progress;
        public string DisplayHandle => displayHandle;
        public string UserId => uid;
        public string SaveKey => saveKey;
        public string DeviceId => deviceKey;
        public bool IsPreview => preview;
        public bool IsOffline => offline;
        public bool IsReserved => handleReserved;
        public bool IsSwitching => switchingAccount;
        public bool IsBusy => cloudBusy;
        public bool IsReady => cloudReady;
        public bool HasBaseline => hasLocalBaseline;
        public bool IsLinked => !string.IsNullOrEmpty(linkedEmail);
        public bool CanRetry => !preview && !cloudBusy && (!cloudReady || cloudDirty);
        public bool CanCredit => preview || cloudReady || hasLocalBaseline;
        public event Action StateChanged;
        public event Action<string> StatusChanged;
        public event Action<JourneyCloudSave.Snapshot> Restored;

        public JourneyAccountSession(int goal, Func<DateTime> now, Func<double> uptime,
            Func<(int Steps, long Coins)> readRecap, Action<string, int, string, string, bool> rememberAccount,
            Action forgetTicket)
        {
            _goal = goal;
            _now = now;
            _uptime = uptime;
            _readRecap = readRecap;
            _rememberAccount = rememberAccount;
            _forgetTicket = forgetTicket;
        }

        public JourneyCloudSave.Snapshot Open(string name, int choice, string userId, bool local,
            bool disconnected, string tag, bool reserved, JourneyCloudSave.Snapshot restored)
        {
            player = name;
            displayHandle = name + "#" + (string.IsNullOrEmpty(tag) ? JourneyIdentity.Candidate(name, userId ?? "preview-" + choice) : tag);
            handleReserved = reserved;
            pronoun = choice;
            uid = userId;
            preview = local;
            offline = disconnected;
            saveKey = "NextStop.Progress." + (string.IsNullOrEmpty(uid) ? player + "." + choice : uid);
            deviceKey = PlayerPrefs.GetString(DeviceKey, "");
            if (string.IsNullOrEmpty(deviceKey))
            {
                deviceKey = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(DeviceKey, deviceKey);
                PlayerPrefs.Save();
            }
            legacyProgress = PlayerPrefs.HasKey(saveKey)
                ? JsonUtility.FromJson<JourneyProgress>(PlayerPrefs.GetString(saveKey)) : null;
            var pending = !preview && restored == null && !string.IsNullOrEmpty(uid)
                ? JourneyCloudSave.LoadRecovery(uid) : null;
            hasLocalBaseline = preview || restored != null || pending != null || legacyProgress != null;
            if (restored == null)
            {
                cloudRevision = pending?.revision;
                cloudDirty = pending?.pending == true;
                cloudReady = false;
            }
            progress = restored?.progress ?? pending?.progress ?? legacyProgress ?? new JourneyProgress();
            if (!preview)
            {
                var preferences = PlayerPrefs.HasKey(PreferencesKey)
                    ? JsonUtility.FromJson<DevicePreferences>(PlayerPrefs.GetString(PreferencesKey)) : null;
                progress.soundOff = preferences?.soundOff ?? legacyProgress?.soundOff ?? false;
                progress.musicOff = preferences?.musicOff ?? legacyProgress?.musicOff ?? false;
                progress.vibrationOff = preferences?.vibrationOff ?? legacyProgress?.vibrationOff ?? false;
                if ((restored ?? pending)?.sensorDevice != deviceKey && (restored != null || pending != null))
                    progress.sensor = new SavedSensorReading();
            }
            progress.days ??= new System.Collections.Generic.List<JourneyDay>();
            progress.sensor ??= new SavedSensorReading();
            linkedEmail = string.IsNullOrEmpty(uid) ? "" : PlayerPrefs.GetString("NextStop.LinkedEmail." + uid, "");
            SetCloudStatus(preview ? "Editor preview" : AccountStatus("Connecting to cloud…"));
            return pending;
        }

        [Serializable]
        private sealed class DevicePreferences
        {
            public bool soundOff, musicOff, vibrationOff;
        }

        public void MarkAdvanced()
        {
            if (!preview) cloudDirty = true;
        }

        public void Save()
        {
            if (preview) PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(progress));
            else
            {
                PlayerPrefs.SetString(PreferencesKey, JsonUtility.ToJson(new DevicePreferences
                {
                    soundOff = progress.soundOff, musicOff = progress.musicOff, vibrationOff = progress.vibrationOff
                }));
                if (hasLocalBaseline && !switchingAccount && !string.IsNullOrEmpty(uid))
                {
                    cloudDirty = true;
                    PersistRecovery(true);
                }
            }
            PlayerPrefs.Save();
        }

        public void PersistRecap() => PersistRecovery(cloudDirty);

        private void PersistRecovery(bool pending)
        {
            if (preview || string.IsNullOrEmpty(uid) || !hasLocalBaseline) return;
            var recovery = new JourneyCloudSave.Snapshot
            {
                playerName = player, pronouns = pronoun, tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1),
                reserved = handleReserved, sensorDevice = deviceKey, revision = cloudRevision, progress = progress,
                pending = pending
            };
            (recovery.unshownWalkSteps, recovery.unshownWalkCoins) = _readRecap();
            JourneyCloudSave.StoreRecovery(uid, recovery);
        }

        public void Tick()
        {
            if (preview || cloudBusy || _uptime() < nextCloudSave) return;
            nextCloudSave = _uptime() + 10;
            Retry();
        }

        public void Retry()
        {
            if (cloudReady) _ = SaveCloud();
            else _ = RefreshAccountState();
        }

        public void Resume()
        {
            nextCloudSave = 0;
            if (!preview && cloudDirty) _ = SaveCloud();
        }

        public void RegainFocus()
        {
            if (!preview && !cloudReady) _ = RefreshAccountState();
        }

        private void SetCloudStatus(string message)
        {
            if (_disposed) return;
            StatusChanged?.Invoke(message);
            NotifyState();
        }

        private void NotifyState()
        {
            if (!_disposed) StateChanged?.Invoke();
        }

        public async Task RefreshAccountState()
        {
            if (cloudBusy || switchingAccount || preview) return;
            cloudBusy = true;
            NotifyState();
            try
            {
                var auth = await JourneyCloudSave.WithDeadline(JourneyAuthentication.GetAuth());
                var user = auth.CurrentUser;
                if (_disposed) return;
                if (user == null || user.UserId != uid)
                {
                    SetCloudStatus(AccountStatus("Sign in to reconnect to cloud"));
                    return;
                }
                offline = false;
                if (!user.IsAnonymous) ShowLinked(user.Email);
                if (cloudReady)
                {
                    SetCloudStatus(AccountStatus(cloudDirty ? "Cloud save pending" : "Saved to cloud"));
                    return;
                }

                var remote = await JourneyCloudSave.Read(user);
                if (_disposed) return;
                bool pendingUpload = cloudDirty && hasLocalBaseline;
                if (remote == null && !string.IsNullOrEmpty(cloudRevision))
                    throw new InvalidOperationException("A known cloud save disappeared.");
                if (remote != null && pendingUpload)
                {
                    progress.ReconcileWalkingHistory(remote.progress, _now(), _goal, JourneyStories.Stories.Length);
                    remote.progress = progress;
                    remote.sensorDevice = deviceKey;
                }
                cloudRevision = remote?.revision;
                var initial = remote ?? new JourneyCloudSave.Snapshot
                {
                    playerName = player, pronouns = pronoun,
                    tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1), reserved = handleReserved,
                    sensorDevice = deviceKey, progress = hasLocalBaseline ? progress : legacyProgress ?? progress
                };
                bool migrateLegacy = !pendingUpload && remote != null && legacyProgress != null &&
                    legacyProgress.ContainsProgressFrom(remote.progress);
                if (migrateLegacy)
                {
                    initial.progress = legacyProgress;
                    initial.sensorDevice = deviceKey;
                }
                if (hasLocalBaseline && initial.sensorDevice != deviceKey)
                {
                    initial.progress.sensor = progress.sensor;
                    initial.sensorDevice = deviceKey;
                }
                cloudReady = true;
                Restored?.Invoke(initial);
                cloudDirty = remote == null || migrateLegacy || cloudDirty || pendingUpload;
                PersistRecovery(cloudDirty);
                nextCloudSave = _uptime() + (cloudDirty ? 0 : 10);
                if (remote != null && !migrateLegacy) RemoveMigratedProgress();
                if (!user.IsAnonymous) ShowLinked(user.Email);
                SetCloudStatus(AccountStatus(cloudDirty ? "Saving…" : "Saved to cloud"));
            }
            catch (Exception) { if (!_disposed) SetCloudStatus(AccountStatus("Cloud unavailable · retry")); }
            finally
            {
                cloudBusy = false;
                NotifyState();
            }
        }

        public string AccountStatus(string status) =>
            string.IsNullOrEmpty(linkedEmail) ? status : linkedEmail + " · " + status;

        private void ShowLinked(string email)
        {
            linkedEmail = email ?? "";
            PlayerPrefs.SetString("NextStop.LinkedEmail." + uid, linkedEmail);
            PlayerPrefs.Save();
        }

        private void RemoveMigratedProgress()
        {
            if (!PlayerPrefs.HasKey(saveKey)) return;
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }

        public async Task SaveCloud()
        {
            if (cloudBusy || !cloudReady || !cloudDirty || switchingAccount) return;
            cloudBusy = true;
            NotifyState();
            cloudDirty = false;
            nextCloudSave = _uptime() + 10;
            try
            {
                var auth = await JourneyCloudSave.WithDeadline(JourneyAuthentication.GetAuth());
                var user = auth.CurrentUser;
                if (_disposed) return;
                if (user == null || user.UserId != uid)
                    throw new InvalidOperationException("Cloud session unavailable.");
                var snapshot = new JourneyCloudSave.Snapshot
                {
                    playerName = player, pronouns = pronoun, tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1),
                    reserved = handleReserved, sensorDevice = deviceKey, progress = progress
                };
                string revision = await JourneyCloudSave.Write(user, snapshot, cloudRevision);
                if (_disposed) return;
                if (revision == null)
                {
                    cloudReady = false;
                    cloudDirty = true;
                    nextCloudSave = _uptime() + 3;
                    SetCloudStatus(AccountStatus("Syncing newer cloud progress…"));
                    return;
                }
                cloudRevision = revision;
                PersistRecovery(cloudDirty);
                RemoveMigratedProgress();
                SetCloudStatus(AccountStatus(cloudDirty ? "Saving…" : "Saved to cloud"));
            }
            catch (Exception)
            {
                cloudDirty = true;
                if (!_disposed) SetCloudStatus(AccountStatus("Cloud save pending"));
            }
            finally
            {
                cloudBusy = false;
                NotifyState();
            }
        }

        public async Task<bool> Restore(string email, string password)
        {
            if (cloudBusy) throw new InvalidOperationException("Cloud save in progress.");
            switchingAccount = true;
            try
            {
                var snapshot = await JourneyCloudSave.CheckCredentials(email, password);
                if (_disposed || snapshot == null) return false;
                var auth = await JourneyAuthentication.InitializeAuth();
                if (_disposed) return false;
                var user = (await auth.SignInWithEmailAndPasswordAsync(email, password)).User;
                if (_disposed) return false;
                uid = user.UserId;
                saveKey = "NextStop.Progress." + uid;
                _rememberAccount(snapshot.playerName, snapshot.pronouns, uid, snapshot.tag, snapshot.reserved);
                cloudRevision = snapshot.revision;
                cloudReady = true;
                Restored?.Invoke(snapshot);
                cloudDirty = false;
                PersistRecovery(false);
                ShowLinked(user.Email);
                SetCloudStatus(AccountStatus("Saved to cloud"));
                return true;
            }
            finally { switchingAccount = false; }
        }

        public static async Task ResetPassword(string email)
        {
            var auth = await JourneyAuthentication.InitializeAuth();
            await auth.SendPasswordResetEmailAsync(email);
        }

        public async Task<bool> SignOut()
        {
            if (switchingAccount || cloudBusy || !IsLinked) return false;
            try
            {
                Save();
                if (cloudDirty) await SaveCloud();
                if (_disposed) return false;
                if (cloudDirty)
                {
                    SetCloudStatus(AccountStatus("Reconnect and save before signing out."));
                    return false;
                }
                switchingAccount = true;
                var auth = await JourneyCloudSave.WithDeadline(JourneyAuthentication.GetAuth());
                if (_disposed) return false;
                if (auth.CurrentUser?.UserId != uid)
                    throw new InvalidOperationException("Account session changed.");
                auth.SignOut();
                _forgetTicket();
                return true;
            }
            catch
            {
                switchingAccount = false;
                SetCloudStatus(AccountStatus("Sign out could not complete."));
                return false;
            }
        }

        public async Task<bool> Link(string email, string password)
        {
            var auth = await JourneyAuthentication.InitializeAuth();
            if (_disposed) return false;
            var user = auth.CurrentUser;
            if (preview && user == null) user = (await auth.SignInAnonymouslyAsync()).User;
            if (_disposed) return false;
            if (user == null || (!preview && (!cloudReady || user.UserId != uid)) || !user.IsAnonymous)
                throw new InvalidOperationException("Guest sign-in required.");
            using var credential = EmailAuthProvider.GetCredential(email, password);
            await user.LinkWithCredentialAsync(credential);
            if (_disposed) return false;
            try { await user.TokenAsync(true); }
            catch (Exception) { Debug.LogWarning("Cloud authorization refresh will retry."); }
            if (_disposed) return false;
            if (preview) PromotePreview(user);
            ShowLinked(email);
            if (!cloudReady) await RefreshAccountState();
            if (_disposed) return false;
            cloudDirty = true;
            PersistRecovery(true);
            await SaveCloud();
            return !_disposed;
        }

#if UNITY_EDITOR
        public async Task<bool> EnableCloudSimulation(bool batchMode)
        {
            if (batchMode && preview) return true;
            if (preview)
            {
                cloudBusy = true;
                NotifyState();
                try
                {
                    var auth = await JourneyAuthentication.InitializeAuth();
                    if (_disposed) return false;
                    var user = auth.CurrentUser ?? (await auth.SignInAnonymouslyAsync()).User;
                    if (_disposed || user == null) return false;
                    if (!user.IsAnonymous)
                    {
                        SetCloudStatus("Sign in to the linked journey before adding steps.");
                        return false;
                    }
                    await JourneyCloudSave.Read(user);
                    if (_disposed) return false;
                    PromotePreview(user);
                }
                catch (Exception)
                {
                    SetCloudStatus("Connect to Firebase before adding test steps.");
                    return false;
                }
                finally { cloudBusy = false; NotifyState(); }
            }

            if (!cloudReady) await RefreshAccountState();
            return !_disposed && cloudReady;
        }
#endif

        private void PromotePreview(FirebaseUser user)
        {
            uid = user.UserId;
            saveKey = "NextStop.Progress." + uid;
            preview = false;
            offline = false;
            legacyProgress = progress;
            var tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1);
            _rememberAccount(player, pronoun, uid, tag, handleReserved);
            NotifyState();
        }

        public void Dispose()
        {
            _disposed = true;
            StateChanged = null;
            StatusChanged = null;
            Restored = null;
        }
    }
}
