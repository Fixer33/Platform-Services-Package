# com.fixer33.platform-services — Package Description

Package `com.fixer33.platform-services` 1.0.0, Unity 6000.0+. Git URL: `https://github.com/Fixer33/Platform-Services-Package.git`. Depends on `com.fixer33.core` 3.0.0.

## 1. Purpose

Platform-specific store and service integrations used by mobile, desktop (Mac, Windows/UWP) and web games: in-app purchases (Unity IAP old and new APIs, Windows Store, Samsung, SimpleIAP, a debug and a free implementation), ads (AppLovin, automatic ad tracking), analytics (Unity Analytics), Yandex Games saves and UWP fullscreen. They were part of `com.fixer33.core` up to 2.2.6.

## 2. Assemblies

| Assembly | Folder | Notes |
|---|---|---|
| `com.fixer33.platform-services` | `Runtime/` | References core, Unity Services Core, Unity Purchasing, Unity Analytics, UniTask. Same `versionDefines` the core asmdef had for these SDKs. |
| `com.fixer33.platform-services.Editor` | `Editor/` | `SimpleIAPEditor`. |
| `com.fixer33.platform-services.Editor.Tests` | `Tests/Editor/` | `IAPSubscriptionTests`, `WSANativeHelperTests` (moved from core). |

All files kept their namespaces and `.meta` GUIDs.

### 3. Purchasing (`Core.Services.Purchasing`)

**Abstract base `IAP : ServiceScriptableObject`**

- Static state: `Instance`, `IsInitialized`.
- Static events: `Initialized`, `InitializeFailed`, `ProductPurchased`, `ProductPurchaseFailed`, `PremiumPurchased`, `ProductPurchaseStarted`, `ProductPurchaseEnded`.
- Static API: `Purchase(product, onComplete, onFail)`, `IsPremiumPurchased()`, `RestorePurchase()`, `WaitForInitialization()` (awaitable), `ExecuteOnInit(Action)`.
- Instance API: `GetProductCost`, `IsProductOwned`, `RestorePurchases` (abstract, public).
- Extension points for implementers: `Initialize(EventCallbackCollection)`, `PurchaseProduct(IAPProductBase)`, optional `DisposeIAP()`, helper `TriggerPremiumPurchasedEvent()`, the protected struct `EventCallbackCollection` (callbacks `Initialized`, `InitializeFailed`, `ProductPurchased`, `ProductPurchaseFailed`, `UnknownErrorOccured`), and the protected fields `_premiumProducts` and `_isDebugPremium`.
- Initialization retries: up to `_maxInitializationAttempts` (default 20) with a quadratic back-off based on `_initializationReattemptIntervalMs` (default 1500 ms), implemented with UniTask.
- "Premium" = any product in the `_premiumProducts` list is owned. In the Editor, `_isDebugPremium` forces `IsPremiumPurchased()` to true.
- A purchased `IAPConsumable` is automatically consumed (`Consume()` → virtual `OnConsume()` + `Consumed` event).

**Products (`Core.Services.Purchasing.Products`)** — ScriptableObjects:

- `IAPProductBase` — `_id` plus per-platform store id overrides (`PlatformDependentReference<string>`); `GetId()` (override if longer than one character, else base id), `GetBaseId()`, `GetPrice()`, `IsOwned()`.
- `IAPConsumable` (menu *Services/Purchasing/Products/Consumable data*).
- `IAPNonConsumable` (menu *…/Non consumable data*), also an `IDataSaveKey` so ownership can be cached in `DataSaver`.
- `IAPSubscription` (menu *…/Subscription data*) — `GetPricePerMonth()` divides the localized price string by `_perMonthDivider`, keeping currency prefix/suffix and the decimal separator, truncating to 2 decimals.

**Implementations**

