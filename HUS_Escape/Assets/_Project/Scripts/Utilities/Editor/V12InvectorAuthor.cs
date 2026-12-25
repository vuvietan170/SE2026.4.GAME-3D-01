using System;
using System.IO;
using System.Linq;
using HUSEscape.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Combines a locally installed Invector graph with HUS-specific poses.</summary>
public static class V12InvectorAuthor
{
    private const string Local = "Assets/LocalLicensedMotions";
    private const string Vendor = Local + "/HUSV12Vendor/Animator/Invector@BasicLocomotion.controller";
    private const string Generated = Local + "/Resources/" + InvectorGroundDrive.ControllerResource + ".controller";
    private const string HUS = "Assets/Player/HUS_Player_Animator.controller";

    [MenuItem("HUS Escape/Animation/Prepare local Invector")]
    public static void Prepare()
    {
        var original = AssetDatabase.LoadAssetAtPath<AnimatorController>(Vendor);
        var overlays = AssetDatabase.LoadAssetAtPath<AnimatorController>(HUS);
        if (!original || !overlays)
            throw new InvalidOperationException("Install the local Invector files before preparing V12.");
        var derived = AssetDatabase.LoadAssetAtPath<AnimatorController>(Generated);
        if (derived)
        {
            if (!Environment.GetCommandLineArgs().Contains("-hus-v12-rebuild-controller"))
            {
                RequireComplete(derived);
                return;
            }
            if (!AssetDatabase.DeleteAsset(Generated))
                throw new IOException("Could not replace the generated local graph.");
        }

        var folder = Path.GetDirectoryName(Generated);
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        if (!AssetDatabase.CopyAsset(Vendor, Generated))
            throw new IOException("Could not copy the local Invector Animator.");
        derived = AssetDatabase.LoadAssetAtPath<AnimatorController>(Generated);
        var layers = derived.layers;
        var root = layers[0].stateMachine;
        var ground = root.stateMachines.Single(x => x.stateMachine.name == "Locomotion")
            .stateMachine.stateMachines.Single(x => x.stateMachine.name == "Free Locomotion")
            .stateMachine.defaultState;
        var husRoot = overlays.layers[0].stateMachine;
        foreach (var parameter in overlays.parameters)
            derived.AddParameter(parameter);

        foreach (var name in new[] { "Open", "GrabTorch", "Low Locomotion", "Shelter", "Caught",
                     "Ride Mount", "Ride", "Ride Drive", "Ride Brake", "Ride Dismount" })
        {
            var existing = husRoot.states.Single(x => x.state.name == name).state;
            var state = root.AddState(name);
            CopyPose(state, existing);
            var trigger = husRoot.anyStateTransitions.SingleOrDefault(x => x.destinationState == existing);
            if (trigger == null) continue;
            var enter = root.AddAnyStateTransition(state);
            CopyTransition(enter, trigger);
            var exit = state.AddTransition(ground);
            CopyTransition(exit, existing.transitions.Single());
        }
        layers[0].iKPass = true;
        derived.layers = layers;
        var carry = overlays.layers.Single(x => x.name == "Carry Upper Body");
        derived.AddLayer(carry.name);
        var extendedLayers = derived.layers;
        var carryLayer = extendedLayers[extendedLayers.Length - 1];
        carryLayer.avatarMask = carry.avatarMask;
        carryLayer.defaultWeight = 0f;
        carryLayer.blendingMode = carry.blendingMode;
        derived.layers = extendedLayers;
        var carryMachine = carryLayer.stateMachine;
        var carryState = carryMachine.AddState(carry.stateMachine.defaultState.name);
        CopyPose(carryState, carry.stateMachine.defaultState);
        carryMachine.defaultState = carryState;
        EditorUtility.SetDirty(derived);
        RequireComplete(derived);
        AssetDatabase.SaveAssets();
        Debug.Log("[V12] Invector graph and HUS interaction states prepared.");
    }

    private static void CopyPose(AnimatorState target, AnimatorState source)
    {
        if (!source.motion) throw new InvalidOperationException($"Animator state lacks motion: {source.name}");
        target.motion = source.motion;
        target.speed = source.speed;
        target.mirror = source.mirror;
        target.iKOnFeet = source.iKOnFeet;
        target.writeDefaultValues = source.writeDefaultValues;
    }

    private static void CopyTransition(AnimatorStateTransition target, AnimatorStateTransition source)
    {
        target.conditions = source.conditions;
        target.hasExitTime = source.hasExitTime;
        target.exitTime = source.exitTime;
        target.hasFixedDuration = source.hasFixedDuration;
        target.duration = source.duration;
        target.offset = source.offset;
        target.interruptionSource = source.interruptionSource;
        target.orderedInterruption = source.orderedInterruption;
        target.canTransitionToSelf = source.canTransitionToSelf;
    }

    private static void RequireComplete(AnimatorController controller)
    {
        if (!controller.layers.Any(x => x.name == "Carry Upper Body" && x.stateMachine && x.stateMachine.defaultState) ||
            !controller.layers[0].stateMachine.states.Any(x => x.state.name == "Ride Dismount") ||
            !controller.animationClips.Any(x => x.name == "JumpMove"))
            throw new InvalidOperationException("The local V12 graph is incomplete.");
    }

    public static void BuildWindowsPlaytest()
    {
        Prepare();
        if (Type.GetType("V12InvectorGroundDrive, Assembly-CSharp") == null)
            throw new InvalidOperationException("The local Invector drive has not compiled.");
        var args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-hus-v12-output");
        if (flag < 0 || flag + 1 >= args.Length)
            throw new ArgumentException("Pass an executable path with -hus-v12-output.");
        string target = Path.GetFullPath(args[flag + 1]);
        if (File.Exists(target) && !args.Contains("-hus-v12-replace-playtest"))
            throw new IOException($"Build already exists: {target}");
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = target,
            options = BuildOptions.Development,
            extraScriptingDefines = new[] { "HUS_V7_VISUAL_REPLAY" }
        });
        var summary = report.summary;
        Debug.Log($"[V12 Windows] {summary.result}. Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Bytes={summary.totalSize}");
        if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException("V12 Windows build failed.");
    }
}
