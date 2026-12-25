using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class V38Production
{
    public static void VerifyAndBalanceLab44()
    {
        var scene=Open("Floor01");
        var root=scene.GetRootGameObjects().Single(g=>g.name==Root44).transform;
        var before=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        var film=All<MidnightCinematic>(scene).Single();
        var effect=film.GetComponent<OpeningLabLook>();
        if(!effect)throw new InvalidOperationException("Opening Lab look is missing.");
        if(root.Find("LAB · ánh sáng sau ca học"))throw new InvalidOperationException("LAB balance already applied.");

        var practicals=All<Light>(scene).Where(light=>
        {
            Vector3 p=light.transform.position;
            return light.type!=LightType.Directional && light.enabled && light.gameObject.activeInHierarchy &&
                p.x is > 7.1f and < 22.94f && p.y is > .65f and < 4.9f && p.z is > 46.4f and < 59.74f &&
                light!=film.labFill && light!=film.labKey && light!=film.story.monitorLight &&
                light!=film.story.daylight && Array.IndexOf(film.windowLight ?? Array.Empty<Light>(),light)<0;
        }).ToArray();
        foreach(var light in practicals)
        {
            float cut=light.transform.position.z < 51f ? .52f : .29f;
            Debug.Log($"[V44 LAB practical] {light.name} {light.intensity:F2} -> {light.intensity*cut:F2}");
            light.intensity*=cut;
            light.range=Mathf.Min(light.range,6.3f);
            light.shadows=LightShadows.None;
        }

        var gradeRoot=Group(root,"LAB · ánh sáng sau ca học");
        gradeRoot.position=new Vector3(15.25f,2.29f,53.02f);
        var region=gradeRoot.gameObject.AddComponent<BoxCollider>();
        region.isTrigger=true;
        region.size=new Vector3(15.0f,5.45f,13.18f);
        var grade=gradeRoot.gameObject.AddComponent<Volume>();
        grade.isGlobal=false;
        grade.priority=16;
        grade.blendDistance=.68f;
        grade.weight=1;
        string path=Art44+"/LAB after midnight grade.asset";
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile,path);
        var color=profile.Add<ColorAdjustments>();
        color.postExposure.Override(-.48f);
        color.saturation.Override(-7f);
        color.contrast.Override(7f);
        AssetDatabase.AddObjectToAsset(color,profile);
        EditorUtility.SetDirty(profile);
        grade.sharedProfile=profile;

        var binding=new SerializedObject(effect);
        binding.FindProperty("nightGrade").objectReferenceValue=grade;
        binding.ApplyModifiedPropertiesWithoutUndo();
        var sign=All<Transform>(scene).FirstOrDefault(t=>t.name.StartsWith("Wayfinding · PHÒNG MÁY T3",StringComparison.Ordinal)
            && t.IsChildOf(root));
        if(sign) sign.position+=Vector3.right*.246f;

        TechnicalLabels44(scene,root);
        if(!before.IsSubsetOf(Snapshot(scene)))throw new InvalidDataException("LAB balance changed inherited bindings.");
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        HideDuplicateRegistrySign44();
        AssetDatabase.SaveAssets();
        Debug.Log($"[V44 LAB] Selectively balanced {practicals.Length} fixtures; grade has a local bounds and follows cinematic time.");
    }

    private static void TechnicalLabels44(UnityEngine.SceneManagement.Scene scene,Transform root)
    {
        foreach (var light in All<Light>(scene).Where(l=>l.enabled && l.gameObject.activeInHierarchy && l.type!=LightType.Directional &&
            l.transform.position.x < -21f && l.transform.position.y is > 11.0f and < 15.1f && l.transform.position.z is > 88f and < 107f &&
            !l.name.Contains("emergency",StringComparison.OrdinalIgnoreCase) && !l.name.Contains("alert",StringComparison.OrdinalIgnoreCase)))
        {
            light.intensity*=.64f;
            light.range=Mathf.Min(light.range,7.2f);
        }
        foreach(var mat in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(mat)]=AssetDatabase.LoadAssetAtPath<Material>(mat.Replace('\\','/'));
        Finishes43["coldPlate44"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Metal032.mat");
        var yellow=All<MeshRenderer>(scene).Where(r=>
        {
            var b=r.bounds;
            var col=r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor")?r.sharedMaterial.color:Color.black;
            return r.enabled && r.gameObject.activeInHierarchy && b.center.y is > 10.95f and < 11.8f && b.center.x is > -41.9f and < -24.5f &&
                b.center.z is > 89f and < 106f && b.size.x is > .25f and < 1.6f && b.size.z is > .25f and < 1.6f &&
                b.size.y is > .26f and < 1.3f && col.r>.54f && col.g>.31f && col.b<col.g*.6f && r.GetComponent<MeshFilter>();
        }).ToArray();
        int count=0;
        foreach(var placeholder in yellow)
        {
            var b=placeholder.bounds;
            var box=Fabric44(root,"Vỏ hộp kỹ thuật có khe thoát nhiệt","technical-cover-"+count++);
            box.Panel("coldPlate44",b.center,b.size*.973f);
            box.Panel("charcoal",b.center+Vector3.back*(b.extents.z+.003f),new Vector3(b.size.x*.85f,b.size.y*.70f,.019f));
            for(int i=0;i<4;i++)
                box.Panel("aluminium",b.center+new Vector3(0,(i-1.5f)*b.size.y*.135f,-b.extents.z-.019f),
                    new Vector3(b.size.x*.72f,.023f,.016f),.003f);
            box.Finish();
            placeholder.enabled=false;
        }
        var labels=All<TextMesh>(scene).Where(t=>t.text.Trim()=="CẦU BẢO TRÌ" && t.GetComponent<MeshRenderer>()).ToArray();
        for(int i=0;i<labels.Length;i++)
        {
            var tag=labels[i];
            var p=tag.transform.position;
            tag.GetComponent<MeshRenderer>().enabled=false;
            var support=Fabric44(root,"Chân đỡ biển cầu bảo trì","technical-label-post-"+i);
            support.Panel("charcoal",new Vector3(p.x+.35f,(p.y+10.8f)*.5f,p.z+.10f),
                new Vector3(.045f,Mathf.Max(.23f,p.y-10.8f),.048f));
            support.Finish();
            Sign44(root,"technical-bridge-"+i,"CẦU BẢO TRÌ",new Vector3(p.x+.34f,p.y,p.z+.095f),
                tag.transform.eulerAngles.y+180f, .88f,.22f);
        }
        Debug.Log($"[V44 T3] Replaced {count} yellow equipment blocks and {labels.Length} bridge labels.");
    }

    private static void HideDuplicateRegistrySign44()
    {
        var office=Open("TrainingOffice");
        var before=Snapshot(office);
        foreach(var mark in All<TextMesh>(office).Where(x=>x.text.Trim()=="KHU CHỜ  ·  VUI LÒNG LẤY SỐ"))
        {
            var old=mark.transform.parent;
            foreach(var renderer in old.GetComponentsInChildren<MeshRenderer>(true))renderer.enabled=false;
        }
        if(!before.SequenceEqual(Snapshot(office)))throw new InvalidDataException("Registry sign changed gameplay.");
        EditorSceneManager.MarkSceneDirty(office);
        if(!EditorSceneManager.SaveScene(office))throw new IOException(office.path);
    }

    public static void BalanceAndBuild44()
    {
        VerifyAndBalanceLab44();
        V21T3Refinement.BuildExistingScene();
    }
}

