using System;
using HUSEscape.World;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class V38Production
{
    private readonly struct EnvironmentShot
    {
        internal readonly string Name;
        internal readonly Vector3 Eye, Subject;
        internal readonly float Fov;

        internal EnvironmentShot(string name, float x,float y,float z,float a,float b,float c,float fov=61)
        { Name=name; Eye=new Vector3(x,y,z); Subject=new Vector3(a,b,c); Fov=fov; }
    }

    private static readonly EnvironmentShot[] T3Photographs =
    {
        new("01-T3-entry",1.2f,1.76f,4f,0,1.42f,24),
        new("02-T3-duty",-.7f,1.63f,9.20f,-5.65f,1.12f,11.65f,55),
        new("03-T3-lab-junction",1.25f,1.77f,49,-2,1.45f,38),
        new("04-T3-window",-4.30f,1.64f,20.55f,-6.76f,1.71f,22.10f,52),
        new("05-A101-wide",10.1f,2.03f,22.43f,17,1.07f,15.65f),
        new("06-A101-board",16.7f,1.66f,15f,16.5f,1.76f,10.42f,51),
        new("07-A101-row",14.7f,1.32f,19.9f,12.8f,.67f,17.85f,48),
        new("08-A102-wide",10.75f,1.94f,39.85f,17.1f,1.15f,34.6f),
        new("09-A102-wall",15.41f,1.69f,38.71f,19.13f,1.67f,41.7f,57),
        new("10-A102-furniture",15.05f,1.52f,36.75f,17.1f,.73f,36.8f,50),
        new("11-LAB-wide",9.65f,1.86f,55.4f,17.35f,1.1f,51.33f),
        new("12-LAB-row",12.15f,1.69f,53.39f,18.75f,.96f,55.45f,56),
        new("13-LAB-workstation",18.72f,1.41f,51.67f,18.4f,.92f,50.15f,50),
        new("14-LAB-network",20.3f,1.62f,57.51f,22.02f,1.15f,59.32f,54),
        new("15-Stair12-up",-5.3f,1.87f,67f,-13.65f,4.9f,67.05f),
        new("16-Stair12-down",-16.5f,7.01f,66.55f,-7.8f,1.45f,67.0f),
        new("17-Stair23-up",-36.84f,7.35f,76.5f,-37,10.4f,85.7f),
        new("18-Stair23-down",-37.25f,12.34f,87.20f,-37.0f,7.7f,79.5f),
        new("19-Guard-wide",-22.79f,7.1f,71.65f,-27.28f,6.45f,74.65f),
        new("20-Guard-desk",-24.9f,6.98f,73.32f,-26.35f,6.32f,75.17f,52),
        new("21-Guard-panel",-23.13f,7.08f,72.04f,-24.4f,6.69f,73.76f,50),
        new("22-Technical-racks",-38.84f,12.48f,92.39f,-40.48f,12f,94.2f,58),
        new("23-Technical-trench",-36.49f,12.64f,91.05f,-33.64f,11.31f,91.1f,58),
        new("24-Technical-entry",-36.44f,12.5f,88.55f,-37,11.62f,94f),
    };

    private static readonly EnvironmentShot[] CampusPhotographs =
    {
        new("25-Campus-centre",-3.91f,2.28f,20f,3.5f,2.7f,49.0f,64),
        new("26-Campus-T3",5.71f,1.86f,14f,0,4.65f,0.55f),
        new("27-Campus-office",10.54f,1.75f,45.70f,16,2.93f,53.16f,61),
        new("28-Campus-gate",-9.7f,1.76f,56.95f,-13.7f,1.94f,62.07f),
        new("29-Parking-canopy",4.7f,1.62f,31.1f,8.1f,1.59f,37.55f,62),
        new("30-Parking-scooters",10.24f,1.6f,34.75f,10.57f,.82f,37.39f,54),
        new("31-Canteen-service",19.19f,1.63f,32.99f,20.12f,1.44f,36.31f,62),
        new("32-Canteen-dining",22.63f,1.71f,39.13f,23.33f,1.13f,42.89f,65),
        new("33-Canteen-return",24.07f,1.78f,40.89f,21.95f,1.21f,42.89f,58),
    };

    private static readonly EnvironmentShot[] OfficePhotographs =
    {
        new("34-Office-wide",.08f,1.84f,4.27f,-2.3f,1.42f,12.2f),
        new("35-Office-counter",-2.33f,1.74f,8.41f,-3.05f,1.65f,11.40f,55),
        new("36-Office-waiting",2.19f,1.81f,7.53f,6.03f,1.25f,13.22f,58),
        new("37-Office-employees",1.18f,1.79f,14.94f,-3.95f,1.20f,19.7f),
        new("38-Office-forms",4.91f,1.59f,15.34f,6.74f,1.05f,17.10f,51),
    };

    public static void Photograph441B()
    {
        string path=Environment.GetEnvironmentVariable("HUS_441B_PHOTOS");
        if(string.IsNullOrWhiteSpace(path))throw new IOException("Photo output missing.");
        Directory.CreateDirectory(path);
        using var manifest=new StreamWriter(Path.Combine(path,"CameraManifest.tsv"));
        manifest.WriteLine("scene\tmode\tfile\teye\tlook\tfov\twidth\theight");
        var floor=Open("Floor01");
        Capture441B(floor,T3Photographs,"night",path,manifest);
        var campus=Open("Campus");
        Capture441B(campus,CampusPhotographs,"night",path,manifest);
        var baselineSky=RenderSettings.skybox;
        var baselineAmbient=RenderSettings.ambientMode;
        var color=RenderSettings.ambientLight;
        var fog=RenderSettings.fog;
        var oldSun=RenderSettings.sun;
        var lights=All<Light>(campus).Where(l=>l.enabled).ToArray();
        foreach(var l in lights)l.enabled=false;
        var sun=new GameObject("Photography • matched daylight").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(33f,-112f,0f);
        sun.color=new Color(1f,.89f,.76f);
        sun.intensity=1.32f;
        sun.shadows=LightShadows.Soft;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.34f,.40f,.49f);
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Day campus sky.mat");
        RenderSettings.fog=false;
        Capture441B(campus,CampusPhotographs.Take(3),"day",path,manifest);
        Object.DestroyImmediate(sun.gameObject);
        foreach(var l in lights)l.enabled=true;
        RenderSettings.sun=oldSun;
        RenderSettings.skybox=baselineSky;
        RenderSettings.ambientMode=baselineAmbient;
        RenderSettings.ambientLight=color;
        RenderSettings.fog=fog;
        var office=Open("TrainingOffice");
        Capture441B(office,OfficePhotographs,"night",path,manifest);
        Debug.Log("[V44.1B camera] 41 photographs exported at 1920x1080 from fixed scene cameras.");
    }

    private static void Capture441B(Scene scene, IEnumerable<EnvironmentShot> shots, string mode,string path,StreamWriter manifest)
    {
        var camera=new GameObject("Environment review • temporary").AddComponent<Camera>();
        camera.clearFlags=skyCamera441B(scene)?CameraClearFlags.Skybox:CameraClearFlags.Color;
        camera.backgroundColor=new Color(.06f,.071f,.089f);
        camera.nearClipPlane=.075f;
        camera.farClipPlane=160f;
        camera.cullingMask=~(1<<5);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var buffer=RenderTexture.GetTemporary(1920,1080,24, RenderTextureFormat.ARGB32);
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        var reviewMaterials = new List<(MeshRenderer renderer, Material previous, Material review)>();
        try
        {
            var template = Resources.Load<Material>("PhysicalScreenText");
            var labels = All<PhysicalScreenText>(scene).Select(p => p.GetComponent<TextMesh>()).ToArray();
            foreach (var label in labels)
                if (label && label.font)
                    label.font.RequestCharactersInTexture(label.text, label.fontSize, label.fontStyle);
            foreach (var label in labels)
            {
                if (!label || !label.font || !template)
                    continue;
                var renderer = label.GetComponent<MeshRenderer>();
                if (!renderer)
                    continue;
                var review = new Material(template) { mainTexture = label.font.material.mainTexture };
                reviewMaterials.Add((renderer, renderer.sharedMaterial, review));
                renderer.sharedMaterial = review;
            }
            camera.targetTexture=buffer;
            foreach(var shot in shots)
            {
                camera.transform.SetPositionAndRotation(shot.Eye,Quaternion.LookRotation(shot.Subject-shot.Eye));
                camera.fieldOfView=shot.Fov;
                camera.Render();
                RenderTexture.active=buffer;
                pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);
                pixels.Apply();
                var file=shot.Name+"-"+mode+".jpg";
                File.WriteAllBytes(Path.Combine(path,file),pixels.EncodeToJPG(91));
                manifest.WriteLine(FormattableString.Invariant($"{scene.name}\t{mode}\t{file}\t{shot.Eye:F4}\t{shot.Subject:F4}\t{shot.Fov}\t1920\t1080"));
            }
        }
        finally
        {
            foreach (var pair in reviewMaterials)
            {
                pair.renderer.sharedMaterial = pair.previous;
                Object.DestroyImmediate(pair.review);
            }
            camera.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(buffer);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(pixels);
        }
    }

    private static bool skyCamera441B(Scene scene) => scene.name.Contains("Campus",StringComparison.Ordinal) && RenderSettings.skybox;
}


