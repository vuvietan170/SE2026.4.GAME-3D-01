using System;
using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.Core
{
    [Serializable]
    public sealed class AudioCueDefinition
    {
        public AudioCueId cue;
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;
        [Min(.01f)] public float minPitch = 1f;
        [Min(.01f)] public float maxPitch = 1f;
        [Min(0f)] public float noiseRadius;
        public AudioCueChannel channel;
        [Range(0f, 1f)] public float spatialBlend = 1f;
        public bool loop;

        public AudioClip SelectClip()
        {
            if (clips == null || clips.Length == 0) return null;
            int start = UnityEngine.Random.Range(0, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip clip = clips[(start + i) % clips.Length];
                if (clip != null) return clip;
            }
            return null;
        }
    }

    [CreateAssetMenu(menuName = "HUS Escape/Audio Catalog", fileName = "AudioCatalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [SerializeField] private List<AudioCueDefinition> cues = new List<AudioCueDefinition>();
        public List<AudioCueDefinition> Cues => cues;

        public AudioCueDefinition Find(AudioCueId cue)
        {
            if (cues == null) return null;
            for (int i = 0; i < cues.Count; i++)
                if (cues[i] != null && cues[i].cue == cue) return cues[i];
            return null;
        }

        /// <summary>Adds missing identifiers with safe, useful defaults. Existing tuning is preserved.</summary>
        public void EnsureAllCueEntries()
        {
            if (cues == null) cues = new List<AudioCueDefinition>();
            foreach (AudioCueId id in Enum.GetValues(typeof(AudioCueId)))
            {
                if (Find(id) != null) continue;
                bool music = id == AudioCueId.BGM_Menu || id == AudioCueId.BGM_Gameplay;
                bool ambience = id == AudioCueId.Ambience_Lab || id == AudioCueId.Ambience_Campus;
                float radius = id == AudioCueId.Footstep_Walk ? 3f :
                    id == AudioCueId.Footstep_Run ? 8f :
                    id == AudioCueId.Jump ? 5f :
                    id == AudioCueId.Land ? 6f :
                    id == AudioCueId.Door_Open || id == AudioCueId.Door_Close ? 5f :
                    id == AudioCueId.Door_Locked ? 1.5f :
                    id == AudioCueId.Item_Pickup ? 2f :
                    id == AudioCueId.Puzzle_Solved ? 1f :
                    id == AudioCueId.Dog_Bark ? 14f :
                    id == AudioCueId.Guard_Alert ? 0f : 0f;
                cues.Add(new AudioCueDefinition
                {
                    cue = id,
                    clips = Array.Empty<AudioClip>(),
                    volume = music || ambience ? .35f : 1f,
                    minPitch = id == AudioCueId.Footstep_Walk || id == AudioCueId.Footstep_Run ? .94f : 1f,
                    maxPitch = id == AudioCueId.Footstep_Walk || id == AudioCueId.Footstep_Run ? 1.06f : 1f,
                    noiseRadius = radius,
                    channel = music ? AudioCueChannel.Music : ambience ? AudioCueChannel.Ambience : AudioCueChannel.Sfx,
                    spatialBlend = id == AudioCueId.UI_Click || music || ambience || id == AudioCueId.Door_Open || id == AudioCueId.Door_Close || id == AudioCueId.Door_Locked || id == AudioCueId.Item_Pickup ? 0f : 1f,
                    loop = music || ambience
                });
            }
        }
    }
}

