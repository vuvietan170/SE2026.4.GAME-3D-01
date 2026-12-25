using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

namespace HUSEscape.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(200)]
    public sealed class ThirdPersonCameraFollow : MonoBehaviour
    {
        private const string LookActionName = "Look";

        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Orbit")]
        [SerializeField, Min(0.1f)] private float distance = 6.3f;
        [SerializeField] private float sensitivity = 0.12f;
        /// <summary>Runtime settings hook; does not change serialized orbit or collision tuning.</summary>
        public float LookSensitivity { get => sensitivity; set => sensitivity = Mathf.Clamp(value, .02f, .5f); }
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 65f;

        [Header("Focus")]
        [SerializeField] private Vector3 lookAtOffset =
            new Vector3(0f, 1.2f, 0f);

        [Header("Smoothing")]
        [SerializeField, Min(0f)] private float positionSmoothTime = 0.08f;

        [Header("Environment collision")]
        [Tooltip("Solid layers that block the camera. Target descendants and triggers are always ignored.")]
        [SerializeField] private LayerMask collisionLayers = ~0;
        [Tooltip("Minimum probe radius. Enlarged automatically to protect the near clip plane.")]
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.2f;
        [SerializeField, Min(0.005f)] private float collisionSkin = 0.03f;
        [SerializeField, Min(0.01f)] private float collisionRecoveryTime = 0.18f;

        private InputAction lookAction;
        private GameplayInputGate inputGate;
        private Camera viewCamera;
        private SphereCollider overlapProbe;
        private RaycastHit[] castHits = new RaycastHit[16];
        private Collider[] overlaps = new Collider[16];
        private readonly Vector3[] nearCorners = new Vector3[4];
        private float boomDistance, boomVelocity, resumeExtension;
        private PlayerController posture;
        private float pivotHeight, shoulderAmount;
        private bool hasFraming;
        private float selectedShoulder = 1f;
        private CharacterController capsule;
        private Vector3 lastTargetPosition;
        private bool hideCloseBody;
        private Renderer[] bodyRenderers;
        private bool[] restoreRenderers;
        private StreamWriter audit;

        private bool wasInCover;
        private float coverYaw, coverPitch, gameplayNearClip;
        public delegate bool CoverView(out Vector3 position, out Quaternion rotation, out float weight);
        public CoverView EvaluateCover { private get; set; }
        private float yaw;
        private float pitch;
        internal Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        private void Awake()
        {
            if (target == null || inputActions == null)
            {
                Debug.LogError(
                    "Camera requires Target and Input Actions.", this);
                enabled = false;
                return;
            }

            inputGate = target.GetComponent<GameplayInputGate>();
            if (inputGate == null && target.TryGetComponent<PlayerController>(out var controller)) inputGate = controller.InputGate;
            inputGate?.Configure(inputActions, this);
            lookAction = inputGate != null ? inputGate.PlayerAction(LookActionName) : null;

            if (lookAction == null)
            {
                Debug.LogError(
                    "Player/Look action was not found.", this);
                enabled = false;
                return;
            }

            Vector3 angles = transform.eulerAngles;

            yaw = angles.y;
            pitch = NormalizeAngle(angles.x);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            lastTargetPosition = target.position;
            viewCamera = GetComponent<Camera>();
            if (viewCamera)
            {
                gameplayNearClip = Mathf.Clamp(viewCamera.nearClipPlane, .035f, .075f);
                viewCamera.nearClipPlane = gameplayNearClip;
                viewCamera.fieldOfView = 57f;
            }
            target.TryGetComponent(out capsule);
            target.TryGetComponent(out posture);
            // Disabled shape used only for ComputePenetration when a wall encloses the focus.
            overlapProbe = gameObject.AddComponent<SphereCollider>();
            overlapProbe.enabled = false;
            overlapProbe.hideFlags = HideFlags.HideInInspector | HideFlags.DontSave;
            OpenAudit();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += HideBodyForCamera;
            RenderPipelineManager.endCameraRendering += RestoreBodyAfterCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= HideBodyForCamera;
            RenderPipelineManager.endCameraRendering -= RestoreBodyAfterCamera;
            RestoreBodyAfterCamera(default, viewCamera);
            hideCloseBody = false;
            hasFraming = false;
            audit?.Flush();
        }

        private void LateUpdate()
        {
            if (!target || lookAction == null || !inputGate || inputGate.IsBlocked || Time.deltaTime <= 0f)
            {
                hideCloseBody = false;
                return;
            }

            float dt = Time.deltaTime;
            if (Keyboard.current?.vKey.wasPressedThisFrame == true)
                selectedShoulder = -selectedShoulder;

            // Mouse delta already represents this input update. Only analog stick rate is time based.
            Vector2 look = lookAction.ReadValue<Vector2>() * sensitivity;
            if (lookAction.activeControl?.device is Gamepad) look *= 680f * dt;
            if (EvaluateCover != null && EvaluateCover(out Vector3 slit, out Quaternion outward, out float cover) && cover > 0f)
            {
                if (!wasInCover) coverYaw = coverPitch = 0f;
                wasInCover = true;
                hideCloseBody = false;
                coverYaw = Mathf.Clamp(coverYaw + look.x, -24f, 24f);
                coverPitch = Mathf.Clamp(coverPitch - look.y, -11f, 11f);
                Quaternion aperture = outward * Quaternion.Euler(coverPitch, coverYaw, 0f);
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, slit,
                    1f - Mathf.Exp(-dt * Mathf.Lerp(9f, 28f, cover))), Quaternion.Slerp(transform.rotation, aperture,
                    1f - Mathf.Exp(-dt * 16f)));
                if (viewCamera)
                {
                    viewCamera.nearClipPlane = Mathf.Min(gameplayNearClip, .045f);
                    viewCamera.fieldOfView = 59f;
                }
                return;
            }

            if (wasInCover)
            {
                wasInCover = false;
                if (viewCamera)
                {
                    viewCamera.nearClipPlane = gameplayNearClip;
                    viewCamera.fieldOfView = 57f;
                }
                yaw = NormalizeAngle(transform.eulerAngles.y);
                pitch = NormalizeAngle(transform.eulerAngles.x);
                hasFraming = false;
            }

            yaw = NormalizeAngle(yaw + look.x);
            pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            bool crawling = posture && posture.IsCrawling;
            bool crouching = posture && posture.IsCrouching;
            bool reframe = !hasFraming || (lastTargetPosition - target.position).sqrMagnitude > 9f;
            hasFraming = true;
            lastTargetPosition = target.position;

            Vector3 focus = capsule ? capsule.bounds.center : target.position;
            float height = crawling ? (capsule ? capsule.bounds.size.y * .55f : .36f) :
                crouching ? 1.10f : 1.49f;
            float desiredHeight = (capsule ? capsule.bounds.min.y : target.position.y - 1f) + height;
            pivotHeight = reframe || positionSmoothTime <= 0f ? desiredHeight : Mathf.Clamp(
                Mathf.Lerp(pivotHeight, desiredHeight, 1f - Mathf.Exp(-dt / positionSmoothTime)),
                desiredHeight - .13f, desiredHeight + .13f);
            focus.y = pivotHeight;
            focus += Quaternion.Euler(0f, yaw, 0f) * new Vector3(lookAtOffset.x, 0f, lookAtOffset.z);

            float shoulder = crawling ? 0f : .36f * selectedShoulder;
            shoulderAmount = reframe ? shoulder : Mathf.MoveTowards(shoulderAmount, shoulder, dt * 3.8f);
            float length = crawling ? 1.36f : Mathf.Clamp(distance * .43f, 2.5f, 2.93f) - (crouching ? .15f : 0f);
            // The shoulder and boom form one sweep. An obstruction only shortens this ray.
            Vector3 offset = rotation * new Vector3(shoulderAmount, 0f, -length);
            float reach = offset.magnitude;
            Vector3 direction = offset / reach;

            Physics.SyncTransforms();
            float radius = GetCollisionRadius();
            Vector3 origin = ResolveOverlaps(focus, radius);
            float allowance = ClearDistance(origin, direction, reach, radius);
            float now = Time.time;
            if (reframe)
            {
                boomDistance = allowance;
                boomVelocity = 0f;
                resumeExtension = now + .08f;
            }
            else if (allowance < boomDistance)
            {
                if (boomDistance - allowance > .023f) resumeExtension = now + .085f;
                boomDistance = allowance;
                boomVelocity = 0f;
            }
            else if (now >= resumeExtension)
            {
                boomDistance = Mathf.SmoothDamp(boomDistance, allowance, ref boomVelocity,
                    Mathf.Clamp(collisionRecoveryTime, .15f, .30f), Mathf.Infinity, dt);
                if (allowance - boomDistance < .004f) boomDistance = allowance;
            }

            Vector3 placement = origin + direction * boomDistance;
            // In a very tight corner the ray can end inside the avatar. Hide that camera's mesh only.
            float nearBody = hideCloseBody ? .86f : .72f;
            hideCloseBody = (placement - focus).sqrMagnitude < nearBody * nearBody;
            transform.SetPositionAndRotation(placement, rotation);
            if (audit != null)
                WriteAudit(dt, look, allowance, reframe, focus, placement, radius);
        }

        public void SynchronizeCinematic(Quaternion actorOrientation)
        {
            yaw = NormalizeAngle(actorOrientation.eulerAngles.y);
            pitch = 5f;
            hasFraming = false;
            boomVelocity = 0f;
        }

        private void HideBodyForCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != viewCamera || !hideCloseBody || !target) return;
            bodyRenderers ??= target.GetComponentsInChildren<Renderer>(true);
            restoreRenderers ??= new bool[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                var renderer = bodyRenderers[i];
                if (!renderer || renderer is not (MeshRenderer or SkinnedMeshRenderer) || renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                restoreRenderers[i] = true;
            }
        }

        private void RestoreBodyAfterCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != viewCamera || restoreRenderers == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (!restoreRenderers[i]) continue;
                if (bodyRenderers[i]) bodyRenderers[i].forceRenderingOff = false;
                restoreRenderers[i] = false;
            }
        }

        private void OpenAudit()
        {
#if !HUS_V45_FINAL
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args,"-hus-camera-audit") < 0) return;
            int storage = Array.IndexOf(args,"-hus-playtest-storage");
            if (storage < 0 || storage + 1 >= args.Length || !Directory.Exists(args[storage + 1])) return;
            string path = Path.Combine(args[storage + 1],"camera-audit.tsv");
            audit = new StreamWriter(path,true);
            audit.WriteLine("frame	time	dt	dx	dy	yaw	pitch	viewYaw	viewPitch	boom	limit	shoulder	x	y	z	clearance	penetration	reframe");
