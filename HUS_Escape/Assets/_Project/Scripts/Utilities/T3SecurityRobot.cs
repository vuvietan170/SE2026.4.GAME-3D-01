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
        private bool started;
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
            motor = Source(motorClip, true);
            warning = Source(warningClip, false);
            body.SetActive(false);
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
                    body.SetActive(false); optic.enabled = false;
                    motor.Stop(); warning.Stop();
                    mover.enabled = false; transform.position = home;
                    memory = 0; waypoint = 0;
                }
                return;
            }

            if (!expansion.AllowsInput) { if (motor.isPlaying) motor.Pause(); return; }
            if (!started)
            {
                started = true; grace = 2.2f;
                body.SetActive(true); optic.enabled = true; mover.enabled = true; warning.Play();
            }

            if (!motor.isPlaying) motor.Play();
            float dt = Time.deltaTime;
            grace -= dt;
            optic.color = grace > 0 ? Color.Lerp(Color.yellow, Color.red, Mathf.PingPong(Time.time * 4, 1)) : Color.red;
            var player = expansion.entry.player;
            var target = player.bounds.center;
            var origin = transform.position + Vector3.up * 1.05f;
            var ray = target - origin;
            bool inLane = target.x > -31.2f && target.x < -22.35f && target.z > 87 && target.z < 107.7f &&
                player.bounds.min.y > 10.65f;
            bool visible = inLane && !expansion.budget.Cloaked && !expansion.budget.Hidden && ray.sqrMagnitude <= 100 &&
                Physics.Raycast(origin, ray.normalized, out var hit, ray.magnitude + .03f, ~0, QueryTriggerInteraction.Ignore) && hit.collider == player;
            CanTrackPlayer=visible;
            if (visible) { lastSeen = player.transform.position; memory = 5f; }
            else memory -= dt;
            if (grace > 0) return;

            if (visible && ray.sqrMagnitude < 1.15f)
            {
                expansion.Fail("Robot an ninh chặn lối. Hãy rẽ qua vách hoặc dùng cầu vòng.");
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
    }
}
