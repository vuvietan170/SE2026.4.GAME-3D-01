using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class V38Production
{
    public static void CorrectRuntimeLook43()
    {
        PrepareReconstruction43();
        var campus=Open("Campus");
        var root=campus.GetRootGameObjects().Single(g=>g.name==Reconstruction43).transform;
        if(!root.Find("Runtime color and exit continuity"))
        {
            var before=Snapshot(campus).ToHashSet(StringComparer.Ordinal);
            var finish=Group(root,"Runtime color and exit continuity");
            var volume=finish.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=13;
            const string profilePath=ReconstructionAssets43+"/Campus nighttime grade.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(!profile)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,profilePath);
                var grade=profile.Add<ColorAdjustments>();
                grade.postExposure.Override(-.58f);
                grade.contrast.Override(10);
                grade.saturation.Override(-8);
                AssetDatabase.AddObjectToAsset(grade,profile);
                EditorUtility.SetDirty(profile);
            }
            volume.sharedProfile=profile;
            var scooter=AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/WorldV40/Scooter/ScooterURP.mat");
            if(!scooter)throw new FileNotFoundException("Approved scooter URP material missing");
            foreach(var actor in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Xe tay ga dựng nghiêng"))
                Coat40(actor.gameObject,scooter);
            var exit=All<MeshRenderer>(campus).Single(r=>r.name=="Outside_EndFence");
            var b=exit.bounds;
            exit.enabled=false;
            var rail=new BlockMesh43(finish,"Street-side planting wall and square railing","GateExternalView");
            rail.Panel("brick",new Vector3(b.center.x,.43f,b.center.z),new Vector3(b.size.x,.86f,.31f));
            rail.Panel("concrete",new Vector3(b.center.x,.90f,b.center.z),new Vector3(b.size.x+.015f,.097f,.39f));
            rail.Panel("charcoal",new Vector3(b.center.x,2.18f,b.center.z),new Vector3(b.size.x,.062f,.072f));
            foreach(float x in Enumerable.Range(0,29).Select(i=>b.min.x+.21f+i*(b.size.x-.42f)/28f))
                rail.Panel("charcoal",new Vector3(x,1.55f,b.center.z),new Vector3(.042f,1.27f,.048f),.004f);
            rail.Finish();
            if(!before.SetEquals(Snapshot(campus)))throw new InvalidDataException("Runtime finish modified gameplay bindings");
            EditorSceneManager.SaveScene(campus);

            var staged=PrefabUtility.LoadPrefabContents(SharedCampus43);
            try
            {
                foreach(var actor in staged.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Xe tay ga dựng nghiêng"))
                    Coat40(actor.gameObject,scooter);
                PrefabUtility.SaveAsPrefabAsset(staged,SharedCampus43);
            }
            finally { PrefabUtility.UnloadPrefabContents(staged); }
        }

        var office=Open("TrainingOffice");
        var cabinet=All<MidnightEvent>(office).Single(e=>e.eventIndex==9);
        if(cabinet.scenicDoor)
        {
            var p=cabinet.scenicDoor.position;
            cabinet.transform.position=new Vector3(p.x+.72f,1.08f,p.z-2.28f);
            cabinet.radius=2.43f;
            var settings=new SerializedObject(cabinet);
            settings.FindProperty("minimumDuration").floatValue=4.10f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            if(!EditorSceneManager.SaveScene(office))throw new IOException(office.path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[V43 reconstruction] Campus runtime grade, verified scooter material and cabinet trigger restored to the same aisle.");
    }
}
