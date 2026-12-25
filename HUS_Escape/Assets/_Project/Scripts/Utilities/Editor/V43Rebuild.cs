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
    private const string Rebuild43 = "V43 rebuilt rooms and street elevations";

    public static void AuthorV43()
    {
        V22T3Environment.LoadPrefabs();
        // Stage outside architecture first so the daytime set can receive the same meshes.
        foreach (string area in new[]{"Campus","TrainingOffice","Floor01"})
        {
            var scene=Open(area);
            if(scene.GetRootGameObjects().Any(g=>g.name==Rebuild43)) continue;
            var protectedBindings=Protected43(scene);
            var root=new GameObject(Rebuild43).transform;
            if(area=="Campus") Campus43(scene,root);
            else if(area=="TrainingOffice") Office43(scene,root);
            else School43(scene,root);
            if(!protectedBindings.SequenceEqual(Protected43(scene)))
                throw new InvalidDataException("Unexpected move of a collider, waypoint or interaction in "+scene.name);
            ValidateScripts(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
    }

    private static string[] Protected43(Scene scene)
    {
        // The desks being replaced are the sole geometry deliberately excluded.
        var exempt=All<Collider>(scene).Where(c=>c.name is "A101_Desk" or "V43 study desk collision")
            .Select(c=>c.GetEntityId()+":").ToArray();
        return Snapshot(scene).Where(value=>!exempt.Any(id=>value.StartsWith(id,StringComparison.Ordinal))).ToArray();
    }

    private static GameObject SchoolMesh43(string mesh,Transform parent,string name,Vector3 center,Vector3 size,Quaternion rotation)
    {
        var path=AssetDatabase.FindAssets("SM_RSG_"+mesh+" t:Model",new[]{"Assets/RetroStyleGames/HorrorSchool"})
            .Select(AssetDatabase.GUIDToAssetPath).Single(p=>Path.GetFileNameWithoutExtension(p)=="SM_RSG_"+mesh);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var go=V22T3Environment.Mount(model,parent,name,center,size,rotation);
        FinishVisual(go);
        return go;
    }

    private static void School43(Scene scene,Transform root)
    {
        var plaster=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
        var ivory=Surface43("HUS classroom enamel",plaster,new Color(.67f,.70f,.63f),.27f);
        var corridor=Surface43("HUS corridor warm plaster",plaster,new Color(.74f,.69f,.55f),.19f);
        var tile=Surface43("HUS dark ceramic plinth",plaster,new Color(.27f,.37f,.36f),.30f);

        var a101=All<Transform>(scene).Single(t=>t.name=="A101 / built fabric");
        foreach(var retired in a101.Cast<Transform>().Where(t=>t.name is "Double desk / classroom row" or "Student chair" or "Student notes"))
            retired.gameObject.SetActive(false);
        foreach(var desk in All<BoxCollider>(scene).Where(c=>c.name=="A101_Desk" && c.bounds.center.z>12f))
        { desk.enabled=false; }
        var classroom=Group(root,"A101 • three teaching aisles");
        int column=0;
        foreach(float x in new[]{13.2f,17.0f,20.7f})
        {
            foreach(float z in new[]{13.9f,17.0f,20.1f})
            {
                var at=new Vector3(x,.375f,z);
                SchoolMesh43("DoubleDesk",classroom,"A101 student desk",at,new Vector3(1.80f,.750f,.70f),Quaternion.Euler(0,180,0));
                var collider=new GameObject("V43 study desk collision").AddComponent<BoxCollider>();
                collider.transform.SetParent(classroom,true);
                collider.transform.position=at;
                collider.size=new Vector3(1.78f,.75f,.68f);
                for(int i=0;i<2;i++)
                    SchoolMesh43("StudentChair",classroom,"A101 loose chair",at+new Vector3(i==0?-.46f:.46f,.081f,1.00f+.09f*i),
                        new Vector3(.45f,.91f,.48f),Quaternion.Euler(0,180+(i==1?9:-3)+column,0));
                if(column%2==0) Mount("Binder",classroom,"Notebook left in class",at+new Vector3(.29f,.40f,-.02f),
                    new Vector3(.20f,.026f,.24f),Quaternion.Euler(0,12f,0));
                column++;
            }
        }

        // Dress existing floor and wall colliders in place, keeping room dimensions and all thresholds.
        var shells=All<BoxCollider>(scene).Where(c=>c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy &&
            (c.name.StartsWith("A101_",StringComparison.Ordinal) || c.name.StartsWith("A102_",StringComparison.Ordinal) ||
             c.name.StartsWith("LAB_",StringComparison.Ordinal) || c.name.Contains("Corridor",StringComparison.Ordinal)))
            .Where(c=>c.name.Contains("Wall",StringComparison.Ordinal)).ToArray();
        foreach(var wall in shells)
        {
            var b=wall.bounds;
            bool alongZ=b.size.x<b.size.z;
            float span=alongZ?b.size.z:b.size.x;
            float depth=alongZ?b.extents.x:b.extents.z;
            if(span<2.1f || b.size.y<2.64f || depth>.52f)continue;
            var side=alongZ?Vector3.right:Vector3.forward;
            var pose=alongZ?Side:Quaternion.identity;
            Vector3 mid=new Vector3(b.center.x,b.min.y+.55f,b.center.z);
            foreach(float sign in new[]{-1f,1f})
            {
                var front=mid+side*sign*(depth+.075f);
                Coat40(Mount("WallHalfPanel",root,"Continuous washable ceramic wall base",front,
                    new Vector3(span-.08f,1.00f,.042f),pose),tile);
            }
            if(wall.TryGetComponent<MeshRenderer>(out var visible) &&
               visible.sharedMaterials.Length>0)
                visible.sharedMaterials=visible.sharedMaterials.Select(_=>wall.name.Contains("Corridor",StringComparison.Ordinal)?corridor:ivory).ToArray();
        }
        var cover=All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy &&
            r.bounds.center.x is > 3.6f and < 6.8f && r.bounds.center.z is > 49.2f and < 58.5f &&
            r.bounds.center.y is > .76f and < 1.65f && r.bounds.size.y is > 1.5f and < 2.4f &&
            r.bounds.size.x is > .42f and < 1.6f && r.bounds.size.z is > .44f and < 2.15f &&
            !r.name.Contains("Door",StringComparison.OrdinalIgnoreCase))
            .OrderBy(r=>(r.bounds.center-new Vector3(4.8f,1.05f,54.4f)).sqrMagnitude).FirstOrDefault();
        if(cover)
        {
            var b=cover.bounds;
            SchoolMesh43("DoubleTierLocker",root,"Steel corridor locker at existing cover",b.center,
                new Vector3(b.size.z,b.size.y,b.size.x),Quaternion.Euler(0,-90f,0));
            cover.enabled=false;
            Debug.Log($"[V43] Locker replaces {cover.name} at {b.center:F2}.");
        }
        var film=All<MidnightCinematic>(scene).Single();
        var campus=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/V40/V43CampusElevations.prefab");
        if(campus && film.campusSet) PrefabUtility.InstantiatePrefab(campus,film.campusSet);
        var entry=All<JourneySceneEntry>(scene).Single();
        foreach(var label in All<TextMesh>(scene).Where(t=>t.text.Length>0 && t.transform.position.y is > 2.45f and < 14.5f))
        {
            var renderer=label.GetComponent<MeshRenderer>();
            if(!renderer || renderer.bounds.size.magnitude < 1.4f)continue;
            if(!label.GetComponent<PhysicalScreenText>()) label.gameObject.AddComponent<PhysicalScreenText>();
            if(renderer.bounds.size.magnitude>3.2f)
                label.characterSize*=.78f;
        }
        foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name.StartsWith("ExitRoute_Arrow",StringComparison.Ordinal)))
            r.enabled=false;
        for(int floor=0;floor<3;floor++)
        {
            Vector3 landmark=floor==0?new Vector3(0,3.74f,54f):floor==1?new Vector3(-18,9.06f,67f):new Vector3(-37,14.42f,91f);
            Practical43(root,"Night landing pool "+(floor+1),landmark,3.3f,7.2f, floor==1?new Color(.80f,.88f,1):new Color(1,.81f,.56f));
        }
        Practical43(root,"LAB standby cast",new Vector3(17.7f,2.55f,48.05f),.7f,4.3f,new Color(.72f,.86f,1));
        var poster=Mount("CorkBoard",root,"Computer laboratory schedules",
            new Vector3(21.9f,1.71f,46.36f),new Vector3(1.30f,.64f,.09f),Quaternion.identity);
        var labelAnchor=Group(root,"V43 floor plates");
        Sign43(labelAnchor,entry.viewCamera,"TẦNG 2 · PHÒNG TRỰC",new Vector3(-19.7f,2.45f+5.4f,68.0f),Quaternion.identity);
        Sign43(labelAnchor,entry.viewCamera,"TẦNG 3 · KỸ THUẬT",new Vector3(-36.9f,2.45f+10.8f,92.2f),Quaternion.identity);
        Debug.Log($"[V43] Refitted {shells.Length} corridor and classroom wall sections and the A101 seating rows.");
    }

    private static Material Surface43(string name,Material source,Color tone,float gloss)
    {
        var mat=Finish40Material(name,tone,gloss,0);
        if(source)
        {
            mat.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
            mat.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));
            mat.SetFloat("_BumpScale",.45f);
            mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static void Practical43(Transform parent,string name,Vector3 point,float intensity,float range,Color color)
    {
        var lamp=Group(parent,name).gameObject.AddComponent<Light>();
        lamp.transform.SetPositionAndRotation(point,Quaternion.Euler(90,0,0));
        lamp.type=LightType.Spot;
        lamp.intensity=intensity;
        lamp.range=range;
        lamp.spotAngle=83f;
        lamp.innerSpotAngle=42f;
        lamp.color=color;
        lamp.shadows=LightShadows.None;
    }

    private static void Sign43(Transform parent,Camera camera,string wording,Vector3 point,Quaternion rotation)
    {
        var text=Group(parent,wording).gameObject.AddComponent<TextMesh>();
        text.transform.SetPositionAndRotation(point,rotation);
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.font=font;
        text.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        text.fontSize=48;
        text.characterSize=.043f;
        text.anchor=TextAnchor.MiddleCenter;
        text.text=wording;
        text.color=new Color(.85f,.89f,.87f);
        text.gameObject.AddComponent<PhysicalScreenText>();
    }

    private static void Campus43(Scene scene,Transform root)
    {
        var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
        var stucco=Surface43("Campus ochre concrete",source,new Color(.68f,.61f,.46f),.21f);
        var frame=Surface43("Campus dark window recess",source,new Color(.23f,.30f,.32f),.30f);
        foreach(var box in All<MeshRenderer>(scene).Where(r=>r.enabled && r.name is "T3_Building" or "Office_Exterior").ToArray())
        {
            var b=box.bounds;
            bool school=box.name=="T3_Building";
            int floors=school?3:2;
            float sign=school?1:-1;
            float front=school?b.max.z:b.min.z;
            int bays=school?8:5;
            float width=b.size.x/bays;
            float pitch=b.size.y/floors;
            box.sharedMaterials=box.sharedMaterials.Select(_=>stucco).ToArray();
            for(int i=0;i<bays;i++)
            {
                float x=b.min.x+(i+.5f)*width;
                if(i!=bays-1)
                    Coat40(Mount("Pilaster",root,"Continuous facade pier",
                        new Vector3(x+width*.5f,b.center.y,front+sign*.31f),
                        new Vector3(.245f,b.size.y-.2f,.58f),Quaternion.identity),stucco);
                for(int level=1;level<floors;level++)
                {
                    float y=b.min.y+(level+.44f)*pitch;
                    Coat40(Mount("WallHalfPanel",root,"Recessed facade window liner",new Vector3(x,y,front+sign*.32f),
                        new Vector3(width*.75f,1.72f,.035f),Quaternion.identity),frame);
                    SchoolMesh43("Window",root,"Aluminium window bay",new Vector3(x,y,front+sign*.37f),
                        new Vector3(width*.72f,1.55f,.16f),Quaternion.Euler(0,school?180f:0f,0));
                    Coat40(Mount("WallHalfPanel",root,"Window drip apron",new Vector3(x,y-.86f,front+sign*.42f),
                        new Vector3(width*.85f,.13f,.40f),Quaternion.identity),stucco);
                }
            }
        }
        Practical43(root,"Canteen closed task lighting",new Vector3(17.8f,2.89f,35.57f),1.20f,4.6f,new Color(.84f,.92f,.97f));
        var catalog=Group(root,"Campus facade meshes for morning view");
        foreach(var child in root.Cast<Transform>().Where(t=>t.name.Contains("facade",StringComparison.OrdinalIgnoreCase)||
            t.name is "Aluminium window bay" or "Window drip apron").ToArray()) child.SetParent(catalog,true);
        const string prefab="Assets/_Project/Art/V40/V43CampusElevations.prefab";
        PrefabUtility.SaveAsPrefabAsset(catalog.gameObject,prefab);
    }

    private static void Office43(Scene scene,Transform root)
    {
        var desk=All<MeshRenderer>(scene).Single(r=>r.name=="Reception_Counter").bounds;
        var wall=All<MeshRenderer>(scene).Single(r=>r.name=="Office_BackWall").bounds;
        var front=Group(root,"Administration filing and service area");
        for(int i=0;i<4;i++)
        {
            float x=wall.center.x+(i-1.5f)*1.12f;
            SchoolMesh43("FilingCabinet",front,"Floor-standing student records",
                new Vector3(x,1.0f,wall.min.z-.38f),new Vector3(1.0f,2f,.57f),Quaternion.identity);
        }
        SchoolMesh43("Telephone",front,"Reception handset",
            new Vector3(desk.min.x+.36f,desk.max.y+.06f,desk.center.z),new Vector3(.18f,.12f,.24f),Quaternion.Euler(0,15,0));
        Mount("CorkBoard",front,"Public noticeboard on back wall",
            new Vector3(wall.center.x-3.40f,2.08f,wall.min.z-.092f),new Vector3(1.40f,.94f,.08f),Quaternion.identity);
        Practical43(root,"Reception islands at night",
            new Vector3(desk.center.x,3.45f,desk.center.z),2.75f,6.6f,new Color(1,.86f,.64f));
    }
}
