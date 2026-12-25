using HUSEscape.Player;
using UnityEngine;
using UnityEngine.Audio;

namespace HUSEscape.World
{
    public sealed class AfterHoursEncounter : MonoBehaviour
    {
        public enum Cue { Spatial, Flicker, Sequential, Chair, Drawer, Display, PassingShadow, Swing, Diagram, Runner }
        public enum Gaze { Either, Looking, TurnedAway }

        public int id, stage, repeats = 1;
        public float radius = 3.6f, duration = 3f, weight = 1, cooldown = 33f;
        public Cue cue;
        public Gaze gaze;
        public string fact;
        public JourneySceneEntry entry;
        public Transform effect;
        public AfterHoursStaging staging;
        public GameObject extraSet;
        public Transform visualAnchor;
        public AudioClip afterSound;
        public float soundDelay = .42f, afterAt = .56f;
        public bool useAccent;
        public Vector3 displacement;
        public Light[] practicals;
        public AudioClip sound;
        public AudioMixerGroup bus;
        public bool fallsSilentNearby, nearEar;
        public float maximumQuietDistance = 1.24f;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private float[] originalIntensities;
        private float beginAt, lastEnd, audibleAt;
        private int count;
        private bool active, accentPlayed, audioObserved, visualObserved;
        private float nextStep, quietAt;
        private Vector3 lastStep;
        private AudioSource voice;
        private AudioLowPassFilter occlusion;
        private Vector3 entryPosition;
        public bool Running => active;

        private void Awake()
        {
            originalIntensities = new float[practicals?.Length ?? 0];
            if (staging && staging.glass && transform.Find("Signal") is Transform superseded)
                superseded.gameObject.SetActive(false);
            if (effect)
            {
                originalPosition = effect.localPosition;
                originalRotation = effect.localRotation;
                if (cue is Cue.Display or Cue.PassingShadow or Cue.Diagram) effect.gameObject.SetActive(false);
            }
        }

        internal void InterruptPresentation(bool fresh)
        {
            if (active) Finish("checkpoint");
            if (fresh) { count=0; lastEnd=0; }
        }

        internal bool Eligible(out float score, bool auditGaze = false)
        {
            score = 0;
            var t3 = entry ? entry.Gadgets : null;
            if (!t3 || !entry.player || !entry.Gate || entry.Gate.IsBlocked || !t3.AllowsInput || t3.InPrologue ||
                t3.Stage < stage || count >= repeats || (count != 0 && Time.time - lastEnd < cooldown) ||
                (!string.IsNullOrEmpty(fact) && (!entry.quests || !entry.quests.HasObserved(fact))) ||
                (t3.budget && (t3.budget.Hidden || t3.budget.HidingTransition))) return false;
            Vector3 offset=entry.player.transform.position-transform.position;
            if (!auditGaze && Mathf.Abs(offset.y)>2.25f) return false;
            float distance=offset.sqrMagnitude;
            if (distance > radius * radius || !entry.viewCamera) return false;
            var focus = visualAnchor ? visualAnchor.position : effect ? effect.position : transform.position + Vector3.up;
            Vector3 viewport = entry.viewCamera.WorldToViewportPoint(focus);
            bool visible = viewport.z > 0 && viewport.x is > .10f and < .90f && viewport.y is > .08f and < .92f;
            if (!auditGaze && ((gaze == Gaze.Looking && !visible) || (gaze == Gaze.TurnedAway && visible))) return false;
            score = weight / (1 + distance * .12f);
            return true;
        }

        internal void FrameReview()
        {
            if (!entry || !entry.viewCamera || !entry.player) return;
            Transform subject = visualAnchor ? visualAnchor : staging && staging.actor ? staging.actor : effect;
            if (!subject || !entry.viewCamera.TryGetComponent<ThirdPersonCameraFollow>(out var orbit)) return;
            Vector3 framing = subject.position;
            if (staging && !staging.glass) framing += Vector3.up * (staging.seated ? .96f : 1.36f);
            Vector3 direction = Vector3.ProjectOnPlane(framing - entry.player.transform.position,Vector3.up);
            if (direction.sqrMagnitude > .09f) orbit.SynchronizeCinematic(Quaternion.LookRotation(direction));
        }

