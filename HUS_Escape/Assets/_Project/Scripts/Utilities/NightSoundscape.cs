using System;
using System.Collections.Generic;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.Player;
using HUSEscape.Quests;
using HUSEscape.World;
using UnityEngine;
using UnityEngine.Audio;

namespace HUSEscape.Audio
{
    /// <summary>Scene-owned soundscape. Observes movement and accepted interactions without driving gameplay.</summary>
    public sealed class NightSoundscape : MonoBehaviour
    {
        public AudioClip[] clips;
        public QuestManager quests;
        public QuestPuzzleUI dialogs;
        public CharacterController student;
        public Transform labTerminal;
        public PatrolGuard[] patrol;
        public DoorInteraction[] doors;
        public AudioClip environment;
        public AudioClip batonScrape;
        public AudioMixerGroup horrorBus;
        [SerializeField] private AudioMixer nightMix;
        private AudioLowPassFilter[] patrolOcclusion;
        private float nextOcclusion, pursuitHold;
        private readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        private readonly List<AudioSource> world = new List<AudioSource>();
        private readonly Dictionary<DoorInteraction, AudioSource> hinges = new Dictionary<DoorInteraction, AudioSource>();
        private AudioSource ambience, labBed, tension, tensionBed, interfaceSound, feet, breathing, puzzleKnock;
        private float sleepingMix, threatMix;
        private PlayerController controller;
        private SprintBudget stamina;
        private bool jumpPending, knockPlayed, echoPlayed, canteenPlayed;
        private float movingTime, echoStarted = -1f, echoNext;
        private int trailingSteps;
        private Vector3 trailingPosition;
        private Vector3 lastMoveDirection;
        private MidnightCinematic film;
        private HorrorDirector horror;
        private AudioSource remoteCue;
        private AudioLowPassFilter remoteOcclusion;
        private AudioLowPassFilter knockOcclusion;
        private float airTime, standingHeight, knockAt, lastGuardAlert, nextLand;
        private bool wasPursuingGuard;
        private int barkCount;
        private LabRestoreSystem lab;
        private AudioSource[] patrolSounds;
        private CharacterController[] patrolMovers;
        private AudioClip[] footstepVariants;
        private readonly Dictionary<AudioSource, int> lastFootstep = new Dictionary<AudioSource, int>();
        private readonly System.Random variation = new System.Random();
        private float[] stride, nextScrape;
        private bool[] barking;
        private float walked;
        private bool grounded, paused, danger;
        private QuestModal lastModal;
        private JourneySession journey;
        private JourneyOutcome outcome;
        private PlayerMotionPresentation locomotion;

        private AudioSource Source(Transform owner, float spatial, float volume)
        {
            var source = owner.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial;
            source.volume = volume;
            source.dopplerLevel = 0f;
            source.minDistance = 2;
            source.maxDistance = 24;
            source.rolloffMode = AudioRolloffMode.Linear;
            world.Add(source);
            return source;
        }

