using UnityEngine;

namespace HUSEscape.World
{
    // Visual suspension only. The robot's CharacterController still owns all movement.
    public sealed class JackalWheelVisual : MonoBehaviour
    {
        [SerializeField] private Transform[] wheels;
        [SerializeField] private float radius;
        private readonly RaycastHit[] floorHits = new RaycastHit[8];
        private Wheel[] state;
        private Transform owner;
        private Vector3 previousRoot;

        private struct Wheel
        {
            public MeshRenderer Renderer;
            public Quaternion RestRotation;
            public Vector3 RestPosition, Axle, PreviousCenter;
            public float Angle, Direction;
        }

        private void Awake()
        {
            owner = GetComponentInParent<T3SecurityRobot>().transform;
            state = new Wheel[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                var size = wheel.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                Vector3 axle = size.x < size.y && size.x < size.z ? Vector3.right
                    : size.y < size.z ? Vector3.up : Vector3.forward;
                float direction = Mathf.Sign(Vector3.Dot(wheel.TransformDirection(axle), transform.right));
                state[i] = new Wheel
                {
                    Renderer = wheel.GetComponent<MeshRenderer>(),
                    RestRotation = wheel.localRotation,
                    RestPosition = wheel.localPosition,
                    Axle = axle,
                    Direction = direction
                };
            }
        }

        private void OnEnable()
        {
            previousRoot = transform.position;
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                ref var motion = ref state[i];
                wheel.SetLocalPositionAndRotation(motion.RestPosition, motion.RestRotation);
                motion.PreviousCenter = wheel.position;
                motion.Angle = 0f;
            }
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f || radius <= .001f) return;

            var root = transform.position;
            bool reset = (root - previousRoot).sqrMagnitude > 1f;
            previousRoot = root;
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                ref var motion = ref state[i];
                wheel.localPosition = motion.RestPosition;
                var center = wheel.position;
                float travel = Vector3.Dot(center - motion.PreviousCenter, transform.forward);
                motion.PreviousCenter = center;
                if (!reset)
                    motion.Angle = Mathf.Repeat(motion.Angle + motion.Direction * travel * Mathf.Rad2Deg / radius, 360f);
                wheel.localRotation = motion.RestRotation * Quaternion.AngleAxis(motion.Angle, motion.Axle);
                SeatTyre(wheel, motion.Renderer.bounds);
            }
        }

        private void SeatTyre(Transform wheel, Bounds tyre)
        {
            int count = Physics.RaycastNonAlloc(tyre.center + Vector3.up * .45f, Vector3.down,
                floorHits, 1.25f, ~0, QueryTriggerInteraction.Ignore);
            float floor = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = floorHits[i];
                if (hit.normal.y > .85f && !hit.collider.transform.IsChildOf(owner))
                    floor = Mathf.Max(floor, hit.point.y);
            }
            float correction = floor + .009f - tyre.min.y;
            if (Mathf.Abs(correction) < .20f)
                wheel.position += Vector3.up * correction;
        }

#if UNITY_EDITOR
        public void Configure(Transform[] wheelPivots, float wheelRadius)
        {
            wheels = wheelPivots;
            radius = wheelRadius;
        }
#endif
    }
}
