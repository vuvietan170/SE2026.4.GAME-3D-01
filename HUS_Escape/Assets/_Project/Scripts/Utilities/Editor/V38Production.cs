using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class V38Production
{
    private const string Scenes = "Assets/_Project/Scenes/";
    private static readonly string[] Areas = { "Floor01", "Campus", "TrainingOffice" };

    public static void Inspect()
    {
        foreach (string area in Areas)
        {
            var scene = Open(area);
            foreach (var renderer in All<MeshRenderer>(scene).Where(item => item.enabled && item.gameObject.activeInHierarchy &&
                (item.name.StartsWith("LAB_", StringComparison.Ordinal) || item.name is "Reception_Counter" or "Office_BackWall" or
                "Office_SideWall" or "Office_EntranceWall" or "Waiting_Bench" or "T3_Building" or "Office_Exterior" or
                "Stealth_Cover_Wall" or "North_Fence_Right" or "North_Fence_Left" or "LAB_Desk_Visual" or "Corridor_East_Solid" or
                "Corridor_West_Solid" or "Corridor_Ceiling" or "Teachers_Parking" ||
                item.name.Contains("Stairwell", StringComparison.OrdinalIgnoreCase) ||
                item.name.Contains("Connector", StringComparison.OrdinalIgnoreCase))))
                Debug.Log($"[V38 inspect] {area} {renderer.name} {renderer.bounds.center:F2} {renderer.bounds.size:F2}");
            foreach (var light in All<Light>(scene).Where(item => item.enabled && item.type != LightType.Directional).Take(180))
                if (area != "Floor01" || light.transform.position.z is > 42 and < 73)
                    Debug.Log($"[V38 light] {area} {light.name} {light.transform.position:F2} {light.intensity:F2} {light.range:F2} {light.lightmapBakeType}");
            foreach (var beat in All<MidnightEvent>(scene))
                Debug.Log($"[V38 event] {area} {beat.eventIndex} {beat.transform.position:F2} actor={(beat.apparition ? beat.apparition.transform.position.ToString("F2") : "-")} fixture={(beat.fixture ? beat.fixture.name : "-")} set={(beat.alteredSet ? beat.alteredSet.name : "-")}");
            foreach (var entry in All<JourneySceneEntry>(scene))
                foreach (var skin in entry.player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    Debug.Log($"[V38 skin] {area} {skin.name} {skin.sharedMesh?.name} {string.Join(", ", skin.sharedMaterials.Select(m => m?.name))}");
        }
    }

    private static Scene Open(string area) => EditorSceneManager.OpenScene(Scenes + area + "_Prototype.unity", OpenSceneMode.Single);
    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
