using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class SquadView : MonoBehaviour
    {
        [SerializeField] private Button create, join, leave, close;
        [SerializeField] private TMP_InputField code;
        [SerializeField] private TMP_Text summary, memberPrefab;
        [SerializeField] private RectTransform goalFill, memberRoot;
        [SerializeField] private GameObject joinControls, memberControls;
        private readonly List<TMP_Text> rows = new();
        private GameServices services;
        private bool busy;

        public void Bind(GameServices owner)
        {
            services = owner;
            create.onClick.AddListener(() => Run(owner.Social.CreateSquad));
            join.onClick.AddListener(() => Run(() => owner.Social.JoinSquad(code.text)));
            leave.onClick.AddListener(() => Run(owner.Social.LeaveSquad));
            close.onClick.AddListener(Close);
        }

        public void Open()
        {
            code.text = "";
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close() => gameObject.SetActive(false);

        public void Refresh()
        {
            if (!gameObject.activeSelf)
                return;
            var social = services.Social;
            bool joined = !string.IsNullOrEmpty(social.Squad);
            joinControls.SetActive(!joined);
            memberControls.SetActive(joined);
            if (!joined)
            {
                summary.text = "Create a squad or join with a four-letter code.";
                return;
            }

            int target = services.Rules.squadStepsPerMember * social.MemberCount;
            goalFill.anchorMax = new Vector2(target > 0 ? Mathf.Clamp01((float)social.SquadSteps / target) : 0, 1);
            summary.text = $"Code: {social.Squad}\n{LobbyView.Number(social.SquadSteps)} / {LobbyView.Number(target)} steps";
            int i = 0;
            foreach (var member in social.Members)
            {
                if (i == rows.Count)
                    rows.Add(Instantiate(memberPrefab, memberRoot, false));
                string name = social.Leaderboard[member.Uid]["handle"].Text;
                rows[i].gameObject.SetActive(true);
                rows[i++].text = $"{(name.Length > 0 ? name : member.Uid == social.Uid ? "You" : "Squad member")}  {LobbyView.Number(member.Steps)}";
            }
            for (; i < rows.Count; i++)
                rows[i].gameObject.SetActive(false);
        }

        private async void Run(Func<Task> action)
        {
            if (busy)
                return;
            busy = true;
            try
            {
                await action();
                if (this != null && gameObject.activeSelf)
                {
                    code.text = "";
                    Refresh();
                }
            }
            catch (Exception error)
            {
                if (this != null && gameObject.activeSelf)
                    summary.text = error.GetBaseException().Message;
            }
            finally
            {
                busy = false;
            }
        }
    }
}
