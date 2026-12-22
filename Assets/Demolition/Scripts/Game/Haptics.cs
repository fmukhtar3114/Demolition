using UnityEngine;

namespace Demolition
{
    /// <summary>Short vibration pulses. Does nothing off Android or when switched off in Settings.</summary>
    public static class Haptics
    {
        public static void Tap() => Pulse(12, 60);
        public static void Blast() => Pulse(70, 220);
        public static void Thud() => Pulse(25, 110);

        static void Pulse(long ms, int strength)
        {
            if (!Save.Vibrate) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vibrator == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    effects = new AndroidJavaClass("android.os.VibrationEffect");
                }
                using var e = effects.CallStatic<AndroidJavaObject>("createOneShot", ms, strength);
                vibrator.Call("vibrate", e);
            }
            catch (AndroidJavaException) { vibrator = null; }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effects;

        // Never called: Unity adds the VIBRATE permission to the manifest because this reference exists.
        [UnityEngine.Scripting.Preserve] static void KeepPermission() => Handheld.Vibrate();
#endif
    }
}
