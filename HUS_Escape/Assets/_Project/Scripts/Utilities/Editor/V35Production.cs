using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class V35Production
{
    private const string Folder = "Assets/_Project/Art/V35";
    private const string Scenes = "Assets/_Project/Scenes/";

    public static void Apply()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Art", "V35");
        V22T3Environment.LoadPrefabs();
        var capture = AssetDatabase.LoadAssetAtPath<MidnightCaptureArt>("Assets/_Project/Resources/V34/CaptureArt.asset");
        if (!capture) throw new FileNotFoundException("Guard capture library missing.");
        capture.fall = V34QualityReview.CaptureTake("Death01");
        EditorUtility.SetDirty(capture);
        var floor = EditorSceneManager.OpenScene(Scenes + "Floor01_Prototype.unity");
        var roots = floor.GetRootGameObjects();
        var cinematic = roots.SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var journey = roots.SelectMany(root => root.GetComponentsInChildren<JourneySceneEntry>(true)).Single();
        AddTerminal(cinematic);
        AddKeyboard(cinematic);
        StyleApparitions(roots);
        AddStoryBeats(cinematic, journey, roots);
        LogClassroomSpawn(journey);
        var exterior = cinematic.campusSet.GetComponentsInChildren<Transform>(true);
        AddStudentCommons(exterior);
        BuildSkyline(exterior);
        if (!EditorSceneManager.SaveScene(floor)) throw new IOException("Could not save Floor01.");

        var campus = EditorSceneManager.OpenScene(Scenes + "Campus_Prototype.unity");
        var outside = campus.GetRootGameObjects();
        var placements = outside.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var counter = AddStudentCommons(placements);
        BuildSkyline(placements);
        if (counter)
        {
            var box = counter.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1.42f, .84f, .64f);
            var points = outside.Where(root => root.name.StartsWith("Patrol_Waypoint_", StringComparison.Ordinal))
                .OrderBy(point => point.name).Select(point => point.transform.position).ToArray();
            if (points.Length < 2) throw new InvalidDataException("Campus patrol marks are missing.");
            Physics.SyncTransforms();
            for (int i = 0; i < points.Length; i++)
                for (int j = 0; j <= 20; j++)
                    if (box.bounds.SqrDistance(Vector3.Lerp(points[i], points[(i + 1) % points.Length], j / 20f)) < .60f * .60f)
                        throw new InvalidDataException("The commons counter obstructs the Campus patrol.");
        }
        if (!EditorSceneManager.SaveScene(campus)) throw new IOException("Could not save Campus.");
        AssetDatabase.SaveAssets();
    }

    private static void LogClassroomSpawn(JourneySceneEntry entry)
    {
        var anchor = entry.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<MidnightEvent>(true))
            .Single(beat => beat.eventIndex == 3);
        var ghost = anchor.apparition.transform.position + Vector3.up * .85f;
        // Use the same capsule test as loading a player checkpoint.
        var safePosition = entry.floorSave.GetType().GetMethod("SafePosition",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Physics.SyncTransforms();
        for (int dz = -10; dz <= 10; dz++)
            for (int dx = -10; dx <= 10; dx++)
            {
                var sample = anchor.transform.position + new Vector3(dx * .22f, .9f, dz * .22f);
                if (!Physics.Raycast(sample, Vector3.down, out var ground, 2.5f, ~0, QueryTriggerInteraction.Ignore) ||
                    ground.normal.y < .88f || ground.point.y > .30f) continue;
                var position = ground.point + Vector3.up * .075f;
                float distance = Vector3.Distance(position, anchor.transform.position);
                if (distance is < 1.42f or > 2.4f ||
                    !(bool)safePosition.Invoke(entry.floorSave, new object[] { position }) ||
                    Physics.Linecast(position + Vector3.up * 1.2f, ghost, ~0, QueryTriggerInteraction.Ignore)) continue;
                var look = Vector3.ProjectOnPlane(ghost - position, Vector3.up);
                float yaw = Quaternion.LookRotation(look).eulerAngles.y;
                Debug.Log(FormattableString.Invariant($"[V35 checkpoint] Classroom spawn={position.x:F3},{position.y:F3},{position.z:F3} yaw={yaw:F3}"));
                return;
            }
        Debug.LogWarning("[V35 checkpoint] No automatic classroom viewing position cleared the capsule test.");
    }

    private static void BuildSkyline(Transform[] transforms)
    {
        var old = transforms.FirstOrDefault(item => item.name == "Dãy nhà xa bên ngoài cổng");
        if (!old) return;
        const string name = "V35 • Dãy nhà lắp ghép ngoài cổng";
        if (old.Find(name)) return;
        const string asset = "Assets/ThirdParty/V35Danchi/";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(asset + "Danchi5Floor.fbx");
        if (!model) throw new FileNotFoundException(asset + "Danchi5Floor.fbx");
        var road = old.parent.Find("Mặt đường ngoài cổng");
        Vector3 center = road.position;
        // Instantiate the FBX root so the imported Z-up conversion is retained.
        var block = (GameObject)PrefabUtility.InstantiatePrefab(model, old);
        block.name = name;
        var shell = block.GetComponentsInChildren<MeshRenderer>(true).Single();
        if (shell.bounds.size.y < shell.bounds.size.z)
            block.transform.rotation = Quaternion.Euler(-90, 0, 0);
        block.transform.rotation = Quaternion.Euler(0, 180, 0) * block.transform.rotation;
        block.transform.localScale *= 44f / shell.bounds.size.x;
        var fitted = shell.bounds;
        if (fitted.size.y is < 12f or > 15f || fitted.size.z is < 8f or > 13f)
            throw new InvalidDataException($"Unexpected assembled block axes: {fitted.size}.");
        block.transform.position += new Vector3(-4.5f, center.y + fitted.extents.y, center.z + 16.8f) - fitted.center;
        var stucco = ArchitectureSurface("Skyline stucco", asset + "T_building-stucco-white_BaseColor.png", new Color(.70f, .68f, .61f));
        var concrete = ArchitectureSurface("Skyline concrete", asset + "T_concrete-cast-pale_BaseColor.png", new Color(.68f, .70f, .66f));
        var glazing = ArchitectureSurface("Skyline glazing", null, new Color(.14f, .19f, .21f));
        var metal = ArchitectureSurface("Skyline railings", null, new Color(.45f, .48f, .49f));
        foreach (var renderer in block.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterials = renderer.sharedMaterials.Select(slot =>
            {
                string surface = slot ? slot.name : "";
                if (surface.Contains("glass", StringComparison.OrdinalIgnoreCase)) return glazing;
                if (surface.Contains("frame", StringComparison.OrdinalIgnoreCase) || surface.Contains("rail", StringComparison.OrdinalIgnoreCase)) return metal;
                return surface.Contains("wall", StringComparison.OrdinalIgnoreCase) ? stucco : concrete;
            }).ToArray();
        }
        foreach (Transform member in old)
            if (member != block.transform) member.gameObject.SetActive(false);
        Debug.Log($"[V35 Campus] Replaced the old skyline with the assembled modular facade beyond z={center.z + 10.35f:F2}.");
    }

    private static Material ArchitectureSurface(string name, string texture, Color tint)
    {
        var path = $"{Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
        if (texture != null) material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", .18f);
        material.SetFloat("_Cull", 0);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void StyleApparitions(GameObject[] roots)
    {
        var effect = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Apparition.shader");
        if (!effect) throw new FileNotFoundException("Apparition shader missing.");
        var beats = roots.SelectMany(root => root.GetComponentsInChildren<MidnightEvent>(true));
        foreach (var beat in beats.Where(beat => beat.apparition))
            foreach (var renderer in beat.apparition.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(original =>
                {
                    if (!original || original.shader == effect || !original.HasProperty("_BaseMap")) return original;
                    var texture = original.GetTexture("_BaseMap");
                    string path = $"{Folder}/Apparition {(texture ? texture.name : "fabric")}.mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material) return material;
                    material = new Material(effect);
                    material.SetTexture("_BaseMap", texture);
                    AssetDatabase.CreateAsset(material, path);
                    return material;
                }).ToArray();
            }
    }

    private static void AddKeyboard(MidnightCinematic film)
    {
        const string path = "Assets/ThirdParty/V35Keyboard/";
        var binding = new SerializedObject(film.GetComponent<CinematicSeatedMocap>());
        var prop = (Transform)binding.FindProperty("deskKeyboard").objectReferenceValue;
        if (prop.name == "V35 • Bàn phím theo mocap") return;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path + "elec-kbd-kit_full-size.fbx");
        if (!model) throw new FileNotFoundException("Elec Kbd Kit model missing.", path);
        var old = prop.GetComponent<Renderer>();
        var bounds = old.bounds;
        var top = bounds.max.y;
        if (prop.Find("Bàn phím 104 phím") is Transform previous) Object.DestroyImmediate(previous.gameObject);
        var keyboard = (GameObject)PrefabUtility.InstantiatePrefab(model, prop.parent);
        keyboard.name = "V35 • Bàn phím theo mocap";
        var part = keyboard.GetComponentInChildren<MeshRenderer>(true);
        if (part.bounds.size.y > part.bounds.size.z)
            keyboard.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var before = part.bounds.size;
        keyboard.transform.localScale = Vector3.Scale(keyboard.transform.localScale,
            new Vector3(.434f / before.x, .94f, .94f));
        keyboard.transform.position += new Vector3(bounds.center.x, top - part.bounds.extents.y, bounds.center.z) - part.bounds.center;
        string matPath = Folder + "/Full-size keyboard.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path + "T_elec-kbd-kit_full-size_BaseColor.png"));
            material.SetFloat("_Smoothness", .26f);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path + "Keyboard-mask.png");
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "Keyboard-mask.png");
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            AssetDatabase.CreateAsset(material, matPath);
        }
        var parts = keyboard.GetComponentsInChildren<MeshRenderer>(true);
        if (parts.Length == 0) throw new InvalidDataException("No renderers in the keyboard model.");
        foreach (var piece in parts)
            piece.sharedMaterials = piece.sharedMaterials.Select(_ => material).ToArray();
        var boundsArray = binding.FindProperty("keyboardGeometry");
        boundsArray.arraySize = parts.Length;
        for (int i = 0; i < parts.Length; i++) boundsArray.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
        binding.FindProperty("deskKeyboard").objectReferenceValue = keyboard.transform;
        binding.ApplyModifiedPropertiesWithoutUndo();
        old.enabled = false;
        Debug.Log($"[V35 workstation] Fitted the .434 m keyboard with {parts.Length} rendered parts at key height {top:F3} m.");
    }

    private static void AddTerminal(MidnightCinematic cinematic)
    {
        var track = new SerializedObject(cinematic.GetComponent<CinematicSeatedMocap>());
        if (track.FindProperty("terminal").objectReferenceValue is CinematicTerminalDisplay previous)
        {
            if (previous.GetComponentsInChildren<CinematicTerminalDisplay>(true).Length == 1) return;
            Object.DestroyImmediate(previous.gameObject);
            track.Update();
        }
        var old = (TextMesh)track.FindProperty("deskDisplay").objectReferenceValue;
        old.GetComponent<Renderer>().enabled = false;
        const float height = .184f;
        var parent = new GameObject("IDE • workstation screen").transform;
        parent.SetParent(old.transform, false);
        parent.localPosition = Vector3.back * .006f;
        Panel(parent, "Editor canvas", Vector2.zero, new Vector2(.316f, height), Palette("IDE editor", new Color(.041f, .057f, .079f)));
        Panel(parent, "Title strip", new Vector2(0, .079f), new Vector2(.316f, .025f), Palette("IDE chrome", new Color(.087f, .125f, .177f)));
        Panel(parent, "Project sidebar", new Vector2(-.118f, .002f), new Vector2(.080f, .128f), Palette("IDE chrome", new Color(.087f, .125f, .177f)));
        Panel(parent, "Status strip", new Vector2(0, -.076f), new Vector2(.316f, .027f), Palette("IDE status", new Color(.074f, .164f, .25f)));
        var content = new SerializedObject(parent.gameObject.AddComponent<CinematicTerminalDisplay>());
        Text(content, old, parent, "tabs", new Vector3(-.145f, .079f, -.004f), .0033f, TextAnchor.MiddleLeft);
        Text(content, old, parent, "files", new Vector3(-.148f, .061f, -.004f), .00245f, TextAnchor.UpperLeft);
        Text(content, old, parent, "editor", new Vector3(-.070f, .051f, -.004f), .0032f, TextAnchor.UpperLeft);
        Text(content, old, parent, "output", new Vector3(-.147f, -.075f, -.004f), .003f, TextAnchor.MiddleLeft);
        content.ApplyModifiedPropertiesWithoutUndo();
        track.FindProperty("terminal").objectReferenceValue = parent.GetComponent<CinematicTerminalDisplay>();
        track.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Text(SerializedObject binding, TextMesh template, Transform parent, string name, Vector3 at, float size, TextAnchor anchor)
    {
        var label = new GameObject(name).AddComponent<TextMesh>();
        label.transform.SetParent(parent, false);
        label.transform.SetLocalPositionAndRotation(at, Quaternion.identity);
        label.transform.localScale = Vector3.one;
        label.characterSize = size;
        label.color = new Color(.80f, .86f, .95f);
        label.fontSize = 48;
        label.font = template.font;
        label.text = "";
        label.richText = true;
        label.alignment = TextAlignment.Left;
        label.anchor = anchor;
        label.GetComponent<Renderer>().sharedMaterial = template.GetComponent<Renderer>().sharedMaterial;
        binding.FindProperty(name).objectReferenceValue = label;
    }

    private static Material Palette(string name, Color color)
    {
        var path = $"{Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Panel(Transform parent, string name, Vector2 center, Vector2 size, Material material)
    {
        var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
        panel.name = name;
        panel.transform.SetParent(parent, false);
        panel.transform.localPosition = new Vector3(center.x, center.y, name == "Editor canvas" ? 0 : -.001f);
        panel.transform.localScale = new Vector3(size.x, size.y, 1);
        Object.DestroyImmediate(panel.GetComponent<Collider>());
        var renderer = panel.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.sharedMaterial = material;
    }

    private static void AddStoryBeats(MidnightCinematic film, JourneySceneEntry journey, GameObject[] roots)
    {
        if (roots.Any(root => root.name == "V35 • Hồ sơ điểm danh")) return;
        var all = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var clue = all.First(mark => mark.name == "A102_Clue_C");
        var exit = all.First(mark => mark.name == "Floor01_CampusExit");
        var ghost = roots.SelectMany(root => root.GetComponentsInChildren<MidnightEvent>(true)).Single(item => item.eventIndex == 0);
        var rootGroup = new GameObject("V35 • Hồ sơ điểm danh").transform;

        var classroom = Event(rootGroup, journey, 3, clue.position, "clue:A102:C", "Paper");
        classroom.title = "TRANG CUỐI SỔ ĐIỂM DANH";
        classroom.message = "Biên bản năm 2018. Ba mảnh ghi chú A, B và C thuộc cùng một trang. " +
                            "Ai đó đã tách thứ tự ra khỏi sổ, nhưng dòng tên cuối cùng vẫn có dấu mực mới.";
        classroom.radius = 3.0f;
        classroom.alteredSet = new GameObject("Lớp học trong sổ lưu");
        classroom.alteredSet.transform.SetParent(classroom.transform, false);
        var stage = classroom.alteredSet.transform;
        V22T3Environment.Mount("Paper", stage, "Trang sổ năm 2018", clue.position + new Vector3(.1f, .07f, -.18f),
            new Vector3(.21f, .016f, .30f), Quaternion.identity);
        var shadow = Object.Instantiate(ghost.apparition, stage);
        shadow.name = "Sinh viên của lớp cũ";
        var hint = clue.position + new Vector3(.45f, 0f, 1.05f);
        if (Physics.Raycast(hint + Vector3.up * .8f, Vector3.down, out var floor, 3f, ~0, QueryTriggerInteraction.Ignore))
            hint.y = floor.point.y + .04f;
        shadow.transform.SetPositionAndRotation(hint, Quaternion.Euler(0, 190, 0));
        classroom.apparition = shadow;
        classroom.motion = film.walk;
        var lamp = new GameObject("Ánh sáng lớp cũ").AddComponent<Light>();
        lamp.transform.SetParent(classroom.transform, false);
        lamp.transform.position = hint + Vector3.up * 1.68f;
        lamp.color = new Color(.63f, .73f, .82f);
        lamp.range = 3.2f;
        lamp.intensity = 1.4f;
        lamp.shadows = LightShadows.None;
        classroom.fixture = lamp;
        Duration(classroom, 3.5f);
        stage.gameObject.SetActive(false);

        var terminal = Event(rootGroup, journey, 4, film.work.position + new Vector3(0, .85f, -.1f), "lab:data", "Computer");
        terminal.title = "MÁY CHỦ ĐIỂM DANH";
        terminal.message = "00:07 — Tài khoản Điểm Danh đã mở nhật ký năm 2018. Dòng cuối đã đổi sang tên Minh An. " +
                           "Bản gốc vẫn nằm trong kho dữ liệu T3.";
        terminal.radius = 3.05f;
        Duration(terminal, 2.15f);

        var corridor = Event(rootGroup, journey, 5, exit.position + Vector3.back * 2.3f, "", "Latch");
        corridor.minimumStage = 5;
        corridor.radius = 1.8f;
        corridor.alteredSet = new GameObject("Thoáng thấy một sảnh khác");
        corridor.alteredSet.transform.SetParent(corridor.transform, false);
        var doorway = new GameObject("Cánh cửa trong ký ức").transform;
        doorway.SetParent(corridor.alteredSet.transform, false);
        doorway.position = exit.position + new Vector3(-1.20f, 0, .42f);
        doorway.rotation = Quaternion.Euler(0, 68, 0);
        V22T3Environment.Mount("DoorLeaf_Classroom", doorway, "Cánh cửa năm 2018", doorway.position + new Vector3(.44f, .14f, 0),
            new Vector3(.88f, 2.08f, .09f), Quaternion.identity);
        corridor.scenicDoor = doorway;
        corridor.alteredSet.SetActive(false);
        Duration(corridor, 2.1f);
        Debug.Log("[V35 horror] Three checkpointed beats authored (A102, LAB, T3). Existing route and colliders retained.");
    }

    private static MidnightEvent Event(Transform parent, JourneySceneEntry journey, int id, Vector3 center, string requiredFact, string cue)
    {
        var beat = new GameObject($"V35 • Điểm danh {id}").AddComponent<MidnightEvent>();
        beat.transform.SetParent(parent, false);
        beat.transform.position = center;
        beat.entry = journey;
        beat.eventIndex = id;
        beat.requiredFact = requiredFact;
        beat.sound = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/SFX/{cue}.wav");
        return beat;
    }

    private static void Duration(MidnightEvent beat, float seconds)
    {
        var binding = new SerializedObject(beat);
        binding.FindProperty("minimumDuration").floatValue = seconds;
        binding.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform AddStudentCommons(Transform[] transforms)
    {
        var hut = transforms.FirstOrDefault(item => item.name == "V34 • Khu nghỉ có mái");
        if (!hut || hut.Find("V35 • Quầy căng tin")) return null;
        var ground = hut.parent.Find("Sân khu nghỉ");
        if (!ground) throw new InvalidDataException("Campus commons floor missing.");
        var counter = new GameObject("V35 • Quầy căng tin").transform;
        counter.SetParent(hut, false);
        counter.position = ground.position + new Vector3(.05f, .43f, 1.53f);
        V22T3Environment.Mount("CubbyStorage", counter, "Kệ quầy", counter.position, new Vector3(1.42f, .84f, .64f), Quaternion.identity);
        for (int i = 0; i < 2; i++)
            V22T3Environment.Mount("LunchTray", counter, "Khay", counter.position + new Vector3(-.32f + i * .49f, .44f, 0),
                new Vector3(.31f, .037f, .22f), Quaternion.Euler(0, 2 + i * 11, 0));
        var label = new GameObject("Biển căng tin").AddComponent<TextMesh>();
        label.transform.SetParent(counter, false);
        label.transform.localPosition = new Vector3(0, 1.40f, -.29f);
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
        label.GetComponent<Renderer>().sharedMaterial = label.font.material;
        label.characterSize = .023f;
        label.fontSize = 48;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = new Color(.89f, .86f, .69f);
        label.text = "QUẦY GIẢI KHÁT";
        return counter;
    }
}
