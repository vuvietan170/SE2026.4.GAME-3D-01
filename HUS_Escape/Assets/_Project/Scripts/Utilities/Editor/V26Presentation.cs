using System;
using System.Collections.Generic;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.Player;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V26Presentation
{
    private const string Source = "Assets/ThirdParty/WorldV26";
    private const string Output = "Assets/_Project/Resources/V26";
    private const string SceneFolder = "Assets/_Project/Scenes";

    public static void Author()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!AssetDatabase.IsValidFolder(Output))
            AssetDatabase.CreateFolder("Assets/_Project/Resources", "V26");

        var camera = PrepareModel("Camera", new Vector3(.28f, .37f, .52f), Vector3.zero);
        PrepareModel("Flashlight", new Vector3(.084f, .046f, .190f), new Vector3(-.018f, 0, .028f));
        PrepareJammer();
        V22T3Environment.LoadPrefabs();
        var floor = Open("Floor01");
        AudioClip heartbeat = All<T3Exploration>(floor).Select(value => value.heartbeatCue).First(clip => clip);
        foreach (var scanner in All<T3Scanner>(floor).Where(value => !value.mobile))
            FitSecurityCamera(scanner, camera);
        RefineStudent(floor);
        Save(floor);

        var campus = Open("Campus");
        RefineStudent(campus);
        foreach (var cover in All<MeshRenderer>(campus).Where(value =>
                     value.name is "Stealth_Cover_Wall" or "Gate_StealthCover").ToArray())
        {
            var bounds = cover.bounds;
            var root = new GameObject("V26 • Covered masonry");
            root.transform.position = bounds.center;
            var segments = Mathf.RoundToInt(bounds.size.z / 2f);
            var size = new Vector3(bounds.size.x - .012f, bounds.size.y, bounds.size.z / segments);
            for (var index = 0; index < segments; index++)
            {
                var center = bounds.center + Vector3.forward * (size.z * (index + .5f) - bounds.extents.z);
                V22T3Environment.Mount("WallPanel", root.transform, "Painted wall bay", center, size, Quaternion.identity);
            }
            cover.enabled = false;
        }
        var feedback = All<CampusStealthHUD>(campus).Single();
        var audioObject = new GameObject("V26 • Pursuit heartbeat");
        var pulse = audioObject.AddComponent<AudioSource>();
        pulse.clip = heartbeat;
        pulse.loop = true;
        pulse.playOnAwake = false;
        pulse.volume = 0;
        var binding = new SerializedObject(feedback);
        binding.FindProperty("chasePulse").objectReferenceValue = pulse;
        binding.ApplyModifiedPropertiesWithoutUndo();
        Save(campus);

        var office = Open("TrainingOffice");
        RefineStudent(office);
        var reception = All<MeshRenderer>(office).Single(value => value.name == "Reception_Counter");
        var desk = new GameObject("V26 • Reception paperwork");
        var top = reception.bounds.max.y;
        V22T3Environment.Mount("Paper", desk.transform, "Administrative forms",
            new Vector3(-4.45f, top + .004f, 11.86f), new Vector3(.28f, .008f, .35f), Quaternion.Euler(0, -12, 0));
        V22T3Environment.Mount("Paper", desk.transform, "Counter register",
            new Vector3(-1.60f, top + .004f, 12.12f), new Vector3(.22f, .008f, .29f), Quaternion.Euler(0, 14, 0));
        Save(office);
        AssetDatabase.SaveAssets();
        Debug.Log("[V26] Authored camera, flashlight, jammer, student materials, cover cladding and chase feedback.");
    }

    private static Scene Open(string area) => EditorSceneManager.OpenScene($"{SceneFolder}/{area}_Prototype.unity");

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"Cannot save {scene.path}");
    }

    private static void FitSecurityCamera(T3Scanner scanner, GameObject prefab)
    {
        var old = scanner.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled &&
            r.name is "Mái che camera" or "Thân camera kim loại" or "Ống kính tối").ToArray();
        if (old.Length != 3 || !scanner.indicator) throw new InvalidOperationException($"Camera visuals changed: {scanner.name}");
        var camera = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scanner.transform);
        camera.transform.SetLocalPositionAndRotation(new Vector3(0, .14f, -.09f), Quaternion.identity);
        foreach (var renderer in old) renderer.enabled = false;
        SeatCameraIndicator(scanner);
    }

    public static void SeatAuthoredCameraIndicatorsAndBuild()
    {
        var scene = Open("Floor01");
        foreach (var scanner in All<T3Scanner>(scene).Where(value => !value.mobile))
            SeatCameraIndicator(scanner);
        Save(scene);
        V21T3Refinement.BuildExistingScene();
    }

    private static void SeatCameraIndicator(T3Scanner scanner)
    {
        Transform indicator = scanner.indicator.transform;
        indicator.SetParent(scanner.transform, false);
        indicator.SetLocalPositionAndRotation(new Vector3(.064f, .214f, .155f), Quaternion.identity);
        indicator.localScale = new Vector3(.024f, .024f, .016f);
    }

    private static GameObject PrepareModel(string name, Vector3 size, Vector3 center)
    {
        var folder = $"{Source}/{name}";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/Model.fbx");
        var main = MaterialAt(name, new Color(.79f, .80f, .81f), .42f);
        main.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Color.jpg"));
        main.SetTexture("_BumpMap", ImportTexture($"{folder}/Normal.jpg", true));
        main.SetTexture("_MetallicGlossMap", ImportTexture($"{folder}/Mask.png", false));
        main.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Mask.png"));
        main.EnableKeyword("_NORMALMAP");
        main.EnableKeyword("_METALLICSPECGLOSSMAP");
        main.EnableKeyword("_OCCLUSIONMAP");
        main.SetFloat("_Metallic", 1f);
        main.SetFloat("_Smoothness", .67f);
        var glass = MaterialAt($"{name} lens", new Color(.13f, .17f, .20f), .91f);
        glass.SetFloat("_Metallic", .34f);
        var model = Object.Instantiate(source);
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var holder = new GameObject(skin.name + " housing");
            holder.transform.SetParent(skin.transform, false);
            var path = $"{Output}/{name} Housing.asset";
            var mesh = new Mesh { name = name + " housing" };
            skin.BakeMesh(mesh);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved)
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
                saved = mesh;
            }
            holder.AddComponent<MeshFilter>().sharedMesh = saved;
            holder.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            skin.enabled = false;
        }

        foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
            mesh.sharedMaterials = mesh.sharedMaterials.Select(m => m.name.EndsWith("_glass", StringComparison.Ordinal) ? glass : main).ToArray();
        var root = new GameObject(name);
        V22T3Environment.Mount(model, root.transform, name + " model", center, size, Quaternion.identity);
        Object.DestroyImmediate(model);
        return StorePrefab(root, name);
    }

    private static void PrepareJammer()
    {
        var root = new GameObject("Jammer");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV19/vintage_radio_transceiver/Mesh.fbx");
        var fitted = V22T3Environment.Mount(model, root.transform, "Radio chassis",
            new Vector3(0, .004f, .025f), new Vector3(.065f, .046f, .120f), Quaternion.identity);
        foreach (var renderer in fitted.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/vintage_radio_transceiver" +
                    (m.name.Contains("accessories") ? "_accessories" : "") + ".mat")).ToArray();
        StorePrefab(root, "Jammer");
    }

    private static GameObject StorePrefab(GameObject root, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Output}/{name}.prefab");
        Object.DestroyImmediate(root);
        if (!prefab) throw new InvalidOperationException($"Failed to create prefab {name}");
        return prefab;
    }

    private static Texture2D ImportTexture(string path, bool normal)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material MaterialAt(string name, Color tint, float smoothness)
    {
        var path = $"{Output}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = tint;
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void RefineStudent(Scene scene)
    {
        foreach (var player in All<PlayerController>(scene))
        foreach (var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            bool changed = false;
            for (var index = 0; index < slots.Length; index++)
            {
                var original = slots[index];
                if (!original || !original.HasProperty("_Smoothness")) continue;
                float smoothness;
                switch (original.name)
                {
                    case "AfterHours_StudentShirt": smoothness = .20f; break;
                    case "AfterHours_Chino": smoothness = .22f; break;
                    case "AfterHours_CanvasPack": smoothness = .19f; break;
                    case "AfterHours_TrainerLeather": smoothness = .33f; break;
                    case "AfterHours_StudentHair": smoothness = .30f; break;
                    default: continue;
                }
                string path = $"{Output}/{original.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = new Material(original);
                    material.SetFloat("_Smoothness", smoothness);
                    AssetDatabase.CreateAsset(material, path);
                }
                slots[index] = material;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = slots;
        }
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
