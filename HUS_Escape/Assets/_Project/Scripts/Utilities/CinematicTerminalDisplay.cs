using UnityEngine;

namespace HUSEscape.World
{
    public sealed class CinematicTerminalDisplay : MonoBehaviour
    {
        [SerializeField] private TextMesh tabs, files, editor, output;

        private static readonly string[] Source = {
            "<color=#8299B7>// Bài nộp đồ án</color>",
            "<color=#9DC7FF>var</color> suite = LoadSuite();",
            "<color=#9DC7FF>var</color> tests = <color=#DBA7FF>await</color> Run(suite);",
            "<color=#DBA7FF>if</color> (!tests.Passed)",
            "    <color=#DBA7FF>return</color>;",
            "<color=#DBA7FF>await</color> SubmitAsync();"
        };
        private int previousState = -1, previousLines = -1;
        private bool previousCaret;

        internal void Present(float time)
        {
            int state = time < 67.8f ? 0 : 1;
            if (state != previousState)
            {
                previousState = state;
                previousLines = -1;
                tabs.text = state == 0 ? "HUS STUDIO     /     Submit.cs      ×" : "HUS STUDIO";
                files.text = state == 0 ? "EXPLORER\n\n▶   deadline\n     Submit.cs\n     tests.cs\n     README.md" : "";
            }
            if (state == 0)
            {
                int count = 2 + Mathf.Clamp(Mathf.FloorToInt((time - 40f) * .24f), 0, Source.Length - 2);
                bool caret = Mathf.FloorToInt(time * 2) % 2 == 0;
                if (count != previousLines || caret != previousCaret)
                {
                    previousLines = count;
                    previousCaret = caret;
                    var text = new System.Text.StringBuilder();
                    for (int i = 0; i < count; i++)
                        text.Append("<color=#637C9B>0").Append(i + 1).Append("</color>  ")
                            .Append(Source[i]).Append(i < count - 1 ? "\n" : caret ? "▏" : "");
                    Assign(editor, text.ToString());
                }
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
