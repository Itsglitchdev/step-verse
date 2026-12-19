using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StepVerse
{
    public sealed class LongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private float pressedAt = -1;
        public event Action Held;

        public void OnPointerDown(PointerEventData data) => pressedAt = Time.unscaledTime;
        public void OnPointerUp(PointerEventData data) => pressedAt = -1;
        public void OnPointerExit(PointerEventData data) => pressedAt = -1;

        private void Update()
        {
            if (pressedAt < 0 || Time.unscaledTime - pressedAt < 0.65f)
                return;
            pressedAt = -1;
            Held?.Invoke();
        }
    }
}
