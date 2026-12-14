using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class V27NpcArt
{
    private const string Art = "Assets/ThirdParty/WorldV27";
    private const string Officer = Art + "/Officer/Officer.fbx";
    private const string Scout = Art + "/Drone/Scout.fbx";
    private const string Scenes = "Assets/_Project/Scenes";

    public static void PreviewScout()
    {
        var args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-hus-v27-preview");
        if (output < 0 || output + 1 >= args.Length) throw new ArgumentException("Missing preview output.");
        var scene = EditorSceneManager.OpenScene($"{Scenes}/Floor01_Prototype.unity");
        var model = All<T3Scanner>(scene).First(p => p.mobile && !p.chaseOnly).transform.Find("V27 Scout");
        var view = new GameObject("Scout preview").AddComponent<Camera>();
        view.transform.position = model.position + model.TransformDirection(new Vector3(.83f, .38f, 1.18f));
        view.transform.LookAt(model.position);
        view.fieldOfView = 40;
        var render = RenderTexture.GetTemporary(960, 540, 24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            view.targetTexture = render;
            view.Render();
            RenderTexture.active = render;
            pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(args[output + 1], pixels.EncodeToJPG(90));
        }
        finally
        {
            view.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(render);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(view.gameObject);
        }
    }

    public static void Build()
    {
        DroneMaterial("Kopter", false, true);
        DroneMaterial("Decals", true, false);
        AssetDatabase.SaveAssets();
        V21T3Refinement.BuildExistingScene();
    }

    public static void Apply()
    {
        var campus = EditorSceneManager.OpenScene($"{Scenes}/Campus_Prototype.unity");
        var officer = All<PatrolLocomotion>(campus).Single(p => p.isActiveAndEnabled && p.actor && !p.actor.IsDog);
        VerifyHumanoid(Officer, officer.rig.runtimeAnimatorController.animationClips);
        var locomotion = Resources.Load<RuntimeAnimatorController>("HUSV16/Locomotion");
        var animation = locomotion.animationClips.Concat(AssetDatabase.LoadAllAssetsAtPath("Assets/Player/Animations/Walking.fbx")
            .OfType<AnimationClip>()).ToArray();
        foreach (string candidate in new[] { "Asian_M_2_Casual", "Asian_M_2_Util" })
            VerifyHumanoid($"{Art}/AvatarReview/{candidate}.fbx", animation);

        var scene = EditorSceneManager.OpenScene($"{Scenes}/Floor01_Prototype.unity");
        var hull = DroneMaterial("Kopter", false, true);
        var decals = DroneMaterial("Decals", true, false);
        foreach (var scanner in All<T3Scanner>(scene).Where(p => p.mobile))
            ApplyScout(scanner, hull, decals);

        // Existing alert ownership and enable/disable stay on T3Expansion.
        var expansion = All<T3Expansion>(scene).Single();
        foreach (var warning in expansion.alertLights.Where(light => light))
        {
            warning.color = new Color(1f, .16f, .07f);
            warning.intensity = Mathf.Clamp(warning.intensity, 1.5f, 4f);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save T3 art.");
        AssetDatabase.SaveAssets();
    }

    private static void VerifyHumanoid(string path, AnimationClip[] clips)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        if (!avatar || !avatar.isHuman || !avatar.isValid)
        {
            Debug.LogWarning($"[V27 rig] {path}: humanoid map does not validate");
            return;
        }
        var clip = clips.FirstOrDefault(c => c.isHumanMotion && c.name.Contains("walk", StringComparison.OrdinalIgnoreCase)) ??
            clips.FirstOrDefault(c => c.isHumanMotion);
        if (!clip)
        {
            Debug.LogWarning($"[V27 rig] {path}: no Humanoid clip available to sample");
            return;
        }
        var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        var animator = model.GetComponent<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var graph = PlayableGraph.Create("Retarget sample");
        try
        {
            var motion = AnimationClipPlayable.Create(graph, clip);
            var output = AnimationPlayableOutput.Create(graph, "Test", animator);
            output.SetSourcePlayable(motion);
            graph.Play();
            var bones = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.RightHand, HumanBodyBones.Head }
                .Select(animator.GetBoneTransform).ToArray();
            motion.SetTime(.04f * clip.length);
            graph.Evaluate();
            var first = bones.Select(t => t.localRotation).ToArray();
            motion.SetTime(.43f * clip.length);
            graph.Evaluate();
            var joints = bones.Where((bone, index) => Quaternion.Angle(bone.localRotation, first[index]) > .5f).Count();
            var fingers = Enumerable.Range((int)HumanBodyBones.RightThumbProximal, 15)
                .Count(index => animator.GetBoneTransform((HumanBodyBones)index));
            var mappedTextures = model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                .Where(m => m && m.mainTexture).Select(m => m.mainTexture).Distinct().Count();
            Debug.Log($"[V27 rig] {model.name}: clip={clip.name}; joints moved={joints}/4; hand bones={fingers}/15; base textures={mappedTextures}");
        }
        finally
        {
            graph.Destroy();
            Object.DestroyImmediate(model);
        }
    }

    private static void ApplyScout(T3Scanner scanner, Material hull, Material decals)
    {
        if (scanner.transform.Find("V27 Scout")) return;
        var motion = scanner.GetComponent<T3MechanicalPose>();
        var source = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Scout));
        var renderers = source.GetComponentsInChildren<MeshRenderer>(true);
        var parts = renderers.Where(r => r.name.EndsWith("_scout", StringComparison.OrdinalIgnoreCase) ||
            r.name.Equals("Scout", StringComparison.Ordinal)).ToArray();
        var propellers = parts.Where(r => r.name.StartsWith("Prop_", StringComparison.Ordinal))
            .OrderBy(r => r.name, StringComparer.Ordinal).ToArray();
        if (propellers.Length != 4 || parts.Length != 18)
            throw new InvalidOperationException($"Unexpected source Scout model parts: {parts.Length}/{propellers.Length}.");
        var visual = new GameObject("V27 Scout").transform;
        var pivots = new Transform[4];
        var body = parts.Single(r => r.name == "Scout").bounds;
        var fitted = propellers.Aggregate(body, (bounds, renderer) => { bounds.Encapsulate(renderer.bounds); return bounds; });
        float scale = .80f / Mathf.Max(fitted.size.x, fitted.size.z);
        try
        {
            foreach (var renderer in parts.Where(r => !propellers.Contains(r) && !r.name.StartsWith("Decal_motor_", StringComparison.Ordinal)))
                CopyPart(renderer, visual, decals, hull);
            for (int i = 0; i < propellers.Length; i++)
            {
                var hub = parts.Single(r => r.name.Equals($"Motor_{i + 1}_scout", StringComparison.OrdinalIgnoreCase));
                var pivot = new GameObject($"Rotor {i + 1}").transform;
                pivot.SetParent(visual, false);
                var center = hub.bounds.center;
                pivot.position = new Vector3(center.x, propellers[i].bounds.center.y, center.z);
                CopyPart(propellers[i], pivot, decals, hull);
                CopyPart(parts.Single(r => r.name.Equals($"Decal_motor_{i + 1}_scout", StringComparison.OrdinalIgnoreCase)),
                    pivot, decals, hull);
                pivots[i] = pivot;
            }
        }
        finally { Object.DestroyImmediate(source); }
        var geometry = new GameObject("Scout geometry").transform;
        foreach (var child in visual.Cast<Transform>().ToArray()) child.SetParent(geometry, false);
        geometry.SetParent(visual, false);
        geometry.localPosition = -body.center * scale;
        geometry.localScale = Vector3.one * scale;
        visual.SetParent(scanner.transform, false);
        // Old meshes are retained as inactive renderers, avoiding changes to other bindings.
        foreach (var renderer in scanner.GetComponentsInChildren<MeshRenderer>(true))
            if (renderer != scanner.indicator && !renderer.transform.IsChildOf(visual)) renderer.enabled = false;
        motion.movingBody = visual;
        motion.wheelsOrRotors = pivots;
        scanner.indicator.transform.SetParent(visual, false);
        scanner.indicator.transform.SetLocalPositionAndRotation(new Vector3(0, -.025f, .20f), Quaternion.identity);
        scanner.indicator.transform.localScale *= .33f;
        var total = visual.GetComponentsInChildren<MeshFilter>().Sum(filter => filter.sharedMesh.triangles.Length / 3);
        Debug.Log($"[V27 Scout] {scanner.name}: {total} triangles, rotors={pivots.Length}, scan position unchanged.");
    }

    private static void CopyPart(MeshRenderer source, Transform parent, Material decals, Material hull)
    {
        var copy = new GameObject(source.name);
        copy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        copy.transform.localScale = source.transform.lossyScale;
        copy.transform.SetParent(parent, true);
        copy.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
        var renderer = copy.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = source.sharedMaterials.Select(material =>
            material.name.Contains("decal", StringComparison.OrdinalIgnoreCase) ? decals : hull).ToArray();
        if (renderer.sharedMaterial == decals) renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static Material DroneMaterial(string name, bool cutout, bool emission)
    {
        var folder = Art + "/Drone";
        var path = $"{folder}/{name} URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        Texture2D Import(string map, bool linear, bool normal = false)
        {
            var filename = $"{folder}/{name}_{map}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(filename);
            importer.sRGBTexture = !linear;
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(filename);
        }
        material.SetTexture("_BaseMap", Import("BaseColor", false));
        material.SetTexture("_BumpMap", Import("Normal", true, true));
        material.SetTexture("_MetallicGlossMap", Import("Mask", true));
        material.SetFloat("_Smoothness", .46f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        if (cutout)
        {
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", .3f);
            material.renderQueue = (int)RenderQueue.AlphaTest + 1;
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.EnableKeyword("_ALPHATEST_ON");
        }
        if (emission)
        {
            material.SetTexture("_EmissionMap", Import("Emissive", false));
            material.SetColor("_EmissionColor", Color.white * .55f);
            material.EnableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    public static void Inspect()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var importer = (ModelImporter)AssetImporter.GetAtPath(Officer);
        var embedded = importer.ExtractTextures(Art + "/Officer");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Officer).OfType<Avatar>().FirstOrDefault();
        Debug.Log($"[V27 NPC] Guard texture extraction={embedded}, human={avatar && avatar.isHuman}, valid={avatar && avatar.isValid}");
        foreach (string asset in new[] { Officer, Scout })
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(asset));
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
                var materials = string.Join(",", renderer.sharedMaterials.Select(m => m.name + "/" +
                    string.Join("+", m.GetTexturePropertyNames().Select(key => m.GetTexture(key)).Where(t => t).Select(t => t.name))));
                Debug.Log($"[V27 NPC] {renderer.name} pos={renderer.transform.position:F3} size={renderer.bounds.size:F3} center={renderer.bounds.center:F3} tris={mesh.triangles.Length / 3} mats={materials}");
            }
            Object.DestroyImmediate(model);
        }
        foreach (string area in new[] { "Campus", "Floor01", "TrainingOffice" })
        {
            var scene = EditorSceneManager.OpenScene($"{Scenes}/{area}_Prototype.unity");
            foreach (var guard in All<PatrolLocomotion>(scene).Where(p => p.isActiveAndEnabled && p.actor && !p.actor.IsDog))
                Debug.Log($"[V27 NPC] {area} guard={guard.name} root={guard.actor.name} controller={guard.rig.runtimeAnimatorController.name} rig pose={guard.transform.localRotation.eulerAngles:F2}");
            foreach (var scanner in All<T3Scanner>(scene).Where(p => p.mobile))
            {
                Debug.Log($"[V27 NPC] scanner={scanner.name} children={string.Join(",", scanner.transform.Cast<Transform>().Select(t => t.name))}");
                foreach (var component in scanner.GetComponentsInChildren<MonoBehaviour>(true))
                    Debug.Log($"[V27 NPC] scanner component={component.GetType().Name}/{component.name}");
            }
        }
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
