using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    public static void FinishHorrorPresentation443B()
    {
        var scene = Open("Floor01");
        var before = Snapshot(scene);
        foreach (var exploration in All<T3Exploration>(scene))
        foreach (var cover in exploration.hiding ?? Array.Empty<T3Exploration.HideSpot>())
            if (cover.viewingSlit) cover.viewingSlit.rotation = Quaternion.Euler(0,116,0);

        var sleep = AssetDatabase.LoadAllAssetsAtPath("Assets/LocalLicensedMotions/V34Review/24_Desk_Sleep_Continuous.fbx")
            .OfType<AnimationClip>().FirstOrDefault(clip => clip.isHumanMotion && !clip.name.Contains("__preview__"));
        foreach (var beat in All<AfterHoursEncounter>(scene).Where(beat => beat.staging && beat.staging.seated))
        {
            if (beat.id is not (3 or 16) || (sleep && beat.staging.pose == sleep)) continue;
            Vector3 feet = beat.staging.actor.position;
            feet.y -= beat.id == 3 ? .43f : .23f;
            beat.staging.actor.position = feet;
            if (sleep) beat.staging.pose = sleep;
        }
        var rack = All<AfterHoursEncounter>(scene).FirstOrDefault(beat => beat.id == 28);
        if (rack && rack.staging && rack.staging.actor)
        {
            var point = rack.staging.actor.position;
            point.x = -39.10f;
            rack.staging.actor.position = point;
        }
        var security = All<AfterHoursEncounter>(scene).FirstOrDefault(beat => beat.id == 22);
        if (security && security.visualAnchor)
        {
            var screen = security.visualAnchor;
            screen.position = new Vector3(-26.18f,7.06f,74.85f);
            screen.rotation = Quaternion.LookRotation(new Vector3(-.7f,0,.72f));
            screen.localScale = new Vector3(.48f,.30f,1);
        }
        var color = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/V44_3/Apparition student.mat");
        if (color)
        {
            color.SetColor("_BaseColor",new Color(.56f,.73f,.75f));
            EditorUtility.SetDirty(color);
        }
        if (!before.SequenceEqual(Snapshot(scene))) throw new InvalidDataException("Gameplay bindings changed during staging.");
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        var office = Open("TrainingOffice");
        var officeBefore = Snapshot(office);
        foreach (var beat in All<AfterHoursEncounter>(office))
        {
            if (!beat.visualAnchor || beat.id is not (41 or 43)) continue;
            Vector3 point = beat.visualAnchor.position;
            point.y = beat.id == 41 ? 1.61f : 1.72f;
            beat.visualAnchor.position = point;
        }
        if (!officeBefore.SequenceEqual(Snapshot(office))) throw new InvalidDataException("Office bindings changed during staging.");
        ValidateScripts(office);
        EditorSceneManager.MarkSceneDirty(office);
        if (!EditorSceneManager.SaveScene(office)) throw new IOException(office.path);
        AssetDatabase.SaveAssets();
        if (Environment.GetCommandLineArgs().Contains("-hus-v19-build-only")) V21T3Refinement.BuildExistingScene();
    }
}
