using System;
using System.IO;
using System.Linq;
using HUSEscape.Core;
using HUSEscape.Player;
using HUSEscape.Quests;
using HUSEscape.Persistence;
using HUSEscape.UI;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HUSEscape.World
{
    /// <summary>Instance-owned UI adapter on the existing Core. Uses existing quest pause leases and journey commands.</summary>
    public sealed class FrontendFlow : MonoBehaviour
    {
        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private QuestDefinition[] definitions = Array.Empty<QuestDefinition>();
        private MainMenuView menu;
        private ApplicationPanel panel;
        private JourneySceneEntry entry;
        private JourneySession journey;
        private SceneLoader loader;
        private string page = "", confirm = "", error = "", confirmationOrigin = "";
        private JourneyArea? pendingContinue;
        private JourneyArea? bootArea;
        private bool returnAfterBootFailure, openingRequested;
        private readonly bool[] slotValid = new bool[3];
        private readonly string[] slotStatus = new string[3];
        private GameSettingsData applied, draft, defaults, beforeDisplay;
        private float displayDeadline;
        private static readonly int[] FrameLimits = { 0, 30, 60, 90, 120, 144 };
        private int defaultVSync;
        private Volume exposureVolume;
        private VolumeProfile exposureProfile;
        private ColorAdjustments exposureControl;
        private float originalExposure;
        private bool initialized;
        private bool verificationSlotOpened;
        private bool creditsOpen;
        internal string StorageDirectoryOverride { get; set; }
        internal string PreferencesKey { get; set; } = GameSettings.DefaultKey;
        internal void Configure(GameBootstrap owner) { bootstrap = owner; Initialize(); }
        private void Start() => Initialize();
        private void Initialize()
        {
            if (initialized || bootstrap == null || !bootstrap.TryGetServices(out _, out loader)) return;
            initialized = true;
#if HUS_V45_FINAL && !HUS_V45_1
            PreferencesKey = GameSettings.DefaultKey + ".ReleaseV45";
#else
            var args = Environment.GetCommandLineArgs();
            int storageFlag = Array.IndexOf(args, "-hus-playtest-storage");
            if (StorageDirectoryOverride == null && storageFlag >= 0)
            {
                if (storageFlag + 1 >= args.Length || !Path.IsPathFullyQualified(args[storageFlag + 1]) ||
                    !Directory.Exists(args[storageFlag + 1]))
                    throw new ArgumentException("Use an existing absolute storage path with -hus-playtest-storage.");
                StorageDirectoryOverride = Path.GetFullPath(args[storageFlag + 1]);
                PreferencesKey = GameSettings.DefaultKey + ".Playtest";
            }
#endif
            int desktopHigh = Array.IndexOf(QualitySettings.names,"High");
            int defaultQuality = desktopHigh >= 0 ? desktopHigh : QualitySettings.GetQualityLevel();
            defaults = new GameSettingsData { width = Mathf.Max(640, Screen.width), height = Mathf.Max(360, Screen.height), fullscreen = Screen.fullScreen, quality = defaultQuality, volume = AudioListener.volume };
            defaultVSync = QualitySettings.vSyncCount;
            applied = GameSettings.Read(defaults, PreferencesKey); ApplyRuntime(applied, PlayerPrefs.HasKey(PreferencesKey));
            loader.SceneLoadFailed += Failed;
            loader.SceneLoaded += Loaded;
        }
        internal void BindScene(JourneySceneEntry value)
        {
            entry = value; journey = value.Session;
            if (definitions.Length == 0) definitions = value.quests.Definitions.ToArray();
            if (StorageDirectoryOverride != null) { journey.StorageDirectoryOverride = StorageDirectoryOverride; if (value.floorSave != null) value.floorSave.StorageDirectoryOverride = StorageDirectoryOverride; }
            BindPanel(value.ui.Presentation != null ? value.ui.Presentation.Application : null);
            value.ui.ExternalPresentationBound = panel != null; journey.BindPresentation(panel);
            if (bootArea.HasValue && journey.Area == bootArea.Value) bootArea = null;
            ApplySensitivity(); ResetExposure(); page = "";
        }
        internal void ResumeMenuContinue(JourneySceneEntry value)
        {
            if (!pendingContinue.HasValue)
            {
                if (openingRequested)
                {
                    openingRequested = false;
                    value.Session.OpenMidnightFromMenu();
                }
                return;
            }
            openingRequested = false;
            var area = pendingContinue.Value; pendingContinue = null; bootArea = area;
            if (!value.Session.TryContinueFromMenu(area))
            {
                error = value.Session.LastMessage;
                bootArea = null;
                if (!value.Session.TryReturnToMenu()) { page = "boot-error"; Render(); }
            }
            else if (area == JourneyArea.Floor01) bootArea = null;
        }
        private void BindPanel(ApplicationPanel next)
        {
            if (panel == next) return;
            if (panel != null) panel.Requested -= Act;
            panel = next; if (panel != null) panel.Requested += Act;
            if (journey != null) journey.BindPresentation(panel);
        }
        private void BindMenu(MainMenuView next)
        {
            if (menu == next) return;
            if (menu != null) { menu.ContinueRequested -= ContinueMenu; menu.LoadRequested -= LoadMenu; menu.HelpRequested -= HelpMenu; menu.SettingsRequested -= SettingsMenu; menu.StartRequested -= NoteStart; }
            menu = next;
            if (menu != null)
            {
                entry = null; journey = null; BindPanel(menu.Application);
                menu.EnableExtendedCommands(); menu.ContinueRequested += ContinueMenu; menu.LoadRequested += LoadMenu; menu.HelpRequested += HelpMenu; menu.SettingsRequested += SettingsMenu; menu.StartRequested += NoteStart;
                page = string.IsNullOrEmpty(error) ? "" : "error";
                ResetExposure();
            }
        }
        private void NoteStart(MainMenuView source) => openingRequested = !pendingContinue.HasValue;
        private void ContinueMenu()
        {
            RefreshSlots();
            var latest = Enumerable.Range(0,slotValid.Length).Where(i => slotValid[i])
                .OrderByDescending(i => SlotTime((JourneyArea)i)).DefaultIfEmpty(-1).First();
            if (latest >= 0) Act("slot-"+latest);
            else LoadMenu();
        }
        private void LoadMenu() { RefreshSlots(); page = "slots"; Render(); }
        private void HelpMenu() { page = "help"; Render(); }
        private void SettingsMenu() { draft = applied.Copy(); page = "settings"; Render(); panel?.SetSettings(draft.volume, draft.sensitivity); }
        private void Failed(string path, string message)
        {
            openingRequested = false;
            error = "Không thể tải khu vực: " + message;
            if (bootArea.HasValue || pendingContinue.HasValue) { pendingContinue = null; bootArea = null; returnAfterBootFailure = journey != null; page = journey != null ? "boot-error" : "error"; }
            else if (menu != null) page = "error";
        }
        private void Loaded(string path)
        {
            if (panel != null) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            if (scene.IsValid()) BindPanel(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ApplicationPanel>(true)).SingleOrDefault());
        }
        private void Update()
        {
            Initialize(); if (!initialized) return;
            var flow = bootstrap.GetComponent<MainMenuFlow>();
            if (flow != null && flow.BoundView != null) BindMenu(flow.BoundView);
            if (SecurityRoute.Polish && !verificationSlotOpened && SecurityV453.Trace && menu && menu.CanStart &&
                StorageDirectoryOverride != null)
            {
                int verifySlot = SecurityRoute.CharacterPolish && File.Exists(Path.Combine(StorageDirectoryOverride, "campus-v10.json"))
                    ? (int)JourneyArea.Campus : (int)JourneyArea.Floor01;
                verificationSlotOpened = true;
                RefreshSlots();
                if (slotValid[verifySlot]) Act("slot-" + verifySlot);
                else Debug.LogWarning("[V45 verification] Isolated slot failed validation.");
            }
            if (displayDeadline > 0 && Time.unscaledTime >= displayDeadline) RevertDisplay();
            if (returnAfterBootFailure && journey != null && !loader.IsLoading && !journey.IsLoading) { returnAfterBootFailure = false; journey.TryReturnToMenu(); }
            if (entry != null && journey != null)
            {
                if (entry.ui.Mode == QuestModal.None && !entry.Gate.IsBlocked && entry.Gate.UiPressed("Cancel")) entry.ui.OpenExternalMenu(QuestModal.Pause);
                if (!journey.IsLoading && !journey.RecoveryRequired && journey.Outcome == JourneyOutcome.Playing)
                {
                    if (entry.ui.Mode == QuestModal.Progress && page != "confirm" && page != "settings" && page != "display" && page != "error") { if (page != "progress") RefreshSlots(); page = "progress"; }
                    else if (entry.ui.Mode == QuestModal.Pause && page != "confirm" && page != "settings" && page != "display" && page != "error") page = "pause";
                    else if (entry.ui.Mode == QuestModal.None && page != "boot-error") { if (displayDeadline > 0) RevertDisplay(); page = ""; }
                }
            }
            else if (menu != null && panel != null && panel.IsOpen)
            {
                var module = menu.GetComponentInChildren<InputSystemUIInputModule>();
                if (module == null) module = menu.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<InputSystemUIInputModule>()).FirstOrDefault();
                if (module != null && module.cancel.action.WasPressedThisFrame()) Back();
            }
            Render();
        }
        private void Render()
        {
            if (panel == null) return;
            bool busy = loader.IsLoading || journey != null && journey.IsLoading;
            if (menu != null) menu.SetExternalModal(busy || page.Length > 0);
            if (busy) { panel.Show("loading", "ĐANG TẢI KHU VỰC", "Vui lòng chờ…", Array.Empty<string>(), Array.Empty<string>()); return; }
            if (journey != null && journey.RecoveryRequired) { panel.Show("recovery", "CẦN PHỤC HỒI PHIÊN", journey.LastMessage, new[] { "Tải lại checkpoint phiên trước", "Trở về Main Menu" }, new[] { "recover", "menu" }); return; }
            if (journey != null && journey.StoryChoice)
            {
                panel.Show("story-gate", MidnightCase.GateTitle,
                    SecurityRoute.Active ?
                        "Dùng chìa khóa để mở cổng. Hệ thống vẫn yêu cầu người nhận ca.\n" +
                        (journey.HasFullEvidence ? "Đủ tài liệu của Linh để gửi hồ sơ ra ngoài." : "Thiếu tài liệu ở A101 hoặc A102.") :
                    "Màn hình yêu cầu xác nhận người trực. Bên ngoài hàng rào, điện thoại vừa có một vạch sóng.\n"
                    + (journey.HasFullEvidence ? "Có đủ sổ trực và phiếu đính chính để gửi kèm bản gốc."
                    : "Thiếu Sổ trực T3 hoặc Ghi chú kho bảo trì. An vẫn có thể rời trường với USB."),
                    SecurityRoute.Active ? new[] { "Mở cổng và rời trường", "Gửi bằng chứng ra ngoài", "Xác nhận bàn giao ca", "Quay lại" } :
                    new[] { "Giữ USB và rời trường", "Gửi bản đối chiếu cho Linh", "Xác nhận bàn giao ca", "Quay lại" },
                    new[] { "ending-normal", "ending-good", "ending-bad", "ending-back" },
                    new[] { true, journey.HasFullEvidence, true, true });
                return;
            }
            if (journey != null && journey.Outcome != JourneyOutcome.Playing)
            {
                bool won = journey.Outcome == JourneyOutcome.Won;
                if (won && creditsOpen)
                    panel.Show("credits", "GHI CÔNG", MidnightCase.Credits, new[] { "Quay lại tổng kết" }, new[] { "credits-back" });
                else if (won)
                    panel.Show("outcome", journey.Ending == MidnightEnding.Bad ? "CA TRỰC CHƯA KẾT THÚC" : "ĐÃ RA KHỎI TRƯỜNG",
                        journey.CaseResult, new[] { "Chơi lại từ đầu / Enter", "Trở về Main Menu / Esc", "Ghi công" },
                        new[] { "replay", "menu", "credits" }, danger: journey.Ending == MidnightEnding.Bad);
                else
                    panel.Show("outcome", "BẠN ĐÃ BỊ BẮT", journey.LastMessage,
                        new[] { "Thử lại khu vực / Enter", "Trở về Main Menu / Esc" }, new[] { "retry", "menu" }, danger: true);
                return;
            }
            creditsOpen = false;
            switch (page)
            {
                case "pause": panel.Show(page, "TẠM DỪNG", "Tiến trình chưa tự động ghi vào đĩa.", new[] { "Tiếp tục chơi", "Lưu / Tải game", "Cài đặt", "Trở về Main Menu", "Thoát game" }, new[] { "back", "progress", "settings", "ask-menu", "ask-quit" }); break;
                case "progress":
                    panel.Show(page, "LƯU / TẢI GAME", "Slot hiện tại: " + journey.CurrentSaveFile + "\n" + journey.LastMessage + "\nContinue và chuyển khu vực không ghi đè file.\n" + SlotSummary(),
                        new[] { "Lưu khu vực hiện tại", "Continue Floor01", "Continue Campus", "Continue Phòng Đào tạo", "New Game", "Trở về Main Menu", "Quay lại" },
                        new[] { "save", "ask-slot-0", "ask-slot-1", "ask-slot-2", "ask-new", "ask-menu", "back" }); break;
                case "help":
                    panel.Show(page,"HƯỚNG DẪN","WASD · Di chuyển     Chuột · Nhìn quanh     Shift · Chạy\nCtrl · Đi khom     V · Đổi vai     E · Tương tác\nH · Nấp     Giữ Shift trong tủ · Nín thở\nTab · Nhắc mục tiêu     J · Nhật ký     F5 · Lưu / tải     Esc · Tạm dừng\nTrong menu, dùng phím mũi tên hoặc tay cầm để di chuyển vùng chọn.", new[]{"Độ khó","Quay lại"}, new[]{"difficulty","back"}); break;
                case "slots":
                    panel.Show(page, "TẢI GAME", string.Join("\n\n", slotStatus), new[] { "Floor01", "Campus", "Phòng Đào tạo", "Quay lại" }, new[] { "slot-0", "slot-1", "slot-2", "back" }, new[] { slotValid[0], slotValid[1], slotValid[2], true }); break;
                case "confirm": panel.Show(page, "XÁC NHẬN", confirm.StartsWith("save") ? "Ghi đè slot hiện tại? Bản cũ được giữ theo cơ chế Save V2." : "Thao tác này thay thế hoặc kết thúc phiên chơi hiện tại. Tiến trình chưa lưu sẽ không được giữ. Các file save không bị xóa.", new[] { "Hủy", "Xác nhận" }, new[] { "cancel-confirm", "yes" }); break;
                case "difficulty":
                    panel.Show(page,"ĐỘ KHÓ","Phiên mới: "+EscapeDifficulty.Name(EscapeDifficulty.Preferred)+"\nContinue giữ độ khó trong bản lưu.",
                        new[]{"Dễ","Thường","Khó","Quay lại"},new[]{"difficulty-easy","difficulty-normal","difficulty-hard","back"}); break;
                case "settings": panel.Show(page, "CÀI ĐẶT", "Thiết lập độc lập với save gameplay. Thay đổi màn hình cần xác nhận trong 15 giây.\nTrong Editor, kích thước Game View do Editor quản lý.",
                    new[] { GuardCaptureSequence.ReduceEffects ? "Hiệu ứng kinh dị: giảm" : "Hiệu ứng kinh dị: đầy đủ", "Độ phân giải: " + draft.width + " × " + draft.height, "Màn hình: " + (draft.fullscreen ? "Toàn màn hình" : "Cửa sổ"), "Chất lượng: " + QualitySettings.names[draft.quality],
                        draft.frameLimit == 0 ? "FPS: Theo hệ thống" : "FPS: " + draft.frameLimit,
                        "Độ sáng: " + Mathf.RoundToInt(50 + draft.exposure*35) + "%", "Khôi phục mặc định", "Áp dụng", "Quay lại" },
                    new[]{"horror-effects","resolution","fullscreen","quality","frame-limit","exposure","defaults","apply","back"}); break;
                case "display": panel.Show(page, "GIỮ CÀI ĐẶT MÀN HÌNH?", "Tự khôi phục sau " + Mathf.CeilToInt(displayDeadline - Time.unscaledTime) + " giây nếu chưa xác nhận.", new[] { "Khôi phục", "Giữ thay đổi" }, new[] { "revert-display", "keep-display" }); break;
                case "error": case "boot-error": panel.Show(page, "KHÔNG THỂ TIẾP TỤC", error + "\nFile lưu được giữ nguyên.", new[] { menu != null ? "Quay lại" : "Trở về Main Menu" }, new[] { menu != null ? "back" : "menu" }); break;
                default: panel.Hide(); break;
            }
        }
        private void RefreshSlots() { for (int i = 0; i < 3; i++) slotValid[i] = InspectSlot((JourneyArea)i, out slotStatus[i]); }
        private string SlotPath(JourneyArea area)
        {
            string file = area == JourneyArea.Floor01 ? "floor01-v10.json" : area == JourneyArea.Campus ? "campus-v10.json" : "trainingoffice-v10.json";
            return JourneySession.ContinuePath(Path.Combine(StorageDirectoryOverride ?? JourneySession.DefaultStorage,file));
        }
        private DateTime SlotTime(JourneyArea area)
        {
            try { return File.GetLastWriteTimeUtc(SlotPath(area)); }
            catch (IOException) { return DateTime.MinValue; }
            catch (UnauthorizedAccessException) { return DateTime.MinValue; }
        }
        private string SlotSummary() => string.Join("\n", slotStatus);
        internal bool InspectSlot(JourneyArea area, out string status)
        {
            string name = area == JourneyArea.Floor01 ? "Floor01" : area == JourneyArea.Campus ? "Campus" : "Phòng Đào tạo";
            try
            {
                string path = SlotPath(area);
                if (!File.Exists(path)) { status = name + "   ·   Chưa có bản lưu"; return false; }
                if (new FileInfo(path).Length > 1024 * 1024 || definitions.Length != 17) throw new InvalidDataException("Dữ liệu hoặc cấu hình không hợp lệ.");
                string json = File.ReadAllText(path, new System.Text.UTF8Encoding(false, true));
                string objective;
                string timestamp;
                if (area == JourneyArea.Floor01)
                {
                    var data = SaveJson.Read<Floor01SaveData>(json);
                    if (data.version != 2) throw new InvalidDataException("Save V1 chỉ mở bằng bản V1.");
                    Floor01SaveSystem.ValidateSnapshot(data, definitions, new[] { "Key_A101", "Key_A102", "Key_Lab" }, 12);
                    objective = data.t3 != null && data.t3.intro > 0 && data.t3.intro < 6
                        ? "Tìm hiểu chuyện gì đang xảy ra"
                        : definitions.FirstOrDefault(q => !(data.facts ?? Array.Empty<string>()).Contains(q.CompletionEvent))?.Title
                            ?? (data.t3 == null ? "Rời khỏi T3" : T3Expansion.Milestones[Mathf.Clamp(data.t3.stage,0,T3Expansion.Milestones.Length-1)]);
                    timestamp = data.savedUtc;
                }
                else
                {
                    var data = SaveJson.Read<JourneyCheckpoint>(json, area == JourneyArea.Campus);
                    if (data.version != 2) throw new InvalidDataException("Save V1 chỉ mở bằng bản V1.");
                    JourneySession.ValidateCheckpoint(data, area == JourneyArea.TrainingOffice, "Assets/_Project/Scenes/Campus_Prototype.unity", "Assets/_Project/Scenes/TrainingOffice_Prototype.unity", definitions, 12);
                    objective = area == JourneyArea.Campus
                        ? ((data.officeFacts?.Length ?? 0) >= 3 ? "Đến cổng Tây Bắc" : (data.campusFacts?.Length ?? 0) >= 3 ? "Đến Phòng Đào tạo" : "Khảo sát khuôn viên")
                        : ((data.officeFacts?.Length ?? 0) >= 3 ? "Trở về khuôn viên" : "Khảo sát Phòng Đào tạo");
                    timestamp = data.floor?.savedUtc;
                }
                var date = DateTimeOffset.TryParse(timestamp,out var recorded) ? recorded.LocalDateTime : File.GetLastWriteTime(path);
                status = name + "   ·   " + date.ToString("dd/MM/yyyy  HH:mm") +
                    (path.EndsWith("-v10.json", StringComparison.Ordinal) ? "" : "   ·   Bản lưu cũ") + "\n" + objective;
                return true;
            }
            catch (Exception ex) { status = name + ": không thể tải — " + ex.Message; return false; }
        }
        private void Act(string action)
        {
            if (loader.IsLoading || journey != null && journey.IsLoading) return;
            if (action.StartsWith("ask-")) { confirmationOrigin = page; confirm = action.Substring(4); page = "confirm"; Render(); return; }
            if (action == "cancel-confirm") { page = confirmationOrigin; Render(); return; }
            if (action == "yes") { action = confirm; confirm = ""; page = "progress"; }
            if (action.StartsWith("slot-"))
            {
                var area = (JourneyArea)int.Parse(action.Substring(5));
                if (menu != null)
                {
                    if (!InspectSlot(area, out error)) { page = "error"; return; }
                    error = "";
                    pendingContinue = area; page = ""; panel.Hide(); menu.SetExternalModal(false); menu.RequestStart();
                    if (!loader.IsLoading) { pendingContinue = null; error = "Không thể bắt đầu tải Floor01."; page = "error"; }
                }
                else { journey.TryContinue(area); page = "progress"; }
                return;
            }
            switch (action)
            {
                case "ending-good": journey.ChooseStoryEnding(MidnightEnding.Good); break;
                case "ending-normal": journey.ChooseStoryEnding(MidnightEnding.Normal); break;
                case "ending-bad": journey.ChooseStoryEnding(MidnightEnding.Bad); break;
                case "ending-back": journey.CancelStoryChoice(); break;
                case "credits": creditsOpen = true; break;
                case "credits-back": creditsOpen = false; break;
                case "back": Back(); break;
                case "difficulty": page="difficulty"; break;
                case "difficulty-easy": EscapeDifficulty.Select(1); break;
                case "difficulty-normal": EscapeDifficulty.Select(0); break;
                case "difficulty-hard": EscapeDifficulty.Select(2); break;
                case "progress": RefreshSlots(); entry.ui.OpenExternalMenu(QuestModal.Progress); page = "progress"; break;
                case "settings": entry.ui.OpenExternalMenu(QuestModal.Settings); SettingsMenu(); break;
                case "save": if (journey.HasCurrentSave) { confirmationOrigin = page; confirm = "save-now"; page = "confirm"; } else { journey.TrySave(); RefreshSlots(); } break;
                case "save-now": journey.TrySave(true); RefreshSlots(); break;
                case "new": journey.TryNewGame(true); break;
                case "menu": journey?.TryReturnToMenu(); break;
                case "retry": journey?.TryRetry(); break;
                case "replay": journey?.TryNewGame(true); break;
                case "recover": journey?.TryRecover(); break;
                case "quit": if (Application.isEditor) { error = "Đang chạy trong Unity Editor; Editor và phiên chơi vẫn mở."; page = "error"; } else Application.Quit(); break;
                case "horror-effects": CaptureDraft(); GuardCaptureSequence.ReduceEffects = !GuardCaptureSequence.ReduceEffects; RenderSettings(); break;
                case "frame-limit":
                    CaptureDraft(); draft.frameLimit = FrameLimits[(Array.IndexOf(FrameLimits,draft.frameLimit)+1)%FrameLimits.Length]; RenderSettings(); break;
                case "exposure":
                    CaptureDraft(); draft.exposure = draft.exposure >= 1 ? -1 : Mathf.Min(1,draft.exposure + .25f); RenderSettings(); break;
                case "quality": CaptureDraft(); draft.quality = (draft.quality + 1) % QualitySettings.names.Length; RenderSettings(); break;
                case "fullscreen": CaptureDraft(); draft.fullscreen = !draft.fullscreen; RenderSettings(); break;
                case "resolution":
                    CaptureDraft(); var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Concat(new[] { new Vector2Int(defaults.width, defaults.height) }).Where(s => s.x >= 640 && s.y >= 360 && s.x <= 16384 && s.y <= 8640).Distinct().ToArray();
                    int index = Array.IndexOf(sizes, new Vector2Int(draft.width, draft.height)); var size = sizes[(index + 1) % sizes.Length]; draft.width = size.x; draft.height = size.y; RenderSettings(); break;
                case "defaults": draft = defaults.Copy(); RenderSettings(); break;
                case "apply":
                    CaptureDraft(); beforeDisplay = applied.Copy(); ApplyRuntime(draft, true);
                    if (draft.width != applied.width || draft.height != applied.height || draft.fullscreen != applied.fullscreen) { displayDeadline = Time.unscaledTime + 15; page = "display"; }
                    else { applied = draft.Copy(); if (PersistSettings()) Back(); } break;
                case "keep-display": applied = draft.Copy(); displayDeadline = 0; if (PersistSettings()) Back(); break;
                case "revert-display": RevertDisplay(); break;
            }
            Render();
        }
        private void CaptureDraft() { draft.volume = panel.Volume; draft.sensitivity = panel.Sensitivity; }
        private bool PersistSettings()
        {
            try { GameSettings.Write(applied, PreferencesKey); return true; }
            catch (Exception ex) { error = "Không thể lưu cài đặt: " + ex.Message; page = "error"; return false; }
        }
        private void RenderSettings() { page = "settings"; Render(); panel.SetSettings(draft.volume, draft.sensitivity); }
        private void RevertDisplay() { if (beforeDisplay != null) { applied = beforeDisplay.Copy(); ApplyRuntime(applied, true); } displayDeadline = 0; draft = applied.Copy(); RenderSettings(); }
        private void ApplyRuntime(GameSettingsData data, bool display)
        {
            AudioListener.volume = data.volume;
            QualitySettings.SetQualityLevel(data.quality,true);
            QualitySettings.vSyncCount = data.frameLimit == 0 ? defaultVSync : 0;
            Application.targetFrameRate = data.frameLimit == 0 ? -1 : data.frameLimit;
            if (display) Screen.SetResolution(data.width,data.height,data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            ApplySensitivity(data.sensitivity);
            ApplyExposure(data.exposure);
        }
        private void ResetExposure()
        {
            if (exposureVolume) { exposureVolume.enabled = false; Destroy(exposureVolume.gameObject); }
            if (exposureProfile) Destroy(exposureProfile);
            exposureVolume = null; exposureProfile = null; exposureControl = null;
            ApplyExposure(applied.exposure);
        }
        private void ApplyExposure(float amount)
        {
            if (!exposureVolume && Mathf.Approximately(amount,0)) return;
            Camera camera = entry ? entry.viewCamera : null;
            if (!camera && menu)
                camera = menu.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true))
                    .FirstOrDefault(c => c.name == "MenuBackdropCamera");
            if (!camera || !camera.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData)) return;
            if (menu && !cameraData.renderPostProcessing) cameraData.renderPostProcessing = true;
            if (!cameraData.renderPostProcessing) return;
            if (!exposureVolume)
            {
                var stack = VolumeManager.instance.CreateStack();
                var volumeTrigger = cameraData.volumeTrigger ? cameraData.volumeTrigger : camera.transform;
                VolumeManager.instance.Update(stack,volumeTrigger,cameraData.volumeLayerMask);
                originalExposure = stack.GetComponent<ColorAdjustments>().postExposure.value;
                VolumeManager.instance.DestroyStack(stack);
                var go = new GameObject("Player display exposure");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,camera.gameObject.scene);
                exposureProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                exposureControl = exposureProfile.Add<ColorAdjustments>(false);
                exposureVolume = go.AddComponent<Volume>();
                exposureVolume.isGlobal = true;
                exposureVolume.priority = 999;
                exposureVolume.sharedProfile = exposureProfile;
            }
            exposureVolume.enabled = !Mathf.Approximately(amount,0);
            exposureControl.postExposure.Override(originalExposure + amount);
        }
        private void ApplySensitivity(float? value = null) { if (entry != null && entry.viewCamera != null) entry.viewCamera.GetComponent<ThirdPersonCameraFollow>().LookSensitivity = value ?? applied.sensitivity; }
        private void Back()
        {
            if (displayDeadline > 0) { RevertDisplay(); return; }
            error = ""; page = ""; if (entry != null) entry.ui.CloseModal(); if (panel != null) panel.Hide(); if (menu != null) menu.SetExternalModal(false);
        }
        private void OnDestroy()
        {
            if (exposureProfile) Destroy(exposureProfile);
            if (loader != null) loader.SceneLoadFailed -= Failed;
            if (loader != null) loader.SceneLoaded -= Loaded;
            if (entry != null) entry.ui.ExternalPresentationBound = false;
            if (menu != null) { menu.ContinueRequested -= ContinueMenu; menu.LoadRequested -= LoadMenu; menu.HelpRequested -= HelpMenu; menu.SettingsRequested -= SettingsMenu; menu.StartRequested -= NoteStart; }
            if (panel != null) panel.Requested -= Act;
        }
    }
}
