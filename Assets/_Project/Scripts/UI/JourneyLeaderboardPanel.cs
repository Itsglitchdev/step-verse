using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class JourneyLeaderboardPanel : MonoBehaviour
    {
        public const int Limit = 20;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Row[] rows;
        [SerializeField] private Row ownRow;
        [SerializeField] private GameObject ownSection;

        public void Show(IReadOnlyList<LeagueEntry> ordered, int ownRank, string message)
        {
            status.text = string.IsNullOrEmpty(message) ? "Top 20" : "Top 20 · " + message;
            int visible = Mathf.Min(rows.Length, ordered.Count);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].background.gameObject.SetActive(i < visible);
                if (i < visible) rows[i].Fill(ordered[i], i + 1, i + 1 == ownRank);
            }

            ownSection.SetActive(ownRank > Limit && ownRank <= ordered.Count);
            if (ownSection.activeSelf) ownRow.Fill(ordered[ownRank - 1], ownRank, true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }

        [Serializable]
        private sealed class Row
        {
            public Image background;
            public TMP_Text rank, handle, steps, marker;
            public Image medal;

            public void Fill(LeagueEntry entry, int position, bool isOwn)
            {
                background.color = isOwn ? new Color(.06f, .25f, .29f) : Color.clear;
                rank.text = position.ToString();
                handle.text = entry.handle;
                steps.text = JourneyIdentity.Compact(entry.steps);
                marker.text = isOwn ? "YOU" : "";
                medal.gameObject.SetActive(position <= 3);
                if (position <= 3)
                    medal.color = position == 1 ? new Color(1f, .68f, .14f) :
                        position == 2 ? new Color(.76f, .82f, .87f) : new Color(.88f, .52f, .28f);
                rank.color = position <= 3 ? new Color(.12f, .07f, .18f) : new Color(1f, .94f, .80f);
            }
        }
    }
}
