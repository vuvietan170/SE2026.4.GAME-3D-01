
using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    private const string Hood40 = "Assets/_Project/Art/V40/HoodieTeenCampus.fbx";

    public static void Close40VisualPass()
    {
        V22T3Environment.LoadPrefabs();
        var scene = Open("Floor01");
        var before = Snapshot(scene);
        var root=scene.GetRootGameObjects().Single(t=>t.name==Fitout40).transform;
        var stage=root.Find("Grounded apparitions and spatial cues");
        var template=All<MidnightEvent>(scene).Single(e=>e.eventIndex==7);
        if (!All<MidnightEvent>(scene).Any(e=>e.eventIndex==8)) FitReflection40(scene,stage,template);
        if (!All<MidnightEvent>(scene).Any(e=>e.eventIndex==8))
            throw new InvalidDataException("T2 window reflection not bound.");
        var director = new SerializedObject(All<HorrorDirector>(scene).Single());
        var found = All<MidnightEvent>(scene).OrderBy(e=>e.eventIndex).ToArray();
        var sequence=director.FindProperty("encounters");
        sequence.arraySize=found.Length;
        for(int i=0;i<found.Length;i++) sequence.GetArrayElementAtIndex(i).objectReferenceValue=found[i];
        director.ApplyModifiedPropertiesWithoutUndo();
        BindCampusExtra40(scene);
        foreach (var decor in root.GetComponentsInChildren<Transform>(true))
            if (decor.name == "Maintenance pocket at cabinet edge") decor.gameObject.SetActive(false);
        Check38_1(scene,before);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        var campus=Open("Campus");
        before=Snapshot(campus);
        root=campus.GetRootGameObjects().Single(t=>t.name==Fitout40).transform;
        var gate=All<MainGateExit>(campus).Single();
        var gatePosition=gate.transform.position;
        if (gatePosition.z > 53 && !root.Find("North-west entrance canopy and masonry coping"))
        {
            var threshold=Group(root,"North-west entrance canopy and masonry coping");
            foreach(float x in new[]{gatePosition.x - 1.85f,gatePosition.x + 1.85f})
                Mount("Pilaster",threshold,"Portal jamb behind safe exit strip",
                    new Vector3(x,1.56f,gatePosition.z+.74f),new Vector3(.21f,3.10f,.30f),Quaternion.identity);
            Mount("WallHalfPanel",threshold,"Gate coping above exit clearance",
                new Vector3(gatePosition.x,3.19f,gatePosition.z+.74f),new Vector3(3.84f,.20f,.50f),Quaternion.identity);
        }
        Check38_1(campus,before);
        if (!EditorSceneManager.SaveScene(campus)) throw new IOException(campus.path);
        AssetDatabase.SaveAssets();
        Review40();
    }

    private static void BindCampusExtra40(UnityEngine.SceneManagement.Scene scene)
    {
        var importer = AssetImporter.GetAtPath(Hood40) as ModelImporter;
        if (!importer) throw new IOException("Optimized hoodie source missing");
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType=ModelImporterAnimationType.Human;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=false;
            importer.SaveAndReimport();
        }
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Hood40);
        var skin=model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var baseMat=skin.sharedMaterial;
        var fabric = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/V40/HoodieTeenAlbedo.png");
        if (!baseMat || !fabric)
        {
            Debug.LogWarning("[V40 NPC] Optimized copy is missing its albedo.");
            return;
        }
        var material=Finish40Material("Day student sage fabric",Color.white,.24f,.01f);
        material.SetTexture("_BaseMap",fabric);
        EditorUtility.SetDirty(material);
        if (baseMat != material)
        {
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),baseMat.name),material);
            importer.SaveAndReimport();
            model=AssetDatabase.LoadAssetAtPath<GameObject>(Hood40);
        }
        var actor=model.GetComponent<Animator>();
        if (!actor || !actor.avatar || !actor.avatar.isHuman || !actor.avatar.isValid)
            throw new InvalidDataException("Background student's optimized Avatar is invalid.");
        var cinematic=All<MidnightCinematic>(scene).Single();
        cinematic.campusGuestModel=actor;
        Debug.Log("[V40 NPC] One 38k-triangle background student bound to the existing timeline.");
    }
}
