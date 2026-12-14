using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static partial class V34QualityReview
{
    private static readonly Vector3 ApparitionMark = new(1.9f, .07f, 58.23f);

    public static void ApplyApparitionAndReviewStudent()
    {
        ApplyApparition();
        ReviewStudentAppearance();
    }

    public static void PreviewApparition()
    {
        string output = ReviewDirectory();
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var ghost = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightEvent>(true))
            .Single(item => item.eventIndex == 0);
        var film = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var camera = new GameObject("V34 apparition review").AddComponent<Camera>();
        camera.fieldOfView = 57;
        var eye = new Vector3(4.2f, 1.48f, 54.65f);
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(ApparitionMark + Vector3.up - eye));
        ghost.apparition.SetActive(true);
        Capture(camera, Path.Combine(output, "apparition-v33.jpg"));
        var body = new Material(film.femaleSurface);
        var hair = new Material(film.femaleHairSurface);
        body.SetColor("_BaseColor", new Color(.74f, .82f, .91f));
        body.SetFloat("_Smoothness", .12f);
        hair.SetFloat("_Smoothness", .17f);
        ApplyApparitionSurfaces(ghost, film, body, hair);
        var rig = ghost.apparition.GetComponentInChildren<Animator>();
        rig.enabled = true;
        var graph = PlayableGraph.Create("Apparition staging");
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var clip = AnimationClipPlayable.Create(graph, ghost.motion);
            AnimationPlayableOutput.Create(graph, "Apparition", rig).SetSourcePlayable(clip);
            graph.Play();
            clip.SetTime(.24);
            graph.Evaluate();
            ghost.apparition.transform.SetPositionAndRotation(ApparitionMark, Quaternion.Euler(0, 124, 0));
            CapturePose(rig, new[] { camera }, output, "apparition-v34");
        }
        finally { graph.Destroy(); }
        Object.DestroyImmediate(camera.gameObject);
    }

    public static void ApplyApparition()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity");
        var ghost = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightEvent>(true))
            .Single(item => item.eventIndex == 0);
        var film = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        const string path = "Assets/_Project/Art/Characters/MidnightApparition.mat";
        var body = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!body)
        {
            body = new Material(film.femaleSurface) { name = "Nữ sinh — ánh sáng hành lang" };
            body.SetColor("_BaseColor", new Color(.74f, .82f, .91f));
            body.SetFloat("_Smoothness", .12f);
            AssetDatabase.CreateAsset(body, path);
        }
        ApplyApparitionSurfaces(ghost, film, body, film.femaleHairSurface);
        var timing = new SerializedObject(ghost);
        timing.FindProperty("apparitionHold").floatValue = .36f;
        timing.FindProperty("apparitionTravel").floatValue = 1.25f;
        timing.ApplyModifiedPropertiesWithoutUndo();
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save the apparition look.");
    }

    private static void ApplyApparitionSurfaces(MidnightEvent ghost, MidnightCinematic film, Material body, Material hair)
    {
        var templates = film.femaleModel.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var renderer in ghost.apparition.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var template = templates.Single(source => source.sharedMesh == renderer.sharedMesh);
            renderer.sharedMaterials = template.sharedMaterials.Select(slot =>
                slot && slot.name.Contains("hair", StringComparison.OrdinalIgnoreCase) ? hair : body).ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        ghost.apparition.transform.SetPositionAndRotation(ApparitionMark, Quaternion.Euler(0, 124, 0));
        var rig = ghost.apparition.GetComponentInChildren<Animator>(true);
        rig.applyRootMotion = false;
        rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (ghost.fixture) ghost.fixture.intensity = 2.5f;
    }
}
