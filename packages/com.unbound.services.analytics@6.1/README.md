# Unbound Services Analytics (`com.unbound.services.analytics` 6.1.0)

Original clean-room Unbound replacement for `com.unity.services.analytics` (`6.1`).

## Features

- Full `Unity.Services.Analytics` public runtime API (`AnalyticsService`, `IAnalyticsService`, `SdkVersion`, `Event`, `CustomEvent`, `TransactionEvent`, `TransactionFailedEvent`, `AdImpressionEvent`, `AcquisitionSourceEvent`, data models, and enums).
- Integration with `com.unbound.services.core` (`IInitializablePackageV2`, `IAnalyticsUserId`, `IAnalyticsStandardEventComponent`).
- Data-collection consent lifecycle supporting both legacy `StartDataCollection()` / `StopDataCollection()` / `RequestDataDeletion()` and Developer Data `EndUserConsent` (`ENABLE_UNITY_CONSENT`) with strict workflow mutual exclusion.
- Full ISO 4217 real-currency minor-unit conversion (`ConvertCurrencyToMinorUnits`) with zero-allocation case-insensitive lookup.
- Bounded UTF-8 event buffering and offline-resilient non-blocking flush semantics with zero steady-state GC allocation on hot paths.
- Clean-room `Unity.Services.Analytics.Editor` assembly with zero exported public types, original procedural icons, and Debug Panel window.

## License

MIT License — Copyright (c) Unbound Contributors.
