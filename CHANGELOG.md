## [1.1.0] - 2026-11-28

### Changed
- Requires core 3.1.0. `AutomaticAdRequest` now lives in core (same namespace); `CoreHooks` connects it to `AutomaticAdTrackingService` and connects `PremiumStatus` to `IAP` before any scene loads. No setup needed.
- `IAP` raises `PremiumStatus.NotifyChanged()` when it initializes and when premium is purchased.

### Added
- `RestoreBtn` (moved from ui-core, same GUID and namespace `UI.UtilityElements`).

## [1.0.0] - 2026-11-28

### Added
- First version: purchasing, ads, analytics, Windows Store layer, Yandex Games saver, UWP fullscreen service, SimpleIAP editor, IAP samples and their tests, moved unchanged from `com.fixer33.core` 2.2.6.
