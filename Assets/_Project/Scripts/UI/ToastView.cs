using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace StepVerse
{
    public sealed class ToastView : MonoBehaviour
    {
        [SerializeField] private TMP_Text prefab;
        [SerializeField] private RectTransform normalHost, debugHost;
        private readonly Queue<string> pending = new();
        private TMP_Text current;
        private float until;
        private bool aboveDebug;

        public void Show(string message)
        {
            if (current == null)
                Display(message);
            else
                pending.Enqueue(message);
        }

        public void ShowAboveDebug(bool show)
        {
            aboveDebug = show;
            if (current != null)
                current.rectTransform.SetParent(show ? debugHost : normalHost, false);
        }

        public void Clear()
        {
            pending.Clear();
            RetireCurrent();
        }

        private void Update()
        {
            if (current == null || Time.unscaledTime < until)
                return;
            RetireCurrent();
            if (pending.Count > 0)
                Display(pending.Dequeue());
        }

        private void Display(string message)
        {
            current = Instantiate(prefab, aboveDebug ? debugHost : normalHost, false);
            current.gameObject.name = "Toast";
            current.text = message;
            until = Time.unscaledTime + 2.4f;
        }

        private void RetireCurrent()
        {
            if (current == null)
                return;
            current.gameObject.SetActive(false);
            Destroy(current.gameObject);
            current = null;
        }
    }
}
