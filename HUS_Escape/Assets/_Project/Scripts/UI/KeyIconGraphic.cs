using UnityEngine;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    /// <summary>Original vector key pictogram; no downloaded texture or external license required.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class KeyIconGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            var rect = GetPixelAdjustedRect();
            float unit = Mathf.Min(rect.width, rect.height);
            Vector2 center = rect.center;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2 / 24, b = (i + 1) * Mathf.PI * 2 / 24;
                Quad(helper, center + new Vector2(-.22f + Mathf.Cos(a) * .23f, Mathf.Sin(a) * .23f) * unit,
                    center + new Vector2(-.22f + Mathf.Cos(b) * .23f, Mathf.Sin(b) * .23f) * unit,
                    center + new Vector2(-.22f + Mathf.Cos(b) * .12f, Mathf.Sin(b) * .12f) * unit,
                    center + new Vector2(-.22f + Mathf.Cos(a) * .12f, Mathf.Sin(a) * .12f) * unit);
            }
            Box(helper, center, unit, -.04f, -.055f, .48f, .11f);
            Box(helper, center, unit, .21f, -.22f, .09f, .18f);
            Box(helper, center, unit, .35f, -.18f, .09f, .14f);
        }
        private void Box(VertexHelper h, Vector2 c, float u, float x, float y, float w, float height)
        {
            Quad(h, c + new Vector2(x, y) * u, c + new Vector2(x + w, y) * u,
                c + new Vector2(x + w, y + height) * u, c + new Vector2(x, y + height) * u);
        }
        private void Quad(VertexHelper h, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int n = h.currentVertCount;
            h.AddVert(a, color, Vector2.zero); h.AddVert(b, color, Vector2.zero);
            h.AddVert(c, color, Vector2.zero); h.AddVert(d, color, Vector2.zero);
            h.AddTriangle(n, n + 1, n + 2); h.AddTriangle(n, n + 2, n + 3);
        }
    }
}
