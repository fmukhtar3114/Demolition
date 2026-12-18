using System.Collections.Generic;
using UnityEngine;

namespace Demolition.View
{
    /// <summary>
    /// Optional real-art overrides. Leave a field empty and the code-drawn placeholder is used.
    /// Create one with Assets > Create > Demolition > Art Set and assign it on the GameController.
    /// </summary>
    [CreateAssetMenu(menuName = "Demolition/Art Set", fileName = "ArtSet")]
    public class ArtSet : ScriptableObject
    {
        public Sprite background, house, car, charge, hand, crowdPerson;
        public Font font;
    }

    /// <summary>All placeholder art, drawn once in code and cached. Colours follow the prototype.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        public static ArtSet overrides;

        static Color C(int rgb, float a = 1) => Materials.Hex(rgb, a);
        static Color A(int r, int g, int b, float a) => new Color(r / 255f, g / 255f, b / 255f, a);

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (!cache.TryGetValue(key, out var s) || s == null) cache[key] = s = make();
            return s;
        }

        // ------------------------------------------------------------------ generic

        public static Sprite White => Cached("white", () =>
        {
            var p = new Painter(4, 4, 1); p.Rect(0, 0, 4, 4, Color.white);
            return p.ToSprite(new Vector2(2, 2));
        });

        /// <summary>White rounded rectangle with 9-slice borders (for UI pills and buttons).</summary>
        public static Sprite Rounded => Cached("rounded", () =>
        {
            var p = new Painter(64, 64, 1); p.RoundRect(0, 0, 64, 64, 24, Color.white);
            var t = p.ToTexture();
            var s = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
            s.hideFlags = HideFlags.DontSave; return s;
        });

        public static Sprite Disc => Cached("disc", () => { var p = new Painter(64, 64, 1); p.Circle(32, 32, 31, Color.white); return p.ToSprite(new Vector2(32, 32)); });

        public static Sprite RingSprite => Cached("ring", () => { var p = new Painter(128, 128, 1); p.Ring(64, 64, 58, 8, Color.white); return p.ToSprite(new Vector2(64, 64)); });

        public static Sprite Soft(string key, params (float, Color)[] stops) => Cached("soft" + key, () =>
        {
            var p = new Painter(128, 128, 1); p.Radial(64, 64, 64, stops); return p.ToSprite(new Vector2(64, 64));
        });

        public static Sprite Dust => Soft("dust", (0, A(214, 196, 176, .9f)), (.5f, A(190, 170, 150, .45f)), (1, A(170, 150, 130, 0)));
        public static Sprite Fire => Soft("fire", (0, A(255, 250, 210, 1)), (.25f, A(255, 200, 80, .95f)), (.6f, A(255, 90, 30, .55f)), (1, A(200, 30, 10, 0)));
        public static Sprite Glow => Soft("glow", (0, A(255, 170, 80, .55f)), (1, A(255, 120, 40, 0)));

        public static Sprite Shard => Cached("shard", () =>
        {
            var p = new Painter(16, 16, 2);
            p.Poly(new[] { new Vector2(0, 9), new Vector2(8, 1), new Vector2(16, 12) }, Color.white);
            return p.ToSprite(new Vector2(8, 8));
        });

        public static Sprite Star => Cached("star", () =>
        {
            var p = new Painter(64, 64, 1); var pts = new List<Vector2>();
            for (int i = 0; i < 10; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 5, r = i % 2 == 0 ? 31 : 13; pts.Add(new Vector2(32 + Mathf.Cos(a) * r, 34 + Mathf.Sin(a) * r)); }
            p.Poly(pts, Color.white); return p.ToSprite(new Vector2(32, 32));
        });

        public static Sprite Chevron => Cached("chev", () =>
        {
            var p = new Painter(80, 48, 2); p.Line(new[] { new Vector2(8, 8), new Vector2(40, 38), new Vector2(72, 8) }, 10, Color.white);
            return p.ToSprite(new Vector2(40, 24));
        });

        public static Sprite Mark(bool ok) => Cached("mark" + ok, () =>
        {
            var p = new Painter(100, 100, 2);
            p.Circle(50, 50, 45, Color.white);
            p.Circle(50, 50, 41, ok ? C(0x1fb866) : C(0xff3b30));
            if (ok) p.Line(new[] { new Vector2(32, 52), new Vector2(46, 66), new Vector2(70, 36) }, 10, Color.white);
            else { p.Line(35, 35, 65, 65, 10, Color.white); p.Line(65, 35, 35, 65, 10, Color.white); }
            return p.ToSprite(new Vector2(50, 50));
        });

        public static Sprite NoSign => Cached("nosign", () =>
        {
            var p = new Painter(76, 76, 2); p.Ring(38, 38, 30, 7, C(0xff3b30)); p.Line(17, 17, 59, 59, 7, C(0xff3b30));
            return p.ToSprite(new Vector2(38, 38));
        });

        /// <summary>Cartoon pointing hand, finger up; the pivot is the fingertip.</summary>
        public static Sprite Hand => overrides && overrides.hand ? overrides.hand : Cached("hand", () =>
        {
            var p = new Painter(80, 110, 2);
            var skin = C(0xffd9a8); var edge = C(0x7a4a2a);
            p.RoundRect(14, 44, 50, 58, 16, edge); p.RoundRect(17, 47, 44, 52, 13, skin);
            p.RoundRect(29, 2, 20, 60, 10, edge); p.RoundRect(32, 5, 14, 56, 7, skin);
            p.RoundRect(3, 54, 24, 16, 8, edge); p.RoundRect(6, 57, 20, 10, 5, skin);
            p.Line(44, 60, 44, 70, 2, edge); p.Line(54, 62, 54, 72, 2, edge);
            p.RoundRect(20, 96, 40, 12, 4, C(0x3a7bd5));
            return p.ToSprite(new Vector2(39, 4));
        });

        // ------------------------------------------------------------------ blocks

        public static Sprite Block(SimBlock b) =>
            b.dmg != null ? MakeBlock(b) : Cached($"blk{b.mat}{b.part}{b.w:0.#}x{b.h:0.#}", () => MakeBlock(b));

        static Sprite MakeBlock(SimBlock b)
        {
            float w = b.w, h = b.h, top = 0, side = 0;
            if (b.part == BlockPart.Tank) { top = 28; side = 8; }
            if (b.part == BlockPart.Bridge) top = 28;
            var p = new Painter(w + side * 2, h + top, b.isDebris ? 3 : 2) { origin = new Vector2(w / 2 + side, h / 2 + top) };
            var m = b.mat;
            p.LinearRect(-w / 2, -h / 2, w, h, new Vector2(-w / 2, -h / 2), new Vector2(w / 2, h / 2), Materials.Light(m), Materials.Dark(m));
            p.Rect(-w / 2, -h / 2, w, 3, A(255, 255, 255, .35f));
            p.Rect(-w / 2, h / 2 - 4, w, 4, A(0, 0, 0, .28f));
            if (m == MaterialKind.Steel)
            {
                for (float yy = -h / 2; yy < h / 2 - 4; yy += w)
                {
                    p.Line(-w / 2 + 3, yy + 3, w / 2 - 3, Mathf.Min(h / 2 - 3, yy + w - 3), 2, A(190, 215, 240, .7f));
                    p.Line(w / 2 - 3, yy + 3, -w / 2 + 3, Mathf.Min(h / 2 - 3, yy + w - 3), 2, A(190, 215, 240, .7f));
                }
                for (float yy = -h / 2 + 8; yy < h / 2 - 4; yy += 14) { p.Circle(-w / 2 + 5, yy, 2, A(255, 255, 255, .7f)); p.Circle(w / 2 - 5, yy, 2, A(255, 255, 255, .7f)); }
                p.Rect(-2, -h / 2, 4, h, A(30, 40, 55, .35f));
            }
            if (b.part == BlockPart.Tank)
            {
                foreach (var yy in new[] { -h / 4, 0, h / 4 }) p.Rect(-w / 2, yy - 3, w, 6, A(20, 50, 80, .35f));
                p.Rect(-w / 2 + 12, -h / 2 + 6, 10, h - 12, A(255, 255, 255, .3f));
                p.Poly(new[] { new Vector2(-w / 2 - 6, -h / 2), new Vector2(0, -h / 2 - 26), new Vector2(w / 2 + 6, -h / 2) }, C(0x2f6a8f));
            }
            if (b.part == BlockPart.Bridge)
            {
                var rc = C(0xd8dde6);
                p.Line(new[] { new Vector2(-w / 2 + 80, -h / 2), new Vector2(-w / 2 + 80, -h / 2 - 26), new Vector2(w / 2 - 80, -h / 2 - 26), new Vector2(w / 2 - 80, -h / 2) }, 3, rc);
                for (float xx = -w / 2 + 100; xx < w / 2 - 80; xx += 20) p.Line(xx, -h / 2 - 26, xx, -h / 2, 3, rc);
            }
            if (m == MaterialKind.Brick && w > 20) for (float yy = -h / 2 + 7; yy < h / 2; yy += 8) p.Rect(-w / 2, yy, w, 1.5f, A(60, 20, 10, .3f));
            if (m == MaterialKind.Wood) for (float yy = -h / 2 + 5; yy < h / 2; yy += 7) p.Rect(-w / 2, yy, w, 1, A(70, 35, 10, .28f));
            if (m == MaterialKind.Concrete && w > 30 && h < 40) p.Rect(-w / 2, -1, w, 2, A(0, 0, 0, .12f));
            if (b.isDebris) p.Line(new[] { new Vector2(-w / 3, -h / 2), new Vector2(0, 0), new Vector2(w / 4, h / 2) }, 1.5f, A(40, 25, 15, .45f));
            if (b.dmg != null) DrawDamage(p, b.dmg, m, w, h);
            return p.ToSprite(Vector2.zero);
        }

        static void DrawDamage(Painter p, Damage d, MaterialKind m, float w, float h)
        {
            bool wood = m == MaterialKind.Wood, brick = m == MaterialKind.Brick;
            var dark = wood ? A(45, 30, 10, .7f) : brick ? A(40, 15, 8, .55f) : A(70, 60, 45, .5f);
            var rc = d.rotCentre; float rr = d.rotRadius;
            p.RectShaded(-w / 2, -h / 2, w, h, (x, y) =>
            {
                float t = Mathf.Clamp01(new Vector2(x - rc.x, y - rc.y).magnitude / rr);
                var c = dark; c.a *= 1 - t; return c;
            });
            p.Rect(-w / 2, -h / 2, w, h, A(60, 40, 20, .16f));
            foreach (var hp in d.holes) { p.Rect(hp.x, hp.y, 12, 8, C(0x2a120a)); p.Rect(hp.x, hp.y + 7, 12, 1.5f, A(255, 180, 140, .35f)); }
            float cx = d.chipX, cy = d.chipY, s = d.chipSize, X = cx * w / 2, Y = cy * h / 2;
            var chip = new[] { new Vector2(X, Y), new Vector2(X - cx * s, Y), new Vector2(X - cx * s * .55f, Y - cy * s * .35f), new Vector2(X - cx * s * .3f, Y - cy * s * .8f), new Vector2(X, Y - cy * s) };
            p.Poly(chip, wood ? C(0xf2c98f) : brick ? C(0xe08a63) : C(0x9a9082));
            var loop = new List<Vector2>(chip) { chip[0] };
            p.Line(loop, 2, A(20, 12, 6, .8f));
            var crackCol = wood ? C(0x241206) : C(0x1b1410);
            foreach (var c in d.cracks)
            {
                var P = c.points; int N = P.Length - 1;
                var top = new Vector2[N + 1]; var bot = new Vector2[N + 1];
                for (int k = 0; k <= N; k++)
                {
                    var a = P[Mathf.Max(0, k - 1)]; var b = P[Mathf.Min(N, k + 1)];
                    float dx = b.x - a.x, dy = b.y - a.y, l = Mathf.Max(1e-4f, Mathf.Sqrt(dx * dx + dy * dy));
                    float wd = c.width * Mathf.Pow(Mathf.Sin(Mathf.PI * k / N), .7f) * (k % 2 == 1 ? 1 : .75f);
                    top[k] = new Vector2(P[k].x - dy / l * wd / 2, P[k].y + dx / l * wd / 2);
                    bot[k] = new Vector2(P[k].x + dy / l * wd / 2, P[k].y - dx / l * wd / 2);
                }
                var poly = new List<Vector2>(top); for (int k = N; k >= 0; k--) poly.Add(bot[k]);
                p.Poly(poly, crackCol);
                var hl = new List<Vector2>(); foreach (var q in bot) hl.Add(q + new Vector2(1, 1.2f));
                p.Line(hl, 1.4f, wood ? A(255, 215, 160, .8f) : A(255, 255, 255, .65f));
                p.Line(c.branch, 2, crackCol);
                if (wood)
                    for (int k = 1; k < N; k++)
                    {
                        var q = k % 2 == 1 ? top[k] : bot[k]; float sg = k % 2 == 1 ? -1 : 1;
                        var tri = new[] { q, new Vector2(q.x + sg * 7, q.y - 4), new Vector2(q.x + sg * 2, q.y + 5) };
                        p.Poly(tri, C(0xf2c98f));
                        p.Line(new List<Vector2>(tri) { tri[0] }, 1, crackCol);
                    }
                else
                    for (int k = 1; k < N; k += 2) { p.Rect(P[k].x + 3, P[k].y - 5, 3, 3, A(30, 20, 15, .6f)); p.Rect(P[k].x - 6, P[k].y + 3, 2, 2, A(30, 20, 15, .6f)); }
            }
            if (m == MaterialKind.Concrete)
            {
                float bx = cx * w / 2 - cx * s * .45f, by = cy * h / 2 - cy * s * .3f;
                p.Line(bx, by, bx + cx * 10, by + cy * 3, 2.5f, C(0xb4532a));
                p.Line(bx + cx * 4, by - cy * 7, bx + cx * 13, by - cy * 6, 2.5f, C(0xb4532a));
            }
        }

        // ------------------------------------------------------------------ facades

        /// <summary>Glass/window panel between legs. Pivot = top-left of the facade.</summary>
        public static Sprite Facade(FacadeSpec f, bool[] lit)
        {
            if (f.roof)
            {
                var r = new Painter(f.w, 56, 2) { origin = new Vector2(0, 56) };
                r.Rect(8, -30, 40, 30, C(0x4b3d5c)); r.Rect(f.w - 50, -18, 30, 18, C(0x6b5a80));
                r.Line(f.w / 2, 0, f.w / 2, -46, 3, C(0x4b3d5c)); r.Circle(f.w / 2, -48, 4, C(0xff3b3b));
                return r.ToSprite(Vector2.zero);
            }
            float w = f.w, h = f.h;
            var p = new Painter(w, h, 2);
            if (f.mat == MaterialKind.Concrete)
            {
                p.Rect(0, 0, w, h, C(0x5b6c86));
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 44)); float pw = w / n;
                for (int i = 0; i < n; i++)
                {
                    bool l = lit[i % lit.Length];
                    p.LinearRect(i * pw + 4, 8, pw - 8, h - 20, new Vector2(0, 8), new Vector2(0, h - 12), l ? C(0xffe6a6) : C(0xa9d6f5), l ? C(0xffb14e) : C(0x4e7fb3));
                    p.Poly(new[] { new Vector2(i * pw + 8, h - 14), new Vector2(i * pw + pw * .55f, 8), new Vector2(i * pw + pw * .7f, 8), new Vector2(i * pw + 14, h - 14) }, A(255, 255, 255, .35f));
                }
                p.Rect(0, h - 10, w, 4, C(0x3e4a5e));
            }
            else
            {
                bool brick = f.mat == MaterialKind.Brick;
                p.Rect(0, 0, w, h, brick ? C(0xb85a37) : C(0xb97a45));
                for (float yy = 6; yy < h; yy += brick ? 9 : 12) p.Rect(0, yy, w, 1.5f, A(0, 0, 0, .15f));
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 50)); float pw = w / n;
                for (int i = 0; i < n; i++)
                {
                    bool l = lit[i % lit.Length]; float wx = i * pw + pw / 2 - 13;
                    p.Rect(wx - 3, 20, 32, 40, C(0x3a2418)); p.Rect(wx, 23, 26, 34, l ? C(0xffcf6e) : C(0x6e8fb0));
                    p.Rect(wx + 12, 23, 2, 34, C(0x3a2418)); p.Rect(wx, 39, 26, 2, C(0x3a2418));
                }
            }
            return p.ToSprite(Vector2.zero);
        }

        // ------------------------------------------------------------------ protected things

        /// <summary>House (w x 120) or car (84 x 40). Pivot = bottom centre.</summary>
        public static Sprite Protected(ProtectedObject o) => overrides && (o.isCar ? overrides.car : overrides.house) ? (o.isCar ? overrides.car : overrides.house) :
            Cached($"prot{o.isCar}{o.w}", () =>
            {
                float w = o.w;
                if (o.isCar)
                {
                    var p = new Painter(w + 4, 70, 2) { origin = new Vector2(2, 20) };
                    float y = 0;
                    p.RoundRect(0, y + 12, w, 22, 8, C(0xe8473a)); p.RoundRect(16, y - 4, w - 34, 22, 9, C(0xe8473a));
                    p.Rect(22, y, w - 46, 12, C(0xbfe6ff)); p.Rect(w - 8, y + 16, 6, 6, C(0xffe08a));
                    foreach (var wx in new[] { 18f, w - 18 }) { p.Circle(wx, y + 34, 9, C(0x222222)); p.Circle(wx, y + 34, 4, C(0x999999)); }
                    return p.ToSprite(new Vector2(w / 2, 40));
                }
                else
                {
                    var p = new Painter(w + 28, 180, 2) { origin = new Vector2(14, 60) };
                    p.Rect(0, 0, w, 120, C(0xfff1dc)); p.Rect(w - 10, 0, 10, 120, A(0, 0, 0, .08f));
                    p.Rect(w * .65f, -58, 12, 30, C(0x8b4a3c));
                    p.Poly(new[] { new Vector2(-12, 4), new Vector2(w / 2, -56), new Vector2(w + 12, 4) }, C(0xc0503a));
                    p.Rect(-12, 0, w + 24, 6, C(0xe06a4f));
                    p.Rect(w / 2 - w * .3f, 22, w * .26f, 26, C(0xffcf6e)); p.Rect(w / 2 + w * .05f, 22, w * .26f, 26, C(0xffcf6e));
                    p.Rect(w / 2 - 11, 70, 22, 50, C(0x6b3d2e));
                    return p.ToSprite(new Vector2(w / 2, 120));
                }
            });

        /// <summary>Dashed outline rectangle, white (tint it). Pivot = centre.</summary>
        public static Sprite DashedRect(float w, float h, float width = 4, float dash = 10, float gap = 8, float fillAlpha = 0) => Cached($"dash{w:0}x{h:0}_{width}_{fillAlpha}", () =>
        {
            var p = new Painter(w + width, h + width, 1) { origin = new Vector2(width / 2, width / 2) };
            if (fillAlpha > 0) p.Rect(0, 0, w, h, new Color(1, 1, 1, fillAlpha));
            float per = 2 * (w + h), pos = 0;
            while (pos < per)
            {
                float a = pos, b = Mathf.Min(per, pos + dash);
                p.Line(Perim(a, w, h), Perim(b, w, h), width, Color.white);
                if (b > w && a < w) p.Line(new[] { Perim(a, w, h), new Vector2(w, 0), Perim(b, w, h) }, width, Color.white);
                pos += dash + gap;
            }
            return p.ToSprite(new Vector2(w / 2, h / 2));
        });

        static Vector2 Perim(float d, float w, float h)
        {
            if (d < w) return new Vector2(d, 0); d -= w;
            if (d < h) return new Vector2(w, d); d -= h;
            if (d < w) return new Vector2(w - d, h); d -= w;
            return new Vector2(0, h - Mathf.Min(d, h));
        }

        static void Line(this Painter p, Vector2 a, Vector2 b, float width, Color c) => p.Line(a.x, a.y, b.x, b.y, width, c);

        public static Sprite HazardStripes(float w) => Cached($"haz{w:0}", () =>
        {
            var p = new Painter(w, 22, 2);
            for (float s = -30; s < w; s += 18) p.Poly(new[] { new Vector2(s, 22), new Vector2(s + 10, 22), new Vector2(s + 22, 0), new Vector2(s + 12, 0) }, A(255, 255, 255, .55f));
            return p.ToSprite(new Vector2(0, 0));
        });

        /// <summary>PROTECT shield (white, tint it). Pivot = centre.</summary>
        public static Sprite Shield(bool outline) => Cached("shield" + outline, () =>
        {
            var p = new Painter(70, 82, 2) { origin = new Vector2(35, 40) };
            var pts = new List<Vector2> { new Vector2(0, -34), new Vector2(28, -24), new Vector2(26, 6) };
            for (int i = 1; i <= 8; i++) { float t = i / 8f; pts.Add(Bez(new Vector2(26, 6), new Vector2(18, 26), new Vector2(0, 34), t)); }
            for (int i = 1; i <= 8; i++) { float t = i / 8f; pts.Add(Bez(new Vector2(0, 34), new Vector2(-18, 26), new Vector2(-26, 6), t)); }
            pts.Add(new Vector2(-28, -24));
            if (outline) { pts.Add(pts[0]); p.Line(pts, 4, Color.white); }
            else p.Poly(pts, Color.white);
            return p.ToSprite(Vector2.zero);
        });

        static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;

        public static Sprite HouseIcon => Cached("houseicon", () =>
        {
            var p = new Painter(30, 30, 2) { origin = new Vector2(15, 15) };
            p.Poly(new[] { new Vector2(-13, 2), new Vector2(0, -12), new Vector2(13, 2), new Vector2(9, 2), new Vector2(9, 16), new Vector2(-9, 16), new Vector2(-9, 2) }, Color.white);
            return p.ToSprite(Vector2.zero);
        });

        public static Sprite ArrowDown => Cached("arrowdown", () =>
        {
            var p = new Painter(20, 14, 2); p.Poly(new[] { new Vector2(0, 0), new Vector2(20, 0), new Vector2(10, 14) }, Color.white);
            return p.ToSprite(new Vector2(10, 0));
        });

        // ------------------------------------------------------------------ charge

        public static Sprite Charge => overrides && overrides.charge ? overrides.charge : Cached("charge", () =>
        {
            var p = new Painter(40, 56, 2) { origin = new Vector2(20, 38) };
            foreach (var dx in new[] { -9f, 0, 9 })
                p.RoundRectShaded(dx - 5, -16, 10, 32, 4, (x, y) => Color.Lerp(Color.Lerp(C(0xff6b5a), C(0xe8321f), Mathf.Clamp01((x - dx + 5) / 5)), C(0x9c1a0e), Mathf.Clamp01((x - dx) / 5)));
            p.Rect(-15, -3, 30, 7, C(0x2b2b2b));
            var fuse = new List<Vector2>(); for (int i = 0; i <= 8; i++) fuse.Add(Bez(new Vector2(0, -16), new Vector2(8, -28), new Vector2(2, -34), i / 8f));
            p.Line(fuse, 2, C(0xf4e3b5));
            return p.ToSprite(Vector2.zero);
        });

        public static Sprite ChargeIcon => Cached("chargeicon", () =>
        {
            var p = new Painter(32, 36, 2);
            p.RoundRect(1, 1, 9, 34, 3, C(0xe8321f)); p.RoundRect(11, 1, 9, 34, 3, C(0xe8321f)); p.RoundRect(21, 1, 9, 34, 3, C(0xe8321f));
            p.Rect(0, 17, 31, 6, C(0x2b2b2b));
            return p.ToSprite(new Vector2(16, 18));
        });

        // ------------------------------------------------------------------ scenery

        public static Sprite Background => overrides && overrides.background ? overrides.background : Cached("bg", () =>
        {
            const float W = 880, GY = SimWorld.GY, X0 = -80;
            var p = new Painter(W, GY, 0.5f) { origin = new Vector2(-X0, 0) };
            var rnd = new System.Random(7);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var sky = new (float, Color)[] { (0, C(0x1d1540)), (.35f, C(0x4a2b6e)), (.62f, C(0xb6487a)), (.82f, C(0xff8a4c)), (1, C(0xffc46b)) };
            p.RectShaded(X0, 0, W, GY, (x, y) => Painter.Gradient(sky, y / GY));
            for (int i = 0; i < 90; i++) p.Rect(R(X0, X0 + W), R(100, 520), 3, 3, new Color(1, 1, 1, R(.2f, .8f)));
            var sun = new (float, Color)[] { (0, A(255, 240, 190, 1)), (.18f, A(255, 214, 140, .95f)), (.2f, A(255, 170, 90, .5f)), (1, A(255, 120, 80, 0)) };
            p.RectShaded(300, 670, 520, GY - 670, (x, y) => Painter.Gradient(sun, new Vector2(x - 560, y - 930).magnitude / 260));
            foreach (var (x, y, w) in new[] { (60f, 380f, 160f), (420f, 300f, 200f), (250f, 520f, 140f) })
            { p.Ellipse(x, y, w, 16, A(255, 230, 210, .25f)); p.Ellipse(x + w * .4f, y - 12, w * .5f, 14, A(255, 230, 210, .25f)); }
            void City(Color col, bool lit, float h0, float h1)
            {
                float x = X0 - 10;
                while (x < X0 + W)
                {
                    float w = R(50, 110), h = R(h0, h1);
                    p.Rect(x, GY - h, w, h, col);
                    if (rnd.NextDouble() < .3) p.Rect(x + w / 2 - 2, GY - h - 30, 4, 30, col);
                    if (lit)
                        for (float wy = GY - h + 14; wy < GY - 10; wy += 22)
                            for (float wx = x + 8; wx < x + w - 10; wx += 16)
                                if (rnd.NextDouble() < .3) { var wc = new[] { C(0xffd27a), C(0xffe9b0), C(0xffb35c) }[rnd.Next(3)]; wc.a = R(.5f, .95f); p.Rect(wx, wy, 7, 10, wc); }
                    x += w + R(2, 14);
                }
            }
            City(C(0x7a3f74), false, 180, 380);
            City(C(0x3b2450), true, 90, 300);
            var crane = C(0x2a1838);
            p.Line(640, GY, 640, 560, 5, crane); p.Line(660, GY, 660, 560, 5, crane);
            for (float y = GY; y > 570; y -= 40) p.Line(640, y, 660, y - 40, 3, crane);
            p.Line(420, 560, 700, 560, 6, crane); p.Line(470, 560, 470, 680, 2, crane);
            p.Rect(458, 680, 24, 16, crane); p.Rect(672, 548, 30, 26, crane);
            return p.ToSprite(new Vector2(X0, GY));
        });

        public static Sprite Ground => Cached("ground", () =>
        {
            var p = new Painter(880, 500, 0.5f);
            p.LinearRect(0, 0, 880, 500, new Vector2(0, 0), new Vector2(0, 130), C(0x5b4636), C(0x2a1e18));
            var rnd = new System.Random(3);
            for (int i = 0; i < 160; i++) p.Rect((float)rnd.NextDouble() * 880, 10 + (float)rnd.NextDouble() * 480, 3 + (float)rnd.NextDouble() * 6, 2 + (float)rnd.NextDouble() * 2, A(0, 0, 0, .18f));
            return p.ToSprite(new Vector2(80, 0));
        });

        public static Sprite GroundStripe => Cached("gstripe", () =>
        {
            var p = new Painter(56, 18, 2);
            p.Poly(new[] { new Vector2(0, 4), new Vector2(28, 4), new Vector2(40, 16), new Vector2(12, 16) }, C(0xffc62e));
            return p.ToSprite(new Vector2(0, 0), true);
        });

        public static Sprite Dash => Cached("dash", () =>
        {
            var p = new Painter(36, 4, 2); p.Rect(0, 0, 22, 4, Color.white); return p.ToSprite(new Vector2(0, 2), true);
        });

        public static Sprite Stripes => Cached("stripes", () =>
        {
            var p = new Painter(40, 40, 2);
            p.Poly(new[] { new Vector2(0, 0), new Vector2(20, 0), new Vector2(40, 20), new Vector2(40, 40) }, Color.white);
            p.Poly(new[] { new Vector2(0, 20), new Vector2(20, 40), new Vector2(0, 40) }, Color.white);
            return p.ToSprite(new Vector2(20, 20), true);
        });

        /// <summary>Crowd member (white, tint it). Pivot = feet.</summary>
        public static Sprite Person(bool hat, bool cheer) => Cached($"person{hat}{cheer}", () =>
        {
            var p = new Painter(64, 100, 2) { origin = new Vector2(32, 92) };
            if (cheer) { p.Line(-12, -40, -22, -74, 7, Color.white); p.Line(12, -40, 22, -74, 7, Color.white); }
            p.RoundRect(-15, -46, 30, 60, 12, Color.white);
            p.Circle(0, -58, 13, Color.white);
            return p.ToSprite(Vector2.zero);
        });

        public static Sprite HardHat => Cached("hardhat", () =>
        {
            var p = new Painter(40, 20, 2) { origin = new Vector2(20, 16) };
            p.FillSdf(-14, -14, 14, 0, (x, y) => y > 0 ? y : Mathf.Sqrt(x * x + y * y) - 14, (_, __) => C(0xffc62e));
            p.Rect(-17, -1, 34, 4, C(0xffc62e));
            return p.ToSprite(Vector2.zero);
        });
    }
}
