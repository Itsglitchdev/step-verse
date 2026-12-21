using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Applies the common button press feedback to authored controls.</summary>
    public sealed class ThemeButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private Button button;
        private bool pressed;
        private Vector3 original;
        private void OnEnable() { original = transform.localScale; button.onClick.AddListener(Play); }
        private void OnDisable() { button.onClick.RemoveListener(Play); transform.localScale = original; pressed = false; }
        private void Play() => GameServices.Current?.Audio?.PlayTap();
        public void OnPointerDown(PointerEventData eventData) => pressed = button.interactable;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
        public void OnPointerExit(PointerEventData eventData) => pressed = false;
        private void Update() => transform.localScale = Vector3.MoveTowards(transform.localScale,
            original * (pressed ? theme.PressScale : 1), Time.unscaledDeltaTime / theme.PressSeconds);
    }
}