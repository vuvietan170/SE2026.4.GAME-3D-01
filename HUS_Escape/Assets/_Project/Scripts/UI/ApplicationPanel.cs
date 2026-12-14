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
            commandFrame = Time.frameCount; Requested?.Invoke(commands[index]);
        }
        /// <summary>Updates a page without rebuilding its UI or resetting focus each frame.</summary>
        public void Show(string id, string title, string text, string[] labels, string[] actions, bool[] enabled = null, bool danger = false)
        {
            bool opening = !IsOpen || page != id; page = id; commands = actions;
            gameObject.SetActive(true); heading.text = title; body.text = Display(UIDisplayText.Format(text)); settings.SetActive(id == "settings");
            if (theme)
                heading.color = danger ? Color.Lerp(theme.danger, theme.primaryText, .7f) : theme.primaryText;
            var window = heading.transform.parent as RectTransform;
            if (window != null) window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, id == "pause" ? 620 : id == "progress" ? 802 : 920);
            var reading = (RectTransform)scroll.transform; reading.sizeDelta = new Vector2(reading.sizeDelta.x, id == "settings" ? 240 : 704);
            Button first = null;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool visible = i < labels.Length; buttons[i].gameObject.SetActive(visible);
                if (!visible) continue;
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
        private void Update() => UpdateLabels();
        private void UpdateLabels() { volumeLabel.text = "Âm lượng tổng: " + Mathf.RoundToInt(volume.value * 100) + "%"; sensitivityLabel.text = "Độ nhạy chuột: " + sensitivity.value.ToString("0.00"); }
    }
}
