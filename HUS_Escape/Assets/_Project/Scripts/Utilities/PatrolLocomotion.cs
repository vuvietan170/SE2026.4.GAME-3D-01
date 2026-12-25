using System;
using HUSEscape.AI;
using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Drives imported in-place clips. AI and its collider remain on the original parent.</summary>
    public sealed class PatrolLocomotion : MonoBehaviour
    {
        public PatrolGuard actor;
        public Animator rig;
        [SerializeField] private Transform headOverride;
        private CharacterController mover;
        private int playing;
        private Transform head, jaw;
        private float pace, attention, bark, gait, gazeYaw, scanSince;
        private GuardState lastState;
        private Quaternion previousHead = Quaternion.identity, previousJaw = Quaternion.identity;
        private Quaternion posedHead, posedJaw;
        private float alertBeat;
        private readonly static int Walk = Animator.StringToHash("Walk");
        private readonly static int Run = Animator.StringToHash("Run");
        private readonly static int Idle = Animator.StringToHash("Idle");
        private readonly static int Sniff = Animator.StringToHash("Sniff");

        private void Awake()
        {
            if (!actor || !rig) { enabled = false; return; }
            mover = actor.GetComponent<CharacterController>();
            head = headOverride;
            if (rig.isHuman)
            {
                if (!head) head = rig.GetBoneTransform(HumanBodyBones.Head);
            }
            else
            {
                foreach (Transform bone in rig.GetComponentsInChildren<Transform>())
                {
                    if (!head && bone.name.EndsWith("Head", StringComparison.OrdinalIgnoreCase)) head = bone;
                    if (!jaw && bone.name.Contains("jaw", StringComparison.OrdinalIgnoreCase)) jaw = bone;
                }
            }
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || !mover) return;
            var velocity = mover.velocity;
            velocity.y = 0;
            gait = Mathf.Lerp(gait, velocity.magnitude, 1 - Mathf.Exp(-dt * 11));
            bool searching = actor.IsInvestigating;
            if (lastState != actor.State)
            {
                lastState = actor.State;
                scanSince = Time.time;
                if (actor.IsPursuing) alertBeat = 1f;
            }
            int rest = actor.IsDog && actor.State is GuardState.Sniff or GuardState.Search or GuardState.Lost ? Sniff : Idle;
            float runThreshold = playing == Run ? 1.7f : 2.05f;
            int next = gait < .16f ? rest : actor.IsPursuing && gait > runThreshold ? Run : Walk;
            if (next != playing) { rig.CrossFadeInFixedTime(next, .22f); playing = next; }
            float nominal = next == Run ? (actor.IsDog ? 3.3f : 3.1f) : (actor.IsDog ? 1.6f : 1.45f);
            float rate = next == Idle || next == Sniff ? 1 : Mathf.Clamp(gait / nominal, .57f, 1.48f);
            pace = Mathf.Lerp(pace, rate, 1 - Mathf.Exp(-dt * 7));
            rig.speed = Mathf.Max(.55f, pace);
            attention = Mathf.MoveTowards(attention, searching ? 1 : 0, dt * 3);
            bark = Mathf.MoveTowards(bark, actor.IsBarking ? 1 : 0, dt * 8);
            alertBeat = Mathf.MoveTowards(alertBeat,0,dt*4.1f);
            if (head)
            {
                Vector3 suspect = actor.transform.InverseTransformDirection(actor.LastKnownPosition - actor.transform.position);
                float toward = Mathf.Clamp(Mathf.Atan2(suspect.x,suspect.z)*Mathf.Rad2Deg,-30,30);
                float scan = actor.State is GuardState.Search or GuardState.Listen or GuardState.CheckHiding ? Mathf.Sin((Time.time-scanSince)*1.65f)*22f : 0;
                gazeYaw = Mathf.Lerp(gazeYaw, (toward+scan)*attention, 1f-Mathf.Exp(-dt*7));
                var pose = Quaternion.Euler(
                    actor.IsDog ? attention * 11 - bark * (8 + Mathf.Sin(Time.time * 22) * 5) - 4*alertBeat : -attention * 4 - 6*alertBeat,
                    gazeYaw, -gazeYaw*.10f);
                ApplySecondaryPose(head,pose,ref previousHead,ref posedHead);
            }
            if (jaw && actor.IsDog)
                ApplySecondaryPose(jaw,Quaternion.Euler(bark * (12 + Mathf.Sin(Time.time * 22) * 9),0,0),ref previousJaw,ref posedJaw);
        }

        private static void ApplySecondaryPose(Transform bone,Quaternion next,ref Quaternion previous,ref Quaternion emitted)
        {
            var animated = bone.localRotation;
            if (Quaternion.Angle(animated,emitted) < .006f)
                animated *= Quaternion.Inverse(previous);
            bone.localRotation = animated * next;
            previous = next;
            emitted = bone.localRotation;
        }
    }
}
