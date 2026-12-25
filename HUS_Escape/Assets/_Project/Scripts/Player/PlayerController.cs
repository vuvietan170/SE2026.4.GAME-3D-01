
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HUSEscape.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(-8000)]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        protected const string PlayerMapName = "Player";
        protected const string MoveActionName = "Move";
        protected const string SprintActionName = "Sprint";
        protected const string JumpActionName = "Jump";

        [Header("Input")]
        [SerializeField] protected InputActionAsset inputActions;

        [Header("Camera")]
        [SerializeField] protected Transform cameraTransform;

        [Header("Animation")]
        [SerializeField] protected Animator animator;
        [SerializeField, Min(0f)] protected float animationSmoothTime = 0.1f;

        [Header("Movement")]
        [SerializeField, Min(0f)] protected float moveSpeed = 4f;
        [SerializeField, Min(1f)] protected float sprintMultiplier = 1.6f;
        [SerializeField, Min(0f)] protected float rotationSharpness = 12f;
        [SerializeField, Min(0f)] protected float crouchSpeed = 2f;
        [SerializeField, Min(1f)] private float groundAcceleration = 19f;
        [SerializeField, Min(1f)] private float groundBraking = 28f;
        [SerializeField, Min(.1f)] private float animatedCrouchSpeed = 1.03f;

        [Header("Jump and Gravity")]
        [SerializeField, Min(0f)] protected float jumpHeight = 1.2f;
        [SerializeField] protected float gravity = -20f;
        [SerializeField, Min(0f)] protected float groundedStickForce = 2f;
        [SerializeField, Range(.05f, .15f)] private float jumpPreparation = .09f;

        protected static readonly int SpeedHash =
            Animator.StringToHash("Speed");
        protected static readonly int CrouchHash =
            Animator.StringToHash("IsCrouching");
        protected static readonly int JumpHash =
            Animator.StringToHash("Jump");
        protected static readonly int OpenHash =
            Animator.StringToHash("Open");
        protected static readonly int GrabHash =
            Animator.StringToHash("GrabTorch");

        protected CharacterController characterController;

        protected InputAction moveAction;
        protected InputAction sprintAction;
        protected InputAction jumpAction;

        protected GameplayInputGate inputGate;
        protected InputAction crouchAction;
        protected bool rejected;
        private PlayerMotionPresentation motion;
        private IInvectorGroundDrive invectorDrive;
        private ThirdPersonCameraFollow orbitCamera;
        private float groundSpeed;
        private float jumpTimeRemaining;
        internal bool IsPreparingJump => jumpTimeRemaining > 0f;
        public bool JumpedThisFrame { get; private set; }
        internal bool UsesV10Motion { get; private set; }
        internal bool UsesInvectorMotion => invectorDrive != null;
        internal float GroundTurnAngle { get; private set; }
        public bool IsCrouching => isCrouching;
        public GameplayInputGate InputGate => EnsureGate();
        protected GameplayInputGate EnsureGate()
        {
            if (inputGate == null) inputGate = GetComponent<GameplayInputGate>();
            if (inputGate == null) inputGate = gameObject.AddComponent<GameplayInputGate>();
            inputGate.Configure(inputActions, cameraTransform != null ? cameraTransform.GetComponent<ThirdPersonCameraFollow>() : null);
            return inputGate;
        }
        protected bool SelectMovementOwner()
        {
            foreach (var candidate in GetComponents<PlayerController>())
                if (candidate != this && candidate.isActiveAndEnabled && candidate.inputActions != null && candidate.GetEntityId().CompareTo(GetEntityId()) < 0)
                { rejected = true; enabled = false; Debug.LogWarning("Another controller already owns this CharacterController.", this); return false; }
            return true;
        }
        protected float verticalVelocity;
        protected bool isCrouching;

        protected virtual void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (!SelectMovementOwner()) return;

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
            if (cameraTransform) cameraTransform.TryGetComponent(out orbitCamera);

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (animator != null)
            {
                animator.applyRootMotion = false;
                invectorDrive = InvectorGroundDrive.TryAttach(gameObject, animator);
                if (UsesInvectorMotion) Debug.Log("[HUS motion] V12 Invector locomotion bound.");
                if (PlayerMotionPresentation.Supports(animator))
                {
                    if (!UsesInvectorMotion)
                    {
                        var licensedMotion = Resources.Load<RuntimeAnimatorController>("HUSV10/Locomotion");
                        if (licensedMotion)
                        {
                            animator.runtimeAnimatorController = licensedMotion;
                            UsesV10Motion = true;
                            Debug.Log("[HUS motion] V10 authored locomotion bound.");
                        }
                    }
                    if (!animator.TryGetComponent(out motion)) motion = animator.gameObject.AddComponent<PlayerMotionPresentation>();
                    motion.Bind(animator, characterController, this);
                }
            }
            else
                Debug.LogWarning(
                    "Player Animator not found.", this);

            EnsureGate();
            if (!TryResolveActions())
                enabled = false;
        }

        protected bool TryResolveActions()
        {
            if (inputActions == null)
            {
                Debug.LogError(
                    "Input Actions asset is missing.", this);
                return false;
            }

            try
            {
                var gate = EnsureGate();
                moveAction = gate.PlayerAction(MoveActionName);
                sprintAction = gate.PlayerAction(SprintActionName);
                jumpAction = gate.PlayerAction(JumpActionName);
                crouchAction = gate.PlayerAction("Crouch");
                if (moveAction == null || sprintAction == null || jumpAction == null || crouchAction == null)
                    throw new InvalidOperationException("Player actions Move/Sprint/Jump/Crouch are required.");
                return true;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError(e.Message, this);
                return false;
            }
        }

        protected virtual void OnEnable()
        {
            if (!SelectMovementOwner()) return;
            characterController = GetComponent<CharacterController>();
            if (!TryResolveActions()) enabled = false;
        }
        protected virtual void OnDisable()
        {
            invectorDrive?.ResetMovement();
            verticalVelocity = groundSpeed = 0f; isCrouching = false;
            jumpTimeRemaining = 0f;
            JumpedThisFrame = false;
            if (!rejected && animator != null && animator.runtimeAnimatorController != null)
            { animator.SetFloat(SpeedHash, 0); animator.SetBool(CrouchHash, false); animator.ResetTrigger(JumpHash); }
        }

        private SprintBudget budget;
        public float SprintTopSpeed => moveSpeed * sprintMultiplier;
        private float standingHeight, standingRadius, standingMinMove;
        private Vector3 standingCenter;
        private readonly Collider[] stanceHits = new Collider[16];
