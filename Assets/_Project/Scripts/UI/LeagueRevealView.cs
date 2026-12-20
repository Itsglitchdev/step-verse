using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class LeagueRevealView : MonoBehaviour
    {
        [SerializeField] private TMP_Text steps, rank, names, ready, arrow;
        [SerializeField] private Button chests, leagueButton;
        [SerializeField] private GremlinView gremlin;
        [SerializeField] private GameObject[] chestIcons;
        private WalkingUpdate current;
        private float elapsed, duration;

        public void Wire(System.Action home, System.Action league)
        {
            chests.onClick.AddListener(() => home());
            leagueButton.onClick.AddListener(() => league());
        }

        public void Show(WalkingUpdate update, GameServices owner)
        {
            if (current == update && gameObject.activeSelf) return;
            current = update;
            duration = owner.Rules.pivot.leagueRevealSeconds;
            elapsed = 0;
            rank.text = update.Before == 0 ? Ordinal(update.After) : $"{Ordinal(update.Before)} to {Ordinal(update.After)}";
            int delta = LeagueEngine.RankDelta(update.Before, update.After);
            arrow.text = delta > 0 ? "↑" : delta < 0 ? "↓" : "→";
            names.text = string.Join(" · ", update.Names);
            for (int i = 0; i < chestIcons.Length; i++) chestIcons[i].SetActive((update.ReadyMask & (1 << i)) != 0);
            ready.gameObject.SetActive(update.ReadyMask != 0);
            gremlin.SetMiniLook(update.Player, owner.Session.Items);
            gameObject.SetActive(true);
            Render();
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            Render();
        }

        private void Render()
        {
            if (current == null) return;
            float t = Mathf.Clamp01(elapsed / duration);
            steps.text = $"+{LobbyView.Number(t >= 1 ? current.Steps : (long)(current.Steps * t))} steps";
            arrow.rectTransform.localScale = Vector3.one * (.75f + Mathf.Sin(t * Mathf.PI) * .4f + .25f * t);
        }

        private static string Ordinal(int rank)
        {
            if (rank <= 0) return "Unranked";
            if (rank % 100 is 11 or 12 or 13) return rank + "th";
            return rank + ((rank % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });
        }
    }
}
