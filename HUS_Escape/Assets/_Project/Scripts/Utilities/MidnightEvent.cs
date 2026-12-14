using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Audio;
using UnityEngine.Animations;

namespace HUSEscape.World
{
    public enum ApparitionMovement { Legacy, Drift, Shadow, Pursuit, Hunt }

    /// <summary>A one-shot environmental event, with persistent identity and scene-local presentation.</summary>
    public sealed class MidnightEvent : MonoBehaviour
    {
        public JourneySceneEntry entry;
        public int eventIndex;
        public float radius=2.5f;
        public int minimumStage;
        public Light fixture;
        public GameObject apparition;
        public Transform shadowEnd;
        public AudioClip sound;
        public AnimationClip motion;
        public ApparitionMovement movement;
        public float hoverHeight = .36f;
        public float audioVolume = .44f;
        public bool hideLightUntilEvent;
        public bool darkenFixture;
        public bool requiresSight;
        public float cueDelay;
        public AudioMixerGroup soundBus;
        public string title, message;
        public string requiredFact;
        public GameObject alteredSet;
        public Transform scenicDoor;
        public Renderer[] maskedDuringBeat;
        [SerializeField] private AudioClip exitCue;
        [SerializeField, Min(0)] private float apparitionHold;
        [SerializeField, Min(.1f)] private float apparitionTravel = 1.4f;
        [SerializeField, Min(0)] private float minimumDuration;
        private float elapsed=-1;
        private float initialIntensity;
        private Vector3 shadowStart;
        private Quaternion shadowFacing;
        private AudioSource voice;
        private T3Expansion owner;
        private PlayableGraph shadowGraph;
        private bool exitCuePlayed, cuePlayed, paused;
        private bool huntEnded;
        private float nextSight, lastContact, nextOcclusion;
        private Vector3 huntOrigin;
        private AudioLowPassFilter occlusion;
        private SpectralPose spectralPose;
        private Vector3 pursuitDestination;
        private ParticleSystem motes;
        private bool[] maskedVisibility;
        private Quaternion scenicDoorStart;
        private Renderer[] spectral;
        private MaterialPropertyBlock spectralProperties;
        private static readonly int Presence = Shader.PropertyToID("_Presence");

        private void Awake()
        {
            if (fixture)
            {
                initialIntensity = fixture.intensity;
                if (hideLightUntilEvent) fixture.enabled = false;
            }
            if (scenicDoor) scenicDoorStart = scenicDoor.localRotation;
            if (apparition)
            {
                shadowStart=apparition.transform.position;
                shadowFacing=apparition.transform.rotation;
                spectral = apparition.GetComponentsInChildren<Renderer>(true);
                spectralProperties = new MaterialPropertyBlock();
                motes = apparition.GetComponentInChildren<ParticleSystem>(true);
                spectralPose = apparition.GetComponentInChildren<SpectralPose>(true);
                apparition.SetActive(false);
            }
            if (sound || exitCue)
            {
                var emitter = new GameObject("Spatial horror cue").transform;
                emitter.SetParent(transform, false);
                voice=emitter.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;
                voice.spatialBlend=1;
                voice.dopplerLevel=0;
                voice.rolloffMode=AudioRolloffMode.Linear;
                voice.minDistance=1.5f;
                voice.maxDistance=15;
                voice.reverbZoneMix=.62f;
                voice.outputAudioMixerGroup=soundBus;
                occlusion=emitter.gameObject.AddComponent<AudioLowPassFilter>();
            }
        }

