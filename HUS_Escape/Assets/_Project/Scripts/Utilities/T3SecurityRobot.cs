using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Security pursuer confined to the east technical floor, with a warning before pursuit.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class T3SecurityRobot : MonoBehaviour
    {
        public T3Expansion expansion;
        public Transform[] route;
        public GameObject body;
        public Light optic;
        public AudioClip motorClip, warningClip;
        private CharacterController mover;
        private AudioSource motor, warning;
        private Vector3 home, lastSeen;
        private float grace, memory;
        private int waypoint;
        private float nextRoute;
        private int pathCount, pathPoint;
        private Vector3 pathTarget;
        private float blockedSeconds;
        private SecurityStairs.Ramp[] stairs;
        private bool onStair;
        private Vector3 stairExit;
        private float stairBlocked;
        private Vector3 stairEntry;
        private int stairLane;
        private readonly Vector3[] pathCorners=new Vector3[64];
        private UnityEngine.AI.NavMeshPath navPath;
        private bool started;
        private readonly System.Collections.Generic.List<Vector3> pursuitTrail = new(64);
        private float nextTrailSample, nextWarning, nextSearch;
        private Vector3 searchTarget;
        private int searchStep;
        private float nextVerification;
        private bool searching;
        private float pursuitSpeed = 3.65f;
        public bool CanTrackPlayer { get; private set; }
        public float Awareness => CanTrackPlayer ? 3 : started && memory>0 ? 2 : 0;

        public void Investigate(Vector3 point)
        {
            if(!started || CanTrackPlayer || point.x<-31.05f || point.x>-22.5f || point.z<87 || point.z>107)return;
            lastSeen=point;
            memory=4.5f;
        }

        private void Awake()
        {
            mover = GetComponent<CharacterController>();
            home = transform.position;
            if (SecurityRoute.Polish)
            {
                // Only the CharacterController drives Jackal.
                if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent)) agent.enabled = false;
                mover.radius = Mathf.Min(mover.radius, .31f);
                mover.stepOffset = .37f;
                mover.skinWidth = .045f;
                mover.minMoveDistance = 0;
            }
            if (SecurityRoute.Revised) stairs=SecurityStairs.Find(expansion);
            motor = Source(motorClip, true);
            warning = Source(warningClip, false);
            body.SetActive(SecurityRoute.Active);
            mover.enabled = false;
            optic.enabled = false;
        }

        private AudioSource Source(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.maxDistance = 13;
            source.volume = loop ? .20f : .64f;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        private bool ClearTo(Vector3 point)
        {
            Vector3 from=transform.position+Vector3.up*.62f;
            Vector3 delta=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);
            if(delta.sqrMagnitude<.01f)return true;
            return !Physics.SphereCast(from,.32f,delta.normalized,out var hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore) ||
                hit.collider==expansion.entry.player;
        }

        private void Update()
        {
            if (!expansion.Alert)
            {
                CanTrackPlayer=false;
                if (started)
                {
                    started = false;
                    body.SetActive(SecurityRoute.Active); optic.enabled = false;
                    motor.Stop(); warning.Stop();
                    mover.enabled = false; transform.position = home;
                    memory = 0; waypoint = 0; onStair=false; stairBlocked=0; pathCount=pathPoint=0;
                    pursuitTrail.Clear(); searching = false; nextTrailSample = nextWarning = nextSearch = 0;
                }
                return;
            }

            if (!expansion.AllowsInput) { if (motor.isPlaying) motor.Pause(); return; }
            if (!started)
            {
                started = true; grace = SecurityRoute.Active ? 3.4f : 2.2f;
                if (SecurityRoute.Survival && expansion.SecurityFlag(SecurityRoute.LaserIntel)) grace += 5f;
                if (SecurityRoute.Active) { lastSeen=expansion.entry.player.transform.position; memory=6f; }
                body.SetActive(true); optic.enabled = true; mover.enabled = true; warning.Play();
                if (SecurityRoute.Polish) Debug.Log($"[V45.3 Jackal] Chase started at {transform.position:F2}");
            }

            if (!motor.isPlaying) motor.Play();
            float dt = Time.deltaTime;
            grace -= dt;
            optic.color = grace > 0 ? Color.Lerp(Color.yellow, Color.red, Mathf.PingPong(Time.time * 4, 1)) : Color.red;
            var player = expansion.entry.player;
            if (SecurityRoute.Polish)
            {
                UpdatePursuit(player, dt);
                return;
            }
            if (SecurityRoute.Revised && onStair && grace<=0)
            {
                WalkStair(dt);
                return;
            }
            var target = player.bounds.center;
            var origin = transform.position + Vector3.up * 1.05f;
            var ray = target - origin;
            bool inLane = SecurityRoute.Active || target.x > -31.2f && target.x < -22.35f && target.z > 87 && target.z < 107.7f &&
                player.bounds.min.y > 10.65f;
            bool visible = inLane && !expansion.budget.Cloaked && !expansion.budget.Hidden && ray.sqrMagnitude <= 100 &&
                Physics.Raycast(origin, ray.normalized, out var hit, ray.magnitude + .03f, ~0, QueryTriggerInteraction.Ignore) && hit.collider == player;
            CanTrackPlayer=visible;
            if (visible) { lastSeen = player.transform.position; memory = SecurityRoute.Revised ? 12f : 5f; }
            else memory -= dt;
            if (grace > 0) return;

            if (visible && ray.sqrMagnitude < 1.15f)
            {
                expansion.Fail("Robot an ninh chặn lối. Hãy rẽ qua vách hoặc dùng cầu vòng.");
                return;
            }

            if (SecurityRoute.Active)
            {
                var destination=memory > 0 ? lastSeen : home;
                if (!ApproachStair(destination,dt)) FollowSecurityPath(destination,dt);
                return;
            }
            var goal = memory > 0 ? lastSeen : route[waypoint].position;
            var delta = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
            if(memory>0 && (delta.sqrMagnitude<.27f || !visible && delta.sqrMagnitude<.8f))
            {
                transform.Rotate(0,64*dt,0);
                mover.Move(Vector3.down*.12f);
                return;
            }

            if(!ClearTo(goal))
            {
                Vector3 corner=transform.position;
                float best=float.PositiveInfinity;
                foreach(var anchor in route)
                {
                    float cost=(anchor.position-goal).sqrMagnitude+(anchor.position-transform.position).sqrMagnitude*.35f;
                    if(cost>=best || (anchor.position-transform.position).sqrMagnitude<.35f || !ClearTo(anchor.position))continue;
                    best=cost;corner=anchor.position;
                }
                delta=Vector3.ProjectOnPlane(corner-transform.position,Vector3.up);
            }
            if (delta.sqrMagnitude < .14f && memory <= 0) waypoint = (waypoint + 1) % route.Length;
            if (delta.sqrMagnitude > .04f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 160 * dt);
            var step = delta.normalized * ((memory > 0 ? 3.1f : 1.6f) * HUSEscape.Player.EscapeDifficulty.Speed(expansion.Difficulty) * dt);
            var position = transform.position + step;
            if (position.x < -31.05f || position.x > -22.5f || position.z < 87f || position.z > 107f) step = Vector3.zero;
            mover.Move(step + Vector3.down * .12f);
        }

        private void UpdatePursuit(CharacterController player, float dt)
        {
            var playerMotor = player.GetComponent<HUSEscape.Player.PlayerController>();
            bool finalSeconds = expansion.EscapeRemaining <= 15f;
            pursuitSpeed = (playerMotor ? playerMotor.SprintTopSpeed : 6.4f) * .925f * (finalSeconds ? 1.2f : 1f);
            if (expansion.BeamsPowered && SecurityPassage.InLaserHall(transform.position)) pursuitSpeed *= .72f;
            optic.color = finalSeconds ? Color.Lerp(new Color(.3f,0,0), Color.red, Mathf.PingPong(Time.time * 5,1)) : Color.red;
            if (finalSeconds && Time.time >= nextWarning)
            {
                nextWarning = Time.time + 3.2f;
                warning.Play();
            }

            var sample = player.bounds.center;
            sample.y = player.bounds.min.y;
            var origin = transform.position + Vector3.up * .6f;
            Vector3 line = player.bounds.center - origin;
            CanTrackPlayer = !expansion.budget.Hidden && line.sqrMagnitude < 23f * 23f &&
                Physics.Raycast(origin, line.normalized, out var hit, line.magnitude + .25f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == player;
            if (CanTrackPlayer)
            {
                lastSeen = sample;
                searching = false;
                // Keep the trail only when it contains a transfer between floors.
                if (SecurityStairs.Level(sample.y) == SecurityStairs.Level(transform.position.y)) pursuitTrail.Clear();
            }

            // Retain path around opaque corners. Search never returns to the dormant spawn.
            if (Time.time >= nextTrailSample && !expansion.budget.Hidden)
            {
                nextTrailSample = Time.time + .28f;
                if (pursuitTrail.Count == 0 || (pursuitTrail[pursuitTrail.Count - 1] - sample).sqrMagnitude > .8f)
                {
                    if (pursuitTrail.Count == 64) pursuitTrail.RemoveAt(0);
                    pursuitTrail.Add(sample);
                }
            }
            if (grace > 0) return;
            if (SecurityV453.Trace && Time.time > nextVerification)
            {
                nextVerification = Time.time + 2f;
                Debug.Log($"[V45.3 verify Jackal] at={transform.position:F2}; player={sample:F2}; track={CanTrackPlayer}; corners={pathPoint}/{pathCount}; ramp={onStair}");
            }
            if (CanTrackPlayer && line.sqrMagnitude < 1.55f)
            {
                expansion.Fail("Jackal đã bắt được bạn.");
                return;
            }
            if (onStair) { WalkStair(dt); return; }

            while (pursuitTrail.Count > 0 && (pursuitTrail[0] - transform.position).sqrMagnitude < 1.45f)
                pursuitTrail.RemoveAt(0);
            Vector3 destination = CanTrackPlayer ? sample : pursuitTrail.Count > 0 ? pursuitTrail[0] : lastSeen;
            if (!CanTrackPlayer && pursuitTrail.Count == 0 && (searching || (destination - transform.position).sqrMagnitude < 1.5f))
            {
                if (!searching || Time.time >= nextSearch)
                {
                    searching = true;
                    nextSearch = Time.time + 1.25f;
                    searchTarget = lastSeen + Quaternion.Euler(0, 90f * searchStep++, 0) * Vector3.forward * 2.4f;
                }
                destination = searchTarget;
            }
            if (!ApproachStair(destination, dt)) FollowSecurityPath(destination, dt);
        }

        private bool ApproachStair(Vector3 target,float dt)
        {
            if (!SecurityRoute.Revised || stairs==null || stairs.Length!=2) return false;
            int level=SecurityStairs.Level(transform.position.y);
            int next=SecurityStairs.Level(target.y);
            if (level==next) return false;
            bool drop=next<level;
            var ramp=stairs[drop ? level-1 : level];
            var entry=drop ? ramp.High : ramp.Low;
            var flat=Vector3.ProjectOnPlane(entry-transform.position,Vector3.up);
            if (flat.sqrMagnitude>.36f || Mathf.Abs(entry.y-transform.position.y)>1.35f)
            {
                FollowSecurityPath(entry,dt);
                return true;
            }
            stairEntry = entry;
            stairExit=drop ? ramp.Low : ramp.High;
            onStair=true; stairBlocked=0; stairLane=0;
            if (SecurityRoute.Polish) Debug.Log($"[V45.3 Jackal] Stair entered {level + 1} toward {next + 1}");
            WalkStair(dt);
            return true;
        }

        private void WalkStair(float dt)
        {
            var across = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(stairExit - stairEntry, Vector3.up).normalized);
            var target = stairExit + across * (stairLane == 1 ? .43f : stairLane == 2 ? -.43f : 0);
            Vector3 direction=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
            if(direction.sqrMagnitude<.10f && Mathf.Abs(stairExit.y-transform.position.y)<1.05f)
            {
                onStair=false; nextRoute=0; pathCount=pathPoint=0;
                if (SecurityRoute.Polish) Debug.Log($"[V45.3 Jackal] Stair completed at {transform.position:F2}");
                return;
            }
            if (direction.sqrMagnitude>.001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),210f*dt);
            float step=Mathf.Min((SecurityRoute.Polish ? pursuitSpeed * .82f : 3.5f)*dt,direction.magnitude);
            var old=transform.position;
            mover.Move(direction.normalized*step+Vector3.down*(SecurityRoute.Polish ? 9f : 5f)*dt);
            bool progressed=Vector3.ProjectOnPlane(transform.position-old,Vector3.up).sqrMagnitude>
                step*step*.09f && step>.0001f;
            stairBlocked=progressed ? 0 : stairBlocked+dt;
            if (SecurityRoute.Polish && stairBlocked > .34f)
            {
                stairLane = (stairLane + 1) % 3;
                stairBlocked = 0;
            }
            else if (stairBlocked>1.15f) { onStair=false; nextRoute=0; pathCount=pathPoint=0; }
        }

        private void FollowSecurityPath(Vector3 target,float dt)
        {
            navPath ??= new UnityEngine.AI.NavMeshPath();
            if (Time.time>=nextRoute && (SecurityRoute.Polish || !SecurityRoute.Revised || pathPoint>=pathCount ||
                (pathTarget-target).sqrMagnitude>.64f || blockedSeconds>.42f))
            {
                nextRoute=Time.time+(SecurityRoute.Polish ? .28f : .32f);
                pathTarget=target;
                blockedSeconds=0;
                pathCount=pathPoint=0;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position,out var from,1.25f,UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.SamplePosition(target,out var to,1.25f,UnityEngine.AI.NavMesh.AllAreas)
                    && Mathf.Abs(from.position.y-transform.position.y)<1.1f && Mathf.Abs(to.position.y-target.y)<1.1f
                    && UnityEngine.AI.NavMesh.CalculatePath(from.position,to.position,UnityEngine.AI.NavMesh.AllAreas,navPath))
                { pathCount=navPath.GetCornersNonAlloc(pathCorners); pathPoint=1; }
            }
            while (pathPoint<pathCount)
            {
                Vector3 delta=pathCorners[pathPoint]-transform.position;
                bool close=SecurityRoute.Revised ? Mathf.Abs(delta.y)<1.03f &&
                    Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude<.46f : delta.sqrMagnitude<.49f;
                if (!close) break;
                pathPoint++;
            }
            var goal=pathPoint<pathCount ? pathCorners[pathPoint] : target;
            var direction=Vector3.ProjectOnPlane(goal-transform.position,Vector3.up);
            if (direction.sqrMagnitude>.06f && (pathPoint<pathCount || Mathf.Abs(goal.y-transform.position.y)<.85f && ClearTo(goal)))
            {
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),174*dt);
                float speed = SecurityRoute.Polish ? pursuitSpeed : 3.65f * HUSEscape.Player.EscapeDifficulty.Speed(expansion.Difficulty);
                if (!SecurityRoute.Polish && SecurityRoute.Survival && expansion.BeamsPowered && SecurityPassage.InLaserHall(transform.position))
                    speed *= .70f;
                Vector3 before=transform.position;
                mover.Move(direction.normalized*Mathf.Min(speed*dt,direction.magnitude)+Vector3.down*4f*dt);
                if (Vector3.ProjectOnPlane(transform.position-before,Vector3.up).sqrMagnitude <
                    speed*speed*dt*dt*.09f) blockedSeconds+=dt;
                else blockedSeconds=0;
            }
            else mover.Move(Vector3.down*4f*dt);
        }
    }
}
