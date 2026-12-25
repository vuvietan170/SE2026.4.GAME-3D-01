using HUSEscape.Player;
using HUSEscape.Persistence;
using HUSEscape.World;
using System.Collections.Generic;
using UnityEngine;
namespace HUSEscape.Quests
{
    public enum QuestModal { None, Journal, Clue, Code, Sequence, Lab, Progress, Information, Pause, Settings }
    /// <summary>Scene-local HUD, journal and A101 dialogs using the project's existing IMGUI approach.</summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class QuestPuzzleUI : MonoBehaviour, IGameplayPauseOwner
    {
        [SerializeField] private QuestManager quests;
        [SerializeField] private GameplayInputGate inputGate;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private Floor01SaveSystem saveSystem;
        [SerializeField] private HUSEscape.UI.GameplayHUDView presentation;
        /// <summary>Gets this scene's presentation view; contains no service lookup or gameplay ownership.</summary>
        public HUSEscape.UI.GameplayHUDView Presentation => presentation;
        private JourneySession journey;
        private T3Expansion expansion;
        private PlayerHeldItem readingHand;
        public void BindExpansion(T3Expansion value) => expansion = value;
        public event System.Action<string> SoundRequested;
        internal bool ExternalPresentationBound { get; set; }
        internal void OpenExternalMenu(QuestModal mode)
        {
            if (mode != QuestModal.Progress && mode != QuestModal.Pause && mode != QuestModal.Settings) return;
            if (Mode == QuestModal.None && (inputGate == null || inputGate.IsBlocked)) return;
            if (Mode != QuestModal.None && !inputGate.IsTopModal(this)) return;
            Open(mode);
        }
        private string informationTitle, informationContent;
        /// <summary>Displays a scene interaction using the existing modal, scroll view and input gate.</summary>
        public void ShowInformation(string title, string content)
        {
            if (Mode != QuestModal.None || inputGate == null || inputGate.IsBlocked || (inventoryUI != null && inventoryUI.IsOpen)) return;
            informationTitle = title; informationContent = content; Open(QuestModal.Information);
            HoldReadingProp();
        }
        private bool presentationRestored;
        internal bool CanBindJourney(QuestManager expectedQuests, GameplayInputGate expectedGate) => quests == expectedQuests && inputGate == expectedGate;
        /// <summary>Binds only the active scene to its instance-owned travel coordinator.</summary>
        public void BindJourney(JourneySession session)
        {
            journey=session;
            if (SecurityRoute.Active && presentation) presentation.IncreaseObjectiveContrast();
        }
        private readonly Queue<string> notices = new Queue<string>();
        private string notice = "";
        private float noticeRemaining, hintElapsed;
        private int hintLevel;
        private string hintObjective, latestHint;
        internal void InvalidateJournal() => journalVersion = -1;
        internal void StoryNotice(string text) => EnqueueNotice(text);
        private int confirmation;
        public int NotificationCount { get; private set; }
        public string VisibleNotification => notice;
        private GUIStyle bodyStyle, titleStyle, buttonStyle, smallStyle;
        private void OnEnable()
        {
            if (presentation != null) { presentation.ProgressRequested += OpenProgress; presentation.JournalCloseRequested += CloseModal; if (presentation.Puzzle != null) presentation.Puzzle.CommandRequested += DispatchPuzzle; }
            if (inputGate != null) inputGate.Deactivated += CloseModal;
            if (quests != null) quests.ProgressRecorded += OnProgress;
            if (saveSystem != null) saveSystem.Restored += ProgressRestored;
        }
        private void Start() { if (!SecurityRoute.Active && quests != null && !presentationRestored) EnqueueNotice((quests.CurrentIndex == 0 && !quests.CampusActive && !quests.OfficeActive ? "HUS Escape • Ca trực cuối\n" : "Mục tiêu mới\n") + quests.CurrentObjective); }
        private void EnqueueNotice(string value)
        {
            if (notices.Count >= 4) notices.Dequeue();
            notices.Enqueue(value); NotificationCount++;
        }
        private void OnProgress(string fact, int previous, int current)
        {
            if (SecurityRoute.Active) { InvalidateJournal(); return; }
            if (fact == "lab:complete") EnqueueNotice("HOÀN THÀNH TẦNG 1\nToàn bộ 17 mục tiêu đã hoàn thành. Tìm lối ra cuối hành lang.");
            else if (current != previous)
            {
                string heading = fact == "cabinet:A101" || fact == "sequence:A102" || fact == "lab:connected" ? "Giải đúng câu đố" : "Hoàn thành mục tiêu";
                EnqueueNotice(heading + "\nMục tiêu mới: " + quests.CurrentObjective);
            }
            else if (fact.StartsWith("clue:")) EnqueueNotice("Đã ghi nhận manh mối\n" + quests.CurrentObjective);
            else if (fact == "cabinet:A101" || fact == "sequence:A102" || fact == "lab:connected") EnqueueNotice("Giải đúng câu đố\nTiến trình đã được ghi nhận.");
        }
        /// <summary>Clears stale modal/notification state after a silent restore.</summary>
        public void ProgressRestored(bool newGame)
        {
            presentationRestored = true;
            hintObjective=latestHint=null;hintElapsed=0;hintLevel=0;
            InvalidateJournal();
            CloseModal(); confirmation = 0; notices.Clear(); notice = ""; noticeRemaining = 0;
            if (!SecurityRoute.Active && newGame && (!expansion || !expansion.InPrologue)) EnqueueNotice("Mục tiêu mới\n" + quests.CurrentObjective);
        }
        private ClueNote currentNote;
        private CodeLockCabinet currentCabinet;
        private System.Func<string,bool> securitySafe;
        private string securityPrompt;
        internal void ShowSecuritySafe(System.Func<string,bool> submit, string title = "KÉT BẢO MẬT — 4 CHỮ SỐ")
        {
            if (Mode!=QuestModal.None || inputGate.IsBlocked) return;
            enteredCode="";
            Open(QuestModal.Code);
            if (Mode==QuestModal.Code) { securitySafe=submit; securityPrompt=title; }
        }
        private SequenceLockPanel currentSequence;
        private LabInteractable currentLab;
        private readonly System.Collections.Generic.List<int> selectedEvents = new System.Collections.Generic.List<int>(3);
        private string enteredCode = "";
        private string message = "";
        private Vector2 scroll;
        public QuestModal Mode { get; private set; }
        public bool IsPauseOpen => Mode != QuestModal.None;
        public string EnteredCode => enteredCode;
        public string Message => message;
        public System.Collections.Generic.IReadOnlyList<int> SelectedEvents => selectedEvents;
        private void Update()
        {
            if (quests == null || quests.Inventory == null || inputGate == null) return;
            if (Mode == QuestModal.None)
            {
                if (noticeRemaining <= 0 && notices.Count > 0) { notice = notices.Dequeue(); noticeRemaining = 4f; }
                noticeRemaining -= Time.unscaledDeltaTime;
                if (noticeRemaining <= 0) notice = "";
            }
            if (Mode != QuestModal.None)
            {
                if (!inputGate.IsTopModal(this)) return;
                if (inputGate.ConsumeUi("Cancel", this) || (Mode == QuestModal.Journal && inputGate.ConsumeUi("Journal", this))) { CloseModal(); return; }
                if (Mode == QuestModal.Code)
                {
                    for (int i = 0; i < 10; i++) if (inputGate.UiPressed("Digit" + i)) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Digit, i);
                    if (inputGate.UiPressed("Backspace")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Backspace, 0);
                    if (inputGate.UiPressed("Clear")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Clear, 0);
                    if (inputGate.UiPressed("Submit")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Submit, 0);
                }
                else if (Mode == QuestModal.Sequence)
                {
                    if (inputGate.UiPressed("SequenceA") || inputGate.UiPressed("Digit1")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Choice, 0);
                    if (inputGate.UiPressed("SequenceB") || inputGate.UiPressed("Digit2")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Choice, 1);
                    if (inputGate.UiPressed("SequenceC") || inputGate.UiPressed("Digit3")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Choice, 2);
                    if (inputGate.UiPressed("Backspace")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Backspace, 0);
                    if (inputGate.UiPressed("Clear")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Clear, 0);
                    if (inputGate.UiPressed("Submit")) DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Submit, 0);
                }
                else if (Mode == QuestModal.Lab && (inputGate.UiPressed("Submit")))
                {
                    DispatchPuzzle(HUSEscape.UI.PuzzleCommand.Submit, 0);
                }
                return;
            }
            if (inputGate.IsBlocked || (inventoryUI != null && inventoryUI.IsOpen)) return;
            if (inputGate.UiPressed("Save") && (saveSystem != null || journey != null)) { confirmation = 0; Open(QuestModal.Progress); return; }
            if (inputGate.UiPressed("Journal")) { Open(QuestModal.Journal); return; }
            // A modal target takes this frame before legacy E/F updates.
            if (inputGate.PlayerPressed("Pickup"))
            {
                var note = NearestNote();
                if (note != null)
                {
                    currentNote = note;
                    Open(QuestModal.Clue);
                    HoldReadingProp();
                    if (SecurityRoute.Active && !SecurityRoute.NewCharacter && journey && journey.T3)
                        journey.T3.ReadSecurityEvidence(note.EventId=="clue:A101" ? 1 : 2,note.transform.position);
                    else note.Read(quests);
                    return;
                }
            }

