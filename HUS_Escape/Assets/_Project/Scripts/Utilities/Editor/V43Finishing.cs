using System;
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
    public static void FinishV43()
    {
        V22T3Environment.LoadPrefabs();
        foreach (string area in new[]{"Floor01","Campus","TrainingOffice","MainMenu","Bootstrap"})
        {
            var scene = area is "MainMenu" or "Bootstrap" ? EditorSceneManager.OpenScene(Scenes + area + "/" + area + ".unity") : Open(area);
            if (scene.GetRootGameObjects().Any(go => go.name == "V43 lighting and staging")) continue;
            var snapshot = Protected43(scene);
            var root = new GameObject("V43 lighting and staging").transform;
            SetLighting43(scene, area);
            if (area == "Floor01") StageSchool43(scene,root);
            if (area == "TrainingOffice") StageOffice43(scene,root);
            if (!snapshot.SequenceEqual(Protected43(scene)))
                throw new InvalidDataException("Unexpected changes to gameplay bindings in " + scene.name);
            ValidateScripts(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
    }

    private static void SetLighting43(Scene scene, string area)
    {
        var lights = All<Light>(scene).ToArray();
        foreach (var light in lights.Where(l => l.type == LightType.Point &&
            !l.name.Contains("flashlight",StringComparison.OrdinalIgnoreCase)))
            light.shadows = LightShadows.None;
        var shadowSpots = lights.Where(l => l.type == LightType.Spot && l.shadows != LightShadows.None &&
            !l.name.Contains("flashlight",StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(l => l.intensity * l.range).ToArray();
        foreach (var light in shadowSpots.Skip(4))
            light.shadows = LightShadows.None;

        if (area is "Floor01" or "Campus" or "TrainingOffice")
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = area == "Campus" ? new Color(.105f,.132f,.178f) :
                new Color(.117f,.130f,.154f);
        }
        Debug.Log($"[V43] {scene.name} shadow casters after budget: " +
            string.Join(", ",lights.Where(l=>l.shadows!=LightShadows.None).GroupBy(l=>l.type)
                .Select(group => group.Key.ToString()+"="+group.Count())));
    }

    private static void StageSchool43(Scene scene, Transform root)
    {
        var events = All<MidnightEvent>(scene).ToArray();
        var lab = events.Single(e => e.eventIndex == 4);
        var labConfig = new SerializedObject(lab);
        labConfig.FindProperty("nearSetCutoff").floatValue = 1.55f;
        var cue = labConfig.FindProperty("cueAnchor").objectReferenceValue as Transform;
        var chair = All<MeshRenderer>(scene).Where(r =>
            r.enabled && r.gameObject.activeInHierarchy && r.bounds.size.y is > .45f and < 1.35f
            && (r.name.Contains("Chair",StringComparison.OrdinalIgnoreCase) ||
                r.name.Contains("Ghế",StringComparison.OrdinalIgnoreCase))
            && !r.GetComponentInParent<Collider>() && r.GetComponentsInChildren<Collider>().Length == 0
            && Vector3.Distance(r.bounds.center,cue.position) < 2.20f)
            .OrderBy(r => Vector3.Distance(r.bounds.center,cue.position)).FirstOrDefault();
        if (chair)
            labConfig.FindProperty("rockingChair").objectReferenceValue = chair.transform;
        labConfig.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("[V43] LAB desk cue and approach cutoff. Chair: " + (chair ? chair.name : "unbound"));

        var student = events.Single(e => e.eventIndex == 3);
        var classroom = new SerializedObject(student);
        classroom.FindProperty("withdrawAfterLookAway").boolValue = true;
        classroom.FindProperty("sceneReleaseSound").objectReferenceValue = All<MidnightPrologue>(scene).Single().chair;
        classroom.FindProperty("apparitionHold").floatValue = 2.65f;
        classroom.FindProperty("minimumDuration").floatValue = 3.4f;
        classroom.ApplyModifiedPropertiesWithoutUndo();

        var rest = All<Transform>(scene).Single(t => t.name == "Room_A102");
        var desks = rest.GetComponentsInChildren<BoxCollider>(true).Where(c => c.name=="A102_Desk" &&
            c.enabled && c.gameObject.activeInHierarchy && c.bounds.size.y>.5f).ToArray();
        foreach (var desk in desks)
        {
            var replacement = SchoolMesh43("DoubleDesk",root,"A102 teaching desk",desk.bounds.center,
                desk.bounds.size,desk.transform.rotation);
            var original = desk.GetComponent<MeshRenderer>();
            if(original) original.enabled=false;
            else replacement.SetActive(false);
        }
        Debug.Log($"[V43] A102 seats retained existing slot and paths, inspected {desks.Length} desk colliders.");
    }

    private static void StageOffice43(Scene scene, Transform root)
    {
        var desk = All<MeshRenderer>(scene).Single(r=>r.name=="Reception_Counter").bounds;
        var wall = All<MeshRenderer>(scene).Single(r=>r.name=="Office_BackWall").bounds;
        var entry = All<JourneySceneEntry>(scene).Single();
        var receiver = Group(root,"Quiet movement behind student records");
        receiver.position = new Vector3(desk.center.x,1.05f,desk.min.z-.9f);
        var cue = Group(receiver,"Hidden source behind the filing units");
        cue.position = new Vector3(wall.center.x+.56f,1.10f,wall.min.z-.34f);
        var movement = receiver.gameObject.AddComponent<MidnightEvent>();
        movement.entry = entry;
        movement.eventIndex = 9;
        movement.radius = 2.5f;
        movement.cueDelay = .40f;
        movement.audioVolume = .37f;
        movement.sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Cinematic/Keyboard.wav");
        var config = new SerializedObject(movement);
        config.FindProperty("oncePerVisit").boolValue = true;
        config.FindProperty("cueAnchor").objectReferenceValue = cue;
        config.FindProperty("minimumDuration").floatValue = 2.2f;
        config.ApplyModifiedPropertiesWithoutUndo();

        var director = All<HorrorDirector>(scene).SingleOrDefault();
        if (!director) director = root.gameObject.AddComponent<HorrorDirector>();
        var controller = new SerializedObject(director);
        var encounters = controller.FindProperty("encounters");
        encounters.InsertArrayElementAtIndex(encounters.arraySize);
        encounters.GetArrayElementAtIndex(encounters.arraySize-1).objectReferenceValue = movement;
        controller.ApplyModifiedPropertiesWithoutUndo();
    }
}

