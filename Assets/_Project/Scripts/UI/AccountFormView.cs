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
        [SerializeField] private Button submit, close;
        [SerializeField] private TMP_InputField email, password, confirmation;
        [SerializeField] private TMP_Text status;
        private Func<string, string, Task<bool>> action;
        private string successMessage, errorMessage, pendingMessage;
        private bool busy;
        private Action dismissed;

        private void Awake()
        {
            submit.onClick.AddListener(Submit);
            close.onClick.AddListener(() =>
            {
                gameObject.SetActive(false);
                dismissed?.Invoke();
            });
        }

        public void Open(Func<string, string, Task<bool>> operation, string success, string error, string pending = "", Action onDismissed = null)
        {
            action = operation;
            dismissed = onDismissed;
            successMessage = success;
            errorMessage = error;
            pendingMessage = pending;
            status.text = "";
            ClearPasswordFields();
            submit.interactable = close.interactable = true;
            SetFieldsInteractable(true);
            gameObject.SetActive(true);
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
            ClearPasswordFields();
            if (!address.Contains("@") || secret.Length < 6)
            {
                status.text = "Enter an email and a password of at least 6 characters.";
                return;
            }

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