        internal void Present()
        {
            active = true;
            count++;
            beginAt = Time.time;
            audibleAt = -1;
            accentPlayed = audioObserved = visualObserved = false;
            quietAt = -1f;
            nextStep = Time.time + .30f;
            lastStep = entry.player.transform.position;
            if (staging) staging.Begin();
            if (extraSet) extraSet.SetActive(true);
            entryPosition = entry.player.transform.position;
            if (effect)
            {
                originalPosition = effect.localPosition;
                originalRotation = effect.localRotation;
                if (cue is Cue.Display or Cue.PassingShadow) effect.gameObject.SetActive(true);
            }
            for (int i = 0; i < originalIntensities.Length; i++)
                if (practicals[i]) originalIntensities[i] = practicals[i].intensity;
            if (sound)
            {
                if (!voice)
                {
                    var emitter = new GameObject("After-hours source");
                    emitter.transform.SetParent(transform,false);
                    voice = emitter.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 1;
                    voice.dopplerLevel = 0;
                    voice.minDistance = 1;
                    voice.maxDistance = Mathf.Max(10, radius * 2.3f);
                    voice.rolloffMode = AudioRolloffMode.Linear;
                    voice.reverbZoneMix = .65f;
                    voice.outputAudioMixerGroup = bus;
                    occlusion = emitter.AddComponent<AudioLowPassFilter>();
                }
                voice.transform.position = nearEar
                    ? entry.viewCamera.transform.position - entry.viewCamera.transform.forward * .78f
                    : (effect ? effect.position : transform.position + Vector3.up * .75f);
                if (cue != Cue.Runner && soundDelay <= 0f) PlayCue(sound);
            }
            Debug.Log($"[V44.3 horror] {id:00} {name} started");
        }

