#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HUSEscape.Core;
using HUSEscape.UI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Separate native Editor smoke. No NUnit runner and no save operations.</summary>
[InitializeOnLoad]
public static class Phase18BMenuSmoke
{
    private const string Flag = "HUS.Phase18B.Smoke";
    private static double began;
    private static int stage;
    private static GameBootstrap core;
    private static string Output => SessionState.GetString(Flag + ".output", "");
    static Phase18BMenuSmoke()
    {
        if (SessionState.GetBool(Flag, false)) Observe();
    }
    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        SessionState.SetString(Flag + ".output", args[Array.IndexOf(args, "-phase18Output") + 1]);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity", OpenSceneMode.Single);
        SessionState.SetBool(Flag, true); Observe(); EditorApplication.EnterPlaymode();
    }
    private static void Observe()
    {
        began = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }
    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - began > 90) throw new TimeoutException("Native menu startup timeout.");
            if (!EditorApplication.isPlaying) return;
            if (stage == 0 && SceneManager.GetActiveScene().path == "Assets/_Project/Scenes/MainMenu/MainMenu.unity")
            {
                var views = UnityEngine.Object.FindObjectsByType<MainMenuView>();
                if (views.Length != 1 || !views[0].CanStart) return;
                if (UnityEngine.Object.FindObjectsByType<EventSystem>().Length != 1) throw new Exception("Duplicate/missing EventSystem.");
                core = UnityEngine.Object.FindObjectsByType<GameBootstrap>().Single();
                var view = views[0];
                view.OpenQuitConfirmation();
                if (!view.IsQuitConfirmationOpen || view.CanStart) throw new Exception("Quit confirmation did not isolate Start.");
                view.CancelQuit();
                if (!view.CanStart) throw new Exception("Cancel failed to restore Start.");
                var button = (Button)new SerializedObject(view).FindProperty("startButton").objectReferenceValue;
                stage = 1; button.onClick.Invoke(); button.onClick.Invoke(); return;
            }
            if (stage == 1 && SceneManager.GetActiveScene().path == "Assets/_Project/Scenes/Floor01_Prototype.unity")
            {
                if (core == null || core.Loader.IsLoading) return;
                var entries = UnityEngine.Object.FindObjectsByType<JourneySceneEntry>();
                if (entries.Length != 1 || entries[0].Session == null) return;
                if (UnityEngine.Object.FindObjectsByType<GameBootstrap>().Length != 1 ||
                    UnityEngine.Object.FindObjectsByType<JourneySession>().Length != 1 ||
                    core.Manager.CurrentState != GameState.Playing || entries[0].quests.Definitions.Count != 17 ||
                    entries[0].quests.CurrentIndex != 0 || entries[0].inventory.ItemIds.Count != 0)
                    throw new Exception("Native Core/Session/start state invalid.");
                File.WriteAllText(Path.Combine(Output, "native-smoke.txt"),
                    "PASS Unity " + Application.unityVersion + ": Bootstrap -> single MainMenuView/EventSystem -> quit confirmation/cancel -> repeated Start -> native Single Floor01; same Core, one Session, Playing, 17 objectives, empty initial Inventory. Automated button dispatch; no manual Save/Continue or gameplay walkthrough.");
                Finish(0);
            }
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(Output, "native-failure.txt"), e.ToString()); Finish(1); }
    }
    private static void Log(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            File.AppendAllText(Path.Combine(Output, "native-runtime-errors.txt"), message + "\n" + trace + "\n");
    }
    private static void Finish(int code)
    {
        SessionState.SetBool(Flag, false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        if (File.Exists(Path.Combine(Output, "native-runtime-errors.txt"))) code = 1;
        EditorApplication.Exit(code);
    }
}
#endif
