using UnityEngine;

namespace HUSEscape.Player
{
    /// <summary>Difficulty tuning shared by both authored patrols and the T3 pursuit.</summary>
    public static class EscapeDifficulty
    {
        private const string Preference = "HUS.V4.difficulty";
        public static int Preferred => Mathf.Clamp(PlayerPrefs.GetInt(Preference, 0), 0, 2);
        public static void Select(int value)
        {
            PlayerPrefs.SetInt(Preference, Mathf.Clamp(value, 0, 2));
            PlayerPrefs.Save();
        }

        public static string Name(int value) => value == 1 ? "Dễ" : value == 2 ? "Khó" : "Thường";
        public static float Speed(int value) => value == 1 ? .83f : value == 2 ? 1.13f : 1;
        public static float Search(int value) => value == 1 ? .72f : value == 2 ? 1.32f : 1f;
        public static float Hearing(int value) => value == 1 ? .84f : value == 2 ? 1.14f : 1f;
        public static float ScentDuration(int value) => value == 1 ? 14f : value == 2 ? 25f : 19f;
        public static float SprintCost(int value) => value == 1 ? .78f : value == 2 ? 1.13f : 1f;
        public static float StaminaRecovery(int value) => value == 1 ? 1.22f : value == 2 ? .82f : 1f;
        public static float LampDrain(int value) => value == 1 ? .86f : value == 2 ? 1.54f : 1.16f;
        public static int SupplyCapacity(int value) => value == 2 ? 1 : 2;
        public static float HintDelay(int value) => value == 1 ? 38f : value == 2 ? 120f : 65f;
        public static float Detection(int value) => value == 1 ? .69f : value == 2 ? 1.32f : 1;
        public static float TimeLimit(int value, float seconds) => seconds * (value == 1 ? 1.30f : value == 2 ? .75f : 1);
    }
}
