using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    private const string Campus = "Assets/_Project/Scenes/Campus_Prototype.unity";
    private const string Rig = "Assets/_Project/Scenes/Review/V34_CinematicContactReview.unity";
    private const string SkyShader = "Assets/_Project/Art/Environment/CampusPanorama.shader";
    private const string SkyMaterial = "Assets/_Project/Art/Environment/CampusPanorama.mat";

    public static void Verify()
    {
        InspectCampus();
        PreviewSeating();
        SummarizeTrace();
    }

    public static void PreviewSeating()
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene(Rig);
        var actor = scene.GetRootGameObjects().Single(root => root.name == "Minh An - gameplay avatar").GetComponent<Animator>();
        actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
        actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var keyboard = scene.GetRootGameObjects().Single(root => root.name == "V32 • Keyboard");
        var keyboardRenderer = keyboard.GetComponent<MeshRenderer>();
        Vector3 keyboardSize = keyboardRenderer.bounds.size;
        float widthRatio = .43f / keyboardSize.x;
        keyboard.transform.localScale *= widthRatio;
        keyboard.transform.position += new Vector3(0, .89f + keyboardRenderer.bounds.extents.y, -.55f) -
            keyboardRenderer.bounds.center;
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save contact review marks.");
        foreach (string name in new[] { "Sitting_Enter", "Sitting_Idle_Loop", "Sitting_Exit" })
        {
            string path = $"Assets/ThirdParty/QuaterniusV34/{name}.fbx";
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                throw new FileNotFoundException($"Missing local Quaternius review clip: {name}", path);
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                var template = (ModelImporter)AssetImporter.GetAtPath("Assets/ThirdParty/QuaterniusUALV8/UAL1_Standard.fbx");
                var description = importer.humanDescription;
                description.human = template.humanDescription.human;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.humanDescription = description;
                importer.SaveAndReimport();
            }
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(item => item.humanMotion && !item.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (!clip) throw new InvalidDataException($"No playable Humanoid clip: {name}");
            var graph = PlayableGraph.Create(name);
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var animation = AnimationClipPlayable.Create(graph, clip);
                var target = AnimationPlayableOutput.Create(graph, "Minh An", actor);
                target.SetSourcePlayable(animation);
                graph.Play();
                foreach (float fraction in new[] { .25f, .73f })
                {
                    animation.SetTime(clip.length * fraction);
                    graph.Evaluate();
                    foreach (var camera in scene.GetRootGameObjects().Select(root => root.GetComponent<Camera>()).Where(camera => camera))
                        Capture(camera, Path.Combine(output, $"{name}-{(int)(fraction * 100)}-{camera.name}.jpg"));
                }
                Debug.Log($"[V34] Sampled {name} through Humanoid on the contact rig.");
            }
            finally { graph.Destroy(); }
        }
    }

    private static void SummarizeTrace()
    {
        string output = ReviewDirectory();
        string raw = Path.Combine(Path.GetDirectoryName(output), "Profiler-Gameplay-V33", "CampusChase.raw");
        if (!File.Exists(raw)) return;
        ProfilerDriver.LoadProfile(raw, false);
        var main = new Dictionary<string, List<float>>(StringComparer.Ordinal);
        string[] counterNames = { "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" };
        var counters = counterNames.ToDictionary(name => name, _ => new List<long>());
        int last = ProfilerDriver.lastFrameIndex;
        int first = Math.Max(ProfilerDriver.firstFrameIndex, last - 1200);
        for (int frame = first; frame <= last; frame++)
        {
            using var data = ProfilerDriver.GetRawFrameDataView(frame, 0);
            if (!data.valid) continue;
            var totals = new Dictionary<string, float>();
            for (int i = 0; i < data.sampleCount; i++)
            {
                string name = data.GetSampleName(i);
                totals.TryGetValue(name, out float time);
                totals[name] = time + data.GetSampleTimeMs(i);
            }
            if (!totals.Keys.Any(name => name.Contains("RenderSingleCameraInternal: Main Camera", StringComparison.Ordinal)))
                continue;
            foreach (string name in counterNames)
            {
                int marker = data.GetMarkerId(name);
                if (marker >= 0) counters[name].Add(data.GetCounterValueAsLong(marker));
            }
            foreach (var pair in totals)
            {
                if (!main.TryGetValue(pair.Key, out var samples)) main.Add(pair.Key, samples = new());
                samples.Add(pair.Value);
            }
        }
        using var file = new StreamWriter(Path.Combine(output, "profiler-main-thread.tsv"));
        file.WriteLine("Inclusive marker\tFrames with marker\tP95 ms when present");
        foreach (var pair in main.OrderByDescending(pair => pair.Value.Sum()).Take(120))
        {
            pair.Value.Sort();
            float p95 = pair.Value[Mathf.CeilToInt(pair.Value.Count * .95f) - 1];
            file.WriteLine(FormattableString.Invariant($"{pair.Key}\t{pair.Value.Count}\t{p95:F4}"));
        }
        using var counts = new StreamWriter(Path.Combine(output, "profiler-render-counters.tsv"));
        counts.WriteLine("Counter\tFrames\tMedian\tP95");
        foreach (var pair in counters)
        {
            var samples = pair.Value;
            if (samples.Count == 0)
            {
                counts.WriteLine($"{pair.Key}\t0\tN/A\tN/A");
                continue;
            }
            samples.Sort();
            counts.WriteLine(FormattableString.Invariant($"{pair.Key}\t{samples.Count}\t{samples[samples.Count / 2]}\t{samples[Mathf.CeilToInt(samples.Count * .95f) - 1]}"));
        }
    }

    public static void Prepare()
    {
        InspectCampus();
        CreateContactRig();
    }

    public static void CreateContactRig()
    {
        if (File.Exists(Rig)) throw new IOException("The contact review scene already exists.");
        var source = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var film = source.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var entry = source.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<JourneySceneEntry>(true)).Single();
        var stage = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(stage);
        Vector3 origin = film.work.position;
        var actor = CopyVisual(entry.player.GetComponentInChildren<Animator>().gameObject, origin);
        actor.name = "Minh An - gameplay avatar";
        actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
        var animator = actor.GetComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        foreach (Transform piece in film.transform)
            if (piece.name.StartsWith("V32 • ", StringComparison.Ordinal) &&
                piece.name is "V32 • Monitor" or "V32 • Keyboard" or "V32 • Mouse")
                CopyVisual(piece.gameObject, origin);
        CopyVisual(film.chair.gameObject, origin);
        if (film.handset) CopyVisual(film.handset.gameObject, origin);
        // The review uses the production desk, at the production height.
        V22T3Environment.LoadPrefabs();
        V22T3Environment.Mount("TeacherDesk", new GameObject("Work surface").transform, "Bàn LAB",
            new Vector3(0, .445f, -.68f), new Vector3(1.4f, .89f, .64f), Quaternion.identity);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Sàn canh điểm tiếp xúc";
        SetupReviewCamera("Góc nhìn ngang", new Vector3(2.6f, 1.45f, .25f), true);
        SetupReviewCamera("Góc nhìn phía trước", new Vector3(.9f, 1.65f, -2.4f), false);
        SetupReviewCamera("Góc nhìn bàn và tay", new Vector3(-.65f, 1.85f, .62f), false);
        var key = new GameObject("Đèn kiểm tra").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.6f;
        key.transform.rotation = Quaternion.Euler(44, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.56f, .56f, .56f);
        Directory.CreateDirectory(Path.GetDirectoryName(Rig));
        if (!EditorSceneManager.SaveScene(stage, Rig)) throw new IOException("Cannot save contact review scene.");
        EditorSceneManager.CloseScene(source, true);
    }

    private static GameObject CopyVisual(GameObject source, Vector3 origin)
    {
        var result = Object.Instantiate(source, source.transform.position - origin, source.transform.rotation);
        result.name = source.name;
        result.transform.localScale = source.transform.lossyScale;
        result.SetActive(true);
        foreach (var script in result.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
        foreach (var collider in result.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        return result;
    }

    private static void SetupReviewCamera(string label, Vector3 position, bool enabled)
    {
        var camera = new GameObject(label).AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(new Vector3(0, .88f, -.30f) - position));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.34f, .37f, .41f);
        camera.fieldOfView = 43;
        camera.enabled = enabled;
    }

    public static void InspectCampus()
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene(Campus);
        var renderers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToArray();
        using (var file = new StreamWriter(Path.Combine(output, "campus-renderers.tsv")))
        {
            file.WriteLine("Hierarchy\tEnabled\tTriangleCount\tMaterialSlots\tShadows\tCenter\tSize\tLossyScale\tMesh");
            foreach (var renderer in renderers)
            {
                renderer.TryGetComponent<MeshFilter>(out var filter);
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : filter ? filter.sharedMesh : null;
                if (!mesh) continue;
                long triangles = Enumerable.Range(0, mesh.subMeshCount)
                    .Where(submesh => mesh.GetTopology(submesh) == MeshTopology.Triangles)
                    .Sum(submesh => (long)mesh.GetIndexCount(submesh) / 3);
                file.WriteLine(string.Join("\t", Hierarchy(renderer.transform),
                    renderer.enabled && renderer.gameObject.activeInHierarchy, triangles, renderer.sharedMaterials.Length,
                    renderer.shadowCastingMode, Vector(renderer.bounds.center), Vector(renderer.bounds.size),
                    Vector(renderer.transform.lossyScale), AssetDatabase.GetAssetPath(mesh)));
            }
        }
        using (var file = new StreamWriter(Path.Combine(output, "campus-lighting.tsv")))
        {
            file.WriteLine("Hierarchy\tEnabled\tType\tBakeType\tShadows\tRange\tPosition");
            foreach (var light in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>(true)))
                file.WriteLine(string.Join("\t", Hierarchy(light.transform), light.isActiveAndEnabled,
                    light.type, light.lightmapBakeType, light.shadows, light.range, Vector(light.transform.position)));
        }

        var camera = new GameObject("V34 review camera").AddComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.farClipPlane = 180;
        var eye = new Vector3(-13.5f, 1.7f, 40f);
        Physics.SyncTransforms();
        using (var hits = new StreamWriter(Path.Combine(output, "campus-view-hits.tsv")))
        {
            hits.WriteLine("Yaw\tPitch\tPath\tPoint");
            for (int yaw = 0; yaw < 360; yaw += 90)
            {
                foreach (int pitch in new[] { 0, -27 })
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, 0));
                    if (Physics.Raycast(eye, camera.transform.forward, out var hit, 180, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                        hits.WriteLine($"{yaw}\t{pitch}\t{Hierarchy(hit.transform)}\t{Vector(hit.point)}");
                    Capture(camera, Path.Combine(output, $"parking-{yaw}-{pitch}.jpg"));
                }
            }
        }
        Object.DestroyImmediate(camera.gameObject);
    }

    public static void InspectSky()
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        EditorSceneManager.OpenScene(Campus);
        var camera = new GameObject("Sky isolation").AddComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.cullingMask = 0;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.transform.rotation = Quaternion.Euler(-27, 135, 0);
        Capture(camera, Path.Combine(output, "panorama-only.jpg"));
        var sky = new Material(RenderSettings.skybox);
        var overrideSky = camera.gameObject.AddComponent<Skybox>();
        overrideSky.material = sky;
        sky.SetFloat("_Rotation", sky.GetFloat("_Rotation") + 45);
        Capture(camera, Path.Combine(output, "panorama-rotated.jpg"));
        var corrected = CorrectedSky(sky);
        overrideSky.material = corrected;
        Capture(camera, Path.Combine(output, "panorama-corrected.jpg"));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.05f, .08f, .13f);
        Capture(camera, Path.Combine(output, "solid-control.jpg"));
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(sky);
        Object.DestroyImmediate(corrected);
    }

    public static void ApplyCampusCorrections()
    {
        var campus = EditorSceneManager.OpenScene(Campus);
        var parking = campus.GetRootGameObjects().Single(root => root.name == "V33 • Bãi xe và khu nghỉ").transform;
        var covers = AdjustParking(parking);
        Physics.SyncTransforms();
        var planters = campus.GetRootGameObjects().Single(root => root.name == "Campus_Architecture")
            .GetComponentsInChildren<Collider>(true)
            .Where(collider => collider.enabled && collider.name == "Planter").ToArray();
        var marks = campus.GetRootGameObjects().Where(root => root.name.StartsWith("Patrol_Waypoint_", StringComparison.Ordinal))
            .OrderBy(root => root.name).Select(root => root.transform.position).ToArray();
        if (marks.Length != 4 || planters.Length == 0 || covers.Length != 3)
            throw new InvalidDataException($"Missing campus validation inputs: waypoints={marks.Length} planters={planters.Length} covers={covers.Length}");
        foreach (var cover in covers)
        {
            var bounds = cover.bounds;
            if (planters.Any(planter => planter.bounds.Intersects(bounds)))
                throw new InvalidDataException($"{cover.name} overlaps a planter.");
            for (int i = 0; i < marks.Length; i++)
                for (int sample = 0; sample <= 20; sample++)
                    if (bounds.SqrDistance(Vector3.Lerp(marks[i], marks[(i + 1) % marks.Length], sample / 20f)) < .52f * .52f)
                        throw new InvalidDataException($"{cover.name} blocks the patrol route.");
        }
        var sourceSky = RenderSettings.skybox;
        if (AssetDatabase.LoadAssetAtPath<Material>(SkyMaterial) is Material existing && existing)
            RenderSettings.skybox = existing;
        else
        {
            var material = CorrectedSky(sourceSky);
            AssetDatabase.CreateAsset(material, SkyMaterial);
            RenderSettings.skybox = material;
        }
        if (!EditorSceneManager.SaveScene(campus)) throw new IOException("Cannot save corrected Campus.");

        var floor = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var film = floor.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var filmParking = film.campusSet.GetComponentsInChildren<Transform>(true)
            .Single(item => item.name.StartsWith("V33 • Bãi xe và khu nghỉ", StringComparison.Ordinal));
        AdjustParking(filmParking);
        if (!EditorSceneManager.SaveScene(floor)) throw new IOException("Cannot save the matching cinematic parking position.");
        Debug.Log($"[V34] Three car colliders clear of {planters.Length} planter bounds and {marks.Length} patrol waypoints.");
    }

    private static Material CorrectedSky(Material source)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(SkyShader);
        if (!shader || !shader.isSupported) throw new InvalidDataException("Campus panorama shader is unavailable.");
        var corrected = new Material(shader) { name = "Campus HDR Panorama" };
        corrected.SetTexture("_MainTex", source.GetTexture("_MainTex"));
        corrected.SetColor("_Tint", source.GetColor("_Tint"));
        corrected.SetFloat("_Exposure", source.GetFloat("_Exposure"));
        corrected.SetFloat("_Rotation", source.GetFloat("_Rotation"));
        return corrected;
    }

    private static BoxCollider[] AdjustParking(Transform parking)
    {
        var pavement = parking.Find("Sân bãi xe bên hông");
        var position = pavement.localPosition;
        pavement.localPosition = new Vector3(position.x, position.y, 41.45f);
        var scale = pavement.localScale;
        pavement.localScale = new Vector3(scale.x, scale.y, 13f);
        var lines = Enumerable.Range(0, parking.childCount).Select(parking.GetChild)
            .Where(child => child.name == "Vạch sơn bãi xe").OrderBy(child => child.localPosition.x).ToArray();
        for (int i = 0; i < lines.Length; i++)
        {
            position = lines[i].localPosition;
            lines[i].localPosition = new Vector3(-23.525f + i * 3.05f, position.y, 45.35f);
            if (i > 3) lines[i].gameObject.SetActive(false);
        }
        for (int i = 1; i <= 3; i++)
        {
            string name = $"Ô tô giảng viên {i}";
            var car = parking.Find(name);
            position = car.localPosition;
            float offset = 45.35f - position.z;
            car.localPosition += Vector3.forward * offset;
            var cover = parking.Find(name + " • vật che tầm nhìn");
            if (cover) cover.localPosition += Vector3.forward * offset;
        }
        return parking.GetComponentsInChildren<BoxCollider>().Where(collider =>
            collider.name.StartsWith("Ô tô giảng viên ", StringComparison.Ordinal)).ToArray();
    }

    private static string Hierarchy(Transform item) => item.parent ? $"{Hierarchy(item.parent)}/{item.name}" : item.name;

    private static string ReviewDirectory()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-hus-review-directory");
        if (index < 0 || index + 1 >= args.Length)
            throw new ArgumentException("Set -hus-review-directory to a folder on drive D.");
        return Path.GetFullPath(args[index + 1]);
    }

    private static string Vector(Vector3 value) =>
        string.Format(CultureInfo.InvariantCulture, "{0:F3},{1:F3},{2:F3}", value.x, value.y, value.z);

    private static void Capture(Camera camera, string path)
    {
        var previous = RenderTexture.active;
        bool asyncShaders = ShaderUtil.allowAsyncCompilation;
        var buffer = RenderTexture.GetTemporary(960, 540, 24);
        var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            camera.targetTexture = buffer;
            camera.Render();
            RenderTexture.active = buffer;
            pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToJPG(88));
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(buffer);
            Object.DestroyImmediate(pixels);
        }
    }
}
