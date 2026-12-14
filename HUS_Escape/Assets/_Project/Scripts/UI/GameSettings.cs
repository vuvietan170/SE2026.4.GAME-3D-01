using System;
using UnityEngine;

namespace HUSEscape.UI
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public int version = 1, width, height, quality;
        public bool fullscreen;
        public float volume = 1, sensitivity = .12f;
        public GameSettingsData Copy() => (GameSettingsData)MemberwiseClone();
    }
    /// <summary>Independent preferences, never a gameplay save slot or mutable global service.</summary>
    public static class GameSettings
    {
        public const string DefaultKey = "HUSEscape.Settings.V1";
        public static bool Valid(GameSettingsData data, int levels) => data != null && data.version == 1 && data.width >= 640 && data.width <= 16384 && data.height >= 360 && data.height <= 8640 && data.quality >= 0 && data.quality < levels &&
            !float.IsNaN(data.volume) && data.volume >= 0 && data.volume <= 1 && !float.IsNaN(data.sensitivity) && data.sensitivity >= .02f && data.sensitivity <= .5f;
        public static GameSettingsData Read(GameSettingsData fallback, string key = DefaultKey)
        {
            try { var data = JsonUtility.FromJson<GameSettingsData>(PlayerPrefs.GetString(key, "")); return Valid(data, QualitySettings.names.Length) ? data : fallback.Copy(); }
            catch (Exception) { return fallback.Copy(); }
        }
        public static void Write(GameSettingsData data, string key = DefaultKey)
        {
            if (!Valid(data, QualitySettings.names.Length)) throw new ArgumentException("Cài đặt không hợp lệ.");
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data)); PlayerPrefs.Save();
        }
    }
}
