using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    private const string FinalGroup = "V34 • Chi tiết kiến trúc";
    private const string FinalArt = "Assets/_Project/Art/V34";
    private static readonly string[] FinalScenes = { "Floor01_Prototype", "Campus_Prototype", "TrainingOffice_Prototype" };

    public static void FinishV34()
    {
        if (!AssetDatabase.IsValidFolder(FinalArt)) AssetDatabase.CreateFolder("Assets/_Project/Art", "V34");
        V22T3Environment.LoadPrefabs();
        MakeCaptureArt();
        foreach (string name in FinalScenes)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity");
            var roots = scene.GetRootGameObjects();
            var entry = roots.SelectMany(root => root.GetComponentsInChildren<JourneySceneEntry>(true)).Single();
            EnhanceStudent(entry);
            SizeLocalShadowMaps(roots);
            if (name == "Floor01_Prototype")
            {
                var film = roots.SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
                FinishCampusElevation(film.campusSet);
                FinishLab(film);
                FinishGhost(roots);
            }
            if (name == "Campus_Prototype") FinishCampusElevation(null);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save " + name);
        }
        AssetDatabase.SaveAssets();
    }

    private static Material FinalSurface(string label, Material source, Color tint, float smoothness, bool replaceTint)
    {
        string path = FinalArt + "/" + label + ".mat";
        var result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (result) return result;
        result = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        result.name = label;
        if (replaceTint) result.SetColor("_BaseColor", tint);
        result.SetFloat("_Smoothness", smoothness);
        result.enableInstancing = true;
        AssetDatabase.CreateAsset(result, path);
        return result;
    }

    private static void FinishCampusElevation(Transform set)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var roots = set ? set.GetComponentsInChildren<Transform>(true) : scene.GetRootGameObjects().Select(root => root.transform).ToArray();
        if (roots.Any(root => root.name == FinalGroup)) return;
        var t3 = roots.FirstOrDefault(root => root.name.StartsWith("Campus_Architecture", StringComparison.Ordinal))?.Find("T3_Building");
        var office = roots.FirstOrDefault(root => root.name.StartsWith("TrainingOffice_CampusEntrance", StringComparison.Ordinal))?.Find("Office_Exterior");
        if (!t3 || !office)
        {
            if (!set) throw new InvalidDataException("Campus facade references missing.");
            return;
        }
        var area = new GameObject(FinalGroup).transform;
        if (set) area.SetParent(set, false);
        Vector3 offset = set ? set.position : Vector3.zero;
        var original = t3.GetComponent<Renderer>().sharedMaterial;
        var plaster = FinalSurface("Exterior plaster", original, new Color(.67f, .65f, .56f), .16f, true);
        var concrete = FinalSurface("Precast trim", original, new Color(.56f, .58f, .58f), .21f, true);
        var paintedMetal = FinalSurface("Rainwater hardware", null, new Color(.15f, .18f, .18f), .26f, true);
        t3.GetComponent<Renderer>().sharedMaterial = plaster;
        office.GetComponent<Renderer>().sharedMaterial = plaster;
        Elevation(area, t3.GetComponent<Renderer>().bounds, 1, true, concrete, paintedMetal);
        Elevation(area, office.GetComponent<Renderer>().bounds, -1, false, concrete, paintedMetal);
        for (int i = 0; i < 2; i++)
        {
            float x = -15f + i * 6f;
            Beam(area, "Ốp trụ cổng", offset + new Vector3(x, 1.88f, 61.99f), new Vector3(.60f, 3.76f, .55f), concrete);
            Beam(area, "Nắp trụ cổng", offset + new Vector3(x, 3.75f, 61.99f), new Vector3(.71f, .14f, .68f), concrete);
        }
        Debug.Log($"[V34 world] Finished two elevations and the gate in {(set ? "the daytime set" : "Campus")}.");
    }

    private static void SizeLocalShadowMaps(GameObject[] roots)
    {
        int mapLights = 0;
        foreach (var light in roots.SelectMany(root => root.GetComponentsInChildren<Light>(true)))
        {
            if (light.shadows == LightShadows.None || light.type is not (LightType.Point or LightType.Spot)) continue;
            // Each point light needs up to six slices. Reserve the larger slices for spotlights.
            var data = light.GetComponent<UniversalAdditionalLightData>() ?? light.gameObject.AddComponent<UniversalAdditionalLightData>();
            var serialized = new SerializedObject(data);
            serialized.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                light.type == LightType.Point ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow
                    : UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            mapLights++;
        }
        Debug.Log($"[V34 shadows] Sized {mapLights} local shadow maps.");
    }

    private static void Elevation(Transform area, Bounds building, int side, bool tall, Material concrete, Material metal)
    {
        float wall = building.center.z + building.extents.z * side;
        Vector3 center = building.center;
        Beam(area, "Viền mái có gờ hắt nước", new Vector3(center.x, building.max.y - .12f, wall + side * .12f),
            new Vector3(building.size.x + .04f, .24f, .37f), concrete);
        var levels = tall ? new[] { 3.76f, 6.71f, 9.66f } : new[] { 3.74f, 6.57f };
        foreach (float y in levels)
            Beam(area, "Dầm bê tông mặt đứng", new Vector3(center.x, building.min.y + y, wall + side * .09f),
                new Vector3(building.size.x, .16f, .24f), concrete);
        for (int edge = -1; edge <= 1; edge += 2)
        {
            float x = center.x + edge * (building.extents.x - .25f);
            Beam(area, "Cột biên", new Vector3(x, center.y, wall + side * .072f),
                new Vector3(.34f, building.size.y, .22f), concrete);
            Beam(area, "Ống thoát nước mái", new Vector3(x - edge * .33f, center.y, wall + side * .11f),
                new Vector3(.09f, building.size.y - .35f, .10f), metal);
        }
        Beam(area, "Mái che sảnh", new Vector3(center.x, building.min.y + 3.61f, wall + side * .66f),
            new Vector3(tall ? 5.7f : 4.55f, .23f, 1.42f), concrete);
        if (!tall) return;
        foreach (float y in new[] { 4.18f, 7.17f })
            for (int bay = -2; bay <= 2; bay++)
                Beam(area, "Bậu cửa sổ T3", new Vector3(center.x + bay * 4f, building.min.y + y, wall + side * .18f),
                    new Vector3(2.18f, .11f, .47f), concrete);
    }

    private static void Beam(Transform parent, string name, Vector3 position, Vector3 size, Material surface)
    {
        var beam = new GameObject(name);
        beam.transform.SetParent(parent, false);
        beam.transform.position = position;
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Materials/V19/Chamfered casing.asset");
        beam.AddComponent<MeshFilter>().sharedMesh = mesh;
        beam.transform.localScale = new Vector3(size.x / mesh.bounds.size.x, size.y / mesh.bounds.size.y, size.z / mesh.bounds.size.z);
        var renderer = beam.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = surface;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void FinishLab(MidnightCinematic film)
    {
        if (!film.transform.Find("V34 • Ánh nắng LAB"))
        {
            var group = new GameObject("V34 • Ánh nắng LAB").transform;
            group.SetParent(film.transform, false);
            Vector3 origin = film.work.position;
            var lights = new List<Light>();
            for (int i = 0; i < 2; i++)
            {
                var fixture = new GameObject("Ánh hắt cửa sổ " + (i + 1)).AddComponent<Light>();
                fixture.transform.SetParent(group, false);
                var from = origin + new Vector3(3.55f, 2.22f, 1.8f + i * 2.4f);
                fixture.transform.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(-3.7f, -1.7f, .4f)));
                fixture.type = LightType.Spot;
                fixture.color = i == 0 ? new Color(1f, .93f, .81f) : new Color(.81f, .89f, 1f);
                fixture.range = 7f;
                fixture.spotAngle = 84f;
                fixture.innerSpotAngle = 48f;
                fixture.shadows = LightShadows.None;
                fixture.enabled = false;
                lights.Add(fixture);
            }
            film.windowLight = lights.ToArray();
        }
        if (film.labFill) film.labFill.shadows = LightShadows.None;
        if (film.story.monitorLight) film.story.monitorLight.shadows = LightShadows.None;
        var room = film.gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>(true))
            .Where(light => light.type == LightType.Point && light.shadows != LightShadows.None &&
                    Vector3.Distance(light.transform.position, film.work.position) < 8.5f)
            .OrderBy(light => Vector3.Distance(light.transform.position, film.work.position)).ToArray();
        foreach (var fill in room.Skip(2)) fill.shadows = LightShadows.None;
        Debug.Log($"[V34 world] LAB uses two window fills. Removed shadow allocation from {Mathf.Max(0, room.Length - 2)} local point fills.");
    }

    private static void EnhanceStudent(JourneySceneEntry entry)
    {
        var rig = entry.player.GetComponentInChildren<Animator>();
        if (!rig || !rig.isHuman) return;
        int changed = 0;
        foreach (var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var materials = renderer.sharedMaterials;
            bool updated = false;
            for (int i = 0; i < materials.Length; i++)
            {
                var slot = materials[i];
                if (!slot || slot.shader.name != "Universal Render Pipeline/Lit" ||
                    AssetDatabase.GetAssetPath(slot).StartsWith(FinalArt, StringComparison.Ordinal)) continue;
                bool skin = slot.name.Contains("skin", StringComparison.OrdinalIgnoreCase);
                bool hair = slot.name.Contains("hair", StringComparison.OrdinalIgnoreCase);
                if (!(skin || hair)) continue;
                materials[i] = FinalSurface("MinhAn " + slot.name, slot, default, skin ? .20f : .28f, false);
                updated = true;
                changed++;
            }
            if (updated) renderer.sharedMaterials = materials;
        }
        Debug.Log($"[V34 art] Minh An material slots refined in {entry.gameObject.scene.name}: {changed}.");
    }

    private static void FinishGhost(GameObject[] roots)
    {
        var ghost = roots.SelectMany(root => root.GetComponentsInChildren<MidnightEvent>(true)).Single(item => item.eventIndex == 0);
        if (ghost.fixture)
        {
            ghost.fixture.color = new Color(.65f, .77f, .86f);
            ghost.fixture.intensity = 2.9f;
            ghost.fixture.range = 3.6f;
            ghost.fixture.shadows = LightShadows.None;
        }
        var binding = new SerializedObject(ghost);
        binding.FindProperty("apparitionHold").floatValue = .62f;
        binding.FindProperty("apparitionTravel").floatValue = 1.53f;
        binding.FindProperty("exitCue").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Step.wav");
        binding.ApplyModifiedPropertiesWithoutUndo();
        ghost.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Ambient/Hall.wav");
    }

    private static void MakeCaptureArt()
    {
        const string folder = "Assets/_Project/Resources/V34";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Resources", "V34");
        var path = folder + "/CaptureArt.asset";
        var art = AssetDatabase.LoadAssetAtPath<MidnightCaptureArt>(path);
        if (!art) { art = ScriptableObject.CreateInstance<MidnightCaptureArt>(); AssetDatabase.CreateAsset(art, path); }
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(BatonSource);
        var baton = CreateBaton(FinalSurface("Night watch baton", null, new Color(.085f, .083f, .080f), .31f, true));
        if (!source) throw new FileNotFoundException(BatonSource);
        var root = new GameObject("Night watch baton grip");
        baton.transform.SetParent(root.transform, false);
        var mesh = baton.GetComponentsInChildren<MeshRenderer>().Single();
        var size = mesh.bounds.size;
        Vector3 longAxis = size.x > size.y && size.x > size.z ? Vector3.right : size.y > size.z ? Vector3.up : Vector3.forward;
        baton.transform.localRotation = Quaternion.FromToRotation(longAxis, Vector3.up);
        baton.transform.localPosition += Vector3.up * .133f - mesh.bounds.center;
        art.baton = PrefabUtility.SaveAsPrefabAsset(root, folder + "/NightWatchBaton.prefab");
        Object.DestroyImmediate(root);
        art.swing = CaptureTake("Sword_Attack_Standing");
        art.reaction = CaptureTake("Hit_Head");
        art.cue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Step.wav");
        EditorUtility.SetDirty(art);
        Debug.Log($"[V34 guard] Mesh {art.baton.name}. Swing {art.swing.name} ({art.swing.length:F2}s), reaction {art.reaction.name} ({art.reaction.length:F2}s).");
    }

    internal static AnimationClip CaptureTake(string name)
    {
        var path = $"Assets/ThirdParty/QuaterniusV34/{name}.fbx";
        if (AssetImporter.GetAtPath(path) is not ModelImporter importer) throw new FileNotFoundException(path);
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            var source = (ModelImporter)AssetImporter.GetAtPath("Assets/ThirdParty/QuaterniusUALV8/UAL1_Standard.fbx");
            var skeleton = importer.humanDescription;
            skeleton.human = source.humanDescription.human;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = skeleton;
            var takes = importer.defaultClipAnimations;
            foreach (var take in takes)
            {
                take.loopTime = false;
                take.lockRootHeightY = true;
                take.lockRootPositionXZ = true;
                take.lockRootRotation = true;
            }
            importer.clipAnimations = takes;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .First(take => take.humanMotion && !take.name.StartsWith("__", StringComparison.Ordinal));
    }
}
