
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string V40Art = "Assets/ThirdParty/WorldV40";
    private const string V40Architecture = "V40 architecture and fit-out";

    public static void Author40()
    {
        V22T3Environment.LoadPrefabs();
        var edited = new List<string>();
        foreach (var area in Areas)
        {
            var scene = Open(area);
            if (scene.GetRootGameObjects().Any(item => item.name == V40Architecture))
                throw new InvalidDataException("V40 already authored: " + area);
            var before = Snapshot(scene);
            var root = new GameObject(V40Architecture).transform;
            if (area == "Floor01") Fit40T3(scene, root);
            else if (area == "Campus") Fit40Campus(scene, root);
            else Fit40Office(scene, root);
            Check38_1(scene, before);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            edited.Add($"{area}: {root.GetComponentsInChildren<MeshRenderer>().Length} visual meshes");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[V40 author] " + string.Join(", ", edited));
    }


    public static void Polish40()
    {
        var scene = Open("Campus");
        string[] before = Snapshot(scene);
        var root = scene.GetRootGameObjects().Single(item => item.name == V40Architecture).transform;
        var kiosk = root.Find("Quầy căn tin sinh viên");
        if (!kiosk) throw new InvalidDataException("The canteen assembly is missing.");
        var overlappingCover = kiosk.Cast<Transform>().Where(part =>
            part.name == "Biển căn tin" || part.name == "Ô văng che quầy" || part.name == "Trụ khung mái căn tin").ToArray();
        foreach (var part in overlappingCover) part.gameObject.SetActive(false);
        var realSign = All<TextMesh>(scene).Single(sign => sign.text == "QUẦY GIẢI KHÁT");
        realSign.text = "CĂN TIN";
        Check38_1(scene, before);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        Debug.Log("[V40 author] Consolidated canteen with existing roof and sign.");
    }

    public static void Finish40()
    {
        var scene = Open("Campus");
        string[] before = Snapshot(scene);
        var root = scene.GetRootGameObjects().Single(objectInScene => objectInScene.name == V40Architecture).transform;
        var parking = root.Find("Campus parking and services");
        var old = All<Transform>(scene).SingleOrDefault(t => t.name == "Xe máy 3");
        if (!old || !parking) throw new InvalidDataException("Scooter slot is unavailable.");
        var surfaces = old.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
        if (surfaces.Length == 0) throw new InvalidDataException("Scooter reference has no visible mesh.");
        var b = surfaces[0].bounds;
        foreach (var r in surfaces.Skip(1)) b.Encapsulate(r.bounds);

        const string dir = V40Art + "/Scooter/";
        string normalPath = dir + "Normal.jpg";
        if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer &&
            importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture>(dir + "BaseColor.jpg");
        var normalMap = AssetDatabase.LoadAssetAtPath<Texture>(normalPath);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "ModernCommuterScooter.fbx");
        if (!baseMap || !normalMap || !model) throw new InvalidDataException("Scooter source maps not imported.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(dir + "ScooterURP.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", baseMap);
            material.SetTexture("_BumpMap", normalMap);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", .21f);
            material.SetFloat("_Smoothness", .44f);
            AssetDatabase.CreateAsset(material, dir + "ScooterURP.mat");
        }
        var fitted = V22T3Environment.Mount(model, parking, "Xe tay ga sinh viên", b.center, b.size, old.rotation);
        foreach (var surface in fitted.GetComponentsInChildren<MeshRenderer>())
            surface.sharedMaterials = surface.sharedMaterials.Select(m => material).ToArray();
        FinishVisual(fitted);
        foreach (var surface in surfaces) surface.enabled = false;
        Check38_1(scene, before);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
        Debug.Log("[V40 author] Scooter fitted to existing parking footprint.");
    }


    private static void Fit40T3(Scene scene, Transform root)
    {
        // Fit a room portal to the existing lintel and put architectural relief on the wall plane.
        var labLintel = All<MeshRenderer>(scene).FirstOrDefault(r => r.name == "LAB_Lintel" && r.gameObject.activeInHierarchy);
        if (!labLintel) throw new InvalidDataException("Missing LAB lintel.");
        var lab = labLintel.bounds;
        var finishes = Group(root, "T3 door and ceiling modules");
        float x = lab.min.x - .065f;
        foreach (float z in new[] { lab.min.z - .12f, lab.max.z + .12f })
            Mount("Pilaster", finishes, "LAB service jamb", new Vector3(x, 2.27f, z),
                new Vector3(.24f, 4.54f, .21f), Quaternion.Euler(0,90,0));

        var ceiling = All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy &&
            r.name == "Corridor_Ceiling" && r.bounds.size.z > 6f && r.bounds.size.x > 4f)
            .OrderBy(r => r.bounds.min.y).ThenBy(r => r.bounds.center.z).ToArray();
        if (ceiling.Length == 0) Debug.LogWarning("[V40] Named corridor ceiling unavailable.");
        foreach (var surface in ceiling.Take(9))
        {
            Bounds b = surface.bounds;
            if (b.min.y - b.center.y < -.60f || b.size.x > 18f) continue;
            int count = Mathf.Clamp(Mathf.FloorToInt(b.size.z / 8f), 1, 4);
            for (int i = 0; i < count; i++)
            {
                float z = Mathf.Lerp(b.min.z + 1.8f, b.max.z - 1.8f, (i + .5f) / count);
                Mount("WallHalfPanel", finishes, "Plastered ceiling crossbeam",
                    new Vector3(b.center.x, b.min.y - .105f, z),
                    new Vector3(b.size.x - .10f, .22f, .28f), Quaternion.identity);
            }
        }

        var teaching = Group(root, "Instruction and circuit identification");
        foreach (var rack in All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy &&
            r.name.Contains("Server", StringComparison.OrdinalIgnoreCase) &&
            r.bounds.size.y > 1.45f && r.bounds.size.y < 3f && r.bounds.size.x is > .4f and < 1.5f)
            .OrderBy(r => r.bounds.center.x).ThenBy(r => r.bounds.center.z).Take(8).ToArray())
        {
            Bounds b = rack.bounds;
            Mount("WallHalfPanel", teaching, "Rack cable route enclosure",
                new Vector3(b.center.x, b.max.y + .18f, b.center.z),
                new Vector3(b.size.x * .83f, .35f, b.size.z * .78f), Quaternion.identity);
        }
    }

    private static void Fit40Campus(Scene scene, Transform root)
    {
        var parking = Group(root, "Campus parking and services");
        var old = All<Transform>(scene).FirstOrDefault(t => t.name == "Xe máy 3");
        if (old)
        {
            var wheelCover = old.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (wheelCover.Length > 0)
            {
                var b = wheelCover[0].bounds;
                foreach (var r in wheelCover.Skip(1)) b.Encapsulate(r.bounds);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(V40Art + "/Scooter/ModernCommuterScooter.fbx");
                if (model && AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model)).OfType<Texture>().Any())
                {
                    var scooter = V22T3Environment.Mount(model, parking, "Xe tay ga sinh viên", b.center, b.size, old.rotation);
                    FinishVisual(scooter);
                    foreach (var r in wheelCover) r.enabled = false;
                }
                else Debug.LogWarning("[V40] Scooter has no embedded textures; preserved the existing vehicle.");
            }
        }

        // Rest-area fixture from V33 sets the usable footprint. Keep the existing solid counter.
        var desk = All<Transform>(scene).FirstOrDefault(t => t.name == "Bàn khu nghỉ");
        if (!desk) throw new InvalidDataException("Missing student rest area.");
        var bDesk = desk.GetComponentsInChildren<Renderer>().First().bounds;
        var kiosk = Group(root, "Quầy căn tin sinh viên");
        var tableCenter = new Vector3(17.85f, .43f, 35.90f);
        Kitchen40(kiosk, "Prep_WorkTable1200_clean", "Quầy inox phục vụ", tableCenter, new Vector3(1.5f, .86f, .59f));
        foreach (var r in desk.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        Kitchen40(kiosk, "Cookware_GN11Pan65_clean", "Khay phục vụ", new Vector3(17.38f, .895f, 35.87f), new Vector3(.35f,.07f,.26f));
        Kitchen40(kiosk, "Cookware_Saucepan24_clean", "Nồi chế biến", new Vector3(18.22f,.96f,35.78f), new Vector3(.31f,.21f,.23f));
        Kitchen40(kiosk, "Tableware_DinnerPlate_clean", "Đĩa sứ", new Vector3(17.88f,.882f,35.99f), new Vector3(.26f,.044f,.26f));
        Kitchen40(kiosk, "Tableware_Mug_dirty", "Ly sứ", new Vector3(18.39f,.912f,36.08f), new Vector3(.12f,.104f,.105f));
        Kitchen40(kiosk, "Produce_BreadLoaf_clean", "Bánh mì ở quầy", new Vector3(17.84f,.941f,35.99f), new Vector3(.22f,.083f,.115f));

        foreach (float side in new[] { -1f, 1f })
            Mount("Pilaster", kiosk, "Trụ khung mái căn tin",
                new Vector3(17.85f + side * .80f, 1.27f, 35.67f),
                new Vector3(.12f, 2.54f, .14f), Quaternion.identity);
        Mount("WallHalfPanel", kiosk, "Ô văng che quầy", new Vector3(17.85f, 2.57f, 35.92f),
            new Vector3(1.83f, .13f, .93f), Quaternion.identity);
        var typeface = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
        if (typeface)
        {
            var sign = new GameObject("Biển căn tin", typeof(TextMesh)).GetComponent<TextMesh>();
            sign.transform.SetParent(kiosk);
            sign.transform.position = new Vector3(17.85f, 2.49f, 36.40f);
            sign.transform.rotation = Quaternion.Euler(0, 180, 0);
            sign.font = typeface;
            sign.GetComponent<MeshRenderer>().sharedMaterial = typeface.material;
            sign.text = "CĂN TIN";
            sign.anchor = TextAnchor.MiddleCenter;
            sign.fontSize = 62;
            sign.characterSize = .045f;
            sign.color = new Color(.91f,.86f,.70f);
        }
        var light = new GameObject("Đèn hắt tại quầy").AddComponent<Light>();
        light.transform.SetParent(kiosk);
        light.transform.position = new Vector3(17.85f, 2.44f, 36f);
        light.transform.rotation = Quaternion.Euler(83, 0, 0);
        light.type = LightType.Spot;
        light.spotAngle = 100;
        light.range = 3.4f;
        light.intensity = 2.2f;
        light.color = new Color(.98f, .86f, .65f);
        light.shadows = LightShadows.None;
    }

    private static void Fit40Office(Scene scene, Transform root)
    {
        var counter = All<MeshRenderer>(scene).Single(r => r.name == "Reception_Counter");
        Bounds b = counter.bounds;
        var fitout = Group(root, "Quầy hồ sơ và tiếp nhận");
        var printer = AssetDatabase.LoadAssetAtPath<GameObject>(V40Art + "/Office/DeskPrinter.fbx");
        if (printer)
        {
            var prop = V22T3Environment.Mount(printer, fitout, "Máy in để bàn",
                new Vector3(b.max.x - .35f, b.max.y + .113f, b.center.z),
                new Vector3(.41f, .225f, .38f), Quaternion.Euler(0,180,0));
            var finish = AssetDatabase.LoadAssetAtPath<Material>(V40Art + "/Office/PrinterURP.mat");
            if (!finish)
            {
                finish = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.44f,.45f,.44f) };
                finish.SetFloat("_Smoothness", .28f);
                AssetDatabase.CreateAsset(finish, V40Art + "/Office/PrinterURP.mat");
            }
            foreach (var surface in prop.GetComponentsInChildren<MeshRenderer>())
                surface.sharedMaterials = surface.sharedMaterials.Select(m => finish).ToArray();
            FinishVisual(prop);
        }
        foreach (float pos in new[] { b.min.x + .68f, b.min.x + 1.04f })
            Mount("Binder", fitout, "Hồ sơ tiếp nhận", new Vector3(pos, b.max.y + .025f, b.center.z),
                new Vector3(.25f, .05f, .31f), Quaternion.Euler(0,11,0));
    }

    private static void Kitchen40(Transform parent, string id, string label, Vector3 center, Vector3 size)
    {
        string modelName = "SM_RK_" + id;
        string dir = V40Art + "/Kitchen/";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + modelName + ".fbx");
        if (!model) throw new InvalidDataException("Missing " + modelName);
        var placed = V22T3Environment.Mount(model, parent, label, center, size, Quaternion.identity);
        string output = dir + modelName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(output);
        if (!material)
        {
            var normalPath = dir + "T_" + modelName + "_Normal.png";
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer &&
                importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture>(dir + "T_" + modelName + "_BaseColor.jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture>(normalPath));
            material.EnableKeyword("_NORMALMAP");
            bool metal = id.StartsWith("Cookware", StringComparison.Ordinal) || id.StartsWith("Prep", StringComparison.Ordinal);
            material.SetFloat("_Metallic", metal ? .67f : .04f);
            material.SetFloat("_Smoothness", metal ? .42f : .27f);
            AssetDatabase.CreateAsset(material, output);
        }
        foreach (var renderer in placed.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => material).ToArray();
        FinishVisual(placed);
    }
}
