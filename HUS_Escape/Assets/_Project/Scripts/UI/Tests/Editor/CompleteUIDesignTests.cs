using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HUSEscape.UI
{
    public sealed class CompleteUIDesignTests
    {
        [TestCase("Key_A101", "chìa khóa A101")]
        [TestCase("Key_A102 và Key_Lab", "chìa khóa A102 và chìa khóa LAB")]
        [TestCase("item:Key_A101_more", "item:Key_A101_more")]
        [TestCase(null, "")]
        public void DisplayLocalization_ChangesOnlyKnownWholeTokens(string value, string expected)
            => Assert.That(UIDisplayText.Format(value), Is.EqualTo(expected));

        [Test]
        public void Settings_ValidatesVersionRangesAndNonFiniteValues()
        {
            var data = new GameSettingsData { width = 1920, height = 1080, quality = 0 };
            Assert.That(GameSettings.Valid(data, 1), Is.True);
            data.volume = float.NaN; Assert.That(GameSettings.Valid(data, 1), Is.False);
            data.volume = 1; data.version = 2; Assert.That(GameSettings.Valid(data, 1), Is.False);
            data.version = 1; data.sensitivity = float.PositiveInfinity; Assert.That(GameSettings.Valid(data, 1), Is.False);
        }
        [Test]
        public void Settings_RoundTripsIndependentPreferencesAndRejectsCorruptData()
        {
            string key = "HUS.Test." + Guid.NewGuid();
            var data = new GameSettingsData { width = 1280, height = 720, quality = 0, volume = .4f, sensitivity = .22f };
            try
            {
                GameSettings.Write(data, key);
                Assert.That(JsonUtility.ToJson(GameSettings.Read(data, key)), Is.EqualTo(JsonUtility.ToJson(data)));
                PlayerPrefs.SetString(key, "broken"); var fallback = GameSettings.Read(data, key);
                Assert.That(fallback.volume, Is.EqualTo(.4f)); Assert.That(fallback, Is.Not.SameAs(data));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }
        [Test]
        public void GameplayPrefab_ContainsOneRendererPerSurfaceAndOriginalSingleEventSystem()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameplayHUD.prefab");
            Assert.That(root.GetComponentsInChildren<EventSystem>(true).Length, Is.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<PuzzleModalView>(true).Length, Is.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<ApplicationPanel>(true).Length, Is.EqualTo(1));
            var view = root.GetComponent<GameplayHUDView>();
            Assert.That(view.Puzzle, Is.Not.Null); Assert.That(view.Application, Is.Not.Null);
            foreach (var component in root.GetComponentsInChildren<Component>(true)) Assert.That(component, Is.Not.Null, "No missing component");
            foreach (var panel in new Component[] { view.Puzzle, view.Application })
            {
                var so = new SerializedObject(panel);
                Assert.That(so.FindProperty("eventSystem").objectReferenceValue, Is.Not.Null);
                Assert.That(panel.GetComponentsInChildren<Text>(true).All(t => t.font != null && t.font.name.StartsWith("BeVietnamPro")), Is.True);
            }
            Assert.That(root.GetComponent<CanvasScaler>().referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
        }
        [Test]
        public void MenuAndBootstrap_HaveExplicitFrontendBindingsWithoutAnotherCore()
        {
            foreach (string path in new[] { "Assets/_Project/Scenes/MainMenu/MainMenu.unity", "Assets/_Project/Scenes/Bootstrap/Bootstrap.unity" })
            {
                var scene = SceneManager.GetSceneByPath(path); bool loaded = scene.isLoaded;
                try
                {
                    if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                    Assert.That(components.All(c => c != null), Is.True);
                    if (path.Contains("MainMenu")) Assert.That(components.OfType<MainMenuView>().Single().Application, Is.Not.Null);
                    else
                    {
                        var frontend = components.Single(c => c.GetType().Name == "FrontendFlow");
                        var so = new SerializedObject(frontend);
                        Assert.That(so.FindProperty("bootstrap").objectReferenceValue, Is.Not.Null);
                        Assert.That(so.FindProperty("definitions").arraySize, Is.EqualTo(17));
                    }
                }
                finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
            }
        }
    }
}
