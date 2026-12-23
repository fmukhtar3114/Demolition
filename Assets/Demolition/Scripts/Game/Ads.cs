using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Demolition
{
    /// <summary>
    /// Ads from Unity Ads through LevelPlay: a rewarded ad behind the +1 charge button, a full-screen ad after every few
    /// completed jobs and a banner on the menu pages. Runs on Android phones only, and only when AdSettings has ids.
    /// </summary>
    public sealed class Ads
    {
        /// <summary>Loads again after a failure: 10, 20, 40... seconds later, at most every 5 minutes.</summary>
        sealed class Again
        {
            readonly Action load; float at = -1; int tries;
            public Again(Action load) { this.load = load; }
            public void Failed(string what, object e) { Debug.LogWarning(what + ": " + e); at = Time.unscaledTime + Mathf.Min(300, 10 * (1 << Mathf.Min(tries++, 5))); }
            public void Worked() => tries = 0;
            public void Tick() { if (at >= 0 && Time.unscaledTime >= at) { at = -1; load(); } }
        }

        readonly AdSettings set;
        LevelPlayRewardedAd rewarded; LevelPlayInterstitialAd full; LevelPlayBannerAd banner;
        Again initAgain, rewardedAgain, fullAgain, bannerAgain;
        Action reward, failed, next;
        bool bannerWanted, bannerLoaded, bannerAsked;

        /// <summary>True while a rewarded or full-screen ad covers the game.</summary>
        public bool Showing { get; private set; }
        public int JobsPerInterstitial => set != null ? Mathf.Max(1, set.jobsPerInterstitial) : 5;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>For the scripted play-through: 1 = pretend ads that work, 2 = pretend ads that fail to show.</summary>
        public static int Pretend;
        float pretendEnd;
#else
        const int Pretend = 0;
#endif
        public bool Ready => !Showing && (Pretend > 0 || rewarded != null && rewarded.IsAdReady());
        public bool InterstitialReady => !Showing && (Pretend > 0 || full != null && full.IsAdReady());

        public Ads()
        {
            set = Resources.Load<AdSettings>("AdSettings");
            if (Application.isEditor || Application.platform != RuntimePlatform.Android || set == null || !set.HasIds) return;
            // No consent screen yet, so nobody has agreed to personalised ads: ask for the limited kind.
            LevelPlayPrivacySettings.SetGDPRConsent(false);
            LevelPlayPrivacySettings.SetCCPA(true);
            if (set.openTestSuite) LevelPlay.SetMetaData("is_test_suite", "enable");
            initAgain = new Again(() => LevelPlay.Init(set.androidAppKey.Trim()));
            LevelPlay.OnInitSuccess += OnInit;
            LevelPlay.OnInitFailed += e => initAgain.Failed("Ads did not start", e);
            LevelPlay.Init(set.androidAppKey.Trim());
        }

        void OnInit(LevelPlayConfiguration c)
        {
            if (rewarded != null || full != null || banner != null) return;
            if (set.openTestSuite) LevelPlay.LaunchTestSuite();
            if (AdSettings.Has(set.rewardedAdUnitId))
            {
                rewarded = new LevelPlayRewardedAd(set.rewardedAdUnitId.Trim());
                rewardedAgain = new Again(rewarded.LoadAd);
                rewarded.OnAdLoaded += i => rewardedAgain.Worked();
                rewarded.OnAdLoadFailed += e => rewardedAgain.Failed("No rewarded ad", e);
                // the reward may arrive just after the ad closes, so closing does not cancel it
                rewarded.OnAdRewarded += (i, r) => { var a = reward; reward = failed = null; a?.Invoke(); };
                rewarded.OnAdDisplayFailed += (i, e) => { Debug.LogWarning("Rewarded ad not shown: " + e); var a = failed; reward = failed = null; Cover(false); rewarded.LoadAd(); a?.Invoke(); };
                rewarded.OnAdClosed += i => { Cover(false); rewarded.LoadAd(); };
                rewarded.LoadAd();
            }
            if (AdSettings.Has(set.interstitialAdUnitId))
            {
                full = new LevelPlayInterstitialAd(set.interstitialAdUnitId.Trim());
                fullAgain = new Again(full.LoadAd);
                full.OnAdLoaded += i => fullAgain.Worked();
                full.OnAdLoadFailed += e => fullAgain.Failed("No full-screen ad", e);
                full.OnAdDisplayFailed += (i, e) => { Debug.LogWarning("Full-screen ad not shown: " + e); FullDone(); };
                full.OnAdClosed += i => FullDone();
                full.LoadAd();
            }
            if (AdSettings.Has(set.bannerAdUnitId))
            {
                var config = new LevelPlayBannerAd.Config.Builder().SetSize(LevelPlayAdSize.BANNER).SetPosition(LevelPlayBannerPosition.BottomCenter)
                    .SetDisplayOnLoad(false).SetRespectSafeArea(true).Build();
                banner = new LevelPlayBannerAd(set.bannerAdUnitId.Trim(), config);
                bannerAgain = new Again(banner.LoadAd);
                banner.OnAdLoaded += i => { bannerAgain.Worked(); if (bannerLoaded) return; bannerLoaded = true; ApplyBanner(); };
                banner.OnAdLoadFailed += e => { if (!bannerLoaded) bannerAgain.Failed("No banner", e); };
                ApplyBanner();
            }
        }

        void Cover(bool on) { Showing = on; AudioListener.pause = on; }

        void FullDone()
        {
            Cover(false); full?.LoadAd();
            var a = next; next = null; a?.Invoke();
        }

        /// <summary>Turns the banner on or off. The first one is loaded only when a page wants it.</summary>
        public void Banner(bool on)
        {
            if (on == bannerWanted) return;
            bannerWanted = on;
            if (banner != null) ApplyBanner();
        }

        void ApplyBanner()
        {
            if (bannerLoaded)
            {
                if (bannerWanted) { banner.ShowAd(); banner.ResumeAutoRefresh(); } else { banner.HideAd(); banner.PauseAutoRefresh(); }
            }
            else if (bannerWanted && !bannerAsked) { bannerAsked = true; banner.LoadAd(); }
        }

        public void Tick()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Pretend > 0 && Showing && Time.unscaledTime > pretendEnd)
            {
                if (next != null) FullDone();
                else { var a = Pretend == 1 ? reward : failed; reward = failed = null; Cover(false); a?.Invoke(); }
            }
#endif
            initAgain?.Tick(); rewardedAgain?.Tick(); fullAgain?.Tick(); bannerAgain?.Tick();
        }

        /// <summary>Shows the rewarded ad. <paramref name="onReward"/> runs once it is watched, <paramref name="onFailed"/> if it could not be shown.</summary>
        public void Show(Action onReward, Action onFailed)
        {
            reward = onReward; failed = onFailed; Cover(true);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Pretend > 0) { pretendEnd = Time.unscaledTime + 1; return; }
#endif
            rewarded.ShowAd();
        }

        /// <summary>Shows the full-screen ad, then runs <paramref name="then"/>, also when the ad could not be shown.</summary>
        public void ShowInterstitial(Action then)
        {
            next = then; Cover(true);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Pretend > 0) { pretendEnd = Time.unscaledTime + 1; return; }
#endif
            full.ShowAd();
        }
    }
}
