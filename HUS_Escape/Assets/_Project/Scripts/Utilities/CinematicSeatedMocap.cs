using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HUSEscape.World
{
    /// <summary>Samples the authored seated takes and fits the prop transfer for the opening only.</summary>
    public sealed class CinematicSeatedMocap : MonoBehaviour
    {
        [SerializeField] private AnimationClip typing, sleep, phone, listening;
        [SerializeField] private GameObject furniture;
        [SerializeField] private Renderer[] replacedDesk;
        [SerializeField] private Transform deskKeyboard, deskHandset;
        [SerializeField] private TextMesh deskDisplay, deskClock, phoneDisplay;
        [SerializeField] private CinematicTerminalDisplay terminal;
        [SerializeField] private Renderer[] keyboardGeometry;
        public AnimationClip Conversation => listening;
        public AnimationClip Wave;
        internal Vector3 DisplayPosition => deskDisplay.transform.position;
        internal Vector3 ClockPosition => deskClock.transform.position;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable[] takes;
        private bool[] deskVisibility;
        private Animator actor;
        private Vector3 keyHome, phoneHome;
        private Quaternion phoneRotation;
        private Renderer keyboardSurface;

        internal bool Begin(Animator model)
        {
            if (!typing || !sleep || !phone || !listening || !furniture || !deskKeyboard || !deskHandset ||
                !deskDisplay || !deskClock || !phoneDisplay) return false;
            actor = model;
            deskVisibility = Array.ConvertAll(replacedDesk, item => item && item.enabled);
            foreach (var item in replacedDesk) if (item) item.enabled = false;
            keyHome = deskKeyboard.position;
            phoneHome = deskHandset.position;
            phoneRotation = deskHandset.rotation;
            furniture.SetActive(true);
            keyboardSurface = deskKeyboard.GetComponent<Renderer>();
            graph = PlayableGraph.Create("HUS seated performance");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            takes = new AnimationClipPlayable[4];
            mixer = AnimationMixerPlayable.Create(graph, takes.Length);
            var clips = new[] { typing, sleep, phone, listening };
            for (int i = 0; i < clips.Length; i++)
            {
                takes[i] = AnimationClipPlayable.Create(graph, clips[i]);
                takes[i].SetApplyFootIK(false);
                takes[i].SetSpeed(0);
                graph.Connect(takes[i], 0, mixer, i);
            }
            AnimationPlayableOutput.Create(graph, "Minh An", model).SetSourcePlayable(mixer);
            graph.Play();
            return true;
        }

        internal bool Pose(float time, Vector3 origin)
        {
            if (!graph.IsValid()) return false;
            if (time >= 98f)
            {
                graph.Destroy();
                return false;
            }
            float sleepWeight = Ease(59.4f, 61.6f, time) * (1 - Ease(73.0f, 74.7f, time));
            float phoneWeight = Ease(73.0f, 74.7f, time) * (1 - Ease(84.1f, 86.1f, time));
            float listenWeight = Ease(84.1f, 86.1f, time);
            float typingWeight = Mathf.Max(0, 1 - sleepWeight - phoneWeight - listenWeight);
            float sleepTime = time < 63f ? Mathf.Lerp(.03f, 1.24f, Ease(61f, 63f, time)) : time < 70f
                ? 1.24f + Mathf.PingPong((time - 63f) * .42f, 1.70f)
                : Mathf.Lerp(3.10f, sleep.length - .035f, Ease(70f, 73.2f, time));
            actor.transform.SetPositionAndRotation(origin + Vector3.back * (.11f * sleepWeight), Quaternion.Euler(0, 180, 0));
            SetTake(0, typingWeight, 7.2f + Mathf.PingPong((time - 12) * .78f, 7.4f));
            SetTake(1, sleepWeight, sleepTime);
            SetTake(2, phoneWeight, 1.10f + Mathf.Clamp(time - 74.4f, 0, 9.3f));
            SetTake(3, listenWeight, 2.8f + Mathf.PingPong((time - 84.1f) * .45f, 2.6f));
            graph.Evaluate(0);

            var leftFoot = actor.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = actor.GetBoneTransform(HumanBodyBones.RightFoot);
            float ankle = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
            actor.transform.position += Vector3.up * (origin.y + .087f - ankle);
            deskKeyboard.position = keyHome + (Vector3.left * .38f + Vector3.back * .13f) * Ease(59.65f, 61.25f, time);
            SetTypingContact(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleDistal, typingWeight);
            SetTypingContact(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleDistal, typingWeight);
            deskClock.text = MidnightCinematic.ClockAt(time);
            phoneDisplay.text = time < 69.8f ? "LINH  •  HẠN NỘP 08:00" : "00:00";
            if (terminal) terminal.Present(time);
            else deskDisplay.text = time < 67.8f
                ? "LAB IDE  /  Submit.cs\n\n  01  await BuildAsync();\n  02  if (!tests.Passed) return;\n  03  Submit(project);\n\n  HẠN NỘP 08:00"
                : "LAB • PHIÊN LÀM VIỆC ĐÃ KHÓA";
            SetPhone(time);
            return true;
        }

        private void SetTake(int index, float weight, float time)
        {
            mixer.SetInputWeight(index, weight);
            takes[index].SetTime(time);
        }

        private void SetPhone(float time)
        {
            var wrist = actor.GetBoneTransform(HumanBodyBones.LeftHand);
            Vector3 grip = HandsetGrip(wrist, out var orientation);
            float lift = Ease(74.14f, 75.28f, time) * (1 - Ease(83.9f, 84.62f, time));
            float reach = Ease(73.0f, 74.14f, time) * (1 - Ease(84.62f, 85.25f, time));
            Vector3 position = Vector3.Lerp(phoneHome, grip, lift);
            if (lift > .001f && lift < .999f)
            {
                // Lift off the tabletop before pulling the handset across the front edge.
                float overDesk = 1 - Ease(phoneHome.z, phoneHome.z + .14f, position.z);
                position.y = Mathf.Max(position.y,
                    phoneHome.y + .058f * Mathf.Sin(Mathf.PI * lift) * overDesk);
            }
            if (reach > .001f && lift < .999f)
            {
                AlignWrist(HumanBodyBones.LeftHand, wrist.position + (position - grip) * reach);
                grip = HandsetGrip(wrist, out orientation);
                // After it crosses the edge, the handset follows the solved hand, including reach limits.
                position = Vector3.Lerp(position, grip, Ease(phoneHome.z + .025f, phoneHome.z + .12f, position.z) *
                    Ease(.015f, .22f, lift));
            }
            deskHandset.SetPositionAndRotation(position,
                Quaternion.Slerp(phoneRotation, orientation, lift));
        }

        private Vector3 HandsetGrip(Transform wrist, out Quaternion orientation)
        {
            var index = actor.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var little = actor.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            Vector3 palm = (index.position + little.position) * .5f;
            Vector3 direction = (palm - wrist.position).normalized;
            Vector3 face = Vector3.ProjectOnPlane(actor.GetBoneTransform(HumanBodyBones.Head).position - palm, direction).normalized;
            orientation = Quaternion.LookRotation(direction, face);
            return palm + face * .023f + direction * .019f;
        }

        private void SetTypingContact(HumanBodyBones hand, HumanBodyBones finger, float weight)
        {
            if (weight < .01f || (!keyboardSurface && keyboardGeometry is not { Length: > 0 })) return;
            var tip = actor.GetBoneTransform(finger);
            var wrist = actor.GetBoneTransform(hand);
            if (!tip || !wrist) return;
            var keys = keyboardSurface ? keyboardSurface.bounds : default;
            if (keyboardGeometry is { Length: > 0 })
            {
                keys = keyboardGeometry[0].bounds;
                for (int part = 1; part < keyboardGeometry.Length; part++)
                    keys.Encapsulate(keyboardGeometry[part].bounds);
            }
            if (tip.position.x < keys.min.x || tip.position.x > keys.max.x ||
                tip.position.z < keys.min.z || tip.position.z > keys.max.z) return;
            float correction = Mathf.Clamp(keys.max.y + .004f - tip.position.y, 0, .018f);
            if (correction > .001f) AlignWrist(hand, wrist.position + Vector3.up * (correction * weight));
        }

        private void AlignWrist(HumanBodyBones hand, Vector3 target)
        {
            bool left = hand == HumanBodyBones.LeftHand;
            var upper = actor.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var elbow = actor.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var wrist = actor.GetBoneTransform(hand);
            float a = Vector3.Distance(upper.position, elbow.position);
            float b = Vector3.Distance(elbow.position, wrist.position);
            Vector3 delta = target - upper.position;
            if (Mathf.Min(a, b, delta.magnitude) < .01f) return;
            Vector3 direction = delta.normalized;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .003f, a + b - .003f);
            Vector3 bend = Vector3.ProjectOnPlane(elbow.position - upper.position, direction).normalized;
            if (bend.sqrMagnitude < .01f)
                bend = Vector3.ProjectOnPlane(left ? -actor.transform.right : actor.transform.right, direction).normalized;
            float longitudinal = (a * a - b * b + distance * distance) / (2 * distance);
            Vector3 nextElbow = upper.position + direction * longitudinal + bend * Mathf.Sqrt(Mathf.Max(0, a * a - longitudinal * longitudinal));
            upper.rotation = Quaternion.FromToRotation(elbow.position - upper.position, nextElbow - upper.position) * upper.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, target - elbow.position) * elbow.rotation;
        }

        internal void End()
        {
            if (graph.IsValid()) graph.Destroy();
            if (deskVisibility == null) return;
            furniture.SetActive(false);
            for (int i = 0; i < replacedDesk.Length; i++)
                if (replacedDesk[i]) replacedDesk[i].enabled = deskVisibility[i];
            deskVisibility = null;
            deskKeyboard.position = keyHome;
            deskHandset.SetPositionAndRotation(phoneHome, phoneRotation);
            actor = null;
        }

        private static float Ease(float start, float end, float time) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));
    }
}
