using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Runs The Next Stop's name and traveler selection before issuing a player ticket.</summary>
    public sealed class NextStopWelcomeView : MonoBehaviour
    {
        private const string TicketKey = "TheNextStop.Welcome";
        private const string AuthAppName = "TheNextStopWelcome";
        private const int NoPronouns = -1;

        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private Button[] pronounButtons;
        [SerializeField] private Sprite[] travelerPortraits;
        [SerializeField] private Image portrait;
        [SerializeField] private Button startEpisode;
        [SerializeField] private TMP_Text status, actionLabel;
        [SerializeField] private Color selected, unselected, selectedText, unselectedText;
        private int pronouns = NoPronouns;
        private bool busy;
        private static Task<FirebaseAuth> authInitialization;

        [Serializable]
        private sealed class Ticket
        {
            public string playerName;
            public string anonymousUid;
            public int pronouns = NoPronouns;
        }

        private void Awake()
        {
            for (int i = 0; i < pronounButtons.Length; i++)
            {
                int choice = i;
                pronounButtons[i].onClick.AddListener(() => SelectPronouns(choice));
            }
            nameField.onValueChanged.AddListener(_ => Refresh());
            nameField.onSubmit.AddListener(_ => BeginJourney());
            startEpisode.onClick.AddListener(BeginJourney);
            var saved = JsonUtility.FromJson<Ticket>(PlayerPrefs.GetString(TicketKey, "{}"));
            if (saved != null && !string.IsNullOrWhiteSpace(saved.playerName))
            {
                nameField.SetTextWithoutNotify(saved.playerName);
                if (saved.pronouns >= 0 && saved.pronouns < travelerPortraits.Length)
                    pronouns = saved.pronouns;
            }
            Refresh();
        }

        private void SelectPronouns(int choice)
        {
            pronouns = choice;
            status.text = "";
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < pronounButtons.Length; i++)
            {
                bool active = i == pronouns;
                var button = pronounButtons[i];
                button.image.color = active ? selected : unselected;
                button.GetComponentInChildren<TMP_Text>().color = active ? selectedText : unselectedText;
                button.interactable = !busy;
            }
            portrait.sprite = travelerPortraits[pronouns == NoPronouns ? 0 : pronouns];
            nameField.interactable = !busy;
            startEpisode.interactable = !busy && pronouns != NoPronouns && !string.IsNullOrWhiteSpace(nameField.text);
        }

        private async void BeginJourney()
        {
            if (!startEpisode.interactable) return;
            busy = true;
            status.text = "";
            actionLabel.text = "Getting your ticket…";

            string[] args = Environment.GetCommandLineArgs();
            bool localPreview = Application.isBatchMode || Array.Exists(args, arg => arg == "-next-stop-preview") ||
                (Application.isEditor && !Array.Exists(args, arg => arg == "-next-stop-live"));
            var ticket = new Ticket { playerName = nameField.text.Trim(), pronouns = pronouns };
            Refresh();
            try
            {
                if (!localPreview) ticket.anonymousUid = await SignInAnonymously();
                if (this == null) return;
                if (!localPreview)
                {
                    PlayerPrefs.SetString(TicketKey, JsonUtility.ToJson(ticket));
                    PlayerPrefs.Save();
                }
                status.text = localPreview ? "Preview ticket ready." : "Ticket ready. Next stop: The Corner Store.";
                actionLabel.text = "Ticket ready";
            }
            catch (Exception error)
            {
                if (this == null) return;
                Debug.LogWarning($"The Next Stop anonymous sign-in could not complete ({error.GetBaseException().GetType().Name}).");
                status.text = "Couldn’t get your ticket. Check your connection and try again.";
                actionLabel.text = "Start Journey";
                busy = false;
                Refresh();
            }
        }

        private static async Task<string> SignInAnonymously()
        {
            authInitialization ??= InitializeAuth();
            FirebaseAuth auth;
            try { auth = await authInitialization; }
            catch { authInitialization = null; throw; }

            var user = auth.CurrentUser;
            if (user == null || !user.IsAnonymous)
                user = (await auth.SignInAnonymouslyAsync()).User;
            if (user == null) throw new InvalidOperationException("Firebase did not return an anonymous user.");
            return user.UserId;
        }

        private static async Task<FirebaseAuth> InitializeAuth()
        {
            var dependencies = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (dependencies != DependencyStatus.Available)
                throw new InvalidOperationException("Firebase dependencies are unavailable.");
            var app = FirebaseApp.GetInstance(AuthAppName) ?? FirebaseApp.Create(FirebaseApp.DefaultInstance.Options, AuthAppName);
            return FirebaseAuth.GetAuth(app);
        }
    }
}

