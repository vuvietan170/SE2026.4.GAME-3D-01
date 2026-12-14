using System;
using System.IO;
using System.Linq;
using HUSEscape.Core;
using HUSEscape.Persistence;
using HUSEscape.Player;
using HUSEscape.AI;
using HUSEscape.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HUSEscape.World
{
    public enum JourneyOutcome { Playing, Caught, Won }
    public enum JourneyArea { Floor01, Campus, TrainingOffice }
    [Serializable] public sealed class JourneyCheckpoint
    {
        public int version = 1;
        public string scenePath;
        public Floor01SaveData floor;
        public string[] campusFacts;
        public string[] officeFacts;
        public Vector3 position;
        public float yaw;
    }

    /// <summary>Commits checkpoint data only after its destination has restored successfully.</summary>
    [DisallowMultipleComponent]
    public sealed class JourneySession : MonoBehaviour, IGameplayPauseOwner
    {
        private sealed class Proposal
        {
            internal string Path;
            internal Floor01SaveData Floor;
            internal string[] Campus = Array.Empty<string>(), Office = Array.Empty<string>();
            internal JourneyCheckpoint Pose;
            internal bool Fresh, Menu;
        }
        private sealed class Travel
        {
            internal Proposal Proposed, Before;
            internal JourneySceneEntry Source;
            internal bool OwnsGate;
            internal HUSEscape.Player.GameplayInputGate.Snapshot InputBefore;
        }
        public const string MenuPath = "Assets/_Project/Scenes/MainMenu/MainMenu.unity";
        public JourneyOutcome Outcome { get; private set; }
        public bool IsPauseOpen => Outcome != JourneyOutcome.Playing;
        private bool retiring;
        private GameBootstrap bootstrap;
        private GameManager manager;
        private SceneLoader loader;
        private JourneySceneEntry current;
        private Floor01SaveData floor;
        private Travel travel;
        private bool applying;
        private Proposal recovery;
        private string floorPath, campusPath, officePath;
        private string[] campusMemory = Array.Empty<string>(), officeMemory = Array.Empty<string>();
        public string OfficeSavePath => Path.Combine(StorageRoot, "trainingoffice-v10.json");
        public bool HasOfficeSave => File.Exists(OfficeSavePath);
        public bool IsTrainingOffice => current != null && current.isTrainingOffice;
        public JourneyArea Area => IsTrainingOffice ? JourneyArea.TrainingOffice : IsCampus ? JourneyArea.Campus : JourneyArea.Floor01;
        public string CurrentSaveFile => IsTrainingOffice ? "trainingoffice-v10.json" : IsCampus ? "campus-v10.json" : "floor01-v10.json";
        internal string StorageDirectoryOverride { get; set; }
        internal static string DefaultStorage => Path.Combine(Application.persistentDataPath, "MidnightV37");
        private string StorageRoot => StorageDirectoryOverride ?? DefaultStorage;
        public string CampusSavePath => Path.Combine(StorageRoot, "campus-v10.json");
        public string FloorSavePath => current != null && current.floorSave != null ? current.floorSave.SavePath : Path.Combine(StorageRoot, "floor01-v10.json");
        public bool HasCampusSave => File.Exists(CampusSavePath);
        public bool HasFloorSave => File.Exists(FloorSavePath);
        public bool IsCampus => current != null && current.isCampus;
        public bool IsLoading => travel != null || applying;
        public bool RecoveryRequired { get; private set; }
        public string RecoveryScenePath => recovery?.Path;
        internal static string ContinuePath(string slot)
        {
            if (File.Exists(slot)) return slot;
            for (int version = 9; version >= 2; version--)
            {
                string prior = slot.Replace("-v10.json", "-v" + version + ".json");
                if (File.Exists(prior)) return prior;
            }
            if (string.Equals(Path.GetDirectoryName(slot), DefaultStorage, StringComparison.OrdinalIgnoreCase))
            {
                var v36 = Path.Combine(Application.persistentDataPath, "MidnightV36", Path.GetFileName(slot));
                if (File.Exists(v36)) return v36;
                var v35 = Path.Combine(Application.persistentDataPath, "MidnightV35", Path.GetFileName(slot));
                if (File.Exists(v35)) return v35;
                var v34 = Path.Combine(Application.persistentDataPath, "MidnightV34", Path.GetFileName(slot));
                if (File.Exists(v34)) return v34;
                var v33 = Path.Combine(Application.persistentDataPath, "MidnightV33", Path.GetFileName(slot));
                if (File.Exists(v33)) return v33;
                var v32 = Path.Combine(Application.persistentDataPath, "MidnightV32", Path.GetFileName(slot));
                if (File.Exists(v32)) return v32;
                var v31 = Path.Combine(Application.persistentDataPath, "MidnightV31", Path.GetFileName(slot));
                if (File.Exists(v31)) return v31;
                var old = Path.Combine(Application.persistentDataPath, Path.GetFileName(slot));
                if (File.Exists(old)) return old;
                for (int version = 9; version >= 2; version--)
                {
                    var prior = old.Replace("-v10.json", "-v" + version + ".json");
                    if (File.Exists(prior)) return prior;
                }
            }
            return slot;
        }

        public bool HasCurrentSave => IsTrainingOffice ? HasOfficeSave : IsCampus ? HasCampusSave : HasFloorSave;
        public string LastMessage { get; private set; } = "Lưu thủ công; chuyển Scene không ghi file.";
        public SceneLoader Loader => loader;
        internal GameBootstrap OwnerCore => bootstrap;
        private ApplicationPanel outcomePresentation;
        private bool startupRestore;
        internal void BindPresentation(ApplicationPanel view) { outcomePresentation = view; }
        // Give callers data, never a mutable reference to committed state.
        public Floor01SaveData FloorSnapshot => Copy(floor);
        private static T Copy<T>(T data) where T : class => data == null ? null : JsonUtility.FromJson<T>(JsonUtility.ToJson(data));

        private Floor01SaveData SnapshotOutsideT3()
        {
            var saved = Copy(floor);
            if (saved?.t3 != null && current && current.Gadgets) saved.t3 = current.Gadgets.Capture();
            return saved;
        }

        internal void Initialize(GameBootstrap core)
        {
            if (loader != null) return;
            if (FindObjectsByType<JourneySession>(FindObjectsInactive.Include).Any(s => s != this))
                throw new InvalidOperationException("A JourneySession already owns this journey.");
            if (!core.TryGetServices(out var services, out var sceneLoader) || sceneLoader.IsLoading ||
                (services.CurrentState != GameState.Ready && services.CurrentState != GameState.Playing))
                throw new InvalidOperationException("Core services must finish loading before journey initialization.");
            if (services.CurrentState == GameState.Ready && !services.TryChangeState(GameState.Playing))
                throw new InvalidOperationException("Core could not enter Playing.");
            bootstrap = core; manager = services; loader = sceneLoader;
            // Direct scene play creates the same menu flow on its existing Core, never a second owner.
            if (core.GetComponent<MainMenuFlow>() == null) core.gameObject.AddComponent<MainMenuFlow>().ConfigureOwner(core);
            loader.SceneLoaded += Loaded; loader.SceneLoadFailed += Failed; DontDestroyOnLoad(gameObject);
        }
        internal void Detach(JourneySceneEntry entry) { if (current == entry) current = null; }
        private Proposal LiveSnapshot()
        {
            if (current == null) return recovery;
            return new Proposal {
                Path = current.gameObject.scene.path,
                Floor = current.floorSave != null ? current.floorSave.CaptureForRestore() : SnapshotOutsideT3(),
                Campus = current.isCampus || current.isTrainingOffice ? current.quests.CaptureCampusFacts() : campusMemory.ToArray(),
                Office = current.isTrainingOffice ? current.quests.CaptureOfficeFacts() : officeMemory.ToArray(),
                Pose = new JourneyCheckpoint { position = current.player.transform.position, yaw = current.player.transform.eulerAngles.y }
            };
        }
        private static void CheckEntry(JourneySceneEntry entry)
        {
            if (entry == null || !entry.isActiveAndEnabled || entry.player == null || entry.inventory == null || entry.quests == null || entry.ui == null ||
                entry.spawn == null || entry.viewCamera == null || entry.Gate == null || !entry.ui.CanBindJourney(entry.quests, entry.Gate) || entry.guards == null || entry.guards.Any(g => g == null) ||
                (!entry.isCampus && !entry.isTrainingOffice && entry.floorSave == null) || (entry.isCampus && entry.isTrainingOffice))
                throw new InvalidOperationException("Scene đích thiếu liên kết hành trình.");
        }
        internal void Attach(JourneySceneEntry entry)
        {
            if (IsLoading || RecoveryRequired || loader == null || loader.IsLoading || manager.CurrentState != GameState.Playing || current == entry) return;
            try
            {
                ApplyAndCommit(entry, new Proposal { Path = entry.gameObject.scene.path, Floor = Copy(floor), Campus = campusMemory.ToArray(), Office = officeMemory.ToArray() });
            }
            catch (Exception error)
            {
                recovery = new Proposal { Path = entry.gameObject.scene.path, Floor = Copy(floor), Campus = campusMemory.ToArray(), Office = officeMemory.ToArray() };
                EnterRecovery(error.Message, entry);
            }
        }
        private void ApplyAndCommit(JourneySceneEntry entry, Proposal proposed)
        {
            if (applying) throw new InvalidOperationException("Restore is already in progress.");
            applying = true;
            try
            {
                CheckEntry(entry);
                if (proposed.Floor != null)
                    Floor01SaveSystem.ValidateSnapshot(proposed.Floor, entry.quests.Definitions, new[] { "Key_A101", "Key_A102", "Key_Lab" }, entry.inventory.Capacity);
                if (entry.actorRoot != null) entry.actorRoot.SetActive(true); // Awake prepares actor-owned state.
                entry.Gate.Bind(bootstrap);
                if (current != entry) entry.Gate.HoldForTravel();
                if (StorageDirectoryOverride != null && entry.floorSave != null) entry.floorSave.StorageDirectoryOverride = StorageDirectoryOverride;
                // World-area restore has no puzzle side effects, and resolves pose before touching facts.
                if (entry.isCampus || entry.isTrainingOffice)
                {
                    var position = proposed.Pose != null ? proposed.Pose.position : entry.spawn.position;
                    float yaw = proposed.Pose != null ? proposed.Pose.yaw : entry.spawn.eulerAngles.y;
                    Place(entry, position, yaw);
                    if (proposed.Floor != null) { entry.inventory.RestoreItems(proposed.Floor.inventory); entry.quests.RestoreFacts(proposed.Floor.facts); }
                    entry.quests.RestoreAreas(proposed.Campus, proposed.Floor != null, proposed.Office, entry.isTrainingOffice);
                    foreach (var guard in entry.guards) guard.Bind(entry.player.transform);
                }
                else if (proposed.Fresh) entry.floorSave.RestoreFreshForTravel();
                else if (proposed.Floor != null) entry.floorSave.RestoreForTravel(proposed.Floor);
                // Everything that can reject the checkpoint ran before these committed fields change.
                floor = Copy(proposed.Floor); campusMemory = proposed.Campus.ToArray(); officeMemory = proposed.Office.ToArray();
                UnbindGuards();
                current = entry;
                // A world-area entry can already own a portable T3Expansion when
                // restoring into the same scene. Its gadgets do not drive T3 objectives.
                T3 = null;
                if (entry.isCampus || entry.isTrainingOffice)
                {
                    if (!entry.Gadgets) entry.Gadgets = entry.gameObject.AddComponent<T3Expansion>();
                    entry.Gadgets.BindPortable(entry, proposed.Floor?.t3);
                }
                else
                {
                    T3 = entry.gameObject.scene.GetRootGameObjects().Select(root => root.GetComponent<T3Expansion>()).FirstOrDefault(v => v);
                    if (T3)
                    {
                        entry.Gadgets = T3;
                        T3.BindPlayer();
                    }
                }
                entry.ui.BindExpansion(T3);
                foreach (var guard in entry.guards)
                {
                    guard.Difficulty = proposed.Floor?.t3?.difficulty ?? HUSEscape.Player.EscapeDifficulty.Preferred;
                    guard.Bind(entry.player.transform);
                    guard.PlayerCaught += Caught;
                    GuardCaptureSequence.Equip(guard);
                }
                Outcome = JourneyOutcome.Playing;
                floorPath = entry.floorPath; campusPath = entry.campusPath; officePath = entry.officePath;
                recovery = null; RecoveryRequired = false;
                entry.Bind(this);
                // Floor restore already notified its UI through Restored. Calling it
                // again would replay an objective notice when Continue crosses scenes.
                bool world = entry.isCampus || entry.isTrainingOffice;
                if (world && proposed.Floor == null) LastMessage = "Khu vực mở trực tiếp: hãy Continue trong F5 hoặc New Game từ Floor 01.";
                if (world || (!proposed.Fresh && proposed.Floor == null))
                    entry.ui.ProgressRestored((world && proposed.Pose == null) || (!world && proposed.Floor == null));
                entry.Gate.ReleaseAfterFrame();
            }
            finally { applying = false; }
        }
        public T3Expansion T3 { get; private set; }
        public bool TryLeaveFloor()
        {
            if (Outcome != JourneyOutcome.Playing || IsLoading || RecoveryRequired || current == null || current.isCampus || current.isTrainingOffice) return Reject("Không thể rời Floor 01 lúc này.");
            if (!current.quests.IsComplete) return Reject("Hoàn thành đủ 17 mục tiêu tầng 1 trước khi ra Campus.");
            if (!T3 || !T3.ReadyToLeave) return Reject("Lấy thẻ an ninh ở sảnh và hoàn tất tầng 2, tầng 3 trước khi ra Campus.");
            try
            {
                var snapshot = current.floorSave.CaptureForTravel();
                if (!snapshot.lab.complete) return Reject("Chưa xác nhận hoàn thành LAB.");
                return Begin(new Proposal { Path = campusPath, Floor = snapshot });
            }
            catch (Exception error) { return Reject(error.Message); }
        }
        public bool TryEnterOffice()
        {
            if (Outcome != JourneyOutcome.Playing || IsLoading || RecoveryRequired || !IsCampus || floor == null) return Reject("Hãy đến Phòng Đào tạo từ một hành trình Campus hợp lệ.");
            if (current.quests.CampusIndex < 3) return Reject("Khảo sát sân trường, sơ đồ và biển hướng trước khi vào.");
            return Begin(new Proposal { Path = officePath, Floor = SnapshotOutsideT3(), Campus = current.quests.CaptureCampusFacts(), Office = officeMemory.ToArray() });
        }
        public bool TryReturnCampus()
        {
            if (Outcome != JourneyOutcome.Playing || IsLoading || RecoveryRequired || !IsTrainingOffice || floor == null) return Reject("Chưa thể trở về Campus.");
            return Begin(new Proposal { Path = campusPath, Floor = SnapshotOutsideT3(), Campus = current.quests.CaptureCampusFacts(), Office = current.quests.CaptureOfficeFacts(),
                Pose = new JourneyCheckpoint { position = new Vector3(16, 1.08f, 51), yaw = 180 } });
        }
        private bool Begin(Proposal proposed, bool allowBlocked = false)
        {
            if (IsLoading || loader == null || loader.IsLoading || (current == null && !RecoveryRequired)) return Reject("Đang tải Scene hoặc không có phiên để chuyển.");
            if (!allowBlocked && current != null && current.Gate.IsBlocked && current.ui.Mode == HUSEscape.Quests.QuestModal.None)
                return Reject("Hãy chờ input được mở lại trước khi chuyển khu vực.");
            Travel accepted;
            try
            {
                accepted = new Travel { Proposed = proposed, Before = LiveSnapshot(), Source = current, OwnsGate = current != null && !current.Gate.IsBlocked };
                if (current != null) accepted.InputBefore = current.Gate.CaptureSnapshot();
                if (accepted.Before == null) return Reject("Không có checkpoint phục hồi.");
            }
            catch (Exception captureError) { return Reject("Không thể chụp phiên hiện tại: " + captureError.Message); }
            travel = accepted;
            if (accepted.Source != null) accepted.Source.Gate.Acquire(this);
            if (!loader.TryLoadScene(proposed.Path, proposed.Menu ? GameState.Ready : GameState.Playing, out string error))
            {
                // A synchronous backend failure may already have called Failed.
                if (ReferenceEquals(travel, accepted)) Abort(accepted, error);
                return false;
            }
            if (ReferenceEquals(travel, accepted)) LastMessage = "Đang chuyển khu vực…";
            return !RecoveryRequired || IsLoading;
        }
        private void Update()
        {
            if (!IsLoading && !RecoveryRequired && current != null && IsPauseOpen)
            {
                // A disabled gate may release UI leases; a terminal result must still keep actors frozen.
                current.Gate.Acquire(this);
                if (current.Gate.ConsumeUi("Submit", this))
                { if (Outcome == JourneyOutcome.Caught) TryRetry(); else TryNewGame(true); }
                else if (current.Gate.ConsumeUi("Cancel", this)) TryReturnToMenu();
            }
            // Closing a source modal cannot release the travel pause while native loading is pending.
            if (travel != null && travel.Source != null) travel.Source.Gate.Acquire(this);
        }
        private void Loaded(string path)
        {
            var accepted = travel;
            if (accepted == null || path != accepted.Proposed.Path) return;
            if (accepted.Proposed.Menu)
            {
                var menu = SceneManager.GetSceneByPath(MenuPath);
                if (!menu.IsValid() || !menu.isLoaded || menu != SceneManager.GetActiveScene() ||
                    menu.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MainMenuView>(true)).Count() != 1)
                { Abort(accepted, "Scene menu thiếu view hợp lệ."); return; }
                CompleteReturnToMenu(accepted); return;
            }
            var entries = FindObjectsByType<JourneySceneEntry>().Where(e => e.gameObject.scene.path == path).ToArray();
            JourneySceneEntry target = entries.Length == 1 ? entries[0] : null;
            // A surviving source (test/additive backend) must release its global pause before destination Awake.
            if (accepted.Source != null) accepted.Source.Gate.ReleaseImmediately();
            try
            {
                if (target == null) throw new InvalidOperationException("Scene đích thiếu hoặc trùng JourneySceneEntry.");
                ApplyAndCommit(target, accepted.Proposed);
                travel = null;
                if (accepted.Source != null && accepted.Source != target) accepted.Source.ui.CloseModal();
                LastMessage = "Đã chuyển khu vực. Tiến trình chưa tự động ghi vào đĩa.";
            }
            catch (Exception error) { Abort(accepted, "Không thể khôi phục khu vực: " + error.Message, target); }
        }
        private void Failed(string path, string error)
        {
            var accepted = travel;
            if (accepted != null && path == accepted.Proposed.Path) Abort(accepted, error);
        }
        private void Abort(Travel accepted, string error, JourneySceneEntry target = null)
        {
            if (!ReferenceEquals(travel, accepted)) return;
            travel = null;
            if (accepted.Source != null && accepted.Source.gameObject.scene.IsValid() && accepted.Source.gameObject.scene.isLoaded &&
                (accepted.Source.floorSave == null || !accepted.Source.floorSave.RecoveryRequired))
            {
                current = accepted.Source;
                // A menu load commits Ready before view validation. A surviving gameplay
                // scene needs Playing again; its restored modal/result lease will pause it if required.
                if (accepted.Proposed.Menu && manager.CurrentState == GameState.Ready)
                    manager.TryChangeState(GameState.Playing);
                if (target != null && target != current) Quarantine(target);
                current.Gate.RestoreSnapshot(accepted.InputBefore);
                if (accepted.OwnsGate) current.Gate.HoldForTravel();
                if (accepted.OwnsGate || current.ui.Mode == HUSEscape.Quests.QuestModal.None) current.Gate.ReleaseAfterFrame();
                // Keep an open modal's lease; if the user closed it during loading,
                // finish that close instead of restoring an invisible permanent pause.
                Reject(error + " Phiên trước được giữ nguyên.");
            }
            else { recovery = accepted.Before; EnterRecovery(error, target); }
        }
        private void EnterRecovery(string error, JourneySceneEntry target)
        {
            current = null; RecoveryRequired = true;
            Quarantine(target);
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Reject(error + " Scene trước không còn khả dụng. Chọn tải lại checkpoint phiên trước để phục hồi; không có rollback scene.");
        }
        private static void Quarantine(JourneySceneEntry target)
        {
            if (target == null) return;
            target.StopAllCoroutines(); target.enabled = false;
            if (target.player != null && target.Gate != null) target.Gate.ReleaseImmediately();
            if (target.ui != null) target.ui.enabled = false;
            if (target.actorRoot != null) target.actorRoot.SetActive(false);
            else
            {
                if (target.player != null) target.player.gameObject.SetActive(false);
                if (target.viewCamera != null) target.viewCamera.gameObject.SetActive(false);
            }
        }
        public bool TryRecover()
        {
            if (!RecoveryRequired || recovery == null) return Reject("Không có phiên cần phục hồi.");
            return Begin(recovery);
        }
        private bool Reject(string message) { LastMessage = message; return false; }
        /// <summary>Current context uses the original Floor V1 slot or the explicit Campus slot.</summary>
        public bool TrySave(bool overwrite = false)
        {
            if (IsPauseOpen || IsLoading || RecoveryRequired || current == null) return Reject("Đang tải khu vực hoặc phiên đã kết thúc.");
            if (!IsCampus && !IsTrainingOffice) { bool result = current.floorSave.TrySave(overwrite); LastMessage = current.floorSave.LastMessage; return result; }
            try
            {
                var budget = current.Gadgets ? current.Gadgets.budget : null;
                if (!current.player.isGrounded || budget && (budget.Gliding || budget.Landing || budget.HandlingItem) ||
                    !Safe(current.player.transform.position)) return Reject("Hãy hạ cánh và đứng trên nền thoáng trước khi lưu.");
                string slot = IsTrainingOffice ? OfficeSavePath : CampusSavePath;
                if (File.Exists(slot) && !overwrite) return Reject("Cần xác nhận ghi đè slot khu vực hiện tại.");
                var data = new JourneyCheckpoint { version = 2, scenePath = IsTrainingOffice ? officePath : campusPath, floor = SnapshotOutsideT3(), campusFacts = current.quests.CaptureCampusFacts(), officeFacts = IsTrainingOffice ? current.quests.CaptureOfficeFacts() : officeMemory, position = current.player.transform.position, yaw = current.player.transform.eulerAngles.y };
                Validate(data, IsTrainingOffice); Directory.CreateDirectory(StorageRoot);
                string staging = slot + ".pending";
                File.WriteAllText(staging, JsonUtility.ToJson(data, true), new System.Text.UTF8Encoding(false));
                if (File.Exists(slot)) File.Replace(staging, slot, slot + ".previous"); else File.Move(staging, slot);
                LastMessage = "Đã lưu khu vực hiện tại; các slot khác được giữ nguyên."; return true;
            }
            catch (Exception e) { return Reject("Không thể lưu Campus: " + e.Message); }
        }
        private void Validate(JourneyCheckpoint data, bool office = false)
            => ValidateCheckpoint(data, office, campusPath, officePath, current.quests.Definitions, current.inventory.Capacity);
        internal static void ValidateCheckpoint(JourneyCheckpoint data, bool office, string campusPath, string officePath, System.Collections.Generic.IReadOnlyList<HUSEscape.Quests.QuestDefinition> definitions, int capacity)
        {
            if (data == null || data.version != 1 && data.version != 2 || data.scenePath != (office ? officePath : campusPath) || data.floor == null || data.floor.lab == null || !data.floor.lab.complete || data.campusFacts == null ||
                data.campusFacts.Distinct().Count() != data.campusFacts.Length || data.campusFacts.Any(f => f != "campus:courtyard" && f != "campus:map" && f != "campus:direction") ||
                !Finite(data.position.x) || !Finite(data.position.y) || !Finite(data.position.z) || !Finite(data.yaw) || data.position.x < (office ? -8 : -28) || data.position.x > (office ? 8 : 28) || data.position.z < 0 || data.position.z > (office ? 24 : 68) || data.position.y < .5f || data.position.y > 5)
                throw new InvalidDataException("Save Campus hỏng, sai phiên bản, Scene hoặc trạng thái.");
            if ((office && (data.campusFacts.Length != 3 || data.officeFacts == null)) || (data.officeFacts != null && ((data.officeFacts.Length > 0 && data.campusFacts.Length != 3) || data.officeFacts.Distinct().Count() != data.officeFacts.Length ||
                data.officeFacts.Any(f => f != "office:notice" && f != "office:document" && f != "office:computer") ||
                data.officeFacts.Contains("office:computer") && (!data.officeFacts.Contains("office:notice") || !data.officeFacts.Contains("office:document")))))
                throw new InvalidDataException("Invalid Training Office checkpoint.");
            Floor01SaveSystem.ValidateSnapshot(data.floor, definitions, new[] { "Key_A101", "Key_A102", "Key_Lab" }, capacity);
            if (data.version == 2)
            {
                if (data.floor.version != 2 || data.floor.t3 == null) throw new InvalidDataException("Thiếu dữ liệu ba tầng.");
                data.floor.t3.Validate(data.floor.lab.complete, true);
            }
        }
        private void ValidateFloor(Floor01SaveData data) => Floor01SaveSystem.ValidateSnapshot(data, current.quests.Definitions, new[] { "Key_A101", "Key_A102", "Key_Lab" }, current.inventory.Capacity);
        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        public bool TryContinue(bool campus) => TryContinue(campus ? JourneyArea.Campus : JourneyArea.Floor01);
        public bool TryContinue(JourneyArea area)
        {
            if (IsPauseOpen || !Enum.IsDefined(typeof(JourneyArea), area) || IsLoading || RecoveryRequired || current == null || loader.IsLoading)
                return Reject("Đang chuyển khu vực hoặc khu vực không hợp lệ.");
            bool campus = area == JourneyArea.Campus, office = area == JourneyArea.TrainingOffice;
            try
            {
                string path = ContinuePath(office ? OfficeSavePath : campus ? CampusSavePath : FloorSavePath);
                if (!File.Exists(path)) return Reject("Chưa có bản lưu cho khu vực đã chọn.");
                if (new FileInfo(path).Length > 1024 * 1024) return Reject("File lưu quá lớn.");
                string json = File.ReadAllText(path, new System.Text.UTF8Encoding(false, true));
                Proposal proposed;
                if (campus || office)
                {
                    var data = SaveJson.Read<JourneyCheckpoint>(json, campus); Validate(data, office);
                    if (data.version != 2) return Reject("Save V1 chỉ mở bằng bản HUS Escape V1.");
                    proposed = new Proposal { Path = office ? officePath : campusPath, Floor = data.floor, Campus = data.campusFacts,
                        Office = data.officeFacts ?? Array.Empty<string>(), Pose = data };
                }
                else
                {
                    var data = SaveJson.Read<Floor01SaveData>(json); ValidateFloor(data);
                    if (data.version != 2) return Reject("Save V1 chỉ mở bằng bản HUS Escape V1.");
                    if (Area == JourneyArea.Floor01)
                    {
                        var before = LiveSnapshot();
                        applying = true;
                        try
                        {
                            bool result;
                            if (startupRestore) { current.floorSave.RestoreForTravel(data); result = true; }
                            else result = current.floorSave.TryRestoreCheckpoint(data);
                            LastMessage = startupRestore && result ? "Đã Continue Floor01; bản lưu được giữ nguyên." : current.floorSave.LastMessage;
                            if (!result && current.floorSave.RecoveryRequired) { recovery = before; EnterRecovery(LastMessage, current); }
                            if (result) { floor = Copy(data); campusMemory = Array.Empty<string>(); officeMemory = Array.Empty<string>(); }
                            return result;
                        }
                        finally { applying = false; }
                    }
                    proposed = new Proposal { Path = floorPath, Floor = data };
                }
                if (Area != area) return Begin(proposed, startupRestore);
                // Same-scene Continue uses the same apply-before-commit rule. World pose
                // is checked before inventory/facts, so a rejected position changes nothing.
                ApplyAndCommit(current, proposed);
                LastMessage = "Đã Continue; không phát lại phần thưởng."; return true;
            }
            catch (Exception error)
            {
                if (current != null && current.floorSave != null && current.floorSave.RecoveryRequired)
                { recovery = LiveSnapshot(); EnterRecovery(error.Message, current); }
                return Reject("Không thể Continue: " + error.Message + " Không ghi đè file lưu.");
            }
        }
        /// <summary>Restores a menu-selected slot before newly created actors receive input.</summary>
        internal bool TryContinueFromMenu(JourneyArea area)
        {
            if (current == null || Area != JourneyArea.Floor01 || IsLoading || RecoveryRequired) return Reject("Chưa thể khởi tạo Continue.");
            current.Gate.HoldForTravel(); startupRestore = true;
            try
            {
                bool result = TryContinue(area);
                if (result && area == JourneyArea.Floor01) current.Gate.ReleaseAfterFrame();
                return result;
            }
            finally { startupRestore = false; }
        }
        internal void OpenMidnightFromMenu()
        {
            if (!current || !current.floorSave || !T3 || !T3.prologue) return;
            current.floorSave.RestoreFreshForTravel();
            LastMessage = "Bắt đầu Ca trực cuối • 17:42.";
        }

        public bool TryNewGame(bool confirmed)
        {
            if (!confirmed || IsLoading || RecoveryRequired || current == null || loader.IsLoading) return Reject("Cần xác nhận New Game khi không tải Scene.");
            if (IsPauseOpen) return Begin(new Proposal { Path = floorPath, Fresh = true }, true);
            if (!IsCampus && !IsTrainingOffice)
            {
                var before = LiveSnapshot();
                applying = true;
                try
                {
                    bool result = current.floorSave.TryNewGame(true); LastMessage = current.floorSave.LastMessage;
                    if (!result && current.floorSave.RecoveryRequired) { recovery = before; EnterRecovery(LastMessage, current); }
                    if (result) { floor = null; campusMemory = Array.Empty<string>(); officeMemory = Array.Empty<string>(); }
                    return result;
                }
                finally { applying = false; }
            }
            return Begin(new Proposal { Path = floorPath, Fresh = true });
        }
        /// <summary>Only the authored Campus gate can finish a valid completed journey.</summary>
        public bool TryEscape(MainGateExit gate)
        {
            if (retiring || IsPauseOpen || IsLoading || RecoveryRequired || !IsCampus || current.Gate.IsBlocked ||
                gate == null || !gate.isActiveAndEnabled || gate.entry != current ||
                gate.gameObject.scene != current.gameObject.scene || !gate.IsNear)
                return Reject("Hãy đến Cổng chính trong Campus khi có thể điều khiển.");
            if (floor?.t3 == null || floor.t3.stage != 6 || floor.lab == null || !floor.lab.complete || !current.quests.IsComplete || current.quests.CampusIndex != 3 || current.quests.OfficeIndex != 3 ||
                !current.quests.HasObserved("office:computer"))
                return Reject("Hoàn thành tuyến Floor 01, khám phá Campus và ba nhiệm vụ Phòng Đào tạo trước khi ra cổng.");
            if (gate.IsThreatened) return Reject("Đang bị phát hiện tại cổng — hãy khuất tầm nhìn và chờ mất dấu để thử lại.");
            if (!current.Gate.Acquire(this)) return Reject("Không thể kết thúc phiên lúc này.");
            Outcome = JourneyOutcome.Won; LastMessage = "Đã hoàn thành hành trình HUS Escape. Bản lưu trên đĩa được giữ nguyên.";
            return true;
        }
        public void ReportT3Failure(T3Expansion source, string message)
        {
            if (!T3 || source != T3 || retiring || IsPauseOpen || IsLoading || RecoveryRequired || current == null || current.Gate.IsBlocked)
                return;
            if (!current.Gate.Acquire(this)) return;
            Outcome = JourneyOutcome.Caught;
            if (current.Gadgets && current.Gadgets.Motion) current.Gadgets.Motion.ReactCaught();
            LastMessage = message;
        }
        private void Caught(PatrolGuard guard)
        {
            if (retiring || IsPauseOpen || IsLoading || RecoveryRequired || current == null ||
                !current.guards.Contains(guard) || guard.Target != current.player.transform || current.Gate.IsBlocked) return;
            var area=current;
            var sequence=area.gameObject.AddComponent<GuardCaptureSequence>();
            if (sequence.Begin(area,guard,() => ResolveGuardCatch(area))) return;
            Destroy(sequence);
            ResolveGuardCatch(area);
        }

        private void ResolveGuardCatch(JourneySceneEntry area)
        {
            if (current!=area || !area.Gate.Acquire(this)) return;
            if (current.Gadgets) current.Gadgets.ClearActiveEffects();
            Outcome = JourneyOutcome.Caught;
            if (current.Gadgets && current.Gadgets.Motion) current.Gadgets.Motion.ReactCaught();
            LastMessage = "Bạn đã bị bảo vệ bắt. Thử lại tại điểm vào khu vực, giữ nhiệm vụ và vật phẩm hiện tại.";
        }
        /// <summary>Reloads the area through SceneLoader; resets AI, preserves live progress, uses its safe entry spawn.</summary>
        public bool TryRetry()
        {
            if (retiring || Outcome != JourneyOutcome.Caught || IsLoading || RecoveryRequired || current == null)
                return Reject("Chỉ thử lại sau khi bị bắt và khi không tải Scene.");
            try
            {
                var retry = LiveSnapshot();
                retry.Pose = new JourneyCheckpoint { position = current.spawn.position, yaw = current.spawn.eulerAngles.y };
                if (!IsCampus && !IsTrainingOffice && retry.Floor != null)
                {
                    var anchor = current.spawn;
                    if (T3) retry.Floor.t3 = T3.RetryState(out anchor);
                    retry.Floor.playerPosition = anchor.position;
                    retry.Floor.playerYaw = anchor.eulerAngles.y;
                }
                return Begin(retry, true);
            }
            catch (Exception error) { return Reject("Không thể thử lại: " + error.Message); }
        }
        public bool TryReturnToMenu()
        {
            if (retiring || IsLoading || loader == null || loader.IsLoading) return Reject("Đang tải Scene.");
            return Begin(new Proposal { Path = MenuPath, Menu = true }, true);
        }
        private void UnbindGuards()
        {
            if (current == null || current.guards == null) return;
            foreach (var guard in current.guards) if (guard != null) guard.PlayerCaught -= Caught;
        }
        private void CompleteReturnToMenu(Travel accepted)
        {
            // Only clear confirmed state after the menu load has actually succeeded.
            retiring = true; UnbindGuards();
            if (accepted.Source != null)
            {
                accepted.Source.ui.CloseModal();
                accepted.Source.player.GetComponent<InventoryUI>()?.SetOpen(false);
                accepted.Source.Gate.ReleaseImmediately();
                if (accepted.Source.actorRoot != null) accepted.Source.actorRoot.SetActive(false);
            }
            travel = null; current = null; floor = null; recovery = null;
            campusMemory = officeMemory = Array.Empty<string>();
            Outcome = JourneyOutcome.Playing; RecoveryRequired = false;
            loader.SceneLoaded -= Loaded; loader.SceneLoadFailed -= Failed;
            // Menu always has an accessible cursor, irrespective of the gameplay cursor snapshot.
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Destroy(gameObject);
        }
        private static bool Safe(JourneySceneEntry entry, Vector3 position)
        {
            var cc = entry.player; float r = cc.radius - .03f; Vector3 c = position + cc.center, offset = Vector3.up * (cc.height * .5f - cc.radius);
            return !Physics.OverlapCapsule(c - offset, c + offset, r, ~0, QueryTriggerInteraction.Ignore).Any(x => !x.transform.IsChildOf(cc.transform)) &&
                Physics.SphereCast(c - offset, r, Vector3.down, out _, .3f, ~0, QueryTriggerInteraction.Ignore);
        }
        private bool Safe(Vector3 position) => Safe(current, position);
        private static void Place(JourneySceneEntry entry, Vector3 position, float yaw)
        {
            var cc = entry.player; bool enabled = cc.enabled; cc.enabled = false;
            try
            {
                Physics.SyncTransforms();
                if (!Safe(entry, position)) { position = entry.spawn.position; yaw = entry.spawn.eulerAngles.y; }
                if (!Safe(entry, position)) throw new InvalidDataException("Không có vị trí đứng an toàn.");
                cc.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0)); Physics.SyncTransforms();
            }
            finally { cc.enabled = enabled; }
        }
        private void OnGUI()
        {
            if (outcomePresentation != null) return;
            if (RecoveryRequired)
            {
                GUI.Box(new Rect(20, 20, Screen.width - 40, 140), LastMessage);
                GUI.enabled = !IsLoading;
                if (GUI.Button(new Rect(40, 105, 320, 40), "Tải lại checkpoint phiên trước")) TryRecover();
                GUI.enabled = true;
            }
            else if (IsPauseOpen && !IsLoading)
            {
                int depth = GUI.depth; GUI.depth = -200;
                float width = Mathf.Min(620, Screen.width - 32), x = (Screen.width - width) / 2, y = Mathf.Max(16, (Screen.height - 300) / 2);
                var old = GUI.color; GUI.color = new Color(.035f, .045f, .065f, 1);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = old;
                GUI.Box(new Rect(x, y, width, 300), Outcome == JourneyOutcome.Won ? "CHIẾN THẮNG — HUS ESCAPE" : "BẠN ĐÃ BỊ BẮT");
                var text = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Label(new Rect(x + 20, y + 45, width - 40, 100), LastMessage, text);
                if (GUI.Button(new Rect(x + 24, y + 160, width - 48, 45), Outcome == JourneyOutcome.Caught ? "Thử lại khu vực / Enter" : "Chơi lại từ đầu / Enter"))
                { if (Outcome == JourneyOutcome.Caught) TryRetry(); else TryNewGame(true); }
                if (GUI.Button(new Rect(x + 24, y + 220, width - 48, 45), "Trở về menu / Esc")) TryReturnToMenu();
                GUI.depth = depth;
            }
            else if (IsLoading) GUI.Box(new Rect(Screen.width / 2f - 200, Screen.height / 2f - 40, 400, 80), "Đang tải khu vực…");
        }
        private void OnDestroy()
        {
            UnbindGuards();
            if (current && current.player && current.Gate) current.Gate.Release(this);
            if (loader)
            {
                loader.SceneLoaded -= Loaded;
                loader.SceneLoadFailed -= Failed;
            }
        }
    }
}
