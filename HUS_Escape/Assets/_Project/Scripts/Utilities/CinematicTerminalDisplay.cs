using UnityEngine;

namespace HUSEscape.World
{
    public sealed class CinematicTerminalDisplay : MonoBehaviour
    {
        [SerializeField] private TextMesh tabs, files, editor, output;

        private const string Source = "var tests = await RunSuite();\nif (!tests.Passed) return;\nawait SubmitAsync(project);";
        private int previousState = -1;

        internal void Present(float time)
        {
            int state = time < 67.8f ? 0 : 1;
            if (state != previousState)
            {
                previousState = state;
                tabs.text = state == 0 ? "HUS STUDIO     /     Submit.cs      ×" : "HUS STUDIO";
                files.text = state == 0 ? "EXPLORER\n\n▶   deadline\n     Submit.cs\n     tests.cs\n     README.md" : "";
            }
            if (state == 0)
            {
                int count = Mathf.Clamp(Mathf.FloorToInt((time - 43f) * 5.4f), 0, Source.Length);
                string code = time < 43f ? "var project = Open();\nvar suite = LoadSuite();" : Source.Substring(0, count);
                var text = "01  <color=#8CC8FF>// Deadline submission</color>\n02  " +
                           code.Replace("\n", "\n    ") + (Mathf.FloorToInt(time * 2) % 2 == 0 ? "▏" : "");
                Assign(editor, text);
                Assign(output, time < 52 ? "TERMINAL   >   dotnet build" : time < 57.8f
                    ? "BUILD     ●  Running test suite..." : "BUILD     ×  Submission incomplete");
            }
            else
            {
                Assign(editor, "");
                Assign(output, "PHIÊN LÀM VIỆC ĐÃ KHÓA");
            }
        }

        private static void Assign(TextMesh target, string value)
        {
            if (target.text != value) target.text = value;
        }
    }
}
