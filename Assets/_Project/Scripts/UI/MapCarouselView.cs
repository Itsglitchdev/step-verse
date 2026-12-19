using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class MapCarouselView : MonoBehaviour
    {
        [SerializeField] private Button previous, next;
        [SerializeField] private MapCardView[] cards;
        private int index;

        public void Bind(ToastView toasts)
        {
            foreach (var card in cards)
                card.Bind(toasts);
            previous.onClick.AddListener(() => Change(-1));
            next.onClick.AddListener(() => Change(1));
        }

        private void Change(int delta)
        {
            cards[index].gameObject.SetActive(false);
            index = (index + delta + cards.Length) % cards.Length;
            cards[index].gameObject.SetActive(true);
        }
    }
}
