using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class HomeNavigation : MonoBehaviour
    {
        [SerializeField] private Button home, league, wardrobe, vault, missions;
        [SerializeField] private GameObject[] panels;
        [SerializeField] private GameObject missionsPanel, leaderboardPanel;

        private void Awake()
        {
            foreach (var button in new[] { home, league, wardrobe, vault, missions })
                button.onClick.AddListener(() => GameServices.Current?.Audio?.PlayTap());
            home.onClick.AddListener(Close);
            missions.onClick.AddListener(Close);
            league.onClick.AddListener(() => Open(0));
            wardrobe.onClick.AddListener(() => Open(1));
            vault.onClick.AddListener(() => Open(2));
        }

        public void OpenLeague() => Open(0);

        public void Close()
        {
            foreach (var panel in panels) panel.SetActive(false);
            missionsPanel.SetActive(false);
            leaderboardPanel.SetActive(false);
        }

        private void Open(int index)
        {
            Close();
            panels[index].SetActive(true);
        }
    }
}
