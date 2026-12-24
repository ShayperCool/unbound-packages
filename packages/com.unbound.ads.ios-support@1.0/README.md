# com.unbound.ads.ios-support (1.0)

Clean-room iOS 14 Advertising Support package for Unbound (`1.0.x` API contract).

## Features

- **App Tracking Transparency (`Unity.Advertisement.IosSupport.ATTrackingStatusBinding`):**
  - `AuthorizationTrackingStatus` enum (`NOT_DETERMINED = 0`, `RESTRICTED = 1`, `DENIED = 2`, `AUTHORIZED = 3`).
  - `RequestAuthorizationTracking()` and `GetAuthorizationTrackingStatus()` with native iOS Objective-C runtime bridge and zero-allocation non-iOS/Editor fallback.
- **SKAdNetwork (`Unity.Advertisement.IosSupport.SkAdNetworkBinding`):**
  - `SkAdNetworkRegisterAppForNetworkAttribution()` and `SkAdNetworkUpdateConversionValue(int conversionValue)` with native iOS StoreKit bridge and zero-allocation non-iOS/Editor fallback.
- **Editor Build Postprocessor (`Unity.Advertisement.IosSupport.Editor`):**
  - `SkAdNetworkFileExtension` constants (`XML`, `JSON`, `NONE`).
  - `#if UNITY_IOS` `IPostprocessBuildWithReport` hook that discovers `SKAdNetworks.xml`, `SKAdNetworks.json`, and `SKAdNetworks` URL lists across the project and UPM packages and merges unique `SKAdNetworkIdentifier` entries into the exported Xcode `Info.plist`.

## License

MIT — see [LICENSE.md](LICENSE.md).
