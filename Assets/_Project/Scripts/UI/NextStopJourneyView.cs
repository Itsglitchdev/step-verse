using StepVerse.Gameplay.Story;
using StepVerse.Gameplay.Walking;
using StepVerse.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Binds the authored journey screen to its story, walking and account services.</summary>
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
        private JourneyAccountSession _account;
        [SerializeField] private GameConfig stepConfig;
        [SerializeField] private int[] gates = { 0, 1000, 1500, 2500, 3500, 4500, 5500, 6500, 7500, 8500, 9500, 10000 };
        private JourneyProgress progress => _account.Progress;
        private string displayHandle => _account.DisplayHandle;
        private string uid => _account.UserId;
        private string saveKey => _account.SaveKey;
        private bool handleReserved => _account.IsReserved;
        private int pronoun, boardRequest;
        private readonly Clock _clock = new();
        private JourneyWalkingCoordinator _walking;
        private JourneyStoryController _story;
        private JourneyStoryPresenter _storyPresenter;
        private bool active;
        private bool preview => _account.IsPreview;
        private bool offline => _account.IsOffline;
        private bool cloudReady => _account.IsReady;
        private bool switchingAccount => _account.IsSwitching;
        private BotModel bots;
        private double nextPublish;
        private DateTime Now => _clock.Now;
        private int Goal => gates[gates.Length - 1];

        private void Awake()
        {
            _walking = new JourneyWalkingCoordinator(_clock);
            _account = new JourneyAccountSession(Goal, () => Now, () => Time.unscaledTimeAsDouble,
                ReadWalkRecap, NextStopWelcomeView.RememberAccount, NextStopWelcomeView.ForgetCurrentTicket);
            _account.Restored += RestoreProgress;
            _account.StateChanged += RenderAccountState;
            _account.StatusChanged += SetCloudStatus;
            _walking.StepsCredited += OnStepsCredited;
            _walking.StatusChanged += status => source.text = status;
#if UNITY_ANDROID && !UNITY_EDITOR
            _walking.SensorBaselineChanged += Save;
            _walking.RecapChanged += _account.PersistRecap;
            _walking.WalkRecapReady += ShowWalkRecap;
#endif
            bots = new BotModel(stepConfig.Rules.pivot, stepConfig.ItemCatalog?.items ?? Array.Empty<ItemDefinition>());
            avatarButton.onClick.AddListener(() => { Refresh(); profile.SetActive(true); Click(); });
            leaderboardButton.onClick.AddListener(() => { leaderboard.SetActive(true); SelectPeriod(0); Click(); });
            settingsButton.onClick.AddListener(() => { settings.SetActive(true); Click(); if (!preview) _ = _account.RefreshAccountState(); });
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
            debugAdd.onClick.AddListener(() => SimulateSteps(500));
#endif
            debugDay.onClick.AddListener(() => { _clock.AdvanceDay(); _walking.RollDay(); Refresh(); Save(); });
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
            pronoun = choice;
            lastStoryReturnCheck = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            var pending = _account.Open(name, choice, userId, local, disconnected, tag, reserved, restored);
            if (restored == null) _walking.RestoreRecap(pending?.unshownWalkSteps ?? 0, pending?.unshownWalkCoins ?? 0);
#else
            _account.Open(name, choice, userId, local, disconnected, tag, reserved, restored);
#endif
            _story = new JourneyStoryController(progress, gates);
            _storyPresenter = new JourneyStoryPresenter(_story);
            if (_story.Resume(Now)) _account.MarkAdvanced();
            _walking.Attach(_story, _account.DeviceId);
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
            accountLabel.text = "Link Account";
            ApplyAudio();
            if (_account.HasBaseline) _walking.StartSensors(stepConfig, preview);
            Refresh();
            MarkStoryReading();
            RenderAccountState();
            if (!preview && restored == null) _ = _account.RefreshAccountState();
        }

#if UNITY_EDITOR
        public bool CanSimulateFromEditor => active && !switchingAccount && !_account.IsBusy &&
            accountForm?.gameObject.activeSelf != true && signInForm?.gameObject.activeSelf != true;

        public async void SimulateStepsFromEditor(int steps)
        {
            if (!CanSimulateFromEditor || steps <= 0 || !await EnableCloudSimulation()) return;
            SimulateSteps(steps);
            await _account.SaveCloud();
        }

        public async void SimulateStreakFromEditor(int days)
        {
            if (!CanSimulateFromEditor || days <= 0 || !await EnableCloudSimulation()) return;
            _walking.SimulateStreak(days);
            Save();
            Refresh();
            await _account.SaveCloud();
        }

        private async Task<bool> EnableCloudSimulation()
        {
            bool enabled = await _account.EnableCloudSimulation(Application.isBatchMode);
            if (this == null) return false;
            if (!preview) source.text = "SIMULATED · cloud test";
            return enabled;
        }
