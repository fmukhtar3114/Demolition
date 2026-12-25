#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Demolition
{
    /// <summary>
    /// Scripted play-through for checking a development build without a person or a window:
    /// <c>Demolition.exe -batchmode -demoshots folder [-demojobs 1-20] [-demosize 1080x2400] [-demomenus] [-demoburst 12]</c>.
    /// Plays each job's documented solution through the real tap and detonate path, renders screenshots and writes
    /// results.txt (compare it with the harness report). Left out of release builds.
    /// </summary>
    public class DemoDriver : MonoBehaviour
    {
        GameController gc;
        string dir;
        int first = 1, last = 0, w = 720, h = 1600, shot, burst;
        bool menus;
        RenderTexture rt;
        readonly StringBuilder log = new StringBuilder();

        public static void AttachIfRequested(GameController gc)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-demoshots");
            if (i < 0 || i + 1 >= a.Length) return;
            PlayerPrefs.DeleteAll();
            var d = gc.gameObject.AddComponent<DemoDriver>();
            d.gc = gc; d.dir = a[i + 1];
            for (int k = 0; k < a.Length; k++)
            {
                if (a[k] == "-demojobs") { var p = a[k + 1].Split('-'); d.first = int.Parse(p[0]); d.last = int.Parse(p[p.Length - 1]); }
                if (a[k] == "-demosize") { var p = a[k + 1].Split('x'); d.w = int.Parse(p[0]); d.h = int.Parse(p[1]); }
                if (a[k] == "-demoburst") d.burst = int.Parse(a[k + 1]);   // extra shots while the building falls
                if (a[k] == "-demomenus") d.menus = true;
            }
            Directory.CreateDirectory(d.dir);
            foreach (var f in typeof(View.SoundSet).GetFields()) if (f.FieldType == typeof(AudioClip) && !(f.GetValue(gc.soundSet) as AudioClip)) d.log.AppendLine("MISSING SOUND " + f.Name);
            d.rt = new RenderTexture(d.w, d.h, 24);
            gc.mainCamera.targetTexture = d.rt;
            Application.logMessageReceived += (c, st, t) => { if (t == LogType.Exception || t == LogType.Error) d.log.AppendLine($"{t}: {c}\n{st}"); };
        }

        IEnumerator Shot(string name, float wait = 0)
        {
            if (wait > 0) yield return new WaitForSecondsRealtime(wait);
            yield return null;
            gc.mainCamera.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{name}.png"), t.EncodeToPNG());
            Destroy(t);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(.5f);
            if (menus) yield return Menus();
            for (int n = first; n <= last; n++) yield return Job(n);
            File.WriteAllLines(Path.Combine(dir, "events.txt"), Track.Sent);
            File.WriteAllText(Path.Combine(dir, "results.txt"), log + "END\n");
            Application.Quit();
        }

        IEnumerator Menus()
        {
            yield return Shot("home_new", .5f);
            for (int i = 0; i < 12; i++) Save.Win(i, 1 + (i * 7 + 2) % 3);
            gc.Menus.Home(); yield return Shot("home_progress", .6f);
            Save.Music = false; gc.Menus.Home(); yield return Shot("home_music_off", .6f);
            gc.Menus.Map(); yield return Shot("map", .2f);
            for (int i = 12; i < 31; i++) Save.Win(i, 1 + (i * 7 + 2) % 3);
            gc.Menus.Map(); yield return Shot("map_end", .2f);
            yield return DragMap();
            gc.Menus.Settings(); yield return Shot("settings", .2f);
            PlayerPrefs.DeleteAll();
            gc.TestLoad(0);
            yield return Shot("tutorial_goal", 1.2f);
            yield return Shot("tutorial_hand", 3.2f);
            gc.TestTap(gc.TestBlockPx(gc.catalog.jobs[0].solution[0]));
            yield return Shot("tutorial_detonate", .6f);
            gc.TestPause(); yield return Shot("pause", .6f);
            gc.TestLoad(2); yield return Shot("job3_intro", .6f);
            gc.TestGo(); yield return Shot("house_tutorial", 2.2f);
            gc.TestLoad(11); gc.TestGo(); yield return null;
            gc.TestTap(gc.TestFirstSteelPx()); yield return Shot("steel_no", .15f);
            for (int kind = 1; kind <= 2; kind++)
            {
                Ads.Pretend = kind;
                gc.TestLoad(3); gc.TestGo(); int before = gc.TestCharges;
                yield return Shot("ad_offer" + kind, .4f);
                gc.TestExtra(); gc.TestExtra(); yield return new WaitForSecondsRealtime(.3f);
                bool during = gc.TestAdShowing && gc.TestCharges == before;
                yield return new WaitForSecondsRealtime(1.2f);
                gc.TestExtra(); yield return null;
                bool ok = during && !gc.TestAdShowing && gc.TestCharges == before + 1 && !AudioListener.pause;
                log.AppendLine($"pretend ad {kind}: {(ok ? "PASS" : "FAIL")} charges {before} -> {gc.TestCharges}");
                yield return Shot("ad_done" + kind, .2f);
            }
            foreach (var (kind, won, expect) in new[] { (1, 4, true), (2, 4, true), (1, 3, false), (0, 9, false) })
            {
                Ads.Pretend = kind; Save.JobsSinceAd = won;
                yield return Result(3, 99, "ad_win");
                gc.TestNext(); yield return new WaitForSecondsRealtime(.3f);
                bool shown = gc.TestAdShowing, waited = gc.Level == (shown ? 3 : 4);
                for (float t = 0; gc.TestAdShowing && t < 10; t += Time.unscaledDeltaTime) yield return null;
                yield return new WaitForSecondsRealtime(.2f);
                bool ok = shown == expect && waited && !gc.TestAdShowing && gc.Level == 4 && Save.JobsSinceAd == (expect ? 0 : won + 1);
                log.AppendLine($"pretend full-screen ad {kind} after {won + 1} jobs: {(ok ? "PASS" : "FAIL")} shown={shown} job={gc.Level + 1} counter={Save.JobsSinceAd}");
            }
            Ads.Pretend = 0; Save.JobsSinceAd = 0;
            yield return Result(3, 1, "lose");
        }

        /// <summary>Drags the Jobs screen down with the finger starting on a job button, through the real UI raycast.</summary>
        IEnumerator DragMap()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var scroll = FindAnyObjectByType<UnityEngine.UI.ScrollRect>();
            var button = (RectTransform)GameObject.Find("Job23").transform;
            var cam = scroll.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            var e = new UnityEngine.EventSystems.PointerEventData(es) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
            e.position = e.pressPosition = RectTransformUtility.WorldToScreenPoint(cam, button.TransformPoint(button.rect.center));
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(e, hits);
            var hit = hits.Count > 0 ? hits[0].gameObject : null;
            var target = hit ? UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IDragHandler>(hit) : null;
            float before = scroll.content.anchoredPosition.y;
            if (target)
            {
                e.pointerPressRaycast = e.pointerCurrentRaycast = hits[0];
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, e, UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
                e.position += new Vector2(0, -h * .3f);
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, e, UnityEngine.EventSystems.ExecuteEvents.dragHandler);
                yield return null;
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, e, UnityEngine.EventSystems.ExecuteEvents.endDragHandler);
            }
            float moved = before - scroll.content.anchoredPosition.y;
            bool onButton = hit && hit.transform.IsChildOf(button);
            log.AppendLine($"drag the Jobs screen: {(onButton && target == scroll.gameObject && moved > 100 ? "PASS" : "FAIL")} hit={(hit ? hit.name : "nothing")} moved={moved:0}");
            yield return Shot("map_dragged", .3f);
        }

        /// <summary>Plays a job with only the first charges of its solution and shows the result card.</summary>
        IEnumerator Result(int i, int charges, string name)
        {
            gc.TestLoad(i); gc.TestGo();
            foreach (var r in gc.catalog.jobs[i].solution) if (charges-- > 0) gc.TestTap(gc.TestBlockPx(r));
            gc.TestDetonate();
            for (float t = 0; gc.LastResult == null && t < 40; t += Time.unscaledDeltaTime) yield return null;
            yield return Shot(name, .9f);
        }

        IEnumerator Job(int n)
        {
            var job = gc.catalog.jobs[n - 1];
            View.Tutorial.MarkSeen(View.TutKind.Basic); View.Tutorial.MarkSeen(View.TutKind.House);
            gc.TestLoad(n - 1); gc.TestGo();
            foreach (var r in job.solution) gc.TestTap(gc.TestBlockPx(r));
            if (n > 20) { gc.TestLoad(n - 1); yield return Shot($"job{n:00}_intro", .6f); gc.TestGo(); foreach (var r in job.solution) gc.TestTap(gc.TestBlockPx(r)); }
            yield return Shot($"job{n:00}_plan", .4f);
            gc.TestDetonate();
            float t = 0;
            while (gc.StateName != "Blast" && t < 5) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Shot($"job{n:00}_blast", .6f);
            for (int i = 1; i <= burst && gc.LastResult == null; i++) yield return Shot($"job{n:00}_burst{i:00}", .18f);
            t = 0;
            while (gc.LastResult == null && t < 40) { t += Time.unscaledDeltaTime; yield return null; }
            log.AppendLine($"job {n}: {(gc.LastResult.HasValue ? gc.LastResult.Value.ToString() : "TIMEOUT")}");
            yield return Shot($"job{n:00}_result", .9f);
        }
    }
}
#endif
