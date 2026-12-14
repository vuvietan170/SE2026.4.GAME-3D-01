using System;
using UnityEngine;
using UnityEngine.AI;

namespace HUSEscape.AI
{
    public enum GuardState { Patrol, Suspicious, Alert, Search, Return, Investigate, Chase, Attack }

    /// <summary>Shared waypoint/sensing brain for the existing guard and the prototype dog.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PatrolGuard : MonoBehaviour
    {
        public Transform[] waypoints = Array.Empty<Transform>();
        [SerializeField] private float speed = 1.5f, sightRange = 14, fieldOfView = 90, alertDelay = 1.3f, forgetDelay = 3;
        [SerializeField] private LayerMask sightMask = ~0;
        [SerializeField] private Renderer indicator;
        [Header("Stealth V2")]
        [SerializeField] private bool isDog;
        [SerializeField, Min(.1f)] private float chaseSpeed = 3.2f;
        [SerializeField, Min(1)] private float maxChaseDistance = 22, maxChaseTime = 8, searchTime = 4;
        [SerializeField, Min(1)] private float hearingRange = 12, alarmRange = 24;
        [SerializeField] private PatrolGuard alarmRecipient;
        [SerializeField, Min(.1f)] private float captureDistance = 1.8f;
        private bool captureReported;
        public Transform Target => player;
        public event Action<PatrolGuard> PlayerCaught;
        private Transform player;
        private CharacterController controller, playerController;
        private Animator playerAnimator;
        private float visibleTime, unseenTime, nextSense, stateSince, chaseSince, nextBark, reacquireAfter;
        private Vector3 home, lastKnownPosition, lastNoise, pathDestination;
        private float nextPath, nextSniff;
        private int pathCorner;
        private NavMeshPath path;
        private readonly Vector3[] corners = new Vector3[32];
        private int cornerCount;
        private readonly RaycastHit[] hits = new RaycastHit[24];
        public bool IsPursuing => State == GuardState.Chase || State == GuardState.Attack;
        public bool IsInvestigating => State == GuardState.Suspicious || State == GuardState.Alert ||
            State == GuardState.Investigate || State == GuardState.Search;
        private MaterialPropertyBlock properties;
        private bool returningFromLimit;
        public GuardState State { get; private set; }
        public bool HasLineOfSight { get; private set; }
        public int WaypointIndex { get; private set; }
        public int CompletedWaypoints { get; private set; }
        public bool IsDog => isDog;
        public int Difficulty { get; set; }
        public Vector3 LastKnownPosition => lastKnownPosition;
        public bool IsBarking => isDog && Time.time < nextBark - 2;

        /// <summary>Explicit scene-local target; no global player lookup or persistent target.</summary>
        public void Bind(Transform target)
        {
            player = target;
            playerController = target != null ? target.GetComponent<CharacterController>() : null;
            playerAnimator = target != null ? target.GetComponentInChildren<Animator>() : null;
            HasLineOfSight = false; visibleTime = unseenTime = 0; captureReported = false;
            lastKnownPosition = lastNoise = transform.position;
            returningFromLimit = false;
            reacquireAfter = nextSense = nextSniff = 0;
            cornerCount = 0;
            SetState(GuardState.Patrol);
        }
        private void Awake()
        {
            path = new NavMeshPath();
            controller = GetComponent<CharacterController>(); properties = new MaterialPropertyBlock();
            home = transform.position; lastKnownPosition = home; Paint();
        }
        private void OnDisable() { HasLineOfSight = false; }
        private void Update()
        {
            if (Time.deltaTime <= 0 || player == null || !controller.enabled) return;
            if (Time.time >= nextSense)
            {
                nextSense = Time.time + .1f;
                HasLineOfSight = CanSee(player);
                if (HasLineOfSight)
                {
                    lastKnownPosition = player.position;
                    returningFromLimit = false;
                    if (isDog && Time.time >= nextBark) Bark(lastKnownPosition);
                }
                else if (!IsPursuing && CanHear(player, MovementSpeed(), IsCrouching()))
                {
                    ReceiveAlarm(player.position);
                }
                else if (isDog && !IsPursuing && Time.time >= nextSniff && CanTrackNearby())
                {
                    nextSniff = Time.time + 2.5f;
                    ReceiveAlarm(player.position);
                    if (Time.time >= nextBark) Bark(lastNoise);
                }
            }

            if (HasLineOfSight)
            {
                unseenTime = 0;
                visibleTime += Time.deltaTime * HUSEscape.Player.EscapeDifficulty.Detection(Difficulty);
                if (!IsPursuing)
                {
                    float threshold = FlatDistance(transform.position, player.position) <= 3f
                        ? Mathf.Min(.24f, alertDelay) : alertDelay;
                    SetState(visibleTime >= threshold ? GuardState.Chase : GuardState.Alert);
                }
            }
            else
            {
                visibleTime = 0;
                unseenTime += Time.deltaTime;
            }

            switch (State)
            {
                case GuardState.Attack:
                    Gravity();
                    return;
                case GuardState.Chase:
                    if (HasLineOfSight)
                    {
                        if (TryCapture()) return;
                        MoveTo(lastKnownPosition, chaseSpeed, isDog ? 1.25f : captureDistance * .75f);
                        return;
                    }
                    if (unseenTime >= forgetDelay || (Time.time - chaseSince >= maxChaseTime &&
                        FlatDistance(home, transform.position) >= maxChaseDistance)) SetState(GuardState.Search);
                    else MoveTo(lastKnownPosition, chaseSpeed, .38f);
                    return;
                case GuardState.Alert:
                    if (!HasLineOfSight) SetState(GuardState.Search);
                    else
                    {
                        Turn(lastKnownPosition - transform.position);
                        Gravity();
                    }
                    return;
                case GuardState.Investigate:
                case GuardState.Suspicious:
                    if (FlatDistance(transform.position, lastNoise) < .75f || unseenTime >= forgetDelay + 2f)
                    {
                        lastKnownPosition = lastNoise;
                        SetState(GuardState.Search);
                    }
                    else MoveTo(lastNoise, speed, .38f);
                    return;
                case GuardState.Search:
                    if (Time.time - stateSince > searchTime)
                    {
                        returningFromLimit = true;
                        SetState(GuardState.Return);
                    }
                    else if (FlatDistance(transform.position, lastKnownPosition) > .85f)
                        MoveTo(lastKnownPosition, speed, .45f);
                    else
                    {
                        transform.Rotate(0, 68 * Time.deltaTime, 0);
                        Gravity();
                    }
                    return;
                default:
                    MovePatrol();
                    return;
            }
        }

        private bool CanTrackNearby()
        {
            if (player.TryGetComponent<HUSEscape.Player.SprintBudget>(out var budget) && (budget.Hidden || budget.Cloaked))
                return false;
            Vector3 nose = transform.position + Vector3.up * .3f;
            Vector3 mark = player.position + Vector3.up * .2f;
            return (mark - nose).sqrMagnitude <= 2.8f * 2.8f && !Occluded(nose, mark, player);
        }

        private void Bark(Vector3 position)
        {
            nextBark = Time.time + 3f;
            if (alarmRecipient && alarmRecipient.isActiveAndEnabled &&
                FlatDistance(transform.position, alarmRecipient.transform.position) <= alarmRange)
                alarmRecipient.ReceiveAlarm(position);
        }

        /// <summary>Capture uses a final occlusion check and commits before the capture callback.</summary>
        public bool TryCapture()
        {
            if (!isActiveAndEnabled || isDog || captureReported || State != GuardState.Chase || Time.deltaTime <= 0 ||
                player == null || !player.gameObject.activeInHierarchy || FlatDistance(transform.position, player.position) > captureDistance ||
                Mathf.Abs(transform.position.y - player.position.y) > 1.25f || !CanSee(player)) return false;
            var gate = player.GetComponent<HUSEscape.Player.GameplayInputGate>();
            if (gate == null || gate.IsBlocked || PlayerCaught == null) return false;
            captureReported = true;
            SetState(GuardState.Attack);
            PlayerCaught.Invoke(this);
            return true;
        }
        private float MovementSpeed() => playerController == null ? 0 : Vector3.ProjectOnPlane(playerController.velocity, Vector3.up).magnitude;
        private bool IsCrouching() => playerAnimator != null && playerAnimator.GetBool("IsCrouching");
        /// <summary>Movement changes visibility without changing Player input or movement parameters.</summary>
        public bool CanSee(Transform target)
        {
            if (target == null || target.TryGetComponent<HUSEscape.Player.SprintBudget>(out var budget) && (budget.Cloaked || budget.Hidden)) return false;
            Vector3 origin = transform.TransformPoint(controller.center) +
                Vector3.up * controller.height * (isDog ? .08f : .32f);
            Vector3 center = target == player && playerController
                ? playerController.bounds.center : target.position + Vector3.up * .5f;
            Vector3 upper = center + Vector3.up * (target == player && playerController ? playerController.bounds.extents.y * .64f : .3f);
            Vector3 delta = upper - origin;
            Vector3 horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
            float multiplier = target == player ? (IsCrouching() ? .58f : MovementSpeed() > 5 ? 1.25f :
                MovementSpeed() < .5f ? .84f : 1f) : 1f;
            float peripheral = IsPursuing ? 22 : 0;
            bool nearby = horizontal.sqrMagnitude < (isDog ? 2.2f * 2.2f : 2.5f * 2.5f) && Mathf.Abs(center.y - origin.y) < 1.25f;
            if (delta.sqrMagnitude > Mathf.Pow(sightRange * multiplier, 2) ||
                (!nearby && Vector3.Angle(transform.forward, horizontal) > fieldOfView * .5f + peripheral)) return false;
            return !Occluded(origin, upper, target) || !Occluded(origin, center, target);
        }
        /// <summary>Prototype movement sound: stationary is silent, crouch is quieter; walls reduce range to 35%.</summary>
        public bool CanHear(Transform target, float movementSpeed, bool crouched)
        {
            if (target == null || movementSpeed < (isDog ? .2f : 4.5f)) return false;
            float radius = hearingRange * (isDog ? 1f : .7f) * (crouched ? .22f : movementSpeed > 5 ? 1f : .55f);
            Vector3 from = transform.position + Vector3.up * (isDog ? .15f : .55f), to = target.position + Vector3.up * .3f;
            if (Occluded(from, to, target)) radius *= .35f;
            return Vector3.Distance(from, to) <= radius;
        }
        private bool Occluded(Vector3 from, Vector3 to, Transform target)
        {
            Vector3 delta = to - from;
            int count = Physics.RaycastNonAlloc(from, delta.normalized, hits, delta.magnitude, sightMask, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return true;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.transform.IsChildOf(transform) &&
                    (!target || !hits[i].collider.transform.IsChildOf(target))) return true;
            return false;
        }
        /// <summary>Receives only a reported position, never a live player reference from the alarm sender.</summary>
        public void ReceiveAlarm(Vector3 reportedPosition)
        {
            if (!isActiveAndEnabled || IsPursuing || HasLineOfSight || returningFromLimit || Time.time < reacquireAfter ||
                !float.IsFinite(reportedPosition.x) || !float.IsFinite(reportedPosition.y) || !float.IsFinite(reportedPosition.z) ||
                Mathf.Abs(transform.position.y - reportedPosition.y) > 2.5f ||
                FlatDistance(home, reportedPosition) > maxChaseDistance) return;
            lastNoise = reportedPosition;
            if (State != GuardState.Investigate)
            {
                unseenTime = 0;
                SetState(GuardState.Investigate);
            }
        }

        /// <summary>A witnessed hiding entrance is a physical search target, even after sight is lost.</summary>
        public void InspectHidingEntrance(Vector3 entrance)
        {
            lastKnownPosition = entrance;
            lastNoise = entrance;
            unseenTime = forgetDelay;
            HasLineOfSight = false;
            SetState(GuardState.Search);
        }
        private void MovePatrol()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                if (State == GuardState.Return && FlatDistance(transform.position, home) > .5f)
                    MoveTo(home, speed, .25f);
                else { returningFromLimit = false; SetState(GuardState.Patrol); Gravity(); }
                return;
            }
            WaypointIndex %= waypoints.Length;
            var waypoint = waypoints[WaypointIndex];
            if (waypoint == null) { WaypointIndex = (WaypointIndex + 1) % waypoints.Length; Gravity(); return; }
            if (FlatDistance(waypoint.position, transform.position) < .4f)
            {
                WaypointIndex = (WaypointIndex + 1) % waypoints.Length; CompletedWaypoints++;
                if (State == GuardState.Return) { returningFromLimit = false; reacquireAfter = Time.time + 2; SetState(GuardState.Patrol); }
                Gravity(); return;
            }
            MoveTo(waypoint.position, speed, .25f);
        }
        private void MoveTo(Vector3 position, float moveSpeed, float stopDistance)
        {
            Vector3 delta = position - transform.position; delta.y = 0;
            if (delta.magnitude < stopDistance) { Gravity(); return; }
            Vector3 direction = DirectionOnPath(position, delta.normalized);
            if (!Clear(direction))
            {
                Vector3 left = Quaternion.Euler(0, -55, 0) * direction;
                Vector3 right = Quaternion.Euler(0, 55, 0) * direction;
                if (Clear(left)) direction = left;
                else if (Clear(right)) direction = right;
                else { Turn(delta); Gravity(); return; }
            }
            Turn(direction);
            controller.Move((direction * Mathf.Max(0, moveSpeed) *
                HUSEscape.Player.EscapeDifficulty.Speed(Difficulty) + Vector3.down * 3) * Time.deltaTime);
        }

        private Vector3 DirectionOnPath(Vector3 destination, Vector3 fallback)
        {
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + (IsPursuing ? .22f : .45f);
                if (cornerCount == 0 || (pathDestination - destination).sqrMagnitude > .65f * .65f)
                {
                    pathDestination = destination;
                    cornerCount = 0;
                    if (NavMesh.SamplePosition(transform.position, out var from, 1.25f, NavMesh.AllAreas) &&
                        NavMesh.SamplePosition(destination, out var to, 1.4f, NavMesh.AllAreas) &&
                        Mathf.Abs(from.position.y - transform.position.y) < 1.25f &&
                        Mathf.Abs(to.position.y - destination.y) < 1.25f &&
                        NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete)
                    {
                        cornerCount = path.GetCornersNonAlloc(corners);
                        pathCorner = 1;
                    }
                }
            }
            while (pathCorner < cornerCount)
            {
                Vector3 delta = Vector3.ProjectOnPlane(corners[pathCorner] - transform.position, Vector3.up);
                if (delta.sqrMagnitude > .32f * .32f) return delta.normalized;
                pathCorner++;
            }
            cornerCount = 0;
            return fallback;
        }

        private bool Clear(Vector3 direction)
        {
            Vector3 origin = transform.TransformPoint(controller.center) - Vector3.up * controller.height * .18f;
            int count = Physics.SphereCastNonAlloc(origin, controller.radius * .80f, direction, hits,
                isDog ? .48f : .67f, sightMask, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.transform.IsChildOf(transform) &&
                    (!player || !hits[i].collider.transform.IsChildOf(player))) return false;
            return true;
        }

        private void Turn(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                (IsPursuing ? 350 : 205) * Time.deltaTime);
        }
        private void Gravity() => controller.Move(Vector3.down * 3 * Time.deltaTime);
        private static float FlatDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
        private void SetState(GuardState value)
        {
            if (State == value) return;
            State = value; stateSince = Time.time;
            cornerCount = 0;
            nextPath = 0;
            if (value == GuardState.Chase) chaseSince = Time.time;
            if (Debug.isDebugBuild && value is GuardState.Chase or GuardState.Search or GuardState.Attack)
                Debug.Log($"[V36 awareness] {name} {value} visible={HasLineOfSight} target={lastKnownPosition}");
            if (value == GuardState.Return && waypoints != null && waypoints.Length > 0)
            {
                float nearest = float.MaxValue;
                for (int i = 0; i < waypoints.Length; i++)
                    if (waypoints[i] != null && FlatDistance(transform.position, waypoints[i].position) < nearest)
                    { nearest = FlatDistance(transform.position, waypoints[i].position); WaypointIndex = i; }
            }
            Paint();
        }
        private void Paint()
        {
            if (indicator == null || properties == null) return;
            properties.SetColor("_BaseColor", IsPursuing ? Color.red :
                IsInvestigating ? Color.yellow : Color.green);
            indicator.SetPropertyBlock(properties);
        }
    }
}
