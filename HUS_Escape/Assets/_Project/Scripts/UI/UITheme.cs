using UnityEngine;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    /// <summary>Shared visual values for scene-owned uGUI views; contains no gameplay state.</summary>
    [CreateAssetMenu(menuName = "HUS Escape/UI Theme")]
    public sealed class UITheme : ScriptableObject
    {
        public Color background = new Color32(16, 19, 24, 255);
        public Color panel = new Color32(36, 41, 46, 255);
        public Color primaryText = new Color32(230, 226, 216, 255);
        public Color secondaryText = new Color32(174, 182, 187, 255);
        public Color danger = new Color32(152, 55, 51, 255);
        public Color accent = new Color32(183, 155, 101, 255);
        public Font bodyFont;
        public Font headingFont;

        /// <summary>Applies distinct normal, hover, pressed, selected and disabled button states.</summary>
        public void Apply(Button button, bool destructive = false)
        {
            if (button == null) return;
            Color active = destructive ? danger : accent;
            var colors = button.colors;
            colors.normalColor = panel;
            colors.highlightedColor = Color.Lerp(panel, active, .45f);
            colors.pressedColor = Color.Lerp(panel, active, .8f);
            colors.selectedColor = Color.Lerp(panel, active, .65f);
            colors.disabledColor = new Color32(28, 32, 37, 255);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .1f;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = colors;
        }
    }
}
