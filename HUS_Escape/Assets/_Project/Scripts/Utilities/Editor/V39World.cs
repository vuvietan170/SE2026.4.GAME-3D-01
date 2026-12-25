using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string V39SceneRoot = "V39 • Apparitions and campus interiors";

    public static void Preview39() => Author39Scenes(false);

    public static void Author39() => Author39Scenes(true);

    public static void Repair39CampusAnchor()
    {
        var scene = Open("Campus");
        var before = Snapshot(scene);
        var beat = All<MidnightEvent>(scene).Single(item => item.eventIndex == 2);
        if (!beat.apparition || !beat.fixture || beat.fixture.name != "Ánh sáng tầng ba nhìn từ sân")
            throw new InvalidDataException("The V39 Campus encounter is missing.");
        // The light is an independent anchor. The silhouette is a child of the relocated trigger.
        beat.apparition.transform.position = beat.fixture.transform.position + new Vector3(0, -.77f, -.17f);
        Check38_1(scene, before);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Campus anchor.");
        Debug.Log($"[V39 anchor] silhouette={beat.apparition.transform.position:F2}; light={beat.fixture.transform.position:F2}");
    }


    private static void Author39Scenes(bool save)
    {
        string output = EvidencePath();
        V22T3Environment.LoadPrefabs();
        foreach (string area in Areas)
        {
            var scene = Open(area);
            if (scene.GetRootGameObjects().Any(root => root.name == V39SceneRoot))
                throw new InvalidDataException($"V39 is already authored in {scene.name}.");
            var original = Snapshot(scene);
            var root = new GameObject(V39SceneRoot).transform;
            var beats = All<MidnightEvent>(scene).OrderBy(beat => beat.eventIndex).ToArray();
            if (beats.Length > 0) Bind39Director(root, beats);
            if (area == "Floor01")
            {
                CaptureSample(output, "V39_before");
                Author39Floor(scene, root, beats);
                CaptureSample(output, "V39_after");
            }
            else if (area == "Campus") Author39Campus(scene, root, beats.Single());
            else Author39Office(scene, root);
            Check38_1(scene, original);
            if (save && !EditorSceneManager.SaveScene(scene))
                throw new IOException($"Unable to save {scene.path}.");
            Debug.Log($"[V39] {scene.name}: {beats.Length} directed encounters. Save scene={save}.");

        }
    }

    private static void Bind39Director(Transform root, MidnightEvent[] beats)
    {
        var director = root.gameObject.AddComponent<HorrorDirector>();
        var edit = new SerializedObject(director);
        var timeline = edit.FindProperty("encounters");
        timeline.arraySize = beats.Length;
        for (int i = 0; i < beats.Length; i++)
            timeline.GetArrayElementAtIndex(i).objectReferenceValue = beats[i];
        edit.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Author39Office(Scene scene, Transform root)
    {
        var desk = All<MeshRenderer>(scene).Single(item => item.name == "Reception_Counter");
        var b = desk.bounds;
        var filing = Group(root, "Khu chờ và quầy hồ sơ");
        foreach (float x in new[] { b.min.x + .38f, b.max.x - .38f })
            Mount("Pilaster", filing, "Cột khung quầy", new Vector3(x, 2.67f, b.min.z + .08f),
                new Vector3(.17f, 3.03f, .18f), Quaternion.identity);
        Mount("WallHalfPanel", filing, "Dầm khung tiếp nhận",
            new Vector3(b.center.x, 4.11f, b.min.z + .08f), new Vector3(b.size.x, .20f, .27f), Quaternion.identity);
    }

    private static void Author39Floor(Scene scene, Transform root, MidnightEvent[] beats)
    {
        var byId = beats.ToDictionary(beat => beat.eventIndex);
        var hall = byId[0];
        Configure39(hall, .97f, .30f, .44f, 1.15f, true);
        hall.requiresSight = false;
        hall.movement = ApparitionMovement.Shadow;
        var lamps = All<Light>(scene).Where(light => light.enabled && light.type != LightType.Directional &&
                light.transform.position.y is > 1.8f and < 5.4f &&
                Mathf.Abs(light.transform.position.x) < 6.5f &&
                light.transform.position.z is > 52f and < 67f && light != hall.fixture)
            .OrderBy(light => light.transform.position.z).Take(3).ToArray();
        var hallConfig = new SerializedObject(hall);
        var sequence = hallConfig.FindProperty("corridorFixtures");
        sequence.arraySize = lamps.Length;
        for (int i = 0; i < lamps.Length; i++)
            sequence.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
        hallConfig.ApplyModifiedPropertiesWithoutUndo();

        // Keep the authored corridor whisper as a low-intensity beat between apparitions.
        byId[1].audioVolume = .24f;
        var classroom = byId[3];
        Configure39(classroom, .28f, .72f, .32f, 1.22f, true);
        classroom.movement = ApparitionMovement.Legacy;
        classroom.hoverHeight = 0;
        var chair = classroom.alteredSet
            ? classroom.alteredSet.GetComponentsInChildren<MeshRenderer>(true)
                .FirstOrDefault(renderer => renderer.name.Contains("chair", StringComparison.OrdinalIgnoreCase))
            : null;
        if (chair && !chair.GetComponentInChildren<Collider>())
        {
            var chairConfig = new SerializedObject(classroom);
            chairConfig.FindProperty("rockingChair").objectReferenceValue = chair.transform;
            chairConfig.ApplyModifiedPropertiesWithoutUndo();
        }

        var lab = byId[4];
        Configure39(lab, .12f, .22f, .34f, .69f, true);
        lab.movement = ApparitionMovement.Legacy;
        lab.requiresSight = false;
        lab.shadowEnd = null;

        var door = byId[5];
        Configure39(door, .52f, .18f, .47f, 1.35f, false);
        door.movement = ApparitionMovement.Shadow;

        var stairs = byId[6];
        stairs.movement = ApparitionMovement.StairDrop;
        stairs.apparition.transform.position += Vector3.up * 2.1f;
        stairs.sound = byId[7].sound;
        stairs.cueDelay = .43f;
        stairs.audioVolume = .28f;
        Configure39(stairs, .18f, .20f, .52f, 1.02f, true);

        var turn = byId[7];
        turn.movement = ApparitionMovement.Legacy;
        turn.requiresSight = false;
        turn.shadowEnd = null;
        turn.hoverHeight = 0;
        turn.apparition.transform.position = turn.transform.position + new Vector3(-1.58f, -.75f, -.47f);
        turn.sound = byId[1].sound;
        turn.cueDelay = .06f;
        turn.audioVolume = .34f;
        Configure39(turn, .12f, .10f, .26f, .57f, true, true);
        Add39Key(scene);
        Add39LabStations(scene, root);
        Debug.Log($"[V39] Hall switches {lamps.Length} fixtures, classroom rockable chair={chair != null}.");
    }

    private static void Configure39(MidnightEvent beat, float reveal, float hold, float travel, float duration,
        bool sight, bool lookBack = false)
    {
        var edit = new SerializedObject(beat);
        edit.FindProperty("revealDelay").floatValue = reveal;
        edit.FindProperty("apparitionHold").floatValue = hold;
        edit.FindProperty("apparitionTravel").floatValue = travel;
        edit.FindProperty("minimumDuration").floatValue = duration;
        edit.FindProperty("cameraSightline").boolValue = sight;
        edit.FindProperty("watchForLookBack").boolValue = lookBack;
        edit.FindProperty("fadeIn").floatValue = .13f;
        edit.FindProperty("fadeOut").floatValue = .22f;
        edit.FindProperty("withdrawDistance").floatValue = 0;
        edit.FindProperty("lostSightGrace").floatValue = 0;
        edit.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Author39Campus(Scene scene, Transform root, MidnightEvent beat)
    {
        // Leave the surveyed route and patrol intact. Stage the light high on the existing facade.
        var windowPanel = All<MeshRenderer>(scene)
            .Where(r => r.enabled && r.gameObject.activeInHierarchy &&
                r.name.Contains("Window", StringComparison.OrdinalIgnoreCase) &&
                r.bounds.center.y > 7.5f && Mathf.Abs(r.bounds.center.x) < 10 &&
                Mathf.Abs(r.bounds.center.z) < 2 && r.bounds.size.y > .8f && r.bounds.size.x > .7f)
            .OrderBy(r => Mathf.Abs(r.bounds.center.x + 5))
            .FirstOrDefault();
        if (!windowPanel)
        {
            foreach (var candidate in All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy &&
                         Mathf.Abs(r.bounds.center.x) < 10 && r.bounds.center.y > 6.5f && Mathf.Abs(r.bounds.center.z) < 2).Take(25))
                Debug.Log($"[V39 facade] {candidate.name} at {candidate.bounds.center:F2} / {candidate.bounds.size:F2}");
            Debug.LogWarning("[V39] T3 facade window fitting needs visual review.");
            return;
        }
        var bounds = windowPanel.bounds;
        var outside = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z);
        beat.transform.position = new Vector3(-4.4f, 1.05f, 10.2f);
        var mixer = beat.soundBus;
        V37Production.Replace(beat, true, true, outside + new Vector3(0, -.61f, .04f), Quaternion.identity);
        beat.soundBus = mixer;
        beat.apparition.transform.localScale = new Vector3(.69f, .71f, .075f);
        beat.movement = ApparitionMovement.Legacy;
        beat.radius = 7f;
        beat.alteredSet = null;
        Configure39(beat, .35f, .33f, .45f, 1.45f, true);
        var window = new GameObject("Ánh sáng tầng ba nhìn từ sân").AddComponent<Light>();
        window.transform.SetParent(root);
        window.transform.position = outside + new Vector3(0, .16f, .21f);
        window.transform.rotation = Quaternion.Euler(8, 0, 0);
        window.type = LightType.Spot;
        window.color = new Color(.78f, .84f, .98f);
        window.range = 5f;
        window.spotAngle = 44f;
        window.intensity = 5f;
        window.enabled = false;
        Debug.Log($"[V39] Third-floor figure fitted to {windowPanel.name} at {outside:F2}.");
        beat.fixture = window;
        beat.hideLightUntilEvent = true;
        beat.cueDelay = .2f;
        beat.audioVolume = .22f;
    }

    private static void Add39Key(Scene scene)
    {
        var keyModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/V39/BrassDoorKey.fbx");
        if (!keyModel) { Debug.LogWarning("[V39] Key asset awaiting compatible import."); return; }
        var pickup = All<PickupItem>(scene).Single(item => item.ItemId == "Key_A101");
        var old = pickup.GetComponentsInChildren<MeshRenderer>(true)
            .FirstOrDefault(renderer => renderer.enabled && !renderer.name.Contains("Label", StringComparison.OrdinalIgnoreCase));
        if (!old) throw new InvalidDataException("A101 pickup visual not found.");
        var b = old.bounds;
        var visual = V22T3Environment.Mount(keyModel, pickup.transform, "Chìa đồng phòng A101",
            new Vector3(b.center.x, b.min.y + .022f, b.center.z), new Vector3(.145f, .03f, .052f),
            Quaternion.identity);
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/V39/BrassKey_URP.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(.68f, .50f, .25f));
            material.SetFloat("_Metallic", .62f);
            material.SetFloat("_Smoothness", .53f);
            AssetDatabase.CreateAsset(material, "Assets/_Project/Art/V39/BrassKey_URP.mat");
        }
        foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
        old.enabled = false;
    }

    private static void Add39LabStations(Scene scene, Transform root)
    {
        // Use the established lab layout. Fit new cable trays below existing desks, outside the student aisle.
        var lab = All<Transform>(scene).SingleOrDefault(node => node.name == "Dãy máy tính và lối đi giữa");
        var duct = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV25/Duct/Duct.fbx");
        if (lab && duct)
        {
            var laboratory = Group(root, "Hạ tầng dây và thiết bị phòng máy");
            var desks = lab.Cast<Transform>()
                .Select(row => row.Find("Bàn máy tính"))
                .Where(desk => desk && desk.TryGetComponent<BoxCollider>(out _))
                .ToArray();
            foreach (var desk in desks)
            {
                var b = desk.GetComponent<BoxCollider>().bounds;
                V25Environment.Place(duct, "Duct",
                    renderer => renderer.name.EndsWith("_fastener_01.025", StringComparison.Ordinal),
                    laboratory, "Máng dây gắn dưới mặt bàn",
                    new Vector3(b.center.x, b.max.y - .09f, b.min.z + .12f),
                    new Vector3(b.size.x * .73f, .095f, .11f), Quaternion.identity);
            }
            Debug.Log($"[V39] Routed trays under {desks.Length} existing workstations.");
        }
        var trim = All<MeshRenderer>(scene).Where(mesh => mesh.enabled &&
            mesh.name.StartsWith("ExitRoute_Arrow", StringComparison.Ordinal) &&
            mesh.bounds.center.y < .20f && Mathf.Abs(mesh.bounds.center.x) < 4.5f &&
            mesh.bounds.center.z is > 62f and < 67f).ToArray();
        foreach (var stencil in trim) stencil.enabled = false;
        Debug.Log($"[V39] Retired {trim.Length} floor arrows adjacent to existing vestibule signs.");
    }
}