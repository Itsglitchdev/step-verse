using UnityEngine;
using UnityEngine.SceneManagement;

namespace StepVerse
{
    /// <summary>Opens The Next Stop when the older Boot entry point is played directly.</summary>
    public sealed class NextStopStartup : MonoBehaviour
    {
        /// <summary>The authored Welcome scene path in Build Settings.</summary>
        public const string WelcomeScenePath = "Assets/_Project/Scenes/NextStop/Welcome.unity";

        private void Start()
        {
            int index = SceneUtility.GetBuildIndexByScenePath(WelcomeScenePath);
            if (index >= 0) SceneManager.LoadSceneAsync(index);
            else Debug.LogError("The Next Stop Welcome scene must be enabled in Build Settings.");
        }
    }
}

