using System;
using System.Collections.Generic;
using HUSEscape.AI;
using UnityEngine;

namespace HUSEscape.World
{
    public sealed class HorrorDirector : MonoBehaviour
    {
        public enum Tension { Calm, Unease, Suspense, Threat, Peak, Recovery }
        [SerializeField] private MidnightEvent[] encounters;
        [SerializeField] private AfterHoursEncounter[] variations;
        [SerializeField, Min(0)] private float recoverySeconds = 13f;
        private MidnightEvent playing;
        private AfterHoursEncounter variation;
        private PatrolGuard[] threats;
        private readonly Dictionary<int,int> logicalCounts = new();
        private System.Random localSelection;
        private int localSeed;
        private JourneySceneEntry entry;
        private float nextSelection, recoveryUntil, nextAudioBeat, pressure, nextThreat;
        private int isolatedEvent;
        private bool isolatedReserved, reviewConditions;
        public Tension Phase { get; private set; }
        internal bool HasActiveApparition => (playing && playing.IsPresenting) || (variation && variation.Running);

        private void Awake()
        {
            entry=null;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                entry=root.GetComponentInChildren<JourneySceneEntry>(true);
                if(entry)break;
            }
            threats=entry && entry.guards!=null ? entry.guards : Array.Empty<PatrolGuard>();
            foreach (var encounter in encounters ?? Array.Empty<MidnightEvent>())
                if (encounter) encounter.BindDirector();
#if !HUS_V45_FINAL
            var args = Environment.GetCommandLineArgs();
            int selection = Array.IndexOf(args,"-hus-v443-beat");
            int storage = Array.IndexOf(args,"-hus-playtest-storage");
            if (selection >= 0 && selection + 1 < args.Length && storage >= 0 && storage + 1 < args.Length)
                {
                int.TryParse(args[selection + 1], out isolatedEvent);
                reviewConditions = isolatedEvent > 0 && Array.IndexOf(args, "-hus-v443b-audit") >= 0;
            }
#endif
        }

        internal void ResetEncounters(bool fresh)
        {
            foreach(var ritual in encounters ?? Array.Empty<MidnightEvent>())
                if(ritual)ritual.InterruptPresentation(fresh);
            foreach(var beat in variations ?? Array.Empty<AfterHoursEncounter>())
                if(beat)beat.InterruptPresentation(fresh);
            playing=null;variation=null;
            pressure=0;
            nextThreat=0;
            nextAudioBeat=nextSelection=recoveryUntil=Time.time+2.4f;
            if(fresh)
            {
                localSelection=null;
                isolatedReserved=false;
                logicalCounts.Clear();
            }
        }

        internal bool TryReserveAudioBeat()
        {
            if (isolatedEvent > 0 || playing || variation || HasActivePursuit() || Time.time < recoveryUntil || Time.time < nextAudioBeat) return false;
            nextAudioBeat = Time.time + recoverySeconds;
            nextSelection = Mathf.Max(nextSelection, nextAudioBeat);
            return true;
        }

        private bool HasActivePursuit()
        {
            foreach (var guard in threats)
                if (guard && guard.isActiveAndEnabled && guard.IsPursuing) return true;
            return false;
        }

        private void LateUpdate()
        {
            bool pursuit = HasActivePursuit();
            bool suspicious = false;
            foreach (var guard in threats)
                if (guard && guard.isActiveAndEnabled && guard.IsInvestigating) { suspicious = true; break; }
            if (pursuit) nextThreat = Time.time + 4.5f;
            pressure = Mathf.MoveTowards(pressure, pursuit ? 1f : suspicious ? .61f :
                Time.time < nextThreat ? .48f : .12f, Time.deltaTime * (pursuit ? .65f : .20f));
            Phase = pursuit ? (pressure > .82f ? Tension.Peak : Tension.Threat) :
                Time.time < recoveryUntil || Time.time < nextThreat ? Tension.Recovery :
                pressure > .48f ? Tension.Suspense : pressure > .22f ? Tension.Unease : Tension.Calm;

            if (variation)
            {
                variation.Tick(pursuit);
                if (variation.Running) return;
                variation = null;
                Recover();
            }
            if (playing)
            {
                if(playing.IsPresenting && !pursuit) return;
                if(pursuit)playing.InterruptPresentation();
                playing = null;
                Recover();
            }

            if (Time.deltaTime<=0 || Time.time<nextSelection || pursuit ||
                (isolatedEvent==0 && Time.time<nextThreat) || (isolatedEvent>0 && isolatedReserved)) return;
            nextSelection = Time.time + .17f;
            if (isolatedEvent == 0)
            {
                MidnightEvent closest = null;
                float bestDistance = float.PositiveInfinity;
                foreach (var encounter in encounters ?? Array.Empty<MidnightEvent>())
                {
                    if (!encounter || !encounter.isActiveAndEnabled || !encounter.CanPresent(out float distance) ||
                        distance >= bestDistance) continue;
                    closest = encounter;
                    bestDistance = distance;
                }
                if (closest && closest.TryPresent()) { playing = closest; return; }
                if (Time.time < nextThreat) return;
            }

            int seed=entry && entry.Gadgets ? entry.Gadgets.EncounterSeed : 1;
            if(localSelection==null || seed!=localSeed)
            {
                localSeed=seed;
                int sceneSalt=0;
                foreach(char c in gameObject.scene.name)sceneSalt=unchecked(sceneSalt*31+c);
                localSelection=new System.Random(unchecked(seed^sceneSalt));
            }
            AfterHoursEncounter choice = null;
            float total = 0;
            foreach (var beat in variations ?? Array.Empty<AfterHoursEncounter>())
            {
                if (!beat || (isolatedEvent > 0 && beat.id != isolatedEvent) || !beat.Eligible(out float weight, reviewConditions)) continue;
                if(isolatedEvent==0 && logicalCounts.TryGetValue(beat.id,out int count) &&
                    count>=Mathf.Max(1,beat.repeats)) continue;
                total += weight;
                if (!choice || localSelection.NextDouble() * total <= weight) choice = beat;
            }
            if (!choice) return;
            variation = choice;
            if (reviewConditions) choice.FrameReview();
            choice.Present();
            if(isolatedEvent==0)
                logicalCounts[choice.id]=logicalCounts.GetValueOrDefault(choice.id)+1;
            isolatedReserved = isolatedEvent > 0;
        }

        private void Recover()
        {
            recoveryUntil = Time.time + Mathf.Lerp(recoverySeconds * .80f,recoverySeconds * 1.35f,pressure);
            nextSelection = Mathf.Max(nextSelection,recoveryUntil);
        }
    }
}
