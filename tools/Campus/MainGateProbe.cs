using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using HUSEscape.AI;
using HUSEscape.Quests;
using HUSEscape.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class MainGateProbe : MonoBehaviour
{
    public string reportPath,fixture;
    public bool Finished{get;private set;}
    public bool Passed=>report.passed;
    private readonly CampusReport report=new CampusReport();private readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
    private JourneySceneEntry entry;private JourneySession session;private Keyboard keyboard;private InputSettings oldSettings,settings;
    private void Start(){DontDestroyOnLoad(gameObject);Time.captureDeltaTime=1f/60f;report.unity=Application.unityVersion;Application.logMessageReceived+=Log;stack.Push(Run());}
    private void Update(){if(Finished)return;try{while(stack.Count>0){var e=stack.Peek();if(!e.MoveNext()){stack.Pop();continue;}if(e.Current is IEnumerator child){stack.Push(child);continue;}return;}Finish(null);}catch(Exception e){Finish(e);}}
    private IEnumerator Run()
    {
        yield return Frames(25);entry=FindObjectsByType<JourneySceneEntry>().Single();session=entry.Session;
        string store=Path.Combine(Path.GetDirectoryName(reportPath),"Saves");Directory.CreateDirectory(store);
        foreach(string name in new[]{"floor01-v1.json","campus-v1.json","trainingoffice-v1.json"})File.Copy(Path.Combine(fixture,name),Path.Combine(store,name));session.StorageDirectoryOverride=store;
        string floor=File.ReadAllText(session.FloorSavePath),office=File.ReadAllText(session.OfficeSavePath),campus=File.ReadAllText(session.CampusSavePath);
        oldSettings=Instantiate(InputSystem.settings);oldSettings.hideFlags=HideFlags.HideAndDontSave;settings=Instantiate(oldSettings);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=settings;keyboard=InputSystem.AddDevice<Keyboard>();
        if(!session.TryContinue(true))throw new Exception(session.LastMessage);yield return Frames(20);
        var gate=FindObjectsByType<MainGateExit>().Single();Place(entry.player,new Vector3(-12,1.08f,65),Quaternion.identity);yield return Frames(12);
        Check("Office-incomplete progress cannot win at physical gate",!gate.HasProgress&&!gate.CanComplete&&!gate.TryComplete());
        if(!session.TryContinue(JourneyArea.TrainingOffice))throw new Exception(session.LastMessage);yield return Transition(JourneyArea.TrainingOffice);
        Place(entry.player,new Vector3(0,1.08f,1.5f),Quaternion.identity);yield return Frames(12);yield return Press(Key.E);yield return Transition(JourneyArea.Campus);
        Check("Real Office return E preserves completed route and old progress",entry.quests.OfficeIndex==3&&entry.quests.IsComplete&&entry.quests.CampusIndex==3&&entry.inventory.ItemIds.Count==3);
        gate=FindObjectsByType<MainGateExit>().Single();foreach(var npc in entry.guards)npc.enabled=false;
        Place(entry.player,new Vector3(-12,1.08f,59),Quaternion.identity);yield return Frames(12);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return Frames(95);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(8);
        Check("WASD crosses real gate opening into grounded exit zone without auto ending",gate.IsNear&&entry.player.isGrounded&&entry.player.transform.position.z>64.5f&&entry.ui.Mode==QuestModal.None);
        var guard=entry.guards.Single(g=>!g.IsDog);Place(guard.GetComponent<CharacterController>(),new Vector3(-10,1.08f,61),Quaternion.LookRotation(entry.player.transform.position-new Vector3(-10,1.08f,61)));guard.enabled=true;yield return Frames(115);yield return Press(Key.E);
        Check("Actual guard detection blocks E victory",guard.State==GuardState.Alert&&gate.IsThreatened&&!gate.CanComplete&&entry.ui.Mode==QuestModal.None);
        var cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.name="Temporary_Test_Occluder";cover.transform.position=new Vector3(-12,1.7f,64);cover.transform.localScale=new Vector3(24,3.4f,.3f);Physics.SyncTransforms();yield return Frames(220);
        Check("Losing sight allows retry without permanent lock",!guard.HasLineOfSight&&guard.State!=GuardState.Alert&&!gate.IsThreatened&&gate.CanComplete);
        yield return Press(Key.E);bool shown=entry.ui.Mode==QuestModal.Information&&entry.Gate.IsBlocked;yield return Press(Key.Escape);yield return Frames(8);
        Check("Real E opens ending and Esc resumes same playable scene",shown&&entry.ui.Mode==QuestModal.None&&!entry.Gate.IsBlocked&&session.IsCampus&&!session.IsLoading);
        bool noAutoSave=File.ReadAllText(session.CampusSavePath)==campus;
        if(!session.TrySave(true))throw new Exception(session.LastMessage);if(!session.TryContinue(true))throw new Exception(session.LastMessage);yield return Frames(20);
        Check("Manual Campus save/Continue supports outside position without reopening ending",entry.player.transform.position.z>64&&entry.quests.OfficeIndex==3&&entry.ui.Mode==QuestModal.None&&File.ReadAllText(session.FloorSavePath)==floor&&File.ReadAllText(session.OfficeSavePath)==office);
        Check("No automatic save, duplicate actors or production runtime errors",noAutoSave&&report.errors.Count==0&&FindObjectsByType<QuestManager>().Length==1&&FindObjectsByType<Camera>().Length==1&&File.ReadAllText(session.CampusSavePath)!=campus);
    }
    private IEnumerator Transition(JourneyArea area){float until=Time.realtimeSinceStartup+25;while(session.IsLoading||session.Area!=area){if(Time.realtimeSinceStartup>until)throw new Exception("Transition timeout");yield return null;}yield return Frames(25);entry=FindObjectsByType<JourneySceneEntry>().Single();}
    private static void Place(CharacterController cc,Vector3 p,Quaternion r){cc.enabled=false;cc.transform.SetPositionAndRotation(p,r);cc.enabled=true;Physics.SyncTransforms();}
    private IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
    private IEnumerator Press(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return Frames(2);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(6);}
    private void Check(string name,bool value){report.checks.Add(new CampusCheck{name=name,passed=value});if(!value)throw new Exception(name);}
    private void Log(string m,string s,LogType t){if(t!=LogType.Error&&t!=LogType.Exception&&t!=LogType.Assert)return;if(s.Contains("UnityEditor.Search.SearchDatabase"))report.editorStartupErrors.Add(m);else report.errors.Add(m+"\n"+s);}
    private void Finish(Exception e){Application.logMessageReceived-=Log;if(e!=null)report.errors.Add(e.ToString());if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(oldSettings!=null)InputSystem.settings=oldSettings;if(settings!=null)Destroy(settings);report.passed=e==null&&report.errors.Count==0;File.WriteAllText(reportPath,JsonUtility.ToJson(report,true));Finished=true;}
}
