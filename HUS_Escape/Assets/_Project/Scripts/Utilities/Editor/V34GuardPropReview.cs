using System;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    private const string BatonSource = "Assets/_Project/Art/Environment/V34GuardBaton.fbx";

    public static void PreviewGuardProp()
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene(Campus);
        var guard = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PatrolGuard>(true))
            .Single(agent => !agent.IsDog);
        var rig = guard.GetComponentInChildren<Animator>();
        var pose = rig.runtimeAnimatorController.animationClips.First(clip => clip.name.Contains("idle", StringComparison.OrdinalIgnoreCase));
        rig.applyRootMotion = false;
        rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var graph = PlayableGraph.Create("Guard prop review");
        var camera = new GameObject("Guard grip").AddComponent<Camera>();
        camera.fieldOfView = 47;
        var lamp = new GameObject("Review fill").AddComponent<Light>();
        lamp.range = 4;
        lamp.intensity = 3;
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var clip = AnimationClipPlayable.Create(graph, pose);
            AnimationPlayableOutput.Create(graph, "Guard grip", rig).SetSourcePlayable(clip);
            graph.Play();
            clip.SetTime(Math.Min(.46, pose.length * .5));
            graph.Evaluate();
            var material = BatonMaterial();
            var prop = CreateBaton(material);
            MountBaton(rig, prop.transform);
            lamp.transform.position = prop.transform.position + (guard.transform.forward + Vector3.up) * .76f;
            for (int side = 0; side < 2; side++)
            {
                Vector3 aim = prop.transform.position + Vector3.down * .05f;
                Vector3 position = aim + guard.transform.right * .54f + guard.transform.forward * (side == 0 ? .54f : -.49f) + Vector3.up * .13f;
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));
                CapturePose(rig, new[] { camera }, output, side == 0 ? "front" : "back");
            }
            float length = prop.GetComponentsInChildren<MeshRenderer>().Single().bounds.size.magnitude;
            if (length is < .38f or > .66f) throw new InvalidDataException($"Unexpected size for fitted guard prop: {length:F3} m.");
            Debug.Log($"[V34 guard] Fitted the prop to the Humanoid right hand at {Vector(prop.transform.position)}, bounds diagonal {length:F3} m.");
        }
        finally
        {
            graph.Destroy();
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(lamp.gameObject);
        }
    }

    private static void MountBaton(Animator rig, Transform prop)
    {
        var hand = rig.GetBoneTransform(HumanBodyBones.RightHand);
        prop.SetParent(hand, false);
        var index = rig.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var little = rig.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (index && little)
        {
            Vector3 across = (index.position - little.position).normalized;
            Vector3 palm = Vector3.Lerp(hand.position, (index.position + little.position) * .5f, .72f);
            prop.SetPositionAndRotation(palm, Quaternion.FromToRotation(Vector3.up, across));
        }
        else
        {
            prop.localPosition = new Vector3(.012f, -.06f, .026f);
            prop.localRotation = Quaternion.Euler(9, 0, 83);
        }
        float scale = Mathf.Abs(prop.lossyScale.y / prop.localScale.y);
        if (scale > .0001f) prop.localScale /= scale;
    }

    private static Material BatonMaterial() => new(Shader.Find("Universal Render Pipeline/Lit"))
    {
        name = "Guard baton – matte rubber",
        color = new Color(.075f, .076f, .078f)
    };

    private static GameObject CreateBaton(Material material)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BatonSource);
        if (!asset) throw new FileNotFoundException("Baton mesh not found.", BatonSource);
        var prop = Object.Instantiate(asset);
        prop.name = "Guard baton";
        var renderer = prop.GetComponentsInChildren<MeshRenderer>().Single();
        var dimensions = renderer.bounds.size;
        if (Mathf.Max(dimensions.x, dimensions.y, dimensions.z) < .00001f)
            throw new InvalidDataException("Empty baton mesh.");
        prop.transform.localScale *= .47f / Mathf.Max(dimensions.x, dimensions.y, dimensions.z);
        renderer.sharedMaterial = material;
        renderer.sharedMaterial.SetFloat("_Smoothness", .24f);
        return prop;
    }
}
