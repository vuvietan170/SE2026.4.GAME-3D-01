using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.Audio
{
    internal static class V40Sounds
    {
        private static readonly Dictionary<string, AudioClip> Clips = new();

        internal static AudioClip Load(string name)
        {
            if (!Clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("V40Audio/" + name);
                Clips.Add(name, clip);
            }
            return clip;
        }

        internal static bool Play(AudioSource source, string name, float volume)
        {
            var clip = Load(name);
            if (clip == null) return false;
            source.PlayOneShot(clip, volume);
            return true;
        }
    }
}
