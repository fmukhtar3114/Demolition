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
        /// <summary>Main button colors: yellow starts a job, green moves on, red tries again, orange is everything else.</summary>
        public static Color Yellow = Materials.Hex(0xffc62e), Green = Materials.Hex(0x2fa866), Red = Materials.Hex(0xd92f3a), Orange = Materials.Hex(0xf0562a);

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

        /// <summary>Called on every button press (click sound and a light vibration).</summary>
        public static Action Clicked;

        public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, string label, int fontSize, Action onClick, Icon? icon = null)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var lip = Image(Stretch("Lip", rt), Art.Rounded, Color.Lerp(bg, Color.black, .5f), true);
            lip.rectTransform.offsetMin = new Vector2(0, -7); lip.rectTransform.offsetMax = new Vector2(0, -7);
            var face = Image(Stretch("Face", rt), Art.ButtonFace, bg, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = face; b.transition = Selectable.Transition.None;
            rt.gameObject.AddComponent<PressButton>().Init(b, face.rectTransform);
            var c = new Vector2(.5f, .5f);
            bool bright = bg.grayscale > .65f;   // white is hard to read on yellow
            var ink = bright ? Materials.Hex(0x3a2208) : Color.white;
            if (icon.HasValue)
            {
                float d = Mathf.Min(size.y * .52f, 46);
                float x = label.Length == 0 ? 0 : -size.x / 2 + d * .5f + 22;
                Image(Rect("Icon", face.transform, c, c, new Vector2(x, 1), new Vector2(d, d)), Icons.Get(icon.Value), ink);
            }
            if (label.Length > 0)
            {
                float inset = icon.HasValue ? Mathf.Min(size.y * .52f, 46) + 22 : 0;
                var t = Text(Rect("Label", face.transform, c, c, new Vector2(inset / 2, 1), new Vector2(size.x - inset - 12, size.y)), label, fontSize, ink);
                if (!bright) DropShadow(t, new Color(0, 0, 0, .35f), 3);
            }
            b.onClick.AddListener(() => { Clicked?.Invoke(); onClick?.Invoke(); });
            return b;
        }

        /// <summary>Rounded dark panel with a thin light edge.</summary>
        public static Image Panel(RectTransform rt, Color c, bool raycast = false)
        {
            var img = Image(rt, Art.Rounded, c, raycast);
            var edge = Image(Stretch("Edge", rt), Art.RoundedEdge, new Color(1, 1, 1, .14f));
            edge.transform.SetAsFirstSibling();
            return img;
        }

        public static Sprite VerticalFade(Color top, Color bottom)
        {
            var p = new Painter(2, 64, 1);
            p.LinearRect(0, 0, 2, 64, new Vector2(0, 0), new Vector2(0, 64), top, bottom);
            return p.ToSprite(new Vector2(1, 32));
        }
    }

    /// <summary>Pushes the button face down while held and dims it while disabled.</summary>
    public sealed class PressButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        Button button; RectTransform face; CanvasGroup group; bool held;

        public void Init(Button b, RectTransform f) { button = b; face = f; group = gameObject.AddComponent<CanvasGroup>(); }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => held = true;
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => held = false;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => held = false;
        void OnDisable() => held = false;

        void LateUpdate()
        {
            float y = held && button.interactable ? -5 : 0;
            face.offsetMin = new Vector2(0, y); face.offsetMax = new Vector2(0, y);
            group.alpha = button.interactable ? 1 : .4f;
        }
    }
}
