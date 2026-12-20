using System.Collections;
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
        public IEnumerator BootOpensHomeAndStageButtonsAwardExactlyOnce()
        {
            yield return new EnterPlayMode();
            string handle = "QA" + System.Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            string previous = PlayerPrefs.GetString("StepVerse.Handle");
            try
            {
                yield return SceneManager.LoadSceneAsync("Boot");
                Assert.That(Object.FindFirstObjectByType<StandaloneInputModule>(), Is.Not.Null);
                GameObject.Find("Handle").GetComponent<TMP_InputField>().text = handle;
                GameObject.Find("Enter Lobby").GetComponent<Button>().onClick.Invoke();
                for (int frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "Home"; frame++)
                    yield return null;

                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Home"));
                Assert.That(GameObject.Find("Mode controls"), Is.Null);
                Assert.That(GameObject.Find("Squad panel"), Is.Null);
                Assert.That(GameObject.Find("Map carousel"), Is.Null);
                Assert.That(SceneUtility.GetBuildIndexByScenePath("Assets/_Project/Scenes/MapCanvas/MapCanvas.unity"), Is.EqualTo(-1));
                GameObject.Find("League").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Global today").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Squads tab"), Is.Null);
                GameObject.Find("Close panel").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Missions").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Missions panel"), Is.Not.Null);
                GameObject.Find("Wardrobe").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Missions panel"), Is.Null);
                Assert.That(GameObject.Find("Wardrobe placeholder"), Is.Not.Null);
                GameObject.Find("Home").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Wardrobe placeholder"), Is.Null);
                var goal = GameObject.Find("Step goal");
                ExecuteEvents.Execute(goal, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);
                yield return new WaitForSecondsRealtime(0.8f);
                ExecuteEvents.Execute(goal, new PointerEventData(EventSystem.current), ExecuteEvents.pointerUpHandler);
                Assert.That(GameObject.Find("Simulated debug panel"), Is.Not.Null);

                var thousand = GameObject.Find("+1000").GetComponent<Button>();
                var hundred = GameObject.Find("+100").GetComponent<Button>();
                var ten = GameObject.Find("+10").GetComponent<Button>();
                for (int i = 0; i < 2; i++) thousand.onClick.Invoke();
                for (int i = 0; i < 4; i++) hundred.onClick.Invoke();
                for (int i = 0; i < 10; i++) ten.onClick.Invoke();
                Assert.That(GameObject.Find("Toast").GetComponent<TMP_Text>().text, Is.EqualTo("2,500 reached, +10 Coins"));

                GameObject.Find("Reset day").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Advance day").GetComponent<Button>().onClick.Invoke();
                var services = GameServices.Current;
                var config = services.Rules.pivot;
                var controller = Object.FindFirstObjectByType<WorldStageController>();
                bool capture = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-stepverse-stage-screens") >= 0;
                if (capture) Screen.SetResolution(1080, 1920, FullScreenMode.Windowed);
                for (int stage = 0; stage < config.worldStageThresholds.Length; stage++)
                {
                    GameObject.Find("Set stage " + stage).GetComponent<Button>().onClick.Invoke();
                    yield return new WaitForSecondsRealtime(config.worldTransitionSeconds + .15f);
                    Assert.That(services.Session.State.todaySteps, Is.EqualTo(config.worldStageThresholds[stage]));
                    Assert.That(controller.Stage, Is.EqualTo(stage));
                    var world = GameObject.Find("WorldView").transform;
                    for (int i = 0; i < config.worldStageThresholds.Length; i++)
                        Assert.That(world.GetChild(i).gameObject.activeSelf, Is.EqualTo(i == stage));
                    string banner = GameObject.Find("Stage banner").GetComponent<TMP_Text>().text;
                    Assert.That(banner, Is.EqualTo(config.stageBanners[stage]));
                    var slots = GameObject.Find("Chest slots").GetComponentsInChildren<ChestSlotView>();
                    Assert.That(slots.Length, Is.EqualTo(4));
                    for (int i = 0; i < slots.Length; i++)
                        Assert.That(slots[i].State, Is.EqualTo(i < stage ? ChestState.Collected : ChestState.Locked));
                    Debug.Log($"STEPVERSE_HOME_STAGE {stage} | {banner} | {string.Join(", ", System.Array.ConvertAll(slots, slot => slot.State))}");
                    if (capture && Screen.width == 1080 && Screen.height == 1920)
                    {
                        var debug = GameObject.Find("Simulated debug panel").GetComponent<DebugPanelView>();
                        debug.Toggle();
                        yield return null;
                        string directory = System.IO.Path.GetFullPath("Logs/Screens");
                        System.IO.Directory.CreateDirectory(directory);
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory, $"Stage3B-{stage}.png"));
                        yield return new WaitForSecondsRealtime(.35f);
                        debug.Toggle();
                    }
                    else if (capture && stage == 0)
                        Debug.Log($"STEPVERSE_HOME_CAPTURE_SKIPPED: Game view was {Screen.width}x{Screen.height}.");

                }
                Assert.That(GameObject.Find("Step total").GetComponent<TMP_Text>().text, Does.StartWith("10,000"));
                string stats = GameObject.Find("Stats").GetComponent<TMP_Text>().text;
                Assert.That(stats, Does.Contain("LV 2").And.Contain("1,100 XP").And.Contain("215 Coins").And.Contain("1 day streak"));
                var saved = new PlayerPrefsSaveStore(handle).Load();
                Assert.That(saved.milestoneMask, Is.EqualTo(15));
                Assert.That(saved.megaStamps, Is.EqualTo(1));
            }
            finally
            {
                PlayerPrefs.DeleteKey("StepVerse.Save." + handle);
                if (previous.Length > 0)
                    PlayerPrefs.SetString("StepVerse.Handle", previous);
                else
                    PlayerPrefs.DeleteKey("StepVerse.Handle");
                PlayerPrefs.Save();
            }

            yield return new ExitPlayMode();
        }
    }
}
