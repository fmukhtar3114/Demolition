using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Demolition.View
{
    /// <summary>Optional real sound overrides; empty fields use the code-generated placeholder sounds.</summary>
    [CreateAssetMenu(menuName = "Demolition/Sound Set", fileName = "SoundSet")]
    public class SoundSet : ScriptableObject
    {
        public AudioClip boom, thud, glass, tapOn, tapOff, refuse, beep, go, fanfare, cheer;
    }

    /// <summary>Placeholder sounds synthesised at start-up, same recipes as the prototype's WebAudio code.</summary>
    public sealed class Sfx
    {
        readonly AudioSource src;
        readonly MonoBehaviour host;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        const int SR = 44100;
        public SoundSet overrides;

        public Sfx(MonoBehaviour host)
        {
            this.host = host;
            src = host.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
        }

        AudioClip Clip(string key, float dur, System.Func<int, int, float> gen)
        {
            if (clips.TryGetValue(key, out var c)) return c;
            int n = (int)(SR * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = gen(i, n);
            c = AudioClip.Create(key, n, 1, SR, false);
            c.SetData(data, 0);
            clips[key] = c;
            return c;
        }

        AudioClip Noise(string key, float dur, float freq, float vol, bool highpass)
        {
            var rnd = new System.Random(key.GetHashCode());
            float a = 1 - Mathf.Exp(-2 * Mathf.PI * freq / SR), lp = 0;
            return Clip(key, dur, (i, n) =>
            {
                float x = (float)(rnd.NextDouble() * 2 - 1) * Mathf.Pow(1 - (float)i / n, 2);
                lp += a * (x - lp);
                return (highpass ? x - lp : lp) * vol;
            });
        }

        AudioClip Tone(string key, float f0, float dur, float vol, string type, float f1 = 0)
        {
            double ph = 0;
            return Clip(key, dur, (i, n) =>
            {
                float t = (float)i / SR;
                float f = f1 > 0 ? f0 * Mathf.Pow(f1 / f0, t / dur) : f0;
                ph += f / SR;
                float frac = (float)(ph - System.Math.Floor(ph));
                float w = type == "square" ? (frac < .5f ? 1 : -1) : type == "triangle" ? 4 * Mathf.Abs(frac - .5f) - 1 : Mathf.Sin((float)(ph * 2 * System.Math.PI));
                float env = Mathf.Exp(Mathf.Log(.001f / vol) * t / dur) * vol;
                return w * env;
            });
        }

        void Play(AudioClip c, float vol = 1) { if (c != null) src.PlayOneShot(c, vol); }

        public void Boom()
        {
            if (overrides && overrides.boom) { Play(overrides.boom); return; }
            Play(Noise("boomN", 1.6f, 800, 1, false), .9f);
            Play(Tone("boomT", 80, .8f, .6f, "sine", 30));
        }
        public void Thud(float v) { if (Random.value < .5f) Play(overrides && overrides.thud ? overrides.thud : Noise("thud", .3f, 260, 1, false), Mathf.Min(.4f, v / 25f) * 2); }
        public void Glass() { if (Random.value < .35f) Play(overrides && overrides.glass ? overrides.glass : Noise("tink", .18f, 5000, .5f, true), .3f); }
        public void Click(int f) => Play(Tone("click" + f, f, .07f, .1f, "square"), 1);
        public void TapOn() { if (overrides && overrides.tapOn) Play(overrides.tapOn); else Click(700); }
        public void TapOff() { if (overrides && overrides.tapOff) Play(overrides.tapOff); else Click(300); }
        public void Refuse() { if (overrides && overrides.refuse) Play(overrides.refuse); else Click(160); }
        public void Beep(bool go) => Play(go ? (overrides && overrides.go ? overrides.go : Tone("beep1320", 1320, .15f, .12f, "square")) : (overrides && overrides.beep ? overrides.beep : Tone("beep660", 660, .15f, .12f, "square")));

        public void Fanfare()
        {
            if (overrides && overrides.fanfare) { Play(overrides.fanfare); return; }
            host.StartCoroutine(FanfareCo());
        }

        IEnumerator FanfareCo()
        {
            foreach (var f in new[] { 523, 659, 784, 1047 })
            {
                Play(Tone("tri" + f, f, .4f, .12f, "triangle"));
                yield return new WaitForSecondsRealtime(.11f);
            }
        }

        public void Prewarm()
        {
            Noise("boomN", 1.6f, 800, 1, false); Tone("boomT", 80, .8f, .6f, "sine", 30); Noise("thud", .3f, 260, 1, false);
            Noise("tink", .18f, 5000, .5f, true); Tone("click700", 700, .07f, .1f, "square"); Tone("click300", 300, .07f, .1f, "square");
            Tone("click160", 160, .07f, .1f, "square"); Tone("beep660", 660, .15f, .12f, "square"); Tone("beep1320", 1320, .15f, .12f, "square");
        }
    }
}
