using UnityEngine;

namespace Demolition
{
    /// <summary>Ids from the LevelPlay dashboard. Without them the game shows no ads and starts no ad code.</summary>
    [CreateAssetMenu(menuName = "Demolition/Ad Settings", fileName = "AdSettings")]
    public class AdSettings : ScriptableObject
    {
        [Tooltip("LevelPlay > your app > App key")]
        public string androidAppKey;
        [Tooltip("LevelPlay > your app > Ad units > the Rewarded one")]
        public string rewardedAdUnitId;
        [Tooltip("Opens LevelPlay's test screen when the game starts. For phone tests only: the Google Play build refuses to run with this on.")]
        public bool openTestSuite;

        public bool HasIds => !string.IsNullOrWhiteSpace(androidAppKey) && !string.IsNullOrWhiteSpace(rewardedAdUnitId);
    }
}
