using System;
using System.IO;
using System.Linq;
using HUSEscape.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Applies V15 motion refinements to a local copy of the V14 controller.</summary>
public static class V15MovementAuthor
{
    private const string Local="Assets/LocalLicensedMotions/";
    private const string Motions=Local+"V15Movement/";
    private const string Credit=
        "Crouched Idle and Crouched Walk use The 100STYLE Dataset - Ian Mason (Mason, Starke, Komura 2022).\n"+
        "Source: https://www.ianxmason.com/100style/\nLicense: CC BY 4.0 https://creativecommons.org/licenses/by/4.0/\n"+
        "The GLB supplier shortened, resampled and retargeted the original takes. HUS Escape retargets the motion to Humanoid, softens the crouch, loops it and removes planar root movement.\n";

    // Audits the saved geometry using the same capsule dimensions as the runtime crawl.
    internal static void AuditVents()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        Physics.SyncTransforms();
        foreach(var mouth in new[] { new Vector3(-11.83f,.08f,63.64f),new Vector3(-45.55f,5.48f,71.88f),
            new Vector3(-25f,10.88f,90.87f) })
        {
            Vector3 heel=mouth+Vector3.up*.36f;
            Vector3 head=mouth+Vector3.up*.44f;
            foreach(var hit in Physics.CapsuleCastAll(heel,head,.36f,Vector3.right,6.2f,~0,QueryTriggerInteraction.Ignore)
                .OrderBy(hit=>hit.distance))
            {
                var item=hit.collider;
                var id=GlobalObjectId.GetGlobalObjectIdSlow(item.transform);
                Debug.Log($"[V15 vent mesh] start={mouth} hit={hit.distance:F3} object={item.gameObject.name} id={id.targetObjectId} prefab={id.targetPrefabId} bounds={item.bounds}");
            }
        }
    }

    public static void BuildWindowsPlaytest()
    {
        string Arg(string flag)
        {
            string[] args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,flag);
            if(i<0||i+1>=args.Length)throw new ArgumentException("Missing "+flag);
            return Path.GetFullPath(args[i+1]);
        }
        string source=Arg("-hus-v15-clips");
        string target=Arg("-hus-v15-output");
        if(File.Exists(target)&&!Environment.GetCommandLineArgs().Contains("-hus-v15-refresh"))
            throw new IOException("The V15 executable already exists.");
        Prepare(source);
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(target),"CROUCH_MOTION_CREDITS.txt"),Credit);
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray(),
            locationPathName=target,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development,
            extraScriptingDefines=new[]{"HUS_V7_VISUAL_REPLAY"}
        }).summary;
        Debug.Log($"[V15 Windows] {result.result}. Errors={result.totalErrors}, Warnings={result.totalWarnings}, Bytes={result.totalSize}");
        if(result.result!=BuildResult.Succeeded)throw new InvalidOperationException("V15 Windows build failed.");
    }

    private static void Prepare(string source)
    {
        string graphPath=Local+"Resources/"+InvectorGroundDrive.MovementPolishResource+".controller";
        Directory.CreateDirectory(Path.GetDirectoryName(graphPath));
        Directory.CreateDirectory(Motions);
        File.WriteAllText(Motions+"Credits.txt",Credit);
        AssetDatabase.Refresh();
        if(!AssetDatabase.LoadAssetAtPath<AnimatorController>(graphPath) &&
            !AssetDatabase.CopyAsset(Local+"Resources/"+InvectorGroundDrive.InteractionResource+".controller",graphPath))
            throw new IOException("Could not copy the V14 Invector graph.");
        var graph=AssetDatabase.LoadAssetAtPath<AnimatorController>(graphPath);
        var ground=graph.layers[0].stateMachine;
        var idle=V15CrouchImport.Import(Path.Combine(source,"Idle_-_crouched.glb"),Motions+"100STYLE Crouch Idle.anim");
        var walk=V15CrouchImport.Import(Path.Combine(source,"Walk_-_crouched.glb"),Motions+"100STYLE Crouch Walk.anim");
        var low=AssetDatabase.LoadAllAssetsAtPath(graphPath).OfType<BlendTree>().FirstOrDefault(t=>t.name=="V15 crouch");
        if(!low)
        {
            low=new BlendTree {name="V15 crouch"};
            AssetDatabase.AddObjectToAsset(low,graph);
        }
        low.blendType=BlendTreeType.Simple1D;
        low.blendParameter="MotionPace";
        low.useAutomaticThresholds=false;
        low.children=Array.Empty<ChildMotion>();
        low.AddChild(idle,0);
        low.AddChild(walk,1.03f);
        var child=low.children;
        child[1].timeScale=1.45f;
        low.children=child;
        var state=ground.states.Select(x=>x.state).FirstOrDefault(x=>x.name==PlayerMotionPresentation.PolishedCrouchState)
            ??ground.AddState(PlayerMotionPresentation.PolishedCrouchState);
        state.motion=low;
        state.writeDefaultValues=true;
        state.iKOnFeet=false;
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(low);

        var land=(BlendTree)ground.states.Single(x=>x.state.name==PlayerMotionPresentation.InteractionRideState).state.motion;
        var travel=(BlendTree)land.children.Single(x=>x.motion is BlendTree).motion;
        var air=travel.children;
        for(int i=0;i<air.Length;i++)
        {
            string name=air[i].motion.name;
            if(name.StartsWith("Surf ",StringComparison.Ordinal))name=name.Substring(5);
            if(name.StartsWith("Nimbus ",StringComparison.Ordinal))name=name.Substring(7);
            air[i].motion=Rider(name);
        }
        travel.children=air;
        var landing=land.children;
        for(int i=0;i<landing.Length;i++)
            if(landing[i].motion is AnimationClip)landing[i].motion=Rider("Landing");
        land.children=landing;
        EditorUtility.SetDirty(travel);
        EditorUtility.SetDirty(land);
        EditorUtility.SetDirty(graph);
        AssetDatabase.SaveAssets();
    }

    private static AnimationClip Rider(string name)
    {
        const string earlier=Local+"V14Actions/";
        var source=AssetDatabase.LoadAssetAtPath<AnimationClip>(earlier+"Surf "+name+".anim");
        if(!source || !source.humanMotion)throw new InvalidDataException("Missing original ride motion: "+name);
        string target=Motions+"Nimbus "+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(target);
        if(!clip)
        {
            clip=UnityEngine.Object.Instantiate(source);
            clip.name=name;
            AssetDatabase.CreateAsset(clip,target);
        }
        foreach(var binding in AnimationUtility.GetCurveBindings(source))
        {
            var curve=AnimationUtility.GetEditorCurve(source,binding);
            string muscle=binding.propertyName;
            float weight=1, offset=0;
            if(muscle.StartsWith("Spine")||muscle.StartsWith("Chest")||muscle.StartsWith("UpperChest"))
            {
                weight=muscle.EndsWith("Left-Right")?.20f:.43f;
                if(muscle=="Spine Front-Back" && name=="Boost")offset=-.04f;
            }
            if(muscle.StartsWith("Neck")||muscle.StartsWith("Head"))weight=.25f;
            if(muscle=="Left Arm Down-Up")offset=.23f;
            if(muscle=="Right Arm Down-Up")offset=.19f;
            if(muscle=="Left Forearm Stretch"||muscle=="Right Forearm Stretch")weight=.82f;
            if(muscle=="RootT.y")offset=name is "Hover Idle" or "Turn Left" or "Turn Right" ? -.026f : .015f;
            if(Mathf.Approximately(weight,1)&&Mathf.Approximately(offset,0))continue;
            var keys=curve.keys;
            for(int i=0;i<keys.Length;i++)
            {
                var key=keys[i];
                key.value=key.value*weight+offset;
                key.inTangent*=weight;
                key.outTangent*=weight;
                keys[i]=key;
            }
            curve.keys=keys;
            AnimationUtility.SetEditorCurve(clip,binding,curve);
        }
        EditorUtility.SetDirty(clip);
        return clip;
    }
}
