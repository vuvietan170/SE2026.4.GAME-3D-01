using UnityEngine;

namespace HUSEscape.World
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CampusDistantLatch : MonoBehaviour
    {
        private readonly System.Random cadence = new();
        private AudioSource source;
        private float next;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            next = Time.time + 13f;
        }

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 23f + (float)cadence.NextDouble() * 16f;
            source.Play();
        }
    }
}
