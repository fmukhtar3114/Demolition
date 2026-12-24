using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
#endif

namespace Demolition
{
    /// <summary>
    /// Usage events (Firebase Analytics) and crash reports (Crashlytics). Sends only from Android phones. If Firebase cannot
    /// start, the game plays on without it. Events from before it is ready wait in a short queue.
    /// </summary>
    public static class Track
    {
        static int job; static float started; static bool open;

        /// <summary>A job is on screen and can be played.</summary>
        public static void JobStart(int number)
        {
            job = number; started = Time.unscaledTime; open = true;
            Send("level_start", ("level", number));
        }

        /// <param name="result">win, direct_hit or still_standing</param>
        public static void JobEnd(string result, int stars, int charges, bool extra)
        {
            if (!open) return;
            open = false;
            Send("level_end", ("level", job), ("success", result == "win" ? 1 : 0), ("result", result), ("stars", stars), ("charges", charges),
                ("extra", extra ? 1 : 0), ("seconds", Mathf.RoundToInt(Time.unscaledTime - started)));
        }

        /// <param name="how">ad when an ad was available, free when there was none</param>
        public static void ExtraCharge(string how) => Send("extra_charge", ("level", job), ("how", how));
        public static void FullScreenAd() => Send("full_screen_ad", ("level", job));

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>For the scripted play-through: everything that would be sent.</summary>
        public static readonly List<string> Sent = new List<string>();
#endif

        static void Send(string name, params (string key, object value)[] data)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var b = new StringBuilder(name);
            foreach (var (k, v) in data) b.Append(' ').Append(k).Append('=').Append(v);
            Sent.Add(b.ToString());
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            var p = new Parameter[data.Length];
            for (int i = 0; i < p.Length; i++) p[i] = data[i].value is int n ? new Parameter(data[i].key, (long)n) : new Parameter(data[i].key, data[i].value.ToString());
            if (state == 1) Post(name, p);
            else if (state == 0 && waiting.Count < 50) waiting.Enqueue((name, p));
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static int state;   // 0 starting, 1 ready, -1 off
        static readonly Queue<(string, Parameter[])> waiting = new Queue<(string, Parameter[])>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted || t.IsCanceled || t.Result != DependencyStatus.Available) { Off(t.IsCompletedSuccessfully ? t.Result.ToString() : t.Exception?.ToString()); return; }
                    try
                    {
                        var app = FirebaseApp.DefaultInstance;
                        Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                        state = 1;
                        while (waiting.Count > 0) { var (n, p) = waiting.Dequeue(); Post(n, p); }
                    }
                    catch (Exception e) { Off(e.Message); }
                });
            }
            catch (Exception e) { Off(e.Message); }
        }

        static void Off(string why) { state = -1; waiting.Clear(); Debug.LogWarning("Firebase is off: " + why); }

        static void Post(string name, Parameter[] p)
        {
            try { FirebaseAnalytics.LogEvent(name, p); Crashlytics.Log(name); Crashlytics.SetCustomKey("job", job.ToString()); }
            catch (Exception e) { Off(e.Message); }
        }
#endif
    }
}
