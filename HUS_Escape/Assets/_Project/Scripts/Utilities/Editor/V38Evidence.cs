using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static partial class V38Production
{
    public static void AuthorAndCapture()
    {
        string output = EvidencePath();
        CaptureViews(output, "V37");
        InspectStudentCandidates();
        Author();
        CaptureViews(output, "V38");
    }

    public static void CaptureAfter() => CaptureViews(EvidencePath(), "V38");

    private static string EvidencePath()
    {
        var args = Environment.GetCommandLineArgs();
        int start = Array.IndexOf(args, "-hus-v38-evidence");
        if (start < 0 || start + 1 == args.Length) throw new ArgumentException("Missing -hus-v38-evidence.");
        string output = Path.GetFullPath(args[start + 1]);
        Directory.CreateDirectory(output);
        return output;
    }

    private static void InspectStudentCandidates()
    {
        const string root = "Assets/ThirdParty/WorldV27/AvatarReview/";
        foreach (var name in new[] { "Asian_M_2_Casual", "Asian_M_2_Util" })
        {
            string path = root + name + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().SingleOrDefault();
            Debug.Log($"[V38 candidate] {name}: importer={importer?.animationType}, humanoid={avatar?.isHuman}, valid={avatar?.isValid}");
        }
    }

    private static void CaptureViews(string output, string version)
    {
        Open("Floor01");
        SaveCamera(output, version + "_LAB", new Vector3(9.05f, 1.81f, 49.9f), new Vector3(19f, 1.9f, 55.4f), 62);
        SaveCamera(output, version + "_Hall", new Vector3(-1.9f, 1.79f, 41.6f), new Vector3(-1.55f, 2.28f, 59), 65);
        SaveCamera(output, version + "_Stairs", new Vector3(-7.8f, 3.10f, 67.2f), new Vector3(-15.3f, 6.89f, 67f), 67);
        Open("Campus");
        SaveCamera(output, version + "_Campus", new Vector3(11.85f, 2.3f, 15.1f), new Vector3(0, 3.0f, .45f), 61);
        Open("TrainingOffice");
        SaveCamera(output, version + "_Office", new Vector3(4.4f, 1.86f, 8.3f), new Vector3(-3.0f, 1.69f, 15.5f), 64);
    }

    private static void SaveCamera(string output, string name, Vector3 position, Vector3 focus, float fov)
    {
        var camera = new GameObject("V38 evidence camera").AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        camera.fieldOfView = fov;
        camera.allowHDR = true;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        var buffer = RenderTexture.GetTemporary(1080, 608, 24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
        try
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = buffer };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else
            {
                camera.targetTexture = buffer;
                camera.Render();
            }
            RenderTexture.active = buffer;
            pixels.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".jpg"), pixels.EncodeToJPG(90));
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(buffer);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
