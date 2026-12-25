using UnityEngine;
using UnityEngine.SceneManagement;

namespace StepVerse
{
    public sealed class NextStopStartup : MonoBehaviour
    {
        public const string WelcomeScenePath = "Assets/_Project/Scenes/NextStop/Welcome.unity";

        private void Start()
        {
            int index = SceneUtility.GetBuildIndexByScenePath(WelcomeScenePath);
            if (index >= 0) SceneManager.LoadSceneAsync(index);
            else Debug.LogError("The Next Stop Welcome scene must be enabled in Build Settings.");
        }
    }
}

