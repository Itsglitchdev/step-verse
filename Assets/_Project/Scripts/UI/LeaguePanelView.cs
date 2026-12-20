using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class LeaguePanelView : MonoBehaviour
    {
        [SerializeField] private TMP_Text tier, timer, status;
        [SerializeField] private Image header;
        [SerializeField] private Button close;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private LeagueRowView prefab;
        [SerializeField] private Color[] tierColors;
        private LeagueSession league;
        private GameServices owner;
        private LeagueRowView[] views;
        private bool scrollToOwn;

        private void Awake() => close.onClick.AddListener(() => gameObject.SetActive(false));

        private void OnEnable()
        {
            scrollToOwn = true;
            Refresh();
        }

        public void Bind(GameServices services)
        {
            owner = services;
            league = services.League;
            if (league == null) return;
            views = new LeagueRowView[owner.Rules.pivot.groupSize];
            for (int i = 0; i < views.Length; i++)
            {
                views[i] = Instantiate(prefab, scroll.content);
                views[i].name = "League row " + (i + 1);
            }
        }

        public void Refresh()
        {
            if (league == null || !gameObject.activeInHierarchy) return;
            var config = owner.Rules.pivot;
            int currentTier = league.State.tier;
            tier.text = config.tierNames[currentTier - 1];
            header.color = tierColors[currentTier - 1];
            var remaining = WeekKey.Start(league.Now).AddDays(WeekKey.Days) - league.Now;
            timer.text = $"{remaining.Days}d {remaining.Hours:00}h {remaining.Minutes:00}m left";
            status.text = league.Error ?? (league.Ready ? league.IsMock ? "MOCK · Bots are SIM" : "LIVE · Bots are SIM"
                : "Joining league...");
            for (int i = 0; i < views.Length; i++)
            {
                bool visible = i < league.Rows.Length;
                views[i].gameObject.SetActive(visible);
                if (visible)
                {
                    var row = league.Rows[i];
                    views[i].Set(row, i + 1, row.id == league.Uid, currentTier, config, owner.Session.Items);
                }
            }
            if (scrollToOwn && league.Rank > 0)
            {
                scrollToOwn = false;
                Canvas.ForceUpdateCanvases();
                var row = (RectTransform)views[league.Rank - 1].transform;
                float range = scroll.content.rect.height - scroll.viewport.rect.height;
                if (range > 0)
                    scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(
                        (-row.anchoredPosition.y - scroll.viewport.rect.height * .45f) / range);
            }
        }
    }
}