#endif

        private void Update()
        {
            if (!active || switchingAccount) return;
            AnimateAtmosphere();
            _account.Tick();
            if (!_account.CanCredit) return;
            if (_walking.RollDay())
            {
                Refresh();
                Save();
            }
            _walking.PollSensors();
            CheckStoryReturn();
            if (!preview && cloudReady && !offline && handleReserved && Time.unscaledTimeAsDouble >= nextPublish)
            {
                nextPublish = Time.unscaledTimeAsDouble + 15;
                _ = PublishScores();
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            _walking?.SetFocused(focus);
            if (!active) return;
            if (focus)
            {
                _account.RegainFocus();
                return;
            }
            Save();
            _ = _account.SaveCloud();
        }
        private void OnApplicationPause(bool paused)
        {
            if (!active || switchingAccount) return;
            if (paused)
            {
                Save();
                _ = _account.SaveCloud();
            }
            else
            {
                _account.Resume();
                _walking.ResumeSensors();
            }
        }

        private void OnDestroy()
        {
            _walking?.Dispose();
            if (active && !switchingAccount) Save();
            _account?.Dispose();
        }

        private void SimulateSteps(int delta)
        {
            if (!_account.CanCredit) return;
            _walking.SimulateSteps(delta);
        }

        private void OnStepsCredited(bool unlocked)
        {
            if (unlocked)
            {
                MarkStoryReading();
                Click();
                if (Application.isMobilePlatform && !progress.vibrationOff) Handheld.Vibrate();
            }
            Save();
            Refresh();
        }

        private void Refresh()
        {
            var story = _storyPresenter.Present(pronoun);
            storyTitle.text = _storyPresenter.Title;
            if (cornerChoices != null)
            {
                cornerChoices.SetActive(story.Choosing);
                if (story.Choosing)
                {
                    chooseCompany.GetComponentInChildren<TMP_Text>().text = story.FirstChoice;
                    chooseWarmDrink.GetComponentInChildren<TMP_Text>().text = story.SecondChoice;
                }
            }
            if (rainLayer != null) rainLayer.gameObject.SetActive(story.Rain);
            if (lightLayer != null) lightLayer.gameObject.SetActive(!story.Rain);
            var textMin = storyText.rectTransform.anchorMin;
            storyText.rectTransform.anchorMin = new Vector2(textMin.x, story.Choosing ? .53f : .31f);
            storyText.text = story.Text;
            pageLabel.text = story.PageLabel;
            if (nextGate != null) nextGate.text = story.Gate;
            if (nextGateIcon != null) nextGateIcon.SetActive(story.ShowLock);
            int episode = _story.Episode;
            storyArt.sprite = cornerInterior != null && story.Interior ? cornerInterior :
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
            previous.interactable = story.Previous;
            next.interactable = story.Next;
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
            if (!active || pageTurn != null || !_story.Choose(option)) return;
            Click();
            Save();
            Refresh();
        }

        private void MarkStoryReading()
        {
            if (_story.RecordReading()) Save();
        }

        private void TurnPage(int direction)
        {
            if (!active || pageTurn != null || profile.activeSelf || leaderboard.activeSelf ||
                settings.activeSelf || debug.activeSelf || (storyReturn != null && storyReturn.activeSelf)) return;
            if (!_story.TryGetTurnTarget(direction, out int target)) return;
            Click();
            if (storyPanel == null)
            {
                _story.ShowPage(target);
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
            _story.ShowPage(target);
            Refresh();
            int option = _story.SelectedOption;
            bool reveal = _story.IsOutcomeReveal(target, direction);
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

        private void Save() => _account.Save();

        private (int Steps, long Coins) ReadWalkRecap()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return (_walking.UnshownSteps, _walking.UnshownCoins);
#else
            return (0, 0);
#endif
        }

        private void CheckStoryReturn()
        {
            if (storyReturn == null || storyReturn.activeSelf || (walkRecap != null && walkRecap.activeSelf) ||
                settings.activeSelf || leaderboard.activeSelf || profile.activeSelf || debug.activeSelf) return;
            if (_story.IsJourneyComplete && storyReturnTitle != null && storyReturnAction != null)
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
            var title = _storyPresenter.Title;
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
            if (!JourneyWalkingCoordinator.TryOpenHealthSettings())
                SetCloudStatus(_account.AccountStatus("Health Connect step import is available on Android 14 or later."));
        }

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
                var auth = await JourneyAuthentication.GetAuth();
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
                    var authTask = JourneyAuthentication.GetAuth();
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

        private void RestoreProgress(JourneyCloudSave.Snapshot snapshot)
        {
            _walking.StopSensors();
            active = false;
            _clock.AdvanceDays(-_clock.DayOffset);
            Open(snapshot.playerName, snapshot.pronouns, uid, false, false, snapshot.tag, snapshot.reserved, snapshot);
        }

        public void ShowRestore(AccountFormView form)
        {
            if (form == null) return;
            form.Open(_account.Restore, "Cloud progress restored.", "Could not sign in. Check your details and connection.",
                "No cloud save for this account.", initial: "Restore replaces the journey open on this device.",
                resetPassword: JourneyAccountSession.ResetPassword, confirmRestore: progress != null && progress.lifetimeSteps > 0);
        }

        private void SetCloudStatus(string message)
        {
            if (cloudStatus != null) cloudStatus.text = message;
        }

        private void RenderAccountState()
        {
            bool linked = _account.IsLinked;
            link.gameObject.SetActive(!linked);
            link.interactable = !linked && (preview || cloudReady) && accountForm != null;
            if (signIn != null)
            {
                signIn.interactable = signInForm != null;
                signIn.GetComponentInChildren<TMP_Text>().text = linked ? "Switch Account" : "Sign In";
            }
            if (signOut != null) signOut.gameObject.SetActive(linked);
            if (retryCloudSave != null) retryCloudSave.gameObject.SetActive(_account.CanRetry);
            debugOpen.gameObject.SetActive(preview);
        }

        private void RetryCloudSave() => _account.Retry();

        private async void SignOut()
        {
            if (_account.IsSwitching || _account.IsBusy || !_account.IsLinked) return;
            bool signedOut = await _account.SignOut();
            if (this == null) return;
            signOutPanel.SetActive(false);
            if (!signedOut) return;
            active = false;
            await UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        private void OpenAccount()
        {
            accountForm.Open(_account.Link, "Account linked. See Settings for cloud save status.",
                "Could not link. Check your details and connection.", "Account linked. Cloud save pending.");
        }
    }
}
