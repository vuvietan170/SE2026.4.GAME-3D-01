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

internal static partial class V34QualityReview
{
    private const string RohrFolder = "Assets/LocalLicensedMotions/V34Review";

    public static void ReviewRohrMocap()
    {
        ReviewRohrMocap(false);
    }

    public static void ReviewFittedRohrMocap()
    {
        ReviewRohrMocap(true);
    }

    public static void ReviewPendingVisuals()
    {
        ReviewRohrMocap(true);
        PreviewApparition();
    }

    public static void RecordRohrContactReel()
    {
        const int framesPerSecond = 24;
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var stage = EditorSceneManager.OpenScene(Rig);
        var roots = stage.GetRootGameObjects();
        var actor = roots.Single(root => root.name == "Minh An - gameplay avatar").GetComponent<Animator>();
        FitSeatedProps(roots, actor);
        var phone = roots.Single(root => root.name == "Điện thoại để bàn").transform;
        var phoneHome = phone.position - Vector3.up * .25f;
        var phoneRotation = phone.rotation;
        var keyboard = roots.Single(root => root.name == "V32 • Keyboard").transform;
        var keyboardHome = keyboard.position;
        var side = roots.Single(root => root.name == "Góc nhìn ngang").GetComponent<Camera>();
        var close = roots.Single(root => root.name == "Góc nhìn bàn và tay").GetComponent<Camera>();
        int outputFrame = 0;
        foreach (var sequence in new[]
                 {
                     (take: "17_Seated_Typing", start: 7.2, length: 2.25, camera: close),
                     (take: "24_Desk_Sleep_Contact", start: 0.0, length: 4.71, camera: side),
                     (take: "18_Seated_Phone_Texting", start: 12.1, length: 2.35, camera: side)
                 })
        {
            bool sleeping = sequence.take.StartsWith("24_");
            var baseMark = sleeping ? Vector3.back * .11f : Vector3.down * .286f;
            actor.transform.SetPositionAndRotation(baseMark, Quaternion.Euler(0, 180, 0));
            actor.Rebind();
            phone.SetPositionAndRotation(phoneHome, phoneRotation);
            keyboard.position = keyboardHome;
            var graph = PlayableGraph.Create(sequence.take);
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var animation = AnimationClipPlayable.Create(graph, ImportRohrTake(sequence.take));
                AnimationPlayableOutput.Create(graph, "Contact reel", actor).SetSourcePlayable(animation);
                graph.Play();
                for (int frame = 0; frame < (int)(framesPerSecond * sequence.length); frame++)
                {
                    float seconds = frame / (float)framesPerSecond;
                    actor.transform.position = baseMark;
                    animation.SetTime(sequence.start + seconds);
                    graph.Evaluate();
                    if (sleeping)
                    {
                        float floor = Mathf.Min(actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
                            actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
                        actor.transform.position += Vector3.up * (.087f - floor);
                        keyboard.position = keyboardHome + Vector3.left * .34f * Mathf.SmoothStep(0f, 1f, seconds / .58f);
                    }
                    else if (sequence.take.StartsWith("18_")) FitPhone(phone, actor);
                    CapturePose(actor, new[] { sequence.camera }, output, $"{outputFrame++:D04}");
                }
            }
            finally { graph.Destroy(); }
        }
        Debug.Log($"[V34 reel] {outputFrame} reviewed frames at {framesPerSecond} FPS.");
    }

