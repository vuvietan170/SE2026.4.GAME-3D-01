using System;
using UnityEngine;

namespace HUSEscape.Core
{
    /// <summary>Publishes semantic audio cues and gameplay noise independently of clip availability.</summary>
    public static class GameAudioEvents
    {
        public static event Action<AudioCueId, Vector3, float, GameObject> Raised;
        private static AudioCatalog catalog;

        internal static void Configure(AudioCatalog value) => catalog = value;
        internal static void ClearCatalog(AudioCatalog value)
        {
            if (catalog == value) catalog = null;
        }

        public static void Raise(AudioCueId cue, Vector3 position, GameObject source, float noiseRadius = -1f)
        {
            float radius = noiseRadius >= 0f ? noiseRadius :
                catalog != null ? catalog.Find(cue)?.noiseRadius ?? 0f : 0f;
            Raised?.Invoke(cue, position, radius, source);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Raised = null;
            catalog = null;
        }
    }
}
