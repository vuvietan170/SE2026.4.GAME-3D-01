using UnityEngine;

namespace HUSEscape.AI
{
    // Scene-local memory shared by dogs observing the same player. Evidence is sampled
    // in gameplay time and cleared when the journey binds a restored player.
    public sealed class PatrolEvidence : MonoBehaviour
    {
        internal struct Mark
        {
            public Vector3 position;
            public float time, strength;
            public int sequence;
        }

        private readonly Mark[] trail = new Mark[48];
        private int written;
        private float nextSample;
        private Vector3 previous;
        internal void ResetTrail()
        {
            written = 0;
            nextSample = 0;
            previous = transform.position;
        }

        internal void Sample(CharacterController body, HUSEscape.Player.SprintBudget budget)
        {
            if (!body || !body.enabled || !body.isGrounded || (budget && budget.Hidden) || Time.time < nextSample)
                return;
            nextSample = Time.time + .33f;
            Vector3 point = transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(point - previous, Vector3.up);
            previous = point;
            if (delta.sqrMagnitude < .22f * .22f || delta.sqrMagnitude > 5f * 5f) return;
            float speed = Vector3.ProjectOnPlane(body.velocity, Vector3.up).magnitude;
            var mark = new Mark { position = point, time = Time.time,
                strength = Mathf.Lerp(.56f, 1f, Mathf.InverseLerp(1f, 5f, speed)), sequence = written + 1 };
            trail[written++ % trail.Length] = mark;
        }

        internal bool TryFind(Vector3 nose, int consumed, PatrolGuard observer, out Mark evidence)
        {
            evidence = default;
            float best = 0;
            for (int i = 0; i < Mathf.Min(written, trail.Length); i++)
            {
                Mark mark = trail[(written - 1 - i) % trail.Length];
                if (mark.sequence <= consumed) break;
                float age = Time.time - mark.time;
                float lifetime = HUSEscape.Player.EscapeDifficulty.ScentDuration(observer.Difficulty);
                if (age >= lifetime) break;
                Vector3 delta = mark.position + Vector3.up * .25f - nose;
                if (Mathf.Abs(delta.y) > 1.3f || delta.sqrMagnitude > 7f * 7f) continue;
                float strength = mark.strength*(1-age/lifetime);
                float reach = Mathf.Lerp(2.3f,7f,strength);
                if (delta.sqrMagnitude > reach*reach) continue;
                float score = strength - delta.sqrMagnitude/62f;
                if (score <= best || observer.EvidenceOccluded(nose, nose + delta)) continue;
                best = score;
                evidence = mark;
            }
            return evidence.sequence != 0;
        }
    }
}
