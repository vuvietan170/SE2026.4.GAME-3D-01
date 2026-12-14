#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using HUSEscape.Quests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MvpSceneSetup
{
    public static void Run()
    {
        try
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity",OpenSceneMode.Single);
            var gate=UnityEngine.Object.FindObjectsByType<MainGateExit>(FindObjectsInactive.Include).Single();
            if(gate.entry==null||gate.exitZone==null||gate.controlZone==null)throw new Exception("Expected the authored Phase16 northwest gate; do not generate another exit.");
            if(Vector3.Distance(gate.exitZone.bounds.center,new Vector3(-12,1.5f,65))>.01f)throw new Exception("Northwest exit moved");
            var office=EditorSceneManager.OpenScene("Assets/_Project/Scenes/TrainingOffice_Prototype.unity",OpenSceneMode.Single);
            var computer=UnityEngine.Object.FindObjectsByType<OfficeDiscovery>().Single(d=>d.fact=="office:computer");
            computer.content="Đã xác nhận tuyến đường ra cổng chính. Trở lại Campus qua cửa sảnh, theo đường đi bộ về phía Tây Bắc và nhấn E tại Cổng chính để hoàn thành hành trình.";
            EditorSceneManager.MarkSceneDirty(office);EditorSceneManager.SaveScene(office);
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"mvp-scene-setup.txt"),"PASS: retained existing Phase16 northwest gate; updated Office computer route; Build Settings unchanged\n");
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
    public static void RepairSigns()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campus_Prototype.unity",OpenSceneMode.Single);
        var gate=UnityEngine.Object.FindObjectsByType<MainGateExit>().Single();
        foreach(var label in gate.GetComponentsInChildren<TextMesh>())
        {
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<Renderer>().sharedMaterial=label.font.material;
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);EditorApplication.Exit(0);
    }
    static void Box(GameObject root,string name,Vector3 position,Vector3 size,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root.transform,true);
        go.transform.position=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
    }
    static void Sign(GameObject root,string text,Vector3 position)
    {
        var go=new GameObject("MainGate_RouteSign",typeof(TextMesh));go.transform.SetParent(root.transform,true);go.transform.position=position;
        var label=go.GetComponent<TextMesh>();label.text=text;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=64;label.characterSize=.08f;label.color=Color.white;
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");go.GetComponent<Renderer>().sharedMaterial=label.font.material;
    }
}
#endif
