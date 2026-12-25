
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string Hybrid40 = "Assets/_Project/Art/V40/MinhAn_Hybrid.fbx";
    private const string OldStudent40 = "Assets/Player/Asian_University_Student.fbx";

    public static void ReviewHybrid40()
    {
        var folder = EvidencePath();
        var scene = Open("Floor01");
        var student = All<JourneySceneEntry>(scene).Single().player
            .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Asian_University_Student");
        var materials=student.sharedMaterials;
        var comparison=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(comparison);
        foreach(var old in scene.GetRootGameObjects()) old.SetActive(false);
        var reference=ReviewActor40(OldStudent40,comparison);
        var referenceSkin=reference.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var nativeMaterials=referenceSkin.sharedMaterials;
        if(nativeMaterials.Length!=materials.Length)throw new InvalidDataException("Production material ordering changed.");
        referenceSkin.sharedMaterials=materials;
        var alternative=ReviewActor40(OldStudent40,comparison);
        alternative.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials=materials;
        var hoodie=ReviewActor40(Hood40,comparison);
        BindHybridSkin40(alternative.GetComponentInChildren<SkinnedMeshRenderer>(true),nativeMaterials);
        var hero=alternative.GetComponentInChildren<Animator>();
        var source=reference.GetComponentInChildren<Animator>();
        var guest=hoodie.GetComponentInChildren<Animator>();
        var variants=new[]{(reference,source,"Original"),(alternative,hero,"Hybrid"),(hoodie,guest,"Hoodie")};
        foreach(var (root,actor,label) in variants)
        {
            actor.runtimeAnimatorController=null;
            actor.applyRootMotion=false;
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen=true;
            root.SetActive(true);
        }
        var main=new GameObject("Review key light").AddComponent<Light>();
        main.type=LightType.Directional;
        main.transform.rotation=Quaternion.Euler(35,-26,0);
        main.intensity=1.43f;
        var fill=new GameObject("Review fill light").AddComponent<Light>();
        fill.type=LightType.Directional;
        fill.transform.rotation=Quaternion.Euler(28,130,0);
        fill.intensity=.47f;
        var stage=GameObject.CreatePrimitive(PrimitiveType.Cube);
        stage.transform.position=new Vector3(0,-.08f,0);
        stage.transform.localScale=new Vector3(5,.10f,5);
        stage.GetComponent<Renderer>().sharedMaterial=Finish40Material("Motion review floor",new Color(.25f,.29f,.31f),.20f,0f);
        var selections=new[]
        {
            ("Typing","Assets/LocalLicensedMotions/V34Review/17_Seated_Typing.fbx",.35f),
            ("Sleep","Assets/LocalLicensedMotions/V34Review/24_Desk_Sleep_Continuous.fbx",.54f),
            ("Phone","Assets/LocalLicensedMotions/V34Review/18_Seated_Phone_Texting.fbx",.56f),
            ("Lamp","Assets/LocalLicensedMotions/V14Actions/Right hand lamp.anim",.45f),
            ("Door","Assets/LocalLicensedMotions/V14Actions/Door right reach.anim",.48f),
            ("Walk","Assets/LocalLicensedMotions/Fbx/HumanM@Walk01_Forward.fbx",.38f),
            ("Run","Assets/LocalLicensedMotions/Fbx/HumanM@Run01_Forward.fbx",.38f),
            ("Crouch","Assets/LocalLicensedMotions/V16Stealth/Stealth Walk.anim",.42f),
            ("Crawl","Assets/LocalLicensedMotions/V13Actions/Quaternius/Crawl_Fwd_Loop HUS contact.anim",.42f)
        };
        using var log=new StreamWriter(Path.Combine(folder,"HybridContacts.csv"));
        log.WriteLine("pose,normalizedFrame,handLeftDeltaMeters,handRightDeltaMeters,footLeftDeltaMeters,footRightDeltaMeters");
        foreach(var (label,path,ratio) in selections.Where(s => !Environment.GetCommandLineArgs().Contains("-hus-v40-neck-only") || s.Item1 is "Typing" or "Phone" or "Sleep"))
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(m=>m.isHumanMotion);
            if(!clip)throw new InvalidDataException("Missing Humanoid clip " + path);
            float time=clip.length*ratio;
            var graph=PlayableGraph.Create("V40 shared motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            try
            {
                foreach(var (_,actor,_) in variants)
                {
                    var item=AnimationClipPlayable.Create(graph,clip);
                    item.SetApplyFootIK(false);
                    item.SetTime(time);
                    AnimationPlayableOutput.Create(graph,actor.name,actor).SetSourcePlayable(item);
                }
                graph.Play();
                graph.Evaluate(0f);
                float Delta(HumanBodyBones bone)
                {
                    Vector3 a=source.transform.InverseTransformPoint(source.GetBoneTransform(bone).position);
                    Vector3 b=hero.transform.InverseTransformPoint(hero.GetBoneTransform(bone).position);
                    return Vector3.Distance(a,b);
                }
                log.WriteLine(FormattableString.Invariant($"{label},{ratio:F2},{Delta(HumanBodyBones.LeftHand):F5},{Delta(HumanBodyBones.RightHand):F5},{Delta(HumanBodyBones.LeftFoot):F5},{Delta(HumanBodyBones.RightFoot):F5}"));
                foreach(var (root,actor,name) in variants)
                {
                    foreach(var (model,_,_) in variants)
                        foreach(var item in model.GetComponentsInChildren<Renderer>(true)) item.enabled=model==root;
                    float focus=label=="Crawl"?.51f:.88f;
                    SaveCamera(folder,label+"_"+name,new Vector3(1.50f,1.38f,2.82f),new Vector3(0,focus,0),41);
                    if(label=="Typing" || label=="Phone")
                    {
                        var pivot=actor.GetBoneTransform(HumanBodyBones.Head).position;
                        SaveCamera(folder,label+"Face_"+name,pivot+new Vector3(.27f,.13f,.58f),pivot+Vector3.up*.032f,36);
                    }
                }
            }
            finally { graph.Destroy(); }
        }
        EditorSceneManager.CloseScene(comparison,true);
        Debug.Log("[V40 hybrid] 9 poses, same inputs, camera and lighting, 3 characters.");
    }

    private static GameObject ReviewActor40(string path,Scene target)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var result=(GameObject)PrefabUtility.InstantiatePrefab(prefab,target);
        var animator=result.GetComponentInChildren<Animator>();
        if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.isHuman)
            throw new InvalidDataException("Review Avatar unavailable " + path);
        return result;
    }

    private static void BindHybridSkin40(SkinnedMeshRenderer destination, Material[] nativeMaterials, string assetPath=Hybrid40)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        var skin=model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var prior=destination.sharedMaterials;
        var available=destination.bones.Where(b=>b).GroupBy(b=>b.name).ToDictionary(g=>g.Key,g=>g.First());
        var oldHead=destination.rootBone;
        foreach(var bone in (oldHead ? oldHead : destination.transform.root).GetComponentsInChildren<Transform>(true))
            if(!available.ContainsKey(bone.name))available.Add(bone.name,bone);
        var newBones=skin.bones.Select(b => available.TryGetValue(b.name,out var target) ? target :
            throw new InvalidDataException("Cannot map hybrid skin bone "+b.name)).ToArray();
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V40/Minh An candidate textile and skin.mat");
        if(!mat || !mat.mainTexture)throw new InvalidDataException("Mint albedo unavailable.");
        mat.SetFloat("_BumpScale",.24f); EditorUtility.SetDirty(mat);
        var surfaces=skin.sharedMaterials.Select(m =>
        {
            if (m.name.Contains("Mint head",StringComparison.Ordinal))
            {
                mat.SetFloat("_Smoothness",.18f);
                mat.SetFloat("_EnvironmentReflections",0);
                mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                return mat;
            }
            if (m.name.Contains("Mint hair",StringComparison.Ordinal))
            {
                var hair=Finish40Material("Minh An matte hair",new Color(.92f,.92f,.92f),.15f,0);
                hair.SetTexture("_BaseMap",mat.GetTexture("_BaseMap"));
                hair.SetTexture("_BumpMap",mat.GetTexture("_BumpMap"));
                hair.SetFloat("_BumpScale",.29f);
                hair.SetFloat("_EnvironmentReflections",0);
                hair.EnableKeyword("_NORMALMAP");
                hair.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                EditorUtility.SetDirty(hair);
                return hair;
            }
            if (m.name.Contains("V40 Neck Transition",StringComparison.Ordinal)) return HybridNeck40();
            if (m.name.Contains("V40 Warm Cotton",StringComparison.Ordinal))
                return Finish40Material("Minh An warm cotton",new Color(.82f,.79f,.70f),.17f,0);
            if (m.name.StartsWith("Resort shirt",StringComparison.Ordinal))
            {
                var cloth=Finish40Material("Minh An midnight overshirt",new Color(.145f,.205f,.28f),.24f,0);
                var former=prior.FirstOrDefault(p=>p && p.name.Contains("StudentShirt",StringComparison.OrdinalIgnoreCase));
                if (former)
                {
                    cloth.SetTexture("_BaseMap",former.GetTexture("_BaseMap"));
                    cloth.SetTexture("_BumpMap",former.GetTexture("_BumpMap"));
                    if(cloth.GetTexture("_BumpMap"))cloth.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(cloth);
                return cloth;
            }
            int index=Array.FindIndex(nativeMaterials,p=>p && p.name==m.name);
            if (index < 0)
            {
                string stem = System.Text.RegularExpressions.Regex.Replace(m.name, @"\.\d{3}$", "");
                index=Array.FindIndex(nativeMaterials,p=>p && System.Text.RegularExpressions.Regex.Replace(p.name,@"\.\d{3}$","")==stem);
            }
            return index>=0 ? prior[index] : throw new InvalidDataException("Cannot map original material "+m.name);
        }).ToArray();
        destination.sharedMesh=skin.sharedMesh;
        destination.bones=newBones;
        destination.sharedMaterials=surfaces;
        destination.localBounds=skin.localBounds;
    }

    private static Material HybridNeck40()
    {
        var finish=Finish40Material("Minh An skin transition",Color.white,.17f,0);
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/V40/NeckTransition.png");
        if(!texture)throw new InvalidDataException("The stitched UV transition texture is missing.");
        finish.SetTexture("_BaseMap",texture);
        finish.SetFloat("_EnvironmentReflections",0);
        finish.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        EditorUtility.SetDirty(finish);
        return finish;
    }
}
