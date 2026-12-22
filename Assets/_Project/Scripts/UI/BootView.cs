using System;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class BootView : MonoBehaviour
    {
        [SerializeField] private GameServices services;
        [SerializeField] private UiTheme theme;
        [SerializeField] private TMP_InputField handleInput;
        [SerializeField] private Button enter, retry;
        [SerializeField] private GameObject welcome, splash;
        [SerializeField] private TMP_Text status, preview, enterLabel;
        [SerializeField] private RectTransform gremlin;
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private TMP_Text mockMode;
        [SerializeField] private AccountFormView accountForm;
        private GuestIdentity guest;
        private WelcomeFlow flow;
        private bool busy, valid;
        private int color;
        private float bounce;
        private Vector2 gremlinRest;
        private string continueLabel;

        private void OnEnable()
        {
            handleInput.onValueChanged.AddListener(Validate);
            handleInput.onSubmit.AddListener(Submit);
            enter.onClick.AddListener(Enter);
            retry.onClick.AddListener(Enter);
        }

        private void OnDisable()
        {
            handleInput.onValueChanged.RemoveListener(Validate);
            handleInput.onSubmit.RemoveListener(Submit);
            enter.onClick.RemoveListener(Enter);
            retry.onClick.RemoveListener(Enter);
        }

        private void Start()
        {
            ProfilePalette.SetTheme(theme);
            guest = GuestStore.LoadOrCreate();
            flow = new WelcomeFlow(guest.Returning);
            color = guest.Color;
            gremlinRest = gremlin.anchoredPosition;
            continueLabel = enterLabel.text;
            bool mock = Application.isBatchMode && !FirebaseStartupTrace.AutoLogin ||
                Environment.GetCommandLineArgs().Contains("-stepverse-mock");
            if (mockMode != null) mockMode.gameObject.SetActive(mock);
            welcome.SetActive(!guest.Returning);
            splash.SetActive(guest.Returning);
            Debug.Log($"STEPVERSE_WELCOME mode={(guest.Returning ? "returning" : "fresh")}");
            if (guest.Returning) { Enter(); return; }
            string suggestion = GuestStore.Profile ?? guest.LegacyName;
            if (!string.IsNullOrEmpty(suggestion) && suggestion.Length < services.Rules.pivot.welcomeMinName)
                suggestion = "Guest " + suggestion;
            handleInput.text = suggestion ?? "";
            Validate(handleInput.text);
            if (FirebaseStartupTrace.AutoLogin) Enter();
        }

        private void Validate(string value)
        {
            if (guest == null || busy) return;
            flow.Validate();
            var rules = services.Rules.pivot;
            var result = NameValidator.Validate(value, rules.welcomeMinName, rules.welcomeMaxName, rules.welcomeBlocked);
            if (result.Valid && !valid) bounce = theme.FadeSeconds;
            valid = result.Valid;
            enter.interactable = valid;
            if (valid)
                preview.text = "You'll be " + HandleFormatter.Rich(HandleFormatter.Plain(result.Name,
                    TagGenerator.Candidates(guest.Key, TagGenerator.Normalize(result.Name), 1).First()));
            else preview.text = "";
            status.text = string.IsNullOrEmpty(value) || valid ? "" : result.Message;
        }

        private void Submit(string _) => Enter();

        private void OpenAccount()
        {
            if (busy || accountForm == null) return;
            accountForm.Open(async (email, password) =>
            {
                await services.SignInLinkedAccount(email, password);
                if (this != null) SceneManager.LoadScene("Home");
                return true;
            }, "Signed in.", "Sign-in failed. Check your email, password and connection.", onDismissed: ContinueOffline);
        }

        private async void ContinueOffline()
        {
            try
            {
                await services.UseOfflineGuest(guest);
                if (this != null) SceneManager.LoadScene("Home");
            }
            catch (Exception error)
            {
                if (this == null) return;
                welcome.SetActive(true);
                status.text = error.GetBaseException().Message;
                retry.gameObject.SetActive(true);
            }
        }

        private async void Enter()
        {
            if (busy || guest == null || (!guest.Returning && !valid)) return;
            busy = true;
            enter.interactable = false;
            retry.gameObject.SetActive(false);
            enterLabel.text = "Signing in...";
            status.text = "";
            flow.SignIn();
            try
            {
                string name = guest.Returning ? guest.Name : handleInput.text.Trim();
                var signIn = services.SignIn(guest, name, color);
                if (guest.Returning && await Task.WhenAny(signIn, Task.Delay(TimeSpan.FromSeconds(services.Rules.pivot.welcomeTimeout))) != signIn)
                {
                    _ = signIn.ContinueWith(task => { var ignored = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                    await services.UseOfflineGuest(guest);
                }
                else await signIn;
                if (this == null) return;
                preview.text = "You'll be " + HandleFormatter.Rich(guest.Handle);
                flow.Complete();
                bounce = theme.FadeSeconds;
                float start = Time.unscaledTime;
                while (this != null && Time.unscaledTime - start < theme.FadeSeconds)
                {
                    fade.alpha = 1 - Mathf.Clamp01((Time.unscaledTime - start) / theme.FadeSeconds);
                    await Task.Yield();
                }
                if (this != null) SceneManager.LoadScene("Home");
            }
            catch (Exception error)
            {
                if (this == null) return;
                if (error is LinkedAccountSignInRequired && accountForm != null)
                {
                    busy = false;
                    splash.SetActive(false);
                    OpenAccount();
                    return;
                }
                                if (guest.Returning)
                {
                    await services.UseOfflineGuest(guest);
                    SceneManager.LoadScene("Home");
                    return;
                }
                flow.Fail();
                status.text = error.GetBaseException().Message;
                FirebaseStartupTrace.Failure("guest sign-in", error);
                retry.gameObject.SetActive(true);
                enterLabel.text = continueLabel;
                busy = false;
                enter.interactable = valid;
            }
        }

        private void Update()
        {
            bounce = Mathf.Max(0, bounce - Time.unscaledDeltaTime);
            float height = Mathf.Sin(Time.unscaledTime * services.Rules.pivot.worldPulseRate) * services.Rules.pivot.gremlinBob;
            if (bounce > 0) height += Mathf.Sin(bounce / theme.FadeSeconds * Mathf.PI) * services.Rules.pivot.gremlinJump;
            gremlin.anchoredPosition = gremlinRest + Vector2.up * height;
        }
    }
}