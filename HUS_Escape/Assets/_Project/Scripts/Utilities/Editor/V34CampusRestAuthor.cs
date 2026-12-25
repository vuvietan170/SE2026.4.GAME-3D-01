using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    public static void ApplyCampusRest()
    {
        RefineOpeningDisplay();
        var campus = EditorSceneManager.OpenScene(Campus);
        var parking = campus.GetRootGameObjects().Single(root => root.name == "V33 • Bãi xe và khu nghỉ").transform;
        var rest = BuildCampusRest(parking);
        var box = rest.GetComponentsInChildren<BoxCollider>().ToArray();
        var path = campus.GetRootGameObjects().Where(root => root.name.StartsWith("Patrol_Waypoint_", StringComparison.Ordinal))
            .OrderBy(root => root.name).Select(root => root.transform.position).ToArray();
        Physics.SyncTransforms();
        for (int i = 0; i < path.Length; i++)
            for (int sample = 0; sample <= 20; sample++)
                if (box.Any(part => part.bounds.SqrDistance(Vector3.Lerp(path[i], path[(i + 1) % path.Length], sample / 20f)) < .6f * .6f))
                    throw new InvalidDataException("The covered rest area intersects the existing patrol path.");
        if (path.Length < 2) throw new InvalidDataException("Cannot verify the patrol route.");
        var args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-hus-campus-rest-evidence");
        if (output >= 0 && output + 1 < args.Length)
        {
            var camera = new GameObject("Campus rest preview").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(13.8f, 1.68f, 32.3f),
                Quaternion.LookRotation(new Vector3(18, 1.35f, 36) - new Vector3(13.8f, 1.68f, 32.3f)));
            try { Capture(camera, args[output + 1]); }
            finally { Object.DestroyImmediate(camera.gameObject); }
        }
        if (!EditorSceneManager.SaveScene(campus)) throw new IOException("Cannot save Campus rest area.");

        var floor = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var film = floor.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var copy = film.campusSet.GetComponentsInChildren<Transform>(true)
            .Single(root => root.name.StartsWith("V33 • Bãi xe và khu nghỉ", StringComparison.Ordinal));
        var stage = BuildCampusRest(copy);
        foreach (var collider in stage.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        if (!EditorSceneManager.SaveScene(floor)) throw new IOException("Cannot save the matching daylight set.");
        Debug.Log($"[V34 Campus] Covered seating, two outside approaches, {box.Length} support colliders checked against {path.Length} patrol positions.");
    }

    private static Transform BuildCampusRest(Transform parking)
    {
        var rest = parking.Find("Góc nghỉ sinh viên");
        if (!rest || rest.Find("V34 • Khu nghỉ có mái")) throw new InvalidDataException("Cannot locate the original open seating.");
        var reference = parking.Find("Nhà xe sinh viên").GetComponentInChildren<MeshRenderer>(true);
        var build = new GameObject("V34 • Khu nghỉ có mái").transform;
        build.SetParent(rest, false);
        var canopy = Object.Instantiate(reference.GetComponent<MeshFilter>().gameObject, build);
        canopy.name = "Mái che lối nghỉ";
        canopy.transform.localScale = reference.transform.lossyScale;
        canopy.transform.localRotation = reference.transform.rotation;
        var appearance = canopy.GetComponent<MeshRenderer>();
        var size = appearance.bounds.size;
        canopy.transform.localScale = Vector3.Scale(canopy.transform.localScale,
            new Vector3(4.9f / size.x, 2.45f / size.y, 3.55f / size.z));
        Vector3 origin = rest.Find("Sân khu nghỉ").position;
        canopy.transform.position += origin + new Vector3(0, 1.225f, .08f) - appearance.bounds.center;
        var table = rest.Find("Bàn khu nghỉ");
        if (table) table.gameObject.SetActive(false);
        V22T3Environment.LoadPrefabs();
        for (int side = -1; side <= 1; side += 2)
        {
            var center = origin + new Vector3(side * 1.07f, .368f, 0);
            V22T3Environment.Mount("TeacherDesk", build, "Bàn sinh viên", center,
                new Vector3(1.12f, .74f, .58f), Quaternion.Euler(0, 90, 0));
            BoxAt(build, "Va chạm bàn", center, new Vector3(.58f, .74f, 1.12f));
            foreach (int front in new[] { -1, 1 })
                V22T3Environment.Mount("StudentChair", build, "Ghế sinh viên",
                    origin + new Vector3(side * 1.07f, .39f, front * .80f),
                    new Vector3(.43f, .78f, .44f), Quaternion.Euler(0, front < 0 ? 180 : 0, 0));
        }
        foreach (Transform child in rest)
            if (child.name.StartsWith("Ghế khu nghỉ", StringComparison.Ordinal)) child.gameObject.SetActive(false);
        foreach (int x in new[] { -1, 1 })
        {
            Vector3 corner = appearance.bounds.center + new Vector3(x * 2.27f, -.23f, 1.51f);
            BoxAt(build, "Va chạm trụ mái", corner, new Vector3(.16f, 2.02f, .16f));
        }
        var sign = rest.GetComponentInChildren<TextMesh>(true);
        if (sign)
        {
            sign.text = "KHU NGHỈ SINH VIÊN";
            sign.transform.position = origin + new Vector3(0, 2.08f, -1.82f);
        }
        return build;
    }

    private static void BoxAt(Transform parent, string label, Vector3 position, Vector3 size)
    {
        var box = new GameObject(label).AddComponent<BoxCollider>();
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.size = size;
    }
}
