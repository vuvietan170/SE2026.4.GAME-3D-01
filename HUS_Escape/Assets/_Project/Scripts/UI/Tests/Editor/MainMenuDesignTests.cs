using System.Linq;
using HUSEscape.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace HUSEscape.UI
{
    public sealed class MainMenuDesignTests
    {
        [Test]
        public void AuthoredMenu_ExtendedButtonsAwaitBindingAndAllReferencesExist()
        {
            const string path = "Assets/_Project/Scenes/MainMenu/MainMenu.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            try
            {
                if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                var view = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MainMenuView>(true)).Single();
                var serialized = new SerializedObject(view);
                foreach (string property in new[] { "theme", "startButton", "statusText", "eventSystem", "quitButton", "quitConfirmation", "confirmQuitButton", "cancelQuitButton", "quitMessageText" })
                    Assert.That(serialized.FindProperty(property).objectReferenceValue, Is.Not.Null, property);
                foreach (string property in new[] { "continueButton", "settingsButton" })
                {
                    var button = (Button)serialized.FindProperty(property).objectReferenceValue;
                    Assert.That(button.interactable, Is.False);
                    Assert.That(button.onClick.GetPersistentEventCount(), Is.Zero);
                    Assert.That(button.navigation.mode, Is.EqualTo(Navigation.Mode.Explicit));
                }
                var scaler = view.GetComponent<CanvasScaler>();
                Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
                Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(.5f));
                Assert.That(view.GetComponentsInChildren<Text>(true).All(t => t.font != null && t.font.name.StartsWith("BeVietnamPro")), Is.True);
                Assert.That(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GameBootstrap>(true)), Is.Empty);
            }
            finally { if (!alreadyLoaded && scene.IsValid()) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void Theme_ProvidesDistinctButtonStatesAndLicensedFontAssets()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/HorrorTheme.asset");
            Assert.That(theme, Is.Not.Null);
            Assert.That(theme.bodyFont, Is.Not.Null); Assert.That(theme.headingFont, Is.Not.Null);
            var go = new GameObject("Theme fixture", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                var button = go.GetComponent<Button>(); theme.Apply(button);
                var colors = button.colors;
                Assert.That(new[] { colors.normalColor, colors.highlightedColor, colors.pressedColor, colors.selectedColor, colors.disabledColor }.Distinct().Count(), Is.EqualTo(5));
            }
            finally { Object.DestroyImmediate(go); }
            Assert.That(System.IO.File.ReadAllText("Assets/_Project/UI/Fonts/OFL.txt"), Does.Contain("SIL OPEN FONT LICENSE"));
        }
    }
}
