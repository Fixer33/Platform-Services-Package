using Core.Services.Ads;
using Core.Services.Monetization;
using Core.Services.Purchasing;
using UnityEngine;

namespace Core.Services
{
    /// <summary>
    /// Connects the SDK-free hooks in <c>com.fixer33.core</c> to the services in this package, before any scene loads:
    /// <see cref="AutomaticAdRequest"/>s go to <see cref="AutomaticAdTrackingService"/>, and
    /// <see cref="PremiumStatus"/> reads <see cref="IAP"/>. Nothing to set up by hand.
    /// </summary>
    internal static class CoreHooks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Connect()
        {
            AutomaticAdRequest.SetRegistrationHandler(AutomaticAdTrackingService.RegisterInterstitialRequestEvent);
            PremiumStatus.SetSource(() => IAP.IsInitialized, IAP.IsPremiumPurchased);
        }
    }
}
