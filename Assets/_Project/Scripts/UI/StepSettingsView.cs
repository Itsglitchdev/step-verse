using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class StepSettingsView : MonoBehaviour
    {
        [SerializeField] private GameObject settings, explainer;
        [SerializeField] private Button open, close, allow, simulate, banner;
        [SerializeField] private TMP_Text source, currentSource, bannerLabel, playerHandle;
        [SerializeField] private Toggle real, mute, music, vibration;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private Button linkAccount;
        [SerializeField] private TMP_Text linkLabel;
        [SerializeField] private Color settingsTextColor = Color.white;
        [SerializeField] private AccountFormView accountForm;
        [SerializeField] private Color realColor, simulatedColor;
        private GameServices services;
        private AndroidStepSelection selection;

        public void Bind(GameServices owner)
        {
            services = owner;
            if (playerHandle != null) playerHandle.text = HandleFormatter.Rich(owner.Handle);
            selection = owner.AndroidSteps;
            open.onClick.AddListener(() => { settings.SetActive(true); Refresh(); });
            close.onClick.AddListener(() => settings.SetActive(false));
            allow.onClick.AddListener(() => { explainer.SetActive(false); selection.UseReal(); });
            simulate.onClick.AddListener(() => { explainer.SetActive(false); selection.UseSimulated(); });
            banner.onClick.AddListener(EnableReal);
            real.onValueChanged.AddListener(useReal =>
            {
                if (useReal) EnableReal();
                else selection.UseSimulated();
            });
            mute.onValueChanged.AddListener(enabled =>
            {
                services.Session.State.audioMuted = !enabled;
                services.Session.SaveLocal();
                services.Audio.SetMuted(!enabled);
            });
            if (music != null)
            {
                music.onValueChanged.AddListener(enabled =>
                {
                    services.Session.State.musicEnabled = enabled;
                    services.Session.SaveLocal();
                    ApplyMusic();
                });
                ApplyMusic();
                vibration.onValueChanged.AddListener(enabled =>
                {
                    services.Session.State.vibrationMuted = !enabled;
                    services.Session.SaveLocal();
                    if (enabled && Application.isMobilePlatform) Handheld.Vibrate();
                });
                linkAccount.onClick.AddListener(OpenLinkAccount);
            }
            selection.Changed += Refresh;
            Refresh();
            if (selection.AutoExplain) explainer.SetActive(true);
        }

        private void ApplyMusic()
        {
            if (services.Session.State.musicEnabled)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else musicSource.Stop();
        }

        private void OpenLinkAccount()
        {
            if (services.Backend is not FirebaseBackend firebase || services.Guest.Linked) return;
            accountForm.Open(async (email, password) =>
            {
                bool linked = await firebase.LinkGuestAccount(services.Guest, email, password);
                Refresh();
                return linked;
            }, "Account linked. Use this email to sign in.", "Link could not be confirmed. Check your email and connection.",
                "Check your email, verify the address, then enter your password here again.");
        }

        private void EnableReal()
        {
            if (selection.State == StepPermissionState.Explain) explainer.SetActive(true);
            else selection.UseReal();
        }

        private void Refresh()
        {
            bool physical = services.Steps.Source == StepSource.Sensor;
            source.text = physical ? "REAL STEPS" : "SIMULATED";
            source.color = physical ? realColor : simulatedColor;
            currentSource.text = "Current source: " + source.text;
            currentSource.color = settingsTextColor;
            real.gameObject.SetActive(selection.IsAndroid);
            real.SetIsOnWithoutNotify(physical);
            mute.SetIsOnWithoutNotify(!services.Session.State.audioMuted);
            if (music != null)
            {
                music.SetIsOnWithoutNotify(services.Session.State.musicEnabled);
                vibration.SetIsOnWithoutNotify(!services.Session.State.vibrationMuted);
                vibration.interactable = Application.isMobilePlatform;
                bool linked = services.Guest?.Linked == true;
                bool online = services.Backend is FirebaseBackend;
                linkAccount.interactable = online && !linked;
                linkLabel.text = linked ? "Account linked" : online ? "Link account" : "Link account · online only";
            }
            bool noSensor = selection.State == StepPermissionState.NoSensor;
            banner.gameObject.SetActive(selection.IsAndroid && !physical);
            banner.interactable = !noSensor;
            bannerLabel.text = selection.Error ?? (noSensor
                ? "This phone has no step sensor. Using simulated steps."
                : "Real steps are off. Tap to turn on");
        }

        private void OnDestroy()
        {
            if (selection != null) selection.Changed -= Refresh;
        }
    }
}
