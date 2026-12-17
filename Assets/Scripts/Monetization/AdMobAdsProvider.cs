// Google AdMob provider. Compiled only when the official Google Mobile Ads Unity plugin
// is installed AND the scripting define NUTCROWN_ADMOB is set (see ANDROID_RELEASE_GUIDE.md).
// It has NOT been compiled or tested in the cloud build environment: verify on device.
#if NUTCROWN_ADMOB
using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace NutCrown.Monetization
{
    public sealed class AdMobAdsProvider : IAdsProvider
    {
        private readonly AdsConfig _config;
        private RewardedAd _rewarded;
        private InterstitialAd _interstitial;
        private BannerView _banner;

        public AdMobAdsProvider(AdsConfig config)
        {
            _config = config;
        }

        public string Name => _config.UseTestAdUnits ? "AdMob (test units)" : "AdMob";
        public bool IsInitialized { get; private set; }

        public void Initialize(Action<bool> onComplete)
        {
            // Deliver SDK callbacks on the Unity main thread.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(status =>
            {
                IsInitialized = true;
                onComplete?.Invoke(true);
            });
        }

        // ------------------------------------------------------------ Rewarded
        public bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();

        public void LoadRewarded()
        {
            if (string.IsNullOrEmpty(_config.Rewarded)) return;
            _rewarded?.Destroy();
            _rewarded = null;
            RewardedAd.Load(_config.Rewarded, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[NutCrown] Rewarded load failed: " + error);
                    return;
                }
                _rewarded = ad;
            });
        }

        public void ShowRewarded(Action<AdResult> onFinished)
        {
            if (!IsRewardedReady)
            {
                onFinished?.Invoke(AdResult.NotReady);
                return;
            }
            bool earned = false;
            bool reported = false;
            void Report(AdResult r)
            {
                if (reported) return;
                reported = true;
                onFinished?.Invoke(r);
            }
            _rewarded.OnAdFullScreenContentClosed += () => Report(earned ? AdResult.Completed : AdResult.Skipped);
            _rewarded.OnAdFullScreenContentFailed += err => Report(AdResult.Failed);
            _rewarded.Show(reward => earned = true);
        }

        // ------------------------------------------------------------ Interstitial
        public bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        public void LoadInterstitial()
        {
            if (string.IsNullOrEmpty(_config.Interstitial)) return;
            _interstitial?.Destroy();
            _interstitial = null;
            InterstitialAd.Load(_config.Interstitial, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[NutCrown] Interstitial load failed: " + error);
                    return;
                }
                _interstitial = ad;
            });
        }

        public void ShowInterstitial(Action<AdResult> onFinished)
        {
            if (!IsInterstitialReady)
            {
                onFinished?.Invoke(AdResult.NotReady);
                return;
            }
            bool reported = false;
            void Report(AdResult r)
            {
                if (reported) return;
                reported = true;
                onFinished?.Invoke(r);
            }
            _interstitial.OnAdFullScreenContentClosed += () => Report(AdResult.Completed);
            _interstitial.OnAdFullScreenContentFailed += err => Report(AdResult.Failed);
            _interstitial.Show();
        }

        // ------------------------------------------------------------ Banner
        public void ShowBanner()
        {
            if (string.IsNullOrEmpty(_config.Banner)) return;
            if (_banner == null)
            {
                _banner = new BannerView(_config.Banner, AdSize.Banner, AdPosition.Bottom);
                _banner.LoadAd(new AdRequest());
            }
            _banner.Show();
        }

        public void HideBanner() => _banner?.Hide();
    }
}
#endif
