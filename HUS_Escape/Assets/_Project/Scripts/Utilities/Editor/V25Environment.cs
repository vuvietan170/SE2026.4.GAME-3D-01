using System;
using System.Collections.Generic;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class V25Environment
{
    private const string Content = "Assets/ThirdParty/WorldV25";
    private const string Scenes = "Assets/_Project/Scenes";
    private const string Chestnut = "Assets/Realistic Tree/Prefabs/URP/Chestnut";
    private const string Root = "V25 • Môi trường";
    private static readonly Dictionary<string,Material> Surfaces = new();
    private static GameObject desk, electrical, duct;
    private static readonly Quaternion FacingSouth = Quaternion.Euler(0,180f,0);

    public static void Author()
    {
        V22T3Environment.LoadPrefabs();
        PrepareMaterials();
        desk = Load("ComputerDesk/ComputerDesk.fbx");
        electrical = Load("Electrical/ElectricalBox.fbx");
        duct = Load("Duct/Duct.fbx");
        Visit("Campus",CampusArt);
        Visit("TrainingOffice",OfficeArt);
        Visit("Floor01",TechnicalArt);
    }

    public static void FinishAndBuild()
    {
        var scene=EditorSceneManager.OpenScene($"{Scenes}/Floor01_Prototype.unity");
        Find(scene,Root);
        int retired=0;
        foreach(var canvas in All<Canvas>(scene).Where(c=>c.renderMode==RenderMode.WorldSpace))
        {
            if (!canvas.GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains("HOAN THANH LO TRINH",StringComparison.Ordinal)))
                continue;
            foreach(var graphic in canvas.GetComponentsInChildren<Graphic>(true)) graphic.enabled=false;
            retired++;
        }
        if (retired!=1) throw new InvalidOperationException("The redundant LAB board label was not matched uniquely.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save LAB board cleanup.");
        Debug.Log("[V25] Retired the old LAB route caption from the whiteboard area.");
        V21T3Refinement.BuildExistingScene();
    }

    private static void Visit(string area, Action<Scene,Transform> place)
    {
        var scene = EditorSceneManager.OpenScene($"{Scenes}/{area}_Prototype.unity");
        if (scene.GetRootGameObjects().Any(g => g.name == Root)) return;
        var components = All<MonoBehaviour>(scene).Where(m => m && m is not Graphic).Cast<Component>()
            .Concat(All<Collider>(scene)).ToDictionary(g => g,Signature);
        var art = new GameObject(Root).transform;
        place(scene,art);
        if (components.Any(p => !p.Key || p.Value != Signature(p.Key)) || art.GetComponentsInChildren<Collider>().Any(c => c.enabled))
            throw new InvalidOperationException($"{area} changed existing rules, interaction anchors or collision geometry.");
        if (art.GetComponentsInChildren<MeshRenderer>().Any(r => !r.GetComponent<MeshFilter>().sharedMesh ||
            r.sharedMaterials.Any(m => !m || m.shader.name == "Hidden/InternalErrorShader")) ||
            All<Transform>(scene).Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0))
            throw new InvalidOperationException($"{area} has a missing mesh, shader or script.");
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Could not save {area}.");
        Debug.Log($"[V25 verified] {area}: {components.Count} original gameplay/collider bindings unchanged.");
    }

    private static string Signature(Component component) =>
        EditorJsonUtility.ToJson(component) + component.transform.localToWorldMatrix.ToString("F6");

    private static void CampusArt(Scene scene, Transform art)
    {
        var architecture = Find(scene,"Campus_Architecture");
        var existingLods = All<LODGroup>(scene).Where(g => g.GetComponentsInChildren<MeshRenderer>().Any(r =>
            r.name.Contains("leaves",StringComparison.OrdinalIgnoreCase))).ToArray();
        var originals = architecture.Cast<Transform>().Where(t => t.name=="Tree_Trunk")
            .OrderBy(t => t.position.z).ThenBy(t => t.position.x).ToArray();
        var forest = Group(art,"Tán cây");
        var varieties = new[] {1,3,5};
        for (int i=0; i<originals.Length; i++)
        {
            var marker = originals[i];
            var ground = marker.GetComponent<MeshRenderer>().bounds.min.y;
            var pos = new Vector3(marker.position.x,ground+.08f,marker.position.z);
            var type = varieties[i%varieties.Length];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Chestnut}/Chestnut {type}.prefab");
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab,forest);
            tree.name = $"Dẻ tán rộng {i+1}";
            var group = tree.GetComponentInChildren<LODGroup>();
            var lods = group.GetLODs();
            if (lods.Length!=4) throw new InvalidOperationException("Unexpected tree LOD count.");
            tree.transform.rotation = Quaternion.Euler(0,43f+i*71f,0);
            var b = Combined(lods[0].renderers);
            float height = marker.position.z < 15f ? 6.15f : 7.45f+i%3*.54f;
            tree.transform.localScale *= height/b.size.y;
            b = Combined(lods[0].renderers);
            tree.transform.position += pos-new Vector3(b.center.x,b.min.y,b.center.z);
            foreach (var c in tree.GetComponentsInChildren<Collider>(true)) c.enabled=false;
            foreach (var particle in tree.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                main.playOnAwake = false;
                particle.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            for (int l=0; l<lods.Length; l++)
                foreach (var r in lods[l].renderers)
                    r.shadowCastingMode=l<2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            Hide(marker);
            foreach (Transform leaf in architecture)
                if (leaf.name=="Tree_Crown" && HorizontalDistance(leaf.position,marker.position)<.5f)
                    Hide(leaf);
            foreach (var old in existingLods.Where(g => HorizontalDistance(g.transform.position,marker.position)<1.1f))
                Hide(old.transform);
        }
        foreach (var old in existingLods)
            if (old.name.Contains("broadleaf",StringComparison.OrdinalIgnoreCase))
                Hide(old.transform);
        var facade = Group(art,"Mặt tiền và cổng");
        var t3 = Find(scene,"T3_Building").GetComponent<MeshRenderer>().bounds;
        var office = Find(scene,"Office_Exterior").GetComponent<MeshRenderer>().bounds;
        foreach (float x in new[] {-9.15f,-5.85f,5.85f,9.15f})
            Vendor("Pilaster",facade,"Trụ đứng mặt tiền T3",new Vector3(x,5.95f,t3.max.z+.094f),
                new Vector3(.24f,11.83f,.54f),Quaternion.Euler(0,90f,0));
        foreach (float x in new[] {11.6f,13.7f,18.3f,20.4f})
            Vendor("Window",facade,"Khung cửa kính Phòng Đào tạo",new Vector3(x,5.62f,office.min.z-.165f),
                new Vector3(1.24f,1.22f,.11f),FacingSouth);
        foreach (var pillar in Find(scene,"MainGate_Prototype").Cast<Transform>().Where(t => t.name=="Gate_Pillar"))
        {
            var b = pillar.GetComponent<MeshRenderer>().bounds;
            Vendor("Pilaster",facade,"Trụ cổng có chân và đầu cột",b.center,b.size);
            Hide(pillar);
        }
        var booth = Find(scene,"Booth_Window").GetComponent<MeshRenderer>().bounds;
        Vendor("Window",facade,"Khung kính chốt bảo vệ",booth.center+Vector3.right*.067f,
            new Vector3(booth.size.z,booth.size.y,.105f),Quaternion.Euler(0,90f,0));
        foreach (float x in new[] {-1.62f,1.62f})
            Vendor("Baseboard",facade,"Viền kim loại sảnh T3",new Vector3(x,3.72f,1.96f),
                new Vector3(.16f,.17f,3.15f),Quaternion.Euler(0,90f,0));

        var sky = RenderSettings.skybox;
        if (sky && sky.HasProperty("_Exposure"))
        {
            var localSky = new Material(sky) { name="Campus – Night sky" };
            localSky.SetFloat("_Exposure",sky.GetFloat("_Exposure")*.72f);
            AssetDatabase.CreateAsset(localSky,$"{Content}/CampusNight.mat");
            RenderSettings.skybox=localSky;
        }
        foreach (var lamp in All<Light>(scene).Where(l => l.gameObject.name=="Campus_Lamp"))
        {
            lamp.color=Color.Lerp(lamp.color,new Color(1f,.83f,.60f),.35f);
            lamp.range=Mathf.Max(lamp.range,11f);
        }
        AddSpot(facade,new Vector3(0f,3.48f,2.35f),new Vector3(0,-1,.16f),2.25f);
        AddSpot(facade,new Vector3(16f,3.63f,53.24f),new Vector3(0,-1,-.24f),2.15f);
        Debug.Log($"[V25 campus] {originals.Length} four-LOD Chestnuts with original URP wind shaders.");
    }

    private static void OfficeArt(Scene scene, Transform art)
    {
        var arch = Find(scene,"TrainingOffice_Architecture");
        var finish = Find(scene,"V23 World Art").Find("Bàn làm việc và khu chờ");
        foreach (Transform item in finish)
            if (item.name=="Bàn hành chính") Hide(item);
        var retired = new[] {"Computer_Screen","Computer_Stand","Keyboard","Chair_Seat","Chair_Back"};
        foreach (Transform item in arch)
            if (retired.Contains(item.name)) Hide(item);
        foreach (var x in new[]{-4f,4f})
        {
            var table = Group(art,"Bàn chuyên viên");
            Place(desk,"ComputerDesk",r=>r.name=="Desk" || r.name.StartsWith("Drawer",StringComparison.Ordinal),table,
                "Bàn và hộc hồ sơ",new Vector3(x,.433f,18),new Vector3(2.54f,.866f,1.15f),FacingSouth);
            Desktop(table,x,.866f,18,1f);
            ModelPart(desk,"ComputerDesk","Chair",table,new Vector3(x,.469f,19.4f),new Vector3(.62f,.938f,.62f));
            ModelPart(desk,"ComputerDesk","DeskLamp",table,new Vector3(x+.82f,1.032f,17.75f),new Vector3(.21f,.332f,.26f));
            ModelPart(desk,"ComputerDesk","Book01",table,new Vector3(x+.66f,.879f,18.22f),new Vector3(.218f,.026f,.235f));
        }
        var document = Find(scene,"Administrative_Document").position;
        ModelPart(desk,"ComputerDesk","Cup",art,document+new Vector3(-.48f,.022f,.24f),new Vector3(.087f,.055f,.092f));
        Vendor("Binder",art,"Sổ tiếp nhận",new Vector3(-3.91f,1.628f,11.93f),new Vector3(.24f,.056f,.312f));
        Vendor("StorageTote",art,"Khay hồ sơ chờ xử lý",new Vector3(-4.66f,1.668f,12.11f),new Vector3(.39f,.135f,.27f));
    }

    private static void TechnicalArt(Scene scene,Transform art)
    {
        var lab = Find(scene,"LAB • Phòng máy");
        var previous = new HashSet<string>{
            "Vỏ màn hình","Mặt màn hình","Đế màn hình","Chân màn hình","Bàn phím","Phím nổi","Chuột","Thùng máy","Đèn thùng máy"
        };
        var workstations = Group(art,"Máy trạm thực hành");
        foreach (var station in lab.Find("Dãy máy tính và lối đi giữa").Cast<Transform>())
        {
            foreach (Transform child in station)
                if (previous.Contains(child.name)) Hide(child);
            var old = station.Find("Bàn máy tính").GetComponent<BoxCollider>().bounds;
            Desktop(workstations,old.center.x,old.max.y,old.center.z,.86f);
        }
        var terminal = Find(scene,"Teacher_Terminal");
        terminal.GetComponent<MeshRenderer>().enabled = false;
        Desktop(workstations,19f,.80f,47.4f,1f);
        var led = Find(scene,"LAB_Central_StatusScreen");
        if (led.GetComponent<Collider>()) throw new InvalidOperationException("The LAB status renderer should not be a collider.");
        led.position=new Vector3(19.22f,.887f,47.630f);
        led.localScale=new Vector3(.043f,.024f,.016f);

        foreach (var label in All<Canvas>(scene).Where(c => c.renderMode==RenderMode.WorldSpace))
        foreach (var text in label.GetComponentsInChildren<Text>(true))
        {
            var p = text.transform.position;
            if (p.z is > 45.9f and < 46.58f && p.x is > 12.7f and < 21f && p.y is > 1.3f and < 3.6f)
                text.enabled=false;
        }

        var cabinetModels = Group(art,"Điện và điều khiển");
        foreach (var target in new[]{"LAB_Breaker","LAB_Device_A","LAB_Device_B","LAB_Device_C"})
        {
            var source = Find(scene,target).GetComponent<MeshRenderer>();
            var b = source.bounds;
            var rightwall = target is "LAB_Device_B" or "LAB_Device_C";
            var breaker = target=="LAB_Breaker";
            var rot = breaker ? Quaternion.Euler(0,-90f,0) : rightwall ? Quaternion.Euler(0,90f,0) : FacingSouth;
            var width = rightwall || breaker ? b.size.z : b.size.x;
            var depth = rightwall || breaker ? b.size.x : b.size.z;
            Place(electrical,"Electrical",r=>true,cabinetModels,target+" • Industrial Electrical Box",b.center,
                new Vector3(width*.95f,b.size.y*.95f,Mathf.Clamp(depth,.20f,.57f)),rot);
            foreach (Transform old in lab)
                if (old.name.StartsWith(target+" •",StringComparison.Ordinal) || breaker && old.name=="Mặt tủ điện")
                    Hide(old);
            source.enabled=false;
        }
        foreach (var station in All<T3Station>(scene).Where(s=>s.role is T3Station.Role.Breaker or T3Station.Role.Cameras))
        {
            var old=station.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.name.StartsWith("Hộp thao tác",StringComparison.Ordinal));
            if (!old) continue;
            var b=old.bounds;
            Place(electrical,"Electrical",r=>true,cabinetModels,station.name+" • Industrial Electrical Box",b.center,
                new Vector3(.36f,.43f,.21f),Quaternion.Euler(0,90f,0));
            old.enabled=false;
        }
        var ductwork=Group(art,"Ống gió T3");
        for (int floor=1; floor<=3; floor++)
            Vent(scene,ductwork,floor);
    }

    private static void Desktop(Transform parent,float x,float surface,float z,float scale)
    {
        var station=Group(parent,"Máy tính, phụ kiện và thùng máy");
        ModelPart(desk,"ComputerDesk","Monitor",station,new Vector3(x,surface+.207f*scale,z-.19f),
            new Vector3(.55f,.414f,.29f)*scale);
        ModelPart(desk,"ComputerDesk","Keyboard",station,new Vector3(x-.048f,surface+.011f,z+.207f),
            new Vector3(.445f,.022f,.168f)*scale);
        ModelPart(desk,"ComputerDesk","Mouse",station,new Vector3(x+.295f,surface+.019f,z+.231f),
            new Vector3(.066f,.038f,.108f)*scale);
        ModelPart(desk,"ComputerDesk","Computer",station,new Vector3(x-.61f,.244f,z-.04f),
            new Vector3(.212f,.485f,.462f)*scale);
    }

    private static void Vent(Scene scene,Transform root,int floor)
    {
        var old = All<MeshRenderer>(scene).Where(r => r.name is not null &&
            r.name.StartsWith($"Ống gió tầng {floor} •",StringComparison.Ordinal)).ToArray();
        var roof = old.Single(r=>r.name.EndsWith("trần ống",StringComparison.Ordinal)).bounds;
        var sides = old.Where(r=>r.name.EndsWith("hông",StringComparison.Ordinal)).ToArray();
        if(sides.Length!=2)throw new InvalidOperationException("Vent sides missing.");
        var b = roof;
        foreach(var side in sides)b.Encapsulate(side.bounds);
        var module = Place(duct,"Duct",r=>r.name.EndsWith("_double_01",StringComparison.Ordinal) &&
            !r.name.Contains("transition",StringComparison.Ordinal),root,$"Ống gió kim loại tầng {floor}",b.center,
            new Vector3(b.size.z+.035f,b.size.y+.045f,b.size.x),Quaternion.Euler(0,90f,0));
        var part=module.GetComponentInChildren<MeshFilter>();
        var probe = part.gameObject.AddComponent<MeshCollider>();
        probe.sharedMesh=part.sharedMesh;
        Physics.SyncTransforms();
        var startingPoint = new Vector3(b.min.x-.3f,b.min.y+b.size.y*.48f,b.center.z);
        var endPoint = new Vector3(b.max.x+.3f,startingPoint.y,b.center.z);
        bool capped = probe.Raycast(new Ray(startingPoint,Vector3.right),out _,b.size.x+.6f) ||
            probe.Raycast(new Ray(endPoint,Vector3.left),out _,b.size.x+.6f);
        Object.DestroyImmediate(probe);
        if (capped)
        {
            Object.DestroyImmediate(module);
            var trim=Place(duct,"Duct",r=>r.name.EndsWith("_fastener_01.025",StringComparison.Ordinal),
                root,$"Viền ống gió tầng {floor}",new Vector3(b.max.x+.027f,b.center.y,b.center.z),
                new Vector3(b.size.z+.035f,b.size.y+.03f,.068f),Quaternion.Euler(0,90f,0));
            Debug.Log($"[V25 duct] {trim.name}: unchanged shell, open rim.");
            return;
        }
        foreach(var partToReplace in old)partToReplace.enabled=false;
        Debug.Log($"[V25 duct] floor {floor}: clear opening from both sides. Original CrawlZone and collider envelope preserved.");
    }

    private static void PrepareMaterials()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture",new[]{Content}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            bool normal=path.Contains("-Normal.") || path.Contains("-nor_gl.");
            bool data=normal || path.Contains("-Mask.");
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var type=normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType==type && importer.sRGBTexture==!data && importer.maxTextureSize==1024) continue;
            importer.textureType=type;
            importer.sRGBTexture=!data;
            importer.maxTextureSize=1024;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.anisoLevel=4;
            importer.SaveAndReimport();
        }
    }

    private static Material Surface(string set,string token)
    {
        if (set=="Electrical") token="Cabinet";
        if (set=="Duct") token=token.EndsWith("parts02",StringComparison.Ordinal)?"parts02":"parts01";
        string key=set+"/"+token;
        if (Surfaces.TryGetValue(key,out var existing))return existing;
        string root=$"{Content}/{key}";
        var material=AssetDatabase.LoadAssetAtPath<Material>(root+".mat");
        if(!material)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=token};
            var color=LoadTexture(root+ (set=="Duct"?"-diff.jpg":"-Color.jpg"));
            if (!color) color=LoadTexture(root+"-Color.png");
            if (!color) throw new InvalidOperationException("Missing PBR base color "+key);
            material.SetTexture("_BaseMap",color);
            var normal=LoadTexture(root+(set=="Duct"?"-nor_gl.jpg":"-Normal.png"));
            if(normal)
            {
                material.SetTexture("_BumpMap",normal);
                material.EnableKeyword("_NORMALMAP");
            }
            var mask=LoadTexture(root+"-Mask.png");
            material.SetTexture("_MetallicGlossMap",mask);
            material.SetTexture("_OcclusionMap",mask);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            material.SetFloat("_Smoothness",.79f);
            if(token=="Alpha")
            {
                material.SetFloat("_AlphaClip",1);
                material.SetFloat("_Cutoff",.4f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue=(int)RenderQueue.AlphaTest;
            }
            AssetDatabase.CreateAsset(material,root+".mat");
        }
        Surfaces.Add(key,material);
        return material;
    }

    internal static GameObject Place(GameObject source,string set,Func<MeshRenderer,bool> include,Transform parent,
        string label,Vector3 center,Vector3 size,Quaternion turn)
    {
        var holder=Group(parent,label);
        foreach (var mesh in source.GetComponentsInChildren<MeshRenderer>().Where(include))
        {
            var part=Group(holder,mesh.name);
            part.SetPositionAndRotation(mesh.transform.position,mesh.transform.rotation);
            part.localScale=mesh.transform.lossyScale;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh.GetComponent<MeshFilter>().sharedMesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mesh.sharedMaterials.Select(m=>Surface(set,m.name)).ToArray();
        }
        var b=Combined(holder.GetComponentsInChildren<MeshRenderer>());
        holder.localScale=new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z));
        holder.rotation=turn;
        holder.position+=center-Combined(holder.GetComponentsInChildren<MeshRenderer>()).center;
        return holder.gameObject;
    }

    private static void ModelPart(GameObject model,string set,string piece,Transform parent,Vector3 point,Vector3 size) =>
        Place(model,set,r=>r.name==piece,parent,piece,point,size,Quaternion.identity);

    private static Bounds Combined(IEnumerable<Renderer> renderers)
    {
        var list=renderers.ToArray();
        var b=list.First().bounds;
        foreach(var r in list.Skip(1))b.Encapsulate(r.bounds);
        return b;
    }

    private static void AddSpot(Transform root,Vector3 position,Vector3 direction,float intensity)
    {
        var holder=Group(root,"Đèn hắt lối vào");
        holder.SetPositionAndRotation(position,Quaternion.LookRotation(direction));
        var light=holder.gameObject.AddComponent<Light>();
        light.type=LightType.Spot;
        light.spotAngle=77f;
        light.range=8f;
        light.intensity=intensity;
        light.color=new Color(1f,.85f,.66f);
        light.shadows=LightShadows.None;
    }

    private static void Vendor(string key,Transform root,string title,Vector3 center,Vector3 size,Quaternion? yaw=null) =>
        V22T3Environment.Mount(key,root,title,center,size,yaw ?? Quaternion.identity);

    private static Texture2D LoadTexture(string path)=>AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    private static GameObject Load(string path)=>AssetDatabase.LoadAssetAtPath<GameObject>($"{Content}/{path}");
    private static float HorizontalDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
    private static Transform Find(Scene scene,string name)=>All<Transform>(scene).Single(t=>t.name==name);
    private static Transform Group(Transform root,string name)
    {
        var t=new GameObject(name).transform;
        t.SetParent(root,false);
        return t;
    }
    private static void Hide(Transform t)
    {
        foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.enabled=false;
    }

    public static void Audit()
    {
        foreach (var model in new[] { "ComputerDesk/ComputerDesk.fbx", "Electrical/ElectricalBox.fbx", "Duct/Duct.fbx" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Content}/{model}");
            if (!asset) throw new InvalidOperationException("Missing " + model);
            var instance = Object.Instantiate(asset);
            foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
                Debug.Log($"[V25 model] {model} {r.name}: mats={string.Join(",",r.sharedMaterials.Select(m => m.name))} bounds={r.bounds.center:F2} / {r.bounds.size:F2}");
            Object.DestroyImmediate(instance);
        }
        foreach (int index in new[] {1,3,5})
        {
            var tree = AssetDatabase.LoadAssetAtPath<GameObject>($"{Chestnut}/Chestnut {index}.prefab");
            if (!tree) throw new InvalidOperationException("Missing Chestnut " + index);
            var fresh = Object.Instantiate(tree);
            foreach (var r in fresh.GetComponentsInChildren<MeshRenderer>())
                Debug.Log($"[V25 tree] {index} {r.name}: {r.GetComponent<MeshFilter>().sharedMesh.vertexCount} verts, {string.Join(",",r.sharedMaterials.Select(m => m.shader.name))}");
            Debug.Log($"[V25 tree] {index} LODs: {string.Join(",",fresh.GetComponentsInChildren<LODGroup>().Select(g => g.lodCount))}");
            Object.DestroyImmediate(fresh);
        }
        var scene = EditorSceneManager.OpenScene($"{Scenes}/Floor01_Prototype.unity");
        foreach (var t in All<Transform>(scene))
            if ((t.name.Contains("Ống gió tầng") || t.name.Contains("Board_Text") || t.name.Contains("LAB") && t.name.Contains("Notice"))
                && t.TryGetComponent<MeshRenderer>(out var r))
                Debug.Log($"[V25 locations] {t.name} {r.bounds.center:F2}/{r.bounds.size:F2}, rendered={r.enabled}");
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
