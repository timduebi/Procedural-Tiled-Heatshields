using System;
using UnityEngine;

namespace AblatorDecals
{
    // 1.13: neutral graphite instrument panel, crisp white readouts, single KSP 2 blue accent.
    // All icons are 4x4 supersampled once per editor scene.
    internal sealed class UiSkin : IDisposable
    {
        internal static readonly Color Active = new Color32(86, 178, 255, 255); // #56B2FF
        internal static readonly Color ActiveDim = new Color(Active.r, Active.g, Active.b, 0.55f);
        internal static readonly Color Glow = new Color(Active.r, Active.g, Active.b, 0.18f);
        internal static readonly Color Tint = new Color(Active.r, Active.g, Active.b, 0.12f);
        internal static readonly Color Selection = new Color(Active.r, Active.g, Active.b, 0.36f);
        internal static readonly Color InkDark = new Color32(12, 13, 15, 255);
        internal static readonly Color Paper = new Color32(242, 244, 246, 255);
        internal static readonly Color Muted = new Color32(174, 178, 183, 255);
        internal static readonly Color Dim = new Color32(118, 122, 127, 255);
        internal static readonly Color Panel = new Color32(28, 29, 31, 255);
        internal static readonly Color Card = new Color32(21, 22, 24, 255);
        internal static readonly Color Black = new Color32(15, 16, 18, 255);
        internal static readonly Color Button = new Color32(43, 45, 48, 255);
        internal static readonly Color Edge = new Color32(72, 75, 79, 255);
        internal static readonly Color Over = new Color32(56, 58, 62, 255);

        internal readonly GUIStyle Title = Text(15, true);
        internal readonly GUIStyle Header = Text(16, true);
        internal readonly GUIStyle Body = Text(14);
        internal readonly GUIStyle Bold = Text(14, true);
        internal readonly GUIStyle Small = Text(12, true);
        internal readonly GUIStyle SmallBody = Text(12);
        internal readonly GUIStyle Micro = Text(11, true);
        internal readonly GUIStyle Wrap = Text(13);
        internal readonly GUIStyle Input;
        internal readonly Texture2D Hex, Square, Reset, Down, Steel, Ceramic, Eye, Check, Right, Cross, Plane, Grip;
        private readonly GUIContent label = new GUIContent();

        private static GUIStyle Text(int size, bool bold = false) => new GUIStyle
        {
            font = GUI.skin.font, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, richText = false
        };

        internal UiSkin()
        {
            Wrap.wordWrap = true;
            Input = Text(14);
            Input.normal.textColor = Input.focused.textColor = Input.hover.textColor = Paper;
            Input.padding = new RectOffset(6, 6, 2, 2);
            Input.contentOffset = Vector2.zero;

            Eye = Icon((x, y) =>
            {
                float top = 0.56f - 0.62f * x * x;
                float inn = 0.38f - 0.62f * x * x;
                float ay = Mathf.Abs(y);
                return ay < top && (ay > inn || x * x + y * y < 0.085f);
            });
            Check = Icon((x, y) =>
                SegDist(x, y, -0.62f, -0.04f, -0.16f, -0.50f) < 0.14f ||
                SegDist(x, y, -0.16f, -0.50f, 0.66f, 0.44f) < 0.14f);
            Right = Icon((x, y) => x > -0.28f && x < 0.46f - Mathf.Abs(y) * 1.15f);
            Down = Icon((x, y) => y < 0.30f && y > Mathf.Abs(x) * 1.15f - 0.44f);
            Cross = Icon((x, y) =>
                SegDist(x, y, -0.56f, -0.56f, 0.56f, 0.56f) < 0.12f ||
                SegDist(x, y, -0.56f, 0.56f, 0.56f, -0.56f) < 0.12f);
            Plane = Icon((x, y) =>
            {
                float ax = Mathf.Abs(x);
                bool body = ax < 0.14f && y > -0.78f && y < 0.86f - ax * 1.4f;
                bool nose = y >= 0.48f && y < 0.88f && ax < (0.88f - y) * 0.36f;
                bool wing = y > -0.56f && y < 0.28f - ax * 0.92f && ax < 0.86f;
                bool tail = y > -0.82f && y < -0.52f - ax * 0.55f && ax < 0.42f;
                return body || nose || wing || tail;
            });
            Hex = Icon((x, y) => Mathf.Abs(x) <= 0.80f && Mathf.Abs(x) * 0.57735f + Mathf.Abs(y) < 0.92f);
            Square = Icon((x, y) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 0.76f);
            Reset = Icon((x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                float a = Mathf.Atan2(y, x); // [-pi, pi], 0 = +x, pi/2 = +y
                bool arc = r > 0.44f && r < 0.66f && !(a > 1.72f && a < 2.68f);
                // Crisp counter-clockwise arrowhead pointing left-down at top-left
                bool tip = SegDist(x, y, -0.56f, 0.36f, -0.02f, 0.64f) < 0.13f ||
                           SegDist(x, y, -0.56f, 0.36f, -0.26f, 0.10f) < 0.13f ||
                           (x > -0.54f && x < -0.06f && y > 0.14f && y < 0.62f &&
                            y < 0.50f * x + 0.66f && y > -0.82f * x - 0.10f && y > 0.90f * x + 0.34f);
                return arc || tip;
            });
            Steel = Icon((x, y) => Mathf.Repeat((x - y) * 1.55f, 1f) < 0.42f);
            Ceramic = Icon((x, y) => Mathf.Abs(x) > 0.09f && Mathf.Abs(y) > 0.09f && Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 0.88f);
            Grip = Icon((x, y) =>
            {
                float d = x - y;
                return x + y > -0.95f && x < 0.88f && y > -0.88f &&
                    (Mathf.Abs(d - 0.22f) < 0.08f || Mathf.Abs(d - 0.72f) < 0.08f || Mathf.Abs(d - 1.22f) < 0.08f);
            });
        }

