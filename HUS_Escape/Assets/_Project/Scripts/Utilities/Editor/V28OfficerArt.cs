using System;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V28OfficerArt
{
    private const string Officer = "Assets/ThirdParty/WorldV27/Officer/Officer.fbx";
    private const string CleanOfficer = "Assets/ThirdParty/WorldV27/Officer/OfficerClean.fbx";
    private const string Maps = "Assets/ThirdParty/WorldV27/Officer/URP";
    private const string ModelName = "V28 • Bảo vệ HUS";

    public static void Preview()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity");
        bool clean = Environment.GetCommandLineArgs().Contains("-hus-v29-officer");
        var officer = FitOfficer(scene, clean);
        var drive = officer.GetComponent<PatrolLocomotion>();
        var idle = drive.rig.runtimeAnimatorController.animationClips.Single(clip => clip.name == "Idle");
        using (var sample = new PoseSample(drive.rig, idle))
        {
            sample.At(idle.length * .25f);
            if (!clean) RestoreFaceBindPose(drive.rig, officer);
            var bounds = VisibleBounds(officer);
            Debug.Log($"[V29 avatar] preview bounds {bounds}; hips {drive.rig.GetBoneTransform(HumanBodyBones.Hips).position}; root {officer.transform.position}");
            foreach (var skin in officer.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x => x.enabled))
            {
                using var baked = new MeshSample(skin);
                Debug.Log($"[V29 mesh] {skin.sharedMaterial.name} {baked.Bounds}");
            }
            var focus = clean ? drive.rig.GetBoneTransform(HumanBodyBones.Hips).position + Vector3.up * .27f : bounds.center;
            var camera = new GameObject("Officer art preview").AddComponent<Camera>();
            camera.transform.position = focus + drive.actor.transform.TransformDirection(new Vector3(.65f, .29f, 2.6f));
            camera.transform.LookAt(focus);
            camera.fieldOfView = 43f;
            var light = new GameObject("Preview key").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.LookRotation(focus - camera.transform.position + Vector3.down);
            light.color = new Color(.91f, .92f, 1);
            light.intensity = 1.65f;
            var options = Environment.GetCommandLineArgs();
            var output = options[Array.IndexOf(options, "-hus-v28-preview") + 1];
            Capture(camera, output);
            if (clean)
            {
                int poseIndex = 0;
                foreach (var motion in drive.rig.runtimeAnimatorController.animationClips.Where(c => c != idle).Take(2))
                {
                    using var test = new PoseSample(drive.rig, motion);
                    test.At(motion.length * .40f);
                    Capture(camera, Path.ChangeExtension(output, (++poseIndex).ToString() + ".jpg"));
                }
                AssetDatabase.SaveAssets();
                return;
            }
            var head = officer.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled && s.sharedMaterial.name == "Head");
            var staticHead = new GameObject("Raw face in bind pose");
            staticHead.transform.SetParent(head.transform, false);
            staticHead.AddComponent<MeshFilter>().sharedMesh = head.sharedMesh;
            staticHead.AddComponent<MeshRenderer>().sharedMaterial = head.sharedMaterial;
            head.enabled = false;
            Capture(camera, Path.ChangeExtension(output, ".raw.jpg"));
            head.enabled = true;
            Object.DestroyImmediate(staticHead);
            foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Jaw, HumanBodyBones.LeftEye, HumanBodyBones.RightEye })
                Debug.Log($"[V28 mapping] {bone}={drive.rig.GetBoneTransform(bone)?.name}");
        }
        drive.rig.Rebind();
        drive.rig.runtimeAnimatorController = null;
        var args = Environment.GetCommandLineArgs();
        Capture(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>()).Single(c => c.name == "Officer art preview"),
            Path.ChangeExtension(args[Array.IndexOf(args, "-hus-v28-preview") + 1], ".rest.jpg"));
        AssetDatabase.SaveAssets();
    }

    internal static GameObject FitOfficer(Scene scene, bool clean = false)
    {
        var old = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PatrolLocomotion>())
            .Single(npc => npc.actor && !npc.actor.IsDog);
        string modelName = clean ? "V29 • Bảo vệ HUS" : ModelName;
        if (old.name == modelName) return old.gameObject;
        var target = VisibleBounds(old.gameObject);
        var path = clean ? CleanOfficer : Officer;
        if (clean) PrepareCleanImporter();
        var model = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(path), old.transform.parent);
        model.name = modelName;
        model.transform.SetLocalPositionAndRotation(old.transform.localPosition, Quaternion.identity);
        model.transform.localScale = Vector3.one;
        var rig = model.GetComponent<Animator>();
        if (!rig || !rig.avatar || !rig.avatar.isValid || !rig.avatar.isHuman ||
            model.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("Officer must be a valid visual-only Humanoid.");
        rig.avatar = GetBodyAvatar(model, rig.avatar, clean);
        rig.runtimeAnimatorController = old.rig.runtimeAnimatorController;
        rig.applyRootMotion = false;
        var slots = MakeMaterials();
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!slots.TryGetValue(skin.sharedMaterial.name, out var material))
            {
                // Omit tactical vest, glasses and pouches. The publisher's shirt and trousers remain.
                skin.enabled = false;
                continue;
            }
            skin.sharedMaterial = material;
            skin.updateWhenOffscreen = false;
        }
        var clips = rig.runtimeAnimatorController.animationClips;
        var idle = clips.Single(c => c.name == "Idle");
        rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (clean) FitCleanModel(model, rig, old.actor, idle);
        else
        {
            using (var sample = new PoseSample(rig, idle))
            {
                sample.At(idle.length * .20f);
                var right = rig.GetBoneTransform(HumanBodyBones.RightShoulder).position;
                var left = rig.GetBoneTransform(HumanBodyBones.LeftShoulder).position;
                var forward = Vector3.ProjectOnPlane(Vector3.Cross(right - left, Vector3.up), Vector3.up);
                if (forward.sqrMagnitude < .0001f) throw new InvalidOperationException("Officer shoulder direction invalid.");
                model.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(forward, old.actor.transform.forward, Vector3.up),
                    Vector3.up) * model.transform.rotation;
                sample.At(idle.length * .20f);
                var originalSize = VisibleBounds(model).size.y;
                Debug.Log($"[V29 avatar] {path} fit target {target}; source height {originalSize}; root {model.transform.position}; local scale {model.transform.localScale}");
                model.transform.localScale *= Mathf.Clamp(target.size.y / originalSize, .87f, 1.24f);
                sample.At(idle.length * .20f);
                var fitted = VisibleBounds(model);
                model.transform.position += new Vector3(target.center.x - fitted.center.x,
                    target.min.y - fitted.min.y, target.center.z - fitted.center.z);
            }
            rig.Rebind();
            RestoreFaceBindPose(rig, model);
        }
        var driver = model.AddComponent<PatrolLocomotion>();
        driver.actor = old.actor;
        driver.rig = rig;
        old.gameObject.SetActive(false);
        if (clean) old.actor.gameObject.AddComponent<OfficerVisualSelection>().Configure(model, old.gameObject);
        int triangles = model.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled)
            .Sum(s => s.sharedMesh.triangles.Length / 3);
        Debug.Log($"[V28 officer] {scene.name}: rig={rig.avatar.isHuman}, visible triangles={triangles}, controller={rig.runtimeAnimatorController.name}");
        return model;
    }

    private static void FitCleanModel(GameObject model, Animator rig, PatrolGuard actor, AnimationClip idle)
    {
        var capsule = actor.GetComponent<CharacterController>();
        using var sample = new PoseSample(rig, idle);
        sample.At(idle.length * .25f);
        var head = rig.GetBoneTransform(HumanBodyBones.Head);
        var leftFoot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
        var rightFoot = rig.GetBoneTransform(HumanBodyBones.RightFoot);
        var right = rig.GetBoneTransform(HumanBodyBones.RightShoulder).position;
        var left = rig.GetBoneTransform(HumanBodyBones.LeftShoulder).position;
        var forward = Vector3.ProjectOnPlane(Vector3.Cross(right - left, Vector3.up), Vector3.up);
        var feet = (leftFoot.position + rightFoot.position) * .5f;
        float height = head.position.y - feet.y;
        if (height <= .01f || forward.sqrMagnitude < .0001f)
            throw new InvalidOperationException("Clean humanoid head and foot positions are invalid.");
        float fit = capsule.height * .80f / height;
        Debug.Log($"[V29 avatar] Anatomical fit from {height:F3} m to {capsule.height * .80f:F3} m, scale {fit:F3}");
        model.transform.localScale *= fit;
        model.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(forward, actor.transform.forward, Vector3.up),
            Vector3.up) * model.transform.rotation;
        feet = (leftFoot.position + rightFoot.position) * .5f;
        Vector3 deck = actor.transform.position;
        deck.y = capsule.bounds.min.y + .08f;
        model.transform.position += deck - feet;
    }

    private static void RestoreFaceBindPose(Animator rig, GameObject model)
    {
        var head = rig.GetBoneTransform(HumanBodyBones.Head);
        var face = model.GetComponentsInChildren<SkinnedMeshRenderer>()
            .Single(skin => skin.enabled && skin.sharedMaterial.name == "Head");
        for (int index = 0; index < face.sharedMesh.blendShapeCount; index++)
        {
            float weight = face.GetBlendShapeWeight(index);
            if (weight != 0) Debug.Log($"[V28 face] {face.sharedMesh.GetBlendShapeName(index)}={weight}");
            face.SetBlendShapeWeight(index, 0);
        }
        var bones = face.bones;
        var bind = face.sharedMesh.bindposes;
        var headIndex = Array.IndexOf(bones, head);
        if (headIndex < 0) throw new InvalidOperationException("Head bind pose is missing.");
        var headSpace = head.localToWorldMatrix * bind[headIndex];

        // Recover facial deform joints relative to the animated head, top-down.
        // The FBX control rig reset some face joints to incompatible rest locations.

        var descendants = head.GetComponentsInChildren<Transform>(true);
        foreach (var joint in descendants)
        {
            if (joint == head) continue;
            var index = Array.IndexOf(bones, joint);
            if (index < 0) continue;
            var local = joint.parent.worldToLocalMatrix * headSpace * bind[index].inverse;
            joint.SetLocalPositionAndRotation(local.GetColumn(3), local.rotation);
            joint.localScale = local.lossyScale;
        }
    }

    private static void PrepareCleanImporter()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(CleanOfficer);
        if (importer.animationType == ModelImporterAnimationType.Human) return;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
    }

    private static Avatar GetBodyAvatar(GameObject model, Avatar source, bool clean)
    {
        string path = Maps + (clean ? "/OfficerCleanAvatar.asset" : "/OfficerBodyAvatar.asset");
        var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
        if (avatar) return avatar;

        // The importer mistook lip and cheek joints for the jaw and eyes.
        // The patrol controller uses no facial tracks, so retain their local rest pose.
        var description = source.humanDescription;
        description.human = description.human
            .Where(bone => bone.humanName != "Jaw" && bone.humanName != "LeftEye" && bone.humanName != "RightEye")
            .ToArray();
        avatar = AvatarBuilder.BuildHumanAvatar(model, description);
        if (!avatar || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Body-only Officer Avatar could not be built.");
        avatar.name = "Officer Body Humanoid";
        AssetDatabase.CreateAsset(avatar, path);
        return avatar;
    }

    private static System.Collections.Generic.Dictionary<string, Material> MakeMaterials()
    {
        return new[] { ("Head", "Head"), ("Boots", "Boots"), ("Gloves", "Gloves"),
            ("Pant", "Pant"), ("Shirt", "Shirt"), ("Cap Hat", "Cap"), ("eye", "Eye") }
            .ToDictionary(pair => pair.Item1, pair => PrepareMaterial(pair.Item2), StringComparer.Ordinal);
    }

    private static Material PrepareMaterial(string name)
    {
        string path = $"{Maps}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", Import($"{Maps}/{name}_Color.jpg", false, false));
        material.SetTexture("_BumpMap", Import($"{Maps}/{name}_Normal.png", true, true));
        var mask = Import($"{Maps}/{name}_Mask.png", true, false);
        material.SetTexture("_MetallicGlossMap", mask);
        material.SetTexture("_OcclusionMap", mask);
        material.SetFloat("_Smoothness", name == "Eye" ? .86f : .68f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Texture2D Import(string path, bool linear, bool normal)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !linear;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Bounds VisibleBounds(GameObject root)
    {
        var meshes = root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(mesh => mesh.enabled).ToArray();
        if (meshes.Length == 0) throw new InvalidOperationException("No skinned guard geometry found.");
        var result = new Bounds();
        bool first = true;
        var baked = new Mesh();
        try
        {
            foreach (var skin in meshes)
            {
                skin.BakeMesh(baked);
                foreach (var vertex in baked.vertices)
                {
                    var world = skin.transform.TransformPoint(vertex);
                    if (first) { result = new Bounds(world, Vector3.zero); first = false; }
                    else result.Encapsulate(world);
                }
            }
            return result;
        }
        finally { Object.DestroyImmediate(baked); }
    }

    private static void Capture(Camera camera, string path)
    {
        var buffer = RenderTexture.GetTemporary(960, 540, 24);
        var original = RenderTexture.active;
        var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = buffer;
            camera.Render();
            RenderTexture.active = buffer;
            picture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            picture.Apply();
            File.WriteAllBytes(path, picture.EncodeToJPG(90));
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = original;
            RenderTexture.ReleaseTemporary(buffer);
            Object.DestroyImmediate(picture);
        }
    }

    private sealed class MeshSample : IDisposable
    {
        private readonly Mesh mesh = new();
        public Bounds Bounds => mesh.bounds;
        public MeshSample(SkinnedMeshRenderer renderer) => renderer.BakeMesh(mesh);
        public void Dispose() => Object.DestroyImmediate(mesh);
    }

    private sealed class PoseSample : IDisposable
    {
        private readonly PlayableGraph graph;
        private readonly AnimationClipPlayable clip;

        internal PoseSample(Animator animator, AnimationClip source)
        {
            graph = PlayableGraph.Create("Officer pose sample");
            clip = AnimationClipPlayable.Create(graph, source);
            AnimationPlayableOutput.Create(graph, "Sample", animator).SetSourcePlayable(clip);
            graph.Play();
        }

        internal void At(float time)
        {
            clip.SetTime(time);
            graph.Evaluate();
        }

        public void Dispose() => graph.Destroy();
    }
}
