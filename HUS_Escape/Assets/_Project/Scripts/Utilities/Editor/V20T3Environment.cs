using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V20T3Environment
{
    private const string ScenePath = "Assets/_Project/Scenes/Floor01_Prototype.unity";
    private const string Sources = "Assets/ThirdParty/WorldV20";
    private const string Output = "Assets/_Project/Materials/V20";
    private const string RootName = "V20 • T3 Ground Floor";
    private static readonly Dictionary<string, Material> modelMaterials = new();
    private static Mesh profile;
    private static Material enamel, metal, trim, wall, glass, board, finish, emission;
    private static Transform art;

    public static void AuthorAndBuild()
    {
        if (!Environment.GetCommandLineArgs().Contains("-hus-v19-build-only"))
            throw new InvalidOperationException("Pass -hus-v19-build-only to reuse the Windows build pipeline without reauthoring V19.");
        Author();
        V19WorldArt.Run();
    }

    public static void RefreshFinishingPass()
    {
        if (!Environment.GetCommandLineArgs().Contains("-hus-v19-build-only"))
            throw new InvalidOperationException("The finishing pass must not reauthor V19.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var originalColliders = ColliderSignatures();
        Finish(scene);
        SaveScene(scene, originalColliders);
        V19WorldArt.Run();
    }

    public static void Author()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (scene.GetRootGameObjects().Any(root => root.name == RootName))
            throw new InvalidOperationException("V20 dressing is already present.");
        var originalColliders = ColliderSignatures();
        if (!AssetDatabase.IsValidFolder(Output))
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "V20");
        PrepareMaterials();
        var room = Find(scene, "A101_Classroom");
        var structure = Find(scene, "Room_A101");
        var corridor = Find(scene, "Main_Corridor_14m_Wide");
        var furnishings = Find(scene, "Corridor_Furnishings");
        art = new GameObject(RootName).transform;
        DressCorridor(corridor, furnishings);
        DressClassroom(scene, room, structure);
        Finish(scene);
        SaveScene(scene, originalColliders);
    }

    private static void SaveScene(Scene scene, string[] originalColliders)
    {
        if (!originalColliders.SequenceEqual(ColliderSignatures()))
            throw new InvalidOperationException("The V20 visual pass changed existing collision geometry.");
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Floor01 could not be saved.");
        Debug.Log($"[V20 art] Saved Floor01 with {originalColliders.Length} unchanged colliders.");
    }

    private static void Finish(Scene scene)
    {
        var earlierDressing = Find(scene, "V18 Environment Art");
        foreach (Transform part in earlierDressing)
        {
            var p = part.position;
            if (p.x < 10f || p.x > 23f || p.z < 10f || p.z > 24f) continue;
            if (part.name is "Enclosed fluorescent luminaire" or "Ceiling fan motor" or "Fan blade"
                or "Fan downrod" or "Projector optical housing" or "Notebooks and loose forms")
                foreach (var renderer in part.GetComponentsInChildren<Renderer>())
                    renderer.enabled = false;
        }
        foreach (var note in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>())
                     .Where(t => t.name == "Pinned sheet" && t.position.z > 10f && t.position.z < 10.3f && t.position.x < 20f))
        {
            var p = note.position;
            bool left = p.x < 16f || (p.x > 17f && p.x < 18f);
            note.position = new Vector3(left ? 21.18f : 22.12f,
                p.x < 17f ? 3.05f : 2.39f, p.z);
        }
    }

    private static string[] ColliderSignatures() => Object.FindObjectsByType<Collider>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Select(c => GlobalObjectId.GetGlobalObjectIdSlow(c) + EditorJsonUtility.ToJson(c) + c.transform.localToWorldMatrix)
        .OrderBy(value => value, StringComparer.Ordinal).ToArray();

    private static Transform Find(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
        .Single(t => t.name == name);

    private static void PrepareMaterials()
    {
        var plaster = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Ivory wall plaster 7x2.mat");
        if (!plaster) throw new InvalidOperationException("Existing PBR plaster is required.");
        wall = SaveMaterial("Painted wall dado", new Material(plaster) { color = new Color(.39f, .52f, .48f) });
        enamel = Lit("Window enamel", new Color(.17f, .20f, .19f), .34f, .42f);
        metal = Lit("Brushed aluminum hardware", new Color(.45f, .43f, .38f), .48f, .76f);
        trim = Lit("Stone skirting", new Color(.23f, .25f, .22f), .28f);
        glass = Lit("Dark glazing", new Color(.085f, .14f, .16f), .84f, .28f);
        board = Lit("Classroom chalkboard", new Color(.072f, .123f, .104f), .22f);
        finish = Lit("Projector housing", new Color(.48f, .47f, .43f), .35f);
        emission = Lit("Fluorescent tube", new Color(.82f, .86f, .76f), .36f);
        emission.SetColor("_EmissionColor", new Color(1.35f, 1.33f, .99f));
        emission.EnableKeyword("_EMISSION");
        profile = AssetDatabase.LoadAssetAtPath<Mesh>($"{Output}/Chamfered profile.asset");
        if (!profile)
        {
            profile = NewProfile();
            AssetDatabase.CreateAsset(profile, $"{Output}/Chamfered profile.asset");
        }
    }

    private static Material Lit(string name, Color color, float smoothness, float metallic = 0)
    {
        var value = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        value.SetFloat("_Smoothness", smoothness);
        value.SetFloat("_Metallic", metallic);
        return SaveMaterial(name, value);
    }

    private static Material SaveMaterial(string name, Material value)
    {
        string path = $"{Output}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing)
        {
            Object.DestroyImmediate(value);
            return existing;
        }
        value.enableInstancing = true;
        AssetDatabase.CreateAsset(value, path);
        return value;
    }

    private static void DressCorridor(Transform corridor, Transform furnishings)
    {
        foreach (Transform original in corridor)
        {
            if (!(original.name.Contains("Wall") || original.name == "Corridor_East_Solid")) continue;
            if (!original.TryGetComponent<MeshRenderer>(out var surface)) continue;
            var bounds = surface.bounds;
            if (bounds.size.x > bounds.size.z) continue;
            var inside = new Vector3(bounds.center.x < 0 ? bounds.max.x + .012f : bounds.min.x - .012f,
                .54f, bounds.center.z);
            TrimWall(art, inside, bounds.size.z, false);
        }

        var dark = new Color(.37f, .40f, .38f);
        for (int z = 3; z <= 59; z += 7)
        {
            Profile(art, "Wall column casing", new Vector3(-6.91f, 2.70f, z),
                new Vector3(.16f, 5.38f, .34f), trim);
            Profile(art, "Conduit clip", new Vector3(-6.90f, 4.48f, z),
                new Vector3(.17f, .11f, .045f), metal);
        }
        Profile(art, "Surface-mounted wiring raceway", new Vector3(-6.94f, 4.48f, 31),
            new Vector3(.075f, .075f, 61.5f), enamel);

        foreach (Transform marker in furnishings.Cast<Transform>().ToArray())
        {
            var p = marker.position;
            if (marker.name == "Hall_Light")
            {
                DisableRenderer(marker);
                Place("caged_hanging_light", art, p + Vector3.down * .12f, new Vector3(1.88f, .38f, .5f));
                Profile(art, "Fluorescent diffuser", p + Vector3.down * .303f, new Vector3(1.43f, .04f, .13f), emission);
            }
            if (marker.name == "Notice_Board")
            {
                Frame(art, new Vector3(marker.position.x + .082f, marker.position.y, marker.position.z),
                    3.22f, 1.63f, Quaternion.Euler(0, 90, 0), metal, .035f);
            }
            if (marker.name == "Bench_Seat")
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV19/painted_wooden_sofa/Mesh.fbx");
                var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/painted_wooden_sofa.mat");
                Place(model, mat, art, "Slatted hallway bench", new Vector3(-5.85f, .73f, p.z),
                    new Vector3(2.93f, 1.46f, .94f), Quaternion.Euler(0,-90,0));
                foreach (Transform piece in furnishings)
                    if (piece.name.StartsWith("Bench_", StringComparison.Ordinal) && Mathf.Abs(piece.position.z - p.z) < .01f)
                        DisableRenderer(piece);
            }
        }
        for (int z = 8; z <= 56; z += 12)
            Fill(art, new Vector3(-2.4f, 2.7f, z), dark, 15, 7f);
    }

    private static void DressClassroom(Scene scene, Transform room, Transform structure)
    {
        foreach (var hardware in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshFilter>(true))
                     .Where(part => part.name == "A101_Handle" || part.name == "A101_Handle_Plate"))
        {
            if (hardware.sharedMesh && hardware.sharedMesh.name == "Cube")
            {
                hardware.sharedMesh = profile;
                hardware.GetComponent<MeshRenderer>().sharedMaterial = metal;
            }
        }
        foreach (Transform original in structure)
        {
            if (original.name.StartsWith("A101_Frame", StringComparison.Ordinal))
            {
                var b = original.GetComponent<MeshRenderer>().bounds;
                DisableRenderer(original);
                Profile(art, "Folded steel door frame", b.center, b.size, enamel);
                if (original.name.EndsWith("Jamb", StringComparison.Ordinal))
                    Profile(art, "Jamb stop", b.center + new Vector3(-.124f, 0, 0),
                        new Vector3(.035f, b.size.y, .08f), metal);
            }
            if (original.name.StartsWith("A101_Side_Wall", StringComparison.Ordinal))
            {
                var b = original.GetComponent<MeshRenderer>().bounds;
                float face = b.center.z < 17 ? b.max.z + .012f : b.min.z - .012f;
                TrimWall(art, new Vector3(b.center.x,.54f,face),b.size.x-.36f,true);
            }
        }

        foreach (Transform part in room.Cast<Transform>().ToArray())
        {
            var pos = part.position;
            switch (part.name)
            {
                case "Window_Frame":
                    DisableRenderer(part);
                    Profile(art, "Glazed window", new Vector3(22.86f, pos.y, pos.z),
                        new Vector3(.024f, 1.89f, 3.17f), glass);
                    Frame(art, new Vector3(22.82f, pos.y, pos.z), 3.3f, 2f,
                        Quaternion.Euler(0,-90,0), metal, .055f);
                    Profile(art, "Sliding sash", new Vector3(22.76f, pos.y, pos.z),
                        new Vector3(.065f,1.92f,.067f), metal);
                    Profile(art, "Window sill", new Vector3(22.75f,pos.y-1.03f,pos.z),
                        new Vector3(.27f,.065f,3.4f), trim);
                    Profile(art, "Inset lock", new Vector3(22.72f,pos.y-.12f,pos.z+.09f),
                        new Vector3(.077f,.13f,.045f), metal);
                    break;
                case "Window_Glass_Prototype":
                case "Window_Mullion":
                case "Light_Diffuser":
                    DisableRenderer(part);
                    break;
                case "Notebook":
                case "Teacher_Books":
                    DisableRenderer(part);
                    Place("binder_notebook", art, pos, new Vector3(.29f,.026f,.37f),
                        Quaternion.Euler(0, Mathf.Repeat(pos.x * 73 + pos.z * 19, 36) - 18, 0));
                    break;
                case "Ceiling_Fixture":
                    DisableRenderer(part);
                    Place("caged_hanging_light", art, pos + Vector3.down * .13f, new Vector3(1.74f,.35f,.42f));
                    Profile(art, "Fluorescent diffuser", pos + Vector3.down * .305f, new Vector3(1.38f,.035f,.11f), emission);
                    break;
                case "Writing_Board":
                    var bounds = part.GetComponent<MeshRenderer>().bounds;
                    DisableRenderer(part);
                    Profile(art, "Chalkboard",bounds.center,bounds.size,board);
                    Frame(art, bounds.center + new Vector3(0,0,.041f),bounds.size.x,bounds.size.y,
                        Quaternion.identity,metal,.042f);
                    break;
            }
        }

        Place("ceiling_fan", art, new Vector3(16f,5.12f,16.8f), new Vector3(2.35f,.34f,2.35f));
        Place("ceiling_fan", art, new Vector3(16f,5.12f,22f), new Vector3(2.35f,.34f,2.35f),
            Quaternion.Euler(0,38,0));
        Place("wall_clock", art, new Vector3(17.5f,3.73f,10.08f), new Vector3(.39f,.39f,.067f),
            Quaternion.Euler(0,180,0));
        PlaceElectricalDetails();
        var projector = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Single(t => t.name == "Ceiling projector" && t.position.z < 24);
        DisableRenderer(projector);
        var anchor = projector.position;
        Profile(art, "Projector case", anchor, new Vector3(.55f,.14f,.35f),finish);
        Profile(art, "Projector bracket", anchor + new Vector3(0,.15f,0), new Vector3(.095f,.26f,.075f),enamel);
        Profile(art, "Projector lens barrel", anchor + new Vector3(.13f,0,-.174f), new Vector3(.15f,.11f,.065f),enamel);
        Profile(art, "Recessed optic", anchor + new Vector3(.13f,0,-.205f), new Vector3(.102f,.074f,.015f),glass);
        for (int i=0;i<7;i++)
            Profile(art,"Projector vents",anchor + new Vector3(-.24f+i*.038f,-.012f,-.174f),
                new Vector3(.013f,.074f,.012f),enamel);
        Fill(art, new Vector3(17,3.1f,15f), new Color(.58f,.66f,.64f), 30, 9f);
        Fill(art, new Vector3(21.6f,2.4f,20.2f), new Color(.42f,.55f,.65f), 18, 6f);
        var reflection = new GameObject("A101 interior reflection").AddComponent<ReflectionProbe>();
        reflection.transform.SetParent(art, false);
        reflection.transform.position = new Vector3(15,2.72f,17);
        reflection.size = new Vector3(15.8f,5.35f,13.8f);
        reflection.boxProjection = true;
        reflection.resolution = 128;
        reflection.intensity = .55f;
        reflection.mode = ReflectionProbeMode.Realtime;
        reflection.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        reflection.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
    }

    private static void PlaceElectricalDetails()
    {
        const string id = "modular_electric_cables";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Sources}/{id}/Mesh.fbx");
        var material = ModelMaterial(id);
        var segments = prefab.GetComponentsInChildren<MeshFilter>();
        var junction = segments.FirstOrDefault(part => part.name.Contains("junction", StringComparison.OrdinalIgnoreCase))
            ?? segments.FirstOrDefault(part => part.name.Contains("box", StringComparison.OrdinalIgnoreCase));
        if (!junction) return;
        var instance = new GameObject("Wall junction box");
        instance.transform.SetParent(art, false);
        instance.AddComponent<MeshFilter>().sharedMesh = junction.sharedMesh;
        var renderer = instance.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = Enumerable.Repeat(material, junction.sharedMesh.subMeshCount).ToArray();
        Fit(instance, new Vector3(21,3.75f,10.16f),new Vector3(.31f,.31f,.16f),Quaternion.identity);
        Profile(art, "Exposed electrical conduit", new Vector3(21,4.62f,10.09f),new Vector3(.037f,1.45f,.039f),metal);
    }

    private static void DisableRenderer(Transform target)
    {
        if (target.TryGetComponent<MeshRenderer>(out var renderer)) renderer.enabled = false;
    }

    private static void TrimWall(Transform parent, Vector3 center, float length, bool acrossX)
    {
        Profile(parent,"Wainscot",center,acrossX ? new Vector3(length,1.06f,.025f) : new Vector3(.025f,1.06f,length),wall);
        Profile(parent,"Terrazzo skirting",new Vector3(center.x,.067f,center.z),
            acrossX ? new Vector3(length,.13f,.042f) : new Vector3(.042f,.13f,length),trim);
        Profile(parent,"Capped edge",new Vector3(center.x,1.071f,center.z),
            acrossX ? new Vector3(length,.034f,.038f) : new Vector3(.038f,.034f,length),trim);
    }

    private static void Frame(Transform parent, Vector3 center, float width, float height, Quaternion facing, Material material, float edge)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Profile(parent,"Frame horizontal",center + facing * new Vector3(0,side*(height-edge)*.5f,0),
                new Vector3(width,edge,.072f),material,facing);
            Profile(parent,"Frame stile",center + facing * new Vector3(side*(width-edge)*.5f,0,0),
                new Vector3(edge,height-2*edge,.072f),material,facing);
        }
    }

    private static void Fill(Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        var obj = new GameObject("Indirect light approximation");
        obj.transform.SetParent(parent,false);
        obj.transform.position = position;
        var light = obj.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = intensity;
        light.range = range;
        light.color = color;
        light.shadows = LightShadows.None;
    }

    private static void Place(string id, Transform parent, Vector3 center, Vector3 size, Quaternion rotation = default)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Sources}/{id}/Mesh.fbx");
        Place(source,ModelMaterial(id),parent,id,center,size,rotation == default ? Quaternion.identity : rotation);
    }

    private static Material ModelMaterial(string id)
    {
        if (modelMaterials.TryGetValue(id, out var material)) return material;
        string folder = $"{Sources}/{id}";
        material = Lit(id,Color.white,.35f,.14f);
        Texture2D Load(string pattern)
        {
            string file = Directory.EnumerateFiles(folder,pattern)
                .OrderByDescending(path => id == "modular_electric_cables" && path.Contains("_boxes_"))
                .FirstOrDefault();
            return file == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\','/'));
        }
        var color = Load("*_diff_1k.*");
        if (!color) throw new IOException($"Missing color map for {id}");
        material.SetTexture("_BaseMap",color);
        var normal = Load("*_nor_gl_1k.*");
        if (normal)
        {
            var path = AssetDatabase.GetAssetPath(normal);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetFloat("_BumpScale",.7f);
            material.EnableKeyword("_NORMALMAP");
        }
        var mask = Load("Surface.png");
        if (mask)
        {
            string path = AssetDatabase.GetAssetPath(mask);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
                mask = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            material.SetTexture("_MetallicGlossMap",mask);
            material.SetTexture("_OcclusionMap",mask);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness",.72f);
        }
        modelMaterials.Add(id,material);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Place(GameObject prefab, Material material, Transform parent, string name,
        Vector3 center, Vector3 size, Quaternion rotation)
    {
        if (!prefab || !material) throw new IOException($"Missing mesh or material for {name}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
        instance.name = name;
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();
        Fit(instance,center,size,rotation);
    }

    private static void Fit(GameObject instance, Vector3 center, Vector3 size, Quaternion rotation)
    {
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        Bounds BoundsOf()
        {
            if (renderers.Length == 0) throw new IOException($"No mesh renderer on {instance.name}");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        var bounds = BoundsOf();
        if (Mathf.Min(bounds.size.x,bounds.size.y,bounds.size.z) < .00001f)
            throw new IOException($"Invalid mesh extents on {instance.name}");
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale,
            new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z));
        instance.transform.rotation = rotation;
        instance.transform.position += center - BoundsOf().center;
    }

    private static void Profile(Transform parent, string name, Vector3 center, Vector3 size,
        Material material, Quaternion rotation = default)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.transform.SetPositionAndRotation(center,rotation == default ? Quaternion.identity : rotation);
        obj.transform.localScale = size;
        obj.AddComponent<MeshFilter>().sharedMesh = profile;
        obj.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh NewProfile()
    {
        var points = new[] {new Vector2(-.44f,-.5f), new Vector2(.44f,-.5f), new Vector2(.5f,-.44f),
            new Vector2(.5f,.44f), new Vector2(.44f,.5f), new Vector2(-.44f,.5f),
            new Vector2(-.5f,.44f), new Vector2(-.5f,-.44f)};
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        for (int i=0;i<points.Length;i++)
        {
            var a=points[i]; var b=points[(i+1)%points.Length]; int ix=vertices.Count;
            vertices.Add(new Vector3(a.x,a.y,-.5f)); vertices.Add(new Vector3(b.x,b.y,-.5f));
            vertices.Add(new Vector3(a.x,a.y,.5f)); vertices.Add(new Vector3(b.x,b.y,.5f));
            uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});
            triangles.AddRange(new[]{ix,ix+1,ix+2,ix+1,ix+3,ix+2});
        }
        for (int side=-1;side<=1;side+=2)
        {
            int start=vertices.Count;
            foreach (var point in points)
            {
                vertices.Add(new Vector3(point.x,point.y,.5f*side));
                uv.Add(point+Vector2.one*.5f);
            }
            for (int i=1;i<points.Length-1;i++)
            {
                triangles.Add(start);
                triangles.Add(start+(side>0?i:i+1));
                triangles.Add(start+(side>0?i+1:i));
            }
        }
        var mesh = new Mesh {name="Chamfered architectural profile"};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }
}
