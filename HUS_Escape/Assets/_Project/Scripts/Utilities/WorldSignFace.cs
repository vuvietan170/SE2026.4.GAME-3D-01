using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>World-space sign faces are only visible from the intended approach.</summary>
    [DisallowMultipleComponent]
    public sealed class WorldSignFace : MonoBehaviour
    {
        public Camera viewer;
        public Renderer surface;

        private void LateUpdate()
        {
            if (!viewer || !surface) return;
            bool front = Vector3.Dot(transform.forward, viewer.transform.position - transform.position) < 0;
            if (surface.enabled != front) surface.enabled = front;
        }
    }
}
