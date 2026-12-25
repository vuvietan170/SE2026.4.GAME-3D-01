using System;
using System.Collections.Generic;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V27Presentation
{
    private const string Content = "Assets/ThirdParty/WorldV27";
    private const string SceneFolder = "Assets/_Project/Scenes";
    private const string Resources = "Assets/_Project/Resources/V27";
    private const string ArtName = "V27 • Presentation";

    public static void Author()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!AssetDatabase.IsValidFolder(Resources))
            AssetDatabase.CreateFolder("Assets/_Project/Resources", "V27");
        var can = PrepareCan();
        var barrier = Load<GameObject>($"{Content}/Barrier/Model.fbx");
        var concrete = PrepareConcrete();
        var sample = new GameObject("V27 isolated fit check");
        FitBarrier(barrier, concrete, sample.transform, Vector3.one, new Vector3(1.99f, 1.8f, .59f));
        Object.DestroyImmediate(sample);
        V22T3Environment.LoadPrefabs();

        Visit("Campus", (scene, art) =>
        {
            var cover = All<MeshRenderer>(scene).Single(item => item.name == "Gate_StealthCover");
            var bounds = cover.bounds;
            var previous = All<Transform>(scene).Single(item => item.name == "V26 • Covered masonry" &&
                Vector3.Distance(item.position, bounds.center) < .01f);
            previous.gameObject.SetActive(false);
            for (int index = 0; index < 2; index++)
            {
                var size = new Vector3(bounds.size.z * .5f - .006f, bounds.size.y, bounds.size.x - .008f);
                var center = bounds.center + Vector3.forward * (bounds.size.z * (index - .5f) / 2f);
                FitBarrier(barrier, concrete, art, center, size);
            }
            ConfigureCampusBarrierLods(scene);
        });

        Visit("TrainingOffice", (_, art) =>
        {
            var wallSide = Quaternion.Euler(0, -90, 0);
            V22T3Environment.Mount("CorkBoard", art, "Bảng lịch tiếp sinh viên",
                new Vector3(7.84f, 1.78f, 7.36f), new Vector3(1.68f, 1.08f, .07f), wallSide);
            V22T3Environment.Mount("CorkBoard", art, "Bảng lịch trực chuyên viên",
                new Vector3(7.84f, 1.78f, 16.95f), new Vector3(1.48f, .94f, .07f), wallSide);
            var archive = V22T3Environment.Mount("FilingCabinet", art, "Tủ lưu hồ sơ phía sau",
                new Vector3(-4.80f, .71f, 23.33f), new Vector3(2.32f, 1.42f, .61f), Quaternion.Euler(0, 180, 0));
            var collider = archive.AddComponent<BoxCollider>();
            collider.size = Combined(archive).size;
            collider.size = new Vector3(
                collider.size.x / Mathf.Abs(archive.transform.lossyScale.x),
                collider.size.y / Mathf.Abs(archive.transform.lossyScale.y),
                collider.size.z / Mathf.Abs(archive.transform.lossyScale.z));
            collider.center = archive.transform.InverseTransformPoint(Combined(archive).center);
            V22T3Environment.Mount("StorageTote", art, "Hồ sơ chờ phân loại",
                new Vector3(-4.19f, 1.49f, 23.28f), new Vector3(.42f, .14f, .34f), Quaternion.Euler(0, 180, 0));
            V22T3Environment.Mount("Binder", art, "Sổ lưu trữ",
                new Vector3(-5.37f, 1.447f, 23.22f), new Vector3(.27f, .054f, .32f), Quaternion.Euler(0, -13, 0));
        });

        Visit("Floor01", (scene, art) =>
        {
            var expansion = All<T3Expansion>(scene).Single();
            var drink = expansion.gadgetModels[4];
            var original = drink.GetComponentsInChildren<MeshRenderer>(true);
            var bounds = Combined(drink);
            V22T3Environment.Mount(can, drink.transform, "Lon nước ở điểm nhặt", bounds.center,
                new Vector3(.068f, .124f, .068f), Quaternion.identity);
            foreach (var renderer in original) renderer.enabled = false;

            var pedestal = All<MeshRenderer>(scene).Single(item => item.name == "Bệ laser xoay");
            var box = Load<GameObject>("Assets/ThirdParty/WorldV25/Electrical/ElectricalBox.fbx");
            var cabinet = Load<Material>("Assets/ThirdParty/WorldV25/Electrical/Cabinet.mat");
            var housing = Fit(box, cabinet, art, "Vỏ bệ laser xoay", pedestal.bounds.center, pedestal.bounds.size,
                Quaternion.identity);
            if (housing.GetComponentInChildren<Collider>()) throw new InvalidOperationException("Laser housing contains collision.");
            pedestal.enabled = false;
        });

        AssetDatabase.SaveAssets();
        Debug.Log("[V27] Saved Office, Campus and T3 presentation. No Windows build invoked.");
    }

    private static GameObject PrepareCan()
    {
        var source = Load<GameObject>($"{Content}/Can/Can.obj");
        var root = new GameObject("EnergyDrink");
        var can = V22T3Environment.Mount(source, root.transform, "Aluminium can",
            Vector3.zero, new Vector3(.065f, .122f, .065f), Quaternion.identity);
        var materials = new Dictionary<string, Material>
        {
            { "Aluminium", CanMaterial("Aluminium", .83f, .75f) },
            { "Body", CanMaterial("Body", 0, .80f) },
            { "Score", CanMaterial("Score", 0, .48f) }
        };
        foreach (var renderer in can.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(old => materials[old.name]).ToArray();
        if (can.GetComponentInChildren<Collider>() || can.GetComponentsInChildren<MeshRenderer>().Length == 0)
            throw new InvalidOperationException("Invalid energy drink visual.");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Resources}/EnergyDrink.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static Material CanMaterial(string name, float metallic, float smoothness)
    {
        var material = MaterialAt(name);
        material.SetTexture("_BaseMap", Load<Texture2D>($"{Content}/Can/{name}.png"));
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material PrepareConcrete()
    {
        var material = MaterialAt("Campus concrete");
        material.SetTexture("_BaseMap", Load<Texture2D>($"{Content}/Barrier/Color.jpg"));
        material.SetTexture("_BumpMap", ImportMap("Normal.jpg", TextureImporterType.NormalMap));
        var mask = ImportMap("Mask.png", TextureImporterType.Default);
        material.SetTexture("_MetallicGlossMap", mask);
        material.SetTexture("_OcclusionMap", mask);
        material.SetFloat("_Smoothness", .85f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D ImportMap(string filename, TextureImporterType type)
    {
        var path = $"{Content}/Barrier/{filename}";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.sRGBTexture = false;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
        return Load<Texture2D>(path);
    }

    private static Material MaterialAt(string name)
    {
        var path = $"{Resources}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void FitBarrier(GameObject model, Material material, Transform root, Vector3 point, Vector3 size)
    {
        var visual = Fit(model, material, root, "Rào bê tông đúc sẵn", point, size, Quaternion.Euler(0, 90, 0));
        var expected = new Vector3(size.z, size.y, size.x);
        if (Vector3.Distance(Combined(visual).size, expected) > .01f)
            throw new InvalidOperationException("Barrier axis or bounds mismatch.");
    }

    internal static void ConfigureCampusBarrierLods(Scene scene)
    {
        var art = scene.GetRootGameObjects().Single(root => root.name == ArtName);
        foreach (Transform barrier in art.transform)
        {
            var levels = new[] { .26f, .13f, .065f, .032f, .001f };
            var renderers = barrier.GetComponentsInChildren<MeshRenderer>();
            var lod = new LOD[levels.Length];
            for (int index = 0; index < levels.Length; index++)
            {
                var renderer = renderers.Single(part => part.name.EndsWith($"_LOD{index}", StringComparison.Ordinal));
                lod[index] = new LOD(levels[index], new Renderer[] { renderer });
            }
            var group = barrier.GetComponent<LODGroup>();
            if (!group) group = barrier.gameObject.AddComponent<LODGroup>();
            group.SetLODs(lod);
            group.RecalculateBounds();
        }
    }

    private static GameObject Fit(GameObject source, Material material, Transform root, string name,
        Vector3 center, Vector3 size, Quaternion rotation)
    {
        var visual = V22T3Environment.Mount(source, root, name, center, size, rotation);
        foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
        return visual;
    }

    private static Bounds Combined(GameObject instance)
    {
        var shapes = instance.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
        var bounds = shapes.First().bounds;
        foreach (var shape in shapes.Skip(1)) bounds.Encapsulate(shape.bounds);
        return bounds;
    }

    private static void Visit(string area, Action<Scene, Transform> author)
    {
        var scene = EditorSceneManager.OpenScene($"{SceneFolder}/{area}_Prototype.unity");
        if (scene.GetRootGameObjects().Any(root => root.name == ArtName)) return;
        author(scene, new GameObject(ArtName).transform);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException($"Could not save {scene.path}.");
    }

    private static T Load<T>(string path) where T : Object
    {
        var value = AssetDatabase.LoadAssetAtPath<T>(path);
        return value ? value : throw new InvalidOperationException($"Missing asset at {path}");
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
