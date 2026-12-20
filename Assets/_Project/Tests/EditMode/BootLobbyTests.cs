using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StepVerse.Tests
{
    public sealed class BootLobbyTests
    {
        [UnityTest]
        public IEnumerator BootOpensHomeAndDropsAllItemsExactlyOnce()
        {
            yield return new EnterPlayMode();
            string handle = "QA" + System.Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            string previous = PlayerPrefs.GetString("StepVerse.Handle");
            try
            {
                yield return SignIn(handle);
                Assert.That(GameObject.Find("Mode controls"), Is.Null);
                Assert.That(GameObject.Find("Squad panel"), Is.Null);
                Assert.That(GameObject.Find("Map carousel"), Is.Null);
                Assert.That(SceneUtility.GetBuildIndexByScenePath("Assets/_Project/Scenes/MapCanvas/MapCanvas.unity"), Is.EqualTo(-1));
                Click("League");
                Click("Global today");
                Assert.That(GameObject.Find("Squads tab"), Is.Null);
                Click("Close panel");
                Click("Missions");
                Assert.That(GameObject.Find("Missions panel"), Is.Not.Null);
                Click("Wardrobe");
                Assert.That(GameObject.Find("Missions panel"), Is.Null);
                Assert.That(GameObject.Find("Wardrobe panel"), Is.Not.Null);
                Click("Home");
                yield return ShowDebug();
                var game = GameServices.Current.Session;
                for (int stage = 0; stage <= 4; stage++)
                {
                    Click("Set stage " + stage);
                    Assert.That(Object.FindFirstObjectByType<WorldStageController>().Stage, Is.EqualTo(stage));
                    Assert.That(ChestViews().Count(slot => slot.State == ChestState.Ready), Is.EqualTo(stage));
                }
                Assert.That(game.Ink, Is.EqualTo(105));
                Assert.That(game.State.lifetimeXp, Is.EqualTo(1000));
                Click("Close debug");
                for (int index = 1; index <= 4; index++)
                {
                    Click("Chest " + index);
                    if (index == 2)
                    {
                        Click("Skip reveal");
                        Click("Equip now");
                        Assert.That(game.State.missionProgress.newItemsEquipped, Is.EqualTo(1));
                    }
                    else DismissReveals();
                }
                Assert.That(game.Ink, Is.EqualTo(215));
                Assert.That(game.State.lifetimeXp, Is.EqualTo(1100));
                Assert.That(ChestViews().All(slot => slot.State == ChestState.Claimed), Is.True);
                Debug.Log($"STEPVERSE_CHESTS_FIRST_DAY coins={game.Ink} xp={game.State.lifetimeXp} " +
                    $"items={string.Join(",", game.State.wardrobe.owned)} states={string.Join(",", ChestViews().Select(slot => slot.State))}");

                yield return ShowDebug();
                for (int day = 2; day <= 9; day++)
                {
                    Click("Advance day");
                    DismissReveals();
                    Click("Set stage 4");
                    var state = game.State;
                    var result2 = TapDrop(2, game);
                    var result4 = TapDrop(4, game);
                    Debug.Log($"STEPVERSE_CHEST_DAY {day} | {result2.itemId ?? "fallback"} | {result4.itemId ?? "fallback"} | owned={state.wardrobe.owned.Count}");
                    Assert.That(state.wardrobe.owned.Distinct().Count(), Is.EqualTo(System.Math.Min(day * 2, 16)));
                    if (day == 4)
                    {
                        string before = string.Join(",", state.wardrobe.owned);
                        string receipts = string.Join(",", state.chestLedger.Select(receipt => receipt.Key + ":" + receipt.itemId));
                        Object.Destroy(GameServices.Current.gameObject);
                        yield return null;
                        yield return SignIn(handle);
                        game = GameServices.Current.Session;
                        Assert.That(string.Join(",", game.State.wardrobe.owned), Is.EqualTo(before));
                        Assert.That(string.Join(",", game.State.chestLedger.Select(receipt => receipt.Key + ":" + receipt.itemId)), Is.EqualTo(receipts));
                        Assert.That(game.ClaimChest(1), Is.Null);
                        Debug.Log($"STEPVERSE_CHEST_RELOAD owned={before} receipts unchanged");
                        yield return ShowDebug();
                    }
                    if (day == 9)
                    {
                        Assert.That(result2.itemId, Is.Null);
                        Assert.That(result4.itemId, Is.Null);
                        Assert.That(result2.coins - 20, Is.EqualTo(25));
                        Assert.That(result4.coins - 50, Is.EqualTo(25));
                        Debug.Log("STEPVERSE_CHEST_FALLBACK both item chests awarded +25 Coins");
                    }
                }

                Assert.That(game.State.wardrobe.setTitles.Count, Is.EqualTo(4));
                Assert.That(game.State.wardrobe.glow, Is.True);
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-stepverse-stage-screens") >= 0)
                    yield return CaptureIfPortrait();
            }
            finally
            {
                PlayerPrefs.DeleteKey("StepVerse.Save." + handle);
                if (previous.Length > 0) PlayerPrefs.SetString("StepVerse.Handle", previous);
                else PlayerPrefs.DeleteKey("StepVerse.Handle");
                PlayerPrefs.Save();
            }
            yield return new ExitPlayMode();
        }

        private static IEnumerator SignIn(string handle)
        {
            var load = SceneManager.LoadSceneAsync("Boot");
            while (!load.isDone) yield return null;
            yield return null;
            Assert.That(Object.FindFirstObjectByType<StandaloneInputModule>(), Is.Not.Null);
            GameObject.Find("Handle").GetComponent<TMP_InputField>().text = handle;
            Click("Enter Lobby");
            for (int frame = 0; frame < 180 && (GameServices.Current?.Session == null ||
                GameObject.Find("WorldView") == null); frame++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Home"));
            Assert.That(GameServices.Current.Session, Is.Not.Null);
            Assert.That(GameObject.Find("WorldView"), Is.Not.Null);
        }

        private static IEnumerator ShowDebug()
        {
            var goal = GameObject.Find("Step goal");
            ExecuteEvents.Execute(goal, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);
            double until = Time.realtimeSinceStartupAsDouble + 2;
            while (GameObject.Find("Simulated debug panel") == null && Time.realtimeSinceStartupAsDouble < until)
                yield return null;
            ExecuteEvents.Execute(goal, new PointerEventData(EventSystem.current), ExecuteEvents.pointerUpHandler);
            Assert.That(GameObject.Find("Simulated debug panel"), Is.Not.Null);
        }

        private static ChestReceipt TapDrop(int chest, GameSession game)
        {
            Click("Chest " + chest);
            var receipt = game.State.pendingReveals.Last();
            DismissReveals();
            return receipt;
        }

        private static void DismissReveals()
        {
            int guard = 10;
            while (GameObject.Find("ChestRevealPopup") != null && guard-- > 0)
            {
                if (GameObject.Find("Skip reveal") != null) Click("Skip reveal");
                Click("Later or next");
            }
            Assert.That(guard, Is.GreaterThanOrEqualTo(0));
        }

        private static ChestSlotView[] ChestViews() =>
            GameObject.Find("Chest slots").GetComponentsInChildren<ChestSlotView>();

        private static void Click(string name)
        {
            var target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, name);
            target.GetComponent<Button>().onClick.Invoke();
        }

        private static IEnumerator CaptureIfPortrait()
        {
            Screen.SetResolution(1080, 1920, FullScreenMode.Windowed);
            yield return null;
            if (Screen.width != 1080 || Screen.height != 1920)
            {
                Debug.Log($"STEPVERSE_WARDROBE_CAPTURE_SKIPPED: Game view was {Screen.width}x{Screen.height}.");
                yield break;
            }
            Click("Close debug");
            Click("Wardrobe");
            yield return null;
            string directory = System.IO.Path.GetFullPath("Logs/Screens");
            System.IO.Directory.CreateDirectory(directory);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory, "Stage3C-Wardrobe.png"));
            yield return new WaitForSecondsRealtime(.35f);
        }
    }
}
