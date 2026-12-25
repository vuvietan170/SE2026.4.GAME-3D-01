using System;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.Quests;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad] public static class MainGateValidation
{
    private static Transform root;
    private static MainGateProbe probe;
    private static Material metal,wall,blue;
    static MainGateValidation(){if(SessionState.GetBool("GateProbe",false))EditorApplication.update+=Observe;}
    public static void Run()
    {
        string output=Report();
        try
        {
            var scene=EditorSceneManager.OpenScene(CampusSetup.Campus,OpenSceneMode.Single);
            if(GameObject.Find("MainGate_Prototype")!=null)throw new Exception("Gate exists; refusing overwrite");
            var entry=UnityEngine.Object.FindObjectsByType<JourneySceneEntry>().Single();
            var north=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).Single(t=>t.name=="North_Boundary");
            if(Vector3.Distance(north.position,new Vector3(0,1.5f,62.05f))>.1f||Mathf.Abs(north.localScale.x-57)>.1f)throw new Exception("Boundary differs: inspect before editing");
            metal=Mat("Metal");wall=Mat("Plaster");blue=Mat("Door");root=new GameObject("MainGate_Prototype").transform;
            north.position=new Vector3(-21.75f,1.5f,62.05f);north.localScale=new Vector3(13.5f,3,.3f);
            Box("North_Fence_Right",new Vector3(9.75f,1.5f,62.05f),new Vector3(37.5f,3,.3f),metal);
            Box("Gate_ApproachPath",new Vector3(-12,.035f,57),new Vector3(4,.04f,18),Mat("TileHall"),false);
            Box("Gate_OutsideGround",new Vector3(-12,-.1f,65),new Vector3(10,.2f,6),Mat("TileHall"));
            foreach(float x in new[]{-17f,-7f})Box("Outside_SideFence",new Vector3(x,1.5f,65),new Vector3(.3f,3,6),metal);
            Box("Outside_EndFence",new Vector3(-12,1.5f,68),new Vector3(10,3,.3f),metal);
            foreach(float x in new[]{-15f,-9f})Box("Gate_Pillar",new Vector3(x,2.2f,62.05f),new Vector3(.6f,4.4f,.6f),wall);
            Box("Gate_NameBoard",new Vector3(-12,4.4f,62.05f),new Vector3(6.6f,.8f,.3f),blue);
            Sign("HUS ESCAPE — CỔNG CHÍNH",new Vector3(-12,4.4f,61.86f),6.3f,.65f);
            Box("Security_Booth",new Vector3(-18.8f,1.4f,59.5f),new Vector3(2.8f,2.8f,2.8f),wall);
            Box("Booth_Window",new Vector3(-17.35f,1.7f,59.5f),new Vector3(.05f,1,1.8f),blue,false);
            Box("Barrier_Pedestal",new Vector3(-15.2f,.6f,60.6f),new Vector3(.6f,1.2f,.6f),blue);
            var pivot=new GameObject("Barrier_Raised_Static").transform;pivot.SetParent(root);pivot.position=new Vector3(-14.8f,1.1f,60.6f);pivot.rotation=Quaternion.Euler(0,0,65);
            var arm=GameObject.CreatePrimitive(PrimitiveType.Cube);arm.name="Barrier_Arm";arm.transform.SetParent(pivot,false);arm.transform.localPosition=new Vector3(2.5f,0,0);arm.transform.localScale=new Vector3(5,.12f,.12f);arm.GetComponent<Renderer>().sharedMaterial=wall;
            Box("Gate_StealthCover",new Vector3(-8, .9f,52),new Vector3(.6f,1.8f,4),wall);
            Box("Gate_Planter",new Vector3(-15,.4f,55),new Vector3(1.2f,.8f,2),wall);
            Box("Gate_Plant",new Vector3(-15,1.1f,55),new Vector3(.8f,.7f,1.5f),Mat("Foliage"),false);
            var guard=entry.guards.Single(g=>!g.IsDog);guard.transform.SetPositionAndRotation(new Vector3(-6,1.08f,48),Quaternion.Euler(0,270,0));
            var points=new[]{new Vector3(-10,1.08f,48),new Vector3(-6,1.08f,48),new Vector3(-6,1.08f,56),new Vector3(-10,1.08f,56)};
            if(guard.waypoints.Length!=4)throw new Exception("Inspect custom guard route first");for(int i=0;i<4;i++)guard.waypoints[i].position=points[i];
            var gate=root.gameObject.AddComponent<MainGateExit>();gate.entry=entry;gate.exitZone=Zone("MainGate_ExitZone",new Vector3(-12,1.5f,65),new Vector3(4,3,3));gate.controlZone=Zone("MainGate_ControlZone",new Vector3(-12,2.5f,57.5f),new Vector3(16,5,21));
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            scene=EditorSceneManager.OpenScene(TrainingOfficeValidation.Office,OpenSceneMode.Single);
            var computer=UnityEngine.Object.FindObjectsByType<OfficeDiscovery>().Single(d=>d.fact=="office:computer");computer.content="Tuyến ra cổng chính đã được xác nhận. Trở lại Campus qua cửa sảnh, đi về phía Tây Bắc theo đường đi bộ tới cổng chính. Tránh bị bảo vệ phát hiện và nhấn E tại vùng thoát bên ngoài cổng.";EditorUtility.SetDirty(computer);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(output,"{\"passed\":true,\"newScene\":false,\"guardReused\":true}");EditorApplication.Exit(0);
        }
        catch(Exception e){File.WriteAllText(output,e.ToString());EditorApplication.Exit(1);}
    }
    public static void Tests()
    {
        var campus=EditorSceneManager.OpenScene(CampusSetup.Campus,OpenSceneMode.Single);
        var gate=UnityEngine.Object.FindObjectsByType<MainGateExit>().Single();
        if(gate.entry==null||gate.exitZone==null||gate.controlZone==null||campus.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))!=0)throw new Exception("Invalid gate references");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);probe=new GameObject("Temporary_Gate_Probe").AddComponent<MainGateProbe>();probe.reportPath=Report();var a=Environment.GetCommandLineArgs();probe.fixture=a[Array.IndexOf(a,"-checkpointDirectory")+1];SceneManager.SetActiveScene(campus);SessionState.SetBool("GateProbe",true);EditorApplication.update-=Observe;EditorApplication.update+=Observe;EditorApplication.EnterPlaymode();
    }
    private static void Observe(){if(!EditorApplication.isPlaying)return;if(probe==null)probe=Resources.FindObjectsOfTypeAll<MainGateProbe>().FirstOrDefault(p=>p.gameObject.scene.IsValid());if(probe==null||!probe.Finished)return;SessionState.SetBool("GateProbe",false);EditorApplication.update-=Observe;EditorApplication.Exit(probe.Passed?0:1);}
    private static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Floor01_"+name+".mat")??throw new Exception("Missing material "+name);
    private static void Box(string name,Vector3 p,Vector3 size,Material mat,bool solid=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());}
    private static BoxCollider Zone(string name,Vector3 p,Vector3 size){var c=new GameObject(name).AddComponent<BoxCollider>();c.transform.SetParent(root);c.transform.position=p;c.size=size;c.isTrigger=true;return c;}
    private static void Sign(string text,Vector3 p,float w,float h){var g=new GameObject(text,typeof(RectTransform),typeof(Canvas));g.transform.SetParent(root);g.transform.position=p;g.transform.localScale=Vector3.one*.01f;g.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;g.GetComponent<RectTransform>().sizeDelta=new Vector2(w*100,h*100);var label=new GameObject("Text",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));label.transform.SetParent(g.transform,false);var r=label.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;var t=label.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=text;t.fontSize=24;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.raycastTarget=false;}
    private static string Report(){var a=Environment.GetCommandLineArgs();return a[Array.IndexOf(a,"-validationReport")+1];}
}