        private void PlayCue(AudioClip clip)
        {
            var listener = entry.viewCamera.transform.position;
            bool covered = Physics.Linecast(listener,voice.transform.position,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            occlusion.cutoffFrequency = covered ? 1850f : 18500f;
            voice.volume = covered ? .25f : .43f;
            voice.clip = clip;
            voice.loop = fallsSilentNearby;
            voice.Play();
            audibleAt = Time.time;
        }

        internal void Tick(bool pursuit)
        {
            if (!active) return;
            if (Time.timeScale <= 0 || !entry || !entry.Gate || entry.Gate.IsBlocked ||
                !entry.Gadgets || !entry.Gadgets.AllowsInput || pursuit)
            {
                Finish("interrupted");
                return;
            }

            float age = Time.time - beginAt;
            if (age >= duration || (fallsSilentNearby && voice && (entry.player.transform.position - entryPosition).sqrMagnitude > 1.6f &&
                (entry.player.transform.position - voice.transform.position).sqrMagnitude < maximumQuietDistance * maximumQuietDistance))
            {
                Finish("completed");
                return;
            }

            float progress = Mathf.Clamp01(age / duration);
            if (voice && sound)
            {
                if (cue == Cue.Runner && Time.time >= nextStep)
                {
                    Vector3 position = entry.player.transform.position;
                    float distance = (position - lastStep).sqrMagnitude;
                    if (distance > .15f) quietAt = Time.time + 1.24f;
                    if (Time.time < quietAt)
                    {
                        var travel = Vector3.ProjectOnPlane(position - lastStep,Vector3.up);
                        var trail = travel.sqrMagnitude > .05f ? travel.normalized : entry.player.transform.forward;
                        voice.transform.position = position - 2.35f * trail + Vector3.up * .16f;
                        PlayCue(sound);
                    }
                    lastStep = position;
                    nextStep = Time.time + (distance > .80f ? .29f : .51f);
                }
                else if (cue != Cue.Runner && audibleAt < 0f && age >= soundDelay) PlayCue(sound);
                if (useAccent && afterSound && !accentPlayed && progress >= afterAt)
                {
                    accentPlayed = true;
                    voice.PlayOneShot(afterSound, .72f);
                }
                audioObserved |= voice.isPlaying;
            }
            if (staging)
            {
                staging.Advance(age, progress, entry.viewCamera);
                bool shown = staging.glass ? staging.PicturePresented : staging.ActorIsShowing;
                if (shown && !visualObserved)
                {
                    var target = visualAnchor ? visualAnchor : staging.actor;
                    if (target)
                    {
                        Vector3 at = entry.viewCamera.WorldToViewportPoint(target.position);
                        if (at.z > 0 && at.x > .05f && at.x < .95f && at.y > .05f && at.y < .95f)
                            entry.Session?.ObserveApparition();
                    }
                }
                visualObserved |= shown;
            }
            if (effect)
            {
                float move = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.67f,progress));
                if (cue == Cue.Chair)
                {
                    effect.localRotation = originalRotation * Quaternion.Euler(0, displacement.y * move, 0);
                    effect.localPosition = originalPosition + new Vector3(displacement.x,0,displacement.z) * move;
                }
                else if (cue == Cue.Swing)
                    effect.localRotation = originalRotation * Quaternion.Euler(displacement * move);
                else if (cue == Cue.Diagram)
                    effect.gameObject.SetActive(progress > .28f && progress < .95f);
                else if (cue is Cue.Drawer or Cue.PassingShadow)
                    effect.localPosition = originalPosition + displacement * move;
            }

            if (effect) visualObserved |= effect.gameObject.activeInHierarchy;
            bool gentle = GuardCaptureSequence.ReduceEffects;
            for (int i = 0; i < originalIntensities.Length; i++)
            {
                var bulb = practicals[i];
                if (!bulb) continue;
                float step = Mathf.InverseLerp(.05f + i * .075f,.37f + i*.075f,progress);
                float dim = gentle ? .27f : .85f;
                float outage = cue == Cue.Sequential ? step :
                    Mathf.SmoothStep(0,1,(.5f + .5f * Mathf.Sin(age * (gentle ? 3.8f : 11f) + i * 1.5f)) * step);
                bulb.intensity = originalIntensities[i] * (1 - dim * outage);
                visualObserved |= Mathf.Abs(bulb.intensity - originalIntensities[i]) > .045f;
            }
            if (cue == Cue.Display && effect)
                effect.gameObject.SetActive(progress < .87f &&
                    (gentle || progress < .63f || Mathf.Sin(age * 24f) > -.46f));
            if (voice && sound && !fallsSilentNearby && id == 10 &&
                (age > .54f && age < .82f || age > 1.11f && age < 1.36f) && Time.time - audibleAt > .47f)
                PlayCue(sound);
        }

        internal void Finish(string reason = "unloaded")
        {
            if (!active) return;
            active = false;
            lastEnd = Time.time;
            if (voice) voice.Stop();
            if (staging) staging.End();
            if (extraSet) extraSet.SetActive(false);
            if (effect)
            {
                effect.localPosition = originalPosition;
                effect.localRotation = originalRotation;
                if (cue is Cue.Display or Cue.PassingShadow or Cue.Diagram) effect.gameObject.SetActive(false);
            }
            for (int i = 0; i < originalIntensities.Length; i++)
                if (practicals[i]) practicals[i].intensity = originalIntensities[i];
            Debug.Log($"[V44.3B horror] {id:00} {reason}: visual={visualObserved}, audio={audioObserved}, restored");
        }

        private void OnDisable() => Finish();
    }
}
