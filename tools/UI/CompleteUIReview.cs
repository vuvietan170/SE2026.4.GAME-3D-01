#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HUSEscape.Core;
using HUSEscape.UI;
using HUSEscape.World;
using HUSEscape.Quests;
using HUSEscape.Persistence;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Isolated-storage native scene integration fixture, not a manual gameplay walkthrough.</summary>
[InitializeOnLoad]
public static class CompleteUIReview
{
    const string Flag = "HUS.Phase18Complete";
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static IEnumerator routine;
    static GameBootstrap core;
    static FrontendFlow frontend;
    static JourneySession journey;
    static List<string> results = new List<string>();
    static double began;
    static int frame = -1;
    static bool corruptOffice;
    static string preference;
    static string Out(string name) => Path.Combine(SessionState.GetString(Flag + ".out", ""), name);
    static CompleteUIReview() { if (SessionState.GetBool(Flag, false)) Observe(); }
    public static void Native()
    {
        var args = Environment.GetCommandLineArgs(); SessionState.SetString(Flag + ".out", args[Array.IndexOf(args, "-phase18Output") + 1]);
        SessionState.SetBool(Flag, true); EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"); Observe(); EditorApplication.EnterPlaymode();
    }
    static void Observe() { began = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick; SceneManager.sceneLoaded -= Corrupt; SceneManager.sceneLoaded += Corrupt; }
    static void Corrupt(Scene scene, LoadSceneMode mode)
    {
        if (!corruptOffice || !scene.path.Contains("TrainingOffice")) return;
        corruptOffice = false; scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<JourneySceneEntry>(true)).Single().inventory = null;
    }
    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - began > 240) throw new TimeoutException("Native fixture exceeded parent-independent deadline.");
            if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount;
            if (routine == null) routine = Run();
            if (!routine.MoveNext()) Finish(0);
        }
        catch (Exception ex) { results.Add("FAIL " + ex); Finish(1); }
    }
    static void Finish(int code)
    {
        SessionState.SetBool(Flag, false); EditorApplication.update -= Tick; SceneManager.sceneLoaded -= Corrupt;
        if (preference != null) { PlayerPrefs.DeleteKey(preference); PlayerPrefs.Save(); }
        File.WriteAllLines(Out("native-results.txt"), results); Time.captureDeltaTime = 0; EditorApplication.Exit(code);
    }
    static void Check(bool condition, string text) { if (!condition) throw new Exception(text + (journey != null ? " / " + journey.LastMessage : "")); results.Add("PASS " + text); }
    static T Get<T>(object obj, string name) => (T)obj.GetType().GetField(name, F).GetValue(obj);
    static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, F).Invoke(obj, args);
    static void Set(object obj, string name, object value) => obj.GetType().GetProperty(name, F).SetValue(obj, value);
    static JourneySceneEntry Entry => Object.FindObjectsByType<JourneySceneEntry>().SingleOrDefault();
    static MainMenuView Menu => Object.FindObjectsByType<MainMenuView>().SingleOrDefault();
    static bool Ready(string scene) => Entry != null && Entry.gameObject.scene.name == scene && Entry.Session != null && !Entry.Session.IsLoading && !core.Loader.IsLoading && !Entry.Gate.IsBlocked;
    static void Act(string action) => Call(frontend, "Act", action);
    static void Audit()
    {
        journey = Entry.Session;
        Check(Object.FindObjectsByType<GameBootstrap>().Single() == core, "Same persistent Core owner");
        Check(Object.FindObjectsByType<EventSystem>().Length == 1, "One active EventSystem in " + Entry.gameObject.scene.name);
        Check(Entry.ui.Presentation.Application != null && Entry.ui.Presentation.Puzzle != null, "Explicit UI bindings in " + Entry.gameObject.scene.name);
        foreach (var guard in Entry.guards) guard.enabled = false; // Controlled checkpoint fixture excludes unrelated AI capture.
    }
    static IEnumerator Run()
    {
        while (Menu == null || !Menu.CanStart) yield return null;
        core = Object.FindObjectsByType<GameBootstrap>().Single(); frontend = core.GetComponent<FrontendFlow>(); Check(frontend != null, "Authored Bootstrap frontend exists");
        preference = "HUS.Test.Native." + Guid.NewGuid(); Set(frontend, "PreferencesKey", preference); Set(frontend, "StorageDirectoryOverride", Out("native-storage"));
        Check(!Directory.Exists(Out("native-storage")), "Fresh isolated storage; real slots are not selected");
        Get<Button>(Menu, "continueButton").onClick.Invoke(); yield return null;
        Check(Menu.Application.Page == "slots" && !Get<Button[]>(Menu.Application, "buttons")[0].interactable, "Missing Continue slot is disabled"); Act("back");
        Get<Button>(Menu, "settingsButton").onClick.Invoke(); yield return null;
        Check(Menu.Application.Page == "settings", "Main Menu Settings is functional");
        Menu.Application.SetSettings(.43f, .21f); Act("apply"); yield return null;
        Check(Mathf.Abs(AudioListener.volume - .43f) < .001f && PlayerPrefs.HasKey(preference), "Settings apply to real audio and isolated persistent preferences");
        Check(Mathf.Abs(GameSettings.Read(new GameSettingsData(), preference).sensitivity - .21f) < .001f, "Mouse setting survives preferences roundtrip");
        Menu.RequestStart(); Call(frontend, "Render"); Check(Menu.Application.Page == "loading", "Native Single-mode startup displays Loading without fake percentage");
        while (!Ready("Floor01_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(Mathf.Abs(Entry.viewCamera.GetComponent<HUSEscape.Player.ThirdPersonCameraFollow>().LookSensitivity - .21f) < .001f, "Saved sensitivity applied to existing camera");
        var fixture = new Floor01SaveData { version = 1, scene = "Floor01_Prototype", savedUtc = DateTime.UtcNow.ToString("O"), questIds = Entry.quests.Definitions.Select(q => q.Id).ToArray(), facts = Entry.quests.Definitions.Select(q => q.CompletionEvent).ToArray(), inventory = new[] { "Key_A101", "Key_A102", "Key_Lab" }, doors = new[] { "Key_A101", "Key_A102", "Key_Lab" }.Select(k => new SavedDoor { keyId = k, open = true }).ToArray(), cabinetUnlocked = true, sequenceSolved = true, lab = new SavedLab { power = true, instructions = true, connected = 3, data = true, complete = true }, playerPosition = Entry.spawn.position, playerYaw = Entry.spawn.eulerAngles.y };
        Call(Entry.floorSave, "RestoreForTravel", fixture); for (int i = 0; i < 18; i++) yield return null;
        Act("progress"); Act("save"); yield return null;
        string floorPath = Out("native-storage/floor01-v1.json"); Check(File.Exists(floorPath), "uGUI Save writes a valid Floor V1 fixture slot");
        string floorJson = File.ReadAllText(floorPath); Act("save"); yield return null;
        Check(Entry.ui.Presentation.Application.Page == "confirm" && File.ReadAllText(floorPath) == floorJson, "Overwrite requires confirmation, no early write");
        Act("cancel-confirm"); Act("ask-new"); yield return null; Check(File.ReadAllText(floorPath) == floorJson, "New Game confirmation does not alter save"); Act("cancel-confirm"); Act("back");
        Act("ask-menu"); yield return null; Check(Entry.ui.Presentation.Application.Page == "confirm", "Return Menu confirms unsaved progress"); Act("yes");
        while (Menu == null || !Menu.CanStart) yield return null;
        Get<Button>(Menu, "continueButton").onClick.Invoke(); yield return null;
        var menuFlow = core.GetComponent<MainMenuFlow>(); string validDestination = Get<string>(menuFlow, "playScenePath");
        typeof(MainMenuFlow).GetField("playScenePath", F).SetValue(menuFlow, "Assets/DoesNotExist.unity");
        Act("slot-0"); yield return null;
        Check(Menu.Application.Page == "error" && File.ReadAllText(floorPath) == floorJson, "Rejected native startup path shows error and preserves selected save");
        Act("back"); typeof(MainMenuFlow).GetField("playScenePath", F).SetValue(menuFlow, validDestination);
        Check(Menu.CanStart, "Startup failure can return safely to usable menu");
        Get<Button>(Menu, "continueButton").onClick.Invoke(); yield return null; Act("slot-0");
        while (!Ready("Floor01_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(Entry.quests.IsComplete && Entry.inventory.HasItem("Key_Lab"), "Main Menu Continue restores Floor facts, inventory and reward state");
        Check(File.ReadAllText(floorPath) == floorJson, "Floor Continue never writes the selected save");
        Check(journey.TryLeaveFloor(), "Production Journey accepts completed Floor -> Campus");
        while (!Ready("Campus_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        foreach (string fact in new[] { "campus:courtyard", "campus:map", "campus:direction" }) Entry.quests.Signal(fact);
        yield return null; Check(journey.TrySave(), "Campus slot saves in isolated storage");
        corruptOffice = true; Check(journey.TryEnterOffice(), "Start controlled destination-binding failure fixture");
        while (!journey.RecoveryRequired) yield return null; yield return null;
        Check(Object.FindObjectsByType<ApplicationPanel>().Single().Page == "recovery", "Rejected destination is quarantined and uGUI Recovery is accessible");
        Act("recover"); while (!Ready("Campus_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(!journey.RecoveryRequired && Entry.quests.CampusIndex == 3, "Existing recovery transaction restores prior Campus checkpoint");
        Check(journey.TryEnterOffice(), "Retry normal Campus -> Office");
        while (!Ready("TrainingOffice_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        foreach (string fact in new[] { "office:notice", "office:document", "office:computer" }) Entry.quests.Signal(fact);
        yield return null; Check(journey.TrySave(), "Office V1 slot saves separately");
        Check(journey.TryReturnToMenu(), "Production return to menu"); while (Menu == null || !Menu.CanStart) yield return null;
        Get<Button>(Menu, "continueButton").onClick.Invoke(); yield return null; Act("slot-2");
        while (!Ready("TrainingOffice_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(Entry.quests.IsComplete && Entry.quests.OfficeIndex == 3 && Entry.quests.CampusIndex == 3, "Main Menu Continue restores Office + Floor + Campus facts");
        Check(journey.TryReturnCampus(), "Office -> Campus preserves all facts"); while (!Ready("Campus_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(journey.TrySave(true), "Explicit Campus overwrite uses the existing save contract");
        string campusJson = File.ReadAllText(Out("native-storage/campus-v1.json"));
        Call(journey, "Caught", Entry.guards[0]); yield return null;
        Check(journey.Outcome == JourneyOutcome.Caught && Entry.ui.Presentation.Application.Page == "outcome", "Actual Caught handler presents Game Over through uGUI (controlled capture callback)");
        Act("retry"); while (!Ready("Campus_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(journey.Outcome == JourneyOutcome.Playing && Entry.quests.OfficeIndex == 3, "Retry reloads native Campus and retains progress");
        Check(journey.TryReturnToMenu(), "Return Menu after Retry"); while (Menu == null || !Menu.CanStart) yield return null;
        Get<Button>(Menu, "continueButton").onClick.Invoke(); yield return null; Act("slot-1");
        while (!Ready("Campus_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(Entry.quests.OfficeIndex == 3 && File.ReadAllText(Out("native-storage/campus-v1.json")) == campusJson, "Main Menu Continue Campus preserves Office facts and file bytes");
        var gate = Object.FindObjectsByType<MainGateExit>().Single(); Entry.player.enabled = false; Entry.player.transform.position = gate.exitZone.bounds.center - Entry.player.center; Entry.player.enabled = true; Physics.SyncTransforms();
        Check(gate.TryUse(), "Unchanged authored northwest gate authorizes Victory with complete fixture facts"); yield return null;
        Check(Entry.ui.Presentation.Application.Page == "outcome" && journey.Outcome == JourneyOutcome.Won && Time.timeScale == 0, "Victory renders once and owns existing pause lease");
        Check(File.ReadAllText(Out("native-storage/campus-v1.json")) == campusJson, "Victory does not autosave");
        Act("replay"); while (!Ready("Floor01_Prototype")) yield return null; for (int i = 0; i < 18; i++) yield return null; Audit();
        Check(!Entry.quests.IsComplete && !Entry.inventory.HasItem("Key_Lab"), "Replay starts a fresh Floor through existing Journey command");
        Check(File.ReadAllText(floorPath) == floorJson, "Replay preserves manual Floor file");
        Check(journey.TryReturnToMenu(), "Final Return Menu"); while (Menu == null || !Menu.CanStart) yield return null;
        Check(Object.FindObjectsByType<EventSystem>().Length == 1, "Menu has no duplicate EventSystem after repeated Single replacements");
    }
    public static void Preview()
    {
        var args = Environment.GetCommandLineArgs(); SessionState.SetString(Flag + ".out", args[Array.IndexOf(args, "-phase18Output") + 1]);
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameplayHUD.prefab"));
            var view = go.GetComponent<GameplayHUDView>(); var canvas = go.GetComponent<Canvas>(); go.GetComponent<CanvasScaler>().enabled = false;
            var camera = new GameObject("UI_Offscreen_Fixture").AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(16, 19, 24, 255);
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            view.SetHud("", "", false, false); var rows = new List<string>();
            foreach (int width in new[] { 1280, 1920, 2560 })
            {
                int height = width * 9 / 16; var target = new RenderTexture(width, height, 24); camera.targetTexture = target; canvas.scaleFactor = width / 1920f;
                foreach (string mode in new[] { "Clue", "Code", "Sequence", "Lab", "Information", "Pause", "Progress", "GameOver", "Victory", "Loading", "Recovery", "Settings" })
                {
                    view.Puzzle.Hide(); view.Application.Hide();
                    if (Enum.TryParse<PuzzleViewKind>(mode, out var kind)) view.Puzzle.Show(new PuzzleViewData { Kind = kind, Title = "THÔNG TIN — PHÒNG THÍ NGHIỆM", Body = kind == PuzzleViewKind.Sequence ? "Đã đọc 3/3 manh mối. Chọn ba sự kiện theo thời gian." : string.Join("\n\n", Enumerable.Repeat("Nội dung tiếng Việt có dấu: khám phá, khôi phục nguồn và thu thập thông tin. Cuộn để đọc tiếp nội dung dài.", 14)), Feedback = kind == PuzzleViewKind.Sequence ? "Thứ tự chưa đúng. Hãy thử lại." : "", Input = kind == PuzzleViewKind.Code ? "2 0 _ _" : "A → B", Choices = new[] { "A", "B", "C" }, CanConfirm = kind == PuzzleViewKind.Code || kind == PuzzleViewKind.Sequence || kind == PuzzleViewKind.Lab });
                    else view.Application.Show(mode == "Settings" ? "settings" : mode.ToLowerInvariant(), mode == "GameOver" ? "BẠN ĐÃ BỊ BẮT" : mode == "Victory" ? "CHIẾN THẮNG" : mode.ToUpperInvariant(), "Thông tin trạng thái khu vực và tiến trình.\nCác bản lưu thủ công được giữ nguyên.\nTiếng Việt: Nguyễn Hữu Duy — HUS Escape.", mode == "Loading" ? Array.Empty<string>() : mode == "Progress" ? new[] { "Lưu khu vực hiện tại", "Continue Floor01", "Continue Campus", "Continue Phòng Đào tạo", "New Game", "Trở về Main Menu", "Quay lại" } : new[] { "Tiếp tục / Xác nhận", "Quay lại" }, mode == "Loading" ? Array.Empty<string>() : mode == "Progress" ? Enumerable.Repeat("fixture", 7).ToArray() : new[] { "fixture", "back" });
                    if (mode == "Settings")
                    {
                        view.Application.Show("settings", "CÀI ĐẶT", "Thiết lập độc lập với save gameplay. Thay đổi màn hình cần xác nhận trong 15 giây.\nTrong Editor, kích thước Game View do Editor quản lý.", new[] { "Độ phân giải: 1920 × 1080", "Màn hình: Cửa sổ", "Chất lượng: Medium", "Khôi phục mặc định", "Áp dụng", "Quay lại" }, Enumerable.Repeat("fixture", 6).ToArray());
                        view.Application.SetSettings(.65f, .12f);
                    }
                    Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform);
                    foreach (var text in view.GetComponentsInChildren<Text>())
                        if (!string.IsNullOrEmpty(text.text) && text.GetComponent<ContentSizeFitter>() == null && text.preferredHeight > text.rectTransform.rect.height + 1) throw new Exception(mode + " " + width + " overflow: " + text.name + " " + text.preferredHeight + " > " + text.rectTransform.rect.height);
                    camera.Render(); var previous = RenderTexture.active; RenderTexture.active = target; var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(Out(mode + "-" + width + ".png"), image.EncodeToPNG()); RenderTexture.active = previous; Object.DestroyImmediate(image);
                    rows.Add("PASS offscreen fixture text bounds " + mode + " " + width + "x" + height);
                }
                camera.targetTexture = null; target.Release(); Object.DestroyImmediate(target);
            }
            File.WriteAllLines(Out("preview-results.txt"), rows); EditorApplication.Exit(0);
        }
        catch (Exception ex) { File.WriteAllText(Out("preview-error.txt"), ex.ToString()); Debug.LogException(ex); EditorApplication.Exit(1); }
    }
}
#endif
