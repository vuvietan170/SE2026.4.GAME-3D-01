using UnityEngine;

namespace HUSEscape.AI
{
    /// <summary>Local joint poses for the hand-built models. Movement remains owned by the guard.</summary>
    public sealed class PatrolVisualPose : MonoBehaviour
    {
        public PatrolGuard brain;
        public Transform[] limbs;
        public Transform head, jaw, tail;
        private Vector3 last;
        private float phase, amplitude;
        private Renderer signalSource, signalSurface;
        private MaterialPropertyBlock signal;
        private void OnEnable()
        {
            last = transform.position;
            if (!brain) return;
            string sourceName = brain.IsDog ? "Dog_AlarmIndicator" : "Guard_Visual";
            foreach (var candidate in brain.GetComponentsInChildren<Renderer>(true))
                if (candidate.name == sourceName) { signalSource = candidate; break; }
            signalSurface = transform.Find(brain.IsDog ? "Saddle" : "Service badge").GetComponent<Renderer>();
            signal = new MaterialPropertyBlock();
        }
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!brain || dt <= 0) return;
            if (signalSource && signalSurface)
            {
                signalSource.GetPropertyBlock(signal);
                signalSurface.SetPropertyBlock(signal);
            }
            float speed = (transform.position - last).magnitude / dt;
            last = transform.position;
            amplitude = Mathf.MoveTowards(amplitude, Mathf.Clamp01(speed / 2), dt * 5);
            phase += dt * (brain.IsPursuing ? 12 : 7);
            for (int i = 0; i < limbs.Length; i++)
                limbs[i].localRotation = Quaternion.Euler(Mathf.Sin(phase) * amplitude * (i == 0 || i == 3 ? 30 : -30), 0, 0);
            bool searching = brain.IsInvestigating;
            head.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2) * 2, searching ? Mathf.Sin(Time.time * 3) * 25 : 0, 0);
            if (jaw) jaw.localRotation = Quaternion.Euler(brain.IsBarking ? 12 + 10 * Mathf.Sin(Time.time * 15) : 0, 0, 0);
            if (tail) tail.localRotation = Quaternion.Euler(-25, Mathf.Sin(phase) * 13, 0);
        }
    }
}
