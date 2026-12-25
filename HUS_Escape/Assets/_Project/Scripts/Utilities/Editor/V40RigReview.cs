
using System;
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
    public static void Review40()
    {
        string root = EvidencePath();
        Prepare40CharacterSurface();
        Directory.CreateDirectory(root);
        var floor = Open("Floor01");
        var film = All<MidnightCinematic>(floor).Single();
        var baseline = film.studentModel.gameObject;
        string[] poses =
        {
            "Assets/LocalLicensedMotions/V34Review/17_Seated_Typing.fbx",
            "Assets/LocalLicensedMotions/V34Review/18_Seated_Phone_Texting.fbx",
            "Assets/LocalLicensedMotions/V34Review/24_Desk_Sleep_Continuous.fbx",
            "Assets/LocalLicensedMotions/V16Stealth/Stealth Walk.anim",
            "Assets/LocalLicensedMotions/V14Actions/Door right reach.anim"
        };
        if (!Environment.GetCommandLineArgs().Contains("-hus-v40-rig-only"))
        {
            SaveCamera(root, "T1_corridor", new Vector3(-1.9f,1.80f,40.6f),new Vector3(-1.50f,2.11f,56),62);
            SaveCamera(root, "A101", new Vector3(8.7f,1.81f,17f),new Vector3(21f,1.80f,18.3f),62);
            SaveCamera(root, "A102", new Vector3(9f,1.81f,35f),new Vector3(20.80f,1.65f,38f),62);
            SaveCamera(root, "LAB", new Vector3(9.05f,1.81f,49.9f),new Vector3(19f,1.90f,55.4f),62);
            SaveCamera(root, "T2_sec", new Vector3(-17.2f,6.95f,67f),new Vector3(-35f,7.26f,67.6f),64);
            SaveCamera(root, "T3_tech", new Vector3(-38.4f,12.64f,89f),new Vector3(-40.3f,12.42f,95f),63);
        }

        // Work in an unsaved empty scene so review actors and lights cannot enter build scenes.
        var comparison = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(comparison);
        GameObject reference = UnityEngine.Object.Instantiate(baseline,new Vector3(-.66f,0,0),Quaternion.identity);
        var proposedModel = AssetDatabase.LoadAssetAtPath<GameObject>(ReviewCharacter40);
        var candidate = (GameObject)PrefabUtility.InstantiatePrefab(proposedModel,comparison);
        candidate.transform.position = new Vector3(.66f,0,0);
        reference.SetActive(true);
        candidate.SetActive(true);
        var baseAnimator=reference.GetComponent<Animator>();
        var newAnimator=candidate.GetComponentInChildren<Animator>();
        if (!baseAnimator || !baseAnimator.isHuman || !newAnimator || !newAnimator.isHuman)
            throw new InvalidDataException("Candidate or HUS comparison Avatar is unavailable.");

        foreach (var original in floor.GetRootGameObjects()) original.SetActive(false);
        var light = new GameObject("Review key").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(38, -32, 0);
        light.intensity = 1.35f;
        var fill = new GameObject("Review fill").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(22, 150, 0);
        fill.intensity = .56f;
        var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.transform.localScale=new Vector3(4,.10f,4);
        platform.transform.position=new Vector3(0,-.061f,0);
        platform.GetComponent<MeshRenderer>().sharedMaterial=Finish40Material("Motion review floor",new Color(.25f,.29f,.31f),.20f,.0f);

        baseAnimator.runtimeAnimatorController=null;
        newAnimator.runtimeAnimatorController=null;
        baseAnimator.applyRootMotion=false;
        newAnimator.applyRootMotion=false;
        baseAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        newAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        string metrics=Path.Combine(root,"Retarget40.csv");
        using var table=new StreamWriter(metrics);
        table.WriteLine("clip,t,leftHand,rightHand,leftFoot,rightFoot,hips");
        foreach(string path in poses)
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            if (!clip || !clip.isHumanMotion)
            {
                Debug.LogWarning("[V40 review] Missing Humanoid clip " + path);
                continue;
            }
            const int passes = 9;
            for (int i=0; i<passes;i++)
            {
                float cursor = Mathf.Min(clip.length - .004f,clip.length*i/(passes-1f));
                Sample40(baseAnimator,newAnimator,clip,cursor);
                float Gap(HumanBodyBones bone)
                {
                    var a=baseAnimator.GetBoneTransform(bone);
                    var b=newAnimator.GetBoneTransform(bone);
                    return Vector3.Distance(reference.transform.InverseTransformPoint(a.position),candidate.transform.InverseTransformPoint(b.position));
                }
                table.WriteLine(FormattableString.Invariant(
                    $"{Path.GetFileNameWithoutExtension(path)},{cursor:F3},{Gap(HumanBodyBones.LeftHand):F3},{Gap(HumanBodyBones.RightHand):F3},{Gap(HumanBodyBones.LeftFoot):F3},{Gap(HumanBodyBones.RightFoot):F3},{Gap(HumanBodyBones.Hips):F3}"));
                if (i == passes/2)
                {
                    string name=Path.GetFileNameWithoutExtension(path);
                    SaveCamera(root,"Rig_"+name,new Vector3(0,1.24f,4.2f),new Vector3(0,1.00f,0),40);
                    SaveCamera(root,"Rig_"+name+"_3q",new Vector3(2.4f,1.38f,3.30f),new Vector3(0,1.00f,0),43);
                }
            }
        }
        EditorSceneManager.CloseScene(comparison,true);
        if (!Environment.GetCommandLineArgs().Contains("-hus-v40-rig-only"))
        {
            Open("Campus");
            SaveCamera(root,"Campus_front",new Vector3(-5f,1.89f,18f),new Vector3(0,4.43f,0),65);
            SaveCamera(root,"Campus_canteen",new Vector3(14.2f,1.72f,33.4f),new Vector3(18.08f,1.55f,36.1f),58);
            Open("TrainingOffice");
            SaveCamera(root,"Office_reception",new Vector3(-.30f,1.79f,5.4f),new Vector3(-3.1f,2f,12),64);
        }
        Debug.Log("[V40 review] Captured fixed scene cameras and Humanoid retarget measurements.");
    }

    private static void Prepare40CharacterSurface()
    {
        const string folder = "Assets/_Project/Art/V40/";
        string albedo = folder + "MinhAnAlbedo.jpg";
        string normal = folder + "MinhAnNormal.jpg";
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
        if (!color) throw new IOException("Missing candidate color texture");
        if (AssetImporter.GetAtPath(normal) is TextureImporter normalMap &&
            normalMap.textureType != TextureImporterType.NormalMap)
        {
            normalMap.textureType = TextureImporterType.NormalMap;
            normalMap.maxTextureSize = 2048;
            normalMap.SaveAndReimport();
        }
        var mat = Finish40Material("Minh An candidate textile and skin",Color.white,.27f,0f);
        mat.SetTexture("_BaseMap",color);
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
        mat.SetFloat("_BumpScale",.58f);
        mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);
        var importer=(ModelImporter)AssetImporter.GetAtPath(ReviewCharacter40);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(ReviewCharacter40);
        var surface = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (surface.sharedMaterial != mat)
        {
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),surface.sharedMaterial.name),mat);
            importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
    }

    private static void Sample40(Animator reference, Animator candidate, AnimationClip clip, float cursor)
    {
        var graph=PlayableGraph.Create("V40 retarget");
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            foreach(var actor in new[]{reference,candidate})
            {
                var output=AnimationPlayableOutput.Create(graph,actor.name,actor);
                var animation=AnimationClipPlayable.Create(graph,clip);
                animation.SetApplyFootIK(false);
                animation.SetApplyPlayableIK(false);
                animation.SetTime(cursor);
                output.SetSourcePlayable(animation);
            }
            graph.Play();
            graph.Evaluate(0);
            using var from = new HumanPoseHandler(reference.avatar,reference.transform);
            using var to = new HumanPoseHandler(candidate.avatar,candidate.transform);
            var pose = new HumanPose();
            from.GetHumanPose(ref pose);
            to.SetHumanPose(ref pose);
        }
        finally { graph.Destroy(); }
    }
}
