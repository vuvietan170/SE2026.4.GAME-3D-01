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
using Object = UnityEngine.Object;

public static partial class V38Production
{
    private const string Art441 = "Assets/_Project/Art/V44_1Environment";
    private const string Marker441 = "V44.1 · ";
    private static readonly Dictionary<string, Material> ModuleSurfaces441 = new();

    public static void Author441()
    {
        foreach (var file in Directory.GetFiles(ReconstructionAssets43, "*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(file)] = AssetDatabase.LoadAssetAtPath<Material>(file.Replace('\\', '/'));
        foreach (string name in new[]{"Metal032","Plaster001","Asphalt012","Grass001"})
            Finishes43[name] = AssetDatabase.LoadAssetAtPath<Material>(Art44+"/"+name+".mat");
        SetupSurfaces441();
        SaveEnvironment441("Campus", CampusEnvironment441);
        SaveEnvironment441("Floor01", T3Environment441);
        SaveEnvironment441("TrainingOffice", RegistryEnvironment441);
        AssetDatabase.SaveAssets();
    }

    private static void SetupSurfaces441()
    {
        var slots = new Dictionary<string,string>
        {
            ["Plaster"]="Plaster001", ["Stone"]="terrazzo", ["Steel"]="charcoal",
            ["Coat"]="navy", ["Wood"]="cane", ["Zinc"]="Metal032", ["Rubber"]="charcoal",
            ["Glass"]="glazing", ["Paper"]="paint", ["Amber"]="warmLamp",
            ["Light"]="coldLamp", ["Signal"]="windowglow"
        };
        foreach (var slot in slots)
        {
            var source = Finishes43[slot.Value];
            if (!source) throw new InvalidDataException(slot.Value);
            var path = Art441+"/Modules/"+slot.Key+".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(source) { name = slot.Key, enableInstancing = true };
                AssetDatabase.CreateAsset(m, path);
            }
            ModuleSurfaces441[slot.Key] = m;
        }
        Surface441("wainscot441","Plaster001",new Color(.54f,.63f,.57f));
        Surface441("redClay441","brick",new Color(.74f,.55f,.46f));
        Surface441("stone441","terrazzo",new Color(.65f,.67f,.62f));
        Surface441("deepTeal441","navy",new Color(.45f,.68f,.62f));
        Surface441("roof441","Metal032",new Color(.56f,.71f,.65f));
    }

    private static void Surface441(string name, string from, Color tint)
    {
        var path = Art441+"/"+name+".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Finishes43[from]) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", tint);
            AssetDatabase.CreateAsset(m, path);
        }
        Finishes43[name] = m;
    }

    private static Transform Module441(Transform parent, string part, string label, Vector3 origin, float yaw = 0, Vector3? scale = null, bool darkness = false)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art441+"/Modules/"+part+".fbx");
        if (!asset) throw new FileNotFoundException(part);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        go.name = label;
        go.transform.SetLocalPositionAndRotation(origin, Quaternion.Euler(0,yaw,0)*asset.transform.localRotation);
        go.transform.localScale = Vector3.Scale(scale ?? Vector3.one,asset.transform.localScale);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var materials = r.sharedMaterials.Select(m =>
            {
                if (m && darkness && m.name=="Light") return ModuleSurfaces441["Rubber"];
                if (m && ModuleSurfaces441.TryGetValue(m.name, out var material)) return material;
                throw new InvalidDataException($"Unmapped Blender material on {part}: {m?.name}");
            }).ToArray();
            r.sharedMaterials = materials;
            var filter = r.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh || filter.sharedMesh.uv.Length==0)
                throw new InvalidDataException($"Missing module UV or mesh: {part}");
            r.shadowCastingMode = ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }
        return go.transform;
    }

    private static void Record441(string message)
    {
        Debug.Log("[V44.1] "+message);
        var evidence = Environment.GetEnvironmentVariable("HUS_V441_EVIDENCE");
        if (!string.IsNullOrEmpty(evidence))
            File.AppendAllText(Path.Combine(evidence,"V44_1_PROGRESS.md"), "\n- "+message+"\n");
    }

    private static void SaveEnvironment441(string sceneName, Action<Scene,Transform> modify)
    {
        var scene = Open(sceneName);
        if (scene.GetRootGameObjects().Any(g=>g.name.StartsWith(Marker441,StringComparison.Ordinal)))
            throw new InvalidOperationException(sceneName+" already contains the environment pass.");
        var existing = Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        // The A101 pickup and the old stand are the only moved gameplay bindings.
        var moving = sceneName=="Floor01" ? All<Transform>(scene).Where(t=>t.name=="Key_A101" || t.name=="Corridor_Key_Stand")
            .SelectMany(t=>t.GetComponentsInChildren<Component>(true)).Where(c=>c).Select(c=>c.GetEntityId()+":").ToArray()
            : Array.Empty<string>();
        existing.RemoveWhere(row=>moving.Any(id=>row.StartsWith(id,StringComparison.Ordinal)));
        var root = new GameObject(Marker441+sceneName).transform;
        modify(scene,root);
        if (!existing.IsSubsetOf(Snapshot(scene)))
            throw new IOException(sceneName+" unexpectedly changed an existing gameplay binding.");
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
        Record441(sceneName+" · scene lưu thành công, đã kiểm tra liên kết và Missing Script.");
    }

    private static void T3Environment441(Scene scene, Transform root)
    {
        var corridor = Group(root,"Sảnh và hành lang giảng đường");
        var shell = new BlockMesh43(corridor,"Trần phân nhịp, chân tường và sàn sảnh","T3-circulation",Art441);
        foreach (float z in new[]{5f,14f,23f,32f,41f,50f,58f})
        {
            // Deep edge soffits create side bays and leave the centre aisle clear.
            foreach (float x in new[]{-5.69f,5.69f})
            {
                shell.Panel("Plaster001",new Vector3(x,4.72f,z),new Vector3(2.34f,.17f,7.95f),.025f);
                shell.Panel("wainscot441",new Vector3(x,4.61f,z),new Vector3(2.30f,.066f,7.95f),.011f);
                shell.Panel("stone441",new Vector3(x,.006f,z),new Vector3(2.54f,.012f,7.92f));
                var lamp = Module441(corridor,"Fluorescent","Máng đèn huỳnh quang có chụp",new Vector3(x,4.505f,z+1.18f),90,darkness: (z!=14f && z!=41f));
            }
            shell.Panel("Plaster001",new Vector3(0,4.47f,z-3.89f),new Vector3(13.60f,.38f,.31f),.026f);
        }
        foreach (float z in new[]{6.4f,22.0f,39.2f,55.0f})
        {
            Module441(corridor,"WindowBay","Ô cửa nhôm và bệ terrazzo",new Vector3(-6.78f,0,z),-90,new Vector3(1.20f,1.08f,1));
            shell.Panel("wainscot441",new Vector3(-6.86f,.45f,z),new Vector3(.12f,.86f,3.84f),.012f);
        }
        shell.Finish();

        foreach (var renderer in All<MeshRenderer>(scene).Where(r=>r.name is "Key_A101_Label_OpaqueBacking" or "Direction_Sign_OpaqueBacking"))
        {
            Record441($"T3 · ẩn tấm nền {renderer.name} ở {renderer.bounds.center:F2}.");
            renderer.enabled = false;
        }
        var stand = All<Transform>(scene).Single(t=>t.name=="Corridor_Key_Stand");
        var pickup = All<Transform>(scene).Single(t=>t.name=="Key_A101");
        var oldStand = All<Transform>(scene).Single(t=>t.name=="Corridor_Key_Stand_Visual");
        const float xDesk=-5.69f;
        foreach (var r in oldStand.GetComponentsInChildren<Renderer>()) r.enabled=false;
        // Move the same pickup and stand together. The pickup retains its item ID and save identity.
        stand.position += new Vector3(xDesk,0,0);
        pickup.position += new Vector3(xDesk,0,0);
        var standBox = stand.GetComponent<BoxCollider>();
        var scale = stand.lossyScale;
        standBox.size = new Vector3(1.93f/scale.x,.72f/scale.y,.68f/scale.z);
        Module441(corridor,"DutyDesk","Bàn trực tầng 1",new Vector3(xDesk,-.025f,11.50f),180);
        SchoolMesh43("Binder",corridor,"Sổ bàn giao trực",new Vector3(xDesk-.48f,.773f,11.52f),new Vector3(.24f,.028f,.32f),Quaternion.Euler(0,-19,0));
        PanelSign43(corridor,"Duty101","BÀN TRỰC GIẢNG ĐƯỜNG\nBÀN GIAO CHÌA KHÓA THEO CA",new Vector3(-6.78f,1.83f,11.54f),Quaternion.Euler(0,-90,0),1.23f,.40f,Art441);
        PanelSign43(corridor,"NoticeHall","THÔNG BÁO SINH VIÊN\nA101  •  LỊCH BỔ SUNG TẠI VĂN PHÒNG KHOA",new Vector3(-6.78f,1.72f,26.10f),Quaternion.Euler(0,-90,0),1.66f,.53f,Art441);

        ClassroomEnvironment441(scene,root,false);
        Record441("A101 · sàn, bậc giảng, trần và ánh sáng theo hướng bảng; lối giữa và mốc tương tác giữ lại.");
        ClassroomEnvironment441(scene,root,true);
        Record441("A102 · vật liệu khu học nhóm, dãy tiêu âm và bố cục giấy tờ khác A101.");
        LabEnvironment441(scene,root);
        Record441("LAB · hai dãy đồng bộ theo prefab máy trạm, giữ bàn diễn xuất và bàn trung tâm.");
        UpperEnvironment441(scene,root);
        Record441("T2–T3 · trần/lớp vách phòng trực, rack mạng có dây, tủ điện và hoàn thiện hai nhịp thang.");
    }

    private static void ClassroomEnvironment441(Scene scene, Transform parent, bool seminar)
    {
        string room=seminar?"A102":"A101";
        float z=seminar?35:17;
        var root=Group(parent,room+(seminar?" · phòng học nhóm":" · giảng đường"));
        var build=new BlockMesh43(root,"Sàn phòng, trần phẳng và bảng viết",room+"-room",Art441);
        build.Panel(seminar?"terrazzo":"stone441",new Vector3(15,.003f,z),new Vector3(15.72f,.014f,13.69f));
        build.Panel("Plaster001",new Vector3(15,4.61f,z),new Vector3(15.65f,.10f,13.68f),.009f);
        foreach (float row in new[]{-4.55f,0f,4.55f})
        {
            build.Panel("wainscot441",new Vector3(15,4.491f,z+row),new Vector3(15.64f,.16f,.38f),.017f);
            foreach (float x in new[]{10.8f,15f,19.2f})
                Module441(root,"Fluorescent","Đèn dãy bàn",new Vector3(x,4.376f,z+row),darkness: row!=0 || x!=15f);
        }
        for(int i=0;i<4;i++)
            Module441(root,"WindowBay","Cửa sổ/bệ đá",new Vector3(22.46f,.65f,z-4.80f+i*3.18f),90);
        if (!seminar)
        {
            build.Panel("darkgreen",new Vector3(16.85f,2.11f,z-6.77f),new Vector3(4.79f,1.39f,.071f),.014f);
            build.Panel("cane",new Vector3(16.85f,1.42f,z-6.69f),new Vector3(4.87f,.055f,.128f),.012f);
            build.Panel("paint",new Vector3(14.90f,1.453f,z-6.67f),new Vector3(.20f,.023f,.062f),.004f);
            PanelSign43(root,"A101Board441","GIẢI TÍCH 2\nBÀI 7   ·   CHUỖI HÀM VÀ HỘI TỤ",new Vector3(16.87f,2.17f,z-6.715f),Quaternion.Euler(0,180,0),3.72f,.64f,Art441);
        }
        else
        {
            for(int i=0;i<7;i++)
                build.Panel(i%3==0?"deepTeal441":"wainscot441",new Vector3(11.8f+i*.97f,2.87f,z+6.69f),new Vector3(.85f,.59f,.104f),.029f);
            foreach (var point in new[]{new Vector3(17.44f,.784f,32.13f),new Vector3(20.77f,.784f,37.17f)})
                SchoolMesh43("Paper",root,"Giấy nhóm bỏ lại",point,new Vector3(.37f,.012f,.19f),Quaternion.Euler(0,23,0));
        }
        build.Finish();
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name=="navy" &&
            Mathf.Abs(r.bounds.center.x-16.67f)<.08f && Mathf.Abs(r.bounds.center.z-17.62f)<.08f && r.bounds.center.y<.04f))
            r.enabled=false;
        // Selected window spill supports the read of the space without a flat full-room fill.
        Practical43(root,"Ánh sáng lạnh qua cửa sổ",new Vector3(22.08f,3.95f,z+2.25f),1.36f,6.63f,new Color(.57f,.72f,.94f));
    }

    private static void LabEnvironment441(Scene scene, Transform parent)
    {
        var root=Group(parent,"LAB · phòng máy và trục kỹ thuật");
        foreach(var r in All<MeshRenderer>(scene))
        {
            var pos=r.bounds.center;
            if (pos.x<12.6f || pos.x>22.6f || pos.z<49.15f || pos.z>56.8f || pos.y>1.6f) continue;
            var path=FullPath44(r.transform);
            if (path.Contains("/Dãy máy tính và lối đi giữa/Máy trạm/") ||
                path.Contains("/Máy trạm thực hành/Máy tính, phụ kiện và thùng máy/") ||
                path.Contains("/Gộp màn hình, case và dây cho chỗ ") ||
                path.StartsWith("V44 Final · dãy máy phòng LAB/",StringComparison.Ordinal))
                r.enabled=false;
        }
        var set = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/V44Final/Poste informatique T3.prefab");
        if (!set) throw new FileNotFoundException("Approved LAB station");
        int station=0;
        foreach(float z in new[]{50.15f,55.63f})
        foreach(float x in new[]{13.8f,16.1f,18.4f,20.7f})
        {
            var workstation=(GameObject)PrefabUtility.InstantiatePrefab(set,root);
            workstation.name=$"Máy T3-{++station:00}";
            workstation.transform.position=new Vector3(x,0,z);
            PanelSign43(root,"LAB-"+station,$"T3 / {station:00}",new Vector3(x-.41f,.706f,z+.349f),Quaternion.Euler(0,180,0),.178f,.052f,Art441);
        }
        var raised = new BlockMesh43(root,"Trần kỹ thuật, chân chống ẩm, đường máng và ô dạy học","LAB-envelope",Art441);
        raised.Panel("stone441",new Vector3(15,.003f,53),new Vector3(15.70f,.014f,13.68f));
        raised.Panel("Plaster001",new Vector3(15,4.725f,53),new Vector3(15.68f,.115f,13.64f),.012f);
        foreach(float x in new[]{9.9f,15.05f,20.2f})
        {
            raised.Panel("Metal032",new Vector3(x,4.50f,53),new Vector3(.20f,.20f,13.48f),.014f);
            foreach(float z in new[]{48.65f,53.35f,57.76f})
                Module441(root,"Fluorescent","Đèn LAB / ngừng hoạt động",new Vector3(x,4.414f,z),90,darkness:true);
        }
        for(int i=0;i<4;i++)
            Module441(root,"WindowBay","Hệ cửa sổ có máng mạng",new Vector3(22.45f,.66f,48.16f+i*3.15f),90);
        raised.Finish();
        Module441(root,"NetworkRack","Tủ switch của phòng máy",new Vector3(22.09f,.01f,59.29f),-90,new Vector3(.78f,.96f,.87f));
        Collision43(root,"Khoảng chân tủ switch LAB",new Vector3(22.09f,1.04f,59.29f),new Vector3(.72f,2.08f,.59f));
        Module441(root,"FuseCabinet","UPS và bảo vệ nguồn",new Vector3(22.31f,.025f,58.40f),90,new Vector3(.80f,.74f,.89f));
        foreach(var l in All<Light>(scene).Where(l=>l.type==LightType.Point || l.type==LightType.Spot))
        {
            var p=l.transform.position;
            if (p.x<7.5f || p.x>22.93f || p.z<46f || p.z>59.89f || p.y<2.9f) continue;
            if (FullPath44(l.transform).Contains("Midnight",StringComparison.Ordinal)) continue;
            if (l.name.StartsWith("V44.1",StringComparison.Ordinal)) continue;
            l.intensity*=.67f;
            l.range=Mathf.Min(l.range,6.1f);
        }
        Practical43(root,"Vệt sáng lạnh dưới cửa sổ",new Vector3(22.1f,3.41f,54.6f),1.31f,6.4f,new Color(.48f,.66f,.95f));
        Practical43(root,"Đèn báo nguồn cuối LAB",new Vector3(21.23f,1.13f,57.35f),.62f,2.54f,new Color(.36f,.64f,.82f));
    }

    private static void UpperEnvironment441(Scene scene, Transform parent)
    {
        var root=Group(parent,"Khu trực, cầu thang và trung tâm dữ liệu");
        var stairs=new BlockMesh43(root,"Hai vế granito với mũi bậc chống trượt","T3-granito",Art441);
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name.StartsWith("Bậc ",StringComparison.Ordinal) &&
            r.sharedMaterial && r.sharedMaterial.name=="T3V3_TreadPlate"))
        {
            var b=r.bounds;
            bool frame=b.size.x<b.size.z;
            stairs.Panel("stone441",b.center,b.size,.009f);
            var edge=b.center+Vector3.up*(b.extents.y-.003f)+(frame?Vector3.right:Vector3.back)*.112f;
            stairs.Panel("charcoal",edge,frame?new Vector3(.068f,.008f,b.size.z-.10f):new Vector3(b.size.x-.10f,.008f,.068f),.003f);
            r.enabled=false;
        }
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name.StartsWith("Mép bậc • sơn phản quang",StringComparison.Ordinal)))
            r.enabled=false;
        stairs.Finish();
        Module441(root,"FuseCabinet","Hộp kỹ thuật chiếu nghỉ 02",new Vector3(-18.13f,5.4f,64.79f),180,new Vector3(.69f,.78f,.58f));
        Module441(root,"FuseCabinet","Hộp kỹ thuật chiếu nghỉ 03",new Vector3(-39.17f,10.8f,87.85f),-90,new Vector3(.69f,.78f,.58f));

        var wing=new BlockMesh43(root,"Trần phòng an ninh và dải kỹ thuật tầng 3","Upper-ceilings",Art441);
        wing.Panel("Plaster001",new Vector3(-25.8f,8.96f,67.22f),new Vector3(12.38f,.125f,4.65f),.024f);
        wing.Panel("wainscot441",new Vector3(-25.8f,8.82f,67.22f),new Vector3(12.21f,.092f,.38f),.018f);
        wing.Panel("stone441",new Vector3(-25.8f,5.405f,67.21f),new Vector3(12.18f,.014f,4.63f));
        foreach(float x in new[]{-30.5f,-26.3f,-22.0f})
            Module441(root,"Fluorescent","Đèn trục phòng trực",new Vector3(x,8.73f,67.18f),darkness:x==-26.3f);
        for(int n=0;n<4;n++)
        {
            float z=90.75f+n*1.60f;
            wing.Panel("deepTeal441",new Vector3(-41.53f,11.30f,z),new Vector3(.18f,.98f,1.54f),.019f);
            wing.Panel("Metal032",new Vector3(-41.29f,13.55f,z),new Vector3(.31f,.14f,1.56f),.013f);
        }
        wing.Finish();
        foreach(float z in new[]{91.55f,93.36f,95.17f})
        {
            Module441(root,"NetworkRack","Tủ mạng cơ khí có patch panel",new Vector3(-40.38f,10.80f,z),-90);
            Collision43(root,"Thân tủ rack tầng 3",new Vector3(-40.38f,11.86f,z),new Vector3(.79f,2.12f,.64f));
        }
        Module441(root,"FuseCabinet","Tủ điện vỏ gập",new Vector3(-41.01f,10.8f,96.57f),-90);
        PanelSign43(root,"Network441","TỦ MẠNG T3\nKỸ THUẬT VIÊN MỚI ĐƯỢC TIẾP CẬN",new Vector3(-41.27f,13.03f,92.47f),Quaternion.Euler(0,-90,0),1.70f,.41f,Art441);
        Practical43(root,"Ánh đèn kỹ thuật cục bộ",new Vector3(-40.3f,13.41f,93.68f),1.20f,5.7f,new Color(.71f,.83f,1f));
    }

    private static void CampusEnvironment441(Scene scene, Transform root)
    {
        var architecture=Group(root,"Trục cổng, T3 và phòng hành chính");
        var facade=new BlockMesh43(architecture,"Hệ cột ốp, loggia, thông gió và đường thoát nước","Campus-elevations",Art441);
        foreach(var face in new[]{(x:0f,z:.19f,width:20f,lo:1,hi:3,dir:1f),(x:16f,z:53.82f,width:12f,lo:1,hi:2,dir:-1f)})
        {
            for(int i=0;i<5;i++)
            {
                float x=face.x+(i-2)*face.width*.208f;
                if(i!=2) facade.Panel("redClay441",new Vector3(x,face.hi*1.5f,face.z+face.dir*.12f),new Vector3(.83f,face.hi*3.03f,.69f),.045f);
                for(int f=face.lo;f<=face.hi;f++)
                {
                    float y=f*2.70f+.24f;
                    facade.Panel("stone441",new Vector3(x,y,face.z+face.dir*.45f),new Vector3(1.24f,.17f,.83f),.023f);
                    if(i%2!=0)
                    {
                        facade.Bar("Metal032",new Vector3(x+.32f,y-.6f,face.z+face.dir*.17f),new Vector3(x+.32f,y+1.45f,face.z+face.dir*.17f),.072f,.072f);
                        facade.Panel("wainscot441",new Vector3(x,y+.32f,face.z+face.dir*.33f),new Vector3(.68f,.47f,.24f),.035f);
                    }
                }
            }
            facade.Panel("stone441",new Vector3(face.x,3.13f,face.z+face.dir*1.28f),new Vector3(face.width*.61f,.24f,2.68f),.027f);
            for(int i=0;i<7;i++)
                facade.Panel("Plaster001",new Vector3(face.x+(i-3)*face.width*.087f,2.97f,face.z+face.dir*1.31f),new Vector3(.164f,.117f,2.58f),.012f);
        }
        foreach(float x in new[]{-14.82f,-9.16f})
        {
            facade.Panel("redClay441",new Vector3(x,1.68f,62.16f),new Vector3(.64f,3.36f,.62f),.029f);
            facade.Panel("stone441",new Vector3(x,3.40f,62.16f),new Vector3(.83f,.18f,.82f),.024f);
        }
        facade.Panel("Metal032",new Vector3(-12.0f,3.54f,62.18f),new Vector3(6.36f,.15f,1.03f),.020f);
        foreach(float z in new[]{12.7f,19.4f,26.1f,48.8f})
        foreach(float x in new[]{-4.4f,4.4f})
        {
            facade.Panel("stone441",new Vector3(x,.046f,z),new Vector3(.36f,.09f,4.87f),.01f);
            facade.Panel("charcoal",new Vector3(x+.22f,.031f,z),new Vector3(.115f,.041f,4.55f));
            for(int i=0;i<6;i++)
                facade.Panel("Metal032",new Vector3(x+.22f,.053f,z-.17f+i*.065f),new Vector3(.115f,.021f,.025f),.003f);
        }
        facade.Finish();
        Record441("Campus · loggia, mặt đứng theo nhịp cột, hiên có lớp trần, cổng và mép rãnh sân.");

        var publicRoot=Group(root,"Nhà xe và căng tin");
        Parking441(scene,publicRoot);
        Record441("Nhà xe · thay hệ mái xếp chồng bằng tôn gân, xà chung, chiếu sáng và bổ sung nhịp đỗ.");
        Canteen441(scene,publicRoot);
        Record441("Căng tin · quầy kéo đã đóng, phân quầy/bếp/khu ăn, ghế úp và đèn khu trực.");
        PrefabUtility.SaveAsPrefabAsset(root.gameObject,Art441+"/Campus late afternoon architecture.prefab");
    }

    private static void Parking441(Scene scene,Transform parent)
    {
        foreach(var r in All<MeshRenderer>(scene))
        {
            var path=FullPath44(r.transform);
            if(path.Contains("/Nhà xe hai nhịp, xà và mái gấp/") ||
                path.Contains("/Giằng thép dưới tôn nhà xe/") ||
                path.Contains("/Bicycle and scooter shelter/Steel portal frames") && (r.name=="glazing" || r.name=="aluminium"))
                r.enabled=false;
        }
        var root=Group(parent,"Nhà xe sinh viên · khung thép và mái tôn");
        var poles=new BlockMesh43(root,"Khung chịu lực và vạch phân ô","Parking-frame",Art441);
        foreach(float x in new[]{1.90f,4.92f,7.94f,10.96f,13.98f})
        {
            Module441(root,"CorrugatedBay","Tấm mái tôn có xà gồ",new Vector3(x,3.22f,37.61f));
            foreach(float z in new[]{34.74f,40.48f})
            {
                poles.Panel("deepTeal441",new Vector3(x,1.57f,z),new Vector3(.125f,3.14f,.125f),.013f);
                poles.Panel("stone441",new Vector3(x,.21f,z),new Vector3(.25f,.42f,.23f),.020f);
                poles.Bar("Metal032",new Vector3(x,2.55f,z),new Vector3(x,3.115f,z+(37.6f-z)*.22f),.075f,.075f);
            }
            Module441(root,"Fluorescent","Đèn xà nhà xe",new Vector3(x,2.98f,38.90f),90,darkness: x==4.92f || x==10.96f);
        }
        for(int i=0;i<15;i++)
        {
            float x=.42f+i*.91f;
            poles.Panel("paint",new Vector3(x,.018f,37.72f),new Vector3(.061f,.022f,2.30f),.006f);
        }
        poles.Panel("Asphalt012",new Vector3(7.93f,.012f,37.57f),new Vector3(15.28f,.023f,5.77f));
        poles.Finish();
        var source=All<Renderer>(scene).FirstOrDefault(r=>r.name=="ParkedScooterB(Clone)");
        if (source)
        {
            for(int i=0;i<3;i++)
            {
                var bike=Object.Instantiate(source.gameObject,root);
                bike.name="Xe máy khu gửi B";
                bike.transform.SetPositionAndRotation(new Vector3(1.02f+i*.91f,source.transform.position.y,37.67f+.13f*i),
                    Quaternion.AngleAxis(9f*i-13f,Vector3.up)*source.transform.rotation);
                bike.transform.localScale=source.transform.lossyScale;
                foreach (var c in bike.GetComponentsInChildren<Collider>()) c.enabled=false;
            }
        }
        Practical43(root,"Hắt dưới tôn khu A",new Vector3(2.40f,2.86f,38.3f),1.48f,6.7f,new Color(.68f,.79f,.88f));
        Practical43(root,"Hắt dưới tôn khu B",new Vector3(11.5f,2.86f,38.3f),1.6f,6.7f,new Color(.66f,.79f,.87f));
    }

    private static void Canteen441(Scene scene, Transform parent)
    {
        var root=Group(parent,"Căng tin · quầy đóng và khu ăn");
        foreach(var r in All<MeshRenderer>(scene))
        {
            string path=FullPath44(r.transform);
            if(path.Contains("/Bếp phía sau và nhịp mái khu ăn/") &&
               r.bounds.size.x>8f && r.bounds.center.y>2.8f) r.enabled=false;
            if(path.Contains("/Ghế bàn ăn/") && r.bounds.center.z>41.5f) r.enabled=false;
        }
        var build=new BlockMesh43(root,"Nền khu ăn, ngăn bếp ốp gạch và cột thép","Canteen-structure",Art441);
        build.Panel("stone441",new Vector3(23.25f,.149f,41.09f),new Vector3(9.11f,.021f,5.86f));
        build.Panel("wainscot441",new Vector3(23.27f,.83f,43.88f),new Vector3(9.07f,1.60f,.12f),.013f);
        for (int i=0;i<3;i++)
        {
            float x=20.18f+i*3.03f;
            Module441(root,"CorrugatedBay","Mái tôn khu ăn",new Vector3(x,3.12f,41.09f));
            Module441(root,"Fluorescent","Đèn ăn cuối ngày",new Vector3(x,2.885f,41.4f),darkness:i!=1);
            build.Panel("redClay441",new Vector3(x,1.19f,43.72f),new Vector3(.28f,2.19f,.20f),.016f);
        }
        build.Finish();
        Module441(root,"CanteenHatch","Quầy cửa cuốn · trả khay",new Vector3(22.03f,.16f,43.43f));
        foreach(float x in new[]{20.59f,24.45f})
        {
            foreach(float side in new[]{-.37f,.37f})
                SchoolMesh43("StudentChair",root,"Ghế đã úp lên bàn",new Vector3(x+side,1.13f,42.02f),
                    new Vector3(.43f,.84f,.44f),Quaternion.Euler(0,side>0?170:13,180));
        }
        ConfirmedModel43(root,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Tableware_DinnerPlate_clean.fbx","Đĩa còn lại sau ca tối",
            new Vector3(26.54f,.917f,43.33f),new Vector3(.25f,.035f,.25f),Quaternion.identity);
        PanelSign43(root,"CanteenHours441","QUẦY CƠM SINH VIÊN\nĐÃ ĐÓNG   •   TRẢ KHAY BÊN PHẢI",new Vector3(22.03f,2.48f,43.16f),Quaternion.identity,2.36f,.45f,Art441);
        Practical43(root,"Đèn vệ sinh cuối ngày",new Vector3(23.43f,2.80f,41.77f),1.62f,5.7f,new Color(.92f,.71f,.46f));
    }

    private static void RegistryEnvironment441(Scene scene, Transform root)
    {
        var build=new BlockMesh43(root,"Trần thả, sàn phân luồng, vách tiền sảnh","Registry-architecture",Art441);
        build.Panel("stone441",new Vector3(0,.006f,11.95f),new Vector3(15.71f,.016f,23.68f));
        build.Panel("Plaster001",new Vector3(0,4.17f,12),new Vector3(15.64f,.105f,23.65f),.019f);
        foreach(float z in new[]{2.04f,6.54f,11.04f,15.54f,20.04f})
        {
            build.Panel("Metal032",new Vector3(0,4.101f,z),new Vector3(15.66f,.016f,.045f));
            foreach (float x in new[]{-5.12f,.04f,5.20f})
                Module441(root,"Fluorescent","Đèn trần phòng hành chính",new Vector3(x,4.054f,z),darkness: z!=6.54f && z!=15.54f);
        }
        foreach(float x in new[]{-7.78f,7.78f})
        {
            build.Panel("wainscot441",new Vector3(x,.48f,11.97f),new Vector3(.11f,.94f,23.5f),.012f);
            build.Panel("stone441",new Vector3(x,.091f,11.96f),new Vector3(.15f,.16f,23.65f),.012f);
        }
        foreach(float x in new[]{-4.97f,-3.98f,-2.99f,-2f,-1.01f})
            build.Panel("cane",new Vector3(x,.70f,11.394f),new Vector3(.961f,1.36f,.11f),.032f);
        build.Panel("stone441",new Vector3(-2.99f,1.398f,11.42f),new Vector3(5.01f,.072f,.228f),.018f);
        build.Panel("wainscot441",new Vector3(5.94f,1.44f,13.70f),new Vector3(3.77f,.98f,.115f),.024f);
        build.Finish();
        foreach(var r in All<MeshRenderer>(scene))
        {
            var p=FullPath44(r.transform);
            if (p.Contains("V44 Complete · phòng hành chính") && p.Contains("Vách khu chờ") &&
                (r.name=="glazing" || r.name=="aluminium")) r.enabled=false;
        }
        foreach(float x in new[]{-4.93f,-3.96f,-2.99f,-2.02f,-1.05f})
            Module441(root,"ServiceWindow","Kính với khe giao dịch thấp",new Vector3(x,1.396f,11.35f),0,new Vector3(.93f,1,1));
        foreach(float z in new[]{4.75f,8.65f,17.12f})
            Module441(root,"WindowBay","Cửa sổ sâu cuối khu chờ",new Vector3(7.77f,.60f,z),90,new Vector3(.99f,.93f,.93f));
        PanelSign43(root,"RegistryWindows441","TIẾP NHẬN HỒ SƠ\n01  XÁC NHẬN    •    02  TRẢ KẾT QUẢ",new Vector3(-2.99f,2.57f,11.29f),Quaternion.identity,3.18f,.35f,Art441);
        Practical43(root,"Đèn hồ sơ 01",new Vector3(-3.82f,2.46f,11.82f),1.45f,5.2f,new Color(.96f,.78f,.57f));
        Practical43(root,"Đèn hồ sơ 02",new Vector3(-1.85f,2.46f,11.82f),1.34f,5.2f,new Color(.96f,.78f,.57f));
        foreach(var l in All<Light>(scene).Where(l=>l.name=="Office_Light")){l.intensity*=.55f;l.range=Mathf.Min(l.range,7.2f);}
        Record441("Phòng Đào tạo · hạ trần, phân vùng chờ và làm hồ sơ, thay mặt quầy gỗ, kính khe giao dịch và đèn cục bộ.");
    }
}

