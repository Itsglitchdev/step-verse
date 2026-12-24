using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Collects a new traveler's ticket or resumes the remembered profile on launch.</summary>
    public sealed class NextStopWelcomeView : MonoBehaviour
    {
        private const string TicketKey = "TheNextStop.Welcome";
        private const string PreviewTicketKey = TicketKey + ".Preview";
        private const string AuthAppName = "TheNextStopWelcome";
        private const int NoPronouns = -1;

        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private Button[] pronounButtons;
        [SerializeField] private Sprite[] travelerPortraits;
        [SerializeField] private Image portrait;
        [SerializeField] private Button startEpisode;
        [SerializeField] private TMP_Text status, actionLabel;
        [SerializeField] private Color selected, unselected, selectedText, unselectedText;
        [SerializeField] private NextStopJourneyView journey;
        private int pronouns = NoPronouns;
        private bool busy;
        private bool localPreview;
        private Ticket saved;
        private static Task<FirebaseAuth> authInitialization;

        [Serializable]
        private sealed class Ticket
        {
            public string playerName;
            public string anonymousUid;
            public string tag;
            public bool tagReserved;
            public int pronouns = NoPronouns;
        }

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            localPreview = Application.isBatchMode || Array.Exists(args, arg => arg == "-next-stop-preview");

            for (int i = 0; i < pronounButtons.Length; i++)
            {
                int choice = i;
                pronounButtons[i].onClick.AddListener(() => SelectPronouns(choice));
            }
            nameField.onValueChanged.AddListener(_ => Refresh());
            nameField.onSubmit.AddListener(_ => BeginJourney());
            startEpisode.onClick.AddListener(BeginJourney);
            saved = LoadTicket();
            if (saved == null && Application.isEditor && !Application.isBatchMode &&
                !Array.Exists(args, arg => arg == "-next-stop-preview" || arg == "-next-stop-live"))
            {
                localPreview = !localPreview;
                saved = LoadTicket();
                if (saved == null) localPreview = !localPreview;
            }
            if (saved != null)
            {
                nameField.SetTextWithoutNotify(saved.playerName);
                pronouns = saved.pronouns;
                busy = true;
                actionLabel.text = "Welcome back";
            }
            Refresh();
        }

        private async void Start()
        {
            if (saved == null) return;
            if (localPreview)
            {
                OpenJourney(saved);
                return;
            }

            status.text = "Restoring your ticket…";
            try
            {
                var restore = RestoreSession(saved);
                if (await Task.WhenAny(restore, Task.Delay(TimeSpan.FromSeconds(8))) != restore)
                {
                    _ = restore.ContinueWith(task => { var ignored = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                    if (this != null) OpenJourney(saved, offline: true);
                    return;
                }
                bool authenticated = await restore;
                if (authenticated) await TryReserveTag(saved);
                if (this != null) OpenJourney(saved, offline: !authenticated);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"The Next Stop ticket restore unavailable ({error.GetBaseException().GetType().Name}).");
                if (this != null) OpenJourney(saved, offline: true);
            }
        }

        private Ticket LoadTicket()
        {
            var ticket = JsonUtility.FromJson<Ticket>(PlayerPrefs.GetString(localPreview ? PreviewTicketKey : TicketKey, "{}"));
            if (ticket == null || string.IsNullOrWhiteSpace(ticket.playerName) ||
                ticket.pronouns < 0 || ticket.pronouns >= travelerPortraits.Length ||
                (!localPreview && string.IsNullOrEmpty(ticket.anonymousUid)))
                return null;
            return ticket;
        }

        private void SelectPronouns(int choice)
        {
            if (busy) return;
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
            var ticket = new Ticket { playerName = nameField.text.Trim(), pronouns = pronouns };
            Refresh();
            try
            {
                if (!localPreview) ticket.anonymousUid = await SignInAnonymously();
                if (this == null) return;

                SaveTicket(ticket);
                if (!localPreview) await TryReserveTag(ticket);
                OpenJourney(ticket);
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

        private void SaveTicket(Ticket ticket)
        {
            if (string.IsNullOrEmpty(ticket.tag))
                ticket.tag = JourneyIdentity.Candidate(ticket.playerName,
                    localPreview ? "preview-" + ticket.pronouns : ticket.anonymousUid);
            PlayerPrefs.SetString(localPreview ? PreviewTicketKey : TicketKey, JsonUtility.ToJson(ticket));
            PlayerPrefs.Save();
        }

        private async Task TryReserveTag(Ticket ticket)
        {
            if (ticket.tagReserved) return;
            SaveTicket(ticket);
            try
            {
                var auth = await GetAuth();
                var reservation = JourneyHandleReservation.Reserve(auth, ticket.playerName, ticket.anonymousUid, ticket.tag);
                if (await Task.WhenAny(reservation, Task.Delay(TimeSpan.FromSeconds(6))) != reservation)
                {
                    _ = reservation.ContinueWith(task => { var ignored = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                    return;
                }
                ticket.tag = await reservation;
                ticket.tagReserved = true;
                SaveTicket(ticket);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"The Next Stop handle reservation unavailable ({error.GetBaseException().GetType().Name}).");
            }
        }

        private void OpenJourney(Ticket ticket, bool offline = false)
        {
            SaveTicket(ticket);
            status.text = localPreview ? "Preview ticket ready." : "Ticket ready.";
            actionLabel.text = "Ticket ready";
            if (journey != null) journey.Open(ticket.playerName, ticket.pronouns, ticket.anonymousUid, localPreview, offline, ticket.tag, ticket.tagReserved);
        }

        internal static void ForgetCurrentTicket()
        {
            PlayerPrefs.DeleteKey(TicketKey);
            PlayerPrefs.DeleteKey(PreviewTicketKey);
            PlayerPrefs.DeleteKey("TheNextStop.EditorCloudAccount");
            PlayerPrefs.Save();
        }

        internal static void RememberAccount(string name, int choice, string uid, string tag, bool reserved)
        {
            var ticket = new Ticket { playerName = name, pronouns = choice, anonymousUid = uid, tag = tag, tagReserved = reserved };
            PlayerPrefs.SetString(TicketKey, JsonUtility.ToJson(ticket));
            if (Application.isEditor) PlayerPrefs.SetInt("TheNextStop.EditorCloudAccount", 1);
            PlayerPrefs.Save();
        }

        private static async Task<bool> RestoreSession(Ticket ticket)
        {
            var auth = await GetAuth();
            if (auth.CurrentUser?.UserId != ticket.anonymousUid) return false;
            await auth.CurrentUser.TokenAsync(false);
            return auth.CurrentUser?.UserId == ticket.anonymousUid;
        }

        private static async Task<string> SignInAnonymously()
        {
            var auth = await GetAuth();
            var user = auth.CurrentUser;
            if (user == null) user = (await auth.SignInAnonymouslyAsync()).User;
            if (user == null) throw new InvalidOperationException("Firebase did not return an anonymous user.");
            return user.UserId;
        }

        internal static async Task<FirebaseAuth> InitializeAuth()
        {
            var dependencies = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (dependencies != DependencyStatus.Available)
                throw new InvalidOperationException("Firebase dependencies are unavailable.");
            var app = FirebaseApp.GetInstance(AuthAppName) ?? FirebaseApp.Create(FirebaseApp.DefaultInstance.Options, AuthAppName);
            return FirebaseAuth.GetAuth(app);
        }

        internal static async Task<FirebaseAuth> GetAuth()
        {
            authInitialization ??= InitializeAuth();
            try { return await authInitialization; }
            catch { authInitialization = null; throw; }
        }
    }
}

