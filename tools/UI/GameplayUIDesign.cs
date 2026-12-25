#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HUSEscape.UI;
using HUSEscape.Quests;
using HUSEscape.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Phase 18C authoring, installed temporarily in Assets/Editor. Refuses duplicate assets.</summary>
public static class Phase18CDesign
{
    public const string PrefabPath = "Assets/_Project/Prefabs/UI/GameplayHUD.prefab";
    private const string ActionsPath = "Assets/_Project/UI/GameplayUIActionReferences.asset";
    private static UITheme theme;
    private static GameplayHUDView view;
    private static SerializedObject data;
    public static string Output(string name)
    { var args = Environment.GetCommandLineArgs(); return Path.Combine(args[Array.IndexOf(args, "-phase18Output") + 1], name); }
    public static void Author()
    {
        try
        {
            if (File.Exists(PrefabPath) || File.Exists(ActionsPath)) throw new Exception("UI assets already exist; refusing to overwrite.");
            theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/HorrorTheme.asset");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = new GameObject("GameplayHUD", typeof(RectTransform)); root.SetActive(false);
            var canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            root.AddComponent<GraphicRaycaster>(); view = root.AddComponent<GameplayHUDView>(); data = new SerializedObject(view); Set("theme", theme);
            var events = new GameObject("GameplayEventSystem"); events.SetActive(false); events.transform.SetParent(root.transform, false);
            var eventSystem = events.AddComponent<EventSystem>(); eventSystem.firstSelectedGameObject = null; Set("eventSystem", eventSystem);
            var module = events.AddComponent<InputSystemUIInputModule>();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"); module.actionsAsset = actions;
            Func<string, InputActionReference> reference = name =>
            {
                var item = InputActionReference.Create(actions.FindAction("UI/" + name, true)); item.name = "UI_" + name;
                if (!File.Exists(ActionsPath)) AssetDatabase.CreateAsset(item, ActionsPath); else AssetDatabase.AddObjectToAsset(item, ActionsPath);
                return item;
            };
            module.point = reference("Point"); module.leftClick = reference("Click"); module.move = reference("Navigate");
            module.submit = reference("Submit"); module.cancel = reference("Cancel"); module.scrollWheel = reference("ScrollWheel");
            AssetDatabase.SaveAssets(); events.SetActive(true);

            var hud = Group("HUD", root.transform); Stretch(hud); Set("hud", hud.gameObject);
            var objective = Panel("Objective", hud, 48, 48, 600, 216);
            Label("Heading", objective, "NHIỆM VỤ", 30, true, 24, 16, 552, 44);
            Set("objectiveText", Label("CurrentObjective", objective, "Mục tiêu hiện tại", 26, false, 24, 72, 552, 96));
            Label("JournalHint", objective, "J — Nhật ký nhiệm vụ", 22, false, 24, 176, 552, 32);
            Set("progressButton", Button("Progress", hud, "Tiến trình / F5", 1584, 48, 288, 64));
            var notice = Panel("Notification", root.transform, 1360, 144, 512, 200); Set("noticePanel", notice.gameObject);
            Set("noticeText", Label("NotificationText", notice, "", 24, false, 24, 16, 464, 168)); notice.gameObject.SetActive(false);
            var prompt = Panel("InteractionPrompt", root.transform, 456, 912, 1008, 120); Set("promptPanel", prompt.gameObject);
            Set("promptText", Label("PromptText", prompt, "", 26, false, 24, 16, 960, 88)); prompt.gameObject.SetActive(false);
            var stealth = Panel("Stealth", root.transform, 744, 48, 480, 112); Set("stealthPanel", stealth.gameObject); Set("stealthBackground", stealth.GetComponent<Image>());
            Set("stealthText", Label("StealthText", stealth, "AN TOÀN", 26, true, 24, 16, 432, 80)); stealth.gameObject.SetActive(false);

            var inventory = Overlay("Inventory", root.transform); Set("inventoryPanel", inventory.gameObject);
            var panel = Panel("InventoryWindow", inventory, 320, 120, 1280, 840);
            Label("Title", panel, "TÚI ĐỒ", 36, true, 48, 32, 900, 64);
            Set("inventoryCount", Label("Count", panel, "Vật phẩm: 0/12", 24, false, 48, 104, 744, 40));
            var names = data.FindProperty("slotNames"); names.arraySize = 12;
            var buttons = data.FindProperty("slotButtons"); buttons.arraySize = 12;
            var icons = data.FindProperty("slotIcons"); icons.arraySize = 12;
            var slotButtons = new Button[12];
            for (int i = 0; i < 12; i++)
            {
                var button = Button("Slot" + (i + 1).ToString("00"), panel, "", 48 + (i % 4) * 192, 176 + (i / 4) * 176, 168, 160);
                var text = button.GetComponentInChildren<Text>(); Place(text.rectTransform, 8, 80, 152, 72); text.fontSize = 22; text.alignment = TextAnchor.MiddleCenter; text.text = "Trống";
                var icon = new GameObject("KeyIcon", typeof(RectTransform), typeof(KeyIconGraphic)).GetComponent<KeyIconGraphic>(); icon.transform.SetParent(button.transform, false); icon.raycastTarget = false; Place(icon.rectTransform, 52, 8, 64, 64); icon.enabled = false;
                var slot = button.gameObject.AddComponent<InventorySlotView>(); var sd = new SerializedObject(slot); sd.FindProperty("owner").objectReferenceValue = view; sd.FindProperty("index").intValue = i; sd.ApplyModifiedPropertiesWithoutUndo();
                names.GetArrayElementAtIndex(i).objectReferenceValue = text; buttons.GetArrayElementAtIndex(i).objectReferenceValue = button; icons.GetArrayElementAtIndex(i).objectReferenceValue = icon; slotButtons[i] = button;
            }
            for (int i = 0; i < 12; i++)
            {
                var n = slotButtons[i].navigation; n.mode = Navigation.Mode.Explicit;
                n.selectOnLeft = slotButtons[(i / 4) * 4 + (i + 3) % 4]; n.selectOnRight = slotButtons[(i / 4) * 4 + (i + 1) % 4];
                n.selectOnUp = slotButtons[(i + 8) % 12]; n.selectOnDown = slotButtons[(i + 4) % 12]; slotButtons[i].navigation = n;
            }
            Set("itemName", Label("ItemName", panel, "Ô trống", 30, true, 840, 176, 392, 96));
            Set("itemDescription", Label("ItemDescription", panel, "Vật phẩm nhặt được sẽ xuất hiện trong túi đồ.", 26, false, 840, 304, 392, 288));
            Label("InventoryHelp", panel, "Phím mũi tên chọn ô • Rê chuột xem thông tin\nTab / Esc — Đóng túi đồ", 22, false, 48, 744, 744, 64);
            Set("inventoryClose", Button("CloseInventory", panel, "Đóng / Esc", 840, 736, 392, 64)); inventory.gameObject.SetActive(false);

            var journal = Overlay("Journal", root.transform); Set("journalPanel", journal.gameObject);
            var jp = Panel("JournalWindow", journal, 320, 100, 1280, 880);
            Label("Title", jp, "NHẬT KÝ NHIỆM VỤ", 36, true, 48, 32, 1184, 64);
            Set("journalObjective", Label("CurrentObjective", jp, "", 26, true, 48, 112, 1184, 96));
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect)); scrollGo.transform.SetParent(jp, false); Place((RectTransform)scrollGo.transform, 48, 232, 1184, 512);
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)); viewport.transform.SetParent(scrollGo.transform, false); Stretch((RectTransform)viewport.transform); viewport.GetComponent<Image>().color = new Color(1, 1, 1, .02f);
            var entries = Label("Entries", viewport.transform, "", 24, false, 8, 0, 1168, 1); entries.rectTransform.anchorMin = new Vector2(0, 1); entries.rectTransform.anchorMax = Vector2.one; entries.rectTransform.sizeDelta = new Vector2(-16, 1); entries.lineSpacing = 1.15f; entries.verticalOverflow = VerticalWrapMode.Overflow;
            var fitter = entries.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollGo.GetComponent<ScrollRect>(); scroll.viewport = (RectTransform)viewport.transform; scroll.content = entries.rectTransform; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 36;
            Set("journalScroll", scroll); Set("journalText", entries);
            Label("JournalHelp", jp, "Cuộn chuột / ↑ ↓ — Xem danh sách • J / Esc — Đóng", 22, false, 48, 792, 792, 48);
            Set("journalClose", Button("CloseJournal", jp, "Đóng / Esc", 904, 784, 328, 64)); journal.gameObject.SetActive(false);
            data.ApplyModifiedPropertiesWithoutUndo(); root.SetActive(true);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); UnityEngine.Object.DestroyImmediate(root);
            foreach (string name in new[] { "Floor01", "Campus", "TrainingOffice" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + "_Prototype.unity");
                if (scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GameplayHUDView>(true)).Any()) throw new Exception("Scene already contains gameplay UI: " + name);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); var ui = instance.GetComponent<GameplayHUDView>();
                var quest = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<QuestPuzzleUI>(true)).Single(); SetReference(quest, "presentation", ui);
                var inv = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<InventoryUI>(true)).Single(); SetReference(inv, "presentation", ui);
                var invData = new SerializedObject(inv); var visuals = invData.FindProperty("itemVisuals");
                for (int i = 0; i < visuals.arraySize; i++)
                {
                    var item = visuals.GetArrayElementAtIndex(i); string id = item.FindPropertyRelative("itemId").stringValue;
                    string room = id == "Key_A101" ? "A101" : id == "Key_A102" ? "A102" : id == "Key_Lab" ? "LAB" : "";
                    item.FindPropertyRelative("displayName").stringValue = room.Length > 0 ? "Chìa khóa " + room : "Chìa khóa";
                    item.FindPropertyRelative("description").stringValue = room.Length > 0 ? "Dùng để mở cửa phòng " + room + ". Chìa khóa được giữ lại sau khi mở cửa." : "Một chiếc chìa khóa dùng để mở cửa phù hợp.";
                }
                invData.ApplyModifiedPropertiesWithoutUndo();
                foreach (var stealthHud in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CampusStealthHUD>(true))) SetReference(stealthHud, "presentation", ui);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            var menu = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu/MainMenu.unity");
            if (menu.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Any()) throw new Exception("Menu already has a camera; inspect before adding.");
            var camera = new GameObject("MenuBackdropCamera").AddComponent<Camera>(); camera.tag = "Untagged"; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = theme.background; camera.cullingMask = 0; camera.allowHDR = false; camera.allowMSAA = false;
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderType = CameraRenderType.Base;
            EditorSceneManager.MarkSceneDirty(menu); EditorSceneManager.SaveScene(menu);
            AssetDatabase.SaveAssets(); File.WriteAllText(Output("authoring.txt"), "Authored shared gameplay UI prefab, explicit bindings in three scenes, original InputAction references, and one menu-only camera. No gameplay geometry changed."); EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Output("authoring-error.txt"), e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
    }
    private static void Set(string name, UnityEngine.Object value) => data.FindProperty(name).objectReferenceValue = value;
    private static void SetReference(UnityEngine.Object owner, string name, UnityEngine.Object value) { var s = new SerializedObject(owner); s.FindProperty(name).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
    private static RectTransform Group(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform; }
    private static RectTransform Panel(string name, Transform parent, float x, float y, float w, float h)
    { var rect = Group(name, parent); Place(rect, x, y, w, h); rect.gameObject.AddComponent<Image>().color = theme.background; return rect; }
    private static RectTransform Overlay(string name, Transform parent) { var rect = Panel(name, parent, 0, 0, 0, 0); Stretch(rect); rect.GetComponent<Image>().color = new Color(0, 0, 0, .8f); return rect; }
    private static Text Label(string name, Transform parent, string text, int size, bool heading, float x, float y, float w, float h)
    { var rect = Group(name, parent); Place(rect, x, y, w, h); var t = rect.gameObject.AddComponent<Text>(); t.font = heading ? theme.headingFont : theme.bodyFont; t.text = text; t.fontSize = size; t.color = theme.primaryText; t.raycastTarget = false; t.supportRichText = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; return t; }
    private static Button Button(string name, Transform parent, string text, float x, float y, float w, float h)
    { var rect = Panel(name, parent, x, y, w, h); rect.GetComponent<Image>().color = Color.white; var b = rect.gameObject.AddComponent<Button>(); b.targetGraphic = rect.GetComponent<Image>(); theme.Apply(b); var t = Label("Label", rect, text, 26, true, 16, 8, w - 32, h - 16); t.alignment = TextAnchor.MiddleCenter; return b; }
    private static void Place(RectTransform r, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); }
    private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
}
#endif
