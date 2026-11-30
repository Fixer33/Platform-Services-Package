using System.Collections.Generic;
using System.Reflection;
using Core.Services.Ads;
using NUnit.Framework;
using UnityEngine;

namespace Core.Editor.Tests
{
    public class FakeAds : ADS
    {
        public readonly List<string> Requests = new();
        private CallbackCollection _callbacks;

        protected override void Initialize(CallbackCollection callbackCollection) => _callbacks = callbackCollection;
        protected override void ShowInterstitial() => Requests.Add("interstitial");
        protected override void DestroyInterstitial() { }
        protected override void ShowRewarded() => Requests.Add("rewarded");
        protected override void ShowAppOpen() => Requests.Add("app open");
        protected override void SetBanner(bool isVisible) { }
        protected override void DestroyBanner() { }

        public void InterstitialShown() => _callbacks.InterstitialShown();
        public void InterstitialFailed() => _callbacks.InterstitialFailedToShow("fail");
        public void RewardedSuccess() => _callbacks.RewardedSuccess();
        public void RewardedFailed() => _callbacks.RewardedFailed("fail");
        public void AppOpenDismissed() => _callbacks.AppOpenDismissed();
        public void AppOpenFailed() => _callbacks.AppOpenFailed("fail");
    }

    /// <summary>
    /// A callback that requests the next ad must keep that ad's callbacks (they used to be cleared right after the
    /// callback ran, so the second ad's completion never arrived). Fixed in HellTower first.
    /// </summary>
    public class AdsCallbackTests
    {
        private FakeAds _ads;

        [SetUp]
        public void SetUp()
        {
            _ads = ScriptableObject.CreateInstance<FakeAds>();
            typeof(ADS).GetField("_iapConnectionEnabled", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_ads, false);
            _ads.InitializeService();
        }

        [TearDown]
        public void TearDown()
        {
            _ads.DisposeService();
            Object.DestroyImmediate(_ads);
        }

        [Test]
        public void InterstitialRequestedFromCompletionKeepsItsCallbacks()
        {
            var log = new List<string>();
            ADS.ShowInterstitial(() =>
            {
                log.Add("first complete");
                ADS.ShowInterstitial(() => log.Add("second complete"), () => log.Add("second shown"));
            }, () => log.Add("first shown"));

            _ads.InterstitialShown();
            _ads.InterstitialShown();

            CollectionAssert.AreEqual(new[] { "first complete", "first shown", "second complete", "second shown" }, log);
            CollectionAssert.AreEqual(new[] { "interstitial", "interstitial" }, _ads.Requests);
        }

        [Test]
        public void InterstitialRequestedFromFailureKeepsItsCallbacks()
        {
            var log = new List<string>();
            ADS.ShowInterstitial(null, null, _ => ADS.ShowInterstitial(() => log.Add("second complete")));

            _ads.InterstitialFailed();
            _ads.InterstitialShown();

            CollectionAssert.AreEqual(new[] { "second complete" }, log);
        }

        [Test]
        public void RewardedRequestedFromCallbacksKeepsItsCallbacks()
        {
            var log = new List<string>();
            ADS.ShowRewarded(() => ADS.ShowRewarded(() => log.Add("second success"), null), null);
            _ads.RewardedSuccess();
            _ads.RewardedSuccess();

            ADS.ShowRewarded(null, _ => ADS.ShowRewarded(null, _ => log.Add("second failed")));
            _ads.RewardedFailed();
            _ads.RewardedFailed();

            CollectionAssert.AreEqual(new[] { "second success", "second failed" }, log);
        }

        [Test]
        public void AppOpenRequestedFromCallbacksKeepsItsCallbacks()
        {
            var log = new List<string>();
            ADS.ShowAppOpen(() => ADS.ShowAppOpen(() => log.Add("second dismissed"), null), null);
            _ads.AppOpenDismissed();
            _ads.AppOpenDismissed();

            ADS.ShowAppOpen(null, _ => ADS.ShowAppOpen(null, _ => log.Add("second failed")));
            _ads.AppOpenFailed();
            _ads.AppOpenFailed();

            CollectionAssert.AreEqual(new[] { "second dismissed", "second failed" }, log);
        }
    }

    public class AutomaticAdTrackingServiceTests
    {
        private AutomaticAdTrackingService _service;

        [SetUp]
        public void SetUp() => _service = ScriptableObject.CreateInstance<AutomaticAdTrackingService>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_service);

        private void Set(string field, object value) =>
            typeof(AutomaticAdTrackingService).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_service, value);

        private static AutomaticAdTrackingService.AutomaticAdCallData Call(AutomaticAdTrackingService.AutomaticAdType type,
            float cooldown) => new() { AdType = type, CooldownAfterCall = cooldown };

        [Test]
        public void AutomaticCallsAreEnabledByDefault() => Assert.IsTrue(_service.AutomaticCallsEnabled);

        [Test]
        public void InterstitialCooldownPrefersTheLoopedSequence()
        {
            Set("_primarySequence", new[] { Call(AutomaticAdTrackingService.AutomaticAdType.Interstitial, 10) });
            Set("_loopedSequence", new[]
            {
                Call(AutomaticAdTrackingService.AutomaticAdType.Paywall, 5),
                Call(AutomaticAdTrackingService.AutomaticAdType.Interstitial, 60),
            });
            Assert.AreEqual(60f, _service.InterstitialCooldownSeconds);

            Set("_loopedSequence", new[] { Call(AutomaticAdTrackingService.AutomaticAdType.AppOpen, 5) });
            Assert.AreEqual(10f, _service.InterstitialCooldownSeconds);

            Set("_primarySequence", null);
            Assert.IsNull(_service.InterstitialCooldownSeconds);
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void DisabledAutomaticCallsShowNothing(bool enabled, int expectedRequests)
        {
            var ads = ScriptableObject.CreateInstance<FakeAds>();
            typeof(ADS).GetField("_iapConnectionEnabled", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ads, false);
            ads.InitializeService();
            try
            {
                Set("_automaticCallsEnabled", enabled);
                Set("_primarySequence", new[] { Call(AutomaticAdTrackingService.AutomaticAdType.Interstitial, 0) });
                Set("_loopedSequence", new AutomaticAdTrackingService.AutomaticAdCallData[0]);
                Set("_primarySequenceIndex", -1);

                typeof(AutomaticAdTrackingService)
                    .GetMethod("CallAd", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null)
                    .Invoke(_service, new object[] { true });

                Assert.AreEqual(expectedRequests, ads.Requests.Count);
            }
            finally
            {
                ads.DisposeService();
                Object.DestroyImmediate(ads);
            }
        }
    }
}
