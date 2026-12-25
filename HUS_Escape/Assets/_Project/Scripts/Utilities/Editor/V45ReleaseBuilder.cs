using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

internal static class V45ReleaseBuilder
{
    private const string Icon = "Assets/_Project/Art/HusEscapeReleaseIcon.png";

    internal static void Build(string target)
    {
        string name = PlayerSettings.productName;
        string version = PlayerSettings.bundleVersion;
        var standalone = BuildTargetGroup.Standalone;
        var previousIcons = PlayerSettings.GetIconsForTargetGroup(standalone);
        using var releaseAudio = V45ReleaseAudio.Prepare(Path.Combine(Path.GetDirectoryName(target), "..", "Before", "ReleaseAudio"));
        try
        {
            var icon = AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(Icon);
            if (!icon) throw new InvalidOperationException("Missing release icon.");
            PlayerSettings.productName = "HUS Escape";
            var arguments = Environment.GetCommandLineArgs();
            bool closeCapture = arguments.Contains("-hus-v45-4d");
            bool characterPolish = closeCapture || arguments.Contains("-hus-v45-4c");
            bool campusFix = characterPolish || arguments.Contains("-hus-v45-4b");
            bool classroomFix = campusFix || arguments.Contains("-hus-v45-4a");
            bool newCharacter = classroomFix || arguments.Contains("-hus-v45-4");
            bool polish = newCharacter || arguments.Contains("-hus-v45-3");
            bool survival = polish || arguments.Contains("-hus-v45-2");
            bool revisedSecurity = survival || arguments.Contains("-hus-v45-1b");
            bool security = revisedSecurity || arguments.Contains("-hus-v45-1");
            PlayerSettings.bundleVersion = closeCapture ? "45.4.4" : characterPolish ? "45.4.3" : campusFix ? "45.4.2" : classroomFix ? "45.4.1" : newCharacter ? "45.4.0" : polish ? "45.3.0" : survival ? "45.2.0" : revisedSecurity ? "45.1.1" : security ? "45.1.0" : "45.0.0";
            if (revisedSecurity) V451BNavigationAuthor.Prepare(polish, classroomFix, !campusFix);
            var sizes = PlayerSettings.GetIconSizesForTargetGroup(standalone);
            PlayerSettings.SetIconsForTargetGroup(standalone, sizes.Select(_ => icon).ToArray());
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.DetailedBuildReport,
                extraScriptingDefines = closeCapture ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2", "HUS_V45_3", "HUS_V45_4", "HUS_V45_4A", "HUS_V45_4B", "HUS_V45_4C", "HUS_V45_4D" } :
                    characterPolish ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2", "HUS_V45_3", "HUS_V45_4", "HUS_V45_4A", "HUS_V45_4B", "HUS_V45_4C" } :
                    campusFix ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2", "HUS_V45_3", "HUS_V45_4", "HUS_V45_4A", "HUS_V45_4B" } :
                    classroomFix ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2", "HUS_V45_3", "HUS_V45_4", "HUS_V45_4A" } :
                    newCharacter ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2", "HUS_V45_3", "HUS_V45_4" } :
                    polish ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2", "HUS_V45_3" } :
                    survival ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B", "HUS_V45_2" } :
                    revisedSecurity ? new[] { "HUS_V45_FINAL", "HUS_V45_1", "HUS_V45_1B" } :
                    security ? new[] { "HUS_V45_FINAL", "HUS_V45_1" } : new[] { "HUS_V45_FINAL" },
                locationPathName = target
            });
            var summary = report.summary;
            UnityEngine.Debug.Log($"[V45 release] {summary.result}; {summary.platform}; options={summary.options}; " +
                $"errors={summary.totalErrors}; warnings={summary.totalWarnings}; bytes={summary.totalSize}");
            if (summary.result != BuildResult.Succeeded) throw new IOException("Windows release build failed.");
            File.WriteAllLines(Path.Combine(Path.GetDirectoryName(target), "..", "PackedAssets.txt"),
                report.packedAssets.SelectMany(asset => asset.contents).Select(item => item.sourceAssetPath)
                .Where(path => !string.IsNullOrEmpty(path)).Distinct().OrderBy(path => path));
        }
        finally
        {
            PlayerSettings.SetIconsForTargetGroup(standalone, previousIcons);
            PlayerSettings.productName = name;
            PlayerSettings.bundleVersion = version;
        }
    }
}
