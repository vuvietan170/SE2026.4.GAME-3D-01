#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HUSEscape.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One-off authoring entry point. Copy into Assets/Editor to run, then remove that copy.</summary>
public static class Phase18BMenuDesign
{
    private const string Menu = "Assets/_Project/Scenes/MainMenu/MainMenu.unity";
    private const string ThemePath = "Assets/_Project/UI/HorrorTheme.asset";
    private const string BackgroundPath = "Assets/_Project/UI/Sprites/Floor01_Menu.png";
    private static UITheme theme;

    /// <summary>Renders the saved menu layout offscreen at three 16:9 sizes; never saves the temporary render camera.</summary>
    public static void Preview()
    {
        try
        {
            if (!CaptureFloor()) throw new Exception("Could not capture the existing corridor.");
            var scene = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            var view = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MainMenuView>(true)).Single();
            theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            view.transform.Find("QuitConfirmation/Dialog").GetComponent<Image>().color = theme.background;
            foreach (var label in view.GetComponentsInChildren<Text>(true))
                if (label.transform.parent.name == "ContinueButton" || label.transform.parent.name == "SettingsButton") label.color = theme.secondaryText;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Menu);
            var canvas = view.GetComponent<Canvas>(); var scaler = view.GetComponent<CanvasScaler>();
            var cameraObject = new GameObject("Temporary_Menu_Preview_Camera"); var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; camera.nearClipPlane = .1f;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            scaler.enabled = false; view.Bind(); view.SetState(true, "");
            var rows = new System.Collections.Generic.List<string>();
            foreach (int width in new[] { 1280, 1920, 2560 })
            {
                int height = width * 9 / 16;
                var target = new RenderTexture(width, height, 24); camera.targetTexture = target;
                canvas.scaleFactor = width / 1920f;
                for (int mode = 0; mode < 2; mode++)
                {
                    if (mode == 0) view.CancelQuit(); else view.OpenQuitConfirmation();
                    Canvas.ForceUpdateCanvases();
                    var root = (RectTransform)view.transform;
                    foreach (var text in view.GetComponentsInChildren<Text>())
                    {
                        if (string.IsNullOrEmpty(text.text)) continue;
                        if (text.preferredHeight > text.rectTransform.rect.height + 1)
                            throw new Exception("Text overflow: " + width + "/" + text.name + ": " + text.preferredHeight + " > " + text.rectTransform.rect.height);
                        Vector3[] corners = new Vector3[4]; text.rectTransform.GetWorldCorners(corners);
                        foreach (var corner in corners)
                        {
                            Vector3 point = root.InverseTransformPoint(corner);
                            if (point.x < root.rect.xMin - 1 || point.x > root.rect.xMax + 1 || point.y < root.rect.yMin - 1 || point.y > root.rect.yMax + 1)
                                throw new Exception("Outside canvas: " + width + "/" + text.name);
                        }
                    }
                    camera.Render(); var old = RenderTexture.active; RenderTexture.active = target;
                    var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                    string name = (mode == 0 ? "menu-" : "quit-") + width + "x" + height + ".png";
                    File.WriteAllBytes(Output(name), image.EncodeToPNG()); rows.Add("PASS offscreen layout/text bounds " + name);
                    RenderTexture.active = old; UnityEngine.Object.DestroyImmediate(image);
                }
                camera.targetTexture = null; target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
            UnityEngine.Object.DestroyImmediate(cameraObject);
            File.WriteAllLines(Output("layout-results.txt"), rows);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Output("preview-error.txt"), e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
    }

    public static void Author()
    {
        try
        {
            if (AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath) != null)
                throw new InvalidOperationException("Menu theme already exists; refusing to re-author blindly.");
            theme = ScriptableObject.CreateInstance<UITheme>();
            theme.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
            theme.headingFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-SemiBold.ttf");
            if (theme.bodyFont == null || theme.headingFont == null) throw new Exception("Official fonts missing.");
            AssetDatabase.CreateAsset(theme, ThemePath);
            bool captured = CaptureFloor();
            var scene = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            var view = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MainMenuView>(true)).Single();
            var so = new SerializedObject(view);
            var start = (Button)so.FindProperty("startButton").objectReferenceValue;
            var status = (Text)so.FindProperty("statusText").objectReferenceValue;
            var root = (RectTransform)view.transform;
            var title = root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Title");
            var oldBackground = root.GetComponentsInChildren<Image>(true).Single(i => i.name == "Background");
            oldBackground.color = theme.background; oldBackground.raycastTarget = false;
            Stretch(oldBackground.rectTransform);

