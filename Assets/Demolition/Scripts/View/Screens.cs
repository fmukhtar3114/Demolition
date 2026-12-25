using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Demolition.View
{
    /// <summary>Full-screen menus above the game: home, job map and settings. One is open at a time, or none while playing.</summary>
    public sealed class Screens
    {
        public Action<int> PlayJob;
        public Action GoHome, ProgressReset;
        /// <summary>Where Back leads: true when a job is paused behind the menu.</summary>
        public bool FromGame;
        public Action ReturnToGame;

        readonly RectTransform root;
        readonly List<JobData> jobs;
        RectTransform page, logo, play;
        Action back;
        float t;

        static readonly Color Orange = Materials.Hex(0xf0562a), Plum = Materials.Hex(0x3d3260), Green = Materials.Hex(0x2fa866), Night = Materials.Hex(0x1b1430);
        static readonly Vector2 Top = new Vector2(.5f, 1), Mid = new Vector2(.5f, .5f), Bottom = new Vector2(.5f, 0);

        public bool Open => page != null;
        /// <summary>Jobs and Settings have room for a banner at the bottom, away from their buttons.</summary>
        public bool WantsBanner { get; private set; }

        public Screens(RectTransform root, List<JobData> jobs) { this.root = root; this.jobs = jobs; }

        public void Close() { if (page != null) { page.gameObject.SetActive(false); UnityEngine.Object.Destroy(page.gameObject); } page = logo = play = null; back = null; WantsBanner = false; }

        RectTransform NewPage(string name, Color shade, Action onBack)
        {
            Close();
            page = Ui.Stretch(name, root);
            // the shade also covers the notch and gesture areas outside the safe root
            var bg = Ui.Image(Ui.Stretch("Shade", page), Art.White, shade, true);
            bg.rectTransform.offsetMin = new Vector2(-300, -300); bg.rectTransform.offsetMax = new Vector2(300, 300);
            back = onBack; t = 0;
            return page;
        }

        /// <summary>Android back button. Returns false when nothing is left to go back to.</summary>
        public bool Back() { if (back == null) return false; back(); return true; }

        void Leave() { if (FromGame) { Close(); ReturnToGame?.Invoke(); } else Home(); }

        // ------------------------------------------------------------------ home

        public void Home()
        {
            FromGame = false;
            GoHome?.Invoke();
            var p = NewPage("Home", new Color(0, 0, 0, 0), null);
            var fade = Ui.Rect("Fade", p, Bottom, Bottom, new Vector2(0, -300), new Vector2(1400, 1000));
            Ui.Image(fade, Ui.VerticalFade(new Color(.06f, .04f, .12f, 0), new Color(.06f, .04f, .12f, .97f)), Color.white);

            logo = Ui.Rect("Logo", p, Top, Mid, new Vector2(0, -225), new Vector2(700, 200));
            var name = Ui.Label("Name", logo, Mid, Mid, new Vector2(0, 22), new Vector2(700, 110), "DEMOLITION", 98, Ui.Haz);
            Ui.Outline(name, Materials.Hex(0x4a1a08), 6); Ui.DropShadow(name, Materials.Hex(0x4a1a08), 11);
            var strip = Ui.Rect("Strip", logo, Mid, Mid, new Vector2(0, -62), new Vector2(500, 48));
            Ui.Image(strip, Art.Rounded, Orange);
            Ui.Text(Ui.Stretch("t", strip), "BLAST TOWERS, SAVE HOMES", 28, Color.white);

            int next = Mathf.Min(Save.Done, jobs.Count - 1);
            bool all = Save.Done >= jobs.Count;
            play = Ui.Rect("Play", p, Bottom, Mid, new Vector2(0, 330), new Vector2(440, 124));
            Ui.Button("Btn", play, Mid, Mid, Vector2.zero, new Vector2(440, 124), Orange, Save.Done == 0 ? "PLAY" : "JOB " + (next + 1), 54, () => { if (all) Map(); else PlayJob(next); }, Icon.Play);
            Ui.Button("Jobs", p, Bottom, Mid, new Vector2(-122, 190), new Vector2(226, 88), Plum, "JOBS", 30, Map, Icon.Grid);
            Ui.Button("Settings", p, Bottom, Mid, new Vector2(122, 190), new Vector2(226, 88), Plum, "SETTINGS", 24, Settings, Icon.Gear);
            StarTotal(p, Top, new Vector2(0, -52));
            Switch(p, new Vector2(-104, 82), () => Save.Sound, v => Save.Sound = v, Icon.Sound);
            Switch(p, new Vector2(0, 82), () => Save.Music, v => Save.Music = v, Icon.Music);
            Switch(p, new Vector2(104, 82), () => Save.Vibrate, v => Save.Vibrate = v, Icon.Vibrate);
        }

        /// <summary>Icon button that turns something on or off; off shows a red slash.</summary>
        void Switch(Transform parent, Vector2 pos, Func<bool> get, Action<bool> set, Icon icon)
        {
            Button b = null; GameObject slash = null;
            void Show() { b.targetGraphic.color = get() ? Green : Plum; slash.SetActive(!get()); }
            b = Ui.Button(icon.ToString(), parent, Bottom, Mid, pos, new Vector2(88, 80), Green, "", 10, () => { set(!get()); Show(); }, icon);
            var line = Ui.Rect("Off", b.targetGraphic.transform, Mid, Mid, Vector2.zero, new Vector2(66, 9));
            Ui.Image(line, Art.White, Materials.Hex(0xff5a4a)); line.localRotation = Quaternion.Euler(0, 0, 45);
            slash = line.gameObject;
            Show();
        }

        void StarTotal(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var r = Ui.Rect("Total", parent, anchor, Mid, pos, new Vector2(190, 52));
            Ui.Image(r, Art.Rounded, new Color(0, 0, 0, .45f));
            Ui.Image(Ui.Rect("s", r, new Vector2(0, .5f), Mid, new Vector2(34, 1), new Vector2(34, 34)), Art.Star, Ui.Haz);
            Ui.Label("n", r, Mid, Mid, new Vector2(20, 0), new Vector2(140, 50), $"{Save.TotalStars(jobs.Count)} / {jobs.Count * 3}", 26, Color.white);
        }

        void Header(string s)
        {
            Ui.Button("Back", page, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(76, 76), Plum, "", 10, () => Back(), Icon.Back);
            var h = Ui.Label("Header", page, Top, Top, new Vector2(0, -24), new Vector2(440, 76), s, 48, Ui.Haz);
            Ui.Outline(h, Materials.Hex(0x4a1a08), 3);
        }

        // ------------------------------------------------------------------ job map

        public void Map()
        {
            NewPage("Map", new Color(.07f, .05f, .14f, .97f), Leave);
            Header("JOBS"); WantsBanner = true;
            StarTotal(page, new Vector2(1, 1), new Vector2(-118, -62));
            const float cell = 122, gap = 12, rowH = 250; float x0 = -(cell * 5 + gap * 4) / 2 + cell / 2;
            const float head = 140, foot = 170;   // room for the header and the banner
            var window = Ui.Stretch("Window", page); window.offsetMax = new Vector2(0, -head);
            Ui.Image(window, Art.White, new Color(0, 0, 0, 0), true);   // so a drag between the buttons scrolls too
            window.gameObject.AddComponent<RectMask2D>();
            int rows = (jobs.Count + 4) / 5;
            var grid = Ui.Rect("Grid", window, Top, Top, Vector2.zero, new Vector2(720, 10 + rows * rowH + foot));
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = grid; scroll.viewport = window; scroll.horizontal = false; scroll.scrollSensitivity = 40;
            // open at the district of the next job
            Canvas.ForceUpdateCanvases();
            float most = Mathf.Max(0, grid.sizeDelta.y - window.rect.height), at = (Mathf.Min(Save.Done, jobs.Count - 1) / 5 - 1.5f) * rowH;
            grid.anchoredPosition = new Vector2(0, Mathf.Clamp(at, 0, most));
            for (int d = 0; d * 5 < jobs.Count; d++)
            {
                var th = Art.ThemeFor(d * 5); float y = -10 - d * rowH;
                var band = Ui.Rect("Band", grid, Top, Top, new Vector2(0, y), new Vector2(696, rowH - 16));
                var tint = th.sky[1].Item2; tint.a = .55f; Ui.Panel(band, tint);
                Ui.Label("District", band, Top, Top, new Vector2(0, -12), new Vector2(640, 40), th.name, 26, Ui.Ink);
                for (int i = d * 5; i < Mathf.Min(jobs.Count, d * 5 + 5); i++)
                {
                    int job = i; bool open = Save.Unlocked(i), current = i == Save.Done; int stars = Save.Stars(i);
                    var b = Ui.Button("Job" + (i + 1), band, Top, Top, new Vector2(x0 + (i - d * 5) * (cell + gap), -62), new Vector2(cell, 146),
                        current ? Orange : open ? Plum : Night, "", 10, () => PlayJob(job));
                    b.interactable = open;
                    var face = b.targetGraphic.transform;
                    if (!open) { Ui.Image(Ui.Rect("Lock", face, Mid, Mid, new Vector2(0, 4), new Vector2(50, 50)), Icons.Get(Icon.Lock), Color.white); continue; }
                    var n = Ui.Label("N", face, Mid, Mid, new Vector2(0, 22), new Vector2(cell, 70), (i + 1).ToString(), 48, Color.white);
                    Ui.DropShadow(n, new Color(0, 0, 0, .35f), 3);
                    for (int k = 0; k < 3; k++)
                        Ui.Image(Ui.Rect("Star", face, Mid, Mid, new Vector2((k - 1) * 33, -38), new Vector2(30, 30)), Art.Star, k < stars ? Ui.Haz : new Color(0, 0, 0, .35f));
                }
            }
        }

        // ------------------------------------------------------------------ settings

        public void Settings()
        {
            NewPage("Settings", new Color(.07f, .05f, .14f, .97f), Leave);
            Header("SETTINGS"); WantsBanner = true;
            Toggle(-210, "Sound", () => Save.Sound, v => Save.Sound = v, Icon.Sound, Icon.Mute);
            Toggle(-330, "Music", () => Save.Music, v => Save.Music = v, Icon.Music, Icon.Music);
            Toggle(-450, "Vibration", () => Save.Vibrate, v => { Save.Vibrate = v; Haptics.Blast(); }, Icon.Vibrate, Icon.Vibrate);
            Ui.Button("Reset", page, Top, Mid, new Vector2(0, -620), new Vector2(440, 84), Night, "Reset progress", 28, ConfirmReset);
            Ui.Label("Version", page, Bottom, Bottom, new Vector2(0, 150), new Vector2(600, 40), $"Demolition {Application.version}", 22, Ui.Mute);
        }

        void Toggle(float y, string label, Func<bool> get, Action<bool> set, Icon on, Icon off)
        {
            var row = Ui.Rect(label, page, Top, Mid, new Vector2(0, y), new Vector2(600, 104));
            Ui.Panel(row, Materials.Hex(0x2b2246));
            var icon = Ui.Image(Ui.Rect("i", row, new Vector2(0, .5f), Mid, new Vector2(60, 0), new Vector2(52, 52)), Icons.Get(get() ? on : off), Color.white);
            Ui.Label("l", row, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(108, 0), new Vector2(300, 60), label, 32, Ui.Ink, TextAnchor.MiddleLeft);
            Button b = null; Text txt = null;
            void Show() { bool v = get(); b.targetGraphic.color = v ? Green : Plum; txt.text = v ? "ON" : "OFF"; icon.sprite = Icons.Get(v ? on : off); }
            b = Ui.Button("b", row, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-18, 2), new Vector2(140, 70), Green, "ON", 28, () => { set(!get()); Show(); });
            txt = b.GetComponentInChildren<Text>();
            Show();
        }

        void ConfirmReset()
        {
            NewPage("Confirm", new Color(.07f, .05f, .14f, .98f), Settings);
            Ui.Label("q", page, Mid, Mid, new Vector2(0, 150), new Vector2(620, 70), "Start over?", 52, Ui.Haz);
            Ui.Label("d", page, Mid, Mid, new Vector2(0, 60), new Vector2(560, 90), "All stars and unlocked jobs will be erased.", 28, Ui.Ink);
            Ui.Button("No", page, Mid, Mid, new Vector2(0, -50), new Vector2(400, 92), Green, "KEEP MY STARS", 32, Settings);
            Ui.Button("Yes", page, Mid, Mid, new Vector2(0, -170), new Vector2(400, 80), Night, "Erase everything", 26, () => { Save.ResetProgress(jobs.Count); ProgressReset?.Invoke(); });
        }

        public void Tick(float dt)
        {
            if (page == null) return;
            t += dt;
            if (logo != null) { float k = Mathf.Clamp01(t / .45f), s = 1 + (1 - k) * (1 - k) * .5f; logo.localScale = new Vector3(s, s, 1); logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f) * 1.2f); }
            if (play != null) { float s = 1 + .025f * Mathf.Sin(t * 4); play.localScale = new Vector3(s, s, 1); }
        }
    }
}
