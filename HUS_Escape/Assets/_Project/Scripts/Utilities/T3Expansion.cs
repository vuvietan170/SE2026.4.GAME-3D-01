using System;
using System.IO;
using HUSEscape.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HUSEscape.World
{
    [Serializable]
    public sealed class T3Progress
    {
        public int stage;
        public int floor = 1;
        public int collected;
        public int[] charges = new int[5];
        public float stamina = 100;
        public int difficulty, seed, batteryUnits, spares, caches, escapeMs, intro, midnightEvents;
        public int storyEvidence, storyBeats, storyCaptures;
        public float storySeconds;
        public int securityFlags, laserPass;

        public void Validate(bool labCompleted, bool outside)
        {
            if (laserPass < 0 || laserPass > SecurityRoute.BeamMask || securityFlags < 0 || securityFlags > (SecurityRoute.CampusFix ? 63 : SecurityRoute.Survival ? 31 : 7) || storyEvidence < 0 || storyEvidence > MidnightCase.CompleteEvidence || storyBeats < 0 || storyBeats > MidnightCase.Last ||
                storyCaptures < 0 || storyCaptures > 1000000 || !float.IsFinite(storySeconds) || storySeconds < 0 || storySeconds > 31536000 ||
                midnightEvents < 0 || midnightEvents > 255 || intro < 0 || intro > 6 || IntroActive && (stage != 0 || labCompleted || outside) || difficulty < 0 || difficulty > 2 || batteryUnits < 0 || batteryUnits > 10000 || spares < 0 || spares > 5 || caches < 0 || caches > 63 || escapeMs < 0 || escapeMs > 900000 || stage < 0 || stage > 6 || floor < 1 || floor > 3 || collected < 0 || collected > 31 ||
                !float.IsFinite(stamina) || stamina < 0 || stamina > 100 || charges == null || charges.Length != 5 ||
                !SecurityRoute.Active && (stage > 0 && !labCompleted || floor > 1 && stage < 1 || floor > 2 && stage < 4) ||
                outside && stage != 6)
                throw new InvalidDataException("Tiến trình T3 V2 không hợp lệ.");
            for (int i = 0; i < charges.Length; i++)
                if (charges[i] < 0 || charges[i] > ((collected & 1 << i) == 0 ? 0 : 2))
                    throw new InvalidDataException("Số lượt vật phẩm V2 không hợp lệ.");
        }

        public bool IntroActive => intro > 0 && intro < 6;

        public T3Progress Copy()
        {
            return new T3Progress { stage = stage, floor = floor, collected = collected, charges = (int[])charges.Clone(), stamina = stamina, difficulty=difficulty, seed=seed, batteryUnits=batteryUnits, spares=spares, caches=caches, escapeMs=escapeMs, intro=intro, midnightEvents=midnightEvents,
                storyEvidence=storyEvidence, storyBeats=storyBeats, storyCaptures=storyCaptures, storySeconds=storySeconds, securityFlags=securityFlags, laserPass=laserPass };
        }
    }

    /// <summary>Scene-authored T3 progression. Journey owns persistence and failure.</summary>
    public sealed class T3Expansion : MonoBehaviour
    {
        public JourneySceneEntry entry;
        public SprintBudget budget;
        public Transform[] checkpoints;
        public GameObject floor2Gate, floor3Gate, sequenceGate;
        public AudioClip interactCue, alarmCue, faultCue, droneCue;
        public Light[] alertLights;
        public GameObject[] gadgetModels;
        public Renderer cloakIndicator;
        public T3GadgetEffects gadgetEffects;
        public AudioClip sirenCue;
        public T3Exploration exploration;
        public MidnightPrologue prologue;
        public int Intro => progress.intro;
        internal bool SecurityFlag(int flag) => (progress.securityFlags & flag) != 0;
        internal void MarkSecurity(int flag) => progress.securityFlags |= flag;
        internal void ReadSecurityEvidence(int flag,Vector3 position)
        {
            if ((progress.storyEvidence & flag) != 0) return;
            progress.storyEvidence |= flag;
            entry.ui.InvalidateJournal();
            if (flag == 1)
            {
                var knockClip=Resources.Load<AudioClip>("V40Audio/PuzzleKnock");
                if (knockClip) AudioSource.PlayClipAtPoint(knockClip,position,.68f);
                foreach(var guard in entry.guards)
                    if (guard && (guard.transform.position-position).sqrMagnitude<100)
                        guard.ReceiveAlarm(position);
            }
            else
            {
                announceOnExit=true;
                securityNotePosition=position;
            }
        }
        private Transform securityRetryAnchor;
        internal bool BeamsPowered => progress.stage == 2 || SecurityRoute.Survival && Alert && progress.laserPass != SecurityRoute.BeamMask;
        internal void RecordBeamPass(int index, bool descendingX = true)
        {
            if (index < 0 || index >= SecurityRoute.BeamCount) return;
            if (SecurityRoute.Survival && Alert)
            {
                if (descendingX) return;
                int reverse = SecurityRoute.BeamCount - 1 - index;
                int passed = (1 << reverse) - 1;
                if ((progress.laserPass & passed) == passed) progress.laserPass |= 1 << reverse;
                return;
            }
            if (progress.stage != 2 || !descendingX) return;
            int prior=(1<<index)-1;
            if ((progress.laserPass & prior)!=prior) return;
            progress.laserPass |= 1<<index;
            if (progress.laserPass != SecurityRoute.BeamMask) return;
            progress.stage=4;
            Refresh();
            Note("Đã qua khu laser. Lối lên kho an ninh đã mở.",true);
        }
        private bool announceOnExit;
        private Vector3 securityNotePosition;
        internal int StoryEvidence => progress.storyEvidence;
        internal int StoryCaptures => progress.storyCaptures;
        internal float StorySeconds => progress.storySeconds;
        internal void TickStory(float dt) => progress.storySeconds = Mathf.Min(31536000, progress.storySeconds + dt);
        internal void CountStoryCapture() => progress.storyCaptures = Mathf.Min(1000000, progress.storyCaptures + 1);
        internal bool HasStoryBeat(int beat) => (progress.storyBeats & beat) != 0;
        internal void RememberStoryBeat(int beat) => progress.storyBeats |= beat;
        private string StoryNote(T3Station station)
        {
            int evidence = station.label switch
            {
                "Sổ trực T3" => MidnightCase.DutyLog,
                "Ghi chú kho bảo trì" => MidnightCase.WarehouseNote,
                _ => 0
            };
            if (evidence == 0) return station.body;
            if ((progress.storyEvidence & evidence) == 0)
                Debug.Log("[V44.7 story] Evidence read: " + station.label);
            progress.storyEvidence |= evidence;
            return station.body + "\n\n" + (evidence == MidnightCase.DutyLog ? MidnightCase.DutyText : MidnightCase.WarehouseText);
        }
        public bool InPrologue => !portable && progress.IntroActive && prologue;
        public void SetIntro(int value) => progress.intro = value;
        private float nextMidnightEvent;
        public bool HasMidnightEvent(int index) => index is >= 0 and < 8 && (progress.midnightEvents & 1 << index) != 0;
        public bool TryStartMidnightEvent(int index)
        {
            if (index is < 0 or > 7 || HasMidnightEvent(index) || Time.time < nextMidnightEvent) return false;
            progress.midnightEvents |= 1 << index;
            nextMidnightEvent=Time.time+8f;
            return true;
        }
        public GameObject escapeShortcut;
        public int Seed => progress.seed;
        private float remaining;
        public int Difficulty => progress.difficulty;
        public float EscapeRemaining => remaining;
        public float FlightRemaining => glide;

        private static readonly string[] GadgetNames = { "Áo tàng hình", "Thảm bay", "Thiết bị phá sóng", "Lon rỗng", "Nước tăng lực" };
        private static readonly string[] GadgetDescriptions = {
            "Ẩn khỏi tầm nhìn trong 8 giây",
            "15 giây • WASD lái, Space lên, Ctrl xuống, Shift tăng tốc",
            "Nhiễu drone và camera trong bán kính 9 m",
            "Ném lon để đánh lạc hướng",
            "Hồi tối đa 55 thể lực"
        };
        private T3Progress progress = new T3Progress();
        private T3Progress checkpoint;
        private int selected = 3;
        private int sequence;
        private float cloak, glide, jam, feedbackUntil, cooldown;
        private Vector3 jamOrigin;
        private PlayerHeldItem held;
        public PlayerMotionPresentation Motion { get; private set; }
        private T3SecurityRobot securityRobot;
        private bool portable;
        private double traceStart;
        private int traceSecond;
        private static readonly bool trace = Array.IndexOf(Environment.GetCommandLineArgs(), "-hus-flight-trace") >= 0;
        private float battery;
        public int Battery => Mathf.CeilToInt(battery);
        public int Spares => progress.spares;
        public bool LampOn => held && held.LampRequested;
        private string feedback;
        private AudioSource effects;
        private AudioSource alarm, siren;
        private T3Station[] stations;
        private GUIStyle label, title;

        public bool ReadyToLeave => progress.stage == 6 && (!SecurityRoute.Survival || portable || progress.laserPass == SecurityRoute.BeamMask);
        public bool CamerasOffline => progress.stage >= 2;
        public bool Alert => !portable && progress.stage == 6;
        public int Stage => progress.stage;
        internal int Floor => progress.floor;
        internal int EncounterSeed => progress.seed;
        internal string ServiceNoteTitle { get; private set; }
        internal string ServiceNote { get; private set; }
        public static readonly string[] Milestones =
        {
            "Lấy thẻ an ninh và mở thang bộ", "Cách ly camera tầng 2",
            "Đồng bộ ba máy trong phòng server", "Cấp quyền vào tầng 3",
            "Gạt cầu dao khu kỹ thuật", "Trích xuất dữ liệu và mở lối thoát T3"
        };
        public bool AllowsInput => entry && entry.Session && !entry.Session.IsLoading &&
            entry.Session.Outcome == JourneyOutcome.Playing && !entry.Gate.IsBlocked && Time.deltaTime > 0;

        public string Objective => InPrologue ? prologue.Objective : SecurityRoute.Active ? SecurityRoute.Objective(entry) : progress.stage switch
        {
            0 => entry.quests.IsComplete ? "Lấy thẻ an ninh ở sảnh thoát rồi lên tầng 2." : entry.quests.CurrentObjective,
            1 => "Tầng 2 • Cắt nguồn camera tại phòng trực.",
            2 => "Tầng 2 • Đọc phiếu bảo trì và khôi phục thứ tự server.",
            3 => "Tầng 2 • Mở cửa thang lên tầng 3 tại terminal bàn giao.",
            4 => "Tầng 3 • Gạt cầu dao kỹ thuật để mở lối tới kho dữ liệu.",
            5 => "Tầng 3 • Xác nhận dữ liệu tại kho sau hành lang kỹ thuật.",
            _ => "RỜI T3 • Mang USB theo lối kỹ thuật xuống cửa sảnh."
        };

        private void Awake()
        {
            if (!entry) return; // Journey binds scene-local gadgets in Campus and Office.
            InitializeAudio();
            Restore(null);
        }

        private void InitializeAudio()
        {
            stations = GetComponentsInChildren<T3Station>(true);
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.volume = .55f;
            alarm = gameObject.AddComponent<AudioSource>();
            alarm.playOnAwake = false;
            alarm.loop = true;
            alarm.clip = alarmCue;
            alarm.volume = .24f;
            if (sirenCue)
            {
                siren = gameObject.AddComponent<AudioSource>();
                siren.playOnAwake = false;
                siren.loop = true;
                siren.clip = sirenCue;
                siren.volume = .14f;
            }
        }

        internal void BindPlayer()
        {
            var actor = entry.player;
            if (!budget && !actor.TryGetComponent(out budget)) budget = actor.gameObject.AddComponent<SprintBudget>();
            var animator = actor.GetComponentInChildren<Animator>();
            if (animator)
            {
                if (!animator.TryGetComponent(out held)) held = animator.gameObject.AddComponent<PlayerHeldItem>();
                held.Bind(actor, budget);
                Motion = animator.GetComponent<PlayerMotionPresentation>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            if (!portable) securityRobot = GetComponentInChildren<T3SecurityRobot>(true);
            budget.FlightBounds = entry.isCampus ? Rect.MinMaxRect(-27.5f, .4f, 27.5f, 67.55f) :
                entry.isTrainingOffice ? Rect.MinMaxRect(-7.5f, .4f, 7.5f, 23.6f) : null;
        }

        internal void BindPortable(JourneySceneEntry area, T3Progress data)
        {
            portable = true;
            entry = area;
            if (!effects) InitializeAudio();
            if (!gadgetEffects)
            {
                var prefab = Resources.Load<GameObject>("T3GadgetVisuals");
                if (prefab)
                {
                    gadgetEffects = Instantiate(prefab, transform).GetComponent<T3GadgetEffects>();
                    gadgetEffects.expansion = this;
                    interactCue = gadgetEffects.power;
                }
            }
            BindPlayer();
            if (!exploration) exploration = ReleaseCover.Create(this);
            Restore(data);
        }

        public T3Progress Capture()
        {
            var data = progress.Copy();
            if (SecurityRoute.NewCharacter && entry && entry.inventory && entry.inventory.HasItem("Key_A102"))
                data.storyEvidence |= MidnightCase.DutyLog;
            data.stamina = budget.Amount;
            data.escapeMs = SecurityRoute.Active ? Mathf.RoundToInt(remaining*1000) : 0;
            data.batteryUnits = Mathf.Clamp(Mathf.RoundToInt(battery*100),0,10000);
            if(exploration)exploration.Capture(data);
            return data;
        }

        public void Restore(T3Progress data, bool preserveRetryCheckpoint = false)
        {
            nextMidnightEvent=Time.time+2f;
            announceOnExit=false;
            progress = data?.Copy() ?? new T3Progress
            {
                seed=UnityEngine.Random.Range(1,int.MaxValue), difficulty=EscapeDifficulty.Preferred,batteryUnits=10000
            };
            if (progress.seed==0)
            {
                progress.seed=UnityEngine.Random.Range(1,int.MaxValue);
                progress.batteryUnits=10000;
            }
            remaining = SecurityRoute.Active && !portable ? progress.escapeMs*.001f : 0;
            progress.collected &= ~7;
            for (int slot = 0; slot < 3; slot++) progress.charges[slot] = 0;
            if (!preserveRetryCheckpoint) checkpoint = null;
            sequence = 0;
            cloak = glide = jam = 0;
            cooldown = 0;
            battery = progress.batteryUnits * .01f;
            budget.Difficulty=progress.difficulty;
            budget.Restore(progress.stamina);
            if (!preserveRetryCheckpoint) { ServiceNoteTitle=null; ServiceNote=null; }
            if (held) held.ResetProps();
            if (gadgetEffects) gadgetEffects.ResetPresentation();
            if(exploration)exploration.Restore(progress);
            if(prologue)prologue.Restore();
            Refresh();
        }

        public T3Progress RetryState(out Transform anchor)
        {
            var state=Capture();
            if (SecurityRoute.Active && state.stage==6)
            {
                state.stage=4; state.escapeMs=0; state.stamina=Mathf.Max(state.stamina,64);
                anchor=GetSecurityRetryAnchor();
                return state;
            }
            int currentFloor=entry.player.transform.position.y>10.75f ? 3 :
                entry.player.transform.position.y>5.3f ? 2 : 1;
            int reached=Mathf.Clamp(state.floor,1,3);
            // While escaping, use the floor already reached on the way down.
            int targetFloor=state.stage==6 ? Mathf.Min(currentFloor,reached) :
                Mathf.Min(reached,checkpoint?.floor ?? reached);
            anchor=checkpoints!=null && targetFloor<=checkpoints.Length ? checkpoints[targetFloor-1] : null;
            if (!anchor) anchor=entry.spawn;
            state.stamina=Mathf.Max(state.stamina,42f);
            return state;
        }

        private Transform GetSecurityRetryAnchor()
        {
            if (securityRetryAnchor) return securityRetryAnchor;
            if (stations != null)
                foreach(var station in stations)
                {
                    if (!station || station.role != T3Station.Role.Archive) continue;
                    securityRetryAnchor=new GameObject("Điểm thử lại trước tủ chìa khóa").transform;
                    securityRetryAnchor.SetParent(transform,true);
                    securityRetryAnchor.position=station.transform.position + new Vector3(0,-.12f,-1.12f);
                    securityRetryAnchor.rotation=Quaternion.identity;
                    return securityRetryAnchor;
                }
            return checkpoints!=null && checkpoints.Length>=3 ? checkpoints[2] : entry.spawn;
        }

        public void ReachFloor(int floor)
        {
            if (SecurityRoute.Active)
            {
                if (!SecurityRoute.Revised && floor==3 && progress.stage==2)
                {
                    progress.stage=4;
                    Note("Đã vượt khu laser. Tìm chìa cửa sân trong kho an ninh.",true);
                }
                if (floor <= 2 || progress.stage>=4) progress.floor=Mathf.Max(progress.floor,floor);
                return;
            }
            if (progress.floor >= floor || floor == 2 && progress.stage < 1 || floor == 3 && progress.stage < 4) return;
            progress.floor = floor;
            checkpoint = Capture();
        }

        public bool IsJammed(Vector3 point) => false;

        public void Fail(string message)
        {
            if (!AllowsInput) return;
            Play(faultCue);
            ClearActiveEffects();
            entry.Session.ReportT3Failure(this, message);
        }

        internal void ClearActiveEffects()
        {
            budget.Cloaked = budget.Gliding = budget.Landing = budget.CrawlAvailable = budget.CrawlRequired = false;
            cloak = glide = jam = 0;
            if (held) held.ResetProps();
            if (gadgetEffects) gadgetEffects.ResetPresentation();
            if (exploration) exploration.Leave();
        }

        public void AddBattery() => progress.spares = Mathf.Min(5, progress.spares + 1);

        internal void Refresh()
        {
            if (portable) return;
            if (floor2Gate) floor2Gate.SetActive(!SecurityRoute.Active && progress.stage < 1);
            if (stations != null)
                foreach (var station in stations)
                    if (station.role == T3Station.Role.Card) station.gameObject.SetActive(!SecurityRoute.Active && progress.stage == 0);
            if (floor3Gate) floor3Gate.SetActive(!SecurityRoute.Active && progress.stage < 4);
            if (sequenceGate) sequenceGate.SetActive(!SecurityRoute.Active && progress.stage < 5);
            for (int i = 0; i < gadgetModels.Length; i++) gadgetModels[i].SetActive(i >= 3 && (progress.collected & 1 << i) == 0);
            foreach (var light in alertLights) light.enabled = Alert;
            if (escapeShortcut) escapeShortcut.SetActive(SecurityRoute.Survival ? false : SecurityRoute.Active || !Alert);
            if (SecurityRoute.Revised) GetComponent<SecurityPassage>()?.SetAccess(progress.stage>=4);
        }

        private void Play(AudioClip clip)
        {
            if (clip) effects.PlayOneShot(clip);
        }

        private void Note(string result, bool accepted)
        {
            feedback = result;
            feedbackUntil = Time.unscaledTime + 3;
            entry?.ui?.Presentation?.ShowToast(result);
            Play(accepted ? interactCue : faultCue);
        }

        private void Update()
        {
            if (!entry || !alarm) return;
            if (Alert && AllowsInput && !alarm.isPlaying) alarm.Play();
            if ((!Alert || !AllowsInput) && alarm.isPlaying) alarm.Stop();
            if (siren)
            {
                if (Alert && AllowsInput && !siren.isPlaying) siren.Play();
                else if ((!Alert || !AllowsInput) && siren.isPlaying) siren.Stop();
            }
            if (!AllowsInput || InPrologue) return;
            if (SecurityRoute.NewCharacter && entry.inventory && entry.inventory.HasItem("Key_A102") &&
                (progress.storyEvidence & MidnightCase.DutyLog) == 0)
            {
                // The cabinet packet is collected together with the A102 key.
                ReadSecurityEvidence(MidnightCase.DutyLog, entry.player.transform.position);
                entry.ui.StoryNotice("Đã lấy chìa A102 và biên bản an ninh trong tủ.");
            }
            if (announceOnExit && (entry.player.transform.position-securityNotePosition).sqrMagnitude>25f)
            {
                announceOnExit=false;
                Play(faultCue);
                entry.ui.StoryNotice("LOA AN NINH · Phát hiện chuyển động ngoài lịch trực.");
            }
            if (SecurityRoute.Active && Alert)
            {
                remaining=Mathf.Max(0,remaining-Time.deltaTime);
                if (remaining<=0) { Fail("Đã hết giờ. Cửa thoát T3 vừa bị khóa hoàn toàn."); return; }
            }
            if (Motion)
            {
                bool seen = securityRobot && securityRobot.CanTrackPlayer;
                foreach (var guard in entry.guards)
                    if (guard && guard.HasLineOfSight &&
                        (guard.IsInvestigating || guard.IsPursuing))
                    { seen = true; break; }
                Motion.SetThreat(seen);
            }
            if (exploration)
            {
                budget.CrawlAvailable=exploration.NeedsCrawl(entry.player);
            }
            float dt = Time.deltaTime;
            cooldown = Mathf.Max(0, cooldown - dt);
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit4Key.wasPressedThisFrame) selected = 3;
                if (keyboard.digit5Key.wasPressedThisFrame) selected = 4;
                if (keyboard.gKey.wasPressedThisFrame) ActivateGadget();
                if (held && keyboard.tKey.wasPressedThisFrame && !budget.Hidden && !budget.HidingTransition)
                {
                    if (battery > 0)
                    {
                        held.LampRequested = !held.LampRequested;
                        Play(exploration ? exploration.switchCue : interactCue);
                    }
                    else Note("Đèn pin hết điện. Nhấn R nếu có pin dự phòng.", false);
                }
                if (keyboard.rKey.wasPressedThisFrame && progress.spares>0 && battery<96)
                {
                    if (!held || !held.HasBatteryGesture) CompleteBatteryReplacement();
                    else if (budget.Hidden || budget.HidingTransition || !held.TryReplaceBattery(CompleteBatteryReplacement))
                        Note("Chưa rảnh tay để thay pin.", false);
                }
            }

            if (held && held.IsLighting)
            {
                battery = Mathf.Max(0,battery-dt*EscapeDifficulty.LampDrain(Difficulty));
                if (battery <= 0) held.LampRequested = false;
            }
            if(portable || budget.Hidden || budget.HidingTransition || budget.Gliding || budget.Landing || budget.HandlingItem) return;
            T3Station nearest = null;
            float best = 2f;
            foreach (var station in stations)
            {
                if (!station.isActiveAndEnabled || !station.Available(this)) continue;
                float distance = Vector3.Distance(station.transform.position, entry.player.bounds.center);
                if (distance >= best || Physics.Linecast(entry.player.bounds.center, station.transform.position,
                    out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !hit.transform.IsChildOf(entry.player.transform) && !hit.transform.IsChildOf(station.transform)) continue;
                nearest = station;
                best = distance;
            }
            if (!nearest) return;
            UIInteractionPrompt.Show(nearest, (nearest.Pickup ? "F — " : "E — ") + nearest.label, entry.ui.Presentation, entry.player.transform);
            if (entry.Gate.PlayerPressed(nearest.Pickup ? "Pickup" : "Interact"))
                OperateStation(nearest);
        }

        private bool CompleteBatteryReplacement()
        {
            if (!AllowsInput || progress.spares <= 0 || battery >= 96f) return false;
            progress.spares--;
            battery = 100f;
            Play(exploration ? exploration.switchCue : interactCue);
            Note("Đã thay pin đèn.", true);
            return true;
        }

        private void OperateStation(T3Station station)
        {
            if (held && (station.role is T3Station.Role.Cameras or T3Station.Role.ServerButton or
                T3Station.Role.StairTerminal or T3Station.Role.Breaker or T3Station.Role.Archive) &&
                held.TryReachControl(station.transform.position, () =>
                {
                    if (!AllowsInput || !station || !station.isActiveAndEnabled || !station.Available(this)) return false;
                    Interact(station);
                    return true;
                })) return;
            Interact(station);
        }

        private void ActivateGadget()
        {
            if (progress.charges[selected] <= 0) { Note("Vật phẩm đã hết lượt.", false); return; }
            if (cooldown > 0 || budget.HandlingItem) { Note("Hãy chờ thao tác hiện tại hoàn tất.", false); return; }
            if (budget.Hidden || budget.HidingTransition) { Note("Hãy rời chỗ nấp trước khi dùng vật phẩm.", false); return; }
            int slot = selected;
            if (slot == 4 && budget.Amount >= 99) { Note("Thể lực đang đầy.", false); return; }
            HeldProp item = slot == 3 ? HeldProp.Decoy : HeldProp.Can;
            if (!held || !held.Perform(item, slot == 4 ? 1.12f : .82f, slot == 4 ? .61f : .44f,
                hand => CompleteGadget(slot, hand)))
                Note("Chưa rảnh tay để dùng vật phẩm.", false);
        }

        private bool CompleteGadget(int slot, Vector3 hand)
        {
            if (!AllowsInput || progress.charges[slot] <= 0) return false;
            switch (slot)
            {
                case 3:
                    Vector3 direction = entry.viewCamera
                        ? Vector3.ProjectOnPlane(entry.viewCamera.transform.forward, Vector3.up).normalized
                        : entry.player.transform.forward;
                    if (direction.sqrMagnitude < .1f) direction = entry.player.transform.forward;
                    if (!FindCanLanding(hand,direction,out Vector3 landing))
                    { Note("Không có điểm rơi an toàn cho mồi nhử.", false); return false; }
                    if (gadgetEffects && gadgetEffects.projectile) gadgetEffects.Throw(hand,landing);
                    else InvestigateDecoy(landing);
                    break;
                case 4:
                    if (!budget.Drink()) { Note("Thể lực đang đầy.", false); return false; }
                    if (gadgetEffects) gadgetEffects.Recover();
                    break;
            }
            Spend(slot);
            return true;
        }

        private readonly RaycastHit[] canPath = new RaycastHit[16];
        private bool FindCanLanding(Vector3 hand,Vector3 direction,out Vector3 landing)
        {
            landing=default;
            float limit=7f;
            int count=Physics.SphereCastNonAlloc(hand,.072f,direction,canPath,limit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count==canPath.Length)return false;
            for(int i=0;i<count;i++)
                if(!canPath[i].transform.IsChildOf(entry.player.transform))
                    limit=Mathf.Min(limit,canPath[i].distance-.22f);
            for(float distance=limit;distance>=.8f;distance-=.48f)
            {
                Vector3 point=hand+direction*distance;
                count=Physics.RaycastNonAlloc(point,Vector3.down,canPath,3f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float closest=float.PositiveInfinity;
                for(int i=0;i<count;i++)
                {
                    var hit=canPath[i];
                    if (hit.transform.IsChildOf(entry.player.transform) || hit.normal.y<.64f ||
                        Mathf.Abs(hit.point.y-entry.player.bounds.min.y)>1.2f || hit.distance>=closest)continue;
                    closest=hit.distance;
                    landing=hit.point;
                }
                if(float.IsFinite(closest))return true;
            }
            return false;
        }

        private void Spend(int slot)
        {
            progress.charges[slot]--;
            cooldown = 1.25f;
            if (trace) Debug.Log($"[HUS gadget] scene={entry.gameObject.scene.name} slot={slot+1} remaining={progress.charges[slot]}");
            Note(GadgetNames[slot] + " đã kích hoạt.", true);
        }

        private void TraceFlight(string state)
        {
            if (!trace) return;
            var p = entry.player.transform.position;
            var v = entry.player.velocity;
            Debug.Log(FormattableString.Invariant(
                $"[HUS flight] {state} scene={entry.gameObject.scene.name} elapsed={Time.realtimeSinceStartupAsDouble-traceStart:F3} remaining={glide:F3} x={p.x:F2} y={p.y:F2} z={p.z:F2} speed={new Vector2(v.x,v.z).magnitude:F2} boost={budget.FlightBoost} collision={budget.FlightCollision}"));
        }

        public void Feedback(string message) => Note(message,true);

        public void AddSupply(int slot,int amount)
        {
            if(slot < 3 || slot >= progress.charges.Length) return;
            progress.collected |= 1 << slot;
            int held=progress.charges[slot];
            progress.charges[slot]=Mathf.Max(held,Mathf.Min(EscapeDifficulty.SupplyCapacity(Difficulty),held+amount));
            Refresh();
            Note("Tìm thấy " + GadgetNames[slot] + ".",true);
        }

        public void InvestigateDecoy(Vector3 point)
        {
            if(exploration){exploration.Noise(point,13,true);return;}
            foreach (var guard in entry.guards)
                if (guard && guard.isActiveAndEnabled) guard.HearImpact(point,13,true);
        }

        private void LateUpdate()
        {
            PresentEquipment();
            if (gadgetEffects && budget) gadgetEffects.Sync(budget.Cloaked, budget.Gliding || budget.Landing);
        }

        private void Interact(T3Station station)
        {
            if (station.role is T3Station.Role.Cameras or T3Station.Role.Breaker or T3Station.Role.ServerButton or T3Station.Role.Archive)
                exploration?.Noise(station.transform.position, 4.3f);
            switch (station.role)
            {
                case T3Station.Role.Card:
                    progress.stage = 1;
                    Note("Đã nhận thẻ. Cửa thang tầng 2 mở.", true);
                    break;
                case T3Station.Role.Gadget:
                    progress.collected |= 1 << station.index;
                    progress.charges[station.index] = Mathf.Max(progress.charges[station.index],
                        EscapeDifficulty.SupplyCapacity(Difficulty));
                    selected = station.index;
                    Note("Đã nhận " + GadgetNames[selected] + " • " + GadgetDescriptions[selected] + ".", true);
                    break;
                case T3Station.Role.Cameras:
                    progress.stage = 2;
                    progress.laserPass = 0;
                    Note("Đã cắt nguồn hệ thống camera.", true);
                    break;
                case T3Station.Role.ServerButton:
                    if (station.index != (sequence == 0 ? 2 : sequence == 1 ? 0 : 1))
                    { sequence = 0; Note("Thứ tự sai. Đèn server đã đặt lại.", false); return; }
                    sequence++;
                    if (sequence == 3) { progress.stage = 3; Note("Server đã đồng bộ.", true); }
                    else Note("Đã nhận " + sequence + "/3 tín hiệu.", true);
                    break;
                case T3Station.Role.StairTerminal:
                    progress.stage = 4;
                    Note("Đã mở cửa thang tầng 3.", true);
                    break;
                case T3Station.Role.Breaker:
                    progress.stage = 5;
                    Note("Đã mở đường tới kho dữ liệu.", true);
                    break;
                case T3Station.Role.Archive:
                    progress.stage = 6;
                    if (SecurityRoute.Active)
                    {
                        remaining=SecurityRoute.EscapeTime(Difficulty);
                        if (SecurityRoute.Survival) progress.laserPass = 0;
                        if (station.transform.Find("V45.1 Metal key") is Transform key && key) key.gameObject.SetActive(false);
                        Note("Đã lấy chìa cửa sân. Chạy xuống tầng 1 ngay!", true);
                        Refresh();
                        return;
                    }
                    checkpoint = Capture();
                    Note("Đã chép hồ sơ vào USB. Hãy quay về cửa sảnh.", true);
                    entry.ui.ShowInformation("NHẬT KÝ BẢO TRÌ • 2018",
                        "Camera LAB ngắt đúng 00:00. Cửa sảnh tự khóa khi bộ điều khiển nhận một phiên trực chưa kết thúc. Hồ sơ 18-07 vẫn để trống tên người xác nhận.\n\n" +
                        "USB giữ bản gốc. Có thể đọc thêm Sổ trực T3 và Ghi chú kho bảo trì trước khi rời tòa nhà. Đối chiếu dữ liệu tại Phòng Đào tạo.");
                    entry.Session.RequestStoryShot(MidnightCase.Archive, station.transform.position + Vector3.up * .35f);
                    break;
                default:
                    string note = StoryNote(station);
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        ServiceNoteTitle=station.label;
                        ServiceNote=note;
                        entry.ui.InvalidateJournal();
                    }
                    entry.ui.ShowInformation(station.label, note);
                    return;
            }
            Refresh();
        }

        private void PresentEquipment()
        {
            var view = entry && entry.ui ? entry.ui.Presentation : null;
            if (!view || !entry.Session || entry.Gate.IsBlocked || InPrologue) return;
            int slot = selected >= 3 && selected < GadgetNames.Length ? selected : -1;
            var icon = slot >= 0 && gadgetEffects && gadgetEffects.icons.Length > slot ? gadgetEffects.icons[slot] : null;
            view.SetEquipment(budget.Amount, budget.Sprinting, exploration && exploration.IsHidden, budget.HoldingBreath,
                Battery, Spares, slot < 0 ? "" : GadgetNames[slot], slot < 0 ? 0 : progress.charges[slot], slot + 1,
                icon, exploration ? exploration.Heartbeat : 0);
            if (exploration && !string.IsNullOrEmpty(exploration.Prompt))
                view.OfferPrompt(exploration, exploration.Prompt, 1.5f);
        }

        private void OnGUI()
        {
            if (!entry || !entry.Session || entry.Gate.IsBlocked || InPrologue || (entry.ui && entry.ui.Presentation)) return;
            label ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 17 };
            title ??= new GUIStyle(label) { fontStyle = FontStyle.Bold, fontSize = 19 };
            float scale = Screen.height / 1080f;
            var original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = Screen.width / scale - 360;
            float y = Screen.height / scale - 160;
            Rect panel = new Rect(x, y, 342, 143);
            var color = GUI.color;
            GUI.color = new Color(.035f, .05f, .059f, .97f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            int currentFloor = 1 + (entry.player.transform.position.y > 5.6f ? 1 : 0) + (entry.player.transform.position.y > 11 ? 1 : 0);
            string area = entry.isTrainingOffice ? "PHÒNG ĐÀO TẠO" : entry.isCampus ? "KHUÔN VIÊN" : "T3 / TẦNG " + currentFloor;
            GUI.Label(new Rect(x + 12, y + 6, 319, 26), area + "  •  THỂ LỰC " + Mathf.RoundToInt(budget.Amount), title);
            GUI.color = new Color(.45f, .80f, .72f);
            GUI.DrawTexture(new Rect(x + 12, y + 32, 314 * budget.Amount / 100, 3), Texture2D.whiteTexture);
            GUI.color = Color.white;
            for (int i = 3; i < 5; i++)
            {
                float itemX = x + 12 + (i - 3) * 76;
                Rect cell = new Rect(itemX, y + 42, 67, 40);
                GUI.color = i == selected ? new Color(.38f, .30f, .19f) : new Color(.12f, .15f, .16f);
                GUI.DrawTexture(cell, Texture2D.whiteTexture);
                float timer = i == 0 ? cloak : i == 1 ? glide : i == 2 ? jam : 0;
                GUI.color = progress.charges[i] > 0 || timer > 0 ? Color.white : new Color(.46f, .48f, .48f);
                if (gadgetEffects && gadgetEffects.icons.Length == 5)
                    GUI.DrawTexture(new Rect(itemX + 28, y + 46, 23, 21), gadgetEffects.icons[i], ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(itemX + 4, y + 63, 63, 21), (i + 1) + "   " +
                    (timer > 0 ? Mathf.CeilToInt(timer) + "s" : "×" + progress.charges[i]), label);
            }
            GUI.color = Color.white;
            string detail = Time.unscaledTime < feedbackUntil ? feedback :
                (cooldown > 0 ? "Đang hồi • " : "G • ") + GadgetNames[selected] + "  /  " + GadgetDescriptions[selected];
            if(exploration)
            {
                string status=exploration.IsHidden ? "ĐANG NẤP" : exploration.Heartbeat>=3 ? "TRUY ĐUỔI" :
                    exploration.Heartbeat>=2 ? "MẤT DẤU" : exploration.Heartbeat>=1 ? "NGHI NGỜ" : "AN TOÀN";
                GUI.Label(new Rect(x + 12,y-24,330,24),status+" · Đèn "+exploration.Battery+"% / "+exploration.Spares+" pin · "+EscapeDifficulty.Name(Difficulty),label);
                if(!string.IsNullOrEmpty(exploration.Prompt)) detail=exploration.Prompt;
            }
            else GUI.Label(new Rect(x+12,y-24,328,24),"Đèn "+Battery+"% / "+Spares+" pin · "+EscapeDifficulty.Name(Difficulty),label);
            if (Alert) GUI.Label(new Rect(x + 12, y - 49, 330, 24), "T3 • VỀ CỬA SẢNH", title);
            GUI.Label(new Rect(x + 12, y + 86, 319, 49), detail, label);
            GUI.color = color;
            GUI.matrix = original;
        }
    }
}
