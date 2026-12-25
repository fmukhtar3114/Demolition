using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Demolition.View
{
    /// <summary>
    /// Draws one SimWorld: blocks (interpolated between physics steps), facades, protected houses/cars with PROTECT
    /// badges, the target line, charges. Purely visual: it reads the sim and never changes it.
    /// </summary>
    public sealed class JobView
    {
        public readonly SimWorld sim;
        public readonly Transform root;
        readonly Dictionary<SimBlock, SpriteRenderer> blockSr = new Dictionary<SimBlock, SpriteRenderer>();
        readonly List<(FacadeSpec f, SpriteRenderer sr, float t)> facades = new List<(FacadeSpec, SpriteRenderer, float)>();
        readonly List<ProtView> prot = new List<ProtView>();
        readonly List<SpriteRenderer> dashes = new List<SpriteRenderer>();
        readonly Dictionary<SimBlock, (SpriteRenderer body, SpriteRenderer glow)> chargeSr = new Dictionary<SimBlock, (SpriteRenderer, SpriteRenderer)>();
        readonly List<(SimWorld.Crane c, SpriteRenderer cable, SpriteRenderer tie)> cranes = new List<(SimWorld.Crane, SpriteRenderer, SpriteRenderer)>();
        RectTransform lineLabel; Text lineLabelText;
        readonly Canvas worldCanvas;
        readonly Fx fx; readonly Sfx sfx;

        sealed class ProtView
        {
            public ProtectedObject o;
            public SpriteRenderer zone, border, hazard, body, shieldFill, shieldLine, icon, arrow, cross;
            public Image pill; public Text label;
            public Transform badge;
        }

        public JobView(SimWorld sim, Transform parent, Canvas worldCanvas, Fx fx, Sfx sfx)
        {
            this.sim = sim; this.worldCanvas = worldCanvas; this.fx = fx; this.sfx = sfx;
            root = new GameObject("JobView").transform;
            root.SetParent(parent, false);

            for (int i = 0; i < 26; i++) dashes.Add(Sprite("dash", Art.Dash, -40, new Color(1, .83f, .24f, .95f)));
            BuildLineLabel();

            foreach (var o in sim.Protected) prot.Add(BuildProt(o));

            foreach (var f in sim.Facades)
            {
                var lit = new bool[12]; for (int i = 0; i < 12; i++) lit[i] = Random.value < .45f;
                var sr = Sprite("facade", Art.Facade(f, lit), f.roof ? 9 : 10, Color.white);
                sr.transform.localPosition = SimWorld.ToWorld(f.x, f.y);
                facades.Add((f, sr, float.PositiveInfinity));
            }
            foreach (var b in sim.Blocks) AddBlock(b);
            foreach (var c in sim.Cranes)
            {
                int dir = c.hookPx.x < c.spec.ballX ? -1 : 1;     // the mast stands on the far side from the waiting ball
                float mast = dir > 0 ? SimWorld.W - 40 : 40;
                var arm = Sprite("crane", Art.Crane(c.hookPx.y, Mathf.Abs(mast - c.hookPx.x), dir), -30, Color.white);
                arm.transform.localPosition = SimWorld.ToWorld(c.hookPx.x, c.hookPx.y);
                cranes.Add((c, Sprite("cable", Art.White, 28, Materials.Hex(0x23262e)), Sprite("tie", Art.White, 28, Materials.Hex(0xffc62e))));
            }
            sim.BlockRemoved += b => { if (blockSr.TryGetValue(b, out var sr)) { Object.Destroy(sr.gameObject); blockSr.Remove(b); } };
            sim.DebrisSpawned += AddBlock;
            sim.DebrisRemoved += b => { if (blockSr.TryGetValue(b, out var sr)) { Object.Destroy(sr.gameObject); blockSr.Remove(b); } };
            sim.Blasted += OnBlast;
            sim.Shattered += b => { fx.GlassBurst(b.PosPx, b.h); sfx.Glass(); };
            Sync(1);
        }

        SpriteRenderer Sprite(string n, Sprite s, int order, Color c, Transform parent = null)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent ? parent : root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order; sr.color = c;
            return sr;
        }

        void AddBlock(SimBlock b)
        {
            var sr = Sprite(b.isDebris ? "debris" : "block", Art.Block(b), b.isDebris ? 25 : 30, Color.white);
            blockSr[b] = sr;
            sr.transform.localPosition = b.rb.position;
            sr.transform.localRotation = Quaternion.Euler(0, 0, b.rb.rotation);
        }

        // ------------------------------------------------------------------ protected objects

        ProtView BuildProt(ProtectedObject o)
        {
            var v = new ProtView { o = o };
            float x = o.x - o.w / 2, y = SimWorld.GY - o.hh, zx = x - 18, zw = o.w + 36, zh = SimWorld.GY - y + 40;
            v.zone = Sprite("zone", Art.White, -20, Color.white);
            v.zone.transform.localPosition = SimWorld.ToWorld(zx + zw / 2, y - 40 + zh / 2);
            v.zone.transform.localScale = new Vector3(zw / 4f, zh / 4f, 1);
            v.border = Sprite("zoneBorder", Art.DashedRect(zw, zh), -19, Color.white);
            v.border.transform.localPosition = v.zone.transform.localPosition;
            v.hazard = Sprite("hazard", Art.White, -18, Color.white);
            v.hazard.transform.localPosition = SimWorld.ToWorld(zx + zw / 2, SimWorld.GY + 11);
            v.hazard.transform.localScale = new Vector3(zw / 4f, 22 / 4f, 1);
            var hs = Sprite("hazStripes", Art.HazardStripes(zw), -17, Color.white);
            hs.transform.localPosition = SimWorld.ToWorld(zx, SimWorld.GY);
            var shadow = Sprite("shadow", Art.Disc, -16, new Color(0, 0, 0, .25f));
            shadow.transform.localPosition = SimWorld.ToWorld(o.x, SimWorld.GY);
            shadow.transform.localScale = new Vector3(o.w * 1.4f / 64f, 16 / 64f, 1);
            v.body = Sprite(o.isCar ? "car" : "house", Art.Protected(o), -15, Color.white);
            v.body.transform.localPosition = SimWorld.ToWorld(o.x, SimWorld.GY);

            v.badge = new GameObject("badge").transform; v.badge.SetParent(root, false);
            v.shieldFill = Sprite("shield", Art.Shield(false), 80, Color.white, v.badge);
            v.shieldLine = Sprite("shieldLine", Art.Shield(true), 81, Color.white, v.badge);
            v.icon = Sprite("icon", Art.HouseIcon, 82, Color.white, v.badge);
            v.icon.transform.localPosition = new Vector3(0, -.02f, 0);
            v.cross = Sprite("cross", Art.Mark(false), 82, Color.white, v.badge);
            v.cross.transform.localScale = new Vector3(.5f, .5f, 1);
            var arrow = Sprite("arrow", Art.ArrowDown, 79, Color.white, v.badge);
            v.arrow = arrow;

            // badge label lives in the world canvas so it stays crisp
            var pill = Ui.Rect("protect", worldCanvas.transform, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(124, 32));
            v.pill = Ui.Image(pill, Art.Rounded, Color.white);
            var outline = pill.gameObject.AddComponent<Outline>(); outline.effectColor = Color.white; outline.effectDistance = new Vector2(2.5f, -2.5f);
            v.label = Ui.Text(Ui.Stretch("t", pill), "PROTECT", 22, Color.white);
            return v;
        }

        void TickProt(float now)
        {
            float pu = .5f + .5f * Mathf.Sin(now * 4), bob = Mathf.Sin(now * 5) * 8;
            foreach (var v in prot)
            {
                var o = v.o; bool hit = o.hit, sc = !hit && o.scratched;
                Color G = hit ? new Color(1, .27f, .24f) : sc ? new Color(1, .67f, .16f) : new Color(.24f, .9f, .51f);
                Color B = hit ? Materials.Hex(0xff3b30) : sc ? Materials.Hex(0xf08a18) : Materials.Hex(0x1fb866);
                v.zone.color = new Color(G.r, G.g, G.b, .18f + .12f * pu);
                v.border.color = new Color(G.r, G.g, G.b, .55f + .45f * pu);
                v.hazard.color = new Color(G.r, G.g, G.b, .85f);
                v.body.color = hit ? new Color(1, .55f, .5f) : Color.white;
                float bx = Mathf.Clamp(o.x, 70, SimWorld.W - 70), y = SimWorld.GY - o.hh;
                float by = (o.isCar ? y - 110 : y - 150) + bob;
                v.badge.localPosition = SimWorld.ToWorld(bx, by);
                v.shieldFill.color = B;
                v.icon.gameObject.SetActive(!hit); v.cross.gameObject.SetActive(hit);
                v.arrow.gameObject.SetActive(!hit);
                v.arrow.transform.position = (Vector3)SimWorld.ToWorld(o.x, by + 84 + bob * .5f) + root.position;
                ((RectTransform)v.pill.transform).anchoredPosition = new Vector2(bx, SimWorld.GY - (by + 58));
                v.pill.color = B;
                v.label.text = hit ? "HIT!" : sc ? "SCRATCHED" : "PROTECT";
            }
        }

        // ------------------------------------------------------------------ target line

        void BuildLineLabel()
        {
            lineLabel = Ui.Rect("lineLabel", worldCanvas.transform, Vector2.zero, new Vector2(0, .5f), Vector2.zero, new Vector2(236, 30));
            var img = Ui.Image(lineLabel, Art.Rounded, Materials.Hex(0xffd43c));
            var o = lineLabel.gameObject.AddComponent<Outline>(); o.effectColor = Materials.Hex(0x3a2200); o.effectDistance = new Vector2(1.5f, -1.5f);
            lineLabelText = Ui.Text(Ui.Stretch("t", lineLabel), "", 17, Materials.Hex(0x3a2200));
        }

        public void ShowLine(bool on) { foreach (var d in dashes) d.enabled = on; lineLabel.gameObject.SetActive(on); }

        void TickLine(float now, bool planning)
        {
            float line = sim.Job.line;
            float off = (now * 30) % 36;
            for (int i = 0; i < dashes.Count; i++)
            {
                var t = dashes[i].transform;
                t.localPosition = SimWorld.ToWorld(-80 + i * 36 + off, line);
            }
            // place the label where it does not cover the building or a PROTECT badge
            var obs = new List<Vector2>();
            if (planning && sim.Blocks.Count > 0)
            {
                float x0 = float.MaxValue, x1 = float.MinValue;
                foreach (var b in sim.Blocks) { var p = b.PosPx; x0 = Mathf.Min(x0, p.x - b.w / 2); x1 = Mathf.Max(x1, p.x + b.w / 2); }
                obs.Add(new Vector2(x0 - 12, x1 + 12));
            }
            foreach (var o in sim.Protected) { float bx = Mathf.Clamp(o.x, 70, SimWorld.W - 70); obs.Add(new Vector2(bx - 64, bx + 64)); }
            bool Fits(float x, float w) { foreach (var ob in obs) if (x < ob.y && x + w > ob.x) return false; return true; }
            float lw = 236, lx = -1; string txt = "↓  Bring it below this line";
            foreach (var w in new[] { 236f, 104f })
            {
                for (float x = 8; x <= SimWorld.W - w - 8; x += 4) if (Fits(x, w)) { lx = x; break; }
                if (lx >= 0) { lw = w; if (w < 200) txt = "↓  Target"; break; }
            }
            if (lx < 0) { lx = 8; lw = 104; txt = "↓  Target"; }
            lineLabel.sizeDelta = new Vector2(lw, 30);
            lineLabel.anchoredPosition = new Vector2(lx, SimWorld.GY - (line - 25));
            lineLabelText.text = txt;
        }

        // ------------------------------------------------------------------ charges

        public void SetCharges(IList<SimBlock> charges)
        {
            var keep = new HashSet<SimBlock>(charges);
            var drop = new List<SimBlock>();
            foreach (var k in chargeSr.Keys) if (!keep.Contains(k)) drop.Add(k);
            foreach (var k in drop) { Object.Destroy(chargeSr[k].body.gameObject); Object.Destroy(chargeSr[k].glow.gameObject); chargeSr.Remove(k); }
            foreach (var c in charges)
                if (!chargeSr.ContainsKey(c))
                    chargeSr[c] = (Sprite("charge", Art.Charge, 50, Color.white), Sprite("chargeGlow", Art.Glow, 49, Color.white));
        }

        void TickCharges(float now, bool fast)
        {
            bool on = Mathf.Sin(now * (fast ? 40 : 8)) > 0;
            foreach (var kv in chargeSr)
            {
                var p = blockSr.TryGetValue(kv.Key, out var sr) ? (Vector2)sr.transform.localPosition : kv.Key.rb.position;
                kv.Value.body.transform.localPosition = p;
                kv.Value.glow.transform.localPosition = p;
                kv.Value.glow.transform.localScale = new Vector3(80 / 128f, 80 / 128f, 1);
                kv.Value.glow.enabled = on;
            }
        }

        // ------------------------------------------------------------------ blasts and facades

        void OnBlast(BlastInfo b)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < facades.Count; i++)
            {
                var (f, sr, t) = facades[i];
                if (sr == null) continue;
                float d = new Vector2(f.x + f.w / 2 - b.px.x, f.y - b.px.y).magnitude;
                facades[i] = (f, sr, Mathf.Min(t, now + d / 1400f));
            }
        }

        public void RemoveSpentCharges()
        {
            var drop = new List<SimBlock>();
            foreach (var k in chargeSr.Keys) if (!k.alive) drop.Add(k);
            foreach (var k in drop) { Object.Destroy(chargeSr[k].body.gameObject); Object.Destroy(chargeSr[k].glow.gameObject); chargeSr.Remove(k); }
        }

        void TickFacades()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < facades.Count; i++)
            {
                var (f, sr, t) = facades[i];
                if (sr == null || now < t) continue;
                Object.Destroy(sr.gameObject);
                facades[i] = (f, null, t);
                if (!f.roof) { fx.Shards(f); sfx.Glass(); }
            }
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>Copy physics poses to sprites, interpolating between the last two fixed steps.</summary>
        public void Sync(float alpha)
        {
            foreach (var kv in blockSr)
            {
                var b = kv.Key; if (!b.alive) continue;
                var t = kv.Value.transform;
                t.localPosition = Vector2.Lerp(b.prevPos, b.rb.position, alpha);
                t.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(b.prevRot, b.rb.rotation, alpha));
            }
        }

        static void Stretch(SpriteRenderer sr, Vector2 a, Vector2 b, float widthPx)
        {
            var d = b - a;
            sr.transform.localPosition = (a + b) / 2;
            sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(d.magnitude * SimWorld.PPU / 4f, widthPx / 4f, 1);
        }

        void TickCranes()
        {
            foreach (var (c, cable, tie) in cranes)
            {
                Vector2 ball = blockSr[c.ball].transform.localPosition;
                Stretch(cable, SimWorld.ToWorld(c.hookPx.x, c.hookPx.y), ball, 6);
                tie.enabled = !c.Released;
                if (!c.Released) Stretch(tie, ball, SimWorld.ToWorld(c.anchor.PosPx.x, c.anchor.PosPx.y - c.anchor.h / 2 - 4), 5);
            }
        }

        public void Tick(float now, float alpha, bool planning, bool counting)
        {
            Sync(alpha);
            TickCranes();
            TickFacades();
            TickProt(now);
            TickLine(now, planning);
            RemoveSpentCharges();
            TickCharges(now, counting);
        }

        public void Destroy()
        {
            foreach (var v in prot) if (v.pill) Object.Destroy(v.pill.gameObject);
            if (lineLabel) Object.Destroy(lineLabel.gameObject);
            Object.Destroy(root.gameObject);
        }

        /// <summary>Bounds of the standing building in design pixels (x0, x1, top).</summary>
        public (float x0, float x1, float top) Bounds()
        {
            float x0 = float.MaxValue, x1 = float.MinValue, top = SimWorld.GY;
            foreach (var b in sim.Blocks) { if (b.part == BlockPart.Ball || b.part == BlockPart.Anchor) continue; var p = b.PosPx; x0 = Mathf.Min(x0, p.x - b.w / 2); x1 = Mathf.Max(x1, p.x + b.w / 2); top = Mathf.Min(top, p.y - b.h / 2); }
            return (x0, x1, top);
        }
    }
}