| Class | Asset menu | Compiles to a real implementation when | Notes |
|---|---|---|---|
| `UnityIAP` (partial) | *Services/Purchasing/Unity IAP* | `USE_UNITY_IAP` (Unity Purchasing ≥ 4.12.2) | Split into `UnityIAP.cs` (fields), `UnityIAP_Latest.cs` (`USE_UNITY_IAP_NEW`, Purchasing ≥ 5.0.1, `StoreController` API) and `UnityIAP_DeprecatedVersion.cs` (Purchasing < 5.0.1, `IDetailedStoreListener`, marked `[Obsolete]`). Optional receipt validation through the static `UnityIAP.ValidationMethod` (`Action<string>`, throw to reject). Optional caching of non-consumables in `DataSaver` (`_saveNonConsumables`). Periodic store sync (`_subscriptionStoreSyncTime`). In the Editor every purchase shows a confirm dialog. Without `USE_UNITY_IAP` it is an empty `ServiceScriptableObject` whose `InitializeService()` throws `NotImplementedException`. |
| `SamsungIAP` | *Services/Purchasing/Samsung IAP* | `SAMSUNG_BUILD` scripting define | Talks to the Samsung IAP Android library through `SamsungGameObject` (a `MonoBehaviour` created at runtime, `DontDestroyOnLoad`, receiving Java callbacks). Supports `BuildMode` and `TestResult` settings, `_additionalProducts`. Consumables are consumed, non-consumables and subscriptions acknowledged; purchases interrupted earlier are finished on initialization. Written for Samsung IAP SDK 6.5.2. Without `SAMSUNG_BUILD` every override throws `NotImplementedException`. Needs the *Samsung IAP* sample files in the build. |
| `WinStoreIAP` | *Services/Purchasing/Windows store* | always compiled; real store calls only with `ENABLE_WINMD_SUPPORT` (UWP) | Uses the bundled WSA Native layer. Restore is not supported (logs a warning). Consumables must be developer-managed add-ons: one unit is reported as fulfilled, then the product is given. In the Editor, initialization and purchase are simulated with dialogs. |
| `DebugIAP` | *Services/Purchasing/Debug* | always | Simulation with toggles `_isInitializationSuccessful`, `_areProductsOwned`, `_arePurchasesSuccessful`. |
| `FreePurchaseIAP` | *Services/Purchasing/Free IAP* | always | Every product is owned, every purchase succeeds, configurable price string. |
| `SimpleIAP` | *Services/Purchasing/Simple IAP* | `SIS_IAP` scripting define (third-party "Simple IAP System", namespace `SIS`) | Wraps `IAPManager` / `DBManager`. Without `SIS_IAP` it is an empty service that throws on init; `SimpleIAPEditor` then shows "No SimpleIAP imported!". See Open Questions: with `SIS_IAP` defined it overrides a method `HasFreeTrial` that the base class does not declare **(assumed not to compile)**. |

### 4. Ads (`Core.Services.Ads`)

- `ADS : ServiceScriptableObject` (abstract). Static API: `ShowInterstitial(onComplete, onShowSuccess, onShowFail)`, `ShowRewarded(onShowSuccess, onShowFail)`, `ShowAppOpen(onShowSuccess, onShowFail)`, `SetBannerVisibility(bool)`, `ExecuteOnInit(Action)`; static events `InterstitialShowStarted`, `InterstitialHidden`; delegate `ADS.FailAction(string)`. Inspector options: banner visible from start, and IAP connection (default on) which hides banner/interstitials once `IAP.IsPremiumPurchased()` is true. Implementers override `Initialize(CallbackCollection)`, `ShowInterstitial()`, `DestroyInterstitial()`, `ShowRewarded()`, `ShowAppOpen()`, `SetBanner(bool)`, `DestroyBanner()`, optional `DisposeAds()`.
- `ApplovinAds` (menu *Services/Ads/Applovin*) — AppLovin MAX implementation, active only with the `APPLOVIN` scripting define; SDK key plus per-platform ad unit ids for interstitial, rewarded, app-open and banner. Without the define, initialization reports failure and all calls are no-ops.
- `AutomaticAdTrackingService` (menu *Services/Automatic ad tracking*) — shows ads automatically following a configured "primary" then "looped" sequence of `AutomaticAdCallData` (`AutomaticAdType` None / Paywall / Interstitial / AppOpen, plus a cooldown). Triggered by `AutomaticAdRequest` objects (`Invoke()`; `Trigger()` is `[Obsolete]`), optionally filtered by `PlatformSpecification` and able to ignore the cooldown. Paywalls register through `RegisterPaywall(IAdPaywall)`; `IAdPaywall` exposes `PaywallType` (`Default`/`Special`), `IsValidForSpecialShow` and `View` (defaults to the object cast to `IView`). Disabled once premium is owned.

