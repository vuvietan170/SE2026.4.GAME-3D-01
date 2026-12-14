using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Moves the foliage visual independently of the trunk collider.</summary>
    public sealed class CampusFoliageMotion : MonoBehaviour
    {
        private Quaternion rest;
        private float phase;

        private void Awake()
        {
            rest = transform.localRotation;
            Vector3 position = transform.position;
            phase = position.x * .17f + position.z * .24f;
        }

        private void LateUpdate()
        {
            float time = Time.time;
            transform.localRotation = rest * Quaternion.Euler(
                1.1f * Mathf.Sin(time * 1.3f + phase),
                0f,
                .8f * Mathf.Sin(time * 1.72f + phase * 1.4f));
        }
    }
}
