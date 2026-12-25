using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string Marker = "V38 • Chi tiết kiến trúc và sinh hoạt";
    private const string Materials = "Assets/_Project/Materials/V38";
    private const string World = "Assets/ThirdParty/WorldV19/";
    private static readonly Quaternion Side = Quaternion.Euler(0, 90, 0);
    private static readonly Quaternion South = Quaternion.Euler(0, 180, 0);

    public static void Author()
    {
        V22T3Environment.LoadPrefabs();
        if (!AssetDatabase.IsValidFolder(Materials))
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "V38");
        string[] changes = { "LAB, hành lang và hai nhịp thang", "mặt tiền và khu nghỉ Campus", "phòng tiếp sinh viên" };
        for (int index = 0; index < Areas.Length; index++)
        {
            var scene = Open(Areas[index]);
            if (scene.GetRootGameObjects().Any(o => o.name == Marker))
                throw new InvalidOperationException($"V38 already authored in {scene.name}.");
            var before = Snapshot(scene);
            var entry = All<JourneySceneEntry>(scene).Single();
            var root = new GameObject(Marker).transform;
            RefineStudent(entry, All<MidnightCinematic>(scene).SingleOrDefault());
            switch (index)
            {
                case 0: Floor(scene, root); break;
                case 1: Campus(scene, root); break;
                case 2: Office(scene, root); break;
            }
            ResolveOverlaps(scene, Areas[index]);
            if (!before.SequenceEqual(Snapshot(scene)) || root.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidDataException($"A gameplay or collider binding changed in {scene.name}.");
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Could not save {scene.path}.");
            Debug.Log($"[V38] {changes[index]}: {root.GetComponentsInChildren<MeshRenderer>(true).Length} visual renderers. Preserved {before.Length} serialized collider and interactable bindings.");
        }
        AssetDatabase.SaveAssets();
    }

    private static string[] Snapshot(Scene scene)
    {
        return All<Component>(scene).Where(c => c is Collider or DoorInteraction or MainGateExit or T3Station or PatrolGuard)
            .Select(c => $"{c.GetEntityId()}:{c.transform.position:R}:{c.transform.rotation:R}:{EditorJsonUtility.ToJson(c)}")
            .OrderBy(line => line, StringComparer.Ordinal).ToArray();
    }

    private static void ValidateScripts(Scene scene)
    {
        foreach (var node in All<Transform>(scene))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0)
                throw new InvalidDataException($"Missing script on {scene.name}/{node.name}");
        foreach (var entry in All<JourneySceneEntry>(scene))
            if (!entry.player || !entry.ui || !entry.quests || !entry.spawn)
                throw new InvalidDataException($"Missing journey reference in {scene.name}.");
    }

    private static void Floor(Scene scene, Transform root)
    {
        var lab = Group(root, "LAB • cửa vào, điện nổi và vật dụng");
        var lintel = All<MeshRenderer>(scene).Single(item => item.name == "LAB_Lintel" && item.enabled && item.gameObject.activeInHierarchy);
        var lintelBounds = lintel.bounds;
        var casing = Mount("WallPanel", lab, "Dầm cửa ốp tấm trát", lintelBounds.center,
            new Vector3(lintelBounds.size.z, lintelBounds.size.y, lintelBounds.size.x), Side);
        if (casing.GetComponentsInChildren<MeshRenderer>().Length == 0) throw new InvalidDataException("LAB trim unavailable.");
        lintel.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

        foreach (float z in new[] { 48.1f, 51.35f, 54.6f, 57.8f })
            MeshAsset("Assets/ThirdParty/WorldV25/Duct/Duct.fbx", lab, "Máng kỹ thuật trần LAB",
                new Vector3(21.77f, 4.68f, z), new Vector3(.27f, .26f, 3.03f), Quaternion.identity);
        Mount("Clock", lab, "Đồng hồ ngoài phòng máy", new Vector3(6.88f, 3.89f, 55.08f),
            new Vector3(.36f, .36f, .08f), Quaternion.Euler(0, 270, 0));
        Mount("CorkBoard", lab, "Bảng lịch thực hành", new Vector3(6.88f, 2.62f, 56.37f),
            new Vector3(1.11f, .80f, .10f), Quaternion.Euler(0, 270, 0));
        Mount("Projector", lab, "Máy chiếu treo dầm phòng máy", new Vector3(15f, 4.53f, 50.77f),
            new Vector3(.45f, .39f, .43f), South);

        var rows = All<BoxCollider>(scene).Where(item => item.name == "Bàn máy tính" && item.transform.position.x > 8).ToArray();
        foreach (var tabletop in rows.Where((_, index) => index % 3 == 0))
        {
            var bounds = tabletop.bounds;
            if (bounds.size.x < .65f || bounds.size.z < .40f) continue;
            Mount("Binder", lab, "Sổ thực hành ở mép bàn", new Vector3(bounds.max.x - .16f, bounds.max.y + .022f, bounds.min.z + .13f),
                new Vector3(.208f, .042f, .25f), Quaternion.Euler(0, 11, 0));
        }

        var corridor = Group(root, "Hành lang • tủ điện có khóa và biển nhỏ");
        foreach (float z in new[] { 37.7f, 45.3f, 55.8f })
            Mount("FireAlarm", corridor, "Hộp báo cháy ở cạnh tuyến đi", new Vector3(-6.85f, 1.50f, z),
                new Vector3(.34f, .37f, .14f), Side);
        Mount("CorkBoard", corridor, "Bảng lịch sử dụng phòng", new Vector3(-6.86f, 2.09f, 50.45f),
            new Vector3(1.28f, .85f, .10f), Side);
        StairDetails(root, new Vector3(-5, .09f, 67), new Vector3(-15.80f, 5.49f, 67));
        StairDetails(root, new Vector3(-37, 5.49f, 76), new Vector3(-37, 10.89f, 86.8f));

        foreach (var fixture in All<Light>(scene).Where(light => light.enabled && light.name == "Ceiling_Light" &&
                     light.transform.position.x > 9 && light.transform.position.z is > 49 and < 58))
        {
            fixture.type = LightType.Spot;
            fixture.transform.rotation = Quaternion.Euler(90, 0, 0);
            fixture.spotAngle = 99;
            fixture.innerSpotAngle = 52;
            fixture.intensity = 3.35f;
            fixture.range = 8.6f;
            fixture.color = new Color(.88f, .93f, 1f);
        }
        AuthorHorror(scene);
    }

    private static void StairDetails(Transform root, Vector3 lower, Vector3 upper)
    {
        Vector3 along = Vector3.ProjectOnPlane(upper - lower, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(along, Vector3.up);
        Quaternion facing = Quaternion.LookRotation(-side);
        var trim = Group(root, "Cầu thang • cụm đèn áp vách");
        foreach (float portion in new[] { .23f, .64f, .88f })
        {
            var center = Vector3.Lerp(lower, upper, portion) + side * 2.25f + Vector3.up * 2.17f;
            Mount("CeilingLightSeal", trim, "Máng đèn áp vách", center, new Vector3(.79f, .16f, .11f), facing);
        }
    }

    private static void Campus(Scene scene, Transform root)
    {
        var rest = Group(root, "Campus • bờ tường, bồn cây và ghế nghỉ");
        var bench = World + "painted_wooden_sofa/Mesh.fbx";
        var planter = World + "planter_box_01/Mesh.fbx";
        foreach (var item in All<MeshRenderer>(scene).Where(item => item.enabled && item.gameObject.activeInHierarchy &&
                     item.name == "Bench_Seat").ToArray())
        {
            var center = item.bounds.center;
            var parent = item.transform.parent;
            if (!parent || item.bounds.size.x < 1.2f || item.bounds.size.x > 3.1f ||
                parent.GetComponentsInChildren<MeshRenderer>().Any(r => r.name == "Bench_Seat" && r != item)) continue;
            float width = item.bounds.size.x;
            MeshAsset(bench, rest, "Ghế gỗ bên lối đi", new Vector3(center.x, .47f, center.z),
                new Vector3(width, .94f, .75f), parent.rotation, "painted_wooden_sofa.mat");
            foreach (var old in parent.GetComponentsInChildren<MeshRenderer>())
                if (old.name is "Bench_Seat" or "Bench_Back" or "Bench_Leg") old.enabled = false;
        }
        foreach (float x in new[] { -7.75f, 7.75f })
            MeshAsset(planter, rest, "Bồn cây thấp sát chân mặt tiền T3", new Vector3(x, .225f, .43f),
                new Vector3(2.25f, .45f, .76f), Quaternion.identity, "planter_box_01.mat");

        var fence = All<MeshRenderer>(scene).Single(item => item.name == "North_Fence_Right" && item.enabled);
        Bounds b = fence.bounds;
        for (float x = b.min.x + 3.2f; x < b.max.x - 1; x += 6.3f)
            Mount("Pilaster", rest, "Trụ xây giáp rào phía Bắc", new Vector3(x, b.center.y, b.center.z - .13f),
                new Vector3(.38f, b.size.y + .08f, .31f), Quaternion.identity);
        var facade = Group(root, "Mặt tiền • khe đứng và đèn sảnh");
        foreach (float x in new[] { -9.58f, 9.58f })
        foreach (float y in new[] { 2f, 6f, 10f })
            Mount("Pilaster", facade, "Trụ biên dãy cửa T3", new Vector3(x, y, .23f),
                new Vector3(.34f, 3.98f, .24f), Quaternion.identity);
        foreach (float x in new[] { 10.29f, 21.71f })
        foreach (float y in new[] { 2f, 6f })
            Mount("Pilaster", facade, "Trụ biên Phòng Đào tạo", new Vector3(x, y, 53.78f),
                new Vector3(.32f, 3.96f, .24f), Quaternion.identity);
        foreach (var light in All<Light>(scene).Where(item => item.name == "Campus_Lamp"))
        {
            light.range = Mathf.Min(light.range, 9.4f);
            light.intensity *= .7f;
            light.color = new Color(.91f, .85f, .70f);
        }
    }

    private static void Office(Scene scene, Transform root)
    {
        var casework = Group(root, "Văn phòng • quầy và hồ sơ");
        var counter = All<MeshRenderer>(scene).Single(item => item.name == "Reception_Counter");
        Bounds b = counter.bounds;
        foreach (float x in new[] { -4.66f, -3, -1.34f })
            Mount("WallHalfPanel", casework, "Mặt ốp quầy tiếp sinh viên", new Vector3(x, .78f, b.min.z - .041f),
                new Vector3(1.60f, 1.43f, .079f), South);
        foreach (float x in new[] { -5.7f, -3.50f, 4.9f, 7.05f })
            Mount("FilingCabinet", casework, "Tủ hồ sơ theo năm", new Vector3(x, .67f, 23.4f),
                new Vector3(.71f, 1.34f, .55f), South);
        Mount("CorkBoard", casework, "Lịch tiếp sinh viên", new Vector3(7.84f, 2.16f, 7.95f),
            new Vector3(1.48f, .92f, .095f), South * Side);
        foreach (var fixture in All<Light>(scene).Where(item => item.name == "Office_Light"))
        {
            fixture.type = LightType.Spot;
            fixture.transform.rotation = Quaternion.Euler(90, 0, 0);
            fixture.spotAngle = 118;
            fixture.innerSpotAngle = 74;
            fixture.intensity = 4.4f;
            fixture.range = 9.3f;
            fixture.color = fixture.transform.position.z < 10 ? new Color(.86f, .91f, .99f) : new Color(1f, .93f, .82f);
        }
    }

    public static void FinishContactsAndCapture()
    {
        foreach (string area in Areas)
        {
            var scene = Open(area);
            var before = Snapshot(scene);
            int muted = ResolveOverlaps(scene, area);
            if (!before.SequenceEqual(Snapshot(scene))) throw new InvalidDataException("Overlap correction changed a gameplay binding.");
            ValidateScripts(scene);
            if (muted > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save visual corrections: " + scene.path);
            }
            Debug.Log($"[V38 overlaps] {area}: {muted} duplicate render surfaces retired.");
        }
        CaptureAfter();
    }

    private static int ResolveOverlaps(Scene scene, string area)
    {
        int muted = 0;
        foreach (var part in All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy))
        {
            var parent = part.transform.parent;
            if (!parent) continue;
            Vector3 point = part.bounds.center;
            bool olderFacade = area == "Campus" && Mathf.Abs(point.x) < 10f && point.y > 4f && Mathf.Abs(point.z) < .45f &&
                (parent.name.StartsWith("Night art", StringComparison.Ordinal) && (part.name is "Window recess" or "Window glazing") ||
                 parent.name == "V7 facade details" && part.name == "Aluminium window divider" ||
                 parent.name == "V19 World Models" && part.name == "Cast stone window sill");
            bool overlappingLamp = area == "TrainingOffice" && part.transform.IsChildOf(
                scene.GetRootGameObjects().Single(o => o.name == Marker).transform) &&
                parent.name == "Đèn trần khu tiếp nhận";
            if (!olderFacade && !overlappingLamp) continue;
            part.enabled = false;
            muted++;
        }
        return muted;
    }

    private static void AuthorHorror(Scene scene)
    {
        var beats = All<MidnightEvent>(scene).ToDictionary(item => item.eventIndex);
        var hall = beats[0];
        SetWithdrawal(hall, 2.1f, .50f);
        hall.requiresSight = true;
        hall.radius = 3.3f;
        SetCueAnchor(hall, new Vector3(1.44f, 1.63f, 59.41f));
        hall.darkenFixture = true;
        var classroom = beats[3];
        SetWithdrawal(classroom, 1.85f, .72f);
        SetCueAnchor(classroom, new Vector3(20.85f, 1.42f, 40.26f));
        FadeAlteredSet(classroom);
        var lab = beats[4];
        SetWithdrawal(lab, 1.7f, .54f);
        SetCueAnchor(lab, new Vector3(14.38f, 1.82f, 50.91f));
        var landing = beats[6];
        SetWithdrawal(landing, 1.9f, .56f);
        landing.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Recordings/Concrete04.ogg");
        landing.cueDelay = .18f;
        SetCueAnchor(landing, new Vector3(-15.85f, 6.34f, 68.55f));
        var vestibule = beats[5];
        FadeAlteredSet(vestibule);
        SetCueAnchor(vestibule, new Vector3(-2.66f, 1.86f, 69.14f));
    }

    private static void SetWithdrawal(MidnightEvent beat, float distance, float grace)
    {
        var edit = new SerializedObject(beat);
        edit.FindProperty("withdrawDistance").floatValue = distance;
        edit.FindProperty("lostSightGrace").floatValue = grace;
        edit.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void FadeAlteredSet(MidnightEvent beat)
    {
        if (!beat.alteredSet) return;
        var edit = new SerializedObject(beat);
        edit.FindProperty("fadeAlteredSet").boolValue = true;
        edit.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetCueAnchor(MidnightEvent beat, Vector3 position)
    {
        var anchor = Group(beat.transform, "Nguồn âm hiện tượng");
        anchor.position = position;
        var edit = new SerializedObject(beat);
        edit.FindProperty("cueAnchor").objectReferenceValue = anchor;
        edit.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void RefineStudent(JourneySceneEntry entry, MidnightCinematic film)
    {
        foreach (var renderer in entry.player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            for (int index = 0; index < slots.Length; index++)
            {
                var source = slots[index];
                if (!source || !source.HasProperty("_BaseColor") || !source.HasProperty("_Smoothness")) continue;
                if (source.name is "MinhAn Skin" or "MinhAn Skin details")
                    slots[index] = StudentSurface(source, .22f, new Color(.91f, .78f, .70f));
                else if (source.name == "Eyes")
                    slots[index] = StudentSurface(source, .48f, new Color(.93f, .93f, .91f));
                else if (source.name.Contains("StudentHair", StringComparison.Ordinal))
                    slots[index] = StudentSurface(source, .27f, new Color(.92f, .89f, .88f));
                else if (source.name is "AfterHours_StudentShirt" or "AfterHours_CanvasPack")
                    slots[index] = StudentSurface(source, .29f, Color.white);
            }
            renderer.sharedMaterials = slots;
        }
        if (film && film.studentSurface && film.studentSurface.HasProperty("_Smoothness") && film.studentSurface.HasProperty("_BaseColor"))
            film.studentSurface = StudentSurface(film.studentSurface, .23f, new Color(.96f, .91f, .86f));
    }

    private static Material StudentSurface(Material source, float gloss, Color tint)
    {
        string path = $"{Materials}/{source.name}.mat";
        var prepared = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (prepared) return prepared;
        prepared = new Material(source) { name = source.name };
        prepared.SetFloat("_Smoothness", gloss);
        prepared.SetColor("_BaseColor", source.GetColor("_BaseColor") * tint);
        AssetDatabase.CreateAsset(prepared, path);
        return prepared;
    }

    private static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static GameObject Mount(string id, Transform parent, string name, Vector3 center, Vector3 size, Quaternion facing)
    {
        var model = V22T3Environment.Mount(id, parent, name, center, size, facing);
        FinishVisual(model);
        return model;
    }

    private static void MeshAsset(string path, Transform parent, string name, Vector3 center, Vector3 size, Quaternion facing, string materialPath = null)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!model) throw new InvalidDataException("Model unavailable: " + path);
        var placed = V22T3Environment.Mount(model, parent, name, center, size, facing);
        if (materialPath != null)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/" + materialPath);
            if (!material) throw new InvalidDataException("Material unavailable: " + materialPath);
            foreach (var surface in placed.GetComponentsInChildren<MeshRenderer>())
                surface.sharedMaterials = surface.sharedMaterials.Select(_ => material).ToArray();
        }
        FinishVisual(placed);
    }

    private static void FinishVisual(GameObject placed)
    {
        foreach (var part in placed.GetComponentsInChildren<MeshRenderer>())
        {
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
            part.receiveShadows = true;
        }
    }
}
