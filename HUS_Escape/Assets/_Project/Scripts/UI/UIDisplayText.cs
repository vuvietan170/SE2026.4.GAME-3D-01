using System.Text.RegularExpressions;

namespace HUSEscape.UI
{
    /// <summary>Formats display copies only; never writes item identities or quest facts.</summary>
    public static class UIDisplayText
    {
        private static readonly Regex Keys = new Regex(@"(?<![\p{L}\p{N}_])(Key_A101|Key_A102|Key_Lab|Key_CampusGate|Key01)(?![\p{L}\p{N}_])");
        /// <summary>Replaces known technical item tokens in user-facing text only.</summary>
        public static string Format(string text) => Keys.Replace(text ?? "", m => m.Value == "Key01" ? "chìa khóa" : m.Value == "Key_CampusGate" ? "chìa khóa cổng trường" : "chìa khóa " + (m.Value == "Key_Lab" ? "LAB" : m.Value.Substring(4)));
    }
}
