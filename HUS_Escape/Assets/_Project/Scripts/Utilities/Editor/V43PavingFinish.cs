using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    public static void FinalPaving43()
    {
        var paving=AssetDatabase.LoadAssetAtPath<Material>(ReconstructionAssets43+"/terrazzo.mat");
        var tile=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V7/Worn terrazzo tiled 1x1.mat");
        if(!paving || !tile)throw new FileNotFoundException("Terrazzo surface source unavailable");
        var campus=Open("Campus");
        var mesh=All<MeshRenderer>(campus).Single(r=>r.name=="Central_Walkway");
        var path=ReconstructionAssets43+"/terrace paving.mat";
        var outdoor=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!outdoor)
        {
            outdoor=new Material(mesh.sharedMaterial);
            AssetDatabase.CreateAsset(outdoor,path);
        }
        outdoor.color=new Color(.53f,.52f,.467f);
        outdoor.SetTextureScale("_BaseMap",new Vector2(.80f,.80f));
        pavementBindings(All<MeshRenderer>(campus).Where(r=>r.transform.parent?.name=="Saw-cut stone square and pedestrian network"&&r.name=="terrazzo"),outdoor);
        EditorSceneManager.SaveScene(campus);
        var prefab=PrefabUtility.LoadPrefabContents(SharedCampus43);
        try
        {
            pavementBindings(prefab.GetComponentsInChildren<MeshRenderer>(true).Where(r=>
                r.transform.parent?.name=="Saw-cut stone square and pedestrian network"&&r.name=="terrazzo"),outdoor);
            PrefabUtility.SaveAsPrefabAsset(prefab,SharedCampus43);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        paving.CopyPropertiesFromMaterial(tile);
        paving.color=new Color(.67f,.65f,.60f);
        paving.enableInstancing=true;
        EditorUtility.SetDirty(paving);
        EditorUtility.SetDirty(outdoor);
        AssetDatabase.SaveAssets();

        var commands=Environment.GetCommandLineArgs();
        var output=Path.Combine(commands[Array.IndexOf(commands,"-hus-v43-review")+1],"NewViews");
        SaveCamera(output,"Campus_square",new Vector3(-8.3f,2.19f,20.8f),new Vector3(1.3f,1.65f,37),63);
        var school=Open("Floor01");
        SaveCamera(output,"T1_corridor",new Vector3(-1.9f,1.8f,39.7f),new Vector3(-1.45f,2.11f,56),62);
        var film=All<HUSEscape.World.MidnightCinematic>(school).Single();
        film.campusSet.gameObject.SetActive(true);
        film.sun.enabled=true;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.37f,.34f,.28f);
        SaveCamera(output,"Campus_1730",new Vector3(-19.75f,184.70f,29.9f),new Vector3(3.06f,181.89f,37.72f),63);
        Open("TrainingOffice");
        SaveCamera(output,"Office",new Vector3(.91f,1.84f,7.9f),new Vector3(-1.12f,1.89f,14.21f),65);
        SaveCamera(output,"Office_waiting",new Vector3(2.43f,1.73f,5.87f),new Vector3(6.67f,1.34f,12.12f),64);
    }

    private static void pavementBindings(System.Collections.Generic.IEnumerable<MeshRenderer> pieces,Material material)
    {
        foreach(var piece in pieces)piece.sharedMaterial=material;
    }
}
