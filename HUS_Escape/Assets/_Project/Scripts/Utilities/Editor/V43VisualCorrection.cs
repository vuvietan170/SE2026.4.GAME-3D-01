using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void CorrectV43()
    {
        V22T3Environment.LoadPrefabs();
        FinishGlazing43();
        foreach (string area in new[]{"Floor01","Campus","TrainingOffice"})
        {
            var scene = Open(area);
            var root = scene.GetRootGameObjects().Single(go=>go.name=="V43 lighting and staging").transform;
            if (root.Find("V43 reviewed scene corrections")) continue;
            var initial = Protected43(scene);
            var corrections = Group(root,"V43 reviewed scene corrections");
            foreach (var light in All<Light>(scene).Where(l=>l.type!=LightType.Directional))
            {
                var data = new SerializedObject(light.GetUniversalAdditionalLightData());
                data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            switch(area)
            {
                case "Floor01":
                    var film = All<MidnightCinematic>(scene).Single();
                    var daylight = film.campusSet.GetComponentsInChildren<Light>(true);
                    foreach (var light in daylight.Where(l=>l.type!=LightType.Directional))
                        light.shadows=LightShadows.None;
                    Debug.Log($"[V43] Cinematic light set bound: {daylight.Length}.");
                    FinishLab43(scene,corrections);
                    break;
                case "Campus":
                    FinishNightCampus43(scene,corrections);
                    break;
                default:
                    FinishServiceArea43(scene,corrections);
                    break;
            }
            if(!initial.SequenceEqual(Protected43(scene))) throw new IOException("Gameplay transform changed in "+scene.name);
            ValidateScripts(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
    }

    private static Material Glazing43(bool pane)
    {
        var finish=Finish40Material(pane?"V43 dusty blue window glazing":"V43 oxide aluminium",
            pane?new Color(.074f,.12f,.158f):new Color(.190f,.223f,.226f),pane?.72f:.37f,pane?.08f:.49f);
        return finish;
    }

    private static void FinishGlazing43()
    {
        const string path="Assets/_Project/Art/V40/V43CampusElevations.prefab";
        var windowFrame=Glazing43(false);
        var windowPane=Glazing43(true);
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach(var item in root.transform.Cast<Transform>().Where(t=>t.name=="Aluminium window bay"))
                foreach(var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var source=renderer.sharedMaterials;
                    bool glazing=renderer.name.Contains("Glass",StringComparison.OrdinalIgnoreCase);
                    renderer.sharedMaterials=source.Select(m=>glazing || (m && m.name.IndexOf("glass",StringComparison.OrdinalIgnoreCase)>=0)
                        ?windowPane:windowFrame).ToArray();
                }
            foreach(var item in root.transform.Cast<Transform>().Where(t=>t.name=="Recessed facade window liner"))
                foreach(var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>windowPane).ToArray();
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void FinishNightCampus43(Scene scene, Transform root)
    {
        var night = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/Moonlit sky.mat");
        const string path="Assets/_Project/Art/V40/V43 Campus after midnight.mat";
        if (night)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!sky)
            {
                sky = new Material(night);
                AssetDatabase.CreateAsset(sky,path);
            }
            sky.SetFloat("_Exposure", .058f);
            RenderSettings.skybox=sky;
        }
        RenderSettings.ambientLight = new Color(.067f,.086f,.125f);
        RenderSettings.fogColor = new Color(.040f,.052f,.075f);
        RenderSettings.fogDensity = .0059f;
        RenderSettings.reflectionIntensity=.24f;
        foreach(var light in All<Light>(scene).Where(l=>l.type==LightType.Directional))
        {
            light.intensity=.31f;
            light.color=new Color(.72f,.81f,1f);
            light.shadowStrength=.71f;
        }

        var windowFrame=Glazing43(false);
        var windowPane=Glazing43(true);
        foreach(var visual in All<Transform>(scene).Where(t=>t.name=="Aluminium window bay" || t.name=="Recessed facade window liner"))
            foreach(var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool liner=visual.name=="Recessed facade window liner";
                renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>liner || renderer.name.Contains("Glass",StringComparison.OrdinalIgnoreCase) ||
                        (m && m.name.Contains("glass",StringComparison.OrdinalIgnoreCase)) ? windowPane:windowFrame).ToArray();
            }

        foreach(var pathRenderer in All<MeshRenderer>(scene).Where(r=>r.name is "Office_EntryPath" or "Central_Walkway"))
        {
            var span=pathRenderer.bounds;
            bool longitudinal=span.size.z>span.size.x;
            var direction=longitudinal?Vector3.right:Vector3.forward;
            float extent=longitudinal?span.extents.x:span.extents.z;
            float length=longitudinal?span.size.z:span.size.x;
            if(length<2.7f)continue;
            var kerbs=Group(root,"Campus edge stones under the existing pedestrian paths");
            var finish=Finish40Material("V43 weathered stone curb",new Color(.27f,.29f,.275f),.21f,0f);
            foreach(float side in new[]{-1f,1f})
            {
                var at=span.center+direction*(side*(extent-.041f));
                at.y=span.max.y+.004f;
                Coat40(Mount("WallHalfPanel",kerbs,"Granite edging flush with paving",at,
                    new Vector3(length-.25f,.018f,.14f),longitudinal?Side:Quaternion.identity),finish);
            }
        }
    }

    private static void FinishLab43(Scene scene, Transform root)
    {
        var raisedFloor = All<MeshRenderer>(scene).SingleOrDefault(r=>r.name=="LAB_Floor");
        if (raisedFloor)
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V7/Worn terrazzo tiled 8x7.mat");
            if (source)
                raisedFloor.sharedMaterials = raisedFloor.sharedMaterials.Select(_=>source).ToArray();
        }
        var film = All<MidnightCinematic>(scene).Single();
        if(film.labKey) film.labKey.colorTemperature=4250;
        var dark = Finish40Material("V43 lab screen sleep",new Color(.085f,.120f,.136f),.65f,.03f);
        var amber = Finish40Material("V43 lab monitor status",new Color(.20f,.28f,.25f),.38f,.05f);
        amber.EnableKeyword("_EMISSION");
        amber.SetColor("_EmissionColor",new Color(.027f,.059f,.038f));
        int screenIndex=0;
        foreach(var screen in All<MeshRenderer>(scene).Where(r=>r.name=="Mặt màn hình" && r.enabled && r.gameObject.activeInHierarchy))
        {
            var b=screen.bounds;
            if(b.center.z is < 46.5f or > 59f || b.center.y is < .85f or > 1.52f)continue;
            var mats = screenIndex++ % 4 == 0 ? amber : dark;
            screen.sharedMaterials=screen.sharedMaterials.Select(_=>mats).ToArray();
        }
        Debug.Log($"[V43] LAB standby profiles on {screenIndex} stations.");
    }

    private static void FinishServiceArea43(Scene scene, Transform root)
    {
        var wall=All<MeshRenderer>(scene).Single(r=>r.name=="Office_BackWall").bounds;
        var desk=All<MeshRenderer>(scene).Single(r=>r.name=="Reception_Counter").bounds;
        var sill = Finish40Material("V43 registry warm grey laminate",new Color(.36f,.341f,.27f),.30f,0f);
        var brow = Group(root,"Reception acoustical screen and form station");
        float z = wall.min.z-.57f;
        float x = Mathf.Clamp(desk.center.x+.68f,wall.min.x+1.3f,wall.max.x-1.3f);
        Coat40(Mount("WallHalfPanel",brow,"Protected runner on top of registry files",
            new Vector3(x,2.03f,z),new Vector3(4.48f,.072f,.74f),Quaternion.identity),sill);
        Mount("CorkBoard",brow,"Registry queue hours and department map",
            new Vector3(wall.max.x-2f,1.62f,wall.min.z-.082f),new Vector3(1.19f,.76f,.067f),Quaternion.identity);
        Light fill=All<Light>(scene).FirstOrDefault(l=>l.name=="Reception islands at night");
        if(fill)fill.intensity=1.6f;
    }
}
