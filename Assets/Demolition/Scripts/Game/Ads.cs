using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Demolition
{
    /// <summary>
    /// The rewarded ad behind the +1 charge button (Unity Ads through LevelPlay). Runs on Android phones only, and only
    /// when AdSettings has ids. The reward may arrive just after the ad closes, so the two are handled separately.
    /// </summary>
    public sealed class Ads
    {
        readonly AdSettings set;
        LevelPlayRewardedAd ad;
        Action reward, failed;
        float retryAt = -1;
        int tries;
        bool started;

        public bool Showing { get; private set; }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>For the scripted play-through: 1 = a pretend ad that rewards, 2 = one that fails to show.</summary>
        public static int Pretend;
        float pretendEnd;
#else
        const int Pretend = 0;
#endif
        public bool Ready => Pretend > 0 ? !Showing : ad != null && !Showing && ad.IsAdReady();

        public Ads()
        {
            set = Resources.Load<AdSettings>("AdSettings");
            if (Application.isEditor || Application.platform != RuntimePlatform.Android || set == null || !set.HasIds) return;
            // No consent screen yet, so nobody has agreed to personalised ads: ask for the limited kind.
            LevelPlayPrivacySettings.SetGDPRConsent(false);
            LevelPlayPrivacySettings.SetCCPA(true);
            if (set.openTestSuite) LevelPlay.SetMetaData("is_test_suite", "enable");
            LevelPlay.OnInitSuccess += OnInit;
            LevelPlay.OnInitFailed += e => { Debug.LogWarning("Ads did not start: " + e); Retry(); };
            started = true;
            LevelPlay.Init(set.androidAppKey.Trim());
        }

        void OnInit(LevelPlayConfiguration c)
        {
            if (ad != null) return;
            if (set.openTestSuite) LevelPlay.LaunchTestSuite();
            ad = new LevelPlayRewardedAd(set.rewardedAdUnitId.Trim());
            ad.OnAdLoaded += i => tries = 0;
            ad.OnAdLoadFailed += e => { Debug.LogWarning("No ad loaded: " + e); Retry(); };
            ad.OnAdRewarded += (i, r) => { var a = reward; reward = failed = null; a?.Invoke(); };
            ad.OnAdDisplayFailed += (i, e) => { Debug.LogWarning("Ad not shown: " + e); var a = failed; reward = failed = null; End(); a?.Invoke(); };
            ad.OnAdClosed += i => End();
            ad.LoadAd();
        }

        void End()
        {
            Showing = false; AudioListener.pause = false;
            ad.LoadAd();
        }

        /// <summary>Tries again after 10, 20, 40... seconds, at most every 5 minutes.</summary>
        void Retry() => retryAt = Time.unscaledTime + Mathf.Min(300, 10 * (1 << Mathf.Min(tries++, 5)));

        public void Tick()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Pretend > 0 && Showing && Time.unscaledTime > pretendEnd)
            {
                var a = Pretend == 1 ? reward : failed;
                reward = failed = null; Showing = false; AudioListener.pause = false; a?.Invoke();
            }
#endif
            if (!started || retryAt < 0 || Time.unscaledTime < retryAt) return;
            retryAt = -1;
            if (ad == null) LevelPlay.Init(set.androidAppKey.Trim()); else ad.LoadAd();
        }

        /// <summary>Shows the ad. <paramref name="onReward"/> runs once it is watched, <paramref name="onFailed"/> if it could not be shown.</summary>
        public void Show(Action onReward, Action onFailed)
        {
            reward = onReward; failed = onFailed;
            Showing = true; AudioListener.pause = true;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Pretend > 0) { pretendEnd = Time.unscaledTime + 1; return; }
#endif
            ad.ShowAd();
        }
    }
}
