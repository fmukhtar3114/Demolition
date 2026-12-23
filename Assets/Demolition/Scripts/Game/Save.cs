using UnityEngine;

namespace Demolition
{
    /// <summary>Player progress and settings, kept in PlayerPrefs.</summary>
    public static class Save
    {
        const string DoneKey = "demoBest", StarKey = "demoStars_", SoundKey = "demoSound", MusicKey = "demoMusic", VibrateKey = "demoVibrate", AdKey = "demoJobsSinceAd";

        /// <summary>How many jobs in a row are complete; the next one is unlocked.</summary>
        public static int Done => PlayerPrefs.GetInt(DoneKey, 0);
        public static bool Unlocked(int index) => index <= Done;
        public static int Stars(int index) => PlayerPrefs.GetInt(StarKey + index, 0);

        public static int TotalStars(int jobs)
        {
            int n = 0;
            for (int i = 0; i < jobs; i++) n += Stars(i);
            return n;
        }

        /// <summary>Stores a win. Returns true when it beats the earlier star count.</summary>
        public static bool Win(int index, int stars)
        {
            bool better = stars > Stars(index);
            if (better) PlayerPrefs.SetInt(StarKey + index, stars);
            if (index + 1 > Done) PlayerPrefs.SetInt(DoneKey, index + 1);
            PlayerPrefs.Save();
            return better;
        }

        /// <summary>Completed jobs since the last full-screen ad.</summary>
        public static int JobsSinceAd
        {
            get => PlayerPrefs.GetInt(AdKey, 0);
            set { PlayerPrefs.SetInt(AdKey, value); PlayerPrefs.Save(); }
        }

        public static bool Sound
        {
            get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
            set { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Music
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
            set { PlayerPrefs.SetInt(MusicKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Vibrate
        {
            get => PlayerPrefs.GetInt(VibrateKey, 1) == 1;
            set { PlayerPrefs.SetInt(VibrateKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Clears jobs, stars and tutorial flags. Sound, music and vibration choices stay.</summary>
        public static void ResetProgress(int jobs)
        {
            PlayerPrefs.DeleteKey(DoneKey);
            for (int i = 0; i < jobs; i++) PlayerPrefs.DeleteKey(StarKey + i);
            View.Tutorial.ForgetSeen();
            PlayerPrefs.Save();
        }
    }
}
