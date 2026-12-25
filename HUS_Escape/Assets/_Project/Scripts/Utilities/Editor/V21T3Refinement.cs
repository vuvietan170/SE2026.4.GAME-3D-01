using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class V21T3Refinement
{
    private const string ScenePath = "Assets/_Project/Scenes/Floor01_Prototype.unity";
    private const string Target = "V21 T3 Classroom and Corridor";

    public static void Audit()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true));
        foreach (var t in objects)
        {
            var p = t.position;
            bool room = p.x > 7 && p.x < 24 && p.z > 9.8f && p.z < 24.2f;
            bool hall = p.x >= -7.1f && p.x <= 7 && p.z > 0 && p.z < 61;
            if (p.y < -.2f || p.y > 5.6f || (!room && !hall)) continue;
            var name = t.name.ToLowerInvariant();
            if (!new[] { "desk", "chair", "bench", "notebook", "binder", "caged", "diffuser", "plant_", "waste_bin", "notice_board" }.Any(name.Contains)) continue;
            if (!TryBounds(t.gameObject, out var bounds, false)) continue;
            var mesh = t.GetComponent<MeshFilter>();
            Debug.Log(FormattableString.Invariant($"[V21 audit] {t.parent?.name}/{t.name} renderer={(t.gameObject.activeInHierarchy && TryBounds(t.gameObject, out _, true))} mesh={(mesh ? mesh.sharedMesh.name : "-")} low={F(bounds.min)} high={F(bounds.max)} scale={F(t.lossyScale)} euler={F(t.eulerAngles)}"));
        }
    }

    private static string F(Vector3 v) => FormattableString.Invariant($"({v.x:F3},{v.y:F3},{v.z:F3})");

    private static bool TryBounds(GameObject obj, out Bounds bounds, bool visible)
    {
        var renderers = obj.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => !visible || r.enabled && r.gameObject.activeInHierarchy).ToArray();
        bounds = default;
        if (renderers.Length == 0) return false;
        bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return true;
    }
    private const string Assets = "Assets/ThirdParty/WorldV21";
    private const string Materials = "Assets/_Project/Materials/V21";
    private static Mesh trimMesh;
    private static Material black, warmTube, cork, brass;
    private static Transform dressing;
    private static readonly List<MeshRenderer> lightmapped = new();
    private static readonly List<Light> fixtures = new();
    private static bool pruneStaticLightmapVariants;

    public static void AuthorAndBuild()
    {
        var arguments = Environment.GetCommandLineArgs();
        if (!arguments.Contains("-hus-v19-build-only"))
            throw new ArgumentException("Use the existing build pipeline in build-only mode.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (scene.GetRootGameObjects().Any(root => root.name == Target))
            throw new InvalidOperationException("The V21 art pass is already in the scene.");
        var originalColliders = ColliderSignatures();
        if (!AssetDatabase.IsValidFolder(Materials))
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "V21");
        trimMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Materials/V20/Chamfered profile.asset");
        if (!trimMesh) throw new InvalidOperationException("Missing architectural profile mesh.");
        black = Material("Ceiling mount", new Color(.16f,.17f,.15f), .35f, .44f);
        warmTube = Material("Warm neutral fluorescent", new Color(.82f,.86f,.76f), .3f);
        warmTube.SetColor("_EmissionColor", new Color(1.8f,1.75f,1.51f));
        warmTube.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(warmTube);
        cork = Material("Noticeboard backing", new Color(.34f,.24f,.15f), .07f);
        brass = Material("Classroom brass", new Color(.46f,.40f,.29f), .49f, .65f);

        var stage = new GameObject(Target);
        dressing = stage.transform;
        var room = Find(scene, "A101_Classroom");
        var architecture = Find(scene, "Room_A101");
        var corridor = Find(scene, "Main_Corridor_14m_Wide");
        var furnishings = Find(scene, "Corridor_Furnishings");
        var v20 = Find(scene, "V20 • T3 Ground Floor");
        var originalArt = Find(scene, "Campus collection - archival furniture");
        foreach (var group in new[] { architecture, corridor })
            lightmapped.AddRange(group.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.enabled));

        Classroom(architecture, room, v20, originalArt);
        Hall(furnishings, v20, scene);
        PracticalLighting(room, furnishings, v20, scene);
        var reflection = v20.GetComponentsInChildren<ReflectionProbe>().Single();
        reflection.intensity = .20f;
        reflection.boxProjection = true;

        if (!originalColliders.SequenceEqual(ColliderSignatures()))
            throw new InvalidOperationException("The visual pass changed existing colliders.");
        if (stage.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("Visual dressing must not introduce a collider.");
        Save(scene);

        if (arguments.Contains("-hus-v21-skip-bake"))
            UseRealtimeFixtures(scene);
        else
            Bake(scene, reflection);
        BuildVerifiedProbePlayer();
    }

    public static void RebakeProbeLightingAndBuild()
    {
        var arguments = Environment.GetCommandLineArgs();
        if (!arguments.Contains("-hus-v19-build-only")) throw new ArgumentException("Missing build-only flag.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        dressing = Find(scene, Target);
        trimMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Materials/V20/Chamfered profile.asset");
        brass = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Classroom brass.mat");
        RetireLegacyHallDetails(scene);
        FitRoomPlaques(scene, Find(scene,"T3 / corridor fixtures and furnishings"));
        foreach (var tube in dressing.GetComponentsInChildren<Transform>().Where(t => t.name is
                     "Recessed tube below the cage" or "Recessed infill tube"))
        {
            tube.position = new Vector3(tube.position.x,5.075f,tube.position.z);
            var modelScale = tube.localScale;
            modelScale.z = .124f;
            tube.localScale = modelScale;
        }
        foreach (var group in new[] { Find(scene,"Room_A101"), Find(scene,"Main_Corridor_14m_Wide"), dressing })
            lightmapped.AddRange(group.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.enabled));
        foreach (var light in dressing.GetComponentsInChildren<Light>()) fixtures.Add(light);
        Bake(scene,Find(scene,"A101 interior reflection").GetComponent<ReflectionProbe>());
        BuildVerifiedProbePlayer();
    }

    public static void BuildExistingScene()
    {
        var arguments = Environment.GetCommandLineArgs();
        if (!arguments.Contains("-hus-v19-build-only")) throw new ArgumentException("Missing build-only flag.");
        if (arguments.Contains("-hus-v21-skip-bake"))
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            fixtures.AddRange(Find(scene, Target).GetComponentsInChildren<Light>());
            UseRealtimeFixtures(scene);
        }
        BuildVerifiedProbePlayer();
    }

    private static void BuildVerifiedProbePlayer()
    {
        // The Unity build includes lightmap variants when a scene contains baked
        // probes. Verify every enabled scene before pruning atlas-only URP variants.
        foreach (var playerScene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
        {
            EditorSceneManager.OpenScene(playerScene.path, OpenSceneMode.Single);
            if (LightmapSettings.lightmaps.Length != 0)
            {
                V19WorldArt.Run();
                return;
            }
        }
        pruneStaticLightmapVariants = true;
        try { V19WorldArt.Run(); }
        finally { pruneStaticLightmapVariants = false; }
    }

    public sealed class ProbeOnlyBuildVariants : IPreprocessShaders
    {
        public int callbackOrder => int.MaxValue;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            if (!pruneStaticLightmapVariants || shader.name != "Universal Render Pipeline/Lit") return;
            int before = variants.Count;
            for (int i = variants.Count-1; i >= 0; i--)
            {
                if (variants[i].shaderKeywordSet.GetShaderKeywords()
                    .Any(keyword => keyword.name is "LIGHTMAP_ON" or "DYNAMICLIGHTMAP_ON"))
                    variants.RemoveAt(i);
            }
            if (before != variants.Count)
                Debug.Log($"[V21 shaders] {snippet.passName} {snippet.shaderType}: stripped {before-variants.Count} atlas-only variants; retained {variants.Count}.");
        }
    }

    private static void Classroom(Transform architecture, Transform room, Transform v20, Transform originals)
    {
        foreach (Transform part in room)
            if (part.name is "Student_Desk" or "Chair" or "Notebook" or "Teacher_Books")
                DisableVisual(part);
        foreach (Transform part in architecture)
            if (part.name == "A101_Desk") DisableVisual(part);
        foreach (Transform part in originals)
            if (part.position.x > 7f && part.position.x < 23.2f && part.position.z > 9.8f && part.position.z < 24.2f &&
                part.name is "SchoolDesk_01" or "SchoolChair_01")
                DisableVisual(part);
        foreach (Transform part in v20)
            if (part.name == "binder_notebook") DisableVisual(part);

        var desk = ReadModel("Assets/ThirdParty/NightCampus/SchoolDesk_01/Mesh.fbx");
        var chair = ReadModel("Assets/ThirdParty/NightCampus/SchoolChair_01/Mesh.fbx");
        var deskMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/AfterHours_SchoolDesk_01.mat");
        var chairMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/AfterHours_SchoolChair_01.mat");
        var notebooks = ReadModel("Assets/ThirdParty/WorldV20/binder_notebook/Mesh.fbx");
        var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V20/binder_notebook.mat");
        var roomRoot = Group("A101 / three rows and center aisle");

        foreach (float row in new[] { 13f,17f,21f })
        foreach (float x in new[] { 14.48f,15.52f,18.48f,19.52f })
        {
            var top = Mount(desk, roomRoot, "Student desk", new Vector3(x,0,row), new Vector3(.94f,.75f,.61f),
                Quaternion.identity, _ => deskMaterial);
            if (Mathf.Abs(top.max.y - .75f) > .004f)
                throw new InvalidOperationException("A101 desk top is outside its fitted height.");
            var seat = Mount(chair, roomRoot, "Student chair", new Vector3(x,0,row + 1.16f), new Vector3(.46f,.90f,.46f),
                Quaternion.Euler(0,180,0), _ => chairMaterial, .445f);
            Debug.Log(FormattableString.Invariant($"[V21 fit] desk={F(top.min)}..{F(top.max)} chair={F(seat.min)}..{F(seat.max)}"));
            if (x < 15f || x > 19f)
                Mount(notebooks,roomRoot,"Notebook on desk", new Vector3(x-.10f,top.max.y+.001f,row+.02f),
                    new Vector3(.25f,.021f,.27f), Quaternion.Euler(0,row-16,0), _ => paper);
        }
        var teacherTop = Mount(desk,roomRoot,"Teacher workstation",new Vector3(17,0,11.25f),
            new Vector3(2.04f,.818f,.97f), Quaternion.Euler(0,180,0), _ => deskMaterial);
        Mount(chair,roomRoot,"Teacher chair",new Vector3(17,0,10.23f),
            new Vector3(.46f,.90f,.46f),Quaternion.identity,_ => chairMaterial,.445f);
        Mount(notebooks,roomRoot,"Teacher forms",new Vector3(16.30f,teacherTop.max.y+.001f,11.3f),
            new Vector3(.31f,.026f,.34f),Quaternion.Euler(0,-8,0),_ => paper);

        var lectern = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V20/Stone skirting.mat");
        Trim(roomRoot,"Teaching area threshold mark",new Vector3(16.9f,.008f,12.18f),new Vector3(6.2f,.008f,.045f),lectern);
        var fabric = Material("Pleated linen",
            new Color(.66f,.72f,.61f),.22f,0, $"{Assets}/InnersceneCurtain/Fabric.png", $"{Assets}/InnersceneCurtain/FabricNormal.png");
        fabric.SetFloat("_Cull",0f);
        EditorUtility.SetDirty(fabric);
        var rail = Material("Curtain pole and rings",new Color(.69f,.64f,.47f),.43f,.62f,
            $"{Assets}/InnersceneCurtain/Rail.png");
        var curtain = ReadModel($"{Assets}/InnersceneCurtain/Curtain.obj");
        foreach (float z in new[] {14f,20f})
        {
            Mount(curtain,roomRoot,"Open curtains on existing window",new Vector3(22.67f,1.84f,z),
                new Vector3(3.49f,2.20f,.122f),Quaternion.Euler(0,-90,0),
                part => part.Contains("Cloth",StringComparison.OrdinalIgnoreCase) ? fabric : rail);
        }
        // Keep the hinge, handle, sign text and every associated interaction component.
        foreach (Transform part in architecture)
        {
            if (part.name != "A101_Frame_Jamb") continue;
            Trim(roomRoot,"Folded door seal",part.position + new Vector3(-.13f,0,0),
                new Vector3(.027f,2.96f,.053f),black);
        }
    }

    private static void Hall(Transform furnishings, Transform v20, Scene scene)
    {
        var hallRoot = Group("T3 / corridor fixtures and furnishings");
        RetireLegacyHallDetails(scene);

        var bench = ReadModel("Assets/ThirdParty/WorldV19/painted_wooden_sofa/Mesh.fbx");
        var benchMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/painted_wooden_sofa.mat");
        foreach (Transform part in v20)
            if (part.name == "Slatted hallway bench" || part.name.StartsWith("Frame ",StringComparison.Ordinal) && part.position.x < -6.5f)
                DisableVisual(part);

        var pot = ReadModel($"{Assets}/potted_plant_01/Mesh.fbx");
        Material foliage = PolyMaterial("potted_plant_01", "potted_plant_01_leaves", 0f, true);
        Material ceramic = PolyMaterial("potted_plant_01", "potted_plant_01_pot", 0f);
        var trash = ReadModel($"{Assets}/metal_trash_can/Mesh.fbx");
        Material galvanized = PolyMaterial("metal_trash_can", "metal_trash_can", .43f);
        Material rust = PolyMaterial("metal_trash_can", "metal_trash_can_rust", .12f);
        var picture = ReadModel($"{Assets}/hanging_picture_frame_02/Mesh.fbx");
        Material noticeFrame = PolyMaterial("hanging_picture_frame_02", "hanging_picture_frame_02", .20f);
        foreach (Transform marker in furnishings)
        {
            var p = marker.position;
            switch (marker.name)
            {
                case "Bench_Seat":
                    var box = Mount(bench,hallRoot,"Wooden bench",new Vector3(-5.89f,0,p.z),
                        new Vector3(2.92f,.90f,.71f),Quaternion.Euler(0,90,0),_ => benchMaterial);
                    Debug.Log($"[V21 fit] Bench ground={F(box.min)} overall={F(box.size)}");
                    DisableVisual(marker);
                    break;
                case "Bench_Base":
                case "Bench_Back":
                case "Plant_Crown":
                    DisableVisual(marker);
                    break;
                case "Plant_Pot":
                    Mount(pot,hallRoot,"Terracotta and broad waxy leaves",new Vector3(p.x,0,p.z),
                        new Vector3(.75f,1.46f,.75f),Quaternion.Euler(0,p.z * 4,0),
                        part => part.Contains("leav",StringComparison.OrdinalIgnoreCase) ? foliage : ceramic);
                    DisableVisual(marker);
                    break;
                case "Waste_Bin":
                    Mount(trash,hallRoot,"Galvanized waste bin",new Vector3(p.x,0,p.z),
                        new Vector3(.40f,.61f,.40f),Quaternion.Euler(0,p.z * 11,0),
                        part => part.Contains("rust",StringComparison.OrdinalIgnoreCase) ? rust : galvanized);
                    DisableVisual(marker);
                    break;
                case "Notice_Board":
                    Mount(picture,hallRoot,"Milled wooden notice frame",new Vector3(-6.905f,p.y-.80f,p.z),
                        new Vector3(3.20f,1.60f,.112f),Quaternion.Euler(0,90,0),
                        part => part.Contains("artwork",StringComparison.OrdinalIgnoreCase) || part.Contains("glass",StringComparison.OrdinalIgnoreCase)
                            ? cork : noticeFrame);
                    Trim(hallRoot,"Inset notice board",new Vector3(-6.856f,p.y,p.z),
                        new Vector3(.028f,1.408f,2.99f),cork);
                    DisableVisual(marker);
                    break;
            }
        }
        FitRoomPlaques(scene,hallRoot);
    }

    private static void RetireLegacyHallDetails(Scene scene)
    {
        var previous = Find(scene,"Floor01_VisualPolish");
        foreach (Transform detail in previous)
            if (detail.name is "Plant_Details" or "Bin_Details" or "Bench_Details" or "Bench_Back_Slats")
                DisableVisual(detail);
    }

    private static void FitRoomPlaques(Scene scene, Transform parent)
    {
        if (parent.Find("A101_Name • metal edge")) return;
        foreach (var plaque in SceneObjects(scene).OfType<RectTransform>()
                     .Where(t => t.name is "A101_Name" or "A102_Name" or "LAB_Name"))
        {
            var backing = plaque.GetComponentsInChildren<UnityEngine.UI.Image>().FirstOrDefault(x => x.name == "Backing");
            if (backing == null) continue;
            var rect = backing.rectTransform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float width = Vector3.Distance(corners[1],corners[2]);
            float height = Vector3.Distance(corners[0],corners[1]);
            if (width < .15f || height < .11f) continue;
            Vector3 center = (corners[0] + corners[2]) * .5f;
            var edge = Trim(parent,plaque.name+" • metal edge",center+rect.forward*.029f,
                new Vector3(width+.06f,height+.06f,.038f),brass);
            edge.transform.rotation = rect.rotation;
            backing.color = new Color(.11f,.18f,.19f,1f);
        }
    }

    private static void PracticalLighting(Transform room, Transform furnishings, Transform v20, Scene scene)
    {
        foreach (Transform part in v20)
        {
            if (part.name is "Fluorescent diffuser" or "caged_hanging_light") DisableVisual(part);
            if (part.name == "Indirect light approximation" && part.TryGetComponent<Light>(out var old)) old.enabled = false;
        }

        var lamp = ReadModel("Assets/ThirdParty/WorldV20/caged_hanging_light/Mesh.fbx");
        var housing = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V20/caged_hanging_light.mat");
        var parent = Group("Ceiling luminaires");
        var oldLights = Find(scene,"Floor01_Lighting").GetComponentsInChildren<Light>();
        foreach (var light in oldLights)
        {
            var p = light.transform.position;
            if (light.name == "Ceiling_Light" && p.y > 4.3f && (p.x == 0f || p.x > 7f && p.x < 23f && p.z < 24f))
                light.enabled = false;
        }

        foreach (Transform marker in room.Cast<Transform>().Concat(furnishings.Cast<Transform>()))
        {
            if (marker.name is not ("Hall_Light" or "Ceiling_Fixture")) continue;
            var p = marker.position;
            float size = marker.name == "Hall_Light" ? 1.84f : 1.64f;
            var box = Mount(lamp,parent,"Caged fluorescent luminaire",new Vector3(p.x,5.08f,p.z),
                new Vector3(size,.302f,.30f),Quaternion.identity,_ => housing);
            if (Mathf.Abs(box.max.y - 5.382f) > .006f) throw new InvalidOperationException("Luminaire mounting gap.");
            Trim(parent,"Steel mounting rail",new Vector3(p.x,5.389f,p.z),new Vector3(.68f,.036f,.138f),black);
            var strip = Trim(parent,"Recessed tube below the cage",new Vector3(p.x,box.min.y-.005f,p.z),
                new Vector3(size*.78f,.024f,.124f),warmTube);
            strip.shadowCastingMode = ShadowCastingMode.Off;
            CreateLamp(parent,new Vector3(p.x,5.034f,p.z),new Color(1f,.94f,.82f),p.x == 0f ? 16f : 9.8f);
            Debug.Log($"[V21 fit] Luminaire {F(box.center)} housing tops out at {box.max.y:F3}m.");
        }
        foreach (float z in new[] {8f,28f,46f,60f})
        {
            var box = Mount(lamp,parent,"Corridor infill luminaire",new Vector3(0,5.08f,z),
                new Vector3(1.55f,.302f,.30f),Quaternion.identity,_ => housing);
            var tube = Trim(parent,"Recessed infill tube",new Vector3(0,box.min.y-.005f,z),
                new Vector3(1.25f,.024f,.124f),warmTube);
            tube.shadowCastingMode = ShadowCastingMode.Off;
            Trim(parent,"Steel mounting rail",new Vector3(0,5.389f,z),new Vector3(.62f,.036f,.138f),black);
            CreateLamp(parent,new Vector3(0,5.034f,z),new Color(.91f,.94f,.84f),13f);
        }
    }

    private static void CreateLamp(Transform parent, Vector3 position, Color color, float range)
    {
        var light = new GameObject("Tube at fixture source").AddComponent<Light>();
        light.transform.SetParent(parent,false);
        light.transform.position = position;
        light.transform.rotation = Quaternion.Euler(90,0,0);
        light.type = LightType.Spot;
        light.spotAngle = 144;
        light.innerSpotAngle = 104;
        light.intensity = 12f;
        light.range = range;
        light.color = color;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .76f;
        light.lightmapBakeType = LightmapBakeType.Mixed;
        fixtures.Add(light);
    }

    private static void Bake(Scene scene, ReflectionProbe reflection)
    {
        var settings = new LightingSettings
        {
            bakedGI = true,
            realtimeGI = false,
            lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            mixedBakeMode = MixedLightingMode.IndirectOnly,
            lightmapResolution = 7f,
            lightmapMaxSize = 1024,
            maxBounces = 2
        };
        string settingsPath = $"{Materials}/T3 Sample Lighting.lighting";
        var existingSettings = AssetDatabase.LoadAssetAtPath<LightingSettings>(settingsPath);
        if (existingSettings)
        {
            EditorUtility.CopySerialized(settings,existingSettings);
            UnityEngine.Object.DestroyImmediate(settings);
            settings = existingSettings;
        }
        else AssetDatabase.CreateAsset(settings,settingsPath);
        Lightmapping.lightingSettings = settings;

        lightmapped.AddRange(dressing.GetComponentsInChildren<MeshRenderer>());
        foreach (var renderer in lightmapped)
        {
            if (!renderer.enabled || !renderer.GetComponent<MeshFilter>()) continue;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) | StaticEditorFlags.ContributeGI);
            // Bake diffuse bounce into probes while the renderer keeps its authored
            // PBR material and samples the same lighting as the moving character.
            renderer.receiveGI = ReceiveGI.LightProbes;
            renderer.scaleInLightmap = 0f;
        }
        var probes = dressing.GetComponentInChildren<LightProbeGroup>();
        if (!probes)
        {
            probes = new GameObject("V21 A101 and corridor light probes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(dressing,false);
        }
        var positions = new List<Vector3>();
        foreach (float y in new[] {.55f,1.7f,3.3f})
        {
            foreach (float x in new[] {-4.6f,0f,4.6f})
            for (int z=4;z<61;z+=7) positions.Add(new Vector3(x,y,z));
            foreach(float x in new[] {9.5f,13f,17f,21.2f})
            foreach(float z in new[] {11.7f,15.7f,19.2f,22.9f}) positions.Add(new Vector3(x,y,z));
        }
        probes.probePositions = positions.ToArray();
        Save(scene);
        if (!Lightmapping.Bake() || !LightmapSettings.lightProbes || LightmapSettings.lightProbes.count == 0)
        {
            Debug.LogWarning("[V21 lighting] Baked GI unavailable. Keeping localized realtime fixture lighting.");
            UseRealtimeFixtures(scene);
        }
        else
        {
            reflection.mode = ReflectionProbeMode.Custom;
            string path = $"{Materials}/A101 Reflection.exr";
            if (Lightmapping.BakeReflectionProbe(reflection, path))
            {
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                reflection.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                if (!reflection.customBakedTexture) reflection.mode = ReflectionProbeMode.Realtime;
            }
            else reflection.mode = ReflectionProbeMode.Realtime;
            Debug.Log($"[V21 lighting] Baked probes={LightmapSettings.lightProbes.count}; lightmaps={LightmapSettings.lightmaps.Length}; reflection={reflection.mode}");
            Save(scene);
        }
    }

    private static void UseRealtimeFixtures(Scene scene)
    {
        foreach (var light in fixtures) light.lightmapBakeType = LightmapBakeType.Realtime;
        Save(scene);
    }

    private static void Save(Scene scene)
    {
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Floor01 could not be saved.");
    }

    private static string[] ColliderSignatures() => UnityEngine.Object.FindObjectsByType<Collider>(
            FindObjectsInactive.Include,FindObjectsSortMode.None)
        .Select(collider => GlobalObjectId.GetGlobalObjectIdSlow(collider) + EditorJsonUtility.ToJson(collider) +
            collider.transform.localToWorldMatrix)
        .OrderBy(s => s,StringComparer.Ordinal).ToArray();

    private static IEnumerable<Transform> SceneObjects(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true));

    private static Transform Find(Scene scene,string name) => SceneObjects(scene).Single(t => t.name == name);

    private static void DisableVisual(Transform existing)
    {
        foreach (var renderer in existing.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
    }

    private static Transform Group(string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(dressing,false);
        return group;
    }

    private static MeshRenderer Trim(Transform parent,string name,Vector3 position,Vector3 size,Material material)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.transform.position = position;
        obj.transform.localScale = size;
        obj.AddComponent<MeshFilter>().sharedMesh = trimMesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static GameObject ReadModel(string assetPath) => AssetDatabase.LoadAssetAtPath<GameObject>(assetPath) ??
        throw new IOException($"Missing approved model {assetPath}.");

    private static Bounds Mount(GameObject prefab, Transform parent, string name, Vector3 ground,
        Vector3 size, Quaternion rotation, Func<string,Material> selectMaterial, float seatHeight = 0f)
    {
        var holder = new GameObject(name).transform;
        holder.SetParent(parent,false);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,holder);
        foreach (var mesh in instance.GetComponentsInChildren<MeshRenderer>())
            mesh.sharedMaterials = mesh.sharedMaterials.Select(material => selectMaterial(mesh.name + " " + (material ? material.name : ""))).ToArray();

        if (!TryBounds(instance,out var initial,true) || Mathf.Min(initial.size.x,initial.size.y,initial.size.z) < .00001f)
            throw new InvalidDataException($"Invalid fitted bounds for {name}.");
        // Scale the upright holder, rather than the imported root with an FBX axis conversion.
        holder.localScale = new Vector3(size.x/initial.size.x,size.y/initial.size.y,size.z/initial.size.z);
        if (seatHeight > 0f)
        {
            TryBounds(instance,out var upright,true);
            float seatAboveFloor = FindSeatSurface(instance,upright) - upright.min.y;
            if (seatAboveFloor < .30f || seatAboveFloor > .60f)
                throw new InvalidDataException("Could not identify the seat on the approved chair model.");
            var scale = holder.localScale;
            scale.y *= seatHeight / seatAboveFloor;
            holder.localScale = scale;
            Debug.Log($"[V21 fit] Measured chair seat target {seatHeight:F3}m.");
        }
        holder.rotation = rotation;
        TryBounds(instance,out var posed,true);
        holder.position += ground - new Vector3(posed.center.x,posed.min.y,posed.center.z);
        TryBounds(instance,out var mounted,true);
        if (Mathf.Abs(mounted.min.y-ground.y) > .004f)
            throw new InvalidOperationException($"Fitted floor contact drift for {name}.");
        return mounted;
    }

    private static float FindSeatSurface(GameObject chair, Bounds bounds)
    {
        var horizontalArea = new Dictionary<int,float>();
        foreach (var part in chair.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = part.sharedMesh;
            var vertices = mesh.vertices.Select(part.transform.TransformPoint).ToArray();
            var tris = mesh.triangles;
            for (int i = 0; i < tris.Length; i += 3)
            {
                var a = vertices[tris[i]];
                var b = vertices[tris[i+1]];
                var c = vertices[tris[i+2]];
                var normal = Vector3.Cross(b-a,c-a);
                float y = (a.y+b.y+c.y)/3f - bounds.min.y;
                if (y < .30f || y > .60f || Mathf.Abs(normal.normalized.y) < .92f) continue;
                int slice = Mathf.RoundToInt(y * 200f);
                horizontalArea.TryGetValue(slice,out float sum);
                horizontalArea[slice] = sum + Mathf.Abs(normal.y);
            }
        }
        if (horizontalArea.Count == 0) return bounds.min.y;
        // The seat is the broad horizontal section. Prefer its upper surface over the underside.
        float largest = horizontalArea.Values.Max();
        return bounds.min.y + horizontalArea.Where(slice => slice.Value >= largest*.78f).Max(slice => slice.Key)/200f;
    }

    private static Material PolyMaterial(string folder, string stem, float metallic, bool foliage = false)
    {
        string path = $"{Assets}/{folder}";
        string texture = Texture($"{path}/{stem}",foliage ? "ColorAlpha.png" : "_diff_1k.*");
        string normal = Texture($"{path}/{stem}","_nor_gl_1k.*");
        var material = Material(stem,Color.white,foliage ? .32f:.40f,metallic,texture,normal);
        if (foliage)
        {
            material.SetFloat("_Cull",0f);
            material.SetFloat("_AlphaClip",1f);
            material.SetFloat("_Cutoff",.43f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetOverrideTag("RenderType","TransparentCutout");
            EditorUtility.SetDirty(material);
        }
        return material;
    }

    private static string Texture(string stem,string suffix)
    {
        return Directory.EnumerateFiles(Path.GetDirectoryName(stem),Path.GetFileName(stem)+suffix)
            .FirstOrDefault()?.Replace('\\','/');
    }

    private static Material Material(string name, Color color, float smoothness, float metallic = 0,
        string texture = null, string normal = null)
    {
        string path = $"{Materials}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color, enableInstancing = true };
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetFloat("_Smoothness",smoothness);
        material.SetFloat("_Metallic",metallic);
        if (texture != null) material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
        if (normal != null)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(normal);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            material.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(material);
        return material;
    }
}
