using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void Rebuild44PublicSpaces()
    {
        foreach (var path in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(path)]=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));

        Finishes43["Metal032"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Metal032.mat");
        Finishes43["Plaster001"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Plaster001.mat");
        Save44("Campus", RebuildCampus44);
        Save44("Floor01", RebuildLabAndTechnical44);
        Save44("TrainingOffice", RebuildOffice44);
        AssetDatabase.SaveAssets();
    }

    private static void Save44(string name,Action<Scene> edit)
    {
        var scene=Open(name);
        var snapshot=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        edit(scene);
        if(!snapshot.IsSubsetOf(Snapshot(scene))) throw new InvalidDataException("Unexpected binding change in "+name);
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
    }

    private static void RebuildCampus44(Scene scene)
    {
        var shared=new GameObject("V44 Complete · trục Campus và công trình nền").transform;
        var city=new BlockMesh43(shared,"Đường phố, vỉa hè, hiên liên kết và mặt đứng","Campus-street",CompleteArt);
        city.Panel("charcoal",new Vector3(0,-.059f,70.4f),new Vector3(79f,.12f,10.7f));
        city.Panel("concrete",new Vector3(0,.06f,64.8f),new Vector3(79f,.16f,1.82f));
        city.Panel("concrete",new Vector3(0,.06f,76.1f),new Vector3(79f,.16f,1.90f));
        for(int i=0;i<10;i++)
            city.Panel("paint",new Vector3(-34f+i*7.59f,.011f,71.1f),new Vector3(1.69f,.021f,.09f),.005f);

        // Retain the gate and approach, but give the skyline layers of occupied buildings.
        foreach(var item in new[]{(-30f,19f,4),(4f,20f,5),(30f,16f,3)})
        {
            var (x,w,floors)=item;
            float height=floors*3.13f;
            city.Panel("plaster",new Vector3(x,height*.5f,82.7f),new Vector3(w,height,10f),.12f);
            city.Panel("concrete",new Vector3(x,height+.18f,82.7f),new Vector3(w+.75f,.36f,10.67f),.05f);
            for(int floor=0;floor<floors;floor++)
            {
                float y=1.51f+floor*3.13f;
                for(int window=0;window<5;window++)
                {
                    float cx=x+(window-2)*w*.176f;
                    city.Panel("charcoal",new Vector3(cx,y,77.66f),new Vector3(2.37f,1.79f,.22f),.048f);
                    city.Panel((floor+window)%4==0?"glazing":"navy",new Vector3(cx,y+.05f,77.535f),new Vector3(2.08f,1.47f,.045f),.02f);
                    city.Panel("aluminium",new Vector3(cx,y,77.499f),new Vector3(.053f,1.47f,.048f));
                    city.Panel("concrete",new Vector3(cx,y-.9f,77.37f),new Vector3(2.62f,.13f,.79f),.035f);
                }
            }
        }

        foreach(float x in new[]{-23.9f,24.10f})
        {
            city.Panel("charcoal",new Vector3(x,3.26f,24.5f),new Vector3(2.35f,.125f,23.0f),.02f);
            for(int p=0;p<5;p++)
            {
                float z=13.18f+p*5.51f;
                foreach(float side in new[]{-.90f,.90f})
                {
                    city.Panel("Metal032",new Vector3(x+side,1.61f,z),new Vector3(.105f,3.22f,.105f),.018f);
                    city.Bar("Metal032",new Vector3(x+side,2.55f,z),new Vector3(x+side,3.18f,z+.62f),.069f,.069f);
                }
                city.Panel("Metal032",new Vector3(x,3.152f,z),new Vector3(2.11f,.12f,.134f),.012f);
            }
        }
        city.Finish();

        // Move camera-facing sign panels off the route while preserving the discovery object and collider.
        foreach(var board in All<TextMesh>(scene).Where(t=>t.text.Contains("PHÒNG ĐÀO TẠO") && t.text.Contains("ĐÔNG BẮC")))
        {
            var renderer=board.GetComponent<Renderer>();
            if(!renderer||!renderer.enabled||renderer.bounds.size.x>9f)continue;
            Transform panel=board.transform.parent;
            var colliders=panel.GetComponentsInChildren<Collider>(true);
            if(colliders.Length==0) { panel.localScale*=.64f; panel.position+=Vector3.up*.41f; }
            else { board.transform.localScale*=.68f; }
        }
        RebuildCanteen44(shared);
        ExtendParking44(shared);
        PrefabUtility.SaveAsPrefabAsset(shared.gameObject,CompleteArt+"/Campus public spaces.prefab");
    }

    private static void RebuildCanteen44(Transform parent)
    {
        var root=Group(parent,"Căng tin · sảnh ăn, ô phục vụ và bếp");
        var hull=new BlockMesh43(root,"Bếp phía sau và nhịp mái khu ăn","Canteen-dining",CompleteArt);
        hull.Panel("concrete",new Vector3(23.25f,.068f,41.0f),new Vector3(9.25f,.133f,6.12f),.018f);
        hull.Panel("plaster",new Vector3(23.27f,1.38f,44.03f),new Vector3(9.30f,2.76f,.18f),.019f);
        hull.Panel("charcoal",new Vector3(23.25f,2.95f,41.08f),new Vector3(9.57f,.16f,6.42f),Quaternion.Euler(2f,0,0),.025f);
        foreach(float x in new[]{18.73f,21.74f,24.77f,27.79f})
        {
            hull.Panel("charcoal",new Vector3(x,1.43f,38.27f),new Vector3(.125f,2.86f,.125f),.012f);
            hull.Panel("Metal032",new Vector3(x,2.84f,41.06f),new Vector3(.13f,.15f,5.9f),.012f);
        }
        // Serving screen and actual valley sink built into the preparation bench.
        hull.Panel("Metal032",new Vector3(26.8f,.87f,43.36f),new Vector3(1.64f,.088f,.60f),.03f);
        hull.Panel("charcoal",new Vector3(27.1f,.922f,43.36f),new Vector3(.51f,.028f,.37f),.04f);
        hull.Bar("aluminium",new Vector3(27.1f,.92f,43.58f),new Vector3(27.1f,1.19f,43.58f),.025f,.025f);
        hull.Bar("aluminium",new Vector3(27.1f,1.19f,43.58f),new Vector3(27.1f,1.19f,43.46f),.025f,.025f);
        hull.Finish();
        Collision43(root,"Tường hậu căng tin",new Vector3(23.27f,1.38f,44.03f),new Vector3(9.30f,2.76f,.18f));
        foreach(float x in new[]{20.59f,24.45f})
        foreach(float z in new[]{39.68f,42.02f})
        {
            var p=new Vector3(x,.44f,z);
            SchoolMesh43("DoubleDesk",root,"Bàn ăn sinh viên",p,new Vector3(1.76f,.74f,.68f),Quaternion.identity);
            Collision43(root,"Bàn ăn",p,new Vector3(1.73f,.74f,.65f));
            for(int side=-1;side<=1;side+=2)
                SchoolMesh43("StudentChair",root,"Ghế bàn ăn",p+Vector3.forward*(side*.65f),
                    new Vector3(.46f,.87f,.46f),Quaternion.Euler(0,side==1?180:0,0));
            ConfirmedModel43(root,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Tableware_DinnerPlate_clean.fbx","Đĩa men căng tin",
                p+new Vector3(.42f,.379f,.11f),new Vector3(.24f,.032f,.24f),Quaternion.identity);
        }
        ConfirmedModel43(root,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Prep_WorkTable1200_clean.fbx","Bàn sơ chế",
            new Vector3(26.58f,.51f,43.36f),new Vector3(1.46f,.86f,.62f),Quaternion.identity);
        ConfirmedModel43(root,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Cookware_GN11Pan65_clean.fbx","Khay trưng bày",
            new Vector3(26.21f,.958f,43.36f),new Vector3(.31f,.10f,.38f),Quaternion.identity);
        Prop44(root,"ceiling_fan","Quạt khu ăn",new Vector3(24.4f,2.61f,40.68f),new Vector3(1.12f,.33f,1.12f),0);
        PanelSign43(root,"DiningClosed","KHU ĂN UỐNG\nPHỤC VỤ ĐẾN 20:30",
            new Vector3(24.76f,2.56f,38.19f),Quaternion.identity,1.69f,.40f,CompleteArt);
        Practical43(root,"Đèn trực khu ăn",new Vector3(24.7f,2.72f,41.8f),1.5f,6.0f,new Color(.97f,.82f,.64f));
    }

    private static void ExtendParking44(Transform root)
    {
        var shade=new BlockMesh43(root,"Nhà xe hai nhịp, xà và mái gấp","Parking-extended",CompleteArt);
        float front=34.64f,back=40.36f;
        for(int i=0;i<20;i++)
        {
            float x=2.40f+i*.56f;
            shade.Panel(i%5==0?"navy":"Metal032",new Vector3(x,3.04f,37.5f),
                new Vector3(.559f,.050f,5.86f),Quaternion.Euler(2.7f,0,0),.012f);
        }
        foreach(float x in new[]{2.16f,5.83f,9.64f,13.06f})
        {
            shade.Bar("charcoal",new Vector3(x,2.86f,front),new Vector3(x,3.10f,back),.12f,.19f);
            shade.Bar("aluminium",new Vector3(x,2.23f,back),new Vector3(x,2.92f,back-.77f),.071f,.075f);
            shade.Panel("charcoal",new Vector3(x,1.36f,back),new Vector3(.14f,2.72f,.14f),.018f);
        }
        for(int i=0;i<4;i++)
            shade.Panel("coldLamp",new Vector3(2.85f+i*2.87f,2.86f,37.06f),new Vector3(1.12f,.049f,.087f),.016f);
        shade.Finish();
        PanelSign43(root,"ParkingBays","BÃI XE SINH VIÊN  /  A – B",new Vector3(7.38f,2.72f,34.55f),
            Quaternion.identity,2.50f,.28f,CompleteArt);
    }

    private static void RebuildLabAndTechnical44(Scene scene)
    {
        var root=scene.GetRootGameObjects().Single(g=>g.name=="V44 Complete · T3").transform;
        if(!root.GetComponentsInChildren<Collider>().Any(c=>c.name.Contains("Mặt và chân bàn")))
        {
            RebuildRoom44(scene,root,false,true);
            RebuildRoom44(scene,root,true,true);
        }
        var exterior=AssetDatabase.LoadAssetAtPath<GameObject>(CompleteArt+"/Campus public spaces.prefab");
        var film=All<MidnightCinematic>(scene).Single();
        if(exterior && film.campusSet)
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(exterior,film.campusSet);
            copy.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            film.campusCamera.position+=Vector3.up*.77f;
            film.campusLook.position+=Vector3.forward*2.4f;
        }
        var gate=All<MeshRenderer>(scene).Single(r=>r.name=="Chốt lối tắt trước báo động");
        var shutter=gate.bounds;
        var mechanism=new BlockMesh43(gate.transform,"Cửa chắn bảo trì · thép dập và ray dẫn","T3-service-shutter",CompleteArt);
        mechanism.Panel("Metal032",shutter.center,shutter.size*.98f,.032f);
        foreach(int side in new[]{-1,1})
        {
            var front=shutter.center+Vector3.forward*(side*shutter.extents.z);
            for(int slat=0;slat<7;slat++)
                mechanism.Panel("charcoal",front+new Vector3(0,(slat-3)*.138f,side*.012f),
                    new Vector3(shutter.size.x*.90f,.020f,.036f),.005f);
            mechanism.Panel("aluminium",front+new Vector3(0,.33f,side*.036f),new Vector3(.31f,.082f,.060f),.012f);
        }
        mechanism.Finish();
        gate.enabled=false;

        var media=new BlockMesh43(root,"LAB · dãy bảng, ô mạng và kệ chân máy","Lab-built-in",CompleteArt);
        media.Panel("charcoal",new Vector3(15.0f,2.25f,45.99f),new Vector3(5.35f,1.58f,.115f),.068f);
        media.Panel("Plaster001",new Vector3(15.0f,2.25f,46.068f),new Vector3(5.16f,1.40f,.046f),.026f);
        media.Panel("Metal032",new Vector3(15.0f,1.48f,46.12f),new Vector3(5.10f,.048f,.145f),.012f);
        for(int i=0;i<7;i++)
        {
            float z=47.30f+i*1.58f;
            media.Panel("charcoal", new Vector3(22.66f,2.19f,z),new Vector3(.14f,1.54f,1.28f),.037f);
            media.Panel("glazing", new Vector3(22.568f,2.23f,z),new Vector3(.050f,1.34f,1.09f),.026f);
            media.Panel("concrete", new Vector3(22.52f,1.40f,z),new Vector3(.34f,.086f,1.35f),.026f);
            media.Panel("Metal032", new Vector3(22.538f,2.22f,z),new Vector3(.08f,.047f,1.21f),.014f);
        }
        for(int i=0;i<5;i++)
        {
            float z=92.35f+i*1.46f;
            media.Bar("charcoal",new Vector3(-41.1f,13.68f,z),new Vector3(-37.1f,13.68f,z),.21f,.22f);
            media.Panel("Metal032",new Vector3(-38.76f,13.76f,z+.42f),new Vector3(.31f,.18f,.96f),.035f);
            media.Bar("Metal032",new Vector3(-38.77f,13.86f,z),new Vector3(-38.77f,14.25f,z),.056f,.059f);
        }
        media.Finish();
        PanelSign43(root,"LabBoard","MẠNG MÁY TÍNH  ·  CA THỰC HÀNH\nVLAN 20    /    KIỂM TRA KẾT NỐI TRƯỚC KHI NỘP BÀI",
            new Vector3(15f,2.22f,46.101f),Quaternion.Euler(0,180,0),4.93f,1.20f,CompleteArt);
        Debug.Log("[V44 Complete] LAB teaching wall, window frames and T3 suspended cable runs. A101 and A102 desks: "+
            root.GetComponentsInChildren<Collider>().Count(c=>c.name.Contains("Mặt và chân bàn")));
    }

    private static void RebuildOffice44(Scene scene)
    {
        var root=new GameObject("V44 Complete · phòng hành chính và khu chờ").transform;
        var joinery=new BlockMesh43(root,"Vách khu chờ, bàn biểu mẫu và giá hồ sơ","Office-admin",CompleteArt);
        for(int bay=0;bay<5;bay++)
        {
            float x=-4.99f+bay*.91f;
            joinery.Panel("Metal032",new Vector3(x-.40f,1.58f,11.50f),new Vector3(.051f,.95f,.060f),.008f);
            joinery.Panel("glazing",new Vector3(x,1.72f,11.51f),new Vector3(.82f,.68f,.032f),.011f);
            joinery.Panel("aluminium",new Vector3(x,2.06f,11.52f),new Vector3(.89f,.042f,.063f),.01f);
        }
        joinery.Panel("cane",new Vector3(6.86f,.89f,16.82f),new Vector3(.58f,.068f,2.60f),.032f);
        for(int i=0;i<3;i++)
        {
            float z=16.02f+i*.78f;
            joinery.Panel("Metal032",new Vector3(6.97f,.43f,z),new Vector3(.047f,.88f,.044f),.008f);
            joinery.Panel("paint",new Vector3(6.92f,1.29f,z),new Vector3(.058f,.48f,.61f),.016f);
        }
        joinery.Finish();
        Collision43(root,"Bàn điền hồ sơ",new Vector3(6.86f,.48f,16.82f),new Vector3(.58f,.94f,2.6f));
        for(int i=0;i<3;i++)
        {
            SchoolMesh43("Paper",root,"Phiếu điền thông tin sinh viên",new Vector3(6.79f,.937f,16.02f+i*.78f),
                new Vector3(.26f,.012f,.31f),Quaternion.Euler(0,90+i*8,0));
        }
        PanelSign43(root,"Forms","MẪU ĐƠN\nXÁC NHẬN SINH VIÊN  ·  CẤP LẠI THẺ",new Vector3(6.85f,1.76f,16.78f),
            Quaternion.Euler(0,90,0),1.67f,.46f,CompleteArt);
        Practical43(root,"Đèn khu hoàn thiện hồ sơ",new Vector3(6.20f,2.55f,16.8f),2.05f,4.8f,new Color(.99f,.85f,.65f));
    }

    public static void RebuildAndBuild44Complete()
    {
        Rebuild44PublicSpaces();
        V21T3Refinement.BuildExistingScene();
    }
}
