using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StepVerse.Tests
{
    public sealed class JourneyChecks
    {
        private const string PreviewTicketKey = "TheNextStop.Welcome.Preview";
        private string previousTicket;
        private bool hadTicket;

        [SetUp]
        public void PreservePreviewTicket()
        {
            hadTicket = PlayerPrefs.HasKey(PreviewTicketKey);
            previousTicket = PlayerPrefs.GetString(PreviewTicketKey);
            PlayerPrefs.DeleteKey(PreviewTicketKey);
        }

        [TearDown]
        public void RestorePreviewTicket()
        {
            if (hadTicket) PlayerPrefs.SetString(PreviewTicketKey, previousTicket);
            else PlayerPrefs.DeleteKey(PreviewTicketKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void StoryCarriesAcrossDaysAndXpDoubles()
        {
            var p = new JourneyProgress();
            var date = new DateTime(2026, 12, 22);
            p.Add(600, false, date, 10000, 10);
            Assert.That(p.Level, Is.EqualTo(2));
            Assert.That(p.Xp, Is.EqualTo(150));
            Assert.That(p.LevelProgress, Is.EqualTo(.5f).Within(.001f));
            p.Add(400, false, date.AddDays(1), 10000, 10);
            Assert.That(p.episodeSteps, Is.EqualTo(1000));
            p.Add(9000, false, date.AddDays(1), 10000, 10);
            Assert.That(p.episode, Is.Zero);
            Assert.That(p.AdvanceIfReady(date.AddDays(1), 10000, 10), Is.False);
            Assert.That(p.AdvanceIfReady(date.AddDays(2), 10000, 10), Is.True);
            Assert.That(p.episodeSteps, Is.Zero);
            Assert.That(p.episode, Is.EqualTo(1));
            p.Add(10000, false, date.AddDays(2), 10000, 10);
            Assert.That(p.CurrentStreak(date.AddDays(3), 10000), Is.EqualTo(1));
            Assert.That(p.CurrentStreak(date.AddDays(4), 10000), Is.Zero);
            Assert.That(p.LongestStreak(10000), Is.EqualTo(1));
            var imported = new JourneyProgress();
            imported.Add(1200, false, date, 10000, 10);
            imported.Add(500, true, date, 10000, 10);
            Assert.That(imported.MissingRealStepsForTotal(date, 1600), Is.EqualTo(400));
            imported.Add(400, false, date, 10000, 10);
            Assert.That(imported.MissingRealStepsForTotal(date, 1600), Is.Zero);
            Assert.That(imported.MissingRealStepsForTotal(date, 1300), Is.Zero);
            Assert.That(imported.MissingRealStepsForTotal(date, 50000), Is.EqualTo(18400));
            var legacy = new JourneyProgress();
            legacy.Add(2000, false, date, 10000, 10);
            legacy.Add(500, true, date, 10000, 10);
            Assert.That(legacy.ContainsProgressFrom(imported), Is.True);
            Assert.That(imported.ContainsProgressFrom(legacy), Is.False);
            var unrelatedDay = new JourneyProgress();
            unrelatedDay.Add(3500, false, date.AddDays(1), 10000, 10);
            Assert.That(unrelatedDay.ContainsProgressFrom(imported), Is.False);
        }

        [Test]
        public void CompactNumbersAndHandleCandidates()
        {
            Assert.That(JourneyIdentity.Compact(12000), Is.EqualTo("12k"));
            Assert.That(JourneyIdentity.Compact(12500), Is.EqualTo("12.5k"));
            Assert.That(JourneyIdentity.Compact(12000000), Is.EqualTo("12m"));
            Assert.That(JourneyIdentity.Compact(12000000000), Is.EqualTo("12b"));
            string tag = JourneyIdentity.Candidate("Test5", "uid-1");
            Assert.That(tag, Does.Match("^[A-Z0-9]{3}$"));
            Assert.That(JourneyIdentity.Candidate("test5", "uid-1"), Is.EqualTo(tag));
            Assert.That(JourneyIdentity.Candidate("Test5", "uid-1", 1), Is.Not.EqualTo(tag));
        }

        private static int accountSubmissions;

        private static System.Threading.Tasks.Task<bool> RecordAccountLink(string email, string password)
        {
            accountSubmissions++;
            return System.Threading.Tasks.Task.FromResult(true);
        }

        [Test]
        public void LeaderboardRestResponseParsesEmptyAndRankedRows()
        {
            var backend = typeof(NextStopJourneyView).Assembly.GetType("StepVerse.JourneyCloudSave", true);
            var parse = backend.GetMethod("ParseRankings", System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.NonPublic);
            var empty = (System.Collections.Generic.List<LeagueEntry>)parse.Invoke(null,
                new object[] { System.Text.Encoding.UTF8.GetBytes("null") });
            Assert.That(empty, Is.Empty);
            const string json = "{\"uid1\":{\"name\":\"Player#ABC\",\"steps\":1200,\"pronoun\":1},\"uid2\":{\"name\":\"Other#XYZ\",\"steps\":400,\"pronoun\":0}}";
            var entries = (System.Collections.Generic.List<LeagueEntry>)parse.Invoke(null,
                new object[] { System.Text.Encoding.UTF8.GetBytes(json) });
            Assert.That(entries.Count, Is.EqualTo(2));
            Assert.That(LeagueEngine.Rank(entries)[0].id, Is.EqualTo("uid1"));
        }

        [Test]
        public void OfflineHistorySurvivesRetriesAndPreservesBothDays()
        {
            var now = new DateTime(2026, 12, 23);
            var local = new JourneyProgress();
            var remote = new JourneyProgress();
            local.Add(1100, false, now, 10000, 10);
            local.Add(500, true, now, 10000, 10);
            remote.Add(10000, false, now.AddDays(-1), 10000, 10);
            remote.Add(900, false, now, 10000, 10);
            for (int i = 0; i < 2; i++) local.ReconcileWalkingHistory(remote, now, 10000, 10);
            Assert.That(local.Today(now).steps, Is.EqualTo(1600));
            Assert.That(local.lifetimeSteps, Is.EqualTo(11600));
            Assert.That(local.Total(now.AddDays(-1), now, true), Is.EqualTo(11100));
        }

        [Test]
        public void PendingCloudSaveIsDurableAndScopedToItsOwner()
        {
            string id = Guid.NewGuid().ToString("N");
            try
            {
                var backend = typeof(NextStopJourneyView).Assembly.GetType("StepVerse.JourneyCloudSave", true);
                var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
                var read = backend.GetMethod("LoadRecovery", flags);
                var write = backend.GetMethod("StoreRecovery", flags);
                var snapshot = backend.GetNestedType("Snapshot", System.Reflection.BindingFlags.NonPublic);
                var save = Activator.CreateInstance(snapshot);
                var progress = new JourneyProgress();
                progress.Add(1250, false, DateTime.Today, 10000, 10);
                snapshot.GetField("progress").SetValue(save, progress);
                snapshot.GetField("pending").SetValue(save, true);
                snapshot.GetField("unshownWalkSteps").SetValue(save, 250);
                snapshot.GetField("unshownWalkCoins").SetValue(save, 2L);
                write.Invoke(null, new[] { id, save });
                Assert.That(read.Invoke(null, new object[] { id + "-other" }), Is.Null);
                var loaded = read.Invoke(null, new object[] { id });
                Assert.That(snapshot.GetField("pending").GetValue(loaded), Is.True);
                Assert.That(snapshot.GetField("unshownWalkSteps").GetValue(loaded), Is.EqualTo(250));
                Assert.That(snapshot.GetField("unshownWalkCoins").GetValue(loaded), Is.EqualTo(2L));
                Assert.That(((JourneyProgress)snapshot.GetField("progress").GetValue(loaded)).lifetimeSteps, Is.EqualTo(1250));
            }
            finally { PlayerPrefs.DeleteKey("NextStop.Pending." + id); PlayerPrefs.Save(); }
        }

        [Test]
        public void MissedDailyGoalKeepsTheStoryAndResetsOnlyTheStreak()
        {
            var day = new DateTime(2026, 12, 23);
            var progress = new JourneyProgress();
            progress.Add(10000, false, day.AddDays(-2), 10000, 10);
            progress.Add(6000, false, day.AddDays(-1), 10000, 10);
            Assert.That(progress.StoryReturnMilestone(day.AddDays(-1), 10000), Is.Null);
            Assert.That(progress.CurrentStreak(day, 10000), Is.Zero);
            Assert.That(progress.LongestStreak(10000), Is.EqualTo(1));
            Assert.That(progress.Today(day).steps, Is.Zero);
            Assert.That(progress.episodeSteps, Is.EqualTo(6000));
            Assert.That(progress.StoryReturnMilestone(day, 10000), Is.EqualTo(Clock.Key(day.AddDays(-2))));
        }

        [Test]
        public void CloudAuthenticationDeadlineReleasesASlowAttempt()
        {
            var backend = typeof(NextStopJourneyView).Assembly.GetType("StepVerse.JourneyCloudSave", true);
            var method = backend.GetMethod("WithDeadline", System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.NonPublic).MakeGenericMethod(typeof(int));
            var waiting = new System.Threading.Tasks.TaskCompletionSource<int>();
            var timed = (System.Threading.Tasks.Task<int>)method.Invoke(null, new object[] { waiting.Task, 5 });
            Assert.Throws<TimeoutException>(() => timed.GetAwaiter().GetResult());
            waiting.SetResult(42);
            var retry = (System.Threading.Tasks.Task<int>)method.Invoke(null, new object[] { waiting.Task, 1000 });
            Assert.That(retry.GetAwaiter().GetResult(), Is.EqualTo(42));
        }

        [Test]
        public void SeparateDeviceWalksMergeAndSharedHealthTotalsDoNotDuplicate()
        {
            var day = new DateTime(2026, 12, 24);
            var one = new JourneyProgress();
            var two = new JourneyProgress();
            one.CreditWalking(day, "phone-a", 3000, null, 10000, 10);
            two.CreditWalking(day, "phone-b", 2000, null, 10000, 10);
            one.ReconcileWalkingHistory(two, day, 10000, 10);
            one.ReconcileWalkingHistory(two, day, 10000, 10);
            Assert.That(one.Today(day).steps, Is.EqualTo(5000));
            Assert.That(one.episodeSteps, Is.EqualTo(5000));
            one.CreditWalking(day, "phone-a", 0, 5200, 10000, 10);
            two.CreditWalking(day, "phone-b", 0, 5200, 10000, 10);
            one.ReconcileWalkingHistory(two, day, 10000, 10);
            Assert.That(one.Today(day).steps, Is.EqualTo(5200));
            Assert.That(one.lifetimeSteps, Is.EqualTo(5200));
        }

        [Test]
        public void MidnightAdvancesOnceAndClockRollbackDoesNotAdvanceAgain()
        {
            var before = new DateTime(2026, 12, 24, 23, 58, 0);
            var progress = new JourneyProgress();
            progress.Add(10000, false, before, 10000, 10);
            Assert.That(progress.CurrentStreak(before, 10000), Is.EqualTo(1));
            Assert.That(progress.AdvanceIfReady(before.AddHours(-25), 10000, 10), Is.False);
            var after = before.AddMinutes(3);
            Assert.That(progress.Today(after).steps, Is.Zero);
            Assert.That(progress.AdvanceIfReady(after, 10000, 10), Is.True);
            Assert.That(progress.AdvanceIfReady(after, 10000, 10), Is.False);
            Assert.That(progress.episode, Is.EqualTo(1));
            Assert.That(progress.CurrentStreak(after, 10000), Is.EqualTo(1));
            Assert.That(progress.CurrentStreak(after.AddDays(1), 10000), Is.Zero);
        }

        [Test]
        public void FinalStoryKeepsWalkingRewardsAfterCompletion()
        {
            var day = new DateTime(2026, 12, 24);
            var progress = new JourneyProgress { episode = 9 };
            progress.Add(10000, false, day, 10000, 10);
            Assert.That(progress.HasFinishedJourney(10000, 10), Is.True);
            progress.Add(1200, false, day.AddDays(1), 10000, 10);
            Assert.That(progress.episode, Is.EqualTo(9));
            Assert.That(progress.Today(day.AddDays(1)).steps, Is.EqualTo(1200));
            Assert.That(progress.Coins, Is.EqualTo(112));
            Assert.That(progress.Xp, Is.EqualTo(2800));
        }

        [Test]
        public void CornerChoiceSurvivesSaveAndCloudReconciliation()
        {
            int[] gates = { 0, 1000, 1500, 10000 };
            var day = new DateTime(2026, 6, 20);
            var journey = new JourneyProgress();
            journey.EnableCornerChoice(10000);
            Assert.That(journey.ChooseAtCorner(JourneyProgress.CornerChoice.WarmDrink, gates), Is.False);
            journey.Add(1500, true, day, 10000, 10);
            Assert.That(journey.ReadablePage(gates), Is.EqualTo(1));
            Assert.That(journey.ChooseAtCorner(JourneyProgress.CornerChoice.WarmDrink, gates), Is.True);
            Assert.That(journey.ChooseAtCorner(JourneyProgress.CornerChoice.Company, gates), Is.False);
            Assert.That(journey.ReadablePage(gates), Is.EqualTo(2));
            Assert.That(journey.ResumePage(gates), Is.EqualTo(1));

            var restored = JsonUtility.FromJson<JourneyProgress>(JsonUtility.ToJson(journey));
            Assert.That(restored.cornerChoice, Is.EqualTo(JourneyProgress.CornerChoice.WarmDrink));
            var otherDevice = new JourneyProgress();
            otherDevice.ReconcileWalkingHistory(restored, day, 10000, 10);
            Assert.That(otherDevice.cornerChoice, Is.EqualTo(JourneyProgress.CornerChoice.WarmDrink));
            Assert.That(otherDevice.ResumePage(gates), Is.EqualTo(1));
        }

        [Test]
        public void CornerEndingRemainsAvailableAfterMidnight()
        {
            int[] gates = { 0, 1000, 1500, 10000 };
            var day = new DateTime(2026, 6, 20);
            var journey = new JourneyProgress();
            journey.EnableCornerChoice(10000);
            journey.Add(10000, true, day, 10000, 10);
            Assert.That(journey.ResumePage(gates), Is.EqualTo(1));
            Assert.That(journey.ChooseAtCorner(JourneyProgress.CornerChoice.Company, gates), Is.True);
            Assert.That(journey.ReadablePage(gates), Is.EqualTo(3));
            journey.cornerOutcomeRead = true;
            Assert.That(journey.AdvanceIfReady(day.AddDays(1), 10000, 10), Is.False);
            journey.cornerEndingRead = true;
            Assert.That(journey.AdvanceIfReady(day.AddDays(1), 10000, 10), Is.True);
            Assert.That(journey.Today(day.AddDays(1)).steps, Is.Zero);
            Assert.That(journey.cornerChoice, Is.EqualTo(JourneyProgress.CornerChoice.Company));
        }

        [Test]
        public void EveryLaterEpisodeKeepsItsChoiceOutcomeAndEndingAcrossReload()
        {
            int[] gates = { 0, 1000, 1500, 2500, 3500, 4500, 5500, 6500, 7500, 8500, 9500, 10000 };
            var day = new DateTime(2026, 6, 20);
            var story = typeof(JourneyProgress).Assembly.GetType("StepVerse.JourneyStories");
            var render = story.GetMethod("Page");
            for (int episode = 1; episode < 10; episode++)
            {
                var journey = new JourneyProgress { episode = episode };
                journey.EnableEpisodeChoices(10000);
                Assert.That(journey.ChooseEpisodeOption(1, gates), Is.False);
                journey.Add(10000, true, day, 10000, 10);
                int choicePage = journey.ReadablePage(gates);
                Assert.That(choicePage, Is.InRange(4, 7));
                Assert.That(journey.ChooseEpisodeOption(2, gates), Is.True);
                Assert.That(journey.ChooseEpisodeOption(1, gates), Is.False);
                Assert.That(journey.ResumePage(gates), Is.EqualTo(choicePage));

                var restored = JsonUtility.FromJson<JourneyProgress>(JsonUtility.ToJson(journey));
                Assert.That(restored.EpisodeOption, Is.EqualTo(2));
                Assert.That(restored.RecordReading(choicePage + 1, gates), Is.True);
                Assert.That(restored.AdvanceIfReady(day.AddDays(1), 10000, 10), Is.False);
                if (episode == 9) Assert.That(restored.HasFinishedJourney(10000, 10), Is.False);
                Assert.That(restored.RecordReading(11, gates), Is.True);
                Assert.That(restored.AdvanceIfReady(day.AddDays(1), 10000, 10), Is.EqualTo(episode < 9));
                if (episode == 9) Assert.That(restored.HasFinishedJourney(10000, 10), Is.True);

                string Text(int page, int option) => (string)render.Invoke(null,
                    new object[] { episode, page, 2, JourneyProgress.CornerChoice.None, option });
                Assert.That(Text(choicePage + 1, 1), Is.Not.EqualTo(Text(choicePage + 1, 2)));
                Assert.That(Text(11, 1), Does.Contain("Moral:").And.Not.EqualTo(Text(11, 2)));
                Assert.That(Text(11, 2), Does.Contain("Moral:"));
            }
        }

        [Test]
        public void AccountSessionReopensExistingGuestAndLinkedRecovery()
        {
            string uid = "qa-" + Guid.NewGuid().ToString("N");
            string recoveryKey = "NextStop.Pending." + uid;
            string emailKey = "NextStop.LinkedEmail." + uid;
            const string deviceKey = "NextStop.SensorDevice";
            string priorDevice = PlayerPrefs.GetString(deviceKey, "");
            bool hadDevice = PlayerPrefs.HasKey(deviceKey);
            var day = new DateTime(2026, 6, 20);
            var progress = new JourneyProgress();
            progress.Add(1500, true, day, 10000, 10);
            var type = typeof(JourneyProgress).Assembly.GetType("StepVerse.JourneyAccountSession");
            using var session = (IDisposable)Activator.CreateInstance(type, 10000,
                (Func<DateTime>)(() => day), (Func<double>)(() => 0d),
                (Func<(int, long)>)(() => (1500, 15)), (Action<string, int, string, string, bool>)((_, _, _, _, _) => { }),
                (Action)(() => { }));
            try
            {
                PlayerPrefs.SetString(deviceKey, "qa-device");
                // The payload uses the existing on-device snapshot keys and data shape.
                PlayerPrefs.SetString(recoveryKey, "{\"revision\":\"existing-revision\",\"sensorDevice\":\"qa-device\"," +
                    "\"pending\":true,\"unshownWalkSteps\":1500,\"progress\":" + JsonUtility.ToJson(progress) + "}");
                var open = type.GetMethod("Open");
                object[] args = { "Nia", 0, uid, false, true, "QA1", true, null };
                open.Invoke(session, args);
                Assert.That(type.GetProperty("HasBaseline").GetValue(session), Is.True);
                Assert.That(type.GetProperty("IsLinked").GetValue(session), Is.False);
                var opened = (JourneyProgress)type.GetProperty("Progress").GetValue(session);
                Assert.That(opened.Today(day).steps, Is.EqualTo(1500));

                PlayerPrefs.SetString(emailKey, "existing@example.test");
                open.Invoke(session, args);
                Assert.That(type.GetProperty("IsLinked").GetValue(session), Is.True);
                Assert.That(type.GetMethod("AccountStatus").Invoke(session, new object[] { "Cloud save pending" }),
                    Is.EqualTo("existing@example.test · Cloud save pending"));
                Assert.That(PlayerPrefs.GetString(recoveryKey), Does.Contain("existing-revision"));
            }
            finally
            {
                PlayerPrefs.DeleteKey(recoveryKey);
                PlayerPrefs.DeleteKey(emailKey);
                if (hadDevice) PlayerPrefs.SetString(deviceKey, priorDevice);
                else PlayerPrefs.DeleteKey(deviceKey);
            }
        }

        [UnityTest]
        public IEnumerator WelcomeOpensJourneyAndStepsUnlockPages()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/NextStop/Welcome.unity");
            yield return new EnterPlayMode();
            Assert.That(GameObject.Find("Restore Journey"), Is.Null);
            var name = "QA" + Guid.NewGuid().ToString("N").Substring(0, 8);
            GameObject.Find("Name").GetComponent<TMP_InputField>().text = name;
            GameObject.Find("He / him").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Start Journey").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(GameObject.Find("Journey"), Is.Not.Null);
            Assert.That(GameObject.Find("Day"), Is.Null);
            var stepCounter = GameObject.Find("Steps").GetComponent<TMP_Text>();
            var initialCount = stepCounter.text;
            foreach (var count in new[] { "10,000 / 10,000", "20,000 / 10,000" })
            {
                stepCounter.text = count;
                Canvas.ForceUpdateCanvases();
                stepCounter.ForceMeshUpdate();
                float halfWidth = stepCounter.rectTransform.rect.width / 2;
                Assert.That(stepCounter.textBounds.min.x, Is.GreaterThanOrEqualTo(-halfWidth));
                Assert.That(stepCounter.textBounds.max.x, Is.LessThanOrEqualTo(halfWidth));
            }
            stepCounter.text = initialCount;
            var streak = GameObject.Find("Rain streak 1").GetComponent<RectTransform>();
            var initialRainPosition = streak.anchorMin;
            yield return null;
            Assert.That(streak.anchorMin, Is.Not.EqualTo(initialRainPosition));
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("1 / 12"));
            GameObject.Find("Debug").GetComponent<Button>().onClick.Invoke();
            var add = GameObject.Find("Add 500 steps").GetComponent<Button>();
            add.onClick.Invoke();
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("1 / 12"));
            add.onClick.Invoke();
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("2 / 12"));
            GameObject.Find("Close debug").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Next page").GetComponent<Button>().interactable, Is.False);
            Assert.That(GameObject.Find("Offer company"), Is.Not.Null);
            Assert.That(GameObject.Find("Rain streaks"), Is.Null);
            Assert.That(GameObject.Find("Drifting warm lights"), Is.Not.Null);
            Assert.That(GameObject.Find("Bring a warm drink"), Is.Not.Null);
            GameObject.Find("Offer company").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Page lock"), Is.Not.Null);
            GameObject.Find("Previous page").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("1 / 12"));
            var swipe = GameObject.Find("Story card").GetComponent<StoryPageSwipe>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                { position = new Vector2(Screen.width * .8f, Screen.height * .5f) };
            swipe.OnBeginDrag(pointer);
            pointer.position = new Vector2(Screen.width * .2f, Screen.height * .5f);
            swipe.OnEndDrag(pointer);
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("2 / 12"));
            GameObject.Find("Avatar").GetComponent<Button>().onClick.Invoke();
            var handle = GameObject.Find("Profile handle").GetComponent<TMP_Text>().text;
            Assert.That(handle, Does.Match("^" + name + "#[A-Z0-9]{3}$"));
            Assert.That(GameObject.Find("Profile level").GetComponent<TMP_Text>().text, Is.EqualTo("Level 3"));
            Assert.That(GameObject.Find("XP fill").GetComponent<Image>().fillAmount, Is.EqualTo(.25f).Within(.001f));
            Assert.That(GameObject.Find("Lifetime steps value").GetComponent<TMP_Text>().text, Is.EqualTo("1k"));
            Assert.That(GameObject.Find("Longest streak value").GetComponent<TMP_Text>().text, Is.EqualTo("0 days"));
            GameObject.Find("Close profile").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Leaderboard").GetComponent<Button>().onClick.Invoke();
            foreach (string period in new[] { "Daily", "Weekly", "Monthly" })
            {
                GameObject.Find(period).GetComponent<Button>().onClick.Invoke();
                var panel = GameObject.Find("Leaderboard panel").transform;
                Assert.That(panel.Find("Leaderboard status").GetComponent<TMP_Text>().text, Is.EqualTo("Top 20 · Local preview"));
                var own = Array.Find(panel.GetComponentsInChildren<TMP_Text>(), text => text.name == "Player type" && text.text == "YOU");
                Assert.That(own, Is.Not.Null);
                Assert.That(own.transform.parent.Find("Rank steps").GetComponent<TMP_Text>().text, Is.EqualTo("1k"));
                Assert.That(Array.Exists(panel.GetComponentsInChildren<TMP_Text>(), text => text.text == "BOT"), Is.False);
                Assert.That(GameObject.Find("Outside top 20"), Is.Null);
            }

            var boardButton = GameObject.Find("Leaderboard").GetComponent<Button>();
            var boardPanel = GameObject.Find("Leaderboard overlay");
            var boardClose = GameObject.Find("Close leaderboard").GetComponent<Button>();
            for (int i = 0; i < 3; i++)
            {
                boardClose.onClick.Invoke();
                Assert.That(boardPanel.activeInHierarchy, Is.False);
                boardButton.onClick.Invoke();
                Assert.That(boardPanel.activeInHierarchy, Is.True, "Leaderboard reopen " + i);
                var rankStatus = GameObject.Find("Leaderboard status");
                Assert.That(rankStatus, Is.Not.Null, "Ranking status on reopen " + i);
                Assert.That(rankStatus.GetComponent<TMP_Text>().text, Is.EqualTo("Top 20 · Local preview"));
                GameObject.Find("Monthly").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Rank row 1"), Is.Not.Null);
            }
            var leaderboard = GameObject.Find("Leaderboard overlay").GetComponent<JourneyLeaderboardPanel>();
            var scores = new LeagueEntry[25];
            for (int i = 0; i < scores.Length; i++)
                scores[i] = new LeagueEntry { handle = "Traveler " + (i + 1), steps = (scores.Length - i) * 400, sim = i % 3 == 0 };
            leaderboard.Show(scores, 5, "");
            Assert.That(GameObject.Find("Rank row 5").transform.Find("Player type").GetComponent<TMP_Text>().text, Is.EqualTo("YOU"));
            Assert.That(GameObject.Find("Rank row 20"), Is.Not.Null);
            Assert.That(GameObject.Find("Rank row 21"), Is.Null);
            Assert.That(GameObject.Find("Outside top 20"), Is.Null);
            leaderboard.Show(scores, 24, "");
            Assert.That(GameObject.Find("Pinned player row").transform.Find("Rank number").GetComponent<TMP_Text>().text, Is.EqualTo("24"));
            Assert.That(GameObject.Find("Pinned player row").transform.Find("Player type").GetComponent<TMP_Text>().text, Is.EqualTo("YOU"));
            GameObject.Find("Close leaderboard").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Leaderboard panel"), Is.Null);

            GameObject.Find("Settings").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Settings panel"), Is.Not.Null);
            Assert.That(GameObject.Find("Sign out"), Is.Null, "Guests should not be offered linked-account sign out.");
            var signIn = GameObject.Find("Sign in").GetComponent<Button>();
            Assert.That(signIn.interactable, Is.True);
            signIn.onClick.Invoke();
            Assert.That(GameObject.Find("Journey sign in"), Is.Not.Null);
            GameObject.Find("Close account form").GetComponent<Button>().onClick.Invoke();
            var sound = GameObject.Find("Sound").GetComponent<Toggle>();
            sound.isOn = false;
            var link = GameObject.Find("Link account").GetComponent<Button>();
            Assert.That(link.interactable, Is.True);
            link.onClick.Invoke();
            Assert.That(GameObject.Find("Journey link account"), Is.Not.Null);
            var settingsView = GameObject.Find("Settings overlay");
            Assert.That(settingsView, Is.Not.Null);
            var accountRoot = settingsView.transform.parent.Find("Journey link account");
            Assert.That(accountRoot, Is.Not.Null);
            var account = accountRoot.GetComponent<AccountFormView>();
            Assert.That(account, Is.Not.Null);
            accountSubmissions = 0;
            account.Open(RecordAccountLink, "Linked", "Error");
            var form = accountRoot.Find("Account parchment");
            Assert.That(form, Is.Not.Null);
            form.Find("Email").GetComponent<TMP_InputField>().text = "player@example.com";
            form.Find("Password").GetComponent<TMP_InputField>().text = "test-password";
            var confirmation = form.Find("Confirm password").GetComponent<TMP_InputField>();
            confirmation.text = "different";
            form.Find("Submit account").GetComponent<Button>().onClick.Invoke();
            Assert.That(accountSubmissions, Is.Zero);
            Assert.That(form.Find("Account status").GetComponent<TMP_Text>().text, Is.EqualTo("Passwords do not match."));
            confirmation.text = "test-password";
            form.Find("Submit account").GetComponent<Button>().onClick.Invoke();
            Assert.That(accountSubmissions, Is.EqualTo(1));
            Assert.That(form.Find("Account status").GetComponent<TMP_Text>().text, Is.EqualTo("Linked"));
            Assert.That(confirmation.text, Is.Empty);
            form.Find("Close account form").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Close settings").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Settings panel"), Is.Null);
            GameObject.Find("Settings").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Settings panel"), Is.Not.Null);
            GameObject.Find("Close settings").GetComponent<Button>().onClick.Invoke();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(
                "Assets/_Project/Scenes/NextStop/Welcome.unity");
            yield return null;
            Assert.That(GameObject.Find("Journey"), Is.Not.Null);
            Assert.That(GameObject.Find("Welcome setup"), Is.Null);
            Assert.That(GameObject.Find("Restore Journey"), Is.Null);
            GameObject.Find("Settings").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Sound").GetComponent<Toggle>().isOn, Is.False);
            GameObject.Find("Close settings").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Avatar").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Profile handle").GetComponent<TMP_Text>().text, Is.EqualTo(handle));
            GameObject.Find("Close profile").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Steps").GetComponent<TMP_Text>().text, Is.EqualTo("1,000 / 10,000"));
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("2 / 12"));
            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem("StepVerse/The Next Stop/Simulate/Add 500 Steps"), Is.True);
            Assert.That(GameObject.Find("Steps").GetComponent<TMP_Text>().text, Is.EqualTo("1,500 / 10,000"));
            Assert.That(GameObject.Find("Offer company"), Is.Null);
            Assert.That(GameObject.Find("Next page").GetComponent<Button>().interactable, Is.True);
            GameObject.Find("Next page").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("3 / 12"));
            Assert.That(GameObject.Find("Story text").GetComponent<TMP_Text>().text, Does.Contain("stool"));
            var journey = UnityEngine.Object.FindAnyObjectByType<NextStopJourneyView>();
            typeof(NextStopJourneyView).GetMethod("ShowWalkRecap", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(journey, new object[] { 500, 5L });
            var recap = GameObject.Find("Walk recap details").GetComponent<TMP_Text>().text;
            Assert.That(recap, Does.Contain("+500 steps").And.Contain("+5 coins").And.Contain("8.5k steps"));
            GameObject.Find("Close walk recap").GetComponent<Button>().onClick.Invoke();
            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem("StepVerse/The Next Stop/Simulate/Complete 3-Day Streak"), Is.True);
            GameObject.Find("Avatar").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Current streak value").GetComponent<TMP_Text>().text, Is.EqualTo("3 days"));
            Assert.That(GameObject.Find("Lifetime steps value").GetComponent<TMP_Text>().text, Is.EqualTo("30k"));
            GameObject.Find("Close profile").GetComponent<Button>().onClick.Invoke();

            var stored = new JourneyProgress();
            stored.Add(10000, false, DateTime.Today.AddDays(-2), 10000, 10);
            stored.Add(6000, false, DateTime.Today.AddDays(-1), 10000, 10);
            PlayerPrefs.SetString("NextStop.Progress." + name + ".1", JsonUtility.ToJson(stored));
            // Open from the saved progress without letting the previous view overwrite the fixture.
            var oldJourney = UnityEngine.Object.FindAnyObjectByType<NextStopJourneyView>();
            typeof(NextStopJourneyView).GetField("active", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).SetValue(oldJourney, false);
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(
                "Assets/_Project/Scenes/NextStop/Welcome.unity");
            yield return null;
            Assert.That(GameObject.Find("Steps").GetComponent<TMP_Text>().text, Is.EqualTo("0 / 10,000"));
            Assert.That(GameObject.Find("Story return title").GetComponent<TMP_Text>().text, Is.EqualTo("Your train’s still here."));
            Assert.That(GameObject.Find("Story return details").GetComponent<TMP_Text>().text, Does.Contain("4k steps"));
            GameObject.Find("Continue reading").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Story return panel"), Is.Null);
            var laterChoice = GameObject.Find("Bring a warm drink").GetComponent<Button>();
            Assert.That(laterChoice.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Share the quiet"));
            laterChoice.onClick.Invoke();
            GameObject.Find("Next page").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(GameObject.Find("Story text").GetComponent<TMP_Text>().text, Does.Contain("constellation"));
            GameObject.Find("Debug").GetComponent<Button>().onClick.Invoke();
            var walk = GameObject.Find("Add 500 steps").GetComponent<Button>();
            for (int i = 0; i < 20; i++)
            {
                walk.onClick.Invoke();
            }
            Assert.That(GameObject.Find("Steps").GetComponent<TMP_Text>().text, Is.EqualTo("10,000 / 10,000"));
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("12 / 12"));
            GameObject.Find("Advance day").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Steps").GetComponent<TMP_Text>().text, Is.EqualTo("0 / 10,000"));
            Assert.That(GameObject.Find("Story title").GetComponent<TMP_Text>().text, Is.EqualTo("The Unsent Message"));
            Assert.That(GameObject.Find("Page").GetComponent<TMP_Text>().text, Is.EqualTo("1 / 12"));
            PlayerPrefs.DeleteKey("NextStop.Progress." + name + ".1.StoryReturn");

            PlayerPrefs.DeleteKey("TheNextStop.Welcome.Preview");
            PlayerPrefs.DeleteKey("NextStop.Progress." + name + ".1");
            PlayerPrefs.Save();
            yield return new ExitPlayMode();
        }
    }
}

