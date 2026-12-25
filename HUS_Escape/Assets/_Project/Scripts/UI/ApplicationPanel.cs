using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    /// <summary>Scene-owned menu/progress/result/settings surface. Commands are owned by the existing journey adapter.</summary>
    public sealed class ApplicationPanel : MonoBehaviour
    {
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private UITheme theme;
        [SerializeField] private Text heading, body;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Button[] buttons;
        [SerializeField] private Text[] captions;
        [SerializeField] private GameObject settings;
        [SerializeField] private Slider volume, sensitivity;
        [SerializeField] private Text volumeLabel, sensitivityLabel;
        private string[] commands = Array.Empty<string>();
        private string page;
        private int commandFrame = -1;
        private Image resultBacking;
        private Color originalBacking, originalWindowColor;
        private Image windowPanel;
        private CanvasGroup pageFade;
        private bool extendedActions;
        private Vector2 previousWindow;
        private int activeActionCount;
        private AudioClip commandClick;
        private AudioSource commandSound;
        private UnityEngine.Events.UnityAction[] handlers;
        public event Action<string> Requested;
        public bool IsOpen => gameObject.activeSelf;
        public string Page => page;
        public float Volume => volume.value;
        public float Sensitivity => sensitivity.value;
        private void OnEnable()
        {
            if (theme != null)
                foreach (var slider in new[] { volume, sensitivity })
                { var colors = slider.colors; colors.selectedColor = theme.accent; colors.highlightedColor = Color.Lerp(Color.white, theme.accent, .5f); slider.colors = colors; }
            if (!pageFade)
            {
                pageFade = gameObject.AddComponent<CanvasGroup>();
                // Keep the same seven authored controls and use the same handler for the two new settings controls.
                if (buttons.Length >= 7 && buttons.Length < 9 && buttons[0] && heading)
                    ExpandActions();
            }
            handlers = new UnityEngine.Events.UnityAction[buttons.Length];
            for (int i = 0; i < buttons.Length; i++) { int index = i; handlers[i] = () => Click(index); buttons[i].onClick.AddListener(handlers[i]); }
        }
        private void OnDisable()
        {
            if (handlers != null) for (int i = 0; i < buttons.Length; i++) buttons[i].onClick.RemoveListener(handlers[i]);
            if (eventSystem != null && eventSystem.currentSelectedGameObject != null && eventSystem.currentSelectedGameObject.transform.IsChildOf(transform)) eventSystem.SetSelectedGameObject(null);
        }
        private void Click(int index)
        {
            if (!isActiveAndEnabled || index >= commands.Length || !buttons[index].interactable || commandFrame == Time.frameCount) return;
            commandFrame = Time.frameCount;
            if (!commandClick) commandClick = Resources.Load<AudioClip>("V40Audio/UI_Click");
            if (commandClick && eventSystem)
            {
                if (!commandSound)
                {
                    commandSound = eventSystem.gameObject.GetComponent<AudioSource>();
                    if (!commandSound)
                    {
                        commandSound = eventSystem.gameObject.AddComponent<AudioSource>();
                        commandSound.playOnAwake = false;
                    }
                }
                commandSound.PlayOneShot(commandClick, .25f);
            }
            Requested?.Invoke(commands[index]);
        }
        /// <summary>Updates a page without rebuilding its UI or resetting focus each frame.</summary>
        public void Show(string id, string title, string text, string[] labels, string[] actions, bool[] enabled = null, bool danger = false)
        {
            bool opening = !IsOpen || page != id; page = id; commands = actions;
            gameObject.SetActive(true);
            if (opening && pageFade) pageFade.alpha = .18f;
            heading.text = title; body.text = Display(UIDisplayText.Format(text)); settings.SetActive(id == "settings");
            if (theme)
                heading.color = danger ? Color.Lerp(theme.danger, theme.primaryText, .7f) : theme.primaryText;
            var window = heading.transform.parent as RectTransform;
            bool result = id == "outcome";
            if (window != null)
            {
                if (!windowPanel && window.TryGetComponent(out Image surface))
                {
                    windowPanel = surface;
                    originalWindowColor = new Color(.051f,.083f,.103f,.94f);
                    CinematicUIArt.AddShadow(heading);
                    CinematicUIArt.AddShadow(body);
                }
                if (windowPanel) windowPanel.color = result ? new Color(.049f,.045f,.047f,.975f) : originalWindowColor;
                if (opening || !extendedActions) window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, result ? 490 : id == "pause" ? 505 : id == "progress" ? 675 : id == "settings" ? 765 : 590);
            }
            var reading = (RectTransform)scroll.transform;
            if (opening || !extendedActions) reading.sizeDelta = new Vector2(reading.sizeDelta.x, result ? 212 : id == "settings" ? 240 : 704);
            if (opening)
            {
                if (!resultBacking && (scroll.TryGetComponent(out Image backing) ||
                    (scroll.viewport && scroll.viewport.TryGetComponent(out backing))))
                { resultBacking = backing; originalBacking = backing.color; }
                if (resultBacking)
                    resultBacking.color = id == "outcome" ? new Color(.070f, .057f, .056f, .94f) : originalBacking;
            }
            activeActionCount = labels.Length;
            if (extendedActions && (opening || previousWindow != ((RectTransform)transform).rect.size)) ArrangeActions(id,labels.Length);
            Button first = null;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool visible = i < labels.Length; buttons[i].gameObject.SetActive(visible);
                if (!visible) continue;
                if (opening && id == "story-gate") buttons[i].transform.SetAsLastSibling();
                captions[i].text = Display(labels[i]); buttons[i].interactable = enabled == null || enabled[i];
                if (first == null && buttons[i].interactable) first = buttons[i];
            }
            if (opening) { scroll.verticalNormalizedPosition = 1; eventSystem.SetSelectedGameObject(first != null ? first.gameObject : null); }
        }
        public void SetSettings(float level, float look)
        { volume.SetValueWithoutNotify(level); sensitivity.SetValueWithoutNotify(look); UpdateLabels(); }
        private static string Display(string value) => (value ?? "").Replace("floor01-v10.json", "Tầng 1")
            .Replace("campus-v10.json", "Khuôn viên").Replace("trainingoffice-v10.json", "Phòng Đào tạo")
            .Replace("Continue", "Tiếp tục").Replace("New Game", "Chơi mới").Replace("Main Menu", "trình đơn chính")
            .Replace("Floor01", "Tầng 1").Replace("Campus", "Khuôn viên").Replace("Slot", "Bản lưu").Replace("slot", "bản lưu");
        public void Hide() { if (IsOpen) gameObject.SetActive(false); }
        private void ExpandActions()
        {
            var original = buttons.Length;
            Array.Resize(ref buttons,9); Array.Resize(ref captions,9);
            for (int i=original;i<buttons.Length;i++)
            {
                buttons[i] = Instantiate(buttons[original-1],buttons[original-1].transform.parent);
                buttons[i].name = $"Command_{i+1}";
                captions[i] = buttons[i].GetComponentInChildren<Text>(true);
            }
            foreach (var button in buttons) CinematicUIArt.Card(button,CinematicUIArt.Ice);
            extendedActions = true;
        }
        private void ArrangeActions(string id, int count)
        {
            if (!extendedActions) return;
            int columns = id == "settings" ? 2 : 1;
            var host = (RectTransform)buttons[0].transform.parent;
            if (host.GetComponent<LayoutGroup>()) return;
            previousWindow = ((RectTransform)transform).rect.size;
            float width = Mathf.Clamp(previousWindow.x-80, 770, 1340);
            float height = Mathf.Min(host.sizeDelta.y, previousWindow.y-90);
            CinematicUIArt.Place(host,Vector2.one*.5f,Vector2.zero,new Vector2(width,height));
            float readingWidth = width * .53f;
            heading.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width-95);
            heading.fontSize = 44;
            body.fontSize = 23;
            var textArea = (RectTransform)scroll.transform;
            textArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,readingWidth);
            textArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Min(textArea.sizeDelta.y,height-175));
            if (resultBacking && id != "outcome") resultBacking.color = new Color(.055f,.091f,.107f,.52f);
            var settingsRect = (RectTransform)settings.transform;
            settingsRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,readingWidth);
            foreach (var slider in new[]{volume,sensitivity})
                ((RectTransform)slider.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,readingWidth-15);
            var anchor = new Vector2(0,1);
            float actionStart = readingWidth + 87;
            float actionWidth = (width-actionStart-33-(columns-1)*12)/columns;
            for (int i=0;i<count && i<buttons.Length;i++)
            {
                // Separate the default exit from the choices that alter the case.
                int row = i / columns;
                if (id == "story-gate" && row > 0) row++;
                CinematicUIArt.Place((RectTransform)buttons[i].transform,anchor,
                    new Vector2(actionStart+(i%columns)*(actionWidth+12),-152-row*59),
                    new Vector2(actionWidth,49));
                var label = captions[i];
                label.fontSize = columns == 2 ? 19 : 22;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(12,2);
                label.rectTransform.offsetMax = new Vector2(-8,-2);
                var nav = buttons[i].navigation;
                nav.mode = Navigation.Mode.Automatic;
                buttons[i].navigation = nav;
            }
        }
        private void Update()
        {
            if (pageFade) pageFade.alpha = Mathf.MoveTowards(pageFade.alpha,1,Time.unscaledDeltaTime*6);
            if (extendedActions && previousWindow != ((RectTransform)transform).rect.size) ArrangeActions(page,activeActionCount);
            UpdateLabels();
        }
        private void UpdateLabels() { volumeLabel.text = "Âm lượng tổng: " + Mathf.RoundToInt(volume.value * 100) + "%"; sensitivityLabel.text = "Độ nhạy chuột: " + sensitivity.value.ToString("0.00"); }
    }
}
