
using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void Finish40Encounters()
    {
        var scene = Open("Floor01");
        var before = Snapshot(scene);
        var fitout = scene.GetRootGameObjects().Single(r => r.name == Fitout40).transform;
        var room = fitout.Find("Grounded apparitions and spatial cues");
        var beats = All<MidnightEvent>(scene).ToDictionary(e => e.eventIndex);
        if (beats.ContainsKey(8)) throw new InvalidDataException("Glass reflection already authored.");
        FitReflection40(scene,room,beats[7]);
        FitSeated40(scene,room,beats[3]);
        FitLiveTerminal40(scene,room,beats[4]);
        var old = All<HorrorDirector>(scene).Single();
        var director = new SerializedObject(old);
        var sequence = director.FindProperty("encounters");
        var entries = All<MidnightEvent>(scene).OrderBy(e=>e.eventIndex).ToArray();
        sequence.arraySize=entries.Length;
        for(int i=0;i<entries.Length;i++) sequence.GetArrayElementAtIndex(i).objectReferenceValue=entries[i];
        director.ApplyModifiedPropertiesWithoutUndo();
        Check38_1(scene,before);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        Debug.Log("[V40 horror] Review-ready reflection, seated figure and monitor, with existing chase and route unchanged.");
    }

    private static void FitReflection40(Scene scene,Transform staging,MidnightEvent template)
    {
        Vector3 inHall = new Vector3(-24f,7.28f,67f);
        var window = All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy &&
            (r.name == "H\u1ed1c k\u00ednh h\u00e0nh lang" || r.name.Contains("Glass",StringComparison.OrdinalIgnoreCase)) &&
            Mathf.Abs(r.bounds.center.y-inHall.y)<2.3f && r.bounds.size.y is > .40f and < 2.1f &&
            Mathf.Min(r.bounds.size.x,r.bounds.size.z)<.34f &&
            Mathf.Max(r.bounds.size.x,r.bounds.size.z)>.7f)
            .OrderBy(r=>Vector3.SqrMagnitude(r.bounds.center-inHall)).FirstOrDefault();
        if (!window || Vector3.Distance(window.bounds.center,inHall)>25f)
        {
            foreach(var candidate in All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy &&
                         Vector3.Distance(r.bounds.center,inHall)<13f && r.bounds.size.y > .35f && r.bounds.size.y < 3f &&
                         Mathf.Min(r.bounds.size.x,r.bounds.size.z)<.9f)
                       .OrderBy(r=>Vector3.Distance(r.bounds.center,inHall)).Take(45))
                Debug.Log($"[V40 glass fitted candidates] {candidate.name}: {candidate.bounds.center:F3} / {candidate.bounds.size:F3}");
            Debug.LogWarning("[V40 horror] Floor 2 window not bound.");
            return;
        }
        Bounds bounds=window.bounds;
        var normal = bounds.size.x < bounds.size.z ? Vector3.right : Vector3.forward;
        if (Vector3.Dot(inHall-bounds.center,normal)<0f) normal=-normal;
        Vector3 face=bounds.center + normal*(Mathf.Abs(Vector3.Dot(bounds.extents,normal))+.04f);
        var beat=Group(staging,"Apparition in corridor glass").gameObject.AddComponent<MidnightEvent>();
        beat.transform.position=face+normal*2.3f-Vector3.up*(face.y-6.48f);
        beat.entry=template.entry;
        beat.eventIndex=8;
        beat.minimumStage=1;
        beat.radius=5.3f;
        beat.sound=template.sound;
        beat.cueDelay=.20f;
        beat.audioVolume=.20f;
        beat.hoverHeight=0;
        beat.movement=ApparitionMovement.Legacy;
        V37Production.Replace(beat,true,true,face-Vector3.up*.58f,
            Quaternion.LookRotation(normal,Vector3.up));
        beat.apparition.transform.localScale=new Vector3(.59f,.70f,.065f);
        var config=new SerializedObject(beat);
        config.FindProperty("viewingPane").objectReferenceValue=window;
        config.FindProperty("viewingPaneCollider").objectReferenceValue=window.GetComponent<Collider>();
        config.FindProperty("cameraSightline").boolValue=true;
        config.FindProperty("groundedApparition").boolValue=true;
        config.FindProperty("oncePerVisit").boolValue=true;
        config.FindProperty("withdrawDistance").floatValue=1.55f;
        config.FindProperty("revealDelay").floatValue=.19f;
        config.FindProperty("apparitionHold").floatValue=.55f;
        config.FindProperty("minimumDuration").floatValue=1.8f;
        config.ApplyModifiedPropertiesWithoutUndo();

        var original = new SerializedObject(template);
        original.FindProperty("watchForLookBack").boolValue=true;
        original.FindProperty("withdrawDistance").floatValue=0;
        original.FindProperty("lostSightGrace").floatValue=0;
        original.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[V40 horror] Window plane {window.name} at {face:F2}.");
    }

    private static void FitSeated40(Scene scene,Transform staging,MidnightEvent beat)
    {
        var actorTemplate=AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/ThirdParty/V33Campus/Female/Asian_F_2_Casual.fbx");
        const string motion="Assets/LocalLicensedMotions/V34Review/24_Desk_Sleep_Continuous.fbx";
        var sleep=AssetDatabase.LoadAllAssetsAtPath(motion).OfType<AnimationClip>().FirstOrDefault(a=>a.isHumanMotion);
        if (!actorTemplate || !sleep || !beat.apparition) throw new InvalidDataException("Missing seated cast dependencies.");
        var renderer=beat.apparition.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var spectral=renderer.sharedMaterial;
        var root=Group(staging,"Seated student in A102");
        var actor=(GameObject)PrefabUtility.InstantiatePrefab(actorTemplate,root);
        var rig=actor.GetComponentInChildren<Animator>();
        if (!rig || !rig.avatar || !rig.avatar.isHuman)
            throw new InvalidDataException("A102 needs the existing Humanoid female Avatar.");
        var pos=beat.apparition.transform.position;
        var rot=beat.apparition.transform.rotation;
        var seating=All<MeshRenderer>(scene).Where(r=>r.enabled && r.name.Contains("Chair",StringComparison.OrdinalIgnoreCase) &&
            Vector3.Distance(r.bounds.center,pos)<3f && r.bounds.size.y is > .62f and < 1.22f)
            .OrderBy(r=>Vector3.Distance(r.bounds.center,pos)).FirstOrDefault();
        if (seating)
        {
            pos=new Vector3(seating.bounds.center.x,pos.y,seating.bounds.center.z);
            rot=seating.transform.rotation;
        }
        root.SetPositionAndRotation(pos,rot);
        rig.applyRootMotion=false;
        foreach(var part in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var surfaces=part.sharedMaterials;
            for(int i=0;i<surfaces.Length;i++) surfaces[i]=spectral;
            part.sharedMaterials=surfaces;
            part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        beat.apparition.SetActive(false);
        beat.apparition=root.gameObject;
        beat.motion=sleep;
        beat.apparition.SetActive(false);
        var setup=new SerializedObject(beat);
        setup.FindProperty("fixedPoseNormalized").floatValue=.54f;
        setup.FindProperty("apparitionHold").floatValue=.66f;
        setup.FindProperty("minimumDuration").floatValue=1.16f;
        setup.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void FitLiveTerminal40(Scene scene,Transform staging,MidnightEvent beat)
    {
        var monitor=All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy &&
            r.name is "Monitor" or "Computer_Monitor" && r.bounds.center.x is > 8f and < 22f &&
            r.bounds.center.z is > 46.5f and < 59.4f && r.bounds.center.y is > .78f and < 2.05f &&
            r.bounds.size.y>.17f && r.bounds.size.y<.66f)
            .OrderBy(r=>Vector3.SqrMagnitude(r.bounds.center-new Vector3(17.1f,1.31f,49.0f))).FirstOrDefault();
        if(!monitor) throw new InvalidDataException("No LAB desk monitor available.");
        Bounds b=monitor.bounds;
        var normal=b.size.x<b.size.z?Vector3.right:Vector3.forward;
        var approach=beat.transform.position-b.center;
        if(Vector3.Dot(normal,approach)<0) normal=-normal;
        float depth=Mathf.Abs(Vector3.Dot(b.extents,normal));
        float width=b.size.x<b.size.z?b.size.z:b.size.x;
        var plate=GameObject.CreatePrimitive(PrimitiveType.Quad);
        plate.name="Single monitor screen wakes in the LAB";
        UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.SetParent(staging);
        plate.transform.SetPositionAndRotation(b.center+normal*(depth+.004f),Quaternion.LookRotation(-normal,Vector3.up));
        plate.transform.localScale=new Vector3(width*.89f,b.size.y*.77f,1f);
        var material=Finish40Material("LAB nocturnal terminal glow",new Color(.22f,.47f,.46f),.17f,.03f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor",new Color(.12f,.56f,.40f));
        plate.GetComponent<MeshRenderer>().sharedMaterial=material;
        if(beat.alteredSet) beat.alteredSet.SetActive(false);
        if(beat.apparition) beat.apparition.SetActive(false);
        beat.apparition = null;
        beat.alteredSet=plate;
        beat.maskedDuringBeat=Array.Empty<Renderer>();
        plate.SetActive(false);
        beat.cueDelay=.26f;
        var edit=new SerializedObject(beat);
        var anchor=Group(staging,"LAB screen audio anchor");
        anchor.position=plate.transform.position;
        edit.FindProperty("cueAnchor").objectReferenceValue=anchor;
        edit.FindProperty("minimumDuration").floatValue=2.5f;
        edit.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[V40 horror] Single live terminal at {plate.transform.position:F2}.");
    }
}
