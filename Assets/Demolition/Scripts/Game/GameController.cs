using System.Collections;
using System.Collections.Generic;
using Demolition.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Demolition
{
    /// <summary>
    /// Runs the game: job flow, input, countdown, fixed-step physics with visual slow-mo, juice and result cards.
    /// Physics is advanced only through SimWorld.Step (exactly 1/60 s per step). Slow-mo changes how many steps run per
    /// real second, never the step itself, so the result of a plan does not depend on frame rate or slow-mo.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        public JobCatalog catalog;
        public Camera mainCamera;
        [Tooltip("Optional real art. Empty fields use the code-drawn placeholders.")]
        public ArtSet artSet;
        [Tooltip("Optional real sounds. Empty fields use the code-generated placeholders.")]
        public SoundSet soundSet;

        enum State { Plan, Count, Blast, Done }

        List<JobData> jobs;
        int level, maxC, usedCharges, count, simCounter;
        bool extraUsed, adOpen;
        State state;
        SimWorld sim; Scene simScene; JobView view;
        Hud hud; Fx fx; Sfx sfx; Tutorial tut; Canvas worldCanvas;
        readonly List<SimBlock> charges = new List<SimBlock>();
        float acc, ts = 1, shake, flashA, cheer, countT;
        SpriteRenderer flashSr;
        Transform world;
        readonly List<(SpriteRenderer body, SpriteRenderer hat, float x, float phase, float s, bool hasHat)> crowd = new List<(SpriteRenderer, SpriteRenderer, float, float, float, bool)>();

        const string BestKey = "demoBest";

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            if (mainCamera == null) mainCamera = Camera.main;
            Art.overrides = artSet;
            jobs = catalog != null && catalog.jobs.Count > 0 ? catalog.jobs : JobLibrary.CreateAll();

            world = new GameObject("World").transform;
            BuildScenery();
            var wc = new GameObject("WorldCanvas", typeof(RectTransform), typeof(Canvas));
            wc.transform.SetParent(world, false);
            worldCanvas = wc.GetComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace; worldCanvas.sortingOrder = 83;
            var wrt = (RectTransform)wc.transform; wrt.pivot = Vector2.zero; wrt.sizeDelta = new Vector2(10, 10); wrt.localScale = Vector3.one / SimWorld.PPU; wrt.position = Vector3.zero;

            fx = new Fx(world);
            sfx = new Sfx(this) { overrides = soundSet };
            sfx.Prewarm();
            hud = new Hud(transform, mainCamera, OnHelp, OnReset, OnDetonate, OnExtra);
            tut = new Tutorial(world, worldCanvas);

            DemoDriver.AttachIfRequested(this);
            int best = PlayerPrefs.GetInt(BestKey, 0);
            Load(Mathf.Min(best, jobs.Count - 1));
        }

        // ------------------------------------------------------------------ scenery

        void BuildScenery()
        {
            SpriteRenderer S(string n, Sprite s, int order, Vector2 px, Color c)
            {
                var go = new GameObject(n); go.transform.SetParent(world, false);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = order; sr.color = c;
                go.transform.localPosition = SimWorld.ToWorld(px.x, px.y);
                return sr;
            }
            S("Sky", Art.Background, -100, new Vector2(-80, SimWorld.GY), Color.white);
            S("Ground", Art.Ground, -90, new Vector2(0, SimWorld.GY), Color.white);
            var deep = S("GroundDeep", Art.White, -91, new Vector2(SimWorld.W / 2, SimWorld.GY + 900), Materials.Hex(0x2a1e18));
            deep.transform.localScale = new Vector3(1200 / 4f, 1000 / 4f, 1);
            for (float x = -96; x < SimWorld.W + 80; x += 56) S("stripe", Art.GroundStripe, 85, new Vector2(x, SimWorld.GY), Color.white);
            var band = S("band", Art.White, 85, new Vector2(SimWorld.W / 2, SimWorld.GY + 19), Materials.Hex(0x1e1a24));
            band.transform.localScale = new Vector3(1000 / 4f, 6 / 4f, 1);
            var cols = new[] { 0x2b1b3d, 0x3a2350, 0x4d2a4a, 0x1f1630, 0x5a2f3f };
            for (int i = 0; i < 22; i++)
            {
                float x = i * 34 + Random.Range(-6f, 6f) + 16, s = Random.Range(.85f, 1.15f);
                bool hat = Random.value < .35f;
                var body = S("fan", Art.Person(hat, false), 90, new Vector2(x, SimWorld.H - 8), Materials.Hex(cols[Random.Range(0, cols.Length)]));
                body.transform.localScale = new Vector3(s, s, 1);
                SpriteRenderer h = null;
                if (hat) { h = S("hat", Art.HardHat, 91, new Vector2(x, SimWorld.H - 8 - 62 * s), Color.white); h.transform.localScale = new Vector3(s, s, 1); }
                crowd.Add((body, h, x, Random.Range(0f, .9f), s, hat));
            }
            flashSr = S("Flash", Art.White, 95, new Vector2(SimWorld.W / 2, SimWorld.H / 2), new Color(1, .97f, .9f, 0));
            flashSr.transform.localScale = new Vector3(3000 / 4f, 4000 / 4f, 1);
        }

        void TickCrowd(float now)
        {
            foreach (var p in crowd)
            {
                float j = cheer > 0 ? Mathf.Abs(Mathf.Sin(now * 10 + p.phase * 9)) * 16 * Mathf.Min(1, cheer) : 0;
                p.body.sprite = Art.Person(p.hasHat, cheer > 0);
                p.body.transform.localPosition = SimWorld.ToWorld(p.x, SimWorld.H - 8 - j);
                if (p.hat) p.hat.transform.localPosition = SimWorld.ToWorld(p.x, SimWorld.H - 8 - j - 62 * p.s);
            }
        }

        // ------------------------------------------------------------------ job flow

        JobData Job => jobs[level];

        void Load(int i)
        {
            level = i;
            tut.Cancel();
            if (view != null) view.Destroy();
            if (simScene.IsValid()) SceneManager.UnloadSceneAsync(simScene);
            simScene = SceneManager.CreateScene($"Sim{simCounter++}", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            sim = new SimWorld(Job, i, simScene);
            view = new JobView(sim, world, worldCanvas, fx, sfx);
            sim.Blasted += OnBlast;
            sim.GroundThud += OnThud;
            charges.Clear();
            fx.Clear();
            LastResult = null;
            maxC = Job.maxCharges; extraUsed = false; state = State.Plan;
            acc = 0; ts = 1; flashA = 0; cheer = 0; count = 0;
            hud.SetJob(Job, jobs.Count);
            if (level == 0 && !Tutorial.Seen(TutKind.Basic)) { hud.HideCard(); tut.Start(TutKind.Basic, Time.unscaledTime); }
            else ShowIntro();
            UpdateUi();
        }

        TutKind KindHere => sim.Protected.Count > 0 ? TutKind.House : TutKind.Basic;

        void ShowIntro()
        {
            var j = Job;
            bool steel = false, cracked = false;
            foreach (var b in sim.Blocks) { steel |= b.mat == MaterialKind.Steel; cracked |= b.dmg != null; }
            hud.ShowCard(c =>
            {
                c.Tag($"JOB {j.number} OF {jobs.Count}").Title(j.title).Body(j.hint);
                if (sim.Protected.Count > 0) c.Warn("Don't let rubble hit anything marked PROTECT!");
                if (steel) c.Body("Blue steel blocks cannot take charges.", Materials.Hex(0xffd98a), 19);
                if (cracked) c.Body("Cracked blocks are weak spots. A charge there blasts harder.", Materials.Hex(0xffd98a), 19);
                c.Body($"{j.maxCharges} charges  ·  3 stars with {j.par}");
                c.Buttons(("LET'S GO", true, OnGo));
            });
        }

        void OnGo()
        {
            hud.HideCard(); sfx.Click(500);
            var k = KindHere;
            if ((level == 0 || sim.Protected.Count > 0) && !Tutorial.Seen(k)) tut.Start(k, Time.unscaledTime);
        }

        void UpdateUi()
        {
            hud.SetButtons(state == State.Plan && charges.Count > 0, state == State.Plan && !extraUsed && !adOpen,
                state != State.Blast && state != State.Count, state == State.Plan);
            hud.SetCharges(maxC, charges.Count, state != State.Plan);
            view.SetCharges(charges);
        }

        // ------------------------------------------------------------------ input

        void HandlePointer()
        {
            var ptr = Pointer.current;
            if (ptr == null || !ptr.press.wasPressedThisFrame) return;
            Vector2 screen = ptr.position.ReadValue();
            if (hud.OverlayOpen || hud.AdOpen || state != State.Plan) return;
            if (hud.PointerOverUi(screen)) return;
            Vector2 w = mainCamera.ScreenToWorldPoint(screen);
            Tap(SimWorld.ToPx(w));
        }

        void Tap(Vector2 px)
        {
            if (hud.OverlayOpen || hud.AdOpen || state != State.Plan) return;
            if (tut.Active)
            {
                if (tut.step == 0) { tut.Step(1, Time.unscaledTime); return; }
                if (tut.step == 2) return;
            }

            for (int i = 0; i < charges.Count; i++)
                if ((charges[i].PosPx - px).magnitude < 34) { charges.RemoveAt(i); sfx.TapOff(); UpdateUi(); return; }

            var hit = sim.BlockAt(px);
            if (hit == null) return;
            if (!hit.Chargeable) { tut.ShowNoSign(hit); sfx.Refuse(); return; }
            if (charges.Contains(hit)) { charges.Remove(hit); sfx.TapOff(); UpdateUi(); return; }
            if (charges.Count >= maxC) { hud.Flash("No charges left. Tap one to move it."); return; }
            charges.Add(hit);
            if (tut.Active && tut.step == 1) { if (tut.kind == TutKind.Basic) tut.Step(2, Time.unscaledTime); else tut.End(); }
            sfx.TapOn();
            UpdateUi();
        }

        void OnDetonate()
        {
            if (state != State.Plan || charges.Count == 0) return;
            if (tut.Active) tut.End();
            usedCharges = charges.Count;
            state = State.Count; count = 3; countT = 0;
            sfx.Beep(false);
            UpdateUi();
        }

        void OnHelp()
        {
            if (state != State.Plan) return;
            hud.HideCard();
            charges.Clear();
            tut.Start(KindHere, Time.unscaledTime);
            UpdateUi();
        }

        void OnReset()
        {
            if (state == State.Blast || state == State.Count) return;
            Load(level);
            hud.HideCard();
        }

        void OnExtra()
        {
            if (adOpen || extraUsed || state != State.Plan) return;
            StartCoroutine(FakeAd());
        }

        /// <summary>Stand-in for a rewarded ad (AdMob is postponed): 3 seconds, then +1 charge once per job.</summary>
        IEnumerator FakeAd()
        {
            adOpen = true; UpdateUi();
            for (int n = 3; n > 0; n--) { hud.ShowAd(n); yield return new WaitForSecondsRealtime(1); }
            hud.HideAd(); adOpen = false;
            maxC++; extraUsed = true; hud.Flash("+1 charge!");
            UpdateUi();
        }

        // ------------------------------------------------------------------ blast

        void StartBlast()
        {
            state = State.Blast; ts = .28f; acc = 0;
            sim.Detonate(charges);
            UpdateUi();
        }

        void OnBlast(BlastInfo b)
        {
            shake = .5f; flashA = .5f;
            fx.Explosion(b.px);
            sfx.Boom();
        }

        void OnThud(Vector2 px, float v)
        {
            sfx.Thud(v);
            fx.Dust(new Vector2(px.x, SimWorld.GY - 10), 5, 1.2f);
            shake = Mathf.Max(shake, .12f);
        }

        void Evaluate()
        {
            state = State.Done;
            var r = sim.Result();
            LastResult = r;
            if (r.pass)
            {
                int st = SimWorld.Stars(usedCharges, Job.par, r.scratched);
                int best = Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), level + 1);
                PlayerPrefs.SetInt(BestKey, best); PlayerPrefs.Save();
                sfx.Fanfare(); cheer = 3;
                hud.ShowCard(c =>
                {
                    c.Tag($"JOB {Job.number} COMPLETE").Title("Clean demolition!").Stars(st).Body($"{usedCharges} charge{(usedCharges > 1 ? "s" : "")} used");
                    if (r.scratched) c.Body("A little rubble scratched the house: -1 star", Materials.Hex(0xffd98a), 19);
                    if (level + 1 < jobs.Count) c.Buttons(("NEXT JOB", true, () => Load(level + 1)), ("Replay", false, () => Load(level)));
                    else c.Body("That is every job for now. More are coming!").Buttons(("Replay", false, () => Load(level)));
                });
            }
            else
            {
                hud.ShowCard(c => c.Tag($"JOB {Job.number}").Title(r.houseHit ? "Oops! The house!" : "Still standing")
                    .Body(r.houseHit ? "A big block smashed into something marked PROTECT. Make the building fall away from it." : "Part of the building is above the line.")
                    .Buttons(("TRY AGAIN", true, () => Load(level))));
            }
            UpdateUi();
        }

        // ------------------------------------------------------------------ hooks for the demo/test driver

        public SimResult? LastResult { get; private set; }
        public string StateName => state.ToString();
        public bool CardOpen => hud.OverlayOpen;
        public int Level => level;
        public void TestLoad(int i) { Load(i); }
        public void TestGo() { if (hud.OverlayOpen) OnGo(); }
        public void TestDetonate() => OnDetonate();
        public void TestHelp() => OnHelp();
        /// <summary>Tap at a design-pixel point, exactly like a finger would.</summary>
        public void TestTap(Vector2 px) => Tap(px);
        public Vector2 TestBlockPx(ChargeRef r) => sim.Find(r).PosPx;
        public Vector2 TestFirstSteelPx() { foreach (var b in sim.Blocks) if (b.mat == MaterialKind.Steel) return b.PosPx; return Vector2.zero; }

        // ------------------------------------------------------------------ frame

        void FitCamera()
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float half = Mathf.Max(Hud.RefH / 200f, SimWorld.W / 200f / aspect);
            mainCamera.orthographicSize = half;
            float bottom = (SimWorld.GY - SimWorld.H - 150) / SimWorld.PPU;
            Vector2 sh = shake > 0 ? Random.insideUnitCircle * shake * .26f : Vector2.zero;
            mainCamera.transform.position = new Vector3(SimWorld.W / 2 / SimWorld.PPU + sh.x, bottom + half + sh.y, -10);
        }

        void Update()
        {
            float now = Time.unscaledTime, dt = Mathf.Min(.033f, Time.unscaledDeltaTime);
            hud.Layout();
            HandlePointer();

            if (state == State.Count)
            {
                countT += dt;
                if (countT >= .45f)
                {
                    countT -= .45f; count--;
                    if (count > 0) sfx.Beep(false);
                    else { sfx.Beep(true); StartBlast(); }
                }
            }

            float alpha = 1;
            if (state == State.Blast)
            {
                acc = Mathf.Min(acc + dt * ts, 4 * SimTuning.Step);
                while (acc >= SimTuning.Step && !sim.Finished)
                {
                    acc -= SimTuning.Step;
                    sim.Step();
                    if (ts < 1) ts = Mathf.Min(1, ts + .01f);
                }
                alpha = Mathf.Clamp01(acc / SimTuning.Step);
                if (sim.Finished) { alpha = 1; Evaluate(); }
            }

            float fdt = dt * Mathf.Max(ts, .5f);
            fx.Update(fdt);
            if (shake > 0) shake = Mathf.Max(0, shake - dt * 1.2f);
            if (cheer > 0) cheer -= dt * .5f;
            if (flashA > 0) { flashA -= dt * 5; flashSr.color = new Color(1, .97f, .9f, Mathf.Max(0, flashA)); }
            FitCamera();

            view.Tick(now, alpha, state == State.Plan, state == State.Count);
            TickCrowd(now);
            hud.GlowDetonate = tut.WantsDetonateGlow;
            var det = hud.DetonateRect;
            Vector2 detPx = new Vector2(det.anchoredPosition.x + det.sizeDelta.x / 2, SimWorld.H + 75);
            tut.Tick(sim, view, now, dt, state == State.Plan && !hud.OverlayOpen, level == 0 && state == State.Plan && charges.Count == 0 && !hud.OverlayOpen, detPx);
            hud.Tick(now, dt, state == State.Plan && charges.Count == 0 && !tut.Active && !hud.OverlayOpen, state == State.Count ? count : 0, countT / .45f);
            hud.TickPops(dt);
        }
    }
}