    public static void ReviewStudentAppearance()
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var stage = EditorSceneManager.OpenScene(Rig);
        var roots = stage.GetRootGameObjects();
        var current = roots.Single(root => root.name == "Minh An - gameplay avatar").GetComponent<Animator>();
        var floor = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity", OpenSceneMode.Additive);
        var film = floor.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var surface = film.studentSurface;
        var variant = UnityEngine.Object.Instantiate(film.studentModel.gameObject).GetComponent<Animator>();
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(variant.gameObject, stage);
        EditorSceneManager.CloseScene(floor, true);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(stage);
        variant.gameObject.SetActive(false);
        foreach (var mesh in variant.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            mesh.sharedMaterials = Enumerable.Repeat(surface, mesh.sharedMaterials.Length).ToArray();
        FitSeatedProps(roots, current);
        var camera = roots.Single(root => root.name == "Góc nhìn phía trước").GetComponent<Camera>();
        var clip = ImportRohrTake("17_Seated_Typing");
        foreach (var actor in new[] { current, variant })
        {
            actor.gameObject.SetActive(true);
            actor.runtimeAnimatorController = null;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            actor.applyRootMotion = false;
            actor.transform.SetPositionAndRotation(Vector3.up * -.286f, Quaternion.Euler(0, 180, 0));
            var graph = PlayableGraph.Create("Student appearance review");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var action = AnimationClipPlayable.Create(graph, clip);
                AnimationPlayableOutput.Create(graph, "Appearance", actor).SetSourcePlayable(action);
                graph.Play();
                action.SetTime(8.665);
                graph.Evaluate();
                var face = actor.GetBoneTransform(HumanBodyBones.Head).position;
                var eye = face + new Vector3(.47f, .10f, -.54f);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(face + Vector3.up * .04f - eye));
                camera.fieldOfView = 38f;
                CapturePose(actor, new[] { camera }, output, actor == current ? "HUS-student" : "VALID-Casual");
            }
            finally { graph.Destroy(); }
            actor.gameObject.SetActive(false);
        }
    }

    private static void ReviewRohrMocap(bool fitContacts)
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene(Rig);
        var roots = scene.GetRootGameObjects();
        var actor = roots.Single(root => root.name == "Minh An - gameplay avatar").GetComponent<Animator>();
        var cameras = roots.Select(root => root.GetComponent<Camera>()).Where(camera => camera).ToArray();
        var phone = roots.Single(root => root.name == "Điện thoại để bàn").transform;
        var phoneHome = phone.position;
        var phoneRotation = phone.rotation;
        if (fitContacts) FitSeatedProps(roots, actor);
        using var measurements = new StreamWriter(Path.Combine(output, "mocap-contact.tsv"));
        measurements.WriteLine("Take\tSeconds\tRoot\tHips\tHead\tLeft wrist\tRight wrist\tLeft foot\tRight foot\tLeft index tip\tRight index tip");
        var takes = new List<string> { "17_Seated_Typing", "18_Seated_Phone_Texting", "19_Seated_Conversation",
            "15_Walk_And_Wave", "22_Stretch_Stand_And_Walk" };
        if (fitContacts && File.Exists($"{RohrFolder}/24_Desk_Sleep_Contact.fbx"))
            takes.Add("24_Desk_Sleep_Contact");
        var keyboard = roots.Single(root => root.name == "V32 • Keyboard").transform;
        var keyboardHome = keyboard.position;
        foreach (string take in takes)
        {
            var clip = ImportRohrTake(take);
            bool seated = take.StartsWith("17_") || take.StartsWith("18_") || take.StartsWith("19_") || take.StartsWith("24_");
            bool sleeping = take.StartsWith("24_");
            var mark = sleeping ? Vector3.back * .11f : Vector3.zero;
            actor.transform.SetPositionAndRotation(mark + Vector3.up * (fitContacts && seated ? -.286f : 0),
                Quaternion.Euler(0, 180, 0));
            actor.Rebind();
            phone.SetPositionAndRotation(phoneHome - Vector3.up * (fitContacts ? .25f : 0), phoneRotation);
            keyboard.position = keyboardHome;
            var graph = PlayableGraph.Create(take);
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                AnimationPlayableOutput.Create(graph, take, actor).SetSourcePlayable(playable);
                graph.Play();
                for (int frame = 0; frame <= 20; frame++)
                {
                    float seconds = clip.length * frame / 20;
                    if (sleeping) actor.transform.position = mark;
                    playable.SetTime(seconds);
                    graph.Evaluate();
                    if (sleeping)
                    {
                        // In review only. Align the differently baked root to the same floor plane.
                        float sole = Mathf.Min(actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
                            actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
                        actor.transform.position += Vector3.up * (.087f - sole);
                        keyboard.position = keyboardHome + Vector3.left * .34f * Mathf.SmoothStep(0, 1, seconds / .58f);
                    }
                    if (fitContacts && frame > 0 && take.StartsWith("18_"))
                        FitPhone(phone, actor);
                    measurements.WriteLine(string.Join("\t", take, FormattableString.Invariant($"{seconds:F3}"),
                        Vector(actor.transform.position), Bone(actor, HumanBodyBones.Hips), Bone(actor, HumanBodyBones.Head),
                        Bone(actor, HumanBodyBones.LeftHand), Bone(actor, HumanBodyBones.RightHand),
                        Bone(actor, HumanBodyBones.LeftFoot), Bone(actor, HumanBodyBones.RightFoot),
                        Bone(actor, HumanBodyBones.LeftIndexDistal), Bone(actor, HumanBodyBones.RightIndexDistal)));
                    if (frame is 6 or 13)
                        CapturePose(actor, cameras, output, $"{take}-{frame}");
                }
                Debug.Log($"[V34 mocap] {take} -> HUS Humanoid, {clip.length:F2}s, {clip.frameRate} fps.");
            }
            finally { graph.Destroy(); }
        }
    }

    private static void CapturePose(Animator actor, Camera[] cameras, string output, string label)
    {
        var previews = new List<(SkinnedMeshRenderer source, GameObject view, Mesh mesh)>();
        try
        {
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled) continue;
                var mesh = new Mesh();
                skin.BakeMesh(mesh);
                var view = new GameObject("Review mesh");
                view.transform.SetParent(skin.transform, false);
                view.AddComponent<MeshFilter>().sharedMesh = mesh;
                view.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                previews.Add((skin, view, mesh));
                skin.enabled = false;
            }
            foreach (var camera in cameras)
                Capture(camera, Path.Combine(output, $"{label}-{camera.gameObject.name}.jpg"));
        }
        finally
        {
            foreach (var preview in previews)
            {
                preview.source.enabled = true;
                UnityEngine.Object.DestroyImmediate(preview.view);
                UnityEngine.Object.DestroyImmediate(preview.mesh);
            }
        }
    }

    private static void FitSeatedProps(GameObject[] roots, Animator actor)
    {
        var desk = roots.Single(root => root.name == "Work surface").transform;
        var deskMesh = desk.GetComponentsInChildren<Renderer>().First();
        desk.localScale = new Vector3(1, .72f, 1);
        desk.position -= Vector3.up * deskMesh.bounds.min.y;
        float deskTop = desk.GetComponentsInChildren<Renderer>().Max(renderer => renderer.bounds.max.y);
        var keyboard = roots.Single(root => root.name == "V32 • Keyboard").transform;
        var keys = keyboard.GetComponent<MeshRenderer>();
        keyboard.position += new Vector3(0, deskTop + keys.bounds.extents.y, -.44f) - keys.bounds.center;
        var monitor = roots.Single(root => root.name == "V32 • Monitor").transform;
        var screen = monitor.GetComponent<MeshRenderer>();
        monitor.position += new Vector3(0, deskTop + screen.bounds.extents.y, -.81f) - screen.bounds.center;
        var mouse = roots.Single(root => root.name == "V32 • Mouse").transform;
        var mouseMesh = mouse.GetComponent<MeshRenderer>();
        mouse.position += new Vector3(-.57f, deskTop + mouseMesh.bounds.extents.y, -.58f) - mouseMesh.bounds.center;
        var chair = roots.Single(root => root.name == "Ghế diễn viên").transform;
        chair.position += Vector3.back * .105f;
        var hidden = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/V33/InvisibleCostume.mat");
        foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials
                .Select(material => MidnightCinematic.IsBackpackMaterial(material) ? hidden : material).ToArray();
        var keyLight = roots.Single(root => root.name == "Đèn kiểm tra").GetComponent<Light>();
        keyLight.intensity = 1.05f;
        RenderSettings.ambientLight = new Color(.40f, .40f, .40f);
    }

    private static void FitPhone(Transform phone, Animator actor)
    {
        var wrist = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var index = actor.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
        var little = actor.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
        var head = actor.GetBoneTransform(HumanBodyBones.Head);
        Vector3 palm = (index.position + little.position) * .5f;
        Vector3 along = (palm - wrist.position).normalized;
        Vector3 face = Vector3.ProjectOnPlane(head.position - palm, along).normalized;
        phone.SetPositionAndRotation(palm + face * .023f + along * .019f, Quaternion.LookRotation(along, face));
    }

    private static string Bone(Animator actor, HumanBodyBones bone)
    {
        var joint = actor.GetBoneTransform(bone);
        return joint ? Vector(joint.position) : "unmapped";
    }

    private static AnimationClip ImportRohrTake(string take)
    {
        string path = $"{RohrFolder}/{take}.fbx";
        if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            throw new FileNotFoundException($"Missing Rokoko Default take {take}.", path);
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            var bones = new List<HumanBone>();
            void Bind(string human, string rig) => bones.Add(new HumanBone
                { humanName = human, boneName = rig, limit = new HumanLimit { useDefaultValues = true } });
            Bind("Hips", "Hips");
            Bind("Spine", "Spine1");
            Bind("Chest", "Spine3");
            Bind("UpperChest", "Spine4");
            Bind("Neck", "Neck");
            Bind("Head", "Head");
            foreach (string side in new[] { "Left", "Right" })
            {
                Bind(side + "Shoulder", side + "Shoulder");
                Bind(side + "UpperArm", side + "Arm");
                Bind(side + "LowerArm", side + "ForeArm");
                Bind(side + "Hand", side + "Hand");
                Bind(side + "UpperLeg", side + "Thigh");
                Bind(side + "LowerLeg", side + "Shin");
                Bind(side + "Foot", side + "Foot");
                Bind(side + "Toes", side + "Toe");
                Bind(side + " Thumb Proximal", side + "Finger1Metacarpal");
                Bind(side + " Thumb Intermediate", side + "Finger1Proximal");
                Bind(side + " Thumb Distal", side + "Finger1Distal");
                string[] fingers = { "Index", "Middle", "Ring", "Little" };
                for (int i = 0; i < fingers.Length; i++)
                {
                    string human = $"{side} {fingers[i]} ";
                    string rig = $"{side}Finger{i + 2}";
                    Bind(human + "Proximal", rig + "Proximal");
                    Bind(human + "Intermediate", rig + "Medial");
                    Bind(human + "Distal", rig + "Distal");
                }
            }
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var description = importer.humanDescription;
            description.human = bones.ToArray();
            description.armStretch = .03f;
            description.legStretch = .03f;
            importer.humanDescription = description;
            importer.SaveAndReimport();
        }
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        if (!assets.OfType<Avatar>().Any(avatar => avatar.isValid && avatar.isHuman))
            throw new InvalidDataException($"Invalid Rokoko Humanoid avatar for {take}.");
        return assets.OfType<AnimationClip>().First(clip => clip.humanMotion && !clip.name.StartsWith("__preview__", StringComparison.Ordinal));
    }
}
