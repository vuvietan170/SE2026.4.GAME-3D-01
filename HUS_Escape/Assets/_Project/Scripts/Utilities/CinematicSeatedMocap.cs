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
        [SerializeField] private Light phoneSpill;
        [SerializeField] private float seatPelvisLift;
        public AnimationClip Conversation => listening;
        public AnimationClip Wave;
        internal Vector3 DisplayPosition => deskDisplay.transform.position;
        internal Vector3 ClockPosition => deskClock.transform.position;
        internal Transform HandsetDisplay => phoneDisplay.transform;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable[] takes;
        private bool[] deskVisibility;
        private Animator actor;
        private Vector3 keyHome, phoneHome;
        private Quaternion phoneRotation;
        private Bounds deskBounds, keyBounds;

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
            PhysicalScreenText.ApplyChildren(furniture.transform);
            furniture.SetActive(true);
            deskBounds = FurnitureBounds(furniture.transform.GetChild(0).GetComponentsInChildren<Renderer>());
            keyBounds = FurnitureBounds(keyboardGeometry is { Length: > 0 }
                ? keyboardGeometry : deskKeyboard.GetComponentsInChildren<Renderer>());
            keyBounds.center -= keyHome;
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
            float greetLinh = Ease(20.3f, 21.15f, time) * (1 - Ease(24.95f, 26.5f, time));
            float greetGuard = Ease(33.4f, 34.45f, time) * (1 - Ease(38.55f, 41f, time));
            float listenWeight = Mathf.Max(Ease(84.35f, 86.25f, time), .68f * Mathf.Max(greetLinh, greetGuard));
            float typingWeight = Mathf.Max(0, 1 - sleepWeight - phoneWeight - listenWeight);
            float sleepTime = time < 63f ? Mathf.Lerp(.03f, 1.24f, Ease(61f, 63f, time)) : time < 70f
                ? 1.24f + Mathf.PingPong((time - 63f) * .42f, 1.70f)
                : Mathf.Lerp(3.10f, sleep.length - .035f, Ease(70f, 73.2f, time));
            actor.transform.SetPositionAndRotation(origin + Vector3.back * (.164f * sleepWeight), Quaternion.Euler(0, 180, 0));
            float fatigue = Mathf.Max(0, time - 51f);
            float typingPhase = (time - 12) * .78f - Mathf.Min(fatigue, 9.4f) * .28f;
            SetTake(0, typingWeight, 7.2f + Mathf.PingPong(typingPhase, 7.4f));
            SetTake(1, sleepWeight, sleepTime);
            float handsetTime = 1.10f + Mathf.Clamp(time - 74.4f, 0, 9.3f);
            // A short settling interval as the eyes find the time, before the hand returns to the desk.
            handsetTime -= .16f * Ease(76.1f, 76.65f, time) * (1 - Ease(78.8f, 79.6f, time));
            SetTake(2, phoneWeight, handsetTime);
            SetTake(3, listenWeight, 2.8f + Mathf.PingPong((time - 84.1f) * .45f, 2.6f));
            graph.Evaluate(0);

            var leftFoot = actor.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = actor.GetBoneTransform(HumanBodyBones.RightFoot);
            float ankle = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
            actor.transform.position += Vector3.up * (origin.y + .087f - ankle);
            FitSeatContact(seatPelvisLift * Mathf.Lerp(1f, .51f, sleepWeight) * (1 - Ease(95f, 97.92f, time)));
            deskKeyboard.position = keyHome + (Vector3.left * .38f + Vector3.back * .13f) * Ease(59.65f, 61.25f, time);
            SetTypingContact(true, typingWeight);
            SetTypingContact(false, typingWeight);
            SetDeskRest(time, sleepWeight);
            if (greetLinh > .01f || greetGuard > .01f)
            {
                var head = actor.GetBoneTransform(HumanBodyBones.Head);
                Vector3 glance = actor.transform.right * (-greetLinh + greetGuard);
                float yaw = Vector3.Dot(glance, actor.transform.right) * 31f;
                head.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * head.rotation;
            }
            deskClock.text = MidnightCinematic.ClockAt(time);
            phoneDisplay.text = time < 69.8f ? "LINH  â€¢  Háº N Ná»˜P 08:00" : "00:00";
            if (terminal) terminal.Present(time);
            else deskDisplay.text = time < 67.8f
                ? "LAB IDE  /  Submit.cs\n\n  01  await BuildAsync();\n  02  if (!tests.Passed) return;\n  03  Submit(project);\n\n  Háº N Ná»˜P 08:00"
                : "LAB â€¢ PHIÃŠN LÃ€M VIá»†C ÄÃƒ KHÃ“A";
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
            var indexBase = actor.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var littleBase = actor.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            var head = actor.GetBoneTransform(HumanBodyBones.Head);
            if (!wrist || !indexBase || !littleBase || !head) return;

            float reach = Ease(73.52f, 74.29f, time);
            float release = Ease(83.24f, 84.63f, time);
            float lift = Ease(74.29f, 75.35f, time) * (1 - release);
            float bound = reach * (1 - Ease(84.56f, 85.15f, time));
            Vector3 palm = (indexBase.position + littleBase.position) * .5f;
            Vector3 longAxis = (palm - wrist.position).normalized;
            Vector3 toViewer = Vector3.ProjectOnPlane(head.position - palm, longAxis).normalized;
            if (toViewer.sqrMagnitude < .5f) toViewer = actor.transform.up;
            var thumb = actor.GetBoneTransform(HumanBodyBones.LeftThumbDistal);
            var initialSide = Vector3.Cross(toViewer,longAxis).normalized;
            float thumbSide = thumb && Vector3.Dot(thumb.position-palm, initialSide)<0 ? -1 : 1;
            var heldRotation = Quaternion.AngleAxis(thumbSide*8f,longAxis)*Quaternion.LookRotation(longAxis,toViewer);
            var rotation = Quaternion.Slerp(phoneRotation, heldRotation, lift);

            // Back glass sits over the index-to-little knuckle line. Grip follows the solved
            // wrist as one assembly, including the transitions at the tabletop.
            Vector3 heldCenter = palm + longAxis * .016f + heldRotation *
                new Vector3(.022f*thumbSide,.031f,0);
            Vector3 center = Vector3.Lerp(phoneHome, heldCenter, lift);
            if (lift > 0 && lift < 1)
                center.y = Mathf.Max(center.y, phoneHome.y + .050f * Mathf.Sin(Mathf.PI * lift));

            if (bound > .001f && lift < .995f)
            {
                Vector3 offset = center - heldCenter;
                Vector3 elbowHint = wrist.position + actor.transform.right * -.17f + Vector3.down * .19f;
                AlignWrist(HumanBodyBones.LeftHand, wrist.position + offset * bound, elbowHint, .26f * bound);
            }

            deskHandset.SetPositionAndRotation(center,rotation);
            float grip = Ease(74.26f, 74.82f, time) * (1 - Ease(84.38f, 85.05f, time));
            if (phoneSpill)
            {
                phoneSpill.enabled = grip > .01f;
                phoneSpill.intensity = .008f * grip;
            }
            if (grip < .001f) return;

            var side = rotation * Vector3.right;
            var length = rotation * Vector3.forward;
            var front = rotation * Vector3.up;
            for (int i = 0; i < HeldFingers.Length; i++)
            {
                var finger = HeldFingers[i];
                var proximal = actor.GetBoneTransform(finger.proximal);
                var middle = actor.GetBoneTransform(finger.middle);
                var distal = actor.GetBoneTransform(finger.distal);
                if (!proximal || !middle || !distal) continue;

                // Distinct pads wrap behind the far rail. The screen remains open for the thumb.
                float along = .033f - i * .018f;
                Vector3 rail = center - side * thumbSide * .045f + length * along - front * .013f;
                Vector3 pad = center - side * thumbSide * (.031f - i * .001f) + length * along - front * .020f;
                AimFinger(proximal, middle.position, rail, grip, 42);
                AimFinger(middle, distal.position, pad, grip, 61);
                Vector3 nail = distal.position + (distal.position - middle.position) * .48f;
                AimFinger(distal, nail, pad + side * thumbSide * .011f, grip, 24);
                GuardGlass(proximal,middle,center,side,length,front,grip,.008f,true);
                GuardGlass(middle,distal,center,side,length,front,grip,.008f,true);
            }
            var thumbHinge = actor.GetBoneTransform(HumanBodyBones.LeftThumbIntermediate);
            var thumbRoot = actor.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
            if (thumbRoot && thumbHinge && thumb)
            {
                float tap = Ease(76.38f,76.58f,time)*(1-Ease(76.62f,76.85f,time));
                Vector3 target = center + side * thumbSide * Mathf.Lerp(.043f,.023f,tap)
                    + length * -.028f + front * Mathf.Lerp(.018f,.012f,tap);
                AimFinger(thumbRoot, thumbHinge.position, target + side*thumbSide*.014f, grip, 19);
                AimFinger(thumbHinge, thumb.position, target, grip, 34);
                GuardGlass(thumbHinge, thumb, center, side, length, front, grip, .008f);
            }
        }

        private static readonly (HumanBodyBones proximal, HumanBodyBones middle, HumanBodyBones distal)[] HeldFingers =
        {
            (HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal),
            (HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal),
            (HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal),
            (HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal)
        };

        private static void AimFinger(Transform joint, Vector3 from, Vector3 target, float weight, float maxAngle)
        {
            Vector3 segment = from - joint.position;
            Vector3 contact = target - joint.position;
            if (segment.sqrMagnitude < .000001f || contact.sqrMagnitude < .000001f) return;
            var turn = Quaternion.FromToRotation(segment,contact);
            joint.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.RotateTowards(Quaternion.identity,turn,maxAngle),weight) * joint.rotation;
        }

        private static void GuardGlass(Transform hinge, Transform distal, Vector3 center, Vector3 side,
            Vector3 length, Vector3 front, float weight, float padding, bool backOnly = false)
        {
            Vector3 tip = distal.position + (distal.position - hinge.position) * .5f;
            Vector3 local = tip - center;
            float x = Vector3.Dot(local,side);
            float y = Vector3.Dot(local,front);
            float z = Vector3.Dot(local,length);
            if (Mathf.Abs(x) > .039f || Mathf.Abs(z) > .077f) return;
            if ((!backOnly && Mathf.Abs(y) > .015f) || (backOnly && y < -.013f)) return;
            // Leave the handset rigid. Move only the segment that enters its solid volume.
            Vector3 escape = tip + front * ((!backOnly && y >= 0 ? .007f + padding : -.010f - padding) - y);
            AimFinger(hinge, tip, escape, weight, 38);
        }


        private static Bounds FurnitureBounds(Renderer[] surfaces)
        {
            if (surfaces.Length == 0) return default;
            Bounds bounds = surfaces[0].bounds;
            for (int i = 1; i < surfaces.Length; i++) bounds.Encapsulate(surfaces[i].bounds);
            return bounds;
        }

        private static readonly HumanBodyBones[] LeftKeys =
            { HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleDistal, HumanBodyBones.LeftRingDistal };
        private static readonly HumanBodyBones[] RightKeys =
            { HumanBodyBones.RightIndexDistal, HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightRingDistal };

        private void SetTypingContact(bool left, float weight)
        {
            if (weight < .01f || keyBounds.size.sqrMagnitude == 0) return;
            var keys = keyBounds;
            keys.center += deskKeyboard.position;
            float floor = keys.max.y + .004f;
            float correction = 0f;
            float nearest = float.PositiveInfinity;
            bool revised = SecurityRoute.Revised;
            foreach (var finger in left ? LeftKeys : RightKeys)
            {
                var tip = actor.GetBoneTransform(finger);
                if (!tip || tip.position.x < keys.min.x || tip.position.x > keys.max.x ||
                    tip.position.z < keys.min.z || tip.position.z > keys.max.z) continue;
                float tipHeight=tip.position.y;
                if (revised && tip.parent)
                    tipHeight += (tip.position.y-tip.parent.position.y)*.30f;
                nearest=Mathf.Min(nearest,tipHeight);
                correction = Mathf.Max(correction, floor - tipHeight);
            }
            var hand = left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
            var wrist = actor.GetBoneTransform(hand);
            if (revised && float.IsFinite(nearest)) correction=Mathf.Clamp(floor-nearest,-.055f,.042f);
            if (SecurityRoute.Survival && wrist && !float.IsFinite(nearest))
            {
                var tip = actor.GetBoneTransform(left ? HumanBodyBones.LeftMiddleDistal : HumanBodyBones.RightMiddleDistal);
                if (tip && tip.parent)
                {
                    Vector3 endpoint = tip.position + (tip.position - tip.parent.position) * .30f;
                    Vector3 contact = new Vector3(Mathf.Clamp(endpoint.x,keys.min.x+.012f,keys.max.x-.012f),
                        floor, Mathf.Clamp(endpoint.z,keys.min.z+.008f,keys.max.z-.008f));
                    Vector3 offset = Vector3.ClampMagnitude(contact - endpoint,.078f);
                    Vector3 elbow = wrist.position + actor.transform.right * (left ? -.20f : .20f) - Vector3.up * .11f;
                    AlignWrist(hand,wrist.position + offset * weight,elbow,weight * .72f);
                }
                return;
            }
            if (wrist && Mathf.Abs(correction) > .001f)
            {
                Vector3 elbowHint = wrist.position + actor.transform.right * (left ? -.20f : .20f) - Vector3.up * .11f;
                AlignWrist(hand,wrist.position + Vector3.up * (Mathf.Min(revised ? .042f : .035f,correction) * weight),
                    elbowHint,weight * (revised ? .83f : .12f));
            }
        }

        private void SetDeskRest(float time, float sleepWeight)
        {
            if (sleepWeight < .01f || deskBounds.size.sqrMagnitude == 0) return;
            float settle = Ease(60.95f, 63f, time) * (1 - Ease(70.75f, 73.1f, time));
            float surface = deskBounds.max.y;
            float edge = deskBounds.max.z;
            float middle = deskBounds.center.x;
            PlantForearm(HumanBodyBones.LeftHand, new Vector3(middle - .095f, surface + .053f, edge - .176f),
                new Vector3(middle + .145f, surface + .045f, edge - .055f), sleepWeight, settle);
            PlantForearm(HumanBodyBones.RightHand, new Vector3(middle + .105f, surface + .061f, edge - .133f),
                new Vector3(middle - .164f, surface + .046f, edge - .030f), sleepWeight, settle);
            // Rotate the neck within the recorded resting pose until the brow approaches the supported forearm.
            var neck = actor.GetBoneTransform(HumanBodyBones.Neck);
            var head = actor.GetBoneTransform(HumanBodyBones.Head);
            if (neck && head && settle > .04f)
            {
                Vector3 brow = head.position + head.forward*.084f;
                float down = Mathf.Clamp(brow.y - surface - .107f, 0f, .055f);
                Vector3 from = brow - neck.position;
                var correction = Quaternion.FromToRotation(from, from - Vector3.up * down);
                neck.rotation = Quaternion.RotateTowards(Quaternion.identity,correction,11f*settle) * neck.rotation;
                var spine = actor.GetBoneTransform(HumanBodyBones.UpperChest);
                if (spine) spine.rotation *= Quaternion.Euler(.33f * Mathf.Sin(time * 2.2f) * settle,0,0);
            }
        }

        private void PlantForearm(HumanBodyBones hand, Vector3 rest, Vector3 elbow, float approach, float settled)
        {
            var wrist = actor.GetBoneTransform(hand);
            if (!wrist) return;
            // Retain the recorded descent while keeping the wrist above the tabletop as it crosses its edge.
            var position = Vector3.Lerp(wrist.position, rest, settled);
            float overDesk = 1 - Ease(deskBounds.max.z - .035f, deskBounds.max.z + .015f, position.z);
            position.y += Mathf.Max(0, deskBounds.max.y + .031f - position.y) * overDesk * approach;
            if ((position - wrist.position).sqrMagnitude > .000001f)
                AlignWrist(hand, position, elbow, settled);
        }

        private void FitSeatContact(float lift)
        {
            if (lift <= .001f) return;
            var leftFoot = actor.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = actor.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftHand = actor.GetBoneTransform(HumanBodyBones.LeftHand);
            var rightHand = actor.GetBoneTransform(HumanBodyBones.RightHand);
            Vector3 leftAnkle = leftFoot.position, rightAnkle = rightFoot.position;
            Vector3 leftWrist = leftHand.position, rightWrist = rightHand.position;
            actor.transform.position += Vector3.up * lift;
            AlignLimb(actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg), leftFoot, leftAnkle, actor.transform.forward);
            AlignLimb(actor.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                actor.GetBoneTransform(HumanBodyBones.RightLowerLeg), rightFoot, rightAnkle, actor.transform.forward);
            AlignWrist(HumanBodyBones.LeftHand, leftWrist);
            AlignWrist(HumanBodyBones.RightHand, rightWrist);
        }

        private void AlignWrist(HumanBodyBones hand, Vector3 target, Vector3 support = default, float supportWeight = 0f)
        {
            bool left = hand == HumanBodyBones.LeftHand;
            AlignLimb(actor.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm),
                actor.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm),
                actor.GetBoneTransform(hand), target, left ? -actor.transform.right : actor.transform.right, support, supportWeight);
        }

        private static void AlignLimb(Transform upper, Transform hinge, Transform end, Vector3 target,
            Vector3 fallback, Vector3 support = default, float supportWeight = 0f)
        {
            float a = Vector3.Distance(upper.position, hinge.position);
            float b = Vector3.Distance(hinge.position, end.position);
            Vector3 delta = target - upper.position;
            if (Mathf.Min(a, b, delta.magnitude) < .01f) return;
            Vector3 direction = delta.normalized;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .003f, a + b - .003f);
            Quaternion orientation = end.rotation;
            Vector3 hint = Vector3.Lerp(hinge.position, support, supportWeight);
            Vector3 bend = Vector3.ProjectOnPlane(hint - upper.position, direction).normalized;
            if (bend.sqrMagnitude < .01f)
                bend = Vector3.ProjectOnPlane(fallback, direction).normalized;
            float along = (a * a - b * b + distance * distance) / (2 * distance);
            Vector3 nextHinge = upper.position + direction * along +
                bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(hinge.position - upper.position, nextHinge - upper.position) * upper.rotation;
            hinge.rotation = Quaternion.FromToRotation(end.position - hinge.position, target - hinge.position) * hinge.rotation;
            end.rotation = orientation;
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
            if (phoneSpill) phoneSpill.enabled = false;
            actor = null;
        }

        private static float Ease(float start, float end, float time) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));
    }
}




