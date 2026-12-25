using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string CompleteArt = "Assets/_Project/Art/V44Complete";

    public static void Rebuild44Teaching()
    {
        foreach (var path in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(path)] = AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
        if (!AssetDatabase.IsValidFolder(CompleteArt))
            AssetDatabase.CreateFolder("Assets/_Project/Art","V44Complete");
        var scene = Open("Floor01");
        const string label = "V44 Complete · T3";
        if (scene.GetRootGameObjects().Any(go => go.name == label)) throw new InvalidOperationException("Teaching rebuild already saved.");
        var root = new GameObject(label).transform;
        var tracked = Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        var pureFurniture = new HashSet<Collider>();
        Dump44Surfaces(scene);
        RetireRoom44(scene,"A101",10.4f,23.8f,pureFurniture);
        RetireRoom44(scene,"A102",28.2f,41.8f,pureFurniture);

        foreach (var part in pureFurniture)
        {
            var old = tracked.First(s => s.StartsWith(part.GetEntityId()+":",StringComparison.Ordinal));
            tracked.Remove(old);
            part.enabled = false;
        }

        RebuildRoom44(scene, root, false);
        RebuildRoom44(scene, root, true);
        BuildGallery44(root);
        BalanceNight44(scene);
        if (!tracked.IsSubsetOf(Snapshot(scene))) throw new InvalidDataException("Unexpected changes to journey or structural bindings.");
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
        Debug.Log($"[V44 Complete] Two classroom plans and first-floor gallery authored. {pureFurniture.Count} approved furniture colliders retired and {tracked.Count} checked bindings preserved.");
    }

    public static void FinishTeachingAndBuild44Complete()
    {
        var scene=Open("Floor01");
        var root=scene.GetRootGameObjects().Single(g=>g.name=="V44 Complete · T3").transform;
        var retired=new HashSet<Collider>();
        foreach(var c in All<Collider>(scene).Where(c=>c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy))
        {
            var p=c.bounds.center;
            bool teaching=p.x is >12.1f and <22f && p.z is >12f and <23.2f && p.y is >.24f and <1.35f &&
                c.name is "Leg_Panel" or "Back";
            bool seminar=p.x is >12.1f and <22f && p.z is >32f and <40.2f && p.y is >.24f and <1.35f &&
                c.name=="Bàn đôi";
            if(!teaching && !seminar)continue;
            var candidate=teaching?c.transform.parent:c.transform;
            if(!candidate || candidate.GetComponentsInChildren<MonoBehaviour>(true).Length>0)continue;
            var parts=candidate.GetComponentsInChildren<Collider>(true);
            if(parts.Any(p=>p.isTrigger || p.bounds.size.x>3.1f || p.bounds.size.z>2.45f))
            {
                candidate=c.transform;
                parts=new[]{c};
            }
            foreach(var part in parts)retired.Add(part);
            foreach(var renderer in candidate.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
        }
        var ids=retired.Select(c=>c.GetEntityId()+":").ToArray();
        var snapshot=Snapshot(scene).Where(row=>!ids.Any(id=>row.StartsWith(id,StringComparison.Ordinal))).ToHashSet();
        foreach(var collider in retired)collider.enabled=false;
        {
            if(root.GetComponentsInChildren<Collider>().Any(c=>c.name.Contains("Mặt và chân bàn")))
                throw new InvalidOperationException("Classroom furniture has already been placed.");
            PlaceClassroomRows44(scene,Group(root,"A101 · hai dãy bàn với lối đi giữa"),false);
            PlaceClassroomRows44(scene,Group(root,"A102 · bàn nhóm đối mặt"),true);
            int count=root.GetComponentsInChildren<Collider>().Count(c=>c.name.Contains("Mặt và chân bàn"));
            if(count<8)throw new InvalidDataException($"Classroom placement yielded only {count} tables.");
            foreach(var name in new[]{"A101_ClueNote","A102_Clue_B","A102_Clue_C"})
            {
                var anchor=All<Transform>(scene).Single(t=>t.name==name).position;
                var at=new Vector3(anchor.x,(anchor.y-.035f)*.5f,anchor.z);
                SchoolMesh43("TeacherDesk",root,"Mặt bàn đọc tài liệu",at,new Vector3(1.32f,2*at.y,.64f),Quaternion.identity);
            }
            Debug.Log($"[V44 Complete] {count} tables placed with collision and three fixed supports for the unchanged clue anchors.");
        }
        if(!snapshot.IsSubsetOf(Snapshot(scene)))throw new InvalidDataException("Unexpected classroom bindings changed.");
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
        V21T3Refinement.BuildExistingScene();
    }
    private static void RetireRoom44(Scene scene,string room,float start,float end,HashSet<Collider> furniture)
    {
        var known = new HashSet<string>(StringComparer.Ordinal)
        {
            room+" student desk", room+" loose chair", room+" teaching desk", "Notebook left in class",
            "Double desk / classroom row", "Student chair", "Student notes", room+"_Desk", room+"_Chair",
            "V43 study desk collision"
        };
        foreach (var prop in All<Transform>(scene).Where(t => t.gameObject.activeInHierarchy && known.Contains(t.name)))
        {
            Vector3 p=prop.position;
            if (p.x < 9f || p.x > 22.4f || p.z < start || p.z > end || p.y > 1.4f) continue;
            // Leave any prop that owns or supports a puzzle, hiding spot or pickup.
            var subtree=prop.GetComponentsInChildren<MonoBehaviour>(true);
            if (subtree.Length>0) continue;
            foreach (var renderer in prop.GetComponentsInChildren<Renderer>(true)) renderer.enabled=false;
            foreach (var collider in prop.GetComponentsInChildren<Collider>(true).Where(c=>!c.isTrigger)) furniture.Add(collider);
        }
    }

    private static void RebuildRoom44(Scene scene, Transform parent, bool seminar, bool furnitureOnly=false)
    {
        string room=seminar?"A102":"A101";
        float z=seminar?35f:17f;
        var root=Group(parent,seminar?"A102 · phòng seminar và làm việc nhóm":"A101 · giảng đường có lối giữa");
        if(furnitureOnly)
        {
            PlaceClassroomRows44(scene,root,seminar);
            return;
        }
        var finishes=new BlockMesh43(root,"Bệ cửa, tiêu âm và vạch phân khu",room+"-finish",CompleteArt);
        for (int i=0;i<7;i++)
        {
            var bay=z-5.12f+i*1.58f;
            finishes.Panel("aluminium",new Vector3(22.77f,2.20f,bay),new Vector3(.10f,1.73f,1.31f),.022f);
            finishes.Panel("glazing",new Vector3(22.708f,2.22f,bay),new Vector3(.035f,1.46f,1.10f),.014f);
            finishes.Panel("charcoal",new Vector3(22.615f,2.17f,bay),new Vector3(.14f,.044f,1.20f));
            finishes.Panel("concrete",new Vector3(22.57f,1.37f,bay),new Vector3(.26f,.089f,1.42f),.016f);
        }

        if (seminar)
        {
            foreach(float x in new[]{13.1f,17.1f,20.9f})
            foreach(float row in new[]{32.5f,36.8f})
                PlaceTeachingTable44(scene,root,new Vector3(x,0,row),true);
        }
        else
        {
            foreach(float x in new[]{13.6f,19.75f})
            foreach(float row in new[]{13.6f,16.3f,19f,21.65f})
                PlaceTeachingTable44(scene,root,new Vector3(x,0,row),false);
            finishes.Panel("navy", new Vector3(16.67f,.011f,17.62f),new Vector3(.91f,.018f,10.7f),.006f);
        }

        for(int i=0;i<4;i++)
            finishes.Panel(seminar?"navy":"darkgreen",new Vector3(9.17f+i*.38f,2.58f,z+6.63f),new Vector3(.27f,1.10f,.074f),.02f);
        finishes.Finish();
        SchoolMesh43("CorkBoard",root,"Bảng thông báo có khung gỗ",new Vector3(11.34f,1.94f,z+6.58f),
            new Vector3(1.49f,.86f,.092f),Quaternion.identity);
        PanelSign43(root,room+"-notice",seminar?"THẢO LUẬN NHÓM\nGHI TÊN TRƯỚC KHI SỬ DỤNG":"GIẢNG ĐƯỜNG A101\nLỐI ĐI GIỮA LUÔN ĐỂ TRỐNG",
            new Vector3(11.34f,1.94f,z+6.51f),Quaternion.identity,1.31f,.52f,CompleteArt);
        Practical43(root,"Ánh sáng hắt vào từ dãy cửa",new Vector3(21.72f,3.2f,z+1.19f),1.9f,6.9f,
            seminar?new Color(.64f,.79f,1f):new Color(1f,.83f,.67f));

    }

    private static void PlaceClassroomRows44(Scene scene, Transform root, bool seminar)
    {
        float[] columns=seminar ? new[]{13.1f,17.1f,20.9f} : new[]{13.6f,19.75f};
        float[] rows=seminar ? new[]{32.5f,36.8f} : new[]{13.6f,16.3f,19f,21.65f};
        foreach(float x in columns)
        foreach(float z in rows)
            PlaceTeachingTable44(scene,root,new Vector3(x,0,z),seminar);
    }
    private static void PlaceTeachingTable44(Scene scene,Transform root,Vector3 p,bool seminar)
    {
        var prospective=new Bounds(p+Vector3.up*.48f,new Vector3(2.16f,.56f,seminar?1.96f:1.17f));
        var obstacles=All<Collider>(scene).Where(c=>c.enabled && c.gameObject.activeInHierarchy &&
            !c.isTrigger && c.bounds.size.y > .21f && c.bounds.size.x < 5f && c.bounds.size.z < 5f &&
            c.bounds.Intersects(prospective)).ToArray();
        if(obstacles.Length>0)
            Debug.Log("[V44 table clearance] "+p+" "+string.Join(", ",obstacles.Select(c=>c.name+" @ "+c.bounds.center.ToString("F2")+" "+c.bounds.size.ToString("F2"))));
        if(obstacles.Length>0)
            return;
        foreach(float row in seminar?new[]{-.37f,.37f}:new[]{0f})
        {
            var at=p+new Vector3(0,.375f,row);
            var angle=Quaternion.Euler(0,row>0?0:180,0);
            SchoolMesh43("DoubleDesk",root,seminar?"Bàn thảo luận":"Bàn giảng đường",at,new Vector3(1.90f,.75f,.635f),angle);
            Collision43(root,"Mặt và chân bàn",at,new Vector3(1.88f,.75f,.615f));
            float back=seminar?Mathf.Sign(row):1f;
            foreach(float side in new[]{-.47f,.47f})
            {
                var chair=p+new Vector3(side,.435f,row+back*(side>0?.74f:.62f));
                SchoolMesh43("StudentChair",root,"Ghế sinh viên",chair,new Vector3(.45f,.87f,.46f),
                    Quaternion.Euler(0,(back>0?180:0)+(side>0?10:-2),0));
                Collision43(root,"Ghế",chair+Vector3.down*.22f,new Vector3(.42f,.44f,.39f));
            }
            if ((Mathf.RoundToInt(p.z)%3)!=1)
                SchoolMesh43("Binder",root,"Vở ghi của sinh viên",at+new Vector3(.34f,.389f,.10f),
                    new Vector3(.215f,.031f,.293f),Quaternion.Euler(0,p.z*6f,0));
        }
    }

    private static void BuildGallery44(Transform parent)
    {
        var root=Group(parent,"Nhịp trụ và cửa vào trục giảng đường");
        var ceiling=new BlockMesh43(root,"Dầm dẫn hướng, phù điêu số tầng và hệ đèn", "T1-gallery",CompleteArt);
        foreach(float z in new[]{9.8f,25.85f,41.8f})
        {
            foreach(float x in new[]{-6.17f,6.17f})
            {
                ceiling.Panel("plaster",new Vector3(x,1.78f,z),new Vector3(.46f,3.56f,.63f),.048f);
                ceiling.Panel("navy",new Vector3(x,.41f,z),new Vector3(.50f,.82f,.68f),.045f);
                Collision43(root,"Cột hành lang",new Vector3(x,1.78f,z),new Vector3(.45f,3.56f,.61f));
            }
            ceiling.Panel("plaster",new Vector3(0,3.60f,z),new Vector3(12.45f,.39f,.65f),.035f);
            ceiling.Panel("charcoal",new Vector3(0,3.37f,z),new Vector3(3.1f,.052f,.27f),.019f);
            ceiling.Panel("coldLamp",new Vector3(0,3.34f,z),new Vector3(2.83f,.018f,.135f),.006f);
        }
        ceiling.Finish();
    }

    private static void BalanceNight44(Scene scene)
    {
        foreach (var light in All<Light>(scene).Where(l=>l.isActiveAndEnabled && l.type!=LightType.Directional))
        {
            var p=light.transform.position;
            bool lab=p.x is >7.5f and <22.9f && p.z is >45.9f and <59.8f && p.y is >2.35f and <4.8f;
            bool stair=p.x is >-18.9f and <-4.1f && p.z is >64.6f and <69.2f && p.y is >2f and <8.7f;
            if(lab || stair)
            {
                light.intensity*=lab?.49f:.63f;
                light.range=Mathf.Min(light.range,lab?5.6f:6.5f);
            }
        }
    }

    private static void Dump44Surfaces(Scene scene)
    {
        var rows=All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy)
            .Where(r=>r.bounds.center.y>10.3f && r.bounds.center.y<13.9f ||
                r.bounds.center.y<.45f && r.bounds.center.y>-.3f && r.bounds.size.x*r.bounds.size.z>2f)
            .Select(r=>string.Join("\t",r.name,r.transform.parent?.name,r.bounds.center.ToString("F3"),
                r.bounds.size.ToString("F3"),string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))));
        File.WriteAllLines("D:/Game3D-01/IntegrationBackups/V44_Complete/T3-surfaces.tsv",rows);
    }
}