        private void Awake()
        {
            foreach (var clip in clips) if (clip) sounds.Add(clip.name, clip);
            footstepVariants = clips.Where(c => c && c.name.StartsWith("Concrete", StringComparison.Ordinal)).ToArray();
            interfaceSound = Source(transform, 0, .52f);
            world.Remove(interfaceSound);
            ambience = Source(transform, 0, student ? .20f : .46f);
            Route(interfaceSound,"UI");
            Route(ambience,"Ambience");
            if (labTerminal)
            {
                labBed = Source(labTerminal, 1, .20f);
                Route(labBed,"Environment");
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    lab = root.GetComponentInChildren<LabRestoreSystem>(true);
                    if (lab) break;
                }
            }
            if (student)
            {
                feet = Source(student.transform, .2f, .42f);
                controller = student.GetComponent<PlayerController>();
                stamina = student.GetComponent<SprintBudget>();
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    if (!horror) horror = root.GetComponentInChildren<HorrorDirector>(true);
                    if (!film) film = root.GetComponentInChildren<MidnightCinematic>(true);
                }
                standingHeight = student.transform.position.y;
                breathing = Source(student.transform, 0, 0);
                breathing.clip = V40Sounds.Load("HeavyBreathing");
                breathing.loop = true;
                Route(breathing,"Player");
                Route(feet,"Player");
            }
            var knockAnchor = new GameObject("Puzzle knock audio").transform;
            knockAnchor.SetParent(transform, false);
            puzzleKnock = Source(knockAnchor, 1, .47f);
            puzzleKnock.ignoreListenerPause = true;
            knockOcclusion = knockAnchor.gameObject.AddComponent<AudioLowPassFilter>();
            knockOcclusion.cutoffFrequency = 22000;
            world.Remove(puzzleKnock);
            puzzleKnock.clip = V40Sounds.Load("PuzzleKnock");
            var remote = new GameObject("Directed environmental sound").transform;
            remote.SetParent(transform, false);
            remote.gameObject.SetActive(false);
            remoteCue = Source(remote, 1f, .35f);
            Route(remoteCue,"Horror");
            Route(puzzleKnock,"Horror");
            remoteOcclusion = remote.gameObject.AddComponent<AudioLowPassFilter>();
            remoteOcclusion.cutoffFrequency = 22000;
            remote.gameObject.SetActive(true);
            var recordedSteps = Resources.LoadAll<AudioClip>("V40Audio/Footsteps");
            if (recordedSteps.Length > 0) footstepVariants = recordedSteps;
            tension = Source(transform, 0, .22f);
            tension.outputAudioMixerGroup = horrorBus;
            Route(tension,"Music");
            tension.volume = 0f;
            tensionBed = Source(transform, 0, 0);
            Route(tensionBed,"Music");
            if (sounds.TryGetValue("Pursuit",out var theme)) Loop(tension,theme);
            if (sounds.TryGetValue("AfterHours",out var unease)) Loop(tensionBed,unease);
            patrolSounds = new AudioSource[patrol.Length];
            patrolOcclusion = new AudioLowPassFilter[patrol.Length];
            patrolMovers = new CharacterController[patrol.Length];
            stride = new float[patrol.Length];
            nextScrape = new float[patrol.Length];
            barking = new bool[patrol.Length];
            for (int i = 0; i < patrol.Length; i++)
            {
                patrolSounds[i] = Source(patrol[i].transform, 1, .45f);
                patrolMovers[i] = patrol[i].GetComponent<CharacterController>();
                patrolOcclusion[i] = patrol[i].gameObject.AddComponent<AudioLowPassFilter>();
                Route(patrolSounds[i],patrol[i].IsDog ? "Dog" : "Guard");
            }
            foreach (var door in doors)
            {
                if (!door || hinges.ContainsKey(door)) continue;
                var hinge = Source(door.transform, 1, .65f);
                Route(hinge,"Environment");
                hinges.Add(door,hinge);
            }
        }
        private void Route(AudioSource source, string channel)
        {
            if (!nightMix || !source) return;
            var groups = nightMix.FindMatchingGroups(channel);
            if (groups.Length > 0) source.outputAudioMixerGroup = groups[0];
        }

        private static void Loop(AudioSource source, AudioClip clip)
        {
            if (!clip) return;
            source.clip = clip; source.loop = true; source.Play();
        }
        private void OnEnable()
        {
            paused = danger = false;
            Loop(ambience, environment);
            if (quests) quests.ProgressRecorded += Progress;
            HUSEscape.Core.V40AudioEvents.LockedDoor += LockedDoor;
            if (dialogs) dialogs.SoundRequested += Feedback;
            if (locomotion) locomotion.StepContact += StudentStep;
            foreach (var door in hinges.Keys) door.SwingStarted += Door;
        }
        private void OnDisable()
        {
            foreach (var source in world) if (source) source.Stop();
            if (interfaceSound) interfaceSound.Stop();
            if (puzzleKnock) puzzleKnock.Stop();
            if (quests) quests.ProgressRecorded -= Progress;
            HUSEscape.Core.V40AudioEvents.LockedDoor -= LockedDoor;
            if (dialogs) dialogs.SoundRequested -= Feedback;
            if (locomotion) locomotion.StepContact -= StudentStep;
            foreach (var door in doors) if (door) door.SwingStarted -= Door;
        }
        private void Door(DoorInteraction door)
        {
            var source = hinges[door];
            source.pitch = 1f;
            if (!V40Sounds.Play(source, door.IsOpen ? "Door_Open_Real" : "Door_Close_Real", .66f))
                Play(source, door.IsOpen ? "DoorOpen" : "DoorClose", "Latch");
        }
        private void Play(AudioSource source, string name, string fallback, float volume = 1)
        {
            if (sounds.TryGetValue(name, out var clip) || sounds.TryGetValue(fallback, out clip))
                source.PlayOneShot(clip, volume);
        }

        private void LockedDoor(GameObject sender)
        {
            var door = sender.GetComponent<DoorInteraction>();
            if (door && hinges.TryGetValue(door, out var source)) V40Sounds.Play(source, "Door_Locked", .60f);
        }

        private void Feedback(string id)
        {
            if (sounds.TryGetValue(id, out var clip)) interfaceSound.PlayOneShot(clip);
        }
        private void Progress(string fact, int previous, int current)
        {
            if (fact.StartsWith("item:", StringComparison.Ordinal))
            {
                if (!V40Sounds.Play(interfaceSound, "Item_Pickup", .62f)) Feedback("Key");
            }
            else if (fact == "lab:power") Feedback("Switch");
            else if (fact == "lab:inspect" || fact == "lab:data" || fact == "office:computer") Feedback("Computer");
            else if (fact == "sequence:A102" || fact == "cabinet:A101" || fact == "lab:connected") Feedback("Solved");
        }
        private void LateUpdate()
        {
            if (dialogs && dialogs.Mode != lastModal)
            {
                lastModal = dialogs.Mode;
                if (lastModal == QuestModal.Clue || lastModal == QuestModal.Information) Feedback("Paper");
            }
            if (student && !journey) journey = FindAnyObjectByType<JourneySession>();
            if (journey && outcome != journey.Outcome)
            {
                outcome = journey.Outcome;
                if (outcome != JourneyOutcome.Playing) Feedback(outcome == JourneyOutcome.Won ? "Exit" : "Caught");
            }
            bool freeze = Time.timeScale <= 0;
            if (freeze != paused)
            {
                paused = freeze;
                foreach (var source in world) if (paused) source.Pause(); else source.UnPause();
            }
            UpdatePuzzleKnock();
            if (paused || !student) return;
            if (!locomotion)
            {
                locomotion = student.GetComponentInChildren<PlayerMotionPresentation>();
                if (locomotion) locomotion.StepContact += StudentStep;
            }
            if (labBed && lab && lab.PowerOn != labBed.isPlaying)
            {
                if (lab.PowerOn) Loop(labBed, sounds["LabHum"]);
                else labBed.Stop();
            }
            Vector3 v = student.velocity; v.y = 0;
            UpdateAirSounds();
            if (grounded && !locomotion) Step(feet, ref walked, v.magnitude, v.magnitude > 3.5f ? "Run" : "Step", v.magnitude > 3.5f ? 1.72f : 1.22f);
            bool alert = false;
            bool pursuingGuard = false;
            bool investigating = false;
            bool updateOcclusion = Time.time >= nextOcclusion;
            if (updateOcclusion) nextOcclusion = Time.time + .22f;
            for (int i = 0; i < patrol.Length; i++)
            {
                var actor = patrol[i];
                if (!actor || !actor.isActiveAndEnabled) continue;
                var speed = patrolMovers[i].velocity;
                speed.y = 0;
                Step(patrolSounds[i], ref stride[i], speed.magnitude, actor.IsDog ? "Paw" : "Boot", actor.IsDog ? .85f : 1.2f);
                if (!barking[i] && actor.IsBarking)
                {
                    patrolSounds[i].pitch = 1f;
                    if (++barkCount % 2 == 0 || !V40Sounds.Play(patrolSounds[i], "Dog_Bark", .72f))
                        Play(patrolSounds[i], "RealBark", "Bark");
                }
                barking[i] = actor.IsBarking;
                if (batonScrape && !actor.IsDog && !actor.IsPursuing && speed.sqrMagnitude > .36f &&
                    Time.time >= nextScrape[i] && (student.transform.position - actor.transform.position).sqrMagnitude < 9f * 9f)
                {
                    nextScrape[i] = Time.time + 7.5f + i * .8f;
                    var source = patrolSounds[i];
                    source.pitch = .93f;
                    source.PlayOneShot(batonScrape, GuardCaptureSequence.ReduceEffects ? .23f : .39f);
                }
                if (actor.IsPursuing && !actor.IsDog && !pursuingGuard && !wasPursuingGuard && Time.time >= lastGuardAlert)
                {
                    patrolSounds[i].pitch = 1f;
                    if (!V40Sounds.Play(patrolSounds[i], "Guard_Alert", .47f)) Feedback("Alert");
                    lastGuardAlert = Time.time + 2f;
                }
                pursuingGuard |= actor.IsPursuing && !actor.IsDog;
                alert |= actor.IsPursuing;
                investigating |= actor.IsInvestigating;
                if (updateOcclusion && Vector3.SqrMagnitude(actor.transform.position - student.transform.position) < 24 * 24)
                    ScreenedCue(patrolSounds[i], patrolOcclusion[i]);
            }
            wasPursuingGuard = pursuingGuard;
            UpdateBreathing(alert);
            UpdateEnvironmentalAudio(v, alert);
            danger = alert;
            if (alert) pursuitHold = Time.time + 3.7f;
            bool allowed = outcome == JourneyOutcome.Playing && !(film && film.Playing) && !(journey && journey.IsLoading);
            var phase = horror ? horror.Phase : HorrorDirector.Tension.Calm;
            float threat = !allowed ? 0f : alert ? (phase == HorrorDirector.Tension.Peak ? .23f : .17f) :
                Time.time < pursuitHold ? .075f : 0f;
            float unrest = !allowed ? 0f : alert ? .018f : investigating ? .095f :
                phase is HorrorDirector.Tension.Recovery or HorrorDirector.Tension.Suspense ? .059f : .030f;
            float blend = 1f - Mathf.Exp(-Time.deltaTime * (alert ? 3.2f : 1.3f));
            threatMix = Mathf.Lerp(threatMix,threat,blend);
            sleepingMix = Mathf.Lerp(sleepingMix,unrest,blend);
            bool covered = stamina && stamina.Hidden;
            tension.volume = threatMix * (covered ? .70f : 1f);
            tensionBed.volume = sleepingMix * (covered ? .56f : 1f);
            ambience.volume = Mathf.Lerp(.20f,.12f,Mathf.Clamp01(threatMix / .21f)) * (covered ? .48f : 1f);
        }
        private void UpdateAirSounds()
        {
            float height = student.transform.position.y;
            if (controller && controller.JumpedThisFrame)
            {
                jumpPending = true;
                feet.pitch = .92f;
                V40Sounds.Play(feet, "Jump", .40f);
            }
            grounded = student.isGrounded;
            if (!grounded)
            {
                airTime += Time.deltaTime;
                return;
            }

            if (Time.time >= nextLand && airTime >= .12f && (jumpPending || standingHeight - height >= .30f)
                && standingHeight - height < 3f)
            {
                feet.pitch = 1f;
                nextLand = Time.time + .22f;
                ReportImpact(student.transform.position, 7.7f);
                if (!V40Sounds.Play(feet, "Land", .56f)) Play(feet, "Land", "Land", .65f);
            }
            if (airTime > 0f) jumpPending = false;
            airTime = 0f;
            standingHeight = height;
        }

        private void UpdateBreathing(bool alert)
        {
            if (!breathing.clip) return;
            float fatigue = stamina ? Mathf.InverseLerp(83f, 10f, stamina.Amount) : 0f;
            bool allowed = outcome == JourneyOutcome.Playing && !(film && film.Playing) && !(journey && journey.IsLoading);
            float target = allowed && !(stamina && stamina.HoldingBreath) ? Mathf.Max(fatigue * .24f, alert ? .17f : stamina && stamina.Hidden ? .115f : 0f) : 0f;
            breathing.volume = Mathf.MoveTowards(breathing.volume, target, Time.deltaTime * (target > breathing.volume ? .20f : .095f));
            if (breathing.volume > .001f && !breathing.isPlaying) breathing.Play();
            if (breathing.volume <= .001f && breathing.isPlaying) breathing.Stop();
        }

        private void UpdatePuzzleKnock()
        {
            bool solving = student && (lastModal == QuestModal.Code || lastModal == QuestModal.Sequence);
            if (!solving)
            {
                knockAt = 0;
                if (puzzleKnock.isPlaying) puzzleKnock.Stop();
                return;
            }
            if (knockPlayed || !puzzleKnock.clip || outcome != JourneyOutcome.Playing || danger || (film && film.Playing)) return;
            if (knockAt == 0) knockAt = Time.unscaledTime + 4.1f;
            if (Time.unscaledTime < knockAt) return;
            DoorInteraction closest = null;
            float bestDistance = 16f * 16f;
            foreach (var door in doors)
            {
                if (!door) continue;
                float distance = (door.transform.position - student.transform.position).sqrMagnitude;
                if (door.IsOpen) distance += 36f;
                if (distance >= bestDistance) continue;
                closest = door;
                bestDistance = distance;
            }
            if (horror && horror.HasActiveApparition) return;
            knockPlayed = true;
            puzzleKnock.transform.position = closest
                ? closest.transform.position + Vector3.up
                : student.bounds.center - student.transform.forward * 2.2f;
            ScreenedCue(puzzleKnock,knockOcclusion);
            puzzleKnock.Play();
            Debug.Log("[V40 audio] Puzzle knock at " + puzzleKnock.transform.position);
        }

        private void UpdateEnvironmentalAudio(Vector3 velocity, bool alert)
        {
            if (outcome != JourneyOutcome.Playing || (journey && journey.IsLoading) || alert || (film && film.Playing) || (stamina && stamina.Hidden))
            {
                movingTime = 0f;
                echoStarted = -1f;
                remoteCue.Stop();
                return;
            }

            var position = student.transform.position;
            if (journey && journey.IsCampus)
            {
                var route = new Vector3(14.65f, 1.10f, 35.5f);
                if (!canteenPlayed && (route - position).sqrMagnitude < 3.1f * 3.1f &&
                    (!horror || horror.TryReserveAudioBeat()))
                {
                    canteenPlayed = true;
                    remoteCue.transform.position = new Vector3(17.85f, 1.05f, 35.65f);
                    ScreenedCue(remoteCue,remoteOcclusion);
                    V40Sounds.Play(remoteCue, "PuzzleKnock", .42f);
                    Debug.Log("[V40 audio] Canteen cue");
                }
                return;
            }

            float speed = velocity.magnitude;
            if (speed < .7f)
            {
                movingTime = 0f;
                if (echoStarted < 0f) return;
                if (Time.time < echoNext) return;
                if (trailingSteps <= 0) { echoStarted = -1f; return; }
                trailingSteps--;
                echoNext = Time.time + .44f;
                trailingPosition += lastMoveDirection * .37f;
                remoteCue.transform.position = trailingPosition;
                ScreenedCue(remoteCue, remoteOcclusion);
                Footstep(remoteCue, "Boot", .79f, .36f);
                return;
            }

            movingTime += Time.deltaTime;
            lastMoveDirection = velocity / speed;
            if (!echoPlayed && movingTime >= 6.5f && grounded && Mathf.Abs(position.x) < 5.5f &&
                position.y < 5f && position.z > 36f && position.z < 62f &&
                (!horror || horror.TryReserveAudioBeat()))
            {
                echoPlayed = true;
                echoStarted = Time.time;
                echoNext = Time.time + .41f;
                trailingSteps = 2;
                trailingPosition = position - lastMoveDirection * 3.8f + Vector3.down * .20f;
            }
            if (echoStarted < 0f || Time.time < echoNext) return;
            if (Time.time - echoStarted > 2.8f)
            {
                echoStarted = -1f;
                return;
            }
            echoNext = Time.time + .47f;
            trailingPosition = position - lastMoveDirection * 3.8f + Vector3.down * .20f;
            remoteCue.transform.position = trailingPosition;
            ScreenedCue(remoteCue,remoteOcclusion);
            Footstep(remoteCue, "Boot", .84f, .57f);
        }

        private void ScreenedCue(AudioSource emitter,AudioLowPassFilter filter)
        {
            var ear=student.bounds.center+Vector3.up*.45f;
            Vector3 offset=emitter.transform.position-ear;
            if (offset.sqrMagnitude<.03f) {filter.cutoffFrequency=22000;return;}
            var direction=offset.normalized;
            float distance=offset.magnitude;
            bool blocked=distance>.65f && Physics.Raycast(ear+direction*.31f,direction,out var hit,distance-.40f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(student.transform);
            filter.cutoffFrequency=stamina && stamina.Hidden ? (blocked ? 1200 : 2650) : blocked ? 2200 : 22000;
        }

        private void Step(AudioSource source, ref float distance, float speed, string sound, float spacing)
        {
            if (speed < .12f) { distance = 0; return; }
            distance += speed * Time.deltaTime;
            if (distance < spacing) return;
            distance %= spacing;
            if (sound == "Paw") Play(source, "Paw", "Paw");
            else Footstep(source, sound, speed > 3.5f ? 1.12f : .99f, speed > 3.5f ? 1f : .73f);
        }

        private void StudentStep(float speed)
        {
            if (Time.timeScale <= 0 || (stamina && (stamina.Hidden || stamina.HidingTransition)) || (film && film.Playing)) return;
            bool soft = controller && controller.IsCrouching;
            ReportImpact(student.transform.position, soft ? 1.8f : speed > 4.7f ? 10.4f : speed > 3.5f ? 6.7f : 3.4f);
            bool running = speed > 3.5f;
            bool outside = journey && journey.IsCampus;
            bool stair = !outside && Physics.Raycast(student.bounds.center, Vector3.down, out var ground,
                student.bounds.extents.y + .36f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && ground.collider.name.IndexOf("Stair", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float pitch = outside ? .92f : stair ? .87f : 1f;
            float volume = outside ? .81f : stair ? .89f : 1f;
            Footstep(feet, running ? "Run" : "Step", pitch * (running ? 1.12f : .99f), volume * (soft ? .42f : running ? 1f : .73f));
        }

        private void ReportImpact(Vector3 position, float radius)
        {
            foreach (var actor in patrol)
                if (actor && actor.isActiveAndEnabled) actor.HearImpact(position,radius);
        }

        private void Footstep(AudioSource source, string fallback, float pitch, float volume)
        {
            if (footstepVariants.Length == 0)
            {
                Play(source, fallback, fallback, volume);
                return;
            }

            int index = variation.Next(footstepVariants.Length);
            if (lastFootstep.TryGetValue(source, out int previous) && index == previous)
                index = (index + 1) % footstepVariants.Length;
            lastFootstep[source] = index;
            source.pitch = pitch + ((float)variation.NextDouble() - .5f) * .10f;
            source.PlayOneShot(footstepVariants[index], volume);
        }
    }
}
