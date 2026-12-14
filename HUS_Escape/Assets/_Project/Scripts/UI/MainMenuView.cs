using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    /// <summary>Presents menu availability and emits instance-based user intent.</summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button startButton = null;
        [SerializeField] private Text statusText = null;
        [SerializeField] private EventSystem eventSystem = null;
        [SerializeField] private UITheme theme = null;
        [SerializeField] private Button quitButton = null;
        [SerializeField] private Button continueButton = null;
        [SerializeField] private Button settingsButton = null;
        [SerializeField] private GameObject quitConfirmation = null;
        [SerializeField] private Button confirmQuitButton = null;
        [SerializeField] private Button cancelQuitButton = null;
        [SerializeField] private Text quitMessageText = null;
        private bool available;
        private bool extended, externalModal;
        [SerializeField] private ApplicationPanel application;
        public ApplicationPanel Application => application;
        public event Action ContinueRequested, SettingsRequested;
        public void EnableExtendedCommands() { extended = true; SetState(available, Status); }
        public void SetExternalModal(bool value) { externalModal = value; SetState(available, Status); }
        public void RequestStart() => OnStartClicked();

        /// <summary>Gets whether the scene-owned quit confirmation currently owns menu focus.</summary>
        public bool IsQuitConfirmationOpen => quitConfirmation != null && quitConfirmation.activeSelf;

        /// <summary>Raised once per enabled Start activation, with this view as its source.</summary>
        public event Action<MainMenuView> StartRequested;

        /// <summary>Raised during destruction so the persistent flow can release scene references.</summary>
        public event Action<MainMenuView> Destroying;

        /// <summary>Gets whether a flow has explicitly bound this view.</summary>
        public bool IsBound { get; private set; }

        /// <summary>Gets whether Start can currently emit a request.</summary>
        public bool CanStart => IsBound && available && !externalModal && !IsQuitConfirmationOpen && isActiveAndEnabled && startButton != null && startButton.interactable;

        /// <summary>Gets the current user-facing status text.</summary>
        public string Status => statusText != null ? statusText.text : string.Empty;

        private void Awake()
        {
            IsBound = false;
            if (quitConfirmation != null) quitConfirmation.SetActive(false);
            if (theme != null)
            {
                theme.Apply(startButton); theme.Apply(quitButton);
                theme.Apply(continueButton); theme.Apply(settingsButton);
                theme.Apply(confirmQuitButton, true); theme.Apply(cancelQuitButton);
            }
            if (continueButton != null) continueButton.interactable = false;
            if (settingsButton != null) settingsButton.interactable = false;
            SetState(false, string.Empty);
        }

        private void OnEnable()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(OnStartClicked);
                startButton.onClick.AddListener(OnStartClicked);
                startButton.interactable = IsBound && available && !externalModal && !IsQuitConfirmationOpen;
            }
            Listen(quitButton, OpenQuitConfirmation);
            Listen(confirmQuitButton, ConfirmQuit);
            Listen(cancelQuitButton, CancelQuit);
            Listen(continueButton, OnContinue);
            Listen(settingsButton, OnSettings);
        }

        /// <summary>Marks this view as owned by a flow, initially with Start disabled.</summary>
        public void Bind()
        {
            IsBound = true;
            SetState(false, string.Empty);
        }

        /// <summary>Releases ownership and disables all Start requests.</summary>
        public void Unbind()
        {
            IsBound = false;
            if (quitConfirmation != null) quitConfirmation.SetActive(false);
            SetState(false, string.Empty);
            if (eventSystem != null && eventSystem.currentSelectedGameObject != null
                && eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
            {
                eventSystem.SetSelectedGameObject(null);
            }
        }

        /// <summary>Updates interaction and status without exposing Core or scene-loading APIs.</summary>
        /// <param name="canStart">Whether the bound Core is ready to accept Start.</param>
        /// <param name="message">A user-facing status, or an empty string.</param>
        public void SetState(bool canStart, string message)
        {
            bool interactive = canStart && !externalModal;
            if (continueButton != null) continueButton.interactable = extended && IsBound && interactive;
            if (settingsButton != null) settingsButton.interactable = extended && IsBound && interactive;
            bool select = !available && canStart && IsBound;
            available = canStart;
            if (startButton != null) { startButton.interactable = IsBound && available && !externalModal && !IsQuitConfirmationOpen && isActiveAndEnabled; }
            if (quitButton != null) quitButton.interactable = IsBound && available && !externalModal && !IsQuitConfirmationOpen && isActiveAndEnabled;
            if (statusText != null && statusText.text != (message ?? string.Empty)) { statusText.text = message ?? string.Empty; }
            if (select && CanStart && eventSystem != null && eventSystem.isActiveAndEnabled)
            {
                eventSystem.SetSelectedGameObject(startButton.gameObject);
            }
        }
        private void OnContinue() { if (CanStart) ContinueRequested?.Invoke(); }
        private void OnSettings() { if (CanStart) SettingsRequested?.Invoke(); }

        /// <summary>Opens a confirmation without starting travel or touching save data.</summary>
        public void OpenQuitConfirmation()
        {
            if (!CanStart || quitConfirmation == null) return;
            quitConfirmation.SetActive(true);
            if (quitMessageText != null) quitMessageText.text = "Bạn có muốn thoát game? Tiến trình chưa lưu sẽ không được ghi tự động.";
            SetState(available, Status);
            if (eventSystem != null && cancelQuitButton != null)
                eventSystem.SetSelectedGameObject(cancelQuitButton.gameObject);
        }

        /// <summary>Dismisses confirmation and restores focus without quitting.</summary>
        public void CancelQuit()
        {
            if (!IsQuitConfirmationOpen) return;
            quitConfirmation.SetActive(false);
            SetState(available, Status);
            if (eventSystem != null && quitButton != null && quitButton.interactable)
                eventSystem.SetSelectedGameObject(quitButton.gameObject);
        }

        /// <summary>Quits only a standalone player after confirmation; never stops or closes the Editor.</summary>
        public void ConfirmQuit()
        {
            if (!isActiveAndEnabled || !IsBound || !IsQuitConfirmationOpen) return;
            if (UnityEngine.Application.isEditor)
            {
                if (quitMessageText != null) quitMessageText.text = "Đang chạy trong Unity Editor. Game và Editor vẫn mở; hãy chọn Quay lại để tiếp tục.";
                return;
            }
            UnityEngine.Application.Quit();
        }

        private void Update()
        {
            if (!IsQuitConfirmationOpen) return;
            var module = eventSystem != null ? eventSystem.currentInputModule as InputSystemUIInputModule : null;
            if (module != null && module.cancel != null && module.cancel.action != null && module.cancel.action.WasPressedThisFrame()) CancelQuit();
        }

        private static void Listen(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button == null) return;
            button.onClick.RemoveListener(handler);
            button.onClick.AddListener(handler);
        }

        private static void Unlisten(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button != null) button.onClick.RemoveListener(handler);
        }

        private void OnStartClicked()
        {
            if (!CanStart) { return; }
            // Latch before notification, including repeated pointer/submit events in the same frame.
            SetState(false, Status);
            Raise(StartRequested);
        }

        private void OnDisable()
        {
            Unlisten(quitButton, OpenQuitConfirmation);
            Unlisten(confirmQuitButton, ConfirmQuit);
            Unlisten(cancelQuitButton, CancelQuit);
            Unlisten(continueButton, OnContinue);
            Unlisten(settingsButton, OnSettings);
            if (quitConfirmation != null) quitConfirmation.SetActive(false);
            if (quitButton != null) quitButton.interactable = false;
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(OnStartClicked);
                startButton.interactable = false;
            }
        }

        private void OnDestroy()
        {
            Raise(Destroying);
            StartRequested = null;
            Destroying = null;
        }

        private void Raise(Action<MainMenuView> listeners)
        {
            if (listeners == null) { return; }
            foreach (Action<MainMenuView> listener in listeners.GetInvocationList())
            {
                try { listener(this); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }
    }
}
