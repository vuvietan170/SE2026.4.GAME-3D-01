using System;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string SharedCampus43 = ReconstructionAssets43+"/Campus architecture.prefab";
    private static readonly string[] FormerPaths43 =
        {"Central_Walkway","Cross_Path","East_Walkway","West_Walkway","North_Path","Office_EntryPath","Gate_ApproachPath"};

    private static void BuildCampus43(Scene scene,Transform root)
    {
        var shared=Group(root,"Campus architecture shared with the opening");
        RetireCampusRenderers43(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)),0);
        CampusFacade43(shared,"T3",0,0,20,3,1);
        CampusFacade43(shared,"Registry",16,54,12,2,-1);
        CampusGround43(shared);
        CampusPerimeter43(shared);
        CampusService43(shared);
        CampusParking43(scene,shared);
        PrefabUtility.SaveAsPrefabAsset(shared.gameObject,SharedCampus43);

        Collision43(root,"booth rear",new Vector3(-17.9f,1.10f,63.08f),new Vector3(2.44f,2.2f,.22f));
        Collision43(root,"canteen sales counter",new Vector3(19.22f,.45f,35.97f),new Vector3(2.25f,.9f,.62f));
        Collision43(root,"canteen work bench",new Vector3(19.35f,.44f,38.39f),new Vector3(2.60f,.88f,.61f));
        foreach(float x in new[]{3.0f,8.2f,13.45f})
            Collision43(root,"parking post",new Vector3(x,1.24f,39.44f),new Vector3(.17f,2.48f,.17f));
        foreach(var light in All<Light>(scene).Where(l=>l.enabled && l.transform.position.y<7f))
        {
            if(light.type==LightType.Directional)
            {
                light.intensity=.15f;
                light.color=new Color(.66f,.75f,1);
            }
            else if(light.name=="Campus_Lamp")
            {
                light.color=new Color(1f,.81f,.55f);
                light.range=8.1f;
                light.intensity=2.18f;
            }
        }

        RenderSettings.ambientIntensity=.69f;
        RenderSettings.ambientLight=new Color(.048f,.064f,.092f);
        RenderSettings.fogColor=new Color(.021f,.034f,.058f);
        RenderSettings.fogDensity=.0083f;
        var entry=All<JourneySceneEntry>(scene).Single();
        if(entry.viewCamera)
        {
            entry.viewCamera.clearFlags=CameraClearFlags.Skybox;
            entry.viewCamera.backgroundColor=RenderSettings.fogColor;
        }
        Practical43(root,"Quầy bán đã đóng",new Vector3(19.8f,2.50f,35.85f),2.9f,5.5f,new Color(1,.82f,.61f));
        Practical43(root,"Đèn khu bãi xe",new Vector3(6.0f,2.60f,37.87f),2.9f,6.3f,new Color(.73f,.83f,1));
        Practical43(root,"Đèn trực ở cổng trường",new Vector3(-17.7f,2.48f,61.40f),2.8f,6.8f,new Color(1,.79f,.48f));
        Practical43(root,"Đèn hiên T3",new Vector3(0,3.21f,2.88f),3.3f,9.2f,new Color(.70f,.83f,1));
        Practical43(root,"Đèn đón hồ sơ",new Vector3(16f,2.93f,51.40f),3.5f,8.7f,new Color(1,.85f,.65f));

        // Monitor a real room in the new facade rather than drawing a body in the pedestrian route.
        var ghost=All<MidnightEvent>(scene).FirstOrDefault(e=>e.apparition &&
            e.transform.position.z>43f && e.transform.position.x>6f);
        if(ghost)
        {
            ghost.apparition.transform.position=new Vector3(18.24f,5.02f,53.57f);
            ghost.apparition.transform.rotation=Quaternion.Euler(0,180,0);
            if(ghost.shadowEnd)ghost.shadowEnd.position=new Vector3(18.28f,5.03f,53.63f);
            ghost.radius=Mathf.Max(4f,ghost.radius);
        }
        Debug.Log("[V43 reconstruction] Shared campus built. Patrol paths, gate, discoveries and cover kept.");
    }

    private static void RetireCampusRenderers43(System.Collections.Generic.IEnumerable<MeshRenderer> renderers,float level)
    {
        foreach(var r in renderers.Where(mesh=>mesh.enabled))
        {
            Vector3 xy=r.bounds.center-Vector3.up*level;
            if(FormerPaths43.Contains(r.name) || r.name is "T3_Canopy" or "T3_Building" or "Office_Exterior" or
               "East_Boundary" or "West_Boundary" or "South_Boundary" or "North_Boundary" or "North_Fence_Right")
            { r.enabled=false; continue; }
            var chain=r.transform;
            while(chain)
            {
                string label=chain.name;
                bool face=label.Contains("V43CampusElevations",StringComparison.Ordinal) ||
                    label is "Campus facade meshes for morning view" or "V7 facade details" or "V7 facade details(Clone)" or
                    "Facade balcony slab" or "Balcony return and support" or "Entrance canopy, pilasters and window ledges";
                bool oldService=label is "Nhà xe sinh viên" or "V35 • Quầy căng tin" or "Góc nghỉ sinh viên" or
                   "Hygienic backsplash behind canteen equipment" or "Canteen menu backing board";
                if(face||oldService) {r.enabled=false; break;}
                chain=chain.parent;
            }
            if(r.enabled && xy.y>.2f && xy.y<11.8f &&
                (Mathf.Abs(xy.x)<10.4f && xy.z is > -.42f and < .48f ||
                 xy.x is > 9.9f and < 22.1f && xy.z is > 53.55f and < 54.33f) &&
                (r.name.Contains("Window",StringComparison.OrdinalIgnoreCase)||
                 r.name.Contains("Glaz",StringComparison.OrdinalIgnoreCase)))
                r.enabled=false;
        }
    }

    private static void CampusFacade43(Transform root,string code,float center,float outside,float width,int floors,int side)
    {
        var building=Group(root,code+" · structural facade and recessed balcony bays");
        var blocks=new BlockMesh43(building,"Masonry, parapets and aluminium",code+"Facade");
        float buildingDepth=code=="T3"?12:8;
        float floorHeight=3.66f, height=floors*floorHeight;
        float face=outside+side*.09f;
        float clear=code=="T3"?3.35f:2.35f;
        float baseWidth=(width-clear)*.5f;
        blocks.Panel("brick",new Vector3(center-(clear+baseWidth)*.5f,1.47f,face),new Vector3(baseWidth,2.94f,.22f));
        blocks.Panel("brick",new Vector3(center+(clear+baseWidth)*.5f,1.47f,face),new Vector3(baseWidth,2.94f,.22f));
        blocks.Panel("concrete",new Vector3(center,3.23f,face+side*.17f),new Vector3(width,.61f,.55f));
        blocks.Panel("plaster",new Vector3(center,3.56f,face),new Vector3(width,.15f,.26f));
        for(int sign=-1;sign<=1;sign+=2)
        {
            float x=center+sign*(width*.5f-.11f);
            blocks.Panel("plaster",new Vector3(x,height*.5f,outside-side*buildingDepth*.5f),new Vector3(.22f,height,buildingDepth));
            blocks.Panel("concrete",new Vector3(center+sign*(clear*.5f+.19f),1.48f,face+side*.71f),new Vector3(.43f,2.96f,.70f));
        }
        blocks.Panel("plaster",new Vector3(center,height*.5f,outside-side*(buildingDepth-.05f)),new Vector3(width,height,.18f));
        blocks.Panel("concrete",new Vector3(center,height+.35f,outside-side*buildingDepth*.5f),
            new Vector3(width+.26f,.56f,buildingDepth+.17f));
        int bays=code=="T3"?7:4;
        float step=width/bays;
        for(int floor=1;floor<floors;floor++)
        {
            float baseY=floor*floorHeight;
            blocks.Panel("concrete",new Vector3(center,baseY-.03f,face+side*.62f),new Vector3(width,.23f,1.66f));
            blocks.Panel("plaster",new Vector3(center,baseY+.46f,face-side*.08f),new Vector3(width,.92f,.25f));
            blocks.Panel("plaster",new Vector3(center,baseY+3.18f,face-side*.08f),new Vector3(width,.92f,.25f));
            blocks.Panel("charcoal",new Vector3(center,baseY+1.02f,face+side*1.26f),new Vector3(width,.055f,.062f));
            for(int bay=0;bay<bays;bay++)
            {
                float x=center-width*.5f+(bay+.5f)*step;
                float y=baseY+1.89f;
                blocks.Panel("concrete",new Vector3(x-step*.5f+.11f,y,face+side*.22f),new Vector3(.24f,2.00f,.63f));
                WindowBay43(blocks,x,y,face,side,step-.48f,1.80f,(bay+floor*2)%5==1);
                for(int vertical=0;vertical<=7;vertical++)
                    blocks.Panel("charcoal",new Vector3(x-step*.5f+(vertical+.5f)*(step/8f),baseY+.54f,face+side*1.26f),
                        new Vector3(.031f,.94f,.037f),.003f);
            }
        }
        blocks.Panel("concrete",new Vector3(center,3.28f,face+side*1.48f),new Vector3(clear+2.14f,.22f,2.94f));
        blocks.Panel("charcoal",new Vector3(center,3.18f,face+side*2.91f),new Vector3(clear+2.15f,.13f,.13f));
        blocks.Panel("warmLamp",new Vector3(center,3.14f,face+side*1.53f),new Vector3(clear*.68f,.066f,.13f));
        for(int i=0;i<3;i++)
        {
            float w=clear+2.24f+i*.28f;
            foreach(float sign in new[]{-1f,1f})
                blocks.Panel("concrete",new Vector3(center+sign*(clear*.5f+.41f+i*.24f),.052f+i*.023f,face+side*(.41f+i*.27f)),new Vector3((w-clear)*.33f,.105f,1.15f));
        }
        blocks.Finish();
        PanelSign43(building,code+"FrontPlaque",code=="T3"?"TÒA T3  ·  GIẢNG ĐƯỜNG":"PHÒNG ĐÀO TẠO",
            new Vector3(center,3.18f,face+side*2.99f),Quaternion.Euler(0,side==1?180:0,0),
            clear+1.4f,.38f);
    }

    private static void WindowBay43(BlockMesh43 mesh,float x,float y,float z,int side,float width,float height,bool lit)
    {
        mesh.Panel("charcoal",new Vector3(x,y,z-side*.28f),new Vector3(width,height,.12f));
        mesh.Panel(lit?"windowglow":"glazing",new Vector3(x,y,z-side*.199f),new Vector3(width-.095f,height-.07f,.034f));
        foreach(float sign in new[]{-1f,1f})
        {
            mesh.Panel("aluminium",new Vector3(x+sign*(width*.5f-.02f),y,z-side*.158f),new Vector3(.05f,height,.10f));
            mesh.Panel("aluminium",new Vector3(x,y+sign*(height*.5f-.02f),z-side*.158f),new Vector3(width,.05f,.10f));
        }
        mesh.Panel("aluminium",new Vector3(x,y,z-side*.14f),new Vector3(.045f,height,.10f));
        mesh.Panel("aluminium",new Vector3(x,y-.23f,z-side*.14f),new Vector3(width,.043f,.10f));
        mesh.Panel("concrete",new Vector3(x,y-height*.5f-.07f,z+side*.03f),new Vector3(width+.06f,.082f,.49f));
    }

    private static void CampusGround43(Transform root)
    {
        var plaza=new BlockMesh43(root,"Saw-cut stone square and pedestrian network","CampusPaving");
        // Panels are raised only above the original walkable collision skin.
        Pave43(plaza,-2.45f,2.45f,1.0f,15.25f,.061f);
        Pave43(plaza,-6.8f,6.8f,15.25f,26.85f,.061f);
        Pave43(plaza,-2.75f,2.75f,26.85f,61.85f,.061f);
        Pave43(plaza,-24.8f,-2.75f,29.0f,34.8f,.061f);
        Pave43(plaza,2.75f,26.25f,29.0f,34.8f,.061f);
        Pave43(plaza,13.1f,21.75f,9.5f,29.0f,.057f);
        Pave43(plaza,13.1f,21.75f,34.8f,54f,.067f);
        Pave43(plaza,-14.3f,-9.68f,34.8f,67.8f,.062f);
        Pave43(plaza,-14.30f,-9.68f,16.97f,29f,.061f);
        Pave43(plaza,2.75f,13.1f,46f,49.83f,.064f);
        plaza.Finish();

        var bounds=new BlockMesh43(root,"Low garden edges and stone seating","LandscapeMasonry");
        foreach(float x in new[]{-6.96f,7.03f})
        foreach(float z in new[]{17.4f,24.55f})
        {
            bounds.Panel("brick",new Vector3(x,.27f,z),new Vector3(.68f,.53f,3.4f));
            bounds.Panel("concrete",new Vector3(x,.545f,z),new Vector3(.78f,.09f,3.54f));
            bounds.Panel("cane",new Vector3(x,.59f,z-.40f),new Vector3(.59f,.052f,1.74f));
        }
        bounds.Finish();
    }

    private static void Pave43(BlockMesh43 mesh,float left,float right,float from,float to,float y)
    {
        int tiles=Mathf.CeilToInt((to-from)/2.2f);
        float depth=(to-from)/tiles;
        for(int i=0;i<tiles;i++)
        {
            float z=from+depth*(i+.5f);
            mesh.Panel(i%4==0?"concrete":"terrazzo",new Vector3((left+right)*.5f,y-.018f,z),
                new Vector3(right-left-.105f,.036f,depth-.011f),.003f);
            foreach(float x in new[]{left+.04f,right-.04f})
                mesh.Panel("concrete",new Vector3(x,y-.016f,z),new Vector3(.094f,.037f,depth-.013f),.004f);
        }
    }

    private static void CampusPerimeter43(Transform root)
    {
        var backdrop=new BlockMesh43(root,"Enclosed garden wall, university guard kiosk and gate canopy","GroundEnclosure");
        for(int x=-26;x<=26;x+=4)
        {
            if(x is <=-10 and >=-14)continue;
            backdrop.Panel("brick",new Vector3(x,1.12f,62.04f),new Vector3(3.82f,2.24f,.29f));
            backdrop.Panel("concrete",new Vector3(x,2.30f,62.04f),new Vector3(3.99f,.14f,.41f));
            backdrop.Panel("plaster",new Vector3(x-1.98f,1.31f,62.04f),new Vector3(.34f,2.63f,.48f));
        }
        foreach(float x in new[]{-28.49f,28.49f})
        for(int i=0;i<13;i++)
        {
            float z=.44f+i*4.76f;
            backdrop.Panel("brick",new Vector3(x,1.10f,z),new Vector3(.32f,2.20f,4.74f));
            backdrop.Panel("concrete",new Vector3(x,2.22f,z),new Vector3(.43f,.15f,4.76f));
            backdrop.Panel("plaster",new Vector3(x,1.31f,z-2.39f),new Vector3(.48f,2.63f,.36f));
        }
        backdrop.Panel("brick",new Vector3(0,1.10f,-2f),new Vector3(57f,2.20f,.30f));
        backdrop.Panel("concrete",new Vector3(0,2.24f,-2f),new Vector3(57f,.16f,.39f));
        backdrop.Panel("plaster", new Vector3(-17.9f,1.10f,63.08f),new Vector3(2.45f,2.20f,.235f));
        backdrop.Panel("brick",new Vector3(-17.9f,.44f,61.27f),new Vector3(2.45f,.88f,.24f));
        foreach(float x in new[]{-19.13f,-16.68f})
            backdrop.Panel("plaster",new Vector3(x,1.12f,62.2f),new Vector3(.21f,2.23f,1.98f));
        WindowBay43(backdrop,-17.9f,1.46f,61.34f,-1,2.03f,1.10f,true);
        backdrop.Panel("charcoal",new Vector3(-17.9f,2.30f,62.16f),new Vector3(2.88f,.17f,2.54f));
        foreach(float x in new[]{-14.8f,-9.2f})
            backdrop.Panel("concrete",new Vector3(x,1.66f,61.94f),new Vector3(.46f,3.32f,.53f));
        backdrop.Panel("navy",new Vector3(-12f,3.32f,61.92f),new Vector3(6.06f,.34f,.62f));
        backdrop.Finish();
        PanelSign43(root,"SchoolGate","CỔNG TRƯỜNG",new Vector3(-12f,3.32f,61.588f),NoTurn43,3.26f,.32f);
    }

    private static void CampusService43(Transform parent)
    {
        var service=Group(parent,"Student canteen and covered queue");
        var mesh=new BlockMesh43(service,"Steel portals, roof, glazing and made-to-fit sales joinery","CanteenStructure");
        float left=15.85f,right=22.72f,front=34.63f,back=39.20f;
        mesh.Panel("terrazzo",new Vector3(19.29f,.057f,36.94f),new Vector3(6.87f,.022f,4.59f));
        mesh.Panel("brick",new Vector3(19.28f,1.14f,back),new Vector3(6.94f,2.28f,.20f));
        mesh.Panel("brick",new Vector3(right,.60f,37.15f),new Vector3(.20f,1.20f,4.00f));
        foreach(float x in new[]{left,19.28f,right})
        {
            mesh.Bar("charcoal",new Vector3(x,.03f,front),new Vector3(x,2.79f,front),.15f,.15f);
            mesh.Bar("charcoal",new Vector3(x,.03f,back),new Vector3(x,3.22f,back),.16f,.15f);
            mesh.Bar("charcoal",new Vector3(x,2.79f,front),new Vector3(x,3.22f,back),.12f,.16f);
            mesh.Bar("aluminium",new Vector3(x,2.24f,front),new Vector3(x,2.98f,front+.76f),.066f,.081f);
        }
        for(int i=0;i<15;i++)
            mesh.Panel(i%4==3?"navy":"charcoal",new Vector3(left+(i+.5f)*.474f,3.038f,36.89f),
                new Vector3(.47f,.064f,5.02f),Quaternion.Euler(-5.4f,0,0),.009f);
        mesh.Panel("aluminium",new Vector3(19.27f,2.75f,front-.30f),new Vector3(7.31f,.17f,.21f));
        mesh.Panel("cane",new Vector3(19.22f,.43f,35.97f),new Vector3(2.23f,.86f,.59f));
        mesh.Panel("terrazzo",new Vector3(19.22f,.89f,35.97f),new Vector3(2.32f,.075f,.67f));
        mesh.Panel("aluminium",new Vector3(19.85f,1.09f,35.97f),new Vector3(.96f,.38f,.50f));
        mesh.Panel("glazing",new Vector3(19.85f,1.21f,35.692f),new Vector3(.91f,.27f,.035f));
        mesh.Panel("charcoal",new Vector3(21.6f,.93f,38.27f),new Vector3(.63f,1.83f,.66f));
        mesh.Panel("paint",new Vector3(21.6f,1.13f,37.91f),new Vector3(.60f,1.42f,.06f));
        mesh.Panel("aluminium",new Vector3(21.43f,1.2f,37.86f),new Vector3(.055f,.32f,.05f));
        mesh.Panel("warmLamp",new Vector3(19.28f,2.75f,35.49f),new Vector3(2.45f,.065f,.15f));
        mesh.Finish();

        PanelSign43(service,"CanteenHeader","CĂNG TIN SINH VIÊN",new Vector3(19.22f,2.80f,34.26f),NoTurn43,3.15f,.36f);
        PanelSign43(service,"CanteenMenu","BÁNH MÌ  ·  15.000\nNƯỚC SUỐI  ·  8.000\nCÀ PHÊ  ·  18.000",new Vector3(17.18f,1.87f,39.06f),NoTurn43,1.36f,.63f);
        ConfirmedModel43(service,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Prep_WorkTable1200_clean.fbx","Inox hậu cần",
            new Vector3(19.35f,.44f,38.39f),new Vector3(2.60f,.88f,.61f),NoTurn43);
        ConfirmedModel43(service,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Cookware_Saucepan24_clean.fbx","Nồi nhỏ trên bàn bếp",
            new Vector3(20.04f,.959f,38.32f),new Vector3(.28f,.162f,.28f),NoTurn43);
        ConfirmedModel43(service,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Produce_BreadLoaf_clean.fbx","Bánh trưng bày",
            new Vector3(19.74f,.985f,35.96f),new Vector3(.28f,.118f,.13f),NoTurn43);
        SchoolMesh43("LunchTray",service,"Khay cạnh quầy",new Vector3(18.63f,.957f,36.02f),new Vector3(.33f,.052f,.23f),NoTurn43);
        for(int i=0;i<2;i++)
        {
            var table=new Vector3(23.62f,.38f,36.15f+i*1.83f);
            SchoolMesh43("DoubleDesk",service,"Bàn khách",table,new Vector3(1.44f,.76f,.68f),NoTurn43);
            foreach(float sign in new[]{-1f,1f})
                SchoolMesh43("StudentChair",service,"Ghế khu nghỉ",table+new Vector3(.06f,.074f,sign*.67f),
                    new Vector3(.44f,.90f,.46f),Quaternion.Euler(0,sign>0?180:0,0));
        }
    }

    private static void CampusParking43(Scene scene,Transform parent)
    {
        var yard=Group(parent,"Bicycle and scooter shelter");
        var mesh=new BlockMesh43(yard,"Steel portal frames, translucent profile and marked bays","ParkingCanopy");
        const float front=35.44f,back=39.44f;
        mesh.Panel("charcoal",new Vector3(8.22f,.048f,37.44f),new Vector3(10.77f,.030f,4.07f));
        foreach(float x in new[]{3.0f,8.22f,13.45f})
        {
            mesh.Bar("charcoal",new Vector3(x,.05f,front),new Vector3(x,2.67f,front),.14f,.14f);
            mesh.Bar("charcoal",new Vector3(x,.05f,back),new Vector3(x,2.48f,back),.16f,.16f);
            mesh.Bar("aluminium",new Vector3(x,2.67f,front),new Vector3(x,2.48f,back),.12f,.10f);
            mesh.Bar("charcoal",new Vector3(x,2.20f,back),new Vector3(x,2.61f,back-.59f),.046f,.053f);
        }
        for(int strip=0;strip<24;strip++)
            mesh.Panel(strip%7==2?"glazing":"aluminium",new Vector3(2.89f+(strip+.5f)*.444f,2.6f,37.42f),
                new Vector3(.44f,.060f,4.24f),Quaternion.Euler(2.72f,0,0),.008f);
        for(int bay=0;bay<=10;bay++)
            mesh.Panel("paint",new Vector3(3.58f+bay*.908f,.089f,37.42f),new Vector3(.044f,.014f,2.70f),.003f);
        mesh.Panel("paint",new Vector3(8.24f,.089f,35.96f),new Vector3(9.64f,.015f,.072f),.003f);
        mesh.Panel("coldLamp",new Vector3(6.08f,2.52f,37.4f),new Vector3(2.05f,.041f,.085f));
        mesh.Finish();
        PanelSign43(yard,"ParkingSign","NHÀ XE SINH VIÊN",new Vector3(8.23f,2.49f,35.21f),NoTurn43,2.72f,.32f);

        // Existing bikes retain their covers. Add only the different commuter model in an empty bay.
        ConfirmedModel43(yard,"Assets/ThirdParty/WorldV40/Scooter/ModernCommuterScooter.fbx","Xe tay ga dựng nghiêng",
            new Vector3(12.71f,.60f,37.34f),new Vector3(.77f,1.13f,1.96f),Quaternion.Euler(0,15,0));
    }
}
