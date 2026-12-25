using System;
using System.IO;
using System.Linq;
using HUSEscape.UI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class V38Production
{
    public static void Finish44()
    {
        string directory=Art44+"/Maps/Tiles110";
        foreach(var file in Directory.GetFiles(directory,"*.*"))
        {
            var path=file.Replace('\\','/');
            if(AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
            bool normal=path.Contains("NormalGL.");
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal && path.Contains("_Color.");
            importer.maxTextureSize=1024;
            importer.anisoLevel=8;
            importer.SaveAndReimport();
        }
        var paving=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/school-terrazzo.mat");
        if(!paving) throw new FileNotFoundException("V44 floor finish");
        SetMap44(paving,"_BaseMap","Maps/Tiles110/Tiles110_1K-JPG_Color.jpg");
        SetMap44(paving,"_BumpMap","Maps/Tiles110/Tiles110_1K-JPG_NormalGL.jpg");
        SetMap44(paving,"_OcclusionMap","Maps/Tiles110/Tiles110_1K-JPG_AmbientOcclusion.jpg");
        SetMap44(paving,"_MetallicGlossMap","Maps/Tiles110/MetalSmooth.png");
        paving.EnableKeyword("_NORMALMAP");
        paving.EnableKeyword("_OCCLUSIONMAP");
        paving.EnableKeyword("_METALLICSPECGLOSSMAP");
        paving.SetFloat("_BumpScale",.46f);
        paving.SetFloat("_OcclusionStrength",.49f);
        paving.SetFloat("_Smoothness",.34f);
        paving.SetFloat("_Metallic",0);
        paving.color=new Color(.89f,.88f,.83f);
        EditorUtility.SetDirty(paving);
        foreach(string area in new[]{"Floor01","Campus","TrainingOffice"})
        {
            var scene=Open(area);
            var model=scene.GetRootGameObjects().Single(g=>g.name==Root44).transform;
            var before=Snapshot(scene).ToHashSet(StringComparer.Ordinal);

            foreach(var panel in All<GameplayHUDView>(scene))
            {
                var view=new SerializedObject(panel);
                var caption=view.FindProperty("objectiveText").objectReferenceValue as UnityEngine.UI.Text;
                if(caption && caption.transform.parent is RectTransform card)
                {
                    card.localScale=new Vector3(.94f,.91f,1f);
                    caption.resizeTextForBestFit=true;
                    caption.resizeTextMinSize=Mathf.Min(23,caption.fontSize);
                    caption.resizeTextMaxSize=caption.fontSize;
                }
            }

            foreach(var light in All<Light>(scene).Where(l=>l.type==LightType.Point && l.shadows!=LightShadows.None &&
                l.intensity<2f && !l.name.Contains("Flashlight",StringComparison.OrdinalIgnoreCase)))
                light.shadows=LightShadows.None;

            foreach(var bench in All<Transform>(scene).Where(t=>t.name=="Ghế ngoài sân theo mép bồn cây").ToArray())
            {
                foreach(var item in bench.GetComponentsInChildren<MeshRenderer>(true))
                    if(item.name.StartsWith("connector_",StringComparison.OrdinalIgnoreCase))
                        item.enabled=false;
            }

            if(area=="Floor01")
            {
                foreach(var prop in model.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Bàn giảng viên trên bục").ToArray())
                {
                    var part=prop.GetComponentsInChildren<Renderer>().First();
                    var b=part.bounds;
                    foreach(var r in prop.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                    // The lectern is outside the marked pupil aisles and uses an independent collider.
                    Collision43(model,prop.parent.name+" lectern",b.center,b.size-Vector3.one*.018f);
                }
            }
            if(!before.IsSubsetOf(Snapshot(scene)))throw new InvalidDataException("V44 finish modified old bindings in "+area);
            ValidateScripts(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V44 finish] {area}: checked {before.Count} inherited bindings.");
        }
        var staged=PrefabUtility.LoadPrefabContents(Art44+"/Campus fit-out.prefab");
        try
        {
            foreach(var part in staged.GetComponentsInChildren<MeshRenderer>(true))
                if (part.name.StartsWith("connector_",StringComparison.OrdinalIgnoreCase)) part.enabled=false;
            PrefabUtility.SaveAsPrefabAsset(staged,Art44+"/Campus fit-out.prefab");
        }
        finally {PrefabUtility.UnloadPrefabContents(staged);}
        AssetDatabase.SaveAssets();
    }
}

