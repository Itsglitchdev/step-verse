using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Owns the authored journey screen, local story save and step-counting lifecycle.</summary>
    public sealed class NextStopJourneyView : MonoBehaviour
    {
        [SerializeField] private GameObject welcome, content, profile, leaderboard, settings, debug, walkRecap, storyReturn;
        [SerializeField] private Image avatar, storyArt, ring, traveler;
        [SerializeField] private JourneyProfileView profileView;
        [SerializeField] private Sprite[] portraits, avatarPortraits, locations, travelerPoses;
        [SerializeField] private Sprite cornerInterior;
        [SerializeField] private TMP_Text coins, steps, streak, storyTitle, storyText, pageLabel, nextGate, source, accountLabel;
        [SerializeField] private JourneyLeaderboardPanel rankings;
        [SerializeField] private CanvasGroup storyPanel;
        [SerializeField] private GameObject nextGateIcon;
        [SerializeField] private StoryPageSwipe pageSwipe, panelSwipe;
        [SerializeField] private GameObject cornerChoices;
        [SerializeField] private Button chooseCompany, chooseWarmDrink;
        [SerializeField] private RectTransform[] rainDrops, driftingLights;
        [SerializeField] private CanvasGroup rainLayer, lightLayer;
        private Coroutine pageTurn;
        [SerializeField] private Button avatarButton, leaderboardButton, settingsButton, previous, next, debugOpen, debugAdd, debugDay, link;
        [SerializeField] private Button[] periodButtons, closeButtons;
        [SerializeField] private Toggle sound, music, vibration;
        [SerializeField] private AudioSource effects, soundtrack;
        [SerializeField] private AccountFormView accountForm, signInForm;
        [SerializeField] private Button signIn, retryCloudSave, dismissRecap, healthSettings, dismissStoryReturn, signOut, confirmSignOut, cancelSignOut;
        [SerializeField] private GameObject signOutPanel;
        [SerializeField] private TMP_Text cloudStatus, recapDetails, storyReturnDetails, storyReturnTitle, storyReturnAction;
        private string lastStoryReturnCheck;
        private bool hasLocalBaseline;
        private bool cloudReady, cloudBusy, cloudDirty, switchingAccount, cloudConflict;
        private string linkedEmail, cloudRevision, deviceKey;
        private JourneyProgress legacyProgress;
        private bool recapOnReading = true;
        private int walkingAwaySteps;
        private long walkingAwayCoins;
        private const string DeviceKey = "NextStop.SensorDevice";
        private const string PreferencesKey = "NextStop.DeviceSettings";
        private double nextCloudSave;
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
#if UNITY_ANDROID && !UNITY_EDITOR
        private bool sensorStarted;
        private AndroidJavaObject healthReading;
        private string healthDay;
        private double nextHealthRead;
        private bool healthAvailable;
        private const string HealthStepPermission = "android.permission.health.READ_STEPS";
#endif
        private bool focused = true;
        private DateTime Now => DateTime.Now.AddDays(dayOffset);
        private int Goal => gates[gates.Length - 1];

        private void Awake()
        {
            bots = new BotModel(stepConfig.Rules.pivot, stepConfig.ItemCatalog?.items ?? Array.Empty<ItemDefinition>());
            avatarButton.onClick.AddListener(() => { Refresh(); profile.SetActive(true); Click(); });
            leaderboardButton.onClick.AddListener(() => { leaderboard.SetActive(true); SelectPeriod(0); Click(); });
            settingsButton.onClick.AddListener(() => { settings.SetActive(true); Click(); if (!preview) _ = RefreshAccountState(); });
            if (chooseCompany != null) chooseCompany.onClick.AddListener(() => ChooseStoryOption(1));
            if (chooseWarmDrink != null) chooseWarmDrink.onClick.AddListener(() => ChooseStoryOption(2));
            previous.onClick.AddListener(() => TurnPage(-1));
            next.onClick.AddListener(() => TurnPage(1));
            if (pageSwipe != null) pageSwipe.Turn += TurnPage;
            if (panelSwipe != null) panelSwipe.Turn += TurnPage;
            debugOpen.onClick.AddListener(() => debug.SetActive(!debug.activeSelf));
#if UNITY_EDITOR
            debugAdd.onClick.AddListener(() => SimulateStepsFromEditor(500));
#else
            debugAdd.onClick.AddListener(() => Credit(500, true));
#endif
            debugDay.onClick.AddListener(() => { dayOffset++; if (progress.AdvanceIfReady(Now, Goal, JourneyStories.Stories.Length)) page = 0; Refresh(); Save(); });
            foreach (var button in closeButtons)
            {
                // Overlay close buttons already have a scene-authored listener.
                if (button.onClick.GetPersistentEventCount() == 0)
                    button.onClick.AddListener(() => button.transform.parent.gameObject.SetActive(false));
            }
            for (int i = 0; i < periodButtons.Length; i++)
            {
                int index = i;
                periodButtons[i].onClick.AddListener(() => SelectPeriod(index));
            }
            sound.onValueChanged.AddListener(on => { if (active) { progress.soundOff = !on; Save(); Click(); } });
            music.onValueChanged.AddListener(on => { if (active) { progress.musicOff = !on; ApplyAudio(); Save(); } });
            vibration.onValueChanged.AddListener(on => { if (active) { progress.vibrationOff = !on; Save(); } });
            if (accountForm != null) link.onClick.AddListener(OpenAccount);
            if (signIn != null && signInForm != null) signIn.onClick.AddListener(() => ShowRestore(signInForm));
            if (retryCloudSave != null) retryCloudSave.onClick.AddListener(RetryCloudSave);
            if (dismissRecap != null) dismissRecap.onClick.AddListener(() => walkRecap.SetActive(false));
            if (dismissStoryReturn != null) dismissStoryReturn.onClick.AddListener(() => storyReturn.SetActive(false));
            if (signOut != null) signOut.onClick.AddListener(() => signOutPanel.SetActive(true));
            if (confirmSignOut != null) confirmSignOut.onClick.AddListener(SignOut);
            if (cancelSignOut != null) cancelSignOut.onClick.AddListener(() => signOutPanel.SetActive(false));
            if (healthSettings != null) healthSettings.onClick.AddListener(OpenHealthSettings);
        }

        public void Open(string name, int choice, string userId, bool local, bool disconnected = false, string tag = null, bool reserved = false) =>
            Open(name, choice, userId, local, disconnected, tag, reserved, null);

        private void Open(string name, int choice, string userId, bool local, bool disconnected, string tag, bool reserved, JourneyCloudSave.Snapshot restored)
        {
            if (active) return;
            player = name;
            displayHandle = name + "#" + (string.IsNullOrEmpty(tag) ? JourneyIdentity.Candidate(name, userId ?? "preview-" + choice) : tag);
            handleReserved = reserved;
            pronoun = choice;
            uid = userId;
            preview = local;
            lastStoryReturnCheck = null;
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
#if UNITY_ANDROID && !UNITY_EDITOR
            if (restored == null)
            {
                walkingAwaySteps = pending?.unshownWalkSteps ?? 0;
                walkingAwayCoins = pending?.unshownWalkCoins ?? 0;
            }
#endif
            if (!preview)
            {
                var preferences = PlayerPrefs.HasKey(PreferencesKey)
                    ? JsonUtility.FromJson<DevicePreferences>(PlayerPrefs.GetString(PreferencesKey)) : null;
                progress.soundOff = preferences?.soundOff ?? legacyProgress?.soundOff ?? false;
                progress.musicOff = preferences?.musicOff ?? legacyProgress?.musicOff ?? false;
                progress.vibrationOff = preferences?.vibrationOff ?? legacyProgress?.vibrationOff ?? false;
                if ((restored ?? pending)?.sensorDevice != deviceKey && (restored != null || pending != null)) progress.sensor = new SavedSensorReading();
            }
            progress.days ??= new List<JourneyDay>();
            progress.sensor ??= new SavedSensorReading();
            progress.episode = Mathf.Clamp(progress.episode, 0, JourneyStories.Stories.Length - 1);
            if (progress.AdvanceIfReady(Now, Goal, JourneyStories.Stories.Length) && !preview) cloudDirty = true;
            progress.EnableCornerChoice(Goal);
            progress.EnableEpisodeChoices(Goal);
            page = progress.ResumePage(gates);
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
            linkedEmail = string.IsNullOrEmpty(uid) ? "" : PlayerPrefs.GetString("NextStop.LinkedEmail." + uid, "");
            link.gameObject.SetActive(string.IsNullOrEmpty(linkedEmail));
            link.interactable = preview && accountForm != null;
            accountLabel.text = "Link Account";
            SetCloudStatus(preview ? "Editor preview" : AccountStatus("Connecting to cloud…"));
            ApplyAudio();
            if (hasLocalBaseline) StartSensor();
            Refresh();
            MarkStoryReading();
            if (signIn != null)
            {
                signIn.interactable = signInForm != null;
                signIn.GetComponentInChildren<TMP_Text>().text = "Sign In";
            }
            if (signOut != null) signOut.gameObject.SetActive(!string.IsNullOrEmpty(linkedEmail));
            if (!preview && restored == null) _ = RefreshAccountState();
        }

        [Serializable]
        private sealed class DevicePreferences
        {
            public bool soundOff, musicOff, vibrationOff;
        }

#if UNITY_EDITOR
        public bool CanSimulateFromEditor => active && !switchingAccount && !cloudBusy &&
            accountForm?.gameObject.activeSelf != true && signInForm?.gameObject.activeSelf != true;

        public async void SimulateStepsFromEditor(int steps)
        {
            if (!CanSimulateFromEditor || steps <= 0 || !await EnableCloudSimulation()) return;
            Credit(steps, true);
            await SaveCloud();
        }

        public async void SimulateStreakFromEditor(int days)
        {
            if (!CanSimulateFromEditor || days <= 0 || !await EnableCloudSimulation()) return;
            for (int i = days - 1; i > 0; i--)
                progress.AddHistoricalSimulatedGoal(Now.AddDays(-i), Goal);
            Credit(Math.Max(0, Goal - progress.Today(Now).steps), true);
            Save();
            Refresh();
            await SaveCloud();
        }

        private async Task<bool> EnableCloudSimulation()
        {
            if (Application.isBatchMode && preview) return true;
            if (preview)
            {
                cloudBusy = true;
                try
                {
                    var auth = await NextStopWelcomeView.InitializeAuth();
                    var user = auth.CurrentUser ?? (await auth.SignInAnonymouslyAsync()).User;
                    if (this == null || user == null) return false;
                    if (!user.IsAnonymous)
                    {
                        SetCloudStatus("Sign in to the linked journey before adding steps.");
                        return false;
                    }
                    await JourneyCloudSave.Read(user);
                    if (this == null) return false;
                    PromotePreview(user);
                }
                catch (Exception)
                {
                    if (this != null) SetCloudStatus("Connect to Firebase before adding test steps.");
                    return false;
                }
                finally { cloudBusy = false; }
            }

            if (!cloudReady) await RefreshAccountState();
            source.text = "SIMULATED · cloud test";
            return cloudReady;
        }

#endif

        private void PromotePreview(FirebaseUser user)
        {
            uid = user.UserId;
            saveKey = "NextStop.Progress." + uid;
            preview = false;
            offline = false;
            legacyProgress = progress;
            debugOpen.gameObject.SetActive(false);
            var tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1);
            NextStopWelcomeView.RememberAccount(player, pronoun, uid, tag, handleReserved);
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
            if (!active || switchingAccount) return;
            AnimateAtmosphere();
            if (!preview && !cloudBusy && Time.unscaledTimeAsDouble >= nextCloudSave)
            {
                nextCloudSave = Time.unscaledTimeAsDouble + 10;
                if (!cloudReady && !cloudConflict) _ = RefreshAccountState();
                else if (cloudDirty) _ = SaveCloud();
            }
            if (!preview && !cloudReady && !hasLocalBaseline) return;
            if (refreshedDay != Clock.Key(Now))
            {
                if (progress.AdvanceIfReady(Now, Goal, JourneyStories.Stories.Length)) page = 0;
                Refresh();
                Save();
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            PollHealthSteps();
            if (sensor != null && sensor.IsAvailable)
            {
                if (!sensorStarted && (sensor.Api < stepConfig.Rules.pivot.androidPermissionApi ||
                    UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.ACTIVITY_RECOGNITION")))
                    sensorStarted = sensor.Start();
                if (sensorStarted && sensor.Take(out long total, out double timestamp))
                {
                    var result = processor.Process(Clock.Key(Now), total, timestamp, focused && !recapOnReading);
                    if (!healthAvailable && (result.AcceptedDelta > 0 || healthReading == null))
                        CreditWalkingSteps(result.AcceptedDelta);
                    Save();
                }
                if (!healthAvailable) source.text = sensorStarted ? "REAL STEPS" : "Allow activity permission";
            }
#endif
            CheckStoryReturn();
            if (!preview && cloudReady && !offline && handleReserved && Time.unscaledTimeAsDouble >= nextPublish)
            {
                nextPublish = Time.unscaledTimeAsDouble + 15;
                _ = PublishScores();
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            focused = focus;
            if (!active) return;
            if (focus)
            {
                recapOnReading = true;
#if UNITY_ANDROID && !UNITY_EDITOR
                healthReading?.Dispose();
                healthReading = null;
                healthAvailable = false;
                nextHealthRead = 0;
#endif
                if (!preview && !cloudReady && !cloudConflict) _ = RefreshAccountState();
                return;
            }
            Save();
            _ = SaveCloud();
        }
        private void OnApplicationPause(bool paused)
        {
            if (!active || switchingAccount) return;
            if (paused)
            {
                Save();
                _ = SaveCloud();
            }
            else
            {
                nextCloudSave = 0;
                if (!preview && cloudDirty) _ = SaveCloud();
                recapOnReading = true;
#if UNITY_ANDROID && !UNITY_EDITOR
                nextHealthRead = 0;
#endif
            }
        }

        private void OnDestroy()
        {
            sensor?.Dispose();
#if UNITY_ANDROID && !UNITY_EDITOR
            healthReading?.Dispose();
#endif
            if (active && !switchingAccount) Save();
        }

        private void Credit(int delta, bool simulated)
        {
            if (!preview && !cloudReady && !hasLocalBaseline) return;
            if (delta <= 0) return;
            int oldEpisode = progress.episode, oldPage = progress.Page(gates);
            progress.Add(delta, simulated, Now, Goal, JourneyStories.Stories.Length);
            int unlocked = progress.Page(gates);
            if (progress.episode != oldEpisode || unlocked > oldPage)
            {
                page = progress.ResumePage(gates);
                MarkStoryReading();
                Click();
                if (Application.isMobilePlatform && !progress.vibrationOff) Handheld.Vibrate();
            }
            Save();
            Refresh();
        }

        private void Refresh()
        {
            refreshedDay = Clock.Key(Now);
            int unlocked = progress.ReadablePage(gates);
            page = Math.Clamp(page, 0, unlocked);
            int episode = progress.episode;

            storyTitle.text = JourneyStories.Stories[episode][0];
            var fork = JourneyStories.Forks[episode];
            bool awaitingChoice = episode == 0
                ? progress.cornerChoiceRequired && progress.cornerChoice == JourneyProgress.CornerChoice.None
                : progress.HasEpisodeChoice && progress.EpisodeOption == 0;
            bool choosing = page == fork.Page && awaitingChoice;
            if (cornerChoices != null)
            {
                cornerChoices.SetActive(choosing);
                if (choosing)
                {
                    chooseCompany.GetComponentInChildren<TMP_Text>().text = fork.First.Label;
                    chooseWarmDrink.GetComponentInChildren<TMP_Text>().text = fork.Second.Label;
                }
            }
            bool outdoorRain = episode == 2 || episode == 3 || episode == 6 || (episode == 0 && page == 0);
            if (rainLayer != null) rainLayer.gameObject.SetActive(outdoorRain);
            if (lightLayer != null) lightLayer.gameObject.SetActive(!outdoorRain);
            var textMin = storyText.rectTransform.anchorMin;
            storyText.rectTransform.anchorMin = new Vector2(textMin.x, choosing ? .53f : .31f);
            storyText.text = choosing ? fork.Prompt :
                JourneyStories.Page(episode, page, pronoun, progress.cornerChoice, progress.EpisodeOption);
            pageLabel.text = $"{page + 1} / {gates.Length}";
            if (nextGate != null)
                nextGate.text = choosing ? "Choose what to do" : page < unlocked ? "Swipe to turn page" :
                    page == gates.Length - 1 ? "Story complete" : $"Next page at {JourneyIdentity.Compact(gates[unlocked + 1])} steps";
            if (nextGateIcon != null) nextGateIcon.SetActive(!choosing && page == unlocked && unlocked < gates.Length - 1);
            storyArt.sprite = cornerInterior != null && (episode == 0 && page > 0 || episode == 8) ? cornerInterior :
                locations[episode < locations.Length ? episode : 0];
            var cover = storyArt.GetComponent<AspectRatioFitter>();
            if (cover != null) cover.aspectRatio = storyArt.sprite.rect.width / storyArt.sprite.rect.height;
            int todaySteps = progress.Today(Now).steps;
            ring.fillAmount = Mathf.Clamp01((float)todaySteps / Goal);
            steps.text = $"{todaySteps:N0} / {Goal:N0}";
            coins.text = JourneyIdentity.Compact(progress.Coins);
            if (streak != null) streak.text = progress.CurrentStreak(Now, Goal).ToString();
            if (profileView != null)
                profileView.Refresh(displayHandle, avatar.sprite, progress, Now, Goal, !preview && !handleReserved);
            previous.interactable = page > 0;
            next.interactable = page < unlocked;
            if (preview) source.text = "SIMULATED · preview";
            else if (offline) source.text = "Offline · saved journey";
        }

        private void AnimateAtmosphere()
        {
            float time = Time.unscaledTime;
            if (rainLayer != null && rainLayer.gameObject.activeSelf)
            {
                for (int i = 0; i < rainDrops.Length; i++)
                {
                    var drop = rainDrops[i];
                    float fall = Mathf.Repeat(time * (.58f + i % 4 * .11f) + i * .137f, 1f);
                    Vector2 anchor = new Vector2(Mathf.Repeat(i * .618f - fall * .19f, 1f), 1.04f - fall * 1.08f);
                    drop.anchorMin = drop.anchorMax = anchor;
                }
            }
            if (lightLayer != null && lightLayer.gameObject.activeSelf)
            {
                lightLayer.alpha = .62f + .20f * Mathf.Sin(time * 1.3f);
                for (int i = 0; i < driftingLights.Length; i++)
                {
                    var mote = driftingLights[i];
                    float rise = Mathf.Repeat(time * (.037f + i % 3 * .012f) + i * .169f, 1f);
                    Vector2 anchor = new Vector2(Mathf.Repeat(i * .618f, 1f) + .045f * Mathf.Sin(time + i),
                        .22f + rise * .70f);
                    mote.anchorMin = mote.anchorMax = anchor;
                }
            }
        }

        private void ChooseStoryOption(int option)
        {
            if (!active || pageTurn != null || page != JourneyStories.Forks[progress.episode].Page) return;
            bool chosen = progress.episode == 0 ? progress.ChooseAtCorner((JourneyProgress.CornerChoice)option, gates) :
                progress.ChooseEpisodeOption(option, gates);
            if (!chosen) return;
            Click();
            Save();
            Refresh();
        }

        private void MarkStoryReading()
        {
            if (progress.RecordReading(page, gates)) Save();
        }

        private void TurnPage(int direction)
        {
            if (!active || pageTurn != null || profile.activeSelf || leaderboard.activeSelf ||
                settings.activeSelf || debug.activeSelf || (storyReturn != null && storyReturn.activeSelf)) return;
            int target = page + direction;
            if (target < 0 || target > progress.ReadablePage(gates)) return;
            Click();
            if (storyPanel == null)
            {
                page = target;
                Refresh();
                MarkStoryReading();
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
            int option = progress.episode == 0 ? (int)progress.cornerChoice : progress.EpisodeOption;
            bool reveal = direction > 0 && option != 0 &&
                target == JourneyStories.Forks[progress.episode].Page + 1;
            var pose = traveler != null ? traveler.rectTransform : null;
            Vector3 restingScale = pose != null ? pose.localScale : Vector3.one;
            if (reveal) duration = .42f;
            elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (reveal && pose != null)
                {
                    float strength = option == 1 ? .08f : .045f;
                    pose.localScale = restingScale * (1f + strength * Mathf.Sin(t * Mathf.PI));
                }
                storyPanel.alpha = t;
                pageRect.anchoredPosition = restingPosition + Vector2.right * direction * 46 * (1 - t);
                yield return null;
            }
            storyPanel.alpha = 1;
            pageRect.anchoredPosition = restingPosition;
            if (reveal && pose != null) pose.localScale = restingScale;
            MarkStoryReading();
            pageTurn = null;
        }

        private void Save()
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

        private void PersistRecovery(bool pending)
        {
            if (preview || string.IsNullOrEmpty(uid) || !hasLocalBaseline) return;
            var recovery = new JourneyCloudSave.Snapshot
            {
                playerName = player, pronouns = pronoun, tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1),
                reserved = handleReserved, sensorDevice = deviceKey, revision = cloudRevision, progress = progress,
                pending = pending
            };
#if UNITY_ANDROID && !UNITY_EDITOR
            recovery.unshownWalkSteps = walkingAwaySteps;
            recovery.unshownWalkCoins = walkingAwayCoins;
#endif
            JourneyCloudSave.StoreRecovery(uid, recovery);
        }

        private void CheckStoryReturn()
        {
            if (storyReturn == null || storyReturn.activeSelf || (walkRecap != null && walkRecap.activeSelf) ||
                settings.activeSelf || leaderboard.activeSelf || profile.activeSelf || debug.activeSelf) return;
            if (progress.HasFinishedJourney(Goal, JourneyStories.Stories.Length) && storyReturnTitle != null && storyReturnAction != null)
            {
                string completionKey = saveKey + ".JourneyComplete";
                if (!PlayerPrefs.HasKey(completionKey))
                {
                    storyReturnTitle.text = "You reached the final stop.";
                    storyReturnDetails.text = "Your story is complete. Keep walking to earn coins and XP, build your streak, and climb the leaderboard.";
                    storyReturnAction.text = "Keep walking";
                    PlayerPrefs.SetInt(completionKey, 1);
                    PlayerPrefs.Save();
                    storyReturn.SetActive(true);
                }
                return;
            }
            string today = Clock.Key(Now);
            if (lastStoryReturnCheck == today) return;
            lastStoryReturnCheck = today;
            string missedStreak = progress.StoryReturnMilestone(Now, Goal);
            if (missedStreak == null) return;
            string key = saveKey + ".StoryReturn";
            if (PlayerPrefs.GetString(key, "") == missedStreak) return;
            var title = JourneyStories.Stories[progress.episode][0];
            string remaining = JourneyIdentity.Compact(Goal - progress.episodeSteps);
            if (storyReturnTitle != null) storyReturnTitle.text = "Your train’s still here.";
            if (storyReturnAction != null) storyReturnAction.text = "Continue reading";
            storyReturnDetails.text = $"You’re {remaining} steps from finishing <i>{title}</i>.";
            PlayerPrefs.SetString(key, missedStreak);
            PlayerPrefs.Save();
            storyReturn.SetActive(true);
        }

        private void ShowWalkRecap(int stepsAdded, long coinsAdded)
        {
            if (stepsAdded <= 0 || walkRecap == null) return;
            int remaining = Math.Max(0, Goal - progress.Today(Now).steps);
            recapDetails.text = $"+{JourneyIdentity.Compact(stepsAdded)} steps\n+{JourneyIdentity.Compact(coinsAdded)} coins\n" +
                (remaining == 0 ? "Daily goal complete!" : $"{JourneyIdentity.Compact(remaining)} steps to your daily goal");
            walkRecap.SetActive(true);
        }

        private void OpenHealthSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("com.saurav.stepverse.JourneyHealthPermissionsActivity");
            bridge.CallStatic("open", activity);
#else
            SetCloudStatus(AccountStatus("Health Connect step import is available on Android 14 or later."));
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PollHealthSteps()
        {
            if (!focused || sensor == null || sensor.Api < 34) return;
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(HealthStepPermission))
            {
                healthAvailable = false;
                return;
            }
            try
            {
                if (healthReading != null)
                {
                    long total = healthReading.Call<long>("result");
                    if (total == -1 && Time.unscaledTimeAsDouble < nextHealthRead) return;
                    healthReading.Dispose();
                    healthReading = null;
                    healthAvailable = total >= 0 && healthDay == Clock.Key(Now);
                    if (healthAvailable)
                    {
                        source.text = "REAL STEPS · Health Connect";
                        CreditWalkingSteps(0, (int)Math.Min(int.MaxValue, total));
                    }
                }
                if (Time.unscaledTimeAsDouble < nextHealthRead) return;
                nextHealthRead = Time.unscaledTimeAsDouble + 30;
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                healthReading = new AndroidJavaObject("com.saurav.stepverse.JourneyHealthSteps", activity);
                healthDay = Clock.Key(Now);
                healthReading.Call("read", new DateTimeOffset(Now.Date).ToUnixTimeMilliseconds(),
                    new DateTimeOffset(Now).ToUnixTimeMilliseconds());
            }
            catch (AndroidJavaException)
            {
                healthReading?.Dispose();
                healthReading = null;
                healthAvailable = false;
            }
        }

        private void CreditWalkingSteps(int delta, int? healthTotal = null)
        {
            int before = progress.Today(Now).steps;
            long coinsBefore = progress.Coins;
            if (delta > 0 || healthTotal.HasValue)
            {
                int oldPage = progress.Page(gates);
                int oldEpisode = progress.episode;
                progress.CreditWalking(Now, deviceKey, delta, healthTotal, Goal, JourneyStories.Stories.Length);
                int unlocked = progress.Page(gates);
                if (progress.episode != oldEpisode || unlocked > oldPage)
                {
                    page = progress.ResumePage(gates);
                    MarkStoryReading();
                    Click();
                    if (!progress.vibrationOff) Handheld.Vibrate();
                }
                Save();
                Refresh();
            }
            if (focused && !recapOnReading) return;
            walkingAwaySteps += progress.Today(Now).steps - before;
            walkingAwayCoins += progress.Coins - coinsBefore;
            if (!focused)
            {
                PersistRecovery(cloudDirty);
                return;
            }
            recapOnReading = false;
            ShowWalkRecap(walkingAwaySteps, walkingAwayCoins);
            walkingAwaySteps = 0;
            walkingAwayCoins = 0;
            PersistRecovery(cloudDirty);
        }
#endif

        private void Click() { if (effects != null && !progress.soundOff) effects.Play(); }
        private void ApplyAudio() { if (soundtrack != null) { if (progress.musicOff) soundtrack.Stop(); else if (!soundtrack.isPlaying) soundtrack.Play(); } }

        private DateTime PeriodStart(int choice) => choice == 0 ? Now.Date :
            choice == 1 ? WeekKey.Start(Now) : new DateTime(Now.Year, Now.Month, 1);
        private string PeriodPath(int choice) => "nextStopLeaderboard/" + (choice == 0 ? "daily" : choice == 1 ? "weekly" : "monthly") + "/" + Clock.Key(PeriodStart(choice));
        private bool publishingScores;

        private async Task PublishScores()
        {
            if (publishingScores) return;
            publishingScores = true;
            string account = uid;
            try
            {
                var auth = await NextStopWelcomeView.GetAuth();
                var user = auth.CurrentUser;
                if (user == null || user.UserId != account || this == null || switchingAccount) return;
                string token = await user.TokenAsync(false);
                for (int i = 0; i < 3; i++)
                {
                    if (this == null || switchingAccount || uid != account) return;
                    int score = progress.Total(PeriodStart(i), Now, true);
                    await JourneyCloudSave.PublishRanking(token, PeriodPath(i), account,
                        new JourneyCloudSave.Score { name = displayHandle, steps = score, pronoun = pronoun });
                }
            }
            catch (Exception error) { Debug.LogWarning($"Journey leaderboard sync: {error.GetBaseException().GetType().Name}"); }
            finally { publishingScores = false; }
        }

        private bool IsCurrentBoardRequest(int request, string account) =>
            this != null && request == boardRequest && leaderboard.activeInHierarchy &&
            !switchingAccount && uid == account;

        private async void SelectPeriod(int choice)
        {
            int request = ++boardRequest;
            string account = uid;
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
            bool online = !preview && !offline && cloudReady && handleReserved;
            if (online) rankings.Show(Array.Empty<LeagueEntry>(), 0, "Loading…");
            string message = online ? "" : preview ? "Local preview" : "Offline";
            if (online)
            {
                try
                {
                    var authTask = NextStopWelcomeView.GetAuth();
                    if (await Task.WhenAny(authTask, Task.Delay(TimeSpan.FromSeconds(10))) != authTask)
                        throw new TimeoutException("Leaderboard authentication timed out.");
                    var auth = await authTask;
                    if (!IsCurrentBoardRequest(request, account)) return;
                    var user = auth.CurrentUser;
                    if (user == null || user.UserId != account) throw new InvalidOperationException("Ranking session unavailable.");
                    var loaded = await JourneyCloudSave.ReadRankings(user, path, () => IsCurrentBoardRequest(request, account));
                    if (loaded == null) return;
                    entries.AddRange(loaded);
                }
                catch (Exception)
                {
                    entries.Clear();
                    online = false;
                    message = "Offline · rankings unavailable";
                }
            }

            if (!IsCurrentBoardRequest(request, account)) return;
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
            if (cloudBusy || switchingAccount || preview || cloudConflict) return;
            cloudBusy = true;
            try
            {
                var auth = await JourneyCloudSave.WithDeadline(NextStopWelcomeView.GetAuth());
                var user = auth.CurrentUser;
                if (this == null) return;
                if (user == null || user.UserId != uid)
                {
                    SetCloudStatus(AccountStatus("Sign in to reconnect to cloud"));
                    return;
                }
                offline = false;
                if (user.IsAnonymous)
                {
                    link.gameObject.SetActive(true);
                    link.interactable = cloudReady && accountForm != null;
                }
                else ShowLinked(user.Email);
                if (cloudReady)
                {
                    SetCloudStatus(AccountStatus(cloudDirty ? "Cloud save pending" : "Saved to cloud"));
                    return;
                }

                var remote = await JourneyCloudSave.Read(user);
                if (this == null) return;
                bool pendingUpload = cloudDirty && hasLocalBaseline;
                if (remote == null && !string.IsNullOrEmpty(cloudRevision))
                    throw new InvalidOperationException("A known cloud save disappeared.");
                if (remote != null && pendingUpload)
                {
                    progress.ReconcileWalkingHistory(remote.progress, Now, Goal, JourneyStories.Stories.Length);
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
                RestoreProgress(initial);
                cloudDirty = remote == null || migrateLegacy || cloudDirty || pendingUpload;
                PersistRecovery(cloudDirty);
                nextCloudSave = Time.unscaledTimeAsDouble + (cloudDirty ? 0 : 10);
                if (remote != null && !migrateLegacy) RemoveMigratedProgress();
                if (user.IsAnonymous)
                {
                    link.gameObject.SetActive(true);
                    link.interactable = accountForm != null;
                }
                else ShowLinked(user.Email);
                SetCloudStatus(AccountStatus(cloudDirty ? "Saving…" : "Saved to cloud"));
            }
            catch (Exception) { if (this != null) SetCloudStatus(AccountStatus("Cloud unavailable · retry")); }
            finally
            {
                cloudBusy = false;
                UpdateRetryVisibility();
            }
        }

        private string AccountStatus(string status) =>
            string.IsNullOrEmpty(linkedEmail) ? status : linkedEmail + " · " + status;

        private void ShowLinked(string email)
        {
            linkedEmail = email ?? "";
            if (signOut != null) signOut.gameObject.SetActive(true);
            if (signIn != null) signIn.GetComponentInChildren<TMP_Text>().text = "Switch Account";
            link.interactable = false;
            link.gameObject.SetActive(false);
            PlayerPrefs.SetString("NextStop.LinkedEmail." + uid, linkedEmail);
            PlayerPrefs.Save();
        }

        private void RemoveMigratedProgress()
        {
            if (!PlayerPrefs.HasKey(saveKey)) return;
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }

        private async Task SaveCloud()
        {
            if (cloudBusy || !cloudReady || !cloudDirty || switchingAccount) return;
            cloudBusy = true;
            cloudDirty = false;
            nextCloudSave = Time.unscaledTimeAsDouble + 10;
            try
            {
                var auth = await JourneyCloudSave.WithDeadline(NextStopWelcomeView.GetAuth());
                var user = auth.CurrentUser;
                if (this == null) return;
                if (user == null || user.UserId != uid)
                    throw new InvalidOperationException("Cloud session unavailable.");
                var snapshot = new JourneyCloudSave.Snapshot
                {
                    playerName = player, pronouns = pronoun, tag = displayHandle.Substring(displayHandle.LastIndexOf('#') + 1),
                    reserved = handleReserved, sensorDevice = deviceKey, progress = progress
                };
                string revision = await JourneyCloudSave.Write(user, snapshot, cloudRevision);
                if (this == null) return;
                if (revision == null)
                {
                    cloudReady = false;
                    cloudConflict = false;
                    cloudDirty = true;
                    nextCloudSave = Time.unscaledTimeAsDouble + 3;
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
                if (this != null) SetCloudStatus(AccountStatus("Cloud save pending"));
            }
            finally
            {
                cloudBusy = false;
                UpdateRetryVisibility();
            }
        }

        private void RestoreProgress(JourneyCloudSave.Snapshot snapshot)
        {
            sensor?.Dispose();
            sensor = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            sensorStarted = false;
            healthReading?.Dispose();
            healthReading = null;
            healthAvailable = false;
            nextHealthRead = 0;
#endif
            active = false;
            dayOffset = 0;
            Open(snapshot.playerName, snapshot.pronouns, uid, false, false, snapshot.tag, snapshot.reserved, snapshot);
        }

        public void ShowRestore(AccountFormView form)
        {
            if (form == null) return;
            form.Open(async (email, password) =>
            {
                if (cloudBusy) throw new InvalidOperationException("Cloud save in progress.");
                switchingAccount = true;
                try
                {
                    var snapshot = await JourneyCloudSave.CheckCredentials(email, password);
                    if (snapshot == null) return false;
                    var auth = await NextStopWelcomeView.InitializeAuth();
                    var user = (await auth.SignInWithEmailAndPasswordAsync(email, password)).User;
                    uid = user.UserId;
                    saveKey = "NextStop.Progress." + uid;
                    NextStopWelcomeView.RememberAccount(snapshot.playerName, snapshot.pronouns, uid, snapshot.tag, snapshot.reserved);
                    cloudRevision = snapshot.revision;
                    cloudConflict = false;
                    cloudReady = true;
                    RestoreProgress(snapshot);
                    cloudDirty = false;
                    PersistRecovery(false);
                    ShowLinked(user.Email);
                    SetCloudStatus(AccountStatus("Saved to cloud"));
                    return true;
                }
                finally { switchingAccount = false; }
            }, "Cloud progress restored.", "Could not sign in. Check your details and connection.",
                "No cloud save for this account.", initial: "Restore replaces the journey open on this device.",
                resetPassword: ResetPassword, confirmRestore: progress != null && progress.lifetimeSteps > 0);
        }

        private void SetCloudStatus(string message)
        {
            if (cloudStatus != null) cloudStatus.text = message;
            UpdateRetryVisibility();
        }

        private void UpdateRetryVisibility()
        {
            if (this != null && retryCloudSave != null)
                retryCloudSave.gameObject.SetActive(!preview && !cloudBusy && (!cloudReady || cloudDirty));
        }

        private void RetryCloudSave()
        {
            if (cloudReady) _ = SaveCloud();
            else
            {
                cloudConflict = false;
                _ = RefreshAccountState();
            }
        }

        private static async Task ResetPassword(string email)
        {
            var auth = await NextStopWelcomeView.InitializeAuth();
            await auth.SendPasswordResetEmailAsync(email);
        }

        private async void SignOut()
        {
            if (switchingAccount || cloudBusy || string.IsNullOrEmpty(linkedEmail)) return;
            try
            {
                Save();
                if (cloudDirty) await SaveCloud();
                if (this == null) return;
                if (cloudDirty)
                {
                    signOutPanel.SetActive(false);
                    SetCloudStatus(AccountStatus("Reconnect and save before signing out."));
                    return;
                }
                switchingAccount = true;
                var auth = await JourneyCloudSave.WithDeadline(NextStopWelcomeView.GetAuth());
                if (this == null || auth.CurrentUser?.UserId != uid)
                    throw new InvalidOperationException("Account session changed.");
                auth.SignOut();
                NextStopWelcomeView.ForgetCurrentTicket();
                active = false;
                await UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            }
            catch
            {
                if (this == null) return;
                switchingAccount = false;
                signOutPanel.SetActive(false);
                SetCloudStatus(AccountStatus("Sign out could not complete."));
            }
        }

        private void OpenAccount()
        {
            accountForm.Open(async (email, password) =>
            {
                var auth = await NextStopWelcomeView.InitializeAuth();
                var user = auth.CurrentUser;
                if (preview && user == null) user = (await auth.SignInAnonymouslyAsync()).User;
                if (user == null || (!preview && (!cloudReady || user.UserId != uid)) || !user.IsAnonymous)
                    throw new InvalidOperationException("Guest sign-in required.");
                using var credential = EmailAuthProvider.GetCredential(email, password);
                await user.LinkWithCredentialAsync(credential);
                try { await user.TokenAsync(true); }
                catch (Exception) { Debug.LogWarning("Cloud authorization refresh will retry."); }
                if (preview) PromotePreview(user);
                ShowLinked(email);
                if (!cloudReady) await RefreshAccountState();
                cloudDirty = true;
                PersistRecovery(true);
                await SaveCloud();
                return true;
            }, "Account linked. See Settings for cloud save status.", "Could not link. Check your details and connection.",
                "Account linked. Cloud save pending.");
        }
    }
}
