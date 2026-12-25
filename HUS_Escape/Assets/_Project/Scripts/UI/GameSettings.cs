using System;
using UnityEngine;

namespace HUSEscape.UI
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public int version = 1, width, height, quality;
        public bool fullscreen;
        public int frameLimit;
        public float exposure;
        public float volume = 1, sensitivity = .12f;
        public GameSettingsData Copy() => (GameSettingsData)MemberwiseClone();
    }
    /// <summary>Independent preferences, never a gameplay save slot or mutable global service.</summary>
    public static class GameSettings
    {
        public const string DefaultKey = "HUSEscape.Settings.V44.5";
        private const string LegacyKey = "HUSEscape.Settings.V1";
        public static bool Valid(GameSettingsData data, int levels) => data != null && data.version == 1 && data.width >= 640 && data.width <= 16384 && data.height >= 360 && data.height <= 8640 && data.quality >= 0 && data.quality < levels &&
            (data.frameLimit == 0 || data.frameLimit == 30 || data.frameLimit == 60 || data.frameLimit == 90 || data.frameLimit == 120 || data.frameLimit == 144) &&
            data.exposure >= -1 && data.exposure <= 1 &&
            !float.IsNaN(data.volume) && data.volume >= 0 && data.volume <= 1 && !float.IsNaN(data.sensitivity) && data.sensitivity >= .02f && data.sensitivity <= .5f;
        public static GameSettingsData Read(GameSettingsData fallback, string key = DefaultKey)
        {
            try
            {
                string preference = PlayerPrefs.GetString(key, "");
                if (!string.IsNullOrEmpty(preference))
                {
                    var data = JsonUtility.FromJson<GameSettingsData>(preference);
                    return Valid(data, QualitySettings.names.Length) ? data : fallback.Copy();
                }
                if (key == DefaultKey)
                {
                    var legacy = JsonUtility.FromJson<GameSettingsData>(PlayerPrefs.GetString(LegacyKey, ""));
                    if (Valid(legacy,2) && QualitySettings.names.Length >= 4)
                    { legacy.quality = legacy.quality == 0 ? 0 : 2; return legacy; }
                }
                return fallback.Copy();
            }
            catch (Exception) { return fallback.Copy(); }
        }
        public static void Write(GameSettingsData data, string key = DefaultKey)
        {
            if (!Valid(data, QualitySettings.names.Length)) throw new ArgumentException("Cài đặt không hợp lệ.");
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data)); PlayerPrefs.Save();
        }
    }
}
