using System.Collections.Generic;
using UnityEngine;

namespace Demolition.View
{
    /// <summary>
    /// Tiny software canvas used to draw the placeholder art in code (the prototype drew everything on a 2D canvas).
    /// Coordinates are design pixels, origin top-left, y down; <see cref="scale"/> sets texture pixels per design pixel.
    /// Replace the generated sprites with real art through <see cref="ArtSet"/> later.
    /// </summary>
    public sealed class Painter
    {
        public readonly int W, H;
        public readonly float scale;
        public Vector2 origin;           // design-pixel offset added to every coordinate
        readonly Color[] px;

        public Painter(float wDesign, float hDesign, float scale = 2f)
        {
            this.scale = scale;
            W = Mathf.Max(1, Mathf.CeilToInt(wDesign * scale));
            H = Mathf.Max(1, Mathf.CeilToInt(hDesign * scale));
            px = new Color[W * H];
        }

        void Blend(int x, int y, Color c, float cover = 1f)
        {
            if ((uint)x >= W || (uint)y >= H) return;
            float a = c.a * cover;
            if (a <= 0) return;
            int i = (H - 1 - y) * W + x;
            var d = px[i];
            float oa = a + d.a * (1 - a);
            if (oa <= 0) return;
            px[i] = new Color((c.r * a + d.r * d.a * (1 - a)) / oa, (c.g * a + d.g * d.a * (1 - a)) / oa, (c.b * a + d.b * d.a * (1 - a)) / oa, oa);
        }

        (int, int, int, int) Box(float x0, float y0, float x1, float y1)
        {
            int ax = Mathf.Max(0, Mathf.FloorToInt((x0 + origin.x) * scale)), ay = Mathf.Max(0, Mathf.FloorToInt((y0 + origin.y) * scale));
            int bx = Mathf.Min(W - 1, Mathf.CeilToInt((x1 + origin.x) * scale)), by = Mathf.Min(H - 1, Mathf.CeilToInt((y1 + origin.y) * scale));
            return (ax, ay, bx, by);
        }

        Vector2 Design(int x, int y) => new Vector2((x + .5f) / scale - origin.x, (y + .5f) / scale - origin.y);

        public delegate Color Shader(float x, float y);

        /// <summary>Fill any shape: <paramref name="inside"/> returns signed distance (negative inside) in design pixels.</summary>
        public void FillSdf(float x0, float y0, float x1, float y1, System.Func<float, float, float> sdf, Shader col)
        {
            var (ax, ay, bx, by) = Box(x0 - 1, y0 - 1, x1 + 1, y1 + 1);
            float aa = 0.75f / scale;
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    var p = Design(x, y);
                    float d = sdf(p.x, p.y);
                    if (d > aa) continue;
                    float cover = Mathf.Clamp01(.5f - d / (2 * aa));
                    Blend(x, y, col(p.x, p.y), cover);
                }
        }

        public void Rect(float x, float y, float w, float h, Color c) => RectShaded(x, y, w, h, (_, __) => c);

        public void RectShaded(float x, float y, float w, float h, Shader col)
        {
            var (ax, ay, bx, by) = Box(x, y, x + w, y + h);
            for (int yy = ay; yy <= by; yy++)
                for (int xx = ax; xx <= bx; xx++)
                {
                    var p = Design(xx, yy);
                    if (p.x < x || p.x >= x + w || p.y < y || p.y >= y + h) continue;
                    Blend(xx, yy, col(p.x, p.y));
                }
        }

        public void LinearRect(float x, float y, float w, float h, Vector2 a, Vector2 b, Color ca, Color cb)
        {
            var ab = b - a; float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
            RectShaded(x, y, w, h, (px, py) => Color.Lerp(ca, cb, Mathf.Clamp01(Vector2.Dot(new Vector2(px, py) - a, ab) / len2)));
        }

        public void RoundRect(float x, float y, float w, float h, float r, Color c) => RoundRectShaded(x, y, w, h, r, (_, __) => c);

