# com.fixer33.platform-services — Usage Guide

Store, purchasing, ads and analytics services, split out of `com.fixer33.core` in core 3.0.0. Namespaces (`Core.Services.Purchasing`, `Core.Services.Ads`, `Core.Services.Analytics`) and script GUIDs did not change, so existing service assets keep working after adding this package.

## Core hooks (1.1.0)

Core 3.1.0 has two SDK-free hooks that UI and gameplay code use: `Core.Services.Ads.AutomaticAdRequest` and `Core.Services.Monetization.PremiumStatus`. This package connects them automatically before any scene loads (`CoreHooks`): requests go to `AutomaticAdTrackingService`, and `PremiumStatus` reads `IAP.IsInitialized` / `IAP.IsPremiumPurchased()` and is notified when IAP initializes or premium is bought. `RestoreBtn` (put on a Button to restore purchases) lives here.

## Installation

Add `com.fixer33.core` 3.0.0+ and this package: `https://github.com/Fixer33/Platform-Services-Package.git`. If your own asmdefs used these types through `com.fixer33.core`, add `com.fixer33.platform-services` to their references. The service framework (`ServiceScriptableObject`, `ServiceInstaller`, `ServiceInitializer`) stays in core; list these services in the core `ServiceInstaller` as before.

Defines set automatically: `USE_UNITY_SERVICES`, `USE_UNITY_IAP`, `USE_UNITY_IAP_NEW`, `USE_UNITY_ANALYTICS` (same as before in core). Defines you set yourself: `SAMSUNG_BUILD`, `SIS_IAP`, `APPLOVIN`, `PLUGIN_YG_2` + `Storage_yg`.

## 1. In-app purchases (`Core.Services.Purchasing`)

**Step 1: create the products.** Use *Services/Purchasing/Products/…*:

- `IAPConsumable` (*Consumable data*): raises `Consumed` after a successful purchase. Override `OnConsume()` in a subclass for custom logic.
- `IAPNonConsumable` (*Non consumable data*)
- `IAPSubscription` (*Subscription data*): `GetPricePerMonth()` divides the localized price by the **Per Month Divider** field.

Each product has a base **Id** and optional per-platform **Store Overrides**. `GetId()` returns the override when it is longer than one character, and otherwise the base id. `GetBaseId()` always returns the base id.

**Step 2: create one IAP implementation asset** (*Services/Purchasing/…*): `Unity IAP`, `Samsung IAP`, `Windows store`, `Debug`, `Free IAP`, `Simple IAP`. Put the products that unlock "premium" in **Premium Products**. For `UnityIAP`, also list the other products in **Products**. Add the asset to the `ServiceInstaller`.

**Step 3: use the static API.**

```csharp
using Core.Services.Purchasing;
using Core.Services.Purchasing.Products;
using UnityEngine;
using UnityEngine.UI;

public class RemoveAdsButton : MonoBehaviour
{
    [SerializeField] private IAPNonConsumable _removeAds;
    [SerializeField] private Text _price;

    private void Start()
    {
        // Never call Purchase / GetPrice before IAP is initialized.
        IAP.ExecuteOnInit(() =>
        {
            _price.text = _removeAds.GetPrice();
            gameObject.SetActive(IAP.IsPremiumPurchased() == false);
        });
        IAP.PremiumPurchased += OnPremium;
    }

    private void OnDestroy() => IAP.PremiumPurchased -= OnPremium;

    public void Buy() =>
        IAP.Purchase(_removeAds,
            onComplete: () => Debug.Log("Bought"),
            onFail: () => Debug.Log("Purchase failed"));

    public void Restore() => IAP.RestorePurchase();

    private void OnPremium() => gameObject.SetActive(false);
}
```

You can also wait asynchronously with `await IAP.WaitForInitialization();`.

Other members:

- Static state: `IAP.Instance`, `IAP.IsInitialized`
- Static events: `Initialized`, `InitializeFailed`, `ProductPurchased`, `ProductPurchaseFailed`, `PremiumPurchased`, `ProductPurchaseStarted`, `ProductPurchaseEnded`
- Product helpers: `IAPProductBase.GetPrice()`, `IsOwned()`, `IAPSubscription.GetPricePerMonth()`, `IAPConsumable.Consumed`

**Receipt validation (Unity IAP).** Assign `UnityIAP.ValidationMethod` (an `Action<string>` that receives the receipt) before purchases happen. Throw an exception to reject a purchase. This is adapted from the *UnityIAP Validation* sample:

```csharp
// using Core.Services.Purchasing; using UnityEngine.Purchasing.Security;
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
private static void Install()
{
    UnityIAP.ValidationMethod = receipt =>
    {
        var validator = new CrossPlatformValidator(GooglePlayTangle.Data(), AppleTangle.Data(),
            Application.identifier);
        validator.Validate(receipt); // throws on an invalid receipt
    };
}
```

