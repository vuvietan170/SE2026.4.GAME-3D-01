using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V19WorldArt
{
    private const string Source = "Assets/ThirdParty/WorldV19";
    private const string Output = "Assets/_Project/Materials/V19";
    private const string Marker = "V19 World Models";
    private static readonly string[] Areas = { "Floor01", "Campus", "TrainingOffice" };
    private static readonly Dictionary<string,Material> modelSurfaces = new();
    private static Material ivory, blue, steel, black, glass, green, signal, laser, sky;
    private static Mesh casing;

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args,"-hus-v19-output");
        if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Missing -hus-v19-output.");
        string target = Path.GetFullPath(args[index+1]);
        if (File.Exists(target) && !args.Contains("-hus-v19-refresh")) throw new IOException("V19 executable exists.");
        if (!Resources.Load<RuntimeAnimatorController>("HUSV16/Locomotion"))
            throw new InvalidOperationException("Accepted player Animator not found.");
        if (!args.Contains("-hus-v19-build-only"))
        {
            Prepare();
            foreach (string area in Areas)
                ApplyScene(area);
            AssetDatabase.SaveAssets();
        }
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        if (args.Contains("-hus-v45-final"))
        {
            V45ReleaseBuilder.Build(target);
            return;
        }
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            options = args.Contains("-hus-v42-release") ? BuildOptions.None : BuildOptions.Development,
            extraScriptingDefines = new[] { "HUS_V7_VISUAL_REPLAY" },
            locationPathName = target
        }).summary;
        Debug.Log($"[V19 build] {report.result}; errors={report.totalErrors}, warnings={report.totalWarnings}, bytes={report.totalSize}");
        if (report.result != BuildResult.Succeeded) throw new IOException("V19 Windows build failed.");
    }

    private static void Prepare()
    {
        if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets/_Project/Materials","V19");
        foreach (string file in Directory.EnumerateFiles(Source,"*",SearchOption.AllDirectories))
        {
            string path = file.Replace('\\','/');
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            bool normal = path.Contains("_nor_gl_");
            bool linear = path.EndsWith("_Mask.png") || path.EndsWith(".exr") || normal;
            int limit = path.EndsWith(".exr") ? 2048 : 1024;
            if (importer.sRGBTexture == !linear && importer.maxTextureSize == limit &&
                importer.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default)) continue;
            importer.sRGBTexture = !linear;
            importer.maxTextureSize = limit;
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        var dog = (ModelImporter)AssetImporter.GetAtPath(Source+"/Shepherd/Mesh.fbx");
        if (dog.animationType != ModelImporterAnimationType.Generic)
        {
            dog.animationType = ModelImporterAnimationType.Generic;
            dog.SaveAndReimport();
        }
        blue = Solid("Enamel blue",new Color(.18f,.30f,.31f),.44f,.22f);
        ivory = Solid("Galvanized ivory",new Color(.62f,.64f,.56f),.49f,.29f);
        steel = Solid("Brushed steel",new Color(.44f,.47f,.48f),.56f,.64f);
        black = Solid("Graphite",new Color(.082f,.093f,.097f),.36f,.21f);
        glass = Solid("Wired vision glass",new Color(.13f,.24f,.30f),.76f,.28f);
        green = Solid("Equipment casing",new Color(.42f,.48f,.37f),.36f,.18f);
        signal = Solid("Status LED",new Color(.25f,.71f,.45f),.53f,0);
        signal.SetColor("_EmissionColor",new Color(.09f,.28f,.11f));
        signal.EnableKeyword("_EMISSION");
        laser = MaterialAsset("Security beam",Shader.Find("HUS Escape/Security Beam"));
        sky = MaterialAsset("Moonlit sky",Shader.Find("Skybox/Panoramic"));
        sky.SetTexture("_MainTex",Texture("qwantani_moon_noon_puresky/Night.exr"));
        sky.SetFloat("_Exposure",.17f);
        sky.SetFloat("_Rotation",135f);
        sky.SetColor("_Tint",new Color(.68f,.73f,.84f));
        casing = AssetDatabase.LoadAssetAtPath<Mesh>(Output+"/Chamfered casing.asset");
        if (!casing)
        {
            casing = ChamferedBox();
            AssetDatabase.CreateAsset(casing,Output+"/Chamfered casing.asset");
        }
        ValidateModels();
    }

    private static void ValidateModels()
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string id in new[]{ "painted_wooden_sofa","planter_box_01","rollershutter_door",
                "korean_fire_extinguisher_01","vintage_radio_transceiver","modular_urban_apartments_facade","Shepherd" })
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(Model(id),preview);
                if (copy.GetComponentsInChildren<Collider>(true).Length != 0 || BoundsOf(copy).size.sqrMagnitude < .00001f)
                    throw new InvalidDataException("Invalid visual import "+id);
                Debug.Log($"[V19 model] {id}: {BoundsOf(copy).size}");
                if (id == "modular_urban_apartments_facade")
                    foreach (var r in copy.GetComponentsInChildren<MeshRenderer>(true))
                        Debug.Log($"[V19 facade asset] {r.name}: {r.bounds.size}");
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void ApplyScene(string area)
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{area}_Prototype.unity");
        if (scene.GetRootGameObjects().Any(r => r.name == Marker))
        {
            if (area == "Campus")
            {
                foreach (var rim in All<MeshRenderer>(scene).Where(r => r.name == "Precast tree surround"))
                    rim.enabled = false;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return;
        }
        var before = ColliderSignatures(scene);
        var root = new GameObject(Marker).transform;
        var mesh = All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (area == "Campus")
        {
            Campus(scene,root,mesh);
            RenderSettings.skybox = sky;
            RenderSettings.ambientSkyColor = new Color(.24f,.28f,.35f);
            RenderSettings.ambientEquatorColor = new Color(.22f,.23f,.21f);
            RenderSettings.fogColor = new Color(.13f,.17f,.22f);
            RenderSettings.fogDensity = .0071f;
        }
        else Interior(scene,root,mesh,area == "Floor01");
        foreach (var light in All<Light>(scene))
        {
            if (light.type == LightType.Directional && area == "Campus" && light.enabled)
            {
                light.color = new Color(.78f,.84f,1f);
                light.shadowStrength = .75f;
            }
        }
        DressOfficers(scene);
        if (!before.SequenceEqual(ColliderSignatures(scene)))
            throw new InvalidOperationException("V19 altered a collider in "+area);
        if (root.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("Unexpected collider on an art asset.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save "+area);
        Debug.Log($"[V19 art] {area} collider bindings unchanged={before.Length} decorative renderers={root.GetComponentsInChildren<Renderer>().Length}");
    }

    private static void Campus(Scene scene,Transform root,MeshRenderer[] meshes)
    {
        foreach (var seat in meshes.Where(r=>r.name == "Bench_Seat"))
        {
            Bounds b = seat.bounds;
            var pieces = meshes.Where(r => r != seat && (r.name == "Bench_Back" || r.name == "Bench_Leg") &&
                Mathf.Abs(r.bounds.center.x-b.center.x) < b.extents.x+.22f &&
                Mathf.Abs(r.bounds.center.z-b.center.z) < b.extents.z+.33f &&
                Mathf.Abs(r.bounds.center.y-b.center.y) < .75f).ToArray();
            if (pieces.Length < 2) continue;
            Bounds whole = b;
            foreach (var r in pieces) whole.Encapsulate(r.bounds);
            bool longX = b.size.x >= b.size.z;
            Fit("painted_wooden_sofa",root,Ground(whole),new Vector3(longX ? whole.size.x : whole.size.z,whole.size.y,
                longX ? whole.size.z : whole.size.x),Quaternion.Euler(0,longX?180f:90f,0));
            seat.enabled = false;
            foreach (var r in pieces) r.enabled = false;
        }
        foreach (var planter in meshes.Where(r=>r.name is "Planter" or "Gate_Planter"))
        {
            Bounds b = planter.bounds;
            Fit("planter_box_01",root,Ground(b),b.size,Quaternion.identity);
            planter.enabled = false;
        }
        foreach (var entrance in meshes.Where(r=>r.name is "Office_EntranceDoor" or "T3_Entrance"))
            FitDoor(entrance);
        foreach (var building in meshes.Where(r=>r.name is "T3_Building" or "Office_Exterior"))
            Facade(root,building.bounds,building.name == "T3_Building");

        var dense = AssetDatabase.LoadAssetAtPath<GameObject>(Source+"/Broadleaf/DenseTree.fbx");
        if (dense)
        {
            var treeParts = dense.GetComponentsInChildren<MeshFilter>().ToDictionary(f=>f.name,f=>f.sharedMesh);
            int canopy = 0;
            foreach (var tree in All<LODGroup>(scene).Where(l=>l.name == "Small broadleaf tree"))
                foreach (var original in tree.GetComponentsInChildren<MeshFilter>())
                    if (treeParts.TryGetValue(original.name,out var detail))
                    {
                        original.sharedMesh = detail;
                        if (original.name.Contains("leaves",StringComparison.OrdinalIgnoreCase)) canopy++;
                    }
            Debug.Log($"[V19 canopy] dense leaf meshes={canopy}");
        }
        foreach (var rim in meshes.Where(r => r.name == "Precast tree surround")) rim.enabled = false;
        DressShepherd(scene);
    }

    private static void Facade(Transform root,Bounds b,bool t3)
    {
        var asset = Model("modular_urban_apartments_facade");
        var piece = asset.GetComponentsInChildren<MeshFilter>()
            .FirstOrDefault(f=>f.name.StartsWith("wall_window_centered_large_03", StringComparison.OrdinalIgnoreCase));
        int stories = t3 ? 3 : 2;
        float front = b.max.z+.04f;
        if (!t3) front = b.min.z-.04f;
        float outward = t3 ? 1f : -1f;
        for(int story=1; story<=stories; story++)
        {
            float level = b.min.y + story * (b.size.y/(stories+1f));
            Block(root,"Concrete facade stringcourse",new Vector3(b.center.x,level,front + outward*.05f),
                new Vector3(b.size.x,.11f,.18f),ivory);
            for (int bay = 0; bay < (t3 ? 6 : 4); bay++)
            {
                float x = b.min.x + (bay+1)*b.size.x/(t3?7f:5f);
                // Leave the primary entrance and raised floor signage clear.
                if (story == 1 && Mathf.Abs(x-b.center.x) < 2.4f) continue;
                if (piece)
                {
                    var detail = new GameObject("Cast stone window sill");
                    detail.transform.SetParent(root,false);
                    detail.AddComponent<MeshFilter>().sharedMesh = piece.sharedMesh;
                    var renderer = detail.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = MaterialSlots("modular_urban_apartments_facade",piece.GetComponent<MeshRenderer>().sharedMaterials);
                    FitTransform(detail,new Vector3(x,level+.12f,front+outward*.085f),
                        new Vector3(1.56f,1.10f,.16f),Quaternion.Euler(0,t3?0f:180f,0));
                }
            }
        }
    }

    private static void Interior(Scene scene,Transform root,MeshRenderer[] meshes,bool t3)
    {
        foreach (var r in meshes)
        {
            Bounds b = r.bounds;
            string name = r.name;
            if (name is "Entrance_DoorLeaf" or "CabinetDoor" or "Door_Mesh" || name == "Door" && b.size.y > 1.8f)
                FitDoor(r);
            if (name == "Elevator_ClosedDoor")
            {
                Fit("rollershutter_door",r.transform,Ground(b),new Vector3(b.size.x,b.size.y,Mathf.Max(.07f,b.size.z)),
                    r.transform.rotation);
                r.enabled = false;
            }
            if (name == "Elevator_CallButton_Unavailable" || name == "Elevator_CallPanel")
                FitControl(r,blue);
            if (name == "LAB_Breaker")
                FitControl(r,green);
            if (name is "LAB_Device_A" or "LAB_Device_B" or "LAB_Device_C")
                Equipment(r);
            if ((name == "Notice_Board" || name == "Office_BackWall") && b.size.y >= 1f)
            {
                Vector3 at = b.center;
                at.y = b.min.y - (name == "Notice_Board" ? .95f : -1.03f);
                if (b.size.x < b.size.z) at.x = b.max.x+.105f;
                else at.z = b.min.z-.11f;
                if (at.y > .35f)
                    Fit("korean_fire_extinguisher_01",root,at,new Vector3(.25f,.63f,.23f),Quaternion.identity);
            }
        }
        if (!t3) return;
        foreach (var hazard in All<T3Hazard>(scene))
            if (hazard.kind is T3Hazard.Kind.Laser or T3Hazard.Kind.SweepingLaser or T3Hazard.Kind.PulseLaser or T3Hazard.Kind.RotatingLaser)
                AddBeam(hazard);
        DetailThreats(scene);
        DetailStations(scene);
    }

    private static void FitDoor(MeshRenderer existing)
    {
        var parent = existing.transform;
        // The original leaf and its collider stay on the hinge. The new bevel, vision panel and trims follow that exact transform.
        BlockLocal(parent,"Pressed enamel leaf",Vector3.zero,new Vector3(.98f,.99f,1f),blue);
        foreach(float side in new[]{-1f,1f})
        {
            BlockLocal(parent,"Inset vision frame",new Vector3(0,.19f,side*.515f),new Vector3(.29f,.37f,.104f),black);
            BlockLocal(parent,"Wired glass insert",new Vector3(0,.19f,side*.569f),new Vector3(.242f,.327f,.035f),glass);
            BlockLocal(parent,"Satin kick plate",new Vector3(0,-.365f,side*.515f),new Vector3(.90f,.156f,.061f),steel);
            BlockLocal(parent,"Door push rail",new Vector3(0,-.016f,side*.536f),new Vector3(.76f,.034f,.075f),steel);
            foreach(float x in new[]{-.413f,.413f})
                BlockLocal(parent,"Press-formed edge",new Vector3(x,0,side*.511f),new Vector3(.023f,.92f,.072f),ivory);
        }
        existing.enabled = false;
    }

    private static void FitControl(MeshRenderer existing,Material shell)
    {
        Bounds b = existing.bounds;
        if (b.size.y < .10f) return;
        BlockLocal(existing.transform,"Radiused control housing",Vector3.zero,new Vector3(.99f,.99f,1f),shell);
        bool depthX = b.size.x < b.size.z;
        var face = depthX ? Vector3.right : Vector3.forward;
        Vector3 offset = face * -.53f;
        var bezel = depthX ? new Vector3(.10f,.74f,.71f) : new Vector3(.71f,.74f,.10f);
        BlockLocal(existing.transform,"Inset control face",offset,bezel,black);
        BlockLocal(existing.transform,"Status strip",offset * 1.15f + Vector3.up*.19f,
            depthX ? new Vector3(.06f,.075f,.47f) : new Vector3(.47f,.075f,.06f),signal);
        existing.enabled = false;
    }

    private static void Equipment(MeshRenderer old)
    {
        var t = old.transform;
        BlockLocal(t,"Powder-coated LAB chassis",Vector3.zero,new Vector3(.99f,.99f,1f),green);
        foreach(float face in new[]{-.51f,.51f})
        {
            BlockLocal(t,"Removable access panel",new Vector3(0,-.09f,face),new Vector3(.85f,.69f,.036f),black);
            for (int i=0;i<7;i++) BlockLocal(t,"Stamped vent",new Vector3(0,-.31f+i*.059f,face*1.035f),
                new Vector3(.67f,.019f,.023f),steel);
        }
        old.enabled = false;
    }

    private static void AddBeam(T3Hazard hazard)
    {
        if (!hazard.surface || !(hazard.surface is MeshRenderer) || !hazard.surface.TryGetComponent<MeshFilter>(out var mesh)) return;
        var bounds = mesh.sharedMesh.bounds;
        var world = Vector3.Scale(bounds.size,hazard.surface.transform.lossyScale);
        Vector3 axis = Mathf.Abs(world.x) >= Mathf.Abs(world.z) ? Vector3.right : Vector3.forward;
        var obj = new GameObject("Security light beam");
        obj.transform.SetParent(hazard.transform,false);
        var line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.View;
        line.positionCount = 2;
        line.widthMultiplier = .105f;
        line.sharedMaterial = laser;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        var view = obj.AddComponent<SecurityBeamVisual>();
        view.hazard = hazard;
        view.beam = line;
        var extent = Vector3.Scale(bounds.extents,axis);
        view.localFrom = bounds.center - extent;
        view.localTo = bounds.center + extent;
        line.SetPosition(0,hazard.surface.transform.TransformPoint(view.localFrom));
        line.SetPosition(1,hazard.surface.transform.TransformPoint(view.localTo));
        hazard.surface.enabled = false;
    }

    private static void DetailThreats(Scene scene)
    {
        foreach (var scanner in All<T3Scanner>(scene))
        {
            if (!scanner.mobile || !scanner.indicator) continue;
            var mount = new GameObject("Replaceable sensor gimbal").transform;
            mount.SetParent(scanner.transform,false);
            mount.position = scanner.indicator.bounds.center;
            BlockLocal(mount,"Gimbal machined body",new Vector3(0,-.05f,.02f),new Vector3(.23f,.135f,.17f),black);
            BlockLocal(mount,"Lens cap",new Vector3(0,-.052f,.11f),new Vector3(.084f,.078f,.031f),glass);
            foreach (float side in new[]{-1f,1f})
                BlockLocal(mount,"Gimbal pivot",new Vector3(side*.114f,-.039f,.018f),new Vector3(.025f,.079f,.076f),steel);
        }
        foreach (var robot in All<T3SecurityRobot>(scene))
        {
            var chassis = robot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t=>t.name.Contains("Khung robot"));
            if (!chassis) continue;
            var detail = new GameObject("Machined robot service face").transform;
            detail.SetParent(chassis,false);
            BlockLocal(detail,"Radiused inspection cover",new Vector3(0,.65f,.38f),new Vector3(.44f,.25f,.08f),steel);
            BlockLocal(detail,"Optics shroud",new Vector3(0,.67f,.425f),new Vector3(.26f,.14f,.037f),black);
            BlockLocal(detail,"Optics front glass",new Vector3(0,.67f,.45f),new Vector3(.173f,.085f,.020f),glass);
            for(int i=0;i<4;i++)
                BlockLocal(detail,"Service connector",new Vector3(-.15f+i*.10f,.51f,.424f),new Vector3(.065f,.045f,.032f),black);
        }
    }

    private static void DetailStations(Scene scene)
    {
        foreach (var expansion in All<T3Expansion>(scene))
        {
            if (expansion.gadgetModels == null || expansion.gadgetModels.Length < 4) continue;
            // Upgrade the world-display transceiver. Held sockets and item activation remain unchanged.
            var jammer = expansion.gadgetModels[2];
            var originals = jammer.GetComponentsInChildren<MeshRenderer>(true);
            if (originals.Length > 0)
            {
                Bounds b = BoundsOf(jammer);
                Fit("vintage_radio_transceiver",jammer.transform,Ground(b),b.size,jammer.transform.rotation);
                foreach (var old in originals) old.enabled = false;
            }
        }
        foreach (var station in All<T3Station>(scene))
        {
            if (station.role is not (T3Station.Role.Cameras or T3Station.Role.ServerButton or
                T3Station.Role.StairTerminal or T3Station.Role.Breaker)) continue;
            var mesh = station.GetComponentsInChildren<MeshRenderer>(true)
                .FirstOrDefault(r => r.enabled && r.bounds.size.y >= .12f && r.bounds.size.y <= .85f);
            if (mesh) FitControl(mesh,green);
        }
    }

    private static void DressOfficers(Scene scene)
    {
        foreach (var model in All<PatrolLocomotion>(scene))
        {
            if (!model.gameObject.activeInHierarchy || !model.actor || model.actor.IsDog || !model.rig || !model.rig.isHuman) continue;
            var chest = model.rig.GetBoneTransform(HumanBodyBones.UpperChest) ??
                model.rig.GetBoneTransform(HumanBodyBones.Chest);
            if (!chest) continue;
            var actor = model.actor.transform;
            var mount = new GameObject("Uniform radio and nameplate").transform;
            mount.SetParent(chest,false);
            mount.SetPositionAndRotation(chest.position + actor.forward*.15f + actor.right*.15f,actor.rotation);
            Vector3 scale = chest.lossyScale;
            mount.localScale = new Vector3(1f/scale.x,1f/scale.y,1f/scale.z);
            BlockLocal(mount,"Radio housing",Vector3.zero,new Vector3(.061f,.115f,.041f),black);
            BlockLocal(mount,"Radio clip",new Vector3(0,-.027f,-.025f),new Vector3(.028f,.079f,.014f),steel);
            BlockLocal(mount,"Flexible antenna",new Vector3(.022f,.092f,0),new Vector3(.012f,.085f,.012f),black);
            BlockLocal(mount,"Metal nameplate",new Vector3(-.27f,.038f,.014f),new Vector3(.091f,.023f,.011f),steel);
        }
    }

    private static void DressShepherd(Scene scene)
    {
        var old = All<PatrolLocomotion>(scene).Single(d=>d.gameObject.activeInHierarchy && d.actor && d.actor.IsDog);
        if (old.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("The dog visual unexpectedly owns colliders.");
        var dog = (GameObject)PrefabUtility.InstantiatePrefab(Model("Shepherd"),old.transform.parent);
        dog.name = "German Shepherd — original coat";
        dog.transform.SetLocalPositionAndRotation(old.transform.localPosition,old.transform.localRotation);
        dog.transform.localScale = old.transform.localScale;
        var skin = dog.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!skin || skin.sharedMesh.colors32.Length != skin.sharedMesh.vertexCount)
            throw new InvalidOperationException("German Shepherd vertex colours are missing.");
        var coat = MaterialAsset("Shepherd vertex coat",Shader.Find("HUS Escape/Chroma Coat"));
        coat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/WorldV18/GermanShepherd/fur.jpg"));
        var materials = skin.sharedMaterials;
        for(int i=0; i<materials.Length;i++)
        {
            string name = materials[i] ? materials[i].name : "";
            string part = name.Contains("Nose") || name.Contains("Pad") ? "Shepherd Nose" :
                name.Contains("Eye") ? "Shepherd Eyes" : name.Contains("Tongue") ? "Shepherd Tongue" :
                name.Contains("Claw") ? "Dog claw" : name.Contains("Teeth") ? "Dog teeth" : null;
            materials[i] = part == null ? coat : AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/V18/{part}.mat") ?? coat;
        }
        skin.sharedMaterials = materials;
        var rig = dog.GetComponent<Animator>();
        if (!rig) rig = dog.AddComponent<Animator>();
        if (!rig.avatar) rig.avatar=AssetDatabase.LoadAllAssetsAtPath(Source+"/Shepherd/Mesh.fbx").OfType<Avatar>().FirstOrDefault();
        rig.runtimeAnimatorController=old.rig.runtimeAnimatorController;
        rig.applyRootMotion=false;
        var visual=dog.AddComponent<PatrolLocomotion>();
        visual.actor=old.actor;
        visual.rig=rig;
        old.gameObject.SetActive(false);
        Debug.Log($"[V19 coat] vertex colours={skin.sharedMesh.colors32.Length} materials={materials.Length}");
    }

    private static GameObject Fit(string id,Transform parent,Vector3 ground,Vector3 size,Quaternion rotation)
    {
        var copy=(GameObject)PrefabUtility.InstantiatePrefab(Model(id),parent);
        copy.name="V19 " + id;
        foreach(var r in copy.GetComponentsInChildren<MeshRenderer>())
        {
            if(id == "rollershutter_door" && r.name.Contains("graffiti")) r.enabled=false;
            var mats=MaterialSlots(id,r.sharedMaterials);
            r.sharedMaterials=mats;
        }
        FitTransform(copy,ground,size,rotation);
        return copy;
    }

    private static void FitTransform(GameObject copy,Vector3 ground,Vector3 size,Quaternion rotation)
    {
        copy.transform.rotation=Quaternion.identity;
        Bounds b=BoundsOf(copy);
        copy.transform.localScale=Vector3.Scale(copy.transform.localScale,new Vector3(
            size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z)));
        copy.transform.rotation=rotation;
        copy.transform.position+=ground-Ground(BoundsOf(copy));
    }

    private static Vector3 Ground(Bounds b)=>new Vector3(b.center.x,b.min.y,b.center.z);

    private static Bounds BoundsOf(GameObject obj)
    {
        var renderers=obj.GetComponentsInChildren<Renderer>(true).Where(x=>x.enabled).ToArray();
        if(renderers.Length==0)throw new InvalidDataException("Empty model: "+obj.name);
        var size=renderers[0].bounds;
        foreach(var r in renderers.Skip(1))size.Encapsulate(r.bounds);
        return size;
    }

    private static GameObject Model(string id)=>AssetDatabase.LoadAssetAtPath<GameObject>(Source+"/"+id+"/Mesh.fbx") ??
        throw new InvalidDataException("Missing model "+id);
    private static Texture2D Texture(string path)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"/"+path);

    private static Material[] MaterialSlots(string id,Material[] source)
    {
        var result=new Material[source.Length];
        for(int i=0;i<result.Length;i++)
        {
            string stem=source[i] ? source[i].name.ToLowerInvariant().Replace(" (instance)","") : id;
            string file=Source+"/"+id+"/"+stem+"_diff_1k.jpg";
            if (!File.Exists(file))
            {
                string first=Directory.EnumerateFiles(Source+"/"+id,"*_diff_1k.jpg").OrderBy(x=>x.Length).First();
                stem=Path.GetFileName(first).Replace("_diff_1k.jpg","");
            }
            if (!modelSurfaces.TryGetValue(stem,out var mat))
            {
                mat=Solid(stem,Color.white,.43f);
                mat.SetTexture("_BaseMap",Texture(id+"/"+stem+"_diff_1k.jpg"));
                var normal=Texture(id+"/"+stem+"_nor_gl_1k.jpg");
                if(normal){mat.SetTexture("_BumpMap",normal);mat.SetFloat("_BumpScale",.75f);mat.EnableKeyword("_NORMALMAP");}
                var mask=Texture(id+"/"+stem+"_Mask.png");
                if(mask)
                {
                    mat.SetTexture("_MetallicGlossMap",mask);
                    mat.SetTexture("_OcclusionMap",mask);
                    mat.SetFloat("_OcclusionStrength",.75f);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                EditorUtility.SetDirty(mat);
                modelSurfaces.Add(stem,mat);
            }
            result[i]=mat;
        }
        return result;
    }

    private static Material Solid(string id,Color color,float smoothness,float metallic = 0f)
    {
        var mat=MaterialAsset(id,Shader.Find("Universal Render Pipeline/Lit"));
        mat.color=color;
        mat.SetFloat("_Smoothness",smoothness);
        mat.SetFloat("_Metallic",metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MaterialAsset(string id,Shader shader)
    {
        if(!shader)throw new InvalidDataException("No shader for "+id);
        string path=Output+"/"+id+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat)return mat;
        mat=new Material(shader){enableInstancing=true};
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    private static Transform BlockLocal(Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;obj.transform.localScale=size;
        obj.AddComponent<MeshFilter>().sharedMesh=casing;
        obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return obj.transform;
    }

    private static void Block(Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
        =>BlockLocal(parent,name,parent.InverseTransformPoint(pos),size,mat);

    private static Mesh ChamferedBox()
    {
        // Face ring and chamfer ring use shared corner positions, with separate UVs per face.
        const float c=.034f,h=.5f;
        Vector2[] uvRing={new(-h+c,-h),new(h-c,-h),new(h,-h+c),new(h,h-c),
            new(h-c,h),new(-h+c,h),new(-h,h-c),new(-h,-h+c)};
        var vertices=new List<Vector3>();
        var triangles=new List<int>();
        var uv=new List<Vector2>();
        for(int ring=0;ring<4;ring++)
        {
            float z=ring switch{0=>-h,1=>-h+c,2=>h-c,_=>h};
            float inset=ring==0 || ring==3 ? .925f : 1f;
            foreach(var point in uvRing)
            {
                var v=point*inset;
                vertices.Add(new Vector3(v.x,v.y,z));
                uv.Add(v+Vector2.one*.5f);
            }
        }
        for(int side=0;side<8;side++)
        {
            int next=(side+1)%8;
            for(int r=0;r<3;r++)
            {
                int a=r*8+side,b=r*8+next,d=(r+1)*8+side,e=(r+1)*8+next;
                triangles.AddRange(new[]{a,b,d,d,b,e});
            }
        }
        for(int i=1;i<7;i++)triangles.AddRange(new[]{0,i+1,i,24,24+i,25+i});
        var mesh=new Mesh{name="Chamfered construction casing"};
        mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
        return mesh;
    }

    private static IEnumerable<T> All<T>(Scene s) where T:Component=>
        s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));

    private static string[] ColliderSignatures(Scene s)=>All<Collider>(s)
        .Select(c=>$"{c.GetEntityId()}:{c.gameObject.activeInHierarchy}:{EditorJsonUtility.ToJson(c)}")
        .OrderBy(x=>x,StringComparer.Ordinal).ToArray();
}
