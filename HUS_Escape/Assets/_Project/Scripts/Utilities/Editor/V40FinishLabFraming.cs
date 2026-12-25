
using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    public static void FinishLabFraming40()
    {
        var scene=Open("Floor01");
        var before=Snapshot(scene);
        var root=scene.GetRootGameObjects().Single(r=>r.name==FinalMarker40).transform;
        if(root.Find("LAB circulation light"))
            throw new InvalidOperationException("LAB framing already applied.");
        var film=All<MidnightCinematic>(scene).Single();
        foreach(var text in All<TextMesh>(scene))
        {
            Vector3 p=text.transform.position;
            if(p.x is > 6.7f and < 23.1f && p.z is > 45.3f and < 60.2f &&
                p.y is > .4f and < 3.6f && !text.TryGetComponent<PhysicalScreenText>(out _))
                text.gameObject.AddComponent<PhysicalScreenText>();
        }
        var spill=new GameObject("LAB circulation light").AddComponent<Light>();
        spill.transform.SetParent(root);
        spill.transform.position=new Vector3(18.20f,3.01f,51.53f);
        spill.transform.rotation=Quaternion.LookRotation(new Vector3(15.65f,1.24f,52.72f)-spill.transform.position,Vector3.up);
        spill.type=LightType.Spot;spill.spotAngle=77f;spill.innerSpotAngle=45f;
        spill.shadows=LightShadows.None;
        spill.intensity=3.55f;spill.range=6.3f;
        spill.color=new Color(.99f,.91f,.81f);
        Check38_1(scene,before);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        Debug.Log("[V40 final] Depth-aware LAB labels and neutral circulation light.");
    }
}
