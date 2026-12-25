using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Demolition
{
    /// <summary>Global physics tuning. Changing anything here changes every job: re-run the harness afterwards.</summary>
    public static class SimTuning
    {
        // Fixed for determinism.
        public const float Step = 1f / 60f;
        public const int BlastGapSteps = 10;
        public const int MaxSteps = 1000;
        public const float SettleSeconds = 2.5f, GiveUpSeconds = 8f;
        public const float RestSpeed = 0.25f;        // px/step
        public const int StillSteps = 30;            // everything must stay still this long before the job is judged
        public const int DebrisPerBlast = 7;
        public const float ScratchSpeed = 1f;        // px/step, below this a touch does not count

        // Gas tanks, glass and the wrecking ball (jobs 21+). Jobs without them never touch these.
        public const int GasFuseSteps = 9;           // a gas tank goes off this long after the blast that lit it
        public const float GasBlastRadius = 215f, GasBlastForce = 26f;
        public const float GasBreakRadius = 118f;    // legs this close to an exploding gas tank are destroyed (not steel)
        public const float ShatterSpeed = 3.5f, GasHitSpeed = 7f;   // px/step: a knock this hard breaks glass / sets off gas
        public const float BallSize = 74f, BallMass = 95f;

        // Tunable (static so the harness can sweep them; the shipped values are these defaults).
        public static float Gravity = 11f;           // 1100 px/s^2, same as the prototype
        public static float BlockFriction = 0.6f;
        public static float GroundFriction = 1f;
        public static float DebrisFriction = 0.8f;
        public static float AirDamping = 0.6f;       // Matter frictionAir 0.01 per step
        public static float BlastRadius = 170f, WeakBlastRadius = 205f;   // px
        public static float BlastForce = 20f, WeakBlastForce = 22f;
        public static float BlockSideKick = 0.15f;   // blocks get only a little sideways push, debris the full push
        public static float VertKick = 0.4f, UpKick = 0.15f;
        public static float AngKick = 0.08f;         // rad per step, random +-
        public static float BigImpact = 60f;
        public static int VelocityIterations = 4;
        public static int PositionIterations = 1;
        public static float Baumgarte = 0.1f;
        public static float ContactOffset = 0.01f;
        public static float Jitter = 0f;             // px: tiny seeded build imperfection so tall stacks can tip
        public static float JitterAngle = 0f;        // degrees         // impact (px/step * mass) above this on a protected object = fail
    }

    /// <summary>
    /// One job's physics world: builds the layout into its own scene (its own 2D physics world, so every attempt
    /// starts fresh), takes charges, detonates and steps at a fixed 1/60 s. Used by the game AND the editor harness,
    /// so both always give the same result for the same plan. Contains no visuals.
    /// </summary>
    public sealed class SimWorld
    {
        public const float PPU = 100f, GY = 1150f, W = 720f, H = 1280f;
        public const int LayerBlock = 8, LayerDebris = 9, LayerProtected = 10, LayerGround = 11;

        public static Vector2 ToWorld(float px, float py) => new Vector2(px / PPU, (GY - py) / PPU);
        public static Vector2 ToPx(Vector2 w) => new Vector2(w.x * PPU, GY - w.y * PPU);

        public readonly JobData Job;
        public readonly int LevelIndex;
        public readonly Scene Scene;
        public readonly PhysicsScene2D Physics;
        public readonly Transform Root;
        public readonly Rng Rng;

        public readonly List<SimBlock> Blocks = new List<SimBlock>();
        public readonly List<SimBlock> Debris = new List<SimBlock>();
        public readonly List<SimBlock> AllBlocks = new List<SimBlock>();   // every block ever built, by index
        public readonly List<FacadeSpec> Facades = new List<FacadeSpec>();
        public readonly List<ProtectedObject> Protected = new List<ProtectedObject>();
        public readonly List<float> Impacts = new List<float>();

        public int StepN { get; private set; }
        public bool Detonated { get; private set; }
        public bool Finished { get; private set; }
        public bool HouseHit { get; private set; }
        public bool HouseScratch { get; private set; }
        public int ChargesUsed { get; private set; }
        public int PendingBlasts => blastQ.Count;

        public event Action<SimBlock> BlockRemoved, DebrisSpawned, DebrisRemoved;
        public event Action<BlastInfo> Blasted;
        public event Action<Vector2, float> GroundThud;
        public event Action<ProtectedObject, bool> ProtectedHit;
        public event Action<SimBlock> Shattered;

        /// <summary>The wrecking ball of this job, if it has one: held still until its anchor is gone.</summary>
        public sealed class Crane { public StructureSpec spec; public SimBlock ball, anchor; public Vector2 hookPx; public bool Released => !anchor.alive; }
        public readonly List<Crane> Cranes = new List<Crane>();
        bool fragile;     // the job has glass or gas, so hits on them must be checked
        readonly List<SimBlock> scratchList = new List<SimBlock>();

        readonly List<(SimBlock b, int at)> blastQ = new List<(SimBlock, int)>();
        readonly Dictionary<Collider2D, SimBlock> byCollider = new Dictionary<Collider2D, SimBlock>();
        readonly Dictionary<SimBlock, Vector2> preVel = new Dictionary<SimBlock, Vector2>();
        readonly HashSet<int> groundTouch = new HashSet<int>(), groundTouchNext = new HashSet<int>();
        readonly List<HashSet<int>> protTouch = new List<HashSet<int>>();
        readonly List<ContactPoint2D> contacts = new List<ContactPoint2D>(64);
        Collider2D ground;
        static PhysicsMaterial2D matBlock, matGround, matDebris;
        int nextIndex;
        readonly Rng jitterRng;

        public static void ConfigurePhysics()
        {
            Physics2D.simulationMode = SimulationMode2D.Script;
            Physics2D.gravity = new Vector2(0, -SimTuning.Gravity);
            Physics2D.velocityIterations = SimTuning.VelocityIterations;
            Physics2D.positionIterations = SimTuning.PositionIterations;
            Physics2D.queriesHitTriggers = false;
            Physics2D.baumgarteScale = SimTuning.Baumgarte;
            Physics2D.defaultContactOffset = SimTuning.ContactOffset;
            for (int i = 0; i < 32; i++)
            {
                Physics2D.IgnoreLayerCollision(LayerDebris, i, !(i == LayerDebris || i == LayerGround));
            }
            if (matBlock == null || matBlock.friction != SimTuning.BlockFriction || matGround.friction != SimTuning.GroundFriction)
            {
                matBlock = NewMat("Block", SimTuning.BlockFriction);
                matGround = NewMat("Ground", SimTuning.GroundFriction);
                matDebris = NewMat("Debris", SimTuning.DebrisFriction);
            }
        }

        static PhysicsMaterial2D NewMat(string n, float f) => new PhysicsMaterial2D(n)
        {
            friction = f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine2D.Minimum,
            bounceCombine = PhysicsMaterialCombine2D.Minimum, hideFlags = HideFlags.DontSave
        };

        /// <summary>Builds the job into <paramref name="scene"/>, which must have its own 2D physics (LocalPhysicsMode.Physics2D).</summary>
        public SimWorld(JobData job, int levelIndex, Scene scene)
        {
            ConfigurePhysics();
            Job = job; LevelIndex = levelIndex; Scene = scene;
            Physics = scene.GetPhysicsScene2D();
            Rng = new Rng(job.LayoutSeed);
            jitterRng = new Rng(job.LayoutSeed ^ 0x5bd1e995);
            var rootGo = new GameObject($"Sim_{job.name}");
            SceneManager.MoveGameObjectToScene(rootGo, scene);
            Root = rootGo.transform;

            var g = Child("Ground", LayerGround);
            g.transform.position = ToWorld(W / 2, GY + 60);
            var gc = g.AddComponent<BoxCollider2D>();
            gc.size = new Vector2(W * 3 / PPU, 120 / PPU);
            gc.sharedMaterial = matGround;
            ground = gc;

            float prevTop = GY;
            for (int s = 0; s < job.structures.Count; s++)
            {
                var st = job.structures[s];
                float baseY = st.stackOnPrevious ? prevTop : GY;
                switch (st.kind)
                {
                    case StructureKind.Tower: prevTop = Tower(s, st, baseY, st.roof); break;
                    case StructureKind.Chimney: prevTop = Chimney(s, st); break;
                    case StructureKind.WaterTower:
                        {
                            float y = Tower(s, st, baseY, false);
                            Add(st.x, y - 55, 150, 110, MaterialKind.Tank, BlockPart.Tank, s, st.floors, 0);
                            prevTop = y - 110;
                            break;
                        }
                    case StructureKind.Bridge:
                        {
                            var b = Add((st.bridgeX1 + st.bridgeX2) / 2, prevTop - 9, st.bridgeX2 - st.bridgeX1, 18,
                                MaterialKind.Concrete, BlockPart.Bridge, s, 0, 0);
                            b.dmg = null;
                            break;
                        }
                    case StructureKind.GasTank: Add(st.x, GY - 32, 44, 64, MaterialKind.Gas, BlockPart.GasTank, s, 0, 0); break;
                    case StructureKind.WreckingBall: WreckingBall(s, st); break;
                }
            }

            foreach (var hs in job.houses) AddProtected(hs.x, hs.width, 120, false);
            foreach (var cx in job.cars) AddProtected(cx, 84, 40, true);
        }

        GameObject Child(string n, int layer)
        {
            var go = new GameObject(n);
            go.transform.SetParent(Root, false);
            go.layer = layer;
            return go;
        }

        void AddProtected(float x, float w, float hh, bool car)
        {
            var go = Child(car ? "Car" : "House", LayerProtected);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.position = ToWorld(x, GY - hh / 2);
            go.transform.position = rb.position;
            var c = go.AddComponent<BoxCollider2D>();
            c.size = new Vector2(w / PPU, hh / PPU);
            Protected.Add(new ProtectedObject { x = x, w = w, hh = hh, isCar = car, col = c });
            protTouch.Add(new HashSet<int>());
        }

        float Tower(int s, StructureSpec st, float baseY, bool roof)
        {
            float y = baseY, x = st.x, w = st.width;
            int cols = Mathf.Max(2, st.columns);
            const float ch = 86, cw = 24;
            for (int f = 0; f < st.floors; f++)
            {
                var m = f % 3 == 2 && st.material == MaterialKind.Concrete ? MaterialKind.Brick : st.material;
                var cs = new float[cols];
                for (int i = 0; i < cols; i++)
                {
                    float cx = x - w / 2 + cw / 2 + i * (w - cw) / (cols - 1);
                    cs[i] = cx;
                    bool steel = st.steelColumn == i || st.steelFloors.Contains(f);
                    Add(cx, y - ch / 2, cw, ch, steel ? MaterialKind.Steel
                        : st.glassColumn == i || st.glassFloors.Contains(f) ? MaterialKind.Glass : m, BlockPart.Leg, s, f, i);
                }
                for (int i = 0; i < cols - 1; i++)
                {
                    float x0 = cs[i] + cw / 2, x1 = cs[i + 1] - cw / 2;
                    Facades.Add(new FacadeSpec { x = x0, y = y - ch, w = x1 - x0, h = ch, mat = st.material, structure = s });
                    if (st.gasTanks.Contains(f * 10 + i)) Add((cs[i] + cs[i + 1]) / 2, y - 32, 44, 64, MaterialKind.Gas, BlockPart.GasTank, s, f, i);
                }
                y -= ch;
                var sm = f % 2 == 1 ? MaterialKind.Concrete : st.material == MaterialKind.Wood ? MaterialKind.Wood : MaterialKind.Concrete;
                if (st.splitSlabs && cols > 2)
                {
                    // One beam per bay, the seams sit on the inner legs (like real floor beams).
                    for (int i = 0; i < cols - 1; i++)
                    {
                        float a = i == 0 ? x - w / 2 : cs[i], b = i == cols - 2 ? x + w / 2 : cs[i + 1];
                        Add((a + b) / 2, y - 11, b - a, 22, sm, BlockPart.Slab, s, f, i);
                    }
                }
                else Add(x, y - 11, w, 22, sm, BlockPart.Slab, s, f, 0);
                y -= 22;
            }
            if (roof) Facades.Add(new FacadeSpec { roof = true, x = x - w / 2, y = y, w = w, mat = st.material, structure = s });
            return y;
        }

        float Chimney(int s, StructureSpec st)
        {
            float y = GY, sz = st.blockSize;
            for (int i = 0; i < st.floors; i++)
            {
                Add(st.x, y - sz / 2, sz, sz, MaterialKind.Brick, BlockPart.ChimneyBlock, s, i, 0);
                y -= sz;
            }
            Add(st.x, y - 8, sz + 14, 16, MaterialKind.Concrete, BlockPart.ChimneyCap, s, st.floors, 0);
            return y - 16;
        }

        void WreckingBall(int s, StructureSpec st)
        {
            float dx = st.ballX - st.x, y = st.hookY + Mathf.Sqrt(Mathf.Max(0, st.cable * st.cable - dx * dx));
            var ball = Add(st.ballX, y, SimTuning.BallSize, SimTuning.BallSize, MaterialKind.Steel, BlockPart.Ball, s, 0, 0);
            ball.massM = SimTuning.BallMass;
            var anchor = Add(st.ballX, GY - 23, 52, 46, MaterialKind.Concrete, BlockPart.Anchor, s, 0, 0);
            anchor.dmg = null;
            Cranes.Add(new Crane { spec = st, ball = ball, anchor = anchor, hookPx = new Vector2(st.x, st.hookY) });
        }

        /// <summary>The anchor is gone: the ball swings on its cable.</summary>
        void Release(Crane c)
        {
            var b = c.ball;
            b.rb.bodyType = RigidbodyType2D.Dynamic;
            b.rb.useAutoMass = false; b.rb.mass = b.massM;
            b.rb.linearDamping = .1f; b.rb.angularDamping = 2f;
            b.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var j = b.go.AddComponent<DistanceJoint2D>();
            j.autoConfigureConnectedAnchor = false; j.autoConfigureDistance = false; j.enableCollision = true;
            j.connectedAnchor = ToWorld(c.hookPx.x, c.hookPx.y);
            j.distance = c.spec.cable / PPU; j.maxDistanceOnly = true;
        }

        SimBlock Add(float x, float y, float w, float h, MaterialKind m, BlockPart part, int s, int f, int c)
        {
            var go = Child($"{part}_{s}_{f}_{c}", LayerBlock);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            float jx = jitterRng.Range(-1, 1) * SimTuning.Jitter, ja = jitterRng.Range(-1, 1) * SimTuning.JitterAngle;
            rb.position = ToWorld(x + jx, y);
            rb.rotation = ja;
            go.transform.rotation = Quaternion.Euler(0, 0, ja);
            go.transform.position = rb.position;
            Collider2D col;
            if (part == BlockPart.Ball) { var cc = go.AddComponent<CircleCollider2D>(); cc.radius = w / 2 / PPU; col = cc; }
            else { var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(w / PPU, h / PPU); col = bc; }
            col.sharedMaterial = matBlock;
            fragile |= m == MaterialKind.Glass || m == MaterialKind.Gas;
            var b = new SimBlock
            {
                index = nextIndex++, go = go, rb = rb, col = col, w = w, h = h, mat = m, part = part,
                structure = s, floor = f, column = c, massM = Materials.Density(m) * w * h,
                prevPos = rb.position, prevRot = ja,
            };
            // Same RNG call order as the prototype: one roll per non-steel, non-tank block, then the crack shape.
            if (m != MaterialKind.Steel && m != MaterialKind.Tank && m != MaterialKind.Glass && m != MaterialKind.Gas && Rng.Next() < .22) b.dmg = MakeDamage(w, h, m);
            Blocks.Add(b); AllBlocks.Add(b);
            byCollider[col] = b;
            return b;
        }

        Damage MakeDamage(float w, float h, MaterialKind m)
        {
            var d = new Damage();
            int n = w > 110 ? 2 : 1;
            float z = m == MaterialKind.Wood ? .4f : 1f;
            for (int k = 0; k < n; k++)
            {
                bool vert = h > w;
                float dim = vert ? h : w;
                float L = dim * Rng.Range(.55f, .8f);
                float a0 = Rng.Range(-dim / 2, dim / 2 - L);
                float c0 = Rng.Range(-1, 1) * (vert ? w : h) * .12f;
                var pts = new Vector2[7];
                for (int i = 0; i <= 6; i++)
                {
                    float t = a0 + L * i / 6f;
                    float o = c0 + (i % 2 == 1 ? 1 : -1) * Rng.Range(2, 5) * z + (i - 3) * z * 1.2f;
                    pts[i] = vert ? new Vector2(o, t) : new Vector2(t, o);
                }
                var br = pts[2 + (int)(Rng.Next() * 3)];
                int sg = Rng.Next() < .5 ? 1 : -1;
                var bl = new Vector2[3];
                bl[0] = br;
                for (int i = 1; i <= 2; i++)
                {
                    if (vert) { float a = Rng.Range(4, 6), b = Rng.Range(5, 9); bl[i] = new Vector2(br.x + sg * a * i, br.y + b * i); }
                    else { float a = Rng.Range(6, 10), b = Rng.Range(3, 5); bl[i] = new Vector2(br.x + a * i, br.y + sg * b * i); }
                }
                d.cracks.Add(new Crack { points = pts, branch = bl, width = m == MaterialKind.Wood ? 9 : 8 });
            }
            d.chipX = Rng.Next() < .5 ? -1 : 1;
            d.chipY = Rng.Next() < .5 ? -1 : 1;
            d.chipSize = Mathf.Min(w, h) * Rng.Range(.6f, .8f);
            if (m == MaterialKind.Brick)
            {
                int nh = 2 + (w > 60 ? 1 : 0);
                for (int i = 0; i < nh; i++) { float hx = Rng.Range(-w / 2 + 3, w / 2 - 12), hy = Rng.Range(-h / 2 + 3, h / 2 - 10); d.holes.Add(new Vector2(hx, hy)); }
            }
            float rx = Rng.Range(-w / 3, w / 3), ry = Rng.Range(-h / 3, h / 3);
            d.rotCentre = new Vector2(rx, ry);
            d.rotRadius = Mathf.Min(w, h) * Rng.Range(.5f, .8f);
            return d;
        }

        // ---------------------------------------------------------------- plan helpers

        public SimBlock Find(ChargeRef r)
        {
            foreach (var b in Blocks)
                if (b.structure == r.structure && b.IsLeg && b.floor == r.floor && b.column == r.column) return b;
            return null;
        }

        /// <summary>Block under a design-pixel point (tap), with a small tolerance for fingers.</summary>
        public SimBlock BlockAt(Vector2 px, float tolerancePx = 14f)
        {
            var hit = Physics.OverlapPoint(ToWorld(px.x, px.y), 1 << LayerBlock);
            if (hit != null && byCollider.TryGetValue(hit, out var b) && b.alive) return b;
            SimBlock best = null; float bestD = tolerancePx;
            foreach (var q in Blocks)
            {
                var c = q.PosPx;
                float dx = Mathf.Max(0, Mathf.Abs(px.x - c.x) - q.w / 2), dy = Mathf.Max(0, Mathf.Abs(px.y - c.y) - q.h / 2);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < bestD) { bestD = d; best = q; }
            }
            return best;
        }

        // ---------------------------------------------------------------- detonation

        public void Detonate(IList<SimBlock> charges)
        {
            if (Detonated) return;
            Detonated = true;
            ChargesUsed = charges.Count;
            foreach (var b in Blocks)
            {
                if (b.part == BlockPart.Ball) continue;   // waits for its anchor
                b.rb.bodyType = RigidbodyType2D.Dynamic;
                b.rb.useAutoMass = false;
                b.rb.mass = b.massM;
                b.rb.linearDamping = SimTuning.AirDamping;
                b.rb.angularDamping = SimTuning.AirDamping;
                b.rb.sleepMode = RigidbodySleepMode2D.StartAwake;
            }
            var cs = new List<SimBlock>(charges);
            cs.Sort((a, b) =>
            {
                var pa = a.PosPx; var pb = b.PosPx;
                int c = pb.y.CompareTo(pa.y);          // lowest first
                return c != 0 ? c : pa.x.CompareTo(pb.x);
            });
            long s = 17;
            foreach (var c in cs) { var p = c.PosPx; s = s * 31 + Mathf.RoundToInt(p.x) * 3 + Mathf.RoundToInt(p.y); }
            Rng.Seed(unchecked(LevelIndex * 7919 + (int)s));
            StepN = 0;
            blastQ.Clear();
            for (int i = 0; i < cs.Count; i++) blastQ.Add((cs[i], i * SimTuning.BlastGapSteps));
        }

        void Blast(SimBlock b)
        {
            var p = b.PosPx;
            bool weak = b.dmg != null, gas = b.mat == MaterialKind.Gas;
            float R = gas ? SimTuning.GasBlastRadius : weak ? SimTuning.WeakBlastRadius : SimTuning.BlastRadius;
            if (b.alive) Break(b, p, SimTuning.DebrisPerBlast);
            if (gas)
            {
                scratchList.Clear();
                foreach (var q in Blocks) if (q.IsLeg && q.mat != MaterialKind.Steel && (q.PosPx - p).magnitude < SimTuning.GasBreakRadius) scratchList.Add(q);
                foreach (var q in scratchList.ToArray()) Break(q, q.PosPx, 4);
            }
            if (fragile) Disturb(p, R);
            Kick(Blocks, p, R, weak, false, gas);
            Kick(Debris, p, R, weak, true, gas);
            foreach (var q in Blocks) if (q.rb.bodyType == RigidbodyType2D.Dynamic) q.rb.WakeUp();
            Blasted?.Invoke(new BlastInfo { px = p, weak = weak, gas = gas, radiusPx = R });
        }

        /// <summary>A blast at p breaks all glass in reach and lights the gas tanks.</summary>
        void Disturb(Vector2 p, float R)
        {
            foreach (var q in Blocks.ToArray())
            {
                if (q.mat != MaterialKind.Glass && q.mat != MaterialKind.Gas || (q.PosPx - p).magnitude > R) continue;
                if (q.mat == MaterialKind.Glass) Shatter(q); else Light(q);
            }
        }

        void Shatter(SimBlock q) { if (!q.alive) return; Shattered?.Invoke(q); Break(q, q.PosPx, 6); }

        void Light(SimBlock q)
        {
            foreach (var (b, _) in blastQ) if (b == q) return;
            blastQ.Add((q, StepN + SimTuning.GasFuseSteps));
        }

        /// <summary>Hard knocks: glass shatters and gas tanks go off.</summary>
        void CheckFragile()
        {
            scratchList.Clear();
            foreach (var q in Blocks)
            {
                if (q.mat != MaterialKind.Glass && q.mat != MaterialKind.Gas) continue;
                contacts.Clear();
                q.col.GetContacts(contacts);
                float limit = q.mat == MaterialKind.Glass ? SimTuning.ShatterSpeed : SimTuning.GasHitSpeed;
                var mine = preVel.TryGetValue(q, out var v) ? v : Vector2.zero;
                foreach (var c in contacts)
                {
                    var other = c.collider == q.col ? c.otherCollider : c.collider;
                    if (other == null) continue;
                    var theirs = byCollider.TryGetValue(other, out var o) && preVel.TryGetValue(o, out var ov) ? ov : Vector2.zero;
                    // only the part of the speed along the contact counts: sliding past does not break anything
                    if (Mathf.Abs(Vector2.Dot(theirs - mine, c.normal)) * PPU / 60f < limit) continue;
                    scratchList.Add(q); break;
                }
            }
            foreach (var q in scratchList.ToArray()) if (q.mat == MaterialKind.Glass) Shatter(q); else Light(q);
        }

        /// <summary>Removes a block and throws some rubble from where it was.</summary>
        void Break(SimBlock b, Vector2 p, int pieces)
        {
            if (b.alive && Blocks.Contains(b))
            {
                Blocks.Remove(b);
                b.lastPx = p;
                b.alive = false;
                byCollider.Remove(b.col);
                BlockRemoved?.Invoke(b);
                Kill(b.go);
                foreach (var c in Cranes) if (c.anchor == b) Release(c);
                for (int i = 0; i < pieces; i++)
                {
                    float sz = Rng.Range(8, 20);
                    float dx = p.x + Rng.Range(-b.w / 3, b.w / 3), dy = p.y + Rng.Range(-b.h / 3, b.h / 3);
                    float dh = sz * Rng.Range(.6f, 1.2f);
                    Rng.Next(); // the prototype rolled a second (visual-only) height here; keep the sequence identical
                    var go = Child("Debris", LayerDebris);
                    var rb = go.AddComponent<Rigidbody2D>();
                    rb.position = ToWorld(dx, dy);
                    go.transform.position = rb.position;
                    var col = go.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(sz / PPU, dh / PPU);
                    col.sharedMaterial = matDebris;
                    var d = new SimBlock
                    {
                        index = nextIndex++, go = go, rb = rb, col = col, w = sz, h = dh, mat = b.mat, part = BlockPart.Debris,
                        isDebris = true, massM = .002f * sz * dh, structure = -1, prevPos = rb.position,
                    };
                    rb.useAutoMass = false; rb.mass = d.massM;
                    rb.linearDamping = SimTuning.AirDamping; rb.angularDamping = SimTuning.AirDamping;
                    float vx = Rng.Range(-12, 12), vy = Rng.Range(-14, -2), av = Rng.Range(-.4f, .4f);
                    rb.linearVelocity = PxStepToWorld(vx, vy);
                    rb.angularVelocity = -av * 60f * Mathf.Rad2Deg;
                    Debris.Add(d);
                    DebrisSpawned?.Invoke(d);
                }
            }
        }

        void Kick(List<SimBlock> list, Vector2 p, float R, bool weak, bool debris, bool gas = false)
        {
            foreach (var q in list)
            {
                if (q.rb.bodyType != RigidbodyType2D.Dynamic) continue;   // a wrecking ball that is still held
                var qp = q.PosPx;
                float dx = qp.x - p.x, dy = qp.y - p.y, dd = Mathf.Sqrt(dx * dx + dy * dy);
                if (dd == 0) dd = 1;
                if (dd > R) continue;
                q.rb.WakeUp();
                float k = (1 - dd / R) * (gas ? SimTuning.GasBlastForce : weak ? SimTuning.WeakBlastForce : SimTuning.BlastForce) / Mathf.Sqrt(q.massM);
                float hx = debris ? 1f : SimTuning.BlockSideKick;
                q.rb.linearVelocity += PxStepToWorld(dx / dd * k * hx, dy / dd * k * SimTuning.VertKick - k * SimTuning.UpKick);
                q.rb.angularVelocity += -Rng.Range(-SimTuning.AngKick, SimTuning.AngKick) * 60f * Mathf.Rad2Deg;
            }
        }

        /// <summary>Prototype velocity (pixels per 1/60 s step, y down) to Unity world units per second.</summary>
        public static Vector2 PxStepToWorld(float vx, float vy) => new Vector2(vx * 60f / PPU, -vy * 60f / PPU);
        public static float WorldToPxStep(Vector2 v) => v.magnitude * PPU / 60f;

        static void Kill(GameObject go)
        {
            go.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go);
        }

        // ---------------------------------------------------------------- stepping

        /// <summary>Advance exactly one fixed 1/60 s physics step. Does nothing before detonation or after the end.</summary>
        public void Step()
        {
            if (!Detonated || Finished) return;
            for (int i = 0; i < blastQ.Count;)
            {
                if (blastQ[i].at > StepN) { i++; continue; }
                var q = blastQ[i]; blastQ.RemoveAt(i);
                Blast(q.b);
                i = 0;
            }
            preVel.Clear();
            foreach (var b in Blocks) { preVel[b] = b.rb.linearVelocity; b.prevPos = b.rb.position; b.prevRot = b.rb.rotation; }
            foreach (var d in Debris) { d.prevPos = d.rb.position; d.prevRot = d.rb.rotation; }

            Physics.Simulate(SimTuning.Step);
            StepN++;

            CheckProtected();
            CheckGround();
            if (fragile) CheckFragile();

            for (int i = Debris.Count - 1; i >= 0; i--)
            {
                var d = Debris[i];
                if (d.PosPx.y > H + 200) { Debris.RemoveAt(i); d.alive = false; DebrisRemoved?.Invoke(d); Kill(d.go); }
            }

            float t = StepN / 60f;
            stillSteps = AnyMoving() ? 0 : stillSteps + 1;
            if (blastQ.Count == 0 && t > SimTuning.SettleSeconds && (stillSteps >= SimTuning.StillSteps || t > SimTuning.GiveUpSeconds)) Finished = true;
            if (StepN >= SimTuning.MaxSteps) Finished = true;
        }

        int stillSteps;

        static bool Moving(SimBlock b)
        {
            if (b.rb.IsSleeping()) return false;
            // linear speed plus the speed of the block's far corner from spinning, in px per step
            float spin = Mathf.Abs(b.rb.angularVelocity) * Mathf.Deg2Rad / 60f * Mathf.Max(b.w, b.h) / 2f;
            return WorldToPxStep(b.rb.linearVelocity) + spin > SimTuning.RestSpeed;
        }

        bool AnyMoving()
        {
            foreach (var b in Blocks) if (b.part != BlockPart.Ball && Moving(b)) return true;   // a ball may swing on
            foreach (var b in Debris) if (Moving(b)) return true;
            return false;
        }

        void CheckProtected()
        {
            for (int i = 0; i < Protected.Count; i++)
            {
                var po = Protected[i];
                var prev = protTouch[i];
                var now = new HashSet<int>();
                contacts.Clear();
                po.col.GetContacts(contacts);
                foreach (var c in contacts)
                {
                    var other = c.collider == po.col ? c.otherCollider : c.collider;
                    if (other == null || !byCollider.TryGetValue(other, out var b)) continue;
                    if (!now.Add(b.index) || prev.Contains(b.index)) continue;
                    var v0 = preVel.TryGetValue(b, out var pv) ? pv : b.rb.linearVelocity;
                    float v = WorldToPxStep(v0);
                    if (v <= SimTuning.ScratchSpeed) continue;
                    float im = v * b.massM;
                    Impacts.Add(im);
                    bool big = im > SimTuning.BigImpact;
                    if (big) { HouseHit = true; po.hit = true; } else { HouseScratch = true; po.scratched = true; }
                    ProtectedHit?.Invoke(po, big);
                }
                protTouch[i] = now;
            }
        }

        void CheckGround()
        {
            if (GroundThud == null) return;
            groundTouchNext.Clear();
            contacts.Clear();
            ground.GetContacts(contacts);
            foreach (var c in contacts)
            {
                var other = c.collider == ground ? c.otherCollider : c.collider;
                if (other == null || !byCollider.TryGetValue(other, out var b)) continue;
                if (!groundTouchNext.Add(b.index) || groundTouch.Contains(b.index)) continue;
                var v0 = preVel.TryGetValue(b, out var pv) ? pv : b.rb.linearVelocity;
                float v = WorldToPxStep(v0);
                if (v > 4) GroundThud(b.PosPx, v);
            }
            groundTouch.Clear();
            foreach (var i in groundTouchNext) groundTouch.Add(i);
        }

        // ---------------------------------------------------------------- result

        public float TopPx()
        {
            float top = GY;
            foreach (var b in Blocks)
            {
                if (b.part == BlockPart.Ball) continue;   // it hangs from the crane
                float a = b.rb.rotation * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(a)), s = Mathf.Abs(Mathf.Sin(a));
                float halfH = (c * b.h + s * b.w) / 2;
                top = Mathf.Min(top, b.PosPx.y - halfH);
            }
            return top;
        }

        public static int Stars(int used, int par, bool scratched) =>
            Mathf.Max(1, (used <= par ? 3 : used <= par + 1 ? 2 : 1) - (scratched ? 1 : 0));

        public SimResult Result()
        {
            float top = TopPx();
            bool pass = top >= Job.line && !HouseHit;
            float maxIm = 0; foreach (var i in Impacts) maxIm = Mathf.Max(maxIm, i);
            return new SimResult
            {
                pass = pass, stars = pass ? Stars(ChargesUsed, Job.par, HouseScratch) : 0, topPx = top, line = Job.line,
                houseHit = HouseHit, scratched = HouseScratch, charges = ChargesUsed, steps = StepN, maxImpact = maxIm,
            };
        }

        /// <summary>Run to the end without rendering (harness).</summary>
        public SimResult RunToEnd()
        {
            while (!Finished) Step();
            return Result();
        }

        /// <summary>Hash of every block pose, to check that a replay is bit-identical.</summary>
        public long PoseHash()
        {
            long h = 1469598103934665603;
            foreach (var b in Blocks)
            {
                unchecked
                {
                    h = (h ^ BitConverter.SingleToInt32Bits(b.rb.position.x)) * 1099511628211;
                    h = (h ^ BitConverter.SingleToInt32Bits(b.rb.position.y)) * 1099511628211;
                    h = (h ^ BitConverter.SingleToInt32Bits(b.rb.rotation)) * 1099511628211;
                }
            }
            return h;
        }
    }
}
