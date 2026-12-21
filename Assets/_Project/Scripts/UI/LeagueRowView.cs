using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class LeagueRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text rank, player, steps, badge, zone;
        [SerializeField] private Image background, band, online;
        [SerializeField] private GremlinView gremlin;
        [SerializeField] private Color normal, own, promotion, demotion, top;

        public void Set(LeagueEntry row, int position, bool mine, int tier, PivotConfig config,
            IReadOnlyList<ItemDefinition> items)
        {
            rank.text = position.ToString();
            player.text = string.IsNullOrEmpty(row.title) ? HandleFormatter.Rich(row.handle) : $"{HandleFormatter.Rich(row.handle)} · {row.title}";
            steps.text = LobbyView.Number(row.steps);
            badge.text = row.sim ? "SIM" : mine ? row.source == "simulated" ? "YOU · FLASK" : "YOU · ✓"
                : row.source == "simulated" ? "FLASK" : "✓";
            online.enabled = !row.sim && row.online;
            background.color = mine ? own : normal;
            bool high = position <= config.promoteTop;
            bool low = position > config.groupSize - config.demoteBottom && tier > 1;
            bool topTier = tier == config.tierNames.Length;
            band.enabled = high || low;
            band.color = high ? (topTier ? top : promotion) : demotion;
            zone.text = position == 1 ? topTier ? "TOP TIER" : "PROMOTION ZONE" :
                position == config.groupSize - config.demoteBottom + 1 && low ? "DEMOTION ZONE" : "";
            gremlin.SetMiniLook(row, items);
        }
    }
}
