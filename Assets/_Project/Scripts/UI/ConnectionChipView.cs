using TMPro;
using UnityEngine;

namespace StepVerse
{
    public sealed class ConnectionChipView : MonoBehaviour
    {
        [SerializeField] private TMP_Text badge;
        [SerializeField] private GameObject reconnecting;
        public void SetState(bool mock, bool connected)
        {
            badge.text = mock ? "MOCK · local only" : "LIVE";
            badge.gameObject.SetActive(mock || connected);
            reconnecting.SetActive(!mock && !connected);
        }
    }
}
