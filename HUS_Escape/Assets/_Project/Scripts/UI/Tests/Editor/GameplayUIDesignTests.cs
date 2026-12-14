using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace HUSEscape.UI
{
    public sealed class GameplayUIDesignTests
    {
        [TestCase("Floor01")]
        [TestCase("Campus")]
        [TestCase("TrainingOffice")]
        public void GameplayScene_HasOneBoundViewAndUnmodifiedInputActions(string area)
        {
            string path = "Assets/_Project/Scenes/" + area + "_Prototype.unity";
            var scene = SceneManager.GetSceneByPath(path); bool owned = !scene.IsValid() || !scene.isLoaded;
            try
            {
                if (owned) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                var roots = scene.GetRootGameObjects();
                var view = roots.SelectMany(r => r.GetComponentsInChildren<GameplayHUDView>(true)).Single();
                Assert.That(view.SlotCount, Is.EqualTo(12));
                var modules = roots.SelectMany(r => r.GetComponentsInChildren<EventSystem>(true)).ToArray();
                Assert.That(modules.Length, Is.EqualTo(1));
                var input = modules[0].GetComponent<InputSystemUIInputModule>();
                var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
                Assert.That(input.actionsAsset, Is.SameAs(actions));
                Assert.That(input.move, Is.Not.Null, "Saved UI/Navigate reference");
                Assert.That(input.cancel, Is.Not.Null, "Saved UI/Cancel reference");
                Assert.That(input.leftClick, Is.Not.Null, "Saved UI/Click reference");
                Assert.That(input.move.action.id, Is.EqualTo(actions.FindAction("UI/Navigate").id));
                Assert.That(input.cancel.action.id, Is.EqualTo(actions.FindAction("UI/Cancel").id));
                Assert.That(input.leftClick.action.id, Is.EqualTo(actions.FindAction("UI/Click").id));
                foreach (string type in new[] { "InventoryUI", "QuestPuzzleUI" })
                {
                    var adapter = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Single(c => c != null && c.GetType().Name == type);
                    Assert.That(new SerializedObject(adapter).FindProperty("presentation").objectReferenceValue, Is.SameAs(view), type);
                }
                foreach (var t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), Is.Zero, t.name);
                var inventory = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Single(c => c != null && c.GetType().Name == "InventoryUI");
                var visuals = new SerializedObject(inventory).FindProperty("itemVisuals");
                var key = Enumerable.Range(0, visuals.arraySize).Select(i => visuals.GetArrayElementAtIndex(i)).Single(p => p.FindPropertyRelative("itemId").stringValue == "Key_A101");
                Assert.That(key.FindPropertyRelative("displayName").stringValue, Is.EqualTo("Chìa khóa A101"));
            }
            finally { if (owned && scene.IsValid()) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void MenuCamera_IsSceneOwnedUntaggedSilentAndRendersNoGameplayGeometry()
        {
            const string path = "Assets/_Project/Scenes/MainMenu/MainMenu.unity";
            var scene = SceneManager.GetSceneByPath(path); bool owned = !scene.IsValid() || !scene.isLoaded;
            try
            {
                if (owned) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single();
                Assert.That(camera.enabled, Is.True); Assert.That(camera.tag, Is.EqualTo("Untagged"));
                Assert.That(camera.cullingMask, Is.Zero); Assert.That(camera.targetDisplay, Is.Zero);
                Assert.That(camera.GetComponent<AudioListener>(), Is.Null);
                Assert.That(camera.GetComponents<Component>().Any(c => c.GetType().Name == "UniversalAdditionalCameraData"), Is.True);
                Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            }
            finally { if (owned && scene.IsValid()) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