        private void Update()
        {
            if (elapsed>=0)
            {
                if (!owner || !owner.HasMidnightEvent(eventIndex)) { ResetVisuals(); return; }
                bool freeze = Time.deltaTime <= 0;
                if (voice && freeze != paused)
                {
                    if (freeze) voice.Pause(); else voice.UnPause();
                    paused = freeze;
                }
                if (freeze) return;
                elapsed+=Time.deltaTime;
                float duration = Mathf.Max(minimumDuration, apparitionHold + apparitionTravel + .05f);
                float presence = Mathf.Min(Mathf.Clamp01(elapsed / .56f), Mathf.Clamp01((duration - elapsed) / .67f));
                if (movement == ApparitionMovement.Hunt && huntEnded)
                    presence *= Mathf.Clamp01((lastContact + 1.24f - elapsed) / .64f);
                SetPresence(presence);
                if (spectralPose) spectralPose.Perform(elapsed, presence, movement == ApparitionMovement.Hunt && !huntEnded);
                if (voice && sound && !cuePlayed && elapsed >= cueDelay)
                {
                    cuePlayed = true;
                    voice.PlayOneShot(sound, GuardCaptureSequence.ReduceEffects ? audioVolume * .58f : audioVolume);
                    Debug.Log($"[V37 horror] Event {eventIndex} audible cue {sound.name} at {elapsed:F2}s.");
                }
                if (occlusion && elapsed >= nextOcclusion)
                {
                    nextOcclusion = elapsed + .16f;
                    Vector3 ear = entry.player.bounds.center + Vector3.up * .55f;
                    bool screened = Physics.Linecast(ear, voice.transform.position, out var obstacle, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !obstacle.transform.IsChildOf(entry.player.transform);
                    occlusion.cutoffFrequency = screened ? 1800 : 22000;
                }
                if (fixture && darkenFixture)
                    fixture.intensity = initialIntensity * (1f - .92f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1.65f, elapsed)));
                else if (fixture && !GuardCaptureSequence.ReduceEffects)
                    fixture.intensity=initialIntensity * (alteredSet ? Mathf.Lerp(1f, .06f, Mathf.Clamp01(elapsed * 4f))
                        : Mathf.FloorToInt(elapsed*7)%3==0?.23f:1f);
                if (scenicDoor)
                    scenicDoor.localRotation = scenicDoorStart * Quaternion.Euler(0, -68f *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1.26f, elapsed)), 0);
                if (movement == ApparitionMovement.Hunt && apparition) UpdateHunt();
                else if (apparition && (shadowEnd || movement != ApparitionMovement.Legacy))
                {
                    if (!exitCuePlayed && elapsed >= apparitionHold)
                    {
                        exitCuePlayed = true;
                        if (exitCue && voice) voice.PlayOneShot(exitCue, .32f);
                    }
                    float travel = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - apparitionHold) / apparitionTravel));
                    Vector3 destination = movement == ApparitionMovement.Pursuit ? pursuitDestination :
                        shadowEnd ? shadowEnd.position : shadowStart + shadowFacing * Vector3.forward * .54f;
                    Vector3 position = Vector3.Lerp(shadowStart, destination, travel);
                    if (movement == ApparitionMovement.Shadow) position += shadowFacing * Vector3.left * (.12f * Mathf.Sin(elapsed * 1.8f));
                    if (movement == ApparitionMovement.Drift) position += shadowFacing * Vector3.back * (.22f * Mathf.Sin(travel * Mathf.PI));
                    if (movement != ApparitionMovement.Legacy)
                    {
                        float ripple = Mathf.Sin(elapsed * 2.1f);
                        position += Vector3.up * (hoverHeight + .065f * ripple);
                    }
                    apparition.transform.position = position;
                    Vector3 facing = Vector3.ProjectOnPlane(destination - shadowStart, Vector3.up);
                    Quaternion next = movement == ApparitionMovement.Drift || facing.sqrMagnitude < .01f
                        ? shadowFacing : Quaternion.LookRotation(facing);
                    if (movement != ApparitionMovement.Legacy)
                        next *= Quaternion.Euler(movement == ApparitionMovement.Pursuit ? 12 * travel : 0, 0, 4 * Mathf.Sin(elapsed * 1.37f));
                    apparition.transform.rotation = Quaternion.Slerp(shadowFacing, next, Mathf.Clamp01(elapsed * 2.8f));
                    if (voice && movement != ApparitionMovement.Legacy) voice.transform.position = position;
                }
                if (elapsed >= duration)
                {
                    ResetVisuals();
                    if (entry && owner && owner.AllowsInput && !string.IsNullOrEmpty(message))
                        entry.ui.ShowInformation(title,message);
                }
                else if (shadowGraph.IsValid() && elapsed >= apparitionHold && !shadowGraph.IsPlaying())
                    shadowGraph.Play();
                return;
            }
            var expansion=entry ? entry.Gadgets : null;
            if (!expansion || !expansion.AllowsInput || expansion.InPrologue || expansion.Stage<minimumStage ||
                (!string.IsNullOrEmpty(requiredFact) && !entry.quests.HasObserved(requiredFact)) ||
                (entry.player.transform.position-transform.position).sqrMagnitude>radius*radius ||
                (requiresSight && !ClearToPlayer(shadowStart + Vector3.up * (hoverHeight + .9f))) ||
                !expansion.TryStartMidnightEvent(eventIndex)) return;
            owner=expansion;
            elapsed=0;
            exitCuePlayed = cuePlayed = paused = huntEnded = false;
            lastContact = nextSight = nextOcclusion = 0f;
            huntOrigin = shadowStart;
            pursuitDestination = shadowStart;
            if (alteredSet) alteredSet.SetActive(true);
            if (fixture && hideLightUntilEvent) fixture.enabled = true;
            if (maskedDuringBeat is { Length: > 0 })
            {
                maskedVisibility = new bool[maskedDuringBeat.Length];
                for (int i = 0; i < maskedDuringBeat.Length; i++)
                {
                    var piece = maskedDuringBeat[i];
                    if (!piece) continue;
                    maskedVisibility[i] = piece.enabled;
                    piece.enabled = false;
                }
            }
            if (apparition)
            {
                apparition.SetActive(true);
                apparition.transform.position = shadowStart + Vector3.up * (movement == ApparitionMovement.Legacy ? 0 : hoverHeight);
                if (motes && !GuardCaptureSequence.ReduceEffects) motes.Play();
                if (movement == ApparitionMovement.Pursuit)
                {
                    Vector3 approach = Vector3.ProjectOnPlane(entry.player.transform.position - shadowStart, Vector3.up);
                    // Approach the place where the player was first seen, then dissipate. This beat cannot capture or block.
                    pursuitDestination = shadowStart + Vector3.ClampMagnitude(approach * .68f, 4.4f);
                }
                SetPresence(0);
                var rig=apparition.GetComponentInChildren<Animator>();
                if (rig && rig.isHuman && motion)
                {
                    rig.enabled=true;
                    shadowGraph=PlayableGraph.Create("Midnight apparition");
                    var action=AnimationClipPlayable.Create(shadowGraph,motion);
                    action.SetApplyFootIK(false);
                    AnimationPlayableOutput.Create(shadowGraph,"Apparition",rig).SetSourcePlayable(action);
                    if (movement != ApparitionMovement.Legacy)
                    {
                        action.SetSpeed(0);
                        action.SetTime(motion.length * .3f);
                    }
                    if (apparitionHold <= 0) shadowGraph.Play();
                    else shadowGraph.Evaluate(0);
                }
            }
            if (voice) voice.transform.position = apparition ? apparition.transform.position : transform.position;
            Debug.Log($"[V33 horror] Event {eventIndex} presented once.");
        }

        private bool ClearToPlayer(Vector3 start)
        {
            var player = entry.player;
            Vector3 point = player.bounds.center + Vector3.up * .3f;
            if (player.TryGetComponent<HUSEscape.Player.SprintBudget>(out var budget) && budget.Hidden) return false;
            return !Physics.Linecast(start, point, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(player.transform);
        }

        private void UpdateHunt()
        {
            var actor = apparition.transform;
            var player = entry.player.transform;
            Vector3 playerGap = Vector3.ProjectOnPlane(player.position - actor.position, Vector3.up);
            if (elapsed < apparitionHold) return;
            if (!huntEnded && elapsed >= nextSight)
            {
                nextSight = elapsed + .12f;
                bool visible = playerGap.sqrMagnitude < 10 * 10 &&
                    Mathf.Abs(player.position.y - actor.position.y) < 1.5f &&
                    ClearToPlayer(actor.position + Vector3.up * .9f);
                if (visible)
                {
                    lastContact = elapsed;
                    pursuitDestination = huntOrigin + Vector3.ClampMagnitude(
                        Vector3.ProjectOnPlane(player.position - huntOrigin, Vector3.up), 8f);
                }
                if (elapsed - lastContact > 1.2f || playerGap.sqrMagnitude < 1.35f * 1.35f)
                {
                    huntEnded = true;
                    lastContact = elapsed;
                    Debug.Log($"[V37 horror] Hunt {eventIndex} withdrawn.");
                }
            }
            if (huntEnded) return;
            var ground = actor.position;
            ground.y = huntOrigin.y;
            var next = Vector3.MoveTowards(ground, pursuitDestination, 2.65f * Time.deltaTime);
            Vector3 step = next - ground;
            actor.position = next + Vector3.up * (hoverHeight + .10f * Mathf.Sin(elapsed * 4.1f));
            if (step.sqrMagnitude > .00001f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(step) *
                    Quaternion.Euler(10f, 0, Mathf.Sin(elapsed * 3f) * 4f), 240 * Time.deltaTime);
            if (voice) voice.transform.position = actor.position + Vector3.up * .62f;
        }

        private void ResetVisuals()
        {
            if (scenicDoor) scenicDoor.localRotation = scenicDoorStart;
            if (alteredSet) alteredSet.SetActive(false);
            if (maskedVisibility != null)
            {
                for (int i = 0; i < maskedDuringBeat.Length; i++)
                    if (maskedDuringBeat[i]) maskedDuringBeat[i].enabled = maskedVisibility[i];
                maskedVisibility = null;
            }
            elapsed=-1;
            if (shadowGraph.IsValid()) shadowGraph.Destroy();
            if (fixture)
            {
                fixture.intensity = initialIntensity;
                if (hideLightUntilEvent) fixture.enabled = false;
            }
            if (voice && voice.isPlaying) voice.Stop();
            if (apparition)
            {
                apparition.SetActive(false);
                apparition.transform.SetPositionAndRotation(shadowStart, shadowFacing);
            }
        }

        private void SetPresence(float amount)
        {
            if (spectral == null) return;
            foreach (var part in spectral)
            {
                if (!part) continue;
                part.GetPropertyBlock(spectralProperties);
                spectralProperties.SetFloat(Presence, amount);
                part.SetPropertyBlock(spectralProperties);
            }
        }

        private void OnDisable() => ResetVisuals();
    }
}
