using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    public enum PuzzleViewKind { Clue, Code, Sequence, Lab, Information }
    public enum PuzzleCommand { Digit, Choice, Backspace, Clear, Submit, Close }
    /// <summary>Presentation values only. Contains no solution, inventory or quest references.</summary>
    public struct PuzzleViewData
    {
        public PuzzleViewKind Kind;
        public string Title, Body, Input, Feedback;
        public string[] Choices;
        public bool CanConfirm;
    }
    /// <summary>Scene-owned view for the existing puzzle commands. Never acquires pause or solves puzzles.</summary>
    public sealed class PuzzleModalView : MonoBehaviour
    {
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private Text title, body, input, feedback, hint;
        [SerializeField] private GameObject keypad, sequence, reading;
        [SerializeField] private Text[] choiceNames;
        [SerializeField] private Button submit, close;
        [SerializeField] private Text submitLabel;
        [SerializeField] private ScrollRect scroll;
        private PuzzleViewKind kind;
        internal bool CloseOnSubmit => kind == PuzzleViewKind.Clue || kind == PuzzleViewKind.Information;
        public event Action<PuzzleCommand, int> CommandRequested;
        /// <summary>Gets whether this is the active renderer.</summary>
        public bool IsOpen => gameObject.activeSelf;
        /// <summary>Gets displayed feedback for diagnostics.</summary>
        public string Feedback => feedback.text;
        /// <summary>Presents a copy of authorized data, with no gameplay side effects.</summary>
        public void Show(PuzzleViewData data)
        {
            bool opening = !IsOpen || kind != data.Kind; kind = data.Kind;
            gameObject.SetActive(true); title.text = UIDisplayText.Format(data.Title);
            body.text = UIDisplayText.Format(data.Body); input.text = data.Input ?? "";
            feedback.text = UIDisplayText.Format(data.Kind == PuzzleViewKind.Sequence ? data.Body + "\n" + data.Feedback : data.Feedback);
            keypad.SetActive(kind == PuzzleViewKind.Code); sequence.SetActive(kind == PuzzleViewKind.Sequence);
            reading.SetActive(kind != PuzzleViewKind.Code && kind != PuzzleViewKind.Sequence);
            body.gameObject.SetActive(reading.activeSelf);
            input.gameObject.SetActive(!reading.activeSelf);
            if (data.Choices != null) for (int i = 0; i < choiceNames.Length; i++) choiceNames[i].text = i < data.Choices.Length ? data.Choices[i] : "";
            submit.gameObject.SetActive(data.CanConfirm);
            submitLabel.text = kind == PuzzleViewKind.Lab ? "Hoàn thành tầng 1 / Enter" : "Xác nhận / Enter";
            hint.text = kind == PuzzleViewKind.Code ? "Phím số • Backspace sửa • Delete xóa • Enter xác nhận • Esc đóng" : kind == PuzzleViewKind.Sequence ? "A/B/C hoặc 1/2/3 • Backspace sửa • Delete xóa • Enter xác nhận" : "Cuộn chuột / ↑ ↓ để đọc • Esc đóng";
            if (opening) { scroll.verticalNormalizedPosition = 1; eventSystem.SetSelectedGameObject(close.gameObject); }
        }
        /// <summary>Forwards intent to the single existing command adapter.</summary>
        public void Request(PuzzleCommand command, int argument = 0)
        { if (isActiveAndEnabled && IsOpen) CommandRequested?.Invoke(command, argument); }
        /// <summary>Hides only this presentation; the adapter retains pause authority.</summary>
        public void Hide() { if (IsOpen) gameObject.SetActive(false); }
        private void OnDisable()
        {
            if (eventSystem != null && eventSystem.currentSelectedGameObject != null && eventSystem.currentSelectedGameObject.transform.IsChildOf(transform)) eventSystem.SetSelectedGameObject(null);
        }
        private void LateUpdate()
        {
            if (!reading.activeSelf) return;
            var module = eventSystem.currentInputModule as InputSystemUIInputModule;
            if (module != null && module.move != null && module.move.action != null) scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + module.move.action.ReadValue<Vector2>().y * Time.unscaledDeltaTime * .8f);
        }
    }
}