            if (captured)
            {
                var picture = new GameObject("Floor01_Backdrop", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                picture.transform.SetParent(root, false); Stretch(picture.rectTransform);
                picture.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
                picture.color = new Color(.65f, .7f, .78f, 1); picture.raycastTarget = false;
                picture.transform.SetSiblingIndex(1);
            }
            var shade = Image("Backdrop_Shade", root, new Color(.025f, .035f, .05f, .58f)); Stretch(shade.rectTransform); shade.transform.SetSiblingIndex(2);
            var left = Image("Navigation_Panel", root, new Color(.063f, .075f, .094f, .97f)); Place(left.rectTransform, 0, 0, 840, 1080); left.transform.SetSiblingIndex(3);
            var line = Image("Accent_Rule", root, theme.accent); Place(line.rectTransform, 96, 208, 64, 4);
            Place(title.rectTransform, 88, 104, 704, 100); Style(title, 76, true); title.text = "HUS ESCAPE";
            var subtitle = Text("Subtitle", root, "ĐÊM KINH HOÀNG\nTRƯỚC DEADLINE", 28, true, theme.secondaryText);
            Place(subtitle.rectTransform, 96, 240, 640, 88);

            Place(start.GetComponent<RectTransform>(), 96, 384, 640, 72);
            theme.Apply(start); start.GetComponent<Image>().color = Color.white; start.interactable = false;
            var startLabel = start.GetComponentInChildren<Text>(true); Style(startLabel, 28, true); startLabel.text = "Bắt đầu"; startLabel.alignment = TextAnchor.MiddleLeft;
            Inset(startLabel.rectTransform, 24, 8);
            var cont = Button("ContinueButton", root, "Tiếp tục", 480);
            cont.interactable = false;
            var contHint = Text("ContinueHint", root, "Chưa khả dụng — tiếp tục bằng F5 trong game.", 20, false, theme.secondaryText);
            Place(contHint.rectTransform, 120, 552, 610, 32);
            var settings = Button("SettingsButton", root, "Cài đặt", 608);
            settings.interactable = false;
            var settingsHint = Text("SettingsHint", root, "Chưa khả dụng trong phiên bản này.", 20, false, theme.secondaryText);
            Place(settingsHint.rectTransform, 120, 680, 610, 32);
            var quit = Button("QuitButton", root, "Thoát game", 736);
            Place(status.rectTransform, 96, 840, 640, 88); Style(status, 24, false); status.color = theme.accent; status.text = "";
            var footer = Text("NavigationHelp", root, "↑ ↓  Chọn     Enter  Xác nhận     Chuột  Tương tác", 20, false, theme.secondaryText);
            Place(footer.rectTransform, 96, 968, 680, 48);
            var location = Text("Location", root, "TÒA NHÀ T3\nMột đêm trước hạn chót.", 28, false, theme.primaryText);
            Place(location.rectTransform, 1024, 888, 760, 96);

            var blocker = Image("QuitConfirmation", root, new Color(.02f, .025f, .035f, .94f)); Stretch(blocker.rectTransform); blocker.raycastTarget = true;
            var dialog = Image("Dialog", blocker.transform, theme.background); Place(dialog.rectTransform, 480, 308, 960, 464);
            var rule = Image("Rule", dialog.transform, theme.danger); Place(rule.rectTransform, 0, 0, 960, 4);
            var heading = Text("Heading", dialog.transform, "THOÁT GAME?", 36, true, theme.primaryText); Place(heading.rectTransform, 48, 40, 864, 64);
            var body = Text("Message", dialog.transform, "Bạn có muốn thoát game? Tiến trình chưa lưu sẽ không được ghi tự động.", 26, false, theme.primaryText); Place(body.rectTransform, 48, 136, 864, 136);
            var cancel = Button("CancelQuitButton", dialog.transform, "Quay lại / Esc", 320); Place(cancel.GetComponent<RectTransform>(), 48, 320, 416, 80);
            var confirm = Button("ConfirmQuitButton", dialog.transform, "Xác nhận thoát", 320); Place(confirm.GetComponent<RectTransform>(), 496, 320, 416, 80); theme.Apply(confirm, true);
            Link(start, quit, quit); Link(quit, start, start);
            var n = cancel.navigation; n.mode = Navigation.Mode.Explicit; n.selectOnRight = confirm; n.selectOnLeft = confirm; cancel.navigation = n;
            n = confirm.navigation; n.mode = Navigation.Mode.Explicit; n.selectOnLeft = cancel; n.selectOnRight = cancel; confirm.navigation = n;
            blocker.gameObject.SetActive(false);
            so.FindProperty("theme").objectReferenceValue = theme;
            so.FindProperty("quitButton").objectReferenceValue = quit;
            so.FindProperty("continueButton").objectReferenceValue = cont;
            so.FindProperty("settingsButton").objectReferenceValue = settings;
            so.FindProperty("quitConfirmation").objectReferenceValue = blocker.gameObject;
            so.FindProperty("confirmQuitButton").objectReferenceValue = confirm;
            so.FindProperty("cancelQuitButton").objectReferenceValue = cancel;
            so.FindProperty("quitMessageText").objectReferenceValue = body;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Menu);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Output("authoring.txt"), "Authored existing MainMenu; background from actual Floor01: " + captured + "; no gameplay scene saved.");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Output("authoring-error.txt"), e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
    }

    private static bool CaptureFloor()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity", OpenSceneMode.Single);
        var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
        if (camera == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return false;
        var target = new RenderTexture(1920, 1080, 24);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            camera.transform.position = new Vector3(-4.2f, 2.15f, 29);
            camera.transform.LookAt(new Vector3(5, 2.35f, 57)); camera.fieldOfView = 62;
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
            File.WriteAllBytes(BackgroundPath, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(BackgroundPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(BackgroundPath);
            importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false; importer.maxTextureSize = 2048; importer.SaveAndReimport();
            return true;
        }
        catch (Exception e) { File.WriteAllText(Output("background-note.txt"), e.ToString()); return false; }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release(); UnityEngine.Object.DestroyImmediate(target); }
    }
    private static void Link(Button button, Button up, Button down) { var n = button.navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = up; n.selectOnDown = down; button.navigation = n; }
    private static Image Image(string name, Transform parent, Color color)
    {
        var result = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>(); result.transform.SetParent(parent, false); result.color = color; result.raycastTarget = false; return result;
    }
    private static Text Text(string name, Transform parent, string content, int size, bool heading, Color color)
    {
        var result = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>(); result.transform.SetParent(parent, false); Style(result, size, heading); result.text = content; result.color = color; return result;
    }
    private static void Style(Text text, int size, bool heading)
    {
        text.font = heading ? theme.headingFont : theme.bodyFont; text.fontSize = size; text.fontStyle = FontStyle.Normal;
        text.color = theme.primaryText; text.alignment = TextAnchor.UpperLeft; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; text.raycastTarget = false; text.supportRichText = false;
    }
    private static Button Button(string name, Transform parent, string label, float top)
    {
        var image = Image(name, parent, Color.white); image.raycastTarget = true; Place(image.rectTransform, 96, top, 640, 72);
        var result = image.gameObject.AddComponent<Button>(); result.targetGraphic = image; theme.Apply(result);
        var text = Text("Label", result.transform, label, 28, true, theme.primaryText); text.alignment = TextAnchor.MiddleLeft; Inset(text.rectTransform, 24, 8); return result;
    }
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    { rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); }
    private static void Stretch(RectTransform rect)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static void Inset(RectTransform rect, float x, float y)
    { Stretch(rect); rect.offsetMin = new Vector2(x, y); rect.offsetMax = new Vector2(-x, -y); }
    private static string Output(string name)
    {
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-phase18Output");
        return Path.Combine(args[index + 1], name);
    }
}
#endif
