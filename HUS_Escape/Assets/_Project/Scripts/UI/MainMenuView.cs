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
        public event Action ContinueRequested, LoadRequested, HelpRequested, SettingsRequested;
        private Button loadButton, helpButton;
        private CanvasGroup menuMotion;
        private Camera backdrop;
        private Light backdropLamp;
        private Vector3 backdropPosition;
        private Quaternion backdropRotation;
        private float lampIntensity;
        private RectTransform grain;
        private RawImage mist;
        public void EnableExtendedCommands() { extended = true; SetState(available, Status); }
        public void SetExternalModal(bool value)
        {
            bool returning = externalModal && !value;
            externalModal = value;
            SetState(available,Status);
            if (returning && CanStart && eventSystem && !eventSystem.currentSelectedGameObject)
            {
                var candidate = continueButton && continueButton.interactable ? continueButton : startButton;
                eventSystem.SetSelectedGameObject(candidate.gameObject);
            }
        }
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
                StyleMenu();
                if (!menuMotion)
                {
                    theme.Apply(startButton); theme.Apply(quitButton);
                    theme.Apply(continueButton); theme.Apply(settingsButton);
                }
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
            Listen(loadButton, OnLoad);
            Listen(helpButton, OnHelp);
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
            bool interactive = canStart && !externalModal && !IsQuitConfirmationOpen;
            if (loadButton) loadButton.interactable = extended && IsBound && interactive;
            if (helpButton) helpButton.interactable = extended && IsBound && interactive;
            if (continueButton != null) continueButton.interactable = extended && IsBound && interactive;
            if (settingsButton != null) settingsButton.interactable = extended && IsBound && interactive;
            bool select = !available && canStart && IsBound;
            available = canStart;
            if (startButton != null) { startButton.interactable = IsBound && available && !externalModal && !IsQuitConfirmationOpen && isActiveAndEnabled; }
            if (quitButton != null) quitButton.interactable = IsBound && available && !externalModal && !IsQuitConfirmationOpen && isActiveAndEnabled;
            if (statusText != null && statusText.text != (message ?? string.Empty)) { statusText.text = message ?? string.Empty; }
            if (select && CanStart && eventSystem != null && eventSystem.isActiveAndEnabled)
            {
                eventSystem.SetSelectedGameObject(menuMotion && continueButton && continueButton.interactable ? continueButton.gameObject : startButton.gameObject);
            }
        }
        private void OnContinue() { if (CanStart) ContinueRequested?.Invoke(); }
        private void OnSettings() { if (CanStart) SettingsRequested?.Invoke(); }
        private void OnLoad() { if (CanStart) LoadRequested?.Invoke(); }
        private void OnHelp() { if (CanStart) HelpRequested?.Invoke(); }

        private void StyleMenu()
        {
            var title = transform.Find("Title")?.GetComponent<Text>();
            if (!title || !startButton || !continueButton || !settingsButton || !quitButton) return;
            var top = new Vector2(0,1);
            var nav = CinematicUIArt.Rect(transform,"Main navigation",top,new Vector2(94,-383),new Vector2(410,355));
            nav.SetSiblingIndex(startButton.transform.GetSiblingIndex());
            menuMotion = nav.gameObject.AddComponent<CanvasGroup>();
            menuMotion.alpha = 0;
            loadButton = Instantiate(continueButton,nav);
            loadButton.name = "LoadButton";
            helpButton = Instantiate(continueButton,nav);
            helpButton.name = "HelpButton";
            var list = new[] { continueButton,startButton,loadButton,settingsButton,helpButton,quitButton };
            var labels = new[] { "Tiếp tục","Chơi mới","Tải game","Cài đặt","Hướng dẫn","Thoát" };
            for (int i=0;i<list.Length;i++)
            {
                var button = list[i];
                button.transform.SetParent(nav,false);
                button.transform.SetSiblingIndex(i);
                CinematicUIArt.Place((RectTransform)button.transform,top,new Vector2(0,-i*61),new Vector2(402,51));
                var label = button.GetComponentInChildren<Text>();
                if (label)
                {
                    label.text = labels[i];
                    label.fontSize = 25;
                    label.alignment = TextAnchor.MiddleLeft;
                    label.color = CinematicUIArt.Ivory;
                    CinematicUIArt.AddShadow(label);
                }
                CinematicUIArt.Card(button,CinematicUIArt.Ice);
                var keys = button.navigation;
                keys.mode = Navigation.Mode.Explicit;
                keys.selectOnUp = i > 0 ? list[i-1] : list[list.Length-1];
                keys.selectOnDown = i+1 < list.Length ? list[i+1] : list[0];
                button.navigation = keys;
            }
            title.text = "HUS\u2009ESCAPE";
            title.fontSize = 98;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.color = CinematicUIArt.Ivory;
            CinematicUIArt.AddShadow(title);
            CinematicUIArt.Place(title.rectTransform,top,new Vector2(88,-122),new Vector2(740,148));
            var surface = CinematicUIArt.Rect(transform,"Weathered wordmark texture",top,new Vector2(92,-151),new Vector2(625,75));
            surface.SetSiblingIndex(title.transform.GetSiblingIndex()+1);
            var noise = surface.gameObject.AddComponent<RawImage>();
            noise.texture = CinematicUIArt.Grain;
            noise.uvRect = new Rect(0,0,3.3f,1);
            noise.color = new Color(.33f,.50f,.51f,.36f);
            noise.raycastTarget = false;
            grain = surface;
            if (transform.Find("Navigation_Panel")?.GetComponent<Image>() is Image shade)
            {
                shade.sprite = CinematicUIArt.Falloff;
                shade.type = Image.Type.Simple;
                shade.color = new Color(.012f,.024f,.035f,.82f);
            }
            if (transform.Find("Backdrop_Shade")?.GetComponent<Image>() is Image tint)
            {
                tint.color = new Color(.016f,.024f,.036f,.18f);
                var rect = CinematicUIArt.Rect(transform,"Evening mist",new Vector2(.5f,0),Vector2.zero,Vector2.zero);
                rect.anchorMin = new Vector2(0,0); rect.anchorMax = new Vector2(1,.60f);
                rect.SetSiblingIndex(tint.transform.GetSiblingIndex()+1);
                mist = rect.gameObject.AddComponent<RawImage>();
                mist.raycastTarget = false;
                mist.texture = CreateMist();
                mist.color = new Color(.38f,.55f,.62f,.20f);
            }
            foreach (string name in new[]{"SettingsHint","ContinueHint","NavigationHelp"})
            { var decorative = transform.Find(name); if (decorative) decorative.gameObject.SetActive(false); }
            if (statusText) CinematicUIArt.Place(statusText.rectTransform,top,new Vector2(94,-775),new Vector2(540,85));
        }

        private static Texture2D CreateMist()
        {
            const int size = 96;
            var output = new Texture2D(size,size,TextureFormat.RGBA32,false) {
                name = "Night corridor mist", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
            var data = new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                var uv = new Vector2(x/(float)(size-1),y/(float)(size-1));
                float shape = Mathf.Pow(Mathf.Sin(Mathf.PI*uv.y),2);
                float wide = Mathf.PerlinNoise(uv.x*4.5f,uv.y*1.7f+.7f);
                float light = Mathf.PerlinNoise(uv.x*8.2f + 1.4f,uv.y*6f);
                float border = Mathf.Sin(Mathf.PI*uv.x);
                data[y*size+x] = new Color32(255,255,255,(byte)(255*shape*border*(.16f+.68f*wide+.16f*light)));
            }
            output.SetPixels32(data); output.Apply(false,true);
            return output;
        }

        private void FindBackdrop()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                    if (camera.name == "MenuBackdropCamera") backdrop = camera;
                foreach (var lamp in root.GetComponentsInChildren<Light>(true))
                    if (lamp.type != LightType.Directional && (!backdropLamp || lamp.range > backdropLamp.range))
                        backdropLamp = lamp;
            }
            if (backdrop)
            { backdropPosition = backdrop.transform.localPosition; backdropRotation = backdrop.transform.localRotation; }
            if (backdropLamp) lampIntensity = backdropLamp.intensity;
        }

        private void UpdateBackdrop()
        {
            if (!menuMotion) return;
            float time = Time.unscaledTime;
            menuMotion.alpha = Mathf.MoveTowards(menuMotion.alpha, externalModal || IsQuitConfirmationOpen ? .22f : 1,
                Time.unscaledDeltaTime * 4.5f);
            if (mist) mist.uvRect = new Rect(.08f+.075f*Mathf.Sin(time*.12f),0,1,1);
            if (grain) grain.anchoredPosition = new Vector2(92 + .65f * Mathf.Sin(time * .38f),-151);
            if (backdrop)
            {
                var drift = Mathf.Sin(time * .18f);
                backdrop.transform.localPosition = backdropPosition + backdropRotation * new Vector3(.34f*drift,.08f*Mathf.Sin(time*.23f),.13f*Mathf.Cos(time*.16f));
                backdrop.transform.localRotation = backdropRotation * Quaternion.Euler(.29f*Mathf.Sin(time*.23f),-.72f*drift,0);
            }
            if (backdropLamp)
            {
                float lapse = Mathf.Pow(Mathf.Max(0,Mathf.Sin(time * .84f)),32);
                backdropLamp.intensity = lampIntensity * (1 - lapse*(.16f + .05f*Mathf.Sin(time*51)));
            }
        }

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

        private void Start() { if (menuMotion) FindBackdrop(); }
        private void Update()
        {
            UpdateBackdrop();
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
            Unlisten(loadButton, OnLoad);
            Unlisten(helpButton, OnHelp);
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
            if (mist && mist.texture) Destroy(mist.texture);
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
