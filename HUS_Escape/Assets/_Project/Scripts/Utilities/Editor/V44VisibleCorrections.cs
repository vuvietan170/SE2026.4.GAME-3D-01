using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.UI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static partial class V38Production
{
    public static void FinishVisible44()
    {
        foreach (var path in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(path)]=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
        Finishes43["parkingSteel44"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Metal032.mat");
        Finishes43["plantBed44"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Grass001.mat");
        var campus=Open("Campus");
        var existing=Snapshot(campus);
        var campusArt=campus.GetRootGameObjects().Single(g=>g.name==Root44)
            .transform.Find("Sân chung, hiên và nhịp mặt đứng");
        FitCampusStructures44(campusArt);
        foreach(var mark in All<Transform>(campus).Where(t=>t.name=="Wayfinding · NHÀ XE SINH VIÊN"))
            mark.localScale=new Vector3(.76f,.76f,1f);
        BindObjectiveLayout44(campus);
        if(!existing.SequenceEqual(Snapshot(campus)))throw new IOException("Campus roof moved a gameplay object.");
        ValidateScripts(campus);
        if(!EditorSceneManager.SaveScene(campus))throw new IOException(campus.path);

        string asset=Art44+"/Campus fit-out.prefab";
        var shared=PrefabUtility.LoadPrefabContents(asset);
        try
        {
            FitCampusStructures44(shared.transform);
            PrefabUtility.SaveAsPrefabAsset(shared,asset);
        }
        finally { PrefabUtility.UnloadPrefabContents(shared); }

        var floor=Open("Floor01");
        var film=All<MidnightCinematic>(floor).Single();
        foreach(var mark in film.campusSet.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Wayfinding · NHÀ XE SINH VIÊN"))
            mark.localScale=new Vector3(.76f,.76f,1f);
        const string skyPath=Art44+"/Day campus sky.mat";
        var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if(!sky)
        {
            sky=new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky,skyPath);
        }
        sky.SetColor("_SkyTint",new Color(.63f,.66f,.74f));
        sky.SetColor("_GroundColor",new Color(.36f,.37f,.33f));
        sky.SetFloat("_AtmosphereThickness",1.05f);
        sky.SetFloat("_Exposure",1.05f);
        sky.SetFloat("_SunSize",.028f);
        film.campusSky=sky;
        BindObjectiveLayout44(floor);
        ValidateScripts(floor);
        if(!EditorSceneManager.SaveScene(floor))throw new IOException(floor.path);

        var office=Open("TrainingOffice");
        BindObjectiveLayout44(office);
        if(!EditorSceneManager.SaveScene(office))throw new IOException(office.path);
        AssetDatabase.SaveAssets();
        Debug.Log("[V44 final art] Aligned roof braces under the existing steel canopy, planted the forecourt, adjusted exterior sky and wrapped HUD text.");
        V21T3Refinement.BuildExistingScene();
    }

    private static void BindObjectiveLayout44(UnityEngine.SceneManagement.Scene scene)
    {
        foreach(var hud in All<GameplayHUDView>(scene))
        {
            var data=new SerializedObject(hud);
            var objective=data.FindProperty("objectiveText").objectReferenceValue as Text;
            if(!objective) continue;
            objective.horizontalOverflow=HorizontalWrapMode.Wrap;
            objective.verticalOverflow=VerticalWrapMode.Truncate;
            objective.resizeTextMinSize=Mathf.Min(22,objective.fontSize);
            EditorUtility.SetDirty(objective);
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void FitCampusStructures44(Transform root)
    {
        foreach(var child in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(child.transform.parent?.name=="Mái tôn, xà và bản mã nhà xe" ||
                child.name=="Grass001" && child.transform.parent?.name=="Dải bó vỉa, rãnh thoát nước và dải trồng cây")
                child.enabled=false;
        }
        var roof=Fabric44(root,"Giằng thép dưới tôn nhà xe","CampusRoofConnections");
        for(int i=0;i<11;i++)
        {
            float x=3.05f+i*.98f;
            roof.Bar("parkingSteel44",new Vector3(x,2.628f,35.48f),new Vector3(x,2.438f,39.42f),.051f,.057f);
        }
        foreach(float x in new[]{3f,8.22f,13.45f})
        {
            roof.Panel("charcoal",new Vector3(x,2.51f,39.40f),new Vector3(.18f,.16f,.19f));
            roof.Bar("parkingSteel44",new Vector3(x,2.22f,39.42f),new Vector3(x,2.52f,38.90f),.052f,.055f);
        }
        roof.Finish();
        var garden=Fabric44(root,"Mé bồn cây thấp và lớp đất trồng","CampusPlanterEdges");
        foreach(var x in new[]{-7.05f,7.32f})
        for(int i=0;i<3;i++)
        {
            float z=14.05f+i*7.1f+(x>0?2.48f:0f);
            garden.Panel("concrete",new Vector3(x,.085f,z),new Vector3(2.15f,.16f,1.48f),.069f);
            garden.Panel("plantBed44",new Vector3(x,.153f,z),new Vector3(1.98f,.06f,1.31f),.029f);
            for(int t=0;t<5;t++)
            {
                float u=x-.65f+t*.32f;
                var basePoint=new Vector3(u,.181f,z+Mathf.Sin(t*2.2f)*.29f);
                float y=.13f+.028f*((i+t)%3);
                garden.Bar("leaf",basePoint,basePoint+new Vector3(.14f,y,.15f),.034f,.041f);
                garden.Bar("darkgreen",basePoint,basePoint+new Vector3(-.12f,y*.82f,-.15f),.037f,.029f);
                garden.Bar("leaf",basePoint,basePoint+new Vector3(.18f,y*.63f,-.18f),.032f,.034f);
            }
        }
        garden.Finish();
    }
}

