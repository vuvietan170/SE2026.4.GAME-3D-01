using System;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class V31MidnightAuthor
{
    private static T[] All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    public static void Apply()
    {
        const string path = "Assets/_Project/Scenes/Floor01_Prototype.unity";
        var scene = EditorSceneManager.OpenScene(path);
        var adventure = All<T3Expansion>(scene).Single();
        if (adventure.prologue) throw new InvalidOperationException("Midnight scene is already authored.");
        V22T3Environment.LoadPrefabs();
        var route = new GameObject("V31 • Lối kỹ thuật").transform;
        RetireArcade(scene, adventure);
        Bridge(scene, route);
        var intro = new GameObject("V31 • Ca trực cuối").AddComponent<MidnightPrologue>();
        intro.expansion = adventure;
        adventure.prologue = intro;
        intro.dayGuard = adventure.entry.guards.First(guard => guard && !guard.IsDog);
        intro.seat = Mark(intro.transform, "Day spawn", new Vector3(11.4f, 1.08f, 48.3f), 90);
        intro.guardMark = Mark(intro.transform, "Day duty officer", new Vector3(13.2f, 1.08f, 48.4f), -90);
        intro.workDesk = Mark(intro.transform, "LAB deadline computer", new Vector3(17.15f, 1.08f, 47.4f), 180);
        intro.exitInside = Mark(intro.transform, "LAB interior emergency release", new Vector3(8.5f, 1.08f, 55f), -90);
        intro.exitOutside = Mark(intro.transform, "LAB safe corridor", new Vector3(4.6f, 1.08f, 55f), 0);
        Physics.SyncTransforms();
        FitSafe(adventure.entry.player, intro.seat);
        FitSafe(adventure.entry.player, intro.workDesk);
        FitSafe(adventure.entry.player, intro.exitInside);
        FitSafe(adventure.entry.player, intro.exitOutside);
        V22T3Environment.Mount("TeacherDesk", intro.transform, "Bàn ca cuối • LAB",
            new Vector3(17.15f, .45f, 46.32f), new Vector3(1.6f, .90f, .62f), Quaternion.identity);
        var pc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/T3Industrial/OfficeDesk/ComputerDesk.fbx");
        if (pc && pc.GetComponentInChildren<MeshRenderer>())
            V22T3Environment.Mount(pc, intro.transform, "Máy bàn đồ án",
                new Vector3(17.15f, 1.15f, 46.33f), new Vector3(.55f, .48f, .32f), Quaternion.identity);
        else
            V22T3Environment.Mount("TelevisionCart", intro.transform, "Thiết bị xem màn hình",
                new Vector3(17.15f, 1.13f, 46.35f), new Vector3(.48f, .44f, .28f), Quaternion.identity);
        var display = Mark(intro.transform, "Màn hình điểm danh", new Vector3(17.15f, 1.36f, 46.55f), 180);
        intro.screen = Label(display, "LAB • MÁY BÀN", .0185f, new Color(.75f, .92f, .81f));
        intro.screen.gameObject.SetActive(false);
        Label(Mark(intro.transform, "Chốt khẩn", intro.exitInside.position + Vector3.up * .72f, 90),
            "LỐI RA KHẨN", .021f, new Color(.82f, .80f, .63f));
        intro.daylight = Mark(intro.transform, "Ánh sáng chiều xuyên cửa sổ", new Vector3(21.3f, 4.1f, 49.8f)).gameObject.AddComponent<Light>();
        intro.daylight.type = LightType.Point;
        intro.daylight.color = new Color(1f, .91f, .78f);
        intro.daylight.intensity = 30f;
        intro.daylight.range = 17f;
        intro.daylight.enabled = false;
        intro.monitorLight = Mark(intro.transform, "Ánh máy tính", new Vector3(17.15f, 1.62f, 46.83f)).gameObject.AddComponent<Light>();
        intro.monitorLight.type = LightType.Point;
        intro.monitorLight.color = new Color(.48f, .76f, .67f);
        intro.monitorLight.intensity = .85f;
        intro.monitorLight.range = 2.5f;
        intro.monitorLight.enabled = false;
        intro.dayRoom = Mark(intro.transform, "Âm thanh sinh hoạt ban ngày", intro.seat.position).gameObject.AddComponent<AudioSource>();
        intro.dayRoom.clip = Clip("Ambient/Office.wav");
        intro.dayRoom.volume = .29f;
        intro.dayRoom.loop = true;
        intro.dayRoom.playOnAwake = false;
        intro.pa = Mark(intro.transform, "Loa trực LAB", new Vector3(16f, 2.7f, 48f)).gameObject.AddComponent<AudioSource>();
        intro.pa.playOnAwake = false;
        intro.pa.spatialBlend = .67f;
        intro.pa.maxDistance = 13;
        intro.tone = Clip("SFX/Alert.wav");
        intro.chair = Clip("SFX/Latch.wav");
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("V31 scene save failed.");
        Debug.Log($"[V31 scene] Day spawn {intro.seat.position}; guard {intro.guardMark.position}; desk {intro.workDesk.position}; exit {intro.exitOutside.position}");
    }

    private static void RetireArcade(Scene scene, T3Expansion adventure)
    {
        foreach (var station in All<T3Station>(scene))
        {
            if (station.role == T3Station.Role.Gadget && station.index < 3)
                station.gameObject.SetActive(false);
            if (station.role == T3Station.Role.Cameras) station.label = "Gạt cầu dao nguồn camera";
            if (station.role == T3Station.Role.Archive) station.label = "Chép hồ sơ điểm danh 2018 vào USB";
            if (station.role == T3Station.Role.Gadget && station.index == 3) station.label = "Lon rỗng";
            if (station.role == T3Station.Role.Information)
            {
                string text = (station.body + station.label).ToLowerInvariant();
                if (text.Contains("thảm") || text.Contains("drone") || text.Contains("phá sóng") || text.Contains("tàng hình"))
                {
                    station.label = "Sơ đồ bảo trì";
                    station.body = "Dùng cầu thang bộ, lối kỹ thuật và cầu đi bộ. Cầu dao phòng trực cắt nguồn camera.";
                }
            }
        }
        foreach (var hazard in All<T3Hazard>(scene))
            if (hazard.kind != T3Hazard.Kind.Void && hazard.kind != T3Hazard.Kind.Landing)
                hazard.gameObject.SetActive(false);
        foreach (var scout in All<T3Scanner>(scene).Where(scanner => scanner.mobile)) scout.gameObject.SetActive(false);
        foreach (var robot in All<T3SecurityRobot>(scene)) robot.gameObject.SetActive(false);
        foreach (var transform in All<Transform>(scene))
        {
            string name = transform.name.ToUpperInvariant();
            if (name.Contains("KHU VỰC BAY") || name == "HỘP PHÁT LASER" ||
                name == "LASER XOAY CÓ ĐÈN TIỀN CẢNH" || name.StartsWith("TRAP • INSULATED TERMINAL"))
                transform.gameObject.SetActive(false);
        }
        foreach (var label in All<Text>(scene).Where(t => t.text.Contains("KHU VỰC BAY")))
            label.text = label.text.Replace("KHU VỰC BAY", "LỐI KỸ THUẬT");
        for (int i = 0; i < 3; i++) adventure.gadgetModels[i].SetActive(false);
    }

    private static void Bridge(Scene scene, Transform path)
    {
        foreach (var drop in All<T3Hazard>(scene).Where(h => h.kind == T3Hazard.Kind.Void))
        {
            var gap = drop.GetComponent<BoxCollider>().bounds;
            var span = Mark(path, "Sàn cầu kỹ thuật có gờ chống trượt",
                new Vector3(gap.center.x, 10.747f, gap.center.z - 1.68f));
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/WorldV25/Electrical/Cabinet.mat");
            var meshFilter = span.gameObject.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var visual = span.gameObject.AddComponent<MeshRenderer>();
            visual.sharedMaterial = material;
            span.localScale = new Vector3(gap.size.x + .54f, .12f, 1.64f);
            span.gameObject.AddComponent<BoxCollider>();
            for (int side = -1; side <= 1; side += 2)
                V22T3Environment.Mount("Baseboard", path, "Gờ sàn cầu bảo trì",
                    span.position + Vector3.forward * side * .76f + Vector3.up * .07f,
                    new Vector3(span.localScale.x, .08f, .085f), Quaternion.identity);
            Label(Mark(path, "Nhãn cầu", new Vector3(gap.min.x - .65f, 12.03f, span.position.z - .65f), 180),
                "CẦU BẢO TRÌ", .027f, new Color(.82f, .85f, .75f));
            Debug.Log($"[V31 path] Bridge {span.position} size {span.localScale}; void trigger retained.");
        }
    }

    private static void FitSafe(CharacterController actor, Transform mark)
    {
        Vector3 start = mark.position;
        float radius = actor.radius - .04f;
        var y = Vector3.up * (actor.height * .5f - actor.radius);
        foreach (float x in new[] { 0f, -.35f, .35f, -.7f, .7f })
        foreach (float z in new[] { 0f, -.35f, .35f, -.7f, .7f })
        {
            var point = start + new Vector3(x, 0, z);
            var center = point + actor.center;
            if (Physics.CheckCapsule(center - y, center + y, radius, ~0, QueryTriggerInteraction.Ignore) ||
                !Physics.SphereCast(center - y, radius, Vector3.down, out _, .3f, ~0, QueryTriggerInteraction.Ignore)) continue;
            mark.position = point;
            return;
        }
        throw new InvalidOperationException("No standing clearance at " + mark.name);
    }

    private static AudioClip Clip(string path) =>
        AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/{path}");

    private static Transform Mark(Transform parent, string name, Vector3 point, float yaw = 0)
    {
        var mark = new GameObject(name).transform;
        mark.SetParent(parent);
        mark.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
        return mark;
    }

    private static TextMesh Label(Transform mark, string text, float size, Color color)
    {
        var label = mark.gameObject.AddComponent<TextMesh>();
        label.text = text;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 46;
        label.characterSize = size;
        label.color = color;
        return label;
    }
}
