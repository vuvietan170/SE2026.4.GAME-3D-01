using System;
using System.Linq;
using HUSEscape.World;
using UnityEngine;

public static partial class V38Production
{
    public static void SurveyReconstruction43()
    {
        foreach (var area in new[]{"Floor01","Campus","TrainingOffice"})
        {
            var scene=Open(area);
            Debug.Log($"[survey] === {area} ===");
            foreach (var group in scene.GetRootGameObjects())
                Debug.Log($"[survey] root {area}/{group.name} @{group.transform.position:F2} children={group.transform.childCount}");
            var active=All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy);
            foreach (var r in active.Where(r=>
                r.bounds.size.x*r.bounds.size.z>16 && r.bounds.size.y<.65f ||
                r.bounds.size.y>2 && Mathf.Max(r.bounds.size.x,r.bounds.size.z)>6 &&
                    !r.name.Contains("Half") && !r.name.Contains("SM_RSG_WallPanel") ||
                r.name is "Reception_Counter" or "Office_BackWall" or "Waiting_Bench" or "OfficePrinter")
                .OrderBy(r=>r.bounds.center.y).ThenBy(r=>r.name))
                Debug.Log($"[survey] mesh {r.name} ({r.transform.parent?.name}) @{r.bounds.center:F2} size {r.bounds.size:F2}");
            foreach (var group in All<Transform>(scene).Where(t=>t.name.Contains("canteen",StringComparison.OrdinalIgnoreCase)||
                t.name.Contains("nhà xe",StringComparison.OrdinalIgnoreCase)||t.name.Contains("quầy căng tin",StringComparison.OrdinalIgnoreCase)))
                Debug.Log($"[survey] set {group.name} @{group.position:F2}");
            foreach (var light in All<Light>(scene).Where(l=>l.isActiveAndEnabled && l.intensity>3f &&
                (area!="Floor01"||l.transform.position.y>4f&&l.transform.position.y<16.5f)))
                Debug.Log($"[survey] lamp {light.name} {light.type} @{light.transform.position:F2} strength {light.intensity:F2}");
            if(area=="Floor01")
            {
                var film=All<MidnightCinematic>(scene).Single();
                foreach (var child in film.campusSet.Cast<Transform>())
                    Debug.Log($"[survey] film {child.name} @{child.position:F2}");
                Debug.Log($"[survey] work {film.work.position:F2}, chair {film.chair.position:F2}, keyboard {film.keyboard.position:F2}, phone {film.handset.position:F2}");
            }
        }
    }
}
