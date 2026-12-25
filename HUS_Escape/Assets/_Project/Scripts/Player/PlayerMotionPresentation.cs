using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.Player
{
    /// <summary>Chooses full-body motion and resolves the visual carpet against the animated rider.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerMotionPresentation : MonoBehaviour
    {
        private static readonly int Pace = Animator.StringToHash("MotionPace");
        private static readonly int Open = Animator.StringToHash("Open");
        private static readonly int Grab = Animator.StringToHash("GrabTorch");
        private static readonly int Ground = Animator.StringToHash("Locomotion");
        private static readonly int InvectorGround = Animator.StringToHash("Free Locomotion");
        private const string InvectorGroundState = "Base Layer.Locomotion.Free Locomotion.Free Locomotion";
        private const string AuthoredRideState = "Authored Ride";
        public const string InteractionRideState = "V14 Flight";
        public const string PolishedCrouchState = "V15 Low Locomotion";
        public const string RideDriveParameter = "V14 Ride Drive";
        public const string RideTurnParameter = "V14 Ride Turn";
        public const string RideLandingParameter = "V14 Ride Landing";
        private static readonly int RideDrive = Animator.StringToHash(RideDriveParameter);
        private static readonly int RideTurn = Animator.StringToHash(RideTurnParameter);
        private static readonly int RideLanding = Animator.StringToHash(RideLandingParameter);
        public const string GroundPickupState = "Kneeling Pickup";
        private const string CrouchEnter = "Crouch Enter";
        private const string CrouchExit = "Crouch Exit";
        private const string CrawlEnter = "Crawl Enter";
        private const string CrawlIdle = "Crawl Idle";
        private const string CrawlForward = "Crawl Forward";
        private const string CrawlExit = "Crawl Exit";
        private static readonly int Low = Animator.StringToHash("Low Locomotion");
        private const string Layer = "Base Layer.";
        private static readonly int CarryStyle = Animator.StringToHash("CarryStyle");
        private static readonly bool trace = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-hus-motion-trace") >= 0;
        private Animator rig;
        private CharacterController actor;
        private PlayerController controller;
        private PlayerHeldItem hands;
        private Transform leftFoot, rightFoot;
        private readonly Quaternion[,] rawDigits = new Quaternion[2,8];
        private readonly Transform[] wrists = new Transform[2];
        private readonly Transform[] forearms = new Transform[2];
        private readonly Quaternion[] authoredWrist = new Quaternion[2];
        private readonly bool[] wristAdjusted = new bool[2];
        private readonly bool[,] adjustedDigits = new bool[2,8];
        private readonly Transform[,] idleDigits = new Transform[2,8];
        private readonly float[] digitBends = { 6, 4, 8, 5, 11, 7, 14, 8 };
        private SkinnedMeshRenderer[] riderMeshes;
        private Mesh contactMesh;
        private readonly List<Vector3> contactVertices = new();
        private SprintBudget budget;
        private int strideLayer = -1;
        private Vector3 lastPosition, localVelocity, previousVelocity;
        private readonly RaycastHit[] stairHits = new RaycastHit[8];
        private float stairsWeight;
        private float lastYaw, currentYawRate, airTime, landingTime, shockUntil;
        private float lastTracedHeight = float.NaN;
        private float rideAge, rideExit, forwardAcceleration, driveTimer, brakeTimer;
        private bool threatened, airborne, descending, caught;
        private MinhAnFacialTrack face;
        private float packSwing, packTwist;
        [SerializeField] private Bounds[] authoredStairTreads;
        private AnimatorUpdateMode beforeCaught;
        private string pose;
        private float previousStepTime;
        private float lastStepAt = float.NegativeInfinity;
        private float turnMotionUntil;
        private int stepState;
        private bool authoredRide, interactionRide, polishedCrouch;
        private bool authoredLowPose, authoredCrawl, authoredPickup;
        private float standingHeight;
        public float RideBlend { get; private set; }
        public Quaternion RideBank { get; private set; } = Quaternion.identity;
        public float Speed { get; private set; }
        public bool IsCaught => caught;
        public event System.Action<float> StepContact;
        internal bool OwnsAirPose => airborne || landingTime > 0f || controller && controller.IsPreparingJump;
#if HUS_V7_VISUAL_REPLAY
        public bool MuteCarryForReview { get; set; }
        public bool MuteMotionIKForReview { get; set; }
#endif

        internal static bool Supports(Animator animator)
        {
            if (!animator || !animator.isHuman || !animator.runtimeAnimatorController) return false;
            foreach (var parameter in animator.parameters)
                if (parameter.nameHash == Pace) return true;
            return false;
        }

        internal void Bind(Animator animator, CharacterController mover, PlayerController owner)
        {
            rig = animator;
            wrists[0]=rig.GetBoneTransform(HumanBodyBones.LeftHand);
            wrists[1]=rig.GetBoneTransform(HumanBodyBones.RightHand);
            forearms[0]=rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            forearms[1]=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            CacheFreeHand(0, HumanBodyBones.LeftIndexProximal);
            CacheFreeHand(1, HumanBodyBones.RightIndexProximal);
            actor = mover;
            standingHeight = actor.height;
            controller = owner;
            lastPosition = actor.transform.position;
            lastYaw = actor.transform.eulerAngles.y;
            strideLayer = rig.GetLayerIndex("Carry Upper Body");
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            authoredRide = HasPose(AuthoredRideState);
            interactionRide = HasPose(InteractionRideState);
            polishedCrouch = HasPose(PolishedCrouchState);
            authoredLowPose = HasPose(CrouchEnter) && HasPose(CrouchExit);
            authoredCrawl = HasPose(CrawlEnter) && HasPose(CrawlIdle) && HasPose(CrawlForward) && HasPose(CrawlExit);
            authoredPickup = HasPose(GroundPickupState);
            if (authoredRide)
            {
                leftFoot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = rig.GetBoneTransform(HumanBodyBones.RightFoot);
                riderMeshes = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                authoredRide = leftFoot && rightFoot && riderMeshes.Length > 0;
            }
        }

        /// <summary>Fits the visual deck below the currently evaluated skinned rider.</summary>
        public bool TryGetAuthoredRideDeck(out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (caught || !actor) return false;
            if (interactionRide)
            {
                position = actor.bounds.center;
                position.y = actor.bounds.min.y + .035f;
                rotation = actor.transform.rotation * RideBank;
                return true;
            }
            if (!authoredRide || !leftFoot || !rightFoot) return false;

            if (!contactMesh) contactMesh = new Mesh { name = "Runtime carpet contact" };
            position = (leftFoot.position + rightFoot.position) * .5f;
            // Retain the flight bank, then fit the surface to the evaluated stance.
            // Deck tilt never feeds back into the avatar or the CharacterController.
            rotation = actor.transform.rotation * Quaternion.Slerp(Quaternion.identity, RideBank, .45f);
            Vector3 normal = rotation * Vector3.up;
            float floor = float.PositiveInfinity;
            foreach (var skin in riderMeshes)
            {
                if (!skin || !skin.enabled || !skin.gameObject.activeInHierarchy || !skin.sharedMesh) continue;
                skin.BakeMesh(contactMesh);
                contactMesh.GetVertices(contactVertices);
                Matrix4x4 toWorld = skin.localToWorldMatrix;
                Vector3 localNormal = toWorld.transpose.MultiplyVector(normal);
                float origin = Vector3.Dot(normal, toWorld.GetColumn(3));
                foreach (var vertex in contactVertices)
                    floor = Mathf.Min(floor, origin + Vector3.Dot(localNormal, vertex));
            }
            if (float.IsPositiveInfinity(floor)) return false;
            // The textile surface is 2.5 mm below its prefab origin. Leave 5 mm of clearance.
            position += normal * (floor - Vector3.Dot(normal, position) - .0025f);
            return true;
        }

        private void OnDestroy()
        {
            if (contactMesh) Destroy(contactMesh);
        }

        public void SetThreat(bool seen)
        {
            if (seen && !threatened) shockUntil = Time.time + .38f;
            threatened = seen;
        }

        public void ReactCaught()
        {
            if (!rig || caught) return;
            caught = true;
            if (!hands) TryGetComponent(out hands);
            if (hands) hands.CancelAction();
            ResetAir();
            RideBlend = rideAge = rideExit = 0;
            RideBank = Quaternion.identity;
            if (strideLayer >= 0) rig.SetLayerWeight(strideLayer, 0);
            beforeCaught = rig.updateMode;
            rig.updateMode = AnimatorUpdateMode.UnscaledTime;
            rig.CrossFadeInFixedTime(Layer + "Caught", .09f, 0);
            if (trace) Debug.Log("[HUS pose] Caught");
        }

        private void OnDisable()
        {
            ReleaseFreeHands();
            if (caught && rig) rig.updateMode = beforeCaught;
            caught = false;
            ResetAir();
            pose = null;
            stepState = 0;
            turnMotionUntil = 0f;
        }

        private float crouchContactBlend;

        private void Update()
        {
            ReleaseFreeHands();
            if (!actor || !rig || caught) return;
            float dt = Time.deltaTime;
            Vector3 delta = actor.transform.position - lastPosition;
            lastPosition = actor.transform.position;
            float yaw = actor.transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            if (dt <= 0) return;

            if (!budget) actor.TryGetComponent(out budget);
            if (!hands) TryGetComponent(out hands);
            Vector3 instantaneous = delta.sqrMagnitude > 2f ? Vector3.zero : actor.transform.InverseTransformDirection(delta / dt);
            previousVelocity = localVelocity;
            localVelocity = Vector3.Lerp(localVelocity, instantaneous, 1 - Mathf.Exp(-dt * 11));
            currentYawRate = Mathf.Lerp(currentYawRate, Mathf.Clamp(turn / dt, -300, 300), 1 - Mathf.Exp(-dt * 10));
            Speed = new Vector2(instantaneous.x, instantaneous.z).magnitude;
            bool ride = UpdateRide(dt);
            bool lowContact = polishedCrouch && controller.IsCrouching && !controller.IsCrawling &&
                actor.isGrounded && !ride && !(budget && budget.CrawlRequired);
            crouchContactBlend = Mathf.MoveTowards(crouchContactBlend, lowContact ? 1f : 0f, dt / .16f);
            rig.SetFloat(Pace, ride ? 0 : Speed, .05f, dt);
            if (trace && actor.isGrounded && (float.IsNaN(lastTracedHeight) ||
                Mathf.Abs(actor.transform.position.y - lastTracedHeight) >= .42f))
            {
                lastTracedHeight = actor.transform.position.y;
                Debug.Log(System.FormattableString.Invariant($"[HUS grounded] y={lastTracedHeight:F2}"));
            }
            bool kneeling = pose == GroundPickupState && hands && hands.IsBusy;
            if (IsHardContact() || kneeling)
            {
                ResetAir();
                if (controller.UsesInvectorMotion && !kneeling) pose = null;
                UpdateCarry(false, dt);
                return;
            }

            bool hiding = budget && (budget.Hidden || budget.HidingTransition);
            bool crouching = controller.IsCrouching || budget && budget.CrawlRequired;
            if (ride || hiding)
            {
                ResetAir();
                UpdateCarry(false, dt);
                string stance = !ride ? (budget.HidingTransition && !budget.Hidden ? "Low Locomotion" : "Shelter") :
                    interactionRide ? InteractionRideState : authoredRide ? AuthoredRideState :
                    rideExit > 0 || budget.Landing ? "Ride Dismount" :
                    rideAge < .44f ? "Ride Mount" : driveTimer > 0 ? "Ride Drive" :
                    brakeTimer > 0 ? "Ride Brake" : "Ride";
                Select(stance, .15f);
                return;
            }
            if (controller.UsesInvectorMotion)
            {
                if (authoredCrawl && UpdateCrawl(actor.height < standingHeight - .01f))
                {
                    ResetAir();
                    UpdateCarry(false, dt);
                    return;
                }
                if (crouching)
                {
                    ResetAir();
                    if (polishedCrouch)
                    {
                        if (pose != PolishedCrouchState) BlendMovingStance(Layer + PolishedCrouchState);
                        pose = PolishedCrouchState;
                    }
                    else if (authoredLowPose && actor.isGrounded && Speed < .48f && pose == null)
                        Select(CrouchEnter, .12f);
                    else if (pose != CrouchEnter || PoseFinished(CrouchEnter))
                        Select("Low Locomotion", .12f);
                }
                else
                {
                    if (authoredLowPose && pose == "Low Locomotion" && actor.isGrounded && Speed < .48f)
                        Select(CrouchExit, .12f);
                    else if (pose != null && (pose != CrouchExit || PoseFinished(CrouchExit) || !actor.isGrounded))
                    {
                        if (pose == PolishedCrouchState) BlendMovingStance(InvectorGroundState);
                        else rig.CrossFadeInFixedTime(InvectorGroundState, .12f, 0);
                        pose = null;
                    }
                    airborne = !actor.isGrounded || controller.JumpedThisFrame;
                }
                UpdateCarry(actor.isGrounded && !OwnsAirPose, dt);
                return;
            }
            UpdateJumpPose(crouching, instantaneous.y, dt);
            UpdateCarry(actor.isGrounded && !OwnsAirPose, dt);
        }

        internal bool CanUseKneelingPickup(Vector3 target) => authoredPickup && !caught && actor.isGrounded &&
            target.y - actor.bounds.min.y <= .34f && !(budget && budget.CrawlRequired);

        internal void BeginKneelingPickup() => Select(GroundPickupState, .09f);

        private bool HasPose(string name) => rig.HasState(0, Animator.StringToHash(Layer + name));

        private bool PoseFinished(string name)
        {
            var state = rig.GetCurrentAnimatorStateInfo(0);
            return state.IsName(Layer + name) && state.normalizedTime >= .88f;
        }

        private bool UpdateCrawl(bool required)
        {
            bool onFloor = pose == CrawlEnter || pose == CrawlIdle || pose == CrawlForward;
            if (required)
            {
                if (!onFloor && (pose != CrawlExit || PoseFinished(CrawlExit))) Select(CrawlEnter, .12f, interactionRide ? 0f : .72f);
                else if (pose != CrawlEnter || PoseFinished(CrawlEnter))
                    Select(new Vector2(localVelocity.x, localVelocity.z).magnitude >
                        (pose == CrawlForward ? .10f : .28f) ? CrawlForward : CrawlIdle, .13f);
                return true;
            }
            if (onFloor && actor.isGrounded)
            {
                Select(CrawlExit, .12f);
                return true;
            }
            return pose == CrawlExit && actor.isGrounded && !PoseFinished(CrawlExit);
        }

        private void UpdateJumpPose(bool crouching, float verticalSpeed, float dt)
        {
            if (controller.IsPreparingJump)
            {
                ResetAir();
                turnMotionUntil = 0f;
                Select("Jump Prepare", .045f);
                return;
            }
            if (!actor.isGrounded || controller.JumpedThisFrame)
            {
                turnMotionUntil = 0f;
                landingTime = 0f;
                airTime += dt;
                airborne |= controller.JumpedThisFrame || airTime > .115f;
                if (airborne)
                {
                    // The first non-rising frame marks apex or a ceiling collision.
                    // Latching fall keeps the animation stable on noisy contact frames.
                    descending |= verticalSpeed <= .20f;
                    Select(descending ? "Airborne" : "Takeoff", .065f);
                }
                return;
            }
            if (airborne && airTime >= .115f) landingTime = Speed > 4.5f ? .23f : .34f;
            airborne = descending = false;
            airTime = 0f;
            landingTime = Mathf.Max(0, landingTime - dt);
            if (landingTime > 0f)
            {
                Select("Landing", .07f);
                return;
            }

            if (controller.UsesV10Motion && !crouching && Speed < 2.15f && Mathf.Abs(controller.GroundTurnAngle) > 38f)
            {
                string turn = controller.GroundTurnAngle < 0f ? "Turn Left" : "Turn Right";
                if (pose != turn)
                {
                    turnMotionUntil = Time.time + .16f;
                    Select(turn, .07f);
                }
                return;
            }
            if (!crouching && Speed < 2.15f && Time.time < turnMotionUntil &&
                (pose == "Turn Left" || pose == "Turn Right")) return;
            Select(crouching ? "Low Locomotion" : "Locomotion", .12f);
        }

        private void UpdateCarry(bool onGround, float dt)
        {
            if (strideLayer < 0) return;
            if (hands && hands.OwnsAuthoredUpperBody) onGround = false;
#if HUS_V7_VISUAL_REPLAY
            if (MuteCarryForReview) onGround = false;
#endif
            if (!onGround)
            {
                rig.SetLayerWeight(strideLayer, 0f);
                return;
            }
            float amount = hands && hands.WantsLampPose
                ? Mathf.Lerp(.16f, .37f, Mathf.Clamp01(Speed / 4f))
                : 0f;
            rig.SetFloat(CarryStyle, 1f);
            rig.SetLayerWeight(strideLayer, Mathf.MoveTowards(rig.GetLayerWeight(strideLayer), amount, dt * 5f));
        }

        private bool UpdateRide(float dt)
        {
            bool flying = budget && budget.Gliding;
            bool descending = budget && budget.Landing;
            if (flying)
            {
                rideAge += dt;
                rideExit = 0;
            }
            else if (!descending && rideAge > 0)
            {
                rideExit = .37f;
                rideAge = 0;
            }
            else if (rideExit > 0) rideExit = Mathf.Max(0, rideExit - dt);

            RideBlend = Mathf.MoveTowards(RideBlend, flying || descending ? 1 : 0, dt * (flying ? 3.1f : 2.8f));
            float frontal = (localVelocity.z - previousVelocity.z) / dt;
            forwardAcceleration = Mathf.Lerp(forwardAcceleration, frontal, 1 - Mathf.Exp(-dt * 6));
            driveTimer = flying && (budget.FlightBoost || Speed > 2 && forwardAcceleration > 4) ? .18f : Mathf.Max(0,driveTimer-dt);
            brakeTimer = flying && forwardAcceleration < -4 && Speed > .65f ? .25f : Mathf.Max(0,brakeTimer-dt);
            float bank = Mathf.Clamp(-localVelocity.x * .49f - currentYawRate * .034f, -7.5f, 7.5f);
            float pitch = Mathf.Clamp(localVelocity.z * .27f + forwardAcceleration * .042f, -3.5f, 4.5f);
            Quaternion targetBank = flying ? Quaternion.Euler(pitch, 0, bank) : Quaternion.identity;
            RideBank = Quaternion.Slerp(RideBank, targetBank, 1 - Mathf.Exp(-dt * 6));
            if (interactionRide)
            {
                float drive = flying ? Mathf.Lerp(0,budget.FlightBoost ? 2 : 1,Mathf.InverseLerp(.25f,2.3f,Speed)) : 0;
                rig.SetFloat(RideDrive,drive,.14f,dt);
                rig.SetFloat(RideTurn,flying ? Mathf.Clamp(-bank/7.5f,-1,1) : 0,.15f,dt);
                rig.SetFloat(RideLanding,descending || rideExit > 0 ? 1 : 0,.14f,dt);
            }
            return flying || descending || rideExit > 0;
        }

        private void ResetAir() { airTime = landingTime = 0; airborne = descending = false; }
        private bool IsHardContact()
        {
            var current = rig.GetCurrentAnimatorStateInfo(0).shortNameHash;
            if (current == Open || current == Grab) return true;
            if (!rig.IsInTransition(0)) return false;
            int next = rig.GetNextAnimatorStateInfo(0).shortNameHash;
            return next == Open || next == Grab;
        }

        private void BlendMovingStance(string destination)
        {
            var state = rig.GetCurrentAnimatorStateInfo(0);
            float phase = Speed > .2f && (state.IsName(InvectorGroundState) ||
                state.IsName(Layer + PolishedCrouchState)) ? Mathf.Repeat(state.normalizedTime, 1f) : 0f;
            rig.CrossFade(destination, .16f, 0, phase);
        }

        private void Select(string next, float fade, float offset = 0f)
        {
            bool inTransition = rig.IsInTransition(0);
            if (next == pose && (inTransition || rig.GetCurrentAnimatorStateInfo(0).IsName(Layer + next))) return;
            pose = next;
            rig.CrossFadeInFixedTime(Layer + next, fade, 0, offset);
            if (trace) Debug.Log("[HUS pose] " + next);
        }

        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !actor || caught) return;
#if HUS_V7_VISUAL_REPLAY
            if (MuteMotionIKForReview) return;
#endif
            Transform body = actor.transform;
            if (RideBlend > .001f || budget && (budget.Gliding || budget.Landing))
            {
                stairsWeight = 0f;
                if (interactionRide && TryGetAuthoredRideDeck(out var position,out var rotation))
                {
                    float contact = budget && (budget.Gliding || budget.Landing) ? 1f : Mathf.SmoothStep(0,1,RideBlend);
                    RideFoot(AvatarIKGoal.LeftFoot,AvatarIKHint.LeftKnee,new Vector2(-.158f,.194f),
                        rig.leftFeetBottomHeight,position,rotation,contact,-13);
                    RideFoot(AvatarIKGoal.RightFoot,AvatarIKHint.RightKnee,new Vector2(.158f,-.187f),
                        rig.rightFeetBottomHeight,position,rotation,contact,20);
                }
                else if (!authoredRide) PoseRide(body);
                return;
            }
            if (crouchContactBlend > 0f && actor.isGrounded)
                StabilizeCrouchHeight();
            UpdateStairContact();
            if (!OwnsAirPose && !IsHardContact() && (threatened || Time.time < shockUntil) &&
                rig.GetBoneTransform(HumanBodyBones.Head) is Transform head)
            {
                float reaction = Mathf.Clamp01((shockUntil - Time.time)/.28f);
                rig.SetBoneLocalRotation(HumanBodyBones.Head, head.localRotation * Quaternion.Euler(-7*reaction, 13*reaction, 0));
            }
        }

        private void StabilizeCrouchHeight()
        {
            if (IsHardContact() || hands && hands.IsBusy) return;
            var state = rig.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName(Layer + PolishedCrouchState) && !(rig.IsInTransition(0) &&
                rig.GetNextAnimatorStateInfo(0).IsName(Layer + PolishedCrouchState))) return;
            var left = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            if (!left || !right) return;
            float sole = Mathf.Min(left.position.y - rig.leftFeetBottomHeight,right.position.y - rig.rightFeetBottomHeight);
            float floor = actor.bounds.min.y - actor.skinWidth;
            if (TryGround(actor.bounds.center + Vector3.down*actor.bounds.extents.y,out float surface)) floor = surface;
            rig.bodyPosition += Vector3.up * Mathf.Clamp(floor - sole,-.22f,.11f) * crouchContactBlend;
        }

        private void UpdateStairContact()
        {
            if (!controller.UsesInvectorMotion || !actor.isGrounded || controller.IsCrouching ||
                OwnsAirPose || IsHardContact() || pose != null || Speed < .35f || Speed > 4.2f)
            {
                stairsWeight = 0f;
                return;
            }
            Vector3 center = actor.bounds.center;
            center.y = actor.bounds.min.y;
            Vector3 ahead = actor.transform.forward * .39f;
            bool step = TryTread(center,out _) ||
                TryGround(center - ahead,out var low) && TryGround(center + ahead,out var high) &&
                Mathf.Abs(high - low) is >= .10f and <= .46f;
            float weight = Mathf.MoveTowards(stairsWeight, step ? 1f : 0f, Time.deltaTime * 9f);
            if (trace && stairsWeight == 0f && weight > 0f) Debug.Log("[HUS contact] Stair support");
            stairsWeight = weight;
            if (weight <= 0f) return;
            var leftFootBone = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFootBone = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            if (leftFootBone && rightFootBone)
            {
                float leftDrop = StairHipOffset(leftFootBone,center.y,rig.leftFeetBottomHeight);
                float rightDrop = StairHipOffset(rightFootBone,center.y,rig.rightFeetBottomHeight);
                float support = Mathf.Max(leftDrop,rightDrop);
                rig.bodyPosition += Vector3.up * Mathf.Clamp(support,-.048f,.085f) * weight;
            }
            PlantFoot(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftFoot, rig.leftFeetBottomHeight, center.y);
            PlantFoot(AvatarIKGoal.RightFoot, HumanBodyBones.RightFoot, rig.rightFeetBottomHeight, center.y);
        }

        private float StairHipOffset(Transform foot,float floor,float sole)
        {
            return TryGround(new Vector3(foot.position.x,floor,foot.position.z),out float height)
                ? height + sole - foot.position.y : 0f;
        }

        private void PlantFoot(AvatarIKGoal goal, HumanBodyBones bone, float sole, float floor)
        {
            var foot = rig.GetBoneTransform(bone);
            if (!foot || !TryGround(new Vector3(foot.position.x, floor, foot.position.z), out float height, out var normal)) return;
            float difference = height + sole - foot.position.y;
            if (difference < -.29f || difference > .46f) return;
            // Prevent a supporting shoe sinking into a shoe-height tread. The downward
            // reach fades early so a lifted foot keeps the original swing pose.
            float weight = stairsWeight * (difference > 0
                ? 1f - Mathf.InverseLerp(.27f,.46f,difference)
                : 1f - Mathf.InverseLerp(.11f,.29f,-difference));
            rig.SetIKPositionWeight(goal, weight * .82f);
            rig.SetIKPosition(goal, foot.position + Vector3.up * difference);
            var footRotation = rig.GetIKRotation(goal);
            rig.SetIKRotationWeight(goal,weight*.52f);
            rig.SetIKRotation(goal,Quaternion.FromToRotation(Vector3.up,normal) * footRotation);
        }

        private bool TryGround(Vector3 atFloor, out float height) => TryGround(atFloor,out height,out _);

        private bool TryGround(Vector3 atFloor, out float height, out Vector3 normal)
        {
            normal = Vector3.up;
            if (TryTread(atFloor,out height)) return true;
            int hits = Physics.RaycastNonAlloc(atFloor + Vector3.up * .33f, Vector3.down, stairHits, .72f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            height = float.NegativeInfinity;
            for (int i = 0; i < hits; i++)
            {
                var hit = stairHits[i];
                if (hit.normal.y >= .65f && hit.point.y > height && !hit.transform.IsChildOf(actor.transform))
                {
                    height = hit.point.y;
                    normal = hit.normal;
                }
            }
            return !float.IsNegativeInfinity(height);
        }

        private bool TryTread(Vector3 point,out float height)
        {
            height = float.NegativeInfinity;
            if (authoredStairTreads == null) return false;
            foreach (var bounds in authoredStairTreads)
            {
                var min = bounds.min;
                var max = bounds.max;
                if (point.x < min.x-.016f || point.x > max.x+.016f ||
                    point.z < min.z-.016f || point.z > max.z+.016f ||
                    Mathf.Abs(max.y-point.y) > .40f) continue;
                height = Mathf.Max(height,max.y);
            }
            return !float.IsNegativeInfinity(height);
        }

        private void LateUpdate()
        {
            if (rig && Time.deltaTime > 0)
            {
                face ??= new MinhAnFacialTrack(rig);
                float fatigue = budget ? Mathf.InverseLerp(65f, 12f, budget.Amount) : 0;
                float startled = Mathf.Clamp01((shockUntil - Time.time) / .36f);
                face.Pose(Time.time, Time.deltaTime, -1, -1,
                    Mathf.Max(startled, threatened ? .32f : 0f), fatigue, caught ? .8f : 0f,
                    0f, Mathf.Max(fatigue,budget && budget.Sprinting ? .45f : 0f),
                    new Vector2(Mathf.Clamp(currentYawRate / 220f,-1,1) * .55f, controller && controller.IsCrouching ? -.23f : .08f));
                float dt = Time.deltaTime;
                float gait = Mathf.Clamp01((Speed-1.5f)/4.6f);
                float stride = gait * (.28f+.26f*Mathf.Sin(Time.time*(7.5f+gait*5f)));
                float airLift = actor && !actor.isGrounded ? Mathf.Clamp01(-actor.velocity.y/8f)*.65f : 0;
                packSwing = Mathf.Lerp(packSwing,Mathf.Max(airLift,stride),1-Mathf.Exp(-dt*11f));
                packTwist = Mathf.Lerp(packTwist,Mathf.Clamp(-currentYawRate/180f,-.66f,.66f),1-Mathf.Exp(-dt*8f));
                face.Carry(packSwing,packTwist);
#if !HUS_V45_4
                RelaxFreeHands();
#endif
            }
            if (!actor || !rig || caught || !actor.isGrounded || Speed < .6f || RideBlend > .001f ||
                Time.deltaTime <= 0 || IsHardContact() || budget && (budget.Hidden || budget.HidingTransition))
            {
                stepState = 0;
                return;
            }
            var state = rig.IsInTransition(0) && rig.GetAnimatorTransitionInfo(0).normalizedTime >= .5f
                ? rig.GetNextAnimatorStateInfo(0) : rig.GetCurrentAnimatorStateInfo(0);
            int hash = state.shortNameHash;
            if (hash != Ground && hash != Low && hash != InvectorGround)
            {
                stepState = 0;
                return;
            }
            // Contact phases are measured on the retargeted clips. The blend-tree offsets
            // align left contact to zero, while the other contact follows the blended pace.
            float cycle = state.normalizedTime;
            float pace = rig.GetFloat(Pace);
            float rightContact;
            if (hash == Low) rightContact = .358f;
            else if (hash == InvectorGround) rightContact = .5f;
            else if (controller.UsesV10Motion) rightContact = pace <= 4f
                ? Mathf.Lerp(.456f, .489f, Mathf.InverseLerp(1.15f, 4f, pace))
                : Mathf.Lerp(.489f, .522f, Mathf.InverseLerp(4f, 6.4f, pace));
            else rightContact = pace <= 4f
                ? Mathf.Lerp(.5f, .483f, Mathf.InverseLerp(1.15f, 4f, pace))
                : Mathf.Lerp(.483f, .55f, Mathf.InverseLerp(4f, 6.4f, pace));
            if (hash == stepState && cycle > previousStepTime && Time.time - lastStepAt >= .14f &&
                (Mathf.FloorToInt(cycle) > Mathf.FloorToInt(previousStepTime) ||
                 Mathf.FloorToInt(cycle - rightContact) > Mathf.FloorToInt(previousStepTime - rightContact)))
            {
                lastStepAt = Time.time;
                StepContact?.Invoke(Speed);
                if (trace) Debug.Log(System.FormattableString.Invariant($"[HUS step] speed={Speed:F2} cycle={cycle:F2} t={Time.time:F3}"));
            }
            stepState = hash;
            previousStepTime = cycle;
        }

        private void CacheFreeHand(int side, HumanBodyBones first)
        {
            for (int digit=0;digit<4;digit++)
                for (int joint=0;joint<2;joint++)
                    idleDigits[side,digit*2+joint] = rig.GetBoneTransform((HumanBodyBones)((int)first + digit*3 + joint));
        }
#if HUS_V45_2 && !HUS_V45_3
        private static bool SurvivalHands => true;
#else
        private static bool SurvivalHands => false;
#endif
        private void RelaxFreeHands()
        {
            if (!actor || caught || RideBlend > .001f ||
                (!SurvivalHands && (!actor.isGrounded || OwnsAirPose)) ||
                (hands && (hands.OwnsHandPose || hands.LampRequested)) ||
                (budget && (budget.Hidden || budget.HidingTransition || budget.HandlingItem)) ||
                (!SurvivalHands && rig.IsInTransition(0))) return;
            var state = rig.GetCurrentAnimatorStateInfo(0).shortNameHash;
            if (!SurvivalHands && state != Ground && state != InvectorGround) return;
            for (int side=0;side<2;side++)
            {
                var index = idleDigits[side,0];
                var little = idleDigits[side,6];
                var next = idleDigits[side,1];
                if (!index || !little || !next) continue;
                Vector3 normal = Vector3.Cross(next.position-index.position,little.position-index.position).normalized;
                normal *= side==0 ? -1f : 1f;
#if HUS_V45_1B && !HUS_V45_3
                if (wrists[side] && forearms[side])
                {
                    var wrist=wrists[side];
                    Vector3 axis=(wrist.position-forearms[side].position).normalized;
                    Vector3 lateral=actor.transform.right*(side==0 ? 1 : -1);
                    if (SurvivalHands)
                    {
                        // Orient the finger chain along the forearm before solving palm roll.
                        Vector3 handDirection = (index.position + little.position) * .5f - wrist.position;
                        if (axis.sqrMagnitude > .5f && handDirection.sqrMagnitude > .0001f)
                        {
                            authoredWrist[side] = wrist.localRotation;
                            wristAdjusted[side] = true;
                            var alignment = Quaternion.RotateTowards(Quaternion.identity,
                                Quaternion.FromToRotation(handDirection, axis), 50f);
                            wrist.rotation = alignment * wrist.rotation;
                            normal = alignment * normal;
                        }
                    }
                    Vector3 current=Vector3.ProjectOnPlane(normal,axis);
                    Vector3 desired=Vector3.ProjectOnPlane(lateral,axis);
                    if (current.sqrMagnitude>.10f && desired.sqrMagnitude>.10f)
                    {
                        float twist=Mathf.Clamp(Vector3.SignedAngle(current,desired,axis),-95f,95f);
                        if (!wristAdjusted[side]) authoredWrist[side]=wrist.localRotation;
                        wristAdjusted[side]=true;
                        var roll=Quaternion.AngleAxis(twist*.92f,axis);
                        wrist.rotation=roll*wrist.rotation;
                        normal=roll*normal;
                    }
                }
#endif
                for (int joint=0;joint<8;joint++)
                {
                    var phalanx = idleDigits[side,joint];
                    if (!phalanx || phalanx.childCount == 0) continue;
                    Vector3 axis = Vector3.Cross(phalanx.GetChild(0).position-phalanx.position,normal).normalized;
                    if (axis.sqrMagnitude < .5f) continue;
                    float angle = digitBends[joint] * Mathf.Lerp(.75f,1,Mathf.InverseLerp(0,6,Speed));
                    // Blend from this frame's Animator output. The grip and IK owners keep priority.
                    rawDigits[side,joint] = phalanx.localRotation;
                    adjustedDigits[side,joint] = true;
                    phalanx.rotation = Quaternion.AngleAxis(angle,axis) * phalanx.rotation;
                }
            }
        }
        private void ReleaseFreeHands()
        {
            for(int side=0;side<2;side++)
            {
                if (wristAdjusted[side] && wrists[side]) wrists[side].localRotation=authoredWrist[side];
                wristAdjusted[side]=false;
            }
            for (int side=0;side<2;side++)
            for (int joint=0;joint<8;joint++)
            {
                if (!adjustedDigits[side,joint]) continue;
                if (idleDigits[side,joint]) idleDigits[side,joint].localRotation = rawDigits[side,joint];
                adjustedDigits[side,joint] = false;
            }
        }
        private void PoseRide(Transform body)
        {
            Quaternion deck = body.rotation * RideBank;
            Vector3 center = actor.bounds.center;
            center.y = actor.bounds.min.y + .025f;
            float b = RideBlend;
            float shift = Mathf.Clamp(forwardAcceleration*.0035f, -.115f, .115f);
            rig.bodyPosition += deck * new Vector3(0, -.075f * b, (.035f+shift)*b);
            rig.bodyRotation = Quaternion.Slerp(rig.bodyRotation,deck*Quaternion.Euler(5 + shift*42,0,0),.48f*b);
            RideFoot(AvatarIKGoal.RightFoot,AvatarIKHint.RightKnee,new Vector2(.155f,.25f),
                rig.rightFeetBottomHeight, center,deck,Mathf.SmoothStep(0,1,b),16);
            RideFoot(AvatarIKGoal.LeftFoot,AvatarIKHint.LeftKnee,new Vector2(-.187f,-.20f),
                rig.leftFeetBottomHeight, center,deck,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,1,b)),-19);
        }

        private void RideFoot(AvatarIKGoal goal,AvatarIKHint hint,Vector2 offset,float sole,Vector3 pivot,Quaternion deck,float amount,float angle)
        {
            // The textile plane is 2.5 mm below the visible deck origin. Offset by the Avatar sole height.
            float step = Mathf.Sin(Mathf.PI * amount) * .077f;
            float height = Mathf.Clamp(sole,.032f,.115f) - .0025f + step;
            Vector3 p=pivot+deck*new Vector3(offset.x,height,offset.y);
            Apply(goal,p,deck*Quaternion.Euler(0,angle,0),amount,1);
            rig.SetIKHintPositionWeight(hint,amount*.86f);
            rig.SetIKHintPosition(hint,p+deck*new Vector3(offset.x*.48f,.34f,.32f));
        }

        private void Apply(AvatarIKGoal goal,Vector3 p,Quaternion q,float weight,float twist)
        {
            rig.SetIKPositionWeight(goal, weight);
            rig.SetIKRotationWeight(goal, weight*twist);
            rig.SetIKPosition(goal,p);
            rig.SetIKRotation(goal,q);
        }

    }
}


