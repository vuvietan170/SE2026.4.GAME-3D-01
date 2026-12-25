using System;
using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.Player
{
    public enum HeldProp { Flashlight, Key, Can, Decoy, Jammer, Cloak, Paper, Control, Battery }

    /// <summary>Actor-local humanoid contacts and impact markers; never owns inventory or gadget charges.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHeldItem : MonoBehaviour
    {
        public const string AuthoredLayer = "V13 Gadget Upper Body";
        public const string AuthoredIdleState = "Neutral";
        public const string DrinkState = "Drink";
        public const string ThrowState = "Throw Decoy";
        public const string InteractionLayer = "V14 Right Interaction";
        public const string LampPose = "Grip Lamp";
        public const string TablePickupPose = "Take Table Key";
        private static readonly int LampHash = Animator.StringToHash(InteractionLayer + "." + LampPose);
        private static readonly int TableHash = Animator.StringToHash(InteractionLayer + "." + TablePickupPose);
        private static readonly int ThrowHash = Animator.StringToHash(InteractionLayer + "." + ThrowState);
        public const string PaperState = "Read Paper";
        public const string UseControlState = "Operate Control";
        public const string BatteryState = "Replace Lamp Battery";
        private static readonly int AuthoredDrink = Animator.StringToHash(AuthoredLayer + "." + DrinkState);
        private static readonly int AuthoredThrow = Animator.StringToHash(AuthoredLayer + "." + ThrowState);
        private static readonly int AuthoredIdle = Animator.StringToHash(AuthoredLayer + "." + AuthoredIdleState);
        private static readonly int AuthoredPaper = Animator.StringToHash(AuthoredLayer + "." + PaperState);
        private static readonly int AuthoredControl = Animator.StringToHash(AuthoredLayer + "." + UseControlState);
        private static readonly int AuthoredBattery = Animator.StringToHash(AuthoredLayer + "." + BatteryState);
        private readonly Dictionary<HeldProp, GameObject> models = new();
        private readonly List<Material> materials = new();
        private Animator animator;
        private CharacterController actor;
        private SprintBudget budget;
        private Transform right, left, head, shoulder, elbow;
        private Transform leftShoulder, leftElbow;
        private Transform indexTip, thumbTip, middleKnuckle, indexKnuckle, littleKnuckle;
        private int interactionLayer = -1, interactionPose, actionLayer = -1;
        private bool floorPickup, tablePickup;
        private Vector3 gripCorrection;
        private float grabElapsed;
        private Vector3 lampGripAxis, lampGripNormal;
        private bool hasLampGrip;
        private GameObject batteryCell;
        private Light lamp;
        private PlayerMotionPresentation motion;
        private Vector3 elbowPosition;
        private readonly HumanBodyBones[] fingerBones = {
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
            HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
            HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal
        };
        private Transform[] fingerJoints;
        private Vector3[] flexAxis;
        private AnimatorUpdateMode previousMode;
        private bool paper, lampRequested, action, committed, evaluated, gripping;
        private int authoredLayer = -1, authoredState;
        private float authoredMarker;
        private bool observedAuthoredStart;
        private bool readingAuthored;
        private float elapsed, length, marker, weight;
        private HeldProp prop;
        private Vector3 reach;
        private Func<Vector3, bool> apply;
        private Func<bool> grab;
        private static readonly int OpenState = Animator.StringToHash("Open");
        private static readonly bool trace = Array.IndexOf(Environment.GetCommandLineArgs(), "-hus-flight-trace") >= 0;

        public bool Available => animator && animator.isHuman && right;
        public bool IsBusy => action;
        internal bool OwnsHandPose => action || paper || animator && BusyWithDoor();
        public bool HasBatteryGesture => animator && left && leftShoulder && leftElbow &&
            authoredLayer >= 0 && animator.HasState(authoredLayer, AuthoredBattery);
        public bool UsesInteractionPickup => interactionLayer >= 0;
        public bool CanUseKneelingPickup(Vector3 target) => motion && motion.CanUseKneelingPickup(target);
        public void BeginKneelingPickup() => motion.BeginKneelingPickup();
        public bool LampRequested { get => lampRequested; set => lampRequested = value; }
        public bool IsLighting => lamp && lamp.isActiveAndEnabled;
        public Light PresentationLamp => lamp;
        internal bool WantsLampPose => lampRequested && !paper && !action;
        internal bool OwnsAuthoredUpperBody => animator && authoredLayer >= 0 &&
            (authoredState != 0 || readingAuthored || animator.GetLayerWeight(authoredLayer) > .01f ||
             interactionLayer >= 0 && (interactionPose != 0 || tablePickup));
#if HUS_V7_VISUAL_REPLAY
        public bool MuteContactForReview { get; set; }
#endif

        public void Bind(CharacterController player, SprintBudget stamina)
        {
            if (actor) return;
            animator = GetComponent<Animator>();
            actor = player;
            budget = stamina;
            if (!animator || !animator.isHuman) return;
            right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            elbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            authoredLayer = animator.GetLayerIndex(AuthoredLayer);
            interactionLayer = animator.GetLayerIndex(InteractionLayer);
            indexTip = animator.GetBoneTransform(HumanBodyBones.RightIndexDistal);
            thumbTip = animator.GetBoneTransform(HumanBodyBones.RightThumbDistal);
            middleKnuckle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            indexKnuckle = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            littleKnuckle = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            TryGetComponent(out motion);
            BindFingers();
        }

        public void Read(bool open)
        {
            if (!Available || open == paper) return;
            if (open)
            {
                previousMode = animator.updateMode;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                readingAuthored = left && head && !action && authoredLayer >= 0 &&
                    animator.HasState(authoredLayer, AuthoredPaper);
                if (readingAuthored)
                {
                    animator.SetLayerWeight(authoredLayer, .02f);
                    animator.CrossFadeInFixedTime(AuthoredPaper, .14f, authoredLayer, 0f);
                }
            }
            else
            {
                animator.updateMode = previousMode;
                if (readingAuthored)
                {
                    readingAuthored = false;
                    animator.SetLayerWeight(authoredLayer, 0f);
                    animator.Play(AuthoredIdle, authoredLayer);
                }
            }
            paper = open;
        }

        /// <summary>Starts one contact; its callback is consumed at most once, after the IK evaluation.</summary>
        public bool Perform(HeldProp item, float duration, float contactTime, Func<Vector3, bool> onContact,
            Vector3 target = default, Func<bool> onGrab = null)
        {
            if (!Available || !budget || BusyWithDoor() || action || paper || budget.Gliding || budget.Landing) return false;
            prop = item;
            reach = target;
            marker = contactTime;
            length = duration;
            apply = onContact;
            grab = onGrab;
            elapsed = 0;
            committed = gripping = false;
            action = budget.HandlingItem = true;
            floorPickup = interactionLayer >= 0 && item == HeldProp.Key && CanUseKneelingPickup(target);
            tablePickup = interactionLayer >= 0 && item == HeldProp.Key && !floorPickup;
            gripCorrection = Vector3.zero;
            budget.PlantFeet = item == HeldProp.Key || item == HeldProp.Control;
            StartAuthoredAction(item);
            return true;
        }

        public bool TryReachControl(Vector3 target, Func<bool> onContact)
        {
            if (!Available || !shoulder || !elbow || authoredLayer < 0 ||
                !animator.HasState(authoredLayer, AuthoredControl)) return false;
            float reachLimit = Vector3.Distance(shoulder.position, elbow.position) +
                Vector3.Distance(elbow.position, right.position);
            Vector3 facing = Vector3.ProjectOnPlane(target - actor.transform.position, Vector3.up);
            if (Vector3.Distance(shoulder.position, target) > reachLimit * .94f ||
                Vector3.Angle(actor.transform.forward, facing) > 48f) return false;
            return Perform(HeldProp.Control, 1.2f, .45f, _ => onContact(), target);
        }

        public bool TryReplaceBattery(Func<bool> onContact) =>
            HasBatteryGesture && Perform(HeldProp.Battery, 1.1f, .55f, _ => onContact());

        private void StartAuthoredAction(HeldProp item)
        {
            int state = item switch
            {
                HeldProp.Can => AuthoredDrink,
                HeldProp.Decoy => interactionLayer >= 0 ? ThrowHash : AuthoredThrow,
                HeldProp.Control or HeldProp.Jammer => AuthoredControl,
                HeldProp.Battery => AuthoredBattery,
                _ => 0
            };
            int layer = state == ThrowHash ? interactionLayer : authoredLayer;
            if (state == 0 || layer < 0 || !animator.HasState(layer, state)) return;
            actionLayer = layer;
            authoredState = state;
            observedAuthoredStart = false;
            // Contact times are normalized to each authored take.
            authoredMarker = item == HeldProp.Can ? .57f : item is HeldProp.Decoy or HeldProp.Battery ? .55f : .46f;
            animator.SetLayerWeight(layer, .02f);
            animator.CrossFadeInFixedTime(state, .06f, layer, 0f);
            if (layer == interactionLayer) interactionPose = state;
            if (trace) Debug.Log("[HUS authored] start " + item);
        }

        public void ResetProps()
        {
            if (budget) budget.HandlingItem = budget.PlantFeet = false;
            action = committed = lampRequested = gripping = tablePickup = floorPickup = false;
            authoredState = 0;
            ResetInteractionHand();
            if (animator && authoredLayer >= 0) animator.SetLayerWeight(authoredLayer, 0f);
            apply = null;
            grab = null;
            Read(false);
            foreach (var model in models.Values) if (model) model.SetActive(false);
            if (batteryCell) batteryCell.SetActive(false);
        }

        public void CancelAction()
        {
            FinishAction();
            if (animator && authoredLayer >= 0) animator.SetLayerWeight(authoredLayer, 0f);
            ResetInteractionHand();
        }

        private void ResetInteractionHand()
        {
            interactionPose = 0;
            if (animator && interactionLayer >= 0) animator.SetLayerWeight(interactionLayer,0);
        }

        private void OnDisable() => ResetProps();

        private void Update()
        {
            evaluated = false;
            float dt = Time.deltaTime;
            if (dt <= 0 && !readingAuthored) return;
            if (authoredLayer >= 0)
            {
                float targetWeight = authoredState != 0 && actionLayer == authoredLayer || readingAuthored ? 1f : 0f;
                float previousWeight = animator.GetLayerWeight(authoredLayer);
                float nextWeight = Mathf.MoveTowards(previousWeight, targetWeight,
                    (readingAuthored ? Time.unscaledDeltaTime : dt) * 9f);
                animator.SetLayerWeight(authoredLayer, nextWeight);
                if (previousWeight > 0f && nextWeight == 0f)
                    animator.Play(AuthoredIdle, authoredLayer);
            }
            UpdateInteractionHand(dt);
            if (!action || dt <= 0) return;
            elapsed += dt;
            if (prop != HeldProp.Key || gripping) return;
            Vector3 horizontal = Vector3.ProjectOnPlane(reach - actor.transform.position, Vector3.up);
            if (horizontal.sqrMagnitude <= .04f) return;
            bool interaction = floorPickup || tablePickup;
            var facing = Quaternion.LookRotation(horizontal);
            if (interaction) facing *= Quaternion.Euler(0,-22,0);
            actor.transform.rotation = Quaternion.RotateTowards(actor.transform.rotation, facing, dt * 540);
            float stopDistance = floorPickup ? .21f : tablePickup ? .34f : .58f;
            if (horizontal.magnitude > stopDistance)
                actor.Move(horizontal.normalized * Mathf.Min(horizontal.magnitude - stopDistance, dt * (interaction ? 2.2f : 1.6f)));
        }

        private void UpdateInteractionHand(float dt)
        {
            if (interactionLayer < 0) return;
            bool ride = budget && (budget.Gliding || budget.Landing) || motion && motion.RideBlend > .02f;
            bool free = !ride && !BusyWithDoor() && (!motion || !motion.IsCaught && !motion.OwnsAirPose) &&
                budget && !budget.Hidden && !budget.HidingTransition && !budget.CrawlRequired;
            int desired = action && authoredState == ThrowHash ? ThrowHash : tablePickup && action ? TableHash :
                free && WantsLampPose ? LampHash : 0;
            if (desired != 0 && interactionPose != desired)
            {
                interactionPose = desired;
                animator.CrossFadeInFixedTime(desired,.11f,interactionLayer,0);
            }
            float blend = animator.GetLayerWeight(interactionLayer);
            animator.SetLayerWeight(interactionLayer,Mathf.MoveTowards(blend,desired == 0 ? 0 : 1,dt*10f));
            if (desired == 0 && blend <= .001f) interactionPose = 0;
        }

        private void LateUpdate()
        {
            if (!Available) return;
            bool authored = authoredState != 0;
            var authoredSample = authored ? animator.GetCurrentAnimatorStateInfo(actionLayer) : default;
            bool onAuthoredState = authored && authoredSample.fullPathHash == authoredState;
            if (onAuthoredState && !observedAuthoredStart && authoredSample.normalizedTime < authoredMarker)
            {
                observedAuthoredStart = true;
                if (trace) Debug.Log(FormattableString.Invariant(
                    $"[HUS authored] entered {prop} phase={authoredSample.normalizedTime:F3} length={authoredSample.length:F2}"));
            }
            bool atContact = authored
                ? observedAuthoredStart && onAuthoredState && authoredSample.normalizedTime >= authoredMarker
                : elapsed >= marker && evaluated;
            bool contactPickup = tablePickup || floorPickup;
            if (action && contactPickup && !gripping && elapsed >= GripTime * .55f && elapsed < marker+.16f && evaluated && Time.deltaTime > 0)
                gripCorrection = Vector3.ClampMagnitude(gripCorrection + (reach - KeyPinch()) * Mathf.Min(.27f,Time.deltaTime*16f),.26f);
            bool reached = !contactPickup || Vector3.Distance(KeyPinch(),reach) <= .065f;
            if (action && grab != null && elapsed >= GripTime && evaluated && Time.deltaTime > 0 && (reached || elapsed >= marker+(contactPickup ? .16f : 0)))
            {
                var grasp = grab;
                grab = null;
                // Keep the original gameplay path when a level prop is out of anatomical reach.
                gripping = reached && grasp();
                grabElapsed = elapsed;
                if (trace && contactPickup)
                    Debug.Log(FormattableString.Invariant($"[HUS V14] Key mode={(floorPickup ? "floor" : "table")} gap={Vector3.Distance(KeyPinch(),reach):F3} target={reach} grip={gripping}"));
                if (!gripping && reached) FinishAction();
                if (gripping && trace) Debug.Log("[HUS grip] Key scene=" + actor.gameObject.scene.name);
            }
            if (action && !committed && atContact && (!contactPickup || grab == null) && Time.deltaTime > 0)
            {
                var callback = apply;
                apply = null;
                committed = true;
                if (callback == null || !callback(right.position)) FinishAction();
                else if (trace)
                {
                    Debug.Log("[HUS contact] " + prop + " scene=" + actor.gameObject.scene.name);
                    if (authored) Debug.Log(FormattableString.Invariant(
                        $"[HUS authored] contact {prop} phase={authoredSample.normalizedTime:F3} elapsed={elapsed:F3} weight={animator.GetLayerWeight(actionLayer):F2}"));
                }
            }
            if (action && (authored ? observedAuthoredStart && onAuthoredState && authoredSample.normalizedTime >= .98f || elapsed > 4f
                : elapsed >= length)) FinishAction();

            var wanted = CurrentProp();
            bool replacing = wanted == HeldProp.Flashlight && action && prop == HeldProp.Battery;
            if (wanted.HasValue) EnsureModel(wanted.Value);
            foreach (var item in models) item.Value.SetActive(item.Key == wanted);
            if (replacing && !batteryCell) CreateBatteryCell();
            if (batteryCell) batteryCell.SetActive(replacing && !committed);
            if (wanted == HeldProp.Paper && readingAuthored)
                PlaceDocument(models[HeldProp.Paper].transform);
            if (wanted == HeldProp.Key && contactPickup)
                models[HeldProp.Key].transform.position = KeyPinch();
            if (lamp)
            {
                bool lightOn = wanted == HeldProp.Flashlight && !replacing;
                if (lightOn || replacing)
                {
                    var flashlight = models[HeldProp.Flashlight].transform;
                    if (interactionLayer >= 0 && hasLampGrip) PlaceLamp(flashlight);
                    else flashlight.rotation = Quaternion.LookRotation(actor.transform.forward - Vector3.up * .065f);
                }
                if (trace && lightOn && !lamp.enabled)
                    Debug.Log($"[HUS light] scene={actor.gameObject.scene.name} rightHand={models[HeldProp.Flashlight].transform.parent == right} aim={Vector3.Dot(lamp.transform.forward, actor.transform.forward):F3}");
                lamp.enabled = lightOn;
            }
        }

        private void CreateBatteryCell()
        {
            batteryCell = new GameObject("Lamp battery in left hand");
            var grip = batteryCell.transform;
            grip.SetParent(left, false);
            Vector3 scale = left.lossyScale;
            grip.localScale = new Vector3(1 / Mathf.Max(.001f, Mathf.Abs(scale.x)),
                1 / Mathf.Max(.001f, Mathf.Abs(scale.y)), 1 / Mathf.Max(.001f, Mathf.Abs(scale.z)));
            grip.localPosition = Vector3.Scale(grip.localScale, Vector3.forward * .033f);
            Cylinder(batteryCell, Material(new Color(.59f, .34f, .15f), .55f, .34f),
                Vector3.zero, new Vector3(.017f, .024f, .017f), true);
        }

        private void PlaceDocument(Transform document)
        {
            Vector3 across = (right.position - left.position).normalized;
            Vector3 middle = (right.position + left.position) * .5f;
            Vector3 normal = Vector3.ProjectOnPlane(head.position - middle, across).normalized;
            Vector3 forward = Vector3.Cross(across, normal);
            if (forward.sqrMagnitude < .01f) return;
            Quaternion rotation = Quaternion.LookRotation(forward, normal);
            // The existing page mesh is offset because its origin was the right-hand grip.
            Vector3 pageCenter = middle + forward * .07f;
            document.SetPositionAndRotation(pageCenter - rotation * new Vector3(-.106f, .002f, .071f), rotation);
        }

        private void FinishAction()
        {
            action = false;
            authoredState = 0;
            actionLayer = -1;
            tablePickup = floorPickup = false;
            apply = null;
            grab = null;
            if (budget) budget.HandlingItem = budget.PlantFeet = false;
        }

        private bool BusyWithDoor() => animator.GetCurrentAnimatorStateInfo(0).shortNameHash == OpenState ||
            animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == OpenState;

        private HeldProp? CurrentProp()
        {
            if (!budget || motion && motion.IsCaught || budget.Hidden || budget.HidingTransition ||
                budget.Gliding || budget.Landing || BusyWithDoor()) return null;
            if (paper) return readingAuthored && (animator.GetLayerWeight(authoredLayer) < .8f ||
                animator.GetCurrentAnimatorStateInfo(authoredLayer).fullPathHash != AuthoredPaper) ? null : HeldProp.Paper;
            if (action)
            {
                if (prop == HeldProp.Battery) return HeldProp.Flashlight;
                if (prop == HeldProp.Control || prop == HeldProp.Key && !gripping || (prop == HeldProp.Decoy || prop == HeldProp.Cloak) && committed)
                    return null;
                return prop;
            }
            return lampRequested ? HeldProp.Flashlight : null;
        }

        private void OnAnimatorIK(int layer)
        {
#if HUS_V7_VISUAL_REPLAY
            if (MuteContactForReview) return;
#endif
            if (motion && motion.IsCaught || !Available) return;
            if (layer == interactionLayer && interactionPose == LampHash && WantsLampPose && !BusyWithDoor())
            {
                AimAuthoredLamp();
                return;
            }
            if (action && (tablePickup && layer == interactionLayer || floorPickup && layer == 0))
            {
                AimKeyPickup();
                return;
            }
            if (action && prop == HeldProp.Battery && layer == authoredLayer)
            {
                var state = animator.GetCurrentAnimatorStateInfo(layer);
                if (state.fullPathHash != AuthoredBattery || !models.TryGetValue(HeldProp.Flashlight, out var flashlight))
                    return;
                Vector3 cap = flashlight.transform.TransformPoint(Vector3.back * .058f);
                float limb = Vector3.Distance(leftShoulder.position, leftElbow.position) +
                    Vector3.Distance(leftElbow.position, left.position);
                float phase = state.normalizedTime;
                float blend = Mathf.InverseLerp(.18f, .42f, phase) * (1f - Mathf.InverseLerp(.58f, .83f, phase));
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, blend);
                animator.SetIKPosition(AvatarIKGoal.LeftHand,
                    leftShoulder.position + Vector3.ClampMagnitude(cap - leftShoulder.position, limb * .94f));
                return;
            }
            if (action && prop == HeldProp.Control && layer == authoredLayer)
            {
                var state = animator.GetCurrentAnimatorStateInfo(layer);
                if (state.fullPathHash != AuthoredControl || !shoulder || !elbow) return;
                float phase = state.normalizedTime;
                float blend = Mathf.InverseLerp(.23f, .40f, phase) * (1f - Mathf.InverseLerp(.50f, .68f, phase));
                float limb = Vector3.Distance(shoulder.position, elbow.position) +
                    Vector3.Distance(elbow.position, right.position);
                var index = animator.GetBoneTransform(HumanBodyBones.RightIndexDistal);
                Vector3 fingertip = index ? index.position - right.position : Vector3.zero;
                Vector3 desired = reach - Vector3.ClampMagnitude(fingertip,.16f);
                Vector3 controlGrip = shoulder.position + Vector3.ClampMagnitude(desired - shoulder.position, limb * .94f);
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, blend);
                animator.SetIKPosition(AvatarIKGoal.RightHand, controlGrip);
                animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow,blend*.36f);
                animator.SetIKHintPosition(AvatarIKHint.RightElbow,
                    elbow.position + actor.transform.right*.11f - Vector3.up*.045f);
                return;
            }
            if (layer != 0 || !Available || !budget ||
                (motion && (budget.Gliding || budget.Landing || motion.RideBlend > .02f))) return;
            if (OwnsAuthoredUpperBody || interactionLayer >= 0 &&
                (tablePickup || animator.GetLayerWeight(interactionLayer) > .01f))
            {
                weight = 0;
                return;
            }
            if (motion && motion.OwnsAirPose && WantsLampPose)
            {
                // Keep the prop attached. The authored air phase owns the arm unless
                // there is an explicit held-item interaction to resolve.
                weight = 0f;
                if (interactionLayer < 0) CurlFingers(HeldProp.Flashlight, .6f);
                return;
            }
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
            var body = actor.transform;
            var forward = body.forward;
            var lateral = body.right;
            if (budget.Gliding || budget.Landing)
            {
                Vector3 foot = actor.bounds.center;
                foot.y = actor.bounds.min.y + .16f;
                SetFoot(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, foot + lateral*.19f + forward*.16f, forward, 1);
                SetFoot(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, foot - lateral*.18f - forward*.21f, forward, 1);
                SetHand(AvatarIKGoal.RightHand, hips.position + forward*.29f + lateral*.27f - Vector3.up*.08f, Quaternion.LookRotation(forward), .9f);
                SetHand(AvatarIKGoal.LeftHand, hips.position + forward*.31f - lateral*.26f - Vector3.up*.12f, Quaternion.LookRotation(forward), .9f);
                weight = 0;
                return;
            }

            bool door = BusyWithDoor();
            var current = CurrentProp();
            if ((!door || interactionLayer < 0) && (door || current.HasValue)) CurlFingers(door ? HeldProp.Flashlight : current.Value, door ? .74f : weight);
            float targetWeight = current.HasValue || action && !door ? 1 : 0;
            weight = door ? 0 : Mathf.MoveTowards(weight, targetWeight, Time.unscaledDeltaTime * 9);
            if (weight <= .001f || !chest) return;
            Vector3 target = chest.position + forward*.32f + lateral*.20f - Vector3.up*.14f;
            Quaternion rotation = Quaternion.LookRotation(forward + Vector3.up*.04f, Vector3.up);
            HeldProp item = action ? prop : current ?? HeldProp.Flashlight;
            if (item == HeldProp.Paper)
            {
                target = chest.position + forward*.35f + lateral*.115f - Vector3.up*.07f;
                rotation = Quaternion.LookRotation(forward + Vector3.up*.27f, Vector3.up);
                SetHand(AvatarIKGoal.LeftHand, target - lateral*.204f + forward*.033f,
                    rotation * Quaternion.Euler(0,12,0), weight*.93f);
            }
            else if (action && item == HeldProp.Key)
            {
                float t = gripping ? Mathf.InverseLerp(GripTime, length, elapsed) : 1 - Mathf.InverseLerp(0, GripTime, elapsed);
                target = Vector3.Lerp(target, reach, Mathf.SmoothStep(0, 1, t));
                rotation = Quaternion.LookRotation(forward - Vector3.up*.38f);
            }
            else if (action && item == HeldProp.Can)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                float t = elapsed <= marker ? Mathf.InverseLerp(0, marker, elapsed) : 1 - Mathf.InverseLerp(marker+.14f, length, elapsed);
                target = Vector3.Lerp(target, head.position + forward*.15f - Vector3.up*.09f, Mathf.SmoothStep(0, 1, t));
                rotation *= Quaternion.Euler(-62*t, 0, 0);
            }
            else if (action && item == HeldProp.Decoy)
            {
                float t = Mathf.InverseLerp(marker*.35f, marker, elapsed);
                target = Vector3.Lerp(chest.position - forward*.15f + lateral*.33f + Vector3.up*.29f,
                    chest.position + forward*.49f + lateral*.11f + Vector3.up*.11f, Mathf.SmoothStep(0, 1, t));
            }
            else if (action && item == HeldProp.Cloak)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                float lift = committed ? 1f - Mathf.InverseLerp(marker, length, elapsed) :
                    Mathf.InverseLerp(0f, marker, elapsed);
                float reachWeight = Mathf.SmoothStep(0f, 1f, lift);
                Vector3 fold = chest.position + forward * .32f + Vector3.up * .03f;
                Vector3 crown = head.position + forward * .095f + Vector3.up * .14f;
                Vector3 center = Vector3.Lerp(fold, crown, reachWeight);
                target = center + lateral * .19f;
                rotation = Quaternion.LookRotation(forward + Vector3.up * (.48f * reachWeight));
                SetHand(AvatarIKGoal.LeftHand, center - lateral * .19f, rotation, weight * .9f);
                animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, weight * .75f);
                animator.SetIKHintPosition(AvatarIKHint.LeftElbow,
                    chest.position - lateral * .39f + forward * .04f - Vector3.up * .08f);
            }
            else if (item == HeldProp.Flashlight && motion)
            {
                float pace = Mathf.Clamp01(motion.Speed / 6.4f);
                target += lateral * (.025f * pace) - Vector3.up * (.095f * pace) + forward*.024f;
            }
            Vector3 hint = chest.position + lateral * .39f - Vector3.up * .25f - forward * .09f;
            elbowPosition = elbowPosition == Vector3.zero || (elbowPosition - hint).sqrMagnitude > 1
                ? hint : Vector3.Lerp(elbowPosition, hint, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 18));
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, .72f * weight);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow, elbowPosition);
            SetHand(AvatarIKGoal.RightHand, target, rotation, weight);
            evaluated = true;
        }

        private Vector3 KeyPinch() =>
            indexTip && thumbTip ? Vector3.Lerp(indexTip.position,thumbTip.position,.42f) : right.position;

        private void AimKeyPickup()
        {
            float approach = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,GripTime,elapsed));
            if (gripping) approach *= 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(grabElapsed,length,elapsed));
            if (floorPickup) animator.bodyPosition -= Vector3.up * (.15f*approach);
            else if (shoulder)
            {
                Vector3 towardKey = Vector3.ProjectOnPlane(reach-shoulder.position,Vector3.up).normalized;
                animator.bodyPosition += (towardKey*.032f-Vector3.up*.083f)*approach;
            }
            var offset = Vector3.ClampMagnitude(KeyPinch() - right.position,.11f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand,approach);
            animator.SetIKPosition(AvatarIKGoal.RightHand,reach+gripCorrection-offset+Vector3.up*(.008f+.07f*(1-approach)));
            if (elbow)
            {
                animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow,approach*.30f);
                animator.SetIKHintPosition(AvatarIKHint.RightElbow,elbow.position+actor.transform.right*.14f);
            }
            evaluated = true;
        }

        private void AimAuthoredLamp()
        {
            if (!indexKnuckle || !littleKnuckle || !middleKnuckle || !thumbTip) return;
            if (!hasLampGrip)
            {
                if (animator.GetCurrentAnimatorStateInfo(interactionLayer).fullPathHash != LampHash) return;
                var axis = (indexKnuckle.position-littleKnuckle.position).normalized;
                var acrossPalm = Vector3.Cross(axis,middleKnuckle.position-right.position).normalized;
                if (Vector3.Dot(acrossPalm,thumbTip.position-middleKnuckle.position)<0) acrossPalm=-acrossPalm;
                lampGripAxis = right.InverseTransformDirection(axis);
                lampGripNormal = right.InverseTransformDirection(acrossPalm);
                hasLampGrip = true;
            }
            Quaternion reference = animator.GetIKRotation(AvatarIKGoal.RightHand);
            Vector3 barrel = right.TransformDirection(lampGripAxis);
            Vector3 aim = (actor.transform.forward-Vector3.up*.16f).normalized;
            if (Vector3.Dot(barrel,aim)<0) aim=-aim;
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand,.90f);
            animator.SetIKRotation(AvatarIKGoal.RightHand,Quaternion.FromToRotation(barrel,aim)*reference);
        }

        private void PlaceLamp(Transform flashlight)
        {
            Vector3 axis = right.TransformDirection(lampGripAxis);
            if (Vector3.Dot(axis,actor.transform.forward)<0) axis=-axis;
            flashlight.SetPositionAndRotation(Vector3.Lerp(right.position,middleKnuckle.position,.72f) +
                right.TransformDirection(lampGripNormal)*.021f,Quaternion.LookRotation(axis,middleKnuckle.position-right.position));
        }

        private void BindFingers()
        {
            if (!right) return;
            fingerJoints = new Transform[fingerBones.Length];
            flexAxis = new Vector3[fingerBones.Length];
            var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var pinky = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            var middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (!index || !pinky || !middle) return;
            Vector3 towardPalm = Vector3.Cross(middle.position - right.position, pinky.position - index.position).normalized;
            for (int i = 0; i < fingerBones.Length; i++)
            {
                var joint = animator.GetBoneTransform(fingerBones[i]);
                if (!joint) continue;
                Vector3 direction = joint.childCount > 0 ? joint.GetChild(0).position - joint.position : joint.position - joint.parent.position;
                fingerJoints[i] = joint;
                flexAxis[i] = joint.InverseTransformDirection(Vector3.Cross(direction.normalized, towardPalm).normalized);
            }
        }

        private void CurlFingers(HeldProp item, float blend)
        {
            if (fingerJoints == null || blend <= .001f) return;
            float bend = item == HeldProp.Paper ? 24 : item == HeldProp.Can ? 48 : item == HeldProp.Key ? 54 : 42;
            for (int i = 0; i < fingerJoints.Length; i++)
            {
                if (!fingerJoints[i] || flexAxis[i].sqrMagnitude < .01f) continue;
                float amount = i >= 12 ? .47f : i % 3 == 1 ? 1 : .71f;
                animator.SetBoneLocalRotation(fingerBones[i], fingerJoints[i].localRotation *
                    Quaternion.AngleAxis(blend * bend * amount, flexAxis[i]));
            }
        }

        private float GripTime => Mathf.Max(.1f, marker - .22f);

        private void SetHand(AvatarIKGoal goal, Vector3 position, Quaternion rotation, float amount)
        {
            animator.SetIKPositionWeight(goal, amount);
            animator.SetIKRotationWeight(goal, amount*.88f);
            animator.SetIKPosition(goal, position);
            animator.SetIKRotation(goal, rotation);
        }

        private void SetFoot(AvatarIKGoal goal, AvatarIKHint hint, Vector3 point, Vector3 forward, float amount)
        {
            SetHand(goal, point, Quaternion.LookRotation(forward, Vector3.up), amount);
            animator.SetIKHintPositionWeight(hint, .8f);
            animator.SetIKHintPosition(hint, point + forward*.30f + Vector3.up*.40f);
        }

        private void EnsureModel(HeldProp item)
        {
            if (models.ContainsKey(item)) return;
            var root = new GameObject("Tay phải • " + item);
            root.transform.SetParent(right, false);
            var scale = right.lossyScale;
            root.transform.localScale = new Vector3(1/Mathf.Max(.0001f, Mathf.Abs(scale.x)),
                1/Mathf.Max(.0001f, Mathf.Abs(scale.y)),1/Mathf.Max(.0001f, Mathf.Abs(scale.z)));
            root.transform.localPosition = Vector3.Scale(root.transform.localScale, new Vector3(0, .012f, .043f));
            models.Add(item, root);
            var grip = Material(new Color(.065f,.078f,.092f), .08f, .33f);
            var metal = Material(new Color(.38f,.40f,.42f), .68f, .37f);
            switch (item)
            {
                case HeldProp.Flashlight:
                    if (!AttachVisual(root, "V26/Flashlight"))
                    {
                        Cylinder(root, grip, Vector3.forward*.015f, new Vector3(.049f,.081f,.049f), true);
                        Cylinder(root, metal, Vector3.forward*.097f, new Vector3(.068f,.024f,.068f), true);
                        var glass = Material(new Color(.55f,.68f,.73f), .35f, .21f);
                        Cylinder(root, glass, Vector3.forward*.122f, new Vector3(.054f,.003f,.054f), true);
                    }
                    var emitter = new GameObject("Đèn pin • chùm sáng");
                    emitter.transform.SetParent(root.transform,false);
                    emitter.transform.localPosition = Vector3.forward*.133f;
                    lamp=emitter.AddComponent<Light>(); lamp.type=LightType.Spot;
                    lamp.range=17; lamp.spotAngle=52; lamp.innerSpotAngle=31; lamp.intensity=6.7f;
                    lamp.color=new Color(1,.92f,.81f); lamp.shadows=LightShadows.None;
                    lamp.enabled=false;
                    break;
                case HeldProp.Can:
                    if (AttachVisual(root, "V27/EnergyDrink")) break;
                    Cylinder(root,Material(new Color(.5f,.14f,.057f),.48f,.45f),Vector3.zero,new Vector3(.065f,.059f,.065f),false);
                    Cylinder(root,metal,Vector3.up*.057f,new Vector3(.064f,.003f,.064f),false);
                    Cylinder(root,metal,Vector3.down*.057f,new Vector3(.062f,.003f,.062f),false);
                    Shape(root,PrimitiveType.Cube,grip,new Vector3(0,.062f,.012f),new Vector3(.016f,.004f,.024f));
                    break;
                case HeldProp.Key:
                    var brass=Material(new Color(.49f,.34f,.14f),.80f,.32f);
                    Cylinder(root,brass,Vector3.zero,new Vector3(.034f,.003f,.034f),false);
                    Shape(root,PrimitiveType.Cube,brass,Vector3.forward*.040f,new Vector3(.013f,.006f,.068f));
                    Shape(root,PrimitiveType.Cube,brass,new Vector3(.011f,0,.067f),new Vector3(.017f,.006f,.014f));
                    break;
                case HeldProp.Paper:
                    var ivory=Material(new Color(.78f,.73f,.61f),0,.13f);
                    Shape(root,PrimitiveType.Cube,ivory,new Vector3(-.106f,.002f,.071f),new Vector3(.205f,.004f,.277f));
                    for(int i=0;i<7;i++) Shape(root,PrimitiveType.Cube,grip,new Vector3(-.103f,.004f,.02f+i*.028f),new Vector3(.125f,.0005f,.0018f));
                    break;
                case HeldProp.Cloak:
                    var cloth = Material(new Color(.44f,.51f,.53f),0,.25f);
                    Shape(root,PrimitiveType.Cube,cloth,new Vector3(0,.008f,.035f),new Vector3(.176f,.024f,.141f));
                    Shape(root,PrimitiveType.Cube,cloth,new Vector3(.007f,.026f,.039f),new Vector3(.143f,.018f,.123f));
                    break;
                default:
                    if (item == HeldProp.Jammer && AttachVisual(root, "V26/Jammer")) break;
                    Shape(root,PrimitiveType.Cube,grip,Vector3.forward*.019f,new Vector3(.068f,.041f,.113f));
                    Shape(root,PrimitiveType.Cube,metal,new Vector3(0,.021f,.015f),new Vector3(.061f,.007f,.093f));
                    var diode=Material(item==HeldProp.Jammer?new Color(.14f,.56f,.38f):new Color(.68f,.22f,.09f),.24f,.45f);
                    Shape(root,PrimitiveType.Cube,diode,new Vector3(.015f,.027f,.039f),new Vector3(.017f,.005f,.019f));
                    if(item==HeldProp.Jammer) Shape(root,PrimitiveType.Cube,metal,new Vector3(-.023f,.006f,.092f),new Vector3(.009f,.009f,.082f));
                    break;
            }
        }

        private static bool AttachVisual(GameObject root, string resourcePath)
        {
            var visual = Resources.Load<GameObject>(resourcePath);
            if (!visual) return false;
            Instantiate(visual, root.transform, false);
            return true;
        }

        private Material Material(Color color,float metal,float smooth)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material=new Material(shader);
            material.color=color; material.SetFloat("_Metallic",metal);material.SetFloat("_Smoothness",smooth);
            materials.Add(material);
            return material;
        }

        private static GameObject Shape(GameObject root,PrimitiveType type,Material material,Vector3 position,Vector3 size)
        {
            var shape=GameObject.CreatePrimitive(type);
            shape.transform.SetParent(root.transform,false);
            shape.transform.localPosition=position;shape.transform.localScale=size;
            shape.GetComponent<Renderer>().sharedMaterial=material;
            var collider=shape.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            return shape;
        }

        private static void Cylinder(GameObject root,Material mat,Vector3 loc,Vector3 size,bool forward)
        {
            var shape=Shape(root,PrimitiveType.Cylinder,mat,loc,size);
            if(forward)shape.transform.localRotation=Quaternion.Euler(90,0,0);
        }

        private void OnDestroy()
        {
            foreach (var material in materials) if (material) Destroy(material);
        }
    }
}
