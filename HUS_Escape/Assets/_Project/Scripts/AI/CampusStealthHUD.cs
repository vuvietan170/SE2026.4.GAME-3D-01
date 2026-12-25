using UnityEngine;

namespace HUSEscape.AI
{
    /// <summary>Scene-local stealth feedback. Dog/guard binding is owned by the existing scene composition.</summary>
    public sealed class CampusStealthHUD : MonoBehaviour
    {
        [SerializeField] private PatrolGuard guard, dog;
        [SerializeField] private HUSEscape.UI.GameplayHUDView presentation;
        [SerializeField] private AudioSource chasePulse;
        private GUIStyle style;
        private void LateUpdate()
        {
            if (presentation == null || guard == null || dog == null) return;
            bool alert = guard.IsPursuing || dog.IsPursuing;
            UpdateChasePulse(guard.IsPursuing);
            bool suspicious = guard.IsInvestigating || dog.IsInvestigating;
            string message = alert ? "ĐÃ BỊ PHÁT HIỆN" : suspicious ? "ĐANG BỊ NGHI NGỜ" : "";
            if (dog.IsBarking)
                message = string.IsNullOrEmpty(message) ? "CHÓ SỦA — BÁO ĐỘNG" : message + "\nCHÓ SỦA — BÁO ĐỘNG";
            presentation.SetStealth(message, alert || dog.IsBarking ? 2 : suspicious ? 1 : 0);
        }

        private void UpdateChasePulse(bool chasing)
        {
            if (!chasePulse) return;
            if (Time.timeScale <= 0)
            {
                chasePulse.Stop();
                chasePulse.volume = 0;
                return;
            }

            chasePulse.volume = Mathf.MoveTowards(chasePulse.volume, chasing ? .23f : 0f,
                Time.unscaledDeltaTime * (chasing ? .42f : .32f));
            if (chasing && !chasePulse.isPlaying) chasePulse.Play();
            if (!chasing && chasePulse.volume == 0 && chasePulse.isPlaying) chasePulse.Stop();
        }

        private void OnDisable()
        {
            if (!chasePulse) return;
            chasePulse.Stop();
            chasePulse.volume = 0;
        }

        private void OnGUI()
        {
            if (presentation != null) return;
            if (guard == null || dog == null) return;
            bool alert = guard.IsPursuing || dog.IsPursuing;
            bool suspicious = guard.IsInvestigating || dog.IsInvestigating;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white } };
            style.fontSize = Mathf.Clamp(Screen.height / 42, 16, 26);
            var rect = new Rect(Screen.width * .43f, Screen.height * .035f, Screen.width * .30f, Screen.height * .085f);
            Color old = GUI.color; GUI.color = alert ? new Color(.5f,.06f,.05f,1) : suspicious ? new Color(.35f,.23f,.03f,1) : new Color(.02f,.15f,.1f,1);
            GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
            GUI.Label(rect, (alert ? "ĐÃ BỊ PHÁT HIỆN" : suspicious ? "ĐANG BỊ NGHI NGỜ" : "AN TOÀN") + (dog.IsBarking ? "\nCHÓ SỦA — BÁO ĐỘNG" : ""), style);
        }
    }
}
