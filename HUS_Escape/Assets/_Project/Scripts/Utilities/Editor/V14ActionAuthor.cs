using System;
using System.IO;
using System.Linq;
using HUSEscape.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the V14 presentation graph on a separate copy of the approved local Invector graph.</summary>
public static class V14ActionAuthor
{
    private const string Local = "Assets/LocalLicensedMotions/";
    private const string Motions = Local + "V14Actions/";
    private const string Quaternius = Local + "V13Actions/Quaternius/";
    private const string Resources = Local + "Resources/";

    [MenuItem("HUS Escape/Animation/Prepare V14 interaction playtest")]
    public static void Prepare()
    {
        var source = Resources + InvectorGroundDrive.AuthoredActionResource + ".controller";
        var path = Resources + InvectorGroundDrive.InteractionResource + ".controller";
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(source))
            throw new InvalidDataException("The approved V13 Invector graph is missing.");
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            if (!AssetDatabase.CopyAsset(source,path)) throw new IOException("Could not copy the V13 graph.");
        }

        var graph = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (graph.GetLayerIndexByName(PlayerHeldItem.InteractionLayer) < 0)
            graph.AddLayer(PlayerHeldItem.InteractionLayer);
        var layers = graph.layers;
        var arm = layers.Single(item => item.name == PlayerHeldItem.InteractionLayer);
        arm.avatarMask = RightArmMask();
        arm.iKPass = true;
        arm.defaultWeight = 0;
        graph.layers = layers;

        var upper = arm.stateMachine;
        upper.defaultState = State(upper,PlayerHeldItem.AuthoredIdleState);
        Pose(upper,PlayerHeldItem.LampPose,Bake(Imported("Assets/ThirdParty/QuaterniusUALV6/UAL1_Standard.fbx","Idle_Torch_Loop"),"Right hand lamp",0,1,true),1,true);
        Pose(upper,PlayerHeldItem.TablePickupPose,Clip(Quaternius+"Control hand movement.anim"),1.1f,true);
        Pose(upper,PlayerHeldItem.ThrowState,Clip(Local+"V13Actions/Throw 113-24.anim"),1.3f);

        var ground = layers[0].stateMachine;
        var door = Imported(Motions+"MotionSmith_open_door_take2.fbx");
        AnimatorState open = State(ground,"Open");
        open.motion = Bake(door,"Door right reach",.025f,.445f,false);
        open.mirror = true;
        EditorUtility.SetDirty(open);

        var low = Tree(graph,"V14 crouch",BlendTreeType.Simple1D,"MotionPace");
        low.AddChild(Clip(Motions+"Crouch Hold.anim"),0);
        low.AddChild(Imported("Assets/ThirdParty/KinemIQV6/Walk_crouched_forwards.fbx"),1.3f);
        var crouch = State(ground,"Low Locomotion");
        crouch.motion = low;
        EditorUtility.SetDirty(crouch);

        // The three V13 crawl clips already use the same contact-corrected takes as MotionLab.
        var travel = Tree(graph,"V14 airborne",BlendTreeType.FreeformCartesian2D,
            PlayerMotionPresentation.RideDriveParameter,PlayerMotionPresentation.RideTurnParameter);
        AnimationClip Surf(string name) => Clip(Motions+"Surf "+name+".anim");
        travel.AddChild(Surf("Hover Idle"),Vector2.zero);
        travel.AddChild(Surf("Fly Forward"),new Vector2(1,0));
        travel.AddChild(Surf("Boost"),new Vector2(2,0));
        travel.AddChild(Surf("Turn Left"),new Vector2(.65f,-1));
        travel.AddChild(Surf("Turn Right"),new Vector2(.65f,1));
        var landing = Tree(graph,"V14 flight and landing",BlendTreeType.Simple1D,PlayerMotionPresentation.RideLandingParameter);
        landing.AddChild(travel,0);
        landing.AddChild(Surf("Landing"),1);
        Pose(ground,PlayerMotionPresentation.InteractionRideState,landing);
        EditorUtility.SetDirty(graph);
        AssetDatabase.SaveAssets();
        Debug.Log("[V14] Prepared isolated interaction, door, crouch and six ride poses without editing the Invector or V13 graph.");
    }

    private static int GetLayerIndexByName(this AnimatorController graph,string name) =>
        Array.FindIndex(graph.layers,layer => layer.name == name);

    private static AvatarMask RightArmMask()
    {
        string path = Motions+"Right arm.mask";
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if (mask) return mask;
        mask = new AvatarMask();
        for (int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
        foreach (var part in new[]{AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.RightFingers,AvatarMaskBodyPart.RightHandIK})
            mask.SetHumanoidBodyPartActive(part,true);
        AssetDatabase.CreateAsset(mask,path);
        return mask;
    }

    private static AnimationClip Clip(string path) =>
        Require(AssetDatabase.LoadAssetAtPath<AnimationClip>(path),path);

    private static AnimationClip Imported(string path,string take = null) =>
        Require(AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(clip => clip.humanMotion && !clip.name.StartsWith("__preview__",StringComparison.Ordinal)
                && (take == null || clip.name.Split('|').Last() == take)),path);

    private static AnimationClip Require(AnimationClip clip,string path)
    {
        if (!clip || !clip.humanMotion) throw new InvalidDataException("Missing Humanoid motion "+path);
        return clip;
    }

    private static AnimatorState State(AnimatorStateMachine machine,string name) =>
        machine.states.Select(item=>item.state).FirstOrDefault(item=>item.name==name)??machine.AddState(name);

    private static void Pose(AnimatorStateMachine machine,string name,Motion motion,float speed=1,bool mirror=false)
    {
        var state = State(machine,name);
        state.motion = motion;
        state.speed = speed;
        state.mirror = mirror;
        state.writeDefaultValues = true;
        state.iKOnFeet = false;
        EditorUtility.SetDirty(state);
    }

    private static BlendTree Tree(AnimatorController graph,string name,BlendTreeType kind,string x,string y=null)
    {
        var tree = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(graph)).OfType<BlendTree>()
            .FirstOrDefault(existing=>existing.name==name);
        if (!tree)
        {
            tree = new BlendTree { name=name };
            AssetDatabase.AddObjectToAsset(tree,graph);
        }
        foreach(string parameter in new[]{x,y})
            if (parameter != null && !graph.parameters.Any(p=>p.name==parameter))
                graph.AddParameter(parameter,AnimatorControllerParameterType.Float);
        tree.blendType=kind;
        tree.blendParameter=x;
        if(y!=null) tree.blendParameterY=y;
        tree.useAutomaticThresholds=false;
        tree.children=Array.Empty<ChildMotion>();
        EditorUtility.SetDirty(tree);
        return tree;
    }

    private static AnimationClip Bake(AnimationClip source,string name,float start,float end,bool loop)
    {
        string path=Motions+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool create=!clip;
        if(create) clip=new AnimationClip { name=name,frameRate=30 };
        float length=source.length*(end-start);
        int samples=Mathf.CeilToInt(length*clip.frameRate);
        foreach(var binding in AnimationUtility.GetCurveBindings(source))
        {
            var curve=AnimationUtility.GetEditorCurve(source,binding);
            var keys=new Keyframe[samples+1];
            bool planar=binding.propertyName is "RootT.x" or "RootT.z";
            for(int i=0;i<=samples;i++)
            {
                float t=i/(float)samples;
                keys[i]=new Keyframe(length*t,planar?0:curve.Evaluate(source.length*Mathf.Lerp(start,end,t)));
            }
            AnimationUtility.SetEditorCurve(clip,binding,new AnimationCurve(keys));
        }
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=loop;
        settings.loopBlendPositionXZ=settings.loopBlendPositionY=settings.loopBlendOrientation=true;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        if(create) AssetDatabase.CreateAsset(clip,path); else EditorUtility.SetDirty(clip);
        return Require(clip,path);
    }

    public static void BuildWindowsPlaytest()
    {
        Prepare();
        if (Type.GetType("V12InvectorGroundDrive, Assembly-CSharp")==null)
            throw new InvalidOperationException("The existing Invector drive was not compiled.");
        string[] args=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(args,"-hus-v14-output");
        if(index<0||index+1>=args.Length) throw new ArgumentException("Pass -hus-v14-output <path>.");
        string output=Path.GetFullPath(args[index+1]);
        if(File.Exists(output) && !args.Contains("-hus-v14-refresh")) throw new IOException("Build already exists: "+output);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray(),
            target=BuildTarget.StandaloneWindows64,locationPathName=output,options=BuildOptions.Development,
            extraScriptingDefines=new[]{"HUS_V7_VISUAL_REPLAY"}
        });
        var summary=report.summary;
        Debug.Log($"[V14 Windows] {summary.result}. Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Bytes={summary.totalSize}");
        if(summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("V14 Windows build failed.");
    }
}
