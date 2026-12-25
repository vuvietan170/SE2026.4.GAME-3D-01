using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HUSEscape.Audio;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V37Production
{
    private const string Scenes = "Assets/_Project/Scenes/";
    private const string Art = "Assets/_Project/Art/V37/";
    private const string Audio = "Assets/_Project/Audio/Cinematic/V37/";
    private static AudioMixerGroup bus;

    public static void BuildFinal()
    {
        ApplyPipelineShadowTiers();
        V21T3Refinement.BuildExistingScene();
    }

    public static void Author()
    {
        bus = HorrorBus();
        V22T3Environment.LoadPrefabs();
        var floor = EditorSceneManager.OpenScene(Scenes + "Floor01_Prototype.unity");
        if (All<MidnightEvent>(floor).Any(item => item.eventIndex == 7))
            throw new InvalidOperationException("V37 is already authored in Floor01.");
        AuthorFloor(floor);
        RetireExtraLabelBackings(floor);
        TuneShadows(floor);
        BindSoundscape(floor);
        Save(floor);

        var campus = EditorSceneManager.OpenScene(Scenes + "Campus_Prototype.unity");
        AuthorCampus(campus);
        TuneShadows(campus);
        BindSoundscape(campus);
        Save(campus);
        AssetDatabase.SaveAssets();
        Debug.Log("[V37 author] Spirit, hooded pursuit, audio, T3 and Campus scenes saved.");
    }

    public static void ApplyPipelineShadowTiers()
    {
        var floor = EditorSceneManager.OpenScene(Scenes + "Floor01_Prototype.unity");
        TuneShadows(floor);
        Save(floor);
        var campus = EditorSceneManager.OpenScene(Scenes + "Campus_Prototype.unity");
        TuneShadows(campus);
        Save(campus);
    }

    private static void AuthorFloor(Scene scene)
    {
        var events = All<MidnightEvent>(scene).ToDictionary(item => item.eventIndex);
        var film = All<MidnightCinematic>(scene).Single();
        var entry = events[0].entry;
        var whispers = Cue("DemonicWhispers.wav");
        var scream = Cue("PursuitShriek.wav");
        var wallScream = Cue("WallShriek.wav");
        var hallway = events[0];
        Replace(hallway, false, false, hallway.apparition.transform.position, Quaternion.Euler(0, 165, 0));
        hallway.hoverHeight = .61f;
        hallway.cueDelay = .63f;
        hallway.audioVolume = .31f;
        hallway.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Cinematic/V36/Cry.mp3");
        hallway.hideLightUntilEvent = true;
        Time(hallway, 1.45f, 2.05f, 4.04f);
        events[1].sound = whispers;
        events[1].cueDelay = .27f;
        events[1].audioVolume = .37f;
        Time(events[1], 0, 2f, 5.65f);

        // The archived clue still controls the encounter; show a second shape within the room rather than blocking the door.
        var classroom = events[3];
        Replace(classroom, true, true, classroom.apparition.transform.position, Quaternion.Euler(0, 195, 0));
        classroom.sound = whispers;
        classroom.audioVolume = .25f;
        classroom.cueDelay = .85f;
        Time(classroom, .84f, 1.7f, 3.95f);

        var lab = events[4];
        Replace(lab, false, true, lab.apparition.transform.position, Quaternion.Euler(0, 151, 0));
        lab.sound = wallScream;
        lab.audioVolume = .27f;
        lab.cueDelay = .64f;
        lab.hoverHeight = .43f;
        Time(lab, .75f, 1.2f, 3.18f);
        if (lab.apparition) lab.apparition.transform.localScale *= .9f;

        var exit = events[5];
        Replace(exit, true, true, exit.apparition.transform.position, exit.apparition.transform.rotation);
        if (exit.scenicDoor) exit.scenicDoor.localRotation *= Quaternion.Euler(0, 68, 0);
        exit.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Recordings/DoorClose.ogg");
        exit.cueDelay = 1.05f;
        exit.audioVolume = .34f;
        exit.movement = ApparitionMovement.Shadow;
        Time(exit, .0f, 1.75f, 2.85f);

        var stairs = MakeEvent(entry, 6, "V37 • Bóng lướt qua chiếu nghỉ", new Vector3(-16.0f, 6.57f, 66.97f), 2.15f, 1);
        Replace(stairs, false, true, new Vector3(-13.8f, 5.00f, 67.1f), Quaternion.Euler(0, 270, 0));
        stairs.shadowEnd = new GameObject("Qua khỏi chiếu nghỉ").transform;
        stairs.shadowEnd.SetParent(stairs.transform, false);
        stairs.shadowEnd.position = new Vector3(-16.5f, 5.42f, 69.1f);
        stairs.sound = whispers;
        stairs.audioVolume = .26f;
        stairs.hoverHeight = .66f;
        stairs.movement = ApparitionMovement.Shadow;
        Time(stairs, .38f, 2.25f, 3.12f);

        var breaker = All<T3Station>(scene).Single(station => station.role == T3Station.Role.Breaker);
        var at = breaker.transform.position;
        var hunt = MakeEvent(entry, 7, "V37 • Thực thể tầng 3", at + new Vector3(0, -.12f, -.94f), 3.6f, 5);
        Replace(hunt, true, false, at + new Vector3(-2.2f, -.90f, -.85f), Quaternion.Euler(0, 100, 0));
        hunt.movement = ApparitionMovement.Hunt;
        hunt.sound = scream;
        hunt.audioVolume = .37f;
        hunt.cueDelay = .48f;
        hunt.hoverHeight = .48f;
        hunt.requiresSight = true;
        Time(hunt, .70f, 6.5f, 7.45f);

        foreach (var current in All<MidnightEvent>(scene))
            current.soundBus = bus;
        var reverb = new GameObject("V37 • Phản âm hành lang LAB").AddComponent<AudioReverbZone>();
        reverb.transform.position = film.work.position + new Vector3(-5.7f, .7f, 4.15f);
        reverb.reverbPreset = AudioReverbPreset.StoneCorridor;
        reverb.minDistance = 3;
        reverb.maxDistance = 9;
    }

    private static void AuthorCampus(Scene scene)
    {
        var beat = All<MidnightEvent>(scene).Single(item => item.eventIndex == 2);
        beat.name = "V37 • Đèn xe bật trong bãi giảng viên";
        beat.sound = Cue("DemonicWhispers.wav");
        beat.soundBus = bus;
        beat.audioVolume = .28f;
        beat.cueDelay = .28f;
        beat.hideLightUntilEvent = true;
        beat.alteredSet = new GameObject("Đèn pha bãi xe");
        beat.alteredSet.transform.SetParent(beat.transform, true);
        for (int i = 0; i < 2; i++)
        {
            var light = new GameObject("Đèn pha").AddComponent<Light>();
            light.transform.SetParent(beat.alteredSet.transform);
            light.transform.SetPositionAndRotation(new Vector3(-15.90f + (i == 0 ? -.54f : .54f), .74f, 43.78f),
                Quaternion.Euler(5, 174, 0));
            light.type = LightType.Spot;
            light.spotAngle = 55;
            light.innerSpotAngle = 23;
            light.range = 10.2f;
            light.intensity = 7.4f;
            light.color = new Color(.96f, .88f, .73f);
            light.shadows = LightShadows.None;
        }
        beat.alteredSet.SetActive(false);
        Time(beat, 0f, 2f, 4.7f);

        var detail = new GameObject("V37 • Campus, chân tường và bồn cây").transform;
        var planter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV19/planter_box_01/Mesh.fbx");
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/planter_box_01.mat");
        foreach (var renderer in All<MeshRenderer>(scene).Where(item => item.enabled && item.name is "Planter" or "Gate_Planter").ToArray())
        {
            Bounds b = renderer.bounds;
            if (!planter || !stone || b.size.y < .12f || b.size.y > .8f || b.size.x > 5 || b.size.z > 5) continue;
            var mounted = V22T3Environment.Mount(planter, detail, "Bồn cây hoàn thiện", b.center, b.size, Quaternion.identity);
            foreach (var surface in mounted.GetComponentsInChildren<Renderer>(true))
                surface.sharedMaterials = surface.sharedMaterials.Select(_ => stone).ToArray();
            renderer.enabled = false;
        }

        var cover = All<MeshRenderer>(scene).FirstOrDefault(item => item.name == "Stealth_Cover_Wall" && item.enabled);
        if (cover)
        {
            var b = cover.bounds;
            bool alongX = b.size.x > b.size.z;
            var axis = alongX ? Vector3.right : Vector3.forward;
            float length = alongX ? b.size.x : b.size.z;
            var facing = alongX ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            for (int i = 0; i < 3; i++)
                V22T3Environment.Mount("Pilaster", detail, "Trụ kết thúc tường bao",
                    b.center + axis * length * (.34f * (i - 1)),
                    new Vector3(.26f + Mathf.Min(b.size.x, b.size.z), b.size.y + .08f, .27f), facing);
        }
    }

    private static void RetireExtraLabelBackings(Scene scene)
    {
        int count = 0;
        foreach (var item in All<MeshRenderer>(scene))
        {
            if (item.name is not ("Key_A102_Label_OpaqueBacking" or "Key_Lab_Label_OpaqueBacking" or "Cabinet_Label_OpaqueBacking")) continue;
            if (!item.enabled) continue;
            item.enabled = false;
            count++;
        }
        Debug.Log($"[V37 art] Retired {count} redundant sign backings; text and interaction still use their current anchors.");
    }

    private static void TuneShadows(Scene scene)
    {
        int count = 0;
        foreach (var light in All<Light>(scene))
        {
            if (light.type is not (LightType.Point or LightType.Spot) || light.shadows == LightShadows.None ||
                light.name.Contains("Flashlight", StringComparison.OrdinalIgnoreCase) ||
                light.name.Contains("đèn pin", StringComparison.OrdinalIgnoreCase) ||
                light.lightmapBakeType == LightmapBakeType.Baked) continue;
            var data = new SerializedObject(light.GetUniversalAdditionalLightData());
            var tier = data.FindProperty("m_AdditionalLightsShadowResolutionTier");
            tier.intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
            data.ApplyModifiedPropertiesWithoutUndo();
            if (light.type == LightType.Point && light.range < 4f && light.intensity < 1.1f)
                light.shadows = LightShadows.None;
            count++;
        }
        Debug.Log($"[V37 lights] {scene.name}: normalized atlas cost of {count} local fixtures.");
    }

    private static void BindSoundscape(Scene scene)
    {
        var scrape = Cue("BatonScrape.mp3");
        foreach (var field in All<NightSoundscape>(scene))
        {
            field.batonScrape = scrape;
            field.horrorBus = bus;
        }
    }

    private static MidnightEvent MakeEvent(JourneySceneEntry entry, int id, string label, Vector3 position, float radius, int stage)
    {
        var beat = new GameObject(label).AddComponent<MidnightEvent>();
        beat.transform.position = position;
        beat.entry = entry;
        beat.eventIndex = id;
        beat.minimumStage = stage;
        beat.radius = radius;
        return beat;
    }

    internal static void Replace(MidnightEvent beat, bool hooded, bool shadow, Vector3 position, Quaternion rotation)
    {
        var parent = beat.apparition ? beat.apparition.transform.parent : beat.transform;
        if (beat.apparition) beat.apparition.SetActive(false);
        string model = hooded ? "HoodedPresence" : "BloodStainedSpirit";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + model + ".fbx");
        if (!source) throw new FileNotFoundException(model);
        var actor = new GameObject("V37 • " + model);
        actor.transform.SetParent(parent, false);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(source, actor.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        var meshes = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (meshes.Length != 1 || meshes[0].bones.Length < 5 || meshes[0].sharedMesh.GetIndexCount(0) / 3 > 28000)
            throw new InvalidDataException($"Invalid spectral skin: {model}.");
        var mesh = meshes[0];
        var bounds = mesh.bounds;
        if (bounds.size.y < .1f || !float.IsFinite(bounds.size.y)) throw new InvalidDataException($"Unknown model orientation: {model}.");
        body.transform.localScale *= (hooded ? 1.88f : 1.64f) / bounds.size.y;
        bounds = mesh.bounds;
        body.transform.position += actor.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        mesh.sharedMaterial = Surface(hooded, shadow);
        mesh.shadowCastingMode = ShadowCastingMode.Off;
        mesh.receiveShadows = false;
        mesh.updateWhenOffscreen = false;
        var animator = actor.GetComponentInChildren<Animator>();
        if (animator) animator.enabled = false;
        var pose = actor.AddComponent<SpectralPose>();
        pose.hooded = hooded;
        var bones = body.GetComponentsInChildren<Transform>(true);
        Transform Joint(string name) => bones.SingleOrDefault(bone => bone.name.Equals(name, StringComparison.Ordinal));
        pose.spine = Joint(hooded ? "Spine" : "Torso");
        pose.head = Joint("Head");
        pose.leftArm = Joint(hooded ? "LeftArm" : "Veil.L");
        pose.rightArm = Joint(hooded ? "RightArm" : "Veil.R");
        pose.leftElbow = Joint("LeftForeArm");
        pose.rightElbow = Joint("RightForeArm");
        pose.hem = Joint("Hem");
        if (!pose.spine || !pose.head || !pose.leftArm || !pose.rightArm)
            throw new InvalidDataException($"Spectral pose binding incomplete: {model} ({string.Join(", ", bones.Select(bone => bone.name))}).");
        if (!shadow && beat.apparition && beat.apparition.GetComponentInChildren<ParticleSystem>(true) is ParticleSystem reference)
        {
            var mist = Object.Instantiate(reference.gameObject, actor.transform);
            mist.transform.localPosition = new Vector3(0, .2f, -.11f);
            mist.transform.localRotation = Quaternion.identity;
        }
        actor.transform.SetPositionAndRotation(position, rotation);
        beat.apparition = actor;
        beat.motion = null;
        beat.soundBus = bus;
        actor.SetActive(false);
        Debug.Log($"[V37 model] Event {beat.eventIndex}: {model}, {mesh.sharedMesh.GetIndexCount(0) / 3} triangles, {mesh.bones.Length} joints.");
    }

    private static Material Surface(bool hooded, bool shadow)
    {
        string name = (hooded ? "Hooded" : "Spirit") + (shadow ? " shadow" : " spectral");
        string path = Art + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing) return existing;
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "SpectralSurface.shader");
        if (!shader) throw new FileNotFoundException("Spectral Surface");
        var material = new Material(shader) { name = name };
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + $"Models/{(hooded ? "Hooded" : "Spirit")}.png"));
        material.SetColor("_Tint", shadow ? new Color(.39f, .48f, .62f) : new Color(.86f, .92f, .98f));
        material.SetFloat("_Shade", shadow ? .36f : .78f);
        material.SetFloat("_Body", shadow ? .64f : .97f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static AudioMixerGroup HorrorBus()
    {
        const string path = Art + "Horror.mixer";
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
        if (!mixer)
        {
            var type = TypeCache.GetTypesDerivedFrom<AudioMixer>()
                .SingleOrDefault(item => item.FullName == "UnityEditor.Audio.AudioMixerController");
            var method = type?.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(string) }, null);
            if (method == null) throw new MissingMethodException("Unity Editor AudioMixer creation API");
            method.Invoke(null, new object[] { path });
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
        }
        return mixer.FindMatchingGroups("Master").Single();
    }

    private static AudioClip Cue(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name)
        ?? throw new FileNotFoundException(Audio + name);

    private static T[] All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    private static void Time(MidnightEvent beat, float hold, float travel, float duration)
    {
        var binding = new SerializedObject(beat);
        binding.FindProperty("apparitionHold").floatValue = hold;
        binding.FindProperty("apparitionTravel").floatValue = travel;
        binding.FindProperty("minimumDuration").floatValue = duration;
        binding.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
    }
}
