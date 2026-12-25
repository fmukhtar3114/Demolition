using System.Collections.Generic;
using UnityEngine;

namespace Demolition.View
{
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

        static Sprite Nine(Painter p)
        {
            var s = Sprite.Create(p.ToTexture(), new Rect(0, 0, p.W, p.H), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
            s.hideFlags = HideFlags.DontSave; return s;
        }

        /// <summary>Button face: white, softly shaded, with a gloss line at the top. Tint it.</summary>
        public static Sprite ButtonFace => Cached("buttonface", () =>
        {
            var p = new Painter(64, 64, 1);
            p.RoundRectShaded(0, 0, 64, 64, 24, (x, y) => { float k = Mathf.Lerp(1, .86f, y / 64); return new Color(k, k, k, 1); });
            p.StrokeRoundRect(3, 3, 58, 58, 21, 2, new Color(1, 1, 1, .5f));
            return Nine(p);
        });

        public static Sprite RoundedEdge => Cached("roundededge", () =>
        {
            var p = new Painter(64, 64, 1); p.StrokeRoundRect(1.5f, 1.5f, 61, 61, 22.5f, 3, Color.white); return Nine(p);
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
            if (b.part == BlockPart.GasTank) return GasTank(b.w, b.h);
            if (b.part == BlockPart.Ball) return WreckingBall(b.w);
            if (b.part == BlockPart.Anchor) return Anchor(b.w, b.h);
            if (b.mat == MaterialKind.Glass && !b.isDebris) return GlassLeg(b.w, b.h);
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

        /// <summary>Red pressure tank with a warning label.</summary>
        static Sprite GasTank(float w, float h)
        {
            var p = new Painter(w + 6, h + 12, 3) { origin = new Vector2(w / 2 + 3, h / 2 + 10) };
            Color dark = C(0x4a0d10), hi = Materials.Light(MaterialKind.Gas), lo = Materials.Dark(MaterialKind.Gas);
            p.RoundRect(-7, -h / 2 - 9, 14, 12, 3, C(0x3c4452)); p.RoundRect(-12, -h / 2 - 8, 24, 5, 2, C(0xc8d0dc));
            p.RoundRect(-w / 2, -h / 2, w, h, 12, dark);
            p.RoundRectShaded(-w / 2 + 2, -h / 2 + 2, w - 4, h - 4, 10, (x, y) => Color.Lerp(hi, lo, Mathf.Clamp01((x + w / 2) / w * 1.1f)));
            p.RoundRect(-w / 2 + 7, -h / 2 + 8, 5, h - 18, 2.5f, A(255, 255, 255, .45f));
            foreach (var y in new[] { -h / 2 + 12, h / 2 - 15 }) p.Rect(-w / 2 + 2, y, w - 4, 3, A(60, 5, 8, .55f));
            p.Poly(new[] { new Vector2(0, -15), new Vector2(16, 13), new Vector2(-16, 13) }, C(0x2a1a08));
            p.Poly(new[] { new Vector2(0, -10.5f), new Vector2(12, 10.5f), new Vector2(-12, 10.5f) }, C(0xffd43c));
            p.Poly(new[] { new Vector2(0, -6), new Vector2(5, 3), new Vector2(3, 8), new Vector2(-3, 8), new Vector2(-5, 3) }, C(0xe0361c));
            return p.ToSprite(Vector2.zero);
        }

        static Sprite GlassLeg(float w, float h)
        {
            var p = new Painter(w, h, 2) { origin = new Vector2(w / 2, h / 2) };
            p.LinearRect(-w / 2, -h / 2, w, h, new Vector2(-w / 2, 0), new Vector2(w / 2, 0), Materials.Light(MaterialKind.Glass), Materials.Dark(MaterialKind.Glass));
            p.Rect(-w / 2 + 3, -h / 2 + 3, w - 6, h - 6, A(150, 226, 246, .55f));
            for (int i = 0; i < 2; i++)
            {
                float y = -h / 2 + 10 + i * h * .46f;
                p.Poly(new[] { new Vector2(-w / 2 + 3, y + 20), new Vector2(w / 2 - 3, y), new Vector2(w / 2 - 3, y + 9), new Vector2(-w / 2 + 3, y + 29) }, A(255, 255, 255, .8f));
            }
            p.StrokeRoundRect(-w / 2 + 1, -h / 2 + 1, w - 2, h - 2, 2, 2, C(0x2f93b8));
            p.Rect(-w / 2, -h / 2, w, 4, C(0x3e6f86)); p.Rect(-w / 2, h / 2 - 4, w, 4, C(0x3e6f86));
            return p.ToSprite(Vector2.zero);
        }

        static Sprite WreckingBall(float d)
        {
            float r = d / 2; var p = new Painter(d + 4, d + 4, 2) { origin = new Vector2(r + 2, r + 2) };
            p.Circle(0, 0, r, C(0x14161c));
            p.FillSdf(-r, -r, r, r, (x, y) => Mathf.Sqrt(x * x + y * y) - (r - 2), (x, y) =>
                Color.Lerp(C(0x8d97a8), C(0x23262e), Mathf.Clamp01(new Vector2(x + r * .35f, y + r * .4f).magnitude / (r * 1.25f))));
            p.Ellipse(-r * .34f, -r * .42f, r * .22f, r * .14f, A(255, 255, 255, .55f));
            p.Ring(0, 0, r * .62f, 2, A(0, 0, 0, .25f));
            return p.ToSprite(Vector2.zero);
        }

        /// <summary>Concrete block with a steel ring that holds the wrecking ball back.</summary>
        static Sprite Anchor(float w, float h)
        {
            var p = new Painter(w, h + 14, 2) { origin = new Vector2(w / 2, h / 2 + 14) };
            p.Ring(0, -h / 2 - 3, 8, 5, C(0xc8d0dc));
            p.LinearRect(-w / 2, -h / 2, w, h, new Vector2(0, -h / 2), new Vector2(0, h / 2), Materials.Light(MaterialKind.Concrete), Materials.Dark(MaterialKind.Concrete));
            for (int i = 0; i < 4; i++) { float x = -w / 2 + i * w / 4; p.Poly(new[] { new Vector2(x, h / 2 - 6), new Vector2(x + w / 8, h / 2 - 6), new Vector2(x + w / 4, h / 2 - 20), new Vector2(x + w / 8, h / 2 - 20) }, C(0xffc62e)); }
            p.StrokeRoundRect(-w / 2 + 1, -h / 2 + 1, w - 2, h - 2, 2, 2, C(0x5c5346));
            return p.ToSprite(Vector2.zero);
        }

        /// <summary>Crane mast and arm behind the job; the pivot is the hook. dir = side the mast stands on (+1 right).</summary>
        public static Sprite Crane(float hookY, float reach, int dir) => Cached($"crane{hookY:0}_{reach:0}_{dir}", () =>
        {
            float H = SimWorld.GY - hookY, W = reach + 120;
            var p = new Painter(W, H + 70, 1.5f) { origin = new Vector2(dir > 0 ? 40 : reach + 80, 60) };
            Color y0 = C(0xe39a1c), y1 = C(0xa8660c); float m = dir * reach;
            void Truss(float ax, float ay, float bx, float by, float wide, float step)
            {
                var a = new Vector2(ax, ay); var d = new Vector2(bx - ax, by - ay); float len = d.magnitude; d /= len; var n = new Vector2(-d.y, d.x) * wide / 2;
                for (float s = 0; s < len; s += step)
                {
                    var q = a + d * s; var e = a + d * Mathf.Min(len, s + step);
                    p.Line(q.x - n.x, q.y - n.y, e.x + n.x, e.y + n.y, 2.5f, y1); p.Line(q.x + n.x, q.y + n.y, e.x - n.x, e.y - n.y, 2.5f, y1);
                }
                p.Line(ax - n.x, ay - n.y, bx - n.x, by - n.y, 5, y0); p.Line(ax + n.x, ay + n.y, bx + n.x, by + n.y, 5, y0);
            }
            Truss(m, H, m, -14, 30, 34);
            Truss(m + dir * 34, -14, -dir * 24, -14, 22, 30);
            p.Line(m, -56, 0, -24, 3, y1); p.Line(m, -56, m, -20, 6, y0);
            p.RoundRect(m - 24, -8, 48, 40, 5, C(0x2c3448)); p.RoundRect(m - 18, -2, 36, 20, 3, C(0x9fd4ee));
            p.Circle(0, 0, 9, C(0x2c3448)); p.Circle(0, 0, 4, C(0xc8d0dc));
            return p.ToSprite(Vector2.zero);
        });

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
                p.LinearRect(0, 0, w, 12, new Vector2(0, 0), new Vector2(0, 12), A(0, 0, 0, .35f), A(0, 0, 0, 0));
                if (f.y > SimWorld.GY - 90 && w > 50)
                {
                    p.Rect(w / 2 - 24, 20, 48, h - 20, C(0x2b3448)); p.Rect(w / 2 - 20, 25, 18, h - 25, C(0xffdf9c)); p.Rect(w / 2 + 2, 25, 18, h - 25, C(0xffdf9c));
                    p.Rect(w / 2 - 6, 54, 3, 12, C(0x2b3448)); p.Rect(w / 2 + 3, 54, 3, 12, C(0x2b3448));
                    p.Poly(new[] { new Vector2(w / 2 - 30, 8), new Vector2(w / 2 + 30, 8), new Vector2(w / 2 + 36, 22), new Vector2(w / 2 - 36, 22) }, C(0xe05a3a));
                    for (int k = -2; k <= 1; k++) if (k % 2 == 0) p.Rect(w / 2 + k * 15, 8, 15, 14, C(0xfff1dc));
                }
                else if (Mathf.RoundToInt(f.y / 108) % 2 == 0)
                {
                    p.Rect(3, h - 32, w - 6, 3, C(0xe6ebf2));
                    for (float bx = 5; bx < w - 4; bx += 8) p.Rect(bx, h - 30, 2, 22, C(0xc9d2de));
                }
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
                    var p = new Painter(w + 12, 76, 2) { origin = new Vector2(6, 24) };
                    var ink = C(0x3a1512); var red = C(0xe8473a);
                    p.RoundRect(-3, 9, w + 6, 28, 11, ink); p.RoundRect(13, -11, w - 30, 30, 12, ink);
                    p.RoundRectShaded(16, -8, w - 36, 28, 10, (x, y) => Color.Lerp(C(0xff7a63), red, Mathf.Clamp01((y + 8) / 16)));
                    p.RoundRectShaded(0, 12, w, 22, 9, (x, y) => Color.Lerp(C(0xff6450), C(0xb92a20), Mathf.Clamp01((y - 12) / 22)));
                    p.RoundRect(22, -3, w / 2 - 26, 15, 4, C(0xbfe6ff)); p.RoundRect(w / 2, -3, w / 2 - 27, 15, 4, C(0xbfe6ff));
                    p.Poly(new[] { new Vector2(27, 12), new Vector2(33, -3), new Vector2(38, -3), new Vector2(32, 12) }, A(255, 255, 255, .6f));
                    p.RoundRect(w - 8, 17, 7, 8, 3, C(0xffe9a0)); p.RoundRect(1, 17, 5, 8, 2, C(0x7a1410)); p.Rect(w / 2 - 4, 19, 9, 2, A(0, 0, 0, .35f));
                    foreach (var wx in new[] { 18f, w - 18 }) { p.Circle(wx, 31, 11, C(0x17171c)); p.Circle(wx, 31, 5, C(0xb9bec8)); p.Circle(wx, 31, 2, C(0x55585f)); }
                    return p.ToSprite(new Vector2(w / 2, 40));
                }
                else
                {
                    var p = new Painter(w + 40, 190, 2) { origin = new Vector2(20, 66) };
                    var ink = C(0x4a2a22);
                    p.Rect(w * .65f - 2, -60, 17, 36, ink); p.Rect(w * .65f, -58, 13, 34, C(0xa35a48)); p.Rect(w * .65f - 4, -62, 21, 6, ink);
                    p.Rect(-3, 0, w + 6, 120, ink);
                    p.LinearRect(0, 0, w, 120, new Vector2(0, 0), new Vector2(w, 0), C(0xfff4e0), C(0xf0d6b4));
                    p.Rect(0, 4, w, 9, A(70, 30, 20, .22f)); p.Rect(0, 108, w, 12, C(0xb9a08a));
                    p.Poly(new[] { new Vector2(-19, 7), new Vector2(w / 2, -63), new Vector2(w + 19, 7) }, ink);
                    p.Poly(new[] { new Vector2(-12, 3), new Vector2(w / 2, -57), new Vector2(w + 12, 3) }, C(0xd2583e));
                    for (int k = 1; k < 5; k++) { float yy = 3 - k * 12, half = (w / 2 + 12) * (yy + 57) / 60; p.Rect(w / 2 - half + 3, yy, half * 2 - 6, 2, A(90, 25, 15, .35f)); }
                    p.Circle(w / 2, -24, 9, ink); p.Circle(w / 2, -24, 6.5f, C(0xffd98a));
                    foreach (var wx in new[] { w / 2 - w * .32f, w / 2 + w * .06f })
                    {
                        float ww = w * .26f; p.Rect(wx - 2, 20, ww + 4, 30, ink); p.LinearRect(wx, 22, ww, 26, new Vector2(0, 22), new Vector2(0, 48), C(0xffe9ae), C(0xffc259));
                        p.Rect(wx + ww / 2 - 1, 22, 2, 26, ink); p.Rect(wx - 4, 50, ww + 8, 5, C(0x5f9a4c));
                    }
                    p.RoundRect(w / 2 - 14, 64, 28, 60, 8, ink); p.RoundRect(w / 2 - 11, 67, 22, 60, 6, C(0x2f8f83)); p.Circle(w / 2 + 6, 96, 2, C(0xffd98a));
                    foreach (var (bx, br) in new[] { (-3f, 11f), (w * .17f, 8f), (w + 3, 11f) }) p.Circle(bx, 113, br, C(0x4b8a40));
                    p.Rect(-20, 120, w + 40, 10, Color.clear);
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

        /// <summary>One look per district of five jobs.</summary>
        public sealed class Theme
        {
            public string name; public (float, Color)[] sky; public Color far, near, sun, cloud; public Vector2 sunAt; public float stars, lit;
            public Color Top => sky[0].Item2;
        }

        public static readonly Theme[] Themes =
        {
            new Theme { name = "SUNSET ROW", sky = new[] { (0f, C(0x1d1540)), (.35f, C(0x4a2b6e)), (.62f, C(0xb6487a)), (.82f, C(0xff8a4c)), (1f, C(0xffc46b)) },
                far = C(0x7a3f74), near = C(0x3b2450), sun = C(0xffd68c), cloud = A(255, 230, 210, .25f), sunAt = new Vector2(560, 930), stars = 1, lit = .3f },
            new Theme { name = "BRIGHT SIDE", sky = new[] { (0f, C(0x1f6fb8)), (.45f, C(0x4fa9e0)), (.8f, C(0xa9dcf2)), (1f, C(0xf6f1d8)) },
                far = C(0x86b4cf), near = C(0x4d7c9e), sun = C(0xfff6cf), cloud = A(255, 255, 255, .75f), sunAt = new Vector2(150, 330), stars = 0, lit = .12f },
            new Theme { name = "NIGHT SHIFT", sky = new[] { (0f, C(0x070b22)), (.5f, C(0x14234d)), (.85f, C(0x2d4a7d)), (1f, C(0x4f6fa0)) },
                far = C(0x233a66), near = C(0x101b38), sun = C(0xf1f4ff), cloud = A(150, 175, 220, .16f), sunAt = new Vector2(580, 300), stars = 1.6f, lit = .45f },
            new Theme { name = "GOLDEN HARBOR", sky = new[] { (0f, C(0x14494f)), (.4f, C(0x3b8a83)), (.72f, C(0xe9b872)), (1f, C(0xffe3a3)) },
                far = C(0x7f9a80), near = C(0x2c5a5c), sun = C(0xfff0c0), cloud = A(255, 240, 215, .4f), sunAt = new Vector2(170, 880), stars = .15f, lit = .25f },
            new Theme { name = "GAS WORKS", sky = new[] { (0f, C(0x2b1a1e)), (.4f, C(0x6e2f2a)), (.72f, C(0xd9662f)), (1f, C(0xffc15a)) },
                far = C(0x8a4632), near = C(0x3a1f22), sun = C(0xffe2a0), cloud = A(70, 45, 45, .4f), sunAt = new Vector2(150, 860), stars = 0, lit = .4f },
            new Theme { name = "GLASS QUARTER", sky = new[] { (0f, C(0x3f4fa8)), (.42f, C(0x8f86d8)), (.75f, C(0xf2b3cf)), (1f, C(0xffe6dc)) },
                far = C(0xa9a3d6), near = C(0x5f64a6), sun = C(0xffffff), cloud = A(255, 255, 255, .5f), sunAt = new Vector2(560, 380), stars = .2f, lit = .3f },
            new Theme { name = "CRANE YARD", sky = new[] { (0f, C(0x0f2a30)), (.45f, C(0x27616a)), (.8f, C(0x8fc0a4)), (1f, C(0xf3e7b0)) },
                far = C(0x5d8f88), near = C(0x1d454c), sun = C(0xfdf6cf), cloud = A(225, 245, 235, .35f), sunAt = new Vector2(180, 420), stars = .1f, lit = .2f },
        };

        public static Theme ThemeFor(int level) => Themes[level / 5 % Themes.Length];

        public static Sprite Background(int level) => overrides && overrides.background ? overrides.background : Cached("bg" + level / 5 % Themes.Length, () =>
        {
            const float W = 880, GY = SimWorld.GY, X0 = -80;
            var th = ThemeFor(level);
            var p = new Painter(W, GY, 1) { origin = new Vector2(-X0, 0) };
            var rnd = new System.Random(7 + level / 5 % Themes.Length * 31);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            p.RectShaded(X0, 0, W, GY, (x, y) => Painter.Gradient(th.sky, y / GY));
            for (int i = 0; i < 90 * th.stars; i++) p.Circle(R(X0, X0 + W), R(30, 560), R(.8f, 2.2f), new Color(1, 1, 1, R(.2f, .8f)));
            var halo = th.sun; halo.a = .5f; var none = th.sun; none.a = 0;
            p.Radial(th.sunAt.x, th.sunAt.y, 240, (0, halo), (1, none));
            p.Circle(th.sunAt.x, th.sunAt.y, 48, th.sun);
            foreach (var (x, y, w) in new[] { (60f, 400f, 150f), (440f, 215f, 190f), (250f, 560f, 130f) })
            {
                p.RoundRect(x - w * .7f, y - 9, w * 1.4f, 22, 11, th.cloud); p.RoundRect(x - w * .35f, y - 29, w * .8f, 26, 13, th.cloud);
            }
            void City(Color col, bool lit, float h0, float h1)
            {
                var edge = Color.Lerp(col, Color.white, .12f);
                float x = X0 - 10;
                while (x < X0 + W)
                {
                    float w = R(50, 110), h = R(h0, h1); double kind = rnd.NextDouble();
                    p.LinearRect(x, GY - h, w, h, new Vector2(0, GY - h), new Vector2(0, GY), col, Color.Lerp(col, th.sky[th.sky.Length - 1].Item2, lit ? .12f : .35f));
                    p.Rect(x, GY - h, w, 3, edge);
                    if (kind < .25) p.Rect(x + w / 2 - 2, GY - h - 30, 4, 30, col);
                    else if (kind < .45) p.Rect(x + w * .2f, GY - h - 14, w * .6f, 14, col);
                    else if (kind < .55) p.Poly(new[] { new Vector2(x, GY - h), new Vector2(x + w / 2, GY - h - 26), new Vector2(x + w, GY - h) }, col);
                    if (lit)
                        for (float wy = GY - h + 14; wy < GY - 10; wy += 22)
                            for (float wx = x + 8; wx < x + w - 10; wx += 16)
                            {
                                bool on = rnd.NextDouble() < th.lit;
                                var wc = on ? new[] { C(0xffd27a), C(0xffe9b0), C(0xffb35c) }[rnd.Next(3)] : edge; wc.a = on ? R(.5f, .95f) : .5f;
                                p.Rect(wx, wy, 7, 10, wc);
                            }
                    x += w + R(2, 14);
                }
            }
            City(th.far, false, 180, 380);
            City(th.near, true, 90, 300);
            var crane = Color.Lerp(th.near, Color.black, .25f);
            p.Line(640, GY, 640, 560, 5, crane); p.Line(660, GY, 660, 560, 5, crane);
            for (float y = GY; y > 570; y -= 40) p.Line(640, y, 660, y - 40, 3, crane);
            p.Line(420, 560, 700, 560, 6, crane); p.Line(650, 528, 440, 558, 2, crane); p.Line(650, 528, 698, 556, 2, crane); p.Line(650, 528, 650, 560, 5, crane);
            p.Line(470, 560, 470, 680, 2, crane); p.Rect(458, 680, 24, 16, crane); p.Rect(672, 548, 30, 26, crane);
            return p.ToSprite(new Vector2(X0, GY));
        });

        public static Sprite Ground => Cached("ground", () =>
        {
            var p = new Painter(880, 500, 1);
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

        public const int CrowdLooks = 8;

        /// <summary>Crowd member seen from behind the fence, in full colour. Pivot = feet.</summary>
        public static Sprite Person(int look, bool cheer) => overrides && overrides.crowdPerson ? overrides.crowdPerson : Cached($"person{look}{cheer}", () =>
        {
            var skin = new[] { C(0xf2c29b), C(0xc98a5e), C(0x8a5638), C(0xe0a878) }[look % 4];
            var shirt = new[] { C(0x3f7fd0), C(0xe06a3c), C(0x4fae6a), C(0x9a5cc4), C(0xd84a62), C(0x2fa3a3), C(0xe9a93a), C(0x5a6fd8) }[look % 8];
            var hair = new[] { C(0x2b1a14), C(0x5a3420), C(0x17171d), C(0x8a5a2a) }[(look + look / 4) % 4];
            bool worker = look % 2 == 0;
            if (worker) shirt = C(0xff8a2b);
            var ink = C(0x1a1226);
            var p = new Painter(72, 104, 2) { origin = new Vector2(36, 96) };
            void Arm(float sx)
            {
                var pts = cheer ? new[] { new Vector2(sx * 12, -36), new Vector2(sx * 21, -54), new Vector2(sx * 20, -74) } : new[] { new Vector2(sx * 14, -36), new Vector2(sx * 18, -14) };
                p.Line(pts, 12, ink); p.Line(pts, 8, shirt); var h = pts[pts.Length - 1]; p.Circle(h.x, h.y, 5.5f, ink); p.Circle(h.x, h.y, 4, skin);
            }
            Arm(-1); Arm(1);
            p.RoundRect(-17, -47, 34, 62, 12, ink); p.RoundRect(-15, -45, 30, 60, 10, shirt);
            if (worker) { p.Rect(-15, -26, 30, 5, C(0xf6f3c0)); p.Rect(-10, -44, 4, 20, C(0xf6f3c0)); p.Rect(6, -44, 4, 20, C(0xf6f3c0)); }
            p.Circle(0, -58, 15, ink); p.Circle(0, -58, 13, skin);
            p.Circle(-5, -57, 1.8f, ink); p.Circle(5, -57, 1.8f, ink);
            if (cheer) p.Ellipse(0, -50, 4, 3.5f, C(0x7a2430)); else p.Line(-3, -50, 3, -50, 1.8f, ink);
            if (worker)
            {
                p.FillSdf(-17, -78, 17, -62, (x, y) => y > -62 ? y + 62 : Mathf.Sqrt(x * x + (y + 62) * (y + 62)) - 16, (_, __) => ink);
                p.FillSdf(-15, -76, 15, -63, (x, y) => y > -63 ? y + 63 : Mathf.Sqrt(x * x + (y + 62) * (y + 62)) - 14, (x, y) => C(0xffc62e));
                p.RoundRect(-20, -66, 40, 7, 3, ink); p.RoundRect(-18, -65, 36, 5, 2, C(0xffd95e)); p.Rect(-3, -76, 6, 11, C(0xffe28a));
            }
            else p.FillSdf(-14, -73, 14, -60, (x, y) => y > -61 ? y + 61 : Mathf.Sqrt(x * x + (y + 58) * (y + 58)) - 14, (_, __) => hair);
            return p.ToSprite(Vector2.zero);
        });
    }
}
