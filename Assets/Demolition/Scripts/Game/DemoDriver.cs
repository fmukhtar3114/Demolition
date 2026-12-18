using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Demolition
{
    /// <summary>
    /// Scripted play-through for checking a build without a person: run the player with
    /// <c>-demoshots &lt;folder&gt;</c>. It plays the tutorial on job 1, plays the documented solution of jobs 1-5
    /// through the real tap/detonate path, saves screenshots and writes results.txt (compare with the harness report).
    /// Does nothing unless the argument is given.
    /// </summary>
    public class DemoDriver : MonoBehaviour
    {
        GameController gc;
        string dir;
        readonly StringBuilder log = new StringBuilder();
        int shot;

        public static void AttachIfRequested(GameController gc)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-demoshots")
                {
                    PlayerPrefs.DeleteAll();
                    Application.quitting += () => Debug.Log("[demo] quitting\n" + Environment.StackTrace);
                    Application.logMessageReceived += (c, st, t) => { if (t == LogType.Exception || t == LogType.Error) Debug.Log("[demo] saw " + t + ": " + c); };
                    var d = gc.gameObject.AddComponent<DemoDriver>();
                    d.gc = gc; d.dir = args[i + 1];
                    Directory.CreateDirectory(d.dir);
                }
        }

        IEnumerator Shot(string name, float wait = 0)
        {
            if (wait > 0) yield return new WaitForSecondsRealtime(wait);
            Debug.Log($"[demo] shot {name} at {Time.realtimeSinceStartup:0.0}s state={gc.StateName}");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{++shot:00}_{name}.png"));
            yield return null;
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1f);
            // job 1 tutorial
            yield return Shot("job1_tutorial_goal", .5f);
            yield return Shot("job1_tutorial_hand", 3.6f);
            var leg = gc.TestBlockPx(gc.catalog.jobs[0].solution[0]);
            gc.TestTap(leg);
            yield return Shot("job1_tutorial_detonate_glow", .6f);
            gc.TestDetonate();
            yield return Shot("job1_countdown", .3f);
            yield return WaitBlastStart();
            yield return Shot("job1_blast", .35f);
            yield return Shot("job1_collapse", 1.0f);
            yield return WaitResult(1);
            yield return Shot("job1_result", .8f);

            for (int n = 2; n <= 5; n++)
            {
                gc.TestLoad(n - 1);
                yield return Shot($"job{n}_intro", .6f);
                gc.TestGo();
                if (n == 3) { yield return Shot("job3_house_tutorial_toward", 2.2f); yield return Shot("job3_house_tutorial_away", 3.3f); gc.TestTap(Vector2.zero); yield return Shot("job3_house_tutorial_tap", 1f); }
                var job = gc.catalog.jobs[n - 1];
                foreach (var r in job.solution) gc.TestTap(gc.TestBlockPx(r));
                yield return Shot($"job{n}_planned", .4f);
                gc.TestDetonate();
                yield return WaitBlastStart();
                yield return Shot($"job{n}_blast", .5f);
                yield return WaitResult(n);
                yield return Shot($"job{n}_result", .8f);
            }
            // steel no-sign (job 12 has a steel spine)
            gc.TestLoad(11); gc.TestGo();
            yield return new WaitForSecondsRealtime(.3f);
            gc.TestTap(gc.TestFirstSteelPx());
            yield return Shot("job12_steel_nosign", .15f);
            // ? replays the tutorial
            gc.TestLoad(0); gc.TestGo(); gc.TestHelp();
            yield return Shot("job1_help_replay", .8f);

            File.WriteAllText(Path.Combine(dir, "results.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(.5f);
            Application.Quit();
        }

        IEnumerator WaitBlastStart()
        {
            float t = 0;
            while (gc.StateName != "Blast" && t < 5) { t += Time.unscaledDeltaTime; yield return null; }
        }

        IEnumerator WaitResult(int n)
        {
            float t = 0;
            while (gc.LastResult == null && t < 40) { t += Time.unscaledDeltaTime; if (Time.frameCount % 60 == 0) Debug.Log($"[demo] waiting {t:0.0}s state={gc.StateName}"); yield return null; }
            log.AppendLine($"job {n}: {(gc.LastResult.HasValue ? gc.LastResult.Value.ToString() : "TIMEOUT")}");
        }
    }
}
