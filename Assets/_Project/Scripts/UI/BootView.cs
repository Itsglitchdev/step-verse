using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class BootView : MonoBehaviour
    {
        [SerializeField] private GameServices services;
        [SerializeField] private TMP_InputField handleInput;
        [SerializeField] private Button enter;
        [SerializeField] private TMP_Text status;
        [SerializeField] private ConnectionChipView connection;
        private string profile;
        private bool useMock;

        private void Awake()
        {
            const string prefix = "-profile=";
            string[] args = Environment.GetCommandLineArgs();
            profile = args.FirstOrDefault(arg => arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            handleInput.text = profile != null ? profile.Substring(prefix.Length) : PlayerPrefs.GetString(GameServices.HandleKey);
            connection.SetState(Application.isBatchMode || Array.Exists(args, a => a == "-stepverse-mock"), true);
            enter.onClick.AddListener(Enter);
        }

        private void Start()
        {
            if (!FirebaseStartupTrace.AutoLogin)
                return;
            Application.runInBackground = true;
            if (profile == null)
            {
                status.text = "Autologin needs -profile=<handle>.";
                FirebaseStartupTrace.Phase("autologin: missing -profile");
                return;
            }
            FirebaseStartupTrace.Phase($"autologin: Boot invoking Enter lobby; probe={FirebaseStartupTrace.Probe ?? "full"}");
            enter.onClick.Invoke();
        }

        private async void Enter()
        {
            string handle = handleInput.text.Trim();
            if ((handle.Length < 3 && !(profile != null && handle.Length >= 1)) ||
                !handle.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'))
            {
                status.text = "Use 3–12 letters, digits, dashes or underscores.";
                return;
            }

            enter.interactable = false;
            status.text = "Signing in...";
            try
            {
                if (FirebaseStartupTrace.Probe == "dependencies")
                {
                    await FirebaseBackend.Initialize(dependenciesOnly: true);
                    await FirebaseStartupTrace.CompleteProbe("dependencies");
                    return;
                }
                await services.SignIn(handle, useMock);
                if (this == null)
                    return;
                if (FirebaseStartupTrace.Probe == "auth")
                {
                    await FirebaseStartupTrace.CompleteProbe("auth");
                    return;
                }
                connection.SetState(services.Backend.IsMock, services.Backend.Connected);
                FirebaseStartupTrace.Phase("Boot: loading Lobby");
                SceneManager.LoadScene("Lobby");
            }
            catch (Exception error)
            {
                if (this == null)
                    return;
                FirebaseStartupTrace.Failure("Boot sign-in", error);
                useMock = error is FirebaseStartupException;
                status.text = useMock
                    ? error.Message + "\nSelect Enter lobby again to continue in MOCK."
                    : error.GetBaseException().Message;
                enter.interactable = true;
                if (FirebaseStartupTrace.Probe != null)
                    await FirebaseStartupTrace.CompleteProbe(FirebaseStartupTrace.Probe, 2);
            }
        }
    }
}
