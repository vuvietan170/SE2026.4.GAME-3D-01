using System;
using System.Linq;
using System.IO;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class V38Production
{
    // The first Windows review exposed clipped shadows in the LAB and courtyard.
    private static void RefineReadability445()
    {
        foreach(var area in Areas.Append("MainMenu"))
        {
            var scene = area=="MainMenu" ? EditorSceneManager.OpenScene(Scenes+"MainMenu/MainMenu.unity") : Open(area);
            var root=scene.GetRootGameObjects().Single(go=>go.name==GraphicsRoot445).transform;
            if(root.Find("Readability and shadow budget"))continue;
            var saved=Snapshot(scene);
            var beats=HorrorBinding445(scene);
            var effects=root.GetComponent<V445Atmosphere>();
            var finish=Group(root,"Readability and shadow budget");
            var profile=effects.grading.sharedProfile;
            Grade(profile,area=="Campus" ? .38f : area=="TrainingOffice" ? .32f : area=="MainMenu" ? .04f : .28f);
            if (effects.cinematicLook)
                Grade(effects.cinematicLook.sharedProfile,.09f,false);
            if (area=="Floor01")
            {
                RenderSettings.ambientLight=new Color(.172f,.193f,.229f);
                var grade=All<Volume>(scene).FirstOrDefault(v=>v.name=="LAB · ánh sáng sau ca học");
                if(grade && grade.sharedProfile)
                {
                    // Preserve the cinematic's own reference to this zone and blend schedule.
                    var path=Graphics445+"Bound LAB grade.asset";
                    var lab=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
                    if(!lab)
                    {
                        lab=ScriptableObject.CreateInstance<VolumeProfile>();
                        AssetDatabase.CreateAsset(lab,path);
                        foreach(var layer in grade.sharedProfile.components)
                        {
                            var copy=UnityEngine.Object.Instantiate(layer);
                            lab.components.Add(copy);
                            AssetDatabase.AddObjectToAsset(copy,lab);
                        }
                    }
                    grade.sharedProfile=lab;
                    Grade(lab,.36f);
                }
                Palette445(finish,"LAB fluorescent bounce near the door",new Vector3(11.65f,3.86f,52.19f),
                    new Vector3(11.95f,.36f,53.86f),Tube445,2.12f,5.6f,83);
                Palette445(finish,"LAB rear fixtures over workstation aisles",new Vector3(16.87f,4.09f,54.8f),
                    new Vector3(16.4f,.41f,54.5f),Tube445,1.83f,5.65f,76);
                Palette445(finish,"Cool bounce on the lower landing",new Vector3(-4.65f,3.71f,57.82f),
                    new Vector3(-4.1f,.08f,58.2f),Moon445,1.18f,4.1f,76);
            }
            else if(area=="Campus")
            {
                effects.grading.priority=14;
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.23f,.29f,.40f);
                RenderSettings.ambientEquatorColor=new Color(.16f,.20f,.26f);
                RenderSettings.ambientGroundColor=new Color(.09f,.12f,.17f);
                var main=All<Light>(scene).FirstOrDefault(l=>l.enabled && l.type==LightType.Directional && l.gameObject.activeInHierarchy);
                if(main){main.color=Moon445; main.intensity=Mathf.Max(main.intensity,.51f);}
                else
                {
                    var moon=Group(finish,"Diffuse late-night skylight").gameObject.AddComponent<Light>();
                    moon.type=LightType.Directional;
                    moon.transform.rotation=Quaternion.Euler(31,-47,0);
                    moon.color=Moon445; moon.intensity=.32f; moon.shadows=LightShadows.None;
                }
                Palette445(finish,"Sodium bounce by the north pavement",new Vector3(-7.65f,4.1f,56.63f),
                    new Vector3(-4.2f,.14f,56.1f),Sodium445,1.55f,7.6f,65);
            }
            else if(area=="TrainingOffice")
            {
                effects.grading.priority=14;
                RenderSettings.ambientLight=new Color(.169f,.182f,.206f);
                Palette445(finish,"Entry ceiling wash over waiting area",new Vector3(1.96f,3.66f,9.19f),
                    new Vector3(2.92f,.26f,9.71f),Tube445,1.65f,5.6f,80);
            }
            foreach(var light in All<Light>(scene).Where(l=>l.gameObject.activeInHierarchy && l.enabled &&
                     l.shadows!=LightShadows.None && (l.type==LightType.Spot || l.type==LightType.Point) &&
                     l.lightmapBakeType!=LightmapBakeType.Baked))
            {
                var shadows=new SerializedObject(light.GetUniversalAdditionalLightData());
                var tier=shadows.FindProperty("m_AdditionalLightsShadowResolutionTier");
                if(tier==null || tier.intValue<=1)continue;
                tier.intValue=light.type==LightType.Point ? 0 : 1;
                shadows.ApplyModifiedPropertiesWithoutUndo();
            }
            RequireSame445(scene,saved,beats);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        }
    }

    private static void Grade(VolumeProfile profile,float exposure,bool liftShadows=true)
    {
        if (profile.TryGet<ColorAdjustments>(out var color))
        {
            color.postExposure.Override(exposure);
            color.contrast.Override(liftShadows ? 6f : 3f);
            EditorUtility.SetDirty(color);
        }
        if (profile.TryGet<Tonemapping>(out var tone))
        {
            tone.mode.Override(TonemappingMode.Neutral);
            EditorUtility.SetDirty(tone);
        }
        if(liftShadows)
        {
            if(!profile.TryGet<LiftGammaGain>(out var film))
            {
                film=profile.Add<LiftGammaGain>();
                AssetDatabase.AddObjectToAsset(film,profile);
            }
            film.lift.Override(new Vector4(1,1,1,.0048f));
            film.gamma.Override(new Vector4(1,1,1,.052f));
            EditorUtility.SetDirty(film);
        }
        EditorUtility.SetDirty(profile);
    }
}
