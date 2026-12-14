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
            }
            int rest = searching && actor.IsDog ? Sniff : Idle;
            float runThreshold = playing == Run ? 1.7f : 2.05f;
            int next = gait < .16f ? rest : actor.IsPursuing && gait > runThreshold ? Run : Walk;
            if (next != playing) { rig.CrossFadeInFixedTime(next, .22f); playing = next; }
            float nominal = next == Run ? (actor.IsDog ? 3.3f : 3.1f) : (actor.IsDog ? 1.6f : 1.45f);
            float rate = next == Idle || next == Sniff ? 1 : Mathf.Clamp(gait / nominal, .57f, 1.48f);
            pace = Mathf.Lerp(pace, rate, 1 - Mathf.Exp(-dt * 7));
            rig.speed = Mathf.Max(.55f, pace);
            attention = Mathf.MoveTowards(attention, searching ? 1 : 0, dt * 3);
            bark = Mathf.MoveTowards(bark, actor.IsBarking ? 1 : 0, dt * 8);
            if (head)
            {
                Vector3 suspect = actor.transform.InverseTransformDirection(actor.LastKnownPosition - actor.transform.position);
                float toward = Mathf.Clamp(Mathf.Atan2(suspect.x,suspect.z)*Mathf.Rad2Deg,-30,30);
                float scan = actor.State == GuardState.Search ? Mathf.Sin((Time.time-scanSince)*1.65f)*22f : 0;
                gazeYaw = Mathf.Lerp(gazeYaw, (toward+scan)*attention, 1f-Mathf.Exp(-dt*7));
                head.localRotation *= Quaternion.Euler(
                    actor.IsDog ? attention * 9 - bark * (9 + Mathf.Sin(Time.time * 24) * 7) : -attention * 4,
                    gazeYaw, -gazeYaw*.10f);
            }
            if (jaw && actor.IsDog) jaw.localRotation *= Quaternion.Euler(bark * (12 + Mathf.Sin(Time.time * 24) * 10), 0, 0);
        }
    }
}