        public void RoundRectShaded(float x, float y, float w, float h, float r, Shader col)
        {
            float cx = x + w / 2, cy = y + h / 2, hw = w / 2 - r, hh = h / 2 - r;
            FillSdf(x, y, x + w, y + h, (px, py) =>
            {
                float qx = Mathf.Abs(px - cx) - hw, qy = Mathf.Abs(py - cy) - hh;
                return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            }, col);
        }

        public void StrokeRoundRect(float x, float y, float w, float h, float r, float width, Color c)
        {
            float cx = x + w / 2, cy = y + h / 2, hw = w / 2 - r, hh = h / 2 - r;
            FillSdf(x - width, y - width, x + w + width, y + h + width, (px, py) =>
            {
                float qx = Mathf.Abs(px - cx) - hw, qy = Mathf.Abs(py - cy) - hh;
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                return Mathf.Abs(d) - width / 2;
            }, (_, __) => c);
        }

        public void Circle(float cx, float cy, float r, Color c) =>
            FillSdf(cx - r, cy - r, cx + r, cy + r, (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, (_, __) => c);

        public void Ring(float cx, float cy, float r, float width, Color c) =>
            FillSdf(cx - r - width, cy - r - width, cx + r + width, cy + r + width,
                (x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - width / 2, (_, __) => c);

        public void Ellipse(float cx, float cy, float rx, float ry, Color c) =>
            FillSdf(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) =>
            {
                float k = Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry));
                return (k - 1) * Mathf.Min(rx, ry);
            }, (_, __) => c);

        public void Radial(float cx, float cy, float r, params (float t, Color c)[] stops)
        {
            RectShaded(cx - r, cy - r, 2 * r, 2 * r, (x, y) =>
            {
                float t = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                return Gradient(stops, t);
            });
        }

        public static Color Gradient((float t, Color c)[] stops, float t)
        {
            if (t <= stops[0].t) return stops[0].c;
            for (int i = 1; i < stops.Length; i++)
                if (t <= stops[i].t) return Color.Lerp(stops[i - 1].c, stops[i].c, (t - stops[i - 1].t) / Mathf.Max(1e-5f, stops[i].t - stops[i - 1].t));
            return stops[stops.Length - 1].c;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Thick polyline with round caps and joins (drawn as one shape, so translucent colours do not double up).</summary>
        public void Line(IList<Vector2> pts, float width, Color c)
        {
            if (pts.Count < 2) return;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in pts) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            float hw = width / 2;
            FillSdf(x0 - hw, y0 - hw, x1 + hw, y1 + hw, (x, y) =>
            {
                var q = new Vector2(x, y); float d = float.MaxValue;
                for (int i = 1; i < pts.Count; i++) d = Mathf.Min(d, SegDist(q, pts[i - 1], pts[i]));
                return d - hw;
            }, (_, __) => c);
        }

        public void Line(float ax, float ay, float bx, float by, float width, Color c) =>
            Line(new[] { new Vector2(ax, ay), new Vector2(bx, by) }, width, c);

        /// <summary>Even-odd polygon fill.</summary>
        public void Poly(IList<Vector2> pts, Color c)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in pts) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            FillSdf(x0, y0, x1, y1, (x, y) =>
            {
                bool inside = false; float d = float.MaxValue; var q = new Vector2(x, y);
                for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
                {
                    var a = pts[i]; var b = pts[j];
                    if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                    d = Mathf.Min(d, SegDist(q, a, b));
                }
                return inside ? -d : d;
            }, (_, __) => c);
        }

        public Texture2D ToTexture(bool repeat = false, bool readable = false)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            t.SetPixels(px);
            t.Apply(false, !readable);
            return t;
        }

        /// <summary>Sprite whose pivot is at design point <paramref name="pivotPx"/> of this canvas (before origin).</summary>
        public Sprite ToSprite(Vector2 pivotPx, bool repeat = false)
        {
            var t = ToTexture(repeat);
            var pv = new Vector2((pivotPx.x + origin.x) * scale / W, 1 - (pivotPx.y + origin.y) * scale / H);
            var s = Sprite.Create(t, new Rect(0, 0, W, H), pv, SimWorld.PPU * scale, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        public Sprite ToSpriteCentered(bool repeat = false) => ToSprite(new Vector2(W / scale / 2 - origin.x, H / scale / 2 - origin.y), repeat);
    }
}
