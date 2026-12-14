using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V22T3Environment
{
    private const string Vendor = "Assets/RetroStyleGames/HorrorSchool";
    private const string Floor = "Assets/_Project/Scenes/Floor01_Prototype.unity";
    private const string Content = "Assets/_Project/Materials/V22";

    public static void Audit()
    {
        var scene = EditorSceneManager.OpenScene($"{Vendor}/Scenes/HorrorSchool_Classroom_Demo_URP.unity", OpenSceneMode.Single);
        var mats = SceneObjects(scene).SelectMany(t => t.GetComponents<MeshRenderer>())
            .SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
        var unsupported = mats.Where(m => !m.shader || !m.shader.isSupported).ToArray();
        var missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(scene.GetRootGameObjects().First());
        Debug.Log($"[V22 demo] Pipeline={GraphicsSettings.currentRenderPipeline?.name}; shader materials={mats.Length}; unsupported={unsupported.Length}; root missing scripts={missing}");
        if (unsupported.Length != 0) throw new InvalidDataException("Unsupported vendor shaders.");
        foreach (var dir in AssetDatabase.FindAssets("t:Prefab",new[]{Vendor}))
        {
            string p = AssetDatabase.GUIDToAssetPath(dir);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            var sample = Object.Instantiate(asset);
            try
            {
                sample.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                sample.transform.localScale = Vector3.one;
                var rs = sample.GetComponentsInChildren<MeshRenderer>();
                if (rs.Length > 0)
                {
                    var bounds = rs[0].bounds;
                    foreach(var r in rs.Skip(1)) bounds.Encapsulate(r.bounds);
                    Debug.Log($"[V22 model] {asset.name} center={V(bounds.center)} size={V(bounds.size)} materials={string.Join(",",rs.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.shader.name).Distinct())}");
                }
            }
            finally { Object.DestroyImmediate(sample); }
        }
        string folder = Arg("-hus-v22-evidence");
        if (folder != null)
        {
            foreach (var cam in SceneObjects(scene).Select(t=>t.GetComponent<Camera>()).Where(c=>c))
            {
                Debug.Log($"[V22 demo] camera={cam.name} position={V(cam.transform.position)} euler={V(cam.transform.eulerAngles)}");
                Capture(cam,Path.Combine(folder,cam.name+".jpg"));
            }
        }
        scene = EditorSceneManager.OpenScene(Floor,OpenSceneMode.Single);
        foreach (var door in SceneObjects(scene).Select(t=>t.GetComponent<DoorInteraction>()).Where(d=>d))
        {
            if (door.RequiredKeyId != "Key_A101") continue;
            foreach(var t in door.GetComponentsInChildren<Transform>(true))
            {
                var c = t.GetComponent<Collider>();
                Debug.Log($"[V22 A101 door] {t.name} position={V(t.position)} scale={V(t.lossyScale)} renderer={t.GetComponent<Renderer>() != null} collider={c?.GetType().Name}");
            }
        }
        foreach (var t in SceneObjects(scene).Where(t=>t.name is "A101_CodeCabinet" or "A101_ClueNote" or "A101_Name" or "Key_A101_Label" or "Direction_Sign"))
            Debug.Log($"[V22 A101 anchor] {t.name} position={V(t.position)} parent={t.parent?.name}");
    }

    private static string V(Vector3 v) => FormattableString.Invariant($"({v.x:F3},{v.y:F3},{v.z:F3})");
    private static string Arg(string flag)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a,flag);
        return i < 0 || i+1 == a.Length ? null : a[i+1];
    }

    private static IEnumerable<Transform> SceneObjects(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true));

    private static void Capture(Camera camera,string path)
    {
        var target = camera.targetTexture;
        var active = RenderTexture.active;
        var buffer = RenderTexture.GetTemporary(960,540,24);
        var pixels = new Texture2D(960,540,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=buffer;
            camera.Render();
            RenderTexture.active=buffer;
            pixels.ReadPixels(new Rect(0,0,960,540),0,0);
            pixels.Apply();
            File.WriteAllBytes(path,pixels.EncodeToJPG(90));
        }
        finally
        {
            camera.targetTexture=target;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(buffer);
            Object.DestroyImmediate(pixels);
        }
    }
    private const string RootName = "V22 Principal Evil / T3 sample";
    private static Transform art;
    private static readonly Dictionary<string,GameObject> prefabs = new(StringComparer.Ordinal);
    private static int visuals;

    public static void AuthorAndBuild()
    {
        if (Arg("-hus-v19-output") == null)
            throw new ArgumentException("Pass a separate Windows build output.");
        var scene = EditorSceneManager.OpenScene(Floor, OpenSceneMode.Single);
        if (scene.GetRootGameObjects().Any(o => o.name == RootName))
            throw new InvalidOperationException("V22 environment is already installed.");
        string[] original = PhysicsSignature();
        LoadPrefabs();
        if (!AssetDatabase.IsValidFolder(Content))
            AssetDatabase.CreateFolder("Assets/_Project/Materials","V22");

        art = new GameObject(RootName).transform;
        var classroom = Group(art,"A101 / built fabric");
        var hall = Group(art,"Ground floor / modular corridor");
        var previously = Find(scene,"V20 • T3 Ground Floor");
        var v21 = Find(scene,"V21 T3 Classroom and Corridor");
        Retire(previously);
        Retire(Find(scene,"A101 / three rows and center aisle"));
        Retire(Find(scene,"Ceiling luminaires"));
        foreach (var light in v21.GetComponentsInChildren<Light>()) light.enabled = false;
        foreach (var old in v21.GetComponentsInChildren<Transform>().Where(t => t.name is
                     "Inset notice board" or "Milled wooden notice frame").ToArray()) Retire(old);

        var room = Find(scene,"Room_A101");
        var passage = Find(scene,"Main_Corridor_14m_Wide");
        ReplaceEnvelope(room,classroom,true);
        ReplaceEnvelope(passage,hall,false);
        foreach (var exterior in new[] {Find(scene,"Room_A102"),Find(scene,"Room_LAB")})
        {
            foreach (Transform wall in exterior)
            {
                if (!wall.name.Contains("_Front_") || !wall.TryGetComponent<MeshRenderer>(out var r)) continue;
                var surface = r.bounds;
                var outside = new Bounds(new Vector3(surface.min.x-.018f,surface.center.y,surface.center.z),
                    new Vector3(.045f,surface.size.y,surface.size.z));
                LineWall(hall,outside);
            }
        }

        FurnishRoom(scene,classroom,Find(scene,"A101_Classroom"));
        FurnishHall(scene,hall);
        ReplaceDoor(scene,classroom);
        AdjustWayfinding(scene);
        LightRoom(classroom);
        LightHall(hall);
        FinishVisuals(scene);

        if (!original.SequenceEqual(PhysicsSignature()) || art.GetComponentsInChildren<Collider>(true).Length != 0 ||
            art.GetComponentsInChildren<MonoBehaviour>(true).Any())
            throw new InvalidOperationException("V22 visual geometry changed gameplay components or colliders.");
        Save(scene);
        Debug.Log($"[V22 art] {visuals} vendor placements; {original.Length} unchanged original colliders.");
        Bake(scene);
        V21T3Refinement.BuildExistingScene();
    }

    public static void FinishAndBuild()
    {
        if (Arg("-hus-v19-output") == null) throw new ArgumentException("Windows build output is required.");
        var scene = EditorSceneManager.OpenScene(Floor,OpenSceneMode.Single);
        art=Find(scene,RootName);
        LoadPrefabs();
        string[] original=PhysicsSignature();
        FinishVisuals(scene);
        if (!original.SequenceEqual(PhysicsSignature()))
            throw new InvalidOperationException("Finishing V22 unexpectedly modified colliders.");
        Bake(scene);
        V21T3Refinement.BuildExistingScene();
    }

    internal static void LoadPrefabs()
    {
        if (prefabs.Count != 0) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab",new[] { Vendor }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            prefabs.Add(prefab.name.Replace("P_RSG_",""),prefab);
        }
    }

    private static void FinishVisuals(Scene scene)
    {
        // The suspended tiles are single-sided. Keep the original opaque ceiling
        // as a shadow caster so exterior lights cannot project the grid indoors.
        foreach (string name in new[] { "A101_Ceiling", "Corridor_Ceiling" })
        {
            var roof=Find(scene,name).GetComponent<MeshRenderer>();
            roof.enabled=true;
            roof.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        }
        foreach (var legacy in SceneObjects(scene).Where(t=>t.name=="A101_Desk_Visual").ToArray())
            Retire(legacy);
        foreach (var shelf in SceneObjects(scene).Where(t=>t.name=="Open_Bookcase").ToArray())
        {
            var renderer=shelf.GetComponentInChildren<MeshRenderer>();
            if (renderer && renderer.bounds.center.z>16f && renderer.bounds.center.z<18f)
                Retire(shelf);
        }
        foreach(var book in SceneObjects(scene).Where(t=>t.name is "Closed course register" or "Paper edges" or "Cloth cover")
                    .Where(t=>Vector3.Distance(t.position,new Vector3(22.05f,1.73f,17))<.28f).ToArray())
            Retire(book);

        var room=Find(scene,"A101 / built fabric");
        Fit(room.Find("Classroom supplies shelf").gameObject,new Vector3(21.9f,.86f,17f),
            new Vector3(1.18f,1.72f,.58f),Quaternion.Euler(0,180,0));
        if(!room.Find("Window cavity backing"))
        {
            foreach(float z in new[]{14f,20f})
                Mount("WallPanel",room,"Window cavity backing",new Vector3(23.24f,2.70f,z),
                    new Vector3(.10f,5.39f,3.46f),Quaternion.identity);
        }

        var hinge=Find(scene,"CabinetDoor_Hinge");
        var old=hinge.Find("CabinetDoor");
        if(!hinge.Find("Principal Evil cabinet leaf"))
        {
            var surface=old.GetComponent<MeshRenderer>().bounds;
            Retire(old);
            Mount("DoorLeaf_Classroom",hinge,"Principal Evil cabinet leaf",surface.center,
                new Vector3(surface.size.z,surface.size.y,.06f),Quaternion.Euler(0,90,0));
            Mount("DoorWireGlass_Classroom",hinge,"Cabinet wired window",
                new Vector3(surface.center.x-.011f,surface.center.y+.125f,surface.center.z),
                new Vector3(.181f,.385f,.004f),Quaternion.Euler(0,90,0));
        }
        var paint=AssetDatabase.LoadAssetAtPath<Material>($"{Vendor}/Shared/Materials/M_RSG_Shared_SagePaint.mat");
        foreach (Transform part in hinge.parent)
            if(part.name is "Cabinet_Top" or "Cabinet_Back" or "Cabinet_Side")
                part.GetComponent<MeshRenderer>().sharedMaterial=paint;
    }

    private static string[] PhysicsSignature() => Object.FindObjectsByType<Collider>(
            FindObjectsInactive.Include)
        .Select(c => GlobalObjectId.GetGlobalObjectIdSlow(c)+EditorJsonUtility.ToJson(c)+c.transform.localToWorldMatrix)
        .OrderBy(value=>value,StringComparer.Ordinal).ToArray();

    private static Transform Find(Scene scene,string name) => SceneObjects(scene).Single(t=>t.name == name);
    private static Transform Group(Transform parent,string name)
    {
        var obj = new GameObject(name).transform;
        obj.SetParent(parent,false);
        return obj;
    }

    private static void Retire(Transform original)
    {
        foreach (var r in original.GetComponentsInChildren<MeshRenderer>(true))
            r.enabled=false;
    }

    private static void ReplaceEnvelope(Transform source,Transform parent,bool room)
    {
        foreach (Transform part in source)
        {
            if (!part.TryGetComponent<MeshRenderer>(out var r)) continue;
            var b = r.bounds;
            if (part.name.EndsWith("_Floor",StringComparison.Ordinal))
            {
                LayGrid(parent, room ? "A101 Vinyl" : "Hall Vinyl", "VinylFloor", b, b.max.y+.012f, 1.15f);
                r.enabled=false;
            }
            else if (part.name.EndsWith("_Ceiling",StringComparison.Ordinal))
            {
                LayGrid(parent,room ? "A101 Suspended Ceiling" : "Hall Suspended Ceiling",
                    "CeilingTile",b,b.min.y-.030f,1.2f);
                r.enabled=false;
            }
            else if (part.name.Contains("Wall") || part.name.Contains("Solid") || part.name.Contains("_Front_") ||
                     part.name.EndsWith("_Lintel",StringComparison.Ordinal))
            {
                if (part.name == "A101_East_Wall")
                {
                    WindowWall(parent,b);
                    // The solid collision behind the glazing remains unchanged.
                }
                else LineWall(parent,b);
                r.enabled=false;
            }
            else if (part.name.StartsWith("A101_Frame_",StringComparison.Ordinal))
                r.enabled=false;
        }
    }

    private static void LineWall(Transform parent,Bounds wall)
    {
        bool acrossX = wall.size.x > wall.size.z;
        float length = acrossX ? wall.size.x : wall.size.z;
        if (length < .08f) return;
        var tangent = acrossX ? Vector3.right : Vector3.forward;
        var rotation = acrossX ? Quaternion.Euler(0,90,0) : Quaternion.identity;
        int panels = Mathf.Max(1,Mathf.RoundToInt(length/2f));
        float step = length/panels;
        float depth = acrossX ? wall.size.z : wall.size.x;
        for(int i=0;i<panels;i++)
        {
            Vector3 p = wall.center + tangent*((i+.5f)*step-length*.5f);
            Mount("WallPanel",parent,"Painted plaster panel",p,new Vector3(depth,wall.size.y,step),rotation);
            if(wall.min.y>.15f) continue;
            float sign = acrossX ? (p.z<17?1:-1) : (p.x<0?1:-1);
            if (parent.name.Contains("A101") && !acrossX && p.x<8) sign=1;
            Vector3 normal=(acrossX?Vector3.forward:Vector3.right)*sign;
            Mount("Baseboard",parent,"Timber and rubber skirting",
                new Vector3(p.x,.07f,p.z)+normal*(depth*.5f+.012f),new Vector3(.025f,.14f,step),rotation);
        }
    }

    private static void WindowWall(Transform parent,Bounds wall)
    {
        float x=wall.center.x;
        float lo=wall.min.z;
        float hi=wall.max.z;
        foreach(float z in new[]{14f,20f})
        {
            float width=3.42f;
            Span(lo,z-width/2);
            Mount("WindowWall",parent,"Recessed opening",new Vector3(x,wall.center.y,z),
                new Vector3(width,wall.size.y,.20f),Quaternion.Euler(0,-90,0));
            Mount("Window",parent,"Original sash and glazing",new Vector3(wall.min.x-.07f,2.90f,z),
                new Vector3(3.12f,2.05f,.23f),Quaternion.Euler(0,-90,0));
            Mount("WallHalfPanel",parent,"Dark sealed recess behind glass", new Vector3(wall.max.x+.09f,2.90f,z),
                new Vector3(.16f,2.13f,3.26f),Quaternion.identity);
            lo=z+width/2;
        }
        Span(lo,hi);

        void Span(float from,float to)
        {
            if(to-from<.05f)return;
            LineWall(parent,new Bounds(new Vector3(x,wall.center.y,(from+to)/2),
                new Vector3(wall.size.x,wall.size.y,to-from)));
        }
    }

    internal static void LayGrid(Transform parent,string label,string source,Bounds space,float y,float module,string destination=Content)
    {
        var template = Visual(source,parent,"Grid template");
        template.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var b = BoundsOf(template);
        var renderers = template.GetComponentsInChildren<MeshRenderer>();
        var groups = new Dictionary<Material,List<CombineInstance>>();
        int nx=Mathf.CeilToInt(space.size.x/module), nz=Mathf.CeilToInt(space.size.z/module);
        float sx=space.size.x/nx, sz=space.size.z/nz;
        // Use one renderer per material and ten-meter strip to retain frustum culling.
        int rowsPerStrip=Mathf.Max(1,Mathf.FloorToInt(10f/sz));
        for(int start=0;start<nz;start+=rowsPerStrip)
        {
            groups.Clear();
            for(int z=start;z<Mathf.Min(nz,start+rowsPerStrip);z++)
            for(int x=0;x<nx;x++)
            {
                var center = new Vector3(space.min.x+(x+.5f)*sx,y,space.min.z+(z+.5f)*sz);
                var scale = new Vector3(sx/b.size.x,1f,sz/b.size.z);
                var tile=Matrix4x4.TRS(center,Quaternion.identity,scale)*Matrix4x4.Translate(-b.center);
                foreach(var renderer in renderers)
                {
                    var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                    var mats=renderer.sharedMaterials;
                    for(int slot=0;slot<mesh.subMeshCount;slot++)
                    {
                        var material = mats[Mathf.Min(slot,mats.Length-1)];
                        if (!groups.TryGetValue(material,out var parts)) groups.Add(material,parts=new List<CombineInstance>());
                        parts.Add(new CombineInstance {mesh=mesh,subMeshIndex=slot,
                            transform=tile*renderer.localToWorldMatrix});
                    }
                }
            }
            int id=0;
            foreach(var pair in groups)
            {
                var name=$"{label} {start:00}-{id++}";
                var mesh=new Mesh {name=name,indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);
                AssetDatabase.CreateAsset(mesh,$"{destination}/{name}.asset");
                var obj=Group(parent,name);
                obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }
        Object.DestroyImmediate(template);
    }

    private static void FurnishRoom(Scene scene,Transform parent,Transform original)
    {
        foreach(Transform part in original)
            if(part.name is "Window_Frame" or "Window_Glass_Prototype" or "Window_Mullion" or "Writing_Board" or
                "Chalk_Tray" or "Board_Text" or "Bookcase" or "Ceiling_Fixture" or "Light_Diffuser" or "Notebook" or "Teacher_Books")
            {
                Retire(part);
                if(part.name=="Board_Text")
                    foreach(var graphic in part.GetComponentsInChildren<UnityEngine.UI.Graphic>()) graphic.enabled=false;
            }

        foreach(var old in SceneObjects(scene).Where(t=>t.name=="Pinned sheet" && t.position.x>19f &&
                     t.position.z>10f && t.position.z<10.25f).ToArray()) Retire(old);
        foreach(float row in new[]{13f,17f,21f})
        foreach(float x in new[]{15f,19f})
        {
            Mount("DoubleDesk",parent,"Double desk / classroom row",new Vector3(x,.377f,row),
                new Vector3(2.05f,.754f,.80f),Quaternion.Euler(0,180,0));
            foreach(float side in new[]{-.52f,.52f})
                Mount("StudentChair",parent,"Student chair",new Vector3(x+side,.467f,row+1.16f),
                    new Vector3(.47f,.934f,.48f),Quaternion.Euler(0,180,0));
            Mount("Binder",parent,"Student notes",new Vector3(x-.39f,.772f,row-.12f),
                new Vector3(.30f,.036f,.22f),Quaternion.Euler(0,7+row,0));
        }
        Mount("TeacherDesk",parent,"Desk under the existing clue",new Vector3(17,.414f,11.25f),
            new Vector3(2.1f,.828f,.99f),Quaternion.identity);
        Mount("OfficeChair",parent,"Teacher chair",new Vector3(17,.477f,10.59f),new Vector3(.58f,.95f,.61f),Quaternion.identity);
        Mount("Textbooks",parent,"Teacher's materials",new Vector3(16.32f,.929f,11.23f),
            new Vector3(.32f,.20f,.26f),Quaternion.Euler(0,9,0));
        Mount("Paper",parent,"Attendance sheet",new Vector3(17.58f,.830f,11.13f),
            new Vector3(.23f,.003f,.28f),Quaternion.Euler(0,-18,0));
        Mount("Chalkboard",parent,"Main chalkboard",new Vector3(17.2f,2.47f,10.17f),
            new Vector3(5.72f,1.62f,.14f),Quaternion.Euler(0,180,0));
        Mount("Clock",parent,"Wall clock",new Vector3(17.35f,3.91f,10.18f),
            new Vector3(.43f,.43f,.12f),Quaternion.Euler(0,180,0));
        Mount("ProjectionScreen",parent,"Projection pull-down rail",new Vector3(17.2f,3.57f,10.29f),
            new Vector3(3.10f,.27f,.17f),Quaternion.Euler(0,180,0));
        Mount("Projector",parent,"Ceiling projector assembly",new Vector3(16.5f,5.02f,14.61f),
            new Vector3(.53f,.69f,.51f),Quaternion.Euler(0,180,0));
        Mount("Bookshelf",parent,"Classroom supplies shelf",new Vector3(22.64f,.97f,17.2f),
            new Vector3(1.12f,1.94f,.38f),Quaternion.Euler(0,-90,0));
        Mount("FilingCabinet",parent,"Teacher filing cabinet",new Vector3(21.58f,.67f,10.47f),
            new Vector3(.53f,1.34f,.61f),Quaternion.Euler(0,180,0));

        var fabric = Find(scene,"A101 / three rows and center aisle");
        foreach(Transform window in fabric)
            if (window.name=="Open curtains on existing window")
                 foreach(var r in window.GetComponentsInChildren<Renderer>(true)) r.enabled=true;
    }

    private static void FurnishHall(Scene scene,Transform parent)
    {
        foreach(Transform marker in Find(scene,"Corridor_Furnishings"))
        {
            if(marker.name!="Notice_Board")continue;
            var p=marker.position;
            Mount("CorkBoard",parent,"Cork board for HUS notices",new Vector3(p.x+.054f,p.y,p.z),
                new Vector3(3.21f,1.62f,.071f),Quaternion.Euler(0,-90,0));
            Retire(marker);
        }
        foreach(float z in new[]{6f,24.5f,43f,59.3f})
        {
            Mount("Pilaster",parent,"Plaster pilaster",new Vector3(-6.92f,2.68f,z),
                new Vector3(.39f,5.35f,.15f),Quaternion.Euler(0,90,0));
        }
        Mount("DoubleTierLocker",parent,"Locker at existing west furnishing edge",
            new Vector3(-6.65f,.913f,23.2f),new Vector3(.41f,1.82f,.38f),Quaternion.Euler(0,-90,0));
        Mount("FireAlarm",parent,"Wall alarm",new Vector3(-6.95f,2.10f,32.47f),
            new Vector3(.18f,.24f,.085f),Quaternion.Euler(0,-90,0));
    }

    private static void ReplaceDoor(Scene scene,Transform parent)
    {
        var door=SceneObjects(scene).Select(t=>t.GetComponent<DoorInteraction>())
            .Single(d=>d && d.RequiredKeyId=="Key_A101");
        var moving=door.transform;
        var leaf=moving.Find("Door_Mesh");
        if(!leaf || !leaf.TryGetComponent<BoxCollider>(out var collision))
            throw new InvalidDataException("A101 moving door collider not found.");
        var ext=collision.bounds;
        Mount("DoorFrame_Classroom",parent,"Steel jamb with the original clearance",new Vector3(7,1.494f,17),
            new Vector3(2.08f,2.988f,.235f),Quaternion.Euler(0,90,0));
        Retire(leaf);
        var vis=Visual("ClassroomDoor",moving,"A101 vendor moving leaf");
        foreach(Transform child in vis.transform)
             if(child.name!="DoorPivot") Retire(child);
        var pivot=vis.transform.Find("DoorPivot");
        if(!pivot)throw new InvalidDataException("Principal Evil door pivot missing.");
        foreach(Transform part in pivot)
             if(part.name.Contains("Handle",StringComparison.OrdinalIgnoreCase)) Retire(part);
        Fit(vis,ext.center,new Vector3(ext.size.z,ext.size.y,.118f),Quaternion.Euler(0,90,0));
        foreach(var handle in moving.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="A101_Handle").ToArray())
        {
            var b=handle.bounds;
            Mount(b.center.x<7f?"DoorHandleFront_Classroom":"DoorHandleBack_Classroom",moving,"Lever at original hand contact",
                b.center,new Vector3(b.size.z,b.size.y,b.size.x),Quaternion.Euler(0,b.center.x<7f?90:270,0));
            handle.enabled=false;
        }
        foreach(var plate in moving.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="A101_Handle_Plate"))
            plate.enabled=false;
    }

    private static void AdjustWayfinding(Scene scene)
    {
        foreach(var t in SceneObjects(scene).OfType<RectTransform>())
        {
            if(t.name.StartsWith("Key_A101_Label",StringComparison.Ordinal) || t.name.StartsWith("A101_Clue_Label",StringComparison.Ordinal))
            {
                foreach(var graphic in t.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) graphic.enabled=false;
            }
            else if(t.name=="Direction_Sign")
                t.localScale*=.70f;
        }
        foreach(var text in SceneObjects(scene).Select(t=>t.GetComponent<UnityEngine.UI.Text>())
                     .Where(t=>t && t.text.StartsWith("TANG 1 - A101",StringComparison.Ordinal)))
        {
            var sign = text.GetComponentInParent<Canvas>();
            if(sign && sign.renderMode==RenderMode.WorldSpace)sign.transform.localScale*=.53f;
        }
    }

    private static void LightRoom(Transform parent)
    {
        foreach(var position in new[]{new Vector3(12,5.29f,13),new Vector3(20,5.29f,13),
                    new Vector3(12,5.29f,20),new Vector3(20,5.29f,20)})
        {
            Mount("CeilingLightDim",parent,"School fluorescent, integral light housing",position,
                new Vector3(1.40f,.105f,.52f),Quaternion.identity);
            Spot(parent,position+Vector3.down*.12f,Quaternion.Euler(90,0,0),
                new Color(.99f,.91f,.76f),18f,11f,119f);
        }
        foreach(float z in new[]{14f,20f})
            Spot(parent,new Vector3(22.56f,3.42f,z),Quaternion.Euler(29,-90,0),
                new Color(.61f,.73f,.91f),8f,11f,75f);
    }
    private static void LightHall(Transform parent)
    {
        for(int z=5;z<61;z+=7)
        {
            var p=new Vector3(0,5.29f,z);
            Mount("CeilingLightDim",parent,"School fluorescent, integral light housing",p,
                new Vector3(1.38f,.10f,.55f),Quaternion.identity);
            Spot(parent,p+Vector3.down*.11f,Quaternion.Euler(90,0,0),new Color(.94f,.93f,.81f),
                z%2==0?16f:12f,14f,125f);
        }
    }

    private static void Spot(Transform parent,Vector3 point,Quaternion facing,Color color,float power,float range,float angle)
    {
        var t=Group(parent,"Mixed light at fixture");
        t.SetPositionAndRotation(point,facing);
        var light=t.gameObject.AddComponent<Light>();
        light.type=LightType.Spot;
        light.lightmapBakeType=LightmapBakeType.Mixed;
        light.color=color;
        light.intensity=power;
        light.range=range;
        light.spotAngle=angle;
        light.innerSpotAngle=angle*.65f;
        light.shadows=LightShadows.Soft;
        light.shadowResolution=LightShadowResolution.Low;
        light.shadowStrength=.72f;
    }

    private static void Bake(Scene scene)
    {
        foreach(var r in art.GetComponentsInChildren<MeshRenderer>())
        {
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.ContributeGI);
            r.receiveGI=ReceiveGI.LightProbes;
            r.lightProbeUsage=LightProbeUsage.BlendProbes;
            r.scaleInLightmap=0f;
        }
        Save(scene);
        if (!Lightmapping.Bake() || !LightmapSettings.lightProbes || LightmapSettings.lightProbes.count==0)
            throw new InvalidOperationException("The V22 scene did not produce baked GI probes.");
        var reflection=Find(scene,"A101 interior reflection").GetComponent<ReflectionProbe>();
        reflection.mode=ReflectionProbeMode.Custom;
        reflection.intensity=.32f;
        string path=$"{Content}/A101 Reflection.exr";
        if(!Lightmapping.BakeReflectionProbe(reflection,path)) throw new InvalidOperationException("Could not bake A101 reflection.");
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        reflection.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if (!reflection.customBakedTexture) throw new InvalidDataException("Baked reflection is missing.");
        Save(scene);
        Debug.Log($"[V22 lighting] probes={LightmapSettings.lightProbes.count}; lightmaps={LightmapSettings.lightmaps.Length}; reflection={reflection.mode}");
    }

    private static void Save(Scene scene)
    {
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the V22 floor.");
    }

    internal static GameObject Mount(string id,Transform parent,string name,Vector3 center,Vector3 size,Quaternion rotation)
    {
        return Mount(prefabs[id],parent,name,center,size,rotation);
    }

    internal static GameObject Mount(GameObject model,Transform parent,string name,Vector3 center,Vector3 size,Quaternion rotation)
    {
        var clone=Visual(model,parent,name);
        Fit(clone,center,size,rotation);
        visuals++;
        return clone;
    }

    private static GameObject Visual(string id,Transform parent,string name)
        => Visual(prefabs[id],parent,name);

    private static GameObject Visual(GameObject model,Transform parent,string name)
    {
        var holder=Group(parent,name);
        foreach(Transform child in model.transform)
            Copy(child,holder);
        CopyMesh(model.transform,holder);
        return holder.gameObject;
    }

    private static void Copy(Transform source,Transform parent)
    {
        var part=Group(parent,source.name);
        part.SetLocalPositionAndRotation(source.localPosition,source.localRotation);
        part.localScale=source.localScale;
        CopyMesh(source,part);
        foreach(Transform child in source) Copy(child,part);
    }

    private static void CopyMesh(Transform source,Transform destination)
    {
        if(!source.TryGetComponent<MeshRenderer>(out var renderer) ||
            !source.TryGetComponent<MeshFilter>(out var filter))return;
        destination.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
        var copy=destination.gameObject.AddComponent<MeshRenderer>();
        copy.sharedMaterials=renderer.sharedMaterials;
        copy.shadowCastingMode=renderer.shadowCastingMode;
        copy.receiveShadows=renderer.receiveShadows;
        copy.enabled=renderer.enabled;
    }

    private static void Fit(GameObject visual,Vector3 center,Vector3 size,Quaternion rotation)
    {
        var t=visual.transform;
        t.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var b=BoundsOf(visual);
        t.localScale=Vector3.Scale(t.localScale,new Vector3(
            size.x/Mathf.Max(.0001f,b.size.x),size.y/Mathf.Max(.0001f,b.size.y),
            size.z/Mathf.Max(.0001f,b.size.z)));
        t.rotation=rotation;
        t.position+=center-BoundsOf(visual).center;
    }

    private static Bounds BoundsOf(GameObject obj)
    {
        var renderers=obj.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
        if(renderers.Length==0)throw new InvalidDataException($"No visible mesh on {obj.name}.");
        var b=renderers[0].bounds;
        foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
        return b;
    }}
