using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Demolition.View
{
    public enum TutKind { Basic, House }

    /// <summary>
    /// The no-words tutorial, ported from the prototype's drawTut:
    ///  Basic (job 1): step 0 shows the goal (red "too high" zone, green "below the line" zone, falling chevrons),
    ///                 step 1 a hand taps the key leg, step 2 the DETONATE button glows with a hand pointing at it.
    ///  House (first job with a PROTECT object): step 0 a ghost tower falls onto the house (red X) and then away from
    ///                 it (green check), step 1 a hand taps the leg on the far side from the house.
    /// Tapping a steel block shows a red no-sign (any time). Seen flags are kept in PlayerPrefs.
    /// </summary>
    public sealed class Tutorial
    {
        public bool Active => kind.HasValue;
        public TutKind? kind;
        public int step;
        float t0;

        readonly Transform root;
        readonly Canvas worldCanvas;
        readonly SpriteRenderer[] dim = new SpriteRenderer[4];
        readonly SpriteRenderer red, stripes, green, line, ring, ring2, hand, markX, markOk, noSign, ghost;
        readonly SpriteRenderer[] chev = new SpriteRenderer[3];
        readonly Transform ghostPivot;
        readonly RectTransform tapHere;
        float ghostW, ghostH;
        SimBlock noBlock; float noLife;

        const int Order = 200;
        const string Pref = "demoTut_";

        public static bool Seen(TutKind k) => PlayerPrefs.GetInt(Pref + k, 0) == 1;
        public static void MarkSeen(TutKind k) { PlayerPrefs.SetInt(Pref + k, 1); PlayerPrefs.Save(); }
        public static void ForgetSeen() { PlayerPrefs.DeleteKey(Pref + TutKind.Basic); PlayerPrefs.DeleteKey(Pref + TutKind.House); }

        public Tutorial(Transform parent, Canvas worldCanvas)
        {
            this.worldCanvas = worldCanvas;
            root = new GameObject("Tutorial").transform; root.SetParent(parent, false);
            for (int i = 0; i < 4; i++) dim[i] = S("dim", Art.White, Order, new Color(.03f, .02f, .07f, .6f));
            red = S("red", Art.White, Order + 1, new Color(1, .23f, .19f, .38f));
            stripes = S("stripes", Art.Stripes, Order + 2, new Color(1, 1, 1, .18f));
            stripes.drawMode = SpriteDrawMode.Tiled;
            green = S("green", Art.White, Order + 1, new Color(.24f, .9f, .51f, .35f));
            line = S("line", Art.White, Order + 3, Materials.Hex(0xffd43c));
            for (int i = 0; i < 3; i++) chev[i] = S("chev", Art.Chevron, Order + 4, Color.white);
            ghostPivot = new GameObject("ghostPivot").transform; ghostPivot.SetParent(root, false);
            ghost = S("ghost", Art.White, Order + 3, Color.white, ghostPivot);
            markX = S("markX", Art.Mark(false), Order + 6, Color.white);
            markOk = S("markOk", Art.Mark(true), Order + 6, Color.white);
            ring = S("ring", Art.RingSprite, Order + 5, Materials.Hex(0xffd43c));
            ring2 = S("ring2", Art.RingSprite, Order + 5, Materials.Hex(0xffd43c));
            hand = S("hand", Art.Hand, Order + 8, Color.white);
            noSign = S("no", Art.NoSign, Order + 7, Color.white);

            tapHere = Ui.Rect("tapHere", worldCanvas.transform, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(96, 40));
            Ui.Image(tapHere, Art.Rounded, Materials.Hex(0xffd43c));
            Ui.Text(Ui.Stretch("t", tapHere), "Tap here", 20, Materials.Hex(0x3a2200));
            HideAll();
        }

        SpriteRenderer S(string n, Sprite s, int order, Color c, Transform parent = null)
        {
            var go = new GameObject(n); go.transform.SetParent(parent ? parent : root, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = order; sr.color = c; return sr;
        }

        void HideAll()
        {
            foreach (Transform c in root) if (c != ghostPivot) c.gameObject.SetActive(false);
            ghostPivot.gameObject.SetActive(false);
            tapHere.gameObject.SetActive(false);
        }

        static void Place(SpriteRenderer sr, float x, float y, float w, float h)
        {
            sr.gameObject.SetActive(true);
            sr.transform.localPosition = SimWorld.ToWorld(x + w / 2, y + h / 2);
            sr.transform.localRotation = Quaternion.identity;
            if (sr.drawMode == SpriteDrawMode.Tiled) { sr.transform.localScale = Vector3.one; sr.size = new Vector2(w / SimWorld.PPU, h / SimWorld.PPU); }
            else sr.transform.localScale = new Vector3(w / 4f, h / 4f, 1);
        }

        static void At(SpriteRenderer sr, float x, float y, float scale = 1, float alpha = 1, float rotDeg = 0)
        {
            sr.gameObject.SetActive(true);
            sr.transform.localPosition = SimWorld.ToWorld(x, y);
            sr.transform.localScale = new Vector3(scale, scale, 1);
            sr.transform.localRotation = Quaternion.Euler(0, 0, rotDeg);
            var c = sr.color; c.a = alpha; sr.color = c;
        }

        public void Start(TutKind k, float now) { kind = k; step = 0; t0 = -1; }   // timer starts on the first drawn frame
        public void Step(int s, float now) { step = s; t0 = now; }
        public void End() { if (kind.HasValue) MarkSeen(kind.Value); kind = null; }
        public void Cancel() { kind = null; noBlock = null; }
        public bool WantsDetonateGlow => kind == TutKind.Basic && step == 2;

        public void ShowNoSign(SimBlock b) { noBlock = b; noLife = .9f; }

        /// <summary>The leg the tutorial points at: the lowest leg on the side away from the first protected object.</summary>
        public static SimBlock KeyBlock(SimWorld sim)
        {
            // gas, glass and wrecking ball jobs: the lowest leg is often wrong, so point at the first charge of the solution
            if (sim.Job.number > 20 && sim.Job.solution.Count > 0) return sim.Find(sim.Job.solution[0]);
            SimBlock best = null; float by = float.MinValue;
            foreach (var b in sim.Blocks) if (b.h > 60 && b.Chargeable) by = Mathf.Max(by, b.PosPx.y);
            var row = new List<SimBlock>();
            foreach (var b in sim.Blocks) if (b.h > 60 && b.Chargeable && b.PosPx.y > by - 5) row.Add(b);
            if (row.Count == 0) return null;
            row.Sort((a, c) => a.PosPx.x.CompareTo(c.PosPx.x));
            best = sim.Protected.Count > 0 && sim.Protected[0].x < SimWorld.W / 2 ? row[row.Count - 1] : row[0];
            return best;
        }

        /// <summary>Draw this frame. Returns the step to advance to automatically (or -1).</summary>
        public void Tick(SimWorld sim, JobView view, float now, float dt, bool planning, bool idleHint, Vector2 detonatePx)
        {
            HideAll();
            if (noBlock != null)
            {
                noLife -= dt;
                if (noLife <= 0 || !noBlock.alive || noBlock.rb == null) noBlock = null;
                else { var p = noBlock.PosPx; At(noSign, p.x + Mathf.Sin(now * 60) * 4 * noLife, p.y, 1, Mathf.Min(1, noLife * 2)); }
            }
            if (idleHint && !Active) IdleHint(sim, now);
            if (Active)
            {
                if (t0 < 0) t0 = now;
                float hitch = Time.unscaledDeltaTime - .1f;   // a long frame (loading) must not skip tutorial steps
                if (hitch > 0) t0 += hitch;
            }
            if (!Active || !planning || sim.Blocks.Count == 0) return;
            float t = now - t0;
            var (x0, x1, top) = view.Bounds();
            float L = sim.Job.line;

            if (kind == TutKind.Basic && step == 0)
            {
                float hx0 = x0 - 24, hx1 = x1 + 24, hy0 = top - 70, hy1 = SimWorld.GY;
                Place(dim[0], -200, -400, SimWorld.W + 400, hy0 + 400);
                Place(dim[1], -200, hy1, SimWorld.W + 400, 800);
                Place(dim[2], -200, hy0, hx0 + 200, hy1 - hy0);
                Place(dim[3], hx1, hy0, SimWorld.W + 200 - hx1, hy1 - hy0);
                Place(red, x0 - 10, top - 60, x1 - x0 + 20, L - top + 60);
                Place(stripes, x0 - 10, top - 60, x1 - x0 + 20, L - top + 60);
                Place(green, x0 - 10, L, x1 - x0 + 20, SimWorld.GY - L);
                Chevrons((x0 + x1) / 2, top + 20, L - 30, t, Color.white);
                Place(line, -100, L - (4 + 2 * Mathf.Sin(t * 8)), SimWorld.W + 200, 8 + 4 * Mathf.Sin(t * 8));
                if (t > 3.4f) Step(1, now);
                return;
            }
            if (kind == TutKind.House && step == 0)
            {
                Place(dim[0], -200, -400, SimWorld.W + 400, 2400);
                dim[0].color = new Color(.03f, .02f, .07f, .35f);
                float c = t % 6; var hb = sim.Protected[0]; float hx = hb.x, hy = SimWorld.GY - hb.hh / 2; int toward = hx > SimWorld.W / 2 ? 1 : -1;
                if (c < 3)
                {
                    Ghost(x0, x1, top, toward, Mathf.Min(1, c / 1.4f));
                    if (c > 1.4f) At(markX, hx, hy - 40, Mathf.Min(1, (c - 1.4f) * 5));
                }
                else
                {
                    Ghost(x0, x1, top, -toward, Mathf.Min(1, (c - 3) / 1.4f));
                    if (c > 4.4f)
                    {
                        float lx = toward > 0 ? Mathf.Max(60, x0 - (SimWorld.GY - top) * .55f) : Mathf.Min(SimWorld.W - 60, x1 + (SimWorld.GY - top) * .55f);
                        At(markOk, lx, SimWorld.GY - 90, Mathf.Min(1, (c - 4.4f) * 5));
                    }
                }
                if (t > 12) Step(1, now);
                return;
            }
            dim[0].color = new Color(.03f, .02f, .07f, .6f);
            if (step == 1) { var k = KeyBlock(sim); if (k != null) TapRing(k.PosPx, t); return; }
            if (kind == TutKind.Basic && step == 2)
            {
                Chevrons(detonatePx.x, SimWorld.H - 150, SimWorld.H - 40, t, Materials.Hex(0xffd43c));
                At(hand, detonatePx.x, detonatePx.y - 40 - Mathf.Sin(t * 6) * 10, 1, 1, 180);
            }
        }

        void Chevrons(float x, float y0, float y1, float t, Color col)
        {
            for (int i = 0; i < 3; i++)
            {
                float f = (t * .9f + i / 3f) % 1, y = y0 + (y1 - y0) * f;
                chev[i].color = new Color(col.r, col.g, col.b, Mathf.Sin(f * Mathf.PI));
                At(chev[i], x, y - 4, 1, Mathf.Sin(f * Mathf.PI));
            }
        }

        void TapRing(Vector2 p, float t)
        {
            float f = (t % 1.1f) / 1.1f;
            At(ring, p.x, p.y, 26 / 58f * 1.1f, 1);
            At(ring2, p.x, p.y, (26 + f * 50) / 58f, 1 - f);
            float ent = Mathf.Min(1, t / .6f), hx = p.x + (1 - ent) * 260, hy = p.y + (1 - ent) * 300;
            bool press = ent >= 1 && f < .18f;
            At(hand, hx + 8, hy + 6, press ? .85f : 1);
        }

        void Ghost(float x0, float x1, float top, int dir, float f)
        {
            float w = x1 - x0, h = SimWorld.GY - top;
            if (Mathf.Abs(w - ghostW) > .5f || Mathf.Abs(h - ghostH) > .5f) { ghost.sprite = Art.DashedRect(w, h, 4, 14, 10, .28f); ghostW = w; ghostH = h; }
            float px = dir > 0 ? x1 : x0, a = dir * Mathf.Min(1.25f, 1.25f * f * f);
            ghostPivot.gameObject.SetActive(true);
            ghost.gameObject.SetActive(true);
            ghostPivot.localPosition = SimWorld.ToWorld(px, SimWorld.GY);
            ghostPivot.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            ghost.transform.localPosition = new Vector3((x0 + w / 2 - px) / SimWorld.PPU, h / 2 / SimWorld.PPU, 0);
        }

        void IdleHint(SimWorld sim, float now)
        {
            SimBlock t = null;
            foreach (var b in sim.Blocks)
            {
                if (b.h <= 60) continue;
                if (t == null || b.PosPx.y > t.PosPx.y || (b.PosPx.y == t.PosPx.y && b.PosPx.x < t.PosPx.x)) t = b;
            }
            if (t == null) return;
            var p = t.PosPx; float r = 28 + 8 * Mathf.Sin(now * 5);
            At(ring, p.x, p.y, r / 58f * 1.2f, 1);
            At(ring2, p.x, p.y, (r + 14) / 58f, .8f);
            tapHere.gameObject.SetActive(true);
            tapHere.anchoredPosition = new Vector2(p.x - 112, SimWorld.GY - (p.y - 4));
        }
    }
}
