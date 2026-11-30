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
