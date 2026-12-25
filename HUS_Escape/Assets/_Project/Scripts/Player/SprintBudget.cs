using UnityEngine;

namespace HUSEscape.Player
{
    /// <summary>Optional movement budget. All movement still passes through the CharacterController.</summary>
    [DisallowMultipleComponent]
    public sealed class SprintBudget : MonoBehaviour
    {
        [SerializeField, Min(1)] private float drain = 23;
        [SerializeField, Min(1)] private float recovery = 16;
        private bool exhausted, breathLocked;
        public int Difficulty { get; set; }
        public bool OutOfBreath => Hidden && breathLocked;
        public float Amount { get; private set; } = 100;
        public bool Cloaked { get; set; }
        public bool Gliding { get; set; }
        public bool Hidden { get; set; }
        public bool HoldingBreath { get; private set; }
        public void SetBreathHold(bool requested, float seconds)
        {
            if (!Hidden) { HoldingBreath = breathLocked = false; return; }
            if (!requested && Amount >= 21f) breathLocked = false;
            if (requested && Amount <= 8.01f) breathLocked = true;
            HoldingBreath = requested && !breathLocked;
            if (HoldingBreath)
            {
                Amount = Mathf.Max(8f,Amount-Mathf.Max(0f,seconds)*14f*EscapeDifficulty.SprintCost(Difficulty));
                if (Amount <= 8.01f) { HoldingBreath = false; breathLocked = true; }
            }
            else Amount = Mathf.Min(100f,Amount + Mathf.Max(0f,seconds)*recovery*.43f*
                EscapeDifficulty.StaminaRecovery(Difficulty));
        }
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
            if (Hidden || HidingTransition) { Sprinting = false; return false; }
            if (exhausted && Amount >= 35) exhausted = false;
            bool sprint = requested && !exhausted && Amount > 0 && !Gliding;
            float rate = sprint ? -drain*EscapeDifficulty.SprintCost(Difficulty)
                : recovery*EscapeDifficulty.StaminaRecovery(Difficulty);
            Amount = Mathf.Clamp(Amount + rate*dt,0,100);
            if (Amount <= 0) exhausted = true;
            Sprinting = sprint;
            return sprint;
        }

        public void Restore(float value)
        {
            HoldingBreath = breathLocked = false;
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
