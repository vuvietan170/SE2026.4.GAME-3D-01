using System;
using System.IO;
using System.Linq;
using HUSEscape.Player;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class V17StealthPlaytest
{
    public static void BuildWindows()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-hus-v17-output");
        if (index < 0 || index + 1 >= args.Length)
            throw new ArgumentException("Pass -hus-v17-output with the path to the V17 executable.");

        string target = Path.GetFullPath(args[index + 1]);
        if (File.Exists(target) && !args.Contains("-hus-v17-refresh"))
            throw new IOException("A V17 executable already exists.");
        var drive = Type.GetType("V12InvectorGroundDrive, Assembly-CSharp");
        if (drive == null || !typeof(IInvectorGroundHandoff).IsAssignableFrom(drive) ||
            !Resources.Load<RuntimeAnimatorController>(InvectorGroundDrive.StealthPolishResource))
            throw new InvalidOperationException("The local Invector handoff and V16 locomotion graph are required.");

        Directory.CreateDirectory(Path.GetDirectoryName(target));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = target,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development,
            extraScriptingDefines = new[] { "HUS_V7_VISUAL_REPLAY" }
        });
        var summary = report.summary;
        Debug.Log($"[V17 Windows] {summary.result}. Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Bytes={summary.totalSize}");
        if (summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("V17 Windows build failed.");
    }
}
