using UnityEngine;
using UnityEngine.SceneManagement;

namespace HUSEscape.Core
{
    /// <summary>Bridges the cue bus to the Bootstrap-owned manager and selects scene loops/listener.</summary>
    [DisallowMultipleComponent]
    public sealed class AudioEventListener : MonoBehaviour
    {
        [SerializeField] private AudioManager audioManager;

        private void Awake()
        {
            if (audioManager == null) audioManager = GetComponent<AudioManager>();
        }

        private void OnEnable()
        {
            GameAudioEvents.Raised += OnAudioRaised;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private void Start() => ApplyScene(SceneManager.GetActiveScene());

        public void Bind(AudioManager manager)
        {
            audioManager = manager;
            if (isActiveAndEnabled) ApplyScene(SceneManager.GetActiveScene());
        }

        private void OnDisable()
        {
            GameAudioEvents.Raised -= OnAudioRaised;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        }

        private void OnAudioRaised(AudioCueId cue, Vector3 position, float noiseRadius, GameObject source)
        {
            if (audioManager == null) return;
            AudioCueDefinition definition = audioManager.Catalog != null ? audioManager.Catalog.Find(cue) : null;
            if (definition == null || definition.channel != AudioCueChannel.Sfx) return;
            audioManager.PlayAtPoint(cue, position);
        }

        private void OnActiveSceneChanged(Scene oldScene, Scene newScene) => ApplyScene(newScene);

        private void ApplyScene(Scene scene)
        {
            if (audioManager == null || !scene.IsValid()) return;
            SetActiveListener(scene);
            switch (scene.name)
            {
                case "MainMenu":
                    audioManager.PlayLoop(AudioCueId.BGM_Menu, true);
                    audioManager.StopLoop(false);
                    break;
                case "Floor01_Prototype":
                    audioManager.PlayLoop(AudioCueId.BGM_Gameplay, true);
                    audioManager.PlayLoop(AudioCueId.Ambience_Lab, false);
                    break;
                case "Campus_Prototype":
                    audioManager.PlayLoop(AudioCueId.BGM_Gameplay, true);
                    audioManager.PlayLoop(AudioCueId.Ambience_Campus, false);
                    break;
                case "TrainingOffice_Prototype":
                    audioManager.PlayLoop(AudioCueId.BGM_Gameplay, true);
                    audioManager.StopLoop(false);
                    break;
                default:
                    audioManager.StopLoop(true);
                    audioManager.StopLoop(false);
                    break;
            }
        }

        private void SetActiveListener(Scene scene)
        {
            AudioListener preferred = null;
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include);
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != null && listeners[i].gameObject.scene == scene)
                {
                    preferred = listeners[i];
                    break;
                }
            }
            if (preferred == null && audioManager != null) preferred = audioManager.BootstrapListener;
            for (int i = 0; i < listeners.Length; i++)
                if (listeners[i] != null) listeners[i].enabled = listeners[i] == preferred;
            if (preferred != null) preferred.enabled = true;
        }
    }
}
