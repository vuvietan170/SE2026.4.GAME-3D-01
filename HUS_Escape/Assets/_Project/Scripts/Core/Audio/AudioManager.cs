using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.Core
{
    /// <summary>Bootstrap-owned audio playback: pooled spatial SFX and dedicated fading music/ambience loops.</summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioCatalog catalog;
        [SerializeField, Min(0f)] private float loopFadeSeconds = .8f;
        [SerializeField, Min(1)] private int maxSfxSources = 24;
        private readonly List<AudioSource> sfxPool = new List<AudioSource>();
        private AudioSource musicSource, ambienceSource;
        private AudioListener bootstrapListener;
        private Coroutine musicFade, ambienceFade;

        public AudioCatalog Catalog => catalog;
        public AudioListener BootstrapListener => bootstrapListener;

        private void Awake()
        {
            if (catalog == null) catalog = Resources.Load<AudioCatalog>("AudioCatalog");
            GameAudioEvents.Configure(catalog);
            bootstrapListener = GetComponent<AudioListener>();
            if (bootstrapListener == null) bootstrapListener = gameObject.AddComponent<AudioListener>();
            musicSource = CreateSource("Music Loop");
            ambienceSource = CreateSource("Ambience Loop");
        }

        private void OnDestroy() => GameAudioEvents.ClearCatalog(catalog);

        public void Play(AudioCueId cue) => PlayCue(cue, Vector3.zero);
        public void PlayAtPoint(AudioCueId cue, Vector3 position) => PlayCue(cue, position);

        public void PlayLoop(AudioCueId cue, bool music)
        {
            AudioSource source = music ? musicSource : ambienceSource;
            AudioCueDefinition definition = catalog != null ? catalog.Find(cue) : null;
            AudioClip clip = definition != null ? definition.SelectClip() : null;
            if (source == null || (clip != null && source.isPlaying && source.clip == clip)) return;
            StartLoopFade(source, clip, definition != null ? definition.volume : 0f, music);
        }

        public void StopLoop(bool music)
        {
            AudioSource source = music ? musicSource : ambienceSource;
            if (source != null) StartLoopFade(source, null, 0f, music);
        }

        private void PlayCue(AudioCueId cue, Vector3 position)
        {
            AudioCueDefinition definition = catalog != null ? catalog.Find(cue) : null;
            if (definition == null) return;
            if (definition.channel == AudioCueChannel.Music) { PlayLoop(cue, true); return; }
            if (definition.channel == AudioCueChannel.Ambience) { PlayLoop(cue, false); return; }
            AudioClip clip = definition.SelectClip();
            if (clip == null) return;

            AudioSource source = GetAvailableSource();
            if (source == null) return;
            source.transform.position = position;
            source.spatialBlend = Mathf.Clamp01(definition.spatialBlend);
            source.minDistance = 5f;
            source.maxDistance = Mathf.Max(50f, definition.noiseRadius);
            source.rolloffMode = AudioRolloffMode.Linear;
            source.pitch = Random.Range(Mathf.Min(definition.minPitch, definition.maxPitch),
                Mathf.Max(definition.minPitch, definition.maxPitch));
            source.PlayOneShot(clip, Mathf.Clamp01(definition.volume));
        }

        private void StartLoopFade(AudioSource source, AudioClip clip, float volume, bool music)
        {
            Coroutine current = music ? musicFade : ambienceFade;
            if (current != null) StopCoroutine(current);
            Coroutine next = StartCoroutine(FadeLoop(source, clip, volume));
            if (music) musicFade = next; else ambienceFade = next;
        }

        private IEnumerator FadeLoop(AudioSource source, AudioClip nextClip, float targetVolume)
        {
            float duration = Mathf.Max(0f, loopFadeSeconds);
            float start = source.volume;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(start, 0f, duration <= 0f ? 1f : elapsed / duration);
                yield return null;
            }
            source.Stop();
            source.clip = nextClip;
            if (nextClip == null) { source.volume = 0f; yield break; }
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.Play();
            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(0f, Mathf.Clamp01(targetVolume), duration <= 0f ? 1f : elapsed / duration);
                yield return null;
            }
            source.volume = Mathf.Clamp01(targetVolume);
        }

        private AudioSource GetAvailableSource()
        {
            for (int i = 0; i < sfxPool.Count; i++)
                if (sfxPool[i] != null && !sfxPool[i].isPlaying) return sfxPool[i];
            if (sfxPool.Count >= maxSfxSources) return null;
            AudioSource source = CreateSource("SFX " + sfxPool.Count);
            sfxPool.Add(source);
            return source;
        }

        private AudioSource CreateSource(string sourceName)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            return source;
        }
    }
}
