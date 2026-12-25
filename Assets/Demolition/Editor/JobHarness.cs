using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Demolition.EditorTools
{
    /// <summary>
    /// Simulates jobs headless with the same SimWorld the game uses. Checks for every job:
    ///  1. the documented solution gives 3 stars (pass, no scratch),
    ///  2. the same plan replays bit-identically,
    ///  3. every plan with one charge fewer than par fails,
    /// and suggests a target line half-way between the best fewer-charge result and the solution.
    /// Menu: Demolition/Harness. Batch: -executeMethod Demolition.EditorTools.JobHarness.Batch -jobs 1-5 [-tune] [-count] [-create]
    /// </summary>
    public static class JobHarness
    {
        public const string CatalogPath = "Assets/Demolition/Jobs/JobCatalog.asset";

        public static JobCatalog LoadCatalog() => AssetDatabase.LoadAssetAtPath<JobCatalog>(CatalogPath);

        static T WithScene<T>(Func<Scene, T> f)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try { return f(scene); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        public static SimResult Simulate(JobData job, int levelIndex, IList<ChargeRef> refs)
        {
            return WithScene(scene =>
            {
                var w = new SimWorld(job, levelIndex, scene);
                var cs = new List<SimBlock>();
                foreach (var r in refs)
                {
                    var b = w.Find(r);
                    if (b == null) throw new Exception($"Job {job.number}: no leg at {r}");
                    cs.Add(b);
                }
                w.Detonate(cs);
                return w.RunToEnd();
            });
        }

        public static SimResult SimulateIdx(JobData job, int levelIndex, IList<int> idx, out long hash)
        {
            long h = 0;
            var r = WithScene(scene =>
            {
                var w = new SimWorld(job, levelIndex, scene);
                w.Detonate(idx.Select(i => w.AllBlocks[i]).ToList());
                var res = w.RunToEnd();
                h = w.PoseHash();
                return res;
            });
            hash = h;
            return r;
        }

        public static List<SimBlock> Candidates(JobData job, int levelIndex, out List<string> names)
        {
            var ns = new List<string>();
            var list = WithScene(scene =>
            {
                var w = new SimWorld(job, levelIndex, scene);
                var c = w.Blocks.Where(b => b.Chargeable).ToList();
                foreach (var b in c) ns.Add(b.ToString());
                return c;
            });
            names = ns;
            return list;
        }

        static int[] SolutionIdx(JobData job, int levelIndex) => WithScene(scene =>
        {
            var w = new SimWorld(job, levelIndex, scene);
            return job.solution.Select(r => w.Find(r)?.index ?? -1).ToArray();
        });

        public class Report
        {
            public JobData job;
            public SimResult solution;
            public bool deterministic;
            public int fewerPlans, fewerPasses;
            public float bestFewerTop = float.NegativeInfinity;
            public string bestFewerPlan = "-";
            public int parPlans = -1, parClean = -1;
            public float suggestedLine = float.NaN;
            public bool ok;
            public string note;
            public double seconds;
            public int robustRuns, robustPasses;
            public float worstTop;
            public bool stable;
        }

        static IEnumerable<int[]> Combos(int n, int k)
        {
            if (k == 0) { yield return new int[0]; yield break; }
            var a = Enumerable.Range(0, k).ToArray();
            while (true)
            {
                yield return (int[])a.Clone();
                int i = k - 1;
                while (i >= 0 && a[i] == n - k + i) i--;
                if (i < 0) yield break;
                a[i]++;
                for (int j = i + 1; j < k; j++) a[j] = a[j - 1] + 1;
            }
        }

        static long Choose(int n, int k) { long r = 1; for (int i = 1; i <= k; i++) r = r * (n - k + i) / i; return r; }

        public const float LineMargin = 25f;
        /// <summary>The rubble pile may be at most ~260 px tall: a line higher than this means the building did not really come down.</summary>
        public const float MinLine = 890f;
        static bool robust = true;

        static readonly float[] Nudges = { 0.999f, 0.9995f, 1.0005f, 1.001f };

        public static Report Verify(JobData job, int levelIndex, bool countParPlans)
        {
            var t0 = DateTime.Now;
            var rep = new Report { job = job };
            var sol = SolutionIdx(job, levelIndex);
            if (sol.Any(i => i < 0)) { rep.note = "solution names a block that does not exist"; return rep; }
            rep.solution = SimulateIdx(job, levelIndex, sol, out var h1);
            SimulateIdx(job, levelIndex, sol, out var h2);
            rep.deterministic = h1 == h2;

            // Chaos check: nudge gravity by a hair (stands in for float differences on other CPUs) and replay.
            var runs = new List<SimResult> { rep.solution };
            if (robust)
            {
                float g0 = SimTuning.Gravity;
                try { foreach (var f in Nudges) { SimTuning.Gravity = g0 * f; runs.Add(SimulateIdx(job, levelIndex, sol, out _)); } }
                finally { SimTuning.Gravity = g0; }
            }
            rep.worstTop = runs.Min(r => r.topPx);
            bool anyBad = runs.Any(r => r.houseHit || r.scratched);

            // The building must stand on its own once it is made dynamic (no charges anywhere).
            float staticTop = 0, freeTop = 0;
            WithScene(scene => { var w = new SimWorld(job, levelIndex, scene); staticTop = w.TopPx(); w.Detonate(new List<SimBlock>()); w.RunToEnd(); freeTop = w.TopPx(); return 0; });
            rep.stable = Mathf.Abs(freeTop - staticTop) < 8f;

            var cand = Candidates(job, levelIndex, out _);
            var idx = cand.Select(c => c.index).ToArray();
            int k = job.par - 1;
            if (k == 0) { rep.bestFewerTop = staticTop; rep.bestFewerPlan = "(no charges)"; }
            else foreach (var combo in Combos(idx.Length, k))
            {
                var plan = combo.Select(i => idx[i]).ToArray();
                var r = SimulateIdx(job, levelIndex, plan, out _);
                rep.fewerPlans++;
                if (r.pass) rep.fewerPasses++;
                if (!r.houseHit && r.topPx > rep.bestFewerTop) { rep.bestFewerTop = r.topPx; rep.bestFewerPlan = string.Join("+", plan); }
            }

            if (countParPlans && Choose(idx.Length, job.par) <= 3000)
            {
                rep.parPlans = 0; rep.parClean = 0;
                foreach (var combo in Combos(idx.Length, job.par))
                {
                    var r = SimulateIdx(job, levelIndex, combo.Select(i => idx[i]).ToArray(), out _);
                    rep.parPlans++;
                    if (r.pass && r.stars == 3) rep.parClean++;
                }
            }

            // Line: a little above the worst replay's rubble (margin for other devices), but below the best
            // fewer-charge result so that one charge fewer always fails.
            if (!anyBad && rep.worstTop > rep.bestFewerTop && rep.worstTop - Mathf.Min(LineMargin, (rep.worstTop - rep.bestFewerTop) / 2f) >= MinLine)
                rep.suggestedLine = Mathf.Round(rep.worstTop - Mathf.Min(LineMargin, (rep.worstTop - rep.bestFewerTop) / 2f));

            rep.robustRuns = runs.Count;
            rep.robustPasses = runs.Count(r => r.topPx >= job.line && !r.houseHit && !r.scratched);
            var s = rep.solution;
            rep.ok = s.pass && s.stars == 3 && rep.deterministic && rep.fewerPasses == 0 && rep.stable && rep.robustPasses == rep.robustRuns;
            var notes = new List<string>();
            if (!s.pass) notes.Add(s.houseHit ? "solution HITS a protected object" : "solution leaves rubble above the line");
            else if (s.stars < 3) notes.Add("solution scratches a protected object");
            if (!rep.deterministic) notes.Add("replay is NOT identical");
            if (!rep.stable) notes.Add("building falls without any charge");
            if (rep.fewerPasses > 0) notes.Add($"{rep.fewerPasses} plan(s) with {k} charge(s) pass");
            if (rep.robustPasses < rep.robustRuns) notes.Add($"only {rep.robustPasses}/{rep.robustRuns} nudged replays give 3 stars");
            if (float.IsNaN(rep.suggestedLine)) notes.Add("no safe line separates the solution from fewer-charge plans");
            rep.note = notes.Count == 0 ? "OK" : string.Join("; ", notes);
            rep.seconds = (DateTime.Now - t0).TotalSeconds;
            return rep;
        }

        public static string Format(Report r)
        {
            var j = r.job;
            var sb = new StringBuilder();
            sb.Append($"| {j.number} | {j.title} | {j.line:0} | {j.par} | {string.Join(" + ", j.solution)} | ");
            sb.Append($"{(r.solution.pass ? r.solution.stars + "★" : "FAIL")} top {r.solution.topPx:0} (worst {r.worstTop:0}){(r.solution.scratched ? " scratch" : "")}{(r.solution.houseHit ? " HIT" : "")} | ");
            sb.Append($"{r.fewerPasses}/{r.fewerPlans} pass, best top {r.bestFewerTop:0} | ");
            sb.Append(r.parPlans >= 0 ? $"{r.parClean}/{r.parPlans}" : "-");
            sb.Append($" | {(float.IsNaN(r.suggestedLine) ? "-" : r.suggestedLine.ToString("0"))} | {(r.deterministic ? "yes" : "NO")} | {r.robustPasses}/{r.robustRuns} | {(r.ok ? "✅" : "❌")} {r.note} |");
            return sb.ToString();
        }

        public const string TableHeader =
            "| # | Job | Line | Par | Solution | Solution result | One charge fewer | Clean 3★ plans | Suggested line | Same replay | Nudged replays 3★ | Verdict |\n" +
            "|---|---|---|---|---|---|---|---|---|---|---|---|";

        /// <summary>Verify, and with tune=true move the line to the suggested value first (then verify again) and save.</summary>
        public static List<Report> Run(IEnumerable<int> jobNumbers, bool tune, bool count, Action<string> log)
        {
            var cat = LoadCatalog();
            if (cat == null) throw new Exception("No job catalog. Run Demolition/Setup/Create Job Assets first.");
            var reps = new List<Report>();
            foreach (var n in jobNumbers)
            {
                int li = cat.jobs.FindIndex(j => j != null && j.number == n);
                if (li < 0) continue;
                var job = cat.jobs[li];
                var r = Verify(job, li, count && !tune);
                if (tune && !float.IsNaN(r.suggestedLine) && Math.Abs(r.suggestedLine - job.line) > 0.5f)
                {
                    log?.Invoke($"Job {n}: line {job.line} -> {r.suggestedLine}");
                    job.line = r.suggestedLine;
                    r = Verify(job, li, count);
                }
                else if (tune && count) r = Verify(job, li, true);
                job.verified = r.ok;
                job.harnessNote = $"{DateTime.Now:yyyy-MM-dd}: {r.note} (solution top {r.solution.topPx:0}, best fewer {r.bestFewerTop:0})";
                EditorUtility.SetDirty(job);
                reps.Add(r);
                log?.Invoke(Format(r) + $"  [{r.seconds:0.0}s]");
            }
            AssetDatabase.SaveAssets();
            return reps;
        }

        static void SetTuning(string name, float v)
        {
            var f = typeof(SimTuning).GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (f == null || f.IsLiteral) throw new Exception("Unknown tunable " + name);
            f.SetValue(null, f.FieldType == typeof(int) ? (object)(int)v : v);
        }

        /// <summary>
        /// -sweep "BlockFriction=0.3,0.6;BlockSideKick=0.15,0.5" -jobs 1-5 : tries every combination, prints how many
        /// jobs become separable (solution clean and better than any fewer-charge plan).
        /// </summary>
        public static void Sweep(string spec, IEnumerable<int> jobs, StringBuilder sb)
        {
            var axes = spec.Split(';').Select(a => a.Split('=')).Select(a => (name: a[0].Trim(), vals: a[1].Split(',').Select(float.Parse).ToArray())).ToList();
            var cat = LoadCatalog();
            var jobList = jobs.ToList();
            int total = axes.Aggregate(1, (n, a) => n * a.vals.Length);
            sb.AppendLine("| " + string.Join(" | ", axes.Select(a => a.name)) + " | separable | margin | per job (worstTop/bestFewer) |");
            for (int c = 0; c < total; c++)
            {
                int rem = c; var vals = new float[axes.Count];
                for (int a = 0; a < axes.Count; a++) { vals[a] = axes[a].vals[rem % axes[a].vals.Length]; rem /= axes[a].vals.Length; SetTuning(axes[a].name, vals[a]); }
                int good = 0; float margin = 0; var per = new List<string>();
                foreach (var n in jobList)
                {
                    int li = cat.jobs.FindIndex(j => j.number == n);
                    var r = Verify(cat.jobs[li], li, false);
                    bool sep = !float.IsNaN(r.suggestedLine) && r.stable;
                    if (sep) good++;
                    if (sep) margin += r.worstTop - r.bestFewerTop;
                    per.Add($"{n}:{(sep ? "ok" : !r.stable ? "unstable" : r.solution.houseHit ? "HIT" : r.solution.scratched ? "scr" : "no")} {r.worstTop:0}/{r.bestFewerTop:0}");
                }
                var line = "| " + string.Join(" | ", vals.Select(v => v.ToString("0.###"))) + $" | {good}/{jobList.Count} | {margin:0} | {string.Join(", ", per)} |";
                sb.AppendLine(line); Debug.Log(line);
            }
        }

        static IEnumerable<int> ParseJobs(string s)
        {
            foreach (var part in s.Split(','))
            {
                var p = part.Split('-');
                int a = int.Parse(p[0]), b = p.Length > 1 ? int.Parse(p[1]) : a;
                for (int i = a; i <= b; i++) yield return i;
            }
        }

        public static void Batch()
        {
            var args = Environment.GetCommandLineArgs();
            string jobs = "1-5"; bool tune = false, count = false; string outPath = "Docs/harness-report.md", sweep = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-jobs" && i + 1 < args.Length) jobs = args[i + 1];
                if (args[i] == "-tune") tune = true; if (args[i] == "-create") ProjectSetup.CreateJobAssets();
                if (args[i] == "-count") count = true;
                if (args[i] == "-out" && i + 1 < args.Length) outPath = args[i + 1];
                if (args[i] == "-set" && i + 1 < args.Length) { var kv = args[i + 1].Split('='); SetTuning(kv[0], float.Parse(kv[1])); }
                if (args[i] == "-sweep" && i + 1 < args.Length) sweep = args[i + 1];
            }
            if (sweep != null)
            {
                var sw = new StringBuilder($"# Sweep {sweep} on jobs {jobs}\n\n");
                try { Sweep(sweep, ParseJobs(jobs), sw); } catch (Exception e) { sw.AppendLine("ERROR " + e); }
                File.WriteAllText(outPath, sw.ToString());
                EditorApplication.Exit(0);
                return;
            }
            var sb = new StringBuilder();
            sb.AppendLine($"# Harness report ({DateTime.Now:yyyy-MM-dd HH:mm})\n");
            sb.AppendLine($"Jobs {jobs}, tune={tune}. Physics: fixed 1/60 s step, Unity 2D physics, fresh physics world per attempt.\n");
            sb.AppendLine(TableHeader);
            int exit = 0;
            try
            {
                var reps = Run(ParseJobs(jobs), tune, count, Debug.Log);
                foreach (var r in reps) { sb.AppendLine(Format(r)); if (!r.ok) exit = 2; }
            }
            catch (Exception e) { Debug.LogException(e); sb.AppendLine("ERROR: " + e); exit = 1; }
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log(sb.ToString());
            EditorApplication.Exit(exit);
        }

        /// <summary>-executeMethod ...Explore -job 2 : ranks every par-charge plan (clean ones) by worst-case rubble top.</summary>
        public static void Explore()
        {
            var args = Environment.GetCommandLineArgs(); int n = 1, k = -1;
            for (int i = 0; i < args.Length; i++) { if (args[i] == "-job") n = int.Parse(args[i + 1]); if (args[i] == "-k") k = int.Parse(args[i + 1]); }
            var cat = LoadCatalog(); int li = cat.jobs.FindIndex(j => j.number == n); var job = cat.jobs[li];
            if (k < 0) k = job.par;
            var cand = Candidates(job, li, out var names);
            var idx = cand.Select(c => c.index).ToArray();
            var res = new List<(int[] plan, SimResult r)>();
            foreach (var combo in Combos(idx.Length, k)) { var plan = combo.Select(i => idx[i]).ToArray(); res.Add((plan, SimulateIdx(job, li, plan, out _))); }
            var sb = new StringBuilder($"Job {n} {job.title}: {res.Count} plans with {k} charges\n");
            float g0 = SimTuning.Gravity;
            foreach (var (plan, r) in res.Where(x => !x.r.houseHit && !x.r.scratched).OrderByDescending(x => x.r.topPx).Take(10))
            {
                float worst = r.topPx; bool bad = false;
                foreach (var f in Nudges) { SimTuning.Gravity = g0 * f; var rr = SimulateIdx(job, li, plan, out _); worst = Mathf.Min(worst, rr.topPx); bad |= rr.houseHit || rr.scratched; }
                SimTuning.Gravity = g0;
                sb.AppendLine($"top {r.topPx:0} worst {worst:0}{(bad ? " (nudge hits/scratches)" : "")}: " + string.Join(" + ", plan.Select(i => names[Array.IndexOf(idx, i)])));
            }
            File.WriteAllText("Logs/explore.txt", sb.ToString());
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// -executeMethod ...Search -jobs 21-35 [-ks 1,2] [-lib] [-out file] : for each job, how it behaves alone and the best clean plans
        /// with 1..par charges. -lib reads the layouts straight from JobLibrary, so they can be tried before assets exist.
        /// </summary>
        public static void Search()
        {
            var args = Environment.GetCommandLineArgs(); string jobs = "21-35", outPath = "Logs/search.txt"; bool lib = false; string ks = null;
            for (int i = 0; i < args.Length; i++) { if (args[i] == "-jobs") jobs = args[i + 1]; if (args[i] == "-out") outPath = args[i + 1]; if (args[i] == "-lib") lib = true; if (args[i] == "-ks") ks = args[i + 1]; }
            var list = lib ? JobLibrary.CreateAll() : LoadCatalog().jobs;
            var sb = new StringBuilder();
            foreach (var n in ParseJobs(jobs))
            {
                int li = list.FindIndex(j => j.number == n); if (li < 0) continue; var job = list[li];
                try
                {
                    WithScene(scene => { var w = new SimWorld(job, li, scene); float a = w.TopPx(); w.Detonate(new List<SimBlock>()); w.RunToEnd(); sb.AppendLine($"## {n} {job.title}: top {a:0}, left alone {w.TopPx():0} ({w.Blocks.Count} blocks)"); return 0; });
                    var cand = Candidates(job, li, out var names); var idx = cand.Select(c => c.index).ToArray();
                    foreach (int k in ks != null ? ks.Split(',').Select(int.Parse) : Enumerable.Range(1, job.par))
                    {
                        var res = new List<(int[] plan, SimResult r)>();
                        foreach (var combo in Combos(idx.Length, k)) { var plan = combo.Select(i => idx[i]).ToArray(); res.Add((plan, SimulateIdx(job, li, plan, out _))); }
                        var free = res.Where(x => !x.r.houseHit).ToList();
                        sb.AppendLine($"  {k} charge(s): {res.Count} plans, {res.Count - free.Count} hit something, best top {(free.Count > 0 ? free.Max(x => x.r.topPx) : 0):0}");
                        float g0 = SimTuning.Gravity;
                        foreach (var (plan, r) in free.Where(x => !x.r.scratched).OrderByDescending(x => x.r.topPx).Take(8))
                        {
                            float worst = r.topPx; bool bad = false;
                            foreach (var f in Nudges) { SimTuning.Gravity = g0 * f; var rr = SimulateIdx(job, li, plan, out _); worst = Mathf.Min(worst, rr.topPx); bad |= rr.houseHit || rr.scratched; }
                            SimTuning.Gravity = g0;
                            sb.AppendLine($"    top {r.topPx:0} worst {worst:0}{(bad ? " BAD NUDGE" : "")}: " + string.Join(" + ", plan.Select(i => names[Array.IndexOf(idx, i)])));
                        }
                        var tops = free.Select(x => x.r.topPx).OrderByDescending(x => x).ToList();
                        if (tops.Count > 0) sb.AppendLine("    spread: " + string.Join(" ", Enumerable.Range(0, 10).Select(q => tops[q * (tops.Count - 1) / 9].ToString("0"))));
                    }
                }
                catch (Exception e) { sb.AppendLine($"## {n} ERROR {e}"); }
                File.WriteAllText(outPath, sb.ToString());
            }
            EditorApplication.Exit(0);
        }

        /// <summary>-executeMethod ...Dump -job 2 : prints every block's final pose for the documented solution.</summary>
        public static void Dump()
        {
            var args = Environment.GetCommandLineArgs(); int n = 1;
            for (int i = 0; i < args.Length; i++) if (args[i] == "-job") n = int.Parse(args[i + 1]);
            var cat = LoadCatalog(); int li = cat.jobs.FindIndex(j => j.number == n); var job = cat.jobs[li];
            var sb = new StringBuilder();
            WithScene(scene =>
            {
                var w = new SimWorld(job, li, scene);
                foreach (var b in w.Blocks) sb.AppendLine($"start {b} at {b.PosPx}");
                var cs = job.solution.Select(w.Find).ToList();
                sb.AppendLine("charges: " + string.Join(", ", cs));
                w.Detonate(cs);
                while (!w.Finished) { w.Step(); if (w.StepN % 60 == 0) sb.AppendLine($"t={w.StepN / 60}s top={w.TopPx():0}"); }
                foreach (var b in w.Blocks) sb.AppendLine($"end {b} at {b.PosPx} rot {b.rb.rotation:0} sleeping {b.rb.IsSleeping()}");
                sb.AppendLine(w.Result().ToString());
                return 0;
            });
            File.WriteAllText("Logs/dump.txt", sb.ToString());
            EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- menu

        [MenuItem("Demolition/Harness/Verify jobs 1-5")]
        static void MenuVerify15() => MenuRun(Enumerable.Range(1, 5), false);
        [MenuItem("Demolition/Harness/Verify all jobs")]
        static void MenuVerifyAll() => MenuRun(Enumerable.Range(1, LoadCatalog().jobs.Count), false);
        [MenuItem("Demolition/Harness/Tune lines for jobs 1-5")]
        static void MenuTune15() => MenuRun(Enumerable.Range(1, 5), true);

        static void MenuRun(IEnumerable<int> jobs, bool tune)
        {
            var sb = new StringBuilder(TableHeader + "\n");
            foreach (var r in Run(jobs, tune, false, null)) sb.AppendLine(Format(r));
            Debug.Log(sb.ToString());
        }

        [MenuItem("Demolition/Harness/Simulate selected job's solution")]
        static void MenuSimSelected()
        {
            var job = Selection.activeObject as JobData;
            var cat = LoadCatalog();
            if (job == null || cat == null) { Debug.LogWarning("Select a JobData asset first."); return; }
            Debug.Log($"Job {job.number} {job.title}: {Simulate(job, cat.jobs.IndexOf(job), job.solution)}");
        }
    }
}
