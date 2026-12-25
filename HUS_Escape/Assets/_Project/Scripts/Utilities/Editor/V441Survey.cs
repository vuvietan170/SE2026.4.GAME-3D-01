using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class V441Survey
{
    public static void Run()
    {
        var dest = Environment.GetEnvironmentVariable("HUS_V441_EVIDENCE");
        foreach (var name in new[] { "Floor01", "Campus", "TrainingOffice" })
        {
            var asset = AssetDatabase.FindAssets(name + "_Prototype t:Scene", new[] { "Assets/_Project/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => p.EndsWith("/" + name + "_Prototype.unity"));
            var scene = EditorSceneManager.OpenScene(asset);
            using var output = new StreamWriter(Path.Combine(dest, name + "-survey.tsv"));
            output.WriteLine("type\tpath\tx\ty\tz\tsx\tsy\tsz\tinfo");
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                    if (r.enabled)
                        Write(output, "R", r.transform, r.bounds, string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "")));
                foreach (var c in root.GetComponentsInChildren<Collider>())
                    if (c.enabled)
                        Write(output, c.isTrigger ? "T" : "C", c.transform, c.bounds, c.GetType().Name);
                foreach (var l in root.GetComponentsInChildren<Light>())
                    if (l.enabled)
                        Write(output, "L", l.transform, new Bounds(l.transform.position, new Vector3(l.range, l.intensity, l.spotAngle)), l.type + "/" + l.shadows);
            }
        }
    }

    private static void Write(StreamWriter output, string type, Transform obj, Bounds bounds, string info)
    {
        var path = obj.name;
        for (var parent = obj.parent; parent; parent = parent.parent) path = parent.name + "/" + path;
        var p = bounds.center;
        var s = bounds.size;
        output.WriteLine(FormattableString.Invariant($"{type}\t{path}\t{p.x:F3}\t{p.y:F3}\t{p.z:F3}\t{s.x:F3}\t{s.y:F3}\t{s.z:F3}\t{info}"));
    }
}
