using System;
using UnityEngine;
using UnityEngine.UI;

namespace Demolition.View
{
    /// <summary>Small helpers for building uGUI in code (keeps the scene file trivial and merge-friendly).</summary>
    public static class Ui
    {
        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null) font = Art.overrides && Art.overrides.font ? Art.overrides.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color Ink = Materials.Hex(0xfff6ea), Haz = Materials.Hex(0xffc62e), Mute = Materials.Hex(0xd8c9f0);

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(RectTransform rt, Sprite s, Color c, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c; img.raycastTarget = raycast;
            if (s != null && s.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Text Text(RectTransform rt, string s, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string s, int fontSize, Color c, TextAnchor align = TextAnchor.MiddleCenter)
            => Text(Rect(name, parent, anchor, pivot, pos, size), s, fontSize, c, align);

        public static void Outline(Graphic g, Color c, float d = 2)
        {
            var o = g.gameObject.AddComponent<Outline>(); o.effectColor = c; o.effectDistance = new Vector2(d, -d);
        }

        public static void DropShadow(Graphic g, Color c, float y)
        {
            var o = g.gameObject.AddComponent<Shadow>(); o.effectColor = c; o.effectDistance = new Vector2(0, -y);
        }

        public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Color shadow, string label, int fontSize, Action onClick)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var img = Image(rt, Art.Rounded, bg, true);
            DropShadow(img, shadow, 5);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.pressedColor = new Color(.85f, .85f, .85f); cb.disabledColor = new Color(.45f, .45f, .45f, .8f); b.colors = cb;
            var t = Text(Rect("Label", rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 2), size), label, fontSize, Color.white);
            DropShadow(t, new Color(0, 0, 0, .35f), 2);
            b.onClick.AddListener(() => onClick?.Invoke());
            return b;
        }

        public static Sprite VerticalFade(Color top, Color bottom)
        {
            var p = new Painter(2, 64, 1);
            p.LinearRect(0, 0, 2, 64, new Vector2(0, 0), new Vector2(0, 64), top, bottom);
            return p.ToSprite(new Vector2(1, 32));
        }
    }
}
