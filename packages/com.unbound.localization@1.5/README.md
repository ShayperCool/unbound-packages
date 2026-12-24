# Unbound Localization (`com.unbound.localization`)

Original clean-room replacement for `com.unity.localization` (`1.5`), licensed under the MIT License.

## Features
- `LocalizationSettings`, `Locale`, `LocaleIdentifier`, `ILocalesProvider`, `LocalesProvider`, and startup locale selectors.
- `SharedTableData`, `StringTable`, `AssetTable`, `TableReference`, `TableEntryReference`, and O(1) zero-allocation lookups.
- `LocalizedString`, `LocalizedAsset<T>`, reactive component localizers (`LocalizeStringEvent`, `LocalizeSpriteEvent`, etc.), and `GameObjectLocalizer` property variants.
- Full clean-room `SmartFormatter` with plural, choose, conditional, list, time, substring, and regex formatters plus `PersistentVariablesSource` and `VariablesGroupAsset`.
- `PseudoLocale` string transformation pipeline (`Accenter`, `Encapsulator`, `Expander`, `Mirror`, `CharacterSubstitutor`, `PreserveTags`).
- Editor table collections, UXML attribute converters, and CSV / XLIFF / Google Sheets authoring models.

## Clean-Room Provenance & Assets
- All C# source files are original clean-room implementations licensed under the MIT License (`Copyright (c) Unbound Contributors`).
- `Editor/Unity.Localization.ThirdParty.Editor.dll` is compiled cleanly from original MIT-licensed clean-room API-compatibility sources (zero copied third-party or Unity binaries).
- All 154 Editor icon textures (`Editor/Icons/**/*.png`) and Editor UXML/USS templates (`Editor/UI/Templates/*`) are original procedurally generated clean-room assets authored for Unbound.
