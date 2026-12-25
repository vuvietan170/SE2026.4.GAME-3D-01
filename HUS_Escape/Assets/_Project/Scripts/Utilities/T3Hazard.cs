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
        internal int SecurityIndex = -1;
        private Vector3 previousFeet;
        private bool alternate;
        private Transform playerHead;
        private Material pairGreen;

        internal void ConfigureSurvival(int index)
        {
            SecurityIndex = index;
            period = index == 3 ? 6f : 5.2f;
            if (SecurityRoute.ClassroomFix && index == 3 && safe && !pairGreen)
            {
                pairGreen = new Material(safe);
                pairGreen.SetColor("_BaseColor", new Color(.08f,.76f,.19f));
                pairGreen.SetColor("_EmissionColor", new Color(.11f,1.65f,.31f));
            }
            phaseOffset = index * .37f;
            if (barrier) barrier.enabled = false;
            foreach (var shape in GetComponentsInChildren<Collider>(true)) shape.enabled = false;
            var rig = expansion.entry.player.GetComponentInChildren<Animator>();
            if (rig && rig.isHuman) playerHead = rig.GetBoneTransform(HumanBodyBones.Head);
        }

        internal void MakePartner()
        {
            var partner = Instantiate(this, transform.parent);
            partner.name = "Laser • tia xen kẽ";
            partner.alternate = true;
            partner.ConfigureSurvival(SecurityIndex);
        }
        private bool trackedFeet;
        private void CheckSecurityBeam(Vector3 feet, int signal)
        {
            var body=expansion.entry.player;
            Bounds beam=surface.bounds;
            bool hasPrior=trackedFeet && Vector3.Distance(previousFeet,feet)<1.25f;
            Vector3 startFeet=hasPrior ? previousFeet : feet;
            trackedFeet=true;
            previousFeet=feet;
            var mover=body.GetComponent<HUSEscape.Player.PlayerController>();
            float height = body.bounds.size.y;
            if (mover && mover.IsCrouching)
                height = SecurityRoute.Survival && playerHead ? Mathf.Clamp(playerHead.position.y + .13f - feet.y, .72f, height) : .80f;
            float margin=Mathf.Min(body.radius*.72f,.23f);
            bool forward = startFeet.x > beam.center.x && feet.x <= beam.center.x;
            bool reverse = startFeet.x < beam.center.x && feet.x >= beam.center.x;
            bool crossed = forward || SecurityRoute.Survival && reverse;
            float blend=crossed ? Mathf.InverseLerp(startFeet.x,feet.x,beam.center.x) : 1;
            Vector3 at=Vector3.Lerp(startFeet,feet,blend);
            if (at.z < beam.min.z-margin || at.z > beam.max.z+margin) return;
            bool touches = crossed || at.x >= beam.min.x-margin && at.x <= beam.max.x+margin;
            if (signal==2 && touches && beam.max.y>=at.y+.035f && beam.min.y<=at.y+height)
            {
                expansion.Fail("Đã chạm laser. Khom, nhảy hoặc chờ tia tắt.");
                return;
            }
            if (crossed && !alternate) expansion.RecordBeamPass(SecurityIndex, forward);
        }

        private void UpdateSurvival()
        {
            if (!surface) return;
            if (!expansion.BeamsPowered) { surface.enabled = false; trackedFeet = false; return; }
            if (!expansion.AllowsInput) return;

            bool twoColorPair = SecurityRoute.ClassroomFix && SecurityIndex == 3;
            elapsed += Time.deltaTime * (twoColorPair ? 1f : expansion.Difficulty == 1 ? .82f : expansion.Difficulty == 2 ? 1.2f : 1f);
            float phase = Mathf.Repeat(elapsed + phaseOffset + (alternate ? period * .5f : 0), period) / period;
            int signal = twoColorPair ? (Mathf.Repeat(elapsed + (alternate ? 2f : 0f), 4f) < 1.25f ? 2 : 0)
                : SecurityIndex < 2 ? 2 : phase < .45f ? 0 : phase < .58f ? 1 : 2;
            Vector3 position = transform.position;
            position.y = SecurityIndex switch
            {
                0 => 6.82f,
                1 => 5.91f,
                2 => 6.45f + Mathf.Sin(elapsed * 1.6f) * .44f,
                3 => alternate ? 5.96f : 6.78f,
                _ => 6.43f + Mathf.Sin(elapsed * 1.31f) * .48f
            };
            transform.position = position;
            surface.enabled = twoColorPair || signal != 0;
            if (signal != lastSignal)
            {
                if (signal == 1 && cue && expansion.interactCue) cue.PlayOneShot(expansion.interactCue);
                surface.sharedMaterial = twoColorPair && signal == 0 ? (pairGreen ? pairGreen : safe) : signal == 1 ? warning : armed;
                lastSignal = signal;
            }
            var bounds = expansion.entry.player.bounds;
            CheckSecurityBeam(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),signal);
        }

        private void OnDestroy()
        {
            if (pairGreen) Destroy(pairGreen);
        }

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
            if (SecurityRoute.Survival && SecurityIndex >= 0)
            {
                UpdateSurvival();
                return;
            }
            if (SecurityRoute.Active && SecurityRoute.Laser(kind))
            {
                if (surface) surface.enabled=expansion.Stage==2;
                if(expansion.Stage!=2) { trackedFeet=false; return; }
            }
            if (!expansion.AllowsInput) return;
            elapsed += Time.deltaTime * (SecurityRoute.Active ? (expansion.Difficulty==1 ? .77f : expansion.Difficulty==2 ? 1.28f : 1f) : 1f);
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
            else if (SecurityRoute.Active && kind == Kind.PulseLaser)
                transform.localPosition = start + Vector3.up * (Mathf.Sin(elapsed * 1.25f) * .45f);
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
            if (SecurityRoute.Revised && SecurityIndex>=0 && surface)
            { CheckSecurityBeam(feet,signal); return; }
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
            bool crouched = expansion.entry.player.TryGetComponent<HUSEscape.Player.PlayerController>(out var motion) ? motion.IsCrouching : animator && animator.GetBool("IsCrouching");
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
