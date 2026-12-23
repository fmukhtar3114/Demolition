using UnityEngine;

namespace Demolition
{
    /// <summary>Ids from the LevelPlay dashboard. An empty ad unit id turns that kind of ad off; without the app key no ad code starts.</summary>
    [CreateAssetMenu(menuName = "Demolition/Ad Settings", fileName = "AdSettings")]
    public class AdSettings : ScriptableObject
    {
        [Tooltip("LevelPlay > your app > App key")]
        public string androidAppKey;
        [Header("Ad unit ids (LevelPlay > your app > Ad units)")]
        [Tooltip("Demolition_Rewarded: the +1 charge button")]
        public string rewardedAdUnitId;
        [Tooltip("Demolition_Interstitial: between jobs")]
        public string interstitialAdUnitId;
        [Tooltip("Demolition_Banner: bottom of the Jobs and Settings screens")]
        public string bannerAdUnitId;
        [Min(1), Tooltip("A full-screen ad is shown after this many completed jobs.")]
        public int jobsPerInterstitial = 5;
        [Tooltip("Opens LevelPlay's test screen when the game starts. For phone tests only: the Google Play build refuses to run with this on.")]
        public bool openTestSuite;

        public static bool Has(string id) => !string.IsNullOrWhiteSpace(id);
        public bool HasIds => Has(androidAppKey) && (Has(rewardedAdUnitId) || Has(interstitialAdUnitId) || Has(bannerAdUnitId));
    }
}
