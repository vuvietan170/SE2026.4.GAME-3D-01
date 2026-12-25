#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HUSEscape.UI;
using HUSEscape.Core;
using HUSEscape.World;
using HUSEscape.Quests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Resumable authoring for the approved 18D–18H UI only. Temporarily installed in Assets/Editor.</summary>
public static class CompleteUIDesign
{
    public static void Polish()
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/ApplicationPanel.prefab");
        foreach (var slider in root.GetComponentsInChildren<UnityEngine.UI.Slider>(true))
        {
            slider.GetComponent<Image>().color = new Color(.16f, .18f, .19f, 1);
            var handle = slider.handleRect;
            handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.up;
            handle.pivot = new Vector2(.5f, .5f); handle.anchoredPosition = Vector2.zero; handle.sizeDelta = new Vector2(24, 0);
            var fill = slider.fillRect; fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
        }
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Project/Prefabs/UI/ApplicationPanel.prefab"); PrefabUtility.UnloadPrefabContents(root);
        CompleteUIReview.Preview();
    }
    const string HUD = "Assets/_Project/Prefabs/UI/GameplayHUD.prefab";
    const string App = "Assets/_Project/Prefabs/UI/ApplicationPanel.prefab";
    static UITheme theme;
    static string Out(string name) { var a = Environment.GetCommandLineArgs(); return Path.Combine(a[Array.IndexOf(a, "-phase18Output") + 1], name); }
    public static void Author()
    {
        try
        {
            theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/HorrorTheme.asset");
            if (!File.Exists(App)) MakeApplication();
            var root = PrefabUtility.LoadPrefabContents(HUD);
            var view = root.GetComponent<GameplayHUDView>(); var es = root.GetComponentInChildren<EventSystem>(true);
            if (root.transform.Find("PuzzleModal") == null) BuildPuzzle(root.transform, es, view);
            var data = new SerializedObject(view);
            if (data.FindProperty("application").objectReferenceValue == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(App), root.scene); instance.transform.SetParent(root.transform, false);
                Stretch((RectTransform)instance.transform); var panel = instance.GetComponent<ApplicationPanel>(); Set(panel, "eventSystem", es); Set(view, "application", panel);
            }
            ((Text)new SerializedObject(view).FindProperty("journalText").objectReferenceValue).supportRichText = true;
            PrefabUtility.SaveAsPrefabAsset(root, HUD); PrefabUtility.UnloadPrefabContents(root);

            var menu = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu/MainMenu.unity");
            var mv = menu.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MainMenuView>(true)).Single();
            var ms = new SerializedObject(mv);
            if (ms.FindProperty("application").objectReferenceValue == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(App), menu); instance.transform.SetParent(mv.transform, false); Stretch((RectTransform)instance.transform);
                Set(instance.GetComponent<ApplicationPanel>(), "eventSystem", menu.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EventSystem>(true)).Single()); Set(mv, "application", instance.GetComponent<ApplicationPanel>());
            }
            mv.transform.Find("ContinueHint").GetComponent<Text>().text = "Chọn bản lưu Floor01, Campus hoặc Phòng Đào tạo.";
            mv.transform.Find("SettingsHint").GetComponent<Text>().text = "Âm thanh, màn hình và độ nhạy chuột.";
            ms.Update(); var navigation = new[] { "startButton", "continueButton", "settingsButton", "quitButton" }.Select(n => (Button)ms.FindProperty(n).objectReferenceValue).ToArray();
            for (int i = 0; i < navigation.Length; i++) { var n = navigation[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = navigation[(i + 3) % 4]; n.selectOnDown = navigation[(i + 1) % 4]; navigation[i].navigation = n; }
            EditorSceneManager.MarkSceneDirty(menu); EditorSceneManager.SaveScene(menu);

            var floor = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
            var quests = floor.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<QuestManager>(true)).Single();
            var definitions = quests.Definitions.Select(q => new[] { q.Id, q.Title, q.CompletionEvent }).ToArray();
            var boot = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"); var owner = boot.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameBootstrap>(true)).Single();
            var flow = owner.GetComponent<FrontendFlow>(); if (flow == null) flow = owner.gameObject.AddComponent<FrontendFlow>();
            var so = new SerializedObject(flow); so.FindProperty("bootstrap").objectReferenceValue = owner;
            var defs = so.FindProperty("definitions"); defs.arraySize = definitions.Length;
            for (int i = 0; i < defs.arraySize; i++) { var d = defs.GetArrayElementAtIndex(i); d.FindPropertyRelative("id").stringValue = definitions[i][0]; d.FindPropertyRelative("title").stringValue = definitions[i][1]; d.FindPropertyRelative("completionEvent").stringValue = definitions[i][2]; }
            so.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.MarkSceneDirty(boot); EditorSceneManager.SaveScene(boot); AssetDatabase.SaveAssets();
            File.WriteAllText(Out("authoring.txt"), "Authored puzzle/application UI in existing HUD, nested application panel in existing menu, frontend binding on existing Bootstrap owner. Gameplay scenes not saved."); EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Out("authoring-error.txt"), e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static void BuildPuzzle(Transform parent, EventSystem es, GameplayHUDView hud)
    {
        var overlay = Overlay("PuzzleModal", parent); overlay.gameObject.SetActive(false); var view = overlay.gameObject.AddComponent<PuzzleModalView>(); Set(view, "eventSystem", es); Set(hud, "puzzle", view);
        var window = Panel("Window", overlay, 320, 100, 1280, 880);
        Set(view, "title", Text("Title", window, "", 36, true, 48, 32, 1184, 88));
        var reading = Scroll("Reading", window, 48, 152, 1184, 536, out Text body); Set(view, "reading", reading.gameObject); Set(view, "scroll", reading.GetComponent<ScrollRect>()); Set(view, "body", body);
        Set(view, "input", Text("Input", window, "_ _ _ _", 44, true, 48, 152, 1184, 80));
        Set(view, "feedback", Text("Feedback", window, "", 24, false, 48, 616, 1184, 96));
        Set(view, "hint", Text("Hint", window, "", 21, false, 48, 712, 1184, 32));
        var keypad = Group("Keypad", window); Stretch(keypad); Set(view, "keypad", keypad.gameObject);
        for (int i = 0; i < 9; i++) PuzzleButton((i + 1).ToString(), keypad, view, PuzzleCommand.Digit, i + 1, 280 + (i % 3) * 240, 256 + (i / 3) * 88, 224, 72);
        PuzzleButton("Xóa", keypad, view, PuzzleCommand.Clear, 0, 280, 520, 224, 72); PuzzleButton("0", keypad, view, PuzzleCommand.Digit, 0, 520, 520, 224, 72); PuzzleButton("Sửa", keypad, view, PuzzleCommand.Backspace, 0, 760, 520, 224, 72);
        var sequence = Group("Sequence", window); Stretch(sequence); Set(view, "sequence", sequence.gameObject);
        var names = new Text[3];
        for (int i = 0; i < 3; i++) names[i] = PuzzleButton(((char)('A' + i)).ToString(), sequence, view, PuzzleCommand.Choice, i, 128 + i * 352, 320, 320, 80).GetComponentInChildren<Text>();
        var array = new SerializedObject(view); array.FindProperty("choiceNames").arraySize = 3; for (int i = 0; i < 3; i++) array.FindProperty("choiceNames").GetArrayElementAtIndex(i).objectReferenceValue = names[i]; array.ApplyModifiedPropertiesWithoutUndo();
        PuzzleButton("Xóa thứ tự", sequence, view, PuzzleCommand.Clear, 0, 280, 464, 336, 80); PuzzleButton("Bỏ lựa chọn cuối", sequence, view, PuzzleCommand.Backspace, 0, 648, 464, 352, 80);
        var submit = PuzzleButton("Xác nhận / Enter", window, view, PuzzleCommand.Submit, 0, 48, 768, 640, 64); Set(view, "submit", submit); Set(view, "submitLabel", submit.GetComponentInChildren<Text>());
        Set(view, "close", PuzzleButton("Đóng / Esc", window, view, PuzzleCommand.Close, 0, 872, 768, 360, 64));
    }
    static void MakeApplication()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); var overlay = Overlay("ApplicationPanel", null); overlay.gameObject.SetActive(false);
        var panel = overlay.gameObject.AddComponent<ApplicationPanel>(); Set(panel, "theme", theme); var window = Panel("Window", overlay, 224, 80, 1472, 920);
        Set(panel, "heading", Text("Heading", window, "", 36, true, 48, 32, 1376, 88));
        var reading = Scroll("Reading", window, 48, 152, 800, 704, out Text body); Set(panel, "body", body); Set(panel, "scroll", reading.GetComponent<ScrollRect>());
        var buttons = new Button[8]; var captions = new Text[8];
        for (int i = 0; i < 8; i++) { buttons[i] = Button("Action" + i, window, "", 928, 152 + i * 88, 496, 72); captions[i] = buttons[i].GetComponentInChildren<Text>(); }
        var so = new SerializedObject(panel); so.FindProperty("buttons").arraySize = 8; so.FindProperty("captions").arraySize = 8;
        for (int i = 0; i < 8; i++) { so.FindProperty("buttons").GetArrayElementAtIndex(i).objectReferenceValue = buttons[i]; so.FindProperty("captions").GetArrayElementAtIndex(i).objectReferenceValue = captions[i]; } so.ApplyModifiedPropertiesWithoutUndo();
        var settings = Group("Settings", window); Place(settings, 48, 440, 800, 240); Set(panel, "settings", settings.gameObject);
        Set(panel, "volumeLabel", Text("VolumeLabel", settings, "Âm lượng tổng", 26, false, 0, 0, 800, 40)); Set(panel, "volume", Slider("Volume", settings, 56, 0, 1));
        Set(panel, "sensitivityLabel", Text("SensitivityLabel", settings, "Độ nhạy chuột", 26, false, 0, 128, 800, 40)); Set(panel, "sensitivity", Slider("Sensitivity", settings, 184, .02f, .5f));
        PrefabUtility.SaveAsPrefabAsset(overlay.gameObject, App); UnityEngine.Object.DestroyImmediate(overlay.gameObject);
    }
    static Slider Slider(string name, Transform parent, float y, float min, float max)
    {
        var r = Panel(name, parent, 0, y, 784, 40); r.GetComponent<Image>().color = theme.panel; var slider = r.gameObject.AddComponent<Slider>();
        var fill = Panel("Fill", r, 0, 0, 784, 40); fill.GetComponent<Image>().color = theme.accent; Stretch(fill); fill.GetComponent<Image>().raycastTarget = false;
        var handle = Panel("Handle", r, 0, -4, 24, 48); handle.GetComponent<Image>().color = theme.primaryText;
        slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>(); slider.minValue = min; slider.maxValue = max; slider.value = min; return slider;
    }
    static PuzzleCommandButton PuzzleButton(string label, Transform parent, PuzzleModalView owner, PuzzleCommand command, int value, float x, float y, float w, float h)
    {
        var r = Panel("Command_" + command + "_" + value, parent, x, y, w, h); r.GetComponent<Image>().color = Color.white;
        var b = r.gameObject.AddComponent<PuzzleCommandButton>(); b.targetGraphic = r.GetComponent<Image>(); theme.Apply(b); var t = Text("Label", r, label, 26, true, 16, 8, w - 32, h - 16); t.alignment = TextAnchor.MiddleCenter;
        Set(b, "owner", owner); var s = new SerializedObject(b); s.FindProperty("command").enumValueIndex = (int)command; s.FindProperty("argument").intValue = value; s.ApplyModifiedPropertiesWithoutUndo(); return b;
    }
    static Button Button(string name, Transform parent, string label, float x, float y, float w, float h)
    { var r = Panel(name, parent, x, y, w, h); r.GetComponent<Image>().color = Color.white; var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = r.GetComponent<Image>(); theme.Apply(b); Text("Label", r, label, 26, true, 16, 8, w - 32, h - 16).alignment = TextAnchor.MiddleCenter; return b; }
    static RectTransform Scroll(string name, Transform parent, float x, float y, float w, float h, out Text body)
    {
        var r = Group(name, parent); Place(r, x, y, w, h); var scroll = r.gameObject.AddComponent<ScrollRect>();
        var viewport = Panel("Viewport", r, 0, 0, w, h); Stretch(viewport); viewport.GetComponent<Image>().color = new Color(1, 1, 1, .015f); viewport.gameObject.AddComponent<RectMask2D>();
        body = Text("Body", viewport, "", 26, false, 8, 0, w - 16, 1); body.rectTransform.anchorMax = Vector2.one; body.rectTransform.sizeDelta = new Vector2(-16, 1); body.verticalOverflow = VerticalWrapMode.Overflow;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; scroll.viewport = viewport; scroll.content = body.rectTransform; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 36; return r;
    }
    static void Set(UnityEngine.Object obj, string field, UnityEngine.Object value) { var so = new SerializedObject(obj); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static RectTransform Group(string name, Transform parent) { var g = new GameObject(name, typeof(RectTransform)); if (parent != null) g.transform.SetParent(parent, false); return (RectTransform)g.transform; }
    static RectTransform Overlay(string name, Transform parent) { var r = Group(name, parent); Stretch(r); r.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .85f); return r; }
    static RectTransform Panel(string name, Transform parent, float x, float y, float w, float h) { var r = Group(name, parent); Place(r, x, y, w, h); r.gameObject.AddComponent<Image>().color = theme.background; return r; }
    static Text Text(string name, Transform parent, string text, int size, bool bold, float x, float y, float w, float h)
    { var r = Group(name, parent); Place(r, x, y, w, h); var t = r.gameObject.AddComponent<Text>(); t.font = bold ? theme.headingFont : theme.bodyFont; t.fontSize = size; t.text = text; t.color = theme.primaryText; t.raycastTarget = false; t.supportRichText = false; return t; }
    static void Place(RectTransform r, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); }
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
}
#endif
