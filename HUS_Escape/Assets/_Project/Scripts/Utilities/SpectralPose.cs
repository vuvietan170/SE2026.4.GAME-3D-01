using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Deforms spectral rigs without sampling a locomotion controller or changing the actor root.</summary>
    public sealed class SpectralPose : MonoBehaviour
    {
        public Transform spine, head, leftArm, leftElbow, rightArm, rightElbow, hem;
        public bool hooded;

        private Transform[] joints;
        private Quaternion[] neutral;

        private void Awake()
        {
            joints = new[] { spine, head, leftArm, leftElbow, rightArm, rightElbow, hem };
            neutral = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
                if (joints[i]) neutral[i] = joints[i].localRotation;
        }

        public void Perform(float time, float reveal, bool pursuing)
        {
            if (neutral == null) return;
            for (int i = 0; i < joints.Length; i++)
                if (joints[i]) joints[i].localRotation = neutral[i];
            float motion = Mathf.SmoothStep(0, 1, reveal);
            float inhale = Mathf.Sin(time * 2.5f);
            float sway = Mathf.Sin(time * 1.37f + .8f);
            float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .95f, time))
                - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.4f, 3.1f, time));
            Bend(spine, transform.right, (hooded ? 13f : 3f) + motion * (pursuing ? 13f : 4f) * inhale);
            Bend(head, transform.forward, -8f + motion * 11f * sway);
            Bend(head, transform.up, motion * (pursuing ? 7f * sway : 28f * turn));

            if (hooded)
            {
                var reach = transform.forward * (pursuing ? .75f : .17f);
                LowerArm(leftArm, leftElbow, -transform.right * .27f - transform.up + reach);
                LowerArm(rightArm, rightElbow, transform.right * .19f - transform.up + reach * .81f);
                Bend(leftElbow, transform.right, -13f - 7 * inhale);
                Bend(rightElbow, transform.right, -22f + 8 * sway);
            }
            else
            {
                Bend(leftArm, transform.forward, motion * 7 * sway);
                Bend(rightArm, transform.forward, motion * -7 * inhale);
                Bend(hem, transform.right, motion * (5 * Mathf.Sin(time * 3.2f) + 11 * turn));
                Bend(hem, transform.forward, motion * 5 * sway);
            }
        }

        private static void Bend(Transform joint, Vector3 axis, float angle)
        {
            if (joint) joint.rotation = Quaternion.AngleAxis(angle, axis) * joint.rotation;
        }

        private static void LowerArm(Transform shoulder, Transform elbow, Vector3 direction)
        {
            if (shoulder && elbow)
                shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, direction) * shoulder.rotation;
        }
    }
}
