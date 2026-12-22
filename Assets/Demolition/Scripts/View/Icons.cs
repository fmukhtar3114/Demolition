using System.Collections.Generic;
using UnityEngine;

namespace Demolition.View
{
    public enum Icon { Play, Pause, Home, Grid, Gear, Replay, Lock, Sound, Mute, Music, Vibrate, Back, Help }

    /// <summary>White UI icons on a 64 x 64 canvas, drawn once.</summary>
    public static class Icons
    {
        static readonly Dictionary<Icon, Sprite> cache = new Dictionary<Icon, Sprite>();

        public static Sprite Get(Icon i)
        {
            if (!cache.TryGetValue(i, out var s) || s == null) cache[i] = s = Draw(i);
            return s;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static List<Vector2> Arc(float cx, float cy, float r, float from, float to)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= 20; i++) { float a = Mathf.Lerp(from, to, i / 20f) * Mathf.Deg2Rad; l.Add(V(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
            return l;
        }

        static Sprite Draw(Icon i)
        {
            var p = new Painter(64, 64, 2); var w = Color.white;
            switch (i)
            {
                case Icon.Play: p.Poly(new[] { V(19, 11), V(53, 32), V(19, 53) }, w); break;
                case Icon.Pause: p.RoundRect(16, 12, 12, 40, 4, w); p.RoundRect(36, 12, 12, 40, 4, w); break;
                case Icon.Home:
                    p.Poly(new[] { V(32, 9), V(58, 33), V(50, 33), V(50, 54), V(38, 54), V(38, 38), V(26, 38), V(26, 54), V(14, 54), V(14, 33), V(6, 33) }, w); break;
                case Icon.Grid:
                    for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) p.RoundRect(11 + x * 23, 11 + y * 23, 19, 19, 5, w);
                    break;
                case Icon.Gear:
                    p.Ring(32, 32, 14, 10, w);
                    for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; p.Line(32 + Mathf.Cos(a) * 18, 32 + Mathf.Sin(a) * 18, 32 + Mathf.Cos(a) * 23, 32 + Mathf.Sin(a) * 23, 9, w); }
                    break;
                case Icon.Replay:
                    p.Line(Arc(32, 34, 18, -40, 235), 7, w); p.Poly(new[] { V(34, 20), V(56, 28), V(54, 7) }, w); break;
                case Icon.Lock:
                    p.Line(Arc(32, 25, 11, 180, 360), 6, w); p.Line(21, 25, 21, 32, 6, w); p.Line(43, 25, 43, 32, 6, w); p.RoundRect(14, 29, 36, 26, 6, w); break;
                case Icon.Sound: Speaker(p); p.Line(Arc(34, 32, 11, -45, 45), 5, w); p.Line(Arc(34, 32, 21, -45, 45), 5, w); break;
                case Icon.Mute: Speaker(p); p.Line(42, 24, 57, 40, 5, w); p.Line(57, 24, 42, 40, 5, w); break;
                case Icon.Music:
                    p.Ellipse(19, 48, 9, 7.5f, w); p.Ellipse(46, 43, 9, 7.5f, w); p.Line(26, 48, 26, 17, 5, w); p.Line(52.5f, 43, 52.5f, 11, 5, w);
                    p.Poly(new[] { V(23.5f, 14), V(55, 7), V(55, 19), V(23.5f, 26) }, w); break;
                case Icon.Vibrate:
                    p.StrokeRoundRect(22, 11, 20, 42, 5, 5, w); p.Line(12, 22, 12, 42, 5, w); p.Line(52, 22, 52, 42, 5, w);
                    p.Line(4, 27, 4, 37, 4, w); p.Line(60, 27, 60, 37, 4, w); break;
                case Icon.Back: p.Line(new[] { V(38, 13), V(19, 32), V(38, 51) }, 9, w); break;
                case Icon.Help:
                    p.Line(Arc(32, 23, 11, 180, 390), 7, w); p.Line(new[] { V(41, 29), V(32, 36), V(32, 42) }, 7, w); p.Circle(32, 54, 4.5f, w); break;
            }
            return p.ToSprite(new Vector2(32, 32));
        }

        static void Speaker(Painter p) => p.Poly(new[] { V(8, 24), V(17, 24), V(31, 11), V(31, 53), V(17, 40), V(8, 40) }, Color.white);
    }
}
