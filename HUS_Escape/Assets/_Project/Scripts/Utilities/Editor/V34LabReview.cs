using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    public static void PreviewLabWorkstations()
    {
        ReviewLabWorkstations(false);
    }

    public static void ApplyLabWorkstations()
    {
        ReviewLabWorkstations(true);
    }

    public static void ReviewLabAndGuard()
    {
        PreviewLabWorkstations();
        PreviewGuardProp();
    }

    public static void ApplyLabAndReviewGuard()
    {
        ApplyLabWorkstations();
        PreviewGuardProp();
    }

    private static void ReviewLabWorkstations(bool save)
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var lab = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == "LAB • Phòng máy");
        var rows = lab.Find("Dãy máy tính và lối đi giữa");
        var stations = rows.Cast<Transform>().Where(row => row.Find("Bàn máy tính")).ToArray();
        if (stations.Length == 0) throw new InvalidDataException("Existing workstation marks were not found.");
        var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV25/ComputerDesk/ComputerDesk.fbx");
        if (!template) throw new FileNotFoundException("Computer Desk asset not found.");
        var point = stations[0].Find("Bàn máy tính").GetComponent<BoxCollider>().bounds.center;
        var camera = new GameObject("LAB layout review").AddComponent<Camera>();
        var eye = point + new Vector3(-1.62f, 1.33f, 2.5f);
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(point - eye));
        camera.fieldOfView = 63;
        var fill = new GameObject("Review window light").AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 9;
        fill.intensity = 3.7f;
        fill.transform.position = point + new Vector3(0, 2.20f, 1.2f);
        Capture(camera, Path.Combine(output, "lab-existing.jpg"));
        foreach (var station in stations)
        {
            var old = station.Find("Bàn máy tính");
            var collider = old.GetComponent<BoxCollider>();
            var bounds = collider.bounds;
            const string label = "V34 • Bàn máy tính lắp theo vị trí hiện có";
            if (station.Find(label)) continue;
            var modeled = V25Environment.Place(template, "ComputerDesk", renderer => renderer.name == "Desk",
                station, label, bounds.center, bounds.size, Quaternion.identity);
            if (modeled.GetComponentsInChildren<Collider>().Length != 0)
                throw new InvalidDataException("A visual workstation introduced an unexpected collider.");
            foreach (var legacy in old.GetComponentsInChildren<Renderer>(true)) legacy.enabled = false;
        }
        Capture(camera, Path.Combine(output, "lab-modeled.jpg"));
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(fill.gameObject);
        if (save && !EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save the LAB workstation art.");
        Debug.Log($"[V34 LAB] Reviewed {stations.Length} desk meshes with their original collider bounds. Save={save}.");
    }
}
