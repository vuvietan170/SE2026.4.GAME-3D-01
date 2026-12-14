using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HUSEscape.World
{
    /// <summary>Visual and spatial feedback for the scene-owned T3 gadget controller.</summary>
    public sealed class T3GadgetEffects : MonoBehaviour
    {
        public T3Expansion expansion;
        public Transform carpet, projectile;
        public LineRenderer pulse;
        public Light recoveryLight;
        public Texture2D[] icons;
        public AudioClip impact, power, flightClip;
        public Material flightTrailMaterial;
        private AudioSource wind;
        private readonly List<(Transform part, Vector3 rest)> textile = new();
        private TrailRenderer[] ribbons;
        private T3CloakPresentation cloakVisual;
        private bool throwing;
        private float flight, pulseAge, recoveryAge;
        private Vector3 start, destination, last, pulsePoint;
        private AudioSource source;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = .55f;
            source.volume = .5f;
            if(carpet && flightClip)
            {
                wind=gameObject.AddComponent<AudioSource>();wind.clip=flightClip;wind.loop=true;
                wind.playOnAwake=false;wind.volume=.15f;
            }
            if (pulse) { pulse.useWorldSpace = true; pulse.positionCount = 65; }
            if (carpet)
            {
                foreach (var part in carpet.GetComponentsInChildren<Transform>(true))
                    if (part.name.StartsWith("Sợi viền") || part.name == "Woven edge stitch")
                        textile.Add((part, part.localPosition));
                BuildRibbons();
            }
            ResetPresentation();
        }

        public void ResetPresentation()
        {
            throwing = false;
            if(wind)wind.Stop();
            pulseAge = recoveryAge = 0;
            if (projectile) projectile.gameObject.SetActive(false);
            if (carpet) carpet.gameObject.SetActive(false);
            if (ribbons != null)
                foreach (var line in ribbons) { line.emitting = false; line.Clear(); }
            if (pulse) pulse.enabled = false;
            if (recoveryLight) recoveryLight.enabled = false;
            cloakVisual?.Reset();
        }

        public void Sync(bool cloak, bool gliding)
        {
            UpdateCloak(cloak);
            if (!carpet) return;
            var motion = expansion.Motion;
            bool boardVisible = gliding || motion && motion.RideBlend > .08f;
            if(carpet.gameObject.activeSelf!=boardVisible)carpet.gameObject.SetActive(boardVisible);
            if(wind)
            {
                if(gliding && expansion.AllowsInput && !wind.isPlaying)wind.Play();
                else if((!gliding || !expansion.AllowsInput) && wind.isPlaying)wind.Stop();
                float air = expansion.budget.FlightBoost ? 1 : Mathf.Clamp01(expansion.entry.player.velocity.magnitude / 11);
                wind.pitch=Mathf.Lerp(wind.pitch,.86f + air*.39f,Time.unscaledDeltaTime*6);
                wind.volume=.12f+air*.13f;
            }
            if (!boardVisible)
            {
                if (ribbons != null) foreach(var line in ribbons) line.emitting=false;
                return;
            }
            var player = expansion.entry.player;
            var foot = player.bounds.center;
            foot.y = player.bounds.min.y + .025f;
            Vector3 local=player.transform.InverseTransformDirection(player.velocity);
            var lean = motion ? player.transform.rotation * motion.RideBank :
                Quaternion.Euler(Mathf.Clamp(local.z * .9f,-12,12),player.transform.eulerAngles.y,Mathf.Clamp(-local.x*1.4f,-17,17));
            if (motion && motion.TryGetAuthoredRideDeck(out var riderDeck, out var riderRotation))
            {
                foot = riderDeck;
                lean = riderRotation;
            }
            carpet.SetPositionAndRotation(foot, lean);
            bool boost = expansion.budget.FlightBoost && expansion.AllowsInput;
            float windStrength = boost ? .018f : .006f;
            for(int i=0;i<textile.Count;i++)
            {
                var (part, rest) = textile[i];
                float flutter = Mathf.Sin(Time.time * (boost ? 19 : 10) - i*.55f) * windStrength;
                // The stitch parts are nested under the thin deck mesh; convert a world height to local units.
                float parentHeight = Mathf.Max(.02f,Mathf.Abs(part.parent.lossyScale.y));
                part.localPosition=rest+Vector3.up*(flutter/parentHeight);
            }
            if (ribbons != null)
                for(int i=0;i<ribbons.Length;i++)
                {
                    var line=ribbons[i];
                    line.transform.position=carpet.TransformPoint(new Vector3(i==0 ? -.61f:.61f,-.012f,-.85f));
                    line.emitting=boost;
                }
        }

        private void BuildRibbons()
        {
            if (!flightTrailMaterial) return;
            ribbons=new TrailRenderer[2];
            for(int i=0;i<ribbons.Length;i++)
            {
                var holder=new GameObject("V7 carpet wind ribbon");
                holder.transform.SetParent(transform,false);
                var line=holder.AddComponent<TrailRenderer>();
                line.sharedMaterial=flightTrailMaterial;
                line.time=.36f;line.minVertexDistance=.075f;
                line.startWidth=.065f;line.endWidth=.005f;
                line.startColor=new Color(.83f,.80f,.61f,.54f);line.endColor=new Color(.83f,.80f,.61f,0);
                line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
                line.emitting=false;
                ribbons[i]=line;
            }
        }

        private void UpdateCloak(bool active)
        {
            if (active && cloakVisual == null && expansion && expansion.entry)
                cloakVisual = T3CloakPresentation.Create(expansion.entry.player);
            cloakVisual?.Tick(active, Time.deltaTime);
        }

        public void Throw(Vector3 hand, Vector3 point)
        {
            start = last = hand;
            destination = point + Vector3.up * .10f;
            flight = 0;
            throwing = true;
            projectile.position = hand;
            projectile.gameObject.SetActive(true);
        }

        public void Jam(Vector3 at)
        {
            pulsePoint = at;
            pulseAge = .7f;
            if (power) AudioSource.PlayClipAtPoint(power, at, .55f);
        }

        public void Recover()
        {
            recoveryAge = .65f;
            if (power) source.PlayOneShot(power, .56f);
        }

        private void LateUpdate()
        {
            if (!expansion.AllowsInput) return;
            if (throwing) AnimateThrow();
            if (pulseAge > 0) DrawPulse();
            if (recoveryAge <= 0 || !recoveryLight) return;
            recoveryAge -= Time.deltaTime;
            recoveryLight.enabled = recoveryAge > 0;
            recoveryLight.intensity = Mathf.Max(0, recoveryAge) * 2;
            recoveryLight.transform.position = expansion.entry.player.bounds.center;
        }

        private void AnimateThrow()
        {
            flight = Mathf.Min(1, flight + Time.deltaTime * 2.6f);
            Vector3 next = Vector3.Lerp(start, destination, flight) + Vector3.up * (Mathf.Sin(Mathf.PI * flight) * .74f);
            Vector3 movement = next - last;
            if (Physics.SphereCast(last, .09f, movement.normalized, out var hit, movement.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(expansion.entry.player.transform))
            { next = hit.point + hit.normal * .10f; flight = 1; }
            projectile.position = last = next;
            projectile.Rotate(290 * Time.deltaTime, 200 * Time.deltaTime, 0, Space.Self);
            if (flight < 1) return;
            throwing = false;
            expansion.InvestigateDecoy(next);
            if (impact) AudioSource.PlayClipAtPoint(impact, next, .62f);
        }

        private void DrawPulse()
        {
            pulseAge -= Time.deltaTime;
            pulse.enabled = pulseAge > 0;
            float radius = Mathf.Lerp(.1f, 9f, 1 - Mathf.Clamp01(pulseAge / .7f));
            for (int i = 0; i < pulse.positionCount; i++)
            {
                float a = i * (Mathf.PI * 2 / 64);
                pulse.SetPosition(i, pulsePoint + new Vector3(Mathf.Cos(a) * radius, -.6f, Mathf.Sin(a) * radius));
            }
        }

        private void OnDisable() => cloakVisual?.Reset();

        private void OnDestroy() => cloakVisual?.Dispose();
    }
}
