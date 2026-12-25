using UnityEngine;

namespace HUSEscape.World
{
    public sealed class AfterHoursFoley : MonoBehaviour
    {
        [SerializeField] private JourneySceneEntry entry;
        [SerializeField] private HorrorDirector director;
        [SerializeField] private AudioClip clip;
        [SerializeField] private float radius;
        private AudioSource source;
        private AudioLowPassFilter filter;
        private float nextCheck;
        private bool played;

        public void Configure(JourneySceneEntry sceneEntry,HorrorDirector sceneDirector,AudioClip cue,float meters)
        {
            entry=sceneEntry;
            director=sceneDirector;
            clip=cue;
            radius=meters;
        }

        private void Start()
        {
            if(!entry || !director || !clip){enabled=false;return;}
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=1f;
            source.dopplerLevel=0;
            source.minDistance=1f;
            source.maxDistance=radius*2.3f;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.reverbZoneMix=.37f;
            filter=gameObject.AddComponent<AudioLowPassFilter>();
        }

        private void Update()
        {
            if(played || !entry.player || !entry.Gate || entry.Gate.IsBlocked || Time.deltaTime<=0 || Time.time<nextCheck)return;
            nextCheck=Time.time+.18f;
            var listener=entry.viewCamera?entry.viewCamera.transform.position:entry.player.bounds.center;
            if((entry.player.bounds.center-transform.position).sqrMagnitude>radius*radius || !director.TryReserveAudioBeat())return;
            bool blocked=Physics.Linecast(listener,transform.position,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            filter.cutoffFrequency=blocked?1600f:7200f;
            source.PlayOneShot(clip,blocked?.23f:.36f);
            played=true;
            Debug.Log($"[V44 foley] {name}; occluded={blocked}.");
        }
    }
}

