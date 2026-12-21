using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class LeaderboardView : MonoBehaviour
    {
        [SerializeField] private Button today, squads, close;
        [SerializeField] private TMP_Text rowPrefab;
        [SerializeField] private TMP_Text ownRow;
        [SerializeField] private RectTransform rowsRoot;
        private readonly List<TMP_Text> rows = new();
        private SocialSession social;
        private bool showingSquads;

        public void Bind(GameServices owner)
        {
            social = owner.Social;
            today.onClick.AddListener(() => ShowTab(false));
            squads.onClick.AddListener(() => ShowTab(true));
            close.onClick.AddListener(Close);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            ShowTab(false);
        }

        public void Close() => gameObject.SetActive(false);

        private void ShowTab(bool isSquads)
        {
            showingSquads = isSquads;
            Refresh();
        }

        public void Refresh()
        {
            if (!gameObject.activeSelf)
                return;

            ownRow.gameObject.SetActive(!showingSquads);
            if (showingSquads)
            {
                var totals = social.SquadTotals.Children.Select(p => (p.Key, Total: new DataNode(p.Value).Children
                    .Sum(member => new DataNode(member.Value).Number))).OrderByDescending(p => p.Total).Take(20);
                Render(totals.Select((row, i) => $"{i + 1}. {row.Key}   {LobbyView.Number(row.Total)}"));
                return;
            }

            var daily = social.Leaderboard.Children.OrderByDescending(p => new DataNode(p.Value)["steps"].Number)
                .ThenBy(p => p.Key, StringComparer.Ordinal);
            ownRow.text = social.OwnRow.Exists ? Format(social.Uid, social.OwnRow, "You") : "You · …";
            Render(daily.Select((row, i) => Format(row.Key, new DataNode(row.Value), (i + 1).ToString())));
        }

        private void Render(IEnumerable<string> values)
        {
            int i = 0;
            foreach (string value in values)
            {
                if (i == rows.Count)
                    rows.Add(Instantiate(rowPrefab, rowsRoot, false));
                rows[i].gameObject.SetActive(true);
                rows[i++].text = value;
            }

            for (; i < rows.Count; i++)
                rows[i].gameObject.SetActive(false);
        }

        private string Format(string uid, DataNode row, string rank)
        {
            string online = social.Presence[uid]["online"].True ? "●" : "○";
            string source = row["source"].Text == "simulated" ? "SIMULATED" : "VERIFIED";
            return $"{rank}. {online} {HandleFormatter.Rich(row["handle"].Text)}  LV {row["level"].Number}  {LobbyView.Number(row["steps"].Number)}  {source}";
        }
    }
}
