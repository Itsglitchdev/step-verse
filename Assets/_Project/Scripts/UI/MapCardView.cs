using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class MapCardView : MonoBehaviour
    {
        [SerializeField] private Button action;
        public void Bind(ToastView toasts)
        {
            if (action.interactable)
                action.onClick.AddListener(() => SceneManager.LoadScene("MapCanvas"));
        }
    }
}
