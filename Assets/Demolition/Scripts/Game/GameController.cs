using System.Collections;
using System.Collections.Generic;
using Demolition.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Demolition
{
    /// <summary>
    /// Runs the game: menus, job flow, input, countdown, fixed-step physics with visual slow-mo, juice and result cards.
    /// Physics is advanced only through SimWorld.Step (exactly 1/60 s per step). Slow-mo changes how many steps run per
    /// real second, never the step itself, so the result of a plan does not depend on frame rate or slow-mo.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        public JobCatalog catalog;
        public Camera mainCamera;
        [Tooltip("Optional real art. Empty fields use the code-drawn placeholders.")]
        public ArtSet artSet;
        public SoundSet soundSet;

        enum State { Plan, Count, Blast, Done }

        List<JobData> jobs;
        int level, maxC, usedCharges, count, simCounter;
        bool extraUsed, paused, adShowing;
        State state;
        SimWorld sim; Scene simScene; JobView view;
        Hud hud; Screens screens; Fx fx; Sfx sfx; Tutorial tut; Canvas worldCanvas; Ads ads;
        readonly List<SimBlock> charges = new List<SimBlock>();
        float acc, ts = 1, shake, flashA, cheer, countT;
        SpriteRenderer flashSr;
        Transform world;
        SpriteRenderer sky;
        readonly List<(SpriteRenderer body, float x, float phase, int look)> crowd = new List<(SpriteRenderer, float, float, int)>();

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
            sfx = new Sfx(this, soundSet);
            ads = new Ads();
            hud = new Hud(transform, mainCamera, OnPause, OnHelp, OnReset, OnDetonate, OnExtra);
            Ui.Clicked = () => { sfx.Button(); Haptics.Tap(); };
            screens = new Screens(hud.menuRoot, jobs)
            {
                PlayJob = PlayJob, GoHome = ShowTitle, ReturnToGame = ShowPause,
                ProgressReset = () => screens.Home(),
            };
            tut = new Tutorial(world, worldCanvas);

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            DemoDriver.AttachIfRequested(this);
#endif
            screens.Home();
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
            sky = S("Sky", Art.Background(0), -100, new Vector2(-80, SimWorld.GY), Color.white);
            S("Ground", Art.Ground, -90, new Vector2(0, SimWorld.GY), Color.white);
            var deep = S("GroundDeep", Art.White, -91, new Vector2(SimWorld.W / 2, SimWorld.GY + 900), Materials.Hex(0x2a1e18));
            deep.transform.localScale = new Vector3(1200 / 4f, 1000 / 4f, 1);
            for (float x = -96; x < SimWorld.W + 80; x += 56) S("stripe", Art.GroundStripe, 85, new Vector2(x, SimWorld.GY), Color.white);
            var band = S("band", Art.White, 85, new Vector2(SimWorld.W / 2, SimWorld.GY + 19), Materials.Hex(0x1e1a24));
            band.transform.localScale = new Vector3(1000 / 4f, 6 / 4f, 1);
            for (int i = 0; i < 17; i++)
            {
                float x = i * 44 + Random.Range(-7f, 7f) + 8, size = Random.Range(.9f, 1.12f); int look = Random.Range(0, Art.CrowdLooks);
                var body = S("fan", Art.Person(look, false), 90 + i % 2, new Vector2(x, SimWorld.H + 4 - i % 2 * 8), Color.white);
                body.transform.localScale = new Vector3(size, size, 1);
                crowd.Add((body, x, Random.Range(0f, .9f), look));
            }
            flashSr = S("Flash", Art.White, 95, new Vector2(SimWorld.W / 2, SimWorld.H / 2), new Color(1, .97f, .9f, 0));
            flashSr.transform.localScale = new Vector3(3000 / 4f, 4000 / 4f, 1);
        }

        void TickCrowd(float now)
        {
            for (int i = 0; i < crowd.Count; i++)
            {
                var p = crowd[i];
                float j = cheer > 0 ? Mathf.Abs(Mathf.Sin(now * 10 + p.phase * 9)) * 16 * Mathf.Min(1, cheer) : Mathf.Abs(Mathf.Sin(now * 1.5f + p.phase * 9)) * 2;
                p.body.sprite = Art.Person(p.look, cheer > 0);
                p.body.transform.localPosition = SimWorld.ToWorld(p.x, SimWorld.H + 4 - i % 2 * 8 - j);
            }
        }

        // ------------------------------------------------------------------ job flow

        JobData Job => jobs[level];

        void PlayJob(int i) { screens.Close(); hud.Visible = true; Load(i); SetTitleLook(false); Track.JobStart(Job.number); }

        /// <summary>The title shows only the building: no target line, no crowd behind the buttons.</summary>
        void SetTitleLook(bool title) { sfx.Music(title); view.ShowLine(!title); foreach (var p in crowd) p.body.enabled = !title; }

        /// <summary>The title screen shows the next job's building behind the logo.</summary>
        void ShowTitle()
        {
            paused = false;
            Load(Mathf.Min(Save.Done, jobs.Count - 1), false);
            hud.HideCard(); hud.Visible = false; SetTitleLook(true);
        }

        void OnPause()
        {
            if (state == State.Blast || state == State.Count || hud.OverlayOpen || screens.Open) return;
            ShowPause();
        }

        void ShowPause()
        {
            paused = true;
            hud.ShowCard(c => c.Tag($"JOB {Job.number}").Title("Paused").Buttons(
                ("RESUME", Ui.Orange, Icon.Play, Resume),
                ("Jobs", null, Icon.Grid, () => { screens.FromGame = true; screens.Map(); }),
                ("Settings", null, Icon.Gear, () => { screens.FromGame = true; screens.Settings(); }),
                ("Home", null, Icon.Home, () => { hud.HideCard(); screens.Home(); })));
        }

        void Resume() { paused = false; hud.HideCard(); }

        /// <summary>Android back button (Escape on a keyboard).</summary>
        void OnBack()
        {
            if (screens.Open) { if (!screens.Back()) Application.Quit(); }
            else if (paused) Resume();
            else if (hud.OverlayOpen) { hud.HideCard(); screens.Home(); }
            else OnPause();
        }

        void Load(int i, bool intro = true)
        {
            paused = false;
            level = i;
            tut.Cancel();
            if (view != null) view.Destroy();
            if (simScene.IsValid()) SceneManager.UnloadSceneAsync(simScene);
            simScene = SceneManager.CreateScene($"Sim{simCounter++}", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            sim = new SimWorld(Job, i, simScene);
            sky.sprite = Art.Background(i); mainCamera.backgroundColor = Art.ThemeFor(i).Top;
            view = new JobView(sim, world, worldCanvas, fx, sfx);
            sim.Blasted += OnBlast;
            sim.GroundThud += OnThud;
            charges.Clear();
            fx.Clear();
            LastResult = null;
            maxC = Job.maxCharges; extraUsed = false; state = State.Plan;
            acc = 0; ts = 1; flashA = 0; cheer = 0; count = 0;
            hud.SetJob(Job, jobs.Count);
            if (!intro) { UpdateUi(); return; }
            if (level == 0 && !Tutorial.Seen(TutKind.Basic)) { hud.HideCard(); tut.Start(TutKind.Basic, Time.unscaledTime); }
            else ShowIntro();
            UpdateUi();
        }

        TutKind KindHere => sim.Protected.Count > 0 ? TutKind.House : TutKind.Basic;

        void ShowIntro()
        {
            var j = Job;
            bool steel = false, cracked = false;
            foreach (var b in sim.Blocks) { steel |= b.mat == MaterialKind.Steel && b.part != BlockPart.Ball; cracked |= b.dmg != null; }
            hud.ShowCard(c =>
            {
                c.Tag($"JOB {j.number} OF {jobs.Count}").Title(j.title).Body(j.hint);
                if (sim.Protected.Count > 0) c.Warn("Don't let rubble hit anything marked PROTECT!");
                if (steel) c.Body("Blue steel blocks cannot take charges.", Materials.Hex(0xffd98a), 23);
                if (cracked) c.Body("Cracked blocks are weak spots. A charge there blasts harder.", Materials.Hex(0xffd98a), 23);
                c.Body($"{j.maxCharges} charges  ·  3 stars with {j.par}");
                c.Buttons(("LET'S GO", Ui.Yellow, Icon.Play, OnGo));
            });
        }

        void OnGo()
        {
            hud.HideCard();
            var k = KindHere;
            if ((level == 0 || sim.Protected.Count > 0) && !Tutorial.Seen(k)) tut.Start(k, Time.unscaledTime);
        }

        void UpdateUi()
        {
            hud.SetButtons(state == State.Plan && charges.Count > 0, state == State.Plan && !extraUsed && !ads.Showing,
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
            if (screens.Open || hud.OverlayOpen || state != State.Plan) return;
            if (hud.PointerOverUi(screen)) return;
            Vector2 w = mainCamera.ScreenToWorldPoint(screen);
            Tap(SimWorld.ToPx(w));
        }

        void Tap(Vector2 px)
        {
            if (screens.Open || hud.OverlayOpen || state != State.Plan) return;
            if (tut.Active)
            {
                if (tut.step == 0) { tut.Step(1, Time.unscaledTime); return; }
                if (tut.step == 2) return;
            }

            for (int i = 0; i < charges.Count; i++)
                if ((charges[i].PosPx - px).magnitude < 34) { charges.RemoveAt(i); sfx.Unplant(); UpdateUi(); return; }

            var hit = sim.BlockAt(px);
            if (hit == null) return;
            if (!hit.Chargeable)
            {
                if (hit.mat == MaterialKind.Gas) hud.Flash("Too risky! Blast something close to it.");
                else if (hit.mat == MaterialKind.Glass) hud.Flash("Glass can't hold a charge. Blast close to it.");
                else if (hit.part == BlockPart.Ball) hud.Flash("Blast the anchor below the ball.");
                tut.ShowNoSign(hit); sfx.Refuse(); return; }
            if (charges.Contains(hit)) { charges.Remove(hit); sfx.Unplant(); UpdateUi(); return; }
            if (charges.Count >= maxC) { hud.Flash("No charges left. Tap one to move it."); return; }
            charges.Add(hit); Haptics.Tap();
            if (tut.Active && tut.step == 1) { if (tut.kind == TutKind.Basic) tut.Step(2, Time.unscaledTime); else tut.End(); }
            sfx.Plant();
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
            if (extraUsed || state != State.Plan || ads.Showing) return;
            // No ad available (offline, no ids yet, none to show): the charge is free, so nobody gets stuck.
            if (!ads.Ready) { GiveExtra("free"); return; }
            var forSim = sim;
            void Give() { if (sim == forSim && !extraUsed) GiveExtra("ad"); }
            ads.Show(Give, Give);
        }

        void GiveExtra(string how)
        {
            Track.ExtraCharge(how);
            maxC++; extraUsed = true; hud.Flash("+1 charge!");
            UpdateUi();
        }

        // ------------------------------------------------------------------ blast

        void StartBlast()
        {
            state = State.Blast; ts = .28f; acc = 0;
            sim.Detonate(charges);
            sfx.Collapse();
            UpdateUi();
        }

        void OnBlast(BlastInfo b)
        {
            shake = b.gas ? .8f : .5f; flashA = .5f;
            if (b.gas) fx.Fireball(b.px); else fx.Explosion(b.px);
            sfx.Boom();
            Haptics.Blast();
        }

        void OnThud(Vector2 px, float v)
        {
            sfx.Thud(v);
            fx.Dust(new Vector2(px.x, SimWorld.GY - 10), 5, 1.2f);
            shake = Mathf.Max(shake, .12f);
            if (v > 12) Haptics.Thud();
        }

        void Evaluate()
        {
            state = State.Done;
            var r = sim.Result();
            LastResult = r;
            if (r.pass)
            {
                int st = SimWorld.Stars(usedCharges, Job.par, r.scratched);
                Save.Win(level, st); Save.JobsSinceAd++;
                Track.JobEnd("win", st, usedCharges, extraUsed);
                sfx.Win(st); cheer = 3;
                hud.ShowCard(c =>
                {
                    c.Tag($"JOB {Job.number} COMPLETE").Title(st == 3 ? "Perfect blast!" : st == 2 ? "Nice work!" : "It's down!").Stars(st).Body($"{usedCharges} charge{(usedCharges > 1 ? "s" : "")} used");
                    if (usedCharges > Job.par) c.Body($"3 stars: use {Job.par} or fewer", Materials.Hex(0xffd98a), 23);
                    if (r.scratched) c.Body("A little rubble scratched something you protect: -1 star", Materials.Hex(0xffd98a), 23);
                    if (level + 1 < jobs.Count) c.Buttons(("NEXT JOB", Ui.Green, Icon.Play, () => LeaveWin(Next)), ("Again", null, Icon.Replay, () => LeaveWin(Again)), ("Jobs", null, Icon.Grid, () => LeaveWin(OpenMap)));
                    else c.Body("You brought down every building in town!").Buttons(("ALL JOBS", Ui.Orange, Icon.Grid, () => LeaveWin(OpenMap)), ("Again", null, Icon.Replay, () => LeaveWin(Again)));
                });
            }
            else
            {
                Track.JobEnd(r.houseHit ? "direct_hit" : "still_standing", 0, usedCharges, extraUsed);
                hud.ShowCard(c => c.Tag($"JOB {Job.number}").Title(r.houseHit ? "Oops! Direct hit!" : "Still standing")
                    .Body(r.houseHit ? "A big block smashed into something marked PROTECT. Make the building fall away from it." : "Part of the building is above the line.")
                    .Buttons(("TRY AGAIN", Ui.Red, Icon.Replay, Retry), ("Jobs", null, Icon.Grid, OpenMap)));
                sfx.Lose();
            }
            UpdateUi();
        }

        void Next() { Load(level + 1); Track.JobStart(Job.number); }
        void Again() { Load(level); Track.JobStart(Job.number); }

        /// <summary>Goes on from the win card, with a full-screen ad first after every few completed jobs. If none is ready, it waits for the next win.</summary>
        void LeaveWin(System.Action go)
        {
            if (ads.Showing) return;
            if (Save.JobsSinceAd < ads.JobsPerInterstitial || !ads.InterstitialReady) { go(); return; }
            Save.JobsSinceAd = 0;
            Track.FullScreenAd();
            ads.ShowInterstitial(go);
        }

        void Retry() { Load(level, false); hud.HideCard(); Track.JobStart(Job.number); }
        void OpenMap() { hud.HideCard(); screens.Home(); screens.Map(); }

        // ------------------------------------------------------------------ hooks for the demo/test driver

        public SimResult? LastResult { get; private set; }
        public string StateName => state.ToString();
        public bool CardOpen => hud.OverlayOpen;
        public int Level => level;
        public void TestLoad(int i) { PlayJob(i); }
        public Screens Menus => screens;
        public void TestExtra() => OnExtra();
        public void TestNext() => LeaveWin(Next);
        public int TestCharges => maxC;
        public bool TestAdShowing => ads.Showing;
        public void TestPause() => OnPause();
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
            float aspect = (float)mainCamera.pixelWidth / Mathf.Max(1, mainCamera.pixelHeight);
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
            ads.Tick(); ads.Banner(screens.WantsBanner); hud.ShowAdTag(ads.Ready && !extraUsed);
            if (adShowing != ads.Showing) { adShowing = ads.Showing; UpdateUi(); }
            HandlePointer();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();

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
            Vector2 detPx = SimWorld.ToPx(hud.DetonateWorld);
            bool planning = state == State.Plan && !hud.OverlayOpen && !screens.Open;
            tut.Tick(sim, view, now, dt, planning, planning && level == 0 && state == State.Plan && charges.Count == 0, detPx);
            hud.Tick(now, dt, state == State.Plan && charges.Count == 0 && !tut.Active && !hud.OverlayOpen, state == State.Count ? count : 0, countT / .45f);
            hud.TickPops(dt);
            sfx.Tick(dt);
            screens.Tick(dt);
        }
    }
}
