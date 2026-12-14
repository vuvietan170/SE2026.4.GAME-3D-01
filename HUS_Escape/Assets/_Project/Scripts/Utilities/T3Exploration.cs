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
        public string Prompt { get; private set; }
        public int Battery => expansion.Battery;
        public int Spares => expansion.Spares;
        public float Heartbeat => awareness;
        public bool LampOn => expansion.LampOn;

        private HideSpot current;
        private bool entering, exiting;
        private float transitionTime;
        private float awareness;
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
            flashlight.enabled=false;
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
            flashlight.enabled=false;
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
            if(!expansion.AllowsInput){if(heart&&heart.isPlaying)heart.Stop();return;}
            var input=Keyboard.current;
            var player=expansion.entry.player;
            float dt=Time.deltaTime;
            awareness=0;
            foreach(var guard in expansion.entry.guards)
                if(guard && guard.isActiveAndEnabled)
                    awareness=Mathf.Max(awareness,guard.IsPursuing?3:guard.State==GuardState.Search?2:guard.IsInvestigating?1:0);
            if (robot) awareness=Mathf.Max(awareness, robot.Awareness);
            if(heart)
            {
                if(awareness>=3&&!heart.isPlaying)heart.Play();
                else if(awareness<3&&heart.isPlaying)heart.Stop();
            }
            if (current != null)
            {
                Prompt=entering ? "Đang vào chỗ nấp…" : exiting ? "Đang rời chỗ nấp…" : "H — Rời chỗ nấp";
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
                    if (witness && witness.isActiveAndEnabled) witness.InspectHidingEntrance(current.entrance.position);
                    if(current.door)current.door.localRotation=closedDoor;
                    flashlight.enabled=false;
                }
                else if (witness && witness.isActiveAndEnabled && Vector3.Distance(witness.transform.position,current.entrance.position)<1.6f ||
                    robotWitness && robot && (robot.transform.position-current.entrance.position).sqrMagnitude<2.1f)
                {
                    Leave();
                    expansion.Fail("NPC đã nhìn thấy bạn vào chỗ nấp và kiểm tra tại đó.");
                }
                return;
            }

            var spot=hiding.FirstOrDefault(s=>(s.entrance.position-player.transform.position).sqrMagnitude<2.1f);
            Prompt=spot!=null ? "H ? N?p " + spot.label : expansion.budget.CrawlAvailable ?
                (expansion.budget.CrawlRequired ? "WASD ? B? qua ?ng gi?" : "Ctrl ? C?i r?i ?i v?o ?ng gi?") : "";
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
            if(current!=null || spot==null)return;
            current=spot;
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

        public void Leave()
        {
            if(current!=null && current.door)current.door.localRotation=closedDoor;
            if(expansion && expansion.budget)expansion.budget.Hidden=expansion.budget.HidingTransition=false;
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

        public void Noise(Vector3 position,float radius)
        {
            foreach(var guard in expansion.entry.guards)
            {
                if(!guard || !guard.isActiveAndEnabled)continue;
                var head=guard.transform.position+Vector3.up*.5f;
                float range=radius;
                if(Physics.Linecast(head,position+Vector3.up*.5f,out var hit,~0,QueryTriggerInteraction.Ignore) &&
                    !hit.transform.IsChildOf(guard.transform) && !hit.transform.IsChildOf(expansion.entry.player.transform))range*=.48f;
                if((head-position).sqrMagnitude<=range*range) guard.ReceiveAlarm(position);
            }
            if(robot && (robot.transform.position-position).sqrMagnitude<=radius*radius) robot.Investigate(position);
        }

        private void Play(AudioClip clip) { if(clip)cue.PlayOneShot(clip); }
    }
}
