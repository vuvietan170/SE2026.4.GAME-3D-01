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
        private bool hasDefaultLayout;
        private CanvasGroup reveal;
        private Vector2 panelDefault, readingDefault, contentDefault, hintDefault, closeDefault;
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
            string presentedBody = UIDisplayText.Format(data.Body);
            bool bodyChanged = body.text != presentedBody;
            gameObject.SetActive(true);
            if (!reveal)
            {
                reveal = gameObject.AddComponent<CanvasGroup>();
                foreach (var button in GetComponentsInChildren<Button>(true)) CinematicUIArt.Card(button,CinematicUIArt.Ice);
                CinematicUIArt.AddShadow(title);
                input.color = CinematicUIArt.Ice;
            }
            if (opening) reveal.alpha = .22f;
            title.text = UIDisplayText.Format(data.Title);
            body.text = presentedBody; input.text = data.Input ?? "";
            feedback.text = UIDisplayText.Format(data.Kind == PuzzleViewKind.Sequence ? data.Body + "\n" + data.Feedback : data.Feedback);
            keypad.SetActive(kind == PuzzleViewKind.Code); sequence.SetActive(kind == PuzzleViewKind.Sequence);
            reading.SetActive(kind != PuzzleViewKind.Code && kind != PuzzleViewKind.Sequence);
            body.gameObject.SetActive(reading.activeSelf);
            input.gameObject.SetActive(!reading.activeSelf);
            if (data.Choices != null) for (int i = 0; i < choiceNames.Length; i++) choiceNames[i].text = i < data.Choices.Length ? data.Choices[i] : "";
            submit.gameObject.SetActive(data.CanConfirm);
            submitLabel.text = kind == PuzzleViewKind.Lab ? "Hoàn thành tầng 1 / Enter" : "Xác nhận / Enter";
            hint.text = kind == PuzzleViewKind.Code ? "Phím số • Backspace sửa • Delete xóa • Enter xác nhận • Esc đóng" : kind == PuzzleViewKind.Sequence ? "A/B/C hoặc 1/2/3 • Backspace sửa • Delete xóa • Enter xác nhận" : "Cuộn chuột / ↑ ↓ để đọc • Esc đóng";
            if (opening || bodyChanged) FitReadingPanel();
            if (opening) { scroll.verticalNormalizedPosition = 1; eventSystem.SetSelectedGameObject(close.gameObject); }
        }
        private void FitReadingPanel()
        {
            var panel=reading.transform.parent as RectTransform;
            var area=reading.transform as RectTransform;
            var closeRect=close.transform as RectTransform;
            if(!panel || !area || !closeRect || !scroll.content)return;
            if(!hasDefaultLayout)
            {
                panelDefault=panel.sizeDelta;
                readingDefault=area.sizeDelta;
                contentDefault=scroll.content.sizeDelta;
                hintDefault=hint.rectTransform.anchoredPosition;
                closeDefault=closeRect.anchoredPosition;
                hasDefaultLayout=true;
            }
            bool compact=kind==PuzzleViewKind.Clue || kind==PuzzleViewKind.Information;
            float textHeight=body.preferredHeight;
            float height=Mathf.Clamp(textHeight+64,108,readingDefault.y);
            panel.sizeDelta=compact?new Vector2(panelDefault.x,panelDefault.y-readingDefault.y+height):panelDefault;
            area.sizeDelta=compact?new Vector2(readingDefault.x,height):readingDefault;
            scroll.content.sizeDelta=compact?new Vector2(contentDefault.x,Mathf.Max(height,textHeight+48)):contentDefault;
            float delta=compact?readingDefault.y-height:0f;
            hint.rectTransform.anchoredPosition=hintDefault+Vector2.up*delta;
            closeRect.anchoredPosition=closeDefault+Vector2.up*delta;
            if(panel.TryGetComponent<Image>(out var backing))
                backing.color=new Color(.050f,.079f,.095f,.96f);
            if(scroll.viewport && scroll.viewport.TryGetComponent<Image>(out var paper))
                paper.color=new Color(.126f,.132f,.126f,.87f);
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
            if (reveal) reveal.alpha = Mathf.MoveTowards(reveal.alpha,1,Time.unscaledDeltaTime*7);
            if (!reading.activeSelf) return;
            var module = eventSystem.currentInputModule as InputSystemUIInputModule;
            if (module != null && module.move != null && module.move.action != null) scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + module.move.action.ReadValue<Vector2>().y * Time.unscaledDeltaTime * .8f);
        }
    }
}