#if HUS_V7_VISUAL_REPLAY
        public Vector2 ReplayMove { get; private set; }
        public CollisionFlags ReplayCollision { get; private set; }
        public string ReplayCrawlHit { get; private set; }
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (IsCrawling && Mathf.Abs(hit.normal.y)<.50f)
                ReplayCrawlHit = hit.collider.name+" "+hit.collider.bounds;
        }
#endif

        public bool IsCrawling => characterController && standingHeight > 0 &&
            characterController.height < standingHeight - .01f;

        protected virtual void Start()
        {
            TryGetComponent(out budget);
            standingHeight = characterController.height;
            standingRadius = characterController.radius;
            standingMinMove = characterController.minMoveDistance;
            standingCenter = characterController.center;
        }

        private void UpdateExpansionStance()
        {
            if (!budget || standingHeight <= 0) return;
            if (budget.CrawlRequired && characterController.height >= standingHeight - .01f)
            {
                // The 0.5 m standing radius yields a 1.02 m crawl capsule even
                // with a lower height. Narrow both dimensions to clear the vent.
                float crawlRadius = Mathf.Min(standingRadius,.36f);
                float height = Mathf.Max(crawlRadius*2+.02f,Mathf.Min(.80f,standingHeight*.47f));
                characterController.radius = crawlRadius;
                characterController.height = height;
                characterController.center = standingCenter - Vector3.up * ((standingHeight - height) * .5f);
                return;
            }
            if (budget.CrawlRequired || characterController.height >= standingHeight - .01f) return;
            var center = transform.TransformPoint(standingCenter) + Vector3.up * .045f;
            float radius = Mathf.Max(.05f, standingRadius - .04f);
            var offset = Vector3.up * (standingHeight * .5f - standingRadius);
            int hits = Physics.OverlapCapsuleNonAlloc(center + offset, center - offset, radius, stanceHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
                if (stanceHits[i] && !stanceHits[i].transform.IsChildOf(transform) &&
                    stanceHits[i].bounds.max.y > characterController.bounds.min.y + .08f) return;
            characterController.height = standingHeight;
            characterController.radius = standingRadius;
            characterController.center = standingCenter;
        }

        protected virtual void Update()
        {
            JumpedThisFrame = false;
            GroundTurnAngle = 0f;
            if (characterController == null || !characterController.enabled || moveAction == null)
            {
                groundSpeed = 0f;
                jumpTimeRemaining = 0f;
                return;
            }
            if (inputGate == null || inputGate.IsBlocked || Time.deltaTime <= 0f)
            {
                groundSpeed = 0f;
                jumpTimeRemaining = 0f;
                invectorDrive?.ResetMovement();
                if (Time.deltaTime > 0f) invectorDrive?.Present(true, false, true, 0f);
                return;
            }

            if (budget && (budget.Hidden || budget.HidingTransition))
            {
                groundSpeed = 0f;
                jumpTimeRemaining = 0f;
                invectorDrive?.ResetMovement();
                return;
            }
            float dt = Time.deltaTime;

            // Crouch is a stance/speed toggle; the standing capsule deliberately stays unchanged.
            bool flying = budget && budget.Gliding;
            bool landing = budget && budget.Landing;
            if (landing && characterController.isGrounded) budget.Landing = landing = false;
            bool wasCrouching = isCrouching && !IsCrawling;
            if (flying) isCrouching = false;
            if (!flying && crouchAction.WasPressedThisFrame() && !(IsCrawling && budget && budget.CrawlAvailable))
                isCrouching = !isCrouching;
            if (budget) budget.CrawlRequired = !flying && !landing && isCrouching && budget.CrawlAvailable;
            UpdateExpansionStance();
            // At high frame rates low-speed input can fall below the serialized
            // movement threshold each frame, even when the tunnel is unobstructed.
            float minimum = isCrouching || IsCrawling ? 0f : standingMinMove;
            if (characterController.minMoveDistance != minimum)
                characterController.minMoveDistance = minimum;

            Vector2 input = Vector2.ClampMagnitude(
                moveAction.ReadValue<Vector2>(), 1f);
            if (budget && budget.PlantFeet) input = Vector2.zero;
#if HUS_V7_VISUAL_REPLAY
            ReplayMove = input;
#endif
            if (UsesInvectorMotion && !flying && !landing && Keyboard.current?.leftAltKey.isPressed == true &&
                sprintAction?.IsPressed() != true)
                input *= .5f;

            Vector3 direction = GetCameraRelativeDirection(input);

            bool moving = direction.sqrMagnitude > 0.0001f;

            bool sprinting =
                moving &&
                !isCrouching &&
                sprintAction != null &&
                sprintAction.IsPressed();

            if (budget) sprinting = budget.ResolveSprint(sprinting && !IsCrawling, dt);
            bool grounded = characterController.isGrounded;

            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -groundedStickForce;
            }

            UpdateJump(dt, grounded && !flying && !landing && !isCrouching && !IsCrawling &&
                !(budget && (budget.CrawlRequired || budget.HandlingItem)));

            verticalVelocity += gravity * dt;
            if (flying)
            {
                budget.FlightBoost = sprintAction.IsPressed();
                bool down = crouchAction.IsPressed();
                budget.FlightClimb = !down && jumpAction.IsPressed();
                float speed = down ? -1.8f : budget.FlightClimb ? 2f :
                    Mathf.Clamp((budget.FlightTarget - transform.position.y) * 6f, -1.8f, 1.2f);
                if (down || budget.FlightClimb)
                    budget.FlightTarget = Mathf.Min(budget.FlightCeiling, transform.position.y + speed * dt);
                verticalVelocity = Mathf.Min(speed, Mathf.Max(0, budget.FlightCeiling - transform.position.y) / dt);
            }
            else if (budget) budget.FlightClimb = budget.FlightBoost = false;
            if (landing) verticalVelocity = -3f;

            float actualSpeed = flying ? moveSpeed * sprintMultiplier * (budget.FlightBoost ? 2f : 1.5f) : isCrouching
                ? motion ? Mathf.Min(crouchSpeed, animatedCrouchSpeed) : crouchSpeed
                : sprinting
                    ? moveSpeed * sprintMultiplier
                    : moveSpeed;

            if (IsCrawling && !flying && !landing) actualSpeed = Mathf.Min(actualSpeed,.82f);

            Vector3 velocity;
            bool normalInvector = UsesInvectorMotion && !flying && !landing && !isCrouching && !IsCrawling &&
                !(budget && (budget.CrawlRequired || budget.PlantFeet));
            bool ordinaryCrouch = UsesInvectorMotion && grounded && isCrouching && !IsCrawling &&
                !flying && !landing && !(budget && (budget.CrawlRequired || budget.PlantFeet));
            bool standHandoff = normalInvector && grounded && wasCrouching && moving && groundSpeed > 0f;
            if (standHandoff && invectorDrive is IInvectorGroundHandoff handoff)
            {
                handoff.ResumeFromCrouch(direction, groundSpeed);
                characterController.minMoveDistance = 0f;
            }
            if (!normalInvector) invectorDrive?.ResetMovement();
#if HUS_V7_VISUAL_REPLAY
            float preStanceSpeed = groundSpeed;
            Vector3 preStancePosition = transform.position;
#endif
            if (flying || landing || !motion)
            {
                groundSpeed = 0f;
                if (moving) RotateTowards(direction, dt);
                velocity = direction * actualSpeed;
            }
            else if (budget && budget.PlantFeet)
            {
                groundSpeed = 0f;
                velocity = Vector3.zero;
            }
            else if (normalInvector)
            {
                velocity = invectorDrive.GetVelocity(direction, sprinting);
                groundSpeed = velocity.magnitude;
            }
            else
            {
                velocity = GroundMovement(direction, actualSpeed, dt, ordinaryCrouch && moving);
            }
            if ((flying || landing) && budget.FlightBounds is Rect bounds)
            {
                Vector3 next = transform.position + velocity * dt;
                if ((next.x < bounds.xMin && velocity.x < 0) || (next.x > bounds.xMax && velocity.x > 0)) velocity.x = 0;
                if ((next.z < bounds.yMin && velocity.z < 0) || (next.z > bounds.yMax && velocity.z > 0)) velocity.z = 0;
            }
            velocity.y = verticalVelocity;

            CollisionFlags collision =
                characterController.Move(velocity * dt);
            if (flying) budget.FlightCollision = collision;
#if HUS_V7_VISUAL_REPLAY
            ReplayCollision = collision;
            if (V17StanceTrace && grounded && (standHandoff || ordinaryCrouch && !wasCrouching))
            {
                Vector3 travel = transform.position - preStancePosition;
                float actual = new Vector2(travel.x, travel.z).magnitude / dt;
                Debug.Log(System.FormattableString.Invariant($"[HUS V17 stance] crouch={isCrouching} moving={moving} before={preStanceSpeed:F3} applied={actual:F3} collision={collision}"));
            }
#endif
            if (!flying && (collision & CollisionFlags.Sides) != 0)
            {
                Vector3 resolved = characterController.velocity;
                resolved.y = 0f;
                groundSpeed = Mathf.Min(groundSpeed, resolved.magnitude);
            }

            if ((collision & CollisionFlags.Above) != 0 &&
                verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
                if (flying) budget.FlightTarget = transform.position.y;
            }
            if (UsesInvectorMotion)
            {
                bool groundedForAnimator = !normalInvector || characterController.isGrounded;
                invectorDrive.Present(groundedForAnimator, normalInvector && JumpedThisFrame,
                    !normalInvector || (collision & CollisionFlags.Sides) != 0 && groundSpeed < .2f,
                    groundedForAnimator ? 0f : GroundClearance());
            }

            // Update Animator parameters
            if (animator != null)
            {
                float animationSpeed = motion
                    ? Mathf.Clamp01(groundSpeed / Mathf.Max(.01f, moveSpeed * sprintMultiplier))
                    : flying || landing || !moving ? 0f : sprinting ? 1f : .4f;

                animator.SetFloat(
                    SpeedHash,
                    animationSpeed,
                    animationSmoothTime,
                    dt);

                animator.SetBool(CrouchHash, isCrouching);


            }
        }

        private float GroundClearance()
        {
            Bounds capsule = characterController.bounds;
            return Physics.Raycast(capsule.center, Vector3.down, out var ground, capsule.extents.y + .65f,
                    ~0, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(0f, ground.distance - capsule.extents.y)
                : .65f;
        }

        private void UpdateJump(float dt, bool canJump)
        {
            if (!canJump)
            {
                jumpTimeRemaining = 0f;
                return;
            }

            if (jumpTimeRemaining > 0f)
            {
                jumpTimeRemaining = Mathf.Max(0f, jumpTimeRemaining - dt);
                if (jumpTimeRemaining > 0f) return;
            }
            else
            {
                if (jumpAction == null || !jumpAction.WasPressedThisFrame()) return;
                if (motion && !UsesInvectorMotion)
                {
                    jumpTimeRemaining = jumpPreparation;
                    return;
                }
            }

            JumpedThisFrame = true;
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (animator != null && !UsesInvectorMotion) animator.SetTrigger(JumpHash);
        }

#if HUS_V7_VISUAL_REPLAY
        private static readonly bool V17StanceTrace =
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-hus-v17-stance-trace") >= 0;
#endif

        private Vector3 GroundMovement(Vector3 direction, float speed, float dt, bool settlingIntoCrouch)
        {
            float targetSpeed = 0f;
            if (direction.sqrMagnitude > .0001f)
            {
                GroundTurnAngle = Vector3.SignedAngle(transform.forward, direction, Vector3.up);
                float angle = Mathf.Abs(GroundTurnAngle);
                // Brake into sharp pivots. Translation stays aligned with the animated stride.
                float turnFactor = Mathf.Lerp(1f, .12f, Mathf.InverseLerp(35f, 120f, angle));
                targetSpeed = speed * direction.magnitude * turnFactor;
                RotateTowards(direction, dt);
            }
            float braking = settlingIntoCrouch && Mathf.Abs(GroundTurnAngle) < 35f
                ? Mathf.Min(groundBraking, 13f) : groundBraking;
            float rate = targetSpeed > groundSpeed ? groundAcceleration : braking;
            groundSpeed = Mathf.MoveTowards(groundSpeed, targetSpeed, rate * dt);
            return transform.forward * groundSpeed;
        }

        protected Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (orbitCamera && orbitCamera.isActiveAndEnabled)
            {
                // Collision can nudge the camera sideways. Steering follows the requested orbit,
                // so a nearby wall cannot rotate the movement axes.
                Vector3 orbitForward = orbitCamera.PlanarForward;
                return Vector3.ClampMagnitude(Vector3.Cross(Vector3.up, orbitForward) * input.x + orbitForward * input.y, 1f);
            }

            Transform reference =
                cameraTransform != null
                    ? cameraTransform
                    : transform;

            Vector3 forward = Vector3.ProjectOnPlane(
                reference.forward, Vector3.up).normalized;

            Vector3 right = Vector3.ProjectOnPlane(
                reference.right, Vector3.up).normalized;

            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

            if (right.sqrMagnitude < 0.0001f)
                right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

            return Vector3.ClampMagnitude(
                right * input.x + forward * input.y, 1f);
        }

        protected void RotateTowards(Vector3 direction, float dt)
        {
            if (rotationSharpness <= 0f)
                return;

            Quaternion target = Quaternion.LookRotation(
                direction, Vector3.up);

            float blend = 1f - Mathf.Exp(
                -rotationSharpness * dt);

            transform.rotation = Quaternion.Slerp(
                transform.rotation, target, blend);
        }

        protected virtual void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
            crouchSpeed = Mathf.Max(0f, crouchSpeed);
            sprintMultiplier = Mathf.Max(1f, sprintMultiplier);
            rotationSharpness = Mathf.Max(0f, rotationSharpness);
            jumpHeight = Mathf.Max(0f, jumpHeight);
            groundedStickForce = Mathf.Max(0f, groundedStickForce);
            animationSmoothTime = Mathf.Max(0f, animationSmoothTime);
            gravity = Mathf.Min(-0.01f, gravity);
        }
    }
}
