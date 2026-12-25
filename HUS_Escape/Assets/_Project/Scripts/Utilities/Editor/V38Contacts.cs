using System;
using System.Linq;
using UnityEngine;

public static partial class V38Production
{
    public static void InspectContacts()
    {
        foreach (string area in Areas)
        {
            var scene = Open(area);
            foreach (var piece in All<MeshRenderer>(scene).Where(r => r.enabled &&
                     r.gameObject.activeInHierarchy &&
                     (r.name.Contains("glass", StringComparison.OrdinalIgnoreCase) ||
                      r.name.Contains("window", StringComparison.OrdinalIgnoreCase) ||
                      r.name.Contains("CeilingLight", StringComparison.OrdinalIgnoreCase) ||
                      r.name.Contains("máng", StringComparison.OrdinalIgnoreCase))))
            {
                var b = piece.bounds;
                if (area == "Floor01" && (b.center.z < 45 || b.center.z > 61 || b.center.x < 7) ||
                    area == "Campus" && (b.center.z < -1.5f || b.center.z > 2.5f ||
                    Mathf.Abs(b.center.x) > 11)) continue;
                Debug.Log($"[V38 contact] {area} {piece.transform.parent?.name}/{piece.name}: {b.center:F3} {b.size:F3}");
            }
        }
    }
}
