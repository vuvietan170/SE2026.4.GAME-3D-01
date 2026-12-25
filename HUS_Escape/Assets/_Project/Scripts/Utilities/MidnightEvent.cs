using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Audio;
using UnityEngine.Animations;

namespace HUSEscape.World
{
    public enum ApparitionMovement { Legacy, Drift, Shadow, Pursuit, Hunt, StairDrop }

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
        [SerializeField, Min(0)] private float withdrawDistance;
        [SerializeField, Min(0)] private float lostSightGrace;
        [SerializeField] private Transform cueAnchor;
        [SerializeField] private bool fadeAlteredSet;
        [SerializeField] private float scenicDoorAngle = -68f;
        [SerializeField] private bool scenicDoorSlam;
        [SerializeField] private bool groundedApparition;
        [SerializeField] private bool oncePerVisit;
        [SerializeField] private float fixedPoseNormalized = -1f;
        private bool presentedThisVisit;
        public float cueDelay;
        [SerializeField, Min(0)] private float revealDelay;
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
        [SerializeField] private bool watchForLookBack;
        [SerializeField] private bool cameraSightline;
        [SerializeField, Min(.04f)] private float fadeIn = .56f;
        [SerializeField, Min(.04f)] private float fadeOut = .67f;
        [SerializeField] private Light[] corridorFixtures;
        [SerializeField] private Transform rockingChair;
        [SerializeField] private Renderer viewingPane;
        [SerializeField] private Collider viewingPaneCollider;
        [SerializeField, Min(0)] private float nearSetCutoff;
        [SerializeField] private bool withdrawAfterLookAway;
        [SerializeField] private AudioClip sceneReleaseSound;
        private bool sceneReleased;
        private float elapsed=-1;
        private bool directed;
        private bool lookedAway;
        private bool[] fixtureStates;
        private Quaternion chairRest;

