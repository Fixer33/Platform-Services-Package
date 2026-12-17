using System;
using System.Reflection;
using Core.Services.Ads;
using NUnit.Framework;
using UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Core.Editor.Tests
{
    public class AutomaticPaywallCooldownTests
    {
        private const float Cooldown = 90;

        private AutomaticAdTrackingService _service;

        [SetUp]
        public void SetUp()
        {
            _service = ScriptableObject.CreateInstance<AutomaticAdTrackingService>();
            var serialized = new SerializedObject(_service);
            var sequence = serialized.FindProperty("_loopedSequence");
            sequence.arraySize = 1;
            var entry = sequence.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("AdType").intValue = (int)AutomaticAdTrackingService.AutomaticAdType.Paywall;
            entry.FindPropertyRelative("CooldownAfterCall").floatValue = Cooldown;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            _service.DisposeService();
            Object.DestroyImmediate(_service);
        }

        [Test]
        public void FirstRequest_AfterRestart_ShowsPaywall()
        {
            // The Editor keeps the service asset in memory between Play Mode runs
            for (int run = 1; run <= 2; run++)
            {
                _service.InitializeService();
                var paywall = CreatePaywall();
                Request();
                Assert.IsTrue(paywall.IsVisible(), $"Run {run}");
                paywall.Hide();
                _service.DisposeService();
            }
        }

        [Test]
        public void ClosingPaywall_RestartsCooldown()
        {
            _service.InitializeService();
            var paywall = CreatePaywall();
            Request();
            SetLastShown(DateTime.UtcNow.AddSeconds(-Cooldown * 2));
            paywall.Hide();

            Request();
            Assert.IsFalse(paywall.IsVisible());
        }

        [Test]
        public void CreatingHiddenPaywall_DoesNotRestartCooldown()
        {
            _service.InitializeService();
            CreatePaywall();
            Request();
            SetLastShown(DateTime.UtcNow.AddSeconds(-Cooldown * 2));

            var recreated = CreatePaywall();
            Request();
            Assert.IsTrue(recreated.IsVisible());
        }

        private void SetLastShown(DateTime time) => typeof(AutomaticAdTrackingService)
            .GetField("_lastShown", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_service, time);

        private static void Request()
        {
            var request = new AutomaticAdRequest();
            AutomaticAdTrackingService.RegisterInterstitialRequestEvent(request);
            request.Invoke();
        }

        /// <summary>Views register themselves and are then hidden, as UICanvasView does on Awake.</summary>
        private static FakePaywall CreatePaywall()
        {
            var paywall = new FakePaywall();
            AutomaticAdTrackingService.RegisterPaywall(paywall);
            paywall.HideInstant();
            return paywall;
        }

        private class FakePaywall : IView, IAdPaywall
        {
            private bool _visible;

            public event EventHandler<ViewVisibilityArgs> VisibilityChanged;
            public PaywallType PaywallType => PaywallType.Default;
            public bool IsInHierarchy => true;
            public GameObject GameObject => null;
            bool IView.IsObjectAlive => true;

            public void Show(Action onComplete = null, Action onHide = null, IViewData data = null) => Set(true);
            public void Hide(Action onComplete = null) => Set(false);
            public void ShowInstant(IViewData data = null) => Set(true);
            public void HideInstant() => Set(false);
            public bool IsVisible() => _visible;

            private void Set(bool visible)
            {
                _visible = visible;
                VisibilityChanged?.Invoke(this, new ViewVisibilityArgs(visible));
            }
        }
    }
}
