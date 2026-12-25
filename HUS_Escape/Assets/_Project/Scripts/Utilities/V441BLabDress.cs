using UnityEngine;

namespace HUSEscape.World
{
    public sealed class V441BLabDress : MonoBehaviour
    {
        public MidnightCinematic cinematic;
        public Renderer[] furniture;

        private bool? visible;

        private void OnEnable()
        {
            visible = null;
            LateUpdate();
        }

        private void LateUpdate()
        {
            bool show = cinematic && cinematic.Playing;
            if (visible == show)
                return;
            visible = show;
            foreach (var renderer in furniture)
                if (renderer)
                    renderer.enabled = show;
        }
    }
}
