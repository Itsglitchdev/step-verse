using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class MissionsView : MonoBehaviour
    {
        [SerializeField] private Button close;
        [SerializeField] private TMP_Text summary, note;

        private void Awake() => close.onClick.AddListener(() => gameObject.SetActive(false));

        public void Open(RuleSet rules, string dayKey, bool squad)
        {
            var daily = rules.missions.ToArray();
            var random = new System.Random(int.Parse(dayKey.Replace("-", ""), CultureInfo.InvariantCulture));
            for (int i = daily.Length - 1; i > 0; i--)
            {
                int index = random.Next(i + 1);
                (daily[i], daily[index]) = (daily[index], daily[i]);
            }

            summary.text = string.Join("\n\n", daily.Take(rules.missionCount).Select(m =>
                $"{m.name}   +{m.ink} ink\n{m.description} · {LobbyView.Number(m.target)}"));
            note.text = squad ? "Squad preview" : "Solo preview";
            gameObject.SetActive(true);
        }
    }
}
