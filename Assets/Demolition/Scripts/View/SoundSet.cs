using UnityEngine;

namespace Demolition.View
{
    /// <summary>Every sound in the game. The shipped clips come from Tools/make_sounds.py; swap any of them here.</summary>
    [CreateAssetMenu(menuName = "Demolition/Sound Set", fileName = "SoundSet")]
    public class SoundSet : ScriptableObject
    {
        public AudioClip boom1, boom2, collapse, thud, glass, plant, unplant, refuse, button, beep, go, star, win, lose, cheer, musicMenu, musicGame;
    }
}
