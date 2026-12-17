## [1.3.1] - 2026-12-17

### Fixed
- `WinStoreIAP`: subscriptions and one-time products count as owned right after the purchase, not only after a restart.
- `WinStoreIAP`: consumables are reported to the store as fulfilled before they are given. They were never reported, so the next purchase returned `AlreadyPurchased` and gave them again for free.
- `WinStoreIAP`: consumables are never reported as owned.
- `WinStoreIAP`: a purchase no longer sets `_isDebugPremium` on the asset.
- `AutomaticAdTrackingService`: the cooldown resets at startup (the Editor kept it between Play Mode runs), and creating a hidden paywall no longer restarts it. Both stopped the paywall on the first menu.

## [1.3.0] - 2026-12-15

### Changed
- Samsung IAP SDK 6.3.0 -> 6.5.2 (from Samsung's Unity plugin 6.5.2). The code and the AAR must be updated together: re-import the *Samsung IAP* sample and delete `samsung-iap-6.3.0-release.aar` from the game.
- `SamsungGameObject`: request methods return `false` when the SDK does not accept the request. `StartPayment` and `ChangeSubscriptionPlan` take optional obfuscated account/profile ids instead of the pass-through string. `AcknowledgePurchases` has its own `AcknowledgeList` result. `PromotionEligibilityVo.itemId` is now `itemID`, as in the SDK's JSON.
- `SamsungIAP`: consumables are never reported as owned.

### Added
- `SamsungIAP`: purchases interrupted before they were finished are acknowledged, or consumed and given to the user (`ProductPurchased`), on the next initialization.
- Samsung acknowledged status, minor status, UDP signature and obfuscated ids in the purchase data.

### Fixed
- `SamsungIAP`: successful purchases were reported as failed, because the SDK's success message was read as an error. The error code is checked now.
- `SamsungIAP`: acknowledgement called a method that SDK 6.3.0 does not have. Subscriptions are acknowledged too.
- `SamsungIAP`: initialization when every product is already owned, and repeated initialization attempts.
- `SamsungIAP`: in the Editor, a simulated purchase no longer continues into the real SDK call.
- Samsung sample manifest: removed `SamsungIAPActivity`, which is not in the SDK.

## [1.2.0] - 2026-11-30

### Added
- `AutomaticAdTrackingService`: **Automatic Calls Enabled** toggle (on by default; off: requests never show ads and the asset only provides its cooldown to a platform that places its own interstitials, e.g. YouTube Playables), static `Instance`, `AutomaticCallsEnabled`, `InterstitialCooldownSeconds` (cooldown of the first interstitial entry of the looped sequence, else the primary sequence). From HellTower's local core 2.2.5.
- EditMode tests for the ad callbacks and the automatic ad tracking additions.

### Fixed
- `ADS`: interstitial, rewarded and app open callbacks are cleared before they are invoked, so a callback that requests the next ad keeps that ad's callbacks (they used to be cleared right after, and the second ad's completion never arrived). From HellTower's local core 2.2.5.

## [1.1.0] - 2026-11-28

### Changed
- Requires core 3.1.0. `AutomaticAdRequest` now lives in core (same namespace); `CoreHooks` connects it to `AutomaticAdTrackingService` and connects `PremiumStatus` to `IAP` before any scene loads. No setup needed.
- `IAP` raises `PremiumStatus.NotifyChanged()` when it initializes and when premium is purchased.

### Added
- `RestoreBtn` (moved from ui-core, same GUID and namespace `UI.UtilityElements`).

## [1.0.0] - 2026-11-28

### Added
- First version: purchasing, ads, analytics, Windows Store layer, Yandex Games saver, UWP fullscreen service, SimpleIAP editor, IAP samples and their tests, moved unchanged from `com.fixer33.core` 2.2.6.
