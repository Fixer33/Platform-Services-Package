# com.fixer33.platform-services — Open Questions

Moved from `com.fixer33.core` Open Questions in 3.0.0.

## Purchasing

7. **`SimpleIAP` with `SIS_IAP` defined** overrides `HasFreeTrial(IAPSubscription)`, which does not exist in `IAP` (no other match in the package). This would not compile. Was `HasFreeTrial` removed from the base on purpose (and `SimpleIAP` is abandoned), or should it come back?
8. **`#if SIS_IAP == FALSE` / `#if USE_UNITY_IAP_NEW == FALSE`.** C# preprocessor only knows lowercase `true`/`false`; `FALSE` is treated as an undefined symbol, which happens to give the intended result. Intentional style or accidental?
9. ~~**`SamsungIAP.PurchaseProduct` in the Editor** shows a confirm dialog, invokes success/failure, and then still continues into `_samsungGameObject.StartPayment` (the `return;` is commented out). Is that intended?~~ Resolved in 1.3.0: the Editor simulation stops after the dialog.
10. **`SamsungIAP._freeTrialAvailable`** is serialized but never read. Leftover from the removed free-trial feature?
11. **`SamsungIAP.RestorePurchases()`** is empty. Is ownership supposed to come only from `GetOwnedList` at init?
12. ~~**Samsung SDK version.** CHANGELOG 2.2.1 says "Samsung IAP to version 6.3.2", but the sample ships `samsung-iap-6.3.0-release.aar`.~~ Resolved in 1.3.0: the sample ships 6.5.2.
13. **Samsung sample "check the documentation"** — the sample description refers to documentation on using the files, but none exists in the package. What steps are needed (manifest merge, proguard, `SAMSUNG_BUILD` define)?
14. **`UnityIAP._subscriptionStoreSyncTime`** defaults to 10 but `OnValidate` clamps it to at least 30 in the Editor. Which minimum is intended?
15. **Editor sets `_isDebugPremium = true`** after a simulated purchase in `UnityIAP_Latest`, `SamsungIAP` and `WinStoreIAP` (and `WinStoreIAP` even outside the Editor, on real success). Since `_isDebugPremium` is a serialized field on a ScriptableObject asset, the change may persist in the asset during Editor sessions. Intended?
16. **`IAP.DisposeService`** resets most static events but not `ProductPurchaseFailed`. Oversight?
17. **`ServiceInitializer` waits for every service.** If IAP never initializes (e.g. offline after all retries), `AreServicesInitialized` never becomes true. Is that acceptable?
18. **WSA Native third-party code.** `WindowsStore/` is a copy of "WSA Native for Unity3D" (Michael Clayton). Is redistribution under this package's MIT license allowed, and should it be in its own namespace/asmdef or marked internal?
19. **UnityIAP Validation sample** is labelled "Unity IAP below 5.0.0", but `ValidationMethod` is also called by the 5.x path (`UnityIAP_Latest`). Does the sample still apply to 5.x?

## Ads and analytics

20. **`ApplovinAds.DisposeAds`** calls `_interstitial.Destroy()` without a null check, while the others use `?.`. And `DestroyInterstitial()` only nulls the reference without calling `Destroy()`. Intended?
21. **`UnityAnalytics` asset menu path** is *Services/Ads/Unity analytics*. Should it be *Services/Analytics/…*?
22. **`AnalyticsEventEditor`** lives in the runtime assembly under `#if UNITY_EDITOR` instead of the Editor assembly. Intentional?
23. **`AutomaticAdTrackingService` paywall fallback** dereferences `_defaultPaywall` without a null check when no paywall was registered.
