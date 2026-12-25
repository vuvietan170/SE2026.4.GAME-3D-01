#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using HUSEscape.UI;
using HUSEscape.Core;
using HUSEscape.World;
using HUSEscape.Quests;
using HUSEscape.Persistence;
using HUSEscape.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Focused native scene-binding smoke and explicitly labelled offscreen layout fixtures; no save operations.</summary>
[InitializeOnLoad]
public static class Phase18CReview
{
    private const string Flag = "HUS.Phase18C.Native";
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static int stage, frames;
    private static double began;
    private static GameBootstrap core;
    private static Camera menuCamera;
    private static GameplayHUDView previousView;
    private static JourneySession journey;
    private static readonly List<string> results = new List<string>();
    private static string Output(string name) => Path.Combine(SessionState.GetString(Flag + ".out", ""), name);
    static Phase18CReview() { if (SessionState.GetBool(Flag, false)) Observe(); }
    public static void Native()
    {
        var args = Environment.GetCommandLineArgs(); SessionState.SetString(Flag + ".out", args[Array.IndexOf(args, "-phase18Output") + 1]);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"); SessionState.SetBool(Flag, true); Observe(); EditorApplication.EnterPlaymode();
    }
    private static void Observe() { began = EditorApplication.timeSinceStartup; EditorApplication.update += Tick; Application.logMessageReceived += Log; }
    private static void Check(bool condition, string description) { if (!condition) throw new Exception(description); results.Add("PASS " + description); }
    private static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, Fields).GetValue(obj);
    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - began > 120) throw new TimeoutException("Native UI smoke timeout.");
            if (!EditorApplication.isPlaying) return;
            if (stage == 0)
            {
                var menu = UnityEngine.Object.FindObjectsByType<MainMenuView>().SingleOrDefault(); if (menu == null || !menu.CanStart) return;
                menuCamera = UnityEngine.Object.FindObjectsByType<Camera>().Single();
                Check(menuCamera.enabled && menuCamera.tag == "Untagged" && menuCamera.cullingMask == 0 && menuCamera.GetComponent<AudioListener>() == null, "Menu has one active, untagged, silent background camera");
                core = UnityEngine.Object.FindObjectsByType<GameBootstrap>().Single(); stage = 1;
                Time.captureDeltaTime = 1f / 60f; // Transient deterministic physics only for this native fixture.
                var button = Field<Button>(menu, "startButton"); button.onClick.Invoke(); button.onClick.Invoke(); return;
            }
            var entry = UnityEngine.Object.FindObjectsByType<JourneySceneEntry>().SingleOrDefault();
            if (entry == null || entry.Session == null || entry.Session.IsLoading || core.Loader.IsLoading) { frames = 0; return; }
            if (++frames < 16) return; frames = 0;
            var view = UnityEngine.Object.FindObjectsByType<GameplayHUDView>().Single();
            if (stage == 1)
            {
                Check(menuCamera == null && entry.viewCamera.enabled && Camera.main == entry.viewCamera, "Menu camera destroyed; scene gameplay camera remains main");
                Check(view.Objective == entry.quests.CurrentObjective && view.SlotCount == 12, "Floor HUD and 12 slots are bound"); journey = entry.Session;
                typeof(JourneySession).GetProperty("StorageDirectoryOverride", Fields).SetValue(journey, Output("isolated-storage"));
                var fixture = new Floor01SaveData { version = 1, scene = "Floor01_Prototype", savedUtc = DateTime.UtcNow.ToString("O"),
                    questIds = entry.quests.Definitions.Select(q => q.Id).ToArray(), facts = entry.quests.Definitions.Select(q => q.CompletionEvent).ToArray(),
                    inventory = new[] { "Key_A101", "Key_A102", "Key_Lab" }, doors = new[] { "Key_A101", "Key_A102", "Key_Lab" }.Select(k => new SavedDoor { keyId = k, open = true }).ToArray(),
                    cabinetUnlocked = true, sequenceSolved = true, lab = new SavedLab { power = true, instructions = true, connected = 3, data = true, complete = true }, playerPosition = entry.spawn.position, playerYaw = entry.spawn.eulerAngles.y };
                typeof(Floor01SaveSystem).GetMethod("RestoreForTravel", Fields).Invoke(entry.floorSave, new object[] { fixture }); stage = 2; return;
            }
            if (stage == 2)
            {
                if (!entry.player.isGrounded) return;
                previousView = view; bool accepted = journey.TryLeaveFloor();
                Check(accepted, "Validated checkpoint fixture leaves Floor via production Journey/SceneLoader: " + journey.LastMessage); stage = 3; return;
            }
            if (stage == 3 && journey.IsCampus)
            {
                Audit(entry, view, 20); foreach (string fact in new[] { "campus:courtyard", "campus:map", "campus:direction" }) entry.quests.Signal(fact);
                previousView = view; stage = 31; return;
            }
            if (stage == 31) { Check(journey.TryEnterOffice(), "Production Campus -> Office with preserved inventory"); stage = 4; return; }
            if (stage == 4 && journey.IsTrainingOffice)
            {
                Audit(entry, view, 23); foreach (string fact in new[] { "office:notice", "office:document", "office:computer" }) entry.quests.Signal(fact);
                previousView = view; stage = 41; return;
            }
            if (stage == 41) { Check(journey.TryReturnCampus(), "Production Office -> Campus"); stage = 5; return; }
            if (stage == 5 && journey.IsCampus)
            {
                Audit(entry, view, 23); Check(entry.quests.CampusIndex == 3 && entry.quests.OfficeIndex == 3, "All 17 + 3 + 3 facts preserved");
                stage = 51; return;
            }
            if (stage == 51 && journey.IsCampus)
            {
                var stealth = UnityEngine.Object.FindObjectsByType<CampusStealthHUD>().Single();
                var guard = Field<PatrolGuard>(stealth, "guard"); var dog = Field<PatrolGuard>(stealth, "dog");
                var oldGuard = guard.State; var oldDog = dog.State; float bark = Field<float>(dog, "nextBark");
                foreach (var state in new[] { GuardState.Patrol, GuardState.Search, GuardState.Alert })
                {
                    typeof(PatrolGuard).GetProperty("State").SetValue(guard, state); typeof(PatrolGuard).GetProperty("State").SetValue(dog, GuardState.Patrol);
                    typeof(PatrolGuard).GetField("nextBark", Fields).SetValue(dog, 0f);
                    typeof(CampusStealthHUD).GetMethod("LateUpdate", Fields).Invoke(stealth, null);
                    string expected = state == GuardState.Alert ? "ĐÃ BỊ PHÁT HIỆN" : state == GuardState.Search ? "ĐANG BỊ NGHI NGỜ" : "AN TOÀN";
                    Check(Field<GameObject>(view, "stealthPanel").activeSelf && Field<Text>(view, "stealthText").text == expected, "Visible stealth presentation fixture " + state);
                }
                typeof(PatrolGuard).GetField("nextBark", Fields).SetValue(dog, Time.time + 3);
                typeof(CampusStealthHUD).GetMethod("LateUpdate", Fields).Invoke(stealth, null);
                Check(Field<Text>(view, "stealthText").text.Contains("CHÓ SỦA"), "Bark presentation fixture");
                typeof(PatrolGuard).GetProperty("State").SetValue(guard, oldGuard); typeof(PatrolGuard).GetProperty("State").SetValue(dog, oldDog); typeof(PatrolGuard).GetField("nextBark", Fields).SetValue(dog, bark);
                File.WriteAllLines(Output("native-results.txt"), new[] { "Automated scene integration with validated checkpoint/state fixtures; NOT a puzzle walkthrough or AI perception acceptance. No Save/Continue called." }.Concat(results)); Finish(0);
            }
        }
        catch (Exception e) { File.WriteAllText(Output("native-failure.txt"), e.ToString()); Finish(1); }
    }
    private static void Audit(JourneySceneEntry entry, GameplayHUDView view, int journalCount)
    {
        Check(previousView == null, "Source UI destroyed on Single scene replacement");
        Check(entry.Session == journey && UnityEngine.Object.FindObjectsByType<GameBootstrap>().Single() == core, "Same Journey/Core owner");
        Check(UnityEngine.Object.FindObjectsByType<EventSystem>().Length == 1, "Exactly one gameplay EventSystem");
        Check(view.Objective == entry.quests.CurrentObjective && entry.quests.JournalDefinitions.Count == journalCount, "Destination HUD/journal binding " + entry.Session.Area);
        Check(entry.inventory.ItemIds.SequenceEqual(new[] { "Key_A101", "Key_A102", "Key_Lab" }) && entry.quests.IsComplete, "Inventory and 17 Floor objectives preserved");
        Check(!entry.Gate.IsBlocked && Time.timeScale == 1, "Destination pause/input released");
        var beforeFloor = entry.quests.CaptureFacts(); var beforeCampus = entry.quests.CaptureCampusFacts(); var beforeOffice = entry.quests.CaptureOfficeFacts();
        var open = typeof(QuestPuzzleUI).GetMethod("Open", Fields); open.Invoke(entry.ui, new object[] { Enum.Parse(open.GetParameters()[0].ParameterType, "Journal") });
        typeof(QuestPuzzleUI).GetMethod("LateUpdate", Fields).Invoke(entry.ui, null);
        Check(view.JournalVisible && Field<Text>(view, "journalText").text.Split('\n').Count(s => s.StartsWith("[")) == journalCount, "Production journal renders " + journalCount + " existing definitions");
        Check(Time.timeScale == 0, "Journal retains existing pause ownership"); entry.ui.CloseModal();
        typeof(QuestPuzzleUI).GetMethod("LateUpdate", Fields).Invoke(entry.ui, null);
        Check(entry.quests.CaptureFacts().SequenceEqual(beforeFloor) && entry.quests.CaptureCampusFacts().SequenceEqual(beforeCampus) && entry.quests.CaptureOfficeFacts().SequenceEqual(beforeOffice), "Opening/closing journal does not mutate any area facts");
    }
    private static void Log(string message, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) File.AppendAllText(Output("native-errors.txt"), message + "\n" + trace + "\n"); }
    private static void Finish(int code)
    { SessionState.SetBool(Flag, false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log; if (File.Exists(Output("native-errors.txt"))) code = 1; EditorApplication.Exit(code); }

    public static void Preview()
    {
        var args = Environment.GetCommandLineArgs(); SessionState.SetString(Flag + ".out", args[Array.IndexOf(args, "-phase18Output") + 1]);
        try
        {
            // Complete the newly-authored vector icons before rendering; touches only this phase's prefab.
            var content = PrefabUtility.LoadPrefabContents(Phase18CDesign.PrefabPath);
            foreach (var icon in content.GetComponentsInChildren<KeyIconGraphic>(true))
                if (icon.GetComponent<CanvasRenderer>() == null) icon.gameObject.AddComponent<CanvasRenderer>();
            PrefabUtility.SaveAsPrefabAsset(content, Phase18CDesign.PrefabPath); PrefabUtility.UnloadPrefabContents(content);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Phase18CDesign.PrefabPath)); var view = go.GetComponent<GameplayHUDView>();
            var canvas = go.GetComponent<Canvas>(); go.GetComponent<CanvasScaler>().enabled = false;
            var camera = new GameObject("Temporary_Offscreen_UI_Camera").AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(16, 19, 24, 255);
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            var rows = new List<string>();
            foreach (int width in new[] { 1280, 1920, 2560 })
            {
                int height = width * 9 / 16; var target = new RenderTexture(width, height, 24); camera.targetTexture = target; canvas.scaleFactor = width / 1920f;
                foreach (string mode in new[] { "HUD", "Inventory", "Journal", "Stealth" })
                {
                    view.SetInventory(false, 0); view.SetJournal(false, "", ""); view.SetStealth("", 0);
                    view.SetHud("Khảo sát bảng thông báo Phòng Đào tạo (E).", "Hoàn thành mục tiêu\nHãy tìm hướng đến cổng chính phía Tây Bắc.", mode == "HUD" || mode == "Stealth", true);
                    view.OfferPrompt(view, "E — Tương tác với bảng thông báo", 0);
                    if (mode == "Inventory")
                    {
                        foreach (int i in Enumerable.Range(0, 12)) view.SetSlot(i, i < 3 ? new InventorySlotData { Id = "Key_" + i, Name = "Chìa khóa " + new[] { "A101", "A102", "LAB" }[i], Description = "Dùng để mở cửa phòng tương ứng. Chìa khóa được giữ lại sau khi mở cửa.", IconColor = new Color32(183, 155, 101, 255) } : new InventorySlotData());
                        view.SetInventory(true, 3);
                    }
                    if (mode == "Journal")
                    {
                        string entries = string.Join("\n\n", Enumerable.Range(1, 23).Select(i => (i < 17 ? "[HOÀN THÀNH]" : i == 17 ? "[ĐANG THỰC HIỆN]" : "[CHƯA BẮT ĐẦU]") + "\nMục tiêu " + i + " — Khảo sát khu vực và thu thập thông tin."));
                        view.SetJournal(true, "Tìm hướng đến Phòng Đào tạo.", entries);
                    }
                    if (mode == "Stealth") view.SetStealth("ĐÃ BỊ PHÁT HIỆN\nCHÓ SỦA — BÁO ĐỘNG", 2);
                    Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform);
                    foreach (var text in view.GetComponentsInChildren<Text>())
                    {
                        if (string.IsNullOrEmpty(text.text) || text.GetComponent<ContentSizeFitter>() != null) continue;
                        if (text.preferredHeight > text.rectTransform.rect.height + 1) throw new Exception(mode + " " + width + " text overflow: " + text.name + " / " + text.preferredHeight + " > " + text.rectTransform.rect.height);
                    }
                    camera.Render(); var previous = RenderTexture.active; RenderTexture.active = target; var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(Output(mode + "-" + width + "x" + height + ".png"), image.EncodeToPNG()); RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(image);
                    rows.Add("PASS offscreen presentation fixture / preferred text heights: " + mode + " " + width + "x" + height);
                }
                camera.targetTexture = null; target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
            File.WriteAllLines(Output("preview-results.txt"), rows); EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Output("preview-error.txt"), e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
#endif
