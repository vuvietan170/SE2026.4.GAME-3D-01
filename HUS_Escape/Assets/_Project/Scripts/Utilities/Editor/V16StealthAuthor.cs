using System;
using System.IO;
using System.Linq;
using HUSEscape.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Applies the original HUS crouch pair to the V15 Invector graph copy.</summary>
public static class V16StealthAuthor
{
    private const string Resources = "Assets/LocalLicensedMotions/Resources/";

    public static void BuildWindowsPlaytest()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args,"-hus-v16-output");
        if (index < 0 || index+1 >= args.Length) throw new ArgumentException("Pass -hus-v16-output <exe>.");
        string target = Path.GetFullPath(args[index+1]);
        if (File.Exists(target) && !args.Contains("-hus-v16-refresh")) throw new IOException("V16 build already exists.");
        if (Type.GetType("V12InvectorGroundDrive, Assembly-CSharp") == null)
            throw new InvalidOperationException("The existing Invector drive is unavailable.");
        Prepare();
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = target,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development,
            extraScriptingDefines = new[] {"HUS_V7_VISUAL_REPLAY"}
        });
        var summary = report.summary;
        Debug.Log($"[V16 Windows] {summary.result}. Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Bytes={summary.totalSize}");
        if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException("V16 Windows build failed.");
    }

    private static void Prepare()
    {
        string path = Resources+InvectorGroundDrive.StealthPolishResource+".controller";
        string source = Resources+InvectorGroundDrive.MovementPolishResource+".controller";
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            if (!AssetDatabase.CopyAsset(source,path)) throw new IOException("Could not copy the V15 Invector graph.");
        }
        var graph = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        var state = graph.layers[0].stateMachine.states.Single(child =>
            child.state.name == PlayerMotionPresentation.PolishedCrouchState).state;
        var tree = AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>().FirstOrDefault(clip => clip.name=="V16 stealth crouch");
        if (!tree)
        {
            tree = new BlendTree { name="V16 stealth crouch" };
            AssetDatabase.AddObjectToAsset(tree,graph);
        }
        var root = graph.layers[0].stateMachine;
        var ground = root.stateMachines.Single(x => x.stateMachine.name == "Locomotion")
            .stateMachine.stateMachines.Single(x => x.stateMachine.name == "Free Locomotion")
            .stateMachine.defaultState.motion;
        var standing = Clips(ground).FirstOrDefault(clip => clip.humanMotion &&
            clip.name.IndexOf("idle",StringComparison.OrdinalIgnoreCase)>=0);
        if (!standing) throw new InvalidDataException("The Invector ground graph has no standing reference pose.");
        var idle = Lighten(LoadMotion("Crouch Idle"),standing,"Stealth Idle",false);
        var walk = Lighten(LoadMotion("Crouched Walking"),standing,"Stealth Walk",true);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "MotionPace";
        tree.useAutomaticThresholds = false;
        tree.children = Array.Empty<ChildMotion>();
        tree.AddChild(idle,0);
        tree.AddChild(walk,1.03f);
        var children = tree.children;
        children[1].timeScale = .9f;
        tree.children = children;
        state.motion = tree;
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(tree);
        AssetDatabase.SaveAssets();
        Debug.Log($"[V16 crouch] {idle.name} + {walk.name}, derived from the original crouch FBXs.");
    }

    private static System.Collections.Generic.IEnumerable<AnimationClip> Clips(Motion motion)
    {
        if (motion is AnimationClip clip) yield return clip;
        if (motion is BlendTree tree)
            foreach (var child in tree.children)
                foreach (var nested in Clips(child.motion)) yield return nested;
    }

    private static AnimationClip Lighten(AnimationClip original,AnimationClip standing,string name,bool moving)
    {
        const string motions = "Assets/LocalLicensedMotions/V16Stealth/";
        if (!AssetDatabase.IsValidFolder(motions.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/LocalLicensedMotions","V16Stealth");
        string path = motions + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool newClip = !clip;
        if (newClip) clip = new AnimationClip { name = name, frameRate = original.frameRate };
        var reference = AnimationUtility.GetCurveBindings(standing)
            .Where(binding=>binding.type==typeof(Animator) && string.IsNullOrEmpty(binding.path))
            .ToDictionary(binding=>binding.propertyName,binding=>AnimationUtility.GetEditorCurve(standing,binding));
        foreach (var binding in AnimationUtility.GetCurveBindings(original))
        {
            var curve = AnimationUtility.GetEditorCurve(original,binding);
            string muscle = binding.propertyName;
            float scale = 1f, offset = 0f;
            if (muscle.EndsWith("Upper Leg Front-Back")) scale = moving ? .62f : .63f;
            else if (muscle.EndsWith("Lower Leg Stretch")) scale = .66f;
            else if (muscle.EndsWith("Upper Leg In-Out") || muscle.EndsWith("Upper Leg Twist In-Out")) scale = .62f;
            else if (muscle is "Spine Front-Back" or "Chest Front-Back" or "UpperChest Front-Back") scale = .57f;
            else if ((muscle.Contains(" Arm ") || muscle.Contains(" Forearm ") || muscle.Contains(" Shoulder ") ||
                      muscle.Contains(" Hand ")) && reference.TryGetValue(muscle,out var rest))
            {
                scale = moving ? .51f : .07f;
                offset = rest.Evaluate(standing.length*.25f)*(1-scale);
            }
            else if (muscle == "RootT.y") offset = moving ? .095f : .085f;
            if (scale != 1f || offset != 0f)
            {
                var keys = curve.keys;
                for (int i=0;i<keys.Length;i++)
                {
                    var key = keys[i];
                    key.value = key.value*scale+offset;
                    key.inTangent *= scale;
                    key.outTangent *= scale;
                    keys[i] = key;
                }
                curve.keys = keys;
            }
            AnimationUtility.SetEditorCurve(clip,binding,curve);
        }
        AnimationUtility.SetAnimationClipSettings(clip,AnimationUtility.GetAnimationClipSettings(original));
        if (newClip) AssetDatabase.CreateAsset(clip,path); else EditorUtility.SetDirty(clip);
        if (!clip.humanMotion) throw new InvalidDataException("Could not bake HumanPose curves for "+original.name);
        return clip;
    }

    private static AnimationClip LoadMotion(string name)
    {
        string path = "Assets/Player/Animations/"+name+".fbx";
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(take => take.humanMotion && !take.name.StartsWith("__preview__",StringComparison.Ordinal));
        if (!clip) throw new InvalidDataException("Missing original crouch clip: "+path);
        return clip;
    }
}
