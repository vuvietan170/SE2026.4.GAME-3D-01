using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HUSEscape.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HUSEscape.UI
{
    /// <summary>Reflection crosses only the existing default-assembly boundary; all components are production objects.</summary>
    public sealed class GameplayHUDPlayModeTests
    {
        private Scene original, floor;
        private GameplayHUDView view;
        private MonoBehaviour quests, inventory, inventoryUI, questUI, gate;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings previousSettings, settings;
        private HideFlags previousFlags;
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Floor01_Prototype.unity", LoadSceneMode.Additive);
            floor = SceneManager.GetSceneByPath("Assets/_Project/Scenes/Floor01_Prototype.unity"); SceneManager.SetActiveScene(floor);
            view = Find<GameplayHUDView>(); quests = Named("QuestManager"); inventory = Named("PlayerInventory"); inventoryUI = Named("InventoryUI"); questUI = Named("QuestPuzzleUI"); gate = Named("GameplayInputGate");
            previousSettings = InputSystem.settings; previousFlags = previousSettings.hideFlags;
            if (previousFlags == HideFlags.HideAndDontSave) previousSettings.hideFlags = HideFlags.DontSave;
            settings = Object.Instantiate(previousSettings); settings.hideFlags = HideFlags.HideAndDontSave;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings = settings; keyboard = InputSystem.AddDevice<Keyboard>();
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(Property<bool>(gate, "IsBlocked"), Is.False);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (inventoryUI != null) Call(inventoryUI, "SetOpen", false);
            if (questUI != null) Call(questUI, "CloseModal");
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (previousSettings != null) { InputSystem.settings = previousSettings; previousSettings.hideFlags = previousFlags; }
            if (settings != null) Object.Destroy(settings);
            foreach (var session in Object.FindObjectsByType<MonoBehaviour>().Where(c => c.GetType().Name == "JourneySession")) Object.Destroy(session.gameObject);
            foreach (var core in Object.FindObjectsByType<GameBootstrap>()) Object.Destroy(core.gameObject);
            yield return null;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (floor.IsValid() && floor.isLoaded) yield return SceneManager.UnloadSceneAsync(floor);
            Time.timeScale = 1;
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator Hud_TracksProductionQuestAndInventoryProgress()
        {
            Assert.That(view.Objective, Is.EqualTo(UIDisplayText.Format(Property<string>(quests, "CurrentObjective"))));
            string old = view.Objective;
            Assert.That(Call(inventory, "AddItem", "Key_A101"), Is.EqualTo(true));
            yield return null; yield return null;
            Assert.That(view.Objective, Is.Not.EqualTo(old));
            Assert.That(view.Objective, Is.EqualTo(UIDisplayText.Format(Property<string>(quests, "CurrentObjective"))));
            Assert.That(Call(inventoryUI, "SetOpen", true), Is.EqualTo(true)); yield return null;
            Assert.That(view.SlotCount, Is.EqualTo(12));
            Assert.That(view.GetComponentsInChildren<KeyIconGraphic>().Length, Is.EqualTo(12));
            Assert.That(Field<Text>(view, "itemName").text, Is.EqualTo("Chìa khóa A101"));
            Assert.That(Field<Text>(view, "itemDescription").text, Does.Contain("A101"));
            Assert.That(Field<KeyIconGraphic[]>(view, "slotIcons").Count(i => i.enabled), Is.EqualTo(1));
            Canvas.ForceUpdateCanvases();
            Assert.That(Field<KeyIconGraphic[]>(view, "slotIcons")[0].GetComponent<CanvasRenderer>().GetMesh().vertexCount, Is.GreaterThan(0), "Enabled icons must actually submit visible geometry.");
        }
        [UnityTest]
        public IEnumerator Inventory_TabEscapePauseAndReleaseUseExistingGate()
        {
            yield return Press(Key.Tab); Assert.That(view.InventoryVisible, Is.True);
            Assert.That(Time.timeScale, Is.Zero); Assert.That(Property<bool>(gate, "IsBlocked"), Is.True);
            Assert.That(Object.FindObjectsByType<GameBootstrap>().Single().Manager.CurrentState, Is.EqualTo(GameState.Paused));
            yield return Press(Key.RightArrow);
            Assert.That(Field<EventSystem>(view, "eventSystem").currentSelectedGameObject, Is.SameAs(Field<Button[]>(view, "slotButtons")[1].gameObject));
            yield return Press(Key.Escape); Assert.That(view.InventoryVisible, Is.False);
            yield return null; yield return null; Assert.That(Time.timeScale, Is.EqualTo(1)); Assert.That(Property<bool>(gate, "IsBlocked"), Is.False);
        }
        [UnityTest]
        public IEnumerator Journal_JEscapeAndScrollDoNotChangeFacts()
        {
            var before = (string[])Call(quests, "CaptureFacts");
            yield return Press(Key.J); Assert.That(view.JournalVisible, Is.True); Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Field<Text>(view, "journalObjective").text, Is.EqualTo(UIDisplayText.Format(Property<string>(quests, "CurrentObjective"))));
            string text = Field<Text>(view, "journalText").text;
            Assert.That(text, Does.Contain("[ĐANG THỰC HIỆN]").And.Contain("[CHƯA BẮT ĐẦU]"));
            Assert.That(text, Does.Not.Contain("2018").And.Not.Contain("A → C → B"));
            yield return Press(Key.DownArrow); yield return Press(Key.J);
            Assert.That(view.JournalVisible, Is.False);
            Assert.That((string[])Call(quests, "CaptureFacts"), Is.EqualTo(before));
            yield return null; yield return Press(Key.J); yield return Press(Key.Escape); Assert.That(view.JournalVisible, Is.False);
        }
        [UnityTest]
        public IEnumerator CloseButton_LeavesInputReleaseGuardAndNoInventoryMutation()
        {
            Assert.That(Call(inventoryUI, "SetOpen", true), Is.EqualTo(true)); yield return null;
            Field<Button>(view, "inventoryClose").onClick.Invoke();
            Assert.That(view.InventoryVisible, Is.False);
            Assert.That(Property<bool>(gate, "IsBlocked"), Is.True, "Release-frame protection must still apply.");
            Assert.That(Call(gate, "PlayerPressed", "Interact"), Is.EqualTo(false));
            Assert.That(Call(gate, "PlayerPressed", "Pickup"), Is.EqualTo(false));
            Assert.That((string[])Call(quests, "CaptureFacts"), Is.Empty);
            yield return null; yield return null;
        }
        [UnityTest]
        public IEnumerator F5_ProgressOwnsPauseAndEscapeClosesIt()
        {
            yield return Press(Key.F5);
            Assert.That(Property<object>(questUI, "Mode").ToString(), Is.EqualTo("Progress"));
            Assert.That(view.JournalVisible || view.InventoryVisible, Is.False); Assert.That(Time.timeScale, Is.Zero);
            yield return Press(Key.Escape); yield return null;
            Assert.That(Property<object>(questUI, "Mode").ToString(), Is.EqualTo("None"));
        }
        [UnityTest]
        public IEnumerator PromptArbitration_IsOnePresentationAndNeverMutatesFacts()
        {
            view.SetHud("Mục tiêu", "", true, true);
            view.OfferPrompt(view, "E — Tương tác gần", 1);
            view.OfferPrompt(questUI, "E — Tương tác xa", 10);
            Assert.That(view.Prompt, Is.EqualTo("E — Tương tác gần"));
            Assert.That((string[])Call(quests, "CaptureFacts"), Is.Empty);
            yield return null; yield return null; yield return null;
            Assert.That(view.Prompt, Is.Empty);
        }
        [UnityTest]
        public IEnumerator Inventory_MouseHoverShowsDetailsWithoutUsingItem()
        {
            Call(inventory, "AddItem", "Key_A101"); Call(inventoryUI, "SetOpen", true); yield return null;
            mouse = InputSystem.AddDevice<Mouse>(); Canvas.ForceUpdateCanvases();
            var rect = Field<Button[]>(view, "slotButtons")[1].GetComponent<RectTransform>();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) });
            yield return null; yield return null;
            Assert.That(Field<Text>(view, "itemName").text, Is.EqualTo("Ô trống"));
            rect = Field<Button[]>(view, "slotButtons")[0].GetComponent<RectTransform>();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) });
            yield return null; yield return null;
            Assert.That(Field<Text>(view, "itemName").text, Is.EqualTo("Chìa khóa A101"));
            Assert.That(Call(inventory, "HasItem", "Key_A101"), Is.EqualTo(true));
        }
        [UnityTest]
        public IEnumerator DisabledAdapter_ClosesInventoryAndReenableHasOneSubscription()
        {
            Call(inventoryUI, "SetOpen", true); yield return null;
            inventoryUI.enabled = false; yield return null; yield return null;
            Assert.That(view.InventoryVisible, Is.False); Assert.That(Time.timeScale, Is.EqualTo(1));
            inventoryUI.enabled = true; yield return null; yield return null;
            Assert.That(Call(inventoryUI, "SetOpen", true), Is.EqualTo(true));
            var listeners = Field<Delegate>(view, "InventoryCloseRequested");
            Assert.That(listeners.GetInvocationList().Count(d => ReferenceEquals(d.Target, inventoryUI)), Is.EqualTo(1));
            Field<Button>(view, "inventoryClose").onClick.Invoke(); Assert.That(view.InventoryVisible, Is.False);
        }
        private IEnumerator Press(Key key)
        { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; }
        private T Find<T>() where T : Component => floor.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        private MonoBehaviour Named(string name) => floor.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Single(c => c != null && c.GetType().Name == name);
        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Flags).GetValue(owner);
        private static T Property<T>(object owner, string name) => (T)owner.GetType().GetProperty(name, Flags).GetValue(owner);
        private static object Call(object owner, string name, params object[] args) => owner.GetType().GetMethod(name, Flags).Invoke(owner, args);
    }
}
