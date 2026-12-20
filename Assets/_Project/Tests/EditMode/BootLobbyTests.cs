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
        public IEnumerator BootOpensLobbyAndDebugButtonsAwardExactlyOnce()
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
                for (int frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "Lobby"; frame++)
                    yield return null;

                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Lobby"));
                Assert.That(GameObject.Find("Mode controls"), Is.Null);
                Assert.That(GameObject.Find("Squad panel"), Is.Null);
                Assert.That(GameObject.Find("Map carousel"), Is.Null);
                Assert.That(SceneUtility.GetBuildIndexByScenePath("Assets/_Project/Scenes/MapCanvas/MapCanvas.unity"), Is.EqualTo(-1));
                GameObject.Find("Leaderboard").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Squads tab"), Is.Null);
                GameObject.Find("Close panel").GetComponent<Button>().onClick.Invoke();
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

                for (int i = 0; i < 7; i++) thousand.onClick.Invoke();
                for (int i = 0; i < 5; i++) hundred.onClick.Invoke();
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
