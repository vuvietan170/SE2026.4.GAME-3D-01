#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HUSEscape.World;
using HUSEscape.Quests;
[InitializeOnLoad]
public static class MvpLoopValidation
{
    static MvpLoopValidation(){if(SessionState.GetBool("MvpLoopTests",false))EditorApplication.update+=Observe;}
    public static void Run()
    {
        AuditScenes();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("MvpLoopProbe").AddComponent<MvpLoopProbe>();
        SessionState.SetBool("MvpLoopTests",true);EditorApplication.update+=Observe;EditorApplication.EnterPlaymode();
    }
    static void AuditScenes()
    {
        var rows=new List<string>();
        foreach(var path in EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path))
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))
                AuditReferences(t.gameObject,path);
            if(path.EndsWith("Campus_Prototype.unity"))
            {
                var gate=UnityEngine.Object.FindObjectsByType<MainGateExit>().Single();
                if(gate.entry==null||!gate.entry.isCampus||gate.entry.guards.Length!=2)throw new Exception("Gate composition invalid");
                if(gate.exitZone==null||gate.controlZone==null||!gate.exitZone.isTrigger||!gate.controlZone.isTrigger)throw new Exception("Phase16 gate zones missing");
                if(Vector3.Distance(gate.exitZone.bounds.center,new Vector3(-12,1.5f,65))>.01f||Vector3.Distance(gate.controlZone.bounds.center,new Vector3(-12,2.5f,57.5f))>.01f)throw new Exception("Phase16 gate geometry changed");
                if(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(gate)))!="8261d2d2963f4b12a119d609e37168f3")throw new Exception("Gate GUID not preserved");
                if(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Any(t=>t.name=="MVP_MainGate_Proposed"))throw new Exception("Second dev exit survived");
            }
            if(path.EndsWith("TrainingOffice_Prototype.unity"))
            {
                var point=UnityEngine.Object.FindObjectsByType<OfficeDiscovery>().Single(d=>d.fact=="office:computer");
                if(point.content.Contains("chưa")||!point.content.ToLowerInvariant().Contains("cổng chính"))throw new Exception("Office computer route stale");
                if(UnityEngine.Object.FindObjectsByType<OfficeDiscovery>().Any(d=>d.content.Contains("phía Bắc")))throw new Exception("Office still directs players to removed north gate");
            }
            rows.Add("PASS "+path+": imported references and scripts valid");
        }
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/Prefabs"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab==null)throw new Exception("Cannot import prefab: "+path);
            foreach(var t in prefab.GetComponentsInChildren<Transform>(true))AuditReferences(t.gameObject,path);
            rows.Add("PASS "+path+": imported prefab references and scripts valid");
        }
        File.WriteAllLines(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"mvp-scene-audit.txt"),rows);
    }
    static void AuditReferences(GameObject go,string path)
    {
        if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)!=0)throw new Exception(path+": missing script "+go.name);
        foreach(var component in go.GetComponents<Component>().Where(c=>c!=null))
        {
            var property=new SerializedObject(component).GetIterator();
            while(property.Next(true))
            {
                if(property.propertyType!=SerializedPropertyType.ObjectReference)continue;
                if(property.objectReferenceValue==null&&property.objectReferenceEntityIdValue!=EntityId.None)throw new Exception(path+": missing reference "+go.name+"/"+property.propertyPath);
                var target=property.objectReferenceValue as Component;
                var targetGo=property.objectReferenceValue as GameObject??(target!=null?target.gameObject:null);
                if(targetGo!=null&&go.scene.IsValid()&&targetGo.scene.IsValid()&&targetGo.scene!=go.scene)throw new Exception(path+": cross-scene reference "+go.name+"/"+property.propertyPath);
            }
        }
    }
    static void Observe()
    {
        if(!EditorApplication.isPlaying)return;
        var probe=UnityEngine.Object.FindAnyObjectByType<MvpLoopProbe>();if(probe==null||!probe.Finished)return;
        SessionState.SetBool("MvpLoopTests",false);EditorApplication.Exit(probe.Passed?0:1);
    }
}
#endif
