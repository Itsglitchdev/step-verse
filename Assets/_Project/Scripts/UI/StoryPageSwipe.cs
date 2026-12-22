using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StepVerse
{
    /// <summary>Reports horizontal page-turn gestures on the authored story surface.</summary>
    public sealed class StoryPageSwipe : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler
    {
        public event Action<int> Turn;
        private Vector2 origin;

        public void OnBeginDrag(PointerEventData eventData) => origin = eventData.position;
        public void OnDrag(PointerEventData eventData) { }

        public void OnEndDrag(PointerEventData eventData)
        {
            var delta = eventData.position - origin;
            if (Mathf.Abs(delta.x) >= Screen.width * .12f && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                Turn?.Invoke(delta.x < 0 ? 1 : -1);
        }
    }
}

