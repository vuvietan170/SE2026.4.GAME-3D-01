using UnityEngine;

namespace HUSEscape.World
{
    public sealed class T3Hazard : MonoBehaviour
    {
        public T3Expansion expansion;
        public enum Kind { Laser, SweepingLaser, PulseLaser, Electric, RhythmicDoor, Landing, Void, RotatingLaser }
        public Kind kind;
        public int floor;
        public Renderer surface;
        public Material safe, warning, armed;
        public Collider barrier;
        [SerializeField] private Transform doorSlats;
        private int displayedDoorSignal = -1;
        public float period = 5, phaseOffset;
        public float sweepHeight = .70f;
        public float lateralTravel;
        private Vector3 start;
        private float elapsed;
        private Bounds barrierBounds;
        private AudioSource cue;
        private int lastSignal = -1;

        private void Awake()
        {
            start = transform.localPosition;
            if (barrier) barrierBounds = barrier.bounds;
            if (doorSlats && surface) surface.forceRenderingOff = true;
            if (kind == Kind.PulseLaser || kind == Kind.Electric || kind == Kind.RhythmicDoor || kind == Kind.RotatingLaser)
            {
                cue = gameObject.AddComponent<AudioSource>();
                cue.playOnAwake = false;
                cue.spatialBlend = 1;
                cue.maxDistance = 8;
                cue.rolloffMode = AudioRolloffMode.Linear;
                cue.volume = .29f;
            }
        }
        private void Update()
        {
            if (!expansion.AllowsInput) return;
            elapsed += Time.deltaTime;
            Vector3 player = expansion.entry.player.bounds.center;
            var feet = player;
            feet.y = expansion.entry.player.bounds.min.y;
            float seedOffset = (unchecked(expansion.Seed * 397 + Mathf.RoundToInt(start.x*71 + start.z*13)) & 1023) / 1024f;
            float phase = Mathf.Repeat(elapsed + phaseOffset + seedOffset*period*.33f, period);
            if (kind == Kind.Landing)
            {
                if (GetComponent<Collider>().bounds.Contains(feet + Vector3.up * .15f) && expansion.entry.player.isGrounded)
                    expansion.ReachFloor(floor);
                return;
            }
            if (kind == Kind.Void)
            {
                if (GetComponent<Collider>().bounds.Contains(feet)) expansion.Fail("Bạn rơi xuống khe kỹ thuật. Hãy lấy đà hoặc đi đường vòng.");
                return;
            }

            bool cyclic = kind == Kind.PulseLaser || kind == Kind.Electric || kind == Kind.RhythmicDoor || kind == Kind.RotatingLaser;
            if(kind==Kind.RotatingLaser)transform.localRotation=Quaternion.Euler(0,elapsed*36,0);
            int signal = !cyclic || phase >= period * .65f ? 2 : phase >= period * .43f ? 1 : 0;
            if (kind == Kind.SweepingLaser)
                transform.localPosition = start + Vector3.up * (Mathf.Sin(elapsed * 1.65f) * sweepHeight) + Vector3.right * (Mathf.Sin(elapsed * 1.1f) * lateralTravel);
            if (signal != lastSignal)
            {
                lastSignal = signal;
                if (signal == 1 && cue && expansion.interactCue) cue.PlayOneShot(expansion.interactCue);
                if (surface) surface.sharedMaterial = signal == 0 ? safe : signal == 1 ? warning : armed;
            }
            if (kind == Kind.RhythmicDoor)
            {
                // Keep the physical door open until the player has cleared the moving area.
                bool close = signal == 2 && !barrierBounds.ExpandedContains(player);
                barrier.enabled = close;
                if (surface) surface.enabled = close || signal == 1;
                if (doorSlats)
                {
                    int doorSignal = close ? 2 : signal == 1 ? 1 : 0;
                    if (displayedDoorSignal != doorSignal)
                    {
                        displayedDoorSignal = doorSignal;
                        doorSlats.gameObject.SetActive(doorSignal != 0);
                        var scale = doorSlats.localScale;
                        scale.y = doorSignal == 1 ? .18f : 1f;
                        doorSlats.localScale = scale;
                    }
                }
                return;
            }
            if (signal != 2 || !surface) return;
            if(kind==Kind.RotatingLaser)
            {
                var local=transform.InverseTransformPoint(new Vector3(feet.x,transform.position.y,feet.z));
                if(Mathf.Abs(local.x)>.51f || Mathf.Abs(local.z)>.5f+.17f/transform.lossyScale.z)return;
            }
            Bounds bounds = surface.bounds;
            bounds.Expand(new Vector3(.42f, 0, .42f));
            if (feet.x < bounds.min.x || feet.x > bounds.max.x || feet.z < bounds.min.z || feet.z > bounds.max.z) return;
            if (kind == Kind.Electric)
            {
                if (feet.y >= bounds.min.y - .12f && feet.y <= bounds.max.y + .14f)
                    expansion.Fail("Sàn kỹ thuật đang có điện. Đợi đèn báo xanh hoặc nhảy qua.");
                return;
            }
            var animator = expansion.entry.player.GetComponentInChildren<Animator>();
            bool crouched = animator && animator.GetBool("IsCrouching");
            if (bounds.max.y >= feet.y + .04f && bounds.min.y <= feet.y + (crouched ? .76f : 1.62f))
                expansion.Fail("Bạn đã chạm laser. Cúi, nhảy hoặc đợi nhịp an toàn.");
        }
    }

    internal static class HazardBounds
    {
        internal static bool ExpandedContains(this Bounds bounds, Vector3 point)
        {
            bounds.Expand(.9f);
            return bounds.Contains(point);
        }
    }
}
