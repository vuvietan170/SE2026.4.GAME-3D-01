using System;
using System.Collections.Generic;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class V30Presentation
{
    private const string Art = "V30 • Presentation";
    private const string Assets = "Assets/_Project/Materials/V30";
    private const string Electrical = "Assets/ThirdParty/WorldV25/Electrical/";
    private const string Woven = "Assets/_Project/Materials/T3V4_WovenCarpet.mat";
    private const string CandidateArt = "Assets/ThirdParty/WorldV27/AvatarReview/";

    public static void Preview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        V22T3Environment.LoadPrefabs();
        var test = Group("V30 isolated fit");
        var carpet = Surface(test, "Woven sample", MakeRug(), Load<Material>(Woven));
        var enclosure = V22T3Environment.Mount(Load<GameObject>(Electrical + "ElectricalBox.fbx"),
            test, "Electrical fitting test", new Vector3(2, .5f, 0), new Vector3(.35f, .8f, .22f), Quaternion.identity);
        Debug.Log($"[V30 sample] textile {carpet.GetComponent<MeshFilter>().sharedMesh.vertexCount} vertices, enclosure {BoundsOf(enclosure).size}");
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var current = All<HUSEscape.Player.PlayerController>(scene).Single();
        var animator = current.GetComponentsInChildren<Animator>(true).First(a => a.isHuman && a.avatar);
        var clips = animator.runtimeAnimatorController.animationClips;
        CheckCandidate("Asian_M_2_Casual", animator, clips);
        CheckCandidate("Asian_M_2_Util", animator, clips);
    }

    private static void CheckCandidate(string name, Animator current, AnimationClip[] clips)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"{CandidateArt}{name}.fbx"));
        var avatar = model.GetComponentInChildren<Animator>();
        if (!avatar || !avatar.avatar || !avatar.avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException($"{name} lacks a valid Humanoid avatar.");
        var candidateHeight = Span(avatar, HumanBodyBones.Head, HumanBodyBones.LeftFoot);
        var hostHeight = Span(current, HumanBodyBones.Head, HumanBodyBones.LeftFoot);
        var candidateReach = Span(avatar, HumanBodyBones.RightUpperArm, HumanBodyBones.RightMiddleDistal);
        var hostReach = Span(current, HumanBodyBones.RightUpperArm, HumanBodyBones.RightMiddleDistal);
        var usable = clips.Where(clip => clip && clip.humanMotion && clip.length > .12f).Distinct().Take(12).ToArray();
        int samples = 0;
        var graph = PlayableGraph.Create("V30 VALID candidate");
        try
        {
            var output = AnimationPlayableOutput.Create(graph, "Candidate", avatar);
            graph.Play();
            foreach (var clip in usable)
            {
                var play = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(play);
                play.SetTime(clip.length * .42f);
                graph.Evaluate();
                var hand = avatar.GetBoneTransform(HumanBodyBones.RightHand);
                var foot = avatar.GetBoneTransform(HumanBodyBones.LeftFoot);
                if (hand && foot && Span(avatar, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot) > .1f) samples++;
                output.SetSourcePlayable(Playable.Null);
                graph.DestroyPlayable(play);
            }
        }
        finally { graph.Destroy(); }
        Debug.Log($"[V30 student] {name}: sampled {samples}/{usable.Length} in-game Humanoid clips; head-foot {candidateHeight:F3}/{hostHeight:F3} m, shoulder-finger {candidateReach:F3}/{hostReach:F3} m against current rig. No contact certification.");
        UnityEngine.Object.DestroyImmediate(model);
    }

    private static float Span(Animator rig, HumanBodyBones a, HumanBodyBones b)
    {
        var first = rig.GetBoneTransform(a);
        var last = rig.GetBoneTransform(b);
        return first && last ? Vector3.Distance(first.position, last.position) : 0f;
    }

    public static void Apply()
    {
        V22T3Environment.LoadPrefabs();
        if (!AssetDatabase.IsValidFolder(Assets)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "V30");
        var carpet = SaveMesh(MakeRug(), "Woven flight textile");
        var roll = SaveMesh(MakeRoll(), "Rolled textile pickup");
        Visit("Floor01_Prototype", (scene, root) =>
        {
            SetFlightArt(scene, carpet);
            Technical(scene, root, roll);
            Grade(scene, root, "T3", 5f, -5f);
        });
        Visit("Campus_Prototype", (scene, root) =>
        {
            SetFlightArt(scene, carpet);
            Campus(scene, root);
            Grade(scene, root, "Campus", 7f, -6f);
        });
        Visit("TrainingOffice_Prototype", (scene, root) =>
        {
            SetFlightArt(scene, carpet);
            Office(root);
            Grade(scene, root, "Office", 5f, -4f);
        });
        FinishPortableTextile();
    }

    public static void FinishPortableTextile()
    {
        const string prefabPath = "Assets/_Project/Resources/T3GadgetVisuals.prefab";
        var textile = Load<Mesh>($"{Assets}/Woven flight textile.asset");
        RefreshMesh(textile, MakeRug());
        RefreshMesh(Load<Mesh>($"{Assets}/Rolled textile pickup.asset"), MakeRoll());
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var portable = root.GetComponent<T3GadgetEffects>();
            if (!portable || !portable.carpet) throw new InvalidOperationException("Shared portable carpet binding missing.");
            FitFlightArt(portable.carpet, textile);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log("[V30 flight] Shared Campus/Office portable textile fitted.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    private static void RefreshMesh(Mesh stored, Mesh authored)
    {
        EditorUtility.CopySerialized(authored, stored);
        EditorUtility.SetDirty(stored);
        UnityEngine.Object.DestroyImmediate(authored);
    }

    private static void Visit(string name, Action<Scene, Transform> author)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity");
        if (scene.GetRootGameObjects().Any(g => g.name == Art)) throw new InvalidOperationException($"{name} already authored.");
        var colliders = All<Collider>(scene).ToDictionary(c => c, ColliderHash);
        author(scene, Group(Art));
        if (colliders.Any(pair => !pair.Key || pair.Value != ColliderHash(pair.Key)) || !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"{name} collider comparison or save failed.");
        Debug.Log($"[V30 art] {name}: {colliders.Count} original collider signatures preserved.");
    }

    private static string ColliderHash(Collider c) =>
        EditorJsonUtility.ToJson(c) + c.transform.localToWorldMatrix.ToString("R");

    private static void SetFlightArt(Scene scene, Mesh carpet)
    {
        foreach (var effects in All<T3GadgetEffects>(scene).Where(e => e.carpet))
        {
            FitFlightArt(effects.carpet, carpet);
            Debug.Log($"[V30 flight] {scene.name} visual deck anchored on {effects.carpet.name} (center top -2.5 mm)");
        }
    }

    private static void FitFlightArt(Transform parent, Mesh carpet)
    {
        const string name = "V30 handwoven cloth • sculpted hem";
        if (parent.Find(name)) return;
        foreach (var old in parent.GetComponentsInChildren<MeshRenderer>(true)) old.enabled = false;
        var textile = Surface(parent, name, carpet, Load<Material>(Woven));
        textile.shadowCastingMode = ShadowCastingMode.TwoSided;
    }

    private static void Technical(Scene scene, Transform root, Mesh roll)
    {
        var electrical = Load<GameObject>(Electrical + "ElectricalBox.fbx");
        var paint = Load<Material>(Electrical + "Cabinet.mat");
        var renderers = All<MeshRenderer>(scene);
        foreach (var old in renderers.Where(r => r.enabled && r.name == "Hộp phát laser" &&
                     r.bounds.center.y > 5.4f && !r.GetComponent<T3Hazard>()))
        {
            var b = old.bounds;
            var shell = V22T3Environment.Mount(electrical, root, "Industrial laser emitter housing", b.center, b.size,
                Quaternion.identity);
            MaterialFor(shell, paint);
            shell.transform.SetParent(old.transform.parent, true);
            old.enabled = false;
        }
        foreach (var old in renderers.Where(r => r.enabled && r.name == "Kệ vật tư" && r.bounds.center.y > 5.4f))
        {
            var b = old.bounds;
            var station = V22T3Environment.Mount(b.size.y > .52f ? "FilingCabinet" : "StorageTote", root, "Industrial supply station",
                b.center, b.size, Quaternion.identity);
            station.transform.SetParent(old.transform.parent, true);
            old.enabled = false;
        }
        var expansion = All<T3Expansion>(scene).Single();
        var pickup = expansion.gadgetModels[1];
        var oldRug = pickup.transform.Find("Mô hình Thảm bay");
        if (oldRug && oldRug.TryGetComponent<MeshRenderer>(out var block))
        {
            var woven = Surface(pickup.transform, "Rolled handwoven carpet", roll, Load<Material>(Woven));
            woven.transform.position = block.bounds.center;
            block.enabled = false;
        }
        foreach (var sign in All<Transform>(scene).Where(t => t.name.Contains("KHE KỸ THUẬT • CẦU VÒNG") ||
                         t.name == "Tấm biển KHU VỰC BAY" || t.name == "Biển • KHU VỰC BAY"))
        {
            var scale = sign.localScale;
            sign.localScale = new Vector3(scale.x * .84f, scale.y * .84f, scale.z);
        }

        var chassis = All<T3SecurityRobot>(scene).Single();
        var visual = chassis.body.GetComponent<JackalWheelVisual>();
        if (!visual) throw new InvalidOperationException("Jackal wheel rig missing.");
        var meshes = visual.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && r.name.StartsWith("Wheel")).ToArray();
        var hull = meshes.SingleOrDefault(r => r.name == "Wheel Front Left");
        if (meshes.Length != 4 || !hull) throw new InvalidOperationException("Four Jackal tyre bounds are required.");
        Physics.SyncTransforms();
        var actor = chassis.GetComponent<CharacterController>();
        var home = chassis.transform.position;
        var floor = FloorHeight(home + Vector3.up * .68f, chassis.transform);
        if (float.IsFinite(floor))
        {
            float lowest = meshes.Min(r => r.bounds.min.y);
            var art = chassis.body.transform.Find("Jackal • security chassis");
            if (art && Mathf.Abs(floor + .009f - lowest) < .18f)
                art.position += Vector3.up * (floor + .009f - lowest);
            Debug.Log($"[V30 robot] floor {floor:F3}, tyre offsets {string.Join(",", meshes.Select(r => (r.bounds.min.y - floor).ToString("F3")))} m; motor at {actor.transform.position}.");
        }
        Ambient(root, "T3 • distant power cabinet", new Vector3(-27.1f, 12.33f, 101.1f),
            "Ambient/LabHum.wav", .16f, 7.4f);
        LightPool(root, "Data storage • guide light at steel cabinet", new Vector3(-28.7f, 13.1f, 101.8f),
            new Color(.92f, .62f, .40f), 1.3f, 4f);
    }

    private static float FloorHeight(Vector3 point, Transform excluded)
    {
        return Physics.RaycastAll(point, Vector3.down, 1.9f, ~0, QueryTriggerInteraction.Ignore)
            .Where(hit => hit.normal.y > .85f && !hit.collider.transform.IsChildOf(excluded))
            .Select(hit => hit.point.y).DefaultIfEmpty(float.NaN).Max();
    }

    private static void Campus(Scene scene, Transform root)
    {
        var renderers = All<MeshRenderer>(scene);
        foreach (var source in renderers.Where(r => r.name == "East_Boundary" || r.name == "West_Boundary"))
        {
            var b = source.bounds;
            var facing = b.center.x > 0 ? -1f : 1f;
            var rotation = Quaternion.Euler(0, facing < 0 ? -90 : 90, 0);
            for (int bay = 0; bay < 8; bay++)
            {
                float span = b.size.z / 8f;
                var at = new Vector3(b.center.x + facing * (b.extents.x + .024f), b.center.y, b.min.z + (bay + .5f) * span);
                V22T3Environment.Mount("WallPanel", root, "Campus • masonry wall bay", at,
                    new Vector3(span - .018f, b.size.y, .09f), rotation);
            }
        }
        var gate = renderers.FirstOrDefault(r => r.enabled && (r.name == "Barrier_Raised_Static" || r.name == "Barrier_Arm"));
        if (gate)
        {
            var arm = gate.transform;
            var length = arm.lossyScale;
            if (length.x > length.y * 2f && length.x > length.z * 2f)
            {
                var alternate = Group("V30 • profiled campus barrier", arm);
                alternate.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                // Parent to the original motor-operated arm so its open and closed poses remain authoritative.
                var pale = ColorAsset("Barrier pale enamel", new Color(.73f, .77f, .72f));
                var red = ColorAsset("Barrier faded vermilion", new Color(.47f, .092f, .056f));
                for (int part = 0; part < 7; part++)
                {
                    var at = arm.TransformPoint(new Vector3((part + .5f) / 7f - .5f, 0f, 0f));
                    var shell = V22T3Environment.Mount("Baseboard", root, "Barrier • profiled stripe", at,
                        new Vector3(length.x / 7f + .005f, length.y, length.z), arm.rotation);
                    MaterialFor(shell, part % 2 == 0 ? pale : red);
                    shell.transform.SetParent(alternate, true);
                }
                gate.enabled = false;
            }
        }
        LightPool(root, "Campus • warm spill from security booth", new Vector3(-16.95f, 2.16f, 58.15f),
            new Color(.96f, .73f, .51f), 1.7f, 5.1f);
        LightPool(root, "Campus • office entrance guide", new Vector3(16f, 3.41f, 52.95f),
            new Color(.84f, .91f, .80f), 1.55f, 4.5f);
        var distant = Ambient(root, "Campus • distant service entrance", new Vector3(-18.5f, 1.5f, 59.5f),
            "SFX/Latch.wav", .14f, 14f);
        distant.loop = false;
        distant.playOnAwake = false;
        distant.gameObject.AddComponent<CampusDistantLatch>();
    }

    public static void KeepCampusFog()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .0071f;
        RenderSettings.fogColor = new Color(.13f, .17f, .22f);
        RenderSettings.fogStartDistance = 0f;
        RenderSettings.fogEndDistance = 300f;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not preserve Campus fog settings.");
    }

    private static void Office(Transform root)
    {
        V22T3Environment.Mount("Paper", root, "Staff • shift papers", new Vector3(-4.16f, .895f, 18.18f),
            new Vector3(.26f, .014f, .33f), Quaternion.Euler(0, -10, 0));
        V22T3Environment.Mount("StorageTote", root, "Reception • outgoing archive tray", new Vector3(-3.9f, 1.654f, 12.22f),
            new Vector3(.41f, .108f, .32f), Quaternion.identity);
        V22T3Environment.Mount("Binder", root, "Reception • shift ledger", new Vector3(-4.22f, 1.621f, 11.62f),
            new Vector3(.27f, .041f, .32f), Quaternion.Euler(0, -11, 0));
        V22T3Environment.Mount("CoatHooks", root, "Staff • coat rail", new Vector3(-2.13f, 1.85f, 23.82f),
            new Vector3(1.29f, .24f, .11f), Quaternion.Euler(0, 180, 0));
        LightPool(root, "Office • waiting table light", new Vector3(6.3f, 2.7f, 8.9f),
            new Color(.94f, .88f, .73f), 1.2f, 3.8f);
    }

    private static void Grade(Scene scene, Transform root, string area, float contrast, float saturation)
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, $"{Assets}/{area} night grade.asset");
        var grade = profile.Add<ColorAdjustments>();
        grade.contrast.Override(contrast);
        grade.saturation.Override(saturation);
        AssetDatabase.AddObjectToAsset(grade, profile);
        var volume = Group("Night grade (URP)", root).gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 8;
        volume.sharedProfile = profile;
        foreach (var camera in All<Camera>(scene).Where(c => c.CompareTag("MainCamera")))
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }

    private static AudioSource Ambient(Transform parent, string name, Vector3 at, string clip, float volume, float range)
    {
        var holder = Group(name, parent);
        holder.position = at;
        var source = holder.gameObject.AddComponent<AudioSource>();
        source.clip = Load<AudioClip>($"Assets/_Project/Audio/{clip}");
        source.playOnAwake = source.loop = true;
        source.spatialBlend = 1;
        source.volume = volume;
        source.minDistance = 1.5f;
        source.maxDistance = range;
        source.rolloffMode = AudioRolloffMode.Linear;
        return source;
    }

    private static void LightPool(Transform parent, string name, Vector3 at, Color tint, float intensity, float range)
    {
        var anchor = Group(name, parent);
        anchor.position = at;
        var light = anchor.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = tint;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    private static Mesh MakeRug()
    {
        const int xSteps = 24, zSteps = 32;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        for (int side = 0; side < 2; side++)
        {
            int first = vertices.Count;
            for (int z = 0; z <= zSteps; z++)
            for (int x = 0; x <= xSteps; x++)
            {
                float u = x / (float)xSteps, v = z / (float)zSteps;
                float across = 2f * u - 1f, along = 2f * v - 1f;
                float sideFall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.79f, 1, Mathf.Abs(across)));
                float endFall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.84f, 1, Mathf.Abs(along)));
                float corner = sideFall * endFall;
                float hem = endFall * (.032f + .009f * Mathf.Cos(across * 23f)) + sideFall * .017f;
                var point = new Vector3(across * (.66f - .039f * corner), -.0025f - hem - side * .012f,
                    along * (.931f - .026f * corner));
                vertices.Add(point);
                uv.Add(new Vector2(u, side == 0 ? v : 1f - v));
                if (x == 0 || z == 0) continue;
                int d = first + z * (xSteps + 1) + x;
                int a = d - xSteps - 2, b = a + 1, c = d - 1;
                if (side == 0) indices.AddRange(new[] { a, c, b, b, c, d });
                else indices.AddRange(new[] { a, b, c, b, d, c });
            }
        }
        int stride = xSteps + 1;
        int back = stride * (zSteps + 1);
        void Seam(int a, int b)
        {
            indices.AddRange(new[] { a, a + back, b, b, a + back, b + back });
        }
        for (int x = 0; x < xSteps; x++)
        {
            Seam(x + 1, x);
            Seam(zSteps * stride + x, zSteps * stride + x + 1);
        }
        for (int z = 0; z < zSteps; z++)
        {
            Seam(z * stride, (z + 1) * stride);
            Seam((z + 1) * stride + xSteps, z * stride + xSteps);
        }
        var mesh = new Mesh { name = "Woven carpet • flexible hem at approved deck" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh MakeRoll()
    {
        const int around = 48;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        float[] locations = { -.22f, -.22f, 0f, .22f, .22f };
        for (int slice = 0; slice < locations.Length; slice++)
        for (int i = 0; i <= around; i++)
        {
            float progress = i / (float)around;
            float angle = progress * Mathf.PI * 2f;
            float radius = .082f * (slice == 0 || slice == 4 ? .26f : slice == 2 ? 1f : .96f);
            float x = locations[slice];
            vertices.Add(new Vector3(x, Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius));
            uv.Add(new Vector2(slice * .25f, progress));
            if (slice == 0 || i == 0) continue;
            int d = slice * (around + 1) + i;
            int a = d - around - 2;
            indices.AddRange(new[] { a, a + 1, d - 1, a + 1, d, d - 1 });
        }
        var mesh = new Mesh { name = "Rolled carpet with inset ends" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        AssetDatabase.CreateAsset(mesh, $"{Assets}/{name}.asset");
        return mesh;
    }

    private static Material ColorAsset(string name, Color color)
    {
        string path = $"{Assets}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", .37f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static MeshRenderer Surface(Transform parent, string name, Mesh mesh, Material material)
    {
        var obj = Group(name, parent).gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static void MaterialFor(GameObject model, Material material)
    {
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial = material;
    }

    private static Bounds BoundsOf(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static T Load<T>(string path) where T : UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Required V30 asset missing: {path}");

    private static Transform Group(string name, Transform parent = null)
    {
        var transform = new GameObject(name).transform;
        if (parent) transform.SetParent(parent, false);
        return transform;
    }

    private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
}
