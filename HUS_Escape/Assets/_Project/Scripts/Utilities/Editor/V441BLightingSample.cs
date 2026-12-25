using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class V38Production
{
    public static void LightingSample441B()
    {
        Prepare441B();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        const string folder=BArt+"/LightingSample";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(BArt,"LightingSample");
        string path=Environment.GetEnvironmentVariable("HUS_441B_EVIDENCE");
        var room=new GameObject("A101 · đại diện thử GI").transform;
        var material=new BlockMesh43(room,"Vật liệu lớp học","bake-room",folder);
        material.Panel("ClassCeramic",new Vector3(0,-.08f,2.0f),new Vector3(7f,.15f,7f));
        material.Panel("Plaster001",new Vector3(0,1.66f,5.47f),new Vector3(7f,3.32f,.15f));
        material.Panel("CladdingSage",new Vector3(-3.48f,1.66f,2f),new Vector3(.15f,3.32f,7f));
        material.Panel("Plaster001",new Vector3(0,3.26f,2f),new Vector3(7f,.14f,7f));
        material.Panel("darkgreen",new Vector3(0,1.74f,5.34f),new Vector3(3.35f,1.17f,.08f));
        material.Finish();
        Part441B(room,"LectureBench","Bàn thật trong thử GI",new Vector3(.65f,0,2.76f));
        int uvIndex=0;
        foreach(var r in room.GetComponentsInChildren<MeshRenderer>())
        {
            var filter=r.GetComponent<MeshFilter>();
            if(!filter||!filter.sharedMesh)continue;
            var flags=GameObjectUtility.GetStaticEditorFlags(r.gameObject);
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,flags|StaticEditorFlags.ContributeGI);
            string uvPath=folder+"/Sample lightmap UV "+uvIndex++ + ".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(uvPath);
            if(!mesh)
            {
                mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
                mesh.name="Secondary UV · "+filter.sharedMesh.name;
                UnwrapParam.SetDefaults(out var unwrap);
                if(!Unwrapping.GenerateSecondaryUVSet(mesh,unwrap))
                    throw new IOException("Could not unwrap "+filter.sharedMesh.name);
                AssetDatabase.CreateAsset(mesh,uvPath);
            }
            filter.sharedMesh=mesh;
            r.receiveGI=ReceiveGI.Lightmaps;
            r.scaleInLightmap=1f;
        }
        var positions=new Vector3[45];
        int index=0;
        foreach(float y in new[]{.4f,1.30f,2.45f})
        foreach(float x in new[]{-2.65f,0,2.65f})
        foreach(float z in new[]{-.6f,.6f,1.8f,3.0f,4.75f})positions[index++]=new Vector3(x,y,z);
        new GameObject("Chùm probe thử ở chiều cao mắt").AddComponent<LightProbeGroup>().probePositions=positions;
        var light=Pool441B(room,"Máng sáng A101",new Vector3(-1.15f,3.12f,1.45f),new Vector3(.25f,.56f,2.8f),new Color(1,.83f,.63f),2.5f,6.7f,86,true);
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.105f,.117f,.124f);
        var settings=new LightingSettings { bakedGI=true,realtimeGI=false,lightmapper=LightingSettings.Lightmapper.ProgressiveCPU,
            mixedBakeMode=MixedLightingMode.IndirectOnly,lightmapResolution=6,lightmapMaxSize=256,
            maxBounces=2,directSampleCount=24,indirectSampleCount=64,environmentSampleCount=32 };
        var prev=AssetDatabase.LoadAssetAtPath<LightingSettings>(folder+"/A101 Representative.lighting");
        if(prev){EditorUtility.CopySerialized(settings,prev);UnityEngine.Object.DestroyImmediate(settings);settings=prev;}
        else AssetDatabase.CreateAsset(settings,folder+"/A101 Representative.lighting");
        Lightmapping.lightingSettings=settings;
        var photos=new[]{new EnvironmentShot("A101-gi-probe",2.61f,1.64f,-.31f,0,1.12f,3.33f)};
        using var manifest=new StreamWriter(Path.Combine(path,"LightingSample.tsv"));
        Capture441B(scene,photos,"realtime",path,manifest);
        light.lightmapBakeType=LightmapBakeType.Mixed;
        EditorSceneManager.SaveScene(scene,folder+"/A101 Lighting Sample.unity");
        var timer=System.Diagnostics.Stopwatch.StartNew();
        bool success=Lightmapping.Bake();
        timer.Stop();
        int probes=LightmapSettings.lightProbes?LightmapSettings.lightProbes.count:0;
        Debug.Log($"[V44.1B bake] success={success}; probes={probes}; lightmaps={LightmapSettings.lightmaps.Length}; seconds={timer.Elapsed.TotalSeconds:F2}");
        if(success && probes>0)
        {
            Capture441B(scene,photos,"mixed",path,manifest);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }
}

