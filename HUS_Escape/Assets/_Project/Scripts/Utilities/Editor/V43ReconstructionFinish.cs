using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    public static void CloseReviewedArchitecture43()
    {
        PrepareReconstruction43();
        string cameraArgs="-hus-v43-review";
        var commands=Environment.GetCommandLineArgs();
        var evidence=Path.Combine(commands[Array.IndexOf(commands,cameraArgs)+1],"NewViews");
        foreach(var area in new[]{"Campus","Floor01","TrainingOffice"})
        {
            var scene=Open(area);
            var root=scene.GetRootGameObjects().Single(g=>g.name==Reconstruction43).transform;
            if(root.Find("Closed ceiling joints and retired duplicate wayfinding"))continue;
            var before=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
            var patch=Group(root,"Closed ceiling joints and retired duplicate wayfinding");
            if(area=="Campus") CloseCampus43(scene,root,patch);
            else if(area=="Floor01") CloseT3Architecture43(scene,root,patch);
            else
            {
                foreach(var group in All<Transform>(scene).Where(t=>!t.IsChildOf(root) && t.name is
                    "V42 architectural bays and practical lighting" or "Suspended reception soffit" or "Counter task ribbon"))
                    foreach(var renderer in group.GetComponentsInChildren<Renderer>(true)) renderer.enabled=false;
                // Return a readable pool to the consultation desks without filling the hall uniformly.
                Practical43(patch,"Giấy tờ trên bàn làm việc",new Vector3(3.74f,3.15f,17.22f),2.45f,5.6f,new Color(.93f,.83f,.68f));
            }
            if(!before.IsSubsetOf(Snapshot(scene)))throw new InvalidDataException("Existing gameplay geometry modified in "+area);
            ValidateScripts(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
            if(area=="Campus")
            {
                SaveCamera(evidence,"T3_frontage",new Vector3(-9,2.31f,12.6f),new Vector3(0,4.2f,0),66);
                SaveCamera(evidence,"Campus_square",new Vector3(-8.3f,2.19f,20.8f),new Vector3(1.3f,1.65f,37f),63);
                SaveCamera(evidence,"Campus_gate",new Vector3(-14.2f,2.02f,51.2f),new Vector3(-12f,2.81f,63.1f),64);
                SaveCamera(evidence,"Parking",new Vector3(7.84f,1.83f,32.37f),new Vector3(8.2f,1.61f,38.2f),66);
                SaveCamera(evidence,"Canteen",new Vector3(16.25f,1.84f,31.44f),new Vector3(19.42f,1.49f,36.7f),65);
            }
            else if(area=="Floor01")
            {
                SaveCamera(evidence,"T1_corridor",new Vector3(-1.9f,1.80f,39.7f),new Vector3(-1.45f,2.11f,56),62);
                SaveCamera(evidence,"T2_security",new Vector3(-17.2f,6.95f,67f),new Vector3(-35f,7.26f,67.6f),64);
                SaveCamera(evidence,"T3_data",new Vector3(-38.4f,12.64f,89f),new Vector3(-40.3f,12.42f,95f),63);
                SaveCamera(evidence,"Stair12",new Vector3(-5.41f,2.34f,68.22f),new Vector3(-12.15f,4.75f,67.32f),63);
                SaveCamera(evidence,"Stair23",new Vector3(-37.5f,7.34f,76.17f),new Vector3(-37.2f,10.63f,85.31f),63);
                var film=All<MidnightCinematic>(scene).Single();
                film.campusSet.gameObject.SetActive(true);
                film.sun.enabled=true;
                film.sun.shadows=LightShadows.Soft;
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.37f,.34f,.28f);
                SaveCamera(evidence,"Campus_1730",new Vector3(-19.75f,184.70f,29.9f),new Vector3(3.06f,181.89f,37.72f),63f);
            }
            else
            {
                SaveCamera(evidence,"Office",new Vector3(.91f,1.84f,7.9f),new Vector3(-1.12f,1.89f,14.21f),65);
                SaveCamera(evidence,"Office_waiting",new Vector3(2.43f,1.73f,5.87f),new Vector3(6.67f,1.34f,12.12f),64);
            }
        }
        AssetDatabase.SaveAssets();
        if(AssetDatabase.IsValidFolder("Assets/V43ReconstructionTemporaryReview"))
            AssetDatabase.DeleteAsset("Assets/V43ReconstructionTemporaryReview");
        Debug.Log("[V43 reconstruction] Visual corrections and same-angle evidence finished.");
    }

    private static void CloseCampus43(UnityEngine.SceneManagement.Scene scene,Transform root,Transform patch)
    {
        foreach(var mark in All<TextMesh>(scene).Where(t=>!t.transform.IsChildOf(root)&&
            (t.text.Contains("NHÀ XE SINH VIÊN",StringComparison.OrdinalIgnoreCase) ||
             t.text.StartsWith("TÒA NHÀ T3",StringComparison.OrdinalIgnoreCase) ||
             t.text.Equals("CĂN TIN",StringComparison.OrdinalIgnoreCase))))
            if(mark.TryGetComponent(out MeshRenderer renderer))renderer.enabled=false;
        foreach(var item in All<Transform>(scene).Where(t=>t.name=="Campus edge stones under the existing pedestrian paths"))
            foreach(var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
                renderer.enabled=false;
        foreach(var light in All<Light>(scene).Where(light=>light.type==LightType.Directional))
        {
            light.intensity=.24f;
            light.color=new Color(.72f,.80f,.96f);
        }
        foreach(float x in new[]{-4.65f,4.65f})
        {
            var fill=Marker43(patch,"Facade light from a ground fixture",new Vector3(x,.44f,2.39f));
            fill.rotation=Quaternion.LookRotation(new Vector3(0,1,-1.5f));
            var light=fill.gameObject.AddComponent<Light>();
            light.type=LightType.Spot; light.intensity=3.35f; light.range=11.5f;
            light.spotAngle=75f; light.innerSpotAngle=29f; light.color=new Color(.68f,.82f,1f);
            light.shadows=LightShadows.None;
        }

        var historic=All<MeshRenderer>(scene).FirstOrDefault(r=>r.name=="Central_Walkway");
        if(historic && historic.sharedMaterial)
        {
            var newPaving=Finishes43["terrazzo"];
            var tile=historic.sharedMaterial;
            if(tile.HasProperty("_BaseMap") && newPaving.HasProperty("_BaseMap"))
            {
                newPaving.SetTexture("_BaseMap",tile.GetTexture("_BaseMap"));
                newPaving.SetTextureScale("_BaseMap",new Vector2(1.08f,1.08f));
            }
            newPaving.color=new Color(.55f,.53f,.485f);
            EditorUtility.SetDirty(newPaving);
        }
        // Match the original caster layout. The new forms may receive light but thin fascia is not an additional shadow source.
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name is "aluminium" or "warmLamp" or "coldLamp"))
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void CloseT3Architecture43(UnityEngine.SceneManagement.Scene scene,Transform root,Transform patch)
    {
        var spines=new BlockMesh43(patch,"Solid plaster infill at the soffit rebates","SchoolSoffitInfill");
        for(int bay=0;bay<6;bay++)
        foreach(float side in new[]{-1f,1f})
            spines.Panel("plaster",new Vector3(side*4.983f,3.833f,bay*9.8f+4.9f),new Vector3(.191f,.655f,9.81f));
        spines.Finish();
        Collision43(patch,"center soffit over circulation",new Vector3(0,4.18f,29.4f),new Vector3(10.0f,.16f,58.79f));
        foreach(float side in new[]{-1f,1f})
            Collision43(patch,"edge soffit over circulation",new Vector3(side*5.96f,3.402f,29.40f),new Vector3(2.06f,.21f,58.79f));
        foreach(var old in All<Transform>(scene).Where(t=>t.name=="V43 floor plates"))
            foreach(var renderer in old.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled=false;
        foreach(var lamp in patch.parent.GetComponentsInChildren<Light>(true)
            .Where(l=>l.name.StartsWith("T3 occupied fluorescent bank",StringComparison.Ordinal)))
            lamp.intensity=6.5f;
        foreach(var mark in All<TextMesh>(scene).Where(t=>!t.transform.IsChildOf(root) && t.text.StartsWith("SẢNH THOÁT T3")))
        {
            if(mark.TryGetComponent(out MeshRenderer renderer))renderer.enabled=false;
            foreach(var panel in mark.transform.parent.GetComponentsInChildren<Renderer>(true).Where(r=>r!=renderer && r.name.Contains("Backing")))
                panel.enabled=false;
        }
        var film=All<MidnightCinematic>(scene).Single();
        foreach(var mark in film.campusSet.GetComponentsInChildren<TextMesh>(true).Where(t=>
            !t.transform.name.Contains("Legible") &&
            (t.text.Contains("NHÀ XE SINH VIÊN")||t.text.StartsWith("TÒA NHÀ T3"))))
            if(mark.TryGetComponent(out MeshRenderer renderer))renderer.enabled=false;

        // The climb retains the original rails, but the apparition crosses the landing rather than floating over the flight.
        var beat=All<MidnightEvent>(scene).FirstOrDefault(item=>item.eventIndex==6 && item.apparition && item.shadowEnd);
        if(beat)
        {
            beat.apparition.transform.SetPositionAndRotation(new Vector3(-38.7f,10.86f,87.77f),Quaternion.Euler(0,90,0));
            beat.shadowEnd.position=new Vector3(-35.16f,10.86f,87.77f);
            beat.movement=ApparitionMovement.Shadow;
            var config=new SerializedObject(beat);
            config.FindProperty("groundedApparition").boolValue=true;
            config.FindProperty("apparitionTravel").floatValue=.61f;
            config.FindProperty("apparitionHold").floatValue=.07f;
            config.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
