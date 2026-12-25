using UnityEngine;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    internal static class CinematicUIArt
    {
        internal static readonly Color Ivory = new(.9f, .909f, .858f);
        internal static readonly Color Ice = new(.53f, .76f, .78f);
        internal static readonly Color Amber = new(.88f, .71f, .45f);
        internal static readonly Color Danger = new(.83f, .34f, .32f);
        private static Sprite horizontal, ring;
        private static Texture2D grain;

        internal static Texture2D Grain
        {
            get
            {
                if (grain) return grain;
                grain = new Texture2D(128, 64, TextureFormat.RGBA32, false) {
                    name = "Subtle weathered print grain", wrapMode = TextureWrapMode.Repeat,
                    hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[128 * 64];
                uint seed = 71223;
                for (int i = 0; i < pixels.Length; ++i)
                {
                    seed = unchecked(seed * 1664525 + 1013904223);
                    pixels[i] = new Color32(210, 226, 230, (byte)((seed >> 24) > 225 ? (seed >> 28) * 3 : 0));
                }
                grain.SetPixels32(pixels);
                grain.Apply(false, true);
                return grain;
            }
        }

        internal static Sprite Falloff
        {
            get
            {
                if (horizontal) return horizontal;
                var map = new Texture2D(64, 2, TextureFormat.RGBA32, false) {
                    name = "Soft UI falloff", wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color[128];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, (i % 64) / 63f));
                map.SetPixels(pixels);
                map.Apply(false, true);
                horizontal = Sprite.Create(map, new Rect(0, 0, 64, 2), Vector2.one * .5f);
                horizontal.hideFlags = HideFlags.HideAndDontSave;
                return horizontal;
            }
        }
        internal static Sprite Ring
        {
            get
            {
                if (ring) return ring;
                const int size = 64;
                var map = new Texture2D(size,size,TextureFormat.RGBA32,false)
                    { name = "Hold progress outline", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[size*size];
                for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                {
                    float radius = (new Vector2(x+.5f,y+.5f)-Vector2.one*size*.5f).magnitude;
                    float coverage = Mathf.Clamp01(radius-25.5f) * Mathf.Clamp01(30.5f-radius);
                    pixels[y*size+x] = new Color(1,1,1,coverage);
                }
                map.SetPixels(pixels); map.Apply(false,true);
                ring = Sprite.Create(map,new Rect(0,0,size,size),Vector2.one*.5f);
                ring.hideFlags = HideFlags.HideAndDontSave;
                return ring;
            }
        }
        internal static RectTransform Rect(Transform host, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(host, false);
            Place(rect, anchor, position, size);
            return rect;
        }
        internal static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
        internal static Image Image(RectTransform rect, Color color, Sprite sprite = null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            image.sprite = sprite;
            return image;
        }
        internal static Text Label(RectTransform rect, Font font, int size, Color color, TextAnchor alignment)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            AddShadow(text);
            return text;
        }
        internal static void AddShadow(Text text)
        {
            if (text.GetComponent<Shadow>()) return;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.011f, .019f, .025f, .9f);
            shadow.effectDistance = new Vector2(1.3f, -1.6f);
        }
        internal static void Card(Button button, Color accent)
        {
            var colors = button.colors;
            colors.normalColor = new Color(.07f, .10f, .12f, .34f);
            colors.highlightedColor = new Color(.20f, .34f, .37f, .66f);
            colors.pressedColor = new Color(accent.r, accent.g, accent.b, .47f);
            colors.selectedColor = new Color(.18f, .32f, .35f, .82f);
            colors.disabledColor = new Color(.09f, .12f, .13f, .27f);
            colors.fadeDuration = .14f;
            button.colors = colors;
            if (button.targetGraphic is Image image) { image.sprite = Falloff; image.type = UnityEngine.UI.Image.Type.Simple; image.color = Color.white; }
        }
    }
}
