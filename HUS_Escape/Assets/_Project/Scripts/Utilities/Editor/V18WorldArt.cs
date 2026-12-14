using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V18WorldArt
{
    private const string Materials = "Assets/_Project/Materials/V18";
    private const string Assets = "Assets/ThirdParty/WorldV18";
    private const string PassName = "V18 Environment Art";
    private static readonly string[] Scenes = { "Floor01", "Campus", "TrainingOffice" };

    private static Material green, wood, ivory, charcoal, glass, brushed, plastic, paper, diode;
    private static Material lamp, alarm, notepad;
    private static GameObject lampModel, alarmModel, paperModel, treeModel, dogModel;
    private static Material[] treeMaterials, dogMaterials;
    private static RuntimeAnimatorController dogController;

    public static void Run()
    {
        string target = Argument("-hus-v18-output");
        if (File.Exists(target) && !Environment.GetCommandLineArgs().Contains("-hus-v18-refresh"))
            throw new IOException("The V18 output already exists.");
        Prepare();
        foreach (string area in Scenes)
            Author(area);
        AssetDatabase.SaveAssets();
        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = enabled,
            locationPathName = target,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development,
            extraScriptingDefines = new[] { "HUS_V7_VISUAL_REPLAY" }
        }).summary;
        Debug.Log($"[V18 Windows] {report.result} Errors={report.totalErrors} Warnings={report.totalWarnings} Bytes={report.totalSize}");
        if (report.result != BuildResult.Succeeded)
            throw new InvalidOperationException("The Windows build failed.");
    }

    private static string Argument(string name)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        if (i < 0 || i + 1 >= args.Length) throw new ArgumentException("Missing " + name);
        return Path.GetFullPath(args[i + 1]);
    }

    private static void Prepare()
    {
        if (!AssetDatabase.IsValidFolder(Materials)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "V18");
        var imported = Directory.GetFiles(Assets, "*", SearchOption.AllDirectories);
        foreach (string file in imported.Where(file => file.EndsWith(".jpg") || file.EndsWith("Mask.png") || file.EndsWith("LeafCutout.png")))
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            bool normal = file.Contains("nor_gl", StringComparison.OrdinalIgnoreCase) ||
                file.Contains("NormalGL", StringComparison.OrdinalIgnoreCase) || file.EndsWith("_normal.jpg");
            bool mask = file.EndsWith("Mask.png");
            bool cutout = file.EndsWith("LeafCutout.png");
            if (texture.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default) &&
                texture.sRGBTexture == (!mask && !normal) && texture.maxTextureSize == 1024 &&
                (!cutout || texture.mipMapsPreserveCoverage)) continue;
            texture.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            texture.sRGBTexture = !mask && !normal;
            texture.maxTextureSize = 1024;
            texture.textureCompression = TextureImporterCompression.CompressedHQ;
            if (cutout)
            {
                texture.mipMapsPreserveCoverage = true;
                texture.alphaTestReferenceValue = .35f;
            }
            texture.anisoLevel = 4;
            texture.SaveAndReimport();
        }

        lamp = ModelMaterial("Fluorescent", "mounted_fluorescent_lights", smoothness: .52f);
        var emission = Tex("mounted_fluorescent_lights", "mounted_fluorescent_lights_emission_1k.jpg");
        if (emission)
        {
            lamp.SetTexture("_EmissionMap", emission);
            lamp.SetColor("_EmissionColor", new Color(.78f, .73f, .59f) * 1.25f);
            lamp.EnableKeyword("_EMISSION");
        }
        alarm = ModelMaterial("Alarm", "fire_alarm", smoothness: .48f);
        notepad = ModelMaterial("Office stationery", "office_notepads", smoothness: .20f);
        green = Solid("Painted sage steel", new Color(.24f, .31f, .27f), .32f, .23f);
        ivory = Solid("Aged ivory trim", new Color(.64f, .60f, .50f), .37f);
        charcoal = Solid("Black powder coat", new Color(.14f, .15f, .14f), .39f, .40f);
        brushed = Solid("Brushed fasteners", new Color(.47f, .46f, .39f), .49f, .65f);
        glass = Solid("Dark screen glass", new Color(.084f, .13f, .13f), .73f, .23f);
        plastic = Solid("Office equipment ABS", new Color(.62f, .60f, .53f), .27f);
        paper = Solid("Matte paper", new Color(.79f, .77f, .66f), .16f);
        diode = Solid("Muted power LED", new Color(.40f, .71f, .51f), .43f);
        diode.SetColor("_EmissionColor", new Color(.17f, .46f, .29f) * 1.6f);
        diode.EnableKeyword("_EMISSION");
        wood = Existing("AfterHours_OakVeneer");
        lampModel = Model("mounted_fluorescent_lights");
        alarmModel = Model("fire_alarm");
        paperModel = Model("office_notepads");
        treeModel = Model("tree_small_02", "Optimized.fbx");
        dogModel = Model("GermanShepherd");

        var branches = ModelMaterial("Tree branch", "tree_small_02", "tree_small_02_branch");
        var bark = ModelMaterial("Tree bark", "tree_small_02", "tree_small_02");
        var leaves = ModelMaterial("Tree leaf", "tree_small_02", "tree_small_02_leaves", .29f);
        leaves.SetFloat("_Cull", (float)CullMode.Off);
        leaves.SetFloat("_AlphaClip", 1f);
        leaves.SetFloat("_Cutoff", .35f);
        leaves.EnableKeyword("_ALPHATEST_ON");
        leaves.renderQueue = (int)RenderQueue.AlphaTest;
        treeMaterials = new[] { bark, branches, leaves };

        dogMaterials = new[] { DogMaterial("Fur", "Coat", .30f), DogMaterial("Nose", "nose", .49f),
            DogMaterial("Tongue", "tongue", .47f), DogMaterial("Eyes", "eyeBrown", .67f),
            Solid("Dog claw", new Color(.18f,.17f,.15f), .45f),
            Solid("Dog teeth", new Color(.70f,.65f,.54f), .45f) };
        PrepareDog();
        ValidateImportedModels();
    }

    private static void ValidateImportedModels()
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (var asset in new[] { lampModel, alarmModel, paperModel, treeModel, dogModel })
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, preview);
                var bounds = BoundsOf(instance);
                if (bounds.size.sqrMagnitude < .0001f || instance.GetComponentsInChildren<Collider>().Length > 0)
                    throw new InvalidOperationException("Invalid bounds or gameplay collider in " + asset.name);
                Debug.Log($"[V18 asset] {AssetDatabase.GetAssetPath(asset)} bounds={bounds.size}");
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void Author(string area)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{area}_Prototype.unity");
        var previous = scene.GetRootGameObjects().FirstOrDefault(node => node.name == PassName);
        if (previous)
        {
            if (Environment.GetCommandLineArgs().Contains("-hus-v18-refine"))
                RefineSaved(area, scene, previous.transform);
            return;
        }
        var renderers = All<MeshRenderer>(scene).Where(r => r.gameObject.activeInHierarchy).ToArray();
        var bodies = PhysicsBindings(scene);
        var root = new GameObject(PassName).transform;
        int refinished = 0;
        foreach (var surface in renderers)
        {
            if (Finish(area, surface)) refinished++;
            if (area == "Floor01") DetailT3(root, surface);
            if (area == "TrainingOffice") DetailOffice(root, surface);
            if (area == "Campus") DetailFacade(root, surface);
        }

        if (area == "Floor01") FinishHazardVisuals(scene);
        if (area == "Campus")
        {
            Landscape(root, renderers);
            DressDog(scene);
        }
        LightScene(area, scene, root);
        if (!bodies.SequenceEqual(PhysicsBindings(scene)))
            throw new InvalidOperationException($"The physics bindings changed in {area}.");
        if (root.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("V18 decorations must be visual only.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.name);
        Debug.Log($"[V18 author] {area} refinished={refinished} decorations={root.GetComponentsInChildren<Renderer>().Length} physicsBindings={bodies.Length}");
    }

    private static void RefineSaved(string area, Scene scene, Transform art)
    {
        int finished = 0;
        foreach (var r in All<MeshRenderer>(scene))
        {
            if (!r.gameObject.activeInHierarchy || r.transform.IsChildOf(art) || !r.sharedMaterial) continue;
            var m = r.sharedMaterial.name;
            if (m.StartsWith("Ceramic") || m.StartsWith("Ceiling plaster") || m.StartsWith("Ivory wall plaster") ||
                m.StartsWith("Interlocking pavement") || m.StartsWith("Grass"))
                if (Finish(area,r)) finished++;
            if (area == "Campus") continue;
            string name = r.name.ToLowerInvariant();
            Vector3 size = r.bounds.size;
            if (r.GetComponentInParent<T3Hazard>() || r.GetComponentsInParent<MonoBehaviour>().Any(c => c && c.GetType().Name == "DoorInteraction")) continue;
            bool shell = name.Contains("wall") || name.StartsWith("t??ng") || name.StartsWith("v?ch") ||
                name.EndsWith("_ceiling") || name.StartsWith("tr?n");
            if (shell && size.sqrMagnitude > 16f)
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject) |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        if (area == "Campus")
        {
            var model = All<PatrolLocomotion>(scene).SingleOrDefault(d => d.gameObject.activeInHierarchy && d.actor && d.actor.IsDog);
            if (!model) throw new InvalidOperationException("The V18 dog visual was not saved.");
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                skin.sharedMaterials = new[] { dogMaterials[0] };
        }
        else
        {
            RenderSettings.ambientSkyColor = new Color(.36f,.37f,.37f);
            RenderSettings.ambientEquatorColor = new Color(.29f,.29f,.28f);
            string culling = Path.ChangeExtension(scene.path,null) + "/OcclusionCullingData.asset";
            if (!File.Exists(culling) && StaticOcclusionCulling.Compute())
            {
                var timeout = DateTime.UtcNow.AddSeconds(65);
                while (StaticOcclusionCulling.isRunning && DateTime.UtcNow < timeout)
                    System.Threading.Thread.Sleep(100);
                if (StaticOcclusionCulling.isRunning) StaticOcclusionCulling.Cancel();
            }
            if (File.Exists(culling))
                Debug.Log($"[V18 occlusion] {area} serialized asset={new FileInfo(culling).Length} bytes");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.name);
        Debug.Log($"[V18 surface refinement] {area} materialChanges={finished}");
    }

    private static bool Finish(string area, MeshRenderer r)
    {
        string name = r.name;
        string lower = name.ToLowerInvariant();
        Vector3 bounds = r.bounds.size;
        if (r.sharedMaterials.Length != 1 || r.GetComponentInParent<PatrolGuard>()) return false;
        Material mat = null;
        if (area == "Campus")
        {
            if (name == "Campus_Ground") mat = Tiled("Grass", "Grass004", bounds, 1.55f, new Color(.78f,.82f,.68f));
            if (name.EndsWith("_Walkway") || name == "Courtyard")
                mat = Tiled("Interlocking pavement", "PavingStones152", bounds, 1.3f, new Color(.78f,.78f,.73f));
            if (name == "T3_Building" || name == "Office_Exterior")
                mat = Tiled("Exterior painted plaster", "Plaster004", bounds, 2.75f, new Color(.63f,.64f,.56f));
            if (name == "Bench_Seat" || name == "Bench_Back") mat = wood;
            if (name == "Bench_Leg" || name == "Precast tree surround")
                mat = Tiled("Precast planters", "Plaster004", bounds, 1.25f, new Color(.51f,.50f,.43f));
        }
        else
        {
            bool shell = bounds.y >= 1.15f && (bounds.x >= 1.2f || bounds.z >= 1.2f);
            bool floor = bounds.y < .35f && bounds.x > 1.2f && bounds.z > 1.2f;
            bool wall = lower.Contains("wall") || lower.StartsWith("tường") || lower.StartsWith("vách");
            bool ceiling = lower.EndsWith("_ceiling") || lower.StartsWith("trần");
            bool floorName = lower.EndsWith("_floor") || lower.StartsWith("sàn") ||
                (r.sharedMaterial && (r.sharedMaterial.name.Contains("Tile") || r.sharedMaterial.name.StartsWith("Ceramic")));
            if (shell && wall && !lower.Contains("guard") && !lower.Contains("glass"))
                mat = Tiled("Ivory wall plaster", "Plaster004", bounds, 1.8f,
                    bounds.y > 4f ? new Color(.65f,.67f,.62f) : new Color(.85f,.82f,.75f));
            if (floor && ceiling)
                mat = Tiled("Ceiling plaster", "Plaster004", bounds, 2.0f, new Color(.88f,.86f,.80f));
            if (floor && floorName && !lower.Contains("điện") && !lower.Contains("electric") &&
                !lower.Contains("bẫy") && !r.GetComponentInParent<T3Hazard>())
                mat = InteriorTile(bounds, area == "TrainingOffice");
            if (name == "Window_Mullion" || name == "Window_Frame" || name == "Window crossbar") mat = charcoal;
            if (name == "Wall_Skirting") mat = green;
            if (name == "Desk_Frame" || name == "Desk_Leg") mat = green;
            if (name == "Writing_Board" || name == "Lab_Board") mat = green;
            if (name == "Tabletop" || name == "Work_Desk" || name == "Reception_Counter") mat = wood;
        }
        if (!mat || mat == r.sharedMaterial) return false;
        r.sharedMaterial = mat;
        return true;
    }

    private static void DetailT3(Transform root, MeshRenderer renderer)
    {
        Bounds b = renderer.bounds;
        string name = renderer.name;
        if ((name == "Light_Diffuser" || name == "Ceiling_Fixture") &&
            b.size.y < .20f && b.size.x + b.size.z > .55f && b.center.y > 2.4f &&
            (name == "Light_Diffuser" || b.center.y > 5f))
        {
            bool alongX = b.size.x > b.size.z;
            var at = new Vector3(b.center.x, b.min.y + .025f, b.center.z);
            SpawnFit(lampModel, "Enclosed fluorescent luminaire", root, at,
                new Vector3(Mathf.Min(.74f, alongX ? b.size.x : b.size.z), .108f, .25f),
                Quaternion.Euler(0, alongX ? 0f : 90f, 0), lamp);
            renderer.enabled = false;
        }
        if (name is "A101_Ceiling" or "A102_Ceiling" or "LAB_Ceiling")
        {
            var center = new Vector3(b.center.x, b.min.y - .25f, b.center.z);
            Block(root, "Ceiling fan motor", center, new Vector3(.24f,.16f,.24f), ivory);
            Block(root, "Fan downrod", center + Vector3.up*.15f, new Vector3(.05f,.21f,.05f), charcoal);
            for (int arm = 0; arm < 3; arm++)
            {
                var turn = Quaternion.Euler(0, 120f * arm, 0);
                var blade = Block(root, "Fan blade", center + turn * new Vector3(0,-.008f,.34f),
                    new Vector3(.18f,.025f,.53f), ivory);
                blade.rotation = turn;
            }
            var projector = center + new Vector3(.12f,-.04f,-b.size.z * .32f);
            Block(root,"Ceiling projector",projector,new Vector3(.38f,.13f,.34f),plastic);
            Block(root,"Projector optical housing",projector + new Vector3(.09f,0,-.176f),new Vector3(.10f,.08f,.026f),glass);
        }
        if (name == "Writing_Board" || name == "Lab_Board")
        {
            var at = new Vector3(b.center.x, b.min.y - .04f, b.max.z + .04f);
            Block(root, "Chalk trough", at, new Vector3(b.size.x, .045f, .135f), brushed);
            Block(root, "Eraser", at + new Vector3(b.size.x * .29f, .045f, .02f),
                new Vector3(.17f,.045f,.06f), charcoal);
        }
        if (name == "A101_Desk_Visual" || name == "A102_Desk_Visual" || name == "LAB_Desk_Visual") return;
        if (name == "Notebook" && b.size.x < .45f && b.size.z < .60f)
        {
            SpawnFit(paperModel, "Notebooks and loose forms", root, new Vector3(b.center.x,b.min.y,b.center.z),
                new Vector3(b.size.x, .065f, b.size.z), Quaternion.identity, notepad);
            renderer.enabled = false;
        }
        if (name.StartsWith("Tủ server", StringComparison.Ordinal) && b.size.y > 1f)
        {
            float face = b.min.z - .023f;
            for (int row = 0; row < 9; row++)
            {
                var at = new Vector3(b.center.x, b.min.y + .24f + row * b.size.y * .075f, face);
                Block(root, "Rack-mounted panel", at, new Vector3(b.size.x * .81f,.055f,.024f), charcoal);
                Block(root, "Rack status light", at + new Vector3(b.size.x * .29f,0,-.014f),
                    new Vector3(.018f,.013f,.011f), diode);
            }
        }
        if (name == "Corridor_West_Wall" && b.size.y > 2f && b.size.z > 8f)
        {
            SpawnFit(alarmModel, "Fire alarm station", root,
                new Vector3(b.max.x + .09f,b.min.y + 1.42f,b.center.z - b.size.z * .18f),
                new Vector3(.26f,.31f,.12f), Quaternion.Euler(0,90f,0), alarm);
        }
    }

    private static void FinishHazardVisuals(Scene scene)
    {
        var cache = new Dictionary<Material,Material>();
        foreach (var hazard in All<T3Hazard>(scene))
        {
            if (hazard.kind is T3Hazard.Kind.Landing or T3Hazard.Kind.Void or T3Hazard.Kind.RhythmicDoor) continue;
            hazard.safe = Emission(hazard.safe,1.13f);
            hazard.warning = Emission(hazard.warning,1.22f);
            hazard.armed = Emission(hazard.armed,1.27f);
        }

        Material Emission(Material source,float factor)
        {
            if (!source || !source.HasProperty("_EmissionColor")) return source;
            if (cache.TryGetValue(source,out var made)) return made;
            string path = Materials + "/Signal " + source.name + ".mat";
            made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!made)
            {
                made = new Material(source) { enableInstancing = true };
                AssetDatabase.CreateAsset(made,path);
            }
            made.SetColor("_EmissionColor",source.GetColor("_EmissionColor") * factor);
            EditorUtility.SetDirty(made);
            cache.Add(source,made);
            return made;
        }
    }

    private static void DetailFacade(Transform root, MeshRenderer renderer)
    {
        if (renderer.name != "T3_Building" && renderer.name != "Office_Exterior") return;
        Bounds b = renderer.bounds;
        bool t3 = renderer.name == "T3_Building";
        for(int i = 0; i < (t3 ? 3 : 1); i++)
        {
            float y = b.min.y + (t3 ? 2.8f + 3.1f * i : 2.65f);
            float z = b.center.z - b.size.z * .30f;
            var center = new Vector3(b.max.x + .20f,y,z);
            Block(root,"Air conditioner condenser",center,new Vector3(.38f,.55f,.73f),plastic);
            for (int slat = 0; slat < 7; slat++)
                Block(root,"Condenser louvre",center + new Vector3(.197f,-.18f+slat*.059f,0),
                    new Vector3(.017f,.024f,.55f),charcoal);
            Block(root,"Condenser mounting bracket",center + new Vector3(-.02f,-.31f,0),
                new Vector3(.42f,.085f,.56f),charcoal);
        }
    }

    private static void DetailOffice(Transform root, MeshRenderer renderer)
    {
        Bounds b = renderer.bounds;
        if (renderer.name == "Work_Desk")
        {
            SpawnFit(paperModel, "Administrative files", root, b.center + new Vector3(-b.size.x * .27f,b.extents.y,.16f),
                new Vector3(.48f,.09f,.38f), Quaternion.Euler(0,12,0), notepad);
            Block(root, "Desk cable grommet", new Vector3(b.center.x + b.extents.x * .33f, b.max.y + .008f,b.max.z - .12f),
                new Vector3(.096f,.015f,.079f), charcoal);
        }
        if (renderer.name == "Reception_Counter")
        {
            var p = new Vector3(b.min.x + .68f, b.max.y, b.min.z + .26f);
            Block(root, "Shared laser printer", p + Vector3.up * .155f, new Vector3(.52f,.31f,.41f), plastic);
            Block(root, "Printer output tray", p + new Vector3(0,.26f,-.206f), new Vector3(.39f,.092f,.035f), charcoal);
            Block(root, "Paper at output", p + new Vector3(0,.225f,-.247f), new Vector3(.21f,.008f,.19f), paper);
            Block(root, "Printer control panel", p + new Vector3(.17f,.313f,.10f), new Vector3(.104f,.015f,.09f), glass);
            Block(root, "Printer running indicator", p + new Vector3(.177f,.323f,.103f), new Vector3(.015f,.005f,.015f), diode);
        }
        if (renderer.name == "File_Cabinet")
        {
            for (int row = 0; row < 4; row++)
            {
                float y = b.min.y + .25f + row * .48f;
                Block(root, "File drawer fascia", new Vector3(b.max.x + .011f,y,b.center.z),
                    new Vector3(.027f,.42f,b.size.z * .91f), green);
                Block(root, "File drawer pull", new Vector3(b.max.x + .041f,y + .056f,b.center.z),
                    new Vector3(.042f,.036f,.17f), brushed);
            }
        }
    }

    private static void Landscape(Transform root, MeshRenderer[] renderers)
    {
        var crowns = renderers.Where(r => r.name == "Tree_Crown").ToArray();
        foreach (var trunk in renderers.Where(r => r.name == "Tree_Trunk"))
        {
            Bounds b = trunk.bounds;
            var crown = crowns.OrderBy(r => {
                Vector3 d = r.bounds.center - b.center;
                return d.x * d.x + d.z * d.z;
            }).FirstOrDefault();
            if (!crown) continue;
            Bounds original = crown.bounds;
            var marker = new Vector3(b.center.x,b.min.y,b.center.z);
            float height = original.max.y - b.min.y;
            var tree = SpawnFit(treeModel, "Small broadleaf tree", root, marker,
                new Vector3(original.size.x,height,original.size.z),
                Quaternion.Euler(0,(b.center.x * 17f + b.center.z * 12f) % 360f,0));
            var visuals = tree.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in visuals)
            {
                string n = r.name.ToLowerInvariant();
                Material m = n.Contains("leaves") ? treeMaterials[2] :
                    n.Contains("branches") ? treeMaterials[1] : treeMaterials[0];
                r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray();
                if (n.Contains("leaves")) r.gameObject.AddComponent<CampusFoliageMotion>();
            }
            var lod = tree.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.13f, visuals),
                new LOD(.027f, new Renderer[]{trunk,crown}),
                new LOD(.009f, new Renderer[]{crown}) });
            lod.localReferencePoint = tree.transform.InverseTransformPoint(BoundsOf(tree).center);
            lod.size = Mathf.Max(BoundsOf(tree).size.x, BoundsOf(tree).size.y) / tree.transform.lossyScale.y;
            // The existing trunk and crown are both distant LODs; their transforms and colliders stay in place.
        }
    }

    private static void PrepareDog()
    {
        string modelPath = AssetDatabase.GetAssetPath(dogModel);
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.SaveAndReimport();
            dogModel = Model("GermanShepherd");
        }
        string path = Materials + "/Shepherd.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__")).ToArray();
        foreach (string state in new[] { "Idle", "Walk", "Run", "Sniff", "Bark" })
        {
            string source = state == "Sniff" ? "Idle" : state;
            var original = clips.FirstOrDefault(c => c.name.Split('|').Last().Equals(source,StringComparison.OrdinalIgnoreCase));
            if (!original) throw new InvalidOperationException($"Missing dog animation {source}. Imported: {string.Join(",",clips.Select(c=>c.name))}");
            string clipPath = Materials + "/Shepherd_" + source + ".anim";
            var copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (!copy)
            {
                copy = Object.Instantiate(original);
                copy.name = "Shepherd " + source;
                var settings = AnimationUtility.GetAnimationClipSettings(copy);
                settings.loopTime = state != "Bark";
                AnimationUtility.SetAnimationClipSettings(copy,settings);
                AssetDatabase.CreateAsset(copy,clipPath);
            }
            var existing = machine.states.FirstOrDefault(c => c.state.name == state).state;
            var next = existing ? existing : machine.AddState(state);
            next.motion = copy;
            if (state == "Idle") machine.defaultState = next;
            EditorUtility.SetDirty(next);
        }
        dogController = controller;
        EditorUtility.SetDirty(controller);
    }

    private static void DressDog(Scene scene)
    {
        var brain = All<PatrolGuard>(scene).Single(guard => guard.IsDog);
        var old = brain.GetComponentInChildren<PatrolLocomotion>();
        if (!old) throw new InvalidOperationException("Original patrol dog visual not found.");
        var place = BoundsOf(old.gameObject);
        var dog = (GameObject)PrefabUtility.InstantiatePrefab(dogModel, brain.transform);
        dog.name = "German Shepherd — V18";
        var bounds = BoundsOf(dog);
        dog.transform.localScale *= place.size.y / bounds.size.y;
        bounds = BoundsOf(dog);
        dog.transform.position += new Vector3(place.center.x - bounds.center.x, place.min.y - bounds.min.y, place.center.z - bounds.center.z);
        foreach (var r in dog.GetComponentsInChildren<SkinnedMeshRenderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string n = m ? m.name.ToLowerInvariant() : "fur";
                if (n.Contains("nose") || n.Contains("pad")) return dogMaterials[1];
                if (n.Contains("tongue")) return dogMaterials[2];
                if (n.Contains("eye")) return dogMaterials[3];
                if (n.Contains("claw")) return dogMaterials[4];
                if (n.Contains("teeth")) return dogMaterials[5];
                return dogMaterials[0];
            }).ToArray();

        var rig = dog.GetComponent<Animator>();
        if (!rig) rig = dog.AddComponent<Animator>();
        if (!rig.avatar)
            rig.avatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(dogModel)).OfType<Avatar>().FirstOrDefault();
        rig.runtimeAnimatorController = dogController;
        rig.applyRootMotion = false;
        var drive = dog.AddComponent<PatrolLocomotion>();
        drive.actor = brain;
        drive.rig = rig;
        if (old.GetComponentsInChildren<Collider>(true).Length != 0 || old.GetComponentsInChildren<CharacterController>(true).Length != 0)
            throw new InvalidOperationException("The old dog's visual owns a physics binding.");
        old.gameObject.SetActive(false);
    }

    private static void LightScene(string area, Scene scene, Transform root)
    {
        bool campus = area == "Campus";
        RenderSettings.ambientSkyColor = campus ? new Color(.30f,.33f,.39f) : new Color(.31f,.32f,.32f);
        RenderSettings.ambientEquatorColor = campus ? new Color(.23f,.26f,.29f) : new Color(.24f,.25f,.25f);
        RenderSettings.ambientGroundColor = campus ? new Color(.15f,.17f,.18f) : new Color(.18f,.17f,.15f);
        RenderSettings.reflectionIntensity = .34f;
        if (campus)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .0034f;
            RenderSettings.fogColor = new Color(.18f,.21f,.25f);
        }
        foreach (var light in All<Light>(scene))
        {
            if (!light.gameObject.activeInHierarchy || light.color.r < .5f || light.color.g < .45f || light.color.b < .3f ||
                light.GetComponentInParent<CharacterController>()) continue;
            string n = light.name;
            if (light.type != LightType.Directional && !(n.Contains("Light") || n.Contains("Đèn an ninh") || n.Contains("Task light"))) continue;
            Color target = light.type == LightType.Directional ? new Color(.77f,.82f,.95f) :
                area == "Floor01" && light.transform.position.y > 4.5f ? new Color(.91f,.94f,.91f) : new Color(1f,.91f,.76f);
            light.color = Color.Lerp(light.color,target,.60f);
            if (!campus && light.type == LightType.Point) light.intensity *= 1.08f;
        }

        Vector3[] samples = area switch
        {
            "Floor01" => new[] { new Vector3(1,1.65f,26), new Vector3(-22,7.15f,67), new Vector3(-29,12.12f,98) },
            "Campus" => new[] { new Vector3(0,2.2f,17), new Vector3(11,2.2f,41) },
            _ => new[] { new Vector3(0,2f,12) }
        };
        var group = root.gameObject.AddComponent<LightProbeGroup>();
        group.probePositions = samples.SelectMany(p => new[]{
            p + new Vector3(-2,-.8f,-2), p + new Vector3(2,-.8f,-2),
            p + new Vector3(-2,-.8f,2), p + new Vector3(2,-.8f,2),
            p + new Vector3(-2,.65f,-2), p + new Vector3(2,.65f,-2),
            p + new Vector3(-2,.65f,2),p + new Vector3(2,.65f,2) }).ToArray();
        for (int i = 0; i < samples.Length; i++)
        {
            var obj = new GameObject("Local reflection");
            obj.transform.SetParent(root,false);
            obj.transform.position = samples[i];
            var probe = obj.AddComponent<ReflectionProbe>();
            probe.resolution = 64;
            probe.hdr = true;
            probe.boxProjection = !campus;
            probe.size = campus ? new Vector3(36,12,37) : new Vector3(13,5,20);
            string path = $"{Materials}/{area}_Reflection_{i}.exr";
            if (Lightmapping.BakeReflectionProbe(probe,path))
            {
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                probe.mode = ReflectionProbeMode.Custom;
                Debug.Log($"[V18 reflection] {area} {i} baked={probe.customBakedTexture != null}");
            }
            else probe.enabled = false;
        }
    }

    private static Material InteriorTile(Vector3 bounds, bool office)
    {
        Vector2 scale = TileScale(bounds, office ? 2.05f : 2.20f);
        var mat = Surface($"Ceramic {(office ? "office" : "school")} {scale.x}x{scale.y}");
        mat.color = office ? new Color(.82f,.79f,.74f) : new Color(.81f,.80f,.74f);
        ApplyMaps(mat, Tex("Porcelain","Color.jpg"),
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/AmbientCGV7/Tiles074_NormalGL.jpg"),
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/AmbientCGV7/Tiles074_Mask.png"), scale,.42f);
        return mat;
    }

    private static Material Tiled(string label, string folder, Vector3 bounds, float size, Color tone)
    {
        var scale = TileScale(bounds,size);
        var mat = Surface($"{label} {scale.x}x{scale.y}");
        mat.color = tone;
        ApplyMaps(mat,Tex(folder,"Color.jpg"),Tex(folder,"NormalGL.jpg"),Tex(folder,"Mask.png"),scale,.42f);
        return mat;
    }

    private static Vector2 TileScale(Vector3 b,float size)
    {
        float u = b.y < .4f ? b.x : Mathf.Max(b.x,b.z);
        float v = b.y < .4f ? b.z : b.y;
        return new Vector2(Mathf.Max(1,Mathf.Round(u/size)),Mathf.Max(1,Mathf.Round(v/size)));
    }

    private static Material ModelMaterial(string label,string folder,string stem = null,float smoothness = .38f)
    {
        stem ??= folder;
        var mat = Solid(label,Color.white,smoothness);
        var baseColor = Tex(folder,stem+"_diff_1k.jpg");
        if (stem.EndsWith("_leaves")) baseColor = Tex(folder,"LeafCutout.png") ?? baseColor;
        ApplyMaps(mat,baseColor,Tex(folder,stem+"_nor_gl_1k.jpg"),Tex(folder,"Mask.png"),Vector2.one,smoothness);
        return mat;
    }

    private static Material DogMaterial(string label,string texture,float smoothness)
    {
        var mat = Solid("Shepherd "+label,Color.white,smoothness);
        var normal = Tex("GermanShepherd",texture+"_normal.jpg");
        if (!normal)
        {
            mat.SetTexture("_BumpMap",null);
            mat.DisableKeyword("_NORMALMAP");
        }
        ApplyMaps(mat,Tex("GermanShepherd",texture+".jpg"),normal,null,Vector2.one,smoothness);
        return mat;
    }

    private static void ApplyMaps(Material mat,Texture2D color, Texture2D normal, Texture2D mask, Vector2 scale, float smoothness)
    {
        if (color) mat.SetTexture("_BaseMap",color);
        if (normal)
        {
            mat.SetTexture("_BumpMap",normal);
            mat.SetFloat("_BumpScale",.66f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mask)
        {
            mat.SetTexture("_OcclusionMap",mask);
            mat.SetTexture("_MetallicGlossMap",mask);
            mat.SetFloat("_OcclusionStrength",.66f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        mat.SetTextureScale("_BaseMap",scale);
        mat.SetFloat("_Smoothness",smoothness);
        EditorUtility.SetDirty(mat);
    }

    private static Material Solid(string id, Color color, float smoothness, float metallic = 0)
    {
        var mat = Surface(id);
        mat.color = color;
        mat.SetFloat("_Metallic",metallic);
        mat.SetFloat("_Smoothness",smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material Surface(string name)
    {
        string path = Materials + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    private static Texture2D Tex(string folder,string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Assets}/{folder}/{name}");
    private static Material Existing(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{name}.mat");
    private static GameObject Model(string folder, string filename = "Mesh.fbx") =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{Assets}/{folder}/{filename}") ??
            throw new InvalidOperationException("Missing art model " + folder);

    private static Bounds BoundsOf(GameObject obj)
    {
        var all = obj.GetComponentsInChildren<Renderer>(true);
        var bounds = all[0].bounds;
        foreach (var r in all.Skip(1)) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    private static GameObject SpawnFit(GameObject prefab,string name,Transform root,Vector3 position,Vector3 size,Quaternion rotation,Material mat = null)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
        obj.name = name;
        // Scale the imported local dimensions before applying the world orientation.
        var b = BoundsOf(obj);
        obj.transform.localScale = Vector3.Scale(obj.transform.localScale,new Vector3(
            size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z)));
        obj.transform.rotation = rotation;
        b = BoundsOf(obj);
        obj.transform.position += position - new Vector3(b.center.x,b.min.y,b.center.z);
        foreach (var r in obj.GetComponentsInChildren<Renderer>())
        {
            if (mat) r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
        }
        return obj;
    }

    private static Transform Block(Transform root,string name,Vector3 center,Vector3 size,Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = name;
        g.transform.SetParent(root,false);
        g.transform.position = center;
        g.transform.localScale = size;
        var renderer = g.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return g.transform;
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<T>(true));

    private static string[] PhysicsBindings(Scene scene) => All<Collider>(scene)
        .Select(c => $"{c.GetEntityId()}:{c.gameObject.activeInHierarchy}:{EditorJsonUtility.ToJson(c)}:{c.transform.position}:{c.transform.rotation}:{c.transform.lossyScale}")
        .OrderBy(x => x,StringComparer.Ordinal).ToArray();
}
