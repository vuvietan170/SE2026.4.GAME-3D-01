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
        private readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        private readonly List<AudioSource> world = new List<AudioSource>();
        private readonly Dictionary<DoorInteraction, AudioSource> hinges = new Dictionary<DoorInteraction, AudioSource>();
        private AudioSource ambience, labBed, tension, interfaceSound, feet;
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
            if (labTerminal)
            {
                labBed = Source(labTerminal, 1, .20f);
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    lab = root.GetComponentInChildren<LabRestoreSystem>(true);
                    if (lab) break;
                }
            }
            if (student) { feet = Source(student.transform, .2f, .42f); grounded = student.isGrounded; }
            tension = Source(transform, 0, .22f);
            tension.outputAudioMixerGroup = horrorBus;
            patrolSounds = new AudioSource[patrol.Length];
            patrolMovers = new CharacterController[patrol.Length];
            stride = new float[patrol.Length];
            nextScrape = new float[patrol.Length];
            barking = new bool[patrol.Length];
            for (int i = 0; i < patrol.Length; i++)
            {
                patrolSounds[i] = Source(patrol[i].transform, 1, .45f);
                patrolMovers[i] = patrol[i].GetComponent<CharacterController>();
            }
            foreach (var door in doors) hinges.Add(door, Source(door.transform, 1, .65f));
        }
        private static void Loop(AudioSource source, AudioClip clip)
        {
            source.clip = clip; source.loop = true; source.Play();
        }
        private void OnEnable()
        {
            paused = danger = false;
            Loop(ambience, environment);
            if (quests) quests.ProgressRecorded += Progress;
            if (dialogs) dialogs.SoundRequested += Feedback;
            if (locomotion) locomotion.StepContact += StudentStep;
            foreach (var door in doors) door.SwingStarted += Door;
        }
        private void OnDisable()
        {
            foreach (var source in world) if (source) source.Stop();
            if (interfaceSound) interfaceSound.Stop();
            if (quests) quests.ProgressRecorded -= Progress;
            if (dialogs) dialogs.SoundRequested -= Feedback;
            if (locomotion) locomotion.StepContact -= StudentStep;
            foreach (var door in doors) if (door) door.SwingStarted -= Door;
        }
        private void Door(DoorInteraction door)
        {
            var source = hinges[door];
            source.pitch = 1f;
            Play(source, door.IsOpen ? "DoorOpen" : "DoorClose", "Latch");
        }
        private void Play(AudioSource source, string name, string fallback, float volume = 1)
        {
            if (sounds.TryGetValue(name, out var clip) || sounds.TryGetValue(fallback, out clip))
                source.PlayOneShot(clip, volume);
        }

        private void Feedback(string id) => interfaceSound.PlayOneShot(sounds[id]);
        private void Progress(string fact, int previous, int current)
        {
            if (fact.StartsWith("item:", StringComparison.Ordinal)) Feedback("Key");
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
            if (student.isGrounded && !grounded && student.velocity.y <= 0) Footstep(feet, "Land", .89f, .94f);
            grounded = student.isGrounded;
            if (grounded && !locomotion) Step(feet, ref walked, v.magnitude, v.magnitude > 3.5f ? "Run" : "Step", v.magnitude > 3.5f ? 1.72f : 1.22f);
            bool alert = false;
            for (int i = 0; i < patrol.Length; i++)
            {
                var actor = patrol[i];
                if (!actor || !actor.isActiveAndEnabled) continue;
                var speed = patrolMovers[i].velocity;
                speed.y = 0;
                Step(patrolSounds[i], ref stride[i], speed.magnitude, actor.IsDog ? "Paw" : "Boot", actor.IsDog ? .85f : 1.2f);
                if (!barking[i] && actor.IsBarking) Play(patrolSounds[i], "RealBark", "Bark");
                barking[i] = actor.IsBarking;
                if (batonScrape && !actor.IsDog && !actor.IsPursuing && speed.sqrMagnitude > .36f &&
                    Time.time >= nextScrape[i] && (student.transform.position - actor.transform.position).sqrMagnitude < 9f * 9f)
                {
                    nextScrape[i] = Time.time + 7.5f + i * .8f;
                    var source = patrolSounds[i];
                    source.pitch = .93f;
                    source.PlayOneShot(batonScrape, GuardCaptureSequence.ReduceEffects ? .23f : .39f);
                }
                alert |= actor.IsPursuing;
            }
            if (danger == alert) return;
            danger = alert;
            if (alert) { Feedback("Alert"); Loop(tension, sounds["Pursuit"]); }
            else tension.Stop();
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
            if (Time.timeScale <= 0) return;
            bool running = speed > 3.5f;
            Footstep(feet, running ? "Run" : "Step", running ? 1.12f : .99f, running ? 1f : .73f);
        }

        private void Footstep(AudioSource source, string fallback, float pitch, float volume)
        {
            if (footstepVariants.Length < 2)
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