        internal bool IsPresenting => elapsed >= 0;
        internal void BindDirector() => directed = true;
        internal void InterruptPresentation(bool fresh = false)
        {
            if (IsPresenting) ResetVisuals();
            lookedAway=false;
            if (fresh) presentedThisVisit=false;
        }
        private float initialIntensity;
        private Vector3 shadowStart;
        private Quaternion shadowFacing;
        private AudioSource voice;
        private T3Expansion owner;
        private PlayableGraph shadowGraph;
        private bool exitCuePlayed, cuePlayed, paused;
        private bool huntEnded;
        private float nextSight, lastContact, nextOcclusion;
        private float withdrawnAt;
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
            if (rockingChair) chairRest = rockingChair.localRotation;
            if (corridorFixtures != null)
            {
                fixtureStates = new bool[corridorFixtures.Length];
                for (int i = 0; i < corridorFixtures.Length; i++)
                    fixtureStates[i] = corridorFixtures[i] && corridorFixtures[i].enabled;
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
                emitter.gameObject.SetActive(false);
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
                emitter.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (elapsed>=0)
            {
                if (!owner || !(oncePerVisit ? presentedThisVisit : owner.HasMidnightEvent(eventIndex))) { ResetVisuals(); return; }
                bool freeze = Time.deltaTime <= 0;
                if (voice && freeze != paused)
                {
                    if (freeze) voice.Pause(); else voice.UnPause();
                    paused = freeze;
                }
                if (freeze) return;
                elapsed+=Time.deltaTime;
                float appearanceTime = elapsed - revealDelay;
                float duration = revealDelay + Mathf.Max(minimumDuration, apparitionHold + apparitionTravel + .05f);
                if (!sceneReleased && apparition && appearanceTime >= 0 && !apparition.activeSelf)
                {
                    ShowApparition();
                    lastContact = elapsed;
                }
                UpdateWithdrawal();
                if (withdrawnAt >= 0) duration = Mathf.Min(duration, withdrawnAt + .8f);
                float presence = Mathf.Min(Mathf.Clamp01(appearanceTime / fadeIn), Mathf.Clamp01((duration - elapsed) / fadeOut));
                if (apparition && cameraSightline && (!HasCameraSightline(apparition.transform.position + Vector3.up * .9f)
                    || (viewingPane && !viewingPane.isVisible)))
                    presence = 0;
                if (!sceneReleased && nearSetCutoff > 0f && elapsed > cueDelay + .32f &&
                    Vector3.Distance(entry.player.bounds.center, cueAnchor ? cueAnchor.position : transform.position) < nearSetCutoff)
                {
                    sceneReleased = true;
                    if (alteredSet) alteredSet.SetActive(false);
                    if (voice) voice.Stop();
                    withdrawnAt = elapsed;
                    Debug.Log($"[V43 horror] Event {eventIndex} fell silent at the approach.");
                }
                UpdateScenery();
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
                if (!sceneReleased && fadeAlteredSet && alteredSet && !alteredSet.activeSelf && elapsed >= .48f && withdrawnAt < 0)
                    alteredSet.SetActive(true);
                if (fixture && darkenFixture)
                    fixture.intensity = initialIntensity * (1f - .92f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1.65f, elapsed)));
                else if (fixture && !GuardCaptureSequence.ReduceEffects)
                    fixture.intensity = initialIntensity * (alteredSet ?
                        Mathf.Lerp(1f, .12f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .62f, elapsed))) :
                        Mathf.Lerp(.24f, 1f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, 1.35f, elapsed))));
                if (scenicDoor)
                {
                    float openness = scenicDoorSlam
                        ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(cueDelay - .21f, cueDelay, elapsed))
                        : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1.26f, elapsed));
                    scenicDoor.localRotation = scenicDoorStart * Quaternion.Euler(0, scenicDoorAngle * openness, 0);
                }
                if (movement == ApparitionMovement.Hunt && apparition) UpdateHunt();
                else if (apparition && apparition.activeSelf && (shadowEnd || movement != ApparitionMovement.Legacy))
                {
                    if (!exitCuePlayed && appearanceTime >= apparitionHold)
                    {
                        exitCuePlayed = true;
                        if (exitCue && voice) voice.PlayOneShot(exitCue, .32f);
                    }
                    float travel = Mathf.SmoothStep(0, 1, Mathf.Clamp01((appearanceTime - apparitionHold) / apparitionTravel));
                    Vector3 destination = movement == ApparitionMovement.Pursuit ? pursuitDestination :
                        shadowEnd ? shadowEnd.position : shadowStart + shadowFacing * Vector3.forward * .54f;
                    Vector3 position = Vector3.Lerp(shadowStart, destination, travel);
                    if (movement == ApparitionMovement.StairDrop)
                        position.y = Mathf.Lerp(shadowStart.y, destination.y, travel * travel);
                    if (movement == ApparitionMovement.Shadow) position += shadowFacing * Vector3.left * (.12f * Mathf.Sin(elapsed * 1.8f));
                    if (movement == ApparitionMovement.Drift) position += shadowFacing * Vector3.back * (.22f * Mathf.Sin(travel * Mathf.PI));
                    if (movement != ApparitionMovement.Legacy && !groundedApparition)
                    {
                        float ripple = Mathf.Sin(elapsed * 2.1f);
                        position += Vector3.up * (hoverHeight + .09f * ripple + (movement == ApparitionMovement.Drift ? .18f * travel : 0));
                    }
                    apparition.transform.position = position;
                    Vector3 facing = Vector3.ProjectOnPlane(destination - shadowStart, Vector3.up);
                    Quaternion next = movement == ApparitionMovement.Drift || facing.sqrMagnitude < .01f
                        ? shadowFacing : Quaternion.LookRotation(facing);
                    if (movement != ApparitionMovement.Legacy && !groundedApparition)
                        next *= Quaternion.Euler(movement == ApparitionMovement.Pursuit ? 12 * travel : 0, 0, 4 * Mathf.Sin(elapsed * 1.37f));
                    apparition.transform.rotation = Quaternion.Slerp(shadowFacing, next, Mathf.Clamp01(elapsed * 2.8f));
                    if (voice && !cueAnchor && movement != ApparitionMovement.Legacy) voice.transform.position = position + Vector3.up * .5f;
                }
                if (elapsed >= duration)
                {
                    ResetVisuals();
                    if (entry && owner && owner.AllowsInput && !string.IsNullOrEmpty(message))
                        entry.ui.ShowInformation(title,message);
                }
                else if (shadowGraph.IsValid() && appearanceTime >= apparitionHold && !shadowGraph.IsPlaying())
                    shadowGraph.Play();
                return;
            }
            if (!directed && CanPresent(out _)) TryPresent();
        }

        internal bool CanPresent(out float distance)
        {
            distance = float.PositiveInfinity;
            var expansion = entry ? entry.Gadgets : null;
            if (!expansion || !expansion.AllowsInput || expansion.InPrologue || expansion.Stage < minimumStage ||
                (oncePerVisit ? presentedThisVisit : expansion.HasMidnightEvent(eventIndex)) || IsPresenting ||
                (!string.IsNullOrEmpty(requiredFact) && !entry.quests.HasObserved(requiredFact)))
                return false;
            var player = entry.player;
            if (player.TryGetComponent<HUSEscape.Player.SprintBudget>(out var budget) && budget.Hidden)
                return false;
            distance = (player.transform.position - transform.position).sqrMagnitude;
            if (distance > radius * radius)
            {
                lookedAway = false;
                return false;
            }
            Vector3 target = apparition ? shadowStart + Vector3.up * (hoverHeight + .9f) :
                cueAnchor ? cueAnchor.position : transform.position;
            if (requiresSight && !ClearToPlayer(target)) return false;
            if (!cameraSightline) return true;
            bool visible = HasCameraSightline(target);
            if (watchForLookBack && !visible) lookedAway = true;
            return visible && (!watchForLookBack || lookedAway);
        }

        internal bool TryPresent()
        {
            var expansion = entry.Gadgets;
            if (oncePerVisit ? presentedThisVisit : !expansion.TryStartMidnightEvent(eventIndex)) return false;
            presentedThisVisit = true;
            owner=expansion;
            elapsed=0;
            exitCuePlayed = cuePlayed = paused = huntEnded = sceneReleased = false;
            lastContact = nextSight = nextOcclusion = 0f;
            withdrawnAt = -1;
            huntOrigin = shadowStart;
            pursuitDestination = shadowStart;
            if (scenicDoor && scenicDoorSlam)
                scenicDoor.localRotation = scenicDoorStart * Quaternion.Euler(0f, scenicDoorAngle, 0f);
            if (alteredSet) alteredSet.SetActive(!fadeAlteredSet);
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
            if (apparition && revealDelay <= 0) ShowApparition();
            if (voice) voice.transform.position = cueAnchor ? cueAnchor.position :
                apparition ? apparition.transform.position + Vector3.up * .5f : transform.position;
            Debug.Log($"[V33 horror] Event {eventIndex} presented once.");
            return true;
        }

        private bool HasCameraSightline(Vector3 point)
        {
            var camera = entry.viewCamera;
            if (!camera) return false;
            Vector3 screenPoint = camera.WorldToViewportPoint(point);
            if (screenPoint.z <= 0 || screenPoint.x < .08f || screenPoint.x > .92f ||
                screenPoint.y < .08f || screenPoint.y > .92f) return false;
            return !Physics.Linecast(camera.transform.position, point, out var hit, Physics.DefaultRaycastLayers,
                       QueryTriggerInteraction.Ignore)
                   || hit.collider == viewingPaneCollider || hit.transform.IsChildOf(entry.player.transform);
        }

        private void UpdateScenery()
        {
            if (fixtureStates != null && !GuardCaptureSequence.ReduceEffects)
                for (int i = 0; i < corridorFixtures.Length; i++)
                    if (corridorFixtures[i] && elapsed >= .24f + i * .27f) corridorFixtures[i].enabled = false;
            if (rockingChair)
            {
                float age = elapsed - revealDelay - apparitionHold;
                if (age >= 0)
                    rockingChair.localRotation = chairRest * Quaternion.Euler(Mathf.Sin(age * 11f) * 5f * Mathf.Exp(-2.4f * age), 0, 0);
            }
        }

        private void ShowApparition()
        {
            apparition.SetActive(true);
            apparition.transform.position = shadowStart + Vector3.up * (movement == ApparitionMovement.Legacy || groundedApparition ? 0 : hoverHeight);
            if (motes && !GuardCaptureSequence.ReduceEffects) motes.Play();
            if (movement == ApparitionMovement.Pursuit)
            {
                Vector3 approach = Vector3.ProjectOnPlane(entry.player.transform.position - shadowStart, Vector3.up);
                // Approach the place where the player was first seen, then dissipate. This beat cannot capture or block.
                pursuitDestination = shadowStart + Vector3.ClampMagnitude(approach * .68f, 4.4f);
            }
            SetPresence(0);
            var replacement=apparition.transform.Find("Uniform student rig");
            var rig=replacement ? replacement.GetComponentInChildren<Animator>() : apparition.GetComponentInChildren<Animator>();
            if (rig && rig.isHuman && motion)
            {
                rig.enabled=true;
                shadowGraph=PlayableGraph.Create("Midnight apparition");
                var action=AnimationClipPlayable.Create(shadowGraph,motion);
                action.SetApplyFootIK(false);
                AnimationPlayableOutput.Create(shadowGraph,"Apparition",rig).SetSourcePlayable(action);
                if (fixedPoseNormalized >= 0f || movement != ApparitionMovement.Legacy)
                {
                    action.SetSpeed(0);
                    action.SetTime(motion.length * (fixedPoseNormalized >= 0f ? fixedPoseNormalized : .3f));
                }
                if (apparitionHold <= 0) shadowGraph.Play();
                else shadowGraph.Evaluate(0);
            }
        }

        private void UpdateWithdrawal()
        {
            if (withdrawAfterLookAway && apparition && apparition.activeSelf && !sceneReleased &&
                elapsed > revealDelay + .65f && !HasCameraSightline(apparition.transform.position + Vector3.up*.52f))
            {
                sceneReleased = true;
                apparition.SetActive(false);
                if (voice && sceneReleaseSound) voice.PlayOneShot(sceneReleaseSound, audioVolume * .68f);
                withdrawnAt = elapsed;
                Debug.Log($"[V43 horror] Event {eventIndex} withdrew out of view.");
            }
            if (!apparition || movement == ApparitionMovement.Hunt || withdrawnAt >= 0 ||
                !apparition.activeSelf || elapsed < revealDelay + .60f || elapsed < nextSight || (withdrawDistance <= 0 && lostSightGrace <= 0)) return;
            nextSight = elapsed + .12f;
            Vector3 point = apparition.transform.position + Vector3.up * .65f;
            if (lostSightGrace <= 0 || ClearToPlayer(point)) lastContact = elapsed;
            if ((withdrawDistance > 0 && (entry.player.bounds.center - point).sqrMagnitude < withdrawDistance * withdrawDistance) ||
                (lostSightGrace > 0 && elapsed - lastContact >= lostSightGrace))
                withdrawnAt = elapsed;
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
            if (voice && !cueAnchor) voice.transform.position = actor.position + Vector3.up * .62f;
        }

        private void ResetVisuals()
        {
            if (rockingChair) rockingChair.localRotation = chairRest;
            if (fixtureStates != null)
                for (int i = 0; i < corridorFixtures.Length; i++)
                    if (corridorFixtures[i]) corridorFixtures[i].enabled = fixtureStates[i];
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
