using System;
using System.IO;
using System.Linq;
using System.Collections;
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
    /// <summary>Production components in the real Floor scene, loaded additively to protect the runner.
    /// Reflection crosses the existing default-assembly boundary, not a replacement implementation.</summary>
    public sealed class CompleteUIPlayModeTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        Scene original, floor;
        GameplayHUDView view;
        MonoBehaviour ui, gate, quests, frontend, session;
        Keyboard keyboard;
        InputSettings previous, settings;
        HideFlags flags;
        string storage, preference;
        float volume;
        int quality;
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            volume = AudioListener.volume; quality = QualitySettings.GetQualityLevel(); original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Floor01_Prototype.unity", LoadSceneMode.Additive);
            floor = SceneManager.GetSceneByPath("Assets/_Project/Scenes/Floor01_Prototype.unity"); SceneManager.SetActiveScene(floor);
            for (int i = 0; i < 6; i++) yield return null;
            view = Find<GameplayHUDView>(); ui = Named("QuestPuzzleUI"); gate = Named("GameplayInputGate"); quests = Named("QuestManager");
            frontend = Object.FindObjectsByType<MonoBehaviour>().Single(c => c.GetType().Name == "FrontendFlow");
            session = Object.FindObjectsByType<MonoBehaviour>().Single(c => c.GetType().Name == "JourneySession");
            storage = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Phase18TestStorage", Guid.NewGuid().ToString("N"));
            preference = "HUS.Test." + Guid.NewGuid();
            SetProperty(frontend, "StorageDirectoryOverride", storage); SetProperty(frontend, "PreferencesKey", preference);
            SetProperty(session, "StorageDirectoryOverride", storage); SetProperty(Named("Floor01SaveSystem"), "StorageDirectoryOverride", storage);
            previous = InputSystem.settings; flags = previous.hideFlags; previous.hideFlags = HideFlags.DontSave;
            settings = Object.Instantiate(previous); settings.hideFlags = HideFlags.HideAndDontSave;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings = settings; keyboard = InputSystem.AddDevice<Keyboard>();
            Assert.That(Property<bool>(gate, "IsBlocked"), Is.False);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (ui != null) Call(ui, "CloseModal");
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous; previous.hideFlags = flags; Object.Destroy(settings);
            PlayerPrefs.DeleteKey(preference); PlayerPrefs.Save(); AudioListener.volume = volume; QualitySettings.SetQualityLevel(quality);
            if (session != null) Object.Destroy(session.gameObject);
            foreach (var core in Object.FindObjectsByType<GameBootstrap>()) Object.Destroy(core.gameObject);
            yield return null;
            if (original.isLoaded) SceneManager.SetActiveScene(original);
            if (floor.isLoaded) yield return SceneManager.UnloadSceneAsync(floor);
            Time.timeScale = 1; LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator InformationAndClue_ScrollCloseAndGateGameplay()
        {
            string body = string.Join("\n", Enumerable.Repeat("Nội dung tiếng Việt — thông tin dài", 80));
            Call(ui, "ShowInformation", "THÔNG TIN", body); yield return null;
            Assert.That(view.Puzzle.IsOpen, Is.True); Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Call(gate, "PlayerPressed", "Interact"), Is.EqualTo(false));
            var scroll = Field<ScrollRect>(view.Puzzle, "scroll"); Canvas.ForceUpdateCanvases();
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            yield return Press(Key.Escape); Assert.That(view.Puzzle.IsOpen, Is.False);
            Assert.That(view.Application.IsOpen, Is.False, "Esc closes the current modal, without opening Pause.");
            yield return null;
            var note = Named("ClueNote"); SetField(ui, "currentNote", note); Open("Clue"); Call(note, "Read", quests); yield return null;
            Assert.That(view.Puzzle.IsOpen, Is.True); Assert.That(Field<Text>(view.Puzzle, "body").text.Length, Is.GreaterThan(0));
            yield return Press(Key.Enter); Assert.That(view.Puzzle.IsOpen, Is.False, "Enter activates the focused Close button on a reading modal.");
        }
        [UnityTest]
        public IEnumerator Code_MouseKeyboardWrongCorrectAndNoPrematureReward()
        {
            var cabinet = Named("CodeLockCabinet"); SetField(ui, "currentCabinet", cabinet); Open("Code"); yield return null;
            yield return Press(Key.Digit1); yield return Press(Key.Digit1); yield return Press(Key.Digit1); yield return Press(Key.Digit1); yield return Press(Key.Enter);
            Assert.That(Property<bool>(cabinet, "IsUnlocked"), Is.False); Assert.That(view.Puzzle.Feedback, Is.Not.Empty);
            yield return Press(Key.Delete);
            foreach (int digit in new[] { 2, 0, 1, 8 })
            {
                var button = view.Puzzle.GetComponentsInChildren<PuzzleCommandButton>().Single(b => Field<PuzzleCommand>(b, "command") == PuzzleCommand.Digit && Field<int>(b, "argument") == digit);
                button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }); yield return null;
            }
            Assert.That(Property<string>(ui, "EnteredCode"), Is.EqualTo("2018"));
            view.Puzzle.Request(PuzzleCommand.Submit); Assert.That(Property<bool>(cabinet, "IsUnlocked"), Is.True);
            Assert.That(Property<bool>(cabinet, "IsOpening"), Is.True);
            Assert.That(Field<GameObject>(cabinet, "keyPickup").activeSelf, Is.False);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(Field<GameObject>(cabinet, "keyPickup").activeSelf, Is.True);
        }
        [UnityTest]
        public IEnumerator PuzzleCommands_DeduplicateSameFrameAndEnterDoesNotClickDigit()
        {
            SetField(ui, "currentCabinet", Named("CodeLockCabinet")); Open("Code"); yield return null;
            view.Puzzle.Request(PuzzleCommand.Digit, 2); view.Puzzle.Request(PuzzleCommand.Digit, 2);
            Assert.That(Property<string>(ui, "EnteredCode"), Is.EqualTo("2"));
            var digit = view.Puzzle.GetComponentsInChildren<PuzzleCommandButton>().First(b => Field<PuzzleCommand>(b, "command") == PuzzleCommand.Digit);
            digit.OnSubmit(new BaseEventData(EventSystem.current)); Assert.That(Property<string>(ui, "EnteredCode"), Is.EqualTo("2"));
            yield return null; view.Puzzle.Request(PuzzleCommand.Digit, 2); Assert.That(Property<string>(ui, "EnteredCode"), Is.EqualTo("22"));
        }
        [UnityTest]
        public IEnumerator Sequence_PrerequisitesWrongAndCorrectUseExistingRewardGate()
        {
            var sequence = Named("SequenceLockPanel"); SetField(ui, "currentSequence", sequence); Open("Sequence"); yield return null;
            foreach (int i in new[] { 0, 2, 1 }) Call(ui, "SelectEvent", i);
            Assert.That(Call(ui, "SubmitSequence"), Is.EqualTo(false));
            foreach (string fact in new[] { "room:A102", "clue:A102:A", "clue:A102:B", "clue:A102:C" }) Call(quests, "Signal", fact);
            view.Puzzle.Request(PuzzleCommand.Clear); yield return null;
            foreach (int i in new[] { 0, 1, 2 }) { view.Puzzle.Request(PuzzleCommand.Choice, i); yield return null; }
            yield return Press(Key.Enter); Assert.That(Property<bool>(sequence, "IsSolved"), Is.False);
            yield return Press(Key.Delete); yield return Press(Key.A); yield return Press(Key.C); yield return Press(Key.B); yield return Press(Key.Enter);
            Assert.That(Property<bool>(sequence, "IsSolved"), Is.True);
            yield return new WaitForSecondsRealtime(.5f); Assert.That(Field<GameObject>(sequence, "keyPickup").activeSelf, Is.True);
        }
        [UnityTest]
        public IEnumerator Lab_RequiresPowerSequenceAndExplicitCompletion()
        {
            Call(quests, "Signal", "room:LAB");
            var computer = Components("LabInteractable").Single(c => Property<object>(c, "Kind").ToString() == "Computer");
            var system = Property<object>(computer, "System"); var kind = computer.GetType().Assembly.GetType("HUSEscape.Quests.LabInteractionKind");
            Call(system, "Interact", Enum.Parse(kind, "Computer")); Assert.That(Property<bool>(system, "DataAccessed"), Is.False);
            Call(system, "Interact", Enum.Parse(kind, "DeviceA")); Assert.That(Property<int>(system, "ConnectedCount"), Is.Zero);
            Call(system, "Interact", Enum.Parse(kind, "Breaker")); Call(system, "Interact", Enum.Parse(kind, "Computer"));
            Call(system, "Interact", Enum.Parse(kind, "DeviceB")); Assert.That(Property<int>(system, "ConnectedCount"), Is.Zero);
            foreach (string name in new[] { "DeviceA", "DeviceB", "DeviceC" }) Call(system, "Interact", Enum.Parse(kind, name));
            SetField(ui, "currentLab", computer); Open("Lab"); SetField(ui, "message", Call(computer, "Interact")); yield return null;
            Assert.That(Property<bool>(system, "DataAccessed"), Is.True); Assert.That(Property<bool>(system, "FloorCompleted"), Is.False);
            Assert.That(Field<Button>(view.Puzzle, "submit").gameObject.activeSelf, Is.True);
            yield return Press(Key.Enter); Assert.That(Property<bool>(system, "FloorCompleted"), Is.True);
        }
        [UnityTest]
        public IEnumerator PauseF5AndEsc_ReuseExistingPauseAndReleaseGuard()
        {
            yield return Press(Key.Escape); Assert.That(view.Application.Page, Is.EqualTo("pause")); Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Property<object>(ui, "Mode").ToString(), Is.EqualTo("Pause"));
            yield return Press(Key.Escape); yield return null; Assert.That(Time.timeScale, Is.EqualTo(1));
            yield return Press(Key.F5); Assert.That(view.Application.Page, Is.EqualTo("progress")); Assert.That(view.Application.IsOpen, Is.True);
            Assert.That(view.Puzzle.IsOpen, Is.False); yield return Press(Key.Escape); Assert.That(view.Application.IsOpen, Is.False);
        }
        [UnityTest]
        public IEnumerator Settings_ApplyRealVolumeSensitivityAndPersistSeparately()
        {
            yield return Press(Key.Escape); Call(frontend, "Act", "settings"); yield return null;
            var sliders = view.Application.GetComponentsInChildren<Slider>();
            sliders.Single(s => s.name == "Volume").value = .37f; sliders.Single(s => s.name == "Sensitivity").value = .23f;
            Call(frontend, "Act", "apply"); yield return null;
            Assert.That(AudioListener.volume, Is.EqualTo(.37f).Within(.001f));
            Assert.That(Property<float>(Named("ThirdPersonCameraFollow"), "LookSensitivity"), Is.EqualTo(.23f).Within(.001f));
            Assert.That(GameSettings.Read(new GameSettingsData(), preference).sensitivity, Is.EqualTo(.23f).Within(.001f));
            Assert.That(Directory.Exists(storage), Is.False, "Preferences must not create gameplay saves.");
        }
        [UnityTest]
        public IEnumerator Settings_QualityIsRealAndUnconfirmedDisplayRevertsWithoutWritingPreferences()
        {
            yield return Press(Key.Escape); Call(frontend, "Act", "settings");
            int prior = QualitySettings.GetQualityLevel(); Call(frontend, "Act", "quality"); Call(frontend, "Act", "apply"); yield return null;
            Assert.That(QualitySettings.GetQualityLevel(), Is.EqualTo((prior + 1) % QualitySettings.names.Length));
            string saved = PlayerPrefs.GetString(preference);
            yield return Press(Key.Escape); Call(frontend, "Act", "settings"); Call(frontend, "Act", "fullscreen"); Call(frontend, "Act", "apply"); yield return null;
            Assert.That(view.Application.Page, Is.EqualTo("display"));
            SetField(frontend, "displayDeadline", Time.unscaledTime - 1); yield return null;
            Assert.That(view.Application.Page, Is.EqualTo("settings"));
            Assert.That(PlayerPrefs.GetString(preference), Is.EqualTo(saved), "Unconfirmed display changes must not persist.");
        }
        [UnityTest]
        public IEnumerator EditorQuit_RequiresConfirmationAndKeepsFeedbackVisibleWithoutClosingPlay()
        {
            yield return Press(Key.Escape); Call(frontend, "Act", "ask-quit"); yield return null;
            Assert.That(view.Application.Page, Is.EqualTo("confirm"));
            Call(frontend, "Act", "yes"); yield return null; yield return null;
            Assert.That(Application.isPlaying, Is.True); Assert.That(view.Application.Page, Is.EqualTo("error"));
            Assert.That(Time.timeScale, Is.Zero); Assert.That(Directory.Exists(storage), Is.False);
        }
        [UnityTest]
        public IEnumerator SaveFailure_UsesExistingErrorFeedbackAndPreservesBlockedStorage()
        {
            // Wait for the production capture precondition before testing a failure at the disk boundary.
            var floorSave = Named("Floor01SaveSystem");
            float deadline = Time.realtimeSinceStartup + 4f;
            while (!(bool)Call(floorSave, "Stable") && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That((bool)Call(floorSave, "Stable"), Is.True, "Player must be ready to save before the I/O failure is injected.");
            Directory.CreateDirectory(Path.GetDirectoryName(storage)); File.WriteAllText(storage, "Controlled path-is-file failure, not a real save.");
            Call(frontend, "Act", "progress"); Call(frontend, "Act", "save"); yield return null;
            Assert.That(Property<string>(session, "LastMessage"), Does.Contain("Không thể lưu"));
            Assert.That(Field<Text>(view.Application, "body").text, Does.Contain("Không thể lưu"));
            Assert.That(File.ReadAllText(storage), Is.EqualTo("Controlled path-is-file failure, not a real save."));
            Assert.That(File.Exists(Path.Combine(storage, "floor01-v1.json")), Is.False);
        }
        [UnityTest]
        public IEnumerator Slots_MissingCorruptAndUnsupportedVersionRemainUnchanged()
        {
            var inspect = frontend.GetType().GetMethod("InspectSlot", Flags); var area = session.GetType().Assembly.GetType("HUSEscape.World.JourneyArea");
            object[] args = { Enum.Parse(area, "Floor01"), "" };
            Assert.That(inspect.Invoke(frontend, args), Is.EqualTo(false));
            Directory.CreateDirectory(storage); string path = Path.Combine(storage, "floor01-v1.json");
            foreach (string content in new[] { "broken", "{\"version\":999}" })
            {
                File.WriteAllText(path, content); Assert.That(inspect.Invoke(frontend, args), Is.EqualTo(false));
                Assert.That(File.ReadAllText(path), Is.EqualTo(content));
            }
            yield return null;
        }
        [UnityTest]
        public IEnumerator ApplicationPanel_ReenableHasOneCommandAndNoSameFrameDoubleActivation()
        {
            int count = 0; view.Application.Requested += _ => count++;
            view.Application.Show("test", "TEST", "", new[] { "Nút" }, new[] { "test" });
            var button = Field<Button[]>(view.Application, "buttons")[0]; button.onClick.Invoke(); button.onClick.Invoke(); Assert.That(count, Is.EqualTo(1));
            view.Application.Hide(); yield return null; view.Application.Show("test", "TEST", "", new[] { "Nút" }, new[] { "test" });
            button.onClick.Invoke(); Assert.That(count, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ApplicationPanel_DangerHeadingDoesNotCarryOverToAnotherPage()
        {
            var panel = view.Application;
            var heading = Field<Text>(panel, "heading");
            var theme = Field<UITheme>(panel, "theme");
            panel.Show("outcome", "BẠN ĐÃ BỊ BẮT", "", new[] { "Thử lại" }, new[] { "retry" }, danger: true);
            Assert.That(heading.color, Is.Not.EqualTo(theme.primaryText));
            panel.Show("outcome", "CHIẾN THẮNG", "", new[] { "Chơi lại" }, new[] { "replay" });
            Assert.That(heading.color, Is.EqualTo(theme.primaryText));
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator OpeningMocap_UsesProductionShotsThenHandsOffAndCanSkip()
        {
            var film = Named("MidnightCinematic");
            var track = Named("CinematicSeatedMocap");
            var furniture = Field<GameObject>(track, "furniture");
            Assert.That(furniture.activeSelf, Is.False);
            Call(session, "OpenMidnightFromMenu");
            for (int i = 0; i < 12 && !Property<bool>(film, "Playing"); i++) yield return null;
            Assert.That(Property<bool>(film, "Playing"), Is.True);
            Assert.That(Property<bool>(gate, "IsBlocked"), Is.True);
            Assert.That(furniture.activeSelf, Is.True);

            float[] frames = { 8f, 17f, 52f, 61.7f, 65.1f, 72f, 72.7f, 74.3f, 78f, 90f, 102f };
            int next = 0;
            float deadline = Time.realtimeSinceStartup + 126f;
            while (Property<bool>(film, "Playing") && Time.realtimeSinceStartup < deadline)
            {
                float time = Field<float>(film, "age");
                if (next < frames.Length && time >= frames[next])
                {
                    SaveOpeningFrame(Field<Camera>(film, "view"), frames[next]);
                    next++;
                }
                yield return null;
            }
            Assert.That(next, Is.EqualTo(frames.Length), "Cinematic did not pass through all required shots.");
            Assert.That(Property<bool>(film, "Playing"), Is.False);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(Property<bool>(gate, "IsBlocked"), Is.False);
            Assert.That(furniture.activeSelf, Is.False);

            Call(session, "OpenMidnightFromMenu");
            for (int i = 0; i < 12 && !Property<bool>(film, "Playing"); i++) yield return null;
            Assert.That(Property<bool>(film, "Playing"), Is.True);
            yield return Press(Key.Escape);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(Property<bool>(film, "Playing"), Is.False);
            Assert.That(furniture.activeSelf, Is.False);
            Assert.That(Property<bool>(gate, "IsBlocked"), Is.False);
        }

        [UnityTest]
        public IEnumerator OpeningHandset_ClearsDeskAndReturnsHome()
        {
            var film = Named("MidnightCinematic");
            var track = Named("CinematicSeatedMocap");
            Call(session, "OpenMidnightFromMenu");
            for (int i = 0; i < 12 && !Property<bool>(film, "Playing"); i++) yield return null;
            Assert.That(Property<bool>(film, "Playing"), Is.True);
            var handset = Field<Transform>(track, "deskHandset");
            var home = handset.position;
            foreach (float time in new[] { 73.9f, 74.31f, 74.54f, 74.77f, 75.08f, 78f, 84.38f, 85.35f })
            {
                SetField(film, "age", time);
                yield return null;
                yield return null;
                if (time is > 74.2f and < 75.2f && handset.position.z < home.z + .12f)
                    Assert.That(handset.position.y, Is.GreaterThanOrEqualTo(home.y - .002f), $"Handset sank through the desk at {time:F2}s.");
                if (time == 78f)
                    Assert.That(Vector3.Distance(handset.position, home), Is.GreaterThan(.15f), "Handset never left its desk position.");
                SaveOpeningFrame(Field<Camera>(film, "view"), time);
            }
            Assert.That(Vector3.Distance(handset.position, home), Is.LessThan(.003f));
            yield return Press(Key.Escape);
        }

        [UnityTest]
        public IEnumerator V36_ClassroomBeatWaitsForClueAndRecordsItsIdentity()
        {
            var film = Named("MidnightCinematic");
            var state = Named("T3Expansion");
            var beat = GameObject.Find("V36 • Căn phòng vọng lại");
            Assert.That(beat, Is.Not.Null);
            var component = beat.GetComponents<MonoBehaviour>().Single(script => script.GetType().Name == "MidnightEvent");
            var alteredSet = Field<GameObject>(component, "alteredSet");
            Assert.That(alteredSet.activeSelf, Is.False);
            Call(session, "OpenMidnightFromMenu");
            for (int i = 0; i < 12 && !Property<bool>(film, "Playing"); i++) yield return null;
            Assert.That(Property<bool>(film, "Playing"), Is.True);
            yield return Press(Key.Escape);
            Call(state, "SetIntro", 6);
            SetField(state, "nextMidnightEvent", -1f);

            var capsule = Field<CharacterController>(Named("JourneySceneEntry"), "player");
            capsule.enabled = false;
            capsule.transform.position = beat.transform.position + Vector3.down * .75f;
            capsule.enabled = true;
            yield return null;
            Assert.That(Call(state, "HasMidnightEvent", 3), Is.EqualTo(false));

            Call(quests, "Signal", "clue:A102:C");
            for (int i = 0; i < 8 && !alteredSet.activeSelf; i++) yield return null;
            Assert.That(alteredSet.activeSelf, Is.True);
            var apparition = Field<GameObject>(component, "apparition");
            var floorMark = Field<Vector3>(component, "shadowStart");
            Assert.That(apparition.transform.position.y - floorMark.y, Is.GreaterThan(.45f));
            Assert.That(Call(state, "HasMidnightEvent", 3), Is.EqualTo(true));
            Assert.That(Field<int>(Call(state, "Capture"), "midnightEvents") & (1 << 3), Is.Not.Zero);
            yield return new WaitForSecondsRealtime(3.7f);
            Assert.That(alteredSet.activeSelf, Is.False);
            Assert.That(Call(state, "TryStartMidnightEvent", 3), Is.EqualTo(false));
        }

        [UnityTest]
        public IEnumerator V36_OpeningKeepsTheKeyboardAndShowsTheNewTimeline()
        {
            var film = Named("MidnightCinematic");
            var track = Named("CinematicSeatedMocap");
            Call(session, "OpenMidnightFromMenu");
            for (int i = 0; i < 12 && !Property<bool>(film, "Playing"); i++) yield return null;
            Assert.That(Property<bool>(film, "Playing"), Is.True);
            var display = Field<MonoBehaviour>(track, "terminal");
            Assert.That(display.GetComponentsInChildren<MonoBehaviour>(true).Count(item => item.GetType() == display.GetType()), Is.EqualTo(1));
            var surface = Field<Renderer[]>(track, "keyboardGeometry").Single();
            Assert.That(surface.bounds.size.x, Is.InRange(.42f, .45f));
            Assert.That(surface.bounds.size.y, Is.InRange(.015f, .055f));
            Assert.That(surface.bounds.size.z, Is.GreaterThan(.12f));
            var clock = Field<TextMesh>(track, "deskClock");
            var phoneClock = Field<TextMesh>(track, "phoneDisplay");
            foreach (var sample in new[] { (17f, "17:30"), (56.5f, "18:30"), (77f, "00:00") })
            {
                var (time, expected) = sample;
                SetField(film, "age", time);
                yield return null;
                yield return null;
                Assert.That(clock.text, Is.EqualTo(expected));
                if (time > 70f) Assert.That(phoneClock.text, Is.EqualTo(expected));
                SaveOpeningFrame(Field<Camera>(film, "view"), time);
            }
            yield return Press(Key.Escape);
        }

        private static void SaveOpeningFrame(Camera camera, float seconds)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-hus-opening-evidence");
            if (index < 0 || index + 1 >= args.Length) return;
            Assert.That(camera, Is.Not.Null);
            string folder = args[index + 1];
            Directory.CreateDirectory(folder);
            var active = RenderTexture.active;
            var prior = camera.targetTexture;
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var frame = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"shot-{Mathf.RoundToInt(seconds * 10):D4}.jpg"), frame.EncodeToJPG(89));
            }
            finally
            {
                camera.targetTexture = prior;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
        }
        void Open(string mode) { var type = ui.GetType().Assembly.GetType("HUSEscape.Quests.QuestModal"); Call(ui, "Open", Enum.Parse(type, mode)); }
        IEnumerator Press(Key key) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; }
        T Find<T>() where T : Component => floor.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        MonoBehaviour[] Components(string name) => floor.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(c => c != null && c.GetType().Name == name).ToArray();
        MonoBehaviour Named(string name) => Components(name).First();
        static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, Flags).GetValue(obj);
        static void SetField(object obj, string name, object value) => obj.GetType().GetField(name, Flags).SetValue(obj, value);
        static T Property<T>(object obj, string name) => (T)obj.GetType().GetProperty(name, Flags).GetValue(obj);
        static void SetProperty(object obj, string name, object value) => obj.GetType().GetProperty(name, Flags).SetValue(obj, value);
        static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, Flags).Invoke(obj, args);
    }
}
