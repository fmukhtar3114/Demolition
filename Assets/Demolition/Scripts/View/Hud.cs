using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Demolition.View
{
    /// <summary>Screen UI: top bar, charge counter, hints, countdown, bottom buttons, result cards, fake ad.</summary>
    public sealed class Hud
    {
        public const float RefW = 720, RefH = 1430;   // 1280 design area + 150 px button bar

        public Canvas canvas, overlayCanvas;
        public Button help, reset, detonate, extra;
        Text title, subJob, subPar, hint, flash, countdown;
        RectTransform chargesRow, hintPill, detonateGlow, starsRow, subRow, overlayRoot, adRoot;
        Text adCount;
        readonly List<Image> chargeIcons = new List<Image>();
        float flashLife;
        readonly CanvasScaler scaler, overlayScaler;
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        public bool OverlayOpen => overlayRoot != null && overlayRoot.gameObject.activeSelf;
        public bool AdOpen => adRoot.gameObject.activeSelf;
        public bool GlowDetonate;

        public Hud(Transform parent, Camera cam, Action onHelp, Action onReset, Action onDetonate, Action onExtra)
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
            }
            canvas = NewCanvas("Hud", parent, cam, 100, out scaler);
            var root = canvas.transform;

            // top bar
            var top = Ui.Rect("TopFade", root, new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(0, 130));
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.sizeDelta = new Vector2(0, 130);
            Ui.Image(top, Ui.VerticalFade(new Color(.047f, .031f, .094f, .85f), new Color(.047f, .031f, .094f, 0)), Color.white);
            title = Ui.Label("Title", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -18), new Vector2(460, 52), "", 40, Ui.Ink, TextAnchor.MiddleLeft);
            Ui.DropShadow(title, new Color(0, 0, 0, .5f), 3);
            subRow = Ui.Rect("Sub", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -70), new Vector2(400, 28));
            var hl = subRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleLeft; hl.spacing = 4; hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = false;
            subJob = SubText("Job");
            starsRow = Ui.Rect("Stars", subRow, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 20));
            var le = starsRow.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 62; le.preferredHeight = 20;
            for (int i = 0; i < 3; i++) Ui.Image(Ui.Rect("s", starsRow, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(i * 21, 0), new Vector2(20, 20)), Art.Star, Ui.Haz);
            subPar = SubText("Par");

            chargesRow = Ui.Rect("Charges", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -30), new Vector2(300, 40));

            hintPill = Ui.Rect("Hint", root, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -146), new Vector2(440, 40));
            Ui.Image(hintPill, Art.Rounded, new Color(.047f, .031f, .094f, .7f));
            hint = Ui.Text(Ui.Rect("T", hintPill, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(440, 40)), "Tap the building to plant a charge", 22, Color.white);

            flash = Ui.Label("Flash", root, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -196), new Vector2(680, 40), "", 26, Materials.Hex(0xffd98a));
            Ui.DropShadow(flash, new Color(0, 0, 0, .6f), 2);
            countdown = Ui.Label("Countdown", root, new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(0, -520), new Vector2(400, 300), "", 220, Ui.Haz);
            Ui.Outline(countdown, Materials.Hex(0x5a1a05), 7);

            // bottom bar
            var bar = Ui.Rect("Bar", root, new Vector2(.5f, 0), new Vector2(.5f, 0), Vector2.zero, new Vector2(RefW, 150));
            float y = 75, h = 66;
            var panel = Materials.Hex(0x241f35); var sh = Materials.Hex(0x0e0b18);
            help = Ui.Button("Help", bar, new Vector2(0, 0), new Vector2(0, .5f), new Vector2(16, y), new Vector2(60, h), panel, sh, "?", 34, onHelp);
            reset = Ui.Button("Reset", bar, new Vector2(0, 0), new Vector2(0, .5f), new Vector2(86, y), new Vector2(128, h), panel, sh, "Reset", 24, onReset);
            var detW = RefW - 16 - 60 - 10 - 128 - 10 - 170 - 10 - 16;
            detonateGlow = Ui.Rect("Glow", bar, new Vector2(0, 0), new Vector2(.5f, .5f), new Vector2(224 + detW / 2, y), new Vector2(detW + 24, h + 24));
            Ui.Image(detonateGlow, Art.Rounded, new Color(1, .78f, .18f, .6f));
            detonate = Ui.Button("Detonate", bar, new Vector2(0, 0), new Vector2(0, .5f), new Vector2(224, y), new Vector2(detW, h), Materials.Hex(0xf0562a), Materials.Hex(0x8e2208), "DETONATE", 30, onDetonate);
            extra = Ui.Button("Extra", bar, new Vector2(1, 0), new Vector2(1, .5f), new Vector2(-16, y), new Vector2(170, h), Materials.Hex(0x3fb870), Materials.Hex(0x1b5e36), "+1 charge", 24, onExtra);

            // overlays (cards, fake ad) sit above the tutorial layer
            overlayCanvas = NewCanvas("Overlay", parent, cam, 300, out overlayScaler);
            overlayRoot = Ui.Stretch("Card", overlayCanvas.transform);
            overlayRoot.gameObject.SetActive(false);
            adRoot = Ui.Stretch("Ad", overlayCanvas.transform);
            Ui.Image(adRoot, Art.White, new Color(0, 0, 0, .92f), true);
            Ui.Label("t1", adRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(600, 40), "Test ad: a rewarded video would play here", 22, new Color(.75f, .75f, .75f));
            adCount = Ui.Label("n", adRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(200, 120), "3", 90, Color.white);
            Ui.Label("t2", adRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -80), new Vector2(600, 40), "Reward arrives when it ends", 22, new Color(.75f, .75f, .75f));
            adRoot.gameObject.SetActive(false);
            Layout();
        }

        Text SubText(string n)
        {
            var t = Ui.Text(Ui.Rect(n, subRow, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 28)), "", 20, Ui.Mute, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var f = t.gameObject.AddComponent<ContentSizeFitter>(); f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return t;
        }

        static Canvas NewCanvas(string name, Transform parent, Camera cam, int order, out CanvasScaler sc)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1; c.sortingOrder = order;
            sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(RefW, RefH);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            return c;
        }

        /// <summary>Match width on tall phones, height on wide screens, so 1 canvas unit = 1 design pixel = 0.01 world units.</summary>
        public void Layout()
        {
            float m = (float)Screen.width / Screen.height > RefW / RefH ? 1 : 0;
            scaler.matchWidthOrHeight = m; overlayScaler.matchWidthOrHeight = m;
        }

        // ------------------------------------------------------------------ per job / per frame

        public void SetJob(JobData j, int total)
        {
            title.text = j.title;
            subJob.text = $"Job {j.number}  ·";
            subPar.text = $"with {j.par}";
        }

        public void SetCharges(int max, int planted, bool spent)
        {
            while (chargeIcons.Count < max)
            {
                var img = Ui.Image(Ui.Rect("c", chargesRow, new Vector2(1, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 36)), Art.ChargeIcon, Color.white);
                chargeIcons.Add(img);
            }
            for (int i = 0; i < chargeIcons.Count; i++)
            {
                var img = chargeIcons[i];
                img.gameObject.SetActive(i < max);
                img.rectTransform.anchoredPosition = new Vector2(-16 - i * 44, 0);
                img.color = new Color(1, 1, 1, i < planted || spent ? .3f : 1);
            }
        }

        public void SetButtons(bool canDetonate, bool canExtra, bool canReset, bool canHelp)
        {
            detonate.interactable = canDetonate; extra.interactable = canExtra; reset.interactable = canReset; help.interactable = canHelp;
        }

        public void Flash(string s) { flash.text = s; flashLife = 1.8f; }

        public void Tick(float now, float dt, bool showHint, int count, float countPhase)
        {
            hintPill.gameObject.SetActive(showHint);
            if (showHint) hint.color = new Color(1, 1, 1, .75f + .25f * Mathf.Sin(now * 4));
            if (flashLife > 0) { flashLife -= dt; flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.Clamp01(flashLife)); }
            flash.gameObject.SetActive(flashLife > 0);
            countdown.gameObject.SetActive(count > 0);
            if (count > 0) { countdown.text = count.ToString(); float s = 1 + (1 - countPhase) * .4f; countdown.rectTransform.localScale = new Vector3(s, s, 1); }
            detonateGlow.gameObject.SetActive(GlowDetonate);
            if (GlowDetonate) { float k = .5f + .5f * Mathf.Sin(now * Mathf.PI * 2); detonateGlow.localScale = new Vector3(1 + .03f * k, 1 + .15f * k, 1); detonateGlow.GetComponent<Image>().color = new Color(1, .78f, .18f, .25f + .5f * k); }
        }

        /// <summary>True when the screen point is over a button or an open overlay.</summary>
        public bool PointerOverUi(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, hits);
            return hits.Count > 0;
        }

        public RectTransform DetonateRect => (RectTransform)detonate.transform;

        // ------------------------------------------------------------------ cards

        public sealed class Card
        {
            internal RectTransform box; internal Hud hud;
            float y;
            void Place(RectTransform r, float h) { r.anchoredPosition = new Vector2(0, -y); r.sizeDelta = new Vector2(r.sizeDelta.x, h); y += h + 12; }
            RectTransform Row(string n, float w) => Ui.Rect(n, box, new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(w, 10));

            public Card Tag(string s)
            {
                var r = Row("Tag", 280); Place(r, 30);
                Ui.Image(r, Art.Rounded, new Color(1, 1, 1, .1f));
                Ui.Text(Ui.Stretch("t", r), s, 16, Materials.Hex(0xffd98a));
                return this;
            }
            public Card Title(string s)
            {
                var r = Row("Title", 600); Place(r, 56);
                var t = Ui.Text(r, s, 46, Ui.Haz); Ui.Outline(t, Materials.Hex(0x8a3b0d), 3); Ui.DropShadow(t, new Color(0, 0, 0, .5f), 6);
                return this;
            }
            public Card Body(string s, Color? c = null, int size = 22)
            {
                var r = Row("Body", 560); var t = Ui.Text(r, s, size, c ?? Materials.Hex(0xe8def5));
                t.fontStyle = FontStyle.Normal;
                Place(r, Mathf.Max(30, t.preferredHeight + 4));
                return this;
            }
            public Card Warn(string s)
            {
                var r = Row("Warn", 560); var t = Ui.Text(Ui.Stretch("t", r), s, 21, Color.white);
                float h = Mathf.Max(44, t.preferredHeight + 18); Place(r, h);
                var bg = Ui.Image(r, Art.Rounded, Materials.Hex(0x1fb866)); Ui.DropShadow(bg, Materials.Hex(0x0e6b3a), 3);
                t.transform.SetAsLastSibling();
                return this;
            }
            public Card Stars(int n)
            {
                var r = Row("Stars", 240); Place(r, 76);
                for (int i = 0; i < 3; i++)
                {
                    var s = Ui.Image(Ui.Rect("s", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2((i - 1) * 78, 0), new Vector2(68, 68)), Art.Star, i < n ? Ui.Haz : Materials.Hex(0x4a3f63));
                    if (i < n) { Ui.DropShadow(s, Materials.Hex(0xa45a00), 4); hud.pops.Add((s.rectTransform, .15f + i * .18f)); }
                }
                return this;
            }
            public Card Buttons(params (string label, bool primary, Action a)[] bs)
            {
                var r = Row("Buttons", 560); Place(r, 72);
                float total = 0; foreach (var b in bs) total += b.primary ? 260 : 170; total += (bs.Length - 1) * 12;
                float x = -total / 2;
                foreach (var b in bs)
                {
                    float w = b.primary ? 260 : 170;
                    Ui.Button(b.label, r, new Vector2(.5f, .5f), new Vector2(0, .5f), new Vector2(x, 0), new Vector2(w, 66),
                        b.primary ? Materials.Hex(0xf0562a) : Materials.Hex(0x241f35), b.primary ? Materials.Hex(0x8e2208) : Materials.Hex(0x0e0b18), b.label, b.primary ? 28 : 22, b.a);
                    x += w + 12;
                }
                return this;
            }
            internal void Finish() { box.sizeDelta = new Vector2(620, y); box.anchoredPosition = new Vector2(0, y / 2); }
        }

        readonly List<(RectTransform rt, float delay)> pops = new List<(RectTransform, float)>();
        float popT;

        public void ShowCard(Action<Card> build)
        {
            foreach (Transform c in overlayRoot) UnityEngine.Object.Destroy(c.gameObject);
            if (overlayRoot.GetComponent<Image>() == null)
                Ui.Image(overlayRoot, Ui.VerticalFade(new Color(.08f, .05f, .16f, .6f), new Color(.04f, .02f, .08f, .88f)), Color.white, true);
            pops.Clear(); popT = 0;
            var box = Ui.Rect("Box", overlayRoot, new Vector2(.5f, .5f), new Vector2(.5f, 1), Vector2.zero, new Vector2(620, 10));
            var card = new Card { box = box, hud = this };
            build(card);
            card.Finish();
            pops.Add((box, 0));
            overlayRoot.gameObject.SetActive(true);
            TickPops(0);
        }

        public void HideCard() => overlayRoot.gameObject.SetActive(false);

        public void TickPops(float dt)
        {
            if (!OverlayOpen) return;
            popT += dt;
            foreach (var (rt, d) in pops)
            {
                if (rt == null) continue;
                float t = Mathf.Clamp01((popT - d) / .35f);
                float s = t >= 1 ? 1 : .6f + .4f * BackOut(t);
                rt.localScale = new Vector3(s, s, 1);
            }
        }

        static float BackOut(float t) { const float c = 1.8f; t -= 1; return t * t * ((c + 1) * t + c) + 1; }

        // ------------------------------------------------------------------ fake rewarded ad (AdMob comes later)

        public void ShowAd(int n) { adRoot.gameObject.SetActive(true); adCount.text = n.ToString(); }
        public void HideAd() => adRoot.gameObject.SetActive(false);
    }
}
