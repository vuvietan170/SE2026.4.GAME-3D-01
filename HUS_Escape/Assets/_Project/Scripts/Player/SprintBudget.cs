using UnityEngine;

namespace HUSEscape.Player
{
    /// <summary>Optional movement budget. All movement still passes through the CharacterController.</summary>
    [DisallowMultipleComponent]
    public sealed class SprintBudget : MonoBehaviour
    {
        [SerializeField, Min(1)] private float drain = 23;
        [SerializeField, Min(1)] private float recovery = 16;
        private bool exhausted;
        public float Amount { get; private set; } = 100;
        public bool Cloaked { get; set; }
        public bool Gliding { get; set; }
        public bool Hidden { get; set; }
        public bool HidingTransition { get; set; }
        public bool CrawlAvailable { get; set; }
        public bool CrawlRequired { get; set; }
        public bool FlightBoost { get; set; }
        public bool Sprinting { get; set; }
        public bool FlightClimb { get; set; }
        public bool Landing { get; set; }
        public bool HandlingItem { get; set; }
        public bool PlantFeet { get; set; }
        public CollisionFlags FlightCollision { get; set; }
        public Rect? FlightBounds { get; set; }
        public float FlightCeiling { get; set; } = 12.85f;
        public float FlightTarget { get; set; }

        public bool ResolveSprint(bool requested, float dt)
        {
            if (exhausted && Amount >= 35) exhausted = false;
            bool sprint = requested && !exhausted && Amount > 0 && !Gliding;
            Amount = Mathf.Clamp(Amount + (sprint ? -drain : recovery) * dt, 0, 100);
            if (Amount <= 0) exhausted = true;
            Sprinting = sprint;
            return sprint;
        }

        public void Restore(float value)
        {
            Amount = Mathf.Clamp(value, 0, 100);
            exhausted = Amount <= 0;
            Cloaked = Gliding = Landing = FlightClimb = FlightBoost = Hidden = HidingTransition = CrawlAvailable = CrawlRequired = Sprinting = false;
        }

        public bool Drink()
        {
            if (Amount >= 99) return false;
            Amount = Mathf.Min(100, Amount + 55);
            exhausted = false;
            return true;
        }
    }
}
