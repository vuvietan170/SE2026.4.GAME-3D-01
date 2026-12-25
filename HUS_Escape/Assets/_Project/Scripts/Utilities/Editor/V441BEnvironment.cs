using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class V38Production
{
    private const string BArt="Assets/_Project/Art/V44_1B";
    private const string BMarker="V44.1B · ";

    public static void Author441B()
    {
        Prepare441B();
        Edit441B("Campus",Campus441B);
        Edit441B("Floor01",T3441B);
        Edit441B("TrainingOffice",Office441B);
        V21T3Refinement.BuildExistingScene();
    }

    private static void Note441B(string note)
    {
        Debug.Log("[V44.1B] "+note);
        var path=Environment.GetEnvironmentVariable("HUS_441B_EVIDENCE");
        if(!string.IsNullOrEmpty(path))
            File.AppendAllText(Path.Combine(path,"V44_1B_PROGRESS.md"),"\n- "+note+"\n");
    }

    private static void Prepare441B()
    {
        foreach(var file in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(file)]=AssetDatabase.LoadAssetAtPath<Material>(file.Replace('\\','/'));
        foreach(var name in new[]{"Metal032","Plaster001","school-terrazzo","Asphalt012","Grass001"})
            Finishes43[name]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/"+name+".mat");
        MakeMaterial441B("HallTerrazzo","school-terrazzo",new Color(.66f,.69f,.71f),.30f, .90f);
        MakeMaterial441B("ClassCeramic","school-terrazzo",new Color(.84f,.83f,.76f),.27f,1.3f);
        MakeMaterial441B("OfficeCeramic","school-terrazzo",new Color(.74f,.78f,.79f),.24f,1.22f);
        MakeMaterial441B("CanteenCeramic","school-terrazzo",new Color(.58f,.65f,.57f),.16f,1.65f);
        MakeMaterial441B("StairGranite","school-terrazzo",new Color(.44f,.47f,.49f),.19f,2.24f);
        MakeMaterial441B("RubberTread","charcoal",new Color(.124f,.133f,.129f),.09f);
        MakeMaterial441B("CladdingSage","Plaster001",new Color(.44f,.58f,.53f),.22f);
        MakeMaterial441B("BluePowderCoat","navy",new Color(.20f,.32f,.37f),.30f);
        MakeMaterial441B("BrickScreen","brick",new Color(.76f,.53f,.39f),.21f);
        MakeMaterial441B("Laminate","cane",new Color(.51f,.38f,.235f),.27f);
        MakeMaterial441B("SafetyRed","paint",new Color(.48f,.067f,.039f),.30f);
        MakeMaterial441B("MonitorStandby","charcoal",new Color(.042f,.098f,.111f),.53f);
        var screen=Finishes43["MonitorStandby"];
        screen.EnableKeyword("_EMISSION");
        screen.SetColor("_EmissionColor",new Color(.022f,.071f,.086f));
        var glass=MakeMaterial441B("ServiceGlass","glazing",new Color(.58f,.73f,.76f,.19f),.83f);
        glass.SetFloat("_Surface",1);
        glass.SetFloat("_Blend",0);
        glass.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite",0);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.SetOverrideTag("RenderType","Transparent");
        glass.renderQueue=(int)RenderQueue.Transparent;
        glass.SetShaderPassEnabled("ShadowCaster",false);
    }

    private static Material MakeMaterial441B(string name,string source,Color tint,float smooth,float tile=1)
    {
        string path=BArt+"/"+name+".mat";
        var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        var template=Finishes43[source];
        if(!template || !template.shader || template.shader.name=="Hidden/InternalErrorShader")
            throw new InvalidDataException("Invalid licensed surface "+source);
        var result=existing ? existing : new Material(template){name=name,enableInstancing=true};
        result.SetColor("_BaseColor",tint);
        result.SetFloat("_Smoothness",smooth);
        if(source=="school-terrazzo")
        {
            result.SetFloat("_Metallic",0);
            result.SetFloat("_OcclusionStrength",.58f);
            result.SetFloat("_BumpScale",.47f);
        }
        foreach(string prop in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"})
            if(result.HasProperty(prop))
                result.SetTextureScale(prop, template.GetTextureScale(prop)*tile);
        if(!existing)AssetDatabase.CreateAsset(result,path);
        EditorUtility.SetDirty(result);
        Finishes43[name]=result;
        return result;
    }

    private static void Edit441B(string area,Action<Scene,Transform> edit)
    {
        var scene=Open(area);
        if(scene.GetRootGameObjects().Any(g=>g.name==BMarker+area))throw new InvalidDataException("Already authored "+area);
        var initial=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        var root=new GameObject(BMarker+area).transform;
        edit(scene,root);
        if(!initial.IsSubsetOf(Snapshot(scene)))throw new IOException("Existing collider, guard, station or door changed in "+area);
        ValidateScripts(scene);
        VerifyGeometry441B(root);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
        Note441B(area+" · scene lưu và kiểm tra liên kết.");
    }

    private static void VerifyGeometry441B(Transform root)
    {
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var f=r.GetComponent<MeshFilter>();
            if((!r.GetComponent<TextMesh>() && (!f || !f.sharedMesh || r.bounds.size.sqrMagnitude<.000001f)) || r.sharedMaterials.Any(m=>!m||!m.shader))
                throw new IOException("Missing renderer dependency "+FullPath44(r.transform));
        }
    }

    private static Transform Part441B(Transform parent,string part,string name,Vector3 at, Quaternion? orientation=null)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(BArt+"/Models/"+part+".fbx");
        if(!asset)throw new FileNotFoundException(part);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
        go.name=name;
        var original=asset.transform;
        go.transform.SetPositionAndRotation(at,(orientation??Quaternion.identity)*original.localRotation);
        go.transform.localScale=original.localScale;
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>Finishes43[m.name switch
            {
                "Coat"=>"BluePowderCoat","Wood"=>"Laminate","Amber"=>"SafetyRed",
                "Steel"=>"charcoal","Zinc"=>"Metal032","Rubber"=>"RubberTread",
                "Glass"=>part=="CanteenCooler"?"ServiceGlass":"MonitorStandby","Paper"=>"paint",
                "Signal"=>"coldLamp",_=>throw new InvalidDataException(part+"/"+m.name)
            }]).ToArray();
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
        }
        return go.transform;
    }

    private static Light Pool441B(Transform root, string name, Vector3 fixture, Vector3 look, Color tint,float intensity,float range,float angle,bool shadow)
    {
        var node=Group(root,name);
        node.SetPositionAndRotation(fixture,Quaternion.LookRotation(look-fixture));
        var l=node.gameObject.AddComponent<Light>();
        l.type=LightType.Spot;
        l.intensity=intensity;
        l.range=range;
        l.spotAngle=angle;
        l.innerSpotAngle=angle*.58f;
        l.color=tint;
        l.shadows=shadow?LightShadows.Soft:LightShadows.None;
        l.shadowStrength=.80f;
        l.shadowBias=.12f;
        l.shadowNormalBias=.34f;
        return l;
    }

    private static void HideVisual441B(Transform node)
    {
        foreach(var r in node.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        foreach(var c in node.GetComponentsInChildren<Canvas>(true))c.enabled=false;
    }

    private static void RemoveStackedSigns441B(Scene scene)
    {
        // Check both meaningful faces. Recessed panels face the room at a fixed wall normal.
        var labels=All<Transform>(scene).Where(t=>t.name.StartsWith("Wayfinding · ",StringComparison.Ordinal)).ToArray();
        foreach(var sign in labels)
        {
            string text=sign.name;
            if(scene.name.StartsWith("Floor01",StringComparison.Ordinal) &&
                (text.Contains("02  /  AN NINH")||text.Contains("03  /  KỸ THUẬT")||
                text.Contains("02  ·  AN NINH")||text.Contains("TẦNG 2 · KHU AN NINH")||
                text.Contains("TẦNG 3 · KHO DỮ LIỆU")))
                HideVisual441B(sign);
            if(scene.name.StartsWith("TrainingOffice",StringComparison.Ordinal) &&
                (text.Contains("TIẾP NHẬN HỒ SƠ")||text.Contains("GIẤY XÁC NHẬN")||text.Contains("02  ·  HỒ SƠ")))
                HideVisual441B(sign);
        }
        if(!scene.name.StartsWith("Floor01",StringComparison.Ordinal))return;
        foreach(var text in All<TextMesh>(scene).Where(t=>t.transform.position.z>63f && t.transform.position.z<102f))
            if(new[]{"CẦU THANG","CẦU BẢO TRÌ","LỐI TẮT","SƠ ĐỒ BẢO TRÌ"}.Any(word=>text.text.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0))
            {
                var r=text.GetComponent<Renderer>();
                if(r && r.bounds.size.magnitude>1.07f)r.enabled=false;
            }
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name=="Nền biển"))
        {
            var p=r.bounds.center;
            if((p.x>-5 && p.z>65 && p.z<69) || (p.x< -15 && p.z>64 && p.z<71) ||
                (p.y>11 && p.z>86 && p.z<95))
                r.enabled=false;
        }
    }

    private static void T3441B(Scene scene,Transform root)
    {
        RemoveStackedSigns441B(scene);
        Hall441B(scene,Group(root,"Trục giảng đường"));
        Classes441B(scene,Group(root,"A101 và A102"));
        Lab441B(scene,Group(root,"Xưởng máy thực hành"));
        StairsAndService441B(scene,Group(root,"Hai cầu thang và khu kỹ thuật"));
        var shared=AssetDatabase.LoadAssetAtPath<GameObject>(BArt+"/Campus shared façade.prefab");
        var cinematic=All<MidnightCinematic>(scene).Single();
        if(shared && cinematic.campusSet)
        {
            var exterior=(GameObject)PrefabUtility.InstantiatePrefab(shared,cinematic.campusSet);
            exterior.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        }
    }


    private static void Hall441B(Scene scene,Transform root)
    {
        var skin=new BlockMesh43(root,"Hành lang 8,9 m và hai dải sảnh bên","Hall-divider",BArt);
        skin.Panel("HallTerrazzo",new Vector3(0,.016f,30.94f),new Vector3(13.88f,.018f,61.68f),.003f);
        foreach(float x in new[]{-5.78f,5.78f})
        {
            skin.Panel("HallTerrazzo",new Vector3(x,.023f,30.94f),new Vector3(2.31f,.012f,61.66f),.004f);
            skin.Panel("Plaster001",new Vector3(x,4.03f,30.96f),new Vector3(2.27f,.18f,61.64f),.018f);
            skin.Panel("BluePowderCoat",new Vector3(x,3.92f,30.96f),new Vector3(2.27f,.065f,61.64f),.012f);
        }
        foreach(float z in new[]{5.68f,18.2f,26.4f,36.6f,44.3f,58.8f})
        {
            foreach(float x in new[]{-4.95f,4.95f})
            {
                skin.Panel("Plaster001",new Vector3(x,1.96f,z),new Vector3(.49f,3.91f,.50f),.038f);
                skin.Panel("CladdingSage",new Vector3(x,.405f,z),new Vector3(.53f,.81f,.54f),.025f);
                skin.Panel("BluePowderCoat",new Vector3(x,.09f,z),new Vector3(.56f,.18f,.57f),.015f);
                Collision43(root,"Trụ dải lớp",new Vector3(x,1.948f,z),new Vector3(.49f,3.88f,.5f));
            }
            skin.Panel("Plaster001",new Vector3(0,4.22f,z),new Vector3(10.42f,.44f,.50f),.026f);
        }
        foreach (float z in new[]{8.8f,23.72f,34.4f,50.8f})
        {
            skin.Panel("CladdingSage",new Vector3(-6.93f,1.78f,z),new Vector3(.052f,1.31f,3.18f),.008f);
            skin.Panel("Laminate",new Vector3(-6.85f,1.10f,z),new Vector3(.19f,.066f,3.08f),.008f);
        }
        skin.Finish();
        Part441B(root,"FireCabinet","Tủ chữa cháy sảnh giữa",new Vector3(-6.79f,.76f,22.11f),Quaternion.Euler(0,-90,0));
        Part441B(root,"FireCabinet","Tủ chữa cháy cửa phòng máy",new Vector3(6.80f,.78f,52.76f),Quaternion.Euler(0,90,0));
        PanelSign43(root,"Directory441B","T3 • GIẢNG ĐƯỜNG\nA101   A102   PHÒNG THỰC HÀNH",new Vector3(-6.77f,1.71f,5.20f),Quaternion.Euler(0,-90,0),1.36f,.41f,BArt);
        PanelSign43(root,"Duty441B","BÀN TRỰC\nBÀN GIAO CHÌA KHÓA",new Vector3(-6.73f,1.71f,11.3f),Quaternion.Euler(0,-90,0),1.05f,.34f,BArt);
        foreach(var old in All<Transform>(scene).Where(t=>t.name.StartsWith("Wayfinding · BÀN TRỰC GIẢNG ĐƯỜNG",StringComparison.Ordinal)))
            HideVisual441B(old);
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.enabled))
        {
            var p=r.bounds.center;
            var path=FullPath44(r.transform);
            if(p.x< -5.1f && p.x> -6.7f && p.z>11f && p.z<12.82f &&
               (path.Contains("Chậu") || path.Contains("potted_plant") || path.Contains("Bình chữa cháy")))
                r.enabled=false;
        }
        var cool=new Color(.66f,.77f,.94f);
        var warm=new Color(1,.83f,.62f);
        foreach(var light in All<Light>(scene).Where(l=>l.type!=LightType.Directional && l.transform.position.y is >2.5f and <5.5f))
        {
            var p=light.transform.position;
            if(Mathf.Abs(p.x)>6.6f || p.z<4 || p.z>61 || FullPath44(light.transform).Contains("Ca phim"))continue;
            light.intensity*=.62f;
            light.range=Mathf.Min(8.3f,light.range);
        }
        Pool441B(root,"Máng sáng khu nhận chìa",new Vector3(-4.49f,3.86f,11.74f),new Vector3(-5.51f,.72f,11.50f),warm,1.8f,6.1f,65,true);
        Pool441B(root,"Ánh sáng cửa sổ cho dãy chờ",new Vector3(-6.56f,2.77f,22.14f),new Vector3(-3.5f,.96f,24.9f),cool,1.68f,7.1f,62,false);
        Pool441B(root,"Máng sáng ngắt quãng gần LAB",new Vector3(4.28f,4.0f,49.25f),new Vector3(4.7f,.74f,52),cool,2.02f,6.3f,74,true);
        Note441B("Hành lang T3 · nhịp cột có collider, hạ hai dải trần bên, phân vùng bàn trực và cửa sổ. Giữ vị trí pickup V44.1, dọn hình cây gần tay lấy chìa.");
    }

    private static void Classes441B(Scene scene,Transform root)
    {
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name=="Bàn giảng đường" || r.name=="Bàn thảo luận").ToArray())
        {
            var p=r.bounds.center;
            r.enabled=false;
            Part441B(root,"LectureBench",r.name+" · mặt laminate",new Vector3(p.x,0,p.z),r.transform.rotation);
        }
        foreach(bool seminar in new[]{false,true})
        {
            float z=seminar?35f:17f;
            string name=seminar?"A102":"A101";
            var own=Group(root,name);
            var architecture=new BlockMesh43(own,"Sàn ceramic và tường phân vùng",name+"-architecture-b",BArt);
            architecture.Panel("ClassCeramic",new Vector3(15,.031f,z),new Vector3(15.88f,.015f,13.94f),.004f);
            architecture.Panel("Plaster001",new Vector3(18.14f,2.65f,z+6.71f),new Vector3(6.85f,1.83f,.068f),.013f);
            if(seminar)
            {
                foreach(var part in All<MeshRenderer>(scene).Where(r=>FullPath44(r.transform).Contains("/A102 · phòng học nhóm/Sàn phòng, trần phẳng") &&
                  (r.name=="wainscot441"||r.name=="deepTeal441")))part.enabled=false;
                architecture.Panel("CladdingSage",new Vector3(17.40f,1.15f,41.69f),new Vector3(8.10f,.88f,.085f),.016f);
                architecture.Panel("darkgreen",new Vector3(17.7f,2.13f,41.627f),new Vector3(4.52f,1.32f,.065f),.024f);
                architecture.Panel("Laminate",new Vector3(17.71f,1.47f,41.57f),new Vector3(4.58f,.061f,.139f),.013f);
                PanelSign43(own,"A102PlanB","SEMINAR A102\nMẠNG VÀ HỆ ĐIỀU HÀNH",new Vector3(17.68f,2.19f,41.577f),Quaternion.identity,1.56f,.42f,BArt);
                foreach(float x in new[]{14.44f,15.72f,18.32f,19.56f})
                    SchoolMesh43("Paper",own,"Phiếu thảo luận",new Vector3(x,.779f,36.75f),new Vector3(.22f,.012f,.28f),Quaternion.Euler(0,16+x*4,0));
            }
            else
            {
                architecture.Panel("Laminate",new Vector3(17.9f,.053f,10.78f),new Vector3(8.32f,.088f,1.31f),.018f);
                architecture.Panel("BluePowderCoat",new Vector3(17.9f,.07f,11.445f),new Vector3(8.32f,.055f,.055f),.009f);
                for(int i=0;i<12;i++)
                    architecture.Panel("Laminate",new Vector3(10.36f+i*.26f,2.14f,23.69f),new Vector3(.142f,2.02f,.054f),.014f);
                SchoolMesh43("Binder",own,"Giáo trình giải tích",new Vector3(19.21f,.78f,19.03f),new Vector3(.24f,.044f,.32f),Quaternion.Euler(0,-12,0));
            }
            architecture.Finish();
            float board=seminar?41.53f:10.54f;
            Pool441B(own,"Vệt sáng theo mặt bảng",new Vector3(17.39f,4.24f,board+(seminar?-1.46f:1.46f)),
                new Vector3(17.29f,1.73f,board),seminar?new Color(.68f,.78f,.95f):new Color(.98f,.79f,.57f),1.63f,5.2f,72,false);
        }
        Note441B("A101/A102 · thay thân bàn laminate/khung thép, sàn ceramic liền mạch, mảng giảng đường và tường seminar. Giữ collider và nhóm manh mối.");
    }

    private static void Lab441B(Scene scene,Transform root)
    {
        var original=All<Transform>(scene).Where(t=>t.name.StartsWith("Máy T3-",StringComparison.Ordinal) &&
               FullPath44(t).StartsWith("V44.1 · Floor01/",StringComparison.Ordinal)).ToArray();
        if(original.Length!=8)throw new InvalidDataException("LAB workstation count "+original.Length);
        var benchPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/V44Final/Poste informatique T3.prefab");
        if(!benchPrefab)throw new FileNotFoundException("V44 Final workstation");
        var design=Group(root,"Máy thực hành cùng mặt cáp");
        var newBench=(GameObject)PrefabUtility.InstantiatePrefab(benchPrefab,design);
        newBench.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        HideVisual441B(newBench.transform.Find("Bàn liền hộc"));
        Part441B(design,"LabBench","Bàn 1,56 m đi dây dưới mặt",Vector3.zero);
        var panel=new BlockMesh43(design,"Bề mặt standby","Standby-screen",BArt);
        panel.Panel("MonitorStandby",new Vector3(0,1.02f,-.034f),new Vector3(.42f,.227f,.012f),.004f);
        panel.Finish();
        var proto=PrefabUtility.SaveAsPrefabAsset(design.gameObject,BArt+"/LAB Workstation wired.prefab");
        Object.DestroyImmediate(design.gameObject);
        foreach(var t in original)
        {
            HideVisual441B(t);
            var desk=(GameObject)PrefabUtility.InstantiatePrefab(proto,root);
            desk.name=t.name+" · Wired";
            desk.transform.position=t.position;
        }
        // The V33 cinematic chairs have role marks. Keep them and the camera/audio anchors.
        var room=new BlockMesh43(root,"Trục thổi gió, khu hướng dẫn và nẹp sàn","Lab-b",BArt);
        room.Panel("HallTerrazzo",new Vector3(15,.026f,53),new Vector3(15.82f,.008f,13.93f),.003f);
        for(int i=0;i<9;i++)
        {
            float z=47.30f+i*1.26f;
            room.Panel("CladdingSage",new Vector3(22.66f,.59f,z),new Vector3(.09f,.93f,1.21f),.011f);
            room.Panel("BluePowderCoat",new Vector3(22.59f,1.084f,z),new Vector3(.13f,.041f,1.23f),.008f);
        }
        room.Panel("Metal032",new Vector3(10.03f,4.21f,53.44f),new Vector3(.30f,.16f,10.7f),.037f);
        room.Panel("Plaster001",new Vector3(15,4.36f,53),new Vector3(3.32f,.13f,12.89f),.019f);
        room.Finish();
        Pool441B(root,"Ánh màn hình standby trên trục phụ",new Vector3(20.23f,1.32f,55.30f),new Vector3(20.75f,.60f,56.23f),new Color(.41f,.67f,.88f),.65f,3.35f,78,false);
        PanelSign43(root,"LabPolicyB","PHÒNG MÁY T3\nKIỂM TRA THIẾT BỊ TRƯỚC CA",new Vector3(22.38f,1.70f,58.71f),Quaternion.Euler(0,90,0),1.18f,.35f,BArt);
        Note441B("LAB · prefab bàn kỹ thuật 1,56 m, máng dây, ổ cắm, monitor và nhịp 8 máy. Bàn cinematic, màn hình nhiệm vụ và âm thanh giữ nguyên.");
    }

    private static void StairsAndService441B(Scene scene,Transform root)
    {
        foreach(var r in All<MeshRenderer>(scene).Where(r=>FullPath44(r.transform).Contains("Hai vế granito với mũi bậc chống trượt")))
            r.sharedMaterial=r.name=="stone441"?Finishes43["StairGranite"]:Finishes43["RubberTread"];
        var stairs=new BlockMesh43(root,"Chân tường dốc, chiếu nghỉ và gối tay vịn","Stair-detail-b",BArt);
        foreach(float z in new[]{64.745f,69.255f})
        {
            stairs.Bar("CladdingSage",new Vector3(-5.03f,.19f,z),new Vector3(-15.72f,5.51f,z),.11f,.085f);
            for(int i=0;i<5;i++)
            {
                float x=-5.71f-i*2.05f;
                float y=.44f+i*1.025f;

                stairs.Panel("Metal032",new Vector3(x,y+.14f,z),new Vector3(.119f,.278f,.061f),.013f);
            }
        }
        foreach(float x in new[]{-39.256f,-34.75f})
        {
            stairs.Bar("CladdingSage",new Vector3(x,5.59f,76.03f),new Vector3(x,10.92f,86.71f),.11f,.085f);
            for(int i=0;i<5;i++)
            {
                float z=76.57f+i*2.05f;
                float y=5.78f+i*1.025f;
                stairs.Panel("Metal032",new Vector3(x,y+.14f,z),new Vector3(.061f,.278f,.119f),.013f);
            }
        }
        stairs.Panel("StairGranite",new Vector3(-17.11f,5.420f,67),new Vector3(2.35f,.02f,4.54f),.006f);
        stairs.Panel("StairGranite",new Vector3(-37,10.826f,87.9f),new Vector3(4.54f,.02f,1.52f),.006f);
        stairs.Finish();
        PanelSign43(root,"Floor2B","02\nPHÒNG TRỰC",new Vector3(-17.51f,7.53f,69.002f),Quaternion.identity,.67f,.43f,BArt);
        PanelSign43(root,"Floor3B","03\nKỸ THUẬT",new Vector3(-39.18f,12.9f,88.16f),Quaternion.Euler(0,-90,0),.66f,.44f,BArt);

        var guard=Group(root,"Điều hành tầng 2");
        foreach(var r in All<MeshRenderer>(scene).Where(r=>FullPath44(r.transform).Contains("/Bàn trực camera/")))
            r.enabled=false;
        var console=Part441B(guard,"SecurityConsole","Bàn an ninh hai màn hình",new Vector3(-26.15f,5.4f,75.36f));
        SchoolMesh43("Binder",guard,"Sổ bàn giao an ninh",new Vector3(-26.48f,6.175f,75.20f),new Vector3(.239f,.032f,.30f),Quaternion.Euler(0,12f,0));
        SchoolMesh43("StudentChair",guard,"Ghế trực",new Vector3(-26.18f,5.831f,74.73f),new Vector3(.47f,.86f,.50f),Quaternion.Euler(0,7f,0));
        var arm=new BlockMesh43(guard,"Hộp cáp và dải vách phòng trực","guard-b",BArt);
        arm.Panel("CladdingSage",new Vector3(-27.17f,5.93f,75.78f),new Vector3(5.51f,.97f,.117f),.012f);
        arm.Panel("Metal032",new Vector3(-26.04f,8.07f,75.69f),new Vector3(3.20f,.131f,.22f),.011f);
        arm.Bar("charcoal",new Vector3(-25.56f,8.01f,75.69f),new Vector3(-25.56f,6.18f,75.63f),.061f,.073f);
        arm.Panel("SafetyRed",new Vector3(-24.35f,6.57f,73.895f),new Vector3(.50f,.48f,.035f),.012f);
        arm.Finish();
        PanelSign43(guard,"Roster441B","BẢNG PHÂN CA\n22:00–06:00   •   CA ĐÊM",new Vector3(-27.03f,7.22f,75.64f),Quaternion.identity,1.32f,.44f,BArt);
        PanelSign43(guard,"CamSupply441B","NGUỒN CAMERA",new Vector3(-24.35f,7.057f,73.75f),Quaternion.identity,.67f,.17f,BArt);
        Pool441B(guard,"Máng sáng camera tầng 2",new Vector3(-25.54f,8.50f,73.61f),new Vector3(-26.40f,6.08f,75.09f),new Color(.86f,.84f,.72f),2.49f,5.63f,65,true);

        var upper=Group(root,"Điện và kho bảo trì tầng 3");
        var layout=new BlockMesh43(upper,"Khung lưới, rãnh thiết bị và hạ tầng trần","tech-b",BArt);
        foreach(float z in new[]{90.33f,92.95f,94.83f,96.28f})
        {
            layout.Panel("BluePowderCoat",new Vector3(-41.10f,11.79f,z),new Vector3(.15f,1.98f,.108f),.018f);
            layout.Panel("Metal032",new Vector3(-40.88f,13.17f,z),new Vector3(.95f,.116f,.13f),.012f);
            for(int i=0;i<4;i++)
                layout.Panel("charcoal",new Vector3(-41.03f,11.08f+i*.22f,z+.39f),new Vector3(.09f,.027f,.78f),.005f);
        }
        for(int i=0;i<10;i++)
            layout.Panel("Metal032",new Vector3(-38.50f,13.46f,89.82f+i*.76f),new Vector3(.72f,.044f,.096f),.009f);
        layout.Panel("BluePowderCoat",new Vector3(-38.845f,13.42f,93.27f),new Vector3(.10f,.132f,7.72f),.012f);
        layout.Panel("BluePowderCoat",new Vector3(-38.155f,13.42f,93.27f),new Vector3(.10f,.132f,7.72f),.012f);
        layout.Finish();
        PanelSign43(upper,"TechBayB","TỦ MẠNG  •  03",new Vector3(-41.18f,13.15f,94.22f),Quaternion.Euler(0,-90,0),.93f,.24f,BArt);
        Pool441B(upper,"Đèn bảo trì chiếu mặt rack",new Vector3(-38.67f,13.47f,93.80f),new Vector3(-40.1f,11.81f,93.42f),new Color(.61f,.75f,1f),1.93f,5.6f,71,false);
        Note441B("Cầu thang · granito không caro, nẹp cao su, gối và chân tường theo dốc. Tầng 2 có console an ninh và bảng ca. Tầng 3 có nhịp khung chắn và máng cáp. Các station giữ collider.");
    }

    private static void Campus441B(Scene scene,Transform root)
    {
        var day=Group(root,"Mặt đứng và hiên");
        var arch=new BlockMesh43(day,"Mặt đứng lõm, gờ mưa, ban công và trụ sảnh","campus-facades-b",BArt);
        foreach(var f in new[]{(x:0f,z:.18f,dir:1f,w:20f,levels:3),(x:16f,z:53.82f,dir:-1f,w:12f,levels:2)})
        {
            float inner=f.z+f.dir*.12f;
            for(int bay=0;bay<5;bay++)
            {
                float x=f.x+(bay-2)*f.w*.187f;
                for(int level=1;level<=f.levels;level++)
                {
                    float y=f.dir>0?2.96f+level*2.14f:2.65f+level*2.0f;
                    if(y>(f.dir>0?10.54f:7.1f))continue;
                    float width=f.w*.124f;
                    arch.Panel("Plaster001",new Vector3(x,y+.75f,inner+f.dir*.22f),new Vector3(width+.39f,.21f,.54f),.023f);
                    arch.Panel("CladdingSage",new Vector3(x,y-.70f,inner+f.dir*.41f),new Vector3(width+.34f,.175f,.70f),.026f);
                    if(bay==0||bay==4)
                        arch.Panel("BrickScreen",new Vector3(x+.24f,y-.24f,inner+f.dir*.14f),new Vector3(.55f,.922f,.50f),.021f);
                    foreach(float side in new[]{-1f,1f})
                        arch.Panel("Plaster001",new Vector3(x+side*(width*.5f+.12f),y,inner+f.dir*.16f),new Vector3(.17f,1.31f,.39f),.021f);
                }
            }
            foreach(float x in new[]{f.x-f.w*.273f,f.x+f.w*.273f})
            {
                arch.Panel("CladdingSage",new Vector3(x,1.53f,f.z+f.dir*.52f),new Vector3(.55f,3.02f,.62f),.033f);
                arch.Panel("StairGranite",new Vector3(x,.32f,f.z+f.dir*.53f),new Vector3(.62f,.60f,.68f),.023f);
            }
        }
        foreach(float x in new[]{-15.17f,-8.92f})
        {
            arch.Panel("BrickScreen",new Vector3(x,1.43f,61.93f),new Vector3(.75f,2.85f,.66f),.039f);
            arch.Panel("StairGranite",new Vector3(x,2.92f,61.93f),new Vector3(.89f,.18f,.81f),.026f);
        }
        arch.Panel("BluePowderCoat",new Vector3(-12.0f,3.51f,61.77f),new Vector3(6.48f,.17f,.52f),.019f);
        arch.Finish();
        var paving=new BlockMesh43(day,"Vỉa hè trục cây và đảo chờ","campus-paving-b",BArt);
        foreach(float x in new[]{-3.56f,3.56f})
        {
            for(int i=0;i<5;i++)
            {
                float z=9f+i*8.17f;
                paving.Panel("HallTerrazzo",new Vector3(x,.034f,z),new Vector3(1.14f,.052f,7.91f),.01f);
                paving.Panel("StairGranite",new Vector3(x+Mathf.Sign(x)*.57f,.096f,z),new Vector3(.19f,.14f,7.92f),.016f);
            }
        }
        paving.Finish();
        PrefabUtility.SaveAsPrefabAsset(day.gameObject,BArt+"/Campus shared façade.prefab");
        Pool441B(root,"Đèn hiên T3",new Vector3(-1.91f,3.06f,1.70f),new Vector3(-.55f,.33f,4.62f),new Color(.98f,.79f,.58f),2.2f,7.5f,76,true);
        Pool441B(root,"Đèn cửa hành chính",new Vector3(17.62f,3.13f,52.34f),new Vector3(16.24f,.81f,51.92f),new Color(.81f,.90f,1f),1.64f,6.7f,65,false);
        Pool441B(root,"Đèn chân trụ cổng",new Vector3(-13.89f,3.14f,61.26f),new Vector3(-13.21f,.33f,58.16f),new Color(.92f,.74f,.54f),2.34f,8.48f,75,true);
        Parking441B(scene,Group(root,"Nhà xe · dáng xe và vạch"));
        Dining441B(scene,Group(root,"Căng tin · ăn, chế biến, thu khay"));
        Note441B("Campus · mặt đứng có nhịp tường, gờ và khung ô lõm, hiên và mép đường mới. Bộ mặt đứng dùng lại trong đoạn ban ngày.");
    }

    private static void Parking441B(Scene scene,Transform root)
    {
        var source=All<MeshRenderer>(scene).Single(r=>r.name=="ParkedScooter(Clone)" && Mathf.Abs(r.bounds.center.x-7.67f)<.08f);
        var warped=All<MeshRenderer>(scene).Where(r=>r.enabled && (r.name=="Xe tay ga sinh viên"||r.name=="Xe tay ga dựng nghiêng")).ToArray();
        var colors=new[]{new Color(.25f,.20f,.16f),new Color(.19f,.31f,.39f),new Color(.35f,.126f,.091f),new Color(.52f,.55f,.49f)};
        int i=0;
        foreach(var r in warped)
        {
            var p=r.bounds.center;
            r.enabled=false;
            var replacement=Object.Instantiate(source.gameObject,root).GetComponent<MeshRenderer>();
            replacement.name="Xe đứng thẳng "+(++i);
            replacement.enabled=true;
            replacement.transform.SetPositionAndRotation(p,Quaternion.Euler(0,4f*i,0)*source.transform.rotation);
            replacement.transform.localScale=source.transform.lossyScale;
            replacement.transform.position+=new Vector3(p.x-replacement.bounds.center.x,.052f-replacement.bounds.min.y,p.z-replacement.bounds.center.z);
        }
        var scooters=All<MeshRenderer>(scene).Where(r=>r.enabled && (r.name.StartsWith("ParkedScooter",StringComparison.Ordinal) ||
            r.name.StartsWith("Xe đứng thẳng",StringComparison.Ordinal)||r.name=="Xe máy khu gửi B")).Where(r=>
            r.bounds.center.x is >.4f and <14.3f && r.bounds.center.z is >36.4f and <38.65f).OrderBy(r=>r.bounds.center.x).ToArray();
        var palette=new Dictionary<string,Material>();
        foreach(var r in scooters)
        {
            int choice=i++%colors.Length;
            var mats=r.sharedMaterials;
            if(mats.Length<2)continue;
            int body=mats[0].name.EndsWith("101",StringComparison.Ordinal)?1:0;
            var key=mats[body].name+"-"+choice;
            if(!palette.TryGetValue(key,out var paint))
            {
                paint=new Material(mats[body]){name="Scooter paint "+key,enableInstancing=true};
                paint.SetColor("_BaseColor",colors[choice]);
                paint.SetFloat("_Smoothness",.48f);
                AssetDatabase.CreateAsset(paint,BArt+"/Scooter-"+key+".mat");
                palette.Add(key,paint);
            }
            mats[body]=paint;
            r.sharedMaterials=mats;
        }
        var drains=new BlockMesh43(root,"Máng thu nước và dẫn ống xuống nền","parking-drain-b",BArt);
        drains.Panel("BluePowderCoat",new Vector3(7.95f,3.149f,34.63f),new Vector3(15.2f,.14f,.19f),.018f);
        foreach(float x in new[]{1.90f,13.98f})
            drains.Bar("Metal032",new Vector3(x,.26f,34.52f),new Vector3(x,3.18f,34.52f),.083f,.085f);
        drains.Finish();
        Note441B($"Nhà xe · thay {warped.Length} xe nghiêng bởi mesh dựng đứng và căn lốp. Sơn vỏ khác nhau, giữ nguyên collider các ô đỗ.");
    }


    private static void Dining441B(Scene scene,Transform root)
    {
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name is "Bàn ăn sinh viên" or "Ghế bàn ăn" or "Ghế đã úp lên bàn"))
            r.enabled=false;
        foreach(var t in All<Transform>(scene).Where(t=>t.name=="Cây lá rộng"))
        {
            var p=t.GetComponentsInChildren<MeshRenderer>().FirstOrDefault();
            if(p && Mathf.Abs(p.bounds.center.x-24.70f)<.16f && Mathf.Abs(p.bounds.center.z-42f)<.16f)
                HideVisual441B(t);
        }
        var surfaces=new BlockMesh43(root,"Gạch nhám, quầy và chân tường bếp","canteen-b",BArt);
        surfaces.Panel("CanteenCeramic",new Vector3(23.25f,.166f,41.10f),new Vector3(9.12f,.014f,5.90f),.003f);
        surfaces.Panel("CladdingSage",new Vector3(25.82f,.72f,43.76f),new Vector3(3.44f,1.32f,.110f),.012f);
        surfaces.Panel("Laminate",new Vector3(21.91f,1.265f,42.49f),new Vector3(2.32f,.042f,.109f),.015f);
        surfaces.Finish();
        foreach(float x in new[]{20.59f,24.45f})
        foreach(float z in new[]{39.68f,42.02f})
        {
            var table=Part441B(root,"DiningTable","Bàn ăn mặt laminate",new Vector3(x,.068f,z));
            float top=table.GetComponentInChildren<MeshRenderer>().bounds.max.y;
            foreach(float side in new[]{-.45f,.45f})
            {
                bool stacked=z>41;
                var seat=Part441B(root,"DiningChair",stacked?"Ghế đặt úp sau giờ đóng":"Ghế khu ăn",new Vector3(x+side,.069f,z+(stacked?0:.58f)),
                    stacked?Quaternion.Euler(0,90*Mathf.Sign(side),180):Quaternion.Euler(0,180,0));
                if(stacked)
                {
                    // Rest the bottom of the inverted shell on the table surface.
                    var r=seat.GetComponentInChildren<MeshRenderer>();
                    seat.position+=Vector3.up*(top+.005f-r.bounds.min.y);
                }
            }
        }
        Part441B(root,"CanteenCooler","Tủ lạnh cửa kính quầy sau",new Vector3(27.28f,.135f,42.38f),Quaternion.Euler(0,0,0));
        ConfirmedModel43(root,"Assets/ThirdParty/WorldV40/Kitchen/SM_RK_Cookware_GN11Pan65_clean.fbx","Khay thu ở mặt quầy",
            new Vector3(22.76f,1.170f,42.77f),new Vector3(.36f,.076f,.27f),Quaternion.identity);
        Pool441B(root,"Đèn ô trả khay",new Vector3(22.07f,2.71f,42.36f),new Vector3(22.00f,1.14f,42.56f),new Color(1f,.80f,.55f),1.67f,4.45f,69,false);
        Note441B("Căng tin · thay toàn bộ bàn/ghế cụm ăn, căn ghế úp vào mặt bàn, dọn cây chậu lạc, thêm tủ lạnh và khu trả khay.");
    }

    private static void Office441B(Scene scene,Transform root)
    {
        RemoveStackedSigns441B(scene);
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.enabled))
        {
            var b=r.bounds;
            if(b.center.y<.086f && b.center.y>-.165f && b.size.x>3f && b.size.z>3f &&
               (r.name.Contains("Vinyl")||r.name=="terrazzo"||r.name=="stone441"||r.name=="Office_Floor"))
                r.enabled=false;
            if(FullPath44(r.transform).StartsWith("V44.1 · TrainingOffice/Kính với khe",StringComparison.Ordinal))
                r.sharedMaterials=r.sharedMaterials.Select(m=>m&&m.name=="Glass"?Finishes43["ServiceGlass"]:m).ToArray();
        }
        var finish=new BlockMesh43(root,"Sàn văn phòng liền và vách chia khu chờ","office-b",BArt);
        finish.Panel("OfficeCeramic",new Vector3(0,.012f,12),new Vector3(15.83f,.025f,23.84f),.004f);
        finish.Panel("CladdingSage",new Vector3(5.94f,1.19f,13.652f),new Vector3(3.83f,.81f,.051f),.012f);
        finish.Panel("BluePowderCoat",new Vector3(5.95f,1.63f,13.652f),new Vector3(3.85f,.103f,.18f),.013f);
        for(int i=0;i<5;i++)
        {
            float x=-4.96f+i*.985f;
            finish.Panel("Laminate",new Vector3(x,.73f,11.273f),new Vector3(.93f,1.32f,.083f),.021f);
        }
        finish.Panel("StairGranite",new Vector3(-3.0f,1.400f,11.26f),new Vector3(5.00f,.063f,.23f),.023f);
        for(int i=0;i<5;i++)
            finish.Panel("Laminate",new Vector3(-6.49f+i*.28f,2.57f,23.73f),new Vector3(.11f,.96f,.061f),.012f);
        finish.Finish();
        PanelSign43(root,"OfficeSign441B","TIẾP NHẬN HỒ SƠ",new Vector3(-3.02f,2.392f,11.202f),Quaternion.identity,2.52f,.26f,BArt);
        for(int i=0;i<3;i++)
        {
            float x=-4.45f+i*1.41f;
            PanelSign43(root,"RegistryWicket-"+i,$"{i+1:00}",new Vector3(x,1.72f,11.25f),Quaternion.identity,.23f,.14f,BArt);
        }
        PanelSign43(root,"OfficeSchedule441B","GIỜ LÀM VIỆC\n07:30–11:30   •   13:30–17:00",new Vector3(7.71f,1.64f,9.93f),Quaternion.Euler(0,90,0),1.25f,.36f,BArt);
        SchoolMesh43("Binder",root,"Bìa hồ sơ đã phân ô",new Vector3(4.78f,.886f,17.75f),new Vector3(.19f,.037f,.29f),Quaternion.Euler(0,17,0));
        Pool441B(root,"Đèn quầy số 01",new Vector3(-4.22f,3.92f,11.09f),new Vector3(-3.99f,1.52f,11.43f),new Color(.98f,.83f,.66f),2.13f,5.87f,63,true);
        Pool441B(root,"Đèn bàn ghi thông tin",new Vector3(6.17f,3.89f,16.84f),new Vector3(6.94f,.92f,16.82f),new Color(.76f,.83f,1f),1.42f,5.93f,68,false);
        Note441B("Phòng Đào tạo · một lớp ceramic duy nhất, một biển quầy, kính bán trong suốt, ô lấy số và ánh sáng địa phương.");
    }
}


