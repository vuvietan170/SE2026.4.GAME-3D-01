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
    public static void FinishAndBuildGraphics445()
    {
        if (!QualitySettings.names.SequenceEqual(new[]{"Low","Medium","High","Ultra"}))
            throw new InvalidDataException("Four desktop quality levels were not loaded.");
        foreach(var (name,scale) in QualitySettings.names.Zip(new[]{.75f,.88f,1f,1f},(n,s)=>(n,s)))
        {
            var pipeline = name=="High"
                ? AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset")
                : AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(Graphics445+"URP "+name+".asset");
            if (!pipeline || Mathf.Abs(pipeline.renderScale-scale)>.005f)
                throw new InvalidDataException("Quality preset has no matching render budget: "+name);
            Debug.Log($"[V44.5 quality] {name}: scale={pipeline.renderScale}; shadows={pipeline.shadowDistance}; SRP Batcher={pipeline.useSRPBatcher}");
        }
        var reflection=AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/_Project/Art/V44_1B/LightingSample/A101 Lighting Sample/ReflectionProbe-0.exr");
        foreach(var area in Areas)
        {
            var scene=Open(area);
            var root=scene.GetRootGameObjects().Single(t=>t.name==GraphicsRoot445).transform;
            if(root.Find("Fitted finish and reflected light"))continue;
            var snapshot=Snapshot(scene);
            var beats=HorrorBinding445(scene);
            var art=Group(root,"Fitted finish and reflected light");
            var profile=root.GetComponent<V445Atmosphere>();
            var leaves=Texture445("Window and leaves.png");
            var leafLights=root.GetComponentsInChildren<Light>(true).Where(l=>l.cookie==leaves).ToArray();
            profile.leafProjectors=leafLights;
            if (area=="Floor01")
            {
                if(reflection)
                {
                    Reflection445(art,"A101 glass and tiles",new Vector3(15.2f,1.94f,17.28f),new Vector3(14.7f,4.2f,12.3f),reflection,.35f);
                    Reflection445(art,"LAB glass and equipment",new Vector3(15.1f,2.02f,53.04f),new Vector3(14.75f,4.6f,12.8f),reflection,.23f);
                }
                var b=All<BoxCollider>(scene).Where(c=>c.enabled && c.gameObject.activeInHierarchy && c.bounds.max.y is > .69f and < .85f)
                    .Where(c=>c.bounds.center.x is > 12f and < 21f && c.bounds.center.z is > 30f and < 41f)
                    .Where(c=>c.name.Contains("desk",StringComparison.OrdinalIgnoreCase) || c.name.Contains("bàn",StringComparison.OrdinalIgnoreCase))
                    .OrderBy(c=>c.bounds.center.z).Select(c=>c.bounds).Take(3).ToArray();
                for(int i=0;i<b.Length;i++)
                {
                    var p=new Vector3(b[i].center.x+.14f,b[i].max.y+.019f,b[i].center.z+.04f);
                    SchoolMesh43("Paper",art,"Phiếu thực hành đặt trên bàn",p,new Vector3(.20f,.018f,.26f),Quaternion.Euler(0,17*i,0));
                }
            }
            else if(area=="TrainingOffice" && reflection)
                Reflection445(art,"Registry glazing and polished floor",new Vector3(0,1.79f,13.52f),new Vector3(14.0f,4.4f,12.9f),reflection,.22f);
            RequireSame445(scene,snapshot,beats);
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        }
        RefineReadability445();
        AssetDatabase.SaveAssets();
        V21T3Refinement.BuildExistingScene();
    }

    private static void Reflection445(Transform root,string label,Vector3 point,Vector3 size,Cubemap captured,float power)
    {
        var holder=Group(root,label);
        holder.position=point;
        var reflection=holder.gameObject.AddComponent<ReflectionProbe>();
        reflection.mode=ReflectionProbeMode.Custom;
        reflection.customBakedTexture=captured;
        reflection.size=size;
        reflection.intensity=power;
        reflection.boxProjection=true;
        reflection.blendDistance=1.12f;
    }
}
