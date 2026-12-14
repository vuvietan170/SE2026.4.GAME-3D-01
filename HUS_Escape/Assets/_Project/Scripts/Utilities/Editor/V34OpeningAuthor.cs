using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    public static void AssembleOpeningCandidate()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var film = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        if (film.GetComponent<CinematicSeatedMocap>()) throw new InvalidOperationException("The V34 opening candidate is already bound.");
        var typing = ImportRohrTake("17_Seated_Typing");
        var sleep = ImportRohrTake("24_Desk_Sleep_Continuous");
        var phone = ImportRohrTake("18_Seated_Phone_Texting");
        var listening = ImportRohrTake("19_Seated_Conversation");
        var wave = ImportRohrTake("15_Walk_And_Wave");
        var origin = film.work.position;
        var room = new GameObject("V34 • Bàn làm việc dùng trong cinematic");
        room.transform.SetParent(film.transform, false);
        room.transform.position = origin;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV25/ComputerDesk/ComputerDesk.fbx");
        var desk = V25Environment.Place(model, "ComputerDesk", item => item.name == "Desk", room.transform,
            "Bàn đồ án", origin + new Vector3(0, .315f, -.64f), new Vector3(1.40f, .63f, .64f), Quaternion.identity);
        Transform keyboard = CopyProp(film.keyboard, room.transform, origin + new Vector3(0, .645f, -.44f), .43f);
        Transform handset = CopyProp(film.handset, room.transform, origin + new Vector3(.15f, .641f, -.325f));
        var phoneText = handset.GetComponentInChildren<TextMesh>(true);
        if (!phoneText) throw new InvalidDataException("Phone caption surface is not bound.");
        var monitorSource = film.transform.Find("V32 • Monitor");
        // Keep the monitor standard at desk height. The physical display faces An from the north edge.
        var monitor = CopyProp(monitorSource, room.transform, origin + new Vector3(0, .865f, -.81f), .49f);
        CopyProp(film.transform.Find("V32 • Mouse"), room.transform, origin + new Vector3(-.57f, .642f, -.58f));
        var screen = Object.Instantiate(film.story.screen, room.transform);
        screen.name = "Màn hình đồ án";
        FitDisplay(screen, monitor);
        screen.transform.localScale = Vector3.one;
        screen.characterSize = .0045f;
        screen.fontSize = 52;
        screen.anchor = TextAnchor.MiddleCenter;
        screen.alignment = TextAlignment.Center;
        screen.color = new Color(.64f, .92f, .84f);
        screen.gameObject.SetActive(true);
        var clock = Object.Instantiate(film.clock, room.transform);
        clock.transform.position = origin + new Vector3(-.255f, .677f, -.65f);
        clock.gameObject.SetActive(true);
        var clockCase = film.transform.Find("Vỏ đồng hồ");
        FitClockCase(clockCase, clock.transform, room.transform);

        var hide = new List<Renderer>();
        foreach (var renderer in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true)))
        {
            if (!renderer.enabled || renderer.transform.IsChildOf(room.transform)) continue;
            var center = renderer.bounds.center - origin;
            bool furnitureAtMark = !renderer.transform.IsChildOf(film.transform)
                && renderer.name.Contains("TeacherDesk", StringComparison.OrdinalIgnoreCase)
                && Mathf.Abs(center.x) < .68f && center.y > .18f && center.y < .69f
                && center.z < -.15f && center.z > -1.15f;
            bool oldProp = renderer.transform == monitorSource || renderer.transform == film.keyboard
                || renderer.transform.IsChildOf(film.handset) || renderer.transform == film.story.screen.transform
                || renderer.name == "Mặt màn hình" && renderer.transform.IsChildOf(film.transform)
                || renderer.transform == film.clock.transform || renderer.transform == clockCase
                || renderer.transform == film.transform.Find("V32 • Mouse");
            if (furnitureAtMark || oldProp) hide.Add(renderer);
        }
        if (!hide.Any(renderer => !renderer.transform.IsChildOf(film.transform) &&
                                 renderer.name.Contains("TeacherDesk", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("The existing workstation mesh at the acting mark was not found.");
        room.SetActive(false);
        var track = film.gameObject.AddComponent<CinematicSeatedMocap>();
        track.Wave = wave;
        var binding = new SerializedObject(track);
        Bind(binding, "typing", typing);
        Bind(binding, "sleep", sleep);
        Bind(binding, "phone", phone);
        Bind(binding, "listening", listening);
        Bind(binding, "furniture", room);
        Bind(binding, "deskKeyboard", keyboard);
        Bind(binding, "deskHandset", handset);
        Bind(binding, "deskDisplay", screen);
        Bind(binding, "deskClock", clock);
        Bind(binding, "phoneDisplay", phoneText);
        var array = binding.FindProperty("replacedDesk");
        array.arraySize = hide.Count;
        for (int i = 0; i < hide.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = hide[i];
        binding.ApplyModifiedPropertiesWithoutUndo();
        if (desk.GetComponentsInChildren<Collider>(true).Length > 0) throw new InvalidDataException("Cinematic set introduced a collider.");
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save the V34 opening candidate.");
        Debug.Log($"[V34 opening] Five reviewed clips bound; {hide.Count} legacy renderers masked only during the opening.");
    }

    public static void RefineOpeningDisplay()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var track = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CinematicSeatedMocap>(true)).Single();
        var binding = new SerializedObject(track);
        var screen = (TextMesh)binding.FindProperty("deskDisplay").objectReferenceValue;
        var monitor = screen.transform.parent.Find("V32 • Monitor");
        FitDisplay(screen, monitor);
        screen.characterSize = .0045f;
        var clock = (TextMesh)binding.FindProperty("deskClock").objectReferenceValue;
        var clockCase = track.transform.Find("Vỏ đồng hồ");
        FitClockCase(clockCase, clock.transform, screen.transform.parent);
        var replaced = binding.FindProperty("replacedDesk");
        foreach (var visual in new[] { track.transform.Find("Mặt màn hình"), clockCase })
        {
            var renderer = visual.GetComponent<Renderer>();
            if (Enumerable.Range(0, replaced.arraySize).Any(index => replaced.GetArrayElementAtIndex(index).objectReferenceValue == renderer)) continue;
            int index = replaced.arraySize;
            replaced.InsertArrayElementAtIndex(index);
            replaced.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
        }
        binding.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save the display calibration.");
        var args = Environment.GetCommandLineArgs();
        int evidence = Array.IndexOf(args, "-hus-display-evidence");
        if (evidence < 0 || evidence + 1 >= args.Length) return;
        screen.transform.parent.gameObject.SetActive(true);
        foreach (var item in Enumerable.Range(0, replaced.arraySize))
            if (replaced.GetArrayElementAtIndex(item).objectReferenceValue is Renderer renderer) renderer.enabled = false;
        screen.text = "LAB IDE  /  Submit.cs\n\n01  await BuildAsync();\n02  if (!tests.Passed) return;\n03  Submit(project);\n\nHẠN NỘP 08:00";
        var camera = new GameObject("Display calibration camera").AddComponent<Camera>();
        camera.fieldOfView = 42;
        Vector3 sightline = -screen.transform.forward * .75f + Vector3.right * .31f + Vector3.up * .10f;
        camera.transform.SetPositionAndRotation(screen.transform.position + sightline, Quaternion.LookRotation(-sightline, Vector3.up));
        Capture(camera, args[evidence + 1]);
    }

    private static void FitClockCase(Transform original, Transform label, Transform room)
    {
        if (!original || room.Find(original.name)) return;
        var casing = CopyProp(original, room, label.position + Vector3.back * .039f, .11f);
        var dimensions = casing.GetComponent<Renderer>().bounds.extents;
        label.position = new Vector3(label.position.x, label.position.y, casing.position.z + dimensions.z + .003f);
    }

    private static void FitDisplay(TextMesh text, Transform monitor)
    {
        var mesh = monitor.GetComponent<MeshFilter>().sharedMesh;
        var vertices = mesh.vertices.Select(monitor.TransformPoint).ToArray();
        var bounds = monitor.GetComponent<Renderer>().bounds;
        var indices = mesh.triangles;
        Vector3 normal = default;
        Vector3 center = default;
        float bestArea = 0;
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
            Vector3 centroid = (a + b + c) / 3;
            Vector3 cross = Vector3.Cross(b - a, c - a);
            float area = cross.magnitude;
            if (centroid.y < bounds.min.y + bounds.size.y * .28f || area < bestArea || area < .00001f) continue;
            Vector3 candidate = cross / area;
            if (Mathf.Abs(candidate.y) > .32f || candidate.z < .70f) continue;
            normal = candidate;
            center = centroid;
            bestArea = area;
        }
        if (bestArea == 0) throw new InvalidDataException("Cannot identify the face of the cinematic monitor.");
        // Exclude the monitor foot when choosing the center of the lettering.
        var labelCenter = bounds.center + Vector3.up * (bounds.size.y * .095f);
        labelCenter += normal * (Vector3.Dot(center - labelCenter, normal) + .002f);
        text.transform.SetPositionAndRotation(labelCenter, Quaternion.LookRotation(-normal, Vector3.up));
        Debug.Log($"[V34 display] Calibrated front face at {text.transform.position} with normal {normal}.");
    }

    private static void Bind(SerializedObject binding, string name, Object asset)
    {
        binding.FindProperty(name).objectReferenceValue = asset;
    }

    private static Transform CopyProp(Transform original, Transform parent, Vector3 center, float width = 0)
    {
        if (!original) throw new InvalidDataException("An existing cinematic prop was not found.");
        var prop = Object.Instantiate(original, original.position, original.rotation, parent);
        prop.name = original.name;
        prop.localScale = original.lossyScale;
        foreach (var collider in prop.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        var mesh = prop.GetComponent<MeshRenderer>();
        if (!mesh) throw new InvalidDataException($"Missing visual mesh for {original.name}.");
        if (width > 0) prop.localScale *= width / mesh.bounds.size.x;
        prop.position += center - mesh.bounds.center;
        return prop;
    }
}
