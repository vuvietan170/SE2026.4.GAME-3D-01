using System;
using System.Linq;
using HUSEscape.AI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HUSEscape.World
{
    /// <summary>Scene-bound hiding, lamp power and optional cache rewards.</summary>
    public sealed class T3Exploration : MonoBehaviour
    {
        [Serializable] public sealed class HideSpot
        {
            public string label;
            public Transform entrance, shelter;
            public Transform door;
            public Transform viewingSlit;
            public bool crouchOnly;
        }
        [Serializable] public sealed class Cache
        {
            public Transform[] placements;
            public GameObject prop;
        }

        public T3Expansion expansion;
        public HideSpot[] hiding;
        public Cache[] caches;
        public BoxCollider[] vents;
        public Light flashlight;
        public AudioClip switchCue, latchCue, heartbeatCue;
        private AudioSource heart;
        public DoorInteraction[] doors;
        public bool IsHidden => current != null && !entering && !exiting;
        public bool TryGetCoverView(out Vector3 position, out Quaternion rotation, out float coverage)
        {
            position = default;
            rotation = Quaternion.identity;
            coverage = 0;
            if (current == null || !current.entrance || !current.shelter) return false;
            Vector3 forward = Vector3.ProjectOnPlane(current.entrance.position - current.shelter.position,Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) return false;
            rotation = current.viewingSlit ? Quaternion.AngleAxis(slitPeek,Vector3.up) * current.viewingSlit.rotation
                : Quaternion.LookRotation(forward,Vector3.up);
            position = current.viewingSlit ? current.viewingSlit.position :
                Vector3.Lerp(current.shelter.position,current.entrance.position,.70f) + Vector3.up * (current.crouchOnly ? .49f : 1.25f);
            if (current.viewingSlit)
                position += current.viewingSlit.right * (slitPeek / 25f) * .018f;
            coverage = entering ? Mathf.SmoothStep(0,1, transitionTime / .31f) :
                exiting ? 1f - Mathf.SmoothStep(0,1, transitionTime / .30f) : 1f;
            return true;
        }
        public string Prompt { get; private set; }
        public int Battery => expansion.Battery;
        public int Spares => expansion.Spares;
        public float Heartbeat => awareness;
        public bool LampOn => expansion.LampOn;

        public AfterHoursStaging closetPresence;
        private bool closetAvailable = true, closetPresenting;
        private float closetEnteredAt, closetStartedAt, slitPeek;
        private HideSpot current;
        private readonly Collider[] shelterContacts = new Collider[12];
        private bool entering, exiting;
        private float transitionTime;
        private float awareness, nextBreathNoise;
        private int opened, seed;
        private PatrolGuard witness;
        private bool robotWitness;
        private AudioSource cue;
        private Quaternion closedDoor;
        private T3SecurityRobot robot;

        private void Awake()
        {
            cue=gameObject.AddComponent<AudioSource>();
            cue.playOnAwake=false; cue.volume=.55f;
            robot=expansion.GetComponentInChildren<T3SecurityRobot>(true);
            if (flashlight) flashlight.enabled=false;
            if (expansion && expansion.entry && expansion.entry.viewCamera &&
                expansion.entry.viewCamera.TryGetComponent<HUSEscape.Player.ThirdPersonCameraFollow>(out var view))
                view.EvaluateCover = TryGetCoverView;
            if(heartbeatCue)
            {
                heart=gameObject.AddComponent<AudioSource>();heart.clip=heartbeatCue;heart.loop=true;
                heart.playOnAwake=false;heart.volume=.24f;
            }
            foreach(var door in doors)if(door)door.SwingStarted+=DoorNoise;
        }

        private void OnDestroy()
        {
            foreach(var door in doors)if(door)door.SwingStarted-=DoorNoise;
        }

        private void DoorNoise(DoorInteraction door)=>Noise(door.transform.position,6);

        public void Restore(T3Progress data)
        {
            Leave();
            opened=data.caches;
            seed=data.seed;
            closetAvailable=true;
            nextBreathNoise=0;
            if (flashlight) flashlight.enabled=false;
            for(int i=0;i<caches.Length;i++)
            {
                var item=caches[i];
                int choice=(int)(((uint)seed >> (i*5)) % (uint)item.placements.Length);
                item.prop.transform.position=item.placements[choice].position;
            }
        }

        public void Capture(T3Progress data)
        {
            data.caches=opened;
        }

        private void Update()
        {
            if(!expansion.AllowsInput || expansion.InPrologue)
            {
                if(heart&&heart.isPlaying)heart.Stop();
                CancelClosetPresence();
                return;
            }
            var input=Keyboard.current;
            var player=expansion.entry.player;
            float dt=Time.deltaTime;
            awareness=0;
            foreach(var guard in expansion.entry.guards)
                if(guard && guard.isActiveAndEnabled &&
                    (guard.IsPursuing || (guard.transform.position-player.transform.position).sqrMagnitude<225f &&
                        Mathf.Abs(guard.transform.position.y-player.transform.position.y)<2f))
                    awareness=Mathf.Max(awareness,guard.IsPursuing?3:guard.State==GuardState.Search?2:guard.IsInvestigating?1:0);
            if (robot) awareness=Mathf.Max(awareness, robot.Awareness);
            if(heart)
            {
                bool pulse = awareness >= 3 || IsHidden;
                heart.volume = Mathf.MoveTowards(heart.volume, IsHidden ? (expansion.budget.HoldingBreath ? .11f : .24f) : .19f, dt * .75f);
                if(pulse&&!heart.isPlaying)heart.Play();
                else if(!pulse&&heart.isPlaying)heart.Stop();
            }
            if (current != null)
            {
                expansion.budget.SetBreathHold(IsHidden && input != null && input.leftShiftKey.isPressed,dt);
                Prompt=entering ? "Đang vào chỗ nấp…" : exiting ? "Đang rời chỗ nấp…" :
                    expansion.budget.OutOfBreath ? "H — Rời chỗ nấp  •  Nhả Shift để lấy lại hơi" :
                    "H — Rời chỗ nấp  •  Giữ Shift để nín thở";
                if (IsHidden && !expansion.budget.HoldingBreath && !witness && Time.time>=nextBreathNoise)
                {
                    nextBreathNoise=Time.time+(expansion.budget.OutOfBreath ? .72f : 1.75f);
                    foreach (var guard in expansion.entry.guards)
                    {
                        if (!guard || !guard.HearHiding(current.entrance.position,expansion.budget.OutOfBreath))continue;
                        witness=guard;
                        expansion.Feedback("Có tiếng động ngay ngoài chỗ nấp.");
                        break;
                    }
                }
                if (IsHidden && input!=null && input.hKey.wasPressedThisFrame)
                {
                    if(!ExitHasSpace(player))return;
                    exiting=true;
                    transitionTime=0;
                    expansion.budget.Hidden=false;
                    expansion.budget.HidingTransition=true;
                    if(current.door)current.door.localRotation=closedDoor*Quaternion.Euler(0,-95,0);
                    Play(latchCue);
                    return;
                }
                if(entering || exiting)
                {
                    transitionTime+=dt;
                    var target=entering ? current.shelter : current.entrance;
                    var delta=target.position-player.transform.position;
                    if (transitionTime>1.6f)
                    {
                        Leave();
                        expansion.Feedback("Lối vào chỗ nấp đang bị chắn.");
                        return;
                    }
                    if(delta.sqrMagnitude>.014f)
                    { player.Move(Vector3.ClampMagnitude(delta,dt*2.9f));return; }
                    if(exiting){Leave();return;}
                    entering=false;expansion.budget.Hidden=true;
                    closetEnteredAt = Time.time;
                    if (witness && witness.isActiveAndEnabled) witness.InspectHidingEntrance(current.entrance.position);
                    if(current.door)current.door.localRotation=closedDoor;
                    if (flashlight) flashlight.enabled=false;
                }
                else if (witness && witness.isActiveAndEnabled && witness.CanCheckWitnessedHide)
                {
                    var inspector = witness;
                    var door = current.door;
                    if (inspector.TryCaptureWitnessedHide())
                    {
                        Leave();
                        if (door) door.localRotation *= Quaternion.Euler(0,-72,0);
                    }
                    else Leave();
                }
                else if (robotWitness && robot && (robot.transform.position-current.entrance.position).sqrMagnitude<2.1f)
                {
                    Leave();
                    expansion.Fail("NPC đã nhìn thấy bạn vào chỗ nấp và kiểm tra tại đó.");
                }
                if(witness && witness.State!=GuardState.CheckHiding && !entering && !exiting) witness=null;
                if (IsHidden && current.viewingSlit)
                {
                    float peek = input == null ? 0 : (input.dKey.isPressed ? 1 : 0) - (input.aKey.isPressed ? 1 : 0);
                    slitPeek = Mathf.MoveTowards(slitPeek,peek*25f,dt*105f);
                }
                ObserveCloset();
                return;
            }

            var spot=hiding.FirstOrDefault(s=>(s.entrance.position-player.transform.position).sqrMagnitude<2.1f);
            Prompt=spot!=null ? "H \u2014 N\u1ea5p " + spot.label : expansion.budget.CrawlAvailable ?
                (expansion.budget.CrawlRequired ? "WASD — Bò qua ống gió" : "Ctrl — Cúi để vào ống gió") : "";
            if (spot!=null && input!=null && input.hKey.wasPressedThisFrame && player.isGrounded && !expansion.budget.Gliding && !expansion.budget.Landing && !expansion.budget.HandlingItem)
            {
                if(!spot.crouchOnly || player.GetComponent<HUSEscape.Player.PlayerController>().IsCrouching)Enter(spot);
                else expansion.Feedback("Hãy cúi trước khi nấp dưới bàn.");
            }
            for(int i=0;i<caches.Length;i++)
            {
                if((opened & 1<<i)!=0 || (caches[i].prop.transform.position-player.bounds.center).sqrMagnitude>2.2f)continue;
                Prompt="F — Mở tủ vật tư";
                if(expansion.entry.Gate.PlayerPressed("Pickup"))OpenCache(i);
                break;
            }
        }

        private bool ExitHasSpace(CharacterController player) => !Physics.Linecast(player.bounds.center,current.entrance.position, out var hit,~0,QueryTriggerInteraction.Ignore) ||
            hit.transform.IsChildOf(player.transform) || (current.door && hit.transform.IsChildOf(current.door));

        public void Enter(HideSpot spot)
        {
            if(current!=null || spot==null || !spot.entrance || !spot.shelter)return;
            var body = expansion.entry.player;
            Vector3 bottom = spot.shelter.position + Vector3.up * .32f;
            int contacts = Physics.OverlapSphereNonAlloc(bottom, Mathf.Min(.21f, body.radius * .68f), shelterContacts,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < contacts; i++)
            {
                var hit = shelterContacts[i].transform;
                if (!hit.IsChildOf(body.transform) && (!spot.door || !hit.IsChildOf(spot.door))) return;
            }
            current=spot;
            slitPeek=0;
            entering=true;
            transitionTime=0;
            expansion.budget.HidingTransition=true;
            var player=expansion.entry.player;
            witness=expansion.entry.guards.FirstOrDefault(g=>g && g.isActiveAndEnabled && g.CanSee(player.transform));
            if(witness)witness.ReceiveAlarm(spot.entrance.position);
            robotWitness=robot && robot.CanTrackPlayer;
            if(robotWitness)robot.Investigate(spot.entrance.position);
            if(spot.door)
            {
                closedDoor=spot.door.localRotation;
                spot.door.localRotation*=Quaternion.Euler(0,-95,0);
            }
            Play(latchCue);
        }

        private void ObserveCloset()
        {
            if (!closetPresence) return;
            if (!IsHidden || !current.viewingSlit || awareness > 0f)
            {
                CancelClosetPresence();
                return;
            }
            if (closetPresenting)
            {
                float age = Time.time - closetStartedAt;
                if (age >= 2.7f) CancelClosetPresence();
                else closetPresence.Advance(age,age / 2.7f,expansion.entry.viewCamera);
                return;
            }
            if (!closetAvailable || Time.time - closetEnteredAt < 7.3f) return;
            closetAvailable = false;
            closetPresenting = true;
            closetStartedAt = Time.time;
            closetPresence.Begin();
        }

        private void CancelClosetPresence()
        {
            if (!closetPresenting) return;
            closetPresenting = false;
            if (closetPresence) closetPresence.End();
        }

        public void Leave()
        {
            CancelClosetPresence();
            if(current!=null && current.door)current.door.localRotation=closedDoor;
            if(expansion && expansion.budget)expansion.budget.Hidden=expansion.budget.HidingTransition=false;
            if (expansion && expansion.budget) expansion.budget.SetBreathHold(false,0);
            current=null; witness=null; robotWitness=false; entering=exiting=false;
        }

        private void OpenCache(int i)
        {
            opened|=1<<i;
            int roll=(int)(((uint)seed >> (i*6)) % 5);
            if(roll < 3 || expansion.Difficulty == 1)
            {
                expansion.AddBattery();
                expansion.Feedback("Tìm thấy pin dự phòng. Nhấn R để thay.");
            }
            else expansion.AddSupply(roll,expansion.Difficulty==2 ? 1 : 2);
            Play(latchCue);
        }

        public bool NeedsCrawl(CharacterController player)
        {
            var feet = player.bounds.center;
            feet.y = player.bounds.min.y + .35f;
            foreach (var vent in vents)
            {
                if (!vent || !vent.enabled || !vent.gameObject.activeInHierarchy || !vent.isTrigger) continue;
                Vector3 point = vent.transform.InverseTransformPoint(feet) - vent.center;
                Vector3 half = vent.size * .5f;
                // The region already extends beyond the roof. Keep a short margin at
                // the tunnel mouths to account for the capsule and movement per frame.
                if (half.x > half.z) half.x += .15f;
                else half.z += .15f;
                if (Mathf.Abs(point.x) <= half.x && Mathf.Abs(point.y) <= half.y && Mathf.Abs(point.z) <= half.z)
                    return true;
            }
            return false;
        }

        public void Noise(Vector3 position,float radius,bool distraction = false)
        {
            foreach(var guard in expansion.entry.guards)
            {
                if(!guard || !guard.isActiveAndEnabled)continue;
                guard.HearImpact(position, radius, distraction);
            }
            if(robot && (robot.transform.position-position).sqrMagnitude<=radius*radius) robot.Investigate(position);
        }

        private void Play(AudioClip clip) { if(clip)cue.PlayOneShot(clip); }
    }
}