            if (!inputGate.PlayerPressed("Interact")) return;
            if (SecurityRoute.Active && !SecurityRoute.Survival) return;
            var cabinet = NearestCabinet();
            if (SecurityRoute.Polish && SecurityV453.Trace)
                Debug.Log($"[V45.3 verification] E at {inputGate.transform.position:F2}; cabinet near={cabinet != null}");
            if (cabinet != null)
            {
                if (cabinet.NeedsWarning)
                {
                    ShowInformation("TỦ A101", "Đọc mảnh giấy của Linh trên bàn giáo viên trước khi mở tủ.");
                    return;
                }
                currentCabinet = cabinet;
                enteredCode = "";
                Open(QuestModal.Code);
                if (SecurityRoute.Polish && Mode == QuestModal.Code) Debug.Log("[V45.3 A101] Cabinet keypad opened by E");
                return;
            }

            if (SecurityRoute.Active) return;
            var panel = NearestSequence();
            if (panel != null)
            {
                currentSequence = panel;
                selectedEvents.Clear();
                Open(QuestModal.Sequence);
                return;
            }

            var lab = NearestLab();
            if (lab == null) return;
            currentLab = lab;
            Open(QuestModal.Lab);
            message = lab.Interact();
        }
        private ClueNote NearestNote()
        {
            ClueNote best = null; float distance = float.PositiveInfinity;
            foreach (var note in FindObjectsByType<ClueNote>())
            {
                if (note.gameObject.scene != gameObject.scene || !note.IsNear(quests.Inventory.transform)) continue;
                float d = (note.transform.position - quests.Inventory.transform.position).sqrMagnitude;
                if (d < distance) { best = note; distance = d; }
            }
            return best;
        }
        private CodeLockCabinet NearestCabinet()
        {
            CodeLockCabinet nearestCabinet = null; float nearestSquaredDistance = float.PositiveInfinity;
            foreach (var cabinet in FindObjectsByType<CodeLockCabinet>())
            {
                if (cabinet.gameObject.scene != gameObject.scene || !cabinet.IsNear(quests.Inventory.transform)) continue;
                float squaredDistance = (cabinet.transform.position - quests.Inventory.transform.position).sqrMagnitude;
                if (squaredDistance < nearestSquaredDistance) { nearestCabinet = cabinet; nearestSquaredDistance = squaredDistance; }
            }
            return nearestCabinet;
        }
        private void Open(QuestModal mode) { if (inputGate != null && inputGate.Acquire(this)) { message = ""; Mode = mode; } }
        private LabInteractable NearestLab()
        {
            foreach (var target in FindObjectsByType<LabInteractable>())
                if (target.gameObject.scene == gameObject.scene && target.IsSelected(quests.Inventory.transform)) return target;
            return null;
        }
        private bool CanConfirmLab() => currentLab != null && currentLab.Kind == LabInteractionKind.Computer &&
            currentLab.System.DataAccessed && !currentLab.System.FloorCompleted;
        /// <summary>Confirms the displayed exit guidance using the same path for Enter and mouse.</summary>
        public bool ConfirmLabCompletion()
        {
            if (Mode != QuestModal.Lab || !CanConfirmLab() || !currentLab.System.ConfirmCompletion()) return false;
            CloseModal(); return true;
        }
        private SequenceLockPanel NearestSequence()
        {
            SequenceLockPanel best = null; float distance = float.PositiveInfinity;
            foreach (var panel in FindObjectsByType<SequenceLockPanel>())
            {
                if (panel.gameObject.scene != gameObject.scene || !panel.IsNear(quests.Inventory.transform)) continue;
                float d = (panel.transform.position - quests.Inventory.transform.position).sqrMagnitude;
                if (d < distance) { best = panel; distance = d; }
            }
            return best;
        }
        /// <summary>Closes any quest dialog, retaining a one-frame input release guard.</summary>
        private void HoldReadingProp()
        {
            if (Mode != QuestModal.Clue && Mode != QuestModal.Information || !inputGate) return;
            readingHand = inputGate.GetComponentInChildren<PlayerHeldItem>();
            if (readingHand) readingHand.Read(true);
        }
        public void CloseModal() { if (readingHand) readingHand.Read(false); readingHand = null; Mode = QuestModal.None; currentNote = null; currentCabinet = null; securitySafe = null; currentSequence = null; currentLab = null; selectedEvents.Clear(); enteredCode = ""; if (presentation != null) { presentation.SetJournal(false, "", ""); if (presentation.Puzzle != null) presentation.Puzzle.Hide(); } if (inputGate != null) inputGate.Release(this); }
        /// <summary>Selects one event once; both keyboard and mouse use this path.</summary>
        public void SelectEvent(int index)
        {
            if (Mode != QuestModal.Sequence || currentSequence == null || index < 0 || index >= currentSequence.EventNames.Count) return;
            if (selectedEvents.Contains(index)) { message = "Sự kiện này đã được chọn. Dùng Backspace hoặc Xóa để sửa."; return; }
            selectedEvents.Add(index); message = ""; SoundRequested?.Invoke("Digit");
        }
        /// <summary>Submits chronology to the A102 lock; never grants inventory items directly.</summary>
        public bool SubmitSequence()
        {
            if (Mode != QuestModal.Sequence || currentSequence == null) return false;
            if (!currentSequence.TrySolve(selectedEvents)) { SoundRequested?.Invoke("Error"); message = currentSequence.Feedback; return false; }
            CloseModal(); return true;
        }
        /// <summary>Appends a keypad digit; the same API serves mouse and keyboard input.</summary>
        public void AppendDigit(int digit) { if (Mode == QuestModal.Code && enteredCode.Length < 4 && digit >= 0 && digit <= 9) { enteredCode += digit.ToString(); SoundRequested?.Invoke("Digit"); } }
        /// <summary>Submits the entered PIN to the real cabinet, without granting an inventory item directly.</summary>
        public bool SubmitCode()
        {
            if (Mode != QuestModal.Code || currentCabinet == null && securitySafe == null) return false;
            if (enteredCode.Length != 4) { message = "Hãy nhập đủ 4 chữ số."; return false; }
            if (!(securitySafe?.Invoke(enteredCode) ?? currentCabinet.TryUnlock(enteredCode))) { SoundRequested?.Invoke("Error"); message = "Mã chưa đúng. Nhập đủ 4 số rồi thử lại."; return false; }
            CloseModal(); return true;
        }
        private void OnDisable()
        {
            if (presentation != null) { presentation.ProgressRequested -= OpenProgress; presentation.JournalCloseRequested -= CloseModal; if (presentation.Puzzle != null) presentation.Puzzle.CommandRequested -= DispatchPuzzle; }
            if (inputGate != null) inputGate.Deactivated -= CloseModal;
            if (quests != null) quests.ProgressRecorded -= OnProgress;
            if (saveSystem != null) saveSystem.Restored -= ProgressRestored;
            CloseModal();
            if (presentation != null) presentation.SetHud("", "", false, false);
        }
        private void OpenProgress()
        {
            if (Mode != QuestModal.None || inputGate == null || inputGate.IsBlocked || (inventoryUI != null && inventoryUI.IsOpen)) return;
            confirmation = 0; Open(QuestModal.Progress);
        }
        private bool UsesPuzzlePresentation => presentation != null && presentation.Puzzle != null &&
            (Mode == QuestModal.Clue || Mode == QuestModal.Code || Mode == QuestModal.Sequence || Mode == QuestModal.Lab || Mode == QuestModal.Information);
        private int commandFrame = -1;
        private readonly HashSet<int> frameCommands = new HashSet<int>();
        private void DispatchPuzzle(HUSEscape.UI.PuzzleCommand command, int argument)
        {
            if (inputGate == null || !inputGate.IsTopModal(this)) return;
            if (commandFrame != Time.frameCount) { commandFrame = Time.frameCount; frameCommands.Clear(); }
            if (!frameCommands.Add((int)command * 100 + argument)) return;
            switch (command)
            {
                case HUSEscape.UI.PuzzleCommand.Close: CloseModal(); break;
                case HUSEscape.UI.PuzzleCommand.Digit: if (Mode == QuestModal.Code) AppendDigit(argument); break;
                case HUSEscape.UI.PuzzleCommand.Choice: if (Mode == QuestModal.Sequence) SelectEvent(argument); break;
                case HUSEscape.UI.PuzzleCommand.Clear:
                    if (Mode == QuestModal.Code) enteredCode = ""; else if (Mode == QuestModal.Sequence) selectedEvents.Clear(); break;
                case HUSEscape.UI.PuzzleCommand.Backspace:
                    if (Mode == QuestModal.Code && enteredCode.Length > 0) enteredCode = enteredCode.Substring(0, enteredCode.Length - 1);
                    else if (Mode == QuestModal.Sequence && selectedEvents.Count > 0) selectedEvents.RemoveAt(selectedEvents.Count - 1); break;
                case HUSEscape.UI.PuzzleCommand.Submit:
                    if (Mode == QuestModal.Code) SubmitCode(); else if (Mode == QuestModal.Sequence) SubmitSequence();
                    else if (Mode == QuestModal.Lab) { if (CanConfirmLab()) ConfirmLabCompletion(); else CloseModal(); } break;
            }
        }
        private void RefreshPuzzlePresentation()
        {
            if (presentation.Puzzle == null) return;
            if (!UsesPuzzlePresentation || inputGate == null || !inputGate.IsTopModal(this)) { presentation.Puzzle.Hide(); return; }
            var data = new HUSEscape.UI.PuzzleViewData { Kind = (HUSEscape.UI.PuzzleViewKind)System.Enum.Parse(typeof(HUSEscape.UI.PuzzleViewKind), Mode.ToString()), Feedback = message };
            if (Mode == QuestModal.Clue) { data.Title = currentNote != null ? currentNote.Title : "MANH MỐI"; data.Body = currentNote != null ? currentNote.Content : ""; }
            else if (Mode == QuestModal.Information) { data.Title = informationTitle; data.Body = informationContent; }
            else if (Mode == QuestModal.Code) { data.Title = securitySafe != null ? securityPrompt :
                SecurityRoute.NewCharacter ? "Bác Hồ sinh năm bao nhiêu?" : "TỦ KHÓA A101 — 4 CHỮ SỐ"; data.Input = enteredCode.PadRight(4, '_'); data.CanConfirm = true; }
            else if (Mode == QuestModal.Sequence)
            {
                data.Title = "A102 — THỨ TỰ SỰ KIỆN"; data.CanConfirm = true;
                data.Body = "Sắp từ năm sớm nhất đến năm muộn nhất. Đã đọc " + (currentSequence != null ? currentSequence.ReadClueCount : 0) + "/3 manh mối.";
                data.Choices = currentSequence != null ? new List<string>(currentSequence.EventNames).ToArray() : new[] { "A", "B", "C" };
                data.Input = selectedEvents.Count == 0 ? "_ → _ → _" : string.Join(" → ", selectedEvents.ConvertAll(i => data.Choices[i]));
            }
            else { data.Title = "LAB — " + (currentLab != null ? currentLab.DisplayName : "TRẠNG THÁI"); data.Body = message; data.Feedback = ""; data.CanConfirm = CanConfirmLab(); }
            presentation.Puzzle.Show(data);
        }
        private string StoryEntry()
        {
            if (quests.HasObserved("office:computer")) return "00:26 • Sổ trực ghi cổng Tây Bắc còn mở. Đợi ca tuần đi qua rồi mới rời chỗ nấp.";
            if (quests.OfficeActive) return "00:19 • Phòng Đào tạo giữ lịch đóng cổng. Một bản dán ngoài bảng; bản có chữ ký nằm trong hồ sơ trực.";
            if (quests.CampusActive) return "00:11 • Đội tuần tra chưa nhận được thông báo có sinh viên ở lại. Tránh vùng sáng và lắng nghe tiếng chân; Phòng Đào tạo ở phía Đông Bắc.";
            if (quests.HasObserved("lab:complete")) return "00:06 • Bản nộp đã được gửi. Muốn ra khỏi trường sau giờ đóng cửa, phải tra sổ trực tại Phòng Đào tạo.";
            if (quests.HasObserved("room:LAB")) return "23:57 • Máy trung tâm giữ bản cuối của nhóm. Quạt máy im bặt; cần kiểm tra nguồn trước.";
            if (quests.HasObserved("room:A102")) return "23:51 • Người phụ trách LAB từng mượn phòng A102. Những phiếu ghi năm có thể giúp tìm chùm chìa khóa.";
            return "23:43 • Tôi quay lại T3 lấy bản đồ án trước hạn nộp. Cả nhóm đã về. Trên cửa LAB có mẩu giấy: “Chìa dự phòng bàn giao từ A101”.";
        }
        private int journalVersion = -1;
        private string journalContent = "";
        private void LateUpdate()
        {
            if (presentation == null || quests == null) return;
            RefreshPuzzlePresentation();
            bool canOpen = inputGate != null && !inputGate.IsBlocked && (inventoryUI == null || !inventoryUI.IsOpen);
            string objective=SecurityRoute.Active && journey ? journey.SecurityObjective : expansion && (quests.IsComplete || expansion.InPrologue) ? expansion.Objective : quests.CurrentObjective;
            if (!SecurityRoute.Active) UpdateHint(objective, canOpen && Mode==QuestModal.None);
            presentation.SetHud(objective, notice, Mode == QuestModal.None && canOpen, canOpen && (saveSystem != null || journey != null));
            bool journal = Mode == QuestModal.Journal && inputGate != null && inputGate.IsTopModal(this);
            if (journal)
            {
                int version = quests.JournalDefinitions.Count * 10000 + quests.CurrentIndex * 100 + quests.CampusIndex * 10 + quests.OfficeIndex;
                version = version * 10 + (expansion ? expansion.Stage : 0);
                if (version != journalVersion || !presentation.JournalVisible)
                {
                var content = new System.Text.StringBuilder();
                content.AppendLine("<b>SỔ TAY MINH AN</b>").AppendLine(StoryEntry()).AppendLine();
                content.AppendLine("<b>MANH MỐI ĐÃ ĐỌC</b>").AppendLine();
                bool hasClue = false;
                foreach (var note in FindObjectsByType<ClueNote>())
                {
                    if (note.gameObject.scene != gameObject.scene || !quests.HasObserved(note.EventId)) continue;
                    hasClue = true;
                    content.Append("<b>").Append(EscapeNotebookMarkup(note.Title)).AppendLine("</b>");
                    content.AppendLine(EscapeNotebookMarkup(note.Content)).AppendLine();
                }
                if (!hasClue) content.AppendLine("Chưa có manh mối trong khu vực này.").AppendLine();
                content.AppendLine("<b>TÀI LIỆU</b>").AppendLine();
                if (SecurityRoute.Active)
                {
                    if (quests.HasObserved("office:notice")) content.AppendLine(SecurityRoute.OfficeNotice);
                    if (quests.HasObserved("office:document")) content.AppendLine(SecurityRoute.OfficeRecord);
                }
                else if (quests.HasObserved("office:document"))
                    content.AppendLine("Đã đọc tài liệu hành chính tại quầy Phòng Đào tạo.").AppendLine();
                else content.AppendLine("Chưa có tài liệu hành chính đã đọc.").AppendLine();
                if (expansion && !string.IsNullOrEmpty(expansion.ServiceNote))
                {
                    content.Append("<b>").Append(EscapeNotebookMarkup(expansion.ServiceNoteTitle)).AppendLine("</b>");
                    content.AppendLine(EscapeNotebookMarkup(expansion.ServiceNote)).AppendLine();
                }
                var caseFile = journey?.CaseNotebook;
                if (!string.IsNullOrEmpty(caseFile))
                    content.AppendLine("<b>HỒ SƠ 18-07</b>").AppendLine(EscapeNotebookMarkup(caseFile));
                if (!string.IsNullOrEmpty(latestHint))
                    content.AppendLine("<b>GỢI Ý HIỆN TẠI</b>").AppendLine(EscapeNotebookMarkup(latestHint)).AppendLine();
                content.AppendLine("<b>NHIỆM VỤ CHÍNH</b>").AppendLine();
                if (SecurityRoute.Active) content.AppendLine(journey?.SecurityObjective ?? "");
                else AppendJournalObjectives(content,false);
                content.AppendLine("<b>ĐÃ HOÀN THÀNH</b>").AppendLine();
                if (!SecurityRoute.Active) AppendJournalObjectives(content,true);
                if (expansion && quests.IsComplete)
                {
                    content.AppendLine("T3 • KHỐI AN NINH").AppendLine();
                    for (int i = 0; i < T3Expansion.Milestones.Length; i++)
                    {
                        string status = i < expansion.Stage ? "[HOÀN THÀNH]" : i == expansion.Stage ? "[ĐANG THỰC HIỆN]" : "[CHƯA BẮT ĐẦU]";
                        content.AppendLine(status + " " + T3Expansion.Milestones[i]).AppendLine();
                    }
                }
                journalContent = content.ToString(); journalVersion = version;
                }
                presentation.SetJournal(true, objective, journalContent);
            }
            else presentation.SetJournal(false, "", "");
        }
        private void UpdateHint(string objective,bool inPlay)
        {
            if (hintObjective != objective)
            { hintObjective=objective; latestHint=null; hintElapsed=0; hintLevel=0; InvalidateJournal(); }
            if(!inPlay || hintLevel>=2 || string.IsNullOrEmpty(objective))return;
            hintElapsed+=Time.deltaTime;
            int difficulty=expansion ? expansion.Difficulty : journey ? journey.ActiveDifficulty : 0;
            float target=EscapeDifficulty.HintDelay(difficulty)*(hintLevel==0 ? 1f : 2.15f);
            if(hintElapsed<target)return;
            var ideas=ProgressHints.For(quests,expansion,journey);
            latestHint=hintLevel++==0 ? ideas.nudge : ideas.location;
            if(string.IsNullOrEmpty(latestHint))return;
            InvalidateJournal();
            EnqueueNotice("Gợi ý · Xem Nhật ký (J)\n"+latestHint);
        }
        private static string EscapeNotebookMarkup(string text) => (text ?? "").Replace("<", "‹").Replace(">", "›");
        private void AppendJournalObjectives(System.Text.StringBuilder content, bool complete)
        {
            for (int i = 0; i < quests.JournalDefinitions.Count; i++)
            {
                var state = quests.GetJournalState(i);
                if ((state == QuestState.Completed) != complete) continue;
                content.Append(complete ? "<color=#8BB69A>" : state == QuestState.InProgress ? "<color=#D2B78A>" : "<color=#ADB8C4>");
                content.Append(complete ? "Hoàn thành" : state == QuestState.InProgress ? "Đang thực hiện" : "Chưa bắt đầu");
                content.Append("   ·   ").Append(quests.JournalDefinitions[i].Title.Replace("<", "‹").Replace(">", "›")).Append("</color>\n\n");
            }
        }
        private void EnsureStyles()
        {
            if (bodyStyle != null) return;
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = false };
            bodyStyle.normal.textColor = Color.white;
            titleStyle = new GUIStyle(bodyStyle) { fontSize = 26, fontStyle = FontStyle.Bold };
            smallStyle = new GUIStyle(bodyStyle) { fontSize = 19 };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 21, wordWrap = true, padding = new RectOffset(12, 12, 8, 8) };
        }
        private static void OpaquePanel(Rect rect)
        {
            Color old = GUI.color; GUI.color = new Color(.035f, .045f, .065f, 1);
            GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = new Color(.18f, .65f, .82f, 1);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 3), Texture2D.whiteTexture); GUI.color = old;
        }
        private bool Button(string text) => GUILayout.Button(text, buttonStyle, GUILayout.MinHeight(46));
        private void OnGUI()
        {
            if (quests == null || quests.Inventory == null) return;
            if (presentation != null && Mode == QuestModal.None)
            {
                if (inputGate != null && !inputGate.IsBlocked && (inventoryUI == null || !inventoryUI.IsOpen))
                {
                    string prompt = NearestCabinet() != null && SecurityRoute.Polish ? "E — Nhập mật mã" : NearestNote() != null ? "F — Đọc manh mối" : NearestCabinet() != null ? "E — Nhập mã tủ A101" : NearestSequence() != null ? "E — Sắp xếp sự kiện A102" : "";
                    if (prompt.Length == 0) { var target = NearestLab(); if (target != null) prompt = "E — " + target.DisplayName; }
                    if (prompt.Length > 0) presentation.OfferPrompt(this, prompt, 0);
                }
                return;
            }
            if (presentation != null && Mode == QuestModal.Journal) return;
            if (UsesPuzzlePresentation || (ExternalPresentationBound && (Mode == QuestModal.Progress || Mode == QuestModal.Pause || Mode == QuestModal.Settings))) return;
            EnsureStyles(); Matrix4x4 previousMatrix = GUI.matrix; int previousDepth = GUI.depth;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2), Quaternion.identity, Vector3.one * scale);
            GUI.depth = -100;
            if (Mode == QuestModal.None)
            {
                OpaquePanel(new Rect(16, 16, 500, 148));
                GUI.Label(new Rect(32, 27, 468, 30), "NHIỆM VỤ — J: nhật ký", titleStyle);
                GUI.Label(new Rect(32, 65, 468, 92), quests.CurrentObjective, smallStyle);
                bool canOpen = inputGate != null && !inputGate.IsBlocked && (inventoryUI == null || !inventoryUI.IsOpen);
                if (canOpen && (saveSystem != null || journey != null) && GUI.Button(new Rect(986, 18, 278, 48), "Tiến trình / F5", buttonStyle)) { confirmation = 0; Open(QuestModal.Progress); }
                if (canOpen)
                {
                    string prompt = NearestCabinet() != null && SecurityRoute.Polish ? "E — Nhập mật mã" : NearestNote() != null ? "F — Đọc manh mối" : NearestCabinet() != null ? "E — Nhập mã tủ A101" : NearestSequence() != null ? "E — Sắp xếp sự kiện A102" : "";
                    if (prompt.Length == 0) { var target = NearestLab(); if (target != null) prompt = "E — " + target.DisplayName; }
                    if (prompt.Length > 0) { OpaquePanel(new Rect(390, 620, 500, 62)); GUI.Label(new Rect(408, 637, 464, 35), prompt, bodyStyle); }
                }
                if (notice.Length > 0 && noticeRemaining > 0)
                {
                    OpaquePanel(new Rect(770, 85, 494, 150)); GUI.Label(new Rect(788, 102, 458, 120), notice, smallStyle);
                }
            }
            else if (inputGate != null && inputGate.IsTopModal(this)) DrawModal();
            GUI.depth = previousDepth; GUI.matrix = previousMatrix;
        }
        private void DrawModal()
        {
            Rect panel = new Rect(260, 50, 760, 620); OpaquePanel(panel);
            string title = Mode == QuestModal.Information ? informationTitle : Mode == QuestModal.Journal ? "NHẬT KÝ NHIỆM VỤ" : Mode == QuestModal.Clue ? (currentNote != null ? currentNote.Title : "MANH MỐI") :
                Mode == QuestModal.Sequence ? "A102 — THỨ TỰ SỰ KIỆN" : Mode == QuestModal.Lab ? "LAB — " + (currentLab != null ? currentLab.DisplayName : "TRẠNG THÁI") :
                Mode == QuestModal.Progress ? "TIẾN TRÌNH — " + (journey != null && journey.IsTrainingOffice ? "PHÒNG ĐÀO TẠO" : journey != null && journey.IsCampus ? "CAMPUS" : "FLOOR 01") : "TỦ KHÓA A101 — 4 CHỮ SỐ";
            GUI.Label(new Rect(284, 69, 712, 42), title, titleStyle);
            GUILayout.BeginArea(new Rect(284, 123, 712, 462));
            scroll = GUILayout.BeginScrollView(scroll);
            if (Mode == QuestModal.Information) GUILayout.Label(informationContent, bodyStyle);
            else if (Mode == QuestModal.Journal)
            {
                for (int i = 0; i < quests.JournalDefinitions.Count; i++)
                {
                    string state = quests.GetJournalState(i) == QuestState.Completed ? "HOÀN THÀNH" : quests.GetJournalState(i) == QuestState.InProgress ? "ĐANG THỰC HIỆN" : "CHƯA BẮT ĐẦU";
                    GUILayout.Label(state + "\n" + quests.JournalDefinitions[i].Title, bodyStyle); GUILayout.Space(18);
                }
            }
            else if (Mode == QuestModal.Clue) GUILayout.Label(currentNote != null ? currentNote.Content : "", bodyStyle);
            else if (Mode == QuestModal.Lab) GUILayout.Label(message, bodyStyle);
            else if (Mode == QuestModal.Sequence)
            {
                GUILayout.Label("Sắp từ năm sớm nhất đến năm muộn nhất. Đã đọc " + currentSequence.ReadClueCount + "/3 manh mối.", bodyStyle); GUILayout.Space(20);
                string order = ""; foreach (int index in selectedEvents) order += (order.Length > 0 ? " → " : "") + currentSequence.EventNames[index];
                GUILayout.Label(order.Length > 0 ? order : "_ → _ → _", titleStyle); GUILayout.Space(20); GUILayout.BeginHorizontal();
                for (int i = 0; i < currentSequence.EventNames.Count; i++) if (Button(currentSequence.EventNames[i] + " [" + (i + 1) + "]")) SelectEvent(i);
                GUILayout.EndHorizontal(); GUILayout.Space(12); if (Button("Xóa thứ tự / Delete")) selectedEvents.Clear();
                GUILayout.Space(20); GUILayout.Label(message, bodyStyle); GUILayout.Space(18); GUILayout.Label("A/B/C hoặc 1/2/3; Backspace để sửa. Esc để đóng.", smallStyle);
            }
            else if (Mode == QuestModal.Code)
            {
                GUILayout.Label(enteredCode.PadRight(4, '_'), titleStyle); GUILayout.Space(14);
                for (int row = 0; row < 3; row++)
                {
                    GUILayout.BeginHorizontal(); for (int column = 0; column < 3; column++) { int digit = row * 3 + column + 1; if (Button(digit.ToString())) AppendDigit(digit); } GUILayout.EndHorizontal(); GUILayout.Space(8);
                }
                GUILayout.BeginHorizontal(); if (Button("Xóa")) enteredCode = ""; if (Button("0")) AppendDigit(0);
                if (Button("←") && enteredCode.Length > 0) enteredCode = enteredCode.Substring(0, enteredCode.Length - 1); GUILayout.EndHorizontal();
                GUILayout.Space(18); GUILayout.Label(message, bodyStyle); GUILayout.Space(12); GUILayout.Label("Phím số / numpad; Backspace để sửa. Enter xác nhận, Esc đóng.", smallStyle);
            }
            else if (Mode == QuestModal.Progress) DrawProgress();
            GUILayout.EndScrollView(); GUILayout.EndArea();
            // Footer is outside the scroll viewport: long text never overlaps these controls.
            bool action = Mode == QuestModal.Code || Mode == QuestModal.Sequence || CanConfirmLab();
            if (action)
            {
                if (GUI.Button(new Rect(284, 605, 430, 44), CanConfirmLab() ? "Hoàn thành tầng 1 / Enter" : "Xác nhận / Enter", buttonStyle))
                { if (Mode == QuestModal.Code) SubmitCode(); else if (Mode == QuestModal.Sequence) SubmitSequence(); else ConfirmLabCompletion(); }
            }
            if (GUI.Button(new Rect(action ? 732 : 756, 605, action ? 264 : 240, 44), "Đóng / Esc", buttonStyle)) CloseModal();
        }
        private void DrawProgress()
        {
            if (journey != null) { DrawJourneyProgress(); return; }
            if (saveSystem == null) { GUILayout.Label("Chưa cấu hình Save/Load cho Scene này.", bodyStyle); return; }
            GUILayout.Label(saveSystem.HasSaveFile ? "Có bản lưu trên thiết bị." : "Chưa có bản lưu trên thiết bị.", titleStyle);
            GUILayout.Space(12); GUILayout.Label("New Game chỉ đặt lại phiên chơi, không xóa bản lưu. Continue không ghi file. Lưu đè cần xác nhận riêng.", bodyStyle); GUILayout.Space(18);
            if (confirmation == 0)
            {
                if (Button("Lưu tiến trình hiện tại")) { if (saveSystem.HasSaveFile) confirmation = 1; else saveSystem.TrySave(); }
                GUILayout.Space(10); if (Button("Continue — tải bản lưu")) saveSystem.TryContinue();
                GUILayout.Space(10); if (Button("New Game — bắt đầu phiên mới")) confirmation = 2;
            }
            else
            {
                GUILayout.Label(confirmation == 1 ? "Ghi đè bản lưu bằng tiến trình hiện tại?" : "Đặt lại phiên chơi hiện tại? Bản lưu trên đĩa vẫn được giữ.", bodyStyle);
                GUILayout.Space(12);
                if (Button(confirmation == 1 ? "Xác nhận ghi đè" : "Xác nhận New Game"))
                { if (confirmation == 1) { saveSystem.TrySave(true); confirmation = 0; } else saveSystem.TryNewGame(true); }
                if (Button("Hủy")) confirmation = 0;
            }
            GUILayout.Space(18); GUILayout.Label(saveSystem.LastMessage, smallStyle);
        }
        private void DrawJourneyProgress()
        {
            GUILayout.Label("Slot — " + journey.CurrentSaveFile, titleStyle);
            GUILayout.Label("Chuyển khu vực không tự lưu. New Game giữ các file cũ. Ghi đè cần xác nhận.", bodyStyle); GUILayout.Space(12);
            if (confirmation == 0)
            {
                if (Button("Lưu khu vực hiện tại")) { if (journey.HasCurrentSave) confirmation = 1; else journey.TrySave(); }
                if (Button("Continue khu vực hiện tại")) journey.TryContinue(journey.Area);
                if (!journey.IsCampus && journey.HasCampusSave && Button("Continue Campus — slot hành trình")) journey.TryContinue(true);
                if (journey.Area != JourneyArea.Floor01 && journey.HasFloorSave && Button("Continue Floor 01 — Save V1")) journey.TryContinue(false);
                if (!journey.IsTrainingOffice && journey.HasOfficeSave && Button("Continue Phòng Đào tạo")) journey.TryContinue(JourneyArea.TrainingOffice);
                if (Button("New Game — bắt đầu lại Floor 01")) confirmation = 2;
                if (Button("Trở về menu — kết thúc phiên, giữ file lưu")) journey.TryReturnToMenu();
            }
            else
            {
                GUILayout.Label(confirmation == 1 ? "Xác nhận ghi đè slot hiện tại? Slot của khu vực kia được giữ." : "Xác nhận bắt đầu lại Floor 01? Các file lưu được giữ nguyên.", bodyStyle);
                if (Button("Xác nhận")) { if (confirmation == 1) { journey.TrySave(true); confirmation = 0; } else journey.TryNewGame(true); }
                if (Button("Hủy")) confirmation = 0;
            }
            GUILayout.Space(12); GUILayout.Label(journey.LastMessage, smallStyle);
        }
    }
}
