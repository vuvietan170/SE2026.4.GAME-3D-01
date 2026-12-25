using System;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private static void BuildTeachingBlock43(Scene scene,Transform root)
    {
        var ground=Group(root,"Ground floor · learning street and classrooms");
        RebuildGroundHall43(scene,ground);
        RebuildSchoolroom43(scene,ground,"A101",17f);
        RebuildSchoolroom43(scene,ground,"A102",35f);
        RebuildSchoolroom43(scene,ground,"LAB",53f);
        RebuildLabStations43(scene,ground);
        RebuildUpperHall43(scene,root,2);
        RebuildUpperHall43(scene,root,3);
        StairLandings43(scene,root);
        var film=All<MidnightCinematic>(scene).Single();
        if(!film.campusSet)throw new InvalidOperationException("Cinematic campus is not bound.");
        RetireCampusRenderers43(film.campusSet.GetComponentsInChildren<MeshRenderer>(true),180);
        var scenery=AssetDatabase.LoadAssetAtPath<GameObject>(SharedCampus43);
        if(!scenery)throw new InvalidOperationException("Shared campus geometry missing.");
        var filmGeometry=(GameObject)PrefabUtility.InstantiatePrefab(scenery,film.campusSet);
        filmGeometry.transform.localPosition=Vector3.zero;
        filmGeometry.transform.localRotation=Quaternion.identity;
        film.campusCamera.position=new Vector3(-19.80f,184.08f,29.95f);
        film.campusLook.position=new Vector3(2.80f,182.08f,37.25f);
        if(film.sun){film.sun.transform.rotation=Quaternion.Euler(32f,-39f,0);film.sun.intensity=1.08f;}
        if(film.daytimeWall)
        {
            film.daytimeWall.color=new Color(.66f,.656f,.602f);
            EditorUtility.SetDirty(film.daytimeWall);
        }
        Debug.Log("[V43 reconstruction] Three different storey shells, renewed LAB workstations and a new campus tracking angle.");
    }

    private static void RebuildGroundHall43(Scene scene,Transform root)
    {
        foreach(var old in All<MeshRenderer>(scene).Where(r=>r.name.StartsWith("Hall Suspended Ceiling",StringComparison.Ordinal) ||
            r.name.StartsWith("Hall Vinyl",StringComparison.Ordinal)))
            old.enabled=false;
        foreach(var light in All<Light>(scene).Where(l=>l.name=="Mixed light at fixture" &&
            Mathf.Abs(l.transform.position.x)<1f && l.transform.position.z is >5f and <63f))
            light.intensity*=.25f;
        // Keep exposed thresholds at both ends. The bulkheads stop before every flight and the vestibule.
        for(int sector=0;sector<6;sector++)
        {
            float start=sector*9.8f,end=start+9.8f;
            var span=new BlockMesh43(root,$"Interlocking T3 learning street bay {sector+1}","GroundBay"+sector);
            span.Panel("terrazzo",new Vector3(0,.014f,(start+end)*.5f),new Vector3(13.92f,.028f,9.795f),.003f);
            foreach(float side in new[]{-1f,1f})
            {
                span.Panel("navy",new Vector3(side*5.45f,.032f,(start+end)*.5f),new Vector3(.14f,.012f,9.78f),.002f);
                span.Panel("plaster",new Vector3(side*5.96f,3.402f,(start+end)*.5f),new Vector3(2.06f,.22f,9.8f));
                span.Panel("concrete",new Vector3(side*4.98f,3.47f,(start+end)*.5f),new Vector3(.15f,.36f,9.80f));
                span.Panel("aluminium",new Vector3(side*4.85f,3.41f,(start+end)*.5f),new Vector3(.091f,.10f,9.74f));
                span.Panel("coldLamp",new Vector3(side*5.52f,3.279f,start+3.7f),new Vector3(.12f,.039f,1.63f),.007f);
                span.Panel("concrete",new Vector3(side*6.87f,2.98f,start+.49f),new Vector3(.28f,5.94f,.46f));
                span.Panel("darkgreen",new Vector3(side*6.68f,.45f,start+.49f),new Vector3(.44f,.90f,.53f));
            }
            span.Panel("plaster",new Vector3(0,4.18f,(start+end)*.5f),new Vector3(10.05f,.16f,9.80f));
            span.Panel("concrete",new Vector3(0,3.93f,start+.60f),new Vector3(10f,.42f,.31f));
            span.Panel("concrete",new Vector3(0,3.93f,end-.22f),new Vector3(10f,.42f,.31f));
            span.Panel("charcoal",new Vector3(0,4.08f,start+3.89f),new Vector3(.41f,.09f,1.74f));
            if(sector%3!=1)
                span.Panel(sector%3==0?"warmLamp":"coldLamp",new Vector3(0,4.013f,start+3.89f),
                    new Vector3(.30f,.05f,1.56f));
            span.Finish();
            if(sector%3!=1)
                Practical43(root,"T3 occupied fluorescent bank "+sector,new Vector3(0,3.88f,start+3.9f),
                    4.4f,8f,sector%3==0?new Color(.96f,.88f,.69f):new Color(.69f,.81f,.94f));
        }
        PanelSign43(root,"TeachingDirectory","TẦNG 1  •  GIẢNG ĐƯỜNG\nA101   |   A102   |   PHÒNG MÁY LAB",
            new Vector3(-6.76f,1.71f,52.6f),Quaternion.Euler(0,-90,0),1.85f,.63f);
        SchoolMesh43("CorkBoard",root,"Bảng lịch học và sinh hoạt",new Vector3(-6.77f,1.72f,33.76f),
            new Vector3(1.55f,.9f,.092f),Quaternion.Euler(0,-90,0));
        SchoolMesh43("FireAlarm",root,"Nút báo cháy lối ngang",new Vector3(-6.83f,1.38f,31.71f),
            new Vector3(.15f,.15f,.15f),Quaternion.Euler(0,-90,0));
    }

    private static void RebuildSchoolroom43(Scene scene,Transform parent,string room,float z)
    {
        var root=Group(parent,room+" · teaching room with acoustic ceiling and window wall");
        var shape=new BlockMesh43(root,"Suspended room ceiling and perimeter lining",room+"RoomStructure");
        // The center roof remains high over the door swings and cinema camera, while the perimeter is lowered.
        shape.Panel("plaster",new Vector3(15f,4.18f,z),new Vector3(15.84f,.15f,13.81f));
        shape.Panel("concrete",new Vector3(22.37f,3.72f,z),new Vector3(1.13f,.37f,13.83f));
        shape.Panel("concrete",new Vector3(8.03f,3.81f,z),new Vector3(1.48f,.32f,13.83f));
        foreach(float side in new[]{-1f,1f})
        {
            shape.Panel("charcoal",new Vector3(15f,4.066f,z+side*3.53f),new Vector3(12.46f,.087f,.169f));
            shape.Panel("paint",new Vector3(15f,3.70f,z+side*6.81f),new Vector3(15.50f,.18f,.17f));
        }
        for(int span=0;span<5;span++)
        {
            float mark=z-5.33f+span*2.67f;
            shape.Panel("aluminium",new Vector3(22.89f,2.02f,mark),new Vector3(.105f,2.0f,.17f));
            shape.Panel("navy",new Vector3(22.82f,2.43f,mark+.36f),new Vector3(.14f,1.56f,.56f));
        }
        for(int i=0;i<6;i++)
        {
            float x=9.88f+i*2.01f;
            shape.Panel("aluminium",new Vector3(x,4.10f,z),new Vector3(.040f,.018f,13.74f),.003f);
        }
        for(int i=0;i<4;i++)
        {
            float x=i%2==0?12.42f:19.09f,z1=z+(i<2?-3.58f:3.7f);
            shape.Panel("charcoal",new Vector3(x,4.060f,z1),new Vector3(1.49f,.102f,.27f));
            if(room=="LAB"||i==1)
                shape.Panel("coldLamp",new Vector3(x,3.997f,z1),new Vector3(1.36f,.032f,.16f),.006f);
        }
        shape.Finish();
        foreach(var render in All<MeshRenderer>(scene).Where(r=>r.enabled &&
            r.name.StartsWith(room+" Suspended Ceiling",StringComparison.Ordinal)))
            render.enabled=false;
        if(room=="LAB")return;
        var board=SchoolMesh43("Chalkboard",root,"Bảng giảng có khay phấn",new Vector3(17.71f,2.07f,z-6.64f),
            new Vector3(4.87f,1.43f,.105f),Quaternion.Euler(0,180,0));
        SchoolMesh43("ProjectionScreen",root,"Hộp màn chiếu",new Vector3(17.69f,3.03f,z-6.53f),
            new Vector3(3.04f,.25f,.16f),Quaternion.Euler(0,180,0));
        SchoolMesh43("Projector",root,"Máy chiếu gắn trần",new Vector3(16.91f,3.79f,z-1.17f),
            new Vector3(.47f,.58f,.37f),NoTurn43);
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.enabled && !r.transform.IsChildOf(root) &&
            r.bounds.center.x is >14f and <21f && Mathf.Abs(r.bounds.center.z-(z-6.63f))<.58f &&
            r.bounds.center.y is >1.8f and <3.5f &&
            (r.name.Contains("Chalkboard")||r.name.Contains("ProjectionScreen"))))
            r.enabled=false;
        if(board)Practical43(root,"Ánh sáng bảng giảng",new Vector3(18.5f,3.51f,z-5.40f),2.25f,6.8f,new Color(.74f,.83f,1));
    }

    private static void RebuildLabStations43(Scene scene,Transform parent)
    {
        var root=Group(parent,"LAB · wired rows, management workstation and switch cabinets");
        var rows=All<Transform>(scene).Where(t=>t.name=="Máy trạm"&&t.gameObject.activeInHierarchy)
            .OrderBy(t=>t.GetComponentsInChildren<Renderer>().FirstOrDefault()?.bounds.center.z??0f).ToArray();
        int index=0;
        foreach(var row in rows)
        {
            var display=row.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.name=="Vỏ màn hình");
            if(!display)continue;
            var center=display.bounds.center;
            var desk=row.GetComponentsInChildren<Collider>().FirstOrDefault();
            string key="LABWorkcell"+index;
            var units=new BlockMesh43(root,"Gộp màn hình, case và dây cho chỗ "+(index+1),key);
            float x=center.x,z=center.z;
            float table=.768f;
            units.Panel("charcoal",new Vector3(x,1.124f,z),new Vector3(.58f,.35f,.066f));
            units.Panel(index%4==1?"glazing":"charcoal",new Vector3(x,1.130f,z+.042f),new Vector3(.532f,.30f,.021f),.006f);
            units.Panel("aluminium",new Vector3(x,1.007f,z-.064f),new Vector3(.052f,.23f,.052f));
            units.Panel("charcoal",new Vector3(x,table+.019f,z-.034f),new Vector3(.277f,.038f,.219f));
            units.Panel("charcoal",new Vector3(x+.55f,.277f,z+.19f),new Vector3(.191f,.514f,.424f));
            for(int slit=0;slit<11;slit++)
                units.Panel("aluminium",new Vector3(x+.55f,.075f+slit*.018f,z+.407f),new Vector3(.145f,.006f,.009f),.002f);
            units.Panel("coldLamp",new Vector3(x+.60f,.451f,z+.407f),new Vector3(.020f,.009f,.012f),.002f);
            units.Panel("charcoal",new Vector3(x-.075f,table+.015f,z+.39f),new Vector3(.419f,.032f,.155f),Quaternion.Euler(0,-4,0));
            for(int line=0;line<4;line++)
            for(int column=0;column<13;column++)
                units.Panel(line==0?"aluminium":"charcoal",new Vector3(x-.26f+column*.030f,table+.040f,z+.336f+line*.032f),
                    new Vector3(.0235f,.014f,.025f),.002f);
            units.Panel("charcoal",new Vector3(x+.27f,table+.024f,z+.38f),new Vector3(.055f,.041f,.102f));
            units.Panel("aluminium",new Vector3(x+.27f,table+.047f,z+.402f),new Vector3(.011f,.008f,.023f),.002f);
            units.Bar("charcoal",new Vector3(x,1.05f,z-.075f),new Vector3(x+.38f,table+.009f,z-.17f),.016f,.016f);
            units.Bar("charcoal",new Vector3(x+.38f,table+.009f,z-.17f),new Vector3(x+.56f,.508f,z-.085f),.017f,.017f);
            units.Panel("navy",new Vector3(x+.05f,.681f,z-.11f),new Vector3(1.27f,.058f,.10f));
            units.Finish();
            foreach(var render in row.GetComponentsInChildren<MeshRenderer>().Where(r=>
                r.name is "Vỏ màn hình" or "Mặt màn hình" or "Đế màn hình" or "Chân màn hình" or "Chuột" or "Bàn phím" or "Thùng máy"
                    or "Đèn thùng máy" || r.transform.parent?.name=="Phím nổi"))
                render.enabled=false;
            index++;
        }

        var rack=new BlockMesh43(root,"Two recessed patch cabinets near the east wall","LabNetworkWall");
        foreach(float z in new[]{51.36f,52.26f})
        {
            rack.Panel("charcoal",new Vector3(22.51f,1.33f,z),new Vector3(.59f,2.12f,.72f));
            for(int unit=0;unit<7;unit++)
            {
                rack.Panel("aluminium",new Vector3(22.19f,.52f+unit*.22f,z),new Vector3(.066f,.078f,.57f));
                rack.Panel("coldLamp",new Vector3(22.145f,.52f+unit*.22f,z-.19f),new Vector3(.014f,.025f,.085f),.003f);
            }
        }
        rack.Finish();
        if(index>0)
            Debug.Log($"[V43 reconstruction] {index} modeled LAB workstations, no change to cinematic desk contact marks.");
    }

    private static void RebuildUpperHall43(Scene scene,Transform root,int floor)
    {
        bool security=floor==2;
        var area=Group(root,security?"Tầng 2 · khu trực và bảo trì":"Tầng 3 · điều hành và dữ liệu");
        string key="Operations"+floor;
        var trim=security?"navy":"darkgreen";
        float y=security?5.4f:10.8f;
        float left=security?-41.8f:-41.8f,right=security?-16.02f:-22.22f;
        float front=security?65.0f:87.01f,back=security?75.8f:107.8f;
        // A different ceiling rhythm at each storey, clear of both stair mouths and the existing duct portals.
        var shape=new BlockMesh43(area,"Recessed service spines and wall work bays",key);
        if(security)
        {
            shape.Panel("plaster",new Vector3((left+right)*.5f,y+3.38f,68.72f),new Vector3(right-left,.19f,6.37f));
            shape.Panel("concrete",new Vector3((left+right)*.5f,y+3.18f,65.47f),new Vector3(right-left,.22f,.77f));
            for(int bay=0;bay<5;bay++)
            {
                float x=-39.7f+bay*4.6f;
                shape.Panel("aluminium",new Vector3(x,y+3.26f,68.4f),new Vector3(.072f,.094f,6.54f));
                shape.Panel(trim,new Vector3(x,y+.47f,65.03f),new Vector3(4.25f,.89f,.083f));
                shape.Panel("charcoal",new Vector3(x,y+3.222f,66.62f),new Vector3(1.78f,.105f,.235f));
                if(bay%2==0)
                {
                    shape.Panel("coldLamp",new Vector3(x,y+3.146f,66.62f),new Vector3(1.64f,.043f,.124f));
                    Practical43(area,"T2 service task light "+bay,new Vector3(x,y+3.06f,66.63f),3.05f,6.8f,new Color(.62f,.76f,.97f));
                }
            }
            PanelSign43(area,key+"DeskSign","TẦNG 2   ·   PHÒNG TRỰC",new Vector3(-24.26f,y+2.51f,65.12f),
                Quaternion.Euler(0,180,0),1.81f,.345f);
        }
        else
        {
            for(int bay=0;bay<6;bay++)
            {
                float z=88.59f+bay*3.13f;
                shape.Panel("plaster",new Vector3(-38.9f,y+3.42f,z),new Vector3(5.64f,.21f,3.13f));
                shape.Panel("plaster",new Vector3(-26.72f,y+3.42f,z),new Vector3(8.84f,.21f,3.13f));
                shape.Panel("charcoal",new Vector3(-41.64f,y+3.21f,z),new Vector3(.27f,.24f,3.13f));
                shape.Panel(trim,new Vector3(-41.78f,y+.49f,z),new Vector3(.17f,.92f,3.09f));
                shape.Panel("aluminium",new Vector3(-41.67f,y+2.88f,z),new Vector3(.19f,.16f,3.116f));
                shape.Panel("charcoal",new Vector3(-37.46f,y+3.286f,z),new Vector3(1.35f,.10f,.28f));
                if(bay%3!=1)
                {
                    shape.Panel(bay==3?"warmLamp":"coldLamp",new Vector3(-37.46f,y+3.216f,z),new Vector3(1.29f,.039f,.15f));
                    Practical43(area,"T3 technical strip "+bay,new Vector3(-37.45f,y+3.07f,z),3.62f,6.2f,
                        bay==3?new Color(1,.79f,.55f):new Color(.75f,.84f,1));
                }
            }
            PanelSign43(area,key+"DataSign","TẦNG 3   ·   KHO DỮ LIỆU",new Vector3(-41.82f,y+2.48f,90.65f),
                Quaternion.Euler(0,-90f,0),1.95f,.32f);
        }
        shape.Finish();
    }

    private static void StairLandings43(Scene scene,Transform root)
    {
        foreach(var mark in All<TextMesh>(scene).Where(t=>t.transform.position.y is <15.35f and >2.0f))
        {
            var x=mark.transform.position;
            bool stair=x.z>61&&x.z<92&&x.x<4&&x.x>-45;
            if(!stair || !mark.TryGetComponent(out MeshRenderer renderer) ||
                renderer.bounds.size.magnitude<1.15f)continue;
            if(!mark.GetComponent<PhysicalScreenText>())mark.gameObject.AddComponent<PhysicalScreenText>();
            if(mark.text.Contains("TẦNG",StringComparison.OrdinalIgnoreCase))renderer.enabled=false;
        }
        PanelSign43(root,"StairOne","01  ·  SẢNH T3",new Vector3(-2.75f,2.45f,64.63f),NoTurn43,1.38f,.30f);
        PanelSign43(root,"StairTwo","02  ·  AN NINH",new Vector3(-19.23f,7.91f,65.12f),Quaternion.Euler(0,180,0),1.48f,.33f);
        PanelSign43(root,"StairThree","03  ·  ĐIỀU HÀNH",new Vector3(-38.57f,13.34f,87.01f),Quaternion.Euler(0,180,0),1.37f,.32f);
    }

    private static void BuildRegistry43(Scene scene,Transform root)
    {
        var zone=Group(root,"Registry • public queue, service wicket and file office");
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.enabled))
        {
            if(r.name is "Reception_Counter" or "Reception service bay upright" or "Reception bay lintel" or "Counter task ribbon")
                r.enabled=false;
            if(r.name=="Suspended reception soffit")r.enabled=false;
        }
        var furniture=new BlockMesh43(zone,"Glazed service shutters with low writing ledge and laminate", "RegistryService");
        furniture.Panel("cane",new Vector3(-3,.56f,12),new Vector3(5f,1.12f,1f));
        furniture.Panel("concrete",new Vector3(-3,1.13f,11.96f),new Vector3(5.13f,.091f,1.07f));
        furniture.Panel("charcoal",new Vector3(-3,.08f,11.492f),new Vector3(4.99f,.12f,.10f));
        furniture.Panel("cane",new Vector3(-3,.90f,11.36f),new Vector3(3.12f,.068f,.28f));
        furniture.Panel("navy",new Vector3(-3,2.43f,11.50f),new Vector3(5.10f,.36f,.14f));
        furniture.Panel("warmLamp",new Vector3(-3,2.227f,11.65f),new Vector3(3.42f,.042f,.15f));
        foreach(float x in new[]{-5.50f,-3.62f,-2.39f,-.5f})
            furniture.Panel("aluminium",new Vector3(x,1.710f,11.51f),new Vector3(.061f,1.19f,.09f));
        furniture.Panel("aluminium",new Vector3(-4.52f,1.917f,11.51f),new Vector3(1.89f,.051f,.09f));
        furniture.Panel("aluminium",new Vector3(-1.47f,1.917f,11.51f),new Vector3(1.87f,.051f,.09f));
        furniture.Panel("plaster",new Vector3(-3,2.70f,12.38f),new Vector3(5.12f,.20f,1.90f));
        furniture.Finish();
        PanelSign43(zone,"RegistryQueueHeader","TIẾP NHẬN HỒ SƠ",new Vector3(-3,2.432f,11.418f),NoTurn43,3.3f,.33f);
        PanelSign43(zone,"RegistryWindowA","01  ·  GIẤY XÁC NHẬN",new Vector3(-4.56f,1.914f,11.455f),NoTurn43,1.57f,.24f);
        PanelSign43(zone,"RegistryWindowB","02  ·  HỒ SƠ SINH VIÊN",new Vector3(-1.49f,1.914f,11.455f),NoTurn43,1.54f,.24f);
        var partitions=new BlockMesh43(zone,"Zoned waiting area and records wing","RegistryPartitions");
        partitions.Panel("plaster",new Vector3(-5.84f,1.06f,16.05f),new Vector3(.16f,2.11f,7.22f));
        partitions.Panel("darkgreen",new Vector3(-5.72f,.42f,16.05f),new Vector3(.11f,.82f,7.22f));
        partitions.Panel("aluminium",new Vector3(-5.84f,2.16f,16.05f),new Vector3(.19f,.12f,7.22f));
        partitions.Panel("plaster",new Vector3(5.96f,.81f,13.81f),new Vector3(3.86f,1.60f,.18f));
        partitions.Panel("darkgreen",new Vector3(6.01f,.42f,13.71f),new Vector3(3.68f,.81f,.10f));
        partitions.Panel("aluminium",new Vector3(6.01f,1.62f,13.81f),new Vector3(3.84f,.093f,.25f));
        partitions.Panel("terrazzo",new Vector3(3.87f,.018f,7.3f),new Vector3(7.53f,.044f,12.05f),.005f);
        partitions.Finish();
        Collision43(zone,"registry staff partition",new Vector3(-5.84f,1.06f,16.05f),new Vector3(.16f,2.11f,7.19f));
        Collision43(zone,"waiting partition",new Vector3(5.96f,.80f,13.81f),new Vector3(3.83f,1.60f,.17f));
        for(int index=0;index<4;index++)
        {
            float z=7.95f+index*.72f;
            SchoolMesh43("StudentChair",zone,"Ghế chờ hồ sơ",new Vector3(6.55f,.438f,z),
                new Vector3(.51f,.876f,.56f),Quaternion.Euler(0,-90f,0));
        }
        SchoolMesh43("TeacherDesk",zone,"Bàn kiểm tra hồ sơ",new Vector3(-3.59f,.395f,15.75f),
            new Vector3(1.64f,.79f,.68f),NoTurn43);
        ConfirmedModel43(zone,"Assets/ThirdParty/WorldV40/Office/DeskPrinter.fbx","Máy in văn phòng",
            new Vector3(-3.99f,.92f,15.68f),new Vector3(.43f,.24f,.37f),Quaternion.Euler(0,180f,0));
        SchoolMesh43("Paper",zone,"Hồ sơ trên bàn tiếp nhận",new Vector3(-4.50f,1.193f,11.96f),
            new Vector3(.30f,.042f,.23f),Quaternion.Euler(0,13f,0));
        SchoolMesh43("Binder",zone,"Sổ giao nhận hồ sơ",new Vector3(-2.01f,.95f,11.35f),
            new Vector3(.25f,.047f,.21f),Quaternion.Euler(0,-12f,0));
        PanelSign43(zone,"RegistryWaiting","KHU CHỜ  ·  VUI LÒNG LẤY SỐ",new Vector3(5.95f,1.32f,13.691f),NoTurn43,2.10f,.29f);
        var archive=Group(zone,"Records cupboard at the back of the service lane");
        var cabinet=new BlockMesh43(archive,"Steel archive cabinet and binder shelves","RegistryCabinet");
        cabinet.Panel("aluminium",new Vector3(-4.79f,.99f,20.77f),new Vector3(1.14f,1.95f,.55f));
        cabinet.Panel("charcoal",new Vector3(-4.79f,1.318f,20.472f),new Vector3(1.042f,1.18f,.065f));
        for(int row=0;row<3;row++)
        {
            cabinet.Panel("aluminium",new Vector3(-4.79f,.83f+row*.39f,20.411f),new Vector3(1.051f,.051f,.135f));
            for(int col=0;col<4;col++)
                cabinet.Panel(col%2==0?"navy":"cane",new Vector3(-5.19f+.21f*col,.991f+row*.39f,20.426f),
                    new Vector3(.18f,.27f,.11f));
        }
        cabinet.Finish();
        var pivot=Marker43(archive,"Archive cabinet door hinge",new Vector3(-5.342f,1.30f,20.365f));
        var door=new BlockMesh43(pivot,"Pivoted steel cabinet leaf","RegistryCabinetLeaf");
        door.Panel("aluminium",new Vector3(-4.80f,1.32f,20.361f),new Vector3(1.07f,1.18f,.041f));
        door.Panel("charcoal",new Vector3(-4.31f,1.34f,20.313f),new Vector3(.041f,.21f,.052f),.007f);
        door.Finish();
        var horror=All<MidnightEvent>(scene).SingleOrDefault(e=>e.eventIndex==9);
        if(horror)
        {
            horror.scenicDoor=pivot;
            var serialized=new SerializedObject(horror);
            serialized.FindProperty("scenicDoorAngle").floatValue=53f;
            var emitter=serialized.FindProperty("cueAnchor").objectReferenceValue as Transform;
            if(emitter)emitter.position=pivot.position+Vector3.right*.34f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        Practical43(zone,"Góc chờ ánh sáng dịu",new Vector3(5.91f,3.5f,10.1f),2.45f,6.7f,new Color(.76f,.84f,1));
        Practical43(zone,"Máng sáng nhận hồ sơ",new Vector3(-3f,2.19f,11.7f),2.12f,5.21f,new Color(1,.83f,.58f));
    }
}
