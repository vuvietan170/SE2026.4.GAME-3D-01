using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void AuthorV41()
    {
        const string marker = "V41 • Teaching spaces and circulation";
        V22T3Environment.LoadPrefabs();
        foreach (string area in Areas)
        {
            var scene = Open(area);
            if (scene.GetRootGameObjects().Any(go => go.name == marker))
                throw new InvalidOperationException("Already authored " + scene.name);
            var movingColliders = area == "Floor01"
                ? All<Transform>(scene).Single(t => t.name == "Dãy máy tính và lối đi giữa").GetComponentsInChildren<Collider>(true)
                : Array.Empty<Collider>();
            var fixedIds = movingColliders.Select(c => c.GetEntityId() + ":").ToArray();
            var colliderSettings = movingColliders.Select(c => EditorJsonUtility.ToJson(c)).ToArray();
            var before = Snapshot(scene).Where(line => !fixedIds.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal))).ToArray();
            var root = new GameObject(marker).transform;
            if (area == "Floor01") RenewLab41(scene, root);
            else if (area == "Campus") RenewCampus41(scene, root);
            else RenewOffice41(scene, root);
            MatchStudentSkin41(scene);
            var after = Snapshot(scene).Where(line => !fixedIds.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal)));
            if (!before.SequenceEqual(after) ||
                !colliderSettings.SequenceEqual(movingColliders.Select(c => EditorJsonUtility.ToJson(c))))
                throw new InvalidDataException("Unexpected collider or gameplay change in " + scene.name);
            ValidateScripts(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
    }

    public static void SeatV41CableTrays()
    {
        var scene = Open("Floor01");
        var before = Snapshot(scene);
        var desks = All<Transform>(scene).Single(t => t.name == "Dãy máy tính và lối đi giữa")
            .GetComponentsInChildren<BoxCollider>().Where(c => c.name == "Bàn máy tính")
            .OrderBy(c => c.bounds.center.z).ThenBy(c => c.bounds.center.x).ToArray();
        var trays = All<Transform>(scene).Where(t => t.name == "Máng dây gắn dưới mặt bàn")
            .OrderBy(t => t.position.z).ThenBy(t => t.position.x).ToArray();
        if (desks.Length != 8 || trays.Length != desks.Length)
            throw new InvalidOperationException("LAB tray/desk count mismatch.");
        for (int i = 0; i < trays.Length; i++)
        {
            var bounds = desks[i].bounds;
            trays[i].position = new Vector3(bounds.center.x, bounds.max.y - .09f, bounds.min.z + .12f);
            trays[i].SetParent(desks[i].transform, true);
        }
        Check38_1(scene, before);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
    }

    private static void RenewLab41(Scene scene, Transform root)
    {
        var surfaces = All<Transform>(scene).Single(t => t.name == "Dãy máy tính và lối đi giữa")
            .Cast<Transform>().ToArray();
        var electronics = All<Transform>(scene).Single(t => t.name == "Máy trạm thực hành")
            .Cast<Transform>().ToList();
        if (surfaces.Length != 8 || electronics.Count < 8)
            throw new InvalidDataException("Expected two rows of four original workstations.");

        var occupied = new List<Bounds>();
        var liveTerminal = All<MidnightEvent>(scene).Single(e => e.eventIndex == 4);
        var soundBinding = new SerializedObject(liveTerminal);
        var anchor = (Transform)soundBinding.FindProperty("cueAnchor").objectReferenceValue;
        var liveScreen = liveTerminal.alteredSet;
        float screenDistance = float.PositiveInfinity;
        Vector3 screenDelta = Vector3.zero;
        var books = All<Transform>(scene).Where(t => t.name == "Sổ thực hành ở mép bàn").ToArray();
        var player = All<JourneySceneEntry>(scene).Single().player;
        for (int i = 0; i < surfaces.Length; i++)
        {
            var station = surfaces[i];
            var collider = station.GetComponentInChildren<BoxCollider>();
            if (!collider) throw new InvalidDataException("LAB workstation lost its desk collider.");
            Bounds desk = collider.bounds; Vector3 center = desk.center;
            var computer = electronics.OrderBy(t =>
               WorkstationDistance41(t, center)).First();
            electronics.Remove(computer);
            float workX = 13.8f + i % 4 * 2.30f;
            float workZ = i < 4 ? 50.15f : 55.63f;
            var delta = new Vector3(workX - center.x, 0, workZ - center.z);
            if (liveScreen)
            {
                float distance = WorkstationDistance41(computer, liveScreen.transform.position);
                if (distance < screenDistance) { screenDistance = distance; screenDelta = delta; }
            }
            foreach (var book in books)
                if (book.position.x >= desk.min.x && book.position.x <= desk.max.x &&
                    book.position.z >= desk.min.z && book.position.z <= desk.max.z) book.position += delta;
            station.position += delta;
            computer.position += delta;
            var chair = station.Find("Ghế phòng máy");
            if (chair) chair.position += new Vector3(0, 0, -.13f);
            occupied.Add(new Bounds(desk.center + delta, desk.size));
            Vector3 outlet = new Vector3(workX + .58f, .748f, workZ - .37f);
            Mount("WallHalfPanel", root, "Workstation cable raceway", outlet,
                new Vector3(.23f,.048f,.062f), Quaternion.identity);
        }
        if (liveScreen && screenDistance < .65f)
        {
            liveScreen.transform.position += screenDelta;
            if (anchor) anchor.position += screenDelta;
        }
        liveTerminal.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Cinematic/Keyboard.wav");
        liveTerminal.audioVolume = .28f;
        Physics.SyncTransforms();
        for (int i = 0; i < occupied.Count; i++)
        {
            if (occupied[i].Contains(player.transform.position))
                throw new InvalidDataException("LAB furniture overlaps player spawn.");
            for (int j = i + 1; j < occupied.Count; j++)
                if (occupied[i].Intersects(occupied[j]))
                    throw new InvalidDataException("LAB desks overlap.");
        }

        foreach (float z in new[] { 48.7f, 54.3f, 58.5f })
        {
            Mount("CeilingLightSeal", root, "LAB suspended light channel", new Vector3(17.3f, 4.70f, z),
                new Vector3(3.25f,.115f,.24f), Quaternion.identity);
        }
        Mount("CorkBoard", root, "LAB course notices at teaching wall",
            new Vector3(13.88f,1.63f,46.34f), new Vector3(.80f,.52f,.063f), Quaternion.identity);

        var film = All<MidnightCinematic>(scene).Single();
        if (film.labFill) film.labFill.shadows = LightShadows.None;
        if (film.windowLight != null)
            foreach (var lamp in film.windowLight)
                if (lamp) lamp.shadows = LightShadows.None;
        Debug.Log("[V41 art] LAB desk rows and their original colliders repositioned with computer kits.");
    }

    private static float WorkstationDistance41(Transform kit, Vector3 target)
    {
        var display = kit.GetComponentsInChildren<MeshRenderer>().First(r => r.name.Contains("Monitor"));
        var offset = display.bounds.center - target;
        return offset.x * offset.x + offset.z * offset.z;
    }

    private static void RenewCampus41(Scene scene, Transform root)
    {
        foreach (var renderer in All<MeshRenderer>(scene).Where(r => r.enabled &&
                     r.name is "T3_Building" or "Office_Exterior"))
        {
            Bounds building = renderer.bounds;
            bool school = renderer.name == "T3_Building";
            float sign = school ? 1f : -1f;
            float face = school ? building.max.z : building.min.z;
            float z = face + sign * .138f;
            foreach (float x in new[] { building.center.x - 2.8f, building.center.x + 2.8f })
            {
                Mount("Pilaster", root, "Rendered entrance return", new Vector3(x,1.64f,z),
                    new Vector3(.25f,3.28f,.19f), Quaternion.identity);
            }
            Mount("WallHalfPanel", root, "Entrance canopy underside",
                new Vector3(building.center.x,3.05f,face + sign * .86f),
                new Vector3(school ? 5.46f : 4.14f,.075f,1.75f), Quaternion.identity);
        }
    }

    private static void RenewOffice41(Scene scene, Transform root)
    {
        var counter = All<MeshRenderer>(scene).Single(r => r.name == "Reception_Counter").bounds;
        var desk = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV25/ComputerDesk/ComputerDesk.fbx");
        if (!desk) throw new FileNotFoundException("Approved Computer Desk model");
        V25Environment.Place(desk, "ComputerDesk", mesh => mesh.name == "Book01", root,
            "Student forms beside the counter window", new Vector3(counter.min.x+.26f,counter.max.y+.021f,counter.center.z),
            new Vector3(.196f,.042f,.27f), Quaternion.Euler(0,11f,0));
        Mount("WallHalfPanel", root, "Reception counter integrated frontage",
            new Vector3(counter.center.x,counter.center.y,counter.min.z-.042f),
            new Vector3(counter.size.x-.18f,counter.size.y-.20f,.071f), Quaternion.identity);
    }

    private static void MatchStudentSkin41(Scene scene)
    {
        var actor = All<JourneySceneEntry>(scene).Single().player;
        var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Single(r => r.name == "Asian_University_Student");
        var palette = skin.sharedMaterials;
        int index = Array.FindIndex(palette, m => m && m.name == "MinhAn Skin");
        if (index < 0) throw new InvalidDataException("Original hand skin material missing: " + string.Join(", ", palette.Select(m => m ? m.name + "=" + (m.mainTexture ? m.mainTexture.name : "-") : "-")));
        const string path = "Assets/_Project/Materials/V40/Minh An skin for hands.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(palette[index]) { name = "Minh An skin for hands" };
            Color color = material.GetColor("_BaseColor");
            material.SetColor("_BaseColor", new Color(color.r, color.g*.98f, color.b*1.10f, color.a));
            material.SetFloat("_Smoothness", .19f);
            material.SetFloat("_EnvironmentReflections", 0);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            AssetDatabase.CreateAsset(material, path);
        }
        palette[index] = material;
        skin.sharedMaterials = palette;
    }
}
