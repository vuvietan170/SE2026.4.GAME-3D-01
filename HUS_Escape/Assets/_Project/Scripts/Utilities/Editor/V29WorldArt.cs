using System;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class V29WorldArt
{
    private const string Kit = "Assets/ThirdParty/WorldV25/Electrical/";
    private const string Jackal = "Assets/ThirdParty/WorldV29/Jackal/Jackal.fbx";
    private const string Art = "V29 • Environment";

    public static void Preview()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var group = Group(Art);
        V22T3Environment.LoadPrefabs();
        var robot = MountRobot(group, new Bounds(new Vector3(0, .33f, 0), new Vector3(.77f, .66f, .93f)));
        var window = V22T3Environment.Mount("Window", group, "Window sample",
            new Vector3(0, 1.4f, 2), new Vector3(1.45f, 1.1f, .16f), Quaternion.identity);
        if (!scene.IsValid() || !window.GetComponentInChildren<MeshRenderer>() || !robot.GetComponentInChildren<MeshRenderer>())
            throw new InvalidOperationException("Representative asset fit failed.");
        Debug.Log($"[V29 sample] Robot mesh fit {BoundsOf(robot).size}, {Triangles(robot)} triangles");
    }

    public static void Apply()
    {
        V22T3Environment.LoadPrefabs();
        if (Environment.GetCommandLineArgs().Contains("-hus-v29-all-scenes"))
        {
            WriteScene("Campus_Prototype", Campus);
            WriteScene("TrainingOffice_Prototype", Office);
        }
        WriteScene("Floor01_Prototype", Technical);
        CompactHud();
        AssetDatabase.SaveAssets();
    }

    public static void InstallOfficers()
    {
        foreach (string sceneName in new[] { "Campus_Prototype", "Floor01_Prototype" })
        {
            var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{sceneName}.unity");
            var signatures = All<Collider>(scene).ToDictionary(collider => collider, Signature);
            V28OfficerArt.FitOfficer(scene, true);
            if (signatures.Count != All<Collider>(scene).Length ||
                signatures.Any(pair => !pair.Key || pair.Value != Signature(pair.Key)))
                throw new InvalidOperationException($"Guard fitting changed collision in {sceneName}.");
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Could not save {sceneName}.");
        }
        AssetDatabase.SaveAssets();
    }

    private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

    private static Transform Group(string name, Transform parent = null)
    {
        var transform = new GameObject(name).transform;
        if (parent) transform.SetParent(parent, false);
        return transform;
    }

    private static void WriteScene(string name, Action<Scene, Transform> apply)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity");
        if (scene.GetRootGameObjects().Any(root => root.name == Art))
            throw new InvalidOperationException($"{name} already contains {Art}.");
        var physics = All<Collider>(scene).ToDictionary(collider => collider, Signature);
        apply(scene, Group(Art));
        if (physics.Any(pair => !pair.Key || pair.Value != Signature(pair.Key)))
            throw new InvalidOperationException($"Existing collision changed in {name}.");
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"Could not save {name}.");
        Debug.Log($"[V29 world] {name}: {physics.Count} original collider signatures preserved.");
    }

    private static string Signature(Collider collider) =>
        EditorJsonUtility.ToJson(collider) + collider.transform.localToWorldMatrix.ToString("R");

    private static void Campus(Scene scene, Transform art)
    {
        var all = All<MeshRenderer>(scene);
        var booth = all.Single(r => r.name == "Security_Booth");
        var bounds = booth.bounds;
        var right = bounds.max.x;
        var front = bounds.min.z;
        var southFace = Quaternion.identity;
        V22T3Environment.Mount("WallPanel", art, "Guard kiosk • façade panel",
            new Vector3(bounds.center.x, 1.34f, front - .017f), new Vector3(2.83f, 2.67f, .075f), southFace);
        V22T3Environment.Mount("Window", art, "Guard kiosk • service window",
            new Vector3(bounds.center.x + .34f, 1.75f, front - .097f), new Vector3(1.68f, 1.05f, .13f), southFace);
        V22T3Environment.Mount("Window", art, "Guard kiosk • side window",
            new Vector3(right + .048f, 1.75f, bounds.center.z), new Vector3(1.66f, .98f, .13f), Quaternion.Euler(0, -90, 0));
        V22T3Environment.Mount("Baseboard", art, "Guard kiosk • rain edge",
            new Vector3(bounds.center.x, bounds.max.y + .014f, front - .037f), new Vector3(2.97f, .102f, .12f), southFace);
        V22T3Environment.Mount("CeilingLightSeal", art, "Guard kiosk • entry luminaire",
            new Vector3(bounds.center.x, 2.53f, front - .158f), new Vector3(.64f, .085f, .17f), southFace);
        Practical(art, "Guard kiosk • warm light", new Vector3(bounds.center.x, 2.50f, front - .23f),
            new Color(1f, .75f, .52f), 2f, 3.6f);
        foreach (var gatePost in all.Where(r => r.name == "Gate_Pillar"))
        {
            var b = gatePost.bounds;
            V22T3Environment.Mount("Pilaster", art, "Gate • concrete pier facing",
                new Vector3(b.center.x, b.center.y, b.min.z - .024f), new Vector3(b.size.x, b.size.y, .088f),
                Quaternion.identity);
        }
        FitGatePedestal(scene, art);
        var south = all.Single(renderer => renderer.name == "South_Boundary").bounds;
        var north = all.Single(renderer => renderer.name == "North_Boundary").bounds;
        Perimeter(art, south, south.max.z + .02f, true);
        Perimeter(art, north, north.min.z - .02f, false);
        foreach (var entrance in all.Where(r => r.name == "T3_Entrance" || r.name == "Office_EntranceDoor"))
        {
            var b = entrance.bounds;
            var inward = entrance.name == "T3_Entrance" ? 1 : -1;
            foreach (int side in new[] { -1, 1 })
                V22T3Environment.Mount("Pilaster", art, entrance.name + " • reveals",
                    new Vector3(b.center.x + side * (b.extents.x + .145f), b.center.y,
                        b.center.z + inward * (b.extents.z + .037f)),
                    new Vector3(.27f, b.size.y, .145f), Quaternion.identity);
        }
    }

    public static void FinalizeHudAndGate()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity");
        var physics = All<Collider>(scene).ToDictionary(collider => collider, Signature);
        var art = scene.GetRootGameObjects().Single(root => root.name == Art).transform;
        FitGatePedestal(scene, art);
        if (physics.Any(pair => !pair.Key || pair.Value != Signature(pair.Key)) ||
            !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Gate casing changed the original collision.");
        CompactHud();
    }

    private static void FitGatePedestal(Scene scene, Transform art)
    {
        var pedestal = All<MeshRenderer>(scene).Single(renderer => renderer.name == "Barrier_Pedestal");
        var bounds = pedestal.bounds;
        var electrical = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "ElectricalBox.fbx");
        var shell = V22T3Environment.Mount(electrical, art, "Gate • motor cabinet",
            bounds.center, bounds.size, Quaternion.identity);
        Tint(shell, AssetDatabase.LoadAssetAtPath<Material>(Kit + "Cabinet.mat"));
        pedestal.enabled = false;
    }

    private static void Perimeter(Transform art, Bounds wall, float face, bool south)
    {
        int bays = Mathf.CeilToInt(wall.size.x / 4.15f);
        float width = wall.size.x / bays;
        for (int i = 0; i < bays; i++)
        {
            float x = wall.min.x + width * (i + .5f);
            V22T3Environment.Mount("WallPanel", art, "Campus • concrete boundary bay",
                new Vector3(x, wall.center.y, face), new Vector3(width - .012f, wall.size.y * .984f, .092f),
                south ? Quaternion.Euler(0, 180, 0) : Quaternion.identity);
            if (i != 0)
                V22T3Environment.Mount("Pilaster", art, "Campus • boundary post",
                    new Vector3(x - width * .5f, wall.center.y, face + (south ? .04f : -.04f)),
                    new Vector3(.22f, wall.size.y, .13f), Quaternion.identity);
        }
    }

    private static void Office(Scene scene, Transform art)
    {
        var west = Quaternion.Euler(0, 90, 0);
        var east = Quaternion.Euler(0, -90, 0);
        foreach (float z in new[] { 5.1f, 9.1f, 13.1f, 17.1f, 21.1f })
        {
            V22T3Environment.Mount("Baseboard", art, "Office • timber skirting",
                new Vector3(-7.86f, .105f, z), new Vector3(3.99f, .21f, .063f), west);
            V22T3Environment.Mount("Baseboard", art, "Office • timber skirting",
                new Vector3(7.86f, .105f, z), new Vector3(3.99f, .21f, .063f), east);
        }
        foreach (float z in new[] { 5f, 8.8f, 15.9f, 20.6f })
            V22T3Environment.Mount("Window", art, "Office • interior wired glazing",
                new Vector3(-7.795f, 2.27f, z), new Vector3(2.38f, 1.35f, .14f), west);
        V22T3Environment.Mount("DoorFrame_Classroom", art, "Office • lobby door reveal",
            new Vector3(0, 1.79f, .06f), new Vector3(3.24f, 3.58f, .234f), Quaternion.identity);
        MountFurniture(art, "FilingCabinet", "Office • daily records", new Vector3(-7.24f, .69f, 11.28f),
            new Vector3(1.59f, 1.38f, .55f), west);
        MountFurniture(art, "Bookshelf", "Office • collections", new Vector3(7.13f, .96f, 21.5f),
            new Vector3(1.64f, 1.92f, .54f), east);
        MountFurniture(art, "TeacherDesk", "Waiting • forms table", new Vector3(6.5f, .365f, 8.05f),
            new Vector3(.68f, .73f, .51f), east);
        V22T3Environment.Mount("Paper", art, "Waiting • registration forms", new Vector3(6.45f, .738f, 8.05f),
            new Vector3(.31f, .014f, .23f), Quaternion.Euler(0, -12, 0));
        V22T3Environment.Mount("Telephone", art, "Reception • office line", new Vector3(-4.88f, 1.675f, 11.96f),
            new Vector3(.24f, .15f, .22f), Quaternion.Euler(0, 180, 0));
        V22T3Environment.Mount("Binder", art, "Reception • visitor register", new Vector3(-4.48f, 1.62f, 11.83f),
            new Vector3(.25f, .04f, .31f), Quaternion.Euler(0, 15, 0));
        V22T3Environment.Mount("Clock", art, "Office • clock", new Vector3(-3.3f, 3.06f, 23.83f),
            new Vector3(.43f, .43f, .11f), Quaternion.Euler(0, 180, 0));
        Practical(art, "Office • reception lamp spill", new Vector3(-4.3f, 2.03f, 12.43f),
            new Color(1f, .84f, .66f), 1.6f, 4.4f);
    }

    private static void MountFurniture(Transform parent, string asset, string name, Vector3 center, Vector3 dimensions,
        Quaternion rotation)
    {
        var furniture = V22T3Environment.Mount(asset, parent, name, center, dimensions, rotation);
        var actual = BoundsOf(furniture);
        var contact = Group(name + " • collision", parent);
        contact.position = actual.center;
        contact.gameObject.AddComponent<BoxCollider>().size = actual.size;
    }

    private static void Technical(Scene scene, Transform art)
    {
        var electrical = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "ElectricalBox.fbx");
        var coating = AssetDatabase.LoadAssetAtPath<Material>(Kit + "Cabinet.mat");
        var robot = All<T3SecurityRobot>(scene).Single();
        var activeBody = robot.body;
        bool wasActive = activeBody.activeSelf;
        activeBody.SetActive(true);
        var oldParts = activeBody.GetComponentsInChildren<Renderer>(true);
        var actor = robot.GetComponent<CharacterController>();
        var center = robot.transform.position + Vector3.up * .405f;
        var body = MountRobot(activeBody.transform, new Bounds(center,
            new Vector3(actor.radius * 1.85f, .81f, actor.radius * 2.05f)));
        var wheels = body.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Wheel")).ToArray();
        if (wheels.Length != 4) throw new InvalidOperationException("Jackal has no valid four-wheel visual.");
        activeBody.AddComponent<JackalWheelVisual>().Configure(wheels.Select(w => w.transform).ToArray(), wheels[0].bounds.extents.y);
        var camera = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/V26/Camera.prefab");
        if (camera)
        {
            V22T3Environment.Mount(camera, activeBody.transform, "Sentry • optical head",
                robot.transform.position + Vector3.up * .83f + robot.transform.forward * .15f,
                new Vector3(.28f, .22f, .36f), robot.transform.rotation);

        }
        foreach (var renderer in oldParts) renderer.enabled = false;
        activeBody.SetActive(wasActive);
        Debug.Log($"[V29 world] Jackal mesh {Triangles(body)} triangles; AI and collision unchanged.");
        foreach (var hazard in All<T3Hazard>(scene).Where(h => h.kind == T3Hazard.Kind.Electric && h.surface))
        {
            var b = hazard.surface.bounds;
            foreach (var x in new[] { b.min.x + .085f, b.max.x - .085f })
            {
                var p = new Vector3(x, b.max.y + .065f, b.center.z);
                var module = V22T3Environment.Mount(electrical, art, "Trap • insulated terminal cover", p,
                    new Vector3(.155f, .145f, Mathf.Min(b.size.z * .48f, .5f)), Quaternion.identity);
                Tint(module, coating);
            }
        }
        var expansion = All<T3Expansion>(scene).Single();
        var radio = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/V26/Jammer.prefab");
        if (radio) FitGadget(radio, null, expansion.gadgetModels[2], "Jammer • metal transceiver housing");
        FitGadget(electrical, coating, expansion.gadgetModels[3], "Decoy • radio beacon casing");
        var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Ambient/LabHum.wav");
        var server = Group("Technical • localized server hum", art);
        server.position = new Vector3(-35.3f, 6.57f, 74.05f);
        var audio = server.gameObject.AddComponent<AudioSource>();
        audio.clip = audioClip;
        audio.playOnAwake = true;
        audio.loop = true;
        audio.volume = .13f;
        audio.spatialBlend = 1f;
        audio.minDistance = 1.4f;
        audio.maxDistance = 7f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        Practical(art, "Server rack • indicator bounce", new Vector3(-35.3f, 6.87f, 73.92f),
            new Color(.53f, .83f, .76f), .9f, 3.1f);
        Practical(art, "Data storage • alarm spill", new Vector3(-26.95f, 13.06f, 102.16f),
            new Color(1f, .37f, .19f), .64f, 3.5f);
    }

    private static void FitGadget(GameObject asset, Material material, GameObject item, string name)
    {
        bool active = item.activeSelf;
        item.SetActive(true);
        var old = item.GetComponentsInChildren<MeshRenderer>(true).Where(renderer => renderer.enabled).ToArray();
        if (old.Length == 0)
        {
            item.SetActive(active);
            Debug.LogWarning($"[V29 world] {name} left as authored because its renderers are not enabled.");
            return;
        }
        var bounds = BoundsOf(item);
        if (bounds.size.sqrMagnitude < .001f)
        {
            item.SetActive(active);
            return;
        }
        var shell = V22T3Environment.Mount(asset, item.transform, name, bounds.center, bounds.size, item.transform.rotation);
        if (material) Tint(shell, material);
        foreach (var renderer in old) renderer.enabled = false;
        item.SetActive(active);
    }

    private static GameObject MountRobot(Transform parent, Bounds bounds)
    {
        var chassis = V22T3Environment.Mount(AssetDatabase.LoadAssetAtPath<GameObject>(Jackal),
            parent, "Jackal • security chassis", bounds.center, bounds.size, parent.rotation);
        var materials = new[]
        {
            RobotSurface("Structural powder coat", new Color(.14f, .18f, .20f), .46f, .26f),
            RobotSurface("Campus teal enamel", new Color(.18f, .36f, .32f), .44f, .32f),
            RobotSurface("Tyre rubber", new Color(.085f, .093f, .094f), .17f, 0)
        };
        foreach (var renderer in chassis.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterial = materials[renderer.name.StartsWith("Wheel") ? 2 : renderer.name.Contains("fender") ? 1 : 0];
        return chassis;
    }

    private static Material RobotSurface(string name, Color color, float smoothness, float metal)
    {
        string path = $"Assets/ThirdParty/WorldV29/Jackal/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metal);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Tint(GameObject root, Material material)
    {
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial = material;
    }

    private static Bounds BoundsOf(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
        if (renderers.Length == 0) throw new InvalidOperationException($"No visible mesh on {root.name}.");
        var result = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) result.Encapsulate(renderer.bounds);
        return result;
    }

    private static int Triangles(GameObject root) => root.GetComponentsInChildren<MeshFilter>()
        .Sum(mesh => (int)mesh.sharedMesh.GetIndexCount(0) / 3);

    private static void Practical(Transform parent, string name, Vector3 point, Color tint, float intensity, float range)
    {
        var fixture = Group(name, parent);
        fixture.position = point;
        var light = fixture.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = intensity;
        light.range = range;
        light.color = tint;
        light.shadows = LightShadows.None;
    }

    private static void CompactHud()
    {
        const string path = "Assets/_Project/Prefabs/UI/GameplayHUD.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var rect = (RectTransform)prefab.transform.Find("HUD/Objective");
            Set(rect, new Vector2(30, -30), new Vector2(510, 166));
            var labels = rect.GetComponentsInChildren<Text>(true);
            foreach (var label in labels)
            {
                var text = label.rectTransform;
                if (label == labels[0]) Set(text, new Vector2(18, -8), new Vector2(474, 34));
                else if (label == labels[1]) Set(text, new Vector2(18, -42), new Vector2(474, 82));
                else
                {
                    Set(text, new Vector2(18, -129), new Vector2(474, 33));
                    label.verticalOverflow = VerticalWrapMode.Overflow;
                }
                label.fontSize = Mathf.Min(label.fontSize, label == labels[1] ? 26 : 23);
            }
            var progress = (RectTransform)prefab.transform.Find("HUD/Progress");
            progress.anchorMin = progress.anchorMax = Vector2.one;
            progress.pivot = Vector2.one;
            Set(progress, new Vector2(-30, -30), new Vector2(236, 54));
            progress.GetComponentInChildren<Text>(true).fontSize = 22;
            var notice = prefab.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "Notification");
            notice.anchorMin = notice.anchorMax = Vector2.one;
            notice.pivot = Vector2.one;
            Set(notice, new Vector2(-30, -96), new Vector2(392, 125));
            var noticeText = notice.GetComponentInChildren<Text>(true);
            Set(noticeText.rectTransform, new Vector2(15, -14), new Vector2(362, 98));
            noticeText.fontSize = 23;
            var stealth = prefab.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "Stealth");
            stealth.anchorMin = stealth.anchorMax = new Vector2(.5f, 1);
            stealth.pivot = new Vector2(.5f, 1);
            Set(stealth, new Vector2(0, -30), new Vector2(350, 82));
            var status = stealth.GetComponentInChildren<Text>(true);
            Set(status.rectTransform, new Vector2(15, -10), new Vector2(320, 62));
            status.fontSize = 23;
            PrefabUtility.SaveAsPrefabAsset(prefab, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    private static void Set(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}

