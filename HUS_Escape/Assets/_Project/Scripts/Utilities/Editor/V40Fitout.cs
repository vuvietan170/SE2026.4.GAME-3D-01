
using System;
using System.IO;
using System.Linq;
using HUSEscape.UI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class V38Production
{
    private const string Fitout40 = "V40 architectural fit-out";
    private const string ReviewCharacter40 = "Assets/_Project/Art/V40/MinhAn_V40_Anatomical.fbx";
    private const string ReviewHoodie40 = "Assets/_Project/Art/V40/hoodie-teen-rigged.fbx";

    public static void Continue40()
    {
        V22T3Environment.LoadPrefabs();
        foreach (string area in Areas)
        {
            var scene = Open(area);
            if (scene.GetRootGameObjects().Any(t => t.name == Fitout40))
                throw new InvalidOperationException("Already fitted " + scene.name);
            var before = Snapshot(scene);
            var root = new GameObject(Fitout40).transform;
            switch (area)
            {
                case "Floor01":
                    FitInteriors40(scene, root);
                    DirectEncounters40(scene, root);
                    break;
                case "Campus":
                    FitCampus40(scene, root);
                    break;
                default:
                    FitOffice40(scene, root);
                    break;
            }
            PolishHud40(scene);
            Check38_1(scene, before);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V40 fit-out] {area}: {root.GetComponentsInChildren<Renderer>(true).Length} visual renderers; {before.Length} protected bindings");
        }
        AssetDatabase.SaveAssets();
        Verify40Humanoids();
    }

    private static void FitInteriors40(Scene scene, Transform root)
    {
        var finishes = new[]
        {
            Finish40Material("Classroom green grey", new Color(.34f,.40f,.36f), .30f, .02f),
            Finish40Material("LAB blue enamel", new Color(.23f,.35f,.40f), .47f, .04f),
            Finish40Material("Upper floor warm putty", new Color(.40f,.37f,.31f), .28f, .02f),
            Finish40Material("Upper floor service graphite", new Color(.20f,.23f,.24f), .35f, .13f)
        };
        var boundaries = All<BoxCollider>(scene).Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)
            .Select(c => (c.name, bounds: c.bounds)).ToArray();
        string[] rooms = { "A101", "A102", "LAB" };
        for (int room = 0; room < rooms.Length; room++)
        {
            string code = rooms[room];
            var group = Group(root, code + " interior elevations");
            var floor = boundaries.Where(p => p.name == code + "_Floor").OrderByDescending(p => p.bounds.size.x).First();
            Bounds body = floor.bounds;
            var roomWalls = boundaries.Where(p => p.name.StartsWith(code, StringComparison.Ordinal) &&
                    p.name.Contains("Wall", StringComparison.Ordinal) && p.bounds.size.y > 2.5f)
                .Select(p => p.bounds).ToArray();
            int index = 0;
            foreach (var wall in roomWalls)
            {
                bool narrowX = wall.size.x < wall.size.z;
                float length = narrowX ? wall.size.z : wall.size.x;
                if (length is < 2.15f or > 18f) continue;
                var normal = narrowX ? Vector3.right : Vector3.forward;
                if (Vector3.Dot(body.center - wall.center, normal) < 0) normal = -normal;
                Vector3 lower = new Vector3(wall.center.x, body.max.y + .48f, wall.center.z)
                    + normal * ((narrowX ? wall.extents.x : wall.extents.z) + .024f);
                int divisions = Mathf.Clamp(Mathf.RoundToInt(length / 2.85f), 1, 6);
                Vector3 tangent = narrowX ? Vector3.forward : Vector3.right;
                for (int bay = 0; bay < divisions; bay++)
                {
                    float width = length / divisions;
                    Vector3 center = lower + tangent * ((bay + .5f) * width - length * .5f);
                    var panel = Mount("WallHalfPanel", group, $"Fitted lower wall panel {index++}", center,
                        new Vector3(width - .023f, .90f, .045f), narrowX ? Side : Quaternion.identity);
                    Coat40(panel, finishes[room == 2 ? 1 : 0]);
                }
            }
            if (room < 2)
            {
                // Storage occupies the wall end, outside the existing desks and objective furniture.
                float z = room == 0 ? body.min.z + .62f : body.max.z - .62f;
                var board = Mount("CorkBoard", group, "Academic timetable display",
                    new Vector3(body.max.x - .18f, body.max.y + 2.23f, z),
                    new Vector3(1.24f,.67f,.064f), Side);
                board.name += " " + code;
            }
            else
            {
                foreach (float z in new[]{ body.min.z + 2.3f, body.center.z, body.max.z - 2.3f })
                {
                    Mount("WallHalfPanel", group, "Acoustic ceiling service spine",
                        new Vector3(body.center.x, 5.15f, z), new Vector3(body.size.x - .24f,.19f,.33f), Quaternion.identity);
                }
            }
        }

        var route = Group(root, "Upper floors wall and threshold rhythm");
        var technical = Group(root, "Electrical, surveillance and archive trim");
        int stationCount = 0;
        foreach (var station in All<T3Station>(scene).Where(s => s.transform.position.y > 5.4f))
        {
            if (station.role is not (T3Station.Role.Cameras or T3Station.Role.Breaker or T3Station.Role.Archive)) continue;
            Vector3 point = station.transform.position;
            var face = station.transform.rotation;
            Mount("WallHalfPanel", technical, "Service cabinet header",
                point + Vector3.up * 1.36f, new Vector3(1.40f,.28f,.13f), face);
            Mount("Binder", technical, "Maintenance pocket at cabinet edge",
                point + face * new Vector3(.47f,.32f,.04f), new Vector3(.18f,.27f,.066f), face);
            stationCount++;
        }
        var upper = boundaries.Where(p => p.bounds.min.y > 5.35f && p.bounds.min.y < 13f && p.bounds.size.y is > 2f and < 5.65f &&
                (p.bounds.size.x < .40f && p.bounds.size.z is > 2.7f and < 24f ||
                 p.bounds.size.z < .40f && p.bounds.size.x is > 2.7f and < 24f) &&
                !p.name.Contains("Stair", StringComparison.OrdinalIgnoreCase)).ToArray();
        foreach (var piece in upper.Take(24))
        {
            Bounds wall = piece.bounds;
            bool alongZ = wall.size.x < wall.size.z;
            var tangent = alongZ ? Vector3.forward : Vector3.right;
            var normal = alongZ ? Vector3.right : Vector3.forward;
            float span = alongZ ? wall.size.z : wall.size.x;
            float depth = alongZ ? wall.extents.x : wall.extents.z;
            var face = alongZ ? Side : Quaternion.identity;
            var floorIndex = wall.min.y > 9f ? 3 : 2;
            foreach (int sign in new[]{ -1,1 })
            {
                Vector3 rail = new Vector3(wall.center.x,wall.min.y + .88f,wall.center.z) + normal * (depth + .038f) * sign;
                var panel = Mount("WallHalfPanel", route, "Wall protection and skirting",
                    rail, new Vector3(span - .06f,.67f,.071f), face);
                Coat40(panel, finishes[floorIndex]);
                int bays = Mathf.Min(Mathf.FloorToInt(span / 4f), 4);
                for (int bay = 0; bay < bays; bay++)
                {
                    var point = rail + tangent * ((bay + .5f) * span / bays - span * .5f) + Vector3.up * .59f;
                    Mount("Pilaster", route, "Trim carried through to sill line", point, new Vector3(.14f,1.32f,.082f), face);
                }
            }
        }
        Debug.Log($"[V40 T3] fitted {rooms.Length} rooms, {upper.Take(24).Count()} upper-storey wall sections and {stationCount} technical stations.");
    }


    private static void FitCampus40(Scene scene, Transform root)
    {
        var exterior = Group(root, "Entrance canopy, pilasters and window ledges");
        foreach (var surface in All<MeshRenderer>(scene).Where(r => r.enabled &&
                     r.name is "T3_Building" or "Office_Exterior").ToArray())
        {
            Bounds block = surface.bounds;
            bool t3 = surface.name == "T3_Building";
            float front = t3 ? block.max.z : block.min.z;
            float direction = t3 ? 1 : -1;
            foreach (float x in new[] { block.min.x + .38f, block.max.x - .38f })
                Mount("Pilaster", exterior, "Recess band at facade edge", new Vector3(x,block.center.y,front+direction*.15f),
                    new Vector3(.31f,block.size.y,.31f), Quaternion.identity);
            foreach (float y in t3 ? new[]{ 3.68f,7.68f,11.77f } : new[]{ 3.69f,7.76f })
                Mount("WallHalfPanel", exterior, "Continuous sill and drip edge",
                    new Vector3(block.center.x,y,front+direction*.22f),
                    new Vector3(block.size.x-.33f,.19f,.43f), Quaternion.identity);
            Mount("WallHalfPanel", exterior, "Entrance rain canopy",
                new Vector3(block.center.x,3.21f,front+direction*.99f), new Vector3(t3?5.5f:4.3f,.23f,2.02f), Quaternion.identity);
        }

        var circulation = Group(root, "Campus covered walk and waiting edges");
        var parking = All<Transform>(scene).FirstOrDefault(t => t.name == "Nhà xe sinh viên");
        if (parking)
        {
            var renderers = parking.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var part in renderers.Skip(1)) b.Encapsulate(part.bounds);
                foreach (float sign in new[]{ -1f,1f })
                    Mount("WallHalfPanel", circulation, "Roof fascia and rain channel",
                        new Vector3(b.center.x,b.max.y - .16f,b.center.z + sign * (b.extents.z+.035f)),
                        new Vector3(b.size.x+.13f,.15f,.14f), Quaternion.identity);
            }
        }
        var perimeter = All<MeshRenderer>(scene).Where(r => r.enabled &&
            r.name is "North_Fence_Right" or "North_Fence_Left").ToArray();
        foreach (var wall in perimeter)
        {
            Bounds b = wall.bounds;
            Mount("WallHalfPanel", circulation, "Coping above existing masonry",
                new Vector3(b.center.x,b.max.y+.044f,b.center.z), new Vector3(b.size.x,.09f,b.size.z+.12f), Quaternion.identity);
        }
        var counter = scene.GetRootGameObjects().FirstOrDefault(t => t.name == V40Architecture);
        var canteen = counter ? counter.transform.Find("Quầy căn tin sinh viên") : null;
        if (canteen)
        {
            Mount("WallHalfPanel", circulation, "Hygienic backsplash behind canteen equipment",
                new Vector3(17.85f,1.24f,35.55f), new Vector3(1.52f,.68f,.065f), Quaternion.identity);
            Mount("CorkBoard", circulation, "Canteen menu backing board", new Vector3(17.86f,1.88f,35.505f),
                new Vector3(.92f,.38f,.048f), Quaternion.Euler(0,180,0));
        }

        foreach (var text in All<TextMesh>(scene).Where(t => t.text.Contains("PHÒNG ĐÀO TẠO", StringComparison.Ordinal) &&
                     t.transform.position.y < 3f && t.transform.position.z < 51.5f))
        {
            if (!text.text.Contains("ĐÔNG BẮC", StringComparison.Ordinal)) continue;
            text.text = "PHÒNG ĐÀO TẠO\n→ ĐÔNG BẮC";
            text.characterSize *= .78f;
        }
    }

    private static void FitOffice40(Scene scene, Transform root)
    {
        var front = Group(root, "Reception and administrative circulation");
        var calm = Finish40Material("Office olive laminate", new Color(.31f,.36f,.29f), .39f, .03f);
        var wall = All<MeshRenderer>(scene).Single(r => r.name == "Office_BackWall");
        Bounds b = wall.bounds;
        for (int i=0;i<6;i++)
        {
            float width = b.size.x / 6;
            float x = b.min.x + (i + .5f) * width;
            var part = Mount("WallHalfPanel", front, "Fitted filing room wainscot", new Vector3(x,.68f,b.min.z-.031f),
                new Vector3(width-.028f,1.29f,.061f), Quaternion.identity);
            Coat40(part,calm);
        }

        foreach (var sideWall in All<MeshRenderer>(scene).Where(r => r.name == "Office_SideWall" && r.enabled).ToArray())
        {
            Bounds side = sideWall.bounds;
            float inner = side.center.x > 0 ? side.min.x - .038f : side.max.x + .038f;
            foreach (float z in new[]{ 3f,8.6f,14.2f,19.8f })
            {
                var panel = Mount("WallHalfPanel", front, "Side wall protective tile",
                    new Vector3(inner,.53f,z), new Vector3(5.54f,1.04f,.073f), Side);
                Coat40(panel,calm);
            }
        }
        var desk = All<MeshRenderer>(scene).Single(r => r.name == "Reception_Counter");
        b=desk.bounds;
        Mount("WallHalfPanel", front, "Suspended reception soffit",
            new Vector3(b.center.x,4.26f,b.center.z), new Vector3(b.size.x+.36f,.23f,1.54f), Quaternion.identity);
        Mount("CeilingLightSeal", front, "Counter task ribbon",
            new Vector3(b.center.x,4.10f,b.min.z+.14f), new Vector3(2.18f,.08f,.131f), Quaternion.identity);
        Mount("CorkBoard", front, "Notice board behind student counter",
            new Vector3(b.center.x,2.44f,b.max.z+.051f), new Vector3(1.19f,.74f,.091f), Quaternion.identity);
    }

    private static void DirectEncounters40(Scene scene, Transform root)
    {
        var beats = All<MidnightEvent>(scene).ToDictionary(e=>e.eventIndex);
        var staging = Group(root, "Grounded apparitions and spatial cues");
        var glass = beats[7];
        var g = new SerializedObject(glass);
        g.FindProperty("groundedApparition").boolValue = true;
        g.FindProperty("withdrawDistance").floatValue = 1.95f;
        g.FindProperty("lostSightGrace").floatValue = .29f;
        g.FindProperty("watchForLookBack").boolValue = false;
        g.ApplyModifiedPropertiesWithoutUndo();
        glass.radius = 6.2f;
        glass.cueDelay = .17f;

        var crossing = beats[6];
        crossing.movement = ApparitionMovement.Shadow;
        crossing.hoverHeight = 0;
        Vector3 starting = new Vector3(-13.8f,6.08f,68.7f);
        crossing.apparition.transform.position = starting;
        var destination = Group(staging, "End of landing crossing");
        destination.position = new Vector3(-13.82f,6.08f,65.4f);
        crossing.shadowEnd = destination;
        var c = new SerializedObject(crossing);
        c.FindProperty("groundedApparition").boolValue = true;
        c.FindProperty("revealDelay").floatValue = .12f;
        c.FindProperty("apparitionHold").floatValue = .12f;
        c.FindProperty("apparitionTravel").floatValue = .58f;
        c.ApplyModifiedPropertiesWithoutUndo();

        var classroom = beats[3];
        classroom.hoverHeight = 0;
        var s = new SerializedObject(classroom);
        s.FindProperty("groundedApparition").boolValue = true;
        s.FindProperty("revealDelay").floatValue = .32f;
        s.FindProperty("apparitionHold").floatValue = .72f;
        s.ApplyModifiedPropertiesWithoutUndo();

        var lab = beats[4];
        var original = All<MeshRenderer>(scene).FirstOrDefault(r => r.enabled && r.name == "LAB_Central_StatusScreen");
        if (original && original.TryGetComponent<MeshFilter>(out var mesh))
        {
            var screen = new GameObject("LAB single abnormal screen",typeof(MeshFilter),typeof(MeshRenderer));
            screen.transform.SetParent(staging);
            screen.transform.SetPositionAndRotation(original.transform.position - Vector3.right*.010f,original.transform.rotation);
            screen.transform.localScale = original.transform.lossyScale * 1.08f;
            screen.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            var material = Finish40Material("LAB nocturnal terminal glow", new Color(.22f,.47f,.46f),.17f,.03f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",new Color(.19f,.72f,.56f));
            screen.GetComponent<MeshRenderer>().sharedMaterial = material;
            screen.SetActive(false);
            lab.maskedDuringBeat = new[]{ original };
            lab.alteredSet = screen;
            if (lab.apparition) lab.apparition = null;
            var config = new SerializedObject(lab);
            config.FindProperty("minimumDuration").floatValue = 2.25f;
            config.ApplyModifiedPropertiesWithoutUndo();
        }

        var door = beats[5];
        if (door.scenicDoor && !door.scenicDoor.GetComponentInChildren<Collider>(true))
        {
            var config = new SerializedObject(door);
            config.FindProperty("scenicDoorSlam").boolValue = true;
            config.FindProperty("scenicDoorAngle").floatValue = -58;
            var anchor = Group(staging, "Scenic rear doorway emitter");
            anchor.position = door.scenicDoor.position + Vector3.up * 1.06f;
            config.FindProperty("cueAnchor").objectReferenceValue = anchor;
            config.ApplyModifiedPropertiesWithoutUndo();
            door.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/V40Audio/Door_Close_Real.wav");
            door.audioVolume = .37f;
            door.cueDelay = .69f;
        }
        else Debug.LogWarning("[V40 horror] Scenic door lacks a separate non-gameplay leaf.");
        foreach (var light in All<Light>(scene).Where(light => light.enabled && light.type != LightType.Directional &&
                     light.shadows != LightShadows.None && light.range < 4.2f &&
                     light.name.Contains("infill",StringComparison.OrdinalIgnoreCase)))
            light.shadows = LightShadows.None;
    }

    private static Material Finish40Material(string label,Color color,float smooth,float metal)
    {
        const string folder = "Assets/_Project/Materials/V40";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Materials","V40");
        string path = folder + "/" + label + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) {color=color,enableInstancing=true};
        mat.SetFloat("_Smoothness",smooth);
        mat.SetFloat("_Metallic",metal);
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    private static void Coat40(GameObject root,Material mat)
    {
        foreach (var surface in root.GetComponentsInChildren<MeshRenderer>())
            surface.sharedMaterials = surface.sharedMaterials.Select(m => mat).ToArray();
    }

    private static void PolishHud40(Scene scene)
    {
        foreach(var view in All<GameplayHUDView>(scene))
        {
            var serialized = new SerializedObject(view);
            var text = serialized.FindProperty("objectiveText").objectReferenceValue as Text;
            if (!text || !(text.transform.parent is RectTransform panel)) continue;
            text.fontSize = Mathf.Min(text.fontSize,29);
            text.lineSpacing = 1.07f;
            if (panel.rect.width <= 620 && panel.rect.width >= 390 && panel.sizeDelta.x > 420)
                panel.sizeDelta = new Vector2(Mathf.Min(514,panel.sizeDelta.x),panel.sizeDelta.y);
            var status = serialized.FindProperty("stealthText").objectReferenceValue as Text;
            if (status) status.fontSize = Mathf.Min(status.fontSize,26);
        }
    }

    public static void Verify40Humanoids()
    {
        foreach(string path in new[]{ReviewCharacter40,ReviewHoodie40})
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                throw new IOException("Missing review source " + path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importCameras=false;
            importer.importLights=false;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(a => !a.name.StartsWith("__")).ToArray();
            Debug.Log($"[V40 avatar] {Path.GetFileName(path)} valid={avatar && avatar.isValid} humanoid={avatar && avatar.isHuman} clips={string.Join(", ", clips.Select(c=>c.name))}");
        }
    }
}
