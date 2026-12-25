using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class V38Production
{
    private const string Art443C = "Assets/_Project/Art/V44_3C/";
    private const string Female443C = "Assets/ThirdParty/V33Campus/Female/";
    private static GameObject student443C;
    private static Material skin443C, hair443C, linen443C;

    public static void InstallHorror443C()
    {
        string path = Art443C + "AfterHoursStudent.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        var original = (ModelImporter)AssetImporter.GetAtPath(Female443C + "Asian_F_2_Casual.fbx");
        if (!importer || !original) throw new IOException("Missing student model or rig reference.");
        if (importer.animationType != ModelImporterAnimationType.Human || importer.humanDescription.skeleton.Length > 0)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var map = original.humanDescription;
            map.skeleton = Array.Empty<SkeletonBone>();
            importer.humanDescription = map;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }
        student443C = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var avatar = student443C.GetComponentInChildren<Animator>(true);
        if (!avatar || !avatar.avatar || !avatar.avatar.isValid || !avatar.avatar.isHuman)
            throw new InvalidDataException("Student rig failed Humanoid verification.");
        skin443C = StudentMaterial443C("Pale skin and worn shirt", Art443C + "Student albedo.png",
            Female443C + "_Body_normal.png",new Color(.82f,.86f,.87f),false);
        hair443C = StudentMaterial443C("Long dark hair",Female443C + "Hair_albedo.png",
            Female443C + "Hair_normal.png",new Color(.25f,.26f,.29f),true);
        linen443C = StudentMaterial443C("Worn ivory uniform",Art443C + "Worn cotton.png",null,Color.white,false);

        var idle = Motion443C("HumanM@Idle01");
        var walk = Motion443C("HumanM@Walk01_Forward");
        var run = Motion443C("HumanM@Run01_Forward");
        var crawl = Motion443C("Crawl_Fwd_Loop HUS contact");
        var desk = Motion443C("24_Desk_Sleep_Continuous");
        if (!idle || !walk || !run || !desk) throw new IOException("Missing an existing Humanoid performance.");
        foreach (var area in Areas)
        {
            var scene=Open(area);
            var before=Snapshot(scene);
            int count=0;
            foreach(var beat in All<AfterHoursEncounter>(scene))
            {
                var stage=beat.staging;
                if (!stage || !stage.actor) continue;
                var actor=stage.actor;
                Replace443C(actor);
                count++;
                var style = beat.id switch
                {
                    3 or 16 => AfterHoursStaging.Performance.Desk,
                    9 or 20 or 28 or 35 => AfterHoursStaging.Performance.Limp,
                    30 when crawl => AfterHoursStaging.Performance.Crawl,
                    30 => AfterHoursStaging.Performance.Limp,
                    45 => AfterHoursStaging.Performance.Rush,
                    31 or 37 => AfterHoursStaging.Performance.Hover,
                    _ => AfterHoursStaging.Performance.Watch
                };
                stage.performanceStyle=style;
                stage.pose=style switch
                {
                    AfterHoursStaging.Performance.Desk => desk,
                    AfterHoursStaging.Performance.Limp => walk,
                    AfterHoursStaging.Performance.Crawl => crawl,
                    AfterHoursStaging.Performance.Rush => run,
                    _ => idle
                };
                if ((beat.id is 30 or 45) && !stage.glass)
                {
                    var heading = Vector3.ProjectOnPlane(beat.transform.position - actor.position,Vector3.up);
                    if (heading.sqrMagnitude > .5f)
                    {
                        actor.rotation = Quaternion.LookRotation(heading);
                        stage.path = stage.transform.InverseTransformVector(
                            heading.normalized * Mathf.Min(heading.magnitude * .60f,beat.id == 30 ? 1.60f : 2.85f));
                    }
                }
                if (stage.glass) BindScreen443C(beat);
            }
            foreach(var beat in All<MidnightEvent>(scene))
            {
                if (!beat.apparition || (!beat.apparition.name.Contains("Spirit",StringComparison.OrdinalIgnoreCase) &&
                    !beat.apparition.name.Contains("Seated student",StringComparison.OrdinalIgnoreCase))) continue;
                var actor = beat.apparition.transform;
                Replace443C(actor);
                beat.motion = actor.name.Contains("Seated",StringComparison.OrdinalIgnoreCase) ? desk : idle;
                count++;
            }
            if (area == "Floor01")
            {
                foreach(var cover in All<T3Exploration>(scene))
                {
                    if (cover.closetPresence) continue;
                    var slot=cover.hiding?.FirstOrDefault(s=>s.viewingSlit);
                    if (slot == null) continue;
                    var root=Group(cover.transform,"Campus student outside the cabinet");
                    var slit=slot.viewingSlit;
                    // Keep the apparition on the room side of the cabinet; it has no physics or AI.
                    root.position=slit.position + slit.forward * 1.05f;
                    root.position=new Vector3(root.position.x,.08f,root.position.z);
                    root.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(slit.position-root.position,Vector3.up));
                    var body=Group(root,"Ghost performer");
                    Replace443C(body);
                    body.gameObject.SetActive(false);
                    var stage=root.gameObject.AddComponent<AfterHoursStaging>();
                    stage.actor=body;stage.pose=idle;stage.entrance=.12f;stage.departure=.82f;
                    cover.closetPresence=stage;
                }
            }
            if (!before.SequenceEqual(Snapshot(scene))) throw new InvalidDataException("Gameplay bindings changed in " + area);
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V44.3C] {area} · {count} apparition rigs updated");
        }
        AssetDatabase.SaveAssets();
        if (Environment.GetCommandLineArgs().Contains("-hus-v19-build-only")) V21T3Refinement.BuildExistingScene();
    }

    private static void Replace443C(Transform actor)
    {
        if (actor.Find("Uniform student rig")) return;
        int layer=actor.gameObject.layer;
        foreach (Transform child in actor)
        {
            child.gameObject.SetActive(false);
            foreach(var old in child.GetComponentsInChildren<Animator>(true)) old.enabled=false;
        }
        if (actor.TryGetComponent<SpectralPose>(out var oldPose)) oldPose.enabled=false;
        if (actor.TryGetComponent<SkinnedMeshRenderer>(out var oldSkin)) oldSkin.enabled=false;
        if (actor.TryGetComponent<Animator>(out var priorAnimator)) priorAnimator.enabled=false;
        var rig=(GameObject)PrefabUtility.InstantiatePrefab(student443C,actor);
        rig.name="Uniform student rig";
        var next=rig.GetComponentInChildren<Animator>(true);
        next.applyRootMotion=false;
        next.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var parts=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach(var part in parts)
        {
            part.sharedMaterials=part.sharedMaterials.Select(m=>m && m.name.Contains("Hair",StringComparison.OrdinalIgnoreCase) ?
                hair443C : m && m.name.Contains("Ivory",StringComparison.OrdinalIgnoreCase) ? linen443C : skin443C).ToArray();
            part.shadowCastingMode=layer==31 ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }
        foreach(var child in rig.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=layer;
        Bounds hull=parts.First().bounds;
        foreach(var part in parts.Skip(1)) hull.Encapsulate(part.bounds);
        rig.transform.position += actor.position - new Vector3(hull.center.x,hull.min.y,hull.center.z);
    }

    private static AnimationClip Motion443C(string name) =>
        AssetDatabase.FindAssets(name,new[]{"Assets/LocalLicensedMotions"}).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p=>Path.GetFileNameWithoutExtension(p)==name).SelectMany(AssetDatabase.LoadAllAssetsAtPath)
            .OfType<AnimationClip>().FirstOrDefault(a=>a.humanMotion && !a.name.Contains("__preview__"));

    private static void BindScreen443C(AfterHoursEncounter beat)
    {
        bool monitor=beat.id is 5 or 22;
        string path=Art443C + (monitor ? "Security video" : "Optical ghost") + ".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Art443C+"AfterHoursSurface.shader");
            if (!shader) throw new IOException("After-hours glass shader missing.");
            mat=new Material(shader);
            mat.SetFloat("_Display",monitor ? 1 : 0);
            mat.SetFloat("_Strength",monitor ? .95f : .82f);
            AssetDatabase.CreateAsset(mat,path);
        }
        var stage=beat.staging;
        stage.glass.sharedMaterial=mat;
        stage.roomCamera.backgroundColor=Color.black;
        stage.roomCamera.fieldOfView=34;
        if (stage.portraitLight) stage.portraitLight.intensity=4.6f;
        if (beat.id == 22)
        {
            var t=stage.glass.transform;
            t.position=new Vector3(-25.18f,7.10f,74.52f);
            t.rotation=Quaternion.LookRotation(new Vector3(-.62f,0,.79f));
            t.localScale=new Vector3(.49f,.29f,1);
            var bezel=beat.transform.Find("Security monitor housing");
            if (!bezel)
            {
                var template=AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/ThirdParty/WorldV25/ComputerDesk/ComputerDesk.fbx");
                var model=template ? template.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(
                    m=>m.name.Contains("Monitor",StringComparison.OrdinalIgnoreCase) && m.sharedMesh) : null;
                if (model)
                {
                    bezel=Group(beat.transform,"Security monitor housing");
                    bezel.gameObject.AddComponent<MeshFilter>().sharedMesh=model.sharedMesh;
                    var renderer=bezel.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials=model.GetComponent<MeshRenderer>().sharedMaterials;
                    var bounds=model.sharedMesh.bounds;
                    var native= bounds.size.x>bounds.size.z ? bounds.size :
                        new Vector3(bounds.size.z,bounds.size.y,bounds.size.x);
                    var turn=bounds.size.x>bounds.size.z ? Quaternion.identity : Quaternion.Euler(0,90,0);
                    bezel.rotation=t.rotation*turn;
                    Vector3 scale=new Vector3(.56f / Mathf.Max(.005f,native.x),
                        .34f / Mathf.Max(.005f,native.y),.095f / Mathf.Max(.005f,native.z));
                    bezel.localScale=bounds.size.x>bounds.size.z ? scale : new Vector3(scale.z,scale.y,scale.x);
                    bezel.position=t.position+t.forward*.055f-(bezel.rotation*Vector3.Scale(bounds.center,bezel.localScale));
                }
            }
        }
    }

    private static Material StudentMaterial443C(string name,string albedo,string normal,Color tint,bool cutout)
    {
        string path=Art443C+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
        mat.SetColor("_BaseColor",tint);
        mat.SetFloat("_Smoothness",.13f);
        if (normal!=null)
        {
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            mat.SetFloat("_BumpScale",.72f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (cutout)
        {
            mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.43f);mat.SetFloat("_Cull",0);
            mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=(int)RenderQueue.AlphaTest;
        }
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }
}
