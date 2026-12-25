#if HUS_V7_VISUAL_REPLAY && UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Unity.Profiling;
using UnityEngine.Animations.Rigging;
using HUSEscape.AI;
using HUSEscape.Player;
using HUSEscape.Quests;
using UnityEngine.UI;

namespace HUSEscape.World
{
    /// <summary>Opt-in local recording through the shipped Input System. Writes only inside isolated playtest storage.</summary>
    internal sealed class V7VisualReplay : MonoBehaviour
    {
        [Serializable] private sealed class Plan
        {
            public string scene;
            public int slot;
            public bool newGame;
            public bool placeAtVent;
            public bool verifyProgress;
            public Vector3 ventStart;
            public float warmup = .7f;
            public Step[] steps;
        }
        [Serializable] private sealed class Step
        {
            public string label;
            public string[] keys;
            public float length;
            public bool capture;
            public float lookX;
            public float lookY;
            public float walk;
            public string isolate;
            public string landmark;
            public Vector3 offset;
            public string awaitScene;
            public string button;
            public string objective;
            public string fact;
            public string outcome;
            public string uiPage;
            public int campusIndex = -1;
            public int introStage = -1;
            public int t3Stage = -1;
            public int cinematic = -1;
            public int midnightEvent = -1;
            public string vehicleCover;
            public bool mustCrossBridge;
        }
        private Plan plan;
        private string output;
        private Keyboard keyboard;
        private Mouse mouse;
        private Gamepad gamepad;
        private int frame;
        private V41ReviewRecording review;
        private bool captureCamera, traceMovement, profileFrames, hdReview;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartRecording()
        {
            var args=Environment.GetCommandLineArgs();
            int replay=Array.IndexOf(args,"-hus-visual-plan"), storage=Array.IndexOf(args,"-hus-playtest-storage");
            if(replay<0||storage<0||replay+1>=args.Length||storage+1>=args.Length)return;
            var directory=Path.GetFullPath(args[storage+1]);
            var file=Path.GetFullPath(args[replay+1]);
            if(!Directory.Exists(directory)||!File.Exists(file)||
                !string.Equals(Path.GetDirectoryName(file),directory,StringComparison.OrdinalIgnoreCase))return;
            var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(file));
            if(plan==null||plan.steps==null||plan.steps.Length>96)return;
            var recording=new GameObject("V7 isolated input recording").AddComponent<V7VisualReplay>();
            DontDestroyOnLoad(recording.gameObject);
            recording.plan=plan;
            recording.captureCamera=Array.IndexOf(args,"-hus-camera-frames")>=0;
            recording.traceMovement=Array.IndexOf(args,"-hus-v15-movement")>=0;
            recording.profileFrames=Array.IndexOf(args,"-hus-v18-perf")>=0;
            if (recording.profileFrames)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            recording.output=Path.Combine(directory,"visual-frames");
            Directory.CreateDirectory(recording.output);
            recording.hdReview = Array.IndexOf(args,"-hus-v43-review-720") >= 0;
            if (Array.IndexOf(args, "-hus-v41-review-av") >= 0)
                recording.review = new V41ReviewRecording(recording.output, recording.hdReview);
            Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        private IEnumerator Start()
        {
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            float deadline=Time.realtimeSinceStartup+24;
            while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return new WaitForSecondsRealtime(1.25f);
            if(SceneManager.GetActiveScene().name!="MainMenu"){ Error("Menu startup deadline");yield break; }
            if (plan.scene != "MainMenu" && plan.newGame)
            {
                var button = FindButton("Chơi mới") ?? FindButton("Bắt đầu");
                if (!button) { Error("Start button not visible"); yield break; }
                var canvas = button.GetComponentInParent<Canvas>();
                var point = RectTransformUtility.WorldToScreenPoint(
                    canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                    button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
                yield return Click(point.x / Screen.width, 1f - point.y / Screen.height);
            }
            else if (plan.scene != "MainMenu")
            {
                var load = FindButton("Tải game") ?? FindButton("Tiếp tục");
                if (!load || plan.slot < 0 || plan.slot > 2) { Error("Load button or slot unavailable"); yield break; }
                yield return ClickButton(load);
                yield return new WaitForSecondsRealtime(.65f);
                var slot = FindButton(new[]{"Tầng 1","Khuôn viên","Phòng Đào tạo"}[plan.slot]);
                if (!slot) { Error("Save slot button unavailable"); yield break; }
                yield return ClickButton(slot);
            }
            deadline=Time.realtimeSinceStartup+27;
            while(SceneManager.GetActiveScene().name!=plan.scene&&Time.realtimeSinceStartup<deadline)yield return null;
            if(SceneManager.GetActiveScene().name!=plan.scene){ Error("Scene loading deadline");yield break; }
            yield return new WaitForSecondsRealtime(Mathf.Clamp(plan.warmup,.15f,8f));
            if(traceMovement && plan.placeAtVent && plan.scene=="Floor01_Prototype")
            {
                var player=FindAnyObjectByType<PlayerController>();
                if(!player || !player.TryGetComponent<CharacterController>(out var capsule)) { Error("Vent fixture player missing");yield break; }
                capsule.enabled=false;
                player.transform.SetPositionAndRotation(plan.ventStart,Quaternion.Euler(0,90,0));
                capsule.enabled=true;
                Physics.SyncTransforms();
                yield return new WaitForSecondsRealtime(.35f);
            }
            using(var frames=new StreamWriter(Path.Combine(output,"frames.tsv")))
            {
                foreach(var step in plan.steps)
                {
                    if (!string.IsNullOrEmpty(step.awaitScene))
                    {
                        float loadDeadline = Time.realtimeSinceStartup + 15f;
                        while (SceneManager.GetActiveScene().name != step.awaitScene && Time.realtimeSinceStartup < loadDeadline)
                            yield return null;
                        if (SceneManager.GetActiveScene().name != step.awaitScene) { Error("Scene not reached: " + step.awaitScene); yield break; }
                        yield return new WaitForSecondsRealtime(.5f);
                    }
                    if (!string.IsNullOrEmpty(step.landmark))
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        if (!PlaceAtLandmark(step.landmark, step.offset)) { Error("Invalid fixture landmark: " + step.landmark); yield break; }
                        yield return new WaitForSecondsRealtime(.26f);
                    }
                    if (!string.IsNullOrEmpty(step.button))
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        var button = FindButton(step.button);
                        if (!button) { Error("Button not visible: " + step.button); yield break; }
                        var canvas = button.GetComponentInParent<Canvas>();
                        var pt = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                            button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
                        yield return Click(pt.x / Screen.width, 1f - pt.y / Screen.height);
                    }
                    if (review != null) review.BindListener();
                    if(!string.IsNullOrEmpty(step.isolate)) ApplyIsolation(step.isolate);
                    var input=Array.ConvertAll(step.keys??Array.Empty<string>(), ParseKey);
                    if(step.length<0||step.length>24){ Error("Invalid capture segment length");yield break; }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(input));
                    if (step.walk != 0 && gamepad == null) gamepad = InputSystem.AddDevice<Gamepad>();
                    if (gamepad != null)
                        InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.up * step.walk });
                    Debug.Log("[HUS capture] "+step.label);
                    float end=Time.realtimeSinceStartup+step.length, next=Time.realtimeSinceStartup+.035f;
                    bool measureDog = step.label == "Measure dog chase";
                    bool measureChase = step.label == "Measure chase" || measureDog;
                    bool measureMovement = step.label == "Measure movement" || measureChase;
                    var samples = profileFrames && (step.label == "Measure idle" || measureMovement)
                        ? new List<float>(1024) : null;
                    var timings = samples != null ? new FrameTiming[1] : null;
                    var renderingSamples = timings != null ? new List<string>(1024) : null;
                    ulong lastFrameTimestamp = 0;
                    var actor = samples != null && measureMovement ? FindAnyObjectByType<PlayerController>() : null;
                    var guard = samples != null && measureChase
                        ? Array.Find(FindObjectsByType<PatrolGuard>(), npc => npc.IsDog == measureDog) : null;
                    var pulse = guard ? GameObject.Find("V26 • Pursuit heartbeat")?.GetComponent<AudioSource>() : null;
                    Vector3 previousPosition = actor ? actor.transform.position : Vector3.zero;
                    float distance = 0f;
                    int heartbeatFrames = 0;
                    float previous = Time.realtimeSinceStartup;
                    bool countRendering=samples!=null && Array.IndexOf(Environment.GetCommandLineArgs(),"-hus-v44-perf-counters")>=0;
                    using var draws=countRendering ? ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1) : default;
                    using var garbage=countRendering ? ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1) : default;
                    long maxDraws=-1,maxAllocations=-1;
                    while(Time.realtimeSinceStartup<end)
                    {
                        float now = Time.realtimeSinceStartup;
                        if (samples != null && now > previous)
                        {
                            FrameTimingManager.CaptureFrameTimings();
                            float delta = now - previous;
                            Vector3 position = actor ? actor.transform.position : previousPosition;
                            float stepDistance = Vector3.Distance(position, previousPosition);
                            if ((!measureMovement || stepDistance > .2f * delta) &&
                                (!measureChase || guard && guard.State == GuardState.Chase))
                            {
                                samples.Add(delta * 1000f);
                                if(draws.Valid && draws.Count>0)maxDraws=Math.Max(maxDraws,draws.LastValue);
                                if(garbage.Valid && garbage.Count>0)maxAllocations=Math.Max(maxAllocations,garbage.LastValue);
                                if (FrameTimingManager.GetLatestTimings(1, timings) != 0 &&
                                    timings[0].frameStartTimestamp != lastFrameTimestamp)
                                {
                                    var timing = timings[0];
                                    lastFrameTimestamp = timing.frameStartTimestamp;
                                    renderingSamples.Add(FormattableString.Invariant(
                                        $"{timing.cpuFrameTime:F3},{timing.cpuMainThreadFrameTime:F3},{timing.cpuRenderThreadFrameTime:F3},{timing.cpuMainThreadPresentWaitTime:F3},{timing.gpuFrameTime:F3}"));
                                }
                                distance += stepDistance;
                                if (pulse && pulse.isPlaying && pulse.volume > 0f) heartbeatFrames++;
                            }
                            previousPosition = position;
                        }
                        previous = now;
                        if (step.lookX != 0 || step.lookY != 0)
                            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(step.lookX, step.lookY) * Time.unscaledDeltaTime);
                        if(step.capture&&Time.realtimeSinceStartup>=next)
                        {
                            next=Time.realtimeSinceStartup+(hdReview ? .030f : .08f);
                            yield return new WaitForEndOfFrame();
                            string file=(frame++).ToString("D3")+(captureCamera || review != null ?".jpg":".png");
                            string path=Path.Combine(output,file);
                            if (review != null) review.Capture(path);
                            else if(captureCamera) CaptureGameplayCamera(path);
                            else ScreenCapture.CaptureScreenshot(path);
                            frames.WriteLine(file+"\t"+step.label);
                            frames.Flush();
                        }
                        yield return null;
                    }
                    if (samples != null)
                    {
                        if (samples.Count == 0)
                        {
                            Debug.Log($"[V26 perf] {step.label} n=0");
                            continue;
                        }
                        string Format(float ms) => ms.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
                        string filename = measureMovement ? step.label.Replace(' ', '-').ToLowerInvariant() + "-ms.txt" : "frame-times-ms.txt";
                        File.WriteAllLines(Path.Combine(output,filename), samples.ConvertAll(Format));
                        if (renderingSamples.Count > 0)
                        {
                            renderingSamples.Insert(0, "cpuFrameMs,mainThreadMs,renderThreadMs,presentWaitMs,gpuMs");
                            File.WriteAllLines(Path.Combine(output, Path.ChangeExtension(filename, ".timing.csv")), renderingSamples);
                        }
                        if(countRendering)
                        {
                            using var process=System.Diagnostics.Process.GetCurrentProcess();
                            Debug.Log($"[V44 counters] {step.label} maxDrawCalls={maxDraws} maxGCBytes={maxAllocations} workingSetBytes={process.WorkingSet64} peakWorkingSetBytes={process.PeakWorkingSet64}");
                        }
                        samples.Sort();
                        Debug.Log(FormattableString.Invariant($"[V18 perf] {plan.scene} {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} n={samples.Count} p95ms={samples[Mathf.CeilToInt(samples.Count*.95f)-1]:F2}"));
                        Debug.Log(FormattableString.Invariant($"[V26 perf] {step.label} n={samples.Count} p95ms={samples[Mathf.CeilToInt(samples.Count*.95f)-1]:F3} distance={distance:F2} heartbeatFrames={heartbeatFrames}"));
                    }
                    if (!string.IsNullOrEmpty(step.uiPage))
                    {
                        var app = FindAnyObjectByType<HUSEscape.UI.ApplicationPanel>();
                        if (!app || app.Page != step.uiPage)
                        { Error("UI page expected " + step.uiPage + ", actual " + (app ? app.Page : "none")); yield break; }
                        Debug.Log("[V44.4 UI] Verified page " + app.Page);
                    }
                    if (plan.verifyProgress && !ValidateProgress(step)) { Error("Progress assertion failed: " + step.label); yield break; }
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-hus-v44-render-probe")>=0) V44RenderProbe.Sample(output,step.label);
                    if(traceMovement) RecordMovement(step.label);
                    if(traceMovement && step.label.StartsWith("Observe ", StringComparison.Ordinal)) RecordActors(step.label);
                }
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            if (gamepad != null) InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return new WaitForSecondsRealtime(.6f);
            review?.Dispose();
            File.WriteAllText(Path.Combine(output,"complete.txt"),frame.ToString());
            Application.Quit(0);
        }

        private static void RecordActors(string label)
        {
            foreach (var npc in FindObjectsByType<PatrolLocomotion>())
                if (npc.actor)
                    Debug.Log($"[V27 replay] {label} dog={npc.name} state={npc.actor.State} position={npc.actor.transform.position:F2} clip={npc.rig.GetCurrentAnimatorStateInfo(0).shortNameHash} ready={npc.rig.isInitialized}");
            foreach (var drone in FindObjectsByType<T3MechanicalPose>())
                if (drone.scanner && drone.scanner.mobile)
                    Debug.Log($"[V27 replay] {label} drone={drone.name} body={drone.movingBody.name} position={drone.transform.position:F2} rotor={drone.wheelsOrRotors[0].localEulerAngles.y:F1} jammed={drone.scanner.expansion.IsJammed(drone.transform.position)}");
            if (label.StartsWith("Observe Jackal", StringComparison.Ordinal))
            {
                var robot = FindAnyObjectByType<T3SecurityRobot>();
                if (robot && robot.body.activeInHierarchy)
                {
                    var contact = new List<string>();
                    foreach (var tyre in robot.body.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (!tyre.name.StartsWith("Wheel", StringComparison.Ordinal)) continue;
                        var bounds = tyre.bounds;
                        float floor = float.NaN;
                        foreach (var hit in Physics.RaycastAll(bounds.center + Vector3.up * .6f, Vector3.down, 1.8f,
                                     ~0, QueryTriggerInteraction.Ignore))
                            if (hit.normal.y > .85f && !hit.collider.transform.IsChildOf(robot.transform) &&
                                (!float.IsFinite(floor) || hit.point.y > floor))
                                floor = hit.point.y;
                        contact.Add(FormattableString.Invariant(
                            $"{tyre.name}={bounds.min.y - floor:F3}m@{tyre.transform.localEulerAngles:F1}"));
                    }
                    Debug.Log($"[V30 Jackal] {label}: position={robot.transform.position:F3} tracking={robot.CanTrackPlayer} tyres={string.Join("; ", contact)}");
                }
            }
            if (label.StartsWith("Observe floor 3", StringComparison.Ordinal))
            {
                var expansion = FindAnyObjectByType<T3Expansion>();
                var robot = FindAnyObjectByType<T3SecurityRobot>();
                int lit = Array.FindAll(expansion.alertLights, light => light && light.isActiveAndEnabled).Length;
                Debug.Log($"[V27 replay] {label} alert={expansion.Alert} lights={lit} robotVisible={robot && robot.body.activeInHierarchy}");
            }
        }

        private IEnumerator ClickButton(Button button)
        {
            var canvas = button.GetComponentInParent<Canvas>();
            var rect = (RectTransform)button.transform;
            var pt = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
            return Click(pt.x / Screen.width, 1f - pt.y / Screen.height);
        }

        private static Button FindButton(string text)
        {
            foreach (var button in FindObjectsByType<Button>())
            {
                var caption = button.GetComponentInChildren<Text>();
                if (button.isActiveAndEnabled && button.interactable && caption && caption.text.Contains(text))
                    return button;
            }
            return null;
        }

        private static bool PlaceAtLandmark(string name, Vector3 offset)
        {
            var entry = FindAnyObjectByType<JourneySceneEntry>();
            var target = GameObject.Find(name);
            if (!target)
                foreach (var discovery in FindObjectsByType<OfficeDiscovery>())
                    if (discovery.fact == name) { target = discovery.gameObject; break; }
            if (!entry || !entry.player || !target || target.scene != entry.gameObject.scene) return false;
            Transform actor = entry.player.transform;
            Vector3 at = target.transform.position + offset;
            entry.player.enabled = false;
            actor.position = at;
            entry.player.enabled = true;
            Physics.SyncTransforms();
            return true;
        }

        private static bool ValidateProgress(Step step)
        {
            if (step.midnightEvent < 0 && string.IsNullOrEmpty(step.vehicleCover) && step.cinematic < 0 && step.introStage < 0 && step.t3Stage < 0 && !step.mustCrossBridge && step.campusIndex < 0 && string.IsNullOrEmpty(step.fact) && string.IsNullOrEmpty(step.objective) &&
                string.IsNullOrEmpty(step.outcome)) return true;
            var entry = FindAnyObjectByType<JourneySceneEntry>();
            if (!entry || !entry.quests || entry.Session == null) return false;
            if (step.midnightEvent>=0)
            {
                var expansion=entry.Gadgets;
                bool restored=expansion && expansion.HasMidnightEvent(step.midnightEvent);
                Debug.Log($"[V33 replay] {step.label}: event {step.midnightEvent} recorded={restored}.");
                if (!restored) return false;
            }
            if (!string.IsNullOrEmpty(step.vehicleCover))
            {
                var cover=GameObject.Find(step.vehicleCover);
                var box=cover?cover.GetComponent<BoxCollider>():null;
                if (!box) return false;
                Vector3 eye=box.bounds.center;
                Vector3 across=box.transform.right*(box.size.x*.5f+.8f);
                bool blocks=Physics.Linecast(eye-across,eye+across,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider==box;
                Debug.Log($"[V33 replay] Vehicle cover {step.vehicleCover}: eye-height line occluded={blocks}.");
                if (!blocks) return false;
            }
            if (step.cinematic >= 0)
            {
                bool playing=entry.Session.T3 && entry.Session.T3.prologue &&
                    entry.Session.T3.prologue.cinematic && entry.Session.T3.prologue.cinematic.Playing;
                Debug.Log($"[V32 replay] {step.label}: cinematic={playing} gate={entry.Gate.IsBlocked}.");
                if ((step.cinematic == 1) != playing || (step.cinematic == 1) != entry.Gate.IsBlocked) return false;
            }
            if (step.introStage >= 0 && (!entry.Session.T3 || entry.Session.T3.Intro != step.introStage))
            {
                Debug.LogError($"[V31 replay] {step.label}: expected intro {step.introStage}, actual {entry.Session.T3?.Intro}.");
                return false;
            }
            if (step.t3Stage >= 0 && (!entry.Session.T3 || entry.Session.T3.Stage != step.t3Stage))
            {
                Debug.LogError($"[V31 replay] {step.label}: expected T3 stage {step.t3Stage}, actual {entry.Session.T3?.Stage}.");
                return false;
            }
            if (step.mustCrossBridge)
            {
                var position = entry.player.transform.position;
                Debug.Log($"[V31 replay] {step.label}: bridge exit {position}, grounded={entry.player.isGrounded}");
                if (position.x <= -30.85f || position.y <= 11.7f || !entry.player.isGrounded) return false;
            }
            var quests = entry.quests;
            string shown = entry.ui.Presentation.Objective;
            Debug.Log($"[V19 route] {step.label}: scene={entry.gameObject.scene.name} campus={quests.CampusIndex} office={quests.OfficeIndex} outcome={entry.Session.Outcome} objective={shown}");
            return (step.campusIndex < 0 || step.campusIndex == quests.CampusIndex) &&
                (string.IsNullOrEmpty(step.fact) || quests.HasObserved(step.fact)) &&
                (string.IsNullOrEmpty(step.outcome) || entry.Session.Outcome.ToString() == step.outcome) &&
                (string.IsNullOrEmpty(step.objective) || shown.Contains(step.objective));
        }

        private static void RecordMovement(string label)
        {
            var actor=FindAnyObjectByType<PlayerController>();
            var camera=Camera.main;
            if(!actor || !camera || !actor.TryGetComponent<CharacterController>(out var capsule))return;
            var rig=actor.GetComponentInChildren<Animator>();
            var motion=actor.GetComponentInChildren<PlayerMotionPresentation>();
            Vector3 p=actor.transform.position;
            bool blocked=Array.Exists(Physics.OverlapSphere(camera.transform.position,.09f,~0,QueryTriggerInteraction.Ignore),
                c=>c && !c.transform.IsChildOf(actor.transform) && !c.transform.IsChildOf(camera.transform));
            var state=rig.GetCurrentAnimatorStateInfo(0);
            float left=float.NaN,right=float.NaN,stagger=float.NaN;
            if(actor.TryGetComponent<SprintBudget>(out var budget) && (budget.Gliding || budget.Landing) && motion && motion.TryGetAuthoredRideDeck(out var deck,out var rotation))
            {
                var normal=rotation*Vector3.up;
                var l=rig.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                var r=rig.GetBoneTransform(HumanBodyBones.RightFoot).position;
                left=Vector3.Dot(l-deck,normal)-rig.leftFeetBottomHeight+.0025f;
                right=Vector3.Dot(r-deck,normal)-rig.rightFeetBottomHeight+.0025f;
                stagger=Mathf.Abs(Vector3.Dot(l-r,rotation*Vector3.forward));
            }
            string contacts="";
            if(actor.IsCrawling)
            {
                Vector3 offset=Vector3.up*Mathf.Max(0,capsule.height*.5f-capsule.radius);
                Vector3 center=capsule.bounds.center;
                contacts=string.Join(",",Array.ConvertAll(Array.FindAll(Physics.CapsuleCastAll(center-offset,center+offset,
                    capsule.radius,actor.transform.forward,.95f,~0,QueryTriggerInteraction.Ignore),
                    hit=>hit.collider&&!hit.collider.transform.IsChildOf(actor.transform)),hit=>hit.collider.name+"@"+hit.distance.ToString("F2")));
            }
            Debug.Log(FormattableString.Invariant(
                $"[HUS V15 replay] {label} pos={p.x:F2},{p.y:F2},{p.z:F2} crouch={actor.IsCrouching} crawl={actor.IsCrawling} height={capsule.height:F2} cameraOverlap={blocked} crouchClip={state.IsName("Base Layer."+PlayerMotionPresentation.PolishedCrouchState)} rootMotion={rig.applyRootMotion} soles={left:F3},{right:F3} stagger={stagger:F3} ccBottom={capsule.bounds.min.y:F2} ccTop={capsule.bounds.max.y:F2} move={actor.ReplayMove} collision={actor.ReplayCollision} ahead={contacts} hit={actor.ReplayCrawlHit}"));
        }

        private static void CaptureGameplayCamera(string path)
        {
            var camera=Camera.main;
            if (!camera) return;
            var buffer=RenderTexture.GetTemporary(960,540,24);
            var target=camera.targetTexture;
            var active=RenderTexture.active;
            var pixels=new Texture2D(960,540,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=buffer;
                camera.Render();
                RenderTexture.active=buffer;
                pixels.ReadPixels(new Rect(0,0,960,540),0,0);
                pixels.Apply();
                File.WriteAllBytes(path,pixels.EncodeToJPG(85));
            }
            finally
            {
                camera.targetTexture=target;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(buffer);
                Destroy(pixels);
            }
        }

        private static void ApplyIsolation(string mode)
        {
            var actor=FindAnyObjectByType<PlayerController>();
            if(!actor)return;
            var motion=actor.GetComponentInChildren<PlayerMotionPresentation>();
            var hands=actor.GetComponentInChildren<PlayerHeldItem>();
            var rig=actor.GetComponentInChildren<RigBuilder>();
            if(motion)
            {
                motion.MuteCarryForReview=mode=="carry";
                motion.MuteMotionIKForReview=mode=="motion";
            }
            if(hands)hands.MuteContactForReview=mode=="hand";
            if(rig&&rig.enabled!=(mode!="rig"))rig.enabled=mode!="rig";
            Debug.Log($"[HUS isolated] {mode} carry={motion!=null} contact={hands!=null} rig={rig!=null}");
        }

        private IEnumerator Click(float x,float y)
        {
            var point=new Vector2(Screen.width*x,Screen.height*(1-y));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
            yield return new WaitForSecondsRealtime(.14f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
            yield return new WaitForSecondsRealtime(.12f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
        }

        private static Key ParseKey(string value) => Enum.TryParse(value,true,out Key key)?key:Key.None;

        private void Error(string message)
        {
            File.WriteAllText(Path.Combine(output,"failed.txt"),message);
            Debug.LogError("[HUS capture] "+message);
            Application.Quit(7);
        }
    }
}
#endif
