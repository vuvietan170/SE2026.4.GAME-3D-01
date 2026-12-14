using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class V23WorldArt
{
    private const string Scenes = "Assets/_Project/Scenes";
    private const string Materials = "Assets/_Project/Materials/V23";
    private const string ArtRoot = "V23 World Art";

    public static void Author()
    {
        V22T3Environment.LoadPrefabs();
        if (!AssetDatabase.IsValidFolder(Materials))
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "V23");
        AuthorScene("Floor01", DressT3);
        AuthorScene("Campus", DressCampus);
        AuthorScene("TrainingOffice", DressOffice);
        AssetDatabase.SaveAssets();
    }

    public static void FinishAndBuild()
    {
        V22T3Environment.LoadPrefabs();
        FinishFloor();
        FinishCampus();
        FinishOffice();
        AssetDatabase.SaveAssets();
        foreach (string area in new[] { "Floor01", "Campus", "TrainingOffice" })
        {
            var scene = EditorSceneManager.OpenScene($"{Scenes}/{area}_Prototype.unity");
            var missing = All<Transform>(scene).Count(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0);
            if (missing > 0) throw new InvalidOperationException($"{area}: {missing} objects with missing scripts.");
            Debug.Log($"[V23] {area}: no missing scripts.");
        }
        V21T3Refinement.BuildExistingScene();
    }

    private static void FinishFloor()
    {
        var scene = EditorSceneManager.OpenScene($"{Scenes}/Floor01_Prototype.unity");
        var art = Find(scene, ArtRoot);
        if (art.Find("Tủ A101")) return;
        var anchor = Find(scene, "A101_CodeCabinet");
        var cabinet = anchor.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "CodeLockCabinet");
        var settings = new SerializedObject(cabinet);
        var door = (Transform)settings.FindProperty("doorPivot").objectReferenceValue;
        var pickup = (GameObject)settings.FindProperty("keyPickup").objectReferenceValue;
        var labels = (GameObject)settings.FindProperty("keyLabels").objectReferenceValue;
        var parts = new HashSet<Transform> { anchor, door, pickup.transform, labels.transform };
        foreach (Transform part in anchor.parent)
            if (part.name is "Cabinet_Top" or "Cabinet_Side" or "Cabinet_Back") parts.Add(part);
        parts.RemoveWhere(part => parts.Any(other => other != part && part.IsChildOf(other)));
        bool Moves(Transform part) => parts.Any(root => part == root || part.IsChildOf(root));
        var fixedColliders = All<Collider>(scene).Where(c => !Moves(c.transform) && c.enabled &&
            c.gameObject.activeInHierarchy && !c.isTrigger).ToArray();
        var shift = Vector3.forward * .81f;
        Physics.SyncTransforms();
        foreach (var source in All<Collider>(scene).Where(c => Moves(c.transform) && c.enabled &&
                     c.gameObject.activeInHierarchy && !c.isTrigger))
        {
            var target = source.bounds;
            target.center += shift;
            target.Expand(-.04f);
            if (fixedColliders.Any(c => target.Intersects(c.bounds)))
                throw new InvalidOperationException($"Cabinet clearance failed for {source.name}.");
        }
        var before = parts.ToDictionary(part => part, part => part.position);
        foreach (var part in parts) part.position += shift;
        if (before.Any(pair => Vector3.Distance(pair.Key.position, pair.Value + shift) > .0001f))
            throw new InvalidOperationException("Cabinet pieces did not move together.");
        var finish = Group(art, "Tủ A101");
        var top = parts.Single(t => t.name == "Cabinet_Top").GetComponent<MeshRenderer>().bounds;
        V22T3Environment.Mount("FilingCabinet", finish, "Bệ tủ hồ sơ", new Vector3(top.center.x, .368f, top.center.z),
            new Vector3(top.size.z * .89f, .716f, top.size.x * .92f), Quaternion.Euler(0f, 90f, 0f));
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[V23] A101 anchor={anchor.position}; {parts.Count} linked cabinet pieces translated 0.81 m.");
    }

    private static void FinishCampus()
    {
        var scene = EditorSceneManager.OpenScene($"{Scenes}/Campus_Prototype.unity");
        var art = Find(scene, ArtRoot);
        if (art.Find("Cụm cây sân trường")) return;
        var before = GameplaySignature(scene);
        var path = $"{Materials}/Shepherd Coat.mat";
        var skin = All<SkinnedMeshRenderer>(scene).Single(r => r.gameObject.activeInHierarchy &&
            r.sharedMaterials.Any(m => m && m.shader.name == "HUS Escape/Chroma Coat"));
        var previous = skin.sharedMaterials.First(m => m && m.shader.name == "HUS Escape/Chroma Coat");
        var coat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!coat)
        {
            coat = new Material(previous) { name = "Shepherd Coat" };
            coat.SetColor("_BaseColor", new Color(1f, .95f, .86f));
            AssetDatabase.CreateAsset(coat, path);
        }
        skin.sharedMaterials = skin.sharedMaterials.Select(m => m == previous ? coat : m).ToArray();
        var exterior = Find(scene, "Office_Exterior").GetComponent<MeshRenderer>().bounds;
        foreach (Transform trim in art)
            if ((trim.name is "Trụ mặt tiền" or "Gờ mái") && trim.position.z > exterior.center.z)
                trim.position -= Vector3.forward * (exterior.size.z + .06f);
        var border = Group(art, "Cụm cây sân trường");
        foreach (var planter in All<MeshRenderer>(scene).Where(r => r.name == "Planter" && r.bounds.center.z is > 14f and < 47f))
        {
            var b = planter.bounds;
            var offset = Vector3.right * b.extents.x * .56f;
            AddPlant(border, new Vector3(b.center.x, b.max.y, b.center.z) + offset,
                Mathf.Min(b.size.x * .26f, .51f), .72f, 35f + b.center.z * 4f);
        }
        if (!before.SequenceEqual(GameplaySignature(scene)))
            throw new InvalidOperationException("Campus polish changed a gameplay binding.");
        SavePolish(scene, "Campus landscaping and front elevation saved.");
    }

    private static void FinishOffice()
    {
        var scene = EditorSceneManager.OpenScene($"{Scenes}/TrainingOffice_Prototype.unity");
        var art = Find(scene, ArtRoot);
        if (art.Find("Bàn làm việc và khu chờ")) return;
        var before = GameplaySignature(scene);
        var office = Find(scene, "TrainingOffice_Architecture");
        var furniture = Group(art, "Bàn làm việc và khu chờ");
        var original = office.GetComponentsInChildren<MeshRenderer>();
        foreach (var desk in original.Where(r => r.name == "Work_Desk"))
        {
            var b = desk.bounds;
            var legs = original.Where(r => r.name == "Desk_Leg" && Mathf.Abs(r.bounds.center.x - b.center.x) < b.extents.x).ToArray();
            if (legs.Length != 2) throw new InvalidOperationException("Office desk supports did not match.");
            foreach (var leg in legs)
            {
                b.Encapsulate(leg.bounds);
                leg.enabled = false;
            }
            V22T3Environment.Mount("TeacherDesk", furniture, "Bàn hành chính", b.center, b.size, Quaternion.Euler(0f, 180f, 0f));
            desk.enabled = false;
        }
        var seat = original.Single(r => r.name == "Waiting_Bench");
        var bench = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV19/painted_wooden_sofa/Mesh.fbx");
        var benchMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/painted_wooden_sofa.mat");
        var benchVisual = V22T3Environment.Mount(bench, furniture, "Ghế chờ gỗ", seat.bounds.center, seat.bounds.size,
            Quaternion.Euler(0f, 180f, 0f));
        foreach (var renderer in benchVisual.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => benchMaterial).ToArray();
        seat.enabled = false;
        var rear = original.Single(r => r.name == "Office_BackWall").bounds;
        V22T3Environment.Mount("CorkBoard", furniture, "Bảng hồ sơ nội bộ",
            new Vector3(rear.center.x, 1.84f, rear.min.z - .04f), new Vector3(2.15f, 1.21f, .065f),
            Quaternion.Euler(0f, 180f, 0f));
        AddPlant(furniture, new Vector3(7.41f, .014f, 21.9f), .61f, 1.22f, 145f);
        if (!before.SequenceEqual(GameplaySignature(scene)))
            throw new InvalidOperationException("Office polish changed a gameplay binding.");
        SavePolish(scene, "Training Office furnishings saved.");
    }

    private static void AddPlant(Transform parent, Vector3 ground, float width, float height, float yaw)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV21/potted_plant_01/Mesh.fbx");
        var pot = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V21/potted_plant_01_pot.mat");
        var leaves = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V21/potted_plant_01_leaves.mat");
        var plant = V22T3Environment.Mount(model, parent, "Cây lá rộng", ground + Vector3.up * (height * .5f),
            new Vector3(width, height, width), Quaternion.Euler(0f, yaw, 0f));
        foreach (var r in plant.GetComponentsInChildren<MeshRenderer>())
        {
            var material = r.name.Contains("leav", StringComparison.OrdinalIgnoreCase) ? leaves : pot;
            r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
        }
    }

    private static void SavePolish(Scene scene, string summary)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(summary);
        Debug.Log($"[V23] {summary}");
    }

    private static void AuthorScene(string area, Action<Scene, Transform> dress)
    {
        var scene = EditorSceneManager.OpenScene($"{Scenes}/{area}_Prototype.unity");
        if (scene.GetRootGameObjects().Any(root => root.name == ArtRoot))
            throw new InvalidOperationException($"{area} already has {ArtRoot}.");
        var before = GameplaySignature(scene);
        var art = new GameObject(ArtRoot).transform;
        dress(scene, art);
        Physics.SyncTransforms();
        if (!before.SequenceEqual(GameplaySignature(scene)))
            throw new InvalidOperationException($"{area}: gameplay components or collision geometry changed.");
        if (All<Collider>(scene).Any(collider => collider.transform.IsChildOf(art)))
            throw new InvalidOperationException($"{area}: decorative geometry introduced a collider.");
        var renderers = art.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Any(r => !r.GetComponent<MeshFilter>().sharedMesh ||
                               r.sharedMaterials.Any(material => !material)))
            throw new InvalidOperationException($"{area}: incomplete model or material binding.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"Could not save {area}.");
        Debug.Log($"[V23] {area}: {renderers.Length} model renderers. {before.Length} existing collider/layer/script bindings verified.");
    }

    private static string[] GameplaySignature(Scene scene)
    {
        return All<Collider>(scene).Cast<Component>().Concat(All<MonoBehaviour>(scene)
                .Where(component => component && !(component is Graphic)))
            .Select(component => GlobalObjectId.GetGlobalObjectIdSlow(component) +
                (component is Collider ? component.transform.localToWorldMatrix.ToString("F6") : "") +
                component.gameObject.layer + ":" + component.gameObject.activeSelf + ":" +
                EditorJsonUtility.ToJson(component))
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();
    }

    private static void DressT3(Scene scene, Transform art)
    {
        Classroom(scene, Group(art, "A102"), "A102", "A102_Classroom");
        Classroom(scene, Group(art, "LAB"), "LAB", "LAB_Computer_Room");
        var upper = Find(scene, "T3 • Khối an ninh");
        var security = Group(art, "Tầng 2 và 3");
        SurfacePass(upper, security, "An ninh");
        foreach (var light in upper.GetComponentsInChildren<Light>())
        {
            if (light.name != "Đèn an ninh" || light.transform.position.y < 6f ||
                light.transform.position.z < 67f || light.type != LightType.Point)
                continue;
            light.color = Color.Lerp(light.color, new Color(1f, .93f, .82f), .27f);
        }
        var exit = Find(scene, "T3_ExitVestibule");
        SurfacePass(exit, Group(art, "Sảnh và cầu thang"), "Sảnh");
        foreach (var canvas in All<Canvas>(scene).Where(canvas => canvas.renderMode == RenderMode.WorldSpace))
        {
            if (canvas.name.StartsWith("Key_A102_Label", StringComparison.Ordinal) ||
                canvas.name.StartsWith("Key_Lab_Label", StringComparison.Ordinal))
                foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
        }
        foreach (var background in upper.GetComponentsInChildren<MeshRenderer>()
                     .Where(r => r.name == "Nền biển" && r.transform.parent.name.StartsWith("Biển •", StringComparison.Ordinal)))
        {
            var sign = background.transform.parent;
            if (sign.GetComponentsInChildren<Collider>(true).Length == 0)
            {
                // Both 3D text and its backing scale together around the existing sign anchor.
                sign.localScale *= .76f;
            }
        }
    }

    private static void Classroom(Scene scene, Transform group, string room, string furnishings)
    {
        SurfacePass(Find(scene, "Room_" + room), group, room);
        var furniture = Find(scene, furnishings);
        foreach (var renderer in furniture.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray())
        {
            switch (renderer.name)
            {
                case "Student_Desk":
                    Replace(renderer, group, "DoubleDesk");
                    break;
                case "Chair":
                    Replace(renderer, group, "StudentChair");
                    break;
                case "Writing_Board":
                case "Lab_Board":
                    Replace(renderer, group, room == "LAB" ? "Whiteboard" : "Chalkboard");
                    break;
                case "Supply_Cabinet":
                    Replace(renderer, group, "FilingCabinet");
                    break;
                case "Ceiling_Fixture":
                    Replace(renderer, group, "CeilingLightDim");
                    break;
                case "Window_Frame":
                    var bounds = renderer.bounds;
                    var alongZ = bounds.size.z > bounds.size.x;
                    var size = new Vector3(alongZ ? bounds.size.z : bounds.size.x, bounds.size.y, .075f);
                    var position = bounds.center + (alongZ ? Vector3.left : Vector3.back) * .04f;
                    V22T3Environment.Mount("Window", group, "Cửa sổ • " + room, position, size,
                        Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f));
                    renderer.enabled = false;
                    break;
            }
        }
    }

    private static void SurfacePass(Transform source, Transform art, string location)
    {
        int tileId = 0;
        foreach (Transform element in source)
        {
            if (!element.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;
            var b = renderer.bounds;
            if (IsFloor(element.name) && b.size.x >= 2f && b.size.z >= 2f)
            {
                V22T3Environment.LayGrid(art, $"{location} Vinyl {tileId++}", "VinylFloorWorn", b,
                    b.max.y + .009f, 1.48f, Materials);
                renderer.enabled = false;
            }
            else if (IsCeiling(element.name) && b.size.x >= 2f && b.size.z >= 2f)
            {
                V22T3Environment.LayGrid(art, $"{location} Trần {tileId++}", "CeilingTile", b,
                    b.min.y - .017f, 1.2f, Materials);
                renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            else if (IsWall(element.name) && b.size.y >= 1.9f && Mathf.Min(b.size.x, b.size.z) <= .65f)
            {
                PanelWall(art, b);
                renderer.enabled = false;
            }
        }
    }

    private static bool IsFloor(string name) =>
        name is "Sàn phòng an ninh" or "Sàn kỹ thuật phía đông" or "Sàn kỹ thuật phía tây" or "Sàn kho bảo trì"
            or "Vestibule_Floor_Y0" || name.EndsWith("_Floor", StringComparison.Ordinal);

    private static bool IsCeiling(string name) =>
        name.StartsWith("Trần ", StringComparison.Ordinal) || name.EndsWith("_Ceiling", StringComparison.Ordinal);

    private static bool IsWall(string name) =>
        name.Contains("_Wall") || name.Contains("_Front_") || name.StartsWith("Tường ", StringComparison.Ordinal) ||
        name.StartsWith("Vách ", StringComparison.Ordinal);

    private static void PanelWall(Transform art, Bounds bounds)
    {
        bool alongZ = bounds.size.z > bounds.size.x;
        float width = alongZ ? bounds.size.z : bounds.size.x;
        float depth = alongZ ? bounds.size.x : bounds.size.z;
        if (depth <= 0f || width <= 0f) throw new InvalidOperationException("Invalid wall bounds.");
        int count = Mathf.Max(1, Mathf.RoundToInt(width / 2.5f));
        float module = width / count;
        var rotation = Quaternion.Euler(0f, alongZ ? 0f : 90f, 0f);
        var axis = alongZ ? Vector3.forward : Vector3.right;
        var normal = alongZ ? Vector3.right : Vector3.forward;
        for (int i = 0; i < count; i++)
        {
            var point = bounds.center + axis * ((i + .5f) * module - width * .5f);
            V22T3Environment.Mount("WallPanel", art, "Tấm tường", point,
                new Vector3(depth, bounds.size.y, module), rotation);
            var basePoint = point + Vector3.up * (.072f - bounds.extents.y);
            foreach (int side in new[] {-1, 1})
                V22T3Environment.Mount("Baseboard", art, "Chân tường", basePoint + normal * (side * depth * .5f),
                    new Vector3(.022f, .144f, module), rotation);
        }
    }

    private static void DressCampus(Scene scene, Transform art)
    {
        var architecture = Find(scene, "Campus_Architecture");
        foreach (var window in architecture.GetComponentsInChildren<MeshRenderer>()
                     .Where(r => r.name == "T3_Window").ToArray())
        {
            var b = window.bounds;
            V22T3Environment.Mount("Window", art, "Cửa sổ T3", b.center + Vector3.forward * (b.extents.z + .025f),
                new Vector3(b.size.x, b.size.y, .09f), Quaternion.identity);
            window.enabled = false;
        }
        foreach (var building in All<MeshRenderer>(scene).Where(r => r.name is "T3_Building" or "Office_Exterior"))
        {
            var b = building.bounds;
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (float side in new[] {-.46f, .46f})
                V22T3Environment.Mount("Pilaster", art, "Trụ mặt tiền", new Vector3(
                    b.center.x + side * b.size.x, b.center.y, b.max.z + .025f),
                    new Vector3(.23f, b.size.y, .37f), rotation);
            var cornice = new Vector3(b.center.x, b.max.y - .13f, b.max.z + .03f);
            V22T3Environment.Mount("Baseboard", art, "Gờ mái", cornice,
                new Vector3(.16f, .24f, b.size.x), rotation);
        }

        foreach (var sign in All<Canvas>(scene).Where(c => c.renderMode == RenderMode.WorldSpace))
        {
            if (sign.transform.parent && sign.transform.parent.name is "campus:map" or "campus:direction")
                sign.transform.localScale *= .77f;
        }
    }

    private static void DressOffice(Scene scene, Transform art)
    {
        var office = Find(scene, "TrainingOffice_Architecture");
        SurfacePass(office, Group(art, "Sảnh và không gian làm việc"), "Văn phòng");
        var furnishings = Group(art, "Hồ sơ và quầy tiếp nhận");
        foreach (var renderer in office.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray())
        {
            switch (renderer.name)
            {
                case "File_Cabinet":
                    Replace(renderer, furnishings, "FilingCabinet");
                    break;
                case "Reception_Counter":
                    var b = renderer.bounds;
                    var top = new Vector3(b.center.x, b.max.y + .028f, b.center.z);
                    V22T3Environment.Mount("Binder", furnishings, "Hồ sơ tiếp nhận", top + Vector3.right * .45f,
                        new Vector3(.23f, .056f, .30f), Quaternion.Euler(0f, 12f, 0f));
                    V22T3Environment.Mount("Telephone", furnishings, "Điện thoại bàn", top + Vector3.left * .54f + Vector3.up * .034f,
                        new Vector3(.23f, .124f, .23f), Quaternion.Euler(0f, -18f, 0f));
                    break;
                case "Ceiling_Lamp":
                    Replace(renderer, furnishings, "CeilingLightDim");
                    break;
            }
        }
    }

    private static void Replace(MeshRenderer original, Transform art, string prefab)
    {
        var b = original.bounds;
        if (b.size.x <= .001f || b.size.y <= .001f || b.size.z <= .001f) return;
        bool rotate = b.size.z > b.size.x * 1.12f;
        var size = rotate ? new Vector3(b.size.z, b.size.y, b.size.x) : b.size;
        V22T3Environment.Mount(prefab, art, original.name + " • Principal Evil", b.center, size,
            Quaternion.Euler(0f, rotate ? 90f : 0f, 0f));
        original.enabled = false;
    }

    private static Transform Group(Transform parent, string name)
    {
        var result = new GameObject(name).transform;
        result.SetParent(parent, false);
        return result;
    }

    private static Transform Find(Scene scene, string name) =>
        All<Transform>(scene).Single(item => item.name == name);

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