### 5. Analytics and data saving

**Analytics (`Core.Services.Analytics`)**

- `Analytics : ServiceScriptableObject` (abstract) — static `CallEvent(AnalyticsEvent)`; implementers override `Init(Action initCallback)` and `SendEvent(AnalyticsEvent)`.
- `AnalyticsEvent` (ScriptableObject, menu *Analytics event*) — `EventId`, `BindTo<T>()` a parameter collection type, `Send()`. Parameters are the public static fields of a class deriving from `AnalyticsEventParameterCollectionBase` (read by reflection; `EmptyAnalyticsEventParameterCollectionBase` when unbound). Includes a play-mode inspector (`AnalyticsEventEditor`, inside the runtime assembly under `#if UNITY_EDITOR`) showing last fire time and values.
- `UnityAnalytics` (menu *Services/Ads/Unity analytics*) — Unity Gaming Services Analytics implementation when `USE_UNITY_ANALYTICS`; otherwise throws `NotImplementedException`.

**Data saving (`Core.Services.DataSaving`)**

- `DataSaver : ServiceScriptableObject` (abstract) — static `IsReady`, `SetValue<TEnum>(key, value)`, `GetValue<TEnum>(key)`, `SetValueCustomKey<T>(IDataSaveKey key, value)`, `GetValueCustomKey<T>(key)`, `WaitForInitialization()`, `ExecuteOnInit(Action)`. Implementers override `LoadData()`, `SaveData(DataSaverData)`, `ClearData()` and optional async `Init()`. Every `Set…` call saves immediately. Editor context menu *Clear all data* on the asset.
- Keys: an enum value (stored as enum type name + value name) or an `IDataSaveKey` (`GetDataSaveID()` + `GetDataSaveKey()`).
- Values: `SerializedValueBase` with `SerializedBool`, `SerializedInt`, `SerializedFloat`, `SerializedString`; implicit conversion from `bool/int/float/string` and explicit conversion back, plus `==`/`!=` against those primitives. Storage format: `DataSaverData.Serialize()` → `JsonUtility` JSON with the value's full type name.
- Implementations: `PlayerPrefsSaver` (menu *Services/DataSaving/Player Prefs*, key `StoredData`), `PlayerPrefsEncrypted` (menu *…/Player Prefs Encrypted*, AES via `StringEncryptor`, key and IV derived from `Application.identifier`; falls back to reading unencrypted data), `YandexDataSaver` (real implementation only when both `PLUGIN_YG_2` and `Storage_yg` are defined — Yandex Games plugin YG2; no asset menu entry; otherwise a stub that throws).
- `Core.Security.StringEncryptor` — AES encrypt/decrypt to Base64 with a 32-char key and 16-char IV.

### 6. Bundled Windows Store layer (`CI.WSANative.*`)

`Runtime/Services/Purchasing/WindowsStore` contains a copy of the third-party "WSA Native for Unity3D" library (header credits Michael Clayton): `WSANativeCore`, `WSANativeStore` (`GetAppLicense`, `GetAppInfo`, `GetAddOns`, `RequestPurchase`, `ConsumeAddOn`, `GetRemainingBalanceForConsumableAddOn`), store result types (`WSAStoreProduct`, `WSAStorePurchaseResult`, …), an HTTP helper set (`HttpClient`, `HttpRequest`, content types), `ThreadRunner`, layout helpers, a native `PageContent.cpp`, and the package's own helper `WSANativeHelper.IsPriceZero`. Platform calls are wrapped in `#if ENABLE_WINMD_SUPPORT`. It is public API by accident of being in the runtime assembly **(assumed)**.


## 7. Samples

`UnityIAP Validation (Unity IAP below 5.0.0)` and `Samsung IAP` (moved from core).
