using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string FinishFolder = "Assets/_Project/Materials/V38_1";
    private const string FinishMarker = "V38.1 - architectural finish";
    private static readonly string[] Finishes = { "LAB warm plaster", "T2 sage plaster", "T3 cool plaster", "Campus mineral render", "Office chalk plaster" };
    private static Material[] walls, dado;
    private static Material wayfinding;

    public static void Preview38_1()
    {
        Prepare38_1();
        var floor = Open("Floor01");
        var before = Snapshot(floor);
        var path = EvidencePath();
        CaptureSample(path, "V38");
        Apply38_1(floor, 0, true);
        Check38_1(floor, before);
        CaptureSample(path, "V38_1_sample");
        InspectStudentCandidates();
        Debug.Log("[V38.1] LAB preview checked in memory; original scene remains on disk.");
    }

    public static void Author38_1()
    {
        Prepare38_1();
        for (int i = 0; i < Areas.Length; i++)
        {
            var scene = Open(Areas[i]);
            if (scene.GetRootGameObjects().Any(root => root.name == FinishMarker))
                throw new InvalidOperationException("Finish already present: " + scene.path);
            var before = Snapshot(scene);
            Apply38_1(scene, i, false);
            Check38_1(scene, before);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
        Open("Floor01");
        CaptureSample(EvidencePath(), "V38_1");
    }

    private static void CaptureSample(string path, string version)
    {
        SaveCamera(path, version + "_LAB", new Vector3(9.05f, 1.81f, 49.9f), new Vector3(19f, 1.9f, 55.4f), 62);
        SaveCamera(path, version + "_Hall", new Vector3(-1.9f, 1.79f, 41.6f), new Vector3(-1.55f, 2.28f, 59), 65);
    }

    private static void Prepare38_1()
    {
        V22T3Environment.LoadPrefabs();
        if (!AssetDatabase.IsValidFolder(FinishFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Materials", "V38_1");
        var plaster = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
        if (!plaster || !plaster.GetTexture("_BaseMap") || !plaster.GetTexture("_BumpMap"))
            throw new InvalidDataException("The installed PBR plaster must have color and normal maps.");
        Color[] upper = { new(.83f,.80f,.73f), new(.74f,.79f,.72f), new(.69f,.75f,.79f), new(.63f,.66f,.67f), new(.86f,.81f,.73f) };
        Color[] lower = { new(.67f,.69f,.59f), new(.44f,.55f,.47f), new(.45f,.52f,.57f), new(.47f,.51f,.53f), new(.69f,.66f,.56f) };
        walls = new Material[Finishes.Length];
        dado = new Material[Finishes.Length];
        for (int i = 0; i < Finishes.Length; i++)
        {
            walls[i] = Finish(plaster, Finishes[i], upper[i], .20f, .28f);
            dado[i] = Finish(plaster, Finishes[i] + " lower wall", lower[i], .32f, .22f);
        }
        wayfinding = Finish(plaster, "Floor wayfinding stencil", new Color(.58f,.62f,.55f), .18f, .09f);
        AssetDatabase.SaveAssets();
    }

    private static Material Finish(Material source, string title, Color tint, float shine, float normal)
    {
        string path = $"{FinishFolder}/{title}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(source) { name = title };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", shine);
        material.SetFloat("_BumpScale", normal);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Apply38_1(Scene scene, int area, bool sample)
    {
        var root = new GameObject(FinishMarker).transform;
        var art = Group(root, "Pilasters and wall returns");
        int replaced = 0;
        foreach (var mesh in All<MeshRenderer>(scene))
        {
            if (!mesh.enabled) continue;
            Vector3 p = mesh.bounds.center;
            if (sample && (p.z < 43 || p.z > 61 || p.y > 5)) continue;
            bool architecturalWall = mesh.name.Contains("Wall", StringComparison.OrdinalIgnoreCase) ||
                mesh.name.Contains("Pilaster", StringComparison.OrdinalIgnoreCase) ||
                mesh.name.Contains("Lintel", StringComparison.OrdinalIgnoreCase);
            int grade = area == 1 ? 3 : area == 2 ? 4 : p.y >= 10.8f ? 2 : p.y >= 5.45f ? 1 : 0;
            var materials = mesh.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                if (!materials[i]) continue;
                string original = materials[i].name;
                Material next = null;
                if (architecturalWall && original == "M_RSG_PaintedWall") next = dado[grade];
                if (architecturalWall && original == "M_RSG_Shared_Plaster") next = walls[grade];
                if (area == 0 && mesh.name.StartsWith("ExitRoute_Arrow", StringComparison.Ordinal)) next = wayfinding;
                if (!next) continue;
                materials[i] = next;
                changed = true;
                replaced++;
            }
            if (changed) mesh.sharedMaterials = materials;
        }
        if (area == 0)
        {
            // These are mounted inside the existing wall envelope. The route, doors and stair volumes stay in place.
            foreach (float z in new[] { 45.1f, 49.3f, 57.4f })
            {
                var pier = Mount("Pilaster", art, "Existing corridor wall pier",
                    new Vector3(-6.88f, 2.59f, z), new Vector3(.20f, 4.93f, .48f), Side);
                foreach (var renderer in pier.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => walls[0]).ToArray();
            }
            foreach (var light in All<Light>(scene))
            {
                var position = light.transform.position;
                if (!light.enabled || position.z < 43 || position.z > 63 || position.y > 5 ||
                    light.type == LightType.Directional || light.name.Contains("Flashlight", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (light.shadows != LightShadows.None)
                {
                    var extra = new SerializedObject(light.GetUniversalAdditionalLightData());
                    extra.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                        UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
                    extra.ApplyModifiedPropertiesWithoutUndo();
                }
                if (light.name == "Ceiling_Light" && position.x > 9)
                {
                    light.innerSpotAngle = 42;
                    light.intensity *= position.z >= 54 ? 1.18f : .87f;
                }
            }
        }
        if (!sample && area == 0)
        {
            var first = All<MidnightEvent>(scene).Single(beat => beat.eventIndex == 0);
            var timing = new SerializedObject(first);
            timing.FindProperty("revealDelay").floatValue = 1.15f;
            timing.ApplyModifiedPropertiesWithoutUndo();
            first.cueDelay = .12f;
        }
        if (replaced == 0) throw new InvalidDataException("No matching architectural finishes in " + scene.name);
        Debug.Log($"[V38.1] {scene.name}: {replaced} renderer material slots changed.");
    }

    private static void Check38_1(Scene scene, string[] before)
    {
        if (!before.SequenceEqual(Snapshot(scene)))
            throw new InvalidDataException("Collider, nav target or interaction changed in " + scene.path);
        ValidateScripts(scene);
    }
}