        private static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            float cx = ax + dx * t - px, cy = ay + dy * t - py;
            return Mathf.Sqrt(cx * cx + cy * cy);
        }

        private static bool FlatHex(float dx, float dy, float r) =>
            Mathf.Abs(dy) <= r && Mathf.Abs(dx) * 0.8660254f + Mathf.Abs(dy) * 0.5f <= r;

        // 1.13: 38x38 procedural ApplicationLauncher icon matching the active blue accent (zero orange).
        internal static Texture2D MakeToolbarIcon()
        {
            const int size = 38;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            const float r = 0.255f;
            float[] ox = { 0f, 0f, -0.528f, -0.528f, 0.528f, 0.528f };
            float[] oy = { 0.61f, -0.61f, 0.305f, -0.305f, 0.305f, -0.305f };
            for (int py = 0; py < size; ++py)
                for (int px = 0; px < size; ++px)
                {
                    float cr = 0, cg = 0, cb = 0, ca = 0;
                    for (int sy = 0; sy < 4; ++sy)
                        for (int sx = 0; sx < 4; ++sx)
                        {
                            float x = ((px + (sx + 0.5f) * 0.25f) / size) * 2f - 1f;
                            float y = ((py + (sy + 0.5f) * 0.25f) / size) * 2f - 1f;
                            if (FlatHex(x, y, r))
                            {
                                cr += Active.r; cg += Active.g; cb += Active.b; ca += 1f;
                            }
                            else
                            {
                                for (int k = 0; k < 6; ++k)
                                {
                                    if (!FlatHex(x - ox[k], y - oy[k], r)) continue;
                                    cr += Paper.r; cg += Paper.g; cb += Paper.b; ca += 0.94f;
                                    break;
                                }
                            }
                        }
                    t.SetPixel(px, py, ca > 0 ? new Color(cr / ca, cg / ca, cb / ca, ca / 16f) : Color.clear);
                }
            t.Apply(false, true);
            return t;
        }

        private static Texture2D Icon(Func<float, float, bool> inside)
        {
            const int size = 48;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            for (int j = 0; j < size; ++j)
                for (int i = 0; i < size; ++i)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 4; ++sy)
                        for (int sx = 0; sx < 4; ++sx)
                        {
                            float x = ((i + (sx + 0.5f) * 0.25f) / size) * 2f - 1f;
                            float y = ((j + (sy + 0.5f) * 0.25f) / size) * 2f - 1f;
                            if (inside(x, y)) ++hits;
                        }
                    t.SetPixel(i, j, new Color(1f, 1f, 1f, hits / 16f));
                }
            t.Apply(true, true);
            return t;
        }

        public void Dispose()
        {
            foreach (Texture2D t in new[] { Hex, Square, Reset, Down, Steel, Ceramic, Eye, Check, Right, Cross, Plane, Grip })
                UnityEngine.Object.Destroy(t);
        }

        internal static void Box(Rect r, Color c, Texture2D image = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, image ?? Texture2D.whiteTexture);
            GUI.color = old;
        }

        internal static void Border(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Box(new Rect(r.x, r.y, r.width, 1), c);
            Box(new Rect(r.x, r.yMax - 1, r.width, 1), c);
            Box(new Rect(r.x, r.y, 1, r.height), c);
            Box(new Rect(r.xMax - 1, r.y, 1, r.height), c);
        }

        internal static void Frame(Rect r, Color fill, Color border)
        {
            Box(r, fill);
            Border(r, border);
        }

        internal static void Corners(Rect r, float len, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Box(new Rect(r.x, r.y, len, 2), c);
            Box(new Rect(r.x, r.y, 2, len), c);
            Box(new Rect(r.xMax - len, r.y, len, 2), c);
            Box(new Rect(r.xMax - 2, r.y, 2, len), c);
        }

        internal static void Dashes(Rect r)
        {
            if (Event.current.type != EventType.Repaint || r.width < 6) return;
            for (float x = r.x; x + 5 <= r.xMax; x += 8) Box(new Rect(x, r.y, 5, 1), Edge);
        }

        internal float Measure(string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            label.text = text;
            return style.CalcSize(label).x;
        }

        internal float WrapHeight(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text) || width <= 4) return 0;
            label.text = text;
            return style.CalcHeight(label, width);
        }

        internal void Print(Rect r, string text, GUIStyle style, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            label.text = text;
            style.normal.textColor = color;
            style.alignment = align;
            int size = style.fontSize;
            if (!style.wordWrap)
            {
                float width = style.CalcSize(label).x;
                if (width > r.width && width > 0) style.fontSize = Math.Max(10, (int)(size * r.width / width));
            }
            style.Draw(r, label, false, false, false, false);
            style.fontSize = size;
        }

        internal void Badge(Rect r, string text, Color fill, Color border, Color ink)
        {
            Frame(r, fill, border);
            Print(new Rect(r.x + 2, r.y, r.width - 4, r.height), text, Micro, ink, TextAnchor.MiddleCenter);
        }

        internal void Swatch(Rect r, string key, Color ink)
        {
            if (key == "Hex" || key == "Square" || key == "Brick")
            {
                Box(r, ink, key == "Hex" ? Hex : Square);
                return;
            }
            Box(r, ink);
            Rect inner = new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2);
            Box(inner, key == "White" ? Paper : key == "Steel" ? Dim : Black);
            if (key == "Steel" || key == "Ceramic") Box(inner, key == "Steel" ? Paper : Dim, key == "Steel" ? Steel : Ceramic);
        }
    }
}
