using UnityEngine;

namespace Demolition.View
{
    /// <summary>
    /// Optional real-art overrides. Leave a field empty and the code-drawn placeholder is used.
    /// Create one with Assets > Create > Demolition > Art Set and assign it on the GameController.
    /// </summary>
    [CreateAssetMenu(menuName = "Demolition/Art Set", fileName = "ArtSet")]
    public class ArtSet : ScriptableObject
    {
        public Sprite background, house, car, charge, hand, crowdPerson;
        public Font font;
    }
}
