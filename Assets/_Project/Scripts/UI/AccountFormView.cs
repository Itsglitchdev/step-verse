using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Shows the authored email/password form and clears the password after submission.</summary>
    public sealed class AccountFormView : MonoBehaviour
    {
        [SerializeField] private Button submit, close, forgotPassword;
        [SerializeField] private TMP_InputField email, password, confirmation;
        [SerializeField] private TMP_Text status;
        private Func<string, string, Task<bool>> action;
        private string successMessage, errorMessage, pendingMessage;
        private bool busy;
        private Action dismissed;
        private Func<string, Task> reset;
        private bool needsRestoreConfirmation;
        private string confirmedEmail, confirmMessage;

        private void Awake()
        {
            submit.onClick.AddListener(Submit);
            if (forgotPassword != null) forgotPassword.onClick.AddListener(ResetPassword);
            close.onClick.AddListener(() =>
            {
                gameObject.SetActive(false);
                dismissed?.Invoke();
            });
        }

        public void Open(Func<string, string, Task<bool>> operation, string success, string error, string pending = "", Action onDismissed = null, string initial = "", Func<string, Task> resetPassword = null, bool confirmRestore = false, string confirmationMessage = "This replaces the open journey. Tap Restore again to confirm.")
        {
            action = operation;
            reset = resetPassword;
            needsRestoreConfirmation = confirmRestore;
            confirmMessage = confirmationMessage;
            confirmedEmail = null;
            if (forgotPassword != null) forgotPassword.gameObject.SetActive(reset != null);
            dismissed = onDismissed;
            successMessage = success;
            errorMessage = error;
            pendingMessage = pending;
            status.text = initial;
            ClearPasswordFields();
            submit.interactable = close.interactable = true;
            SetFieldsInteractable(true);
            gameObject.SetActive(true);
        }

        private async void ResetPassword()
        {
            if (busy || reset == null) return;
            string address = email.text.Trim();
            if (!address.Contains("@"))
            {
                status.text = "Enter your email first.";
                return;
            }
            busy = true;
            close.interactable = false;
            try
            {
                await reset(address);
                status.text = "If this email is registered, check your inbox.";
            }
            catch { status.text = "Could not request a reset. Try again."; }
            finally
            {
                busy = false;
                if (this != null) close.interactable = true;
            }
        }

        private async void Submit()
        {
            if (busy || action == null) return;
            string address = email.text.Trim();
            string secret = password.text;
            if (confirmation != null && !string.Equals(secret, confirmation.text, StringComparison.Ordinal))
            {
                status.text = "Passwords do not match.";
                confirmation.Select();
                return;
            }

            if (!address.Contains("@") || secret.Length < 6)
            {
                status.text = "Enter an email and a password of at least 6 characters.";
                return;
            }

            if (needsRestoreConfirmation && !string.Equals(confirmedEmail, address, StringComparison.OrdinalIgnoreCase))
            {
                confirmedEmail = address;
                status.text = confirmMessage;
                return;
            }
            ClearPasswordFields();

            busy = true;
            submit.interactable = close.interactable = false;
            SetFieldsInteractable(false);
            status.text = "Please wait…";
            try
            {
                bool complete = await action(address, secret);
                if (this != null) status.text = complete ? successMessage : pendingMessage;
            }
            catch (Exception)
            {
                if (this != null) status.text = errorMessage;
            }
            finally
            {
                busy = false;
                if (this != null)
                {
                    close.interactable = true;
                    bool canRetry = status.text != successMessage;
                    submit.interactable = canRetry;
                    SetFieldsInteractable(canRetry);
                }
            }
        }

        private void SetFieldsInteractable(bool enabled)
        {
            email.interactable = password.interactable = enabled;
            if (confirmation != null) confirmation.interactable = enabled;
        }

        private void ClearPasswordFields()
        {
            password.text = "";
            if (confirmation != null) confirmation.text = "";
        }

        private void OnDisable() => ClearPasswordFields();
    }
}

