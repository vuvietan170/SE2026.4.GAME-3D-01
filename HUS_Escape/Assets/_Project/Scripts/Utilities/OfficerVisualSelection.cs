using UnityEngine;

namespace HUSEscape.World
{
    // The Fab source files are local. A checkout without those files keeps the existing guard art.
    [DefaultExecutionOrder(-100)]
    public sealed class OfficerVisualSelection : MonoBehaviour
    {
        [SerializeField] private GameObject candidate;
        [SerializeField] private GameObject fallback;

        private void Awake()
        {
            var animator = candidate ? candidate.GetComponent<Animator>() : null;
            bool ready = animator && animator.avatar && animator.avatar.isValid && animator.avatar.isHuman;
            if (candidate) candidate.SetActive(ready);
            if (fallback) fallback.SetActive(!ready);
        }

#if UNITY_EDITOR
        public void Configure(GameObject localVisual, GameObject previousVisual)
        {
            candidate = localVisual;
            fallback = previousVisual;
        }
#endif
    }
}
