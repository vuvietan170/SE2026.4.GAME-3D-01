using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    private const string Valid442B = "Assets/_Project/Art/V44_2B";

    public static void InstallCharacter442B()
    {
        string modelPath = Valid442B + "/MinhAn_VALID_Casual.fbx";
        var source = LoadVisual442(modelPath);
        var former = LoadVisual442(CharacterArt442 + "/MinhAn_Expression442.fbx");
        VerifyValidSkin442B(source, former);

        var baseColor = ImportValidMap442B("MinhAn_Navy_BaseColor.png", false);
        var normal = ImportValidMap442B("ValidCasual_Normal.jpg", true);
        var pack = former.sharedMaterials.Where(MidnightCinematic.IsBackpackMaterial)
            .ToDictionary(material => material.name, StringComparer.Ordinal);
        var materials = MakeValidMaterials442B(source, pack, baseColor, normal);
        SaveValidVisualPrefab442B(modelPath, materials);

        // Validate every affected scene before saving any scene changes.
        foreach (var area in Areas)
        {
            var scene = Open(area);
            var actor = All<JourneySceneEntry>(scene).Single().player;
            var existing = FindMinhAnSkin442B(actor.gameObject);
            EnsureValidBinding442B(actor.gameObject, existing, source);
            ValidateScripts(scene);
        }
        foreach (var area in Areas)
        {
            var scene = Open(area);
            var before = Snapshot(scene).ToHashSet(StringComparer.Ordinal);
            var actor = All<JourneySceneEntry>(scene).Single().player;
            var existing = FindMinhAnSkin442B(actor.gameObject);
            var map = EnsureValidBinding442B(actor.gameObject, existing, source);
            existing.sharedMesh = source.sharedMesh;
            existing.sharedMaterials = materials;
            existing.bones = map;
            foreach (var index in Enumerable.Range(0, source.sharedMesh.blendShapeCount))
                existing.SetBlendShapeWeight(index, 0);
            var bounds = existing.localBounds;
            bounds.Encapsulate(source.localBounds);
            existing.localBounds = bounds;
            EditorUtility.SetDirty(existing);
            if (area == "Floor01")
            {
                var mocap = All<CinematicSeatedMocap>(scene).Single();
                var track = new SerializedObject(mocap);
                track.FindProperty("seatPelvisLift").floatValue = .087f;
                track.ApplyModifiedPropertiesWithoutUndo();
            }
            if (!before.SetEquals(Snapshot(scene)))
                throw new InvalidDataException("Unexpected gameplay binding change in " + area);
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V44.2B] {scene.name}: {source.sharedMesh.vertexCount} vertices, " +
                $"{source.sharedMesh.blendShapeCount} expressions, {map.Length} bone bindings.");
        }
        AssetDatabase.SaveAssets();
        if (Environment.GetCommandLineArgs().Contains("-hus-v19-build-only"))
            V21T3Refinement.BuildExistingScene();
    }

    private static SkinnedMeshRenderer FindMinhAnSkin442B(GameObject player) =>
        player.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Single(renderer => renderer.name == "Asian_University_Student");

    private static Transform[] EnsureValidBinding442B(GameObject player, SkinnedMeshRenderer existing, SkinnedMeshRenderer source)
    {
        var animator = player.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.avatar && a.avatar.isHuman && a.avatar.isValid && a.runtimeAnimatorController);
        if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
            throw new InvalidDataException("Player Humanoid binding is invalid.");
        var available = animator.GetComponentsInChildren<Transform>(true)
            .GroupBy(bone => bone.name).ToDictionary(group => group.Key, group => group.ToArray());
        return source.bones.Select(bone => available.TryGetValue(bone.name, out var matches) && matches.Length == 1
            ? matches[0]
            : throw new InvalidDataException("Unable to resolve exactly one player bone " + bone.name)).ToArray();
    }

    private static void VerifyValidSkin442B(SkinnedMeshRenderer source, SkinnedMeshRenderer former)
    {
        var reference = former.bones.Select((bone,index) => (bone.name,index))
            .ToDictionary(pair => pair.name, pair => former.sharedMesh.bindposes[pair.index]);
        var revision = source.sharedMesh.bindposes;
        if (source.sharedMesh.vertexCount < 16000 || source.sharedMesh.vertexCount > 75000)
            throw new InvalidDataException("Unexpected VALID mesh budget.");
        for (int i = 0; i < source.bones.Length; i++)
        {
            if (!reference.TryGetValue(source.bones[i].name, out var prior))
                throw new InvalidDataException("Unexpected source bone " + source.bones[i].name);
            for (int j = 0; j < 16; j++)
                if (Mathf.Abs(prior[j] - revision[i][j]) > .030f)
                    throw new InvalidDataException($"VALID bind pose differs at {source.bones[i].name}: {prior[j]} / {revision[i][j]}");
        }
        foreach (var shape in new[] {"AnBlinkL","AnBlinkR","AnJaw","AnClosed","An_Round","AnBrowLift","AnPackLift"})
            if (source.sharedMesh.GetBlendShapeIndex(shape) < 0)
                throw new InvalidDataException("Missing VALID shape " + shape);
    }

    private static Texture2D ImportValidMap442B(string name, bool isNormal)
    {
        string path = Valid442B + "/" + name;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var type = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (importer.textureType != type || importer.maxTextureSize != 2048 ||
            importer.sRGBTexture == isNormal || importer.textureCompression != TextureImporterCompression.Compressed)
        {
            importer.textureType = type;
            importer.sRGBTexture = !isNormal;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material[] MakeValidMaterials442B(SkinnedMeshRenderer source, IReadOnlyDictionary<string,Material> pack,
        Texture2D baseColor, Texture2D normal)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        return source.sharedMaterials.Select(slot =>
        {
            if (pack.TryGetValue(slot.name, out var existing)) return slot.name == "Backpack" ? AssetDatabase.LoadAssetAtPath<Material>(CharacterArt442 + "/Mint Backpack.mat") ?? existing : existing;
            var spec = slot.name switch
            {
                "VALID Body" => (Color.white, .21f, .58f),
                "VALID Hair" => (new Color(.77f,.73f,.71f), .34f, .57f),
                "VALID Navy Tee" => (Color.white, .13f, .63f),
                "VALID Denim" => (Color.white, .16f, .65f),
                "VALID Eyes" => (Color.white, .53f, .18f),
                _ => throw new InvalidDataException("Unexpected VALID material " + slot.name)
            };
            string path = Valid442B + "/" + slot.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) {name = slot.name};
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", baseColor);
            material.SetTexture("_BumpMap", normal);
            material.SetColor("_BaseColor", spec.Item1);
            material.SetFloat("_Smoothness", spec.Item2);
            material.SetFloat("_BumpScale", spec.Item3);
            material.SetFloat("_Metallic",0);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            return material;
        }).ToArray();
    }

    private static void SaveValidVisualPrefab442B(string modelPath, Material[] materials)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            instance.name = "Nguyen Minh An";
            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
            skin.sharedMaterials = materials;
            if (!PrefabUtility.SaveAsPrefabAsset(instance,Valid442B + "/Nguyen Minh An.prefab"))
                throw new IOException("Unable to save the VALID visual prefab.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}



