using System.IO;
using Demolition.View;
using UnityEditor;
using UnityEngine;

namespace Demolition.EditorTools
{
    /// <summary>Draws the app icon: a leaning tower and a blast at sunset. Design space is 432 x 432.</summary>
    static class IconArt
    {
        const float S = 432;
        static Color C(int rgb) => Materials.Hex(rgb);

        public static Texture2D Save(string path, bool background, bool foreground)
        {
            var p = new Painter(S, S, 1024 / S);
            if (background)
            {
                var sky = new (float, Color)[] { (0, C(0x3a2168)), (.45f, C(0xb6487a)), (.8f, C(0xff8a4c)), (1, C(0xffc46b)) };
                p.RectShaded(0, 0, S, S, (x, y) => Painter.Gradient(sky, y / S));
                var ray = C(0xffe9a8); ray.a = .16f;
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6, b = a + .24f; var o = new Vector2(216, 310);
                    p.Poly(new[] { o, o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 600, o + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 600 }, ray);
                }
            }
            if (foreground)
            {
                Tower(p);
                Burst(p, 200, 306, 78, C(0x5a1a05)); Burst(p, 200, 306, 70, C(0xff5a24)); Burst(p, 200, 306, 50, C(0xffc62e)); Burst(p, 200, 306, 29, C(0xfff6d8));
            }
            File.WriteAllBytes(path, Encode(p, foreground && !background));
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static byte[] Encode(Painter p, bool alpha)
        {
            var t = p.ToTexture(false, true);
            var o = new Texture2D(p.W, p.H, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            o.SetPixels(t.GetPixels()); o.Apply();
            var png = o.EncodeToPNG();
            Object.DestroyImmediate(t); Object.DestroyImmediate(o);
            return png;
        }

        static void Burst(Painter p, float cx, float cy, float r, Color c)
        {
            var pts = new Vector2[22];
            for (int i = 0; i < 22; i++) { float a = i * Mathf.PI / 11 - .2f, q = i % 2 == 0 ? r : r * .66f; pts[i] = new Vector2(cx + Mathf.Cos(a) * q, cy + Mathf.Sin(a) * q); }
            p.Poly(pts, c);
        }

        /// <summary>Tower tipping to the right around its base.</summary>
        static void Tower(Painter p)
        {
            const float deg = 16; float a = deg * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector2 R(float x, float y) => new Vector2(206 + x * ca - y * sa, 312 + x * sa + y * ca);
            void Q(float x, float y, float w, float h, Color c) => p.Poly(new[] { R(x, y), R(x + w, y), R(x + w, y + h), R(x, y + h) }, c);
            var ink = C(0x2a1638);
            Q(-58, -216, 116, 222, ink);
            for (int f = 0; f < 4; f++)
            {
                float y = -208 + f * 53;
                Q(-50, y, 100, 45, C(0xe9e1d3)); Q(34, y, 16, 45, C(0xc3b7a4));
                for (int i = 0; i < 2; i++) { Q(-40 + i * 40, y + 9, 31, 27, C(0x3b4f78)); Q(-37 + i * 40, y + 12, 25, 21, (f + i) % 2 == 0 ? C(0xffcf6e) : C(0x9fd2f5)); }
            }
        }
    }
}
