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

public static class V24T3Redesign
{
    private const string ScenePath = "Assets/_Project/Scenes/Floor01_Prototype.unity";
    private const string Materials = "Assets/_Project/Materials/V24";
    private const string Root = "V24 • T3";
    private static readonly Quaternion FaceRoom = Quaternion.Euler(0, 180, 0);
    private static readonly HashSet<Collider> ReplacedColliders = new();

    public static void FinishAndBuild()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var art = Find(scene, Root);
        if (!art.Find("Jonctions des volées"))
        {
            var bindings = All<MonoBehaviour>(scene).Where(c => c && c is not Graphic).ToDictionary(c => c, Binding);
            int removed = RemoveRoomLayers(scene);
            CloseStairTransitions(art);
            Physics.SyncTransforms();
            CheckRoomAccess();
            CheckStairs();
            if (bindings.Any(p => p.Value != Binding(p.Key)))
                throw new InvalidOperationException("Finishing changed a serialized gameplay binding.");
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save V24 finish.");
            Debug.Log($"[V24] Disabled {removed} superseded room renderers and closed four stair transitions.");
        }
        V21T3Refinement.BuildExistingScene();
    }

    public static void SealExposedViewsAndBuild()
    {
        V22T3Environment.LoadPrefabs();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var art = Find(scene, Root);
        if (art.Find("Sảnh chân thang và khe kỹ thuật"))
            throw new InvalidOperationException("The V24 landing and pit are already sealed.");
        var additions = Group(art, "Sảnh chân thang và khe kỹ thuật");
        var bindings = All<MonoBehaviour>(scene).Where(c => c && c is not Graphic).ToDictionary(c => c, Binding);
        var flight = art.Find("Cầu thang và an ninh").Find("Tầng 1–2");
        var plaster = flight.Find("Trần dốc kín").GetComponent<MeshRenderer>().sharedMaterial;
        LandingWalls(additions,plaster);
        Slab(additions,"Trần sảnh thấp",new Vector3(-5,3.03f,64.44f),new Vector3(-3.05f,3.03f,64.44f),
            new Vector3(-3.05f,3.03f,69.56f),new Vector3(-5,3.03f,69.56f),Vector3.up*.18f,plaster,true);
        AddServicePit(additions);
        ReplaceExitSigns(scene, additions);
        Physics.SyncTransforms();
        CheckRoomAccess();
        CheckStairs();
        if (bindings.Any(p => p.Value != Binding(p.Key)))
            throw new InvalidOperationException("Sealing the landing changed a serialized gameplay binding.");
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save V24 landing and pit.");
        Debug.Log("[V24] Low stair landing enclosed; render-only service pit preserves the jump and fall route.");
        V21T3Refinement.BuildExistingScene();
    }

    public static void SeparateOppositePanelsAndBuild()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var art = Find(scene,Root);
        var structure = art.Find("Cầu thang và an ninh");
        var first = structure.Find("Tầng 1–2");
        var second = structure.Find("Tầng 2–3");
        var plaster = first.Find("Trần dốc kín").GetComponent<MeshRenderer>().sharedMaterial;
        FlightWalls(first,new Vector3(-5,.09f,67),new Vector3(-15.80f,5.49f,67),plaster);
        FlightWalls(second,new Vector3(-37,5.49f,76),new Vector3(-37,10.89f,86.8f),plaster);
        var landing = art.Find("Sảnh chân thang và khe kỹ thuật");
        LandingWalls(landing,plaster);
        AddServicePit(landing,true);
        Physics.SyncTransforms();
        CheckRoomAccess();
        CheckStairs();
        CheckStairSides(first,new Vector3(-5,.09f,67),new Vector3(-15.80f,5.49f,67));
        CheckStairSides(second,new Vector3(-37,5.49f,76),new Vector3(-37,10.89f,86.8f));
        var low = new Vector3(-4.07f,1.6f,67);
        foreach (int side in new[] {-1,1})
            if (!Physics.RaycastAll(low,Vector3.forward*side,2.9f,~0,QueryTriggerInteraction.Ignore)
                .Any(h => h.collider.transform.parent == landing))
                throw new InvalidOperationException("A landing side is missing.");
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save distinct shaft panels.");
        Debug.Log("[V24] Both sides of both flights and the low landing have separate meshes and verified collision coverage.");
        V21T3Refinement.BuildExistingScene();
    }

    private static void LandingWalls(Transform additions, Material plaster)
    {
        var previous = additions.Cast<Transform>().Where(t => t.name == "Vách sảnh thấp").ToArray();
        int index = 0;
        foreach (float z in new[] {64.62f,69.38f})
        {
            var name = $"Vách sảnh thấp {index+1}";
            Slab(additions,name,new Vector3(-5,-.17f,z),new Vector3(-3.05f,-.17f,z),
                new Vector3(-3.05f,3.05f,z),new Vector3(-5,3.05f,z),Vector3.forward*(z>67f?.18f:-.18f),
                plaster,true,additions.Find(name) ?? previous.ElementAtOrDefault(index));
            index++;
        }
    }

    private static void AddServicePit(Transform parent, bool rebind = false)
    {
        // This lining masks the exterior sky through the traversal gap. It never catches a falling player.
        const float left = -33.02f, right = -31.48f, south = 86.79f, north = 108.02f;
        const float top = 10.55f, bottom = 7.5f;
        var concrete = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V19/Brushed steel.mat");
        var path = $"{Materials}/Lòng khe kỹ thuật.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(concrete) { name = "Lòng khe kỹ thuật" };
            material.SetColor("_BaseColor",new Color(.095f,.103f,.106f));
            material.SetFloat("_Smoothness",.14f);
            material.SetFloat("_Metallic",.10f);
            AssetDatabase.CreateAsset(material,path);
        }
        var faces = parent.Cast<Transform>().Where(t => t.name == "Mặt trong khe").ToArray();
        var ends = parent.Cast<Transform>().Where(t => t.name == "Đầu khe").ToArray();
        int index = 0;
        foreach (float x in new[] { left,right })
        {
            var name = $"Mặt trong khe {index+1}";
            Slab(parent,name,new Vector3(x,bottom,south),new Vector3(x,bottom,north),
                new Vector3(x,top,north),new Vector3(x,top,south),Vector3.right*.085f,material,false,
                parent.Find(name) ?? faces.ElementAtOrDefault(index));
            index++;
        }
        index = 0;
        foreach (float z in new[] { south,north })
        {
            var name = $"Đầu khe {index+1}";
            Slab(parent,name,new Vector3(left,bottom,z),new Vector3(right,bottom,z),
                new Vector3(right,top,z),new Vector3(left,top,z),Vector3.forward*.085f,material,false,
                parent.Find(name) ?? ends.ElementAtOrDefault(index));
            index++;
        }
        if (!rebind)
            Slab(parent,"Đáy khe",new Vector3(left,bottom,south),new Vector3(right,bottom,south),
                new Vector3(right,bottom,north),new Vector3(left,bottom,north),Vector3.down*.10f,material,false);
    }

    private static void ReplaceExitSigns(Scene scene, Transform art)
    {
        foreach (var face in All<MeshRenderer>(scene).Where(r => r.name == "Mặt biển EXIT").ToArray())
        {
            var b = face.bounds;
            var panel = new Vector3(.82f,.23f,.09f);
            var center = b.center + Vector3.up * .18f;
            var direction = b.size.x >= b.size.z ? FaceRoom : Quaternion.Euler(0f,90f,0f);
            Prop("ExitSign",art,"Biển thoát hiểm",center,panel,direction);
            face.enabled = false;
        }
        foreach (var t in All<Transform>(scene).Where(t => t.name.StartsWith("Chữ • EXIT",StringComparison.Ordinal)))
        {
            Hide(t);
            foreach (var graphic in t.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
        }
    }

    private static int RemoveRoomLayers(Scene scene)
    {
        int removed = 0;
        foreach (var renderer in All<MeshRenderer>(scene).Where(r => r.enabled))
        {
            var b = renderer.bounds;
            if (b.center.x is < 8f or > 23.05f || !(b.center.z is > 28f and < 42f or > 46f and < 60f)) continue;
            string layer = renderer.transform.root.name;
            string parent = renderer.transform.parent?.name;
            string name = renderer.name;
            bool obsolete = layer switch
            {
                "Campus collection - archival furniture" => parent is "SchoolDesk_01" or "SchoolChair_01",
                "Floor01_VisualPolish" => parent is "Window_Details" or "Board_Frame" or "A102_Key_Desk_Visual" or "Cabinet_Details"
                    || name == "Cabinet_Label_OpaqueBacking",
                "Night art — Floor01" => name is "Window crossbar" or "Window mullion" or "Pinned sheet" or "Key row",
                "V18 Environment Art" => parent is "Notebooks and loose forms" or "Enclosed fluorescent luminaire"
                    || name is "Chalk trough" or "Eraser" or "Ceiling projector" or "Projector optical housing",
                "Floor01_QuestV3_LAB" => name is "Powder-coated LAB chassis" or "Removable access panel" or "Stamped vent",
                _ => false
            };
            if (!obsolete) continue;
            renderer.enabled = false;
            removed++;
        }
        foreach (var canvas in All<Canvas>(scene).Where(c => c.renderMode == RenderMode.WorldSpace &&
                     (c.name == "A102_Sequence_Label" || c.name.StartsWith("Cabinet_Label",StringComparison.Ordinal))))
        {
            if (canvas.name != "A102_Sequence_Label" && canvas.transform.position.z is < 28f or > 42f) continue;
            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
        }
        return removed;
    }

    private static void CloseStairTransitions(Transform art)
    {
        var joins = Group(art, "Jonctions des volées");
        var shaft = art.Find("Cầu thang và an ninh").Find("Tầng 1–2");
        var plaster = shaft.Find("Trần dốc kín").GetComponent<MeshRenderer>().sharedMaterial;
        Cap("Lối vào tầng 1",new Vector3(-5,3.025f,67),Vector3.forward,Vector3.left,5.46f);
        Cap("Chiếu nghỉ tầng 2",new Vector3(-15.80f,8.425f,67),Vector3.forward,Vector3.left,9.25f);
        Cap("Lối vào tầng 2",new Vector3(-37,8.425f,76),Vector3.right,Vector3.forward,9.25f);
        Cap("Chiếu nghỉ tầng 3",new Vector3(-37,13.825f,86.8f),Vector3.right,Vector3.forward,14.52f);

        void Cap(string name, Vector3 start, Vector3 axis, Vector3 normal, float height)
        {
            var half = axis * 2.56f;
            var rise = Vector3.up * (height-start.y);
            Slab(joins,name,start-half,start+half,start+half+rise,start-half+rise,normal*.16f,plaster,true);
        }
    }

    public static void Author()
    {
        if (!AssetDatabase.IsValidFolder(Materials))
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "V24");
        V22T3Environment.LoadPrefabs();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (scene.GetRootGameObjects().Any(root => root.name == Root))
            throw new InvalidOperationException("The V24 scene is already authored.");
        ReplacedColliders.Clear();
        var gameplay = All<MonoBehaviour>(scene).Where(c => c && c is not Graphic)
            .ToDictionary(c => c, Binding);
        var colliders = All<Collider>(scene).ToDictionary(c => c,
            c => EditorJsonUtility.ToJson(c) + c.transform.localToWorldMatrix.ToString("F6"));
        var art = new GameObject(Root).transform;
        BuildClassroom(scene, Group(art, "A102 • Phòng học"));
        BuildLab(scene, Group(art, "LAB • Phòng máy"));
        BuildSecurity(scene, Group(art, "Cầu thang và an ninh"));

        Physics.SyncTransforms();
        CheckRoomAccess();
        CheckStairs();
        int missing = All<Transform>(scene).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        var changed = gameplay.Where(p => !p.Key || p.Value != Binding(p.Key))
            .Select(p => p.Key ? $"{p.Key.name} ({p.Key.GetType().Name})" : "Removed component").ToArray();
        if (missing != 0 || changed.Length != 0)
            throw new InvalidOperationException($"Missing scripts: {missing}. Changed bindings: {string.Join(", ",changed)}");
        if (colliders.Where(pair => !ReplacedColliders.Contains(pair.Key)).Any(pair => !pair.Key ||
            pair.Value != EditorJsonUtility.ToJson(pair.Key) + pair.Key.transform.localToWorldMatrix.ToString("F6")))
            throw new InvalidOperationException("An existing collider outside the retired furniture and stair enclosure changed.");
        if (art.GetComponentsInChildren<MeshRenderer>().Any(r => !r.GetComponent<MeshFilter>().sharedMesh ||
            r.sharedMaterials.Any(m => !m || m.shader.name == "Hidden/InternalErrorShader")))
            throw new InvalidOperationException("V24 visual material or mesh missing.");

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save V24 scene.");
        Debug.Log($"[V24] {gameplay.Count} behaviour bindings unchanged. {ReplacedColliders.Count} legacy furniture/enclosure colliders retired. No missing scripts.");
    }

    private static string Binding(MonoBehaviour component) =>
        EditorJsonUtility.ToJson(component) + (component.GetType().Name == "WorldSignFace"
            ? "" // World-space lettering can be resized without moving interaction anchors.
            : component.transform.localToWorldMatrix.ToString("F6"));

    private static void BuildClassroom(Scene scene, Transform art)
    {
        ClearRoomFurniture(scene, "A102", "A102_Classroom", "A102_Desk");
        BlockFurniture(art, "TeacherDesk", "Bàn giảng viên • manh mối B", 15, 31, 2.1f, .826f, .91f);
        Prop("OfficeChair", art, "Ghế giảng viên", new Vector3(15, .475f, 29.95f), new Vector3(.58f,.95f,.62f));
        Prop("Chalkboard", art, "Bảng giảng", new Vector3(17.55f, 2.44f, 28.21f), new Vector3(5.8f,1.62f,.14f), FaceRoom);
        Prop("Clock", art, "Đồng hồ", new Vector3(17.2f, 3.68f, 28.22f), new Vector3(.35f,.35f,.12f), FaceRoom);
        Prop("ProjectionScreen", art, "Màn chiếu", new Vector3(17.2f, 3.4f, 28.31f), new Vector3(3.1f,.24f,.18f), FaceRoom);
        Prop("Projector", art, "Máy chiếu", new Vector3(17.6f, 4.99f, 34.8f), new Vector3(.53f,.74f,.51f), FaceRoom);
        Prop("Textbooks", art, "Sách giáo trình", new Vector3(14.32f,.895f,30.88f), new Vector3(.32f,.138f,.25f));
        foreach (float z in new[] { 33.5f, 36.2f, 39f })
        foreach (float x in new[] { 15f, 18.8f })
        {
            bool hasClue = x == 18.8f && z == 39f;
            float top = hasClue ? .851f : .756f;
            BlockFurniture(art, "DoubleDesk", "Bàn đôi", x, z, 2.05f, top, .82f, FaceRoom);
            foreach (float delta in new[] { -.52f,.52f })
                Prop("StudentChair", art, "Ghế sinh viên", new Vector3(x+delta,.46f,z+.94f),
                    new Vector3(.47f,.92f,.48f), FaceRoom);
            if (!hasClue)
                Prop("Binder", art, "Vở ghi", new Vector3(x-.49f,top+.018f,z-.11f),
                    new Vector3(.30f,.036f,.22f), Quaternion.Euler(0, x+z, 0));
        }
        var store = Find(scene, "Supply_Cabinet").GetComponent<MeshRenderer>().bounds;
        Prop("FilingCabinet", art, "Tủ học cụ", store.center, store.size);
        ReplaceRoomDoors(scene, art, "A102", 35f);
        FinishRoomShell(scene, art, "A102", 32f, 38f, 35f);
        DressSequenceCabinet(scene, art);
    }

    private static void BuildLab(Scene scene, Transform art)
    {
        var oldFurniture = Find(scene, "LAB_Computer_Room");
        var old = oldFurniture.GetComponentsInChildren<MeshRenderer>(true);
        var room = Find(scene, "Room_LAB");
        var details = All<Transform>(scene).Where(t => t.name == "LAB_Workstation_Details").ToArray();
        var exemplar = details.OrderBy(t => t.Find("Computer_Tower").position.z)
            .ThenBy(t => t.Find("Computer_Tower").position.x).First();
        var casing = room.Find("Computer_Monitor").GetComponent<MeshRenderer>();
        var basePart = room.Find("Computer_Base").GetComponent<MeshRenderer>();
        var screen = old.First(r => r.name == "Screen");
        var keyboard = old.First(r => r.name == "Keyboard");
        var mouse = old.First(r => r.name == "Mouse");
        var deskRow = Group(art, "Dãy máy tính và lối đi giữa");
        foreach (float z in new[] { 49.7f, 56.4f })
        foreach (float x in new[] { 13.8f, 16.2f, 18.6f, 21f })
        {
            var station = Group(deskRow, "Máy trạm");
            BlockFurniture(station, "TeacherDesk", "Bàn máy tính", x, z, 1.66f, .758f, .87f, FaceRoom);
            Prop("StudentChair", station, "Ghế phòng máy", new Vector3(x,.47f,z+.92f),
                new Vector3(.48f,.94f,.5f), FaceRoom);
            Reuse(casing, station, "Vỏ màn hình", new Vector3(x,1.115f,z-.235f), new Vector3(.56f,.338f,.066f));
            Reuse(screen, station, "Mặt màn hình", new Vector3(x,1.121f,z-.196f), new Vector3(.52f,.298f,.008f));
            Reuse(basePart, station, "Đế màn hình", new Vector3(x,.773f,z-.235f), new Vector3(.29f,.03f,.20f));
            Reuse(exemplar.Find("Monitor_Stem").GetComponent<MeshRenderer>(), station, "Chân màn hình",
                new Vector3(x,.875f,z-.243f), new Vector3(.067f,.176f,.065f));
            Reuse(keyboard, station, "Bàn phím", new Vector3(x-.08f,.773f,z+.185f), new Vector3(.405f,.029f,.142f));
            var keyGroup = exemplar.Find("Keyboard_Keys");
            CopyDetails(keyGroup, station, "Phím nổi", new Vector3(x-.08f,.79f,z+.18f), new Vector3(.375f,.006f,.124f));
            Reuse(mouse, station, "Chuột", new Vector3(x+.27f,.774f,z+.184f), new Vector3(.061f,.032f,.108f));
            Reuse(exemplar.Find("Computer_Tower").GetComponent<MeshRenderer>(), station, "Thùng máy",
                new Vector3(x+.56f,.273f,z-.03f), new Vector3(.20f,.546f,.43f));
            Reuse(exemplar.Find("Tower_Power").GetComponent<MeshRenderer>(), station, "Đèn thùng máy",
                new Vector3(x+.56f,.435f,z+.189f), new Vector3(.026f,.022f,.009f));
        }
        ClearRoomFurniture(scene, "LAB", "LAB_Computer_Room", "LAB_Desk", "Computer_Monitor", "Computer_Base");
        foreach (var detail in details) Hide(detail);
        var terminal = oldFurniture.Find("Teacher_Terminal");
        terminal.GetComponent<MeshRenderer>().enabled = true;
        BlockFurniture(art, "TeacherDesk", "Bàn máy tính trung tâm", 19, 47.4f, 2.05f, .80f, .88f);
        Prop("Whiteboard", art, "Bảng phòng máy", new Vector3(16.55f,2.30f,46.17f),
            new Vector3(4.9f,1.38f,.115f), FaceRoom);
        Prop("Telephone", art, "Điện thoại nội bộ", new Vector3(18.24f,.843f,47.24f), new Vector3(.19f,.086f,.193f));
        var hatch = Find(scene, "LAB_Breaker").GetComponent<MeshRenderer>();
        var hatchBounds = hatch.bounds;
        Prop("DoorLeaf_Classroom", art, "Mặt tủ điện", hatchBounds.center,
            new Vector3(hatchBounds.size.z,hatchBounds.size.y,hatchBounds.size.x), Quaternion.Euler(0, 90, 0));
        hatch.enabled = false;
        foreach (var (name, prefab, yaw) in new[] {
                 ("LAB_Device_A","FilingCabinet",0f), ("LAB_Device_B","FilingCabinet",90f),
                 ("LAB_Device_C","DoubleTierLocker",90f) })
        {
            var body = Find(scene, name).GetComponent<MeshRenderer>();
            var b = body.bounds;
            var size = yaw == 0f ? b.size : new Vector3(b.size.z,b.size.y,b.size.x);
            Prop(prefab, art, name + " • Vỏ thiết bị", b.center, size, Quaternion.Euler(0,yaw,0));
            body.enabled = false;
        }
        ElectricalBox(art, "Hộp nối dây dãy máy", new Vector3(22.87f,.91f,50.8f), new Vector3(.15f,.28f,.27f));
        ElectricalBox(art, "Hộp nối dây tủ mạng", new Vector3(22.87f,.91f,55.1f), new Vector3(.15f,.28f,.27f));
        ReplaceRoomDoors(scene, art, "LAB", 53f);
        FinishRoomShell(scene, art, "LAB", 50f, 56f, 53f);
    }

    private static void ClearRoomFurniture(Scene scene, string room, string interiors, params string[] replaces)
    {
        var enclosure = Find(scene, "Room_" + room);
        foreach (Transform original in enclosure)
            if (replaces.Contains(original.name) || original.name.Contains("_Frame_"))
            {
                Hide(original);
                if (replaces.Contains(original.name)) RetireCollision(original);
            }
        var old = Find(scene, interiors);
        Hide(old);
        foreach (var render in old.GetComponentsInChildren<Collider>(true))
            if (render.gameObject.name != "Supply_Cabinet") RetireCollision(render.transform);
        foreach (var oldDesk in All<Transform>(scene).Where(t => t.name == room + "_Desk_Visual"))
            Hide(oldDesk);
        var v23 = Find(scene, "V23 World Art").Find(room);
        foreach (Transform replaced in v23)
            if (replaced.name.EndsWith("Principal Evil", StringComparison.Ordinal) ||
                replaced.name.EndsWith(" • " + room, StringComparison.Ordinal)) Hide(replaced);
    }

    private static void FinishRoomShell(Scene scene, Transform art, string room, float left, float right, float center)
    {
        var old = Find(scene, "V23 World Art").Find(room);
        foreach (Transform tiles in old)
            if (tiles.name.StartsWith(room + " Vinyl", StringComparison.Ordinal)) Hide(tiles);
        var floor = Find(scene, room + "_Floor").GetComponent<MeshRenderer>().bounds;
        V22T3Environment.LayGrid(art, $"{room} • Linoleum", "VinylFloor", floor, floor.max.y+.008f, 1.73f, Materials);
        foreach (float z in new[] { left,right })
        {
            Prop("Window", art, "Cửa sổ khung kim loại", new Vector3(22.888f,2.85f,z),
                new Vector3(3.16f,1.88f,.17f), Quaternion.Euler(0,90,0));
            Prop("Baseboard", art, "Bệ cửa sổ", new Vector3(22.80f,1.90f,z),
                new Vector3(.28f,.09f,3.26f));
        }
        foreach (float x in new[] { 12.55f,19.9f })
        foreach (float z in new[] { center-3.2f,center+3.2f })
            Prop("CeilingLightDim", art, "Đèn trần liền khung", new Vector3(x,5.29f,z),
                new Vector3(1.56f,.12f,.45f));
        foreach (var canvas in All<Canvas>(scene).Where(c => c.renderMode == RenderMode.WorldSpace))
            if (canvas.name.StartsWith("A102_Clue_Label", StringComparison.Ordinal) ||
                canvas.name.StartsWith("LAB_", StringComparison.Ordinal) && canvas.name.EndsWith("_Label", StringComparison.Ordinal))
                foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
    }

    private static void ReplaceRoomDoors(Scene scene, Transform art, string room, float z)
    {
        var door = All<DoorInteraction>(scene).Single(d => d.RequiredKeyId == (room == "LAB" ? "Key_Lab" : "Key_" + room));
        var mesh = door.transform.Find("Door_Mesh");
        var bounds = mesh.GetComponent<BoxCollider>().bounds;
        var handles = door.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == room + "_Handle").ToArray();
        Hide(mesh);
        Prop("DoorLeaf_Classroom", door.transform, "Cánh cửa mới", bounds.center,
            new Vector3(bounds.size.z,bounds.size.y,.118f), Quaternion.Euler(0,90,0));
        foreach (var handle in handles)
        {
            var b = handle.bounds;
            var inward = b.center.x >= 7f;
            Prop(inward ? "DoorHandleBack_Classroom" : "DoorHandleFront_Classroom", door.transform,
                "Tay nắm tại điểm IK", b.center, new Vector3(b.size.z,b.size.y,b.size.x),
                Quaternion.Euler(0,inward ? 270 : 90,0));
            handle.enabled = false;
        }
        foreach (var plate in door.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == room + "_Handle_Plate"))
            plate.enabled = false;
        Prop("DoorFrame_Classroom", art, "Khung cửa", new Vector3(7,1.494f,z),
            new Vector3(2.08f,2.988f,.235f), Quaternion.Euler(0,90,0));
    }

    private static void DressSequenceCabinet(Scene scene, Transform art)
    {
        var cabinet = Find(scene, "Floor01_QuestV2_A102");
        var shutter = cabinet.Find("A102_Reward_Shutter");
        var bounds = shutter.GetComponent<MeshRenderer>().bounds;
        // The shutter itself has nonuniform scale. Save the vendor panels as its children in world space.
        var door = Prop("DoorLeaf_Classroom", art, "Cửa trượt tủ A102", bounds.center,
            new Vector3(bounds.size.z,bounds.size.y,.065f), Quaternion.Euler(0,90,0));
        door.transform.SetParent(shutter,true);
        HideExistingRenderer(shutter);
        var frameMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/RetroStyleGames/HorrorSchool/Shared/Materials/M_RSG_Shared_SagePaint.mat");
        foreach (Transform part in cabinet)
            if (part.name is "A102_Reward_Top" or "A102_Reward_Side" or "A102_Reward_Back")
                part.GetComponent<MeshRenderer>().sharedMaterial = frameMaterial;
        Prop("FilingCabinet", art, "Chân tủ hồ sơ A102", new Vector3(11.97f,.364f,39),
            new Vector3(1.08f,.728f,1.22f), Quaternion.Euler(0,90,0));
        Prop("FireAlarm", art, "Bảng thao tác trên cửa tủ", new Vector3(11.241f,1.24f,38.57f),
            new Vector3(.17f,.21f,.065f), Quaternion.Euler(0,90,0));
    }

    private static void BuildSecurity(Scene scene, Transform art)
    {
        var expansion = All<T3Expansion>(scene).Single();
        var previous = Find(scene, "V23 World Art").Find("Tầng 2 và 3");
        var structural = expansion.transform.Cast<Transform>().ToArray();
        var priorWalls = previous.Cast<Transform>().Where(t => t.name == "Tấm tường")
            .SelectMany(t => t.GetComponentsInChildren<MeshRenderer>()).Select(r => r.bounds.center).ToArray();
        foreach (var visual in previous.Cast<Transform>().ToArray())
        {
            var render = visual.GetComponent<MeshRenderer>();
            if (visual.name is "Tấm tường" or "Chân tường" ||
                render && (Mathf.Abs(render.bounds.center.y-6.43f)<.06f || Mathf.Abs(render.bounds.center.y-11.83f)<.06f))
                Hide(visual);
        }
        var plaster = structural.Single(t => t.name == "Trần khu điều hành").GetComponent<MeshRenderer>().sharedMaterial;
        foreach (var element in structural)
        {
            if (element.name is "Vách buồng thang" or "Trần buồng thang")
            {
                Hide(element);
                RetireCollision(element);
            }
            else if (element.name.StartsWith("Vách ", StringComparison.Ordinal) ||
                     element.name.StartsWith("Tường ", StringComparison.Ordinal))
            {
                if (element.TryGetComponent<MeshRenderer>(out var r) && priorWalls.Any(r.bounds.Contains))
                    r.enabled = true;
            }
        }
        StairShell(art, "Tầng 1–2", new Vector3(-5, .09f, 67), new Vector3(-15.80f, 5.49f, 67), plaster);
        StairShell(art, "Tầng 2–3", new Vector3(-37, 5.49f, 76), new Vector3(-37, 10.89f, 86.8f), plaster);
        DressGate(expansion.floor2Gate);
        DressGate(expansion.floor3Gate);
        DressGate(expansion.sequenceGate);
        foreach (var station in expansion.GetComponentsInChildren<T3Station>(true))
        {
            if (station.role is not (T3Station.Role.Cameras or T3Station.Role.Breaker or T3Station.Role.Archive)) continue;
            var viz = station.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Mô hình ", StringComparison.Ordinal));
            if (!viz) continue;
            var b = viz.bounds;
            if (b.size.y < .09f || b.size.x < .08f) continue;
            var housing = ElectricalBox(art, "Hộp thao tác • " + station.name, b.center,
                new Vector3(Mathf.Clamp(b.size.x,.18f,.38f),Mathf.Clamp(b.size.y,.18f,.36f),.14f));
            if (housing)
            {
                housing.transform.SetParent(station.transform, true);
                viz.enabled = false;
            }
        }
        var signs = structural.Where(t => t.name.StartsWith("Biển •",StringComparison.Ordinal)).ToArray();
        foreach (var backing in structural.Where(t => t.name == "Nền biển"))
        {
            var sign = signs.OrderBy(s => (s.position - backing.position).sqrMagnitude).FirstOrDefault();
            if (!sign || Vector3.Distance(sign.position,backing.position) > .18f) continue;
            if (sign.name.Contains("MÁY") || backing.localScale.x > 2.8f)
            {
                backing.localScale *= .78f;
                sign.localScale *= .78f;
            }
        }
    }

    private static void DressGate(GameObject gate)
    {
        var render = gate.GetComponent<MeshRenderer>();
        var b = render.bounds;
        bool alongZ = b.size.z > b.size.x;
        float width = alongZ ? b.size.z : b.size.x;
        var axis = alongZ ? Vector3.forward : Vector3.right;
        var rotation = Quaternion.Euler(0,alongZ ? 90 : 0,0);
        var holder = Group(null, "V24 • Cửa thép hai cánh");
        foreach (float side in new[] { -.25f,.25f })
            Prop("DoorLeaf_Classroom", holder, "Cánh thép", b.center + axis * (side*width),
                new Vector3(width*.5f-.015f,b.size.y,.12f), rotation);
        holder.SetParent(gate.transform,true);
        render.enabled = false;
    }

    private static void StairShell(Transform art, string label, Vector3 bottom, Vector3 top, Material plaster)
    {
        var shell = Group(art, label);
        var axis = new Vector3(top.x-bottom.x,0f,top.z-bottom.z).normalized;
        var sideways = Vector3.Cross(axis, Vector3.up);
        var roof = Vector3.up * 2.94f;
        var baseOffset = Vector3.down * .19f;
        FlightWalls(shell,bottom,top,plaster);
        var span = sideways * 2.56f;
        Slab(shell, "Trần dốc kín", bottom+roof-span, top+roof-span, top+roof+span,
            bottom+roof+span, Vector3.up*.18f, plaster, true);
        Slab(shell, "Mặt dưới bản thang", bottom+baseOffset-span, top+baseOffset-span,
            top+baseOffset+span,bottom+baseOffset+span, Vector3.down*.18f, plaster, false);
    }

    private static void FlightWalls(Transform shell, Vector3 bottom, Vector3 top, Material plaster)
    {
        var axis = new Vector3(top.x-bottom.x,0f,top.z-bottom.z).normalized;
        var sideways = Vector3.Cross(axis, Vector3.up);
        var roof = Vector3.up * 2.94f;
        var baseOffset = Vector3.down * .19f;
        var previous = shell.Cast<Transform>().Where(t => t.name == "Vách dọc cầu thang").ToArray();
        int index = 0;
        foreach (float side in new[] { -1f,1f })
        {
            var offset = sideways * (side * 2.38f);
            var name = $"Vách dọc cầu thang {index+1}";
            Slab(shell,name, bottom+offset+baseOffset, top+offset+baseOffset,
                top+offset+roof, bottom+offset+roof, sideways * (side*.18f), plaster,true,
                shell.Find(name) ?? previous.ElementAtOrDefault(index));
            index++;
        }
    }

    private static void CheckStairSides(Transform flight, Vector3 start, Vector3 end)
    {
        var axis = new Vector3(end.x-start.x,0f,end.z-start.z).normalized;
        var transverse = Vector3.Cross(axis,Vector3.up);
        foreach (int side in new[] {-1,1})
        foreach (float t in new[] {.12f,.46f,.82f})
        {
            var position = Vector3.Lerp(start,end,t) + Vector3.up * 1.55f;
            if (!Physics.RaycastAll(position,transverse*side,2.8f,~0,QueryTriggerInteraction.Ignore)
                .Any(h => h.collider.transform.parent == flight && h.collider.name.StartsWith("Vách dọc",StringComparison.Ordinal)))
                throw new InvalidOperationException($"{flight.name}: unshielded stair side at {position}.");
        }
    }

    internal static void Slab(Transform parent, string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector3 thickness, Material material, bool collision, Transform existing = null)
    {
        var vertices = new List<Vector3>(24);
        var uv = new List<Vector2>(24);
        var triangles = new List<int>(36);
        var opposite = thickness;
        Quad(a,b,c,d,-opposite);
        Quad(a+opposite,d+opposite,c+opposite,b+opposite,opposite);
        Quad(a,a+opposite,b+opposite,b,(a+b-c-d)*.5f);
        Quad(b,b+opposite,c+opposite,c,(b+c-a-d)*.5f);
        Quad(c,c+opposite,d+opposite,d,(c+d-a-b)*.5f);
        Quad(d,d+opposite,a+opposite,a,(d+a-b-c)*.5f);
        var mesh = new Mesh { name = parent.name + " " + name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var path = $"{Materials}/{mesh.name}.asset";
        var serialized = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (serialized)
        {
            EditorUtility.CopySerialized(mesh,serialized);
            Object.DestroyImmediate(mesh);
            mesh = serialized;
        }
        else AssetDatabase.CreateAsset(mesh,path);
        var board = (existing ? existing : Group(parent,name)).gameObject;
        board.name = name;
        var filter = board.GetComponent<MeshFilter>();
        if (!filter) filter = board.AddComponent<MeshFilter>();
        var renderer = board.GetComponent<MeshRenderer>();
        if (!renderer) renderer = board.AddComponent<MeshRenderer>();
        filter.sharedMesh = mesh;
        renderer.sharedMaterial = material;
        if (collision)
        {
            var collider = board.GetComponent<MeshCollider>();
            if (!collider) collider = board.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
        }

        void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(q-p,r-p),outward) < 0f) (q,s) = (s,q);
            int start = vertices.Count;
            vertices.AddRange(new[] {p,q,r,s});
            float u = Vector3.Distance(p,q) * .25f;
            float v = Vector3.Distance(p,s) * .25f;
            uv.AddRange(new[] {Vector2.zero,new Vector2(u,0),new Vector2(u,v),new Vector2(0,v)});
            triangles.AddRange(new[] { start,start+1,start+2,start,start+2,start+3 });
        }
    }

    private static void CheckRoomAccess()
    {
        foreach (float z in new[] {35f, 53f})
            if (Physics.CheckCapsule(new Vector3(9.6f,.47f,z), new Vector3(9.6f,1.58f,z),
                    .325f, ~0, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException($"New room entrance obstructed at z={z}.");
    }

    private static void CheckStairs()
    {
        foreach (var (bottom, top) in new[] {
                 (new Vector3(-5,.09f,67), new Vector3(-15.80f,5.49f,67)),
                 (new Vector3(-37,5.49f,76), new Vector3(-37,10.89f,86.8f)) })
        for (int i=1; i<10; i++)
        {
            var p = Vector3.Lerp(bottom,top,i*.1f);
            if (!Physics.Raycast(p+Vector3.up*.55f,Vector3.down,.9f,~0,QueryTriggerInteraction.Ignore) ||
                Physics.CheckCapsule(p+Vector3.up*.54f,p+Vector3.up*1.65f,.32f,~0,QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(p+Vector3.up*2.1f,Vector3.up,1.2f,~0,QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException($"Stair floor, headroom or roof failed at {p}.");
        }
        Debug.Log("[V24] Both flights: 18 tread, opaque roof and standing clearance checks passed.");
    }

    private static void BlockFurniture(Transform parent, string prefab, string label, float x, float z,
        float width, float height, float depth, Quaternion? yaw = null)
    {
        // The holder is unit scale, so the navigation footprint matches the fitted desk.
        var holder = Group(parent,label);
        var center = new Vector3(x,height*.5f,z);
        Prop(prefab,holder,"Model",center,new Vector3(width,height,depth),yaw);
        var collision = holder.gameObject.AddComponent<BoxCollider>();
        collision.center = center;
        collision.size = new Vector3(width,height,depth);
    }

    private static GameObject Prop(string id, Transform parent, string label, Vector3 center,
        Vector3 size, Quaternion? yaw = null) =>
        V22T3Environment.Mount(id,parent,label,center,size,yaw ?? Quaternion.identity);

    private static GameObject ElectricalBox(Transform parent, string name, Vector3 point, Vector3 size)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV20/modular_electric_cables/Mesh.fbx");
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V20/modular_electric_cables.mat");
        var model = prefab.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.Contains("junction",StringComparison.OrdinalIgnoreCase)) ??
            prefab.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.Contains("box",StringComparison.OrdinalIgnoreCase));
        if (!model || !material) throw new InvalidOperationException("Existing junction box asset is unavailable.");
        var part = Group(parent, name);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = model.sharedMesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(material,model.sharedMesh.subMeshCount).ToArray();
        var b = model.sharedMesh.bounds;
        part.localScale = new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
        part.position = point - Vector3.Scale(b.center,part.localScale);
        return part.gameObject;
    }

    private static void CopyDetails(Transform source, Transform parent, string name, Vector3 point, Vector3 size) =>
        V22T3Environment.Mount(source.gameObject,parent,name,point,size,Quaternion.identity);

    private static void Reuse(MeshRenderer source, Transform parent, string name, Vector3 point, Vector3 size) =>
        CopyDetails(source.transform,parent,name,point,size);

    private static void RetireCollision(Transform source)
    {
        foreach (var collider in source.GetComponentsInChildren<Collider>(true).Where(c => c.enabled))
        {
            ReplacedColliders.Add(collider);
            collider.enabled = false;
        }
    }

    private static void Hide(Transform source)
    {
        foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
    }

    private static void HideExistingRenderer(Transform source) => source.GetComponent<MeshRenderer>().enabled = false;

    private static Transform Group(Transform parent, string name)
    {
        var obj = new GameObject(name).transform;
        obj.SetParent(parent,false);
        return obj;
    }

    private static Transform Find(Scene scene, string name) => All<Transform>(scene).Single(t => t.name == name);

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
