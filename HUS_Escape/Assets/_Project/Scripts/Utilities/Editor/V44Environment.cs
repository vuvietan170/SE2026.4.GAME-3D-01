using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string Art44 = "Assets/_Project/Art/V44";
    private const string Root44 = "V44 university fit-out";
    private static readonly Dictionary<string, Surface44[]> Imported44 = new();

    [Serializable] private sealed class Import44
    {
        public Model44[] models;
        public Surface44[] surfaces;
    }
    [Serializable] private sealed class Model44
    {
        public string id;
        public Surface44[] materials;
    }
    [Serializable] private sealed class Surface44
    {
        public string name, color, normal, mask, ao;
    }

    public static void Author44()
    {
        foreach (var path in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
        {
            var name=Path.GetFileNameWithoutExtension(path);
            Finishes43[name]=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
        }
        ImportSurfaces44();
        V22T3Environment.LoadPrefabs();
        foreach (string area in new[] {"Campus", "Floor01", "TrainingOffice"})
        {
            Scene scene = Open(area);
            var before = Snapshot(scene);
            if (scene.GetRootGameObjects().Any(g => g.name == Root44))
                throw new InvalidOperationException($"V44 already applied to {area}. Finish changes on the existing scene.");
            var root = new GameObject(Root44).transform;
            if (area == "Campus") Campus44(scene, root);
            else if (area == "Floor01") Teaching44(scene, root);
            else Registry44(scene, root);

            if (!before.SequenceEqual(Snapshot(scene)))
                throw new InvalidDataException($"V44 changed an existing collider, door, station or patrol in {area}.");
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V44 author] {area} authored. {before.Length} gameplay bindings unchanged.");
        }
        AssetDatabase.SaveAssets();
    }

    private static void ImportSurfaces44()
    {
        var manifest = JsonUtility.FromJson<Import44>(File.ReadAllText(Art44 + "/ImportManifest.json"));
        foreach (var entry in manifest.models) Imported44[entry.id] = entry.materials;
        foreach (var path in Directory.GetFiles(Art44 + "/Maps", "*.*", SearchOption.AllDirectories))
        {
            string asset = path.Replace('\\', '/');
            if (AssetImporter.GetAtPath(asset) is not TextureImporter texture) continue;
            bool normal = asset.Contains("_nor_gl_") || asset.Contains("_NormalGL.");
            texture.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            texture.sRGBTexture = !normal && !asset.EndsWith("_Mask.png") && !asset.EndsWith("_AO.png") &&
                !asset.EndsWith("MetalSmooth.png") && !asset.Contains("_AmbientOcclusion.");
            texture.maxTextureSize = 1024;
            texture.mipmapEnabled = true;
            texture.anisoLevel = 4;
            texture.SaveAndReimport();
        }
        foreach (var surface in manifest.surfaces)
        {
            Color tint = surface.name switch
            {
                "Asphalt012" => new Color(.72f, .75f, .74f),
                "Grass001" => new Color(.66f, .75f, .56f),
                "Metal032" => new Color(.728f, .757f, .74f),
                _ => new Color(.80f, .78f, .71f)
            };
            Finishes43[surface.name] = Material44(surface, surface.name, tint);
        }
        var tileSource = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V7/Worn terrazzo tiled 1x1.mat");
        if (!tileSource) throw new FileNotFoundException("Existing terrazzo");
        Finishes43["v44floor"] = Tone44("school-terrazzo", tileSource, new Color(.73f,.705f,.65f), .24f);
        Finishes43["v44trim"] = Tone44("traffic-green", Finishes43["Plaster001"], new Color(.285f,.413f,.359f), .31f);
        Finishes43["v44blue"] = Tone44("security-blue", Finishes43["Plaster001"], new Color(.29f,.365f,.415f), .25f);
        Finishes43["v44warning"] = Tone44("maintenance-amber", Finishes43["paint"], new Color(.58f,.386f,.126f), .22f);
    }

    private static Material Tone44(string name, Material template, Color color, float smoothness)
    {
        var path = Art44 + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) { material = new Material(template); AssetDatabase.CreateAsset(material,path); }
        material.color = color;
        material.SetFloat("_Smoothness", smoothness);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Material44(Surface44 src, string name, Color tint)
    {
        string path = Art44 + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = tint;
        mat.enableInstancing = true;
        SetMap44(mat,"_BaseMap",src.color);
        if (SetMap44(mat,"_BumpMap",src.normal))
        {
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_BumpScale", .64f);
        }
        if (SetMap44(mat,"_MetallicGlossMap",src.mask)) mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        if (SetMap44(mat,"_OcclusionMap",src.ao))
        {
            mat.EnableKeyword("_OCCLUSIONMAP");
            mat.SetFloat("_OcclusionStrength",.62f);
        }
        mat.SetFloat("_Smoothness", .68f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static bool SetMap44(Material mat, string property, string path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Art44 + "/" + path);
        if (!map) throw new FileNotFoundException(path);
        mat.SetTexture(property,map);
        return true;
    }

    private static GameObject Prop44(Transform root, string id, string name, Vector3 center, Vector3 size,
        float yaw = 0, string finish = null)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art44 + "/Models/" + id + ".fbx");
        if (!model) throw new FileNotFoundException(id);
        var instance = V22T3Environment.Mount(model, root, name, center,size,Quaternion.Euler(0,yaw,0));
        FinishVisual(instance);
        if (finish != null) Coat40(instance,Finishes43[finish]);
        else if (Imported44.TryGetValue(id,out var surfaces))
        {
            foreach (var render in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                render.sharedMaterials = render.sharedMaterials.Select(mat =>
                {
                    var surface = mat ? surfaces.FirstOrDefault(x => mat.name == x.name ||
                        mat.name.StartsWith(x.name + ".",StringComparison.Ordinal)) : null;
                    surface ??= surfaces[0];
                    return Material44(surface, id + "-" + surface.name, Color.white);
                }).ToArray();
            }
        }
        return instance;
    }

    private static BlockMesh43 Fabric44(Transform root,string name,string key)
        => new BlockMesh43(root,name,"V44-" + key,Art44);

    private static void Sign44(Transform root, string id, string words, Vector3 point, float yaw, float width = 1.6f, float height = .34f)
        => PanelSign43(root,"V44-" + id,words,point,Quaternion.Euler(0,yaw,0),width,height,Art44);

    private static void RefreshFloor44(Scene scene)
    {
        int changed = 0;
        foreach (var render in All<MeshRenderer>(scene))
        {
            var b = render.bounds;
            if (!render.enabled || !render.gameObject.activeInHierarchy || b.size.x * b.size.z < 5 ||
                b.size.y > .40f || b.center.y > 12.2f || b.center.y < -.25f) continue;
            string key = render.name + " " + render.transform.parent?.name;
            bool namedFloor = key.Contains("Floor",StringComparison.OrdinalIgnoreCase) ||
                key.Contains("vinyl",StringComparison.OrdinalIgnoreCase) ||
                key.Contains("flooring",StringComparison.OrdinalIgnoreCase) ||
                key.Contains("terrazzo",StringComparison.OrdinalIgnoreCase);
            var materials = render.sharedMaterials;
            bool swapped = false;
            for (int i=0; i<materials.Length; i++)
            {
                var original = materials[i];
                if (!original) continue;
                string n = original.name.ToLowerInvariant();
                if (!(namedFloor || n.Contains("checker") || n.Contains("terrazzo") || n.Contains("floor tile"))) continue;
                if (n.Contains("rubber") || n.Contains("carpet") || n.Contains("tactile")) continue;
                materials[i] = Finishes43["v44floor"];
                swapped = true;
            }
            if (swapped)
            {
                render.sharedMaterials = materials;
                changed++;
            }
        }
        Debug.Log($"[V44 author] {scene.name} school floor renderers reconciled: {changed}.");
    }

    private static void Teaching44(Scene scene, Transform root)
    {
        RefreshFloor44(scene);
        var hall = Group(root,"T1 · sảnh giảng đường và trục lưu thông");
        for (int i=0;i<7;i++)
        {
            float z = 5.1f+8.35f*i;
            var bay = Fabric44(hall,$"Dầm, nẹp và trần dẫn hướng {i+1}","T1-bay"+i);
            for (int side=-1;side<=1;side+=2)
            {
                float x = side*6.70f;
                bay.Panel("v44trim",new Vector3(x,.096f,z),new Vector3(.16f,.19f,6.39f));
                bay.Panel("Plaster001",new Vector3(side*6.75f,2.63f,z),new Vector3(.14f,.25f,6.39f));
                bay.Panel("Metal032",new Vector3(side*6.50f,3.22f,z),new Vector3(.09f,.09f,6.39f));
                Prop44(hall,"SM_Pillar_3m","Trụ ốp chân tường",new Vector3(x,1.48f,z-2.85f),
                    new Vector3(.24f,2.96f,.31f),0,"Plaster001");
            }
            bay.Panel("Plaster001",new Vector3(0,3.76f,z+2.7f),new Vector3(12.4f,.18f,.40f));
            bay.Panel("v44blue",new Vector3(0,3.66f,z+2.7f),new Vector3(11.2f,.045f,.28f));
            bay.Finish();
            if(i is 0 or 3 or 5)
                Prop44(hall,"security_camera_01","Camera quan sát hành lang",new Vector3(-6.53f,2.98f,z+.4f),
                    new Vector3(.19f,.31f,.52f),90);
            if (i is 1 or 4)
                Prop44(hall,"korean_fire_extinguisher_01","Bình chữa cháy",new Vector3(-6.57f,.49f,z),
                    new Vector3(.29f,.66f,.29f),90);
        }
        Sign44(hall,"Directory","TÒA T3  ·  GIẢNG ĐƯỜNG\nA101 — A102 — PHÒNG MÁY",new Vector3(-6.57f,1.73f,10.18f),-90,1.65f,.53f);

        Classroom44(root,"A101",17f,false);
        Classroom44(root,"A102",35f,true);
        Lab44(scene,root);
        Operations44(root,false);
        Operations44(root,true);
        Stairs44(scene,root);

        var film = All<MidnightCinematic>(scene).Single();
        var campusDress = AssetDatabase.LoadAssetAtPath<GameObject>(Art44 + "/Campus fit-out.prefab");
        if(!campusDress || !film.campusSet) throw new InvalidDataException("Opening campus fit-out binding.");
        var shared = (GameObject)PrefabUtility.InstantiatePrefab(campusDress,film.campusSet);
        shared.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        film.campusCamera.position += new Vector3(1.55f,.55f,-.76f);
        film.campusLook.position += new Vector3(.32f,-.46f,2.3f);
        AttachFoley44(scene,root,("A102 • tiếng ghế",new Vector3(14.1f,.68f,36.9f),"ChairConcrete",3.5f),
            ("Tầng 2 • radio phòng trực",new Vector3(-26.7f,6.58f,67.8f),"RadioTail",3.8f),
            ("Tầng 3 • ngăn dụng cụ",new Vector3(-39.2f,11.67f,96.4f),"slide-open",4.3f));
    }

    private static void Classroom44(Transform parent,string room,float z,bool disturbed)
    {
        var root = Group(parent,room+" · bục giảng, rèm và nội quy");
        for (int i=0;i<2;i++)
            Prop44(root,"ceiling_fan","Quạt trần",new Vector3(13.18f+5.28f*i,3.55f,z+.31f),
                new Vector3(1.32f,.43f,1.32f),disturbed ? 28 : -7);
        var furniture = Fabric44(root,"Bục và lớp hoàn thiện phòng","Classroom"+room);
        furniture.Panel("cane",new Vector3(16.94f,.056f,z-5.72f),new Vector3(7.24f,.110f,1.62f));
        furniture.Panel("v44blue",new Vector3(16.94f,.095f,z-4.925f),new Vector3(7.22f,.028f,.043f));
        for(int i=0;i<5;i++)
        {
            float at=z-4.64f+i*2.3f;
            furniture.Panel("Metal032",new Vector3(22.54f,3.11f,at),new Vector3(.21f,.061f,1.78f));
            furniture.Panel("Plaster001",new Vector3(22.70f,1.17f,at),new Vector3(.37f,.075f,1.81f));
            int folds=disturbed && i==3?12:5;
            for(int f=0;f<folds;f++)
                furniture.Panel(disturbed?"navy":"darkgreen",new Vector3(22.48f+Mathf.Sin(f*1.7f)*.045f,2.26f,at-.83f+f*.091f),
                    new Vector3(.08f,1.62f,.104f),.033f);
        }
        furniture.Finish();
        SchoolMesh43("TeacherDesk",root,"Bàn giảng viên trên bục",new Vector3(13.0f,.51f,z-5.66f),new Vector3(1.54f,.79f,.65f),NoTurn43);
        SchoolMesh43("Binder",root,"Sổ điểm trên bàn",new Vector3(13.18f,.929f,z-5.61f),new Vector3(.22f,.031f,.28f),Quaternion.Euler(0,-12,0));
        Sign44(root,"Notice"+room,disturbed ? "A102 · PHÒNG THẢO LUẬN\nLỊCH ĐĂNG KÝ NHÓM" : "A101 · GIẢNG ĐƯỜNG\nVUI LÒNG TẮT ĐÈN KHI RA",
            new Vector3(22.71f,1.67f,z-5.96f),90,1.54f,.41f);
        SchoolMesh43("Clock",root,"Đồng hồ lớp học",new Vector3(16.80f,3.25f,z-6.77f),new Vector3(.38f,.38f,.10f),Quaternion.Euler(0,180,0));
    }

    private static void Lab44(Scene scene,Transform parent)
    {
        var root=Group(parent,"LAB · cấp nguồn, bảng phòng máy và cáp");
        var ladder=Fabric44(root,"Máng điện sau máy và trục mạng","Lab-infrastructure");
        for(int i=0;i<4;i++)
        {
            float z=47.86f+i*2.73f;
            ladder.Panel("Metal032",new Vector3(22.57f,2.55f,z),new Vector3(.21f,.12f,2.59f));
            ladder.Panel("v44trim",new Vector3(22.66f,.94f,z),new Vector3(.18f,.10f,2.59f));
            ladder.Bar("charcoal",new Vector3(22.66f,2.52f,z+.82f),new Vector3(22.66f,1.12f,z+.82f),.048f,.054f);
            ladder.Panel("paint",new Vector3(22.51f,1.18f,z+.82f),new Vector3(.087f,.14f,.21f));
        }
        ladder.Finish();
        Sign44(root,"LabRules","PHÒNG MÁY T3\nKIỂM TRA THIẾT BỊ TRƯỚC CA HỌC",
            new Vector3(22.63f,1.67f,48.39f),90,1.86f,.53f);
        Prop44(root,"security_camera_01","Camera LAB",new Vector3(22.57f,2.95f,48.23f),
            new Vector3(.20f,.28f,.45f),-90);
        var pc = new List<Renderer>();
        foreach(var render in All<MeshRenderer>(scene).Where(r=>r.enabled && r.transform.parent &&
            r.transform.parent.name.StartsWith("Gộp màn hình",StringComparison.Ordinal) &&
            r.name=="glazing")) pc.Add(render);
        if(pc.Count>0)
        {
            var film=All<MidnightCinematic>(scene).Single();
            var visual=film.gameObject.AddComponent<OpeningLabLook>();
            var serial=new SerializedObject(visual);
            var property=serial.FindProperty("workstationScreens");
            property.arraySize=pc.Count;
            for(int i=0;i<pc.Count;i++) property.GetArrayElementAtIndex(i).objectReferenceValue=pc[i];
            serial.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void Operations44(Transform parent,bool data)
    {
        string key=data?"T3":"T2";
        float y=data?10.8f:5.4f;
        var root=Group(parent,data?"T3 · tủ mạng và hạ tầng điện":"T2 · phòng trực, camera và tủ hồ sơ");
        var structure=Fabric44(root,"Hộp dịch vụ gắn tường",key+"-equipment");
        for(int b=0;b<5;b++)
        {
            float z=data?90.25f+b*3.45f:65.30f;
            float x=data?-41.50f:-39.1f+b*4.05f;
            if(data)
            {
                structure.Panel("charcoal",new Vector3(x,y+1.06f,z),new Vector3(.58f,2.05f,.81f));
                structure.Panel("Metal032",new Vector3(x+.295f,y+1.07f,z),new Vector3(.082f,1.89f,.77f));
                for(int i=0;i<8;i++)
                {
                    structure.Panel("charcoal",new Vector3(x+.346f,y+.38f+i*.178f,z),new Vector3(.042f,.091f,.59f));
                    if(i%3==b%3)
                        structure.Panel("coldLamp",new Vector3(x+.372f,y+.39f+i*.178f,z-.21f),new Vector3(.013f,.016f,.029f));
                }
                structure.Bar("Metal032",new Vector3(x+.05f,y+2.10f,z),new Vector3(x+.05f,y+3.02f,z),.09f,.11f);
                structure.Panel("v44warning",new Vector3(x+.40f,y+.13f,z),new Vector3(.075f,.15f,.77f));
            }
            else
            {
                structure.Panel("v44blue",new Vector3(x,y+1.14f,z),new Vector3(1.62f,1.83f,.15f));
                structure.Panel("Metal032",new Vector3(x,y+2.11f,z+.036f),new Vector3(1.69f,.16f,.24f));
                structure.Panel("charcoal",new Vector3(x,y+1.37f,z+.114f),new Vector3(1.49f,.87f,.065f));
                structure.Panel("glazing",new Vector3(x,y+1.37f,z+.156f),new Vector3(1.35f,.76f,.022f));
            }
        }
        structure.Finish();
        float px=data?-41.21f:-22.37f;
        float pz=data?93.52f:65.77f;
        Prop44(root,"korean_fire_extinguisher_01","Thiết bị chữa cháy "+key,new Vector3(px,y+.50f,pz),
            new Vector3(.32f,.66f,.34f),data?90:180);
        Prop44(root,"security_camera_01","Camera an ninh "+key,new Vector3(px,y+2.90f,pz+1.45f),
            new Vector3(.31f,.28f,.41f),data?90:0);
        Sign44(root,key+"zone",data?"TẦNG 3 · KHO DỮ LIỆU\nKHU VỰC CÓ ĐIỆN":"TẦNG 2 · KHU AN NINH\nPHÒNG TRỰC",
            new Vector3(data?-41.33f:-25.1f,y+2.71f,data?90.5f:65.27f),data?-90:180,1.54f,.45f);
    }

    private static void Stairs44(Scene scene,Transform root)
    {
        // Recoat the whole existing assembled flight. Collider surfaces and step rise stay intact.
        var flights=All<MeshRenderer>(scene).Where(r=>r.enabled && r.bounds.center.y is > .15f and < 11.1f &&
            (r.name.Contains("StairStep",StringComparison.OrdinalIgnoreCase) ||
             r.transform.parent?.name.Contains("Stair flight",StringComparison.OrdinalIgnoreCase)==true)).ToArray();
        foreach(var step in flights)
        {
            if(step.bounds.size.y<.25f && step.bounds.size.x>.72f)
                step.sharedMaterial=Finishes43["v44floor"];
        }
        var landings=Group(root,"Chiếu nghỉ · cửa thoát và đèn sự cố");
        Sign44(landings,"Land2","02  /  AN NINH",new Vector3(-17.1f,7.29f,65.05f),180,1.05f,.28f);
        Sign44(landings,"Land3","03  /  KỸ THUẬT",new Vector3(-23.8f,12.69f,87.10f),180,1.05f,.28f);
    }

    private static void Campus44(Scene scene,Transform root)
    {
        var shared=Group(root,"Sân chung, hiên và nhịp mặt đứng");
        AddFacade44(shared,"T3",0,0.9f,20f,3,1);
        AddFacade44(shared,"Office",16f,53.10f,12f,2,-1);
        var court=Fabric44(shared,"Dải bó vỉa, rãnh thoát nước và dải trồng cây","Courtyard");
        foreach (var side in new[] {-1,1})
        {
            for(int i=0;i<5;i++)
            {
                float z=11.8f+i*4.62f;
                court.Panel("concrete",new Vector3(side*4.23f,.075f,z),new Vector3(.19f,.16f,4.58f));
                court.Panel("Grass001",new Vector3(side*(6.10f+.16f*i),.025f,z),new Vector3(2.24f,.049f,3.78f),.055f);
                court.Panel("charcoal",new Vector3(side*4.47f,.017f,z),new Vector3(.16f,.029f,3.88f));
                for(int slit=0;slit<5;slit++)
                    court.Panel("Metal032",new Vector3(side*4.47f,.039f,z-.19f+slit*.092f),new Vector3(.15f,.027f,.019f),.002f);
            }
        }
        court.Panel("Asphalt012",new Vector3(8.31f,.015f,43.95f),new Vector3(10.2f,.034f,.86f));
        court.Finish();
        Prop44(shared,"modular_street_seating","Ghế ngoài sân theo mép bồn cây",new Vector3(-8.13f,.49f,23.85f),new Vector3(4.18f,.91f,.76f),90);
        Prop44(shared,"SM_Railing_4m","Hàng rào chốt trực",new Vector3(-19.95f,1.0f,62.85f),new Vector3(3.84f,1.10f,.10f),0,"Metal032");
        Prop44(shared,"SM_Pillar_3m","Trụ cổng phía chốt",new Vector3(-15.28f,1.42f,63.38f),new Vector3(.52f,2.84f,.61f),0,"Plaster001");

        var canopy=Fabric44(shared,"Mái tôn, xà và bản mã nhà xe","Parking-canopy");
        for(int i=0;i<11;i++)
            canopy.Panel("Metal032",new Vector3(3.01f+i*.98f,2.97f,39.8f),new Vector3(.086f,.093f,3.5f),.012f);
        foreach (float x in new[]{3.0f,8.2f,13.45f})
        {
            canopy.Panel("charcoal",new Vector3(x,2.45f,39.44f),new Vector3(.22f,.18f,.24f));
            canopy.Bar("Metal032",new Vector3(x,2.42f,39.45f),new Vector3(x+.49f,2.88f,39.43f),.052f,.052f);
        }
        canopy.Finish();
        Prop44(shared,"ceiling_fan","Quạt dưới mái quầy căng tin",new Vector3(19.42f,2.50f,36.93f),new Vector3(1.08f,.33f,1.08f),38);
        var service=Fabric44(shared,"Ốp quầy, khay rửa và tủ lạnh nước","Canteen-service");
        service.Panel("Metal032",new Vector3(19.91f,.91f,38.41f),new Vector3(.64f,.042f,.45f));
        service.Panel("charcoal",new Vector3(19.91f,.94f,38.41f),new Vector3(.42f,.034f,.30f));
        service.Panel("Metal032",new Vector3(20.40f,1.06f,38.77f),new Vector3(.61f,2.11f,.57f));
        service.Panel("glazing",new Vector3(20.40f,1.37f,38.45f),new Vector3(.51f,1.39f,.086f));
        for(int row=0;row<4;row++)
            service.Panel("aluminium",new Vector3(20.4f,.76f+row*.28f,38.394f),new Vector3(.44f,.03f,.026f));
        service.Panel("coldLamp",new Vector3(20.40f,1.96f,38.390f),new Vector3(.42f,.052f,.026f));
        service.Finish();
        Sign44(shared,"Menu","CĂNG TIN  /  QUẦY PHỤC VỤ\nTRÀ ĐÁ   •   BÁNH MÌ   •   NƯỚC SUỐI",new Vector3(18.60f,2.23f,38.68f),0,1.93f,.43f);
        PrefabUtility.SaveAsPrefabAsset(shared.gameObject,Art44+"/Campus fit-out.prefab");
        AttachFoley44(scene,root,("Căng tin • tiếng kéo ghế",new Vector3(18.84f,1.05f,37.49f),"ChairConcrete",4.5f));
    }

    private static void AddFacade44(Transform root,string code,float x,float z,float width,int floors,int facing)
    {
        var elevation=Fabric44(root,"Hốc cửa, ô mái và điều hòa "+code,"Facade-"+code);
        for(int story=0;story<floors;story++)
        {
            float y=2.12f+story*3.36f;
            for(int bay=0;bay<5;bay++)
            {
                float cx=x+(bay-2)*width*.176f;
                elevation.Panel("Plaster001",new Vector3(cx,y+1.68f,z),new Vector3(width*.166f,.19f,.63f));
                elevation.Panel("concrete",new Vector3(cx,y-.68f,z+facing*.07f),new Vector3(width*.161f,.104f,.54f));
                if(bay is 1 or 3)
                {
                    elevation.Panel("Metal032",new Vector3(cx+.57f,y-.38f,z+facing*.36f),new Vector3(.66f,.39f,.24f));
                    for(int slat=0;slat<5;slat++)
                        elevation.Panel("charcoal",new Vector3(cx+.57f,y-.47f+slat*.043f,z+facing*.49f),new Vector3(.56f,.017f,.021f),.004f);
                    elevation.Bar("aluminium",new Vector3(cx+.86f,y-.40f,z+facing*.24f),new Vector3(cx+1.08f,y-1.0f,z+facing*.24f),.029f,.030f);
                }
            }
        }
        elevation.Finish();
        Prop44(root,"SM_Beam_4m","Mé hiên "+code,new Vector3(x,3.33f,z+facing*1.41f),new Vector3(width*.60f,.28f,.32f),0,"Plaster001");
    }

    private static void Registry44(Scene scene,Transform root)
    {
        RefreshFloor44(scene);
        var publicBay=Fabric44(root,"Vách quầy, khay hồ sơ và thân máy lấy số","Office-service");
        for(int i=0;i<5;i++)
        {
            float x=-5.01f+i*.91f;
            publicBay.Panel("v44trim",new Vector3(x,.59f,11.45f),new Vector3(.81f,.94f,.024f));
            publicBay.Panel("Metal032",new Vector3(x,1.075f,11.425f),new Vector3(.82f,.032f,.049f));
        }
        publicBay.Panel("charcoal",new Vector3(5.22f,.72f,13.58f),new Vector3(.32f,1.42f,.35f));
        publicBay.Panel("Metal032",new Vector3(5.22f,1.36f,13.49f),new Vector3(.38f,.25f,.43f),Quaternion.Euler(9,0,0));
        publicBay.Panel("glazing",new Vector3(5.22f,1.384f,13.263f),new Vector3(.27f,.12f,.019f));
        publicBay.Finish();
        Sign44(root,"Queuing","LẤY SỐ · CHỜ ĐẾN LƯỢT",new Vector3(5.45f,1.85f,13.66f),0,1.44f,.29f);
        SchoolMesh43("Binder",root,"Hồ sơ cần xác nhận",new Vector3(-3.48f,1.205f,11.87f),
            new Vector3(.26f,.041f,.28f),Quaternion.Euler(0,11,0));
        Prop44(root,"security_camera_01","Camera quầy hồ sơ",new Vector3(-5.46f,2.56f,12.4f),
            new Vector3(.27f,.27f,.36f),150);
        var cabinet=All<MidnightEvent>(scene).SingleOrDefault(e=>e.eventIndex==9);
        var audio=AssetDatabase.LoadAssetAtPath<AudioClip>(Art44+"/Audio/slide-open.wav");
        if(cabinet && audio)
        {
            cabinet.sound=audio;
            cabinet.audioVolume=.38f;
            var data = new SerializedObject(cabinet);
            data.FindProperty("exitCue").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Art44+"/Audio/stop-open.wav");
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cabinet);
        }
    }

    private static void AttachFoley44(Scene scene,Transform root,params (string name, Vector3 position,string clip,float radius)[] cues)
    {
        var director=All<HorrorDirector>(scene).FirstOrDefault();
        var entry=All<JourneySceneEntry>(scene).FirstOrDefault();
        if(!director || !entry) return;
        foreach(var cue in cues)
        {
            var path=Art44+"/Audio/"+cue.clip+".wav";
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if(!clip && cue.clip=="RadioTail")
                clip=AssetDatabase.FindAssets("radio t:AudioClip").Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault(c=>c && c.length<2.5f);
            if(!clip) continue;
            var node=Group(root,cue.name);
            node.position=cue.position;
            var instance=node.gameObject.AddComponent<AfterHoursFoley>();
            instance.Configure(entry,director,clip,cue.radius);
        }
    }
}

