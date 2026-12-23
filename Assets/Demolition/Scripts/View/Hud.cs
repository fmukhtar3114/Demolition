using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Demolition.View
{
    /// <summary>Screen UI: top bar, charge counter, hints, countdown, bottom buttons, result cards.</summary>
    public sealed class Hud
    {
        public const float RefW = 720, RefH = 1430;   // 1280 design area + 150 px button bar

        public Canvas canvas, overlayCanvas;
        public Button pause, help, reset, detonate, extra;
        GameObject adTag;
        public RectTransform menuRoot;
        RectTransform safeRoot, topFade;
        Text title, subJob, subPar, hint, flash, countdown;
        RectTransform chargesRow, hintPill, detonateGlow, starsRow, subRow, overlayRoot;
        readonly List<Image> chargeIcons = new List<Image>();
        float flashLife;
        readonly CanvasScaler scaler, overlayScaler;
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        public bool OverlayOpen => overlayRoot != null && overlayRoot.gameObject.activeSelf;
        public bool GlowDetonate;

        public Hud(Transform parent, Camera cam, Action onPause, Action onHelp, Action onReset, Action onDetonate, Action onExtra)
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
            }
            canvas = NewCanvas("Hud", parent, cam, 100, out scaler);
            safeRoot = Ui.Stretch("Safe", canvas.transform);
            Transform root = safeRoot;

            // top bar
            var top = Ui.Rect("TopFade", canvas.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(0, 130));
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.sizeDelta = new Vector2(0, 220);
            top.SetAsFirstSibling();
            Ui.Image(top, Ui.VerticalFade(new Color(.047f, .031f, .094f, .85f), new Color(.047f, .031f, .094f, 0)), Color.white);
            title = Ui.Label("Title", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, -20), new Vector2(400, 48), "", 36, Ui.Ink, TextAnchor.MiddleLeft);
            pause = Ui.Button("Pause", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -22), new Vector2(70, 70), Materials.Hex(0x3d3260), "", 10, onPause, Icon.Pause);
            Ui.DropShadow(title, new Color(0, 0, 0, .5f), 3);
            subRow = Ui.Rect("Sub", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(106, -67), new Vector2(400, 28));
            var hl = subRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleLeft; hl.spacing = 4; hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = false;
            subJob = SubText("Job");
            starsRow = Ui.Rect("Stars", subRow, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 20));
            var le = starsRow.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 62; le.preferredHeight = 20;
            for (int i = 0; i < 3; i++) Ui.Image(Ui.Rect("s", starsRow, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(i * 21, 0), new Vector2(20, 20)), Art.Star, Ui.Haz);
            subPar = SubText("Par");

            chargesRow = Ui.Rect("Charges", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -34), new Vector2(300, 40));

            hintPill = Ui.Rect("Hint", root, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -146), new Vector2(440, 40));
            Ui.Image(hintPill, Art.Rounded, new Color(.047f, .031f, .094f, .78f));
            hint = Ui.Text(Ui.Rect("T", hintPill, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(440, 40)), "Tap the building to plant a charge", 22, Color.white);

            flash = Ui.Label("Flash", root, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -196), new Vector2(680, 40), "", 26, Materials.Hex(0xffd98a));
            Ui.DropShadow(flash, new Color(0, 0, 0, .6f), 2);
            countdown = Ui.Label("Countdown", root, new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(0, -520), new Vector2(400, 300), "", 220, Ui.Haz);
            Ui.Outline(countdown, Materials.Hex(0x5a1a05), 7);

            // bottom bar
            var bar = Ui.Rect("Bar", root, new Vector2(.5f, 0), new Vector2(.5f, 0), Vector2.zero, new Vector2(RefW, 150));
            float y = 78, h = 78;
            var panel = Materials.Hex(0x3d3260);
            help = Ui.Button("Help", bar, new Vector2(0, 0), new Vector2(0, .5f), new Vector2(18, y), new Vector2(76, h), panel, "", 10, onHelp, Icon.Help);
            reset = Ui.Button("Reset", bar, new Vector2(0, 0), new Vector2(0, .5f), new Vector2(104, y), new Vector2(76, h), panel, "", 10, onReset, Icon.Replay);
            const float detX = 192, detW = 346;
            detonateGlow = Ui.Rect("Glow", bar, new Vector2(0, 0), new Vector2(.5f, .5f), new Vector2(detX + detW / 2, y), new Vector2(detW + 24, h + 24));
            Ui.Image(detonateGlow, Art.Rounded, new Color(1, .78f, .18f, .6f));
            detonate = Ui.Button("Detonate", bar, new Vector2(0, 0), new Vector2(0, .5f), new Vector2(detX, y), new Vector2(detW, h), Materials.Hex(0xf0562a), "DETONATE", 42, onDetonate);
            extra = Ui.Button("Extra", bar, new Vector2(1, 0), new Vector2(1, .5f), new Vector2(-18, y), new Vector2(152, h), Materials.Hex(0x2fa866), "+1", 38, onExtra);
            var ex = extra.targetGraphic.transform;
            ex.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(-28, 1);
            Ui.Image(Ui.Rect("Icon", ex, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(36, 1), new Vector2(36, 41)), Art.ChargeIcon, Color.white);
            var tag = Ui.Rect("AdTag", ex, new Vector2(1, 1), new Vector2(1, .5f), new Vector2(6, 2), new Vector2(50, 28));
            Ui.Image(tag, Art.Rounded, Ui.Yellow);
            Ui.Text(Ui.Stretch("t", tag), "AD", 19, Materials.Hex(0x3a2208));
            adTag = tag.gameObject; adTag.SetActive(false);

            // overlays (menus, cards) sit above the tutorial layer
            overlayCanvas = NewCanvas("Overlay", parent, cam, 300, out overlayScaler);
            overlayRoot = Ui.Stretch("Card", overlayCanvas.transform);
            overlayRoot.gameObject.SetActive(false);
            menuRoot = Ui.Stretch("Menus", overlayCanvas.transform);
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
            float m = (float)canvas.worldCamera.pixelWidth / canvas.worldCamera.pixelHeight > RefW / RefH ? 1 : 0;
            scaler.matchWidthOrHeight = m; overlayScaler.matchWidthOrHeight = m;
            // keep buttons clear of the notch and the gesture bar
            var sa = Screen.safeArea; float k = canvas.scaleFactor;
            float top = (Screen.height - sa.yMax) / k, bottom = Mathf.Max(0, sa.yMin / k - 24);
            safeRoot.offsetMax = menuRoot.offsetMax = new Vector2(0, -top);
            safeRoot.offsetMin = menuRoot.offsetMin = new Vector2(0, bottom);
        }

        // ------------------------------------------------------------------ per job / per frame

        public bool Visible { set => canvas.enabled = value; }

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
            pause.interactable = canReset;
            detonate.interactable = canDetonate; extra.interactable = canExtra; reset.interactable = canReset; help.interactable = canHelp;
        }

        /// <summary>Marks the +1 button when pressing it plays an ad.</summary>
        public void ShowAdTag(bool on) { if (adTag.activeSelf != on) adTag.SetActive(on); }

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

        public Vector3 DetonateWorld => ((RectTransform)detonate.transform).TransformPoint(((RectTransform)detonate.transform).rect.center);

        // ------------------------------------------------------------------ cards

        public sealed class Card
        {
            internal RectTransform box; internal Hud hud;
            float y = 34;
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
            public Card Body(string s, Color? c = null, int size = 26)
            {
                var r = Row("Body", 530); var t = Ui.Text(r, s, size, c ?? Materials.Hex(0xe8def5));
                t.fontStyle = FontStyle.Normal;
                Place(r, Mathf.Max(30, t.preferredHeight + 4));
                return this;
            }
            public Card Warn(string s)
            {
                var r = Row("Warn", 540); var t = Ui.Text(Ui.Rect("t", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(510, 40)), s, 24, Color.white);
                float h = Mathf.Max(44, t.preferredHeight + 18); Place(r, h);
                var bg = Ui.Image(r, Art.Rounded, Materials.Hex(0x1f8f55));
                return this;
            }
            public Card Stars(int n)
            {
                var r = Row("Stars", 330); Place(r, 118);
                for (int i = 0; i < 3; i++)
                {
                    var s = Ui.Image(Ui.Rect("s", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2((i - 1) * 108, i == 1 ? 8 : -6), i == 1 ? new Vector2(112, 112) : new Vector2(92, 92)), Art.Star, i < n ? Ui.Haz : Materials.Hex(0x4a3f63));
                    if (i < n) { Ui.DropShadow(s, Materials.Hex(0xa45a00), 4); hud.pops.Add((s.rectTransform, .15f + i * .18f)); }
                }
                return this;
            }
            /// <summary>Buttons with a color are wide main buttons; the ones without go in a row of small buttons under them.</summary>
            public Card Buttons(params (string label, Color? main, Icon icon, Action a)[] bs)
            {
                y += 8; int small = 0;
                foreach (var b in bs) if (!b.main.HasValue) small++;
                foreach (var b in bs)
                    if (b.main.HasValue)
                    {
                        var r = Row("Main", 420); Place(r, 96);
                        Ui.Button(b.label, r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(420, 92), b.main.Value, b.label, 38, b.a, b.icon);
                    }
                if (small == 0) return this;
                var row = Row("Small", 540); Place(row, 82); const float w = 172, gap = 12; float x = -(small * w + (small - 1) * gap) / 2; 
                foreach (var b in bs)
                    if (!b.main.HasValue)
                    {
                        Ui.Button(b.label, row, new Vector2(.5f, .5f), new Vector2(0, .5f), new Vector2(x, 0), new Vector2(w, 76), Materials.Hex(0x4a3d74), b.label, 21, b.a, b.icon);
                        x += w + gap;
                    }
                return this;
            }
            internal void Finish()
            {
                y += 22;
                Ui.Panel(Ui.Stretch("Panel", box), Materials.Hex(0x2a2047)).transform.SetAsFirstSibling();
                box.sizeDelta = new Vector2(620, y); box.anchoredPosition = new Vector2(0, y / 2);
            }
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

    }
}
