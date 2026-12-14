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
        public static float Speed(int value) => value == 1 ? .78f : value == 2 ? 1.22f : 1;
        public static float Detection(int value) => value == 1 ? .69f : value == 2 ? 1.32f : 1;
        public static float TimeLimit(int value, float seconds) => seconds * (value == 1 ? 1.30f : value == 2 ? .75f : 1);
    }
}
