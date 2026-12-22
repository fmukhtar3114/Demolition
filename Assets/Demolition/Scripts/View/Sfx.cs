using UnityEngine;

namespace Demolition.View
{
    /// <summary>Plays effects on a few rotating voices (so each can have its own pitch) and fades between two music tracks.</summary>
    public sealed class Sfx
    {
        const float MusicVolume = .38f;
        readonly SoundSet set;
        readonly AudioSource[] voices = new AudioSource[10];
        readonly AudioSource music;
        AudioClip wanted;
        int next;
        float duck, lastThud, lastGlass;

        public Sfx(MonoBehaviour host, SoundSet set)
        {
            this.set = set;
            for (int i = 0; i < voices.Length; i++) voices[i] = NewSource(host);
            music = NewSource(host);
            music.loop = true; music.volume = 0; music.priority = 0;
        }

        static AudioSource NewSource(MonoBehaviour host)
        {
            var s = host.gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0;
            return s;
        }

        void Play(AudioClip c, float vol = 1, float pitch = 1, float delay = 0)
        {
            if (c == null || !Save.Sound) return;
            var s = voices[next]; next = (next + 1) % voices.Length;
            s.clip = c; s.volume = vol; s.pitch = pitch;
            if (delay > 0) s.PlayDelayed(delay); else s.Play();
        }

        public void Boom()
        {
            Play(Random.value < .5f ? set.boom1 : set.boom2, 1, Random.Range(.92f, 1.06f));
            duck = 2.5f;
        }

        /// <summary>Long rumble of the building coming down.</summary>
        public void Collapse() => Play(set.collapse, .8f, Random.Range(.95f, 1.05f), .25f);

        public void Thud(float speed)
        {
            if (Time.unscaledTime - lastThud < .07f) return;
            lastThud = Time.unscaledTime;
            Play(set.thud, Mathf.Clamp(speed / 25f, .15f, .8f), Random.Range(.8f, 1.15f));
        }

        public void Glass()
        {
            if (Time.unscaledTime - lastGlass < .09f) return;
            lastGlass = Time.unscaledTime;
            Play(set.glass, .4f, Random.Range(.85f, 1.2f));
        }

        public void Button() => Play(set.button, .7f);
        public void Plant() => Play(set.plant, .9f);
        public void Unplant() => Play(set.unplant, .8f);
        public void Refuse() => Play(set.refuse, .8f);
        public void Beep(bool go) => Play(go ? set.go : set.beep, .7f);
        public void Lose() { Play(set.lose, .8f); duck = 1.5f; }

        /// <summary>Jingle, cheering crowd, and one rising chime as each star lands.</summary>
        public void Win(int stars)
        {
            Play(set.win, .8f); Play(set.cheer, .7f); duck = 2.5f;
            for (int i = 0; i < stars; i++) Play(set.star, .6f, 1 + i * .122f, .3f + i * .18f);
        }

        public void Music(bool menu) => wanted = menu ? set.musicMenu : set.musicGame;

        /// <summary>Fades music in and out, and lowers it under blasts and jingles.</summary>
        public void Tick(float dt)
        {
            duck = Mathf.Max(0, duck - dt);
            bool swap = music.clip != wanted;
            float target = !Save.Music || swap ? 0 : MusicVolume * (duck > 0 ? .3f : 1);
            music.volume = Mathf.MoveTowards(music.volume, target, dt * .8f);
            if (swap && music.volume <= 0) music.clip = wanted;
            if (Save.Music && music.clip != null && !music.isPlaying) music.Play();
            else if (!Save.Music && music.isPlaying && music.volume <= 0) music.Pause();
        }
    }
}
