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
        [SerializeField] private Toggle real, mute;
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
            mute.onValueChanged.AddListener(muted =>
            {
                services.Session.State.audioMuted = muted;
                services.Session.SaveLocal();
                services.Audio.SetMuted(muted);
            });
            selection.Changed += Refresh;
            Refresh();
            if (selection.AutoExplain) explainer.SetActive(true);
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
            currentSource.color = source.color;
            real.gameObject.SetActive(selection.IsAndroid);
            real.SetIsOnWithoutNotify(physical);
            mute.SetIsOnWithoutNotify(services.Session.State.audioMuted);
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
