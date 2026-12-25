using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class V454CharacterAuthor
{
    private const string Source = "Assets/ThirdParty/WorldV27/AvatarReview/Asian_M_2_Casual.fbx";
    private const string Output = "Assets/_Project/Art/V45_4";
    private const string SceneFolder = "Assets/_Project/Scenes/";
    private static readonly string[] Scenes = { "Floor01_Prototype", "Campus_Prototype", "TrainingOffice_Prototype" };

    public static void Install()
    {
        string report = "D:/Game3D-01/IntegrationBackups/V45_4";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        if (!model) throw new FileNotFoundException(Source);
        var source = model.GetComponent<Animator>();
        if (!source || !source.avatar || !source.avatar.isValid || !source.avatar.isHuman)
            throw new InvalidDataException("The native VALID FBX did not yield a valid Humanoid Avatar.");
        foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.RightIndexProximal })
            if (!source.GetBoneTransform(hand)) throw new InvalidDataException("Native VALID mapping missing " + hand);
        if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets/_Project/Art", "V45_4");
        File.Copy("D:/Game3D-01/DownloadedAssets/Environments/valid-avatar-library/LICENSE",
            Output + "/VALID-LICENSE.txt", true);
        AssetDatabase.ImportAsset(Output + "/VALID-LICENSE.txt");

        // Stage all authoring in memory. Save the scenes only if every mapping is valid.
        var loaded = new List<Scene>();
        foreach (string name in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(SceneFolder + name + ".unity", loaded.Count == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
            loaded.Add(scene);
            var entry = All<JourneySceneEntry>(scene).Single();
            var animator = InstallActor(entry, model, scene);
            if (name == Scenes[0]) PreviewHands(animator, scene, Path.Combine(report, "VALID-native-hands.png"));
        }
        foreach (var scene in loaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.path);
        }
        AssetDatabase.SaveAssets();
    }

    public static void PolishHands()
    {
        var scenes = new List<Scene>();
        foreach (string name in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(SceneFolder + name + ".unity", scenes.Count == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
            scenes.Add(scene);
            var entry = All<JourneySceneEntry>(scene).Single();
            bool active = !entry.actorRoot || entry.actorRoot.activeSelf;
            if (!active) entry.actorRoot.SetActive(true);
            try
            {
                var animator = entry.player.GetComponentsInChildren<Animator>(true)
                    .Single(item => item.avatar && item.runtimeAnimatorController);
                ApplyLocomotionFingerClips(animator);
                var pack = animator.GetComponentsInChildren<MeshFilter>(true).Single(item => item.name == "Balo Minh An");
                var mesh = pack.sharedMesh;
                var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                pack.transform.SetParent(chest, true);
                Vector3 dimensions = new Vector3(.84f, 1f, .84f) * (.355f / mesh.bounds.size.y);
                var rotation = animator.transform.rotation;
                Vector3 center = chest.position + animator.transform.TransformDirection(new Vector3(0,.056f,-.103f));
                pack.transform.SetPositionAndRotation(center - rotation * Vector3.Scale(mesh.bounds.center, dimensions), rotation);
                pack.transform.localScale = new Vector3(dimensions.x / chest.lossyScale.x, dimensions.y / chest.lossyScale.y, dimensions.z / chest.lossyScale.z);
            }
            finally { if (!active) entry.actorRoot.SetActive(false); }
        }
        foreach (var scene in scenes)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
        Review();
    }

    private static void ApplyLocomotionFingerClips(Animator animator)
    {
        string overridePath = Output + "/VALID native locomotion.overrideController";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
        if (existing) { animator.runtimeAnimatorController = existing; return; }
        var controller = new AnimatorOverrideController(animator.runtimeAnimatorController);
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(pairs);
        var names = new[] {"Armature|Idle_Loop","Armature|Walk_Loop","Armature|Jog_Fwd_Loop","Armature|Sprint_Loop"};
        string[] muscles = HumanTrait.MuscleName;
        for (int i = 0; i < pairs.Count; i++)
        {
            var original = pairs[i].Key;
            if (!names.Contains(original.name)) continue;
            var clip = Object.Instantiate(original);
            clip.name = original.name + " • VALID";
            var bindings = AnimationUtility.GetCurveBindings(original);
            var fingers = bindings.Where(binding =>
                (binding.propertyName.Contains("Stretched", StringComparison.OrdinalIgnoreCase) ||
                 binding.propertyName.Contains("Spread", StringComparison.OrdinalIgnoreCase)) &&
                (binding.propertyName.Contains("Index") || binding.propertyName.Contains("Middle") ||
                 binding.propertyName.Contains("Ring") || binding.propertyName.Contains("Little") ||
                 binding.propertyName.Contains("Thumb"))).ToArray();
            if (fingers.Length == 0)
                fingers = muscles.Where(name => name.Contains("Stretched") || name.Contains("Spread"))
                    .Select(name => EditorCurveBinding.FloatCurve("", typeof(Animator), name)).ToArray();
            foreach (var binding in fingers)
            {
                string muscle = binding.propertyName;
                var source = AnimationUtility.GetEditorCurve(original, binding);
                bool thumb = muscle.Contains("Thumb");
                float target = muscle.Contains("Spread") ? 0f : thumb ? .25f : muscle.Contains(".1 ") || muscle.Contains(" 1 ") ? .12f : .28f;
                if (original.name.Contains("Sprint") && !muscle.Contains("Spread")) target -= .19f;
                if (source == null)
                    source = AnimationCurve.Constant(0, original.length, target);
                else
                {
                    var keys = source.keys;
                    for (int j = 0; j < keys.Length; j++)
                    {
                        keys[j].value = Mathf.Lerp(keys[j].value,target,.90f);
                        keys[j].inTangent *= .10f;
                        keys[j].outTangent *= .10f;
                    }
                    source = new AnimationCurve(keys);
                }
                AnimationUtility.SetEditorCurve(clip, binding, source);
            }
            Debug.Log($"[V45.4 inspect] {original.name}: {fingers.Length} authored finger curves; first={fingers.FirstOrDefault().propertyName}");
            string clipPath = Output + "/" + original.name.Replace("Armature|","") + " VALID.anim";
            AssetDatabase.CreateAsset(clip,clipPath);
            pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(original,clip);
        }
        controller.ApplyOverrides(pairs);
        AssetDatabase.CreateAsset(controller,overridePath);
        animator.runtimeAnimatorController = controller;
    }

    public static void Review()
    {
        var scene = EditorSceneManager.OpenScene(SceneFolder + Scenes[0] + ".unity");
        var actor = All<JourneySceneEntry>(scene).Single().player;
        var animator = actor.GetComponentsInChildren<Animator>(true)
            .Single(item => item.avatar && item.runtimeAnimatorController);
        PreviewHands(animator, scene, "D:/Game3D-01/IntegrationBackups/V45_4/VALID-native-hands.png");
    }

    private static Animator InstallActor(JourneySceneEntry entry, GameObject model, Scene scene)
    {
        var actor = entry.player;
        bool rootActive = !entry.actorRoot || entry.actorRoot.activeSelf;
        if (!rootActive) entry.actorRoot.SetActive(true);
        try { return ReplaceActiveActor(actor, model, scene); }
        finally { if (!rootActive) entry.actorRoot.SetActive(false); }
    }

    private static Animator ReplaceActiveActor(CharacterController actor, GameObject model, Scene scene)
    {
        var current = actor.GetComponentsInChildren<Animator>(true).Single(animator => animator.avatar && animator.avatar.isHuman && animator.runtimeAnimatorController);
        if (current.transform.Find("VALID native skeleton")) return current;
        var formerSkin = current.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Single(skin => skin.name == "Asian_University_Student");
        var formerBones = current.GetComponentsInChildren<Transform>(true)
            .ToDictionaryOrFirst();
        var oldHumanoid = Humanoid(current);
        var oldSkeleton = formerSkin.rootBone;
        while (oldSkeleton.parent && oldSkeleton.parent != current.transform) oldSkeleton = oldSkeleton.parent;
        if (oldSkeleton.parent != current.transform || formerSkin.transform.parent != current.transform)
            throw new InvalidDataException("Unexpected legacy character hierarchy in " + scene.name);

        var native = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
        PrefabUtility.UnpackPrefabInstance(native, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var nativeAnimator = native.GetComponent<Animator>();
        var nativeHumanoid = Humanoid(nativeAnimator);
        var nativeBones = native.GetComponentsInChildren<Transform>(true).ToDictionaryOrFirst();
        var skins = native.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (skins.Length == 0) throw new InvalidDataException("Missing native skinned mesh.");
        Bounds bounds = skins[0].bounds;
        foreach (var skin in skins.Skip(1)) bounds.Encapsulate(skin.bounds);
        float height = bounds.size.y;
        if (height < .05f || !float.IsFinite(height)) throw new InvalidDataException("Invalid imported model bounds.");
        float scale = 1.74f / height;
        var chest = nativeHumanoid.GetValueOrDefault(HumanBodyBones.UpperChest) ?? nativeHumanoid[HumanBodyBones.Chest];
        var hips = nativeHumanoid[HumanBodyBones.Hips];

        ConfigureSurfaces(skins);
        AddBackpack(native.transform, chest, formerSkin, scale);
        var remap = new Dictionary<Object,Object>();
        foreach (var pair in oldHumanoid)
            if (nativeHumanoid.TryGetValue(pair.Key, out var match))
                BindReferences(remap, pair.Value, match);
        foreach (var pair in formerBones)
            if (pair.Value.IsChildOf(oldSkeleton) && !remap.ContainsKey(pair.Value) && nativeBones.TryGetValue(pair.Key,out var bone))
                BindReferences(remap, pair.Value, bone);
        remap[formerSkin] = skins[0];
        remap[formerSkin.gameObject] = skins[0].gameObject;
        remap[formerSkin.transform] = skins[0].transform;

        // Keep the authored animator, scripts, controller and external references. Transplant
        // the native skeleton and skin together, leaving their relative transforms intact.
        var avatar = nativeAnimator.avatar;
        var oldParent = current.transform;
        var sourcePosition = native.transform.position;
        var footCenter = native.transform.InverseTransformPoint(new Vector3(hips.position.x, bounds.min.y, hips.position.z));
        var children = native.transform.Cast<Transform>().ToArray();
        var packedRoot = new GameObject("VALID native skeleton");
        packedRoot.transform.SetParent(oldParent, false);
        // Avatar paths are relative to Animator. The marker is separate from the rig.
        foreach (var child in children) child.SetParent(oldParent, false);
        foreach (var other in All<MonoBehaviour>(scene))
        {
            if (!other || other.transform.IsChildOf(oldSkeleton) || other.transform.IsChildOf(formerSkin.transform)) continue;
            var serialized = new SerializedObject(other);
            var iterator = serialized.GetIterator();
            bool changed = false;
            while (iterator.Next(true))
            {
                if (iterator.propertyType != SerializedPropertyType.ObjectReference || !iterator.objectReferenceValue ||
                    !remap.TryGetValue(iterator.objectReferenceValue, out var replacement)) continue;
                iterator.objectReferenceValue = replacement;
                changed = true;
            }
            if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        Object.DestroyImmediate(oldSkeleton.gameObject);
        Object.DestroyImmediate(formerSkin.gameObject);
        Object.DestroyImmediate(native);
        current.avatar = avatar;
        current.applyRootMotion = false;
        current.transform.localRotation = Quaternion.identity;
        current.transform.localScale = Vector3.one * scale;
        current.transform.localPosition = actor.center - Vector3.up * (actor.height * .5f) - footCenter * scale;
        current.Rebind();

        foreach (var joint in new[] { HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.RightIndexProximal })
            if (!current.GetBoneTransform(joint)) throw new InvalidDataException("Retarget failed for " + joint + " in " + scene.name);
        Debug.Log($"[V45.4 character] {scene.name}: avatar={avatar.name}; original skins={skins.Length}; scaled height={height * scale:F2} m; remapped refs={remap.Count}; animator source position={sourcePosition:F2}");
        return current;
    }

    private static void BindReferences(Dictionary<Object,Object> map, Transform former, Transform next)
    {
        map[former] = next;
        map[former.gameObject] = next.gameObject;
    }

    private static Dictionary<string,Transform> ToDictionaryOrFirst(this IEnumerable<Transform> bones) =>
        bones.GroupBy(t => t.name, StringComparer.Ordinal).Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

    private static Dictionary<HumanBodyBones, Transform> Humanoid(Animator animator)
    {
        var result = new Dictionary<HumanBodyBones, Transform>();
        for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
        {
            var joint = (HumanBodyBones)i;
            var bone = animator.GetBoneTransform(joint);
            if (bone) result[joint] = bone;
        }
        return result;
    }

    private static void ConfigureSurfaces(SkinnedMeshRenderer[] skins)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var colorTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/WorldV27/AvatarReview/V32Textures/A_M_Casual_2_color.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/WorldV27/AvatarReview/V32Textures/A_M_Casual_2_high_nm.jpg");
        foreach (var skin in skins)
        {
            skin.sharedMaterials = skin.sharedMaterials.Select(source =>
            {
                string name = source ? source.name : "Casual";
                var filename = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                string asset = Output + "/" + filename + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(asset);
                bool create = !material;
                if (create) material = new Material(shader) { name = name };
                Texture baseColor = source && source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                material.SetTexture("_BaseMap", colorTexture ? colorTexture : baseColor);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", .23f);
                if (normal)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetFloat("_BumpScale", .58f);
                    material.EnableKeyword("_NORMALMAP");
                }
                if (create) AssetDatabase.CreateAsset(material, asset);
                else EditorUtility.SetDirty(material);
                return material;
            }).ToArray();
        }
    }

    private static void AddBackpack(Transform model, Transform chest, SkinnedMeshRenderer oldSkin, float scale)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/V33/CompactBackpack.asset");
        var materials = oldSkin.sharedMaterials.Where(MidnightCinematic.IsBackpackMaterial).ToArray();
        if (!mesh || materials.Length == 0) throw new InvalidDataException("Existing backpack asset not found.");
        if (mesh.subMeshCount != materials.Length)
            materials = Enumerable.Range(0, mesh.subMeshCount).Select(i => materials[Mathf.Min(i, materials.Length - 1)]).ToArray();
        var pack = new GameObject("Balo Minh An");
        pack.transform.SetParent(chest, true);
        var size = .43f / (Mathf.Max(.01f, mesh.bounds.size.y) * scale);
        var rotation = model.rotation;
        var center = chest.position + model.TransformDirection(new Vector3(0,-.024f,-.175f)) / scale;
        pack.transform.SetPositionAndRotation(center - rotation * (mesh.bounds.center * size), rotation);
        pack.transform.localScale = new Vector3(size / chest.lossyScale.x, size / chest.lossyScale.y, size / chest.lossyScale.z);
        pack.AddComponent<MeshFilter>().sharedMesh = mesh;
        pack.AddComponent<MeshRenderer>().sharedMaterials = materials;
    }

    private static void PreviewHands(Animator animator, Scene scene, string file)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new InvalidDataException("A graphics device is required for hand inspection.");
        var clips = animator.runtimeAnimatorController.animationClips.Where(c => c && c.humanMotion).Distinct().ToArray();
        Debug.Log("[V45.4 inspect] Retarget clips: " + string.Join(", ", clips.Select(c => c.name)));
        var chosen = new[]
        {
            Select(clips, "Armature|Idle_Loop", "Idle_Loop VALID"),
            Select(clips, "Armature|Walk_Loop", "Walk_Loop VALID"),
            Select(clips, "Armature|Sprint_Loop", "Sprint_Loop VALID")
        };
        Scene active = SceneManager.GetActiveScene();
        var preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(preview);
        var graph = PlayableGraph.Create("V45.4 native hand review");
        var collage = new Texture2D(1440, 720, TextureFormat.RGB24, false);
        var target = new RenderTexture(480, 360, 24);
        var lastTarget = RenderTexture.active;
        try
        {
            var copy = Object.Instantiate(animator.gameObject);
            SceneManager.MoveGameObjectToScene(copy, preview);
            copy.SetActive(true);
            foreach (var part in copy.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 31;
            copy.transform.position = Vector3.zero;
            copy.transform.rotation = Quaternion.identity;
            foreach (var component in copy.GetComponentsInChildren<MonoBehaviour>(true)) component.enabled = false;
            var rig = copy.GetComponent<Animator>();
            rig.runtimeAnimatorController = null;
            rig.applyRootMotion = false;
            rig.enabled = true;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            rig.Rebind();
            var output = AnimationPlayableOutput.Create(graph, "Native rig", rig);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            graph.Play();

            var cameraObject = new GameObject("Native hand review camera");
            SceneManager.MoveGameObjectToScene(cameraObject,preview);
            var camera = cameraObject.AddComponent<Camera>();
            camera.targetTexture = target;
            camera.cullingMask = 1 << 31;
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.23f,.25f,.28f);
            camera.fieldOfView = 32;
            foreach (var angles in new[] { new Vector3(27,-25,0), new Vector3(24,150,0) })
            {
                var lamp = new GameObject("Hand review light");
                SceneManager.MoveGameObjectToScene(lamp,preview);
                lamp.transform.rotation = Quaternion.Euler(angles);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 2.0f;
                light.cullingMask = 1 << 31;
            }
            AnimationMode.StartAnimationMode();
            for (int i = 0; i < chosen.Length; i++)
            {
                var clip = AnimationClipPlayable.Create(graph, chosen[i]);
                output.SetSourcePlayable(clip);
                float sample = chosen[i].length * (i == 0 ? .5f : .32f);
                clip.SetApplyFootIK(false);
                clip.SetTime(sample);
                AnimationMode.BeginSampling();
                try { AnimationMode.SamplePlayableGraph(graph, 0, sample); }
                finally { AnimationMode.EndSampling(); }
                var left = rig.GetBoneTransform(HumanBodyBones.LeftHand);
                var right = rig.GetBoneTransform(HumanBodyBones.RightHand);
                Vector3 lookAt = (left.position + right.position) * .5f + Vector3.up * .07f;
                for (int side = 0; side < 2; side++)
                {
                    Vector3 direction = Quaternion.Euler(0, side == 0 ? -18f : 156f, 0) * Vector3.forward;
                    camera.transform.SetPositionAndRotation(lookAt + direction * 1.64f + Vector3.up * .12f,
                        Quaternion.LookRotation(-direction * 1.64f - Vector3.up * .12f));
                    var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target };
                    if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request))
                        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                    else camera.Render();
                    RenderTexture.active = target;
                    collage.ReadPixels(new Rect(0,0,480,360),i * 480,(1 - side) * 360);
                }
                graph.DestroyPlayable(clip);
                Debug.Log($"[V45.4 inspect] {chosen[i].name}: left={left.position:F3}, right={right.position:F3}");
            }
            camera.targetTexture = null;
            collage.Apply();
            File.WriteAllBytes(file, collage.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = lastTarget;
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            graph.Destroy();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(collage);
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(preview, true);
        }
    }

    private static AnimationClip Select(AnimationClip[] clips, params string[] terms) =>
        clips.Where(c => terms.Any(term => c.name.Contains(term,StringComparison.OrdinalIgnoreCase)))
            .OrderBy(c => c.name.Contains("free",StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(c => c.name.Length).FirstOrDefault()
        ?? throw new InvalidDataException("Missing review clip: " + string.Join("/",terms));

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
}
