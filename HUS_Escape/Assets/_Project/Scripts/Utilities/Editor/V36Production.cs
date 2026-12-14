using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V36Production
{
    private const string Scenes = "Assets/_Project/Scenes/";
    private const string Art = "Assets/_Project/Art/V36/";
    private const string Audio = "Assets/_Project/Audio/Cinematic/V36/";

    public static void Author()
    {
        if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Project/Art", "V36");
        var floor = EditorSceneManager.OpenScene(Scenes + "Floor01_Prototype.unity");
        var film = InScene<MidnightCinematic>(floor).Single();
        film.name = "V36 • Ca phim nửa đêm";
        film.dialogue = new[] { film.dialogue[0], film.dialogue[1], Cue("03_BaoVe.wav"), Cue("04_An.wav"),
            film.dialogue[4], Cue("06_Wake.wav") };
        film.shadowStart = film.shadowEnd = null;
        if (film.clock) film.clock.text = "17:30";
        if (film.phone) film.phone.text = "00:00";
        if (film.story.screen) film.story.screen.text = "LAB • PHIÊN LÀM VIỆC ĐÃ KHÓA";
        if (film.story.workDesk && film.story.workDesk.name.Contains("điểm danh", StringComparison.OrdinalIgnoreCase))
            film.story.workDesk.name = "Màn hình LAB";
        var archive = InScene<T3Station>(floor).Single(item => item.role == T3Station.Role.Archive);
        archive.label = "Chép nhật ký bảo trì năm 2018 vào USB";
        var events = InScene<MidnightEvent>(floor).ToDictionary(item => item.eventIndex);
        var original = events[0];
        original.name = "V36 • Hồn ma cuối hành lang";
        var cry = Cue("Cry.mp3");
        var whisper = Cue("Whisper.mp3");
        var scream = Cue("Shriek.mp3");
        var latch = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Recordings/DoorClose.ogg");
        Configure(original, ApparitionMovement.Drift, film.idle, cry, whisper, .48f, .43f, 1.0f, 2.6f, 3.95f);
        original.title = original.message = "";
        var first = events[1];
        first.name = "V36 • Tiếng thì thầm sau tường";
        Configure(first, ApparitionMovement.Legacy, null, whisper, null, 0, .27f, 0, 2f, 3.6f);
        first.title = first.message = "";

        var classroom = events[3];
        classroom.transform.parent.name = "V36 • Hiện tượng sau nửa đêm";
        classroom.name = "V36 • Căn phòng vọng lại";
        classroom.title = "VẾT MỰC TRÊN BÀN";
        classroom.message = "Tấm ảnh cũ vẫn nằm cạnh ba mảnh ghi chú. Vết mực còn ướt, dù mặt bàn phủ bụi.";
        Configure(classroom, ApparitionMovement.Shadow, film.idle, whisper, null, .58f, .31f, .8f, 2.0f, 3.45f);
        if (!classroom.shadowEnd)
        {
            var mark = new GameObject("Điểm khuất bóng").transform;
            mark.SetParent(classroom.transform);
            mark.position = classroom.apparition.transform.position + Vector3.right * 1.2f;
            classroom.shadowEnd = mark;
        }

        var lab = events[4];
        lab.name = "V36 • Bóng sau cửa kính";
        lab.title = lab.message = "";
        if (!lab.apparition)
        {
            lab.apparition = Object.Instantiate(original.apparition, lab.transform);
            lab.apparition.transform.SetPositionAndRotation(film.work.position + new Vector3(-2.7f, .03f, 3.17f),
                Quaternion.Euler(0, 145, 0));
        }
        Configure(lab, ApparitionMovement.Shadow, film.idle, whisper, null, .67f, .35f, .31f, 1.6f, 2.5f);

        var exit = events[5];
        exit.name = "V36 • Tiếng đuổi sau cửa sảnh";
        exit.title = exit.message = "";
        if (!exit.apparition)
        {
            exit.apparition = Object.Instantiate(original.apparition, exit.transform);
            exit.apparition.transform.SetPositionAndRotation(exit.transform.position + new Vector3(-2.55f, -.71f, -.72f),
                Quaternion.identity);
        }
        Configure(exit, ApparitionMovement.Pursuit, film.idle, scream, latch, .42f, .32f, .22f, 1.9f, 2.68f);
        if (exit.scenicDoor && exit.scenicDoor.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidDataException("The apparition door may not participate in collision.");

        foreach (var beat in events.Values.Where(beat => beat.apparition))
            Dress(beat.apparition, beat.movement == ApparitionMovement.Shadow);
        Bake(floor, new Bounds(new Vector3(12, 7, 31), new Vector3(87, 19, 101)));
        Save(floor);

        var campus = EditorSceneManager.OpenScene(Scenes + "Campus_Prototype.unity");
        Bake(campus, new Bounds(new Vector3(0, 2, 34), new Vector3(99, 10, 113)));
        Save(campus);
        var office = EditorSceneManager.OpenScene(Scenes + "TrainingOffice_Prototype.unity");
        var officeGuards = InScene<PatrolGuard>(office).ToArray();
        if (officeGuards.Length > 0)
        {
            var bounds = new Bounds(officeGuards[0].transform.position, new Vector3(42, 9, 42));
            foreach (var guard in officeGuards)
                foreach (var point in guard.waypoints.Where(point => point))
                    bounds.Encapsulate(point.position);
            Bake(office, bounds);
            Save(office);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[V36 author] Midnight opening, six compatible haunt identities and patrol route data saved.");
    }

    private static void Configure(MidnightEvent beat, ApparitionMovement movement, AnimationClip pose, AudioClip sound,
        AudioClip exitCue, float height, float volume, float hold, float travel, float duration)
    {
        beat.movement = movement;
        beat.hoverHeight = height;
        beat.audioVolume = volume;
        beat.motion = pose;
        beat.sound = sound;
        beat.hideLightUntilEvent = beat.fixture;
        var binding = new SerializedObject(beat);
        binding.FindProperty("exitCue").objectReferenceValue = exitCue;
        binding.FindProperty("apparitionHold").floatValue = hold;
        binding.FindProperty("apparitionTravel").floatValue = travel;
        binding.FindProperty("minimumDuration").floatValue = duration;
        binding.ApplyModifiedPropertiesWithoutUndo();
    }

    private static AudioClip Cue(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name)
        ?? throw new FileNotFoundException(Audio + name);

    private static IEnumerable<T> InScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
    }

    private static void Bake(Scene scene, Bounds bounds)
    {
        var settings = NavMesh.GetSettingsByID(0);
        if (settings.agentTypeID < 0) settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = .30f;
        settings.agentHeight = 1.74f;
        settings.agentClimb = .31f;
        settings.agentSlope = 43f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = .12f;
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, ~(1 << 2), NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(source => source.component is Collider collider &&
            (collider.isTrigger || collider.attachedRigidbody || collider is CharacterController ||
                collider.GetComponentInParent<PatrolGuard>() || collider.GetComponentInParent<MidnightEvent>() ||
                collider.GetComponentInParent<DoorInteraction>()));
        if (sources.Count == 0) throw new InvalidDataException($"No navigation sources in {scene.name}.");
        string path = Art + scene.name + " navigation.asset";
        var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (!data)
        {
            data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (!data) throw new InvalidDataException($"No navigation data in {scene.name}.");
            AssetDatabase.CreateAsset(data, path);
        }
        else NavMeshBuilder.UpdateNavMeshData(data, settings, sources, bounds);

        var holder = InScene<PatrolNavigation>(scene).SingleOrDefault();
        if (!holder) holder = new GameObject("V36 • Dữ liệu đường tuần tra").AddComponent<PatrolNavigation>();
        holder.data = data;
        var preview = NavMesh.AddNavMeshData(data);
        var mesh = NavMesh.CalculateTriangulation();
        var guards = InScene<PatrolGuard>(scene).ToArray();
        int matched = guards.Count(guard => NavMesh.SamplePosition(guard.transform.position, out _, 1.25f, NavMesh.AllAreas));
        preview.Remove();
        Debug.Log($"[V36 navigation] {scene.name} sources={sources.Count}; vertices={mesh.vertices.Length}; guard starts={matched}/{guards.Length}.");
        if (mesh.vertices.Length == 0 || matched == 0) throw new InvalidDataException($"No usable guard surface in {scene.name}.");
    }

    private static void Dress(GameObject actor, bool dark)
    {
        var rig = actor.GetComponentInChildren<Animator>(true);
        if (!rig || !rig.isHuman) throw new InvalidDataException("Apparition avatar missing.");
        var existing = actor.transform.Find("V36 • Tà áo");
        if (existing) return;
        var fabric = Fabric(dark);
        if (dark)
            foreach (var piece in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                piece.sharedMaterials = piece.sharedMaterials.Select(_ => fabric).ToArray();
        var mantle = new GameObject("V36 • Tà áo");
        Vector3 waist = rig.GetBoneTransform(HumanBodyBones.Hips).position;
        mantle.transform.SetPositionAndRotation(waist + Vector3.up * .11f, actor.transform.rotation);
        mantle.transform.SetParent(actor.transform, true);
        mantle.AddComponent<MeshFilter>().sharedMesh = MantleMesh();
        var renderer = mantle.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = fabric;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        actor.name = dark ? "Bóng đen lơ lửng" : "Ma nữ áo dài";
        if (!dark)
        {
            var mist = new GameObject("Sương theo tà áo");
            mist.transform.SetParent(mantle.transform, false);
            mist.transform.localPosition = Vector3.down * .58f;
            bool active = actor.activeSelf;
            actor.SetActive(false);
            var particles = mist.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 2.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .76f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .076f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.016f, .09f);
            main.startColor = new Color(.56f, .66f, .74f, .38f);
            main.maxParticles = 14;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 5f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .20f;
            var particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = MistMaterial();
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            actor.SetActive(active);
        }
    }

    private static Material MistMaterial()
    {
        const string path = Art + "Apparition mist.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material Fabric(bool dark)
    {
        string path = Art + (dark ? "Shadow fabric" : "Apparition fabric") + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Art + "ApparitionFabric.shader"));
        material.SetColor("_Tint", dark ? new Color(.038f, .055f, .078f) : new Color(.54f, .64f, .71f));
        if (dark) material.SetFloat("_Motion", .35f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Mesh MantleMesh()
    {
        const string path = Art + "Apparition mantle.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        const int rows = 13, columns = 42;
        var vertices = new Vector3[(rows + 1) * (columns + 1)];
        var uv = new Vector2[vertices.Length];
        var indices = new List<int>(rows * columns * 6);
        for (int row = 0; row <= rows; row++)
        {
            float t = row / (float)rows;
            for (int col = 0; col <= columns; col++)
            {
                float u = col / (float)columns;
                float angle = u * Mathf.PI * 2;
                float pleat = Mathf.Cos(angle * 9f + t * .7f) * Mathf.Lerp(.009f, .047f, t);
                float x = Mathf.Sin(angle) * (Mathf.Lerp(.22f, .35f, t) + pleat);
                float z = Mathf.Cos(angle) * (Mathf.Lerp(.148f, .25f, t) + pleat) - t * t * .17f;
                float y = -t * (.94f + t * .11f * Mathf.Sin(angle * 3 + .6f));
                int i = row * (columns + 1) + col;
                vertices[i] = new Vector3(x, y, z);
                uv[i] = new Vector2(u, t);
                if (row == rows || col == columns) continue;
                int below = i + columns + 1;
                indices.AddRange(new[] { i, below, i + 1, i + 1, below, below + 1 });
            }
        }
        mesh = new Mesh { name = "Pleated apparition mantle", vertices = vertices, uv = uv };
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
