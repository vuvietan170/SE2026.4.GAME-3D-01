using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    public static void Complete441()
    {
        var scene=Open("Floor01");
        var snapshot=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        var film=All<MidnightCinematic>(scene).Single();
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Art441+"/Campus late afternoon architecture.prefab");
        if (!model || !film.campusSet) throw new FileNotFoundException("Shared campus environment");
        // Only the elevations and forecourt replace this portion of the opening plate.
        // The existing prop and student marks remain in the original set.
        const string name="V44.1 · Central forecourt for opening";
        if (!film.campusSet.Find(name))
        {
            var day=(GameObject)PrefabUtility.InstantiatePrefab(model,film.campusSet);
            day.name=name;
            day.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            day.transform.Find("Nhà xe và căng tin").gameObject.SetActive(false);
        }
        if(!snapshot.IsSubsetOf(Snapshot(scene)))throw new IOException("Opening contact or interactable changed.");
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);

        var campus=Open("Campus");
        var seats=All<Transform>(campus).Where(t=>t.name=="Ghế đã úp lên bàn").ToArray();
        foreach(var seat in seats) seat.position+=Vector3.up*.11f;
        EditorSceneManager.MarkSceneDirty(campus);
        if(!EditorSceneManager.SaveScene(campus)) throw new IOException(campus.path);
        Record441("Cinematic · hiên và mặt đứng dùng lại hình học Campus. Thiết lập giờ và mốc diễn xuất dùng controller cũ.");
        V21T3Refinement.BuildExistingScene();
    }
}
