using UnityEngine;

namespace HUSEscape.World
{
    public sealed class T3Scanner : MonoBehaviour
    {
        public T3Expansion expansion;
        public bool mobile;
        public bool chaseOnly;
        public Transform[] route;
        public Renderer indicator;
        public Light scan;
        public Material safe, suspicious, alarm;
        public AudioClip warningCue;
        private AudioSource warning;
        [SerializeField] private float speed = 2.3f, range = 8, angle = 66;
        private int next;
        private float elapsed, exposure;
        private Quaternion rest;
        private int signal = -1;
        private AudioSource motor;

        private void Awake()
        {
            rest = transform.rotation;
            if (warningCue)
            {
                warning = gameObject.AddComponent<AudioSource>();
                warning.playOnAwake = false;
                warning.spatialBlend = 1;
                warning.rolloffMode = AudioRolloffMode.Linear;
                warning.maxDistance = 10;
                warning.volume = .32f;
            }
            if (!mobile || !expansion.droneCue) return;
            motor = gameObject.AddComponent<AudioSource>();
            motor.playOnAwake = false;
            motor.clip = expansion.droneCue;
            motor.loop = true;
            motor.spatialBlend = 1;
            motor.minDistance = 1;
            motor.maxDistance = 8;
            motor.rolloffMode = AudioRolloffMode.Linear;
            motor.volume = .19f;
            motor.pitch = 1.35f;
        }
        private void Update()
        {
            if (!expansion.AllowsInput) { if (motor && motor.isPlaying) motor.Pause(); return; }
            if (chaseOnly && !expansion.Alert || !mobile && expansion.CamerasOffline || expansion.IsJammed(transform.position))
            { exposure = 0; SetSignal(0, false); if (motor) motor.Stop(); return; }
            if (motor && !motor.isPlaying) motor.Play();
            elapsed += Time.deltaTime;
            if (mobile && route.Length > 0)
            {
                var goal = route[next].position;
                Vector3 heading = goal - transform.position;
                if (heading.sqrMagnitude < .07f) next = (next + 1) % route.Length;
                else
                {
                    transform.position = Vector3.MoveTowards(transform.position, goal, speed * HUSEscape.Player.EscapeDifficulty.Speed(expansion.Difficulty) * Time.deltaTime);
                    Quaternion desired = Quaternion.LookRotation(heading.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, Time.deltaTime * 140);
                }
            }
            else transform.rotation = rest * Quaternion.Euler(0, Mathf.Sin(elapsed * 1.2f) * 48, 0);
            Vector3 target = expansion.entry.player.bounds.center;
            Vector3 delta = target - transform.position;
            bool facing = delta.sqrMagnitude <= range * range && Vector3.Angle(transform.forward, delta) < angle * .5f;
            bool visible = facing && !expansion.budget.Cloaked && !expansion.budget.Hidden &&
                Physics.Raycast(transform.position, delta.normalized, out var ray, range, ~0, QueryTriggerInteraction.Ignore) &&
                ray.collider == expansion.entry.player;
            exposure = Mathf.Clamp(exposure + Time.deltaTime * (visible ? HUSEscape.Player.EscapeDifficulty.Detection(expansion.Difficulty) : -1.6f), 0, 2);
            SetSignal(exposure >= .9f ? 2 : exposure > 0 ? 1 : 0, true);
            if (exposure >= 1.85f) expansion.Fail(mobile ? "Drone đã báo động và khóa khu vực." : "Camera đã nhận diện bạn.");
        }
        private void SetSignal(int value, bool active)
        {
            if (scan && scan.enabled != active) scan.enabled = active;
            if (signal == value) return;
            signal = value;
            if (active && value == 2 && warning) warning.PlayOneShot(warningCue);
            indicator.sharedMaterial = value == 2 ? alarm : value == 1 ? suspicious : safe;
            if (scan) scan.color = value == 2 ? Color.red : value == 1 ? new Color(1, .55f, .12f) : new Color(.26f, .60f, 1);
        }
    }
}
