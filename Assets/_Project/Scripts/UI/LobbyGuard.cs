using UnityEngine;
using UnityEngine.SceneManagement;

namespace StepVerse
{
    public sealed class LobbyGuard : MonoBehaviour
    {
        private void Awake()
        {
            if (GameServices.Current == null || GameServices.Current.Backend == null)
                SceneManager.LoadScene("Boot");
        }
    }
}
