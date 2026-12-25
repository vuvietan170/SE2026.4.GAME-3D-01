using System;
using UnityEngine;
using UnityEngine.AI;

namespace HUSEscape.AI
{
    public enum GuardState { Patrol, Suspicious, Alert, Search, Return, Investigate, Chase, Attack, Idle, Listen, CheckHiding, Sniff, Bark, Lost }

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
        [SerializeField] private PatrolGuard patrolPartner;
        private float partnerOffset = 1f;
        private int patrolDirection = 1;
        private Quaternion homeRotation;
        private HUSEscape.Player.PlayerHeldItem playerLamp;
        private float nextFootstep, nextCoverCheck, blockedFor, nextBlockedRepath;
        private const float SightHeightTolerance = 1.65f;
        [SerializeField, Min(.1f)] private float captureDistance = 1.8f;
        private bool captureReported;
        public Transform Target => player;
        public event Action<PatrolGuard> PlayerCaught;
        private Transform player;
        private CharacterController controller, playerController;
        private HUSEscape.Player.PlayerController playerMotor;
        private HUSEscape.Player.SprintBudget playerBudget;
        private HUSEscape.Player.GameplayInputGate playerGate;
        private PatrolEvidence evidence;
        [SerializeField, Range(.15f, 1f)] private float darkVisibility = .72f;
        [SerializeField, Min(.1f)] private float listenSeconds = .38f;
        [SerializeField, Min(.1f)] private float inspectionSeconds = .82f;
        private Light[] sceneLights;
        private Vector3 lastSeenDirection, lastDistraction, sweepTarget;
        private float distractionAt, patrolPauseUntil, sweepAt, heardUntil, sightStrength;
        private int scentSequence, sweepIndex;
        private bool reachedHidingEntrance;
        public bool CanCheckWitnessedHide => State == GuardState.CheckHiding && reachedHidingEntrance &&
            Time.time - sweepAt >= inspectionSeconds;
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
            State == GuardState.Investigate || State == GuardState.Search || State == GuardState.Listen ||
            State == GuardState.CheckHiding || State == GuardState.Sniff || State == GuardState.Bark || State == GuardState.Lost;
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
            playerMotor = target ? target.GetComponentInParent<HUSEscape.Player.PlayerController>() : null;
            playerBudget = target ? target.GetComponent<HUSEscape.Player.SprintBudget>() : null;
            playerGate = target ? target.GetComponent<HUSEscape.Player.GameplayInputGate>() : null;
            playerLamp = target ? target.GetComponentInChildren<HUSEscape.Player.PlayerHeldItem>(true) : null;
            evidence = null;
            if (target)
            {
                if (!target.TryGetComponent(out evidence)) evidence = target.gameObject.AddComponent<PatrolEvidence>();
                evidence.ResetTrail();
            }
            if (sceneLights == null) sceneLights = FindObjectsByType<Light>();
            lastSeenDirection = Vector3.zero;
            scentSequence = sweepIndex = 0;
            distractionAt = -30;
            reachedHidingEntrance = false;
            blockedFor = nextBlockedRepath = 0;
            nextFootstep = nextCoverCheck = 0;
            HasLineOfSight = false; visibleTime = unseenTime = 0; captureReported = false;
            lastKnownPosition = lastNoise = transform.position;
            returningFromLimit = false;
            reacquireAfter = Time.time + 1.1f; nextSense = nextSniff = 0;
            cornerCount = 0;
            SetState(GuardState.Patrol);
        }
        private void Awake()
        {
            path = new NavMeshPath();
            controller = GetComponent<CharacterController>(); properties = new MaterialPropertyBlock();
            home = transform.position; homeRotation = transform.rotation; lastKnownPosition = home; Paint();
        }
        internal void RestorePatrol(Transform target, int difficulty, bool restartPose)
        {
            Difficulty = difficulty;
            if (restartPose && controller)
            {
                Vector3 position = home;
                Quaternion rotation = homeRotation;
                // During a checkpoint restore only, avoid restarting beside the player
                // when the patrol already has an authored, safe point on this floor.
                if (target && FlatDistance(home,target.position) < 4.5f && waypoints != null)
                {
                    foreach (var point in waypoints)
                    {
                        if (!point || Mathf.Abs(point.position.y-home.y) > .65f ||
                            FlatDistance(point.position,target.position) < 5.5f ||
                            !NavMesh.SamplePosition(point.position,out var sample,1.1f,NavMesh.AllAreas) ||
                            Mathf.Abs(sample.position.y-point.position.y) > .55f) continue;
                        var center = point.position + controller.center;
                        if (Physics.CheckSphere(center,controller.radius*.76f,sightMask,QueryTriggerInteraction.Ignore)) continue;
                        position = point.position; rotation = point.rotation;
                        break;
                    }
                }
                bool enabled = controller.enabled;
                controller.enabled = false;
                transform.SetPositionAndRotation(position,rotation);
                controller.enabled = enabled;
                WaypointIndex = CompletedWaypoints = 0;
                patrolDirection = 1;
            }
            Bind(target);
            if (restartPose) reacquireAfter = Time.time+3.25f;
        }

        internal void AssignCampusPost(Transform[] points, PatrolGuard partner = null)
        {
            if (points == null || points.Length == 0 || !controller) return;
            waypoints = points;
            home = points[0].position;
            homeRotation = points[0].rotation;
            bool enabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(home,homeRotation);
            controller.enabled = enabled;
            WaypointIndex = 0;
            if (isDog) { patrolPartner = partner; alarmRecipient = partner; }
        }

        private void OnDisable() { HasLineOfSight = false; }
        private void Update()
        {
            if (Time.deltaTime <= 0 || !player || !controller.enabled || (playerGate && playerGate.IsBlocked)) return;
            if (Time.time >= nextSense)
            {
                float interval = IsPursuing ? .095f : .145f;
                nextSense = Time.time + interval;
                evidence?.Sample(playerController, playerBudget);
                HasLineOfSight = SenseVisual(player, out sightStrength);
                if (HasLineOfSight)
                {
                    Vector3 travel = Vector3.ProjectOnPlane(player.position - lastKnownPosition, Vector3.up);
                    if (travel.sqrMagnitude is > .018f and < 3f) lastSeenDirection = travel.normalized;
                    lastKnownPosition = player.position;
                    returningFromLimit = false;
                    if (isDog && Time.time >= nextBark && (IsPursuing || visibleTime >= .32f)) Bark(transform.position);
                }
                else if (isDog && !IsPursuing && Time.time >= nextSniff && State != GuardState.CheckHiding &&
                    !returningFromLimit && Time.time >= reacquireAfter &&
                    evidence && evidence.TryFind(transform.position + Vector3.up * .28f, scentSequence, this, out var mark))
                {
                    nextSniff = Time.time + .85f;
                    scentSequence = mark.sequence;
                    lastNoise = mark.position;
                    heardUntil = Time.time + 3.6f * HUSEscape.Player.EscapeDifficulty.Search(Difficulty);
                    SetState(GuardState.Sniff);
                }
                else if (!IsPursuing && State is not (GuardState.CheckHiding or GuardState.Listen or GuardState.Investigate or GuardState.Sniff) &&
                    Time.time >= nextFootstep && (!playerBudget || !playerBudget.Hidden) &&
                    CanHear(player,MovementSpeed(),IsCrouching()))
                {
                    nextFootstep=Time.time+1.6f;
                    ReceiveAlarm(player.position);
                }
            }

            if (HasLineOfSight)
            {
                unseenTime = 0;
                visibleTime += Time.deltaTime * sightStrength * HUSEscape.Player.EscapeDifficulty.Detection(Difficulty);
                if (!IsPursuing && Time.time >= reacquireAfter)
                {
                    float close = FlatDistance(transform.position, player.position);
                    float threshold = close <= 2.75f ? Mathf.Min(.34f, alertDelay) : alertDelay;
                    SetState(visibleTime >= threshold ? GuardState.Chase :
                        visibleTime >= threshold * .57f ? GuardState.Alert : GuardState.Suspicious);
                }
            }
            else
            {
                visibleTime = Mathf.MoveTowards(visibleTime, 0, Time.deltaTime * 1.15f);
                unseenTime += Time.deltaTime;
            }

            switch (State)
            {
                case GuardState.Attack:
                    Gravity();
                    return;
                case GuardState.Chase:
                    float pursuitTime=Time.time-chaseSince;
                    if (pursuitTime >= maxChaseTime*1.8f &&
                        FlatDistance(home,transform.position) >= maxChaseDistance &&
                        FlatDistance(transform.position,lastKnownPosition) > captureDistance+1.25f)
                    {
                        returningFromLimit=true;
                        reacquireAfter=Time.time+3.2f;
                        SetState(GuardState.Return);
                        return;
                    }
                    if (HasLineOfSight)
                    {
                        if (TryCapture()) return;
                        MoveTo(lastKnownPosition, chaseSpeed, isDog ? 1.25f : captureDistance * .75f);
                        return;
                    }
                    if (unseenTime >= forgetDelay * HUSEscape.Player.EscapeDifficulty.Search(Difficulty) || (pursuitTime >= maxChaseTime &&
                        FlatDistance(home, transform.position) >= maxChaseDistance))
                        SetState(isDog ? GuardState.Lost : GuardState.Search);
                    else MoveTo(lastKnownPosition, chaseSpeed, .38f);
                    return;
                case GuardState.Alert:
                case GuardState.Suspicious:
                    if (!HasLineOfSight && unseenTime > .48f) SetState(GuardState.Search);
                    Turn(lastKnownPosition - transform.position);
                    Gravity();
                    return;
                case GuardState.Listen:
                    if (Time.time - stateSince >= listenSeconds)
                        SetState(GuardState.Investigate);
                    Turn(lastNoise - transform.position);
                    Gravity();
                    return;
                case GuardState.Sniff:
                case GuardState.Investigate:
                    if (FlatDistance(transform.position, lastNoise) < .72f || Time.time >= heardUntil)
                    {
                        lastKnownPosition = lastNoise;
                        if (isDog && State == GuardState.Sniff && Time.time < heardUntil && Time.time >= nextBark)
                        { Bark(transform.position); SetState(GuardState.Bark); }
                        else SetState(GuardState.Search);
                    }
                    else MoveTo(lastNoise, speed, .38f);
                    return;
                case GuardState.Bark:
                case GuardState.Lost:
                    if (Time.time - stateSince > .55f) SetState(GuardState.Search);
                    Gravity();
                    return;
                case GuardState.CheckHiding:
                    if (FlatDistance(transform.position, lastKnownPosition) <= 1.05f)
                    {
                        if (!reachedHidingEntrance) { reachedHidingEntrance = true; sweepAt = Time.time; }
                        Turn(lastKnownPosition - transform.position);
                        Gravity();
                    }
                    else if (Time.time-stateSince > 4.8f * HUSEscape.Player.EscapeDifficulty.Search(Difficulty) || blockedFor > 1.6f)
                        SetState(GuardState.Search);
                    else MoveTo(lastKnownPosition, speed, .70f);
                    if (reachedHidingEntrance && Time.time - sweepAt > inspectionSeconds+1.9f)
                        SetState(GuardState.Search);
                    return;
                case GuardState.Search:
                    Sweep();
                    return;
                case GuardState.Idle:
                    if (Time.time >= patrolPauseUntil) SetState(GuardState.Patrol);
                    else transform.Rotate(0, Mathf.Sin((Time.time - stateSince) * 3f) * 38f * Time.deltaTime, 0);
                    Gravity();
                    return;
                default:
                    MovePatrol();
                    return;
            }
        }

        private void Sweep()
        {
            float duration = Mathf.Max(searchTime, isDog ? 4.6f : 6.5f) * HUSEscape.Player.EscapeDifficulty.Search(Difficulty);
            if (Time.time - stateSince >= duration)
            {
                returningFromLimit = true;
                SetState(GuardState.Return);
                return;
            }

            if (Time.time >= sweepAt && (sweepIndex == 0 || FlatDistance(transform.position, sweepTarget) <= .65f ||
                Time.time - sweepAt > 1.4f))
            {
                Vector3 direction = lastSeenDirection.sqrMagnitude > .01f ? lastSeenDirection : transform.forward;
                float angle = sweepIndex == 1 ? 0 : (sweepIndex % 2 == 0 ? 62 : -68);
                float radius = sweepIndex == 0 ? 0 : Mathf.Min(1.45f + sweepIndex * .42f, 3.35f);
                Vector3 mark = lastKnownPosition + Quaternion.Euler(0, angle, 0) * direction * radius;
                if (NavMesh.SamplePosition(mark, out var sample, .8f, NavMesh.AllAreas) &&
                    Mathf.Abs(sample.position.y - mark.y) <= .9f) mark = sample.position;
                else if (EvidenceOccluded(lastKnownPosition + Vector3.up * .6f, mark + Vector3.up * .6f)) mark = lastKnownPosition;
                sweepTarget = mark;
                sweepIndex++;
                sweepAt = Time.time + .52f;
            }

            if (FlatDistance(transform.position, sweepTarget) > .62f) MoveTo(sweepTarget, speed, .42f);
            else
            {
                transform.Rotate(0, (isDog ? 40 : 60) * Time.deltaTime, 0);
                Gravity();
            }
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
            if (!isActiveAndEnabled || captureReported || State != GuardState.Chase || Time.deltaTime <= 0 ||
                player == null || !player.gameObject.activeInHierarchy || FlatDistance(transform.position, player.position) > captureDistance ||
                Mathf.Abs(transform.position.y - player.position.y) > 1.25f || !CanSee(player)) return false;
            var gate = player.GetComponent<HUSEscape.Player.GameplayInputGate>();
            if (gate == null || gate.IsBlocked || PlayerCaught == null) return false;
            captureReported = true;
            SetState(GuardState.Attack);
            PlayerCaught.Invoke(this);
            return true;
        }
        public bool TryCaptureWitnessedHide()
        {
            if (!CanCheckWitnessedHide || captureReported || (playerGate && playerGate.IsBlocked) || PlayerCaught == null)
                return false;
            captureReported = true;
            SetState(GuardState.Attack);
            PlayerCaught.Invoke(this);
            return true;
        }

        public bool HearImpact(Vector3 position, float radius, bool distraction = false)
        {
            var from = transform.position + Vector3.up * (isDog ? .34f : .85f);
            var to = position + Vector3.up * .24f;
            float effective = Mathf.Min(radius, hearingRange * (isDog ? 1.32f : 1f));
            if (EvidenceOccluded(from, to)) effective *= .42f;
            if ((from - to).sqrMagnitude > effective * effective) return false;
            if (distraction && Time.time - distractionAt < 7f && (lastDistraction - position).sqrMagnitude < 3.1f)
                return false;
            if (distraction) { distractionAt = Time.time; lastDistraction = position; }
            if (distraction && State == GuardState.Chase && !HasLineOfSight && unseenTime >= .45f &&
                Mathf.Abs(transform.position.y-position.y) < 1.25f)
            {
                lastNoise = position;
                heardUntil = Time.time+4.4f;
                SetState(GuardState.Listen);
                return true;
            }
            return AcceptAlarm(position);
        }

        internal bool EvidenceOccluded(Vector3 from, Vector3 to) => Occluded(from, to, player);
        private float MovementSpeed() => playerController == null ? 0 : Vector3.ProjectOnPlane(playerController.velocity, Vector3.up).magnitude;
        private bool IsCrouching() => playerMotor && playerMotor.IsCrouching;
        /// <summary>Movement changes visibility without changing Player input or movement parameters.</summary>
        public bool CanSee(Transform target) => SenseVisual(target, out _);

        private bool SenseVisual(Transform target, out float strength)
        {
            strength = 0;
            if (!target || (target == player && playerBudget && (playerBudget.Cloaked || playerBudget.Hidden))) return false;
            Vector3 origin = transform.TransformPoint(controller.center) +
                Vector3.up * controller.height * (isDog ? .08f : .32f);
            Vector3 center = target == player && playerController ? playerController.bounds.center : target.position + Vector3.up * .56f;
            Vector3 delta = center - origin;
            Vector3 horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
            float distance = delta.magnitude;
            bool close = horizontal.sqrMagnitude < 2.10f*2.10f && Mathf.Abs(delta.y)<1.2f;
            bool crouch = target == player && IsCrouching();
            float cone = fieldOfView * .5f + (IsPursuing ? 16f : 0f);
            float angle = Vector3.Angle(transform.forward, horizontal);
            if ((angle >= cone && (!close || angle >= (isDog ? 142f : 112f))) ||
                Mathf.Abs(delta.y)>SightHeightTolerance+horizontal.magnitude*.12f || distance > sightRange*1.22f) return false;

            float visibility = close || isDog || target != player ? 1f : LocalVisibility(center);
            float motion = target != player ? 1f : crouch ? .62f : MovementSpeed() > 4.5f ? 1.17f : 1f;
            float edge = close ? 1f : Mathf.Lerp(.54f, 1f, 1 - Mathf.InverseLerp(cone * .43f, cone, angle));
            float range = sightRange * motion * visibility * Mathf.Lerp(.74f, 1f, edge);
            if (!close && distance > range) return false;
            Vector3 high = center + Vector3.up * (crouch ? .19f : .46f);
            Vector3 chest = center + Vector3.up * (crouch ? -.19f : .12f);
            if (Occluded(origin, high, target) && Occluded(origin, chest, target) &&
                Occluded(origin, chest + target.right * .18f, target)) return false;
            strength = close ? 1.35f : Mathf.Lerp(.54f, 1.13f, 1 - distance / range) * visibility * edge;
            return true;
        }

        private float LocalVisibility(Vector3 center)
        {
            float lit = darkVisibility;
            if (playerLamp && playerLamp.IsLighting)
            {
                var lamp=playerLamp.PresentationLamp;
                Vector3 toGuard=transform.position+Vector3.up*.88f-lamp.transform.position;
                if (Vector3.Angle(lamp.transform.forward,toGuard)<lamp.spotAngle*.69f &&
                    toGuard.sqrMagnitude<lamp.range*lamp.range && !EvidenceOccluded(lamp.transform.position,lamp.transform.position+toGuard))
                    return 1.10f;
                lit=Mathf.Max(lit,.87f);
            }
            if (sceneLights == null) return lit;
            foreach (var light in sceneLights)
            {
                if (!light || !light.isActiveAndEnabled || light.intensity <= .05f) continue;
                if (light.type == LightType.Directional) { lit = Mathf.Max(lit, .86f); continue; }
                Vector3 ray = center - light.transform.position;
                if (light.type == LightType.Spot && Vector3.Angle(light.transform.forward, ray) > light.spotAngle * .55f &&
                    !light.transform.IsChildOf(player)) continue;
                if (ray.sqrMagnitude > light.range * light.range * .72f) continue;
                if (Occluded(light.transform.position,center,player)) continue;
                if (light.transform.IsChildOf(player)) return 1.12f;
                lit = Mathf.Max(lit, .97f);
                if (lit >= .97f) break;
            }
            return lit;
        }

        /// <summary>Prototype movement sound: stationary is silent, crouch is quieter; walls reduce range to 35%.</summary>
        public bool CanHear(Transform target, float movementSpeed, bool crouched)
        {
            if (target == null || movementSpeed < .86f ||
                Mathf.Abs(transform.position.y-target.position.y)>1.25f) return false;
            float pace = crouched ? .18f : movementSpeed >= 4.55f ? 1f : .43f;
            float radius=hearingRange*(isDog ? 1f : .78f)*pace*HUSEscape.Player.EscapeDifficulty.Hearing(Difficulty);
            Vector3 from = transform.position + Vector3.up * (isDog ? .15f : .55f), to = target.position + Vector3.up * .3f;
            if (Occluded(from, to, target)) radius *= .35f;
            return Vector3.Distance(from, to) <= radius;
        }
        private bool Occluded(Vector3 from, Vector3 to, Transform target)
        {
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < .0001f) return false;
            int count = Physics.RaycastNonAlloc(from, delta.normalized, hits, delta.magnitude, sightMask, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return true;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.transform.IsChildOf(transform) &&
                    (!target || !hits[i].collider.transform.IsChildOf(target))) return true;
            return false;
        }
        /// <summary>Receives only a reported position, never a live player reference from the alarm sender.</summary>
        public void ReceiveAlarm(Vector3 reportedPosition) => AcceptAlarm(reportedPosition);
        private bool AcceptAlarm(Vector3 reportedPosition)
        {
            if (!isActiveAndEnabled || IsPursuing || HasLineOfSight || returningFromLimit || Time.time < reacquireAfter ||
                !float.IsFinite(reportedPosition.x) || !float.IsFinite(reportedPosition.y) || !float.IsFinite(reportedPosition.z) ||
                Mathf.Abs(transform.position.y - reportedPosition.y) > 2.5f ||
                (FlatDistance(home,reportedPosition) > maxChaseDistance &&
                 FlatDistance(transform.position,reportedPosition) > hearingRange)) return false;
            if (State == GuardState.CheckHiding) return false;
            lastNoise = reportedPosition;
            heardUntil = Time.time + 5.2f;
            if (State is not (GuardState.Investigate or GuardState.Listen or GuardState.CheckHiding))
                SetState(GuardState.Listen);
            return true;
        }

        internal bool HearHiding(Vector3 entrance, bool recoveringBreath)
        {
            if (!this || !isActiveAndEnabled || IsPursuing || State == GuardState.CheckHiding ||
                Time.time < nextCoverCheck || Time.time < reacquireAfter ||
                Mathf.Abs(transform.position.y-entrance.y)>1.15f) return false;
            float radius=(recoveringBreath ? 3.2f : 1.65f)*HUSEscape.Player.EscapeDifficulty.Hearing(Difficulty);
            Vector3 own=transform.position+Vector3.up*(isDog ? .39f : .94f);
            Vector3 sound=entrance+Vector3.up*.76f;
            if ((own-sound).sqrMagnitude > radius*radius || EvidenceOccluded(own,sound)) return false;
            nextCoverCheck=Time.time+9f;
            InspectHidingEntrance(entrance);
            return true;
        }

        /// <summary>A witnessed hiding entrance is a physical search target, even after sight is lost.</summary>
        public void InspectHidingEntrance(Vector3 entrance)
        {
            lastKnownPosition = entrance;
            lastNoise = entrance;
            unseenTime = forgetDelay;
            HasLineOfSight = false;
            reachedHidingEntrance = false;
            SetState(GuardState.CheckHiding);
        }
        private void MovePatrol()
        {
            if (isDog && patrolPartner && patrolPartner.isActiveAndEnabled &&
                Mathf.Abs(patrolPartner.transform.position.y - transform.position.y) < 1.6f &&
                FlatDistance(patrolPartner.transform.position, transform.position) < 36f)
            {
                var leader = patrolPartner.transform;
                Vector3 behind = leader.position - leader.forward * 2.27f;
                Vector3 right = behind + leader.right * (.73f * partnerOffset);
                if (!Clear(Vector3.ProjectOnPlane(right - transform.position, Vector3.up).normalized))
                {
                    partnerOffset = -partnerOffset;
                    right = behind + leader.right * (.73f * partnerOffset);
                }
                if (FlatDistance(transform.position,leader.position) < 1.10f ||
                    FlatDistance(right,transform.position) < .58f) Gravity();
                else MoveTo(right, speed * (FlatDistance(leader.position,transform.position) > 4f ? 1.38f : 1.05f), .47f);
                returningFromLimit = false;
                if (State == GuardState.Return) SetState(GuardState.Patrol);
                return;
            }
            if (waypoints == null || waypoints.Length == 0)
            {
                if (State == GuardState.Return && FlatDistance(transform.position, home) > .5f)
                    MoveTo(home, speed, .25f);
                else { returningFromLimit = false; SetState(GuardState.Patrol); Gravity(); }
                return;
            }
            WaypointIndex %= waypoints.Length;
            var waypoint = waypoints[WaypointIndex];
            if (!waypoint || blockedFor>2.35f)
            {
                StepPatrol();
                blockedFor=0;cornerCount=0; nextPath=0;
                Gravity();return;
            }
            if (FlatDistance(waypoint.position,transform.position)<.4f && Mathf.Abs(waypoint.position.y-transform.position.y)<.72f)
            {
                CompletedWaypoints++;
                if(waypoints.Length>3 && CompletedWaypoints%(waypoints.Length*2)==waypoints.Length+1)
                    patrolDirection=-patrolDirection;
                StepPatrol();
                if (State == GuardState.Return)
                { returningFromLimit = false; reacquireAfter = Time.time + 2; SetState(GuardState.Patrol); }
                if (waypoints.Length > 1 && CompletedWaypoints % (isDog ? 4 : 3) == 1)
                { patrolPauseUntil = Time.time + (isDog ? 1.1f : .82f); SetState(GuardState.Idle); }
                Gravity(); return;
            }
            MoveTo(waypoint.position, speed, .25f);
        }
        private void StepPatrol()
        {
            WaypointIndex=(WaypointIndex+waypoints.Length+patrolDirection)%waypoints.Length;
        }

        private void MoveTo(Vector3 position, float moveSpeed, float stopDistance)
        {
            Vector3 delta = position - transform.position; delta.y = 0;
            if (delta.magnitude < stopDistance && Mathf.Abs(position.y-transform.position.y)<.65f)
            { blockedFor=0; Gravity(); return; }
            Vector3 direction = DirectionOnPath(position, delta.normalized);
            if (!Clear(direction))
            {
                Vector3 left = Quaternion.Euler(0, -55, 0) * direction;
                Vector3 right = Quaternion.Euler(0, 55, 0) * direction;
                if (Clear(left)) direction = left;
                else if (Clear(right)) direction = right;
                else { RecordBlock(); Turn(delta); Gravity(); return; }
            }
            if (direction.sqrMagnitude < .002f) { RecordBlock(); Gravity(); return; }
            Turn(direction);
            Vector3 before=transform.position;
            float pace=Mathf.Max(0,moveSpeed)*HUSEscape.Player.EscapeDifficulty.Speed(Difficulty);
            controller.Move((direction*pace+Vector3.down*3)*Time.deltaTime);
            if (FlatDistance(before,transform.position) < pace*Time.deltaTime*.22f) RecordBlock();
            else blockedFor = 0;
        }

        private void RecordBlock()
        {
            blockedFor += Time.deltaTime;
            if (blockedFor < .46f || Time.time < nextBlockedRepath) return;
            nextBlockedRepath = Time.time + .38f;
            cornerCount = 0;
            nextPath = 0;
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
            return Mathf.Abs(destination.y-transform.position.y)>1.65f ? Vector3.zero : fallback;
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
            blockedFor=0;
            cornerCount = 0;
            nextPath = 0;
            if (value == GuardState.Chase) chaseSince = Time.time;
            if (value == GuardState.Search) { sweepTarget = lastKnownPosition; sweepAt = Time.time; sweepIndex = 0; }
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