#endif
        }

        private void WriteAudit(float dt, Vector2 look, float allowance, bool reframe, Vector3 focus, Vector3 placement, float radius)
        {
            var angles = transform.eulerAngles;
            float penetration = Vector3.Distance(ResolveOverlaps(placement,radius), placement);
            audit.WriteLine(FormattableString.Invariant(
                $"{Time.frameCount}	{Time.unscaledTime:F4}	{dt:F5}	{look.x:F4}	{look.y:F4}	{yaw:F4}	{pitch:F4}	{angles.y:F4}	{angles.x:F4}	{boomDistance:F4}	{allowance:F4}	{shoulderAmount:F4}	{target.position.x:F3}	{target.position.y:F3}	{target.position.z:F3}	{Vector3.Distance(focus, placement):F4}	{penetration:F4}	{(reframe ? 1 : 0)}"));
        }

        private float GetCollisionRadius()
        {
            float radius = collisionRadius;
            if (viewCamera != null)
            {
                viewCamera.CalculateFrustumCorners(new Rect(0f, 0f, 1f, 1f),
                    viewCamera.nearClipPlane, Camera.MonoOrStereoscopicEye.Mono, nearCorners);
                for (int i = 0; i < nearCorners.Length; i++)
                    radius = Mathf.Max(radius, nearCorners[i].magnitude);
            }
            return radius;
        }

        private bool BlocksCamera(Collider obstacle)
        {
            return obstacle != null && !obstacle.isTrigger &&
                obstacle is not CharacterController && !obstacle.transform.IsChildOf(target) &&
                !obstacle.transform.IsChildOf(transform);
        }

        private float ClearDistance(Vector3 origin, Vector3 direction, float length, float radius)
        {
            int count;
            while (true)
            {
                count = Physics.SphereCastNonAlloc(origin, radius, direction, castHits,
                    length, collisionLayers, QueryTriggerInteraction.Ignore);
                if (count < castHits.Length)
                    break;
                System.Array.Resize(ref castHits, castHits.Length * 2);
            }
            float safeLength = length;
            for (int i = 0; i < count; i++)
                if (BlocksCamera(castHits[i].collider))
                    safeLength = Mathf.Min(safeLength, Mathf.Max(0f, castHits[i].distance - Mathf.Max(collisionSkin,.052f)));
            return safeLength;
        }

        private Vector3 ResolveOverlaps(Vector3 position, float radius)
        {
            if (overlapProbe == null)
                return position;

            Vector3 scale = transform.lossyScale;
            float maxScale = Mathf.Max(Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)),
                Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
            overlapProbe.radius = radius / maxScale;
            // A cast cannot detect an obstacle enclosing its origin. Resolve those initial overlaps too.
            for (int pass = 0; pass < 8; pass++)
            {
                int count;
                while (true)
                {
                    count = Physics.OverlapSphereNonAlloc(position, radius, overlaps,
                        collisionLayers, QueryTriggerInteraction.Ignore);
                    if (count < overlaps.Length)
                        break;
                    System.Array.Resize(ref overlaps, overlaps.Length * 2);
                }
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    Collider obstacle = overlaps[i];
                    if (BlocksCamera(obstacle) && Physics.ComputePenetration(
                        overlapProbe, position, Quaternion.identity,
                        obstacle, obstacle.transform.position, obstacle.transform.rotation,
                        out Vector3 normal, out float depth) && depth > 0f)
                    {
                        position += normal * (depth + collisionSkin);
                        moved = true;
                    }
                }
                if (!moved)
                    break;
            }
            return position;
        }

        private void OnDestroy()
        {
            audit?.Dispose();
            if (overlapProbe != null)
                Destroy(overlapProbe);
        }

        private static float NormalizeAngle(float angle)
        {
            return Mathf.Repeat(angle + 180f, 360f) - 180f;
        }

        private void OnValidate()
        {
            distance = Mathf.Max(0.1f, distance);
            sensitivity = Mathf.Max(0f, sensitivity);
            maxPitch = Mathf.Max(minPitch + 1f, maxPitch);
            positionSmoothTime = Mathf.Max(0f, positionSmoothTime);
            collisionRadius = Mathf.Max(0.01f, collisionRadius);
            collisionSkin = Mathf.Max(0.005f, collisionSkin);
            collisionRecoveryTime = Mathf.Max(0.01f, collisionRecoveryTime);
        }
    }
}
