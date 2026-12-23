using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Database;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Owns the authored journey screen, local story save and step-counting lifecycle.</summary>
    public sealed class NextStopJourneyView : MonoBehaviour
    {
        [SerializeField] private GameObject welcome, content, profile, leaderboard, settings, debug;
        [SerializeField] private Image avatar, storyArt, ring, traveler;
        [SerializeField] private JourneyProfileView profileView;
        [SerializeField] private Sprite[] portraits, avatarPortraits, locations, travelerPoses;
        [SerializeField] private Sprite cornerInterior;
        [SerializeField] private TMP_Text coins, steps, streak, storyTitle, storyText, pageLabel, nextGate, source, accountLabel;
        [SerializeField] private JourneyLeaderboardPanel rankings;
        [SerializeField] private CanvasGroup storyPanel;
        [SerializeField] private GameObject nextGateIcon;
        [SerializeField] private StoryPageSwipe pageSwipe, panelSwipe;
        private Coroutine pageTurn;
        [SerializeField] private Button avatarButton, leaderboardButton, settingsButton, previous, next, debugOpen, debugAdd, debugDay, link;
        [SerializeField] private Button[] periodButtons, closeButtons;
        [SerializeField] private Toggle sound, music, vibration;
        [SerializeField] private AudioSource effects, soundtrack;
        [SerializeField] private AccountFormView accountForm;
        [SerializeField] private GameConfig stepConfig;
        [SerializeField] private int[] gates = { 0, 1000, 1500, 2500, 3500, 4500, 5500, 6500, 7500, 8500, 9500, 10000 };
        private JourneyProgress progress;
        private string player, displayHandle, uid, saveKey;
        private bool handleReserved;
        private int pronoun, page, boardRequest, dayOffset;
        private string refreshedDay;
        private bool preview, offline, active;
        private BotModel bots;
        private double nextPublish;
        private AndroidSensorStepProvider sensor;
        private SensorReadingProcessor processor;
        private bool sensorStarted, focused = true;
        private DateTime Now => DateTime.Now.AddDays(dayOffset);
        private int Goal => gates[gates.Length - 1];

        private void Awake()
        {
            bots = new BotModel(stepConfig.Rules.pivot, stepConfig.ItemCatalog?.items ?? Array.Empty<ItemDefinition>());
            avatarButton.onClick.AddListener(() => { Refresh(); profile.SetActive(true); Click(); });
            leaderboardButton.onClick.AddListener(() => { leaderboard.SetActive(true); SelectPeriod(0); Click(); });
            settingsButton.onClick.AddListener(() => { settings.SetActive(true); Click(); if (!preview && !offline) _ = RefreshAccountState(); });
            previous.onClick.AddListener(() => TurnPage(-1));
            next.onClick.AddListener(() => TurnPage(1));
            if (pageSwipe != null) pageSwipe.Turn += TurnPage;
            if (panelSwipe != null) panelSwipe.Turn += TurnPage;
            debugOpen.onClick.AddListener(() => debug.SetActive(!debug.activeSelf));
            debugAdd.onClick.AddListener(() => Credit(500, true));
            debugDay.onClick.AddListener(() => { dayOffset++; if (progress.AdvanceIfReady(Now, Goal, JourneyStories.Stories.Length)) page = 0; Refresh(); Save(); });
            foreach (var button in closeButtons)
                button.onClick.AddListener(() => button.transform.parent.gameObject.SetActive(false));
            for (int i = 0; i < periodButtons.Length; i++)
            {
                int index = i;
                periodButtons[i].onClick.AddListener(() => SelectPeriod(index));
            }
            sound.onValueChanged.AddListener(on => { if (active) { progress.soundOff = !on; Save(); Click(); } });
            music.onValueChanged.AddListener(on => { if (active) { progress.musicOff = !on; ApplyAudio(); Save(); } });
            vibration.onValueChanged.AddListener(on => { if (active) { progress.vibrationOff = !on; Save(); } });
            link.onClick.AddListener(OpenAccount);
        }

        public void Open(string name, int choice, string userId, bool local, bool disconnected = false, string tag = null, bool reserved = false)
        {
            if (active) return;
            player = name;
            displayHandle = name + "#" + (string.IsNullOrEmpty(tag) ? JourneyIdentity.Candidate(name, userId ?? "preview-" + choice) : tag);
            handleReserved = reserved;
            pronoun = choice;
            uid = userId;
            preview = local;
            offline = disconnected;
            saveKey = "NextStop.Progress." + (string.IsNullOrEmpty(uid) ? player + "." + choice : uid);
            progress = JsonUtility.FromJson<JourneyProgress>(PlayerPrefs.GetString(saveKey, "{}")) ?? new JourneyProgress();
            progress.days ??= new List<JourneyDay>();
            progress.sensor ??= new SavedSensorReading();
            progress.episode = Mathf.Clamp(progress.episode, 0, JourneyStories.Stories.Length - 1);
            progress.AdvanceIfReady(Now, Goal, JourneyStories.Stories.Length);
            page = progress.Page(gates);
            avatar.sprite = avatarPortraits != null && avatarPortraits.Length == portraits.Length ? avatarPortraits[choice] : portraits[choice];
            if (traveler != null) traveler.sprite = travelerPoses[choice];
            welcome.SetActive(false);
            content.SetActive(true);
            active = true;
            debugOpen.gameObject.SetActive(preview);
            sound.SetIsOnWithoutNotify(!progress.soundOff);
            music.SetIsOnWithoutNotify(!progress.musicOff);
            vibration.SetIsOnWithoutNotify(!progress.vibrationOff);
            vibration.interactable = Application.isMobilePlatform;
            link.interactable = !preview && !offline;
            accountLabel.text = preview || offline ? "Link Account (online only)" : "Link Account";
            ApplyAudio();
            StartSensor();
            Refresh();
        }

        private void StartSensor()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (preview) return;
            const string permission = "android.permission.ACTIVITY_RECOGNITION";
            sensor = new AndroidSensorStepProvider(stepConfig.Rules.pivot.androidStepSensorType);
            if (!sensor.IsAvailable) { source.text = "Step sensor unavailable"; return; }
            processor = new SensorReadingProcessor(progress.sensor, new StepValidator(stepConfig.Rules));
            if (sensor.Api >= stepConfig.Rules.pivot.androidPermissionApi && !UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
                UnityEngine.Android.Permission.RequestUserPermission(permission);
#else
            source.text = "SIMULATED · editor preview";
#endif
        }

        private void Update()
        {
            if (!active) return;
            if (refreshedDay != Clock.Key(Now))
            {
                if (progress.AdvanceIfReady(Now, Goal, JourneyStories.Stories.Length)) page = 0;
                Refresh();
                Save();
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (sensor != null && sensor.IsAvailable)
            {
                if (!sensorStarted && (sensor.Api < stepConfig.Rules.pivot.androidPermissionApi ||
                    UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.ACTIVITY_RECOGNITION")))
                    sensorStarted = sensor.Start();
                if (sensorStarted && sensor.Take(out long total, out double timestamp))
                {
                    var result = processor.Process(Clock.Key(Now), total, timestamp, focused);
                    Credit(result.AcceptedDelta, false);
                    Save();
                }
                source.text = sensorStarted ? "REAL STEPS" : "Allow activity permission";
            }
#endif
            if (!preview && !offline && handleReserved && Time.unscaledTimeAsDouble >= nextPublish)
            {
                nextPublish = Time.unscaledTimeAsDouble + 15;
                _ = PublishScores();
            }
        }

        private void OnApplicationFocus(bool focus) { focused = focus; if (active && !focus) Save(); }
        private void OnDestroy() { sensor?.Dispose(); if (active) Save(); }

        private void Credit(int delta, bool simulated)
        {
            int oldEpisode = progress.episode, oldPage = progress.Page(gates);
            progress.Add(delta, simulated, Now, Goal, JourneyStories.Stories.Length);
            int unlocked = progress.Page(gates);
            if (progress.episode != oldEpisode || unlocked > oldPage)
            {
                page = unlocked;
                Click();
                if (Application.isMobilePlatform && !progress.vibrationOff) Handheld.Vibrate();
            }
            Save();
            Refresh();
        }

        private void Refresh()
        {
            refreshedDay = Clock.Key(Now);
            int unlocked = progress.Page(gates);
            page = Math.Clamp(page, 0, unlocked);
            int episode = progress.episode;

            storyTitle.text = JourneyStories.Stories[episode][0];
            storyText.text = JourneyStories.Page(episode, page, pronoun);
            pageLabel.text = $"{page + 1} / {gates.Length}";
            if (nextGate != null)
                nextGate.text = unlocked == gates.Length - 1 ? "Story complete" :
                    page < unlocked ? "Swipe to turn page" : $"Next page at {JourneyIdentity.Compact(gates[unlocked + 1])} steps";
            if (nextGateIcon != null) nextGateIcon.SetActive(page == unlocked && unlocked < gates.Length - 1);
            storyArt.sprite = episode == 0 && page > 0 && cornerInterior != null ? cornerInterior : locations[episode % locations.Length];
            var cover = storyArt.GetComponent<AspectRatioFitter>();
            if (cover != null) cover.aspectRatio = storyArt.sprite.rect.width / storyArt.sprite.rect.height;
            ring.fillAmount = Mathf.Clamp01((float)progress.episodeSteps / Goal);
            steps.text = $"{JourneyIdentity.Compact(progress.episodeSteps)} / {JourneyIdentity.Compact(Goal)}";
            coins.text = JourneyIdentity.Compact(progress.Coins);
            if (streak != null) streak.text = progress.CurrentStreak(Now, Goal).ToString();
            if (profileView != null)
                profileView.Refresh(displayHandle, avatar.sprite, progress, Now, Goal, !preview && !handleReserved);
            previous.interactable = page > 0;
            next.interactable = page < unlocked;
            if (preview) source.text = "SIMULATED · preview";
            else if (offline) source.text = "Offline · saved journey";
        }

        private void TurnPage(int direction)
        {
            if (!active || pageTurn != null || profile.activeSelf || leaderboard.activeSelf ||
                settings.activeSelf || debug.activeSelf) return;
            int target = page + direction;
            if (target < 0 || target > progress.Page(gates)) return;
            Click();
            if (storyPanel == null)
            {
                page = target;
                Refresh();
                return;
            }
            pageTurn = StartCoroutine(AnimatePage(target, direction));
        }

        private IEnumerator AnimatePage(int target, int direction)
        {
            float duration = .16f;
            var pageRect = (RectTransform)storyPanel.transform;
            var restingPosition = pageRect.anchoredPosition;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                storyPanel.alpha = 1 - t;
                pageRect.anchoredPosition = restingPosition - Vector2.right * direction * 46 * t;
                yield return null;
            }
            page = target;
            Refresh();
            elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                storyPanel.alpha = t;
                pageRect.anchoredPosition = restingPosition + Vector2.right * direction * 46 * (1 - t);
                yield return null;
            }
            storyPanel.alpha = 1;
            pageRect.anchoredPosition = restingPosition;
            pageTurn = null;
        }

        private void Save() { PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(progress)); PlayerPrefs.Save(); }
        private void Click() { if (effects != null && !progress.soundOff) effects.Play(); }
        private void ApplyAudio() { if (soundtrack != null) { if (progress.musicOff) soundtrack.Stop(); else if (!soundtrack.isPlaying) soundtrack.Play(); } }

        private DateTime PeriodStart(int choice) => choice == 0 ? Now.Date :
            choice == 1 ? WeekKey.Start(Now) : new DateTime(Now.Year, Now.Month, 1);
        private string PeriodPath(int choice) => "nextStopLeaderboard/" + (choice == 0 ? "daily" : choice == 1 ? "weekly" : "monthly") + "/" + Clock.Key(PeriodStart(choice));
        private async Task<DatabaseReference> Database()
        {
            var auth = await NextStopWelcomeView.InitializeAuth();
            return FirebaseDatabase.GetInstance(auth.App, "https://stepverse-50cb4-default-rtdb.asia-southeast1.firebasedatabase.app/").RootReference;
        }

        private async Task PublishScores()
        {
            try
            {
                var root = await Database();
                for (int i = 0; i < 3; i++)
                {
                    int score = progress.Total(PeriodStart(i), Now, true);
                    await root.Child(PeriodPath(i)).Child(uid).SetValueAsync(new Dictionary<string, object>
                    { ["name"] = displayHandle, ["steps"] = score, ["pronoun"] = pronoun });
                }
            }
            catch (Exception error) { Debug.LogWarning($"Journey leaderboard sync: {error.GetBaseException().GetType().Name}"); }
        }

        private async void SelectPeriod(int choice)
        {
            int request = ++boardRequest;
            for (int i = 0; i < periodButtons.Length; i++)
            {
                periodButtons[i].image.color = i == choice ? new Color(1f, .72f, .17f) : new Color(.14f, .08f, .22f);
                periodButtons[i].GetComponentInChildren<TMP_Text>().color = i == choice
                    ? new Color(.12f, .07f, .18f) : new Color(1f, .94f, .80f);
            }

            DateTime now = Now;
            DateTime start = PeriodStart(choice);
            string path = PeriodPath(choice);
            var entries = new List<LeagueEntry>();
            const string localId = "local-player";
            string playerId = string.IsNullOrEmpty(uid) ? localId : uid;
            bool online = !preview && !offline && handleReserved;
            if (online) rankings.Show(Array.Empty<LeagueEntry>(), 0, "Loading…");
            string message = online ? "" : preview ? "Local preview" : "Offline";
            if (online)
            {
                try
                {
                    var root = await Database();
                    var snapshot = await root.Child(path).GetValueAsync();
                    foreach (var row in snapshot.Children)
                    {
                        entries.Add(new LeagueEntry
                        {
                            id = row.Key, handle = Convert.ToString(row.Child("name").Value),
                            steps = Convert.ToInt32(row.Child("steps").Value)
                        });
                    }
                }
                catch (Exception)
                {
                    entries.Clear();
                    online = false;
                    message = "Offline · rankings unavailable";
                }
            }

            if (this == null || request != boardRequest || !leaderboard.activeSelf) return;
            int stepsForPeriod = progress.Total(start, now, online);
            var ownEntry = entries.Find(row => row.id == playerId);
            if (ownEntry == null)
                entries.Add(new LeagueEntry { id = playerId, handle = displayHandle, steps = stepsForPeriod });
            else
                ownEntry.steps = Math.Max(ownEntry.steps, stepsForPeriod);
            AddLeaderboardBots(entries, start, now);
            var ordered = LeagueEngine.Rank(entries);
            rankings.Show(ordered, LeagueEngine.Position(ordered, playerId), message);
        }

        private void AddLeaderboardBots(List<LeagueEntry> entries, DateTime start, DateTime now)
        {
            var config = stepConfig.Rules.pivot;
            int count = Mathf.Clamp(config.groupSize - config.maxRealPerGroup, 0, JourneyLeaderboardPanel.Limit - 1);
            for (int i = 0; i < count; i++)
            {
                string id = "bot:" + i;
                string week = WeekKey.From(now);
                var entry = bots.Evaluate(id, i, week, now);
                int score = 0;
                for (var day = start; day <= now.Date; day = day.AddDays(1))
                {
                    var end = day == now.Date ? now : day.AddDays(1).AddTicks(-1);
                    var previous = day.AddTicks(-1);
                    string dayWeek = WeekKey.From(day);
                    score += bots.Evaluate(id, i, dayWeek, end).steps;
                    if (WeekKey.From(previous) == dayWeek)
                        score -= bots.Evaluate(id, i, dayWeek, previous).steps;
                }

                entry.steps = score;
                entries.Add(entry);
            }
        }

        private async Task RefreshAccountState()
        {
            try
            {
                var auth = await NextStopWelcomeView.InitializeAuth();
                var user = auth.CurrentUser;
                if (this == null) return;
                bool linked = user != null && user.UserId == uid && !user.IsAnonymous;
                link.interactable = !linked;
                accountLabel.text = linked ? "Account linked" : "Link Account";
            }
            catch { if (this != null) accountLabel.text = "Link account (unavailable)"; }
        }

        private void OpenAccount()
        {
            accountForm.Open(async (email, password) =>
            {
                var auth = await NextStopWelcomeView.InitializeAuth();
                var user = auth.CurrentUser;
                if (user == null || user.UserId != uid || !user.IsAnonymous) throw new InvalidOperationException("Guest sign-in required.");
                using var credential = EmailAuthProvider.GetCredential(email, password);
                await user.LinkWithCredentialAsync(credential);
                await user.SendEmailVerificationAsync();
                link.interactable = false;
                accountLabel.text = "Account linked";
                return true;
            }, "Linked. Check your email to verify.", "Could not link. Check your details and connection.");
        }
    }
}

