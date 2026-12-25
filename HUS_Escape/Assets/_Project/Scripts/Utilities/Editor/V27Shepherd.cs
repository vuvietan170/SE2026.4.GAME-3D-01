using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class V27Shepherd
{
    private const string Source = "Assets/ThirdParty/WorldV27/Shepherd";
    private const string Name = "German Shepherd • V27";

    public static void AlignAndCapturePreview()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity");
        var dog = GameObject.Find(Name);
        var rig = dog.GetComponent<Animator>();
        var clips = rig.runtimeAnimatorController.animationClips;
        V27Presentation.ConfigureCampusBarrierLods(scene);
        AlignFeet(dog, clips.First(clip => clip.name == "Idle"), clips.First(clip => clip.name == "Walk"));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save dog height.");
        CapturePreview();
    }

    public static void CapturePreview()
    {
        var args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-hus-v27-preview");
        if (output < 0 || output >= args.Length - 1) throw new ArgumentException("Missing preview output.");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity");
        var dog = GameObject.Find(Name);
        var driver = dog.GetComponent<PatrolLocomotion>();
        var walk = driver.rig.runtimeAnimatorController.animationClips.Single(clip => clip.name == "Walk");
        walk.SampleAnimation(dog, walk.length * .41f);
        var bounds = dog.GetComponentInChildren<SkinnedMeshRenderer>().bounds;
        var camera = new GameObject("Shepherd preview").AddComponent<Camera>();
        camera.transform.position = bounds.center + driver.actor.transform.TransformDirection(new Vector3(1.55f, .32f, 1.45f));
        camera.transform.LookAt(bounds.center);
        camera.fieldOfView = 38;
        var texture = RenderTexture.GetTemporary(960, 540, 24);
        var previouslyActive = RenderTexture.active;
        var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            image.Apply();
            File.WriteAllBytes(args[output + 1], image.EncodeToJPG(90));
        }
        finally
        {
            RenderTexture.active = previouslyActive;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(texture);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(camera.gameObject);
        }
    }

    public static void Integrate()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var modelPath = $"{Source}/Shepherd.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().Single();
        if (!avatar.isValid || avatar.isHuman) throw new InvalidOperationException("Expected a valid Generic avatar.");

        var idle = ImportLoop("Idle", avatar);
        var walk = ImportLoop("Walk", avatar);
        var run = ImportLoop("Run", avatar);
        var preview = Object.Instantiate(model);
        var previewSkin = preview.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!previewSkin || preview.GetComponentsInChildren<Collider>().Length > 0)
            throw new InvalidOperationException("Dog mesh or physics layout does not match a visual-only replacement.");
        var orientation = FacingForward(previewSkin, preview.transform);
        CheckLoop(preview, previewSkin, idle);
        CheckLoop(preview, previewSkin, walk);
        CheckLoop(preview, previewSkin, run);
        Object.DestroyImmediate(preview);

        var controllerPath = $"{Source}/Shepherd.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        var rest = SetState(machine, "Idle", idle);
        machine.defaultState = rest;
        SetState(machine, "Walk", walk);
        SetState(machine, "Run", run);
        SetState(machine, "Sniff", idle);
        var coat = PrepareCoat();
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity");
        var visuals = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PatrolLocomotion>());
        var old = visuals.Single(value => value.actor && value.actor.IsDog);
        if (old.name == Name) return;
        if (old.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("Dog physics unexpectedly belongs to the old model.");
        var original = old.GetComponentInChildren<SkinnedMeshRenderer>().bounds;
        var modelObject = (GameObject)PrefabUtility.InstantiatePrefab(model, old.transform.parent);
        modelObject.name = Name;
        modelObject.transform.localRotation = orientation;
        var skin = modelObject.GetComponentInChildren<SkinnedMeshRenderer>();
        modelObject.transform.localScale *= original.size.y / skin.bounds.size.y;
        var fitted = skin.bounds;
        modelObject.transform.position += original.center - fitted.center +
            Vector3.up * (fitted.extents.y - original.extents.y);
        skin.sharedMaterials = skin.sharedMaterials.Select(_ => coat).ToArray();
        var animator = modelObject.GetComponent<Animator>();
        if (!animator) animator = modelObject.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        var drive = modelObject.AddComponent<PatrolLocomotion>();
        drive.actor = old.actor;
        drive.rig = animator;
        var driveBinding = new SerializedObject(drive);
        driveBinding.FindProperty("headOverride").objectReferenceValue = FindJaw(skin).parent;
        driveBinding.ApplyModifiedPropertiesWithoutUndo();
        AlignFeet(modelObject, idle, walk);
        old.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save German Shepherd visual in Campus.");
        Debug.Log($"[V27 dog] {skin.sharedMesh.vertexCount} vertices; collider and actor retained; root motion disabled.");
    }

    private static Quaternion FacingForward(SkinnedMeshRenderer skin, Transform root)
    {
        Vector3 forward = root.InverseTransformVector(FindJaw(skin).position - skin.bounds.center);
        forward.y = 0;
        if (forward.sqrMagnitude < .01f) throw new InvalidOperationException("Unclear Shepherd forward direction.");
        return Quaternion.Inverse(Quaternion.LookRotation(forward));
    }

    private static Transform FindJaw(SkinnedMeshRenderer skin) =>
        skin.bones.Single(bone => bone && bone.name == "DEF-jaw");

    private static void AlignFeet(GameObject dog, AnimationClip idle, AnimationClip walk)
    {
        // Bake the skin rather than using the padded renderer bounds as the ground contact.
        var probe = Object.Instantiate(dog, dog.transform.parent);
        var point = probe.transform.localPosition;
        var rotation = probe.transform.localRotation;
        var skin = probe.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh();
        var ground = GameObject.Find("Campus_Ground").GetComponent<Collider>().bounds.max.y;
        var courtyard = GameObject.Find("Courtyard").GetComponent<MeshRenderer>().bounds;
        var location = dog.transform.position;
        if (location.x >= courtyard.min.x && location.x <= courtyard.max.x &&
            location.z >= courtyard.min.z && location.z <= courtyard.max.z)
            ground = Mathf.Max(ground, courtyard.max.y);
        try
        {
            float FootHeight(AnimationClip clip, float time)
            {
                clip.SampleAnimation(probe, clip.length * time);
                probe.transform.SetLocalPositionAndRotation(point, rotation);
                skin.BakeMesh(mesh);
                return mesh.vertices.Min(vertex => skin.transform.TransformPoint(vertex).y);
            }
            var resting = FootHeight(idle, .30f);
            var walking = FootHeight(walk, .41f);
            var offset = ground - resting;
            dog.transform.position += Vector3.up * offset;
            Debug.Log($"[V27 dog] aligned paws to ground; walk sample clearance {(walking + offset - ground):F3} m.");
        }
        finally
        {
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(probe);
        }
    }

    private static AnimationClip ImportLoop(string name, Avatar avatar)
    {
        var path = $"{Source}/{name}.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        var clip = importer.defaultClipAnimations.Single();
        clip.name = name;
        clip.loopTime = true;
        clip.lockRootRotation = true;
        clip.lockRootHeightY = true;
        clip.lockRootPositionXZ = true;
        importer.clipAnimations = new[] { clip };
        importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(value => value.name == name);
    }

    private static void CheckLoop(GameObject preview, SkinnedMeshRenderer skin, AnimationClip clip)
    {
        var skeleton = skin.bones.Where(bone => bone).ToArray();
        clip.SampleAnimation(preview, 0);
        var before = skeleton.Select(bone => bone.localRotation).ToArray();
        clip.SampleAnimation(preview, clip.length * .41f);
        var moved = skeleton.Where((bone, index) => Quaternion.Angle(bone.localRotation, before[index]) > .35f).Count();
        if (moved < 3) throw new InvalidOperationException($"Clip failed to animate enough dog joints: {clip.name}:{moved}");
        Debug.Log($"[V27 dog] {clip.name} {clip.length:F2}s, {moved} animated joints in isolated sample.");
    }

    private static AnimatorState SetState(AnimatorStateMachine machine, string name, AnimationClip clip)
    {
        var state = machine.states.FirstOrDefault(entry => entry.state.name == name).state;
        if (!state) state = machine.AddState(name);
        state.motion = clip;
        EditorUtility.SetDirty(state);
        return state;
    }

    private static Material PrepareCoat()
    {
        var path = $"{Source}/Shepherd URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        var normal = (TextureImporter)AssetImporter.GetAtPath($"{Source}/Normal.png");
        normal.textureType = TextureImporterType.NormalMap;
        normal.SaveAndReimport();
        var mask = (TextureImporter)AssetImporter.GetAtPath($"{Source}/Mask.png");
        mask.sRGBTexture = false;
        mask.SaveAndReimport();
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Source}/BaseColor.png"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Source}/Normal.png"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Source}/Mask.png"));
        material.SetFloat("_Smoothness", .78f);
        material.SetFloat("_Cull", (float)CullMode.Off);
        material.SetFloat("_AlphaClip", 1f);
        material.SetFloat("_Cutoff", .45f);
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.renderQueue = (int)RenderQueue.AlphaTest;
        material.EnableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        return material;
    }
}