**Samsung IAP.** Define `SAMSUNG_BUILD` and import the *Samsung IAP* sample, which contains `samsung-iap-6.5.2-release.aar`. When updating from package 1.2.0 or older, delete `samsung-iap-6.3.0-release.aar` from the game: the old library does not work with the new code, and two versions together break the build. A consumable that was paid for but not finished (e.g. the app was closed) is given on the next start, during IAP initialization, so subscribe to `Consumed` / `ProductPurchased` before that.

## 2. Ads (`Core.Services.Ads`)

Create *Services/Ads/Applovin* (`ApplovinAds`), enter the SDK key and per-platform ad unit ids, define `APPLOVIN`, and add the asset to the `ServiceInstaller`.

```csharp
using Core.Services.Ads;

ADS.ExecuteOnInit(() => ADS.SetBannerVisibility(true));

ADS.ShowInterstitial(
    onComplete: ContinueGame,                 // always called, shown or not
    onShowSuccess: () => Debug.Log("shown"),
    onShowFail: error => Debug.Log(error));

ADS.ShowRewarded(GiveReward, error => Debug.Log(error));
ADS.ShowAppOpen(() => Debug.Log("dismissed"), error => Debug.Log(error));
```

- `ADS.InterstitialShowStarted` and `ADS.InterstitialHidden` are static events, for example to pause audio.
- A callback may request the next ad (for example `onComplete` shows another interstitial): the stored callbacks are cleared before yours run (1.2.0), so the new request keeps its own.
- With **Iap Connection Enabled** (on by default), banners and interstitials are destroyed once `IAP.IsPremiumPurchased()` is true, and `ShowInterstitial` then only calls `onComplete` and `onShowFail`.

**Automatic ads.** Create *Services/Automatic ad tracking* (`AutomaticAdTrackingService`). Fill **Primary Sequence** (played once) and **Looped Sequence** with `AutomaticAdCallData` entries (`AdType`: `None`, `Paywall`, `Interstitial`, `AppOpen`; `CooldownAfterCall` in seconds). Then fire requests from game code:

```csharp
using Core.Services.Ads;
using Core.Utilities;

private readonly AutomaticAdRequest _levelEnd = new(PlatformSpecification.ALL);

void OnLevelCompleted() => _levelEnd.Invoke();   // Trigger() is [Obsolete]
```

Paywall entries need a view that implements both `IAdPaywall` and `UI.IView`, registered with `AutomaticAdTrackingService.RegisterPaywall(this)`.

**Platforms that place their own interstitials** (1.2.0; YouTube Playables, for example, decide themselves when an ad may run). Turn **Automatic Calls Enabled** off on that platform's asset: requests then never show ads, and the asset only provides its gap through `AutomaticAdTrackingService.Instance.InterstitialCooldownSeconds` (the cooldown of the first `Interstitial` entry of the looped sequence, else of the primary sequence; null when there is none). `AutomaticCallsEnabled` reads the toggle.

```csharp
var cooldown = AutomaticAdTrackingService.Instance?.InterstitialCooldownSeconds ?? 60f;
```

## 3. Analytics (`Core.Services.Analytics`)

1. Create *Services/Ads/Unity analytics* (`UnityAnalytics`; the menu path does say "Ads") and add it to the `ServiceInstaller`. It needs `com.unity.services.analytics` (sets `USE_UNITY_ANALYTICS`).
2. Create an event asset with *Assets > Create > Analytics event* (`AnalyticsEvent`) and set its **Event Id**.
3. Declare the parameters as **public static fields** of a class deriving from `AnalyticsEventParameterCollectionBase`, bind it, set the values, and send:

```csharp
using Core.Services.Analytics.Base;

public class LevelCompletedParams : AnalyticsEventParameterCollectionBase
{
    public static int level;
    public static float duration;
}

[SerializeField] private AnalyticsEvent _levelCompleted;

private void Awake() => _levelCompleted.BindTo<LevelCompletedParams>();

void Report(int level, float time)
{
    LevelCompletedParams.level = level;
    LevelCompletedParams.duration = time;
    _levelCompleted.Send();          // reads the static fields, then calls Analytics.CallEvent
}
```

An unbound event is sent with no parameters (`EmptyAnalyticsEventParameterCollectionBase`). In Play Mode, the event's inspector shows the last fire time and parameter values.


## 4. Yandex Games saves and UWP fullscreen

`YandexDataSaver` (`Core.Services.DataSaving.Concrete`, compiled with `PLUGIN_YG_2 && Storage_yg`) and `UWPFullscreenServices` (`Core.Services`) also moved here unchanged.
