using System;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V28WorldArt
{
    public static void Apply()
    {
        V22T3Environment.LoadPrefabs();
        Edit("Floor01_Prototype", scene =>
        {
            EditStairLandingArt(scene);
            FitRhythmicShutter(scene);
        });
        Edit("TrainingOffice_Prototype", FurnishOffice);
        Edit("Campus_Prototype", AddEntranceDetails);
        PlayerSettings.enableFrameTimingStats = true;
        AssetDatabase.SaveAssets();
    }

    public static void RefitShutter()
    {
        Edit("Floor01_Prototype", scene =>
        {
            var hazard = Objects(scene).Select(t => t.GetComponent<T3Hazard>())
                .Single(h => h && h.kind == T3Hazard.Kind.RhythmicDoor);
            var model = Objects(scene).Single(t => t.name == "Poly Haven steel shutter");
            FitShutterLeaf(model.gameObject, hazard.surface.bounds);
        });
    }

    private static Transform[] Objects(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

    private static void Edit(string name, Action<Scene> edit)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity");
        var before = Objects(scene).SelectMany(t => t.GetComponents<Collider>())
            .ToDictionary(collider => collider, ColliderSignature);
        edit(scene);
        if (before.Any(saved => !saved.Key || saved.Value != ColliderSignature(saved.Key)))
            throw new InvalidOperationException($"Collision geometry changed in {name}.");
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"Could not save {name}.");
        Debug.Log($"[V28 world] {name}: {before.Count} collider signatures preserved");
    }

    private static string ColliderSignature(Collider collider) =>
        EditorJsonUtility.ToJson(collider) + collider.transform.localToWorldMatrix.ToString("R");

    private static void EditStairLandingArt(Scene scene)
    {
        var objects = Objects(scene);
        foreach (var plate in objects.Where(t => t.name == "Tấm biển KHU VỰC BAY" || t.name == "Biển • KHU VỰC BAY"))
        {
            var scale = plate.localScale;
            plate.localScale = new Vector3(scale.x * .72f, scale.y * .72f, scale.z);
        }
        foreach (var arrow in objects.Where(t => t.name == "Mũi tên lối thoát"))
        {
            if (!arrow.TryGetComponent<MeshRenderer>(out var renderer)) continue;
            var scale = arrow.localScale;
            var position = arrow.localPosition;
            position.y -= Mathf.Max(0f, scale.y * .5f - .003f);
            scale.y = .003f;
            arrow.localPosition = position;
            arrow.localScale = scale;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private static void FitRhythmicShutter(Scene scene)
    {
        var hazard = Objects(scene).Select(t => t.GetComponent<T3Hazard>()).Single(h => h && h.kind == T3Hazard.Kind.RhythmicDoor);
        if (hazard.surface.forceRenderingOff)
            throw new InvalidOperationException("V28 shutter already installed.");
        var bounds = hazard.surface.bounds;
        var parent = Group("V28 • Cửa cuốn kỹ thuật", hazard.transform.parent);
        parent.position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV19/rollershutter_door/Mesh.fbx");
        var shutter = V22T3Environment.Mount(source, parent, "Poly Haven steel shutter", bounds.center,
            bounds.size, Quaternion.identity);
        FitShutterLeaf(shutter, bounds);
        hazard.surface.forceRenderingOff = true;
        hazard.surface.enabled = false;
        var serialized = new SerializedObject(hazard);
        serialized.FindProperty("doorSlats").objectReferenceValue = parent;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        parent.gameObject.SetActive(false);
        Debug.Log($"[V28 world] Rhythmic shutter at {bounds.center} with original barrier {bounds.size}");
    }

    private static void FitShutterLeaf(GameObject model, Bounds target)
    {
        var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
        var leaf = renderers.Single(renderer => renderer.name == "rollershutter_door");
        foreach (var renderer in renderers) renderer.enabled = renderer == leaf;
        leaf.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/rollershutter_door.mat");
        var size = leaf.bounds.size;
        if (size.x < .01f || size.y < .01f || size.z < .001f)
            throw new InvalidOperationException("Invalid steel shutter bounds.");
        var modelTransform = model.transform;
        modelTransform.localScale = Vector3.Scale(modelTransform.localScale,
            new Vector3(target.size.x / size.x, target.size.y / size.y, target.size.z / size.z));
        modelTransform.position += target.center - leaf.bounds.center;
        if (Vector3.Distance(leaf.bounds.center, target.center) > .005f ||
            Vector3.Distance(leaf.bounds.size, target.size) > .005f)
            throw new InvalidOperationException("Shutter mesh does not cover its collider.");
        Debug.Log($"[V28 world] Single shutter leaf {leaf.bounds.size} fitted at {leaf.bounds.center}");
    }

    private static void FurnishOffice(Scene scene)
    {
        var parent = Group("V28 • Khu chờ Phòng Đào tạo", null);
        var towardRoom = Quaternion.Euler(0, -90, 0);
        foreach (float z in new[] { 9.55f, 10.34f })
        {
            V22T3Environment.Mount("StudentChair", parent, "Ghế chờ", new Vector3(7.12f, .425f, z),
                new Vector3(.49f, .85f, .54f), towardRoom);
            var contact = parent.gameObject.AddComponent<BoxCollider>();
            contact.center = new Vector3(7.12f, .245f, z);
            contact.size = new Vector3(.53f, .49f, .48f);
        }
        V22T3Environment.Mount("CorkBoard", parent, "Bảng lịch tiếp nhận hồ sơ", new Vector3(7.78f, 1.66f, 9.95f),
            new Vector3(1.57f, .88f, .075f), towardRoom);
    }

    private static void AddEntranceDetails(Scene scene)
    {
        var parent = Group("V28 • Chi tiết mặt tiền Phòng Đào tạo", null);
        var door = Objects(scene).SingleOrDefault(t => t.name == "Office_EntranceDoor");
        if (!door)
        {
            Debug.Log("[V28 world] Office facade anchor unavailable.");
            Object.DestroyImmediate(parent.gameObject);
            return;
        }
        var at = door.position;
        var forward = door.forward;
        var right = door.right;
        foreach (int side in new[] { -1, 1 })
            V22T3Environment.Mount("CeilingLightDim", parent, "Đèn dưới sảnh", at + right * side * 1.10f - forward * .23f + Vector3.up * 1.87f,
                new Vector3(.55f, .10f, .18f), door.rotation);
    }

    private static Transform Group(string name, Transform parent)
    {
        var result = new GameObject(name).transform;
        if (parent) result.SetParent(parent, false);
        return result;
    }
}
